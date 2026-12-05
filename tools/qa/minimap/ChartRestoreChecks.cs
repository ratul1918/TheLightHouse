using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using Object=UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class ChartRestoreChecks
    {
        const string Key="ChartRestoreChecks.Active";
        public static void Run()
        {
            if(!PlayerSettings.productName.EndsWith("Chart Restore QA")) throw new InvalidOperationException("Requires the dedicated QA profile");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }
        [InitializeOnLoadMethod] static void Listen()=>EditorApplication.playModeStateChanged+=Entered;
        static async void Entered(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key,false))return;
            if(state==PlayModeStateChange.EnteredEditMode){SessionState.EraseBool(Key);EditorApplication.Exit(SessionState.GetInt(Key+"Code",1));return;}
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            try
            {
                await Awaitable.NextFrameAsync();
                var flow=Object.FindAnyObjectByType<ActFlowController>();
                flow.Continue();
                await Until(()=>SceneManager.GetActiveScene().name=="Act1" && Ready());
                Check("Continue");
                var canvas=ChartCanvas();var player=Object.FindAnyObjectByType<FirstPersonController>();
                GameEvents.RaiseReadingStateChanged(new ReadingStateChangedEvent(true,1,1));
                await Until(()=>canvas.alpha<.01f);
                GameEvents.RaiseReadingStateChanged(new ReadingStateChangedEvent(false,1,1));
                await Until(()=>canvas.alpha>.8f);
                Debug.Log("CHART RESTORE PASS reading hide and recovery");
                var interactor=player.GetComponentInChildren<Interactor>();
                var lamp=Object.FindAnyObjectByType<LanternInteract>();
                var hold=typeof(GameEvents).GetMethod("RaiseViewmodelInteractionChanged",BindingFlags.NonPublic|BindingFlags.Static);
                hold.Invoke(null,new object[]{interactor,lamp,true});
                await Until(()=>canvas.alpha<.01f);
                hold.Invoke(null,new object[]{interactor,lamp,false});
                await Until(()=>canvas.alpha>.8f);
                Debug.Log("CHART RESTORE PASS physical task hide and recovery");
                if(!(bool)typeof(ActFlowController).GetMethod("TryRetryCheckpoint",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(flow,null))throw new InvalidOperationException("Retry rejected");
                await Until(()=>!canvas && Ready());
                Check("Retry");
                GameEvents.RaiseObjectiveChanged("Repair the auxiliary circuit at the fuse box");
                var activeChart=Object.FindAnyObjectByType<IslandChart>();
                var destination=typeof(IslandChart).GetField("target",BindingFlags.NonPublic|BindingFlags.Instance);
                if(!((Transform)destination.GetValue(activeChart)).GetComponent<LanternInteract>())throw new InvalidOperationException("Marker selected decorative lamp");
                GameEvents.RaiseObjectiveChanged("Follow the signal");
                if(((Transform)destination.GetValue(activeChart)).GetComponent<Door>().DoorId!="cellar-door")throw new InvalidOperationException("Marker missed public cellar entrance");
                GameEvents.RaiseObjectiveChanged("Stay quiet");
                if(destination.GetValue(activeChart)!=null)throw new InvalidOperationException("Stale physical marker");
                Debug.Log("CHART RESTORE PASS authorized physical lamp, public cellar entrance and contextual marker removal");
                var manager=GameSettingsManager.Instance;
                var original=JsonUtility.FromJson<GameOptionsData>(JsonUtility.ToJson(manager.CurrentOptions));
                manager.UpdateOptions(o=>{o.chartEnabled=false;o.chartSize=2;o.chartOpacity=.55f;});
                var stored=JsonUtility.FromJson<GameOptionsData>(PlayerPrefs.GetString("TheLightHouse_Settings"));
                if(stored.chartEnabled || stored.chartSize!=2 || Mathf.Abs(stored.chartOpacity-.55f)>.001f)throw new InvalidOperationException("Map preferences did not persist");
                manager.SetOptions(original);
                var actions=Resources.Load<InputActionAsset>("InputSystem_Actions");
                var clone=Object.Instantiate(actions);
                InputRebindManager.ApplyManualOverride(clone,"Map",0,"<Keyboard>/n");
                InputRebindManager.SaveOverrides(clone);
                clone.RemoveAllBindingOverrides();
                InputRebindManager.LoadOverrides(clone);
                if(clone.FindAction("Player/Map").bindings[0].effectivePath!="<Keyboard>/n")throw new InvalidOperationException("Map key did not persist");
                InputRebindManager.ResetBinding(clone,"Map",0);
                Object.Destroy(clone);
                Debug.Log("CHART RESTORE PASS map visibility, size, opacity and binding round trip");
                var chart=Object.FindAnyObjectByType<IslandChart>();
                var tick=(Action)Delegate.CreateDelegate(typeof(Action),chart,typeof(IslandChart).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic));
                for(int i=0;i<100;i++)tick();
                long start=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<500;i++)tick();
                long allocated=GC.GetAllocatedBytesForCurrentThread()-start;
                Debug.Log("CHART STATIONARY managed bytes for 500 warm same-frame HUD ticks: "+allocated);
                SessionState.SetInt(Key+"Code",0);
            }
            catch(Exception e){Debug.LogException(e);SessionState.SetInt(Key+"Code",1);}
            finally{EditorApplication.ExitPlaymode();}
        }
        static CanvasGroup ChartCanvas()=>Object.FindAnyObjectByType<IslandChart>()?.transform.Find("Navigation chart")?.GetComponent<CanvasGroup>();
        static bool Ready()=>ChartCanvas() is {} canvas && canvas && canvas.alpha>.8f;
        static void Check(string label)
        {
            var save=Object.FindAnyObjectByType<SaveSystem>();
            if(!save.Data.flags.Contains("chart/room/dock"))throw new InvalidOperationException(label+" lost dock discovery");
            var mark=ChartCanvas().transform.Find("Soundings/Daniel");
            if(!mark.gameObject.activeInHierarchy)throw new InvalidOperationException(label+" missing player marker");
            Debug.Log("CHART RESTORE PASS "+label+" retains dock discovery and renders Daniel");
        }
        static async Awaitable Until(Func<bool> test)
        {
            double deadline=Time.realtimeSinceStartupAsDouble+55;
            while(!test())
            {
                if(Time.realtimeSinceStartupAsDouble>deadline)throw new TimeoutException("Chart transition deadline");
                await Awaitable.NextFrameAsync();
            }
        }
    }
}
