package com.thelighthouse.server.night;

import com.fasterxml.jackson.databind.ObjectMapper;
import java.util.*;
import java.util.concurrent.*;
import org.junit.jupiter.api.Test;
import static org.assertj.core.api.Assertions.assertThat;

class NightTest {
    private static final Night.Rules RULES=new Night.Rules(.75,1.5,8,6,.03,.08);
    private final ObjectMapper json=new ObjectMapper();
    private Night night(String act){var n=new Night("keeper",UUID.randomUUID());n.act(act);return n;}

    @Test void noiseSharpensHisHearingAndQuietLetsItGo(){
        var n=night("Act3");
        double calm=n.tick(1,RULES).hearing();
        for(int i=0;i<10;i++){n.noise(30);n.noise(30);n.tick(1,RULES);}
        var loud=n.tick(1,RULES);
        assertThat(loud.hearing()).isGreaterThan(calm+.2);
        assertThat(loud.search()).isGreaterThan(1.2);
        for(int i=0;i<90;i++)n.tick(1,RULES);
        assertThat(n.tick(1,RULES).hearing()).isBetween(.87,.92);
    }
    @Test void aDeathBuysAKinderSpell(){
        var n=night("Act3");
        n.hide(true);
        for(int i=0;i<40;i++)n.tick(1,RULES);
        assertThat(n.pressure()).isEqualTo(1.5);
        n.died(45);
        for(int i=0;i<10;i++)n.tick(1,RULES);
        var mood=n.tick(1,RULES);
        assertThat(mood.pressure()).isLessThan(1);
        assertThat(mood.hearing()).isLessThan(.8);
        for(int i=0;i<60;i++)n.tick(1,RULES);
        assertThat(n.pressure()).isEqualTo(1);
    }
    @Test void noLineIsEverHeardTwice(){
        for(String act:List.of("Act3","Act5")){
            var n=night(act);
            var heard=new ArrayList<String>();
            for(int i=0;i<12;i++)Dispatches.next(n,"death").ifPresent(l->heard.add(l.id()));
            assertThat(heard).isNotEmpty().doesNotHaveDuplicates();
        }
        assertThat(Dispatches.next(night("Act1"),"loud")).isEmpty();
        var dawn=night("Act5");dawn.beat("A5-B04");
        assertThat(Dispatches.next(dawn,"loud")).isEmpty();
    }
    @Test void theHornIsRationedEvenWhenPressedFromEverywhereAtOnce() throws Exception {
        var n=night("Act3");
        var gate=new CyclicBarrier(8);
        try(var pool=Executors.newFixedThreadPool(8)){
            var calls=new ArrayList<Future<Integer>>();
            for(int i=0;i<8;i++)calls.add(pool.submit(()->{gate.await(5,TimeUnit.SECONDS);return n.horn(100000);}));
            int sounded=0;
            for(var c:calls)if(c.get(5,TimeUnit.SECONDS)>0)sounded++;
            assertThat(sounded).isOne();
        }
        assertThat(n.horn(100000+Night.HORN_REST-1)).isZero();
        assertThat(n.horn(100000+Night.HORN_REST)).isEqualTo(2);
        assertThat(n.horn(999999)).isZero();
        assertThat(n.horns()).isZero();
    }
    @Test void oneSetOfLastWordsForEachDeath(){
        var n=night("Act3");
        assertThat(n.lastWords(100000)).isFalse();
        n.died(1);
        assertThat(n.lastWords(100000)).isTrue();
        assertThat(n.lastWords(200000)).isFalse();
    }
    @Test void theRecordSurvivesARestart() throws Exception {
        var n=night("Act4");
        n.noise(12);n.hide(true);n.tick(5,RULES);n.died(5);n.horn(100000);n.game("fuel-flow","failed");n.game("fuel-flow","reward_committed");
        assertThat(Dispatches.next(n,"death")).isPresent();
        var back=Night.restore("keeper",n.run(),n.save(json),json);
        assertThat(back.report(json).without("pressure").toString()).isEqualTo(n.report(json).without("pressure").toString());
        assertThat(back.horns()).isOne();
        assertThat(back.report(json).path("games").get(0).path("solved").asBoolean()).isTrue();
    }
    @Test void soundAndTicksFromTwoThreadsLoseNothing() throws Exception {
        var n=night("Act3");
        try(var pool=Executors.newFixedThreadPool(5)){
            var jobs=new ArrayList<Future<?>>();
            for(int t=0;t<4;t++)jobs.add(pool.submit(()->{for(int i=0;i<5000;i++)n.noise(1);}));
            jobs.add(pool.submit(()->{for(int i=0;i<5000;i++)n.tick(1,RULES);}));
            for(var j:jobs)j.get(20,TimeUnit.SECONDS);
        }
        var r=n.report(json);
        assertThat(r.path("noises").asInt()).isEqualTo(20000);
        assertThat(r.path("seconds").asInt()).isEqualTo(5000);
    }
}
