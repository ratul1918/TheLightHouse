"""Prepare 24 kHz mono masters and install by original GUID. Run from the project root."""
import csv, hashlib, re, subprocess, shutil
from pathlib import Path
import soundfile as sf
import numpy as np
import pyloudnorm as loud
from scipy import signal

rate=24000
meter=loud.Meter(rate)
folder=Path(__file__).parent
raw=folder/'masters'
project=Path('Assets/_Project')
voice=project/'Audio/Voice'
resources=project/'Resources/Audio'
rows=list(csv.DictReader(open('docs/audio/DIALOGUE_MASTER.csv')))
def read(name):
 x,sr=sf.read(raw/(name+'.wav'))
 assert x.ndim==1 and sr==rate and np.isfinite(x).all()
 return x

def smooth(x,ms=12):
 x=x.copy()
 n=min(len(x)//2,int(ms*rate/1000))
 w=np.sin(np.linspace(0,np.pi/2,n))**2
 x[:n]*=w;x[-n:]*=w[::-1]
 return x

def frequency(x,cut,kind):
 return signal.sosfilt(signal.butter(2,cut,fs=rate,btype=kind,output='sos'),x)

def level(x,target=-20):
 gain=10**((target-meter.integrated_loudness(np.pad(x,(0,max(0,rate//2-len(x))))))/20)
 x=x*gain
 # Soft knee for occasional consonant peaks. Leave headroom for the game bus.
 a=np.abs(x)
 return np.sign(x)*(np.minimum(a,.50)+.26*np.tanh(np.maximum(0,a-.50)/.26))

def trim(x,rest):
 hop=240
 frames=x[:len(x)//hop*hop].reshape(-1,hop)
 voiced=np.flatnonzero(np.std(frames,axis=1)>.002)
 assert len(voiced)>0
 end=min(len(x),(voiced[-1]+10)*hop)
 for left,right in reversed(list(zip(voiced,voiced[1:]))):
  if right-left<rest+12:continue
  a=(left+rest//2)*hop;b=(right-rest//2)*hop
  x=np.r_[smooth(x[:a],4),smooth(x[b:],4)]
  end-=b-a
 return np.pad(smooth(x[max(0,(voiced[0]-5)*hop):end],6),(720,1400))

def tempo(x,speed):
 p=subprocess.run(['ffmpeg','-v','error','-f','f32le','-ar',str(rate),'-ac','1','-i','pipe:0','-af',f'atempo={speed:.6f}','-f','f32le','pipe:1'],input=x.astype('<f4').tobytes(),capture_output=True,check=True)
 return np.frombuffer(p.stdout,dtype='<f4').astype(float)

def write(p,x):
 assert p.exists() and p.suffix=='.wav' and np.isfinite(x).all(),p
 sf.write(p,x,rate,subtype='PCM_16')
 meta=Path(str(p)+'.meta')
 s=meta.read_text()
 for k,v in dict(sampleRateSetting=0,sampleRateOverride=rate,quality=.80,normalize=0,forceToMono=1,preloadAudioData=1).items():
  s=re.sub(r'(?m)^(\s*'+k+r': ).*$',r'\g<1>'+str(v),s)
 meta.write_text(s)

def tape(x):
 t=np.arange(len(x))/rate
 y=np.interp(t+.0004*np.sin(t*5)+.000036*np.sin(t*43),t,x)
 return level(frequency(np.tanh(1.55*y),[115,6600],'bandpass'),-21)

def speech():
 for r in rows:
  k=r['Dialogue ID']
  if not (raw/(k+'.wav')).exists():continue
  x=read(k)
  if k=='A1_DAN_TOWER_SEE':x=x[:int(2.63*rate)]
  if k=='A3_DAN_GEN_RESTART_GUIDANCE':
   x=np.r_[smooth(x[:int(1.56*rate)]),smooth(x[int(2.05*rate):int(3.85*rate)]),smooth(x[int(4.28*rate):])]
  rest=16 if k=='A1_MARTA_001' else 28 if 'MARTA' in k else 82 if k in ('A4_DAN_FATHER_REVEAL','A1_BOAT_002') else 48
  x=trim(frequency(x,65,'highpass'),rest)
  if k=='A1_MARTA_001' and len(x)>6.78*rate:x=tempo(x,len(x)/(6.74*rate))
  if k=='A5_CRANE_LULLABY':x=tempo(x,.86)
  x=level(x,-21 if k in ['A4_DAN_FATHER_REVEAL','A5_DAN_SHORE_001'] else -19.5 if 'BOAT_' in k or 'MARTA' in k else -20)
  if r['Processing Profile']=='Tape':x=tape(x)
  targets=[Path(r['Runtime Audio'])]
  if k=='A1_MARTA_001':
   targets.extend([voice/'Marta/A1_MARTA_001.wav',resources/'A1_MARTA_001.wav'])
   write(resources/'A1_MARTA_001_Tape.wav',tape(x))
  if k=='A4_HARBOR_BOARD_LEDGER':targets.extend([resources/'Voice_Marta_HarborBoardLedger.wav',project/'Audio/Voice_Marta_HarborBoardLedger.wav'])
  if k=='A5_CRANE_LULLABY':
   targets.extend([voice/'ThomasCrane/CRANE_LULLABY_FINAL.wav',project/'Audio/Voice_Crane_ShorelineFarewell.wav',resources/'Voice_Crane_ShorelineFarewell.wav'])
  for target in targets:write(target,x)
  print(k,round(len(x)/rate,3),round(meter.integrated_loudness(x),2))
if __name__=='__main__':speech()
