using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class KeeperFlowCheck
    {
        const string Session="TheLightHouse.KeeperFlow";
        static bool receipt;
        static void Message(string type,string payload,long seq)
        {
            if(type!="PROFILE_SAVED") return;
            receipt=payload.Contains("saved");
            Debug.Log($"KEEPER WS {type} seq={seq} confirmed={receipt}");
        }

        [InitializeOnLoadMethod]
        static void Init()=>EditorApplication.playModeStateChanged+=Test;

        public static void Run()
        {
            if(!Application.isBatchMode || !PlayerSettings.productName.StartsWith("KeeperQA-"))
                throw new InvalidOperationException("Use a disposable project copy named KeeperQA-… to isolate saves.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Session,true);
            EditorApplication.EnterPlaymode();
        }

        static async Awaitable Press(string path)
        {
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            var node=GameObject.Find(path);
            if(!node || !node.TryGetComponent<Button>(out var button) || !button.IsInteractable())
                throw new Exception("Unavailable button "+path);
            Canvas.ForceUpdateCanvases();
            var rect=(RectTransform)node.transform;
            var pointer=new PointerEventData(EventSystem.current) {
                position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))
            };
            var hits=new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer,hits);
            if(hits.Count==0 || hits[0].gameObject.GetComponentInParent<Button>()!=button)
                throw new Exception("Blocked button "+path+" at "+pointer.position+" screen "+Screen.width+" x "+Screen.height+" by "+(hits.Count==0?"no hit":hits[0].gameObject.name));
            ExecuteEvents.Execute(node,pointer,ExecuteEvents.pointerClickHandler);
        }

        static async Awaitable Until(Func<bool> test,string operation)
        {
            float start=Time.realtimeSinceStartup;
            while(!test() && Time.realtimeSinceStartup-start<22) await Awaitable.NextFrameAsync();
            if(!test()) throw new Exception("Timed out waiting for "+operation);
            Debug.Log("KEEPER PASS "+operation);
        }

        static async Awaitable Wait(float duration=.55f)
        {
            float finish=Time.realtimeSinceStartup+duration;
            while(Time.realtimeSinceStartup<finish) await Awaitable.NextFrameAsync();
        }

        static void Shot(string file)=>FinalUiPlaybackCapture.Save(file,uiDistance:1);
        static async void Test(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Session,false))return;
            SessionState.EraseBool(Session);
            receipt=false;
            NetworkRuntimeState.DirectorMessage+=Message;
            try
            {
                await Awaitable.NextFrameAsync();
                await Wait(.65f);
                Shot("01-studio");
                await Until(()=>!Object.FindAnyObjectByType<StudioIntroduction>() && GameObject.Find("Account Panel"),"account gate");
                await Wait();
                Shot("02-account");
                var name=GameObject.Find("Username field").GetComponent<InputField>();
                var password=GameObject.Find("Password field").GetComponent<InputField>();
                var auth=Object.FindAnyObjectByType<AuthClient>();
                var client=Object.FindAnyObjectByType<NetworkClient>();
                name.text="watch-"+DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                string secret=Guid.NewGuid().ToString("N");
                await Press("Switch account mode");
                await Wait();
                Shot("02-register");
                var confirm=GameObject.Find("Confirm password field").GetComponent<InputField>();
                password.text="tiny";
                await Press("REGISTER");
                await Wait(.18f);
                if(!string.IsNullOrEmpty(auth.Token)) throw new Exception("Short password accepted");
                Shot("03-validation");
                password.text=secret;
                confirm.text="different";
                await Press("REGISTER");
                await Wait(.45f);
                if(!string.IsNullOrEmpty(auth.Token)) throw new Exception("Mismatched passwords accepted");
                Shot("03-mismatch");
                await Press("Switch account mode");
                if(password.text.Length>0 || confirm.text.Length>0) throw new Exception("Secrets retained");
                Debug.Log("KEEPER PASS registration confirmation and mode switch");
                await Press("PLAY OFFLINE");
                await Until(()=>GameObject.Find("NEW GAME") && !client.IsConnected,"offline guest menu");
                await Press("ACCOUNT");
                await Press("Switch account mode");
                confirm.text=secret;
                password.text=secret;
                await Press("REGISTER");
                await Until(()=>auth.AccountVerified && client.IsConnected && GameObject.Find("NEW GAME"),"registered and connected");
                Debug.Log("KEEPER demo account "+auth.Username);
                await Wait(.45f);
                Shot("04-menu");
                await Press("ACCOUNT");
                await Press("SIGN OUT");
                await Until(()=>string.IsNullOrEmpty(auth.Token)&&!client.IsConnected,"signed out");
                password.text=secret;
                await Press("SIGN IN");
                await Until(()=>auth.AccountVerified && client.IsConnected && GameObject.Find("NEW GAME"),"logged back in");
                await Press("NEW GAME");
                if(GameObject.Find("PROCEED")) await Press("PROCEED");
                await Until(()=>GameObject.Find("Daniel preview"),"preview");
                await Wait(1.1f);
                Shot("05-outfit");
                var play=GameObject.Find("Turntable").GetComponentInChildren<Animator>();
                var hand=play.GetBoneTransform(HumanBodyBones.RightHand);
                var initial=hand.position;
                await Wait(.6f);
                float movement=Vector3.Distance(initial,hand.position);
                if(movement<.0001f) throw new Exception("Idle pose is static");
                Debug.Log("KEEPER idle movement "+movement);
                await Press("Previous category");
                await Press("Next option");
                await Wait();
                Shot("05-watch");
                await Press("Colour 1/Preview");
                await Wait();
                Shot("05-compass");
                await Press("Reset outfit");
                await Press("Jacket next");
                await Press("Sweater previous");
                await Press("Sweater previous");
                await Press("Trousers previous");
                await Press("Boots next");
                await Press("Boots next");
                await Press("Boots next");
                var preview=GameObject.Find("Daniel preview");
                var pointer=new PointerEventData(EventSystem.current) {delta=new Vector2(-90,0)};
                ExecuteEvents.Execute(preview,pointer,ExecuteEvents.dragHandler);
                await Wait();
                Shot("06-turned");
                pointer.delta=new Vector2(90,0);
                ExecuteEvents.Execute(preview,pointer,ExecuteEvents.dragHandler);
                await Press("Primary action");
                await Press("Zoom");
                await Wait();
                Shot("07-closeup");
                await Press("Zoom");
                await Press("Choose Story");
                await Wait(.8f);
                Shot("08-difficulty");
                await Press("Primary action");
                await Until(()=>GameObject.Find("Ferry prologue"),"departure");
                await Wait(1);
                Shot("09-intro");
                await Until(()=>receipt,"profile receipt");
                if(GameObject.Find("Skip intro")) await Press("Skip intro");
                await Until(()=>SceneManager.GetActiveScene().name=="Act1" && Object.FindAnyObjectByType<DanielViewmodel>(),"campaign");
                await Wait(1.5f);
                Shot("10-ferry");
                var arms=Object.FindAnyObjectByType<DanielViewmodel>();
                var skin=(SkinnedMeshRenderer)typeof(DanielViewmodel).GetField("skin",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(arms);
                var dye=new MaterialPropertyBlock();
                skin.GetPropertyBlock(dye,1);
                if(skin.sharedMesh.name!="DanielArm_R" || skin.sharedMesh.subMeshCount!=2 || dye.GetColor("_BaseColor").b<1 || GameObject.Find("Turntable") ||
                    GameSettingsManager.Instance.CurrentOptions.difficulty!=0) throw new Exception("Sleeve, difficulty or preview isolation");
                Debug.Log("KEEPER PASS first person sleeve, difficulty and studio cleanup");
                using var get=UnityWebRequest.Get(Resources.Load<NetworkConfig>("NetworkConfig").BaseUrl+"/profile");
                get.SetRequestHeader("Authorization","Bearer "+auth.Token);
                get.timeout=6;
                await get.SendWebRequest();
                var loaded=JsonUtility.FromJson<KeeperProfile>(get.downloadHandler.text);
                if(get.responseCode!=200 || loaded.jacket!=1 || loaded.sweater!=4 || loaded.trousers!=5 ||
                   loaded.boots!=3 || loaded.difficulty!=0) throw new Exception("Profile did not persist");
                Debug.Log("KEEPER PASS server readback Atlantic / Ochre / Slate / Oxblood / Story");
                EditorApplication.Exit(0);
            }
            catch(Exception error){ Debug.LogException(error); EditorApplication.Exit(1); }
            finally{ NetworkRuntimeState.DirectorMessage-=Message; }
        }
    }
}
