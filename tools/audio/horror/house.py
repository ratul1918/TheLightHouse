"""An old house under load: real creaks, hinges, knocks and struck metal, slowed until they have weight."""
from kit import *; import os
os.makedirs('game/Takes',exist_ok=True); g=np.random.default_rng(8)
S='src/';K=S+'RPGsounds_Kenney/OGG/';W=S+'100-CC0-wood-metal-SFX/';X=S+'sfx_100_v2/';P='VSCO-2-CE/VSCO 1 Percussion/'
def bend(x,a,b): return np.interp(np.cumsum(np.linspace(a,b,int(len(x)/((a+b)/2)))).clip(0,len(x)-1),np.arange(len(x)),x)
def out(n,o,lufs,rev=1.8,wet=.28,dark=3600,tail=1.): y=space(band(o,42),rev,wet,dark).mean(1);y=fade(y[:len(o)+int(tail*R)],.004,tail);y=finish(y,lufs,.85);sf.write('game/'+n+'.wav',y,R,subtype='PCM_16');print(n,round(len(y)/R,1))
SRC=[load(K+f) for f in('creak1.ogg','creak2.ogg','doorOpen_1.ogg','doorOpen_2.ogg')]+[load(W+'wood_squeak_01.ogg'),load(X+'sfx100v2_door_03.ogg'),load(X+'sfx100v2_wood_03.ogg')]
SRC=[x/np.abs(x).max() for x in SRC]
def lay(L,parts):
    o=np.zeros(int(L*R))
    for i,at,a,b,v,hi in parts: x=fade(band(bend(SRC[i],a,b),45,hi),.08,.4);k=int(at*R);n=min(len(x),len(o)-k);o[k:k+n]+=v*x[:n]
    return o
out('ambience_wood_groan',lay(6.6,[(1,.1,.30,.17,1,2600),(4,1.2,.16,.10,.5,2600),(0,2.6,.24,.36,.8,3000),(3,3.4,.33,.26,.55,1800)]),-21)
out('Takes/ambience.wood.groan.b',lay(5.6,[(0,.1,.17,.12,1,2200),(5,1.8,.22,.30,.7,1900),(1,3.0,.40,.22,.6,2800)]),-21)
out('Takes/ambience.wood.groan.c',lay(6.2,[(3,.1,.20,.15,.9,1500),(4,2.2,.11,.17,.6,2600),(1,3.7,.26,.35,.8,2400)]),-21)
out('ambience_joist',lay(2.4,[(0,.05,.5,.34,1,3000),(6,.7,.4,.35,.6,1600)]),-21,1.3);out('Takes/ambience.joist.b',lay(2.6,[(1,.05,.55,.38,1,3000),(6,1.3,.33,.33,.5,1500)]),-21,1.3);out('Takes/ambience.joist.c',lay(2.2,[(4,.05,.32,.25,1,3200)]),-21,1.3)
out('ambience_stair_creak',lay(1.5,[(0,.02,.8,.55,1,4200)]),-21,1.2,.2);out('Takes/ambience.stair.creak.b',lay(1.6,[(1,.02,.85,.6,1,4200)]),-21,1.2,.2);out('Takes/ambience.stair.creak.c',lay(1.5,[(2,.02,.62,.5,1,3600)]),-21,1.2,.2)
A=str(__import__("pathlib").Path(__file__).resolve().parents[3])+"/Assets/_Project/Audio/Footsteps/footstep_plank_"
step=[load(A+f+'.wav') for f in('walk_01','walk_02','land_01','crouch_01')]
def steps(ts,k):
    o=np.zeros(int((ts[-1][0]+1.4)*R))
    for j,(t,v) in enumerate(ts): x=band(speed(step[j%4]/np.abs(step[j%4]).max(),k),None,700);c=.18*band(bend(SRC[j%2],.6,.5),300,1800);i=int(t*R);o[i:i+len(x)]+=v*x; c=c[:int(.6*R)];o[i:i+len(c)]+=v*fade(c,.05,.3)*(j%2)
    return o
out('ambience_steps_above',steps([(.1,.7),(.95,.8),(1.8,.85),(2.7,.9),(4.6,1)],.62),-23,1.4,.35,1400);out('Takes/ambience.steps.above.b',steps([(.1,.8),(1.3,.8),(2.5,.9),(2.95,.6)],.56),-23,1.4,.35,1400)
kn=load(X+'sfx100v2_wood_hit_03.ogg');kn/=np.abs(kn).max()
def knock(ts,k):
    o=np.zeros(int((ts[-1][0]+1.2)*R))
    for t,v in ts: x=band(speed(kn,k),None,900);i=int(t*R);o[i:i+len(x)]+=v*x[:len(o)-i]
    return o
out('ambience_knock_below',knock([(.05,1),(.62,.8),(1.2,.95)],.45),-21,2.2,.4,1200);out('Takes/ambience.knock.below.b',knock([(.05,.7),(2.0,1)],.38),-21,2.4,.45,1100)
gs=[load(P+'varMetal/Gong/gong_scrape_%d.wav'%i) for i in(1,2,3)];mo=load(W+'metal_open_01.ogg')
def metal(i,k,L): x=speed(gs[i]/np.abs(gs[i]).max(),k)[:int(L*R)];x=fade(band(x,70,2600),.3,1.5);y=band(bend(mo/np.abs(mo).max(),.3,.22),80,2200)[:len(x)];x[:len(y)]+=.7*y;return x
out('ambience_metal_bend',metal(1,.42,5),-22,2.6,.4);out('Takes/ambience.metal.bend.b',metal(0,.36,5.5),-22,2.6,.4);out('Takes/ambience.metal.bend.c',metal(2,.5,4.5),-22,2.6,.4)
bd=[load(P+'drums/bass/'+f) for f in('bdrum_mp_1.wav','bdrum_p_1.wav')]
out('ambience_distant',fade(band(speed(bd[0]/np.abs(bd[0]).max(),.5),40,700),.004,1.5)[:int(4*R)],-24,4,.8,900,2);out('Takes/ambience.distant.b',lay(5,[(3,.1,.14,.10,1,700),(5,2,.15,.12,.8,600)]),-25,4,.8,900,2)
