package com.thelighthouse.server.telemetry;

import com.thelighthouse.server.player.PlayerRepository;
import java.util.ArrayList;
import java.util.List;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

@Service
public class TelemetryWriter {
    private final TelemetryEventRepository events;
    private final PlayerRepository players;
    private final com.thelighthouse.server.run.RunRepository runs;

    public TelemetryWriter(TelemetryEventRepository events, PlayerRepository players, com.thelighthouse.server.run.RunRepository runs) {
        this.events = events;
        this.players = players;
        this.runs = runs;
    }

    @Transactional(timeoutString = "${app.telemetry.transaction-timeout-seconds:5}")
    public int persist(List<TelemetryService.Pending> batch) {
        var rows = new ArrayList<TelemetryEvent>(batch.size());
        for (var item : batch) players.findByUsername(item.username()).ifPresent(player -> {
            var run = item.runId() == null ? null : runs.findById(item.runId())
                .filter(candidate -> candidate.getPlayer().getId().equals(player.getId())).orElse(null);
            rows.add(new TelemetryEvent(player, run, item.type(), item.payload().toString()));
        });
        events.saveAll(rows);
        return rows.size();
    }
}
