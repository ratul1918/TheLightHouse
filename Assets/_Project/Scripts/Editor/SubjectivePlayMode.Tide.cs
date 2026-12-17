using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static partial class SubjectivePlayMode
    {
        // The observer is independent of the gaze test. Daniel looks inland, so the
        // fixture can record unobserved motion without weakening the enemy rule.
        static async Awaitable TideReview()
        {
            var save=Find<SaveSystem>();
            save.NewGame();
            save.SaveActEntry("Act5");
            await Load("Act5");
            var figures=Object.FindObjectsByType<DrownedFigure>().OrderBy(f=>f.name).ToArray();
            Check(figures.Length==14,"fourteen live figures");
            var models=figures.Select(f=>f.GetComponentInChildren<ShallowsPresentation>().transform).ToArray();
            var ids=figures.Select(f=>(string)typeof(DrownedFigure).GetField("figureId",Private).GetValue(f)).ToArray();
            var lamp=Find<LampController>();
            var player=Find<FirstPersonController>();
            bool followReturn=Mode=="tideReturn";
            bool close=Mode=="tideNear" || followReturn;
            bool playerView=Mode=="tideWatch";
            bool film=Mode=="tideWide" || close || playerView;
            string shot=followReturn ? "ebb" : close ? "near" : playerView ? "watch" : "wide";
            Stage(close && !followReturn ? new(-6,.21f,-18) : new(-1,.25f,-11),new(0,1,0));
            var camera=Eye;
            if(film && !playerView)
            {
                var observer=new GameObject("Coast review").AddComponent<Camera>();
                observer.CopyFrom(camera);
                observer.enabled=false;
                camera=observer;
                foreach(var c in Object.FindObjectsByType<Canvas>())
                    if(c.isRootCanvas && c.renderMode==RenderMode.ScreenSpaceOverlay) c.enabled=false;
            }
            bool diagnostic=Mode=="tideTrace1080";
            int width=Mode=="tide1080" || diagnostic ? 1920 : 1280;
            var target=film ? null : RenderTexture.GetTemporary(width,width*9/16,24);
            if(target) camera.targetTexture=target;
            int renders=0;
            void Count(UnityEngine.Rendering.ScriptableRenderContext _,Camera cam) { if(cam==camera) renders++; }
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=Count;
            try
            {
                await Awaitable.WaitForSecondsAsync(.4f);
                using var take=film ? new CinematicTake(shot,camera) : null;
                var focus=models[Array.IndexOf(ids,"finale-10")];
                Vector3 smooth=focus.position;
                smooth.y=0;
                var samples=new double[16000];
                var details=diagnostic ? new (float time,int gc,int alive)[samples.Length] : null;
                var tracks=film ? new System.Text.StringBuilder(120000) : null;
                tracks?.AppendLine("seconds,id,x,y,z,active");
                bool assisted=false,holding=false,dawn=false;
                int frame=0,gen=GC.CollectionCount(0),threshold=0;
                renders=0;
                double prior=Time.realtimeSinceStartupAsDouble;
                float ended=0,elapsed=0;
                var peek=(Action<Vector3>)typeof(FirstPersonController).GetMethod("FramePeek",Private).CreateDelegate(typeof(Action<Vector3>),player);
                GameEvents.RaiseStorySignal("courtyard-floods");
                lamp.SetCharge(0);
                while(elapsed<72 && frame<samples.Length)
                {
                    if(!holding && elapsed>=25) { lamp.SetCharge(.94f); holding=true; }
                    if(!assisted && elapsed>=26) { GameEvents.RaiseStorySignal("hold-light"); assisted=true; }
                    if(!dawn && elapsed>=33 && save.Data.flags.Contains("A5-B03"))
                    {
                        GameEvents.RaiseDawnThresholdReached(90);
                        Debug.Log($"TIDE dawn {elapsed:F3} frame={frame}");
                        dawn=true;
                        threshold=frame;
                    }
                    if(!film || playerView)
                    {
                        float yaw=180+Mathf.Lerp(-38,38,Mathf.SmoothStep(0,1,Mathf.InverseLerp(32,53,elapsed)));
                        if(elapsed>24)
                        {
                            var direction=Quaternion.Euler(4,Mathf.Lerp(0,yaw,Mathf.SmoothStep(0,1,(elapsed-24)/2)),0)*Vector3.forward;
                            peek(camera.transform.position+direction*10);
                        }
                    }
                    if(film)
                    {
                        var pos=focus.position;
                        pos.y=Mathf.Clamp(pos.y+.86f,.18f,1.04f);
                        smooth=Vector3.Lerp(smooth,pos,1-Mathf.Exp(-7*Time.deltaTime));
                        float pan=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,21,elapsed));
                        float pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(19,30,elapsed));
                        var pivot=close ? smooth : new Vector3(Mathf.Lerp(-14,15,pan)*(1-pull),0,Mathf.Lerp(-30,-18,pan)-7*pull);
                        Vector3 from=followReturn ? pivot+new Vector3(-3.95f,1.36f,-1.68f) :
                            close ? pivot+new Vector3(3.2f,1.13f,2.1f) :
                            pivot+Vector3.Lerp(new Vector3(0,9,11),new Vector3(-1,21,18),pull);
                        if(!playerView)
                        {
                            camera.transform.SetPositionAndRotation(from,Quaternion.LookRotation(pivot-from));
                            camera.fieldOfView=close ? 38 : Mathf.Lerp(59,73,pull);
                        }
                        if(frame%4==0)
                            for(int i=0;i<figures.Length;i++)
                            {
                                Vector3 v=models[i].position;
                                tracks.AppendLine(FormattableString.Invariant($"{elapsed:F3},{ids[i]},{v.x:F3},{v.y:F3},{v.z:F3},{(figures[i].gameObject.activeSelf?1:0)}"));
                            }
                        await take.Next();
                    }
                    else await Awaitable.NextFrameAsync();
                    double now=Time.realtimeSinceStartupAsDouble;
                    if(diagnostic)
                    {
                        int alive=0;
                        for(int k=0;k<figures.Length;k++) if(figures[k].gameObject.activeSelf) alive++;
                        details[frame]=(elapsed,GC.CollectionCount(0)-gen,alive);
                    }
                    samples[frame++]=(now-prior)*1000;
                    prior=now;
                    elapsed+=Time.deltaTime;
                    if(close && !followReturn && elapsed>=17) break;
                    if(dawn && ended==0)
                    {
                        bool done=true;
                        for(int i=0;i<figures.Length;i++) if(figures[i].gameObject.activeSelf) done=false;
                        if(done) ended=elapsed;
                    }
                    if(ended>0 && elapsed-ended>1.25f) break;
                }
                int collections=GC.CollectionCount(0)-gen;
                if(film) File.WriteAllText($"evidence/final-ui-cinematic/{shot}/tracks.csv",tracks.ToString());
                Debug.Log($"TIDE frame={frame} end={ended:F2} renders={renders} gc={collections} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]}");
                if(close && !followReturn) return;
                Check(ended>0 && save.Data.checkpointId=="A5-B04","dawn checkpoint and retirement of all fourteen");
                foreach(var f in figures) Debug.Log($"TIDE rest {f.name} {f.transform.position:F3}");
                if(film) return;
                Check(renders>=frame,"continuous camera renders");
                void Stats(string label,int start,int count)
                {
                    var ordered=samples.Skip(start).Take(count).OrderBy(v=>v).ToArray();
                    double low=ordered.Skip(count-Math.Max(1,(int)Math.Ceiling(count*.01))).Average();
                    Debug.Log($"TIDE timing {width} {label} n={count} fps={1000/ordered.Average():F2} median={ordered[count/2]:F2} p95={ordered[(int)(count*.95)]:F2} p99={ordered[(int)(count*.99)]:F2} low={1000/low:F2} max={ordered[count-1]:F2}");
                }
                Stats("advance",0,threshold);
                Stats("retreat",threshold,frame-threshold);
                Stats("complete",0,frame);
                if(diagnostic)
                {
                    Directory.CreateDirectory("evidence");
                    using var writer=new StreamWriter("evidence/tide-frames.csv");
                    writer.WriteLine("frame,seconds,wall_ms,cumulative_gc0,active,retreat");
                    for(int i=0;i<frame;i++)
                    {
                        var d=details[i];
                        writer.WriteLine(FormattableString.Invariant($"{i},{d.time:F4},{samples[i]:F4},{d.gc},{d.alive},{(i>=threshold ? 1 : 0)}"));
                    }
                }
            }
            finally
            {
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=Count;
                if(target) { camera.targetTexture=null; RenderTexture.ReleaseTemporary(target); }
                if(film && !playerView) Object.Destroy(camera.gameObject);
            }
        }
    }
}
