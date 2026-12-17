using System;
using UnityEngine;

namespace TheLightHouse.Editor
{
    public static partial class SubjectivePlayMode
    {
        static void Stage(Vector3 feet, Vector3 focus)
        {
            var player=Find<FirstPersonController>();
            var capsule=player.GetComponent<CharacterController>();
            capsule.enabled=false;
            player.transform.position=feet;
            capsule.enabled=true;
            Physics.SyncTransforms();
            typeof(FirstPersonController).GetMethod("FramePeek",Private).Invoke(player,new object[]{focus});
        }

        static void Detail(string name, Vector3 point, float degrees)
        {
            var camera=Eye;
            var rotation=camera.transform.rotation;
            var fov=camera.fieldOfView;
            try
            {
                camera.transform.LookAt(point);
                camera.fieldOfView=degrees;
                Capture(name);
            }
            finally
            {
                camera.fieldOfView=fov;
                camera.transform.rotation=rotation;
            }
        }

        static void Follow(Transform actor,int frame, bool retreat=false)
        {
            var player=Find<FirstPersonController>();
            if (retreat)
            {
                var back=Vector3.ProjectOnPlane(player.transform.position-actor.position,Vector3.up);
                float pace=Mathf.Clamp((4.4f-back.magnitude)*3,0,3.75f);
                var controller=player.GetComponent<CharacterController>();
                if (controller.enabled) controller.Move(back.normalized*(pace*Time.deltaTime));
            }
            typeof(FirstPersonController).GetMethod("FramePeek",Private).Invoke(player,
                new object[]{actor.position+Vector3.up*1.27f});
            if (frame%24==0) Debug.Log($"TAKE tracking {frame} {actor.position} from {player.transform.position} look {Eye.transform.forward}");
        }

        static async Awaitable StoryTakes()
        {
            var save=Find<SaveSystem>();
            save.NewGame();
            if (Mode is "takes" or "takesStorm")
            {
                await Load("Act2");
                GameEvents.RaiseStorySignal("fuel-low");
                GameEvents.RaiseStorySignal("cellar-hum");
                GameEvents.RaiseStorySignal("footprints");
                await Until(()=>Find<StalkerAI>(),"footprints");
                var human=Find<StalkerAI>();
                await Awaitable.WaitForSecondsAsync(.25f);
                Stage(new Vector3(-2.7f,.36f,9.1f),human.transform.position+Vector3.up);
                Find<FirstPersonController>().Flashlight?.Toggle();
                await Awaitable.NextFrameAsync();
                using (var take=new CinematicTake("encounter",Eye))
                    for (int i=0;i<144;i++) { Follow(human.transform,i,true); await take.Next(); }

                save.SaveActEntry("Act3");
                await Load("Act3");
                await Until(()=>save.Data.checkpointId=="A3-B02","generator failed");
                var actor=Find<StalkerAI>();
                Stage(new Vector3(7.15f,.33f,4.1f),actor.transform.position+Vector3.up);
                Find<FirstPersonController>().Flashlight?.Toggle();
                await Awaitable.NextFrameAsync();
                using (var take=new CinematicTake("change",Eye))
                    for(int i=0;i<213;i++)
                    {
                        Follow(actor.transform,i,true);
                        if (i==114) GameEvents.RaiseStoryBeatTriggered(new("A3-B04"));
                        await take.Next();
                    }
                Check(Find<CraneForms>().IsBoss,"recorded supernatural form");
                if (Mode=="takesStorm") return;
            }
            if (Mode is "takes" or "takesPhoto")
            {
                save.SaveActEntry("Act4");
                await Load("Act4");
                var photo=Find<FamilyPhoto>();
                var father=Find<StalkerAI>();
                if (!Find<CraneForms>().IsBoss) Find<CraneForms>().RequestBoss(true,false);
                typeof(StoryDirector).GetMethod("RestoreCommitted",Private).Invoke(Find<StoryDirector>(),new object[]{
                    new System.Collections.Generic.HashSet<string>{"A4-B01","A4-B02","A4-B03","A4-B04"}});
                typeof(FamilyPhoto).GetMethod("Restore",Private).Invoke(photo,new object[]{true,false});
                var at=photo.transform.position;
                Stage(at + Vector3.ProjectOnPlane(photo.transform.forward,Vector3.up)*1.24f-Vector3.up*.84f,at);
                await Awaitable.WaitForSecondsAsync(.5f);
                using (var take=new CinematicTake("memory",Eye))
                    for(int i=0;i<530;i++)
                    {
                        if(i==14) photo.Interact();
                        if(i==95) Detail("print-detail", Eye.transform.position+Eye.transform.forward,30);
                        await take.Next();
                    }
                Check(father.PostRevealMode && save.Data.checkpointId=="A4-B05","recorded protection");
                if (Mode=="takesPhoto") return;
            }
            save.SaveActEntry("Act5");
            await Load("Act5");
            var finale=Find<CraneFinale>();
            if (!Find<CraneForms>().IsBoss) Find<CraneForms>().RequestBoss(true,false);
            GameEvents.RaiseStorySignal("courtyard-floods");
            var tape=Find<RecordedTransmitter>();
            if (tape) typeof(RecordedTransmitter).GetMethod("RestoreStopped",Private).Invoke(tape,null);
            Stage(new Vector3(-19.25f,.79f,-1.9f),finale.transform.position+Vector3.up);
            Find<FirstPersonController>().Flashlight?.Toggle();
            await Awaitable.NextFrameAsync();
            using (var take=new CinematicTake("protect",Eye))
            {
                for (int i=0;i<240;i++)
                {
                    Follow(finale.transform,i);
                    if (i==15) GameEvents.RaiseStorySignal("hold-light");
                    await take.Next();
                    if (i>120 && save.Data.flags.Contains("A5-B03")) break;
                }
            }
            if (Mode=="takesProtect") return;
            if (Find<FirstPersonController>().Flashlight is { IsOn:true } torch) torch.Toggle();
            await Until(()=>save.Data.flags.Contains("A5-B03"),"intervention");
            if(Mode=="takesEnd")
            {
                Stage(new Vector3(-4,.27f,-13.9f),new Vector3(-4,1,-22));
                await Awaitable.WaitForSecondsAsync(.25f);
                var group=UnityEngine.Object.FindObjectsByType<DrownedFigure>();
                Debug.Log("BODY GROUP "+group.Length+" "+string.Join(" ",Array.ConvertAll(group,f=>f.transform.position.ToString())));
                using var crowd=new CinematicTake("group",Eye);
                for(int i=0;i<215;i++)
                {
                    if(i==18) GameEvents.RaiseDawnThresholdReached(90);
                    await crowd.Next();
                }
            }
            else GameEvents.RaiseDawnThresholdReached(90);
            await Until(()=>save.Data.checkpointId=="A5-B04","dawn");
            Time.timeScale=4;
            await Awaitable.WaitForSecondsAsync(16);
            Time.timeScale=1;
            await Until(()=>!SubtitleUI.Instance || !SubtitleUI.Instance.Busy,"quiet before shore");
            var shore=Find<ShorelineEnding>();
            var player=Find<FirstPersonController>();
            var capsule=player.GetComponent<CharacterController>();
            var boat=Find<BoatEnding>();
            capsule.enabled=false;
            player.transform.position=shore.GetComponent<Collider>().bounds.center;
            capsule.enabled=true;
            Physics.SyncTransforms();
            using (var take=new CinematicTake("shore",Eye))
                for (int i=0;i<900 && boat.Prompt==null;i++)
                {
                    await take.Next();
                    if (i==135) Detail("shore-kneel",finale.transform.position+Vector3.up*.89f,26);
                }
            Check(boat.Prompt!=null,"recorded farewell");
            if (Mode=="takesEnd" || Environment.GetEnvironmentVariable("ACTOR_LENS")=="1") return;
            var speaker=Find<Boatman>();

            var presentation=speaker.GetComponent<BoatmanPresentation>();
            var face=(Transform)typeof(BoatmanPresentation).GetProperty("Face",Private).GetValue(presentation);
            typeof(FirstPersonController).GetMethod("FramePeek",Private).Invoke(player,new object[]{face.position});
            await Awaitable.WaitForSecondsAsync(.35f);
            var reader=Find<LogbookReaderUI>();
            int ledger=0;
            using (var take=new CinematicTake("return",Eye))
            {
                for(int i=0;i<660;i++)
                {
                    if(i==14) boat.Interact();
                    if(reader.IsOpen && ++ledger==84) reader.Close();
                    await take.Next();
                    if (ledger>=84 && i%8==0 && GameObject.Find("Return to Main Menu")) break;
                }
            }
            Check(GameObject.Find("Return to Main Menu"),"recorded credits");
        }

        static async Awaitable Measure()
        {
            if(Mode=="finaleTiming")
            {
                var save=Find<SaveSystem>();
                save.NewGame();
                save.SaveActEntry("Act5");
                await Load("Act5");
                GameEvents.RaiseStorySignal("courtyard-floods");
                Stage(new Vector3(-4,.27f,-13.9f),new Vector3(-4,1,-22));
                await Until(()=>UnityEngine.Object.FindObjectsByType<DrownedFigure>().Length==14,"fourteen Drowned");
            }
            else
            {
                Find<ActFlowController>().StartNew();
                await Until(()=>Find<FerryVoyage>() && Find<FerryVoyage>().Seconds>3.4f,"live crossing for timing");
            }
            var eye=Eye;
            foreach (int w in new[]{1280,1920})
            {
                int h=w*9/16;
                var previous=eye.targetTexture;
                int renders=0;
                void Count(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera)
                {
                    if (camera==eye) renders++;
                }
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=Count;
                var rt=RenderTexture.GetTemporary(w,h,24);
                try
                {
                    eye.targetTexture=rt;
                    for(int i=0;i<4;i++) await Awaitable.NextFrameAsync();
                    bool manual=renders==0;
                    for(int i=0;i<45;i++)
                    {
                        if (manual) eye.Render();
                        await Awaitable.NextFrameAsync();
                    }
                    renders=0;
                    Check(eye.pixelWidth==w && eye.pixelHeight==h && rt.IsCreated(),"active render target");
                    const int n=360;
                    double[] frames=new double[n];
                    int collections=GC.CollectionCount(0);
                    double begin=Time.realtimeSinceStartupAsDouble, prior=begin;
                    for(int i=0;i<n;i++)
                    {
                        if (manual) eye.Render();
                        await Awaitable.NextFrameAsync();
                        double now=Time.realtimeSinceStartupAsDouble;
                        frames[i]=(now-prior)*1000;
                        prior=now;
                    }
                    Check(renders>=n,"real camera renders at "+w);
                    Array.Sort(frames);
                    double low=0;
                    for(int i=n-4;i<n;i++) low+=frames[i];
                    Debug.Log($"EDITOR TIMING {w}x{h} renders={renders} manual={manual} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} frames={n} fps={n/(prior-begin):F2} median={frames[179]:F2} p95={frames[341]:F2} p99={frames[356]:F2} low={4000/low:F2} max={frames[359]:F2} gc={GC.CollectionCount(0)-collections} textures={Texture.currentTextureMemory}");
                }
                finally
                {
                    UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=Count;
                    eye.targetTexture=previous;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }
        }
    }
}
