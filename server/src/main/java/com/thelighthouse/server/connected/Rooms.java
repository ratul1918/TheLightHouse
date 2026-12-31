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
    public record Horn(String keeper,int number,int left,int seconds) {}
    static final int HORN_SECONDS=8;
    public record Vitals(int health,int stamina,float noise,int fuel,int charge,String generator,String mission,String device,String act,String location,int storm,int progress,int optional,int evidence,int floor,int x,int y,int heading,int danger,int drowned) {}
    public record Command(String action,UUID requestId,String text,String target,Vitals vitals,Integer score,boolean assisted,int mistakes,double amount) {}
    public record Create(String kind,String game,Integer difficulty) {}
    public record Radio(int id,String sender,String text,boolean acknowledged) {}
    public static class Entry {
        public String name;
        public String outcome="waiting";
        public int score;
        public long elapsed;
        public boolean assisted,ready,online,personalBest;
        public long last,coverage,integral,healthy;
        public int progress,mistakes,rank,previousRank;
        public Entry(){}
        Entry(String name){this.name=name;}
    }
    public static class Room {
        public String code,kind,owner,game,day,operator,pending;
        public String incident="", response="", edition="legacy";
        public String distress="clear",phase="lobby";
        public int horns=com.thelighthouse.server.night.Night.HORNS;
        public String rule,config="seed-v4";
        public int seed;
        public long resets,end;
        public int revision,difficulty,capacity=8,seconds,minimum,maximum,earliest,target;
        boolean timed(){return "charge".equals(rule)||"survival".equals(rule);}
        boolean lobby(){return phase.equals("lobby")||phase.equals("ready");}
        boolean eligible(){return entries.stream().allMatch(e->e.ready) && (!kind.equals("private")||entries.size()>1);}
        void sort(){
            entries.sort(Comparator.comparingInt((Entry e)->switch(e.outcome){case "completed"->0;case "waiting"->1;default->2;})
                .thenComparingInt(e->timed()||e.elapsed==0?-e.score:0).thenComparingLong(e->e.elapsed)
                .thenComparingInt(e->e.mistakes).thenComparing(e->e.name));
        }
        public long opened,start,deadline,now,updated;
        public Vitals vitals;
        public long window;
        public int operations;
        public List<Entry> entries=new ArrayList<>();
        public List<Radio> messages=new ArrayList<>();
        boolean companion(){return kind.equals("companion");}
        Entry entry(String user){return entries.stream().filter(e->user.equals(e.name)).findFirst().orElse(null);}
        boolean member(String user){return owner.equals(user)||user.equals(operator)||entry(user)!=null;}
        long due(){return switch(phase){case "lobby","ready"->opened+600000;case "countdown"-> start;case "running"->deadline;default->opened+21600000;};}
        void advance(long time){
            now=time;
            if(lobby())phase=time>=opened+600000?"cancelled":eligible()?"ready":"lobby";
            if(phase.equals("cancelled")||phase.equals("closed"))return;
            if(start>0 && time>=start) phase="running";
            if(start>0 && (time>=deadline || entries.stream().noneMatch(e->e.outcome.equals("waiting")))){
                phase="finished";
                for(var e:entries) if(e.outcome.equals("waiting")) e.outcome="timeout";
                sort();
            }
        }
    }
    public record Match(String type,Room room,Set<String> members){}
    @org.springframework.beans.factory.annotation.Autowired private Competitions competitions;
    @org.springframework.beans.factory.annotation.Autowired private com.thelighthouse.server.night.Nights nights;
    @org.springframework.beans.factory.annotation.Autowired private org.springframework.context.ApplicationContext context;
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
        return load(code,lock,false);
    }
    private Room load(String code,boolean lock,boolean allowClosed){
        allowed(code!=null && code.matches("[A-F0-9]{6}([A-F0-9]{4})?"));
        var rows=db.queryForList("select state from coast_rooms where code=?"+(lock?" for update":""),String.class,code);
        allowed(!rows.isEmpty());
        Room r=decode(rows.getFirst());
        boolean counting="countdown".equals(r.phase);
        r.advance(System.currentTimeMillis());
        if(lock && counting && "running".equals(r.phase))broadcast(r,"STARTED");
        allowed(r.now<r.opened+21600000 && (allowClosed || !"closed".equals(r.phase)));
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
    private void broadcast(Room r,String type){
        if(r.companion())return;
        Set<String> users=new HashSet<>();
        r.entries.forEach(e->users.add(e.name));
        events.publishEvent(new Match("CHALLENGE_"+type,r,users));
    }
    private void save(Room r){
        r.revision++;
        if("finished".equals(r.phase)){
            int place=0;
            for(var e:r.entries)if("completed".equals(e.outcome))
                db.update("update race_attempts set place=? where source_id=? and player_id=(select id from players where username=?)",++place,r.code,e.name);
            db.update("update race_attempts set outcome='timeout',ended=? where source_id=? and outcome='waiting'",r.deadline,r.code);
        }
        db.update("update coast_rooms set state=?,due=? where code=?",encode(r),r.due(),r.code);
        if(r.companion())notifyRoom(r);
    }
    private Object view(Room r,String user){
        if(r.member(user)){
            if(!r.companion()){
                var registry=context.getBean(com.thelighthouse.server.ws.SessionRegistry.class);
                r.entries.forEach(e->e.online=registry.online(e.name));
            }
            return r;
        }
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
        if(c.kind.equals("public")){
            require(c.game!=null && games.contains(c.game),"Invalid game");
            db.queryForMap("select game from competition_definitions where game=? for update",c.game);
            for(String state:db.queryForList("select state from coast_rooms where kind='public' and opened>? order by opened desc limit 50",String.class,r.now-600000)){
                Room room=decode(state);
                if(room.lobby() && room.game.equals(c.game) && room.difficulty==(c.difficulty==null?1:c.difficulty) &&
                    room.entries.size()<room.capacity && Competitions.VERSION.equals(room.edition)){
                    room=load(room.code,true);
                    if(!room.lobby()||room.entries.size()>=room.capacity)continue;
                    if(!room.member(r.owner)){
                        room.entries.add(new Entry(r.owner));room.advance(room.now);
                        db.update("insert into coast_members values(?,?)",room.code,p.getId());
                        save(room);broadcast(room,"PLAYER_JOINED");
                    }
                    return room;
                }
            }
        }
        r.edition=Boards.EDITION;
        do {
            r.code=r.companion()?String.format("%06X",random.nextInt(1<<24)):String.format("%010X",random.nextLong(1L<<40));
        } while(db.queryForObject("select count(*) from coast_rooms where code=?",Integer.class,r.code)>0);
        if(!r.companion()){
            competitions.configure(r,c.game,c.difficulty);
            r.entries.add(new Entry(r.owner));
        }else r.phase="watch";
        db.update("insert into coast_rooms values(?,?,?,?,?,?)",r.code,p.getId(),r.kind,r.opened,r.due(),encode(r));
        db.update("insert into coast_members values(?,?)",r.code,p.getId());
        broadcast(r,"ROOM_CREATED");
        return r;
    }
    @GetMapping("/daily") public Map<String,Object> daily(){
        var d=competitions.daily();
        return Map.of("day",d.day(),"game",d.game(),"difficulty",d.difficulty(),"config",d.config(),
            "resets",d.resets(),"now",System.currentTimeMillis());
    }
    @GetMapping("/history") public Map<String,Object> history(Authentication auth){
        return Map.of("entries",db.queryForList("""
            select game,outcome,started,ended,place,score,difficulty,edition from race_attempts a
            join players p on p.id=a.player_id where p.username=? order by started desc limit 20
            """,auth.getName()));
    }
    @GetMapping
    public Map<String,Object> list(Authentication a){
        long now=System.currentTimeMillis();
        var open=db.queryForList("select state from coast_rooms where kind='public' and opened>? order by opened desc limit 50",String.class,now-600000);
        return Map.of("rooms",open.stream().map(this::decode).filter(r->r.lobby()&&r.entries.size()<r.capacity)
            .map(r->Map.of("game",r.game,"code",r.code,"owner",r.owner,"count",r.entries.size(),"difficulty",r.difficulty)).toList());
    }
    @GetMapping("/mine")
    public Map<String,Object> mine(Authentication a){
        var rows=db.queryForList("select r.state from coast_rooms r join coast_members m on m.code=r.code join players p on p.id=m.player_id where p.username=? and r.opened>? order by r.opened desc limit 20",String.class,a.getName(),System.currentTimeMillis()-21600000);
        return Map.of("rooms",rows.stream().map(this::decode).filter(r->r.member(a.getName())&&!"closed".equals(r.phase))
            .map(r->Map.of("kind",r.kind,"code",r.code,"owner",r.owner)).toList());
    }
    @GetMapping("/{code}")
    public Object get(Authentication a,@PathVariable String code){return view(load(code,false),a.getName());}

    @GetMapping("/{code}/night")
    public Object night(Authentication a,@PathVariable String code){
        Room r=load(code,false);
        allowed(r.companion() && r.member(a.getName()));
        return nights.report(r.owner).orElseThrow(()->new ResponseStatusException(HttpStatus.NOT_FOUND,"No night on record"));
    }

    @Transactional
    public void sample(String username,String code,Vitals vitals){
        Room r=load(code,true);
        allowed(r.companion() && r.owner.equals(username) && r.operator!=null);
        watch(r,new Command("telemetry",null,null,null,vitals,null,false,0,0),username,true);
        r.revision++;
        db.update("update coast_rooms set state=? where code=?",encode(r),code);
        events.publishEvent(new Signal(r.operator,r));
    }

    @PostMapping("/{code}") @Transactional
    public Object command(Authentication auth,@PathVariable String code,@RequestBody Command c){
        Room r=load(code,true,true);
        String user=auth.getName();
        long pid=players.findByUsername(user).orElseThrow().getId();
        require(c.action!=null && c.requestId!=null,"Request ID required");
        boolean keeper=r.owner.equals(user);
        if(db.queryForObject("select count(*) from coast_commands where code=? and player_id=? and request_id=?",Integer.class,code,pid,c.requestId)>0){
            if(!r.member(user) && !user.equals(r.pending) || "closed".equals(r.phase))
                return Map.of("phase","closed");
            return view(r,user);
        }
        allowed(!"closed".equals(r.phase));
        if(!r.companion() && c.action.equals("leave") && r.lobby()){
            allowed(r.member(user));
            r.entries.remove(r.entry(user));
            db.update("delete from coast_members where code=? and player_id=?",code,pid);
            if(r.entries.isEmpty())r.phase="cancelled";
            else if(keeper){
                r.owner=r.entries.getFirst().name;
                db.update("update coast_rooms set owner_id=(select id from players where username=?) where code=?",r.owner,code);
            }
        }else if("join".equals(c.action)){
            if(r.member(user)||user.equals(r.pending))return view(r,user);
            allowed(r.now-r.opened<600000);
            if(r.companion()){
                allowed(r.operator==null && r.pending==null);
                r.pending=user;
            }else{
                allowed(r.lobby()&&r.entries.size()<r.capacity);
                r.entries.add(new Entry(user));
                db.update("insert into coast_members values(?,?)",code,pid);
            }
        }else{
            allowed(r.member(user));
            if(c.action.equals("close")){
                allowed(keeper && (r.companion() || r.start==0));
                r.phase=r.companion()?"closed":"cancelled";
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
        if(!r.companion()){
            broadcast(r,switch(c.action){
                case "join"->"PLAYER_JOINED";case "leave"->"PLAYER_LEFT";case "ready","unready"->"READY";
                case "start"->"COUNTDOWN";case "progress"->"PROGRESS";case "close"->"CANCELLED";
                case "reconnect"->"RECONNECTED";default->"FINISHED";
            });
            if("finished".equals(r.phase))broadcast(r,"RESULT");
        }
        if(c.action.equals("depart")||c.action.equals("leave"))return Map.of("phase","closed");
        return view(r,user);
    }
    private void markAssistance(String owner,boolean answered){
        db.update("""
            update ranked_runs set assisted=true,
              answered_at=case when ? then coalesce(answered_at,beats) else answered_at end
            where run_id=(
              select r.id from runs r join ranked_runs q on q.run_id=r.id
              join players p on p.id=r.player_id
              where r.ended_at is null and q.eligible and p.username=?
              order by r.started_at desc,r.id desc limit 1)
            """,answered,owner);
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
                    markAssistance(user,false);
                    db.update("insert into coast_members select ?,id from players where username=?",r.code,r.operator);
                }
                r.pending=null;
            }
            case "telemetry" -> {
                allowed(keeper);
                Vitals v=c.vitals;
                require(v!=null && v.optional>=0 && v.optional<=2 && v.evidence>=0 && v.evidence<=7 && (v.location==null || v.location.length()<=80) && v.progress>=0 && v.progress<=1000 && v.storm>=0 && v.storm<=100 && v.noise>=0 && v.noise<=1000 && v.act!=null && v.act.matches("Act[1-5]") &&
                    v.mission!=null && v.mission.length()<=200 && v.device!=null && (v.device.isEmpty()||games.contains(v.device)) &&
                    v.generator!=null && v.generator.length()<=24,"Invalid telemetry");
                for(int percent:new int[]{v.health,v.stamina,v.fuel,v.charge}) require(percent>=0 && percent<=100,"Invalid percentage");
                require(v.floor>=0 && v.floor<=7 && v.x>=0 && v.x<=1000 && v.y>=0 && v.y<=1000 && v.heading>=0 && v.heading<=360 &&
                    v.danger>=0 && v.danger<=2 && v.drowned>=0 && v.drowned<=64,"Invalid position");
                require(r.now-r.updated>=150,"Telemetry rate exceeded");
                var night=nights.find(r.owner);
                if(night!=null)r.horns=night.horns();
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
            case "horn" -> {
                // A helper can only buy a few seconds. The puzzles and the story stay with the keeper.
                allowed(!keeper && r.operator!=null);
                var night=nights.find(r.owner);
                require(night!=null && r.vitals!=null && r.now-r.updated<10000,"The keeper is not on watch");
                require(r.vitals.drowned>0,"Nothing is coming ashore");
                int number=night.horn(r.now);
                r.horns=night.horns();
                require(number>0,r.horns==0?"The horn is spent for tonight":"The horn is still building pressure");
                events.publishEvent(new Horn(r.owner,number,r.horns,HORN_SECONDS));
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
            case "resolve" -> {
                allowed(!r.distress.equals("clear") && (keeper || r.distress.equals("responding")));
                if(keeper && r.operator!=null && r.distress.equals("responding") && !r.response.isBlank())
                    markAssistance(r.owner,true);
                r.distress="clear";
            }
            default -> require(false,"Unknown watch operation");
        }
    }
    @Transactional
    public void progress(String user,String code,int score,boolean assisted,int mistakes){
        Room r=load(code,true);
        Entry e=r.entry(user);
        allowed(e!=null && r.phase.equals("running") && e.outcome.equals("waiting"));
        competitions.progress(r,e,score,assisted,mistakes);
        r.sort();save(r);broadcast(r,"PROGRESS");
    }
    private void race(Room r,Command c,String user,long pid,boolean host){
        Entry e=r.entry(user);
        allowed(e!=null && Competitions.VERSION.equals(r.edition));
        if(c.action.equals("reconnect"))return;
        if(r.lobby() && (c.action.equals("ready")||c.action.equals("unready"))){
            e.ready=c.action.equals("ready");return;
        }
        if(c.action.equals("start")){
            allowed(host && r.lobby() && r.eligible());
            r.start=r.now+3000;r.end=r.start+r.seconds*1000L;
            r.deadline=r.end+(r.timed()?5000:0);
            require(r.resets==0||r.deadline<=r.resets,"Daily window closing");
            r.phase="countdown";
            db.update("""
                insert into race_attempts(source_id,player_id,game,started,outcome,edition,difficulty,rule,entrants)
                select ?,player_id,?,?,'waiting',?,?,?,? from coast_members where code=?
                """,r.code,r.game,r.start,r.edition,r.difficulty,r.rule,r.entries.size(),r.code);
            return;
        }
        allowed(e.outcome.equals("waiting") && (r.phase.equals("running") || r.phase.equals("countdown") && c.action.equals("leave")));
        switch(c.action){
            case "progress" -> {
                require(c.score!=null,"Missing score");
                competitions.progress(r,e,c.score,c.assisted,c.mistakes);
                r.sort();return;
            }
            case "leave" -> e.outcome="cancelled";
            case "fail" -> {
                require(c.mistakes>=0 && c.mistakes<=1000,"Invalid mistakes");
                e.mistakes=Math.max(e.mistakes,c.mistakes);
                e.assisted|=c.assisted;
                e.outcome="failed";
            }
            case "finish" -> {
                competitions.validate(r,e,c);
                int[] prior=boards.position(r.game,r.difficulty,e.assisted,r.edition,pid,r.code);
                boards.result(r.game,r.code,pid,r.difficulty,e.assisted,e.elapsed,e.score,r.edition,0,0,e.mistakes);
                if(r.kind.equals("daily"))boards.result("daily:"+r.day,r.code,pid,r.difficulty,e.assisted,e.elapsed,e.score,r.edition,0,0,e.mistakes);
                int[] current=boards.position(r.game,r.difficulty,e.assisted,r.edition,pid,r.code);
                e.previousRank=prior[0];e.rank=current[0];e.personalBest=current[1]==1;
            }
            default -> require(false,"Unknown challenge operation");
        }
        r.sort();
        db.update("update race_attempts set outcome=?,ended=?,score=?,assisted=?,mistakes=? where source_id=? and player_id=? and outcome='waiting'",
            e.outcome,r.now,e.score,e.assisted,e.mistakes,r.code,pid);
    }
    @Transactional
    public void sweep(){
        competitions.daily();
        long now=System.currentTimeMillis();
        for(String state:db.queryForList("select state from coast_rooms where due<=? order by due limit 32 for update skip locked",String.class,now)){
            Room r=decode(state);
            if(now>=r.opened+21600000){
                if(r.start>0 && !"finished".equals(r.phase)){
                    r.advance(now);
                    save(r);
                }
                db.update("delete from coast_rooms where code=?",r.code);
            }
            else {
                r.advance(now);save(r);
                broadcast(r,r.phase.equals("running")?"STARTED":r.phase.equals("cancelled")?"CANCELLED":"RESULT");
            }
        }
    }
}
