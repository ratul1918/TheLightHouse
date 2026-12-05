// Focused Play Mode captures. Never installed in the production player.
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class ChartWeatherCaptures
    {
        const string Session="Chart.WeatherEvidence";
        public static void Run()
        {
            if(!PlayerSettings.productName.Contains("Chart") || !PlayerSettings.productName.Contains("QA"))
                throw new InvalidOperationException("Requires disposable QA project");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Session,true);
            EditorApplication.EnterPlaymode();
        }
        [InitializeOnLoadMethod] static void Listen()=>EditorApplication.playModeStateChanged+=Play;
        static async void Play(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Session,false))return;
            if(state==PlayModeStateChange.EnteredEditMode){SessionState.EraseBool(Session);EditorApplication.Exit(SessionState.GetInt(Session+"Exit",1));return;}
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            try
            {
                foreach(int act in new[]{3,5})
                {
                    await SceneManager.LoadSceneAsync("Act"+act);
                    for(int i=0;i<5;i++)await Awaitable.NextFrameAsync();
                    var player=Object.FindAnyObjectByType<FirstPersonController>();
                    var motor=player.GetComponent<CharacterController>();
                    var zone=Array.Find(Object.FindObjectsByType<RoomTrigger>(),r=>r.RoomId=="courtyard").GetComponent<BoxCollider>().bounds.center;
                    motor.enabled=false;player.transform.position=new Vector3(zone.x,.25f,zone.z-1);
                    player.transform.rotation=Quaternion.LookRotation(new Vector3(-.13f,0,1));motor.enabled=true;
                    var chart=Object.FindAnyObjectByType<IslandChart>().transform.Find("Navigation chart").GetComponent<CanvasGroup>();
                    await Awaitable.WaitForSecondsAsync(6f);
                    if(chart.alpha<.3f)throw new InvalidOperationException("Chart hidden in weather staging "+act);
                    FinalUiPlaybackCapture.Save("chart-act"+act+"-courtyard",1280,720);
                }
                SessionState.SetInt(Session+"Exit",0);
            }
            catch(Exception e){Debug.LogException(e);SessionState.SetInt(Session+"Exit",1);}
            finally{EditorApplication.ExitPlaymode();}
        }
    }
}
