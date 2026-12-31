"""All performed takes for the full set. python act.py out key-prefix..."""
import sys,time,random
from pathlib import Path
import numpy as np,soundfile as sf,mlx.core as mx
from mlx_audio.tts.utils import load_model
H=Path(__file__).parent
F=" Realistic horror film performance, close dry recording."
WHO={
0:"A drowned young deckhand, about twenty, British. Thin hoarse shivering voice, teeth chattering, throat full of water, pleading, half choking between words."+F,
1:"A drowned old fisherman, about seventy, Northern English. Extremely deep ruined gravelly voice, croaking from the back of the throat, menacing and sorrowful, very slow, long rasping breaths."+F,
2:"A drowned heavy merchant, about fifty, British. Thick low wheezing voice, bloated and wet, gurgling, bitter and accusing, heavy laboured breath."+F,
3:"A drowned woman, about thirty, British. Breathy trembling voice, cold and gentle, suddenly sobbing, shivering, hollow with grief."+F,
4:"A drowned sea captain, about sixty, British. Hard broken bass voice, commanding but rotting, slurred by water, slow, enraged under his breath."+F}
WORDS={0:("Cold... it's so cold... let me in.","Daniel... don't leave us... please."),1:("Come down... to the water... boy.","The light... put out... the light."),
2:("You left us... out there.","Daniel... your father... knew."),3:("Daniel... I can hear you... breathing.","Come home... come home... to the sea."),4:("Bring him... down... to me.","The lamp... was dark... that night.")}
T={}
for i in range(5):
    T[f"d{i}_moan"]=(WHO[i],"Ohhhhhh... uuuuhhhhh... hhhhhh...",(471,77,31),105)
    T[f"d{i}_groan"]=(WHO[i],"Hhhhhnnnnngh... aaaahhhhh...",(128,9),85)
    T[f"d{i}_cry"]=(WHO[i]+" Now screaming in fury, lunging, voice tearing.","Aaaaaaargh! Hhhaaaaah!",(471,128,77),60)
    T[f"d{i}_warn"]=(WHO[i]+" A rising choking snarl.","Hhhhrrrrr... aaaahhh!",(471,77),50)
    T[f"d{i}_word1"]=(WHO[i],WORDS[i][0],(471,77),90)
    T[f"d{i}_word2"]=(WHO[i],WORDS[i][1],(471,128),90)
C="An older British man in his late fifties, deep resonant weathered baritone, "
RAGE=C+"screaming in rage and pain at the top of his lungs, voice tearing and cracking, monstrous, guttural, out of breath."+F
LOW=C+"growling very low and slowly through clenched teeth, wet heavy breathing, half sobbing, terrifying and heartbroken."+F
T["c_roar"]=(RAGE,"Nooooooo! Aaaaaaaaah!",(77,471,5,18),75)
T["c_get"]=(RAGE,"Get away from the light! Aaaaargh!",(471,128),75)
T["c_pain"]=(RAGE,"Aaargh! Uuungh!",(471,77,128),45)
T["c_breath"]=(LOW,"Hhhhhhh... hhhaaaaaa... hhhhhhh... hhhaaaaa...",(471,77,128),100)
T["c_know"]=(LOW,"I know... you're here... boy.",(77,128),90)
T["c_sob"]=(LOW,"Heh... heh heh... ohhh... my boy... forgive me.",(471,77),100)
T["c_day"]=(C+"startled and hoarse, calling out sharply, frightened and angry, not monstrous."+F,"Who's there? You! Boy!",(471,77),50)
SING=" Singing a slow mournful sea shanty alone, unaccompanied. Sung, not spoken, long held notes, gentle vibrato."
S1="I thought I heard the old man say, leave her, Johnny, leave her."; S2="Tomorrow you will get your pay, and it's time for us to leave her."
T["s_crane1"]=(C+"husky and weathered, short of breath, tender, exhausted."+SING+F,S1,(77,130),90)
T["s_crane2"]=(C+"husky and weathered, short of breath, tender, exhausted."+SING+F,S2,(77,130),90)
for i in range(5): T[f"s_d{i}"]=(WHO[i].replace(F,"")+SING+F,"Leave her, Johnny, leave her. And it's time for us to leave her.",(77,),90)
def main():
    out=H/sys.argv[1];out.mkdir(exist_ok=True); m=load_model(str(H/'vd'))
    for k,(ins,text,seeds,n) in T.items():
        if len(sys.argv)>2 and not k.startswith(tuple(sys.argv[2:])): continue
        for s in seeds:
            p=out/f"{k}_{s}.wav"
            if p.exists(): continue
            mx.random.seed(s);random.seed(s);np.random.seed(s);t=time.monotonic()
            r=next(iter(m.generate_voice_design(text=text,language="English",instruct=ins,temperature=.9,max_tokens=n)))
            a=np.asarray(r.audio).reshape(-1);sf.write(p,a,r.sample_rate,subtype="PCM_16");print(p.name,round(len(a)/r.sample_rate,1),round(time.monotonic()-t,1),flush=True);mx.clear_cache()
main()
