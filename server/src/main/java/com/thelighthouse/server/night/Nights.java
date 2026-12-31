package com.thelighthouse.server.night;

import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ObjectNode;
import jakarta.annotation.PreDestroy;
import java.util.*;
import java.util.concurrent.*;
import org.springframework.http.HttpStatus;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.security.core.Authentication;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.server.ResponseStatusException;

/** Every night in progress, by keeper. One writer thread copies them to PostgreSQL. */
@RestController
public class Nights {
    private static final org.slf4j.Logger log=org.slf4j.LoggerFactory.getLogger(Nights.class);
    private static final long IDLE=6*3600000L;
    private final ConcurrentHashMap<String,Night> nights=new ConcurrentHashMap<>();
    private final JdbcTemplate db;
    private final ObjectMapper json;
    private final ThreadPoolExecutor writer=new ThreadPoolExecutor(1,1,0,TimeUnit.SECONDS,
        new ArrayBlockingQueue<>(1),Thread.ofPlatform().name("night-ledger").factory(),new ThreadPoolExecutor.DiscardPolicy());

    public Nights(JdbcTemplate db,ObjectMapper json){this.db=db;this.json=json;}

    public Night find(String user){return nights.get(user);}

    /** The same run keeps the same night, however many times the connection drops. */
    public Night open(String user,UUID run){
        return nights.compute(user,(name,current)->{
            if(current!=null && (run==null || run.equals(current.run())))return current;
            if(run!=null && !owns(user,run))return current!=null?current:new Night(user,null);
            if(run!=null){
                var stored=load(user,run);
                if(stored!=null)return stored;
                // The run number arrives a moment after the first steps of a new game.
                if(current!=null && current.run()==null){current.adopt(run);return current;}
            }
            return new Night(user,run);
        });
    }
    private boolean owns(String user,UUID run){
        return db.queryForObject("select count(*) from runs r join players p on p.id=r.player_id where r.id=? and p.username=?",Integer.class,run,user)>0;
    }
    private Night load(String user,UUID run){
        var rows=db.queryForList("select report from night_reports where run_id=?",String.class,run);
        if(rows.isEmpty())return null;
        try{return Night.restore(user,run,rows.getFirst(),json);}
        catch(com.fasterxml.jackson.core.JsonProcessingException damaged){
            log.warn("Night {} could not be read, starting its record again",run);return null;
        }
    }

    @Scheduled(fixedDelayString="${app.night.save-ms:5000}")
    void flush(){writer.execute(this::saveAll);}
    void saveAll(){
        long now=System.currentTimeMillis();
        for(var night:nights.values()){
            try{if(night.dirty())save(night);}
            catch(RuntimeException | com.fasterxml.jackson.core.JsonProcessingException failed){
                night.unsaved();log.warn("Night not saved, trying again shortly: {}",failed.getClass().getSimpleName());continue;
            }
            if(now-night.touched()>IDLE)nights.remove(night.user(),night);
        }
    }
    private void save(Night night) throws com.fasterxml.jackson.core.JsonProcessingException {
        String report=night.save(json);
        long now=System.currentTimeMillis();
        if(db.update("update night_reports set report=?,updated=? where run_id=?",report,now,night.run())==0)
            db.update("insert into night_reports(run_id,player_id,report,updated) select ?,id,?,? from players where username=?",
                night.run(),report,now,night.user());
    }
    @PreDestroy void stop() throws InterruptedException {
        writer.shutdown();
        writer.awaitTermination(4,TimeUnit.SECONDS);
        saveAll();
    }

    public Optional<ObjectNode> report(String user){
        var night=nights.get(user);
        if(night==null){
            var last=db.queryForList("select n.run_id from night_reports n join players p on p.id=n.player_id where p.username=? order by n.updated desc limit 1",UUID.class,user);
            if(!last.isEmpty())night=load(user,last.getFirst());
        }
        return Optional.ofNullable(night).map(n->n.report(json));
    }
    @GetMapping("/v2/night") public ObjectNode mine(Authentication auth){
        return report(auth.getName()).orElseThrow(()->new ResponseStatusException(HttpStatus.NOT_FOUND,"No night on record"));
    }
}
