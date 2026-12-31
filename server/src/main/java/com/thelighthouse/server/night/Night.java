package com.thelighthouse.server.night;

import com.fasterxml.jackson.annotation.JsonAutoDetect;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ObjectNode;
import java.util.*;

/**
 * One keeper's watch as the server knows it. It outlives the socket, so a dropped
 * connection picks the same night up again. The lane that ticks the player, the REST
 * threads and a helper's foghorn all touch it. Every method takes the monitor.
 */
public final class Night {
    public static final int HORNS=2;
    static final long HORN_REST=20000, WORDS_REST=20000;

    /** The part that survives a server restart. */
    @JsonAutoDetect(fieldVisibility=JsonAutoDetect.Visibility.ANY)
    static final class Ledger {
        String act="Act1";
        double seconds, hidden, longestHide, dark, loudest;
        int noises, hides, deaths, horns, words;
        Map<String,int[]> games=new TreeMap<>();
        Set<String> said=new LinkedHashSet<>();
        String beat="";
    }

    private final String user;
    private UUID run;
    private Ledger ledger;
    private boolean hiding, dirty;
    private double hideNow, darkNow, heat, burst, pressure=1, mercy;
    private String lamp="FuelLit";
    private long hornAt, wordsAt, touched=System.currentTimeMillis();

    public Night(String user,UUID run){this(user,run,new Ledger());}
    private Night(String user,UUID run,Ledger ledger){this.user=user;this.run=run;this.ledger=ledger;}

    static Night restore(String user,UUID run,String json,ObjectMapper mapper) throws com.fasterxml.jackson.core.JsonProcessingException {
        return new Night(user,run,mapper.readValue(json,Ledger.class));
    }
    synchronized String save(ObjectMapper mapper) throws com.fasterxml.jackson.core.JsonProcessingException {
        dirty=false;
        return mapper.writeValueAsString(ledger);
    }
    public String user(){return user;}
    public synchronized UUID run(){return run;}
    synchronized void adopt(UUID id){run=id;dirty=true;}
    synchronized boolean dirty(){return dirty && run!=null;}
    synchronized void unsaved(){dirty=true;}
    synchronized long touched(){return touched;}

    // What the game reports.
    public synchronized void act(String act){ledger.act=act;touch();}
    public synchronized String act(){return ledger.act;}
    public synchronized void beat(String id){ledger.beat=id;act("Act"+id.charAt(1));}
    public synchronized boolean dawn(){return ledger.beat.compareTo("A5-B03")>=0;}
    public synchronized boolean marta(){return ledger.act.compareTo("Act4")<0;}
    public synchronized void noise(double loudness){
        ledger.noises++;ledger.loudest=Math.max(ledger.loudest,loudness);burst+=loudness;touch();
    }
    public synchronized void hide(boolean now){
        if(now && !hiding)ledger.hides++;
        hiding=now;
        if(!now)hideNow=0;
        touch();
    }
    public synchronized void lamp(String state){lamp=state;touch();}
    public synchronized void died(double seconds){
        ledger.deaths++;mercy=seconds;heat=0;hiding=false;hideNow=0;touch();
    }
    public synchronized void game(String id,String outcome){
        int[] tally=ledger.games.computeIfAbsent(id,k->new int[2]);
        if("reward_committed".equals(outcome))tally[0]=1;
        else if("failed".equals(outcome))tally[1]++;
        touch();
    }
    private void touch(){dirty=true;touched=System.currentTimeMillis();}

    // What the director makes of it.
    public record Mood(double pressure,double hearing,double search,double heat,double hideNow,double darkNow,double mercy) {}
    public record Rules(double min,double max,double hideAfter,double darkAfter,double step,double relief) {}

    public synchronized Mood tick(double dt,Rules rules){
        // Time in the menu or in a race is not time on watch.
        if(run!=null)ledger.seconds+=dt;
        if(hiding){hideNow+=dt;ledger.hidden+=dt;ledger.longestHide=Math.max(ledger.longestHide,hideNow);}
        boolean dark="Failing".equals(lamp)||"Extinguished".equals(lamp);
        if(dark){darkNow+=dt;ledger.dark+=dt;}else darkNow=0;
        double loud=Math.min(1,burst/Math.max(dt,.1)/40);
        burst=0;
        // Noise is noticed quickly and forgotten slowly.
        heat+=(loud-heat)*Math.min(1,dt*(loud>heat?.35:.05));
        if(mercy>0){
            pressure-=rules.relief*dt;
            mercy=Math.max(0,mercy-dt);
        }
        else if(hideNow>=rules.hideAfter||darkNow>=rules.darkAfter)pressure+=rules.step*dt;
        else pressure+=Math.clamp(1-pressure,-rules.step*dt,rules.step*dt);
        pressure=Math.clamp(pressure,rules.min,rules.max);
        return mood();
    }
    public synchronized double pressure(){return pressure;}
    private Mood mood(){
        boolean spared=mercy>0;
        // A keeper who stays quiet in cover is given up sooner. A loud one is looked for longer.
        double hearing=spared?.75:.88+.42*heat;
        double search=spared?.7:hideNow>15?.75:1+.45*heat;
        return new Mood(pressure,hearing,search,heat,hideNow,darkNow,mercy);
    }

    public synchronized boolean say(String line){
        if(!ledger.said.add(line))return false;
        dirty=true;return true;
    }
    public synchronized int horns(){return HORNS-ledger.horns;}
    /** Returns the number of the call, or zero while the horn is spent or resting. */
    public synchronized int horn(long now){
        if(ledger.horns>=HORNS||now-hornAt<HORN_REST)return 0;
        hornAt=now;dirty=true;
        return ++ledger.horns;
    }
    /** One set of last words for each death. */
    public synchronized boolean lastWords(long now){
        if(ledger.words>=ledger.deaths||now-wordsAt<WORDS_REST)return false;
        ledger.words=ledger.deaths;wordsAt=now;dirty=true;return true;
    }

    public synchronized ObjectNode report(ObjectMapper json){
        var r=json.createObjectNode();
        r.put("run",run==null?null:run.toString()).put("act",ledger.act).put("beat",ledger.beat)
            .put("seconds",Math.round(ledger.seconds)).put("deaths",ledger.deaths)
            .put("noises",ledger.noises).put("loudest",Math.round(ledger.loudest*10)/10d)
            .put("hides",ledger.hides).put("hidden",Math.round(ledger.hidden)).put("longestHide",Math.round(ledger.longestHide))
            .put("dark",Math.round(ledger.dark)).put("horns",ledger.horns)
            .put("pressure",Math.round(pressure*100));
        var games=r.putArray("games");
        ledger.games.forEach((id,t)->games.addObject().put("game",id).put("solved",t[0]>0).put("failed",t[1]));
        return r;
    }
    static boolean reports(JsonNode mini){return "campaign".equals(mini.path("mode").asText());}
}
