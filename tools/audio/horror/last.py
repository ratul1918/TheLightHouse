"""Whispers, wet breaths, and everything copied to its place in the game."""
from shape import *; import glob,shutil,uuid,re,hashlib
P=str(__import__("pathlib").Path(__file__).resolve().parents[3])+"/Assets/_Project/"; RA=P+'Resources/Audio/'; TK=RA+'Takes/'; g=np.random.default_rng(4)
def hush(x,k=1.):                                        # keep the mouth, take away the voice
    f,t,Z=signal.stft(low(x,k),R,nperseg=1536,noverlap=1152);M=np.abs(Z);w=np.ones(13)/13
    E=np.apply_along_axis(lambda c:np.convolve(c,w,'same'),0,M);_,y=signal.istft(E*np.exp(2j*np.pi*g.random(E.shape)),R,nperseg=1536,noverlap=1152);y=band(y,500,6500);return y/np.abs(y).max()
def wsp(n): return hush(cut(T(n),5))
def mixl(ps):
    n=max(int(a*R)+len(x) for a,x,_ in ps);o=np.zeros(n)
    for a,x,v in ps: o[int(a*R):int(a*R)+len(x)]+=v*x
    return o
out('ambience_whisper',wsp('d3_word1_471'),-26,room=(1.6,.3),hi=6000);out('Takes/ambience.whisper.b',wsp('d0_word1_471'),-26,room=(1.6,.3),hi=6000);out('Takes/ambience.whisper.c',wsp('d1_word1_471'),-26,room=(1.6,.3),hi=6000);out('Takes/ambience.whisper.d',wsp('d3_word2_471'),-26,room=(1.6,.3),hi=6000)
out('DROWNED_WHISPER_01',mixl([(0,wsp('d3_word2_471'),1),(.7,wsp('d0_word1_471'),.7),(1.3,wsp('d1_word2_128'),.6),(.3,wsp('d2_word1_471'),.5),(2.1,wsp('d3_word1_471'),.6),(1.8,wsp('d4_word2_471'),.4)]),-23,room=(2.4,.35),hi=5500)
out('DROWNED_WHISPER_02',mixl([(0,wsp('d3_groan_128'),1),(.5,wsp('d1_groan_128'),.6)]),-24,room=(2.4,.35),hi=5500)
for n,s,i in (('drowned_exhale','d1_groan_9',1),('Brine1','d0_groan_9',0),('Brine2','d3_groan_9',3),('Brine3','d4_groan_9',4)): out(n,water(throat(cut(T(s),3.2),i,1.5,.4),i,.35),-22)
for f in glob.glob(G+'drowned_warn_*')+glob.glob(G+'Takes/drowned.warn*'):
    x=load(f); 
    if len(x)>1.75*R: sf.write(f,signal.resample_poly(fade(x[:int(1.7*R)],.004,.35),1,2),24000,subtype='PCM_16')
D={'daniel_hurt':'hurt2_128','Takes/daniel.hurt.b':'hurt3_471','Takes/daniel.hurt.c':'hurt1_77','Takes/daniel.hurt.d':'hurt2_471','daniel_last':'last1_471','Takes/daniel.last.b':'last2_128','Takes/daniel.last.c':'last1_77','daniel_gasp':'gasp1_128','Takes/daniel.gasp.b':'gasp1_77','Takes/daniel.gasp.c':'gasp2_128',
 'REACT_DAN_EXHAUST_01':'pant1_471','REACT_DAN_EXHAUST_02':'pant1_77','REACT_DAN_EXHAUST_03':'pant2_471','REACT_DAN_STARTLE':'gasp1_77'}
for a,b in D.items():
    x=load(G+'D_'+b+'.wav')
    if 'EXHAUST' in a: x=finish(x,-25,.8)                # these sit under every sprint
    sf.write(G+a+'.wav',signal.resample_poly(x,1,2),24000,subtype='PCM_16')
