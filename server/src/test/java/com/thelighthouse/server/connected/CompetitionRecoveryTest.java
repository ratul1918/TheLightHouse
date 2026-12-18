package com.thelighthouse.server.connected;

import com.fasterxml.jackson.databind.ObjectMapper;
import java.util.UUID;
import java.util.concurrent.*;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.server.ResponseStatusException;
import static org.assertj.core.api.Assertions.*;

@SpringBootTest(webEnvironment=SpringBootTest.WebEnvironment.RANDOM_PORT)
class CompetitionRecoveryTest {
    @Autowired JdbcTemplate db;
    @Autowired Rooms rooms;
    @Autowired ObjectMapper json;
    @Autowired Competitions games;

    @Test void simultaneousDailyReadsAgree() throws Exception {
        try(var pool=Executors.newFixedThreadPool(6)){
            var tasks=java.util.stream.IntStream.range(0,12)
                .mapToObj(i->pool.submit(()->new Competitions(db,8).daily())).toList();
            var expected=games.daily();
            for(var task:tasks)assertThat(task.get(5,TimeUnit.SECONDS)).isEqualTo(expected);
            assertThat(db.queryForObject("select count(*) from daily_competitions where day_id=?",
                Integer.class,expected.day())).isOne();
        }
    }

    @Test void timedFinishCountsLastSampleAndStopsAtDeadline(){
        var r=new Rooms.Room();
        r.kind="private";
        games.configure(r,"power-rush",1);
        r.start=5000;r.end=r.start+r.seconds*1000;
        var e=new Rooms.Entry("keeper");
        for(r.now=r.start;r.now<r.end;r.now+=1000)
            games.progress(r,e,80,false,0);
        r.now=r.end+500;
        games.validate(r,e,new Rooms.Command("finish",UUID.randomUUID(),null,null,null,7,false,0,0));
        assertThat(e.coverage).isEqualTo(20000);
        assertThat(e.score).isEqualTo(8000);
        assertThatThrownBy(()->games.validate(r,new Rooms.Entry("late"),
            new Rooms.Command("finish",UUID.randomUUID(),null,null,null,100,false,0,0)))
            .isInstanceOf(ResponseStatusException.class);
    }

    @Test @Transactional void expiredRoomSettlesBeforeDeletion() throws Exception {
        var r=new Rooms.Room();
        r.code="DEADFEED01";r.kind="private";r.phase="running";
        r.opened=System.currentTimeMillis()-22000000;r.start=r.opened+3000;r.deadline=r.start+30000;
        for(String name:java.util.List.of("completed","waiting")){
            String user=name+UUID.randomUUID();
            db.update("insert into players(username,password_hash) values(?,?)",user,"unused");
            Long id=db.queryForObject("select id from players where username=?",Long.class,user);
            var e=new Rooms.Entry(user);e.outcome=name;r.entries.add(e);
            if(name.equals("completed")){
                r.owner=user;
                db.update("insert into coast_rooms values(?,?,?,?,?,?)",r.code,id,r.kind,r.opened,r.deadline,"{}");
            }
            db.update("insert into race_attempts(source_id,player_id,game,started,outcome) values(?,?,?,?,?)",
                r.code,id,"beacon-survival",r.start,name);
        }
        db.update("update coast_rooms set state=? where code=?",json.writeValueAsString(r),r.code);
        rooms.sweep();
        assertThat(db.queryForObject("select count(*) from coast_rooms where code=?",Integer.class,r.code)).isZero();
        assertThat(db.queryForObject("select place from race_attempts where source_id=? and outcome='completed'",Integer.class,r.code)).isOne();
        assertThat(db.queryForObject("select ended from race_attempts where source_id=? and outcome='timeout'",Long.class,r.code)).isEqualTo(r.deadline);
    }
}
