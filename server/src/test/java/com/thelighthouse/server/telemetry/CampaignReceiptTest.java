package com.thelighthouse.server.telemetry;

import com.fasterxml.jackson.databind.ObjectMapper;
import org.junit.jupiter.api.Test;
import java.util.UUID;
import static org.assertj.core.api.Assertions.assertThat;

class CampaignReceiptTest {
    @Test void nonWinningWatchReceiptsStayOutOfRaces() {
        var receipt = new ObjectMapper().createObjectNode()
            .put("sessionId", UUID.randomUUID().toString()).put("eventId", UUID.randomUUID().toString())
            .put("gameId", "power-rush").put("score", 0).put("attempt", 1).put("durationSeconds", 8);
        for (String end : new String[]{"partial", "interrupted", "watch_closed"}) {
            receipt.put("outcome", end);
            assertThat(MiniGamePayload.valid(receipt.put("mode", "campaign"))).isTrue();
            assertThat(MiniGamePayload.valid(receipt.put("mode", "showcase"))).isFalse();
        }
        receipt.put("mode", "campaign").put("gameId", "fuel-flow");
        assertThat(MiniGamePayload.valid(receipt)).isFalse();
        assertThat(MiniGamePayload.valid(receipt.put("outcome", "partial"))).isTrue();
        assertThat(MiniGamePayload.valid(receipt.put("gameId", "lost-memories"))).isFalse();
    }
}
