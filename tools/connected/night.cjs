// Simulated keepers for the class demonstration and for checking the server under load.
// Creates accounts, so point it at a disposable loopback service. Node 22 or later, no packages.
//   node tools/connected/night.cjs PORT [KEEPERS=24] [SECONDS=30]
const {randomUUID:id}=require('node:crypto'),assert=require('node:assert/strict');
const [port,count=24,seconds=30]=process.argv.slice(2).map(Number);
const host='127.0.0.1:'+port,sleep=ms=>new Promise(r=>setTimeout(r,ms));
async function api(user,path,body,want=200){
  const r=await fetch('http://'+host+path,{method:body?'POST':'GET',signal:AbortSignal.timeout(10000),body:body&&JSON.stringify(body),
    headers:{'Content-Type':'application/json',...(user&&{Authorization:'Bearer '+user.token})}});
  const text=await r.text();
  assert.equal(r.status,want,path+' answered '+r.status+' '+text.slice(0,120));
  return text?JSON.parse(text):null;
}
async function account(i){
  const name='Sim'+String(i).padStart(2,'0')+id().slice(0,5);
  return {name,...await api(null,'/auth/register',{username:name,password:id()},201),got:{},lines:[],deaths:0};
}
async function open(u){
  const {ticket}=await api(u,'/v2/ticket',{});
  const ws=u.ws=new WebSocket('ws://'+host+'/ws',['coast.v2',ticket]);
  u.seq=0;
  ws.onmessage=e=>{
    const m=JSON.parse(e.data);
    u.got[m.type]=(u.got[m.type]||0)+1;
    if(m.type==='PRESSURE_DELTA')u.mood=m.payload;
    if(m.type==='RADIO_MESSAGE')u.lines.push(m.payload.id);
    if(m.type==='FOGHORN')u.horn=m.payload;
  };
  await new Promise((ok,no)=>{ws.onopen=ok;ws.onerror=no});
  send(u,'SESSION_CONTEXT',{act:'Act3',checkpoint:'A3-B02',runId:u.run});
}
const send=(u,type,payload)=>u.ws.readyState===1&&u.ws.send(JSON.stringify({type,seq:++u.seq,payload}));
(async()=>{
  const users=[];
  for(let i=0;i<count;i+=8)users.push(...await Promise.all(Array.from({length:Math.min(8,count-i)},(_,k)=>account(i+k))));
  await Promise.all(users.map(async u=>{u.run=(await api(u,'/runs/start?difficulty=1',{})).id;await open(u)}));
  console.log(count+' keepers connected');
  // Three kinds of player, so the director has something different to say to each.
  for(let t=1;t<=seconds;t++){
    users.forEach((u,i)=>{
      if(i%3===0){send(u,'NOISE_EMITTED',{loudness:20});send(u,'NOISE_EMITTED',{loudness:18})}
      if(i%3===1&&t===1)send(u,'PLAYER_HID',{hiding:true});
      if(i%3===2&&t===2)send(u,'LAMP_STATE',{state:'Failing',charge:.1});
      if(t===Math.floor(seconds*.7)&&i%4===0){u.deaths++;send(u,'DEATH',{});send(u,'LAST_WORDS',{phrase:i%6})}
    });
    if(t===Math.floor(seconds/2)){
      users[0].dropped=true;users[0].ws.close();
      await sleep(400);await open(users[0]);
      console.log('  '+users[0].name+' was cut off and came back to the same night');
    }
    if(t%5===0){
      const show=u=>u.mood?`zombies ${u.mood.multiplier.toFixed(2)}  hearing ${u.mood.hearing.toFixed(2)}  search ${u.mood.search.toFixed(2)}`:'waiting';
      console.log(String(t).padStart(3)+'s   loud: '+show(users[0])+'\n       hidden: '+show(users[1])+'\n       dark: '+show(users[2]));
    }
    await sleep(1000);
  }
  for(const u of users){
    const night=await api(u,'/v2/night');
    assert.equal(night.run,u.run);assert.equal(night.deaths,u.deaths,'Deaths were lost for '+u.name);
    assert.equal(new Set(u.lines).size,u.lines.length,'A radio line repeated');
    assert.ok(u.got.PRESSURE_DELTA>=seconds*.8,'Too few director turns: '+u.got.PRESSURE_DELTA);
  }
  const heard=users.filter(u=>u.got.LAST_WORDS).length;
  assert.ok(heard>=count-1,'Last words reached only '+heard);
  // A helper sounds the horn for one keeper. Nobody else hears it.
  const [keeper,helper]=users;
  const path='/v2/rooms/'+(await api(keeper,'/v2/rooms',{kind:'companion'})).code;
  const act=(u,action,extra={},want=200)=>api(u,path,{action,requestId:id(),...extra},want);
  await act(helper,'join');await act(keeper,'approve',{target:helper.name});
  await act(keeper,'telemetry',{vitals:{health:70,stamina:50,noise:4,fuel:40,charge:12,generator:'Offline',mission:'Hold the light',device:'',act:'Act3',location:'Courtyard',storm:60,x:520,y:380,danger:1,drowned:2}});
  await act(helper,'horn');await act(helper,'horn',{},400);await sleep(500);
  assert.equal(users.filter(u=>u.horn).length,1);assert.ok(keeper.horn);
  users.forEach(u=>u.ws.close());
  console.log('PASS  '+count+' keepers, one forced disconnect, no lost deaths, no repeated line, last words heard by '+heard+', horn heard by one');
  process.exit(0);
})().catch(e=>{console.error('FAIL',e.message);process.exit(1)});
