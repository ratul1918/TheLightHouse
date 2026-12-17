package com.thelighthouse.server.connected;
import jakarta.annotation.PreDestroy;
import java.util.concurrent.*;
import org.springframework.stereotype.Component;

@Component
public class RoomClock {
    private final Rooms rooms;
    private final ThreadPoolExecutor worker=new ThreadPoolExecutor(1,1,0,TimeUnit.SECONDS,
        new ArrayBlockingQueue<>(1),Thread.ofPlatform().name("coast-deadlines").factory(),new ThreadPoolExecutor.DiscardPolicy());
    public RoomClock(Rooms rooms){this.rooms=rooms;}
    public void tick(){worker.execute(()->{
        try{rooms.sweep();}
        catch(RuntimeException e){org.slf4j.LoggerFactory.getLogger(RoomClock.class).warn("Deadline retry on next tick",e);}
    });}
    @PreDestroy void stop(){worker.shutdownNow();}
}
