package com.thelighthouse.server.auth;

import com.thelighthouse.server.player.Player;
import com.thelighthouse.server.player.PlayerRepository;
import com.thelighthouse.server.security.JwtService;
import jakarta.validation.Valid;
import java.nio.charset.StandardCharsets;
import java.util.Map;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.security.core.Authentication;
import com.thelighthouse.server.ws.SessionRegistry;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Size;
import org.springframework.http.HttpStatus;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.server.ResponseStatusException;

@RestController
@RequestMapping("/auth")
public class AuthController {
    private final PlayerRepository players; private final PasswordEncoder passwords; private final JwtService jwt; private final SessionRegistry sessions;
    public AuthController(PlayerRepository players, PasswordEncoder passwords, JwtService jwt, SessionRegistry sessions) { this.players=players;this.passwords=passwords;this.jwt=jwt;this.sessions=sessions; }
    @PostMapping("/register") @ResponseStatus(HttpStatus.CREATED)
    public AuthResponse register(@Valid @RequestBody Credentials request) {
        String username=request.username().trim();if(players.existsByUsername(username))throw new ResponseStatusException(HttpStatus.CONFLICT,"Username already exists");
        validatePassword(request.password());
        try { players.saveAndFlush(new Player(username,passwords.encode(request.password()))); }
        catch (DataIntegrityViolationException duplicate) {
            if (!players.existsByUsername(username)) throw duplicate;
            throw new ResponseStatusException(HttpStatus.CONFLICT, "Username already exists");
        }
        return new AuthResponse(jwt.issue(username));
    }
    @PostMapping("/login")
    public AuthResponse login(@Valid @RequestBody Credentials request) {
        validatePassword(request.password());
        Player player=players.findByUsername(request.username().trim()).orElseThrow(()->new ResponseStatusException(HttpStatus.UNAUTHORIZED,"Invalid credentials"));
        if(!passwords.matches(request.password(),player.getPasswordHash()))throw new ResponseStatusException(HttpStatus.UNAUTHORIZED,"Invalid credentials");return new AuthResponse(jwt.issue(player.getUsername()));
    }
    @GetMapping("/me")
    public Map<String, String> account(Authentication auth) { return Map.of("username", auth.getName()); }

    @PostMapping("/logout") @ResponseStatus(HttpStatus.NO_CONTENT)
    public void logout(@RequestHeader("Authorization") String authorization) {
        if (!authorization.startsWith("Bearer ")) throw new ResponseStatusException(HttpStatus.UNAUTHORIZED);
        JwtService.Session session;
        try { session = jwt.validate(authorization.substring(7)); }
        catch (io.jsonwebtoken.JwtException error) { throw new ResponseStatusException(HttpStatus.UNAUTHORIZED); }
        jwt.revoke(session);
        sessions.closeSession(session.id());
    }

    private static void validatePassword(String password) {
        if (password.getBytes(StandardCharsets.UTF_8).length > 72)
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Password exceeds 72 UTF-8 bytes");
    }

    public record Credentials(@NotBlank @Size(max=64) String username,@NotBlank @Size(min=8,max=128) String password) {}
    public record AuthResponse(String token) {}
}
