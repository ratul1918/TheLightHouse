"""The Drowned, one throat each. Raw takes in, game clips out."""
from voices import *
import os,sys
G='game/';os.makedirs(G+'Takes',exist_ok=True)
WETS=[load('src/sfx_100_v2/sfx100v2_loop_water_0%d.ogg'%i) for i in (1,2,3)]
K=[.94,.82,.80,.97,.84]; RATE=[31,24,22,34,27]; ROOM=(1.1,.16)
def T(n): return trim(load('a/'+n+'.wav'))
def cut(x,sec):                                          # end on a breath, not on a clock
    n=int(sec*R)
    if len(x)<=n: return fade(x,.01,min(.5,len(x)/R*.3))
    e=np.convolve(x**2,np.ones(4800)/4800,'same');a=int(n*.7);b=a+int(np.argmin(e[a:n]));return fade(x[:b],.01,.45)
def water(x,i,v):
    w=WETS[i%3];w=np.resize(w,len(x)); e=np.convolve(np.abs(x),np.ones(4800)/4800,'same'); return x+v*w/np.abs(w).max()*e*1.4
def throat(x,i,drive=1.7,rough=.5):
    y=low(x,K[i]); f=fold(low(x,K[i]*.97),RATE[i],.7); return add((0,crush(y,drive),1.),(.012,f,rough))
def out(name,x,lufs,peak=.9,room=ROOM,tail=.5,hi=5000):
    y=space(band(x,70),room[0],room[1],hi).mean(1); y=y[:len(x)+int(tail*R)]; y=finish(fade(y,.006,min(tail,.5)),lufs,peak); sf.write(G+name+'.wav',signal.resample_poly(y,1,2),24000,subtype='PCM_16'); return len(y)/R
MOANS={0:('d0_moan_471','d0_moan_31'),1:('d1_moan_77','d1_moan_31'),2:('d2_moan_471','d2_moan_31'),3:('d3_moan_471','d3_moan_77'),4:('d4_moan_471','d4_moan_77')}
CRY={0:('d0_cry_471','d0_cry_128'),1:('d1_cry_471','d1_cry_77'),2:('d2_cry_471','d2_cry_77'),3:('d3_cry_471','d3_cry_77'),4:('d4_cry_471','d4_cry_77')}
WARN={0:('d0_warn_471','d0_warn_77'),1:('d1_warn_471','d1_warn_77'),2:('d2_warn_471','d2_warn_77'),3:('d3_warn_471','d3_warn_77'),4:('d4_warn_471','d4_warn_77')}
GRO={0:'d0_groan_128',1:'d1_groan_128',2:'d2_groan_128',3:'d3_groan_128',4:'d4_groan_128'}
WORD={0:('d0_word1_471','d0_word2_128'),1:('d1_word1_471','d1_word2_128'),2:('d2_word1_471','d2_word1_77'),3:('d3_word1_471','d3_word2_471'),4:('d4_word1_471','d4_word2_471')}
HIT=load('src/sfx_100_v2/sfx100v2_wood_hit_03.ogg');CLOTH=load('src/RPGsounds_Kenney/OGG/cloth1.ogg')
def attack(x):                                            # start where the scream is, a gasp before it
    e=np.convolve(x**2,np.ones(2400)/2400,'same');i=int(np.argmax(e>e.max()*.35));return x[max(0,i-int(.12*R)):]
def figure(i):
    b=f'.{i}';z=low(zed(i),.95-.03*i)
    m=[cut(T(n),5.2) for n in MOANS[i]]
    out('drowned_moan_%d'%i,water(add((0,throat(m[0],i),1.),(.3,z,.35)),i,.22),-19.5); out(f'Takes/drowned.moan{b}.b',water(throat(m[1],i),i+1,.22),-19.5)
    out('drowned_moan2_%d'%i,water(throat(cut(T(GRO[i]),4.6),i,1.9,.6),i+2,.25),-19.5)
    for w,s in zip(WORD[i],'bc'): out(f'Takes/drowned.moan2{b}.{s}',water(throat(cut(T(w),6.4),i,1.4,.35),i,.16),-19,room=(1.3,.14))
    for k,n in enumerate(WARN[i]):
        x=water(throat(cut(T(n),2.4),i,2.4,.8),i,.3); u=np.linspace(.45,1,len(x)); out('drowned_warn_%d'%i if k==0 else f'Takes/drowned.warn{b}.b',x*u,-17.5)
    for k,n in enumerate(CRY[i]):
        x=attack(T(n));x=fade(x[:int(1.7*R)],.002,.5);y=add((.03,crush(low(x,K[i]*1.04),4),1.),(.04,fold(low(x,K[i]*.75),RATE[i]+6,.8),.6),(0,low(HIT,.45),.6),(0,CLOTH,.4),(.03,WETS[i%3][:int(1.2*R)]*np.exp(-np.arange(int(1.2*R))/R*3),.45))
        out('drowned_grab_%d'%i if k==0 else f'Takes/drowned.grab{b}.b',y,-14.5,.93,(.7,.1),.3,6500)
    for k,n in enumerate((CRY[i][1],WARN[i][1])):          # teeth and a wet breath at the neck
        x=attack(T(n));x=fade(x[int(.25*R):int(1.15*R)],.02,.4);y=add((0,fold(low(x,K[i]*.9),17+2*i,.8),1.),(0,WETS[(i+k)%3][int(.4*R):int(1.3*R)],.35));out('drowned_click_%d'%i if k==0 else f'Takes/drowned.click{b}.b',y,-18.5,room=(.6,.08),tail=.25)
if __name__=='__main__':
    for i in map(int,sys.argv[1:] or '01234'): figure(i); print('figure',i)
