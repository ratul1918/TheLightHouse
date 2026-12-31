"""Crane at night, and by day; Daniel hurt."""
from shape import *; import glob
C=.86
def night(x,drive=2.2,rough=.55,z=0): 
    y=low(x,C); p=[(0,crush(y,drive),1.),(.01,fold(low(x,C*.92),29,.75),rough),(.02,band(low(x,C*.5),None,420),.4)]
    if z: p.append((.1,low(zed(z),.8),.3))
    return fade(add(*p)[:len(y)+int(.25*R)],.004,.4)
RM=(1.6,.2)
def o(n,x,l,pk=.93,room=RM,tail=.7,hi=5200): print(n,round(out(n,x,l,pk,room,tail,hi),1))
def lead(x,sec,end=.6): x=attack(x); return fade(x[:int(sec*R)],.004,end)
o('crane_boss_spotted',night(lead(T('c_roar_5'),2.6),3.4,.7,2),-14)
o('Takes/crane.boss.spotted.b',night(lead(T('c_roar_18'),2.8),3.2,.7,4),-14)
o('Takes/crane.boss.spotted.c',night(lead(T('c_get_471'),2.7),2.6,.45),-14.5)
o('crane_boss_hurt',night(lead(T('c_pain_471'),1.5,.5),3.,.6),-15,tail=.4);o('Takes/crane.boss.hurt.b',night(lead(T('c_pain_77'),1.6,.5),3.,.6),-15,tail=.4)
o('crane_boss_inhale',night(fade(T('c_breath_77')[:int(1.1*R)],.08,.25),1.6,.4),-19,tail=.3);o('Takes/crane.boss.inhale.b',night(fade(T('c_breath_128')[:int(1.2*R)],.08,.3),1.6,.4),-19,tail=.3)
o('Takes/crane.boss.know.b',night(cut(T('c_know_77'),6),1.7,.4),-18);o('Takes/crane.boss.know.c',night(cut(T('c_sob_471'),7),1.6,.35),-19)
def loop(x,sec,l,n):                                    # breath in, breath out, and round again
    k=int(.5*R);y=night(x,1.7,.5);y=space(band(y,70),RM[0],.14,4200).mean(1)[:int(sec*R)+k];w=np.sin(np.linspace(0,np.pi/2,k));z=y[:-k].copy();z[:k]=z[:k]*w+y[-k:]*w[::-1];z=finish(z,l,.9);sf.write(G+n+'.wav',signal.resample_poly(z,1,2),24000,subtype='PCM_16');print(n,len(z)/R)
loop(T('c_breath_128'),6.5,-21,'crane_boss_breath');loop(T('c_breath_77'),4.0,-21,'BreathDeep')
day=lambda x:add((0,crush(low(x,.95),1.3),1.))
o('crane_spotted',day(lead(T('c_day_77'),2.6,.4)),-17,room=(1.2,.12));o('Takes/crane.spotted.b',day(lead(T('c_day_471'),2.8,.4)),-17,room=(1.2,.12))
# Daniel: close, dry, hardly touched
def dn(n,k,l,sec=9,end=.15):
    x=trim(load(f'd/{k}.wav'));x=fade(x[:int(sec*R)],.004,min(end,len(x)/R*.4));x=finish(space(band(x,85),.4,.05,5000).mean(1),l,.9);sf.write(G+n+'.wav',signal.resample_poly(x,1,2),24000,subtype='PCM_16')
if glob.glob('d/*.wav'):
    for k in sorted(glob.glob('d/*.wav')): k=k[2:-4];dn('D_'+k,k,-18)
