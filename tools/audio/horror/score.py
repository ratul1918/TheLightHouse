"""The whole score from recorded instruments. python score.py out name..."""
from kit import *
import glob,re,functools,sys
V='VSCO-2-CE/';ST=V+'Strings/';P=V+'VSCO 1 Percussion/';C='VCSL/'
N={'C':0,'C#':1,'D':2,'D#':3,'E':4,'F':5,'F#':6,'G':7,'G#':8,'A':9,'A#':10,'B':11}
g=np.random.default_rng(5)
@functools.lru_cache(None)
def bank(folder,must='',up=2):
    b={}
    for f in sorted(glob.glob(glob.escape(folder)+'/*.wav')):
        m=re.search(r'_([A-G]#?)(\d)_',f)
        if m and must in f: b.setdefault(N[m[1]]+12*(int(m[2])+up),[]).append(f)
    return b
@functools.lru_cache(None)
def organ():
    b={}
    for f in glob.glob(V+'Keys/Organ/Quiet/*.wav'):
        m=re.search(r'(Pedal|Man3)Quiet_(\d+)',f); b.setdefault(int(m[2])-(28 if m[1]=='Pedal' else 86),[]).append(f)
    return b
@functools.lru_cache(120)
def raw(f):
    x=load(f,False);e=np.abs(x).max(1);i=np.argmax(e>e.max()*.03);x=x[max(0,i-100):];return x/np.abs(x).max()
def pick(b,midi):
    k=min(b,key=lambda n:abs(n-midi)); return speed(raw(b[k][g.integers(len(b[k]))]),2**((midi-k)/12))
def hold(x,dur):                                             # longer than the bow: rejoin inside the steady middle
    n=int(dur*R)
    while len(x)<n:
        a,b=int(.3*len(x)),int(.8*len(x)); k=int(.12*len(x)); w=np.sin(np.linspace(0,np.pi/2,k))[:,None]
        x=np.concatenate([x[:b-k],x[b-k:b]*w[::-1]+x[a:a+k]*w,x[a+k:]])
    return x[:n]
SETS=dict(vc=(ST+'Cello Section/susvib','_v1_'),VC=(ST+'Cello Section/susvib','_v3_'),vct=(ST+'Cello Section/trem','_v1_'),VCT=(ST+'Cello Section/trem','_v2_'),vcs=(ST+'Cello Section/spic','_v1_'),VCS=(ST+'Cello Section/spic','_v2_'),
 cb=(ST+'Solo Contrabass/SusNV','_v1_'),CB=(ST+'Solo Contrabass/SusNV','_v3_'),cbt=(ST+'Solo Contrabass/Trem',''),cbs=(ST+'Solo Contrabass/Spic',''),cbp=(ST+'Solo Contrabass/Pizz',''),
 va=(ST+'Viola Section/susvib','_v1_'),VA=(ST+'Viola Section/susvib','_v2_'),vat=(ST+'Viola Section/trem',''),vas=(ST+'Viola Section/spic',''),vn=(ST+'Violin Section/susVib','_v1'),VN=(ST+'Violin Section/susVib','_v2'),
 vnt=(ST+'Violin Section/Trem','_v1'),VNT=(ST+'Violin Section/Trem','_v2'),vns=(ST+'Violin Section/Spic',''),sv=(ST+'Solo Violin/Arco Vib','_p',1),svt=(ST+'Solo Violin/Trem','_v1_'),SVT=(ST+'Solo Violin/Trem','_v2_'),
 ps=(C+'Chordophones/Zithers/Psaltery, Bowed and Plucked/LongBow','',2),bell=(C+'Idiophones/Struck Idiophones/Tubular Bells 1','_p',1))
def note(s,m,dur,a=.003,rel=.12): 
    b=organ() if s=='org' else bank(*SETS[s]); return fade(hold(pick(b,m),dur),a,min(rel,dur*.6))
def gl(k,dur,down=1.,a=1.5,b=2.):
    f=sorted(glob.glob(C+'Idiophones/Friction Idiophones/Wine Glasses/Sustains/Slow/*.wav'))[k%4]; return fade(hold(speed(raw(f),down),dur),a,b)
def pc(p,k=1.): return speed(raw(P+p),k)
GG='varMetal/Gong/';BD='drums/bass/'
class Take:
    def __init__(s,L,loop): s.L,s.loop,s.o=L,loop,np.zeros((int((L+14)*R),2))
    def put(s,x,t,v=1,pan=0): place(s.o,x,t,v,pan)
    def done(s,name,lufs,wet=.25,rev=2.2,mid=.3,dark=5000,tail=2.5):
        x=band(s.o,34); x=space(x,rev,wet,dark); x=x+mid*band(x,260,3400,1); n=int(s.L*R)
        if s.loop:                                           # what rings past the end belongs to the beginning
            y=x[:n].copy(); r=x[n:n+n]; y[:len(r)]+=r; y=finish(y,lufs,.9)
        else: y=fade(finish(x[:n+int(tail*R)],lufs,.93),.001,tail)
        save(OUT+'/'+name+'.wav',y)
def bend(x,a,b): i=np.cumsum(np.linspace(a,b,int(len(x)/((a+b)/2)))).clip(0,len(x)-1); return np.stack([np.interp(i,np.arange(len(x)),x[:,c]) for c in (0,1)],1)

def exposed():                                               # 14 bars at 140: he is seen
    q=60/140;s=q/4;bar=4*q;T=Take(24,True);D=38
    root=[0,0,1,0,0,1,-1,6,0,0,3,1,6,5]; acc=[1,0,.45,1,0,.45,1,.5,1,0,.45,1,.6,.45,1,.7]; alt=[1,.4,1,0,1,.4,0,1,.4,1,0,1,1,.5,1,.8]
    for b,r in enumerate(root):
        t0=b*bar;h=.72+.28*((b%7)/6);A=alt if b in(6,7,12,13) else acc
        for i,a in enumerate(A):
            t=t0+i*s+abs(g.normal(0,.003))
            if a:
                T.put(note('cbs',D+r,.34),t,.62*a*h,-.15);T.put(note('VCS',D+12+r+(1 if b%7>3 and i%8==6 else 0),.26),t,.6*a*h,.2)
            else: T.put(note('vcs',D+12+r,.2),t,.22*h,.35)
            if b%7>=3 and i%2==0: T.put(note('vas',D+24+r+[0,1,0,3,0,1,6,1][i//2],.2),t,.4*h,-.45)
            if b>=10: T.put(note('vns',D+36+r+[0,1,3,1][i%4],.16),t,.2*h,.5)
        for i,v in ((0,1),(6,.7),(12,.55)): T.put(pc(BD+'bdrum_muted_fff_1.wav')[:int(.9*R)],t0+i*s,.6*v*h)
        k=b%7//2
        for n,p in ((50+k,-.5),(51+k,.5)): T.put(note('VCT',n,bar+.2,.02,.25),t0,.25*h,p)
        if b%7>=1:
            for n,p in ((74+k,-.7),(75+k,.7),(80+k,0)): T.put(note('VNT',n,bar+.2,.03,.25),t0,.16*h,p)
    T.put(pc(BD+'bdrum_fff_1.wav'),0,.9);T.put(pc(BD+'bdrum_fff_2.wav'),7*bar,.9)
    T.put(fade(pc(GG+'gong_scrape_2.wav',.6)[:5*R],.02,1.5),7*bar,.45,.4);T.put(fade(pc(GG+'gong_roll_medium_ff.wav')[:6*R],.3,1),24-5,.3,-.2)
    T.done('music_exposed',-16,.16,1.4,.35)
def tension():                                               # something is looking: a pulse that misses beats
    T=Take(24,True)
    for t in (0,.62,3.1,3.72,6.2,6.75,8.9,12,12.62,14.8,17.9,18.5,20.7,21.2): T.put(pc(BD+'bdrum_muted_mf_1.wav',.85),t,.6*(1 if t%3.1<.3 else .6))
    for t,n in ((0,40),(3.1,40),(8.9,41),(12,40),(17.9,46),(20.7,41)): T.put(note('cbp',n,1.6,.002,.8),t,.7,-.1)
    for t,n,d in ((0,52,6.5),(6,53,6.5),(12,52,6.5),(18,55,6.4)): T.put(note('vct',n,d,.8,1.2),t,.42,-.4);T.put(note('vct',n+1,d,1.6,1.2),t,.34,.4)
    for t,n in ((4,76),(10.5,77),(16.4,82)): T.put(note('svt',n,4.6,1.8,1.6),t,.2,.6)
    T.put(fade(pc(GG+'gong_scrape_1.wav',.5)[:6*R],.4,2),8,.22,-.5);T.put(fade(pc(GG+'gong_scrape_3.wav',.45)[:6*R],.5,2),19.5,.2,.6)
    T.put(note('cb',28,12.4,1.5,1.5),0,.45);T.put(note('cb',29,12.4,1.5,1.5),12,.45)
    T.done('music_tension',-20,.28,2.2,.35)
def unease():                                                # the house: glass and one far string
    T=Take(32,True)
    for k,(t,d,dn) in enumerate(((0,11,.5),(5,10,.53),(13,12,.5),(20,11.5,.56))): T.put(gl(k,d,dn),t,.42,(-.6,.5,-.2,.7)[k])
    for t,n,d in ((3,81,4.5),(17,82,4),(26,80,5)): T.put(bend(note('sv',n,d,1.3,1.8),1,.985),t,.10,.4)
    for t,n in ((8,74),(9.6,73),(23,75)): T.put(bend(note('ps',n,3.4,.4,1.8),.5,.49),t,.16,-.5)
    T.put(note('cb',33,9,2.5,3),11,.3);T.put(note('cb',34,8,2.5,3),24.5,.26)
    T.put(fade(pc(GG+'gong_hit_ppp.wav',.4)[:8*R],.02,4),0,.22);T.done('music_unease',-23,.5,3.6,.3,4200)
def storm():                                                 # Act III: weight moving in the walls
    T=Take(32,True)
    for t,n,d in ((0,28,9),(8,29,9),(16,28,9),(24,34,8.5)): T.put(note('CB',n,d,1.6,2),t,.5,-.2);T.put(note('cbt',n+12,d,2.4,2),t,.24,.3)
    for t in (1,10.4,19,27.2): T.put(fade(pc(BD+'bdrum_roll_quieter.wav',.8),.5,1.5),t,.34)
    T.put(fade(pc(GG+'gong_roll_long_f.wav',.55)[:9*R],2.5,3),6,.24,.4);T.put(fade(pc(GG+'gong_scrape_2.wav',.35)[:7*R],1,3),21,.26,-.5)
    for t,n in ((4.5,58),(13,59),(22.5,64)): T.put(bend(note('vat',n,5,1.6,2),1,.97),t,.2,.5)
    T.done('music_unease_storm',-22,.38,3,.35,4200)
def memory():                                                # Acts IV and V: a chapel organ that half remembers the tune
    T=Take(32,True)
    for t,ns in ((0,(38,57)),(8,(38,58)),(16,(34,57)),(24,(33,55))):
        for n in ns: T.put(note('org',n,8.8,1.2,1.6),t,.36)
    for t,n,d in ((3,69,1.6),(4.5,67,1),(5.4,65,2.6),(12.2,67,1.3),(13.4,67,1),(14.3,65,3),(20.5,69,1.4),(21.8,72,4)): T.put(bend(note('ps',n,d+1.2,.25,1.2),.5,.497),t,.2,.3)
    T.put(note('va',50,10,2.5,3),5,.17,-.5);T.put(note('va',51,9,2.5,3),18,.14,.5);T.put(gl(2,12,.5),9,.24,.6);T.put(gl(0,10,.53),21,.22,-.6)
    T.done('music_unease_memory',-22,.45,3.6,.35,4200)
TUNE=[(65,.5),(67,.5),(69,1),(69,1),(69,.5),(67,.5),(65,.5),(67,.5),(69,1),(69,.5),(67,.5),(65,2),(67,1),(67,1),(67,1.5),(65,.5),(69,1),(72,2),(72,1),
 (74,1),(74,1),(72,1),(69,1),(69,1),(69,.5),(67,.5),(65,1),(72,1),(69,1.5),(65,.5),(69,1.5),(67,.5),(67,1),(65,3)]
def farewell():                                              # the tune, at last, all the way through
    T=Take(32,True);b=31/sum(d for _,d in TUNE);t=.4
    for i,(n,d) in enumerate(TUNE):
        L=d*b; T.put(note('VC' if d>.7 else 'vc',n-12,L+.22,.07,.22),t,.5,-.15); 
        if i>=19: T.put(note('sv',n,L+.25,.12,.25),t,.17,.35)
        t+=L
    for t,ns in ((0,(41,48,57)),(7.6,(41,48,60)),(11.4,(36,52,55)),(15.4,(46,53,58)),(20,(41,48,57)),(24,(36,52,55)),(28.2,(41,48,57))):
        for n in ns: T.put(note('org',n,4.6 if t>11 else 8,.9,1.2),t,.17); 
        T.put(note('va',ns[1]+12,4.4,1,1.2),t,.12,.5)
    T.done('music_farewell',-20,.4,3,.25,5200)
# Eight moments, eight different instruments.
def s1(): # A2-B02 singing under the floor: one glass, the wrong half step under it
    T=Take(6,False);T.put(gl(1,6,.5,.8,2),0,.5,-.3);T.put(gl(1,5,.472,1.4,2),.9,.5,.3);T.put(note('cb',29,5,1.2,2),.6,.5);T.put(bend(note('sv',77,3.5,.9,1.5),1,.97),1.6,.12,.5);T.done('music_A2-B02',-20,.5,3.6)
def s2(): # A3-B02 the generator dies: everything winds down
    T=Take(6,False);T.put(pc(BD+'bdrum_fff_1.wav',.8),0,1);T.put(bend(note('VCT',57,5,.002,1),1,.45),0,.6,-.3);T.put(bend(note('VNT',75,5,.002,1),1,.42),0,.35,.4);T.put(bend(note('CB',33,4.5,.002,1),1,.6),0,.7);T.put(fade(pc(GG+'gong_hit_ff.wav',.5)[:5*R],.001,3),0,.5);T.done('music_A3-B02',-15,.28,2.6)
def s3(): # A3-B06 a foot on the stair: plucked basses climbing, then a stop
    T=Take(6,False)
    for i,(t,n) in enumerate(((0,28),(.95,29),(1.8,31),(2.55,34),(3.15,35))): T.put(note('cbp',n,1.2,.001,.5),t,.6+.1*i,-.2);T.put(pc(BD+'bdrum_muted_mp_1.wav'),t,.35+.1*i)
    T.put(note('VNT',80,2.7,2.5,.05),.9,.4,.5);T.put(note('VNT',81,2.7,2.5,.05),.9,.4,-.5);T.put(pc(BD+'bdrum_fff_2.wav',.9),3.62,1);T.put(note('VCS',38,.4),3.62,.9);T.done('music_A3-B06',-16,.3,2.4)
def s4(): # A4-B03 Marta is a tape: organ that sags like a tired reel
    T=Take(6,False)
    for n,p in ((50,-.3),(57,.3),(62,0),(65,.2)):
        x=note('org',n,5.5,.1,2);i=np.arange(len(x));w=np.cumsum(1+.012*np.sin(2*np.pi*.8*i/R)-.05*np.clip(i/R-3,0,3)).clip(0,len(x)-1);T.put(np.stack([np.interp(w,i,x[:,c]) for c in (0,1)],1),0,.4,p)
    T.put(gl(3,5,.5,1.5,2),1,.3);T.put(note('cb',38,5,1,2),.5,.4);T.done('music_A4-B03',-19,.4,3)
def s5(): # A4-B05 father: cellos open slowly on the tune's first three notes
    T=Take(8,False)
    for t,n,d in ((.2,53,1.7),(1.7,55,1.7),(3.2,57,4.6)): T.put(note('VC',n,d,.3,.8),t,.6,-.2)
    for t,n,d in ((3.2,50,4.6),(3.2,46,4.6),(4.2,65,3.6)): T.put(note('va' if n>49 else 'vc',n,d,1,1.6),t,.4,.3)
    T.put(note('cb',34,4.6,1,1.6),3.2,.4);T.done('music_A4-B05',-19,.4,3)
def s6(): # A5-B03 Crane remembers: brass-dark gong and bells under rising strings
    T=Take(7,False);T.put(fade(pc(GG+'gong_hit_mf.wav',.55)[:7*R],.001,3),0,.6);T.put(note('bell',50,5,.001,2.5),0,.35);T.put(note('bell',57,4,.001,2),2.2,.3)
    for t,n in ((.3,50),(1.7,53),(3.1,57),(4.4,62)): T.put(note('VCT',n,7-t,.6,1),t,.32,-.3);T.put(note('VA',n+12,7-t,1,1),t,.22,.3)
    T.done('music_A5-B03',-17,.32,3)
def s7(): # A5-B04 first light: violins alone, very high and warm
    T=Take(9,False)
    for t,n,d,p in ((0,53,8.5,-.3),(.8,60,7.8,.3),(1.8,65,7,-.4),(3,69,6,.4),(4.4,72,4.6,0)): T.put(note('vn' if n>=60 else 'vc',n,d,1.4,2),t,.4,p)
    T.put(note('org',41,8.5,2,2),0,.22);T.done('music_A5-B04',-20,.45,3.4)
def s8(): # A5-B06 the next keeper: one bell buoy and the last line of the tune
    T=Take(9,False);T.put(note('bell',53,6,.001,3),0,.4)
    for t,n,d in ((1,69,1.5),(2.4,67,.7),(3,67,1.2),(4.1,65,4)): T.put(note('sv',n,d,.15,.5),t,.3)
    T.put(note('org',41,7.5,1.5,2.5),1,.25);T.put(note('vc',45,4.5,1,2),4.1,.3);T.done('music_A5-B06',-20,.45,3.4)
ALL=dict(exposed=exposed,tension=tension,unease=unease,storm=storm,memory=memory,farewell=farewell,s1=s1,s2=s2,s3=s3,s4=s4,s5=s5,s6=s6,s7=s7,s8=s8)
if __name__=='__main__':
    import os;OUT=sys.argv[1];os.makedirs(OUT,exist_ok=True)
    for k in sys.argv[2:] or ALL: ALL[k]()
