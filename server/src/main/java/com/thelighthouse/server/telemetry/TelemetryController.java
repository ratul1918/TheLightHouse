package com.thelighthouse.server.telemetry;

import com.fasterxml.jackson.databind.JsonNode;
import java.util.Map;
import org.springframework.http.HttpStatus;
import org.springframework.security.core.Authentication;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.server.ResponseStatusException;

@RestController
public class TelemetryController {
    private final TelemetryService telemetry;
    public TelemetryController(TelemetryService telemetry) { this.telemetry = telemetry; }
    public record Submission(String type, JsonNode payload) {}

    @PostMapping("/telemetry")
    @ResponseStatus(HttpStatus.ACCEPTED)
    public Map<String, String> submit(Authentication auth, @RequestBody Submission event) {
        if (!TelemetryService.supports(event.type()) || event.payload() == null ||
                !event.payload().isObject() || event.payload().toString().length() > 8192)
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Invalid telemetry event");
        if (!telemetry.enqueue(auth.getName(), event.type(), event.payload()))
            throw new ResponseStatusException(HttpStatus.SERVICE_UNAVAILABLE, "Telemetry queue full");
        return Map.of("status", "accepted");
    }
}
