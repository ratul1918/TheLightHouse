package com.thelighthouse.server.telemetry;

import com.thelighthouse.server.player.PlayerRepository;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.TreeMap;
import java.util.UUID;
import java.util.stream.Collectors;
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
        var accounts = batch.stream().collect(Collectors.groupingBy(
            TelemetryService.Pending::username, TreeMap::new, Collectors.toList()));
        for (var account : accounts.entrySet()) {
            var submissions = account.getValue();
            boolean hasIdentifiedEvents = submissions.stream().anyMatch(item -> MiniGamePayload.TYPE.equals(item.type()));
            var player = (hasIdentifiedEvents ? players.lockByUsername(account.getKey()) :
                players.findByUsername(account.getKey())).orElse(null);
            if (player == null) continue;
            var seen = new HashSet<UUID>();
            for (var item : submissions) {
                UUID eventId = MiniGamePayload.TYPE.equals(item.type())
                    ? UUID.fromString(item.payload().path("eventId").textValue()) : null;
                if (eventId != null && (!seen.add(eventId) || events.existsByPlayerIdAndEventId(player.getId(), eventId)))
                    continue;
                var run = item.runId() == null ? null : runs.findById(item.runId())
                    .filter(candidate -> candidate.getPlayer().getId().equals(player.getId())).orElse(null);
                rows.add(new TelemetryEvent(player, run, item.type(), item.payload().toString(), eventId));
            }
        }
        events.saveAll(rows);
        return rows.size();
    }
}
