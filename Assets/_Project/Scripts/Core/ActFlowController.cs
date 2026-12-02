using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    public sealed class ActFlowController : MonoBehaviour
    {
        [SerializeField] bool enableSceneChaining;
        [SerializeField] string act1Scene="Act1",act2Scene="Act2",act3Scene="Act3",act4Scene="Act4",act5Scene="Act5";
        [SerializeField,Min(0f)] float transitionReleaseDelay=.1f;
        [SerializeField, Min(0f)] float continueCloudWait = 2f;
        [SerializeField, Min(0f)] float storyVoiceDrainTimeout = 15f;
        SaveSystem saves;
        bool transitioning;
        bool continuing;
        string queuedAct;
        void Awake(){var existing=FindObjectsByType<ActFlowController>();if(existing.Length>1){Destroy(gameObject);return;}DontDestroyOnLoad(gameObject);saves=GetComponent<SaveSystem>()??gameObject.AddComponent<SaveSystem>();}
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
            saves.SaveActEntry(next);
            if (transitioning) queuedAct = next;
            else BeginTransition(next, waitForDialogue: true);
        }
        public void StartNew(){saves.NewGame();FindAnyObjectByType<RunTracker>()?.StartRun();BeginTransition(act1Scene);}
        public void Continue() => Continue(null);

        internal void Continue(System.Action onUnavailable)
        {
            if (continuing || transitioning) return;
            if (saves == null) saves = GetComponent<SaveSystem>() ?? gameObject.AddComponent<SaveSystem>();
            StartCoroutine(ContinueRoutine(onUnavailable));
        }

        IEnumerator ContinueRoutine(System.Action onUnavailable)
        {
            continuing = true;
            LoadingScreenUI.EnsureInstance().Show("Finding your checkpoint…", showProgress: false);
            bool syncDone = false;
            bool loadSuccess = false;
            bool timedOut = false;

            bool localLoaded = saves.LoadWithCloudSync(success =>
            {
                loadSuccess = success;
                syncDone = true;
            }, () => timedOut);

            float waitTimeout = continueCloudWait;
            while (!syncDone && waitTimeout > 0f)
            {
                waitTimeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            timedOut = !syncDone;
            continuing = false;
            if (timedOut ? localLoaded : loadSuccess)
            {
                string targetAct = string.IsNullOrEmpty(saves.Data.act) ? act1Scene : saves.Data.act;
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
            BeginTransition(act);
            return true;
        }

        public void ApplyOptions(GameOptionsData options)=>saves?.SetOptions(options);
        void BeginTransition(string sceneName, bool waitForDialogue = false){if(!transitioning)StartCoroutine(Transition(sceneName, waitForDialogue));}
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
                }
                float deadline = Time.unscaledTime + storyVoiceDrainTimeout;
                while (SubtitleUI.Instance && SubtitleUI.Instance.Busy && Time.unscaledTime < deadline)
                    yield return null;
            }
            var loading = LoadingScreenUI.EnsureInstance();
            loading.Show(sceneName == "Act1" ? "Approaching Harrow Rock…" : "Returning to Harrow Rock…", showProgress: true);
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (load == null)
            {
                transitioning = false;
                LoadingScreenUI.Instance?.Hide();
                yield break;
            }
            while (!load.isDone)
            {
                loading.UpdateProgress(load.progress / .9f);
                yield return null;
            }
            if (transitionReleaseDelay > 0f) yield return new WaitForSecondsRealtime(transitionReleaseDelay);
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
