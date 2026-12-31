package com.thelighthouse.server.ws;

import java.util.*;
import java.util.concurrent.*;
import java.util.concurrent.atomic.*;
import java.util.function.*;

/**
 * A few worker threads share every connected player. A player always lands on the same
 * lane, so nothing about one night is ever worked out on two threads at once. A lane that
 * is still busy skips a beat instead of piling up work behind itself.
 */
final class TickLanes<T> implements AutoCloseable {
    private static final class Lane {
        final ExecutorService thread;
        final AtomicBoolean busy=new AtomicBoolean();
        final AtomicLong handled=new AtomicLong();
        Lane(int n){thread=Executors.newSingleThreadExecutor(Thread.ofPlatform().daemon(true).name("night-lane-"+n).factory());}
    }
    private final List<Lane> lanes;
    private final Function<T,String> key;
    private final Consumer<T> work;
    private final Runnable skipped;
    private static final org.slf4j.Logger log=org.slf4j.LoggerFactory.getLogger(TickLanes.class);

    TickLanes(int count,Function<T,String> key,Consumer<T> work,Runnable skipped){
        lanes=java.util.stream.IntStream.range(0,Math.clamp(count,1,16)).mapToObj(Lane::new).toList();
        this.key=key;this.work=work;this.skipped=skipped;
    }
    /** Hands every player to a lane and returns at once. The future completes when all lanes are done. */
    CompletableFuture<Void> tick(Collection<T> players){
        var share=new ArrayList<List<T>>();
        for(int i=0;i<lanes.size();i++)share.add(new ArrayList<>());
        for(var player:players)share.get(Math.floorMod(key.apply(player).hashCode(),lanes.size())).add(player);
        var running=new ArrayList<CompletableFuture<Void>>();
        for(int i=0;i<lanes.size();i++){
            var lane=lanes.get(i);var mine=share.get(i);
            if(mine.isEmpty())continue;
            if(!lane.busy.compareAndSet(false,true)){skipped.run();continue;}
            try{running.add(CompletableFuture.runAsync(()->run(lane,mine),lane.thread));}
            catch(RejectedExecutionException closing){lane.busy.set(false);}
        }
        return CompletableFuture.allOf(running.toArray(CompletableFuture[]::new));
    }
    private void run(Lane lane,List<T> mine){
        try{
            for(var player:mine){
                // One broken session must not cost the others their turn.
                try{work.accept(player);lane.handled.incrementAndGet();}
                catch(RuntimeException error){log.warn("Player tick failed on {}",Thread.currentThread().getName(),error);}
            }
        }finally{lane.busy.set(false);}
    }
    List<Long> handled(){return lanes.stream().map(l->l.handled.get()).toList();}
    @Override public void close(){lanes.forEach(l->l.thread.shutdownNow());}
}
