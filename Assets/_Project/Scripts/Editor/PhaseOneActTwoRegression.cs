using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class PhaseOneActTwoRegression
    {
        const string Running = "TheLightHouse.PhaseOneActTwoRegression";
        const BindingFlags InstanceField = BindingFlags.Instance | BindingFlags.NonPublic;

        [InitializeOnLoadMethod]
        static void Subscribe() => EditorApplication.playModeStateChanged += PlayModeChanged;

        [MenuItem("TheLightHouse/QA/Phase 1 Act 2 Play Mode Regression")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Start the regression from a saved scene in Edit Mode.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act2.unity", OpenSceneMode.Single);
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        static async void PlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            SessionState.EraseBool(Running);
            Keyboard keyboard = null;
            var inputSettings = InputSystem.settings;
            var originalBackground = inputSettings.backgroundBehavior;
            var originalEditorInput = inputSettings.editorInputBehaviorInPlayMode;
            var fired = new List<string>();
            void Record(StoryBeatTriggeredEvent beat) => fired.Add(beat.Id);
            bool passed = false;
            try
            {
                GameEvents.StoryBeatTriggered += Record;
                inputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                inputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard = InputSystem.AddDevice<Keyboard>();
                await TestActTwo(keyboard, fired);
                Require(SpatialAudio.Instance && SpatialAudio.Instance.HasClip("death.undertow"), "Missing death sample.");
                GameEvents.RaiseHidingExited();
                int cues = 0, spoken = 0;
                void Speech(DialogueLine line)
                {
                    if (line.text is "No—!" or "(sharp choked gasp)") spoken++;
                }
                void Count(AudioCueEvent cue) { if (cue.Id == "death.undertow") cues++; }
                GameEvents.AudioCueRequested += Count;
                GameEvents.DialogueRequested += Speech;
                try
                {
                    var target = Object.FindAnyObjectByType<PlayerHealthState>();
                    var source = Object.FindAnyObjectByType<StalkerAI>().transform;
                    target.TakeDamage(target.MaxHealth, false, source);
                    target.TakeDamage(target.MaxHealth, false, source);
                    Require(Object.FindAnyObjectByType<PlayerHealthState>().IsCaught, "Catch did not start.");
                    Require(cues == 1 && spoken == 0, "Catch must play one nonverbal death cue.");
                }
                finally
                {
                    GameEvents.AudioCueRequested -= Count;
                    GameEvents.DialogueRequested -= Speech;
                }
                passed = true;
                Debug.Log("PHASE1 ACT2 PLAY MODE PASS — footprint input, spawn, investigation, stagger, sighting, post-knock hiding and nonverbal catch.");
            }
            catch (Exception failure)
            {
                Debug.LogException(failure);
            }
            finally
            {
                GameEvents.StoryBeatTriggered -= Record;
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                inputSettings.backgroundBehavior = originalBackground;
                inputSettings.editorInputBehaviorInPlayMode = originalEditorInput;
                if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
                else EditorApplication.ExitPlaymode();
            }
        }

        static async Awaitable TestActTwo(Keyboard keyboard, List<string> fired)
        {
            await Awaitable.NextFrameAsync();
            var trail = Object.FindAnyObjectByType<WetFootprints>();
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var stalker = Object.FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
            var hum = Object.FindAnyObjectByType<CellarHum>();
            var camera = player.GetComponentInChildren<Camera>();
            var originalPosition = player.transform.position;
            Require(!stalker.gameObject.activeSelf && trail.Prompt == null, "Clue and Crane must start gated.");
            GameEvents.RaiseStorySignal("footprints");
            GameEvents.RaiseStorySignal("hide-success");
            GameEvents.RaiseStorySignal("find-fuel");
            var lamp = Object.FindAnyObjectByType<LampController>();
            SetField(lamp, "currentFuel", 0f);
            await Until(() => fired.Contains("A2-B01"), "An empty tank did not open the reserve route.");
            await Awaitable.NextFrameAsync();
            Require(fired.FindAll(id => id == "A2-B01").Count == 1 && !fired.Contains("A2-B02"),
                "Empty fuel should unlock the cellar once and leave the shanty for the player.");

            PlacePlayer(player, new Vector3(hum.transform.position.x, trail.transform.position.y, hum.transform.position.z));
            await Until(() => fired.Contains("A2-B02"), "The cellar trigger did not commit A2-B02.");
            var focus = trail.transform.Find("Final Footprint Focus").GetComponent<BoxCollider>();
            Require(focus.isTrigger && focus.gameObject.layer == LayerMask.NameToLayer("Triggers"), "Focus target must use the non-blocking interaction layer.");

            var prints = trail.GetComponentsInChildren<MeshRenderer>();
            Require(prints.Length > 1 && prints[0].enabled && !prints[prints.Length - 1].enabled,
                "The trail must start walking while the final focus is already available.");
            await Until(() => prints[1].enabled, "The next wet print never appeared.");
            var target = focus.bounds.center;
            PlacePlayer(player, new Vector3(target.x, trail.transform.position.y, target.z - .65f));
            await Awaitable.NextFrameAsync();
            var rotation = Quaternion.LookRotation(target - camera.transform.position);
            player.transform.rotation = Quaternion.Euler(0, rotation.eulerAngles.y, 0);
            SetField(player, "pitch", Mathf.DeltaAngle(0f, rotation.eulerAngles.x));
            camera.transform.rotation = rotation;
            Physics.SyncTransforms();

            var interactor = player.GetComponent<Interactor>();
            var interactionCamera = (Camera)typeof(Interactor).GetField("viewCamera", InstanceField).GetValue(interactor);
            var nearHits = Physics.RaycastAll(interactionCamera.transform.position, interactionCamera.transform.forward, 3f, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(nearHits, (left, right) => left.distance.CompareTo(right.distance));
            Debug.Log($"Footprint input fixture: camera {interactionCamera.transform.position}, focus {focus.bounds.center}, " +
                $"movement blocked {player.InteractionBlocked}, hits {string.Join(", ", Array.ConvertAll(nearHits, hit => hit.collider.name))}.");
            var focused = typeof(Interactor).GetField("focusedInteractable", InstanceField);
            await Until(() => ReferenceEquals(focused.GetValue(interactor), trail), "The live Interactor never focused the final footprint.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            await Until(() => fired.Contains("A2-B03"), "Interact input did not reach the final footprint through the scene raycast.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Awaitable.NextFrameAsync();
            Require(Array.TrueForAll(prints, print => print.enabled), "Inspection must complete the trail.");
            Require(!focus.enabled && stalker.isActiveAndEnabled && stalker.GetComponent<NavMeshAgent>().isOnNavMesh,
                "Inspection must retire the focus collider and activate Crane on the NavMesh.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Require(fired.FindAll(id => id == "A2-B03").Count == 1, "Repeat input committed the footprint beat twice.");

            PlacePlayer(player, originalPosition);
            var hidingSpot = Array.Find(Object.FindObjectsByType<HidingSpot>(), spot => spot.Id == "cellar-coal-bin");
            Require(hidingSpot, "The authored Act 2 hiding spot is missing.");
            hidingSpot.Interact();
            await WaitSeconds(2.1f);
            Require(hidingSpot.Occupied && !fired.Contains("A2-B07"), "An early hiding interval must stay incomplete.");
            GameEvents.RaiseHidingExited();

            var agent = stalker.GetComponent<NavMeshAgent>();
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            Require(NavMesh.SamplePosition(stalker.transform.position + Vector3.forward * 1.5f, out var audibleTarget, 2f, filter),
                "A nearby navigation point for the hearing test could not be resolved.");
            GameEvents.RaiseNoiseHeard(new NoiseEmittedEvent(audibleTarget.position, 20f, player.gameObject));
            Require(fired.Contains("A2-B04"), "A reachable player noise did not commit the investigation beat.");

            await CheckStagger(player, stalker, originalPosition, false, false);
            var second = Object.Instantiate(stalker, stalker.transform.position, stalker.transform.rotation);
            stalker.gameObject.SetActive(false);
            await Awaitable.NextFrameAsync();
            await CheckStagger(player, second, originalPosition, true, true);
            second.gameObject.SetActive(false);

            var manager = Object.FindAnyObjectByType<DrownedManager>();
            var lookout = (Vector3)typeof(DrownedManager).GetField("nightLookout", InstanceField).GetValue(manager);
            PlacePlayer(player, lookout);
            SetField(player, "pitch", 0f);
            player.transform.rotation = Quaternion.LookRotation(Vector3.right);
            camera.transform.localRotation = Quaternion.identity;
            var figures = Object.FindObjectsByType<DrownedFigure>();
            await Until(() => Array.Exists(figures, figure => figure.Seen), "East courtyard sightline is blocked.");
            await WaitSeconds(1f);
            Require(!fired.Contains("A2-B05"), "Watching must hold the first wave.");
            player.transform.rotation = Quaternion.LookRotation(Vector3.left);
            await Until(() => fired.Contains("A2-B05"), "Turning inland did not trigger a real step.");
            Require(fired.FindAll(id => id == "A2-B05").Count == 1, "Duplicate step credit.");
            Debug.Log("East courtyard sighting and look-away passed.");
            // Stage only the doorstep contact to isolate the hiding timer.
            GameEvents.RaiseFigureAtDoor(Object.FindAnyObjectByType<DrownedFigure>());
            Require(fired.Contains("A2-B06") && !fired.Contains("A2-B07"), "The knock must not consume early hiding progress.");
            hidingSpot.Interact();
            await WaitSeconds(2.1f);
            Require(!fired.Contains("A2-B07"), "Hiding while the knock runs must not finish Act 2.");
            GameEvents.RaiseLampStateChanged(new(LampState.Failing, LampState.FuelLit, 20f, true));
            await WaitSeconds(.5f);
            Require(!fired.Contains("A2-B07"), "A new hiding interval is required after knocking ends.");
            await Until(() => fired.Contains("A2-B07"), "The post-knock hiding interval did not commit A2-B07.");
        }

        static async Awaitable CheckStagger(FirstPersonController player, StalkerAI stalker,
            Vector3 farPosition, bool heavy, bool postReveal)
        {
            const float lightDuration = .4f;
            const float heavyDuration = .9f;
            SetField(stalker, "lightStaggerSeconds", lightDuration);
            SetField(stalker, "heavyStaggerSeconds", heavyDuration);
            if (postReveal) GameEvents.RaiseStoryBeatTriggered(new("A4-B05"));
            Require(stalker.CurrentState != StalkerAI.StalkerState.Retreat, "Each hit fixture must begin outside retreat.");
            stalker.TakeHit(1f, stalker.transform.position, stalker.transform.forward, heavy);
            PlacePlayer(player, stalker.transform.position + stalker.transform.forward * .65f);
            GameEvents.RaiseFlashlightToggled(true);
            GameEvents.RaiseNoiseHeard(new NoiseEmittedEvent(player.transform.position, 20f, player.gameObject));
            await WaitSeconds(.15f);
            Require(stalker.CurrentState == StalkerAI.StalkerState.Retreat, "Near proximity, torch or noise broke stagger.");
            PlacePlayer(player, farPosition);
            GameEvents.RaisePlayerHidden(new(true, "regression"));
            GameEvents.RaiseNoiseHeard(new NoiseEmittedEvent(stalker.transform.position, 20f, player.gameObject));
            if (heavy)
            {
                await WaitSeconds(.35f);
                Require(stalker.CurrentState == StalkerAI.StalkerState.Retreat, "Heavy stagger expired at the light deadline.");
            }
            await Until(() => stalker.CurrentState != StalkerAI.StalkerState.Retreat, "Timed stagger never expired.");
            var agent = stalker.GetComponent<NavMeshAgent>();
            Require(agent.isOnNavMesh && !agent.isStopped, "Navigation did not resume after recovery.");
            GameEvents.RaisePlayerHidden(new(false, ""));
            GameEvents.RaiseFlashlightToggled(false);
        }

        static void PlacePlayer(FirstPersonController player, Vector3 position)
        {
            var capsule = player.GetComponent<CharacterController>();
            capsule.enabled = false;
            player.transform.position = position;
            capsule.enabled = true;
            Physics.SyncTransforms();
        }

        static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, InstanceField).SetValue(target, value);

        static async Awaitable WaitSeconds(float seconds)
        {
            float deadline = Time.time + seconds;
            while (Time.time < deadline) await Awaitable.NextFrameAsync();
        }

        static async Awaitable Until(Func<bool> condition, string failure)
        {
            float deadline = Time.realtimeSinceStartup + 6f;
            while (!condition() && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
            Require(condition(), failure);
        }

        static void Require(bool condition, string failure)
        {
            if (!condition) throw new InvalidOperationException(failure);
        }
    }
}
