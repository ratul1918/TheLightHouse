import csv,sys,os,random,time
from pathlib import Path
import numpy as np,soundfile as sf,mlx.core as mx
from mlx_audio.tts.utils import load_model
T=Path(os.environ.get("LIGHTHOUSE_AUDIO_WORK",Path(__file__).parent))
raw=T/'raw';raw.mkdir(exist_ok=True,parents=True)
lines={r['Dialogue ID']:r for r in csv.DictReader(open('docs/audio/DIALOGUE_MASTER.csv'))}
cast={
'A4_DAN_FATHER_REVEAL':"Native English, man of thirty five, understated contemporary southern British English accent. Medium-low pitch, soft worn voice with a thin breathy edge. He is speaking to himself in a small room. He realises with a shock that the monster is his father. Hesitates in disbelief and ends in a quiet broken whisper, holding back tears. Intimate, realistic film dialogue, clean dry studio.",
'A1_MARTA_001':"Native English, British woman in her early forties. Calm, professional maritime radio operator. A clear warm alto with precise diction and a firm brisk pace. Calls to one person, then delivers urgent instructions with restrained concern. Natural conversational English. Clean dry close microphone, no effects.",
'A5_CRANE_LULLABY':"An older British man in his late fifties with a deep warm and resonant baritone, husky and weathered, short of breath. An exhausted father tenderly half sings this final line of an old sea lullaby to his son. Slow, very soft, a trembling descending cadence, deep sadness, close dry microphone, unaccompanied.",
}
words={'A1_BOAT_002':"Light the lamp before dark. And if you hear singing... don't answer it.",'A4_DAN_FATHER_REVEAL':"Crane... the thing in the keeper's coat... is my father.",'A5_CRANE_LULLABY':"Time for us to leave her...",'A1_MARTA_001':"Daniel... Daniel Hale. You made it before dark. Thomas left the lamp cold. You have to climb the tower and light it now."}
def render(model,key,seed,**kwargs):
 text=words.get(key,lines[key]['Exact Dialogue']).replace('—',', ')
 out=raw/f'{key}.wav'
 if out.exists():return
 mx.random.seed(seed); random.seed(seed); np.random.seed(seed)
 start=time.monotonic()
 result=next(model.generate(text=text,lang_code="english",temperature=.72,top_k=34,top_p=.9,max_tokens=round(60+len(text.split())*10),**kwargs))
 a=np.asarray(result.audio).reshape(-1)
 assert np.isfinite(a).all() and np.max(abs(a))>.001
 sf.write(out,a,result.sample_rate,subtype='PCM_24')
 print(key,seed,result.sample_rate,round(len(a)/result.sample_rate,3),round(time.monotonic()-start,2),flush=True)
 mx.clear_cache()
cast['A1_BOAT_002']="A gruff elderly male, sixty eight years old. Deep gravelly baritone with a rough Northern English coastal accent, speaking in a quiet urgent warning to the man sitting beside him. Conversational pace. Clear dry speech."
cast['A3_DAN_GEN_RESTART_GUIDANCE']="An adult male, 35, with a weary, slightly raspy low voice and a subtle English accent. He is out of breath, muttering urgently to himself, almost whispering, scared, voice cracking under strain, realistic close mic film dialogue."
seeds={'A1_BOAT_002':471,'A4_DAN_FATHER_REVEAL':128,'A1_MARTA_001':129,
       'A5_CRANE_LULLABY':130,'A3_DAN_GEN_RESTART_GUIDANCE':477}
if __name__=='__main__' and sys.argv[1]=='cast':
 model=load_model(str(T/'1.7B-VoiceDesign'))
 for key,seed in seeds.items():
  if len(sys.argv)>2 and key not in sys.argv[2:]:continue
  render(model,key,seed,instruct=cast[key])

roles={'DanielHale':'A4_DAN_FATHER_REVEAL','Boatman':'A1_BOAT_002','Marta':'A1_MARTA_001','ThomasCrane':'A5_CRANE_LULLABY'}
words.update({'A1_BOAT_001':"Crane's missed three weeks of calls. Could be the set... could be worse.",'A1_BOAT_003':"Morning... if the light's on.", 'A1_DAN_BOAT_001':"When do you come back?",'A5_DAN_SHORE_001':"You kept me... from the water.",'A4_DAN_PHOTO_REACT':"That child... is me.",'A4_DAN_HERDING_REVEAL':"He kept turning me toward the boat shed. Away from the water.",'A2_DAN_DOOR_KNOCK_REACT':"Don't open it!",'A3_DAN_GEN_FLOOD':"Flooded... it won't start!", 'A3_DAN_LANTERN_CRANKONLY':"Only the crank can keep it lit now!",'REACT_DAN_CATCH':'No!'})
if __name__=='__main__' and sys.argv[1]=='lines':
 model=load_model(str(T/'0.6B-Base'))
 for i,(k,row) in enumerate(lines.items()):
  if k in seeds or k.startswith('CAP_') or k in ['CRANE_LULLABY_FINAL','A4_MARTA_REVEAL_001'] or row['Exact Dialogue'].startswith('('):continue
  if len(sys.argv)>2 and k not in sys.argv[2:]:continue
  ref=roles[row['Character']]
  render(model,k,int(os.environ.get('SEED',314))+i,ref_audio=str(raw/(ref+'.wav')),ref_text=words[ref])
