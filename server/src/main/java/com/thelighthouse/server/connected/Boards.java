package com.thelighthouse.server.connected;

import com.thelighthouse.server.run.*;
import java.time.LocalDate;
import java.time.ZoneOffset;
import java.util.*;
import org.springframework.context.ApplicationEventPublisher;
import org.springframework.http.HttpStatus;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.security.core.Authentication;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.server.ResponseStatusException;

@RestController
public class Boards {
    public record Changed(String category) {}
    static final List<String> games=List.of("circuit-runner","fuel-flow","gear-factory","power-rush",
        "signal-escape","mechanical-labyrinth","lost-memories");
    static final int[] counts={6,7,9,6,6};
    static final List<String> beats=new ArrayList<>();
    static {
        for(int a=0;a<counts.length;a++) for(int b=1;b<=counts[a];b++)
            if(a!=2 || b<=4 || b==9) beats.add("A"+(a+1)+"-B0"+b);
    }
    final JdbcTemplate db;
    private final RunRepository runs;
    private final ApplicationEventPublisher events;
    public Boards(JdbcTemplate db, RunRepository runs, ApplicationEventPublisher events) {
        this.db=db; this.runs=runs; this.events=events;
    }
    static void require(boolean valid,String reason) {
        if(!valid) throw new ResponseStatusException(HttpStatus.BAD_REQUEST,reason);
    }
    public void begin(Run run,int difficulty,boolean assisted) {
        require(difficulty>=0 && difficulty<=2,"Invalid difficulty");
        db.update("insert into ranked_runs values(?,?,?,0,0,?)",run.getId(),difficulty,assisted,run.getStartedAt().toEpochMilli());
    }
    record Progress(String beat,int deaths,int retries,boolean assisted) {}
    @Transactional
    @PostMapping("/v2/runs/{id}")
    public Map<String,Integer> advance(Authentication auth,@PathVariable UUID id,@RequestBody Progress p) {
        Run run=runs.findByIdAndPlayerUsername(id,auth.getName()).orElseThrow(()->new ResponseStatusException(HttpStatus.NOT_FOUND));
        require(run.getEndedAt()==null && p.deaths>=0 && p.retries>=0,"Closed or invalid run");
        var rows=db.queryForList("select * from ranked_runs where run_id=?",id);
        require(!rows.isEmpty(),"Unranked run");
        var row=rows.getFirst();
        int n=(int)row.get("beats");
        boolean assisted=(boolean)row.get("assisted") || p.assisted;
        long split=(long)row.get("split_at"), now=System.currentTimeMillis();
        if(p.beat!=null && !p.beat.isBlank() && !p.beat.matches("A3-B0[5-8]")) {
            int index=beats.indexOf(p.beat);
            require(index>=0 && index<=n,"Out of sequence");
            if(index==n) {
                n++;
                int act=p.beat.charAt(1)-48;
                if(p.beat.endsWith("0"+counts[act-1])) {
                    require(now>split,"Invalid interval");
                    result("act"+act,id.toString(),run.getPlayer().getId(),(int)row.get("difficulty"),assisted,now-split,0);
                    split=now;
                }
            }
        }
        db.update("update ranked_runs set beats=?,split_at=?,assisted=?,retries=greatest(retries,?) where run_id=?",n,split,assisted,p.retries,id);
        run.recordDeaths(p.deaths);
        return Map.of("beats",n);
    }
    public void finish(Run run) {
        var rows=db.queryForList("select * from ranked_runs where run_id=?",run.getId());
        if(rows.isEmpty()) return;
        var row=rows.getFirst();
        long elapsed=run.getEndedAt().toEpochMilli()-run.getStartedAt().toEpochMilli();
        run.serverDuration(elapsed);
        if((int)row.get("beats")==beats.size() && "completed".equals(run.getOutcome()) && elapsed>0)
            result("story",run.getId().toString(),run.getPlayer().getId(),(int)row.get("difficulty"),(boolean)row.get("assisted"),elapsed,0);
    }
    void result(String category,String source,long player,int difficulty,boolean assisted,long elapsed,int score) {
        db.update("insert into coast_results values(?,?,?,?,?,?,?,?)",category,source,player,difficulty,assisted,elapsed,score,System.currentTimeMillis());
        events.publishEvent(new Changed(category));
    }
    @GetMapping("/v2/boards")
    public Map<String,Object> board(Authentication auth,@RequestParam String category,
            @RequestParam(defaultValue="1") int difficulty,@RequestParam(defaultValue="false") boolean assisted) {
        if(category.equals("daily")) category+=":"+LocalDate.now(ZoneOffset.UTC);
        require(category.matches("story|act[1-5]|daily:\\d{4}-\\d{2}-\\d{2}") || games.contains(category),"Unknown board");
        String query="""
            with best as (
              select player_id,min(elapsed) elapsed from coast_results
              where category=? and difficulty=? and assisted=? group by player_id
            ), ranked as (
              select row_number() over(order by elapsed,player_id) as place,username,elapsed
              from best join players on players.id=best.player_id
            ) select * from ranked where place<=50 or username=? order by place
            """;
        var rows=db.queryForList(query,category,difficulty,assisted,auth.getName());
        return Map.of("category",category,"rows",rows,"me",auth.getName(),"verification","Server timed / client-reported play");
    }
}
