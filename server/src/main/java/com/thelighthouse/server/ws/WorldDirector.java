package com.thelighthouse.server.ws;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ObjectNode;
import com.thelighthouse.server.night.*;
import java.util.*;

/** Reads one keeper's night and decides how hard the island leans on them. */
final class WorldDirector {
    private static final double MERCY=45, FRESH=8;
    private final ObjectMapper json;
    private final double stormRate, actRateStep, sendInterval, radioInterval;
    private final Night.Rules rules;
    private Night night=new Night("",null);
    private double sendTimer, radioTimer, clock;
    private boolean loud, hid, wasDark;
    private String moment;
    private double momentAt;

    double pressure(){return night.pressure();}
    String act(){return night.act();}

    WorldDirector(ObjectMapper json, double stormRate, double actRateStep, double pressureMin, double pressureMax,
                  double hideThreshold, double weakLampThreshold, double pressureStep, double deathRelaxation,
                  double sendInterval, double radioInterval) {
        this.json=json;this.stormRate=stormRate;this.actRateStep=actRateStep;
        this.sendInterval=sendInterval;this.radioInterval=radioInterval;
        rules=new Night.Rules(pressureMin,pressureMax,hideThreshold,weakLampThreshold,pressureStep,deathRelaxation);
        // The first thing worth saying need not wait out a full silence.
        radioTimer=radioInterval*.6;
    }
    void follow(Night next){if(next!=null)night=next;}

    void tick(GameSession session, double seconds) {
        clock+=seconds;sendTimer+=seconds;radioTimer+=seconds;
        var mood=night.tick(seconds,rules);
        if(mood.heat()>.55 && !loud){loud=true;note("loud");}
        else if(mood.heat()<.3)loud=false;
        if(mood.hideNow()>=12 && !hid){hid=true;note("hiding");}
        else if(mood.hideNow()==0)hid=false;
        if(mood.darkNow()>5)wasDark=true;
        if(session==null)return;
        if(sendTimer>=sendInterval){sendTimer=0;emitState(session,mood);}
        speak(session);
    }
    private void note(String what){
        // A death or a dead lamp matters more than whatever was about to be said.
        if(moment!=null && clock-momentAt<FRESH && weight(moment)>weight(what))return;
        moment=what;momentAt=clock;
    }
    private static int weight(String what){return switch(what){case "death"->3;case "lamp-out","lamp-back"->2;default->1;};}
    private void speak(GameSession session){
        if(moment!=null && clock-momentAt>FRESH*(moment.equals("death")?3:1))moment=null;
        if(moment==null||radioTimer<radioInterval)return;
        var line=Dispatches.next(night,moment);
        moment=null;
        if(line.isEmpty())return;
        radioTimer=0;
        session.emit("RADIO_MESSAGE",node().put("id",line.get().id()).put("text",line.get().text()));
    }

    void handle(GameSession session, SocketEnvelope message) {
        if (message == null || message.type() == null || message.payload() == null) return;
        var p=message.payload();
        switch (message.type()) {
            case "NOISE_EMITTED" -> { if(number(p,"loudness",0,100))night.noise(p.get("loudness").doubleValue()); }
            case "PLAYER_HID" -> { if(p.path("hiding").isBoolean())night.hide(p.get("hiding").booleanValue()); }
            case "LAMP_STATE" -> { if(text(p,"state",32) && number(p,"charge",0,1))lamp(p.get("state").textValue()); }
            case "BEAT_REACHED" -> {
                String id=p.path("id").asText();
                if(!id.matches("A[1-5]-B[0-9]{2}"))return;
                night.beat(id);
                if(session!=null)session.emit("STORY_BEAT",node().put("id",id));
            }
            case "SESSION_CONTEXT" -> night.act(p.path("act").asText("Act1"));
            case "CHECKPOINT" -> { if(text(p,"act",128) && text(p,"checkpoint",128) && session!=null)session.emit("CHECKPOINT_SAVED",node().put("checkpoint",p.get("checkpoint").textValue())); }
            case "DEATH" -> {night.died(MERCY);note("death");}
            case com.thelighthouse.server.telemetry.MiniGamePayload.TYPE -> game(p);
            case "PING" -> { if(session!=null)session.emit("PONG",p); }
            default -> { }
        }
    }
    private void lamp(String state){
        night.lamp(state);
        switch(state){
            case "Failing"->note("lamp-low");
            case "Extinguished"->note("lamp-out");
            default->{if(wasDark){wasDark=false;note("lamp-back");}}
        }
    }
    private void game(JsonNode p){
        if(!"campaign".equals(p.path("mode").asText()))return;
        String outcome=p.path("outcome").asText();
        night.game(p.path("gameId").asText(),outcome);
        if(outcome.equals("reward_committed"))note("solved");
        else if(outcome.equals("failed"))note("failed");
    }

    static boolean valid(SocketEnvelope message) {
        var payload = message.payload();
        if (message.type() == null || payload == null || !payload.isObject()) return false;
        return switch (message.type()) {
            case "NOISE_EMITTED", "NOISE_BATCH" -> number(payload, "loudness", 0, 100);
            case "PLAYER_HID" -> payload.path("hiding").isBoolean();
            case "LAMP_STATE" -> text(payload, "state", 32) && number(payload, "charge", 0, 1);
            case "BEAT_REACHED" -> payload.path("id").asText().matches("A[1-5]-B[0-9]{2}");
            case "CHECKPOINT", "SESSION_CONTEXT" -> payload.path("act").asText().matches("Act[1-5]") && text(payload, "checkpoint", 128);
            case com.thelighthouse.server.telemetry.MiniGamePayload.TYPE -> com.thelighthouse.server.telemetry.MiniGamePayload.valid(payload);
            case "LAST_WORDS" -> payload.path("phrase").isInt() && payload.path("phrase").intValue()>=0 &&
                payload.path("phrase").intValue()<Dispatches.LAST_WORDS.size();
            case "DEATH", "PING" -> true;
            default -> false;
        };
    }

    private void emitState(GameSession session,Night.Mood mood) {
        String act=night.act();
        double actIndex=act.charAt(act.length()-1)-'1';
        double intensity=Math.clamp(.5+.5*Math.sin(session.elapsedSeconds()*stormRate*(1+actIndex*actRateStep)),0,1);
        // Even the weather lets up a little after a death.
        if(mood.mercy()>0)intensity*=.7;
        session.emit("STORM_STATE",node().put("intensity",intensity).put("thunderIn",Math.max(0,1.0-intensity)));
        // Nothing hurts Daniel before the storm, so nothing is allowed to press him either.
        boolean harmless=act.compareTo("Act3")<0;
        session.emit("PRESSURE_DELTA",node().put("multiplier",harmless?1:mood.pressure())
            .put("hearing",harmless?1:mood.hearing()).put("search",harmless?1:mood.search()));
    }
    private ObjectNode node(){return json.createObjectNode();}
    private static boolean text(JsonNode n,String key,int max){return n.path(key).isTextual()&&!n.get(key).textValue().isBlank()&&n.get(key).textValue().length()<=max;}
    private static boolean number(JsonNode n,String key,double min,double max){return n.path(key).isNumber()&&n.get(key).doubleValue()>=min&&n.get(key).doubleValue()<=max;}
}
