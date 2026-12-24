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
   edition:$("edition").value||(device?"3.0":"2.3"),weekly:$("weekly").checked,page}));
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
