"""Install Foley and ambience from the retained recordings. Run from the Unity project root."""
import csv, hashlib, json, math, re, subprocess
from functools import lru_cache
from pathlib import Path
from io import BytesIO
from zipfile import ZipFile
import numpy as np
from scipy import signal
import soundfile as sf

HERE=Path(__file__).parent
masters=HERE/'masters'
root=Path('Assets/_Project')
audio=root/'Audio'
res=root/'Resources'
catalog=res/'AudioCueCatalog.json'
registry=res/'AudioCueBindings.asset'
index=HERE.parent/'production-cues.json'
catalogue=json.loads(catalog.read_text())
entries={c['id']:c for c in catalogue['entries']}
bindings=registry.read_text()
outputs=json.loads(index.read_text())
rate=44100
sources={}
for z in masters.glob('*.zip'):
    bank=ZipFile(z)
    for name in bank.namelist():
        if name.endswith('.ogg'):
            sources[Path(name).stem.replace('sfx100v2_','rd_')]=(bank,name)
for name in masters.glob('*.flac'):sources[name.stem]=name
for material in ['Sand','Stone']:
    for side in 'LR':
        for i in range(1,4):
            key=material+side+str(i)
            sources[key]=BytesIO(subprocess.check_output(['tar','-xOf',masters/'Fantozzi-footsteps.7z',
                'Fantozzi-footsteps/flac/Fantozzi-'+key+'.flac']))
manifest=[]
used=set()

@lru_cache(maxsize=30)
def read(key):
    src=sources[key]
    if isinstance(src,tuple):src=BytesIO(src[0].read(src[1]))
    if isinstance(src,BytesIO):src.seek(0)
    a,sr=sf.read(src,always_2d=True,dtype='float32')
    if sr!=rate:a=signal.resample_poly(a,rate,sr,axis=0)
    return a

def limit_band(x,lo,hi):
    return signal.sosfilt(signal.butter(2,[lo,hi],btype='bandpass',fs=rate,output='sos'),x,axis=0)

def tag(key):
    return hashlib.md5(('Harrow Sound 2026/'+str(key)).encode()).hexdigest()

def slot(key,category,loop,profile,bus):
    global bindings
    if key not in entries:
        e=dict(id=key,category=category,description=key.replace('.',' '),loop=loop,seconds=0,
            where='Contact and ambience',filename=key.replace('.','_')+'.wav',directory=category,
            search=key,profile=profile,bus=bus,fallback='',protectedClip=False)
        entries[key]=e
        catalogue['entries'].append(e)
    e=entries[key]
    assert not e['protectedClip'] and key not in ('crane.boss.breath','drowned.exhale')
    file=audio/e['directory']/e['filename']
    if not file.parent.exists():
        file.parent.mkdir(parents=True)
        Path(str(file.parent)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {tag(file.parent)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n')
    meta=Path(str(file)+'.meta')
    if meta.exists():body=meta.read_text()
    else:
        body=(audio/'SFX/Footsteps/footstep_wood_walk_01.wav.meta').read_text()
        body=re.sub(r'guid: \w+', 'guid: '+tag(key),body)
    guid=re.search(r'guid: (\w+)',body)[1]
    if f'  - id: {key}\n' not in bindings:
        bindings+=f'  - id: {key}\n    clip: {{fileID: 8300000, guid: {guid}, type: 3}}\n'
    return file,meta,body,e

def install(key,x,source,category='Foley',profile='World',bus='SFX',loop=False,db=-23,band=(57,9400)):
    f,meta,body,e=slot(key,category,loop,profile,bus)
    x=limit_band(x,*band)
    if loop:
        # Join the tail into the head so the wrap itself is adjacent source samples.
        n=min(int(.85*rate),len(x)//6)
        q=np.linspace(0,np.pi/2,n)
        if x.ndim==2:q=q[:,None]
        x=np.concatenate((x[n:-n],x[-n:]*np.cos(q)+x[:n]*np.sin(q)))
    else:
        n=min(140,len(x)//4)
        x[:n]*=np.linspace(0,1,n)
        n=min(2300,len(x)//4)
        x[-n:]*=np.linspace(1,0,n)
    x*=10**(db/20)/max(np.std(x),1e-7)
    x=.69*np.tanh(x/.69)
    assert np.isfinite(x).all() and np.max(abs(x))>.018,key
    long=len(x)>rate*9
    compressed=len(x)>rate*1.6
    for k,val in dict(loadType=2 if long else int(compressed),sampleRateSetting=0,sampleRateOverride=rate,
                      compressionFormat=int(compressed),quality=.67,preloadAudioData=int(not long),
                      loadInBackground=int(long),forceToMono=int(x.ndim==1),normalize=0).items():
        body=re.sub(r'(?m)^(\s*'+k+r': ).*$',r'\g<1>'+str(val),body)
    sf.write(f,x,rate,subtype='PCM_16')
    meta.write_text(re.sub(r'(?m)^  userData:.*$', '  userData: Harrow Foley',body))
    e['seconds']=round(len(x)/rate,4)
    e['loop']=loop
    outputs[key]=dict(path=str(f),sha256=hashlib.sha256(f.read_bytes()).hexdigest())
    manifest.append([key,str(f),source,e['seconds'],int(loop),e['profile'],e['bus'],round(20*np.log10(np.max(abs(x))),2)])

def sample(key,speed=1,seconds=None,start=0):
    a=read(key).mean(axis=1)
    a=a[round(start*rate):]
    if not start:
        loc=np.where(abs(a)>np.max(abs(a))*.04)[0]
        a=a[max(0,loc[0]-400):loc[-1]+1300]
    if seconds:a=a[:round(rate*seconds)]
    if speed!=1:a=signal.resample_poly(a,100,round(speed*100))
    return a/np.max(abs(a))

def hit(id,*parts,db=-22,top=8200,**options):
    layers=[]
    for p in parts:
        if isinstance(p,str):p=(p,)
        name,offset,gain,speed,length,start=(*p,*[0,1,1,None,0][len(p)-1:])
        y=sample(name,speed,length,start)
        n=round(offset*rate)
        if length:y[-min(len(y),1400):]*=np.linspace(1,0,min(len(y),1400))
        layers.append((n,y*gain))
    x=np.zeros(max(n+len(y) for n,y in layers))
    for n,y in layers:x[n:n+len(y)]+=y
    install(id,x,str(parts),db=db,band=(53,top),**options)

def coastal_air(key):
    # The field recording contains bystanders. Generate independent turbulent
    # layers offline so the tower, open coast and coat rumble share no voices.
    tower=key=='ambience.tower.wind'
    low=key=='crane.rumble'
    rng=np.random.default_rng(328 if low else 751 if tower else 432)
    n=rate*37
    t=np.arange(n)/rate
    def gust(points):
        return .5+.5*np.sin(np.interp(t,np.linspace(0,37,points),rng.uniform(-2,2,points)))
    def air(lo,hi):
        a=limit_band(rng.standard_normal(n),lo,hi)
        return a/a.std()
    wash=air(55,300)*(.35+.6*gust(11)+.21*gust(54))
    if not low:
        wash+=air(240,1350)*(.12+.18*gust(18))
        wash+=air(850,5700)*(.05+.11*gust(33))
        if tower:
            wash+=air(312,338)*(.02+.08*gust(9))
    if tower or low:return wash[:,None]
    side=air(140,2600)*(.10+.17*gust(22))
    return np.stack((wash+side,wash-side),axis=1)

def bed(key,name,db=-24,lo=55,hi=6800,speed=1,mono=False,**options):
    x=coastal_air(key) if name=="coastal_air" else read(name).copy()
    if mono:x=x.mean(axis=1)
    if speed!=1:x=signal.resample_poly(x,100,round(100*speed),axis=0)
    install(key,x,name,loop=True,db=db,band=(lo,hi),**options)

def steps():
    for material in ['wood','metal','stone','wetstone','water','gravel','sand','plank','grass','mud','concrete']:
        for m,(mode,speed,db) in enumerate([('walk',1,-22),('sprint',1.08,-21),('crouch',.92,-25),('takeoff',1.14,-24),('land',.83,-20)]):
            for i in [0,1]:
                stone='Stone'+'LR'[i]+str(1+m%3)
                soft='Sand'+'LR'[i]+str(1+m%3)
                wet='rd_footstep_wet_0'+str(1+(i+m)%3)
                wood='rd_footstep_wood_0'+str(1+(i+2*m)%4)
                base,layer,gain={
                    'stone':(stone,'rd_footstep_0'+str(i+1),.21),
                    'wood':(wood,'wood_hit_0'+str(i+3),.23),
                    'plank':(wood,'wood_misc_0'+str(i+3),.43),
                    'metal':(stone,'metal_sheet_0'+str(i+1),.38),
                    'gravel':(soft,'rd_stones_0'+str(1+(i+m)%3),.62),
                    'concrete':('rd_footstep_0'+str(i+1),stone,.53),
                    'sand':(soft,'cloth'+str(1+i),.19),
                    'grass':(soft,'rd_stones_0'+str(i+1),.21),
                    'wetstone':(stone,wet,.52),
                    'mud':(wet,soft,.8),'water':(wet,'rd_loop_water_02',.39)
                }[material]
                hit(f'footstep.{material}.{mode}.0{i+1}',(base,0,1,speed,.51),
                    (layer,.033,gain,speed*(.79 if material in ['metal','plank','mud'] else 1.02),.31),
                    ('cloth'+str(1+(i+m)%4),.017,.07,1,.23),db=db,top=4500 if mode=='crouch' else 7800,
                    category='Footsteps',profile='Footstep')

def objects():
    for cue,a,b,delay,mix,spd in [
        ('movement.cloth','cloth4','beltHandle1',.064,.23,.95),
        ('door.open','metalLatch','doorOpen_1',.106,.76,.87),
        ('door.close','wood_close_01','metalLatch',.18,.47,.88),
        ('door.creak.01','creak1','wood_cracking_03',.2,.23,.82),
        ('door.creak.02','wood_squeak_02','wood_cracking_01',.33,.38,.78),
        ('door.latch','rd_switch_02','metalClick',.09,.51,.78),
        ('door.rattle','metalLatch','wood_hit_02',.13,.67,.87),
        ('door.cellar','metal_open_01','creak2',.11,.62,.79),
        ('door.shelf','wood_misc_01','rd_stones_02',.23,.43,.6),
        ('door.slam','wood_slam_03','wood_cracking_02',.07,.26,.78),
        ('item.key.pickup','keys_02','cloth3',.06,.35,1),
        ('item.key.drop','keys_05','wood_hit_04',.04,.48,.96),
        ('item.can.pickup','metalPot2','rd_loop_water_01',.075,.43,.77),
        ('item.can.drop','metal_falling_02','rd_footstep_wet_03',.09,.42,.87),
        ('item.page.pickup','bookFlip1','cloth4',.04,.3,1.08),
        ('item.page.drop','bookFlip2','bookPlace1',.16,.25,.97),
        ('item.ledger.pickup','handleSmallLeather','bookOpen',.14,.82,.9),
        ('item.ledger.drop','bookClose','bookPlace2',.1,.49,.91),
        ('item.axe.pickup','wood_hit_06','tools_01',.09,.54,.74),
        ('item.battery.pickup','rd_items_02','metalClick',.05,.21,1.1),
        ('item.tool.pickup','tools_04','cloth3',.06,.41,.88),
        ('item.photo','bookFlip3','cloth2',.07,.45,.88),
        ('item.meal','rd_glass_03','metalPot3',.16,.32,.91),
        ('key.turn','keys_04','rd_lock_open_01',.32,.69,.94),
        ('axe.draw','beltHandle1','tools_02',.15,.42,.78),
        ('axe.stow','beltHandle2','wood_hit_02',.18,.39,.87),
        ('torch.draw','clothBelt','rd_items_01',.12,.32,.91),
        ('torch.stow','cloth3','beltHandle1',.14,.37,.86),
        ('hide.enter','cloth4','wood_cracking_03',.16,.35,.79),
        ('hide.leave','cloth2','wood_misc_04',.09,.32,.95),
        ('device.radio','rd_switch_01','rd_switch_02',.058,.4,1),
        ('device.dial','metalClick','rd_switch_02',.022,.13,1.09),
        ('device.torch.on','rd_switch_01','cloth3',.02,.12,1.02),
        ('device.torch.off','rd_switch_02','cloth4',.02,.13,.93),
        ('device.ignite','rd_switch_02','rd_air_02',.06,.74,.74),
        ('device.fuse.hinge','rd_door_02','metal_open_01',.05,.38,1.02),
        ('device.fuse.pull','rd_items_02','rd_switch_02',.06,.53,1.12),
        ('device.fuse.seat','rd_switch_01','rd_glass_04',.086,.22,.96),
        ('device.fuse.switch','rd_switch_02','metalClick',.048,.36,.86),
        ('device.fuse.live','metalLatch','wood_hit_06',.09,.42,.78),
        ('device.fuse.fault','rd_switch_02','rd_metal_02',.08,.21,.74),
        ('device.lock.wheel','metalClick','rd_items_01',.037,.15,.87),
        ('device.lock.denied','metalLatch','metal_close_01',.07,.3,.81),
        ('device.lock.open','rd_lock_open_01','keys_01',.11,.38,.93),
        ('device.tape.button','rd_switch_01','metalLatch',.052,.46,.78),
        ('device.pour.cap','metalPot1','metalClick',.18,.42,.9),
        ('device.pour','rd_loop_water_01','rd_footstep_wet_01',.02,.29,.87),
        ('device.pour.stop','rd_footstep_wet_02','metalPot3',.14,.42,.87),
        ('device.ratchet','metalLatch','metalClick',.048,.62,1.13),
        ('device.generator.sputter','rd_loop_machine_04','metal_spring_02',.26,.46,.74),
        ('device.generator.death','metal_slam_01','metal_spring_02',.09,.25,.65),
        ('device.generator.restart','metalLatch','rd_loop_machine_04',.07,.71,.83),
        ('ui.page','bookFlip2','cloth3',.03,.15,.96),
        ('ui.click','rd_switch_02','cloth1',.018,.18,1.03)]:
        low=cue in ('movement.cloth','ui.click','device.ratchet','device.lock.wheel','device.dial','device.fuse.switch')
        immediate=cue.startswith(('torch.','axe.','hide.','ui.','device.torch'))
        hit(cue,(a,0,1,spd,.17 if low else 1.45),(b,delay,mix,spd,.092 if low else .64),
            db=-28 if low else -22,top=5800 if low else 8000,
            profile='Screen' if immediate else 'World',category='UI' if cue.startswith('ui.') else 'Interactions' if cue.startswith('item.') else 'Foley')

def locations():
    for key,name,db,lo,hi,speed in [
        ('sea','swell',-22,68,6000,.86),('shore','posts',-23,78,7500,1),
        ('wind','coastal_air',-24,93,3600,.86),('rain.out','rain',-22,110,8200,.94),
        ('rain.in','window',-23,126,2500,.88),('window.storm','window',-27,210,5300,1.12),
        ('tower.wind','coastal_air',-24,110,2600,1.07),('canopy','trees',-22,130,7300,1),
        ('calm','swell',-26,96,2200,.74),('squall','posts',-21,63,2500,.65)]:
        bed('ambience.'+key,name,db,lo,hi,speed,mono=key in ['tower.wind','window.storm','canopy'],
            category='Ocean' if key=='squall' else 'Weather',bus='Ambience')
    entries['ambience.window.storm']['profile']='World'
    for key,name,db,lo,hi,speed in [
        ('device.pour.stream','rd_loop_water_03',-24,158,6200,1.04),
        ('device.generator.hum','rd_loop_machine_01',-29,59,1400,.83),
        ('device.reels','rd_loop_machine_01',-29,120,2900,1.12),
        ('device.hiss','rain',-34,1100,4800,1),
        ('drowned.window','window',-33,130,1350,.73),
        ('device.crank.gear','rd_loop_machine_04',-25,84,4100,.88),
        ('device.mechanism','rd_loop_machine_01',-25,87,1300,.73),
        ('ferry.engine','rd_loop_machine_01',-27,62,1400,.69),
        ('ferry.hull','posts',-22,98,4400,.97),
        ('crane.rumble','coastal_air',-28,64,162,.68),
        ('device.static','rain',-23,500,4900,1.37)]:
        bed(key,name,db,lo,hi,speed,mono=True)
    chain=np.zeros(round(4.2*rate))
    links=['metalClick','rd_switch_02','tools_03']
    for i,t in enumerate([.19,.39,.64,.86,1.1,1.36,1.54,1.75,2.04,2.25,2.46,2.69,2.93,3.11,3.38,3.62,3.81]):
        link=sample(links[i%3],.85+.04*(i%5),.14)
        n=round(rate*t)
        chain[n:n+len(link)]+=link*np.linspace(1,0,len(link))**2*(.47+.16*(i%4))
    install('device.crank.chain',chain,str(links),loop=True,db=-34,band=(140,4000))
    for cue,a,b in [('crane.drag','wood_hit_03','rd_footstep_wet_01'),('crane.stairs','rd_footstep_wood_03','wood_hit_01'),
        ('crane.tread','rd_footstep_wood_04','rd_footstep_wet_03'),('crane.scuff','StoneL2','rd_stones_02')]:
        hit(cue,(a,.01,1,.72,.54),(b,.115,.58,.79,.5),('cloth2',.03,.29,.75,.5),category='Enemies',profile='Footstep',db=-21,top=5300)
    for i in range(1,4):
        hit('drowned.shuffle' if i==1 else 'drowned.step'+str(i),('rd_footstep_wet_0'+str(i),0,1,.81),
            ('SandL'+str(i),.04,.49,.86),('cloth'+str(i),.12,.21,.79),category='Enemies',profile='Footstep',db=-23)
        hit('drowned.wade'+str(i),('rd_footstep_wet_0'+str(i),0,1,.82),
            ('posts',.06,.54,1.07,.59,3*i),category='Enemies',profile='Footstep',db=-21)
    hit('drowned.break',('backwash',0,1,.93,1.5,2.35),('rd_footstep_wet_01',.11,.65,.7),category='Ocean',db=-21)
    hit('drowned.retreat',('backwash',0,1,.86,3.6,1.5),('rd_loop_water_02',.2,.36,.81,1.72),db=-22)
    hit('drowned.knock','wood_hit_07',('wood_cracking_04',.11,.24),db=-22)
    hit('ferry.rope',('beltHandle1',0,1,.69),('wood_squeak_02',.14,.36,.65,.63),top=4300)
    for cue,name,spd in [('wood.groan','wood_cracking_01',.64),('stair.creak','creak3',.84),
        ('joist','wood_squeak_01',.69),('branch','wood_cracking_03',.88),('rigging','creak1',.68),
        ('leaves','cloth4',.86),('distant','rd_stones_02',.69),('cellar.pipe','metal_sheet_02',.64),
        ('tower.tick','metalClick',.64),('chain','tools_09',.78),('gullA','gullA',.93),('gullB','gullB',1),
        ('hull','wood_misc_01',.8)]:
        hit('ambience.'+cue,(name,0,1,spd,4.25),category='Ambience',bus='Ambience',db=-24,top=4300)
    for key,t in [('ambience.cellar.drip',.13),('ambience.roof.drip',2.6),('crane.drip',4.1)]:
        hit(key,('rd_loop_water_01',0,1,.96,.18,t),('rd_loop_water_02',.28,.45,.98,.13,t),db=-26)
    for i,n in enumerate('ABC'):
        for path in ['in','out']:
            key='ambience.thunder.'+path+('' if i==0 else str(i+1))
            hit(key,('thunder'+n,0,1,1,11),category='Weather',bus='Ambience',profile='Screen',
                db=-22 if path=='out' else -24,top=5700 if path=='out' else 1250)

if __name__=='__main__':
    steps()
    objects()
    locations()
    catalog.write_text(json.dumps(catalogue,indent=2,ensure_ascii=False)+'\n')
    registry.write_text(bindings)
    index.write_text(json.dumps(outputs,indent=2,ensure_ascii=False)+'\n')
    with (HERE/'DELIVERY.csv').open('w') as f:
        w=csv.writer(f,lineterminator='\n')
        w.writerow(['Cue','Asset','Layers (name, onset, relative gain, speed, trim, source offset)','Seconds','Loop','Space','Bus','Peak dBFS'])
        w.writerows(manifest)
    print(len(manifest),'cues')
