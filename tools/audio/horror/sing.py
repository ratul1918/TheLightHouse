"""Put a performed line on the tune of Leave Her, Johnny: words and voice stay, timing and pitch follow the notes."""
import sys; from kit import *; import pyworld as pw
F=24000
# syllable: (source start, source end, [(midi, beats)...]) ; beats are quarter notes, tonic A2=45
def n(name): return {'F':45,'G':47,'A':49,'c':52,'d':54}[name]
L1=dict(src='t/sing_1_77.wav',syl=[(.0,.16,'F.25 G.25'),(.16,.38,'A.5'),(.38,.60,'A.5'),(.60,.88,'A.25 G.25'),(.88,1.10,'F.25 G.25'),(1.10,1.28,'A.5'),(1.28,1.58,'A.25 G.25'),(1.58,2.02,'F1'),
 (3.06,3.36,'G.5'),(3.36,3.70,'G.5'),(4.40,4.55,'G.75'),(4.55,4.70,'F.25'),(4.70,5.0,'A.5'),(5.0,5.45,'c1')])
L2=dict(src='t/sing_2_77.wav',syl=[(0,.12,'c.5'),(.12,.30,'d.5'),(.30,.60,'d.5'),(1.18,1.46,'c.5'),(1.46,1.58,'A.5'),(1.58,1.74,'A.5'),(1.74,1.92,'A.25 G.25'),(1.92,2.20,'F.5'),(3.06,3.20,'c.25'),(3.20,3.40,'c.25'),
 (3.40,3.58,'A.75'),(3.58,3.90,'F.25'),(3.90,4.04,'A.75'),(4.04,4.20,'G.25'),(4.20,4.44,'G.5'),(4.44,4.80,'F1')])
def sing(line,beat=1.12,shift=0,drift=.18,seed=1,vib=.28,breathy=0.,formant=1.,late=0.,part=None):
    import re
    g=np.random.default_rng(seed); x,r=sf.read(line['src']); x=x.astype(float); assert r==F
    fp=5.; f0,t=pw.harvest(x,F,f0_floor=60,f0_ceil=330,frame_period=fp); sp=pw.cheaptrick(x,f0,t,F); ap=pw.d4c(x,f0,t,F)
    if part: line=dict(src=line['src'],syl=line['syl'][part[0]:part[1]])
    fr=lambda s:int(s*1000/fp); idx=[];pit=[]; end=0
    lo=signal.sosfiltfilt(signal.butter(3,[110,1100],'band',fs=F,output='sos'),x); hi=signal.sosfiltfilt(signal.butter(3,3000,'high',fs=F,output='sos'),x); en=lambda q:np.convolve(q**2,np.ones(480)/480,'same')[::int(F*fp/1000)]
    env=en(lo)/(1+6*en(hi)/(en(lo)+1e-9)); hiss=en(hi)>1.2*en(lo)
    for a,b,notes in line['syl']:
        ns=[(n(m[0]),float(m[1])*beat*(1+late*g.uniform(-1,1))) for m in re.findall(r'([A-Za-z])([\d.]+)',notes)]
        dur=sum(d for _,d in ns); T=fr(dur); i0,i1=fr(a),min(fr(b),len(f0)-2); S=i1-i0
        # the loudest part of the syllable is its vowel; only that is held
        v=i0+int(np.argmax(env[i0:i1][int(S*.25):max(int(S*.25)+1,int(S*.85))]))+int(S*.25)
        on=v-i0; off=max(1,int((i1-v)*.8)); on=min(on,T//3); off=min(off,T//3); hold=T-on-off
        seg=np.concatenate([np.linspace(i0,v-2,on),v+2.2*np.sin(np.linspace(0,hold*fp/1000*2*np.pi*.9,hold)),np.linspace(v+2,i1,off)])
        idx.append(np.clip(seg,0,len(f0)-1))
        for m,d in ns: pit+= [m]*fr(d)
        pit=pit[:sum(map(len,idx))]; pit+=[pit[-1]]*(sum(map(len,idx))-len(pit))
    idx=np.concatenate(idx); pit=np.array(pit,float)+shift; N=len(idx)
    k=np.hanning(23);k/=k.sum(); pit=np.convolve(np.pad(pit,11,'edge'),k,'valid')            # slides between notes
    slow=np.interp(np.arange(N),np.arange(N//80+2)*80,g.standard_normal(N//80+2))*drift
    tt=np.arange(N)*fp/1000; last=np.r_[True,np.abs(np.diff(pit))>.02]; since=tt-np.maximum.accumulate(np.where(last,tt,0))
    v=np.sin(2*np.pi*np.cumsum((5.0+.3*slow)*fp/1000))*vib*np.clip((since-.25)/.4,0,1)
    j=idx.astype(int); w=(idx-j)[:,None]; J=np.minimum(j+1,len(f0)-1)
    S=np.exp((1-w)*np.log(sp[j]+1e-12)+w*np.log(sp[J]+1e-12)); A=(1-w)*ap[j]+w*ap[J]
    if formant!=1:
        kk=np.arange(S.shape[1]); q=np.clip(kk/formant,0,S.shape[1]-1); q0=q.astype(int); q1=np.minimum(q0+1,S.shape[1]-1); S=np.exp(np.log(S[:,q0])*(1-(q-q0))+np.log(S[:,q1])*(q-q0))
    lowb=S[:,3:40].sum(1); voiced=(lowb>lowb.max()*3e-4)&~hiss[np.minimum(j,len(hiss)-1)]; f=440*2**((pit+slow+v-69)/12)*voiced
    A=np.clip(A*.8+breathy,1e-4,1); 
    y=pw.synthesize(f,np.ascontiguousarray(S),np.ascontiguousarray(A),F,fp)
    # leave a breath between the halves
    return signal.resample_poly(y,2,1)
if __name__=='__main__':
    a=sing(L1); b=sing(L2,seed=2); v=np.concatenate([fade(a,.01,.45),np.zeros(int(.5*R)),fade(b,.01,.8)])
    save('verse_dry.wav',finish(v,-19.5))
    save('verse_near.wav',finish(space(band(v,85),1.6,.22,4500),-19.5))
