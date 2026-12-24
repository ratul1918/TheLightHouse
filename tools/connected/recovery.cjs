// Node 22 and ws. Use a dedicated disposable loopback service. Credentials stay in memory.
const WebSocket = require('ws');
const { randomUUID: id } = require('node:crypto');
const assert = require('node:assert/strict');
const { once } = require('node:events');
const { setTimeout: sleep } = require('node:timers/promises');
const host = '127.0.0.1:' + Number(process.argv[2]);
const rooms = '/v2/rooms';

async function api(user, path, body, expected = 200, method = body ? 'POST' : 'GET') {
  const headers = {'Content-Type':'application/json'};
  if (user) headers.Authorization = 'Bearer ' + user.token;
  const response = await fetch('http://' + host + path, {
    method, headers, body: JSON.stringify(body), signal: AbortSignal.timeout(6000)
  });
  assert.equal(response.status, expected, method + ' ' + path.split('/')[1] + ' returned ' + response.status);
  if (expected === 200 || expected === 201) return response.json();
  await response.text();
}

async function account() {
  const login = {username:'Resume' + id().slice(0,10), password:id()};
  await api(null,'/auth/register',login,201);
  await api(null,'/auth/register',login,409);
  await api(null,'/auth/login',{...login,password:id()},401);
  return {...await api(null,'/auth/login',login), login};
}

function waitFor(ws,type) {
  return new Promise((resolve,reject)=>{
    const timer = setTimeout(()=>reject(new Error('Missing ' + type)),6000);
    function receive(raw) {
      const m = JSON.parse(raw);
      if (m.type !== type) return;
      clearTimeout(timer);
      ws.off('message',receive);
      resolve(m.payload);
    }
    ws.on('message',receive);
  });
}

async function main(){
  const [keeper,operator] = await Promise.all([account(),account()]);
  const outfit = {jacket:1,sweater:2,trousers:3,boots:4,difficulty:2};
  await api(keeper,'/profile',outfit,200,'PUT');
  const list = '{"values":[]}';
  const save = {act:'Act1',checkpoint:'dock',itemsJson:list,pagesJson:list,flagsJson:list,optionsJson:'{}',version:0};
  for(let slot=1;slot<=3;slot++) await api(keeper,'/save?slot='+slot,save,200,'PUT');
  await api(operator,'/save',undefined,404);
  await api(keeper,'/save',{...save,version:1,flagsJson:'{broken'},400,'PUT');
  const writers = await Promise.all(['a','b'].map(async checkpoint=>{
    const r = await fetch('http://'+host+'/save',{method:'PUT',headers:{
      Authorization:'Bearer '+keeper.token,'Content-Type':'application/json'},
      body:JSON.stringify({...save,checkpoint,version:1}),signal:AbortSignal.timeout(6000)});
    await r.text();
    return r.status;
  }));
  assert.deepEqual(writers.sort(),[200,409]);
  const winner=await api(keeper,'/save');
  assert.equal(winner.version,2);
  const start = async()=> (await api(keeper,'/runs/start?edition=2.3&difficulty=1',{})).id;
  const old=await start(), current=await start();
  const {code}=await api(keeper,rooms,{kind:'companion'});
  const watch=rooms+'/'+code;
  const command=(user,action,fields={})=>api(user,watch,{action,requestId:id(),...fields});
  await command(operator,'join');
  await command(keeper,'approve',{target:operator.login.username});
  assert.equal((await api(keeper,'/v2/runs/'+old)).assisted,false);
  assert.equal((await api(keeper,'/v2/runs/'+current)).assisted,true);
  const {ticket}=await api(operator,'/v2/ticket',{});
  const browser=()=>new WebSocket('ws://'+host+'/ws',['coast.v2',ticket]);
  const dashboard=browser();
  await once(dashboard,'open');
  const socket=new WebSocket('ws://'+host+'/ws',{headers:{Authorization:'Bearer '+keeper.token}});
  await once(socket,'open');
  const sample=waitFor(dashboard,'WATCH_V2');
  socket.send(JSON.stringify({seq:1,type:'WATCH_V2',payload:{code,vitals:{
    health:61,stamina:80,noise:6,act:'Act1',device:'fuel-flow',mission:'Dock',generator:'Running'}}}));
  assert.equal((await sample).vitals.health,61);
  // HTTP upgrade can finish before the server consumes the first ticket. Wait for authenticated delivery.
  const [codeClosed]=await once(browser(),'close',{signal:AbortSignal.timeout(6000)});
  assert.equal(codeClosed,1008);
  await command(keeper,'sos');
  await command(operator,'respond',{text:'Reading you'});
  await command(keeper,'resolve');
  const radio={requestId:id(),text:'Stand by'};
  await command(operator,'radio',radio);
  await command(operator,'radio',radio);
  const closed=once(dashboard,'close',{signal:AbortSignal.timeout(6000)});
  await api(operator,'/auth/logout',{},204);
  await closed;
  console.log('PASS cloud contention, assistance isolation, live watch, single-use ticket and logout');
  if(process.argv.includes('--restart')){
    console.log('RESTART the isolated service now with the same database and JWT secret');
    await once(socket,'close',{signal:AbortSignal.timeout(90000)});
    for(let i=0;i<90;i++){
      try { await api(null,'/actuator/health'); break; } catch { await sleep(500); }
    }
  } else socket.close();
  await api(operator,'/auth/me',undefined,401);
  const again=await api(null,'/auth/login',operator.login);
  assert.deepEqual(await api(keeper,'/profile'),outfit);
  assert.deepEqual(await api(keeper,'/save'),winner);
  for(let slot=2;slot<=3;slot++) assert.equal((await api(keeper,'/save?slot='+slot)).version,1);
  const state=await command(again,'radio',radio);
  assert.equal(state.messages.length,1);
  assert.equal(state.vitals.health,61);
  const rejoined=new WebSocket('ws://'+host+'/ws',{headers:{Authorization:'Bearer '+again.token}});
  await once(rejoined,'open');
  const receipt=waitFor(rejoined,'ROOM_V2');
  await command(keeper,'ack',{target:String(state.messages[0].id)});
  assert.equal((await receipt).id,code);
  const exit={requestId:id()};
  for(let i=0;i<2;i++) assert.equal((await command(again,'depart',exit)).phase,'closed');
  await api(again,watch,undefined,403);
  const close={requestId:id()};
  for(let i=0;i<2;i++)assert.equal((await command(keeper,'close',close)).phase,'closed');
  rejoined.close();
  console.log('PASS token revocation, slots, profile, room recovery, reconnect, radio deduplication and exit replay');
}
main().catch(e=>{console.error(e.message);process.exit(1)});
