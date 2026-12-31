package com.thelighthouse.server.ws;

import java.util.*;
import java.util.concurrent.*;
import java.util.concurrent.atomic.*;
import org.junit.jupiter.api.Test;
import static org.assertj.core.api.Assertions.assertThat;

class TickLanesTest {
    private static final class Keeper {
        final String name;
        final AtomicInteger inside=new AtomicInteger();
        final Set<String> threads=ConcurrentHashMap.newKeySet();
        int turns; // deliberately unguarded: only correct if one thread at a time touches it
        Keeper(int n){name="keeper-"+n;}
    }

    @Test void manyPlayersShareFourThreadsWithoutEverOverlapping() throws Exception {
        var players=java.util.stream.IntStream.range(0,240).mapToObj(Keeper::new).toList();
        var overlaps=new AtomicInteger();
        try(var lanes=new TickLanes<Keeper>(4,k->k.name,k->{
            if(k.inside.incrementAndGet()!=1)overlaps.incrementAndGet();
            k.threads.add(Thread.currentThread().getName());
            k.turns++;
            Thread.onSpinWait();
            k.inside.decrementAndGet();
        },()->{})){
            for(int round=0;round<200;round++)lanes.tick(players).get(10,TimeUnit.SECONDS);
            assertThat(overlaps).hasValue(0);
            assertThat(players).allMatch(k->k.turns==200).allMatch(k->k.threads.size()==1);
            assertThat(players.stream().flatMap(k->k.threads.stream()).distinct()).hasSize(4);
            assertThat(lanes.handled().stream().mapToLong(Long::longValue).sum()).isEqualTo(240*200);
            System.out.println("Night lanes served "+lanes.handled()+" player turns");
        }
    }

    @Test void aStuckLaneSkipsItsTurnAndTheOthersCarryOn() throws Exception {
        var release=new CountDownLatch(1);
        var skipped=new AtomicInteger();
        var served=new ConcurrentHashMap<String,Integer>();
        String stuck="a", free=java.util.stream.Stream.of("b","c","d","e").filter(k->Math.floorMod(k.hashCode(),4)!=Math.floorMod("a".hashCode(),4)).findFirst().orElseThrow();
        try(var lanes=new TickLanes<String>(4,k->k,k->{
            if(k.equals(stuck)){
                try{release.await(8,TimeUnit.SECONDS);}catch(InterruptedException e){Thread.currentThread().interrupt();}
            }
            served.merge(k,1,Integer::sum);
        },skipped::incrementAndGet)){
            var first=lanes.tick(List.of(stuck));
            for(int i=0;i<3;i++)lanes.tick(List.of(stuck,free)).get(5,TimeUnit.SECONDS);
            assertThat(skipped).hasValue(3);
            assertThat(served.get(free)).isEqualTo(3);
            assertThat(served).doesNotContainKey(stuck);
            release.countDown();
            first.get(5,TimeUnit.SECONDS);
            assertThat(served.get(stuck)).isEqualTo(1);
        }
    }

    @Test void oneBrokenPlayerDoesNotCostTheRestTheirTurn() throws Exception {
        var served=ConcurrentHashMap.<String>newKeySet();
        try(var lanes=new TickLanes<String>(1,k->k,k->{
            if(k.equals("bad"))throw new IllegalStateException("broken on purpose");
            served.add(k);
        },()->{})){
            lanes.tick(List.of("one","bad","two")).get(5,TimeUnit.SECONDS);
            assertThat(served).containsExactlyInAnyOrder("one","two");
        }
    }
}
