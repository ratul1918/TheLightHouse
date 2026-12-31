package com.thelighthouse.server.ws;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ObjectNode;
import java.io.IOException;
import java.time.Duration;
import java.time.Instant;
import java.util.concurrent.*;
import java.util.concurrent.atomic.AtomicBoolean;
import java.util.concurrent.atomic.AtomicLong;
import com.thelighthouse.server.telemetry.TelemetryService;
import com.thelighthouse.server.telemetry.MiniGamePayload;
import org.springframework.web.socket.TextMessage;
import org.springframework.web.socket.WebSocketSession;

public final class GameSession {
    private final WebSocketSession socket; private final String username; private final ObjectMapper json;
    private final BlockingQueue<SocketEnvelope> inbound; private final BlockingQueue<SocketEnvelope> outbound;
    private final AtomicLong sequence=new AtomicLong(); private final AtomicBoolean running=new AtomicBoolean(true); private final Instant started=Instant.now();
    private final WorldDirector director;
    private final TelemetryService telemetry;
    private final ServerMetrics metrics;
    private final AtomicLong inboundWindow= new AtomicLong();
    private final AtomicLong inboundCount= new AtomicLong();
    public GameSession(WebSocketSession socket,String username,ObjectMapper json,int inboundCapacity,int outboundCapacity,
                       double stormRate,double actRateStep,double pressureMin,double pressureMax,double hideThreshold,
                       double weakLampThreshold,double pressureStep,double deathRelaxation,double sendInterval,double radioInterval,
                       TelemetryService telemetry, ServerMetrics metrics){
        this.socket=socket;this.username=username;this.json=json;this.inbound=new ArrayBlockingQueue<>(inboundCapacity);this.outbound=new ArrayBlockingQueue<>(outboundCapacity);
        this.director=new WorldDirector(json,stormRate,actRateStep,pressureMin,pressureMax,hideThreshold,weakLampThreshold,pressureStep,deathRelaxation,sendInterval,radioInterval);
        this.telemetry=telemetry; this.metrics=metrics;
    }
    private static final boolean traceStorm = "1".equals(System.getenv("LIGHTHOUSE_NETWORK_TRACE"));
    private static final org.slf4j.Logger log = org.slf4j.LoggerFactory.getLogger(GameSession.class);
    public String id(){return socket.getId();} public String username(){return username;}
    private long lastClientSequence;
    private volatile String subscription="";
    boolean subscribed(String category,int difficulty){return subscription.equals(category+"/"+difficulty);}
    java.util.function.Consumer<JsonNode> samples,progress;
    // Set by the registry. A session without them still works, which keeps the unit tests small.
    java.util.function.Function<java.util.UUID,com.thelighthouse.server.night.Night> nights=run->null;
    java.util.function.BiConsumer<com.thelighthouse.server.night.Night,Integer> lastWords=(night,phrase)->{};
    private com.thelighthouse.server.night.Night night;

    private java.util.UUID runId;
    public synchronized void accept(SocketEnvelope message){
        long now=System.currentTimeMillis()/1000;
        if(inboundWindow.get()!=now){inboundWindow.set(now);inboundCount.set(0);}
        if (!running.get() || inboundCount.incrementAndGet() > 32 || message == null ||
            message.payload()==null) return;
        if("CHALLENGE_PROGRESS".equals(message.type()) || "WATCH_V2".equals(message.type()) || "SUBSCRIBE_V2".equals(message.type())){
            if(message.seq()<=lastClientSequence)return;
            lastClientSequence=message.seq();
            if("CHALLENGE_PROGRESS".equals(message.type()))progress.accept(message.payload());
            else if("WATCH_V2".equals(message.type())) samples.accept(message.payload());
            else {
                String key=message.payload().path("category").asText("");
                int difficulty=message.payload().path("difficulty").asInt(-1);
                if(key.matches("[a-z0-9-]{1,32}") && difficulty>=0 && difficulty<=2)
                    subscription=key+"/"+difficulty;
            }
            return;
        }
        if(!WorldDirector.valid(message))return;
        if (message.seq() > 0 && message.seq() <= lastClientSequence) return;
        if (message.seq() > 0) lastClientSequence = message.seq();
        if ("PING".equals(message.type())) {metrics.messageIn();emit("PONG",message.payload());return;}
        if (!inbound.offer(message)) metrics.droppedMessage(); else metrics.messageIn();
    }
    public void tick() {
        if (!running.get()) return;
        metrics.tick(() -> {
            SocketEnvelope message;
            while ((message = inbound.poll()) != null) {
                if ("SESSION_CONTEXT".equals(message.type())) {
                    try { runId = java.util.UUID.fromString(message.payload().path("runId").asText()); }
                    catch (IllegalArgumentException ignored) { runId = null; }
                    night = nights.apply(runId);
                    director.follow(night);
                } else if ("LAST_WORDS".equals(message.type())) {
                    if (night != null) lastWords.accept(night, message.payload().path("phrase").intValue());
                    continue;
                } else {
                    boolean accepted = telemetry.enqueue(username, message.type(), message.payload(), runId);
                    if (MiniGamePayload.TYPE.equals(message.type()))
                        emit("MINI_GAME_RECEIPT", json.createObjectNode()
                            .put("eventId", message.payload().path("eventId").textValue())
                            .put("status", accepted ? "queued" : "queue_full"));
                }
                director.handle(this, message);
            }
            director.tick(this, 1d);
        });
    }
    double elapsedSeconds(){return Duration.between(started,Instant.now()).toMillis()/1000d;}
    void emit(String type,JsonNode payload){enqueue(type,payload);}
    private synchronized void enqueue(String type,JsonNode payload){SocketEnvelope next=new SocketEnvelope(type,sequence.incrementAndGet(),payload);if(!outbound.offer(next)){outbound.poll();metrics.droppedMessage();outbound.offer(next);}metrics.outboundDepth(outbound.size());}
    public void senderLoop(Runnable disconnected){try{while(running.get()&&socket.isOpen()){SocketEnvelope message=outbound.poll(250,TimeUnit.MILLISECONDS);if(message==null)continue;socket.sendMessage(new TextMessage(json.writeValueAsString(message)));metrics.messageOut();
        if ("PROFILE_SAVED".equals(message.type()))
            log.info("PROFILE_SAVED sent seq={} virtual={} threadId={}", message.seq(),
                Thread.currentThread().isVirtual(), Thread.currentThread().threadId());
        if (traceStorm && "STORM_STATE".equals(message.type()))
            log.info("Director storm sequence {}, intensity {}", message.seq(), message.payload().path("intensity").asDouble());}}catch(InterruptedException ignored){Thread.currentThread().interrupt();}catch(IOException ignored){}finally{running.set(false);disconnected.run();}}
    public void close(){running.set(false);try{if(socket.isOpen())socket.close();}catch(IOException ignored){}}
}
