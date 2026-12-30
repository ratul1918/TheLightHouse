using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEngine.Rendering;
#endif

namespace TheLightHouse
{
    public sealed class ActFlowController : MonoBehaviour
    {
        internal static ActFlowController Instance { get; private set; }
        [SerializeField] bool enableSceneChaining;
        [SerializeField] string act1Scene="Act1",act2Scene="Act2",act3Scene="Act3",act4Scene="Act4",act5Scene="Act5";
        [SerializeField,Min(0f)] float transitionReleaseDelay=.1f;
        [SerializeField, Min(0f)] float continueCloudWait = 2f;
        [SerializeField, Min(0f)] float storyVoiceDrainTimeout = 15f;
        SaveSystem saves;
        bool transitioning;
        bool continuing;
        internal bool CanContinue => !continuing && !transitioning;
        string queuedAct;
        void Awake()
        {
            if (Instance && Instance != this)
            {
                enabled = false;
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            saves = GetComponent<SaveSystem>() ?? gameObject.AddComponent<SaveSystem>();
        }
        void OnDestroy(){if (Instance == this) Instance = null;}
#if UNITY_EDITOR
        // During activation Metal still exposes the fallback subshader. The first
        // URP game camera under the chapter fade has the real ForwardLit pass.
        static void PrepareDawn(ScriptableRenderContext context, Camera camera)
        {
            if (!camera || camera.cameraType != CameraType.Game) return;
            RenderPipelineManager.beginCameraRendering -= PrepareDawn;
            if (!LoadingScreenUI.Instance || !LoadingScreenUI.Instance.IsVisible) return;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit || !lit.isSupported) return;
            var sample = new Material(lit) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                int pass = sample.FindPass("ForwardLit");
                if (pass < 0) return;
                // One measured combination at the tower exit. An SRP collection
                // would also request GBuffer, which has no matching targets here.
                sample.shaderKeywords = new[] {
                    "_MAIN_LIGHT_SHADOWS", "_LIGHT_LAYERS", "_CLUSTER_LIGHT_LOOP", "FOG_EXP2",
                    "_NORMALMAP", "_ADDITIONAL_LIGHT_SHADOWS", "_REFLECTION_PROBE_BLENDING",
                    "_REFLECTION_PROBE_BOX_PROJECTION", "_REFLECTION_PROBE_ATLAS",
                    "_SCREEN_SPACE_OCCLUSION", "REFLECTION_PROBE_ROTATION", "_METALLICSPECGLOSSMAP"
                };
                if (!UnityEditor.ShaderUtil.IsPassCompiled(sample,pass))
                    UnityEditor.ShaderUtil.CompilePass(sample,pass,true);
            }
            finally { Destroy(sample); }
        }
#endif

        void OnEnable(){GameEvents.StoryBeatTriggered+=Beat;SceneManager.sceneLoaded+=Loaded;}
        void OnDisable(){GameEvents.StoryBeatTriggered-=Beat;SceneManager.sceneLoaded-=Loaded;}
        void Loaded(Scene scene,LoadSceneMode mode){if(mode==LoadSceneMode.Single)saves?.RestoreSceneState();}
        void Beat(StoryBeatTriggeredEvent e)
        {
            if(!enableSceneChaining)return;
            string next=e.Id switch {"A1-B06"=>act2Scene,"A2-B07"=>act3Scene,"A3-B09"=>act4Scene,"A4-B06"=>act5Scene,_=>""};
            if (string.IsNullOrEmpty(next) ||
                (saves.CommittedAct != null && saves.CommittedAct != SceneManager.GetActiveScene().name)) return;
            if (!Application.CanStreamedLevelBeLoaded(next))
            {
                Debug.LogError($"Campaign destination '{next}' is unavailable.", this);
                return;
            }
            saves.SaveActEntry(next, e);
            if (transitioning) queuedAct = next;
            else BeginTransition(next, waitForDialogue: true);
        }
        public void StartNew(){saves.NewGame();FindAnyObjectByType<RunTracker>()?.StartRun();BeginTransition(act1Scene);}
        public void Continue() => Continue(null);

        internal void Continue(System.Action onUnavailable, System.Action<GameSaveData, CloudSavePayload, System.Action<bool>> chooseConflict = null)
        {
            if (!CanContinue) return;
            if (saves == null) saves = GetComponent<SaveSystem>() ?? gameObject.AddComponent<SaveSystem>();
            StartCoroutine(ContinueRoutine(onUnavailable, chooseConflict));
        }

        IEnumerator ContinueRoutine(System.Action onUnavailable, System.Action<GameSaveData, CloudSavePayload, System.Action<bool>> chooseConflict)
        {
            continuing = true;
            LoadingScreenUI.EnsureInstance().Show("Finding your checkpoint…", showProgress: false);
            bool syncDone = false;
            bool loadSuccess = false;
            bool timedOut = false;
            bool awaitingChoice = false;

            int requestedSlot = saves.CurrentSlot;
            string requestedAccount = KeeperProfile.Account;
            bool localLoaded = saves.LoadWithCloudSync(success =>
            {
                if (awaitingChoice)
                {
                    FinishContinue(success, onUnavailable);
                    return;
                }
                loadSuccess = success;
                syncDone = true;
            }, () => timedOut, chooseConflict == null ? null : (local, remote, resolve) =>
            {
                awaitingChoice = true;
                LoadingScreenUI.Instance?.Hide();
                chooseConflict(local, remote, resolve);
            });

            float waitTimeout = continueCloudWait;
            while (!syncDone && !awaitingChoice && waitTimeout > 0f)
            {
                waitTimeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            if (awaitingChoice) yield break;
            timedOut = !syncDone;
            bool stillSelected = requestedSlot == saves.CurrentSlot && requestedAccount == KeeperProfile.Account;
            FinishContinue(stillSelected && (timedOut ? localLoaded : loadSuccess), onUnavailable);
        }

        void FinishContinue(bool loaded, System.Action onUnavailable)
        {
            continuing = false;
            if (loaded)
            {
                string targetAct = string.IsNullOrEmpty(saves.Data.act) ? act1Scene : saves.Data.act;
                FindAnyObjectByType<RunTracker>()?.ContinueRun(saves.CurrentSlot);
                BeginTransition(targetAct);
            }
            else
            {
                LoadingScreenUI.Instance?.Hide();
                onUnavailable?.Invoke();
            }
        }
        public void SkipToAct(int act){string[] scenes={act1Scene,act2Scene,act3Scene,act4Scene,act5Scene};BeginTransition(scenes[Mathf.Clamp(act-1,0,scenes.Length-1)]);}
        internal bool TryRetryCheckpoint()
        {
            string act = saves?.CommittedAct;
            if (transitioning || continuing || act != SceneManager.GetActiveScene().name) return false;
            GameEvents.RaiseCheckpointRetry();
            BeginTransition(act);
            return true;
        }

        public void ApplyOptions(GameOptionsData options)=>saves?.SetOptions(options);
        void BeginTransition(string sceneName, bool waitForDialogue = false){if(!transitioning)StartCoroutine(Transition(sceneName, waitForDialogue));}
        [SerializeField, Min(0)] float chapterReadSeconds = 3.4f;
        [SerializeField, Min(0)] float entryReadSeconds = 2.6f;
        IEnumerator Transition(string sceneName, bool waitForDialogue)
        {
            transitioning = true;
            if (waitForDialogue)
            {
                yield return null;
                if (sceneName == act5Scene && SceneManager.GetActiveScene().name == act4Scene)
                {
                    var reader = FindAnyObjectByType<LogbookReaderUI>();
                    while (reader && reader.IsOpen) yield return null;
                    var cover=FindAnyObjectByType<GateInterception>();
                    if (cover)yield return cover.Cover(FindAnyObjectByType<FirstPersonController>());
                }
                while (CinematicView.Current && CinematicView.Current.FirstLight) yield return null;
                float deadline = Time.unscaledTime + storyVoiceDrainTimeout;
                while (SubtitleUI.Instance && SubtitleUI.Instance.Busy && Time.unscaledTime < deadline)
                    yield return null;
            }
            if (waitForDialogue)
            {
                var ladder = FindAnyObjectByType<GalleryEscape>();
                while (ladder && ladder.Active) yield return null;
            }
            var loading = LoadingScreenUI.EnsureInstance();
            if (waitForDialogue) yield return loading.FadeToChapter(sceneName);
            else loading.Show(sceneName == "Act1" ? "Approaching Harrow Rock…" : "Returning to Harrow Rock…", showProgress: true);
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (load == null)
            {
                transitioning = false;
                LoadingScreenUI.Instance?.Hide();
                yield break;
            }
            if (waitForDialogue)
            {
                load.allowSceneActivation = false;
                yield return new WaitForSecondsRealtime(chapterReadSeconds + (loading.HasEntry ? entryReadSeconds : 0));
                load.allowSceneActivation = true;
            }
            while (!load.isDone)
            {
                loading.UpdateProgress(load.progress / .9f);
                yield return null;
            }
#if UNITY_EDITOR
            bool prepare = sceneName == act5Scene && SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal;
            if (prepare) RenderPipelineManager.beginCameraRendering += PrepareDawn;
            try
            {
#endif
                if (transitionReleaseDelay > 0f) yield return new WaitForSecondsRealtime(transitionReleaseDelay);
#if UNITY_EDITOR
            }
            finally
            {
                if (prepare) RenderPipelineManager.beginCameraRendering -= PrepareDawn;
            }
#endif
            LoadingScreenUI.Instance?.UpdateProgress(1.0f);
            LoadingScreenUI.Instance?.Hide();
            transitioning = false;
            if (queuedAct != null)
            {
                string destination = queuedAct;
                queuedAct = null;
                BeginTransition(destination, waitForDialogue: true);
            }
        }
    }
}
