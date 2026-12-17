package com.thelighthouse.server.ws;

import jakarta.annotation.PostConstruct;
import jakarta.annotation.PreDestroy;
import java.util.concurrent.*;
import org.springframework.stereotype.Component;

@Component
public class WorldClock {
    private final SessionRegistry sessions;private final ScheduledExecutorService clock=Executors.newSingleThreadScheduledExecutor(Thread.ofPlatform().daemon(true).name("lighthouse-storm-clock").factory());
    @org.springframework.beans.factory.annotation.Autowired(required=false) private com.thelighthouse.server.connected.RoomClock rooms;
    public WorldClock(SessionRegistry sessions){this.sessions=sessions;}
    @PostConstruct void start(){clock.scheduleWithFixedDelay(this::tick, 0, 1, TimeUnit.SECONDS);}
    void tick() {
        try { sessions.tickAll(); if(rooms!=null) rooms.tick(); }
        catch (RuntimeException failure) {
            // A failed periodic task otherwise suppresses all future executions.
            org.slf4j.LoggerFactory.getLogger(WorldClock.class).warn("Director tick failed", failure);
        }
    }
    @PreDestroy void stop(){clock.shutdownNow();}
}
