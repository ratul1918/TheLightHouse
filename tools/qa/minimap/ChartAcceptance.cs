// Copy into the disposable Native Campaign QA project alongside NativeCampaignQa.
using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class ChartAcceptance : MonoBehaviour
    {
        string output;
        int frame;
        float next;
        readonly System.Collections.Generic.HashSet<string> seen=new();
        IslandChart chart;
        RectTransform playerMark;
        CanvasGroup group;
        Text title;
        FirstPersonController player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(!Application.productName.EndsWith("Chart Native Campaign QA") ||
                string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8B_EVIDENCE"))) return;
            var host=new GameObject("Chart acceptance");DontDestroyOnLoad(host);host.AddComponent<ChartAcceptance>();
        }
        void Awake() {output=Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8B_EVIDENCE");Directory.CreateDirectory(Path.Combine(output,"motion"));SceneManager.sceneLoaded+=Load;}
        void OnDestroy(){SceneManager.sceneLoaded-=Load;}
        void Load(Scene scene,LoadSceneMode mode){StartCoroutine(Bind());}
        IEnumerator Bind()
        {
            yield return null;chart=FindAnyObjectByType<IslandChart>();if(!chart)yield break;
            var chartFrame=chart.transform.Find("Navigation chart");
            group=chartFrame.GetComponent<CanvasGroup>();title=chartFrame.Find("Location").GetComponent<Text>();
            playerMark=(RectTransform)chartFrame.Find("Soundings/Daniel");player=FindAnyObjectByType<FirstPersonController>();
        }
        void LateUpdate()
        {
            if(!group||group.alpha<.6f||!playerMark.gameObject.activeInHierarchy)return;
            string scene=SceneManager.GetActiveScene().name;
            string location=title.text.Replace("/","-");
            if(seen.Add(scene+location)) {
                ScreenCapture.CaptureScreenshot(Path.Combine(output,scene+"-"+location+".png"));
                Debug.Log($"CHART TRACK {scene} {location} feet={player.transform.position} arrow={playerMark.anchorMin} yaw={player.transform.eulerAngles.y} compass={playerMark.localEulerAngles.z}");
            }
            if(scene=="Act1" && player.transform.position.y>1 && frame<150 && Time.unscaledTime>=next)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(output,"motion",frame.ToString("D4")+".png"));frame++;next=Time.unscaledTime+.20f;
            }
        }
        public static async Awaitable DockChecks(Keyboard keyboard)
        {
            string output=Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8B_EVIDENCE");
            var chart=FindAnyObjectByType<IslandChart>(); var player=FindAnyObjectByType<FirstPersonController>();
            var rect=(RectTransform)chart.transform.Find("Navigation chart");var vis=rect.GetComponent<CanvasGroup>();
            var manager=GameSettingsManager.Instance;
            var options=manager.CurrentOptions;
            async Awaitable Press(Key key)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();
            }
            void Check(bool b,string detail){if(!b)throw new InvalidOperationException("CHART FAIL "+detail);Debug.Log("CHART PASS "+detail);}
            await Awaitable.WaitForSecondsAsync(.5f);
            Check(vis.alpha>.3f,"visible on playable dock");
            await Press(Key.M);Check(!player.MovementEnabled && Time.timeScale==1 && rect.Find("Chart legend").gameObject.activeSelf,"expanded chart owns movement with time running");
            ScreenCapture.CaptureScreenshot(Path.Combine(output,"expanded.png"));await Awaitable.NextFrameAsync();
            await Press(Key.Escape);Check(player.MovementEnabled && Time.timeScale==1,"Escape restores gameplay");
            var action=player.ChartInput;action.ApplyBindingOverride(0,"<Keyboard>/n");await Press(Key.N);
            Check(rect.Find("Chart legend").gameObject.activeSelf,"rebound map input");await Press(Key.N);action.RemoveBindingOverride(0);
            await Press(Key.Escape);
            var pause=FindAnyObjectByType<PauseMenu>();
            Check(Time.timeScale==0,"pause owns gameplay after chart closed");
            pause.OpenSettings();
            var menu=FindAnyObjectByType<SettingsMenuUI>();menu.SelectTab(SettingsMenuUI.Tab.Gameplay);
            for(int i=0;i<20;i++)await Awaitable.NextFrameAsync();
            ScreenCapture.CaptureScreenshot(Path.Combine(output,"settings.png"));await Awaitable.NextFrameAsync();
            menu.Close();pause.Resume();
            foreach(var dims in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440),new Vector2Int(2560,1080)})
            {
                Screen.SetResolution(dims.x,dims.y,FullScreenMode.Windowed);await Awaitable.WaitForSecondsAsync(.45f);
                var corners=new Vector3[4];rect.GetWorldCorners(corners);
                Check(corners[0].x>=0 && corners[2].x<=Screen.width+.1f && corners[0].y>=0 && corners[2].y<=Screen.height+.1f,"chart fits actual "+Screen.width+"x"+Screen.height);
                ScreenCapture.CaptureScreenshot(Path.Combine(output,$"hud-{Screen.width}x{Screen.height}.png"));
            }
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);
            for(int i=0;i<4;i++){QualitySettings.SetQualityLevel(i);await Awaitable.WaitForSecondsAsync(.3f);Check(vis.alpha>.3f,"preset "+QualitySettings.names[i]);}
            QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names,"Low"));
            manager.CurrentOptions.chartEnabled=false;
            await Awaitable.WaitForSecondsAsync(.4f);
            Vector3 initial=player.transform.position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));
            await Awaitable.WaitForSecondsAsync(.45f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            await Awaitable.NextFrameAsync();
            Check(Vector3.Distance(initial,player.transform.position)>.25f && vis.alpha<.01f,"ordinary movement with mini-map off");
            foreach(bool on in new[]{false,true,false,true})
            {
                manager.CurrentOptions.chartEnabled=on;await Awaitable.WaitForSecondsAsync(1f);Check((vis.alpha>.3f)==on,"visibility "+on);
                string tag="BENCH chart="+on;
                var timer=new System.Diagnostics.Stopwatch();var timings=new FrameTiming[1];double cpu=0,gpu=0;int samples=0;
                long mem=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
                timer.Start();
                for(int i=0;i<360;i++){FrameTimingManager.CaptureFrameTimings();await Awaitable.NextFrameAsync();if(FrameTimingManager.GetLatestTimings(1,timings)>0){cpu+=timings[0].cpuFrameTime;gpu+=timings[0].gpuFrameTime;samples++;}}
                Debug.Log($"{tag} frameMs={timer.Elapsed.TotalMilliseconds/360:F3} cpu={cpu/Math.Max(1,samples):F3} gpu={gpu/Math.Max(1,samples):F3} timings={samples} allocated={mem}");
            }
        }
    }
}
