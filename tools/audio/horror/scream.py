"""Daniel's cries of pain, and the scream of the killing blow.

Source: "Man screaming.wav" by Archeos, https://freesound.org/s/325548/ (Creative Commons 0).
One actor, six separate screams. usage: scream.py screams.wav
"""
import sys,os,re,uuid
import numpy as np
from scipy import signal
from scipy.io import wavfile
P=str(__import__("pathlib").Path(__file__).resolve().parents[3])+"/Assets/_Project/"; TK=P+'Resources/Audio/Takes/'; R=48000
r,x=wavfile.read(sys.argv[1]); x=x/32768.; x=x if x.ndim==1 else x.mean(1); assert r==R
CUT={P+'Audio/Enemies/daniel_scream.wav':(10.24,12.25),TK+'daniel.scream.b.wav':(19.10,21.85),TK+'daniel.scream.c.wav':(24.42,27.0),   # long and unbroken
     P+'Audio/Enemies/daniel_hurt.wav':(1.0,2.35),TK+'daniel.hurt.b.wav':(4.58,6.05),TK+'daniel.hurt.c.wav':(14.02,15.75)}             # a sharp cry first
def shape(y,peak):
    y=signal.sosfiltfilt(signal.butter(2,95,'high',fs=R,output='sos'),y)
    b,a=signal.iirpeak(2600,1.1,fs=R); y=y+.25*signal.lfilter(b,a,y)                    # the edge of the voice
    e=np.sqrt(signal.lfilter([1-np.exp(-1/(.012*R))],[1,-np.exp(-1/(.012*R))],y*y))+1e-5
    g=np.minimum(1,(.35*e.max()/e)**.55); y=y*signal.lfilter([.01],[1,-.99],g)          # hold the tail up under the blow
    y=np.tanh(1.35*y/np.abs(y).max()); n=int(.004*R); m=int(.22*R); y[:n]*=np.linspace(0,1,n); y[-m:]*=np.linspace(1,0,m)**1.4
    return y*peak/np.abs(y).max()
def meta(dst,src):
    if not os.path.exists(dst+'.meta'): open(dst+'.meta','w').write(re.sub('guid: .+','guid: '+uuid.uuid4().hex,open(src+'.meta').read(),count=1))
for f,(a,b) in CUT.items():
    y=shape(x[int(a*R):int(b*R)],.97 if 'scream' in f else .9)
    wavfile.write(f,24000,(np.clip(signal.resample_poly(y,1,2),-1,1)*32767).astype(np.int16))
    meta(f,P+'Audio/Enemies/daniel_last.wav' if 'Enemies' in f else TK+'daniel.last.b.wav')
    print(os.path.basename(f),round(b-a,2),'peak %.1f mean %.1f'%(20*np.log10(np.abs(y).max()),10*np.log10(np.mean(y*y))))
