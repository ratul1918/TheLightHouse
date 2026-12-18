// Disposable loopback service only. Requires Node 22+ and ws.
const WebSocket=require('ws'), {randomUUID:id}=require('node:crypto'), {execFileSync}=require('node:child_process');
const host='127.0.0.1:'+Number(process.argv[2]), pid=Number(process.argv[3]);
const sleep=ms=>new Promise(resolve=>setTimeout(resolve,ms));
const pct=(list,p)=>list.sort((a,b)=>a-b)[Math.ceil(p*list.length)-1]?.toFixed(2);
async function post(u,path,data){
 const r=await fetch('http://'+host+path,{method:'POST',headers:{'Content-Type':'application/json',...u.headers},body:JSON.stringify(data),signal:AbortSignal.timeout(10000)});
 if(!r.ok)throw Error('HTTP '+r.status+' '+path.split('/')[1]);
 return r.json();
}
async function account(){
 const username='Load'+id().slice(0,8);
 const {token}=await post({},'/auth/register',{username,password:id()+'Z4'});
 return {username,headers:{Authorization:'Bearer '+token}};
}
async function stage(users){
 let messages=0,seq=0,expected=0,closed=0;
 const lat=[],db=[],pending=new Map(),rooms='/v2/rooms';
 async function connect(u){
  const ws=u.ws=new WebSocket('ws://'+host+'/ws',{headers:u.headers,handshakeTimeout:5000});
  ws.on('message',raw=>{
   messages++;
   const m=JSON.parse(raw);
   if(m.type==='PONG' && pending.has(m.payload.id)){
    lat.push(performance.now()-pending.get(m.payload.id));pending.delete(m.payload.id);
   }
  });
  ws.on('close',()=>closed++);
  await new Promise((resolve,reject)=>{ws.once('open',resolve);ws.on('error',reject)});
 }
 await Promise.all(users.map(connect));
 async function write(u,path,data){
  const start=performance.now(),r=await post(u,path,{requestId:id(),...data});
  db.push(performance.now()-start);return r;
 }
 const groups=[];
 for(let i=0;i+1<users.length;i+=2){
  const a=users[i],b=users[i+1],watch=i%4===2;
  const {code}=await write(a,rooms,{kind:watch?'companion':'private',game:'power-rush',difficulty:1});
  const cmd=(u,action,fields={})=>write(u,rooms+'/'+code,{action,...fields});
  await cmd(b,'join');
  if(watch)await cmd(a,'approve',{target:b.username});
  else {await Promise.all([cmd(a,'ready'),cmd(b,'ready')]);await cmd(a,'start')}
  groups.push({a,b,cmd,code,watch});
 }
 const send=(u,type,payload)=>u.ws.send(JSON.stringify({type,payload,seq:++seq}));
 messages=0;
 const start=performance.now();
 for(let step=0;step<14;step++){
  for(const u of users){
   const key=++expected;pending.set(key,performance.now());send(u,'PING',{id:key});
  }
  await Promise.all(groups.map(async({a,b,cmd,code,watch})=>{
   if(watch){
    send(a,'WATCH_V2',{code,vitals:{health:80,stamina:90,act:'Act1',mission:'Test',generator:'Running',location:'Dock',device:''}});
    if(step%4===0)await cmd(a,'radio',{text:'Status '+step});
   }else if(step>=7)for(const u of [a,b])send(u,'CHALLENGE_PROGRESS',{code,score:step*5,mistakes:0,assisted:false});
  }));
  await sleep(500);
 }
 const duration=(performance.now()-start)/1000,active=users.filter(u=>u.ws.readyState===1).length;
 const cpuRss=execFileSync('ps',['-p',String(pid),'-o','%cpu=,rss=']).toString().trim();
 console.log({active,duration:duration.toFixed(2),messages,perSec:Math.round(messages/duration),expected,missed:pending.size,closed,cpuRss,ping:[.5,.95,.99].map(p=>pct(lat,p)),writes:db.length,http:[.5,.95,.99].map(p=>pct(db,p))});
 for(const {a,b,cmd,watch} of groups)if(watch)await cmd(a,'close');else{await cmd(a,'leave');await cmd(b,'leave')}
 users.forEach(u=>u.ws.close());
 await sleep(600);
}
(async()=>{
 const pool=[];
 for(const n of [2,5,10,20,50]){
  while(pool.length<n)pool.push(await account());
  await stage(pool);
 }
})().catch(e=>{console.error(e.message);process.exit(1)});
