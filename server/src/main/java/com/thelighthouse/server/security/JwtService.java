package com.thelighthouse.server.security;

import io.jsonwebtoken.Claims;
import io.jsonwebtoken.JwtException;
import io.jsonwebtoken.Jwts;
import io.jsonwebtoken.security.Keys;
import java.nio.charset.StandardCharsets;
import java.time.Instant;
import java.util.Date;
import java.util.UUID;
import java.util.concurrent.ConcurrentHashMap;
import javax.crypto.SecretKey;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.stereotype.Service;

@Service
@org.springframework.boot.sql.init.dependency.DependsOnDatabaseInitialization
public class JwtService {
    public record Session(String username, String id, Instant expiresAt) {}
    private final SecretKey key;
    private final long expirationSeconds;
    private final JdbcTemplate db;
    private final ConcurrentHashMap<String, Instant> revoked = new ConcurrentHashMap<>();

    public JwtService(@Value("${app.jwt.secret}") String secret,
                      @Value("${app.jwt.expiration-seconds}") long expirationSeconds, JdbcTemplate db) {
        this.key = Keys.hmacShaKeyFor(secret.getBytes(StandardCharsets.UTF_8));
        this.expirationSeconds = expirationSeconds;
        this.db = db;
        db.query("select token_id, expires_at from revoked_sessions where expires_at > CURRENT_TIMESTAMP", rs -> {
            revoked.put(rs.getString(1), rs.getTimestamp(2).toInstant());
        });
    }

    public String issue(String username) {
        Instant now = Instant.now();
        return Jwts.builder().subject(username).id(UUID.randomUUID().toString()).issuedAt(Date.from(now))
            .expiration(Date.from(now.plusSeconds(expirationSeconds))).signWith(key).compact();
    }

    public Session validate(String token) {
        Claims claims = Jwts.parser().verifyWith(key).build().parseSignedClaims(token).getPayload();
        if (claims.getId() == null || claims.getSubject() == null || claims.getExpiration() == null)
            throw new JwtException("Missing session data");
        var session = new Session(claims.getSubject(), claims.getId(), claims.getExpiration().toInstant());
        if (!active(session)) throw new JwtException("Inactive session");
        return session;
    }

    public String validateAndGetUsername(String token) { return validate(token).username(); }

    public boolean active(Session session) {
        return session.expiresAt().isAfter(Instant.now()) && !revoked.containsKey(session.id());
    }

    public synchronized void revoke(Session session) {
        if (revoked.containsKey(session.id())) return;
        db.update("insert into revoked_sessions (token_id, expires_at) values (?, ?)",
            session.id(), java.sql.Timestamp.from(session.expiresAt()));
        revoked.put(session.id(), session.expiresAt());
    }

    @Scheduled(fixedDelayString = "${app.jwt.revocation-cleanup-ms:3600000}")
    void prune() {
        Instant now = Instant.now();
        revoked.entrySet().removeIf(entry -> !entry.getValue().isAfter(now));
        db.update("delete from revoked_sessions where expires_at <= CURRENT_TIMESTAMP");
    }
}
