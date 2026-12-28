"""Build short nonverbal layers from the cast's own breaths. Keep the existing shanty melody."""
from master import *
import uuid
def segment(who,a,b):
 return smooth(frequency(read(who)[round(a*rate):round(b*rate)],165,'highpass'),52)
def shift(x,factor):
 return np.interp(np.arange(0,len(x)-1,factor),np.arange(len(x)),x)
def delay(x,dt):
 return np.r_[np.zeros(int(rate*dt)),x][:len(x)]
def air(x,speed=1):
 return level(smooth(shift(x,speed),65),-24)
def gap(t):return np.zeros(int(rate*t))
def bank(k,x):
 p=resources/(k+'.wav')
 if not p.exists():
  p.touch()
  meta=Path(str(p)+'.meta')
  if not meta.exists():meta.write_text(re.sub('guid: .+','guid: '+uuid.uuid4().hex,(resources/'CRANE_BREATH_IDLE.wav.meta').read_text()))
 write(p,x)
def wet(x,i):
 t=np.arange(len(x))/rate
 y=frequency(x,[85,2600+i*340],'bandpass')
 throat=np.tanh((y+delay(y,.013)*.26)*5)
 pulse=np.sin(2*np.pi*(13*t+.8*np.sin(11*t+i)))
 wet=throat*(.77+.23*pulse)+delay(throat,.067)*.24+delay(throat,.105)*.11
 return level(smooth(wet,55),-22)
def original(name):
 p=voice/'ThomasCrane'/(name+'.wav')
 dest=folder/'melody'/p.name
 if not dest.exists():
  dest.parent.mkdir(exist_ok=True);shutil.copyfile(p,dest)
 y,sr=sf.read(dest)
 return signal.resample_poly(y,rate,sr)
def farewell(h,inhale):
 # Preserve the existing performance. Edit at the six amplitude minima
 # between closed-mouth sounds, leaving speech and note order alone.
 def taper(a):
  y=a.copy()
  n=min(len(y)//3,int(.021*rate))
  edge=np.sin(np.linspace(0,np.pi/2,n))**2
  y[:n]*=edge
  y[-n:]*=edge[::-1]
  return y
 marks=[0,.55,1.08,1.66,2.41,2.97,3.52,len(h)/rate]
 out=[taper(inhale[:round(.39*rate)])*.29,gap(.094)]
 for i,(a,b) in enumerate(zip(marks,marks[1:])):
  src=h[round(a*rate):round(b*rate)]
  # Tiny changes of pressure within a phrase, no additional notes.
  u=np.linspace(0,1,len(src))
  x=np.interp(np.arange(len(src))+.00051*rate*np.sin(u*6.28+i)*np.sin(u*np.pi),
              np.arange(len(src)),src)
  x*= [.76,.94,.88,.8,.86,.74,.68][i] * (1-(.42 if i==6 else .085)*u*u)
  out.extend([taper(x),gap([.036,.012,.093,.256,.018,.07,.17][i])])
 return np.concatenate(out)

def install(name,x):
 sub='ThomasCrane' if name.startswith('CRANE') else 'DanielHale' if name.startswith('REACT') else 'TheDrowned'
 write(voice/sub/(name+'.wav'),x)
 if (resources/(name+'.wav')).exists():bank(name,x)
if __name__=='__main__':
 breath=segment('A3_DAN_GEN_RESTART_GUIDANCE',1.13,2.085)
 exhale=segment('A3_DAN_GEN_RESTART_GUIDANCE',3.56,4.51)
 old=segment('A1_BOAT_002',1.84,2.515)
 gasp=segment('A1_MARTA_001',.44,.88)
 b=air(breath);e=air(exhale);o=air(old,.85)
 for i,x in enumerate([np.r_[b,gap(.16),e],np.r_[air(exhale,1.14),gap(.23),air(breath,1.12)],np.r_[air(breath,1.08),gap(.11),air(exhale,.80)]]):
  install('REACT_DAN_EXHAUST_0'+str(i+1),x)
 install('REACT_DAN_HOLD_BREATH',air(breath,1.16))
 install('REACT_DAN_STARTLE',air(exhale,1.64))
 bank('BreathBoat',np.r_[o,gap(.18),air(exhale,.76)*.62])
 bank('BreathStill',air(exhale,.83))
 bank('BreathWalk',air(breath,1.06))
 bank('BreathTense',np.r_[air(breath,1.49),gap(.11),air(exhale,.96)])
 human=np.r_[o,gap(.23),air(exhale,.69),gap(.12)]
 install('CRANE_BREATH_IDLE',human)
 bank('BreathCrane',np.r_[air(breath,.8),gap(.17),o*.68])
 bank('BreathDeep',wet(np.r_[human,o*.55],1))
 write(project/'Audio/SFX/Creatures/crane_boss_breath.wav',wet(np.r_[air(exhale,.73),gap(.32),o],2))
 hum=original('CRANE_HUM_04')
 for i in range(4):
  k='CRANE_HUM_0'+str(i+1)
  h=original(k)
  t=np.arange(len(h))/rate
  h=np.interp(t+.008*np.sin(t*4.3+i)+.001*np.sin(28*t),t,h)
  h=level(h,-22)
  h*=.89+.11*np.cos(t*3+i)
  h[:len(o)]+=.19*o
  h[-len(e):]+=.27*e
  take=smooth(h,48)
  install(k,farewell(take,o) if i==3 else take)
 for i,x in enumerate([np.r_[o,gap(.11),e],np.r_[air(breath,.64),gap(.09),air(gasp,.85)],np.r_[air(exhale,.85),gap(.16),air(old,.78)],np.r_[air(gasp,.61),gap(.1),air(breath,1.35)]]):
  throat=smooth(shift(hum[:11800],.53+.056*i),95)
  x[:len(throat)]+=level(throat,-31-i)
  y=wet(x,i)
  if i==0:write(project/'Audio/SFX/Creatures/drowned_exhale.wav',y)
  else: bank('Brine'+str(i),y)
  if i in [1,2]:
   whisper=frequency(shift(e,.82+.07*i),[550,5800],'bandpass')
   w=np.r_[y*.69,gap(.18),level(whisper,-24),gap(.54)]
   install('DROWNED_WHISPER_0'+str(i),w)
