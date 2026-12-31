"""Leave Her, Johnny through the game: Crane near, Crane through a floor, the Drowned out of step."""
from sing import *; from voices import fold,crush
import os
os.makedirs('game/Takes',exist_ok=True)
def out(n,y,lufs,rate=24000):
    y=finish(y,lufs); sf.write('game/'+n+'.wav',signal.resample_poly(y,1,2),rate,subtype='PCM_16'); print(n,round(len(y)/R,1),flush=True)
CR=dict(formant=.95,breathy=.03); quiet=lambda s:np.zeros(int(s*R)); breath=None
def join(*p): return np.concatenate(p)
def mono(x,s,w,d): return space(x,s,w,d).mean(1)
def near(x): return mono(band(x,80),.9,.12,5200)
def floor(x): y=band(band(x,75),None,900,3); return mono(y+.12*band(x,900,2400),2.8,.55,1500)
a=sing(L1,1.2,-1,**CR); b=sing(L2,1.2,-1,seed=2,**CR); tag=sing(L1,1.25,-1,part=(8,14),seed=4,**CR); end=sing(L2,1.3,-1,part=(8,16),seed=5,**CR)
hum=lambda x:band(band(x,80),None,1000,3)+.2*x                     # mouth nearly shut
broken=sing(L1,1.35,-3,seed=6,drift=.55,vib=.45,part=(8,14),**CR)
open_=sing(L1,1.2,-1,part=(0,8),seed=4,**CR)
out('Voice_Crane_CellarShanty',floor(fade(a,.05,.8)),-20)
out('CRANE_HUM_01',near(fade(tag,.04,.5)),-20)
out('CRANE_HUM_02',near(fade(crush(broken,2)*.8+.4*fold(broken,23,.6),.04,.6)),-20)
out('CRANE_HUM_03',floor(fade(hum(open_),.05,.6)),-21)
out('CRANE_HUM_04',near(fade(end,.05,.7)),-19.5)
out('crane_hum_searching',near(fade(.7*broken+.5*fold(low if 0 else broken,25,.7),.04,.6)),-20)
# The Drowned: five throats, each late and each wrong
V=[(-1,.96,.00),(-1.28,.90,.10),(-13+12-.75,.88,.16),(11.2,1.16,.13),(-.6,.93,.2)]
def choir(part,line,beat=1.45):
    vs=[(sing(line,beat*(1+.03*i),sh,seed=20+i,drift=.2,vib=.4,breathy=.05,formant=f,late=.10,part=part),.18*i) for i,(sh,f,_) in enumerate(V)]
    n=max(len(v)+int(t*R) for v,t in vs);o=np.zeros((n,2))
    for i,(v,t) in enumerate(vs): place(o,fade(v,.05,.8)/np.abs(v).max(),t,[.7,.6,.55,.42,.6][i],[-.1,-.6,.6,.3,-.35][i])
    return o
c1=choir((8,14),L1);c2=choir((8,16),L2)
wash=load('src/sfx_100_v2/sfx100v2_loop_water_02.ogg'); 
def far(o,wet=.42): y=space(band(o,90),3.2,wet,3600).mean(1); w=np.resize(wash,len(y))*np.minimum(1,np.arange(len(y))/R/1.); return fade(y/np.abs(y).max()+.05*w/np.abs(w).max(),.2,2)
lure=far(np.concatenate([c1,np.zeros((int(.4*R),2)),c2])); out('DROWNED_LURE_SUNG',lure,-20); out('Takes/drowned.sing.b',far(c1),-20)
