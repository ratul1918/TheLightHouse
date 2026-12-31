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
    static final String EDITION="2.3";
    private static final Set<String> campaigns=Set.of("2.1","2.2",EDITION);
    private static final long[] originalMinimum={5000,5000,85000,5000,70000};
    private static final long[] watchMinimum={5000,5000,50000,5000,56000};
    public record Changed(String category,int difficulty) {}
    static final List<String> games=List.of("circuit-runner","fuel-flow","gear-factory","power-rush",
        "signal-escape","mechanical-labyrinth","lost-memories","beacon-survival");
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
    private static boolean scored(String edition) { return edition.equals("3.0") || edition.equals(Competitions.VERSION); }
    static void require(boolean valid,String reason) {
        if(!valid) throw new ResponseStatusException(HttpStatus.BAD_REQUEST,reason);
    }
    public void begin(Run run,int difficulty,boolean assisted,String edition) {
        require(campaigns.contains(edition),"Unsupported campaign edition");
        require(difficulty>=0 && difficulty<=2,"Invalid difficulty");
        long start=run.getStartedAt().toEpochMilli();
        db.update("insert into ranked_runs(run_id,difficulty,assisted,beats,retries,split_at,edition) values(?,?,?,0,0,?,?)",run.getId(),difficulty,assisted,start,edition);
        db.update("insert into act_times(run_id,act,started) values(?,1,?)",run.getId(),start);
    }
    record Progress(String beat,int deaths,int retries,boolean assisted) {}
    @Transactional
    @PostMapping("/v2/runs/{id}")
    public Map<String,Integer> advance(Authentication auth,@PathVariable UUID id,@RequestBody Progress p) {
        Run run=runs.findByIdAndPlayerUsername(id,auth.getName()).orElseThrow(()->new ResponseStatusException(HttpStatus.NOT_FOUND));
        require(run.getEndedAt()==null && p.deaths>=0 && p.retries>=0,"Closed or invalid run");
        var rows=db.queryForList("select * from ranked_runs where run_id=? for update",id);
        require(!rows.isEmpty(),"Unranked run");
        var row=rows.getFirst();
        require(campaigns.contains(row.get("edition")) && (boolean)row.get("eligible"),"Run unavailable");
        int retries=Math.max((int)row.get("retries"),p.retries);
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
                    long minimum=(EDITION.equals(row.get("edition")) ? watchMinimum : originalMinimum)[act-1];
                    require(now-split>=minimum,"Implausible act interval");
                    int count=retries-(int)row.get("split_retries");
                    db.update("update act_times set completed=?,retries=? where run_id=? and act=?",now,count,id,act);
                    if(act<5)db.update("insert into act_times(run_id,act,started) values(?,?,?)",id,act+1,now);
                    db.update("update ranked_runs set split_retries=? where run_id=?",retries,id);
                    result("act"+act,id.toString(),run.getPlayer().getId(),(int)row.get("difficulty"),assisted,now-split,0,(String)row.get("edition"),Math.max(p.deaths,run.getDeaths()),count,0);
                    split=now;
                }
            }
        }
        db.update("update ranked_runs set beats=?,split_at=?,assisted=?,retries=greatest(retries,?) where run_id=?",n,split,assisted,p.retries,id);
        run.recordDeaths(p.deaths);
        return Map.of("beats",n);
    }
    public void finish(Run run) {
        var rows=db.queryForList("select * from ranked_runs where run_id=? for update",run.getId());
        if(rows.isEmpty()) return;
        var row=rows.getFirst();
        long elapsed=run.getEndedAt().toEpochMilli()-run.getStartedAt().toEpochMilli();
        run.serverDuration(elapsed);
        if("completed".equals(run.getOutcome()) && campaigns.contains(row.get("edition"))){
            require((int)row.get("beats")==beats.size() && (boolean)row.get("eligible") &&
                db.queryForObject("select count(*) from act_times where run_id=? and completed is not null",Integer.class,run.getId())==5,"Incomplete campaign");
            for(String category:List.of("story","survival"))
                result(category,run.getId().toString(),run.getPlayer().getId(),(int)row.get("difficulty"),
                    (boolean)row.get("assisted"),elapsed,0,(String)row.get("edition"),run.getDeaths(),(int)row.get("retries"),0);
        }
    }
    @GetMapping("/v2/runs/{id}")
    public Map<String,Object> resume(Authentication auth,@PathVariable UUID id){
        var rows=db.queryForList("""
            select q.beats,q.retries,q.difficulty,q.assisted,r.deaths from ranked_runs q
            join runs r on r.id=q.run_id join players p on p.id=r.player_id
            where r.id=? and p.username=? and r.ended_at is null and q.edition in ('2.1','2.2',?) and q.eligible
            """,id,auth.getName(),EDITION);
        if(rows.isEmpty())throw new ResponseStatusException(HttpStatus.NOT_FOUND);
        return rows.getFirst();
    }
    void result(String category,String source,long player,int difficulty,boolean assisted,long elapsed,int score,
                String edition,int deaths,int retries,int mistakes) {
        db.update("insert into coast_results values(?,?,?,?,?,?,?,?,?,?,?,?)",category,source,player,difficulty,assisted,
            elapsed,score,System.currentTimeMillis(),edition,deaths,retries,mistakes);
        events.publishEvent(new Changed(category,difficulty));
    }
    int[] position(String game,int level,boolean assisted,String version,long pid,String source){
        String order=game.equals("power-rush")||game.equals("beacon-survival")?"score desc,elapsed,mistakes":"elapsed,mistakes";
        var rows=db.queryForList("""
            with best as (
              select *,row_number() over(partition by player_id order by %s,recorded,source_id) n
              from coast_results where category=? and difficulty=? and assisted=? and edition=?
            ), ranked as (
              select player_id,source_id,row_number() over(order by %s,player_id) pos from best where n=1
            ) select * from ranked where player_id=?
            """.formatted(order,order),game,level,assisted,version,pid);
        if(rows.isEmpty())return new int[2];
        return new int[]{((Number)rows.getFirst().get("pos")).intValue(),source.equals(rows.getFirst().get("source_id"))?1:0};
    }
    @GetMapping("/v2/profile")
    public Map<String,Object> profile(Authentication auth){
        var rows=db.queryForList("""
            select category,count(*) as total,min(elapsed) as best from coast_results c
            join players p on p.id=c.player_id where p.username=? and edition in (?,?) and category not like 'daily:%'
            group by category order by category
            """,auth.getName(),EDITION,Competitions.VERSION);
        var totals=db.queryForMap("""
            select coalesce(sum(r.deaths),0) deaths,coalesce(sum(q.retries),0) retries from runs r
            join players p on p.id=r.player_id left join ranked_runs q on r.id=q.run_id where p.username=?
            """,auth.getName());
        int wins=db.queryForObject("select count(*) from race_attempts a join players p on p.id=a.player_id where username=? and place=1 and entrants>1",Integer.class,auth.getName());
        var badges=db.queryForList("""
            select badge from watch_badges b join players p on p.id=b.player_id
            where p.username=? order by badge
            """,Integer.class,auth.getName());
        boolean crew=db.queryForObject("""
            select count(*) from ranked_runs q join runs r on q.run_id=r.id
            join players p on p.id=r.player_id
            where p.username=? and q.edition=? and q.eligible and q.assisted and
            q.beats >= case when q.answered_at<6 then 6 when q.answered_at<13 then 13
            when q.answered_at<18 then 18 when q.answered_at<24 then 24
            when q.answered_at<30 then 30 else 31 end
            """,Integer.class,auth.getName(),EDITION)>0;
        return Map.of("badges",badges,"crew",crew,"records",rows,"deaths",totals.get("deaths"),"retries",totals.get("retries"),"wins",wins);
    }
    @GetMapping("/v2/boards")
    public Map<String,Object> board(Authentication auth,@RequestParam String category,
            @RequestParam(defaultValue="1") int difficulty,@RequestParam(defaultValue="false") boolean assisted,
            @RequestParam(defaultValue=EDITION) String edition,@RequestParam(defaultValue="false") boolean weekly,
            @RequestParam(defaultValue="0") int page,@RequestParam(defaultValue="20") int size) {
        require(difficulty>=0 && difficulty<=2 && page>=0 && page<=100000 && size>=1 && size<=50
            && Set.of(EDITION,"2.2","2.1","legacy","3.0",Competitions.VERSION).contains(edition),"Invalid filter");
        if(category.equals("daily")) category+=":"+LocalDate.now(ZoneOffset.UTC);
        require(category.matches("story|survival|act[1-5]|daily:[0-9]{4}-[0-9]{2}-[0-9]{2}") || games.contains(category),"Unknown board");
        long since=weekly?LocalDate.now(ZoneOffset.UTC).with(java.time.DayOfWeek.MONDAY).atStartOfDay(ZoneOffset.UTC).toInstant().toEpochMilli():0;
        String order=switch(category){
            case "survival" -> "deaths,elapsed";
            case "story" -> "elapsed,deaths";
            case "power-rush","beacon-survival" -> scored(edition)?"score desc,elapsed,mistakes":"elapsed,mistakes";
            default -> category.startsWith("act")?"elapsed,retries":"elapsed,mistakes";
        };
        if(category.startsWith("daily:") && scored(edition)){
            var daily=db.queryForList("select game from daily_competitions where day_id=?",String.class,category.substring(6));
            if(!daily.isEmpty() && Set.of("power-rush","beacon-survival").contains(daily.getFirst()))order="score desc,elapsed,mistakes";
        }
        String query="""
            with attempts as (
                select *,row_number() over(partition by player_id order by %s,recorded,source_id) as pick
                from coast_results where category=? and difficulty=? and assisted=? and edition=? and recorded>=?
            ), ranked as (
                select row_number() over(order by %s,player_id) as place,username,elapsed,deaths,retries,mistakes,score
                from attempts join players on players.id=attempts.player_id where pick=1
            ) select * from ranked where (place>? and place<=?) or username=? order by place
            """.formatted(order,order);
        var rows=db.queryForList(query,category,difficulty,assisted,edition,since,page*size,(page+1)*size,auth.getName());
        return Map.of("category",category,"rows",rows,"me",auth.getName(),"verification","Server timed / client-reported play");
    }
}
