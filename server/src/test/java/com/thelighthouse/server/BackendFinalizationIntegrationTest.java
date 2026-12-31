package com.thelighthouse.server;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.WebSocket;
import java.time.Duration;
import java.util.Map;
import java.util.UUID;
import java.util.concurrent.*;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.boot.test.web.client.TestRestTemplate;
import org.springframework.boot.test.web.server.LocalServerPort;
import org.springframework.http.*;
import org.springframework.jdbc.core.JdbcTemplate;

import static org.assertj.core.api.Assertions.assertThat;

@SpringBootTest(webEnvironment = SpringBootTest.WebEnvironment.RANDOM_PORT)
class BackendFinalizationIntegrationTest {
    @Autowired TestRestTemplate http;
    @Autowired JdbcTemplate db;
    @Autowired ObjectMapper json;
    @LocalServerPort int port;

    @Test void failedAttemptKeepsLastMistakeWithoutAwardingARank() throws InterruptedException {
        String player=account();
        var post=HttpMethod.POST;
        String code=call("/v2/rooms",post,player,Map.of("kind","public","game","power-rush","difficulty",0))
            .getBody().path("code").asText();
        String path="/v2/rooms/"+code;
        call(path,post,player,Map.of("action","ready","requestId",UUID.randomUUID()));
        var start=call(path,post,player,Map.of("action","start","requestId",UUID.randomUUID())).getBody();
        assertThat(start.path("phase").asText()).isEqualTo("countdown");
        Thread.sleep(Math.max(1,start.path("start").asLong()-System.currentTimeMillis()+30));
        call(path,post,player,Map.of("action","progress","requestId",UUID.randomUUID(),"mistakes",7,"score",42));
        var failure=Map.of("action","fail","requestId",UUID.randomUUID(),"mistakes",8,"assisted",true);
        for(int i=0;i<2;i++){
            var room=call(path,post,player,failure).getBody();
            assertThat(room.path("phase").asText()).isEqualTo("finished");
            assertThat(room.path("entries").get(0).path("mistakes").asInt()).isEqualTo(8);
        }
        assertThat(db.queryForObject("select count(*) from race_attempts where source_id=? and outcome='failed' and assisted and mistakes=8 and place is null",Integer.class,code)).isOne();
        assertThat(db.queryForObject("select count(*) from coast_results where source_id=?",Integer.class,code)).isZero();
    }

    @Test void privateChallengeRequiresReadyMembersAndTransfersHost(){
        var owner=account();
        var guest=account();
        var post=HttpMethod.POST;
        var room=call("/v2/rooms",post,owner,Map.of("kind","private","game","power-rush","difficulty",2)).getBody();
        var path="/v2/rooms/"+room.path("code").asText();
        java.util.function.Function<String,Map<String,Object>> command=action->Map.of("action",action,"requestId",UUID.randomUUID());
        assertThat(call(path,post,owner,command.apply("start")).getStatusCode()).isEqualTo(HttpStatus.FORBIDDEN);
        var joined=call(path,post,guest,command.apply("join")).getBody();
        assertThat(joined.path("entries").size()).isEqualTo(2);
        assertThat(joined.path("difficulty").asInt()).isEqualTo(2);
        call(path,post,owner,command.apply("ready"));
        assertThat(call(path,post,guest,command.apply("ready")).getBody().path("phase").asText()).isEqualTo("ready");
        assertThat(call(path,post,guest,command.apply("start")).getStatusCode()).isEqualTo(HttpStatus.FORBIDDEN);
        call(path,post,owner,command.apply("leave"));
        var remaining=call(path,HttpMethod.GET,guest,null).getBody();
        assertThat(remaining.path("phase").asText()).isEqualTo("lobby");
        assertThat(remaining.path("owner").asText()).isNotEqualTo(room.path("owner").asText());
        assertThat(call(path,post,guest,command.apply("close")).getBody().path("phase").asText()).isEqualTo("cancelled");
    }

    @Test void watchApprovalAndCommandReplay() {
        String owner = account(), candidate = account(), outsider = account();
        var post = HttpMethod.POST;
        String path = "/v2/rooms/" + call("/v2/rooms", post, owner, Map.of("kind","companion")).getBody().path("code").asText();
        assertThat(path.substring(path.lastIndexOf('/')+1)).matches("[A-F0-9]{6}");
        var join = Map.of("action","join","requestId",UUID.randomUUID());
        assertThat(call(path,post,candidate,join).getBody().has("messages")).isFalse();
        assertThat(call(path,HttpMethod.GET,outsider,null).getStatusCode()).isEqualTo(HttpStatus.FORBIDDEN);
        var pending = call(path,HttpMethod.GET,owner,null).getBody().path("pending").asText();
        var approve = Map.of("action","approve","target",pending,"requestId",UUID.randomUUID());
        assertThat(call(path,post,candidate,approve).getStatusCode()).isEqualTo(HttpStatus.FORBIDDEN);
        assertThat(call(path,post,owner,approve).getBody().path("operator").asText()).isEqualTo(pending);
        var radio = Map.of("action","radio","text","Stand by","requestId",UUID.randomUUID());
        call(path,post,candidate,radio);
        assertThat(call(path,post,candidate,radio).getBody().path("messages").size()).isOne();
        assertThat(call(path,post,owner,Map.of("action","sos","target","Low health","requestId",UUID.randomUUID())).getStatusCode()).isEqualTo(HttpStatus.FORBIDDEN);
        assertThat(call(path,post,candidate,Map.of("action","depart","requestId",UUID.randomUUID())).getStatusCode()).isEqualTo(HttpStatus.OK);
        assertThat(call(path,HttpMethod.GET,candidate,null).getStatusCode()).isEqualTo(HttpStatus.FORBIDDEN);
    }

    @Test void campaignEditionAndRetryRemainBoundToRun() {
        var owner=account();
        assertThat(call("/runs/start?difficulty=1&edition=3.0",HttpMethod.POST,owner,null).getStatusCode())
            .isEqualTo(HttpStatus.BAD_REQUEST);
        for(String edition:java.util.List.of("2.1","2.2","2.3")){
            String path="/v2/runs/"+call("/runs/start?difficulty=1&edition="+edition,HttpMethod.POST,owner,null)
                .getBody().path("id").asText();
            for(int retry:new int[]{1,1,0})
                call(path,HttpMethod.POST,owner,Map.of("beat","A1-B01","retries",retry,"deaths",1));
            var saved=call(path,HttpMethod.GET,owner,null).getBody();
            assertThat(saved.path("retries").asInt()).isOne();
            assertThat(saved.path("beats").asInt()).isOne();
        }
    }

    @Test void rankedBeatSequenceCannotSkipOrDoubleCount() {
        String owner=account();
        var post=HttpMethod.POST;
        String path="/v2/runs/"+call("/runs/start?difficulty=1",post,owner,null).getBody().path("id").asText();
        assertThat(call(path,post,owner,Map.of("beat","A1-B06")).getStatusCode()).isEqualTo(HttpStatus.BAD_REQUEST);
        assertThat(call(path,HttpMethod.GET,account(),null).getStatusCode()).isEqualTo(HttpStatus.NOT_FOUND);
        assertThat(call(path,HttpMethod.GET,owner,null).getBody().path("difficulty").asInt()).isOne();
        assertThat(call(path.replace("/v2","")+"/end",post,owner,Map.of("outcome","completed","durationSeconds",1)).getStatusCode()).isEqualTo(HttpStatus.BAD_REQUEST);
        for(int i=0;i<2;i++)
            assertThat(call(path,post,owner,Map.of("beat","A1-B01")).getBody().path("beats").asInt()).isOne();
    }

    @Test void concurrentRunCompletionHasOneOwnerAndOneOutcome() throws Exception {
        String owner = account(), other = account();
        String id = call("/runs/start", HttpMethod.POST, owner, null).getBody().path("id").asText();
        String path = "/runs/" + id + "/end";
        var result = Map.of("outcome", "completed", "deaths", 1, "durationSeconds", 120);
        assertThat(call(path, HttpMethod.POST, other, result).getStatusCode()).isEqualTo(HttpStatus.NOT_FOUND);
        var start = new CyclicBarrier(2);
        try (var pool = Executors.newFixedThreadPool(2)) {
            Callable<HttpStatusCode> finish = () -> {
                start.await(5, TimeUnit.SECONDS);
                return call(path, HttpMethod.POST, owner, result).getStatusCode();
            };
            var a = pool.submit(finish);
            var b = pool.submit(finish);
            assertThat(java.util.List.of(a.get(15, TimeUnit.SECONDS), b.get(15, TimeUnit.SECONDS)))
                .containsExactlyInAnyOrder(HttpStatus.OK, HttpStatus.CONFLICT);
        }
        assertThat(call("/runs", HttpMethod.GET, owner, null).getBody().get(0).path("deaths").asInt()).isOne();
    }

    @Test void checkpointEnvelopeMatchesPlayerSlotAndMission() throws Exception {
        String name = "qa-" + UUID.randomUUID();
        String token = call("/auth/register", HttpMethod.POST, null, Map.of("username", name,
            "password", "integration-password")).getBody().path("token").asText();
        var digest = java.security.MessageDigest.getInstance("SHA-256");
        String profile = "user-" + java.util.HexFormat.of().withUpperCase().formatHex(
            digest.digest(name.getBytes(java.nio.charset.StandardCharsets.UTF_8))) + "-";
        String payload = """
            {"values":[],"mission":{"schema":1,"captureVersion":2,"slot":2,"profile":"%s",
            "act":"Act1","id":"start","items":["torch"],"flags":[],"pages":[]}}
            """.formatted(profile);
        var body = new java.util.HashMap<>(save("start", 0));
        body.put("flagsJson", payload);
        assertThat(call("/save?slot=2", HttpMethod.PUT, token, body).getStatusCode()).isEqualTo(HttpStatus.OK);
        assertThat(call("/save?slot=1", HttpMethod.PUT, token, body).getStatusCode()).isEqualTo(HttpStatus.BAD_REQUEST);
        assertThat(call("/save?slot=2", HttpMethod.PUT, account(), body).getStatusCode()).isEqualTo(HttpStatus.BAD_REQUEST);
        body.put("version", 1);
        for (String value : java.util.List.of("start", "Act1", "torch")) {
            body.put("flagsJson", payload.replace(value, "wrong"));
            assertThat(call("/save?slot=2", HttpMethod.PUT, token, body).getStatusCode()).isEqualTo(HttpStatus.BAD_REQUEST);
        }
        assertThat(call("/save?slot=2", HttpMethod.GET, token, null).getBody().path("version").asInt()).isOne();
    }

    @Test void simultaneousSavesSerializeByRevisionAndRemainPrivate() throws Exception {
        String account = account(), other = account();
        assertThat(call("/save?slot=2", HttpMethod.PUT, account, save("start", 0)).getStatusCode()).isEqualTo(HttpStatus.OK);
        var barrier = new CyclicBarrier(2);
        try (var pool = Executors.newFixedThreadPool(2)) {
            var left = pool.submit(() -> { barrier.await(5, TimeUnit.SECONDS); return call("/save?slot=2", HttpMethod.PUT, account, save("dock", 1)); });
            var right = pool.submit(() -> { barrier.await(5, TimeUnit.SECONDS); return call("/save?slot=2", HttpMethod.PUT, account, save("radio", 1)); });
            assertThat(java.util.List.of(left.get(15, TimeUnit.SECONDS).getStatusCode(), right.get(15, TimeUnit.SECONDS).getStatusCode()))
                .containsExactlyInAnyOrder(HttpStatus.OK, HttpStatus.CONFLICT);
        }
        assertThat(call("/save?slot=2", HttpMethod.GET, other, null).getStatusCode()).isEqualTo(HttpStatus.NOT_FOUND);
        assertThat(call("/save", HttpMethod.GET, account, null).getStatusCode()).isEqualTo(HttpStatus.NOT_FOUND);
        var malformed = new java.util.HashMap<>(save("corrupt", 2));
        malformed.put("flagsJson", "{broken");
        assertThat(call("/save?slot=2", HttpMethod.PUT, account, malformed).getStatusCode()).isEqualTo(HttpStatus.BAD_REQUEST);
        assertThat(call("/save?slot=2", HttpMethod.GET, account, null).getBody().path("version").asInt()).isEqualTo(2);
        assertThat(call("/save?slot=2", HttpMethod.PUT, account, "x".repeat(790_000)).getStatusCode())
            .isEqualTo(HttpStatus.PAYLOAD_TOO_LARGE);
    }

    @Test void independentSocketsPersistEventsAndLogoutRevokesOneSession() throws Exception {
        String a = account(), b = account();
        String ownerA = call("/auth/me", HttpMethod.GET, a, null).getBody().path("username").asText();
        String ownerB = call("/auth/me", HttpMethod.GET, b, null).getBody().path("username").asText();
        var listenerA = new SocketProbe();
        var listenerB = new SocketProbe();
        var client = HttpClient.newHttpClient();
        var futureA = connect(client, a, listenerA);
        var futureB = connect(client, b, listenerB);
        var socketA = futureA.get(8, TimeUnit.SECONDS);
        var socketB = futureB.get(8, TimeUnit.SECONDS);
        try {
            var event = "{\"type\":\"CHECKPOINT\",\"seq\":1,\"payload\":{\"act\":\"Act3\",\"checkpoint\":\"A3-B02\"}}";
            CompletableFuture.allOf(socketA.sendText(event, true), socketB.sendText(event, true)).get(5, TimeUnit.SECONDS);
            socketA.sendText(event, true).get(5, TimeUnit.SECONDS);
            socketA.sendText("{\"type\":\"CHECKPOINT\",\"seq\":2,\"payload\":{\"act\":\"Act8\"}}", true).get(5, TimeUnit.SECONDS);
            assertThat(listenerB.await("CHECKPOINT_SAVED").path("payload").path("checkpoint").asText()).isEqualTo("A3-B02");
            assertThat(listenerA.await("CHECKPOINT_SAVED").path("payload").path("checkpoint").asText()).isEqualTo("A3-B02");
            assertThat(listenerA.await("STORM_STATE").path("payload").path("intensity").asDouble()).isBetween(0d, 1d);
            waitForRows(ownerA, ownerB);
            assertThat(call("/auth/logout", HttpMethod.POST, a, null).getStatusCode()).isEqualTo(HttpStatus.NO_CONTENT);
            listenerA.closed.get(6, TimeUnit.SECONDS);
            assertThat(call("/save", HttpMethod.GET, a, null).getStatusCode()).isEqualTo(HttpStatus.UNAUTHORIZED);
            assertThat(call("/auth/me", HttpMethod.GET, b, null).getStatusCode()).isEqualTo(HttpStatus.OK);
            assertThat(call("/telemetry", HttpMethod.POST, b, Map.of("type", "DEATH", "payload", Map.of())).getStatusCode())
                .isEqualTo(HttpStatus.ACCEPTED);
            assertThat(call("/runs", HttpMethod.GET, b, null).getBody().isArray()).isTrue();
        } finally {
            socketA.abort();
            socketB.abort();
        }
    }

    @Test void miniGameReceiptsAndDeduplicationAcrossAccountsAndSockets() throws Exception {
        String a = account(), b = account();
        String eventId = UUID.randomUUID().toString();
        String sessionId = UUID.randomUUID().toString();
        var payload = new java.util.HashMap<String, Object>(Map.of("eventId", eventId, "sessionId", sessionId,
            "gameId", "circuit-runner", "mode", "showcase", "outcome", "completed", "attempt", 1,
            "score", 3, "durationSeconds", 13.8));
        String packet = json.writeValueAsString(Map.of("type", "MINI_GAME", "seq", 1, "payload", payload));
        var client = HttpClient.newHttpClient();
        var first = new SocketProbe();
        var other = new SocketProbe();
        var socketA = connect(client, a, first).get(8, TimeUnit.SECONDS);
        var socketB = connect(client, b, other).get(8, TimeUnit.SECONDS);
        try {
            CompletableFuture.allOf(socketA.sendText(packet, true), socketB.sendText(packet, true)).get(5, TimeUnit.SECONDS);
            assertThat(first.await("MINI_GAME_RECEIPT").path("payload").path("status").asText()).isEqualTo("queued");
            assertThat(other.await("MINI_GAME_RECEIPT").path("payload").path("eventId").asText()).isEqualTo(eventId);
            var retry = new SocketProbe();
            var restored = connect(client, a, retry).get(8, TimeUnit.SECONDS);
            try {
                restored.sendText(packet, true).get(5, TimeUnit.SECONDS);
                assertThat(retry.await("MINI_GAME_RECEIPT").path("payload").path("status").asText()).isEqualTo("queued");
            } finally { restored.abort(); }
            var event = Map.of("type", "MINI_GAME", "payload", payload);
            assertThat(call("/telemetry", HttpMethod.POST, a, event).getStatusCode()).isEqualTo(HttpStatus.ACCEPTED);
            payload.put("gameId", "unauthored");
            assertThat(call("/telemetry", HttpMethod.POST, a, event).getStatusCode()).isEqualTo(HttpStatus.BAD_REQUEST);
            var id = UUID.fromString(eventId);
            long deadline = System.nanoTime() + TimeUnit.SECONDS.toNanos(10);
            int count;
            do {
                count = db.queryForObject("select count(*) from telemetry_events where event_id = ?", Integer.class, id);
                if (count >= 2) break;
                Thread.sleep(75);
            } while (System.nanoTime() < deadline);
            assertThat(count).isEqualTo(2);
            assertThat(db.queryForObject("select count(distinct player_id) from telemetry_events where event_id = ?",
                Integer.class, id)).isEqualTo(2);
            System.out.println("MINI_GAME: two authenticated accounts committed one row each; reconnect reuse acknowledged");
        } finally {
            socketA.abort();
            socketB.abort();
        }
    }

    @Test void registrationErrorsAndAdminIsolation() {
        String username = "test-" + UUID.randomUUID();
        var credentials = Map.of("username", username, "password", "integration-password");
        var registered = call("/auth/register", HttpMethod.POST, null, credentials);
        assertThat(registered.getStatusCode()).isEqualTo(HttpStatus.CREATED);
        assertThat(call("/auth/register", HttpMethod.POST, null, credentials).getStatusCode()).isEqualTo(HttpStatus.CONFLICT);
        assertThat(call("/auth/login", HttpMethod.POST, null, Map.of("username", username, "password", "wrong-password")).getStatusCode())
            .isEqualTo(HttpStatus.UNAUTHORIZED);
        assertThat(call("/auth/me", HttpMethod.GET, "invalid-token", null).getStatusCode()).isEqualTo(HttpStatus.UNAUTHORIZED);
        assertThat(call("/admin/stats", HttpMethod.GET, registered.getBody().path("token").asText(), null).getStatusCode())
            .isEqualTo(HttpStatus.FORBIDDEN);
    }

    @Test void nightSurvivesADroppedSocketAndTheHornReachesOnlyItsKeeper() throws Exception {
        String keeper=account(), helper=account(), stranger=account();
        var post=HttpMethod.POST;
        String run=call("/runs/start?difficulty=1",post,keeper,null).getBody().path("id").asText();
        String path="/v2/rooms/"+call("/v2/rooms",post,keeper,Map.of("kind","companion")).getBody().path("code").asText();
        java.util.function.Supplier<String> id=()->UUID.randomUUID().toString();
        String name=call(path,post,helper,Map.of("action","join","requestId",id.get())).getBody().path("pending").asText();
        if(name.isEmpty())name=call(path,HttpMethod.GET,keeper,null).getBody().path("pending").asText();
        call(path,post,keeper,Map.of("action","approve","target",name,"requestId",id.get()));
        var client=HttpClient.newHttpClient();
        String context="{\"type\":\"SESSION_CONTEXT\",\"seq\":1,\"payload\":{\"act\":\"Act3\",\"checkpoint\":\"A3-B02\",\"runId\":\""+run+"\"}}";
        var other=new SocketProbe();
        var otherSocket=connect(client,stranger,other).get(8,TimeUnit.SECONDS);
        var first=new SocketProbe();
        var socket=connect(client,keeper,first).get(8,TimeUnit.SECONDS);
        WebSocket back=null;
        try{
            socket.sendText(context,true).get(5,TimeUnit.SECONDS);
            socket.sendText("{\"type\":\"DEATH\",\"seq\":2,\"payload\":{}}",true).get(5,TimeUnit.SECONDS);
            assertThat(first.await("PRESSURE_DELTA").path("payload").path("hearing").asDouble()).isBetween(.5,1.4);
            socket.sendText("{\"type\":\"LAST_WORDS\",\"seq\":3,\"payload\":{\"phrase\":1}}",true).get(5,TimeUnit.SECONDS);
            assertThat(other.await("LAST_WORDS").path("payload").path("text").asText()).isEqualTo("Keep the lamp lit.");
            socket.abort();
            var second=new SocketProbe();
            back=connect(client,keeper,second).get(8,TimeUnit.SECONDS);
            back.sendText(context,true).get(5,TimeUnit.SECONDS);
            second.await("PRESSURE_DELTA");
            assertThat(call("/v2/night",HttpMethod.GET,keeper,null).getBody().path("deaths").asInt()).isOne();
            assertThat(call(path+"/night",HttpMethod.GET,helper,null).getBody().path("run").asText()).isEqualTo(run);
            assertThat(call(path+"/night",HttpMethod.GET,stranger,null).getStatusCode()).isEqualTo(HttpStatus.FORBIDDEN);
            var vitals=new java.util.HashMap<String,Object>(Map.of("health",80,"stamina",80,"fuel",50,"charge",50,"noise",3,
                "act","Act3","generator","Flooded","device","","mission","Hold","location","Courtyard"));
            vitals.putAll(Map.of("floor",0,"x",512,"y",300,"heading",90,"danger",2,"drowned",3));
            var sent=call(path,post,keeper,Map.of("action","telemetry","requestId",id.get(),"vitals",vitals)).getBody();
            assertThat(sent.path("vitals").path("x").asInt()).isEqualTo(512);
            assertThat(call(path,post,keeper,Map.of("action","horn","requestId",id.get())).getStatusCode()).isEqualTo(HttpStatus.FORBIDDEN);
            var horn=Map.of("action","horn","requestId",id.get());
            assertThat(call(path,post,helper,horn).getBody().path("horns").asInt()).isOne();
            assertThat(call(path,post,helper,horn).getBody().path("horns").asInt()).isOne();
            assertThat(second.await("FOGHORN").path("payload").path("left").asInt()).isOne();
            assertThat(call(path,post,helper,Map.of("action","horn","requestId",id.get())).getStatusCode()).isEqualTo(HttpStatus.BAD_REQUEST);
            assertThat(other.frames).noneMatch(f->f.contains("FOGHORN"));
            long end=System.nanoTime()+TimeUnit.SECONDS.toNanos(12);
            while(db.queryForObject("select count(*) from night_reports where run_id=?",Integer.class,UUID.fromString(run))==0 && System.nanoTime()<end)Thread.sleep(100);
            assertThat(db.queryForObject("select report from night_reports where run_id=?",String.class,UUID.fromString(run))).contains("\"deaths\":1");
        }finally{socket.abort();otherSocket.abort();if(back!=null)back.abort();}
    }

    void waitForRows(String a, String b) throws InterruptedException {
        long deadline = System.nanoTime() + TimeUnit.SECONDS.toNanos(7);
        int first, second;
        do {
            first = checkpoints(a);
            second = checkpoints(b);
            if (first == 1 && second == 1) break;
            Thread.sleep(25);
        } while (System.nanoTime() < deadline);
        assertThat(first).isEqualTo(1);
        assertThat(second).isEqualTo(1);
        System.out.printf("Telemetry isolation matched one committed checkpoint for each of two socket sessions (%s)%n",
            db.getDataSource() == null ? "unknown DB" : db.getDataSource().getClass().getSimpleName());
    }

    int checkpoints(String username) {
        return db.queryForObject("""
            select count(*) from telemetry_events t join players p on p.id=t.player_id
            where p.username=? and t.type='CHECKPOINT'
            """, Integer.class, username);
    }

    CompletableFuture<WebSocket> connect(HttpClient client, String token, SocketProbe listener) {
        return client.newWebSocketBuilder().header("Authorization", "Bearer " + token)
            .connectTimeout(Duration.ofSeconds(5)).buildAsync(URI.create("ws://127.0.0.1:" + port + "/ws"), listener);
    }

    String account() {
        return call("/auth/register", HttpMethod.POST, null, Map.of("username", "qa-" + UUID.randomUUID(),
            "password", "integration-password")).getBody().path("token").asText();
    }

    ResponseEntity<JsonNode> call(String path, HttpMethod method, String token, Object body) {
        var headers = new HttpHeaders();
        headers.setContentType(MediaType.APPLICATION_JSON);
        if (token != null) headers.setBearerAuth(token);
        return http.exchange(path, method, new HttpEntity<>(body, headers), JsonNode.class);
    }

    Map<String, Object> save(String checkpoint, int version) {
        return Map.of("act", "Act1", "checkpoint", checkpoint, "itemsJson", "{\"values\":[\"torch\"]}",
            "pagesJson", "{\"values\":[]}", "flagsJson", "{\"values\":[]}", "optionsJson", "{}", "version", version);
    }

    final class SocketProbe implements WebSocket.Listener {
        final CompletableFuture<Integer> closed = new CompletableFuture<>();
        final BlockingQueue<String> frames = new ArrayBlockingQueue<>(64);
        final StringBuilder current = new StringBuilder();
        @Override public void onOpen(WebSocket socket) { socket.request(1); }
        @Override public CompletionStage<?> onText(WebSocket socket, CharSequence data, boolean last) {
            current.append(data);
            if (last) { frames.offer(current.toString()); current.setLength(0); }
            socket.request(1);
            return null;
        }
        @Override public CompletionStage<?> onClose(WebSocket socket, int status, String reason) {
            closed.complete(status); return null;
        }
        JsonNode await(String type) throws Exception {
            long deadline = System.nanoTime() + TimeUnit.SECONDS.toNanos(8);
            while (System.nanoTime() < deadline) {
                String frame = frames.poll(500, TimeUnit.MILLISECONDS);
                if (frame != null) {
                    var value = json.readTree(frame);
                    if (type.equals(value.path("type").asText())) return value;
                }
            }
            throw new AssertionError("Missing socket message " + type);
        }
    }
}
