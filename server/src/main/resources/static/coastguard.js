"use strict";
const $=id=>document.getElementById(id);
let page=0,seq=0,rankRequest=0;
let token,user,room,ws,retry,active="",watching=false,generation=0;
const notice=text=>$("notice").textContent=text;
async function api(path,data){
 const headers={"Content-Type":"application/json"};
 if(token)headers.Authorization="Bearer "+token;
 const reply=await fetch(path,{method:data?"POST":"GET",headers,body:JSON.stringify(data),signal:AbortSignal.timeout(6000)});
 if(reply.status===204)return;
 const body=await reply.json().catch(()=>({}));
 if(!reply.ok)throw Error(body.message||"Check account or room access");
 return body;
}
function guard(fn){return async event=>{event?.preventDefault();try{await fn(event)}catch(e){notice(e.message)}}}
async function connect(){
 const session=++generation;
 try{
 const {ticket}=await api("/v2/ticket",{});
 if(session!==generation)return;
 const socket=ws=new WebSocket((location.protocol==="https:"?"wss":"ws")+"://"+location.host+"/ws",["coast.v2",ticket]);
 socket.onopen=()=>{seq=0;$("link").textContent="● Live · "+user;refresh();rank()};
 socket.onmessage=event=>{
  const msg=JSON.parse(event.data);
  if(msg.type==="WATCH_V2" && msg.payload.code===active)render(msg.payload);
  if(msg.type==="ROOM_V2"&&msg.payload.id===active)refresh();
  if(msg.type==="BOARD_V2")rank();
 };
 socket.onclose=()=>reconnect(session);
 }catch{reconnect(session)}
}
function reconnect(session){
 if(session!==generation)return;
 $("link").textContent="Reconnecting…";clearTimeout(retry);retry=setTimeout(connect,3000);
}
$("login").onsubmit=guard(async e=>{
 user=$("name").value.trim();
 token=(await api("/auth/"+(e.submitter.value||"login"),{username:user,password:$("pass").value})).token;
 $("pass").value="";$("login").hidden=true;$("station").hidden=false;notice("Enter the code shown on the keeper’s watch.");connect();
 const mine=await api("/v2/rooms/mine");
 active=mine.rooms.find(r=>r.kind==="companion"&&r.owner!==user)?.code||"";refresh();
});
$("logout").onclick=guard(async()=>{try{await api("/auth/logout",{})}finally{generation++;ws?.close();location.reload()}});
$("join").onsubmit=guard(async()=>{
 const code=$("code").value.trim().toUpperCase();
 const value=await api("/v2/rooms/"+code,{action:"join",requestId:crypto.randomUUID()});
 active=code;room=null;render(value);
});
const refresh=guard(async()=>{
 if(!active||watching)return;
 watching=true;
 const code=active;
 try{const value=await api("/v2/rooms/"+code);if(active===code)render(value)}
 catch(e){$("watch").hidden=true;throw e}finally{watching=false}
});
async function command(action,target,text){
 const code=active;
 const data=await api("/v2/rooms/"+code,{action,target,text,requestId:crypto.randomUUID()});
 if(active===code)render(data);
}
$("respond").onclick=guard(async()=>{
 const sent=$("text").value,advice=sent.trim();
 await command("respond",null,advice||"Standing by on this channel.");
 if($("text").value===sent)$("text").value="";
});
$("send").onsubmit=guard(async e=>{
 const sent=$("text").value;
 await command(e.submitter?.value||"radio",room.vitals?.device,sent);
 if($("text").value===sent)$("text").value="";
});
function node(parent,type,text){
 const n=document.createElement(type);n.textContent=text;parent.append(n);return n;
}
function render(data){
 if(room && room.code===data.code && data.revision<room.revision)return;
 if(data.phase==="closed" || (data.phase==="watch" && data.operator!==user)){
    active="";room=null;$("watch").hidden=true;notice("Watch disconnected");return;
 }
 room=data;
 $("watch").hidden=room.phase!=="watch"||room.operator!==user;
 if($("watch").hidden){notice("Awaiting keeper approval");return}
 const v=room.vitals;
 chart(v);
 notice("Keeper · "+room.owner+"   /   Channel "+active);
 $("age").textContent=v? v.act+" · "+Math.floor((room.now-room.updated)/1000)+"s since signal":"Waiting for campaign signal";
 $("position").textContent=v?(v.location||v.act)+"   /   Storm intensity "+(v.storm??0)+"%":"";
 $("mission").textContent=v ? v.mission+" · Optional "+(v.optional||0)+"/2 · Evidence "+(v.evidence||0) : "Standing by";
 $("gauges").replaceChildren();
 if(v)for(const key of ["health","stamina","noise","fuel","charge"]){
  const el=node($("gauges"),"div","");
  node(el,"small",key.toUpperCase());node(el,"strong",key==="noise"?v[key].toFixed(1)+" m":v[key]+"%");
  const bar=node(el,"progress","");bar.max=key==="noise"?20:100;bar.value=v[key];
 }
 $("power").textContent=v?"Generator · "+v.generator+"   /   "+(v.device?v.device+" · score "+v.progress:"No active device"):"";
 $("hint").disabled=!v?.device||room.now-room.updated>=10000;
 $("emergency").textContent=(room.incident||"Distress channel")+" · "+room.distress;
 $("emergency").className=room.distress==="clear"?"":"alert";
 $("respond").hidden=room.distress!=="requested";
 $("resolve").hidden=room.distress!=="responding";
 const logKey=JSON.stringify(room.messages);
 if($("log").dataset.key===logKey)return;
 $("log").dataset.key=logKey;
 $("log").replaceChildren();
 for(const m of room.messages.slice().reverse()){
  const row=node($("log"),"div","");row.className="line";
  node(row,"span",m.sender+"  /  "+m.text);
  if(m.acknowledged)node(row,"small","Received");
  else if(m.sender===user)node(row,"small","Delivered to room");
  else if(m.sender!==user)node(row,"button","Acknowledge").onclick=guard(()=>command("ack",String(m.id)));
 }
}
const floors=["Harrow Rock","Cellar","Ground floor","Keeper study","Upper landing","Lantern room","Lower spiral","Upper spiral"];
const sheets=floors.map((_,i)=>{const s=new Image();s.src="/map/floor"+i+".png";return s});
const still=matchMedia("(prefers-reduced-motion: reduce)");
const mark={x:0,y:0,turn:0,floor:-1,trail:[]};
let hornAt=-1e9,hornsLeft=2;
function chart(v){
 $("chart").hidden=!v;
 if(!v)return;
 const fresh=room.now-room.updated<10000;
 $("floor").textContent=floors[v.floor]+" · "+(v.location||v.act)+(fresh?"":" · last known");
 const level=fresh?v.danger:0;
 $("threat").textContent=!fresh?"Signal lost":["Quiet","Something is moving","Hunted"][level];
 $("threat").className=["","uneasy","hunted"][level];
 $("shore").textContent=v.drowned?v.drowned+(v.drowned===1?" figure has":" figures have")+" left the water.":"The shallows are empty.";
 if(room.horns<hornsLeft)hornAt=performance.now();
 hornsLeft=room.horns;
 $("horn").disabled=!fresh||!v.drowned||!room.horns||performance.now()-hornAt<20000;
 $("horn").textContent="Sound the foghorn · "+room.horns+" left";
}
$("horn").onclick=guard(()=>command("horn"));
function paint(time){
 requestAnimationFrame(paint);
 const v=room?.vitals;
 if(!v||$("watch").hidden||document.hidden)return;
 const c=$("map"),g=c.getContext("2d"),n=c.width,sheet=sheets[v.floor];
 const calm=still.matches,x=v.x/1000*n,y=(1-v.y/1000)*n;
 if(mark.floor!==v.floor)Object.assign(mark,{x,y,turn:v.heading,floor:v.floor,trail:[]});
 mark.x+=(x-mark.x)*.08;mark.y+=(y-mark.y)*.08;
 mark.turn+=(((v.heading-mark.turn)%360+540)%360-180)*.12;
 const last=mark.trail.at(-1);
 if(!last||Math.hypot(last[0]-mark.x,last[1]-mark.y)>9){mark.trail.push([mark.x,mark.y]);if(mark.trail.length>70)mark.trail.shift()}
 g.globalCompositeOperation="source-over";
 g.fillStyle="#0a161b";g.fillRect(0,0,n,n);
 if(sheet.complete)g.drawImage(sheet,0,0,n,n);
 // The sheet darkens as the lamp dies, and the storm runs across it.
 g.fillStyle="rgba(4,12,18,"+(.46-.3*v.charge/100)+")";g.fillRect(0,0,n,n);
 const lamp=v.floor===0?[.494*n,.54*n]:null;
 if(lamp&&v.charge>3){
  const turn=calm?.7:time/2600,power=v.charge/100;
  g.globalCompositeOperation="lighter";
  const beam=g.createRadialGradient(...lamp,6,...lamp,n*.6);
  beam.addColorStop(0,"rgba(255,226,160,"+.5*power+")");beam.addColorStop(1,"rgba(255,210,130,0)");
  g.fillStyle=beam;g.beginPath();g.moveTo(...lamp);g.arc(...lamp,n*.6,turn-.2,turn+.2);g.fill();
  g.globalCompositeOperation="source-over";
 }
 if(v.floor===0&&v.storm>5&&!calm){
  g.strokeStyle="rgba(170,205,215,"+.3*v.storm/100+")";g.lineWidth=1.5;g.beginPath();
  for(let i=0;i<90;i++){const rx=(i*397+time*.22)%n,ry=(i*211+time*.5)%n;g.moveTo(rx,ry);g.lineTo(rx+7,ry+20)}
  g.stroke();
 }
 mark.trail.forEach(([tx,ty],i)=>{g.fillStyle="rgba(235,198,128,"+.35*i/mark.trail.length+")";g.beginPath();g.arc(tx,ty,4,0,7);g.fill()});
 const danger=v.danger,beat=calm?.5:(Math.sin(time/(danger===2?120:danger?300:800))+1)/2;
 g.strokeStyle=["rgba(134,206,185,","rgba(235,198,128,","rgba(255,110,80,"][danger]+(.85-.5*beat)+")";
 g.lineWidth=4;g.beginPath();g.arc(mark.x,mark.y,26+beat*(danger===2?26:12),0,7);g.stroke();
 g.save();g.translate(mark.x,mark.y);g.rotate(mark.turn*Math.PI/180);
 g.fillStyle="#fff3d6";g.strokeStyle="#08151c";g.lineWidth=3;
 g.beginPath();g.moveTo(0,-20);g.lineTo(13,15);g.lineTo(0,8);g.lineTo(-13,15);g.closePath();g.fill();g.stroke();g.restore();
 const since=time-hornAt;
 if(since<8000&&lamp){
  for(let i=0;i<4;i++){const r=((since/2600+i/4)%1)*n*.7;
   g.strokeStyle="rgba(200,225,230,"+.5*(1-r/(n*.7))*(1-since/8000)+")";g.lineWidth=5;g.beginPath();g.arc(...lamp,r,0,7);g.stroke()}
 }
}
requestAnimationFrame(paint);
const clock=s=>Math.floor(s/60)+"m "+String(s%60).padStart(2,"0")+"s";
let reporting=false;
async function report(){
 if(!active||reporting||$("watch").hidden)return;
 reporting=true;
 try{
  const n=await api("/v2/rooms/"+active+"/night"),box=$("report");
  box.replaceChildren();
  for(const [name,value] of [["On watch",clock(n.seconds)],["Times lost",n.deaths],["Sounds made",n.noises],
    ["Time hidden",clock(n.hidden)],["Lamp failing or dark",clock(n.dark)],
    ["Island pressure",n.pressure+"%"],...n.games.map(g=>[g.game.replaceAll("-"," "),(g.solved?"repaired":"unfinished")+(g.failed?" · "+g.failed+" failed":"")])]){
   const row=node(box,"div","");node(row,"span",name);node(row,"span",value);
  }
 }catch{$("report").textContent="Waiting for the night to begin."}finally{reporting=false}
}
setInterval(report,5000);
$("resolve").onclick=guard(()=>command("resolve"));
$("depart").onclick=guard(()=>command("depart"));
const tips={
 "circuit-runner":"Replace C, then test the three contacts and the output.",
 "fuel-flow":"Seal the hose and test it. Open the valve to transfer fuel.",
 "gear-factory":"Make sure the teeth engage the output gear.",
 "power-rush":"Match the arrow at the brass line or hold Interact.",
 "signal-escape":"Find the tallest peak. Fine tune left or right and let the carrier lock.",
 "mechanical-labyrinth":"Inspect the tag. Set the wheels from left to right and lift the shackle.",
 "lost-memories":"Listen to adjacent pieces before joining the tape."
};
function contextHint(v){
 if(!v)return "";
 if(v.act==="Act2" && v.mission)return v.mission;
 if(v.health<=40)return "Break contact. Recover somewhere safe before moving again.";
 if(v.act==="Act4"&&v.evidence>=2)return "Compare the sources you have already found on the journal board.";
 if(v.generator==="Offline" && v.charge<35 && ["Act3","Act5"].includes(v.act))
   return "Charge is low. Use short strokes and listen between bursts.";
 return "";
}
$("guide").onclick=()=>{$("text").value=(tips[room.vitals?.device]||contextHint(room.vitals)||room.vitals?.mission||"Standing by").slice(0,160)};
for(const id of ["story","survival","act1","act2","act3","act4","act5","daily","circuit-runner","fuel-flow","gear-factory","power-rush","signal-escape","mechanical-labyrinth","lost-memories","beacon-survival"])
 node($("category"),"option",id.replaceAll("-"," ")).value=id;
const rank=guard(async()=>{
 const ticket=++rankRequest;
 const category=$("category").value;
 const difficulty=Number($("difficulty").value);
 const device=!/^(story|survival|act[1-5])$/.test(category);
 if(ws?.readyState===1)ws.send(JSON.stringify({type:"SUBSCRIBE_V2",seq:++seq,payload:{category,difficulty}}));
 const data=await api("/v2/boards?"+new URLSearchParams({category,difficulty,assisted:$("assisted").checked,
   edition:$("edition").value||(device?"4.0":"2.3"),weekly:$("weekly").checked,page}));
 if(ticket!==rankRequest)return;
 $("rows").replaceChildren();
 for(const r of data.rows){
  const stats=category.startsWith("act")?r.retries+" retries":
   category==="story"||category==="survival"?r.deaths+" deaths":r.score+" points · "+r.mistakes+" mistakes";
  node($("rows"),"li",r.username+" · "+(r.elapsed/1000).toFixed(3)+" s · "+stats+(r.username===user?" · Personal best":"")).value=r.place;
 }
 if(!data.rows.length)node($("rows"),"p","No recorded finishes");
 $("prev").disabled=!page;$("next").disabled=!data.rows.some(r=>r.place===(page+1)*20);
 const profile=await api("/v2/profile");
 $("stats").textContent="My records · wins "+profile.wins+" · deaths "+profile.deaths+" · retries "+profile.retries+"   /   "+(profile.records.map(x=>x.category+" × "+x.total+" · "+(x.best/1000).toFixed(2)+" s").join("   /   ")||"No finishes yet");
});
$("prev").onclick=()=>{page=Math.max(0,page-1);rank()};
$("next").onclick=()=>{page++;rank()};
$("boards").onchange=()=>{page=0;rank()};
$("boards").onsubmit=rank;setInterval(refresh,3000);
