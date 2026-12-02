package com.thelighthouse.server.telemetry;

import com.fasterxml.jackson.databind.ObjectMapper;
import io.micrometer.core.instrument.simple.SimpleMeterRegistry;
import java.util.Set;
import java.util.concurrent.*;
import org.junit.jupiter.api.Test;

import static org.assertj.core.api.Assertions.assertThat;

class TelemetryConcurrencyTest {
    @Test void workersOverlapRejectOverflowAndDrainAtShutdown() throws Exception {
        var entered = new CountDownLatch(2);
        var firstEntered = new CountDownLatch(1);
        var release = new CountDownLatch(1);
        Set<Long> ids = ConcurrentHashMap.newKeySet();
        var writer = new TelemetryWriter(null, null, null) {
            @Override public int persist(java.util.List<TelemetryService.Pending> batch) {
                return recordBatch();
            }
            private int recordBatch() {
            var thread = Thread.currentThread();
            ids.add(thread.threadId());
            System.out.printf("Telemetry enter %s id=%d time=%s%n", thread.getName(), thread.threadId(), java.time.Instant.now());
            firstEntered.countDown();
            entered.countDown();
            try {
                if (!release.await(6, TimeUnit.SECONDS)) throw new AssertionError("Workers not released");
            } catch (InterruptedException error) {
                Thread.currentThread().interrupt();
                throw new AssertionError(error);
            }
            System.out.printf("Telemetry commit %s id=%d time=%s%n", thread.getName(), thread.threadId(), java.time.Instant.now());
            return 1;
            }
        };
        var meters = new SimpleMeterRegistry();
        var service = new TelemetryService(null, writer, meters, 2, 4000, 1, 1, 10, 30);
        service.start();
        var payload = new ObjectMapper().createObjectNode();
        try {
            assertThat(service.enqueue("keeper-a", "DEATH", payload)).isTrue();
            assertThat(firstEntered.await(5, TimeUnit.SECONDS)).isTrue();
            assertThat(service.enqueue("keeper-b", "DEATH", payload)).isTrue();
            assertThat(entered.await(5, TimeUnit.SECONDS)).isTrue();
            assertThat(ids).hasSize(2);
            assertThat(service.enqueue("keeper-a", "DEATH", payload)).isTrue();
            assertThat(service.enqueue("keeper-b", "DEATH", payload)).isFalse();
            assertThat(meters.get("lighthouse.telemetry.workers.active").gauge().value()).isEqualTo(2);
            assertThat(meters.get("lighthouse.telemetry.queue.depth").gauge().value()).isEqualTo(1);
        } finally {
            release.countDown();
            service.stop();
        }
        assertThat(meters.get("lighthouse.telemetry.persisted").counter().count()).isEqualTo(3);
        assertThat(meters.get("lighthouse.telemetry.dropped.events").counter().count()).isEqualTo(1);
        assertThat(service.enqueue("keeper-a", "DEATH", payload)).isFalse();
    }
}
