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
    public SaveService(SaveRepository saves, PlayerRepository players, ObjectMapper json){this.saves=saves;this.players=players;this.json=json;}
    @Transactional(readOnly=true) public SaveResponse get(String username, int slot) {
        validateSlot(slot);
        return saves.findByPlayerUsernameAndSlotIndex(username, slot).map(SaveResponse::from)
            .orElseThrow(()->new ResponseStatusException(HttpStatus.NOT_FOUND,"Save not found"));
    }
    @Transactional public SaveResponse put(String username, int slot, SaveRequest request) {
        validateSlot(slot);
        if (!request.act().matches("Act[1-5]")) throw invalid("Unknown campaign act");
        validateJson(request.itemsJson(), true);
        validateJson(request.pagesJson(), true);
        validateJson(request.flagsJson(), true);
        validateJson(request.optionsJson(), false);
        var player=players.lockByUsername(username).orElseThrow(()->new ResponseStatusException(HttpStatus.UNAUTHORIZED,"Unknown player"));
        var existing=saves.findByPlayerUsernameAndSlotIndex(username, slot);
        if(existing.isPresent()) {
            Save save=existing.get();
            if(request.version()!=save.getVersion()) throw new SaveConflictException(SaveResponse.from(save));
            save.update(request, save.getVersion()+1); return SaveResponse.from(save);
        }
        if(request.version()!=0) throw new SaveConflictException(null);
        return SaveResponse.from(saves.save(new Save(player,slot,request)));
    }
    private void validateSlot(int slot) {
        if (slot < 1 || slot > 3) throw invalid("Unknown checkpoint slot");
    }

    private void validateJson(String value, boolean list) {
        try {
            var node = json.reader().with(DeserializationFeature.FAIL_ON_TRAILING_TOKENS).readTree(value);
            if (!node.isObject()) throw invalid("Checkpoint field must be an object");
            if (list) {
                if (!node.path("values").isArray()) throw invalid("Checkpoint values must be an array");
                for (var item : node.path("values"))
                    if (!item.isTextual() || item.asText().length() > 512) throw invalid("Invalid checkpoint list entry");
            }
        } catch (JsonProcessingException error) {
            throw invalid("Malformed checkpoint JSON");
        }
    }

    private ResponseStatusException invalid(String reason) {
        return new ResponseStatusException(HttpStatus.BAD_REQUEST, reason);
    }
}
