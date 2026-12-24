package com.thelighthouse.server.save;

import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.core.JsonProcessingException;
import com.thelighthouse.server.player.PlayerRepository;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.server.ResponseStatusException;
import org.springframework.http.HttpStatus;

@Service
public class SaveService {
    private final SaveRepository saves; private final PlayerRepository players; private final ObjectMapper json;
    private final org.springframework.jdbc.core.JdbcTemplate db;
    public SaveService(SaveRepository saves, PlayerRepository players, ObjectMapper json,org.springframework.jdbc.core.JdbcTemplate db){this.db=db;this.saves=saves;this.players=players;this.json=json;}
    @Transactional(readOnly=true) public SaveResponse get(String username, int slot) {
        validateSlot(slot);
        return saves.findByPlayerUsernameAndSlotIndex(username, slot).map(SaveResponse::from)
            .orElseThrow(()->new ResponseStatusException(HttpStatus.NOT_FOUND,"Save not found"));
    }
    @Transactional public SaveResponse put(String username, int slot, SaveRequest request) {
        validateSlot(slot);
        if (!request.act().matches("Act[1-5]")) throw invalid("Unknown campaign act");
        var items = validateJson(request.itemsJson(), true);
        var pages = validateJson(request.pagesJson(), true);
        var flags=validateJson(request.flagsJson(), true);
        validateJson(request.optionsJson(), false);
        var mission = flags.path("mission");
        if (mission.path("captureVersion").asInt() != 0) {
            if (mission.path("captureVersion").asInt() != 2 || mission.path("schema").asInt() != 1 ||
                mission.path("slot").asInt() != slot || !mission.path("profile").asText().equals(profile(username)) ||
                !mission.path("act").asText().equals(request.act()) ||
                !mission.path("id").asText().equals(request.checkpoint()) ||
                !mission.path("items").equals(items.path("values")) ||
                !mission.path("pages").equals(pages.path("values")) ||
                !mission.path("flags").equals(flags.path("values")))
                throw invalid("Checkpoint does not match its campaign snapshot");
        }
        var player=players.lockByUsername(username).orElseThrow(()->new ResponseStatusException(HttpStatus.UNAUTHORIZED,"Unknown player"));
        var existing=saves.findByPlayerUsernameAndSlotIndex(username, slot);
        if(existing.isPresent()) {
            Save save=existing.get();
            if(request.version()!=save.getVersion()) throw new SaveConflictException(SaveResponse.from(save));
            remember(player.getId(),flags);
            save.update(request, save.getVersion()+1); return SaveResponse.from(save);
        }
        if(request.version()!=0) throw new SaveConflictException(null);
        remember(player.getId(),flags);
        return SaveResponse.from(saves.save(new Save(player,slot,request)));
    }
    private static String profile(String username) {
        try {
            var digest = java.security.MessageDigest.getInstance("SHA-256");
            var bytes = username.getBytes(java.nio.charset.StandardCharsets.UTF_8);
            return "user-" + java.util.HexFormat.of().withUpperCase().formatHex(digest.digest(bytes)) + "-";
        } catch (java.security.NoSuchAlgorithmException unavailable) {
            throw new IllegalStateException(unavailable);
        }
    }

    private void validateSlot(int slot) {
        if (slot < 1 || slot > 3) throw invalid("Unknown checkpoint slot");
    }

    // Under the player lock. Only non-competitive distinctions can originate in a save.
    private void remember(long player,com.fasterxml.jackson.databind.JsonNode flags) {
        var earned=new java.util.HashSet<Integer>();
        for(var flag:flags.path("values")){
            var key=flag.asText();
            if(key.startsWith("watch/award/") && key.matches("watch/award/[0-7]"))
                earned.add(key.charAt(key.length()-1)-'0');
        }
        if(earned.isEmpty())return;
        earned.removeAll(db.queryForList("select badge from watch_badges where player_id=?",Integer.class,player));
        for(int badge:earned)
            db.update("insert into watch_badges values(?,?,?)",player,badge,System.currentTimeMillis());
    }

    private com.fasterxml.jackson.databind.JsonNode validateJson(String value, boolean list) {
        try {
            var node = json.reader().with(DeserializationFeature.FAIL_ON_TRAILING_TOKENS).readTree(value);
            if (!node.isObject()) throw invalid("Checkpoint field must be an object");
            if (list) {
                if (!node.path("values").isArray()) throw invalid("Checkpoint values must be an array");
                for (var item : node.path("values"))
                    if (!item.isTextual() || item.asText().length() > 512) throw invalid("Invalid checkpoint list entry");
            }
            return node;
        } catch (JsonProcessingException error) {
            throw invalid("Malformed checkpoint JSON");
        }
    }

    private ResponseStatusException invalid(String reason) {
        return new ResponseStatusException(HttpStatus.BAD_REQUEST, reason);
    }
}
