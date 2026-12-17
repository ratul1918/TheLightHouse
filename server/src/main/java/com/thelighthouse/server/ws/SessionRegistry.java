package com.thelighthouse.server.ws;

import com.thelighthouse.server.security.JwtService;
import com.fasterxml.jackson.databind.ObjectMapper;
import jakarta.annotation.PreDestroy;
import java.util.concurrent.*;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Component;
import org.springframework.web.socket.WebSocketSession;
import com.thelighthouse.server.telemetry.TelemetryService;

@Component
public class SessionRegistry {
    private static final boolean trace="1".equals(System.getenv("LIGHTHOUSE_NETWORK_TRACE"));
    private static final org.slf4j.Logger log=org.slf4j.LoggerFactory.getLogger(SessionRegistry.class);
    @org.springframework.beans.factory.annotation.Autowired
    private com.thelighthouse.server.connected.Rooms rooms;
    private final ThreadPoolExecutor watches=new ThreadPoolExecutor(1,1,0,TimeUnit.SECONDS,
        new ArrayBlockingQueue<>(64),Thread.ofPlatform().name("watch-samples").factory(),new ThreadPoolExecutor.DiscardOldestPolicy());
    @PreDestroy void stopWatches(){watches.shutdownNow();}
    private record Active(JwtService.Session identity, GameSession game) {}
    private final ConcurrentHashMap<String,Active> sessions=new ConcurrentHashMap<>();private final ExecutorService senders=Executors.newThreadPerTaskExecutor(Thread.ofVirtual().name("lh-send-", 1).factory());private final ObjectMapper json;private final JwtService jwt;private final Semaphore capacity;private final TelemetryService telemetry;private final ServerMetrics metrics;private final int inboundCapacity,outboundCapacity;private final double stormRate,actRateStep,pressureMin,pressureMax,hideThreshold,weakLampThreshold,pressureStep,deathRelaxation,sendInterval,radioInterval;
    public SessionRegistry(ObjectMapper json, JwtService jwt, @Value("${app.websocket.max-connections:512}") int maximum,@Value("${app.websocket.inbound-capacity}") int inboundCapacity,@Value("${app.websocket.outbound-capacity}") int outboundCapacity,
        @Value("${app.world.storm-rate:0.45}") double stormRate,@Value("${app.world.act-rate-step:0.12}") double actRateStep,@Value("${app.world.pressure-min:0.75}") double pressureMin,@Value("${app.world.pressure-max:2.0}") double pressureMax,@Value("${app.world.hide-threshold:8.0}") double hideThreshold,@Value("${app.world.weak-lamp-threshold:6.0}") double weakLampThreshold,@Value("${app.world.pressure-step:0.03}") double pressureStep,@Value("${app.world.death-relaxation:0.08}") double deathRelaxation,@Value("${app.world.send-interval:1.0}") double sendInterval,@Value("${app.world.radio-interval:12.0}") double radioInterval, TelemetryService telemetry, ServerMetrics metrics){
        this.json=json;this.jwt=jwt;this.capacity=new Semaphore(maximum);this.telemetry=telemetry;this.metrics=metrics;this.inboundCapacity=inboundCapacity;this.outboundCapacity=outboundCapacity;this.stormRate=stormRate;this.actRateStep=actRateStep;this.pressureMin=pressureMin;this.pressureMax=pressureMax;this.hideThreshold=hideThreshold;this.weakLampThreshold=weakLampThreshold;this.pressureStep=pressureStep;this.deathRelaxation=deathRelaxation;this.sendInterval=sendInterval;this.radioInterval=radioInterval;}
    public void register(WebSocketSession socket, JwtService.Session identity) {
        if (!capacity.tryAcquire()) throw new IllegalStateException("Server at capacity");
        var game = new GameSession(socket, identity.username(), json, inboundCapacity, outboundCapacity,
            stormRate, actRateStep, pressureMin, pressureMax, hideThreshold, weakLampThreshold, pressureStep,
            deathRelaxation, sendInterval, radioInterval, telemetry, metrics);
        game.samples=payload->watches.execute(()->{
            if(get(game.id())!=game)return;
            try{
                rooms.sample(game.username(),payload.path("code").asText(),
                    json.treeToValue(payload.path("vitals"),com.thelighthouse.server.connected.Rooms.Vitals.class));
            }catch(org.springframework.web.server.ResponseStatusException | com.fasterxml.jackson.core.JsonProcessingException rejected){
                metrics.droppedMessage();
            }
        });
        var active = new Active(identity, game);
        if (sessions.putIfAbsent(game.id(), active) != null) {
            capacity.release();
            return;
        }
        metrics.sessionOpened();
        try { senders.submit(() -> game.senderLoop(() -> remove(game.id()))); }
        catch (RejectedExecutionException error) { remove(game.id()); throw error; }
    }

    public GameSession get(String id) {
        Active active = sessions.get(id);
        return active != null && jwt.active(active.identity()) ? active.game() : null;
    }

    public void remove(String id) {
        Active removed = sessions.remove(id);
        if (removed == null) return;
        capacity.release();
        metrics.sessionClosed();
        removed.game().close();
    }

    @org.springframework.transaction.event.TransactionalEventListener
    public void changed(com.thelighthouse.server.connected.Rooms.Changed change) {
        if(trace) log.info("Room committed revision {} members {}",change.revision(),change.members().size());
        var signal=json.createObjectNode().put("id",change.code()).put("revision",change.revision());
        sessions.forEach((id,a)->{
            if(change.members().contains(a.identity.username()) && jwt.active(a.identity)) a.game.emit("ROOM_V2",signal);
        });
    }

    @org.springframework.transaction.event.TransactionalEventListener
    public void sample(com.thelighthouse.server.connected.Rooms.Signal signal){
        if(trace)log.info("Watch sample committed revision {}",signal.room().revision);
        var snapshot=json.valueToTree(signal.room());
        sessions.forEach((id,a)->{
            if(a.identity.username().equals(signal.user()) && jwt.active(a.identity))a.game.emit("WATCH_V2",snapshot);
        });
    }

    @org.springframework.transaction.event.TransactionalEventListener
    public void ranked(com.thelighthouse.server.connected.Boards.Changed change) {
        if(trace) log.info("Board committed {}",change.category());
        var signal=json.createObjectNode().put("id",change.category());
        sessions.forEach((id,a)->{ if(jwt.active(a.identity) && a.game.subscribed(change.category().split(":")[0],change.difficulty())) a.game.emit("BOARD_V2",signal); });
    }

    public void profileSaved(String username) {
        sessions.forEach((id, active) -> {
            if (active.identity().username().equals(username) && jwt.active(active.identity()))
                active.game().emit("PROFILE_SAVED", json.createObjectNode().put("status","saved"));
        });
    }

    public void closeSession(String tokenId) {
        sessions.forEach((id, active) -> { if (active.identity().id().equals(tokenId)) remove(id); });
    }

    public void tickAll() {
        sessions.forEach((id, active) -> {
            if (jwt.active(active.identity())) active.game().tick();
            else remove(id);
        });
    }

    @PreDestroy void shutdown() {
        sessions.keySet().forEach(this::remove);
        senders.shutdownNow();
    }
}
