import os,glob,shutil,uuid,re,soundfile as sf
P=str(__import__("pathlib").Path(__file__).resolve().parents[3])+"/Assets/_Project/";TK=P+'Resources/Audio/Takes/';os.makedirs(TK,exist_ok=True)
where={}
for f in glob.glob(P+'**/*.wav',recursive=True): where.setdefault(os.path.basename(f),[]).append(f)
NEW={'ambience_steps_above':'Ambience','ambience_knock_below':'Ambience','ambience_metal_bend':'Ambience','ambience_whisper':'Ambience','daniel_hurt':'Enemies','daniel_last':'Enemies','daniel_gasp':'Enemies','music_unease_storm':'Music','music_unease_memory':'Music'}
def meta(dst,src):
    if not os.path.exists(dst+'.meta'): open(dst+'.meta','w').write(re.sub('guid: .+','guid: '+uuid.uuid4().hex,open(src+'.meta').read(),count=1))
for f in sorted(glob.glob('game/*.wav')+glob.glob('mus/*.wav')):
    n=os.path.basename(f)
    if n[:2]=='D_': continue
    if n=='crane_hum_searching.wav': shutil.copyfile(f,TK+'crane.search.hum.wav');meta(TK+'crane.search.hum.wav',P+'Resources/Audio/BreathDeep.wav');continue
    if n[:-4] in NEW:
        d=P+'Audio/'+NEW[n[:-4]]+'/'+n; shutil.copyfile(f,d); meta(d,P+('Audio/Music/music_unease.wav' if 'music' in n else 'Audio/Enemies/crane_spotted.wav')); print('new',n);continue
    assert n in where,n
    for d in where[n]: shutil.copyfile(f,d)
idx=[]
for f in sorted(glob.glob('game/Takes/*.wav')):
    n=os.path.basename(f)[:-4]; b,s=n.rsplit('.',1)
    if b.startswith('drowned.moan2'): n=b+'.w'+s                                    # spoken, kept rare
    if b=='crane.boss.know': n='crane.know.'+s
    x,r=sf.read(f); d=TK+n+'.wav'
    if r!=24000:
        from scipy import signal; sf.write(d,signal.resample_poly(x,1,2),24000,subtype='PCM_16')
    else: shutil.copyfile(f,d)
    meta(d,P+'Resources/Audio/BreathDeep.wav'); 
    if b!='crane.boss.know': idx.append(n)
open(P+'Resources/Audio/TakeIndex.txt','w').write('\n'.join(idx)+'\n');print(len(idx))
