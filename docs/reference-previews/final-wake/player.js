'use strict';
const scenes=[
 ['01_Opening_Transition','The crossing','The entire introduction, from the first sight of the ferry floor to the dock handoff.',{Waking:0,Warning:14.3,Island:21,Answer:31.3,Landing:43.6}],
 ['02_Realistic_Eye_Blinks','Opening the eyes','Watch the upper lid travel farther than the lower lid. For the shock response use scene 05. The memory closures are in scene 04.',{Waking:0,'Half open':.54,Deck:1.1}],
 ['03_Dock_Arrival','Dock arrival','Follow the lighthouse during the last turn. The transfer from the boat to the dock happens behind closed eyelids.',{Approach:0,Closure:3.37,Reopening:3.72,Control:7.39}],
 ['04_Father_Memory_Transition','Father’s memory','The physical print leads to a child’s view of Thomas. Listen for Daniel’s voice as the shoulders relax.',{Print:1.5,Memory:5.7,Recognition:8.2,Return:12.7}],
 ['05_Supernatural_Reveal','The reveal','The Act 3 reaction follows the mist and rig change. The test camera tracks the actual encounter.',{Approach:0,Mist:1.7,Shock:2.03,Recovery:2.35}],
 ['06_Drowned_Individual_Movement','Waterlogged gait','Observer camera following finale-10 in a live encounter. The player looks inland. Notice the shoulders, wrist height, turning and weight transfer.',{Wading:0,Shore:4.3,Steps:7.6}],
 ['07_Multi_Directional_Drowned_Approach','The approach','Elevated observer view. The roof briefly obscures the centre of the sweep. Follow individual routes on the map or switch to the close view in scene 06.',{Emergence:1,'West shore':5,'East approach':17,Arrivals:24,'Before dawn':31}],
 ['08_Drowned_Water_Emergence','Breaking the surface','A continuous close observer take of finale-10. Watch the waterline as the head, shoulders and coat emerge.',{Surface:2.1,Shoulders:3.4,Wading:5.2}],
 ['09_Thomas_Protective_Intervention','The intervention','The original agent crosses between Daniel and the coastal route. His shoulder and head turn as he passes the cottage.',{Lure:.6,Approach:3.25,Pass:4.3,Turn:6.5}],
 ['10_All_Drowned_Return_To_Sea','Return to the sea','The same dawn cue starts both retreats. The overhead camera cannot see every figure at once. Use the recorded tracks below to follow all fourteen.',{Dawn:.66,Turn:2.1,Coast:12,'First retirements':16.5,'Last return':24}],
 ['11_Thomas_Final_Farewell','The farewell','Watch Thomas’s hand settle on his coat as Daniel reaches. The docking rail partially hides his knees and the waterline.',{Arrival:0,Hum:3.1,Kneel:4.5,'Last line':7.87,Sinking:9.4,Silence:12.8}],
 ['12_Final_Departure_And_Credits','Departure and credits','The morning boat leaves the dock. The fixture closes the ledger after 3½ seconds and continues into credits.',{Boatman:.5,Boarding:3.7,Departure:6,Ledger:12,Credits:16.5}],
 ['13_Daniels_View_At_Dawn','Daniel’s view at dawn','Additional first-person gameplay take from the courtyard, looking out to sea. The map uses this run’s own positions.',{Turn:0,Light:9.1,'West cove':16,'Last figures':27}],
 ['14_Act_2_First_Encounter','First encounter','Act 2. The camera follows Thomas after the footprint signal. The test keeps Daniel backing away so you can see the approach.',{First:0,Approach:1.25,Retreat:3.5}],
 ['15_Close_Return','Back into the surf','A close tracking camera watches finale-10 leave the courtyard. This is a separate run of the dawn encounter. The sound remains at Daniel’s position.',{Dawn:.66,Turn:2.2,Shore:10.8,Submerging:16.5,'Under water':20}]
];
const $=id=>document.getElementById(id), films=[$('before'),$('after')], buttons=[];
let selected=0, mode=2, playing=false, loop=false, muted=false, revision=0;
const primary=()=>films[mode===0?0:1];
const valid=()=>films.every(f=>f.readyState>=1);
const length=()=>valid()?(mode===2?Math.max(...films.map(v=>v.duration)):primary().duration):0;
const stamp=t=>String(Math.floor(t/60)).padStart(2,'0')+':'+(t%60).toFixed(2).padStart(5,'0');
function pause(){playing=false; films.forEach(f=>f.pause());$('play').textContent='Play'}
function jump(t){
 t=Math.min(length(),Math.max(0,t));
 films.forEach(f=>{if(f.readyState){f.removeAttribute('poster');f.currentTime=Math.min(f.duration,t)}});
 show(t)
}
function clock(){
 if(mode!==2)return primary().currentTime;
 const f=primary();
 return f.ended || f.currentTime>=f.duration-.005 ? Math.max(f.currentTime,films[0].currentTime):f.currentTime
}
function start(){
 if(!valid())return;
 if(clock()>=length()-.04)jump(0);
 const token=revision;
 films.forEach(v=>v.removeAttribute('poster'));playing=true;$('play').textContent='Pause';
 films.forEach((f,i)=>{
  if((mode===2||mode===i)&&f.currentTime<f.duration-.005)
   f.play().catch(e=>{if(token===revision && e.name!=='AbortError'){pause();$('info').textContent='Use the MP4 links if your browser blocks playback.'}})
 })
}
function setMode(n){
 const old=clock(), resume=playing, preview=films[0].hasAttribute('poster');pause();mode=n;
 films.forEach((v,i)=>{v.parentElement.hidden=mode!==2&&mode!==i;v.muted=muted||v!==primary()});
 document.querySelectorAll('[data-mode]').forEach(b=>b.setAttribute('aria-pressed',String(+b.dataset.mode===mode)));
 if(valid()){if(preview)show(0);else jump(old);if(resume)start()}
}
function show(t){
 const total=length();$('seek').max=total||1;$('seek').value=t;
 $('at').textContent=stamp(t);$('duration').textContent=stamp(total);
 for(const [i,v] of films.entries())v.nextElementSibling.textContent=(i===0?'Before':'After')+(t>=v.duration-.01?' · End':'');
 if(!$('chart').hidden)drawChart(t)
}
function frame(){
 if(playing&&valid()){
  const t=clock();
  if(mode===2&&!films.some(v=>v.seeking) && t<films[0].duration-.04 && Math.abs(films[0].currentTime-t)>.065)films[0].currentTime=t;
  show(t);
  if(t>=length()-.005){pause();if(loop){jump(0);start()}}
 }
 requestAnimationFrame(frame)
}
function choose(i){
 revision++;pause();selected=i;const [base,title,note,marks]=scenes[i];location.hash=String(i+1).padStart(2,'0');
 $('title').textContent=title;$('note').textContent=note;$('markers').replaceChildren();$('info').textContent='';
 $('chart').hidden=![6,9,12].includes(i);
 buttons.forEach((b,j)=>b.classList.toggle('active',i===j));
 films.forEach((v,j)=>{
  v.poster=base+(j?'.jpg':'-before.jpg');
  v.src=base+(j?'-after.mp4':'-before.mp4'); v.playbackRate=+$('rate').value;
  $(j?'right':'left').href=v.src;v.load();
 });
 for(const [label,sec] of Object.entries(marks)){
  const button=document.createElement('button');button.textContent=label+'  '+stamp(sec);
  button.onclick=()=>{if(sec>length())setMode(1);jump(sec)};$('markers').append(button)
 }
 show(0)
}
scenes.forEach(([name,title],i)=>{
 if([0,3,5,8,12].includes(i)){
  const group=document.createElement('div');group.className='cap';group.textContent=({0:'Crossing',3:'Recognition',5:'The Drowned',8:'Final light',12:'Extra views'})[i];$('list').append(group)
 }
 const b=document.createElement('button');b.innerHTML='<span>'+name.slice(0,2)+'</span>'+title;b.onclick=()=>choose(i);buttons.push(b);$('list').append(b)
});
function step(d){pause();jump((Math.round(clock()*24)+d)/24)}
$('play').onclick=()=>playing?pause():start();
$('step').onclick=()=>step(1);$('back').onclick=()=>step(-1);
$('seek').oninput=e=>jump(+e.target.value);
$('rate').onchange=e=>films.forEach(v=>v.playbackRate=+e.target.value);
$('mute').onclick=()=>{muted=!muted;$('mute').textContent=muted?'Unmute':'Mute';primary().muted=muted};
$('repeat').onclick=()=>{$('repeat').setAttribute('aria-pressed',String(loop=!loop))};
$('full').onclick=()=>document.fullscreenElement?document.exitFullscreen():$('screen').requestFullscreen();
document.querySelectorAll('[data-mode]').forEach(b=>b.onclick=()=>setMode(+b.dataset.mode));
films.forEach(v=>{
 v.onloadedmetadata=()=>{if(valid()){v.playbackRate=+$('rate').value;show(0)}};
 v.onerror=()=>{$('info').textContent='Keep both videos alongside the review page.'};
 v.onclick=()=>$('play').click()
});
window.onkeydown=e=>{
 if(['INPUT','SELECT'].includes(e.target.tagName))return;
 if(e.code==='Space'){e.preventDefault();$('play').click()}
 if(e.key==='ArrowRight'||e.key==='ArrowLeft'){e.preventDefault();step(e.key==='ArrowRight'?1:-1)}
};
window.onhashchange=()=>{const i=Number(location.hash.slice(1))-1;if(i!==selected&&scenes[i])choose(i)};
const ctx=$('map').getContext('2d');
const X=x=>540+x*14.5,Z=z=>16+(3-z)*9.3;
const land=new Image();land.src='survey.svg';land.onload=()=>{if(!$('chart').hidden)drawChart(clock())};
function drawChart(t){
 const version=mode===0?'before':'after',data=tracks[version][selected===12?'watch':'wide'];
 const sec=t+(selected===9?33:selected===12?591/24:0),focus=$('actor').value;
 let visible=0, detail='';
 ctx.clearRect(0,0,1080,446);if(land.naturalWidth)ctx.drawImage(land,0,0);
 for(const [id,series] of Object.entries(data)){
  const v=series[Math.min(series.length-1,Math.round(sec*6))];
  if(v[3])visible++;
  const blue=id.startsWith('shallows')||id==='finale-13';
  ctx.globalAlpha=focus&&focus!==id ? .19 : 1;
  ctx.lineWidth=focus===id?4:1.6;ctx.strokeStyle=blue?'#8adac7':'#efc58b';
  ctx.beginPath();series.forEach(p=>ctx.lineTo(X(p[0]),Z(p[2])));ctx.stroke();
  const x=X(v[0]),y=Z(v[2]);ctx.beginPath();ctx.arc(x,y,focus===id?8:5.4,0,2*Math.PI);
  ctx.fillStyle=v[3]?ctx.strokeStyle:'#10191c';ctx.fill();ctx.stroke();
  if(focus===id){
   detail=' · '+id+' / '+(v[3]?'active':'retired')+' / root '+(v[1]+.55).toFixed(2)+' m relative to sea level';
   ctx.fillStyle='#fff';ctx.font='bold 18px monospace';ctx.fillText(id,x>880?x-135:x+10,y-10)}
 }
 ctx.globalAlpha=1;
 $('status').textContent=(mode===0?'Before':'After')+'  /  '+visible+' active  ·  '+(14-visible)+' retired'+detail;
}
for(const id of Object.keys(tracks.after.wide))$('actor').add(new Option(id,id));
$('actor').onchange=()=>drawChart(clock());
setMode(2);choose(scenes[+location.hash.slice(1)-1]?+location.hash.slice(1)-1:0);frame();
