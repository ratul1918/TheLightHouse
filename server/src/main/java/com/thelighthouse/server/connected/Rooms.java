package com.thelighthouse.server.connected;

import com.fasterxml.jackson.databind.ObjectMapper;
import com.thelighthouse.server.player.PlayerRepository;
import java.security.SecureRandom;
import java.time.*;
import java.util.*;
import org.springframework.context.ApplicationEventPublisher;
import org.springframework.http.HttpStatus;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.security.core.Authentication;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.server.ResponseStatusException;
import static com.thelighthouse.server.connected.Boards.*;

@RestController
@RequestMapping("/v2/rooms")
public class Rooms {
    public record Changed(String code,int revision,Set<String> members) {}
    public record Signal(String user,Room room) {}
    public record Vitals(int health,int stamina,float noise,int fuel,int charge,String generator,String mission,String device,String act,String location,int storm,int progress) {}
    public record Command(String action,UUID requestId,String text,String target,Vitals vitals,Integer score,boolean assisted,int mistakes) {}
    public record Create(String kind,String game,int difficulty) {}
    public record Radio(int id,String sender,String text,boolean acknowledged) {}
    public static class Entry {
        public String name;
        public String outcome="waiting";
        public int score;
        public long elapsed;
        public boolean assisted;
        public Entry(){}
        Entry(String name){this.name=name;}
    }
    public static class Room {
        public String code,kind,owner,game,day,operator,pending;
        public String incident="", response="", edition="legacy";
        public String distress="clear",phase="lobby";
        public int revision,difficulty;
        public long opened,start,deadline,now,updated;
        public Vitals vitals;
        public long window;
        public int operations;
        public List<Entry> entries=new ArrayList<>();
        public List<Radio> messages=new ArrayList<>();
        boolean companion(){return kind.equals("companion");}
        Entry entry(String user){return entries.stream().filter(e->user.equals(e.name)).findFirst().orElse(null);}
        boolean member(String user){return owner.equals(user)||user.equals(operator)||entry(user)!=null;}
        long due(){return switch(phase){case "countdown"-> start;case "running"->deadline;default->opened+21600000;};}
        void advance(long time){
            now=time;
            if(start>0 && time>=start) phase="running";
            if(start>0 && (time>=deadline || entries.stream().noneMatch(e->e.outcome.equals("waiting")))){
                phase="finished";
                for(var e:entries) if(e.outcome.equals("waiting")) e.outcome="timeout";
                entries.sort(Comparator.comparingLong(e->e.elapsed>0?e.elapsed:Long.MAX_VALUE));
            }
        }
    }
    private final JdbcTemplate db;
    private final PlayerRepository players;
    private final ObjectMapper json;
    private final Boards boards;
    private final ApplicationEventPublisher events;
    private final SecureRandom random=new SecureRandom();
    public Rooms(JdbcTemplate db,PlayerRepository players,ObjectMapper json,Boards boards,ApplicationEventPublisher events){
        this.db=db;this.players=players;this.json=json;this.boards=boards;this.events=events;
    }
    private String encode(Room r){
        try{return json.writeValueAsString(r);}catch(Exception e){throw new IllegalStateException(e);}
    }
    private Room decode(String data){
        try{return json.readValue(data,Room.class);}catch(Exception e){throw new IllegalStateException(e);}
    }
    private static void allowed(boolean yes){
        if(!yes)throw new ResponseStatusException(HttpStatus.FORBIDDEN,"Room unavailable or unauthorized");
    }
    private Room load(String code,boolean lock){
        allowed(code!=null && code.matches("[A-F0-9]{6}([A-F0-9]{4})?"));
        var rows=db.queryForList("select state from coast_rooms where code=?"+(lock?" for update":""),String.class,code);
        allowed(!rows.isEmpty());
        Room r=decode(rows.getFirst());
        r.advance(System.currentTimeMillis());
        allowed(r.now<r.opened+21600000 && !"closed".equals(r.phase));
        return r;
    }
    private void notifyRoom(Room r){
        Set<String> users=new HashSet<>();
        users.add(r.owner);
        if(r.operator!=null)users.add(r.operator);
        if(r.pending!=null)users.add(r.pending);
        r.entries.forEach(e->users.add(e.name));
        events.publishEvent(new Changed(r.code,r.revision,users));
    }
    private void save(Room r){
        r.revision++;
        if("finished".equals(r.phase))
            db.update("update race_attempts set outcome='timeout',ended=? where source_id=? and outcome='waiting'",r.deadline,r.code);
        db.update("update coast_rooms set state=?,due=? where code=?",encode(r),r.due(),r.code);
        notifyRoom(r);
    }
    private Object view(Room r,String user){
        if(r.member(user))return r;
        allowed(user.equals(r.pending));
        return Map.of("code",r.code,"phase","pending","now",r.now,"revision",r.revision);
    }
    @PostMapping @Transactional
    public Room create(Authentication a,@RequestBody Create c){
        require(c.kind!=null && Set.of("companion","public","private","daily").contains(c.kind),"Unknown mode");
        var p=players.lockByUsername(a.getName()).orElseThrow();
        var r=new Room();
        r.owner=a.getName();r.opened=r.now=System.currentTimeMillis();r.kind=c.kind;
        require(db.queryForObject("select count(*) from coast_rooms where owner_id=? and opened>?",Integer.class,p.getId(),r.now-60000)<10,"Wait before creating another room");
        r.edition=Boards.EDITION;
        do {
            r.code=r.companion()?String.format("%06X",random.nextInt(1<<24)):String.format("%010X",random.nextLong(1L<<40));
        } while(db.queryForObject("select count(*) from coast_rooms where code=?",Integer.class,r.code)>0);
        if(!r.companion()){
            LocalDate day=LocalDate.now(ZoneOffset.UTC);
            boolean daily="daily".equals(c.kind);
            r.day=day.toString();
            r.game=daily?games.get(Math.floorMod(day.toEpochDay(),7)):c.game;
            require(r.game!=null && games.contains(r.game),"Unknown game");
            r.difficulty=1;
            r.entries.add(new Entry(r.owner));
        }else r.phase="watch";
        db.update("insert into coast_rooms values(?,?,?,?,?,?)",r.code,p.getId(),r.kind,r.opened,r.due(),encode(r));
        db.update("insert into coast_members values(?,?)",r.code,p.getId());
        return r;
    }
    @GetMapping
    public Map<String,Object> list(Authentication a){
        long now=System.currentTimeMillis();
        var open=db.queryForList("select state from coast_rooms where kind='public' and opened>? order by opened desc limit 50",String.class,now-600000);
        return Map.of("rooms",open.stream().map(this::decode).filter(r->"lobby".equals(r.phase)&&r.entries.size()<8)
            .map(r->Map.of("game",r.game,"code",r.code,"owner",r.owner,"count",r.entries.size())).toList());
    }
    @GetMapping("/mine")
    public Map<String,Object> mine(Authentication a){
        var rows=db.queryForList("select r.state from coast_rooms r join coast_members m on m.code=r.code join players p on p.id=m.player_id where p.username=? and r.opened>? order by r.opened desc limit 20",String.class,a.getName(),System.currentTimeMillis()-21600000);
        return Map.of("rooms",rows.stream().map(this::decode).filter(r->r.member(a.getName())&&!"closed".equals(r.phase))
            .map(r->Map.of("kind",r.kind,"code",r.code,"owner",r.owner)).toList());
    }
    @GetMapping("/{code}")
    public Object get(Authentication a,@PathVariable String code){return view(load(code,false),a.getName());}

    @Transactional
    public void sample(String username,String code,Vitals vitals){
        Room r=load(code,true);
        allowed(r.companion() && r.owner.equals(username) && r.operator!=null);
        watch(r,new Command("telemetry",null,null,null,vitals,null,false,0),username,true);
        r.revision++;
        db.update("update coast_rooms set state=? where code=?",encode(r),code);
        events.publishEvent(new Signal(r.operator,r));
    }

    @PostMapping("/{code}") @Transactional
    public Object command(Authentication auth,@PathVariable String code,@RequestBody Command c){
        Room r=load(code,true);
        String user=auth.getName();
        long pid=players.findByUsername(user).orElseThrow().getId();
        require(c.action!=null && c.requestId!=null,"Request ID required");
        boolean keeper=r.owner.equals(user);
        if(db.queryForObject("select count(*) from coast_commands where code=? and player_id=? and request_id=?",Integer.class,code,pid,c.requestId)>0)
            return view(r,user);
        if("join".equals(c.action)){
            if(r.member(user)||user.equals(r.pending))return view(r,user);
            allowed(r.now-r.opened<600000);
            if(r.companion()){
                allowed(r.operator==null && r.pending==null);
                r.pending=user;
            }else{
                allowed(r.phase.equals("lobby")&&r.entries.size()<8);
                r.entries.add(new Entry(user));
                db.update("insert into coast_members values(?,?)",code,pid);
            }
        }else{
            allowed(r.member(user));
            if(c.action.equals("close")){
                allowed(keeper && (r.companion() || r.start==0));
                r.phase="closed";
            }else if(r.companion() && (c.action.equals("disconnect") || c.action.equals("depart"))){
                allowed(r.operator!=null && keeper==c.action.equals("disconnect"));
                db.update("delete from coast_members where code=? and player_id=(select id from players where username=?)",code,r.operator);
                notifyRoom(r);
                r.operator=null;r.messages.clear();r.vitals=null;r.incident=r.response="";r.distress="clear";
            }else if(r.companion()) watch(r,c,user,keeper);
            else race(r,c,user,pid,keeper);
        }
        if(r.companion() && !c.action.equals("telemetry"))
            db.update("insert into watch_history values(?,?,?,?,?,?)",code,r.revision+1,r.now,pid,c.action,
                switch(c.action){case "sos"->r.incident;case "radio","assist","respond"->c.text;case "ack"->c.target;default->null;});
        if(r.now-r.window>=1000){r.window=r.now;r.operations=0;}
        if(++r.operations>48) throw new ResponseStatusException(HttpStatus.TOO_MANY_REQUESTS);
        db.update("insert into coast_commands values(?,?,?)",code,pid,c.requestId);
        r.advance(r.now);
        save(r);
        if(c.action.equals("depart"))return Map.of("phase","closed");
        return view(r,user);
    }
    private void watch(Room r,Command c,String user,boolean keeper){
        require(c.target==null || c.target.length()<=80,"Invalid target");
        require(c.text==null || c.text.length()<=160 && !c.text.matches("(?s).*[<>\\p{Cntrl}].*"),"Use plain text");
        switch(c.action){
            case "approve","deny" -> {
                allowed(keeper && r.pending!=null && r.pending.equals(c.target));
                if(c.action.equals("approve")){
                    allowed(r.now-r.opened<600000);
                    r.operator=r.pending;
                    db.update("update ranked_runs set assisted=true where run_id in (select id from runs where ended_at is null and player_id=(select id from players where username=?))",user);
                    db.update("insert into coast_members select ?,id from players where username=?",r.code,r.operator);
                }
                r.pending=null;
            }
            case "telemetry" -> {
                allowed(keeper);
                Vitals v=c.vitals;
                require(v!=null && (v.location==null || v.location.length()<=80) && v.progress>=0 && v.progress<=1000 && v.storm>=0 && v.storm<=100 && v.noise>=0 && v.noise<=1000 && v.act!=null && v.act.matches("Act[1-5]") &&
                    v.mission!=null && v.mission.length()<=200 && v.device!=null && (v.device.isEmpty()||games.contains(v.device)) &&
                    v.generator!=null && v.generator.length()<=24,"Invalid telemetry");
                for(int percent:new int[]{v.health,v.stamina,v.fuel,v.charge}) require(percent>=0 && percent<=100,"Invalid percentage");
                require(r.now-r.updated>=150,"Telemetry rate exceeded");
                r.vitals=v;r.updated=r.now;
            }
            case "radio","assist" -> {
                allowed(r.operator!=null);
                boolean hint=c.action.equals("assist");
                if(hint)allowed(!keeper && r.vitals!=null && !r.vitals.device.isEmpty() && r.vitals.device.equals(c.target) && r.now-r.updated<10000);
                require(c.text!=null && !c.text.isBlank() && c.text.length()<=160 && !c.text.matches("(?s).*[<>\\p{Cntrl}].*"),"Use plain text");
                if(r.messages.size()==16)r.messages.removeFirst();
                r.messages.add(new Radio(r.revision+1,user,(hint?"Hint · ":"")+c.text,false));
            }
            case "ack" -> {
                int i=0;
                while(i<r.messages.size() && !String.valueOf(r.messages.get(i).id).equals(c.target))i++;
                require(i<r.messages.size(),"Unknown message");
                var m=r.messages.get(i);allowed(!m.sender.equals(user));
                r.messages.set(i,new Radio(m.id,m.sender,m.text,true));
            }
            case "sos" -> {
                allowed(keeper && r.operator!=null && r.distress.equals("clear"));
                String kind=c.target==null || c.target.isBlank()?"Distress":c.target;
                Vitals v=r.vitals;
                allowed(kind.equals("Distress") || v!=null && r.now-r.updated<10000 && switch(kind){
                    case "Navigation" -> !v.mission.isBlank();
                    case "Low health" -> v.health<=40;
                    case "Generator failure" -> "Offline".equals(v.generator);
                    case "Low charge" -> v.charge<=25;
                    case "Device" -> !v.device.isEmpty();
                    default -> false;
                });
                r.incident=kind;r.response="";r.distress="requested";
            }
            case "respond" -> {
                allowed(!keeper && r.distress.equals("requested"));
                r.response=c.text==null?"":c.text;
                r.distress="responding";
            }
            case "resolve" -> {allowed(!r.distress.equals("clear") && (keeper || r.distress.equals("responding")));r.distress="clear";}
            default -> require(false,"Unknown watch operation");
        }
    }
    private void race(Room r,Command c,String user,long pid,boolean host){
        if(c.action.equals("start")){
            allowed(host && r.start==0 && r.now-r.opened<600000);
            require(r.entries.size()>=2 || r.kind.equals("daily"),"Waiting for a challenger");
            require(!r.kind.equals("daily") || r.day.equals(LocalDate.now(ZoneOffset.UTC).toString()),"Daily challenge expired");
            r.start=r.now+5000;r.deadline=r.start+180000;r.phase="countdown";
            db.update("insert into race_attempts select ?,player_id,?,?,'waiting',null from coast_members where code=?",r.code,r.game,r.start,r.code);
            return;
        }
        Entry e=r.entry(user);
        allowed(e!=null && "running".equals(r.phase) && "waiting".equals(e.outcome));
        int i=games.indexOf(r.game);
        int[] maxima={3,20,1,450,6,3,4};
        int[] minima={3,5,1,0,6,3,4};
        require(c.mistakes>=0 && c.mistakes<=1000 && c.score!=null && c.score>=0 && c.score<=maxima[i],"Invalid score");
        e.score=c.score;e.assisted|=c.assisted;
        switch(c.action){
            case "progress" -> {}
            case "fail" -> e.outcome="failed";
            case "finish" -> {
                long duration=r.now-r.start;
                require(duration>=new int[]{2500,1500,1200,3000,2000,1500,2000}[i] && c.score>=minima[i] && (i!=3 || e.assisted || c.score>0) && (i!=3 || c.score<=2*(duration/850+1)),"Invalid completion");
                e.outcome="completed";e.elapsed=duration;
                boards.result(r.game,r.code,pid,1,e.assisted,duration,c.score,r.edition,0,0,c.mistakes);
                if(r.kind.equals("daily"))boards.result("daily:"+r.day,r.code,pid,1,e.assisted,duration,c.score,r.edition,0,0,c.mistakes);
            }
            default -> require(false,"Unknown challenge operation");
        }
        if(!e.outcome.equals("waiting"))
            db.update("update race_attempts set outcome=?,ended=? where source_id=? and player_id=?",e.outcome,r.now,r.code,pid);
    }
    @Transactional
    public void sweep(){
        long now=System.currentTimeMillis();
        for(String state:db.queryForList("select state from coast_rooms where due<=? order by due limit 32 for update",String.class,now)){
            Room r=decode(state);
            if(now>=r.opened+21600000) db.update("delete from coast_rooms where code=?",r.code);
            else {r.advance(now);save(r);}
        }
    }
}
