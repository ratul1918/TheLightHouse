package com.thelighthouse.server.telemetry;

import com.fasterxml.jackson.databind.JsonNode;
import java.util.Set;
import java.util.UUID;

public final class MiniGamePayload {
    public static final String TYPE = "MINI_GAME";
    private static final Set<String> GAMES = Set.of("circuit-runner", "fuel-flow", "gear-factory", "power-rush",
        "signal-escape", "mechanical-labyrinth", "lost-memories");
    private static final Set<String> OUTCOMES = Set.of("started", "completed", "failed", "cancelled", "reward_committed");
    private static final Set<String> MODES = Set.of("campaign", "showcase");

    private MiniGamePayload() {}

    private static boolean validOutcome(JsonNode node) {
        String outcome = node.path("outcome").asText();
        if (OUTCOMES.contains(outcome)) return true;
        if (!"campaign".equals(node.path("mode").asText())) return false;
        String game = node.path("gameId").asText();
        return switch (outcome) {
            case "interrupted" -> true;
            case "partial" -> "power-rush".equals(game) || "fuel-flow".equals(game);
            case "watch_closed" -> "power-rush".equals(game);
            default -> false;
        };
    }

    public static boolean valid(JsonNode node) {
        if (!node.isObject() || node.size() != 8) return false;
        var attempt = node.path("attempt");
        var score = node.path("score");
        var duration = node.path("durationSeconds");
        return uuid(node.path("eventId")) && uuid(node.path("sessionId")) &&
            GAMES.contains(node.path("gameId").asText()) &&
            validOutcome(node) && MODES.contains(node.path("mode").asText()) &&
            attempt.isInt() && attempt.intValue() >= 1 && attempt.intValue() <= 10000 &&
            score.isInt() && score.intValue() >= 0 && score.intValue() <= 100000 &&
            duration.isNumber() && duration.doubleValue() >= 0 && duration.doubleValue() <= 86400;
    }

    private static boolean uuid(JsonNode value) {
        String text = value.asText();
        if (!value.isTextual() || text.length() != 36) return false;
        try { return UUID.fromString(text).toString().equals(text); }
        catch (IllegalArgumentException invalid) { return false; }
    }
}
