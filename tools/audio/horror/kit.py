import subprocess, numpy as np, soundfile as sf, pyloudnorm as ln
from scipy import signal
R = 48000
def load(p, mono=True):
    b = subprocess.run(['ffmpeg','-v','error','-i',str(p),'-f','f32le','-ac','2','-ar',str(R),'-'],capture_output=True,check=True).stdout
    x = np.frombuffer(b,np.float32).reshape(-1,2).astype(float)
    return x.mean(1) if mono else x
def speed(x, k):                       # tape speed: slower is longer and lower
    n = int(len(x)/k); i = np.linspace(0,len(x)-1,n)
    if x.ndim == 2: return np.stack([np.interp(i,np.arange(len(x)),x[:,c]) for c in range(2)],1)
    return np.interp(i,np.arange(len(x)),x)
def stretch(x, k, pitch=1.):           # longer without changing pitch, or pitch in semitones
    ch = 1 if x.ndim==1 else 2
    af = f'rubberband=tempo={1/k}:pitch={pitch}:transients=smooth' if RB else f'atempo={max(.5,1/k)}'
    b = subprocess.run(['ffmpeg','-v','error','-f','f32le','-ar',str(R),'-ac',str(ch),'-i','-','-af',af,'-f','f32le','-'],input=x.astype('<f4').tobytes(),capture_output=True,check=True).stdout
    y = np.frombuffer(b,np.float32).astype(float); return y if ch==1 else y.reshape(-1,2)
RB = 'rubberband' in subprocess.run(['ffmpeg','-filters'],capture_output=True,text=True).stdout
def band(x, lo=None, hi=None, order=2):
    if lo and hi: s = signal.butter(order,[lo,hi],'band',fs=R,output='sos')
    else: s = signal.butter(order,lo or hi,'high' if lo else 'low',fs=R,output='sos')
    return signal.sosfilt(s,x,axis=0)
def fade(x, a=.01, b=.05):
    x = x.copy(); n,m = int(a*R),int(b*R); w = np.ones(len(x)); w[:n]=np.sin(np.linspace(0,np.pi/2,n))**2
    if m: w[-m:]*=np.cos(np.linspace(0,np.pi/2,m))**2
    return x*(w if x.ndim==1 else w[:,None])
def space(x, seconds=2.2, wet=.3, dark=3800, pre=.02, seed=3):  # stereo room, high frequencies die first
    g = np.random.default_rng(seed); n = int(seconds*1.3*R); t = np.arange(n)/R
    ir = np.zeros((n,2))
    for lo,hi,k in ((60,400,1.),(400,min(1500,dark),.85),(1500,dark,.5)):
        if hi<=lo*1.05: continue
        ir += band(g.standard_normal((n,2)),lo,hi)*np.exp(-6.9*t/(seconds*k))[:,None]
    ir /= np.sqrt((ir**2).sum(0)); s = x if x.ndim==2 else np.stack([x,x],1)
    w = np.stack([signal.fftconvolve(s[:,c],ir[:,c]) for c in range(2)],1); p = int(pre*R)
    out = np.zeros((len(w)+p,2)); out[p:] += w*wet; out[:len(s)] += s; return out
def place(out, x, at, gain=1., pan=0.):
    i = int(at*R); x = x if x.ndim==2 else np.stack([x*np.cos((pan+1)*np.pi/4),x*np.sin((pan+1)*np.pi/4)],1)*1.2
    n = min(len(x),len(out)-i)
    if n>0: out[i:i+n] += gain*x[:n]
def finish(x, lufs=-18, peak=.89):
    m = ln.Meter(R); v = x if len(x)>R*.5 else np.concatenate([x,np.zeros((R//2,)+x.shape[1:])])
    x = x*10**((lufs-m.integrated_loudness(v))/20); a = np.abs(x); k=.6
    return np.sign(x)*(np.minimum(a,k)+(peak-k)*np.tanh(np.maximum(0,a-k)/(peak-k)))
def save(p, x): sf.write(str(p), x, R, subtype='PCM_16'); print(p, round(len(x)/R,2),'s peak',round(np.abs(x).max(),2))
