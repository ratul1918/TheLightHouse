"""Daniel's reactions in his own present voice, cloned from his approved lines."""
import sys,random,time
import numpy as np,soundfile as sf,mlx.core as mx
from mlx_audio.tts.utils import load_model
M=str(__import__("pathlib").Path(__file__).resolve().parents[3])+"/tools/audio/performances/masters/"
REF={'soft':(M+'A3_DAN_GEN_RESTART_GUIDANCE.wav',None),'catch':(M+'REACT_DAN_CATCH.wav','No!'),'flood':(M+'A3_DAN_GEN_FLOOD.wav',"Flooded... it won't start!"),'door':(M+'A2_DAN_DOOR_KNOCK_REACT.wav',"Don't open it!")}
import mlx_whisper
REF['soft']=(REF['soft'][0],mlx_whisper.transcribe(REF['soft'][0],path_or_hf_repo='wh')['text'].strip()); print(REF['soft'][1])
T={'hurt1':('door','Aagh!',30),'hurt2':('flood','Ahh! Hah... hah...',45),'hurt3':('door','Nngh! Ah!',35),'hurt4':('flood','Argh! God!',35),
 'last1':('soft','Hhh... no... hhhhh...',60),'last2':('soft','Ahh... hhh... Father... hhhh...',60),'gasp1':('door','Hah!',22),'gasp2':('flood','Huh! Hhh...',30),
 'pant1':('soft','Hah... hah... hah... hah...',60),'pant2':('flood','Huh, hah, huh, hah...',55),'fear1':('soft','Hhh... hhh... oh God...',55)}
m=load_model('base')
import os;os.makedirs('d',exist_ok=True)
for k,(r,t,n) in T.items():
    for s in (471,77,128):
        mx.random.seed(s);random.seed(s);np.random.seed(s);b=time.monotonic()
        a=next(iter(m.generate(text=t,ref_audio=REF[r][0],ref_text=REF[r][1],lang_code='english',temperature=.95,max_tokens=n)))
        x=np.asarray(a.audio).reshape(-1);sf.write(f'd/{k}_{s}.wav',x,a.sample_rate,subtype='PCM_16');print(k,s,round(len(x)/a.sample_rate,1),round(time.monotonic()-b,1),flush=True);mx.clear_cache()
