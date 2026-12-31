package com.thelighthouse.server.connected;

import java.time.*;
import java.util.*;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.stereotype.Service;
import org.springframework.beans.factory.annotation.Value;
import static com.thelighthouse.server.connected.Boards.require;
import static com.thelighthouse.server.connected.Rooms.*;

@Service
public class Competitions {
    static final String VERSION="4.0";
    private final JdbcTemplate db;
    private final int capacity;
    public Competitions(JdbcTemplate db,@Value("${app.competition.capacity:8}") int capacity){
        this.db=db;
        this.capacity=Math.clamp(capacity,2,8);
    }
    public record Daily(String day,String game,int difficulty,String config,long resets){}
    private volatile Daily today;
    Daily daily(){
        LocalDate date=LocalDate.now(ZoneOffset.UTC);
        if(today!=null && today.day.equals(date.toString()))return today;
        int n=Math.floorMod(date.toEpochDay(),Boards.games.size());
        long reset=date.plusDays(1).atStartOfDay(ZoneOffset.UTC).toInstant().toEpochMilli();
        var rows=db.queryForList("select * from daily_competitions where day_id=?",date.toString());
        if(rows.isEmpty()){
            var d=new Daily(date.toString(),Boards.games.get(n),1,"seed-v4",reset);
            if(db.update("insert into daily_competitions values(?,?,?,?,?) on conflict do nothing",
                    d.day,d.game,d.difficulty,d.config,d.resets)==1)return d;
            rows=db.queryForList("select * from daily_competitions where day_id=?",date.toString());
        }
        var row=rows.getFirst();
        return today=new Daily(date.toString(),(String)row.get("game"),(int)row.get("difficulty"),(String)row.get("config"),(long)row.get("resets"));
    }
    private final java.security.SecureRandom dice=new java.security.SecureRandom();
    void configure(Room r,String game,Integer level){
        r.edition=VERSION;r.capacity=capacity;
        // Every keeper in a room is dealt the same board. The daily board is the same in every room that day.
        r.seed=r.kind.equals("daily")?1+Math.floorMod(LocalDate.now(ZoneOffset.UTC).toEpochDay()*48271L,1_000_000_000):1+dice.nextInt(1_000_000_000);
        r.difficulty=level==null?1:level;
        if(r.kind.equals("daily")){
            var d=daily();
            r.day=d.day;r.resets=d.resets;r.difficulty=d.difficulty;game=d.game;
        }
        require(game!=null && Boards.games.contains(game) && r.difficulty>=0 && r.difficulty<=2,"Invalid competition");
        r.game=game;
        var config=db.queryForMap("select * from competition_definitions where game=?",game);
        r.rule=(String)config.get("rule");
        r.seconds=(int)config.get("seconds")+(r.timed()?5:-30)*(r.difficulty-1);
        r.minimum=(int)config.get("min_score");r.maximum=(int)config.get("max_score");
        r.earliest=(int)config.get("earliest");
        r.target=switch(r.rule){case "survival" -> 40+10*r.difficulty;case "transfer" -> 1+r.difficulty;default -> 0;};
    }
    void progress(Room r,Entry e,int score,boolean assisted,int mistakes){
        require(score>=0 && score<=r.maximum && mistakes>=0 && mistakes<=1000,"Invalid progress");
        require(r.now-e.last>=150,"Progress too frequent");
        if(r.timed()) integrate(r,e);
        else e.score=score;
        e.last=r.now;e.progress=score;e.assisted|=assisted;e.mistakes=Math.max(mistakes,e.mistakes);
    }
    private void integrate(Room r,Entry e){
        long delta=e.last==0?0:Math.clamp(Math.min(r.end,r.now)-e.last,0,1250);
        e.coverage+=delta;
        e.integral+=delta*e.progress;
        if(e.progress>=r.target)e.healthy+=delta;
        e.score=(int)(e.integral/(r.seconds*10L));
    }
    void validate(Room r,Entry e,Command c){
        long elapsed=r.now-r.start;
        require(elapsed>=r.earliest && c.score()!=null && c.mistakes()>=0 && c.mistakes()<=1000,"Invalid finish");
        if(r.timed()){
            require(r.now>=r.end,"Invalid timed finish");
            integrate(r,e);
            require(e.coverage>=r.seconds*650L && r.now-e.last<2500 && e.score>0,"Missing charge samples");
            if(r.rule.equals("survival"))require(e.healthy>=r.seconds*750L,"Insufficient healthy charge");
            e.elapsed=r.seconds*1000L;
        }else{
            require(c.score()>=r.minimum && c.score()<=r.maximum,"Incomplete puzzle");
            if("transfer".equals(r.rule))require(c.amount()>=r.target && c.amount()<=100,"Incomplete fuel transfer");
            e.score=c.score();e.elapsed=elapsed;
        }
        e.assisted|=c.assisted();e.mistakes=Math.max(c.mistakes(),e.mistakes);
        e.outcome="completed";
    }
}
