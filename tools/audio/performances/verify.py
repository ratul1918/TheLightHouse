"""Measure the delivered player files and match dialogue onsets to Unity cue frames."""
import csv,json,subprocess
from pathlib import Path
from scipy import signal
import numpy as np
import soundfile as sf
from pyloudnorm import Meter

root=Path('docs/reference-previews/voice-realism')
def table(name,rows):
    with (root/name).open('w',newline='') as dest:
        writer=csv.DictWriter(dest,fieldnames=rows[0].keys(),lineterminator='\n')
        writer.writeheader()
        writer.writerows(rows)

def extract(path):
    pcm=subprocess.check_output(['ffmpeg','-v','error','-i',str(path),'-vn','-ac','2','-ar','44100','-f','f32le','-'])
    return np.frombuffer(pcm,dtype='<f4').reshape(-1,2)

def match(stereo,source):
    x=stereo.mean(axis=1)[::3]
    y,sr=sf.read(source)
    y=signal.resample_poly(y,14700,sr)
    c=signal.correlate(x,y,mode='valid',method='fft')
    j=int(np.argmax(c))
    return j/14700,float(c[j]/np.sqrt(np.dot(x[j:j+len(y)],x[j:j+len(y)])*np.dot(y,y)))

def verify():
    clips={row['Dialogue ID']:row['Runtime Audio'] for row in csv.DictReader(open('docs/audio/DIALOGUE_MASTER.csv'))}
    cues=list(csv.DictReader((root/'voice-cues.csv').open()))
    streams=[]
    checks=[]
    for p in sorted(root.glob('*.mp4')):
        probe=json.loads(subprocess.check_output(['ffprobe','-v','error','-show_streams','-of','json',str(p)]))
        v,a=probe['streams']
        assert (v['width'],v['height'],v['r_frame_rate'],a['channels'],a['sample_rate'])==(1280,720,'24/1',2,'44100'),p
        drift=1000*abs(float(v['duration'])-float(a['duration']))
        assert drift<1000/24 and abs(float(v['start_time'])-float(a['start_time']))<1/24,p
        out=extract(p)
        peak=abs(out).max()
        assert .001<peak<1,p
        streams.append(dict(file=p.name,video_seconds=v['duration'],audio_seconds=a['duration'],difference_ms=round(drift,2),
            fps=v['r_frame_rate'],channels=a['channels'],rate=a['sample_rate'],peak_dBFS=round(20*np.log10(float(peak)),2),
            LUFS=round(Meter(44100).integrated_loudness(out),2)))
        take,offset={'13':('opening',0),'09':('memory',0),'10':('memory',192),'12':('shore',0),'02':('fear',0)}.get(p.name[:2],('',0))
        if not p.stem.endswith('-after'):continue
        for r in cues:
            frame=int(r['frame'])-offset
            if r['take']!=take or r['event']!='start' or not 0<=frame<int(v['nb_frames']):continue
            t,corr=match(out,clips[r['line']])
            checks.append(dict(file=p.name,source=r['line'],frame=frame,match_seconds=round(t,5),
                delta_ms=round(1000*(t-frame/24),2),correlation=round(corr,4)))
    table('streams.csv',streams)
    table('synchronization.csv',checks)
    for p in root.glob('*.wav'):
        x,sr=sf.read(p)
        assert np.isfinite(x).all() and np.max(abs(x))>.001,p
    assert len(streams)==24 and len(checks)==11
    assert all(abs(c['delta_ms'])<1000/24 and c['correlation']>.6 for c in checks),checks
    print('PASS',len(streams),'stereo clips and',len(checks),'dialogue cues within one frame')
if __name__=='__main__':verify()
