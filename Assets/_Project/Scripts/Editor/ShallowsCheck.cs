using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class ShallowsCheck
    {
        const string Key="TheLightHouse.ShallowsCheck";

        public static void Run()
        {
            if(!Application.isBatchMode || !PlayerSettings.productName.StartsWith("KeeperQA-"))
                throw new InvalidOperationException("Use the isolated KeeperQA project copy.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act5.unity");
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Init()=>EditorApplication.playModeStateChanged+=Check;

        static void Require(bool valid,string message)
        {
            if(!valid) throw new Exception(message);
            Debug.Log("SHALLOWS PASS "+message);
        }

        static async void Check(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Key,false)) return;
            SessionState.EraseBool(Key);
            try
            {
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
                var manager=Object.FindAnyObjectByType<DrownedManager>();
                var figures=Object.FindObjectsByType<DrownedFigure>();
                Require(manager && figures.Length==14 && figures.Select(f=>f.ShorePosition).Distinct().Count()==14 &&
                    figures.All(f=>f.transform.position==f.ShorePosition),"14 unique authored shore spawns");
                Require(figures.All(f=>f.GetComponentInChildren<ShallowsPresentation>() &&
                    f.GetComponentInChildren<Animator>().isHuman &&
                    f.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh),"active humanoid visual on every figure");
                manager.enabled=false;
                Time.timeScale=1;
                Time.captureDeltaTime=1f/30;
                Require(figures.All(f=>!f.GetComponentInChildren<Animator>().applyRootMotion &&
                    !f.GetComponentInChildren<UnityEngine.AI.NavMeshAgent>() && f.transform.position.y < -2.65f),
                    "submerged origin and one locomotion authority");
                var emerge=typeof(DrownedFigure).GetMethod("Emerge",BindingFlags.Instance|BindingFlags.NonPublic);
                foreach(var body in figures) emerge.Invoke(body,null);
                await Awaitable.WaitForSecondsAsync(21);
                Require(figures.All(f=>f.transform.position.y > -1.2f && f.transform.position.y < -.54f),
                    "each unauthorised approach stops on a submerged shelf");
                var sideField=typeof(DrownedFigure).GetField("sidePressure",BindingFlags.Instance|BindingFlags.NonPublic);
                var routes=figures.Where(f=>f.name.StartsWith("Finale Drowned")).OrderBy(f=>f.name).ToArray();
                var side=routes.First(f=>(bool)sideField.GetValue(f));
                var figure=routes.First(f=>!(bool)sideField.GetValue(f));
                Debug.Log($"SHALLOWS ROUTES side={side.name} door={figure.name}");
                var model=figure.GetComponentInChildren<ShallowsPresentation>();
                var animator=model.GetComponentInChildren<Animator>();
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var eye=new GameObject("Test observer").AddComponent<Camera>();
                eye.enabled=false;
                Physics.SyncTransforms();
                var point=figure.transform.position+Vector3.up;
                eye.transform.position=point+figure.transform.forward*1.5f+Vector3.up*.6f;
                eye.transform.LookAt(point);
                figure.CheckVisibility(eye);
                Require(figure.Seen && !figure.Advance(),"direct gaze blocks advance");
                eye.transform.forward=Vector3.up;
                figure.CheckVisibility(eye);
                side.CheckVisibility(eye);
                var pathField=typeof(DrownedFigure).GetField("path",BindingFlags.Instance|BindingFlags.NonPublic);
                int steps=((Vector3[])pathField.GetValue(side)).Length-1;
                for(int i=0;i<steps;i++) Require(side.Advance(),"side route advances unseen");
                Require(!side.Advance() && !side.AtDoor && manager.FiguresAtDoor==0,"side route ends without door pressure");
                typeof(DrownedFigure).GetMethod("SetPresentationAllowed",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(figure,new object[]{true});
                for(int i=1;i<((Vector3[])pathField.GetValue(figure)).Length;i++) figure.Advance();
                Require(!figure.AtDoor && manager.FiguresAtDoor==0,"a scheduled step cannot reach through the courtyard");
                int announcements=0;
                void Reached(FigureAtDoorEvent e) { if(e.Figure==figure) announcements++; }
                GameEvents.FigureAtDoor+=Reached;
                float deadline=Time.time+48;
                while(!figure.AtDoor && Time.time<deadline) await Awaitable.NextFrameAsync();
                Require(figure.AtDoor && manager.FiguresAtDoor==1,"unseen approach reaches door");
                deadline=Time.realtimeSinceStartup+8;
                while(!animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Door Reach") &&
                    Time.realtimeSinceStartup<deadline) await Awaitable.NextFrameAsync();
                Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Door Reach"),"door reach plays");
                while(animator.GetCurrentAnimatorStateInfo(0).normalizedTime<.4f && Time.realtimeSinceStartup<deadline)
                    await Awaitable.NextFrameAsync();
                var portrait=figure.transform.position+Vector3.up;
                eye.transform.position=portrait+model.transform.forward*2.8f+Vector3.up*.25f;
                eye.transform.LookAt(portrait);
                eye.fieldOfView=47;
                eye.clearFlags=CameraClearFlags.SolidColor;
                eye.backgroundColor=new Color(.035f,.07f,.09f);
                var light=eye.gameObject.AddComponent<Light>();
                light.type=LightType.Point;
                light.range=7;
                light.intensity=8;
                light.color=new Color(.74f,.89f,1);
                var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
                skin.gameObject.layer=30;
                eye.cullingMask=1<<30;
                var rt=RenderTexture.GetTemporary(768,864,24);
                var previous=RenderTexture.active;
                eye.targetTexture=rt;
                eye.Render();
                RenderTexture.active=rt;
                var shot=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                shot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                System.IO.Directory.CreateDirectory("evidence");
                System.IO.File.WriteAllBytes("evidence/door-reach.jpg",shot.EncodeToJPG(92));
                RenderTexture.active=previous;
                eye.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(shot);
                figure.Divert(figure.transform.position+Vector3.right*3,2);
                Require(manager.FiguresAtDoor==0,"diversion removes pressure");
                await Awaitable.WaitForSecondsAsync(3);
                Require(figure.Advance(),"can rejoin door");
                await Awaitable.WaitForSecondsAsync(6);
                Require(manager.FiguresAtDoor==1,"pressure resumes on arrival");
                GameEvents.FigureAtDoor-=Reached;
                Require(announcements==1,"diversion never duplicates the first arrival signal");
                figure.StepBack();
                Require(!figure.AtDoor,"repel cancels attack");
                foreach(var body in figures) body.ReturnToWater(.4f,2);
                Require(!figure.Advance(),"dawn rejects advances");
                await Awaitable.WaitForSecondsAsync(1);
                Require(figure.gameObject.activeSelf,"no disappearance on the first turn");
                deadline=Time.time+60;
                var positions=figures.Select(f=>f.transform.position).ToArray();
                while(figures.Any(f=>f.gameObject.activeSelf) && Time.time<deadline)
                {
                    await Awaitable.NextFrameAsync();
                    for(int i=0;i<figures.Length;i++)
                    {
                        var current=figures[i].transform.position;
                        if(Vector3.Distance(positions[i],current)>Time.deltaTime*3+.001f)
                            throw new Exception("Discontinuous retreat "+figures[i].name);
                        positions[i]=current;
                    }
                }
                Require(figures.All(f=>!f.gameObject.activeSelf && f.transform.position.y < -2.65f),
                    "all fourteen submerged after dawn");
                await Awaitable.WaitForSecondsAsync(2);
                Require(figures.All(f=>!f.gameObject.activeSelf),"retirement persists");
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e); EditorApplication.Exit(1);}
        }
    }
}
