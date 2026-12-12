package com.thelighthouse.server.player;

import com.thelighthouse.server.ws.SessionRegistry;
import jakarta.validation.Valid;
import jakarta.validation.constraints.*;
import org.slf4j.LoggerFactory;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.security.core.Authentication;
import org.springframework.transaction.support.TransactionTemplate;
import org.springframework.web.bind.annotation.*;

@RestController
@RequestMapping("/profile")
public class ProfileController {
    public record Outfit(@NotNull @Min(0) @Max(5) Integer jacket,
                         @NotNull @Min(0) @Max(5) Integer sweater,
                         @NotNull @Min(0) @Max(5) Integer trousers,
                         @NotNull @Min(0) @Max(5) Integer boots,
                         @NotNull @Min(0) @Max(2) Integer difficulty) {}

    private final JdbcTemplate db;
    private final PlayerRepository players;
    private final TransactionTemplate transaction;
    private final SessionRegistry sessions;

    public ProfileController(JdbcTemplate db, PlayerRepository players, TransactionTemplate transaction, SessionRegistry sessions) {
        this.db = db;
        this.players = players;
        this.transaction = transaction;
        this.sessions = sessions;
    }

    @GetMapping
    public Outfit get(Authentication identity) {
        return db.query("""
            SELECT jacket,sweater,trousers,boots,difficulty FROM keeper_profiles k
            JOIN players p ON k.player_id=p.id WHERE p.username=?
            """, (r,i) -> new Outfit(r.getInt(1),r.getInt(2),r.getInt(3),r.getInt(4),r.getInt(5)),
            identity.getName()).stream().findFirst().orElse(new Outfit(0,0,0,0,1));
    }

    @PutMapping
    public Outfit put(Authentication identity, @Valid @RequestBody Outfit outfit) {
        String username = identity.getName();
        Long playerId = transaction.execute(tx -> {
            Long id = players.lockByUsername(username).orElseThrow().getId();
            int count = db.update("""
                UPDATE keeper_profiles SET jacket=?,sweater=?,trousers=?,boots=?,difficulty=?,updated_at=CURRENT_TIMESTAMP
                WHERE player_id=?
                """, outfit.jacket(),outfit.sweater(),outfit.trousers(),outfit.boots(),outfit.difficulty(),id);
            if (count == 0) db.update("""
                INSERT INTO keeper_profiles (jacket,sweater,trousers,boots,difficulty,player_id) VALUES (?,?,?,?,?,?)
                """, outfit.jacket(),outfit.sweater(),outfit.trousers(),outfit.boots(),outfit.difficulty(),id);
            return id;
        });
        LoggerFactory.getLogger(ProfileController.class).info("Keeper profile committed player={} difficulty={} thread={}",
            playerId, outfit.difficulty(), Thread.currentThread().getName());
        sessions.profileSaved(username);
        return outfit;
    }
}
