using System;
using System.Linq;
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
    public static class CraneGuardPlayModeValidation
    {
        const string Session = "TheLightHouse.CraneGuardPlayModeValidation";

        [InitializeOnLoadMethod]
        static void Subscribe() => EditorApplication.playModeStateChanged += Play;

        [MenuItem("TheLightHouse/QA/Crane Guard Play Mode")]
        public static void Run()
        {
            if (!PlayerSettings.productName.EndsWith(" Guard QA", StringComparison.Ordinal))
                throw new InvalidOperationException("Use a separate Guard QA product.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Session, true);
            EditorApplication.EnterPlaymode();
        }

        static async void Play(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Session, false)) return;
            SessionState.EraseBool(Session);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var input = InputSystem.settings;
            var oldBehavior = input.backgroundBehavior;
            var oldEditorBehavior = input.editorInputBehaviorInPlayMode;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            int exit = 0;
            try
            {
                await Awaitable.NextFrameAsync();
                var save = Find<SaveSystem>();
                save.NewGame();
                save.SaveActEntry("Act2");
                await SceneManager.LoadSceneAsync("Act2");
                await Awaitable.NextFrameAsync();
                Check(!Object.FindObjectsByType<Pickup>().Any(p=>p.IsFireAxe),"unarmed campaign");
                foreach (var supernatural in new[] { false, true })
                {
                    save.SaveActEntry("Act3");
                    await SceneManager.LoadSceneAsync("Act3");
                    await Exercise(keyboard, mouse, supernatural);
                }
                Debug.Log("CRANE GUARD FIXTURE PASSED");
            }
            catch (Exception failure)
            {
                exit = 1;
                Debug.LogException(failure);
            }
            finally
            {
                input.backgroundBehavior = oldBehavior;
                input.editorInputBehaviorInPlayMode = oldEditorBehavior;
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                if (Application.isBatchMode) EditorApplication.Exit(exit);
                else EditorApplication.ExitPlaymode();
            }
        }

        static async Awaitable Exercise(Keyboard keyboard, Mouse mouse, bool supernatural)
        {
            await Awaitable.NextFrameAsync();
            var player = Find<FirstPersonController>();
            var actor = Find<StalkerAI>();
            var agent = actor.GetComponent<NavMeshAgent>();
            var form = actor.GetComponent<CraneForms>();
            if (supernatural) form.RequestBoss(true, false);
            Check(form.IsBoss == supernatural, $"expected form supernatural={supernatural}");
            await Until(() => !player.InteractionBlocked, "campaign camera releases input");
            Check(!player.GetComponent<Inventory>().Contains(CampaignAxeEquipment.ItemId), "Act 3 is unarmed");
            await Awaitable.NextFrameAsync();

            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            Check(NavMesh.SamplePosition(new Vector3(0f, .25f, -12f), out var start, 1.5f, filter),
                "Crane's courtyard setup is on the NavMesh");
            Check(NavMesh.SamplePosition(start.position + Vector3.back * 3.5f, out var playerNode, .8f, filter),
                "Daniel's courtyard setup is on the NavMesh");
            Check(agent.Warp(start.position), "fixture places the existing actor on the courtyard NavMesh");
            var capsule = player.GetComponent<CharacterController>();
            capsule.enabled = false;
            player.transform.position = playerNode.position + Vector3.up * .07f;
            capsule.enabled = true;
            var camera = player.GetComponentInChildren<Camera>();
            var approachDirection = Vector3.ProjectOnPlane(actor.transform.position - player.transform.position, Vector3.up);
            player.transform.rotation = Quaternion.LookRotation(approachDirection);
            actor.transform.rotation=Quaternion.LookRotation(-approachDirection);
            camera.transform.localRotation = Quaternion.identity;
            Physics.SyncTransforms();
            await Awaitable.NextFrameAsync();

            var health = player.GetComponent<PlayerHealthState>();
            float stamina = player.Stamina.Current;
            float initialHealth=health.CurrentHealth;
            bool pushed=false;
            mouse.MakeCurrent();
            InputState.Change(keyboard, new KeyboardState(Key.W), InputUpdateType.Dynamic);
            Vector3 from = player.transform.position;
            Vector3 initialCrane = actor.transform.position;
            bool hunting = false;
            bool followed = false;
            float deadline = Time.realtimeSinceStartup + 4f;
            try
            {
                while (Time.realtimeSinceStartup < deadline && actor.CurrentState != StalkerAI.StalkerState.Retreat && !health.IsCaught)
                {
                    var gap=Vector3.Distance(actor.transform.position,player.transform.position);
                    if (actor.CurrentState==StalkerAI.StalkerState.Hunt && gap<2.35f)
                        InputState.Change(keyboard,new KeyboardState(),InputUpdateType.Dynamic);
                    // Use the same opportunity as the live HUD, including vertical reach.
                    if (!pushed && actor.CanBrace &&
                        Vector3.Dot(player.transform.forward,(actor.transform.position-player.transform.position).normalized)>=.65f)
                    {
                        pushed=true;
                        Debug.Log($"CRANE PUSH gap={gap:F2} facing={Vector3.Dot(player.transform.forward,(actor.transform.position-player.transform.position).normalized):F2}");
                        mouse.MakeCurrent();
                        InputState.Change(mouse,new MouseState().WithButton(MouseButton.Right),InputUpdateType.Dynamic);
                    }
                    hunting |= actor.CurrentState == StalkerAI.StalkerState.Hunt;
                    followed |= agent.velocity.sqrMagnitude > .1f && Vector3.Distance(actor.transform.position, initialCrane) > .35f;
                    await Awaitable.NextFrameAsync();
                }
            }
            finally { InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic); }
            Debug.Log($"CRANE GUARD APPROACH supernatural={supernatural} from={from:F2} player={player.transform.position:F2} crane={actor.transform.position:F2} moving={followed} hunted={hunting} state={actor.StateName}");
            Check(Vector3.Distance(from, player.transform.position) > .3f && hunting && followed,
                "ordinary player movement generates an active Hunt before contact");
            Check(actor.CurrentState == StalkerAI.StalkerState.Retreat, "real Crane contact resolves into retreat");
            Check(!health.IsCaught && player.Stamina.Current < stamina && pushed && health.CurrentHealth == initialHealth,
                $"frontal push prevents the real catch and spends its stamina, supernatural={supernatural}, stamina={stamina:F1}->{player.Stamina.Current:F1}");
            InputState.Change(mouse, new MouseState(), InputUpdateType.Dynamic);
            await Awaitable.NextFrameAsync();
            await Until(() => actor.CurrentState != StalkerAI.StalkerState.Retreat, "Crane recovers from the guard stagger");
            float before = health.CurrentHealth;
            try
            {
                await Until(() => health.CurrentHealth < before, "unblocked strike costs health");
                Check(!health.IsCaught && before-health.CurrentHealth <= 55, "one ordinary strike cannot execute a healthy player");
            }
            finally { InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic); }
        }

        static async Awaitable Until(Func<bool> condition, string label)
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (!condition() && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
            Check(condition(), label);
        }

        static void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException(label);
            Debug.Log("CRANE GUARD PASS " + label);
        }

        static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    }
}
