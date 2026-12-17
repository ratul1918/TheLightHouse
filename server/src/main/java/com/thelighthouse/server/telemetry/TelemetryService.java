package com.thelighthouse.server.telemetry;

import com.fasterxml.jackson.databind.JsonNode;
import io.micrometer.core.instrument.*;
import jakarta.annotation.*;
import java.util.ArrayList;
import java.util.List;
import java.util.Set;
import java.util.concurrent.*;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.scheduling.annotation.Scheduled;

@Service
public class TelemetryService {
    public record Pending(String username, String type, JsonNode payload, java.util.UUID runId) {}
    private final BlockingQueue<Pending> queue;
    private final TelemetryEventRepository events;
    private final TelemetryWriter writer;
    private final int batchSize;
    private final long intervalMillis;
    private final long retentionDays;
    private final ExecutorService executor;
    private final int workerCount;
    private final long shutdownMillis;
    private final Counter accepted, persisted, failed;
    private final java.util.concurrent.atomic.AtomicInteger active = new java.util.concurrent.atomic.AtomicInteger();
    private static final org.slf4j.Logger log = org.slf4j.LoggerFactory.getLogger(TelemetryService.class);
    private static final Set<String> TYPES = Set.of("NOISE_BATCH", "NOISE_EMITTED", "PLAYER_HID", "LAMP_STATE",
        "BEAT_REACHED", "DEATH", "CHECKPOINT", MiniGamePayload.TYPE);
    private final Counter droppedCounter;
    private final io.micrometer.core.instrument.Timer writeTimer;
    private volatile boolean running = true;

    public TelemetryService(TelemetryEventRepository events, TelemetryWriter writer, MeterRegistry meters,
            @Value("${app.telemetry.workers:2}") int workers,
            @Value("${app.telemetry.shutdown-ms:8000}") long shutdownMillis,
            @Value("${app.telemetry.queue-capacity:4096}") int capacity,
            @Value("${app.telemetry.batch-size:128}") int batchSize,
            @Value("${app.telemetry.batch-interval-ms:500}") long intervalMillis,
            @Value("${app.telemetry.retention-days:30}") long retentionDays) {
        this.queue = new ArrayBlockingQueue<>(capacity);
        this.events = events; this.writer = writer;
        this.workerCount = workers;
        this.shutdownMillis = shutdownMillis;
        executor = Executors.newFixedThreadPool(workers, Thread.ofPlatform().daemon(true).name("lighthouse-telemetry-", 1).factory());
        accepted = meters.counter("lighthouse.telemetry.accepted");
        persisted = meters.counter("lighthouse.telemetry.persisted");
        failed = meters.counter("lighthouse.telemetry.failed");
        this.batchSize = batchSize; this.intervalMillis = intervalMillis; this.retentionDays = retentionDays;
        this.droppedCounter = Counter.builder("lighthouse.telemetry.dropped.events").register(meters);
        this.writeTimer = Timer.builder("lighthouse.telemetry.db.batch.write").register(meters);
        Gauge.builder("lighthouse.telemetry.queue.depth", queue, BlockingQueue::size).register(meters);
        Gauge.builder("lighthouse.telemetry.workers.active", active, java.util.concurrent.atomic.AtomicInteger::get).register(meters);
    }

    @PostConstruct void start() {
        for (int i = 0; i < workerCount; i++) executor.submit(this::writeLoop);
    }

    public boolean enqueue(String username, String type, JsonNode payload) {
        return enqueue(username, type, payload, null);
    }

    public synchronized boolean enqueue(String username, String type, JsonNode payload, java.util.UUID runId) {
        if (!running || !valid(type, payload))
            return false;
        if (!queue.offer(new Pending(username, type, payload, runId))) {
            droppedCounter.increment();
            return false;
        }
        accepted.increment();
        return true;
    }

    public static boolean supports(String type) { return type != null && TYPES.contains(type); }

    public static boolean valid(String type, JsonNode payload) {
        return supports(type) && payload != null && payload.isObject() && payload.toString().length() <= 8192 &&
            (!MiniGamePayload.TYPE.equals(type) || MiniGamePayload.valid(payload));
    }

    private void writeLoop() {
        while (running || !queue.isEmpty()) {
            List<Pending> batch = new ArrayList<>(batchSize);
            try {
                Pending first = queue.poll(intervalMillis, TimeUnit.MILLISECONDS);
                if (first == null) continue;
                batch.add(first);
                queue.drainTo(batch, batchSize - 1);
                active.incrementAndGet();
                try {
                    log.debug("Telemetry write started rows={} active={}", batch.size(), active.get());
                    int count = writeTimer.record(() -> writer.persist(batch));
                    persisted.increment(count);
                    log.debug("Telemetry write committed stored={} active={}", count, active.get());
                    if (batch.stream().anyMatch(event -> MiniGamePayload.TYPE.equals(event.type())))
                        log.debug("Mini-game telemetry batch committed on {}, stored rows={}", Thread.currentThread().getName(), count);
                }
                finally { active.decrementAndGet(); }
            } catch (InterruptedException interrupted) {
                Thread.currentThread().interrupt();
                return;
            } catch (RuntimeException error) {
                failed.increment(batch.size());
                log.warn("Telemetry batch failed, events={}, error={}", batch.size(), error.getClass().getSimpleName());
            }
        }
    }

    @PreDestroy void stop() throws InterruptedException {
        synchronized (this) { running = false; }
        executor.shutdown();
        try {
            if (!executor.awaitTermination(shutdownMillis, TimeUnit.MILLISECONDS)) executor.shutdownNow();
        } catch (InterruptedException error) {
            executor.shutdownNow();
            Thread.currentThread().interrupt();
        }
    }

    @Scheduled(fixedDelayString = "${app.telemetry.retention-cleanup-ms:3600000}")
    @Transactional
    void purgeExpired() {
        events.deleteByCreatedAtBefore(java.time.Instant.now().minus(java.time.Duration.ofDays(retentionDays)));
    }
}
