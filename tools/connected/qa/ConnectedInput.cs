using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace TheLightHouse.Editor
{
    public static partial class SubjectivePlayMode
    {
        static string shotGroup;
        static int frameNumber;
        static async Awaitable MovementTakes(Keyboard keys)
        {
            var c=CoastClient.Current;
            if(Environment.GetEnvironmentVariable("WATCH_OFFLINE")!="1"){
            var auth=Find<AuthClient>();
            auth.SignIn(Resources.Load<NetworkConfig>("NetworkConfig"),"Test"+Guid.NewGuid().ToString("N").Substring(0,8),
                Guid.NewGuid().ToString("N")+"X4",true,r=>Debug.Log("Auth "+r));
            await Until(()=>c.Signed && c.Live,"authenticated socket");
            await Until(()=>Find<ConnectedMenu>(),"menu");
            KeeperProfile.Enter(auth.Username,null);
            Find<MainMenu>().CloseLogin();
            Debug.Log("ACTIVE ACCOUNT "+auth.Username);
            string invite=Environment.GetEnvironmentVariable("WATCH_INVITE");
            if(!string.IsNullOrEmpty(invite)){
                c.Create("companion");
                await Until(()=>c.State!=null,"watch opened",25);
                File.WriteAllText(invite,c.State.code);
                await Until(()=>!string.IsNullOrEmpty(c.State?.pending),"operator requesting access",80);
                c.Command("approve",target:c.State.pending);
                await Until(()=>c.Assisted,"operator approved",25);
            }
            }
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            bool filming=true;
            RecordConnected(()=>filming);
            try{
                if(Environment.GetEnvironmentVariable("PAIR_GAMES")==null){
                    shotGroup="campaign";
                    await NativeCampaignQa.Play(keys);
                    if(c.Signed){
                        bool received=false;
                        c.Request("/v2/profile",null,json=>{Debug.Log("WATCH PROFILE "+json);received=true;});
                        await Until(()=>received,"profile retrieved",20);
                    }
                    return;
                }
                await PlayRooms(keys,c);
            }finally{filming=false;}
        }
        static async void RecordConnected(Func<bool> filming)
        {
            bool benchmark=Environment.GetEnvironmentVariable("WATCH_TIMING")=="1";
            int pass=0;
            bool requested=false,resolved=false,ack=false;
            while(filming()){
                var c=CoastClient.Current;
                if(c && c.Assisted && SceneManager.GetActiveScene().name=="Act1" &&
                   WatchLog.Current && WatchLog.Current.Has("A1-B05")){
                    if(!requested){
                        c.Command("radio","Radio check. Advise on equipment.");
                        c.Command("sos",target:"Distress");
                        requested=true;
                    }
                    if(!resolved && c.State.distress=="responding"){
                        Debug.Log("WATCH RECEIVED "+c.State.response);
                        c.Command("resolve");resolved=true;
                    }
                    var reply=c.State.messages?.FirstOrDefault(m=>m.sender!=c.User);
                    if(!ack && reply!=null){
                        Debug.Log("WATCH REPLY "+reply.text);
                        c.Command("ack",target:reply.id.ToString());ack=true;
                    }
                }
                if(shotGroup!=null && Camera.main){
                    try{
                        string act=SceneManager.GetActiveScene().name;
                        var tag=shotGroup+"-"+(frameNumber++).ToString("D5");
                        FinalUiPlaybackCapture.Save(tag,960,540,Camera.main,.4f);
                        Debug.Log($"CAPTURED {tag} {act} {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");
                    }catch(Exception e){Debug.LogWarning(e.Message);}
                }
                if(benchmark && shotGroup=="campaign" && Camera.main && SaveSystem.IsAct(SceneManager.GetActiveScene().name) && pass++%7==0)
                    await RenderSample(Camera.main);
                double end=Time.realtimeSinceStartupAsDouble+(shotGroup=="campaign"?1.1:.32);
                while(filming() && Time.realtimeSinceStartupAsDouble<end){
                    await Awaitable.NextFrameAsync();
                    if(shotGroup=="campaign")Debug.Log($"WATCH FRAME {SceneManager.GetActiveScene().name} {Time.unscaledDeltaTime*1000:F2} {Screen.width}x{Screen.height}");
                }
            }
        }
        static async Awaitable RenderSample(Camera camera)
        {
            var scene=SceneManager.GetActiveScene();
            foreach(int w in new[]{1280,1920}){
                if(!camera || SceneManager.GetActiveScene()!=scene)return;
                int h=w*9/16;
                var original=camera.targetTexture;
                var target=RenderTexture.GetTemporary(w,h,24);
                var samples=new double[24];
                try{
                    camera.targetTexture=target;
                    double last=Time.realtimeSinceStartupAsDouble;
                    for(int i=-5;i<samples.Length;i++){
                        await Awaitable.NextFrameAsync();
                        if(!camera || scene!=SceneManager.GetActiveScene() || camera.targetTexture!=target || !camera.isActiveAndEnabled)return;
                        double now=Time.realtimeSinceStartupAsDouble;
                        if(i>=0)samples[i]=(now-last)*1000;
                        last=now;
                    }
                }finally{
                    if(camera && camera.targetTexture==target)camera.targetTexture=original;
                    RenderTexture.ReleaseTemporary(target);
                }
                foreach(double ms in samples)Debug.Log($"WATCH SAMPLE {scene.name} {ms:F3} {w}x{h}");
            }
        }
        static async Awaitable PlayRooms(Keyboard keys,CoastClient c)
        {
            bool guest=Application.productName.Contains("rival");
            var menu=Find<ConnectedMenu>();
            var mouse=InputSystem.AddDevice<Mouse>();
            var driver=new StandaloneMiniGameInputQa(keys,mouse);
            int beats=0,saves=0;
            GameEvents.StoryBeatTriggered+=_=>beats++;
            GameEvents.CheckpointReached+=_=>saves++;
            foreach(string game in Environment.GetEnvironmentVariable("PAIR_GAMES").Split(',')){
                menu.Open("Online Challenge");
                await Awaitable.WaitForSecondsAsync(.6f);
                string file=Path.Combine(Environment.GetEnvironmentVariable("PAIR_DIR"),game);
                if(guest){
                    await Until(()=>File.Exists(file),"invitation",180);
                    c.Join(File.ReadAllText(file));
                }else{
                    c.Create("private",game,1);
                    await Until(()=>c.State!=null,"create");
                    File.WriteAllText(file+".tmp",c.State.code);
                    File.Move(file+".tmp",file);
                }
                await Until(()=>c.State?.entries?.Length==2,"paired "+game,180);
                c.Command("ready");
                if(!guest){
                    await Until(()=>c.State.phase=="ready","ready",120);
                    c.Command("start");
                }
                await Until(()=>c.State.phase=="countdown","countdown",60);
                Debug.Log($"START {game} {c.State.start} {c.State.config}");
                frameNumber=0;shotGroup=game;
                await Until(()=>c.Racing,"entered",15);
                try{
                    var device=MiniGameDefinition.All.First(x=>x.Id==(game=="beacon-survival"?"power-rush":game));
                    await Until(()=>Find<MiniGameScreen>() && Find<MiniGameScreen>().ReadyForNavigation,"open");
                    await Awaitable.WaitForSecondsAsync(.32f);
                    await driver.Solve(device.Device);
                }catch(Exception ex){Debug.LogError("PLAY ERROR "+game+" "+ex);}
                await Awaitable.WaitForSecondsAsync(.7f);
                if(Find<DeviceShowcase>())Find<DeviceShowcase>().BackToLibrary();
                await Until(()=>c.State.phase=="finished","standings",190);
                foreach(var e in c.State.entries)Debug.Log($"RESULT {game} {e.name} {e.outcome} {e.elapsed} {e.score} {e.mistakes}");
                await Awaitable.WaitForSecondsAsync(1.3f);
                shotGroup=null;
                c.Leave();
                await Awaitable.WaitForSecondsAsync(.5f);
            }
            Check(beats==0 && saves==0,"campaign isolation");
        }
    }
}
