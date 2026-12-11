using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class StandaloneMiniGameBindings
    {
        public static void Validate()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            var seen = new HashSet<string>();
            try
            {
                CheckAct(1, Resolve<FusePanel>("circuit-runner", true), Resolve<LanternInteract>("fuel-flow"));
                CheckAct(2, Resolve<FuelStorageLock>("mechanical-labyrinth", true), Resolve<LanternInteract>("fuel-flow"));
                CheckAct(3, Resolve<Generator>("gear-factory"), Resolve<CrankStation>("power-rush"));
                CheckAct(4, Resolve<RadioSignalTracker>("signal-escape"), Resolve<RecordedTransmitter>("lost-memories", true));
                CheckAct(5, Resolve<CrankStation>("power-rush"));
                if (seen.Count != 7) throw new InvalidOperationException("The standalone roster is incomplete.");
                ValidateReceipt();

                void CheckAct(int act, params (string Id, Func<MonoBehaviour> Owner, bool Proxy)[] bindings)
                {
                    EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Act{act}.unity");
                    foreach (var binding in bindings)
                    {
                        var owner = binding.Owner();
                        if (!owner) throw new InvalidOperationException($"Act {act} lacks a binding for {binding.Id}.");
                        if (binding.Proxy && !Array.Exists(Object.FindObjectsByType<PhysicalControl>(FindObjectsInactive.Include),
                            control => new SerializedObject(control).FindProperty("owner").objectReferenceValue == owner))
                            throw new InvalidOperationException($"Act {act} lacks a control proxy for {binding.Id}.");
                        seen.Add(binding.Id);
                        Debug.Log($"MINIGAME BINDING Act{act} {binding.Id} -> {owner.name}");
                    }
                }
            }
            finally
            {
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        static void ValidateReceipt()
        {
            var host = new GameObject("Mini-game receipt check");
            var client = host.AddComponent<NetworkClient>();
            string receipt = null;
            void Receive(string type, string payload, long sequence)
            {
                if (type == "MINI_GAME_RECEIPT") receipt = payload;
            }
            NetworkRuntimeState.DirectorMessage += Receive;
            try
            {
                var handle = typeof(NetworkClient).GetMethod("HandleMessage", BindingFlags.Instance | BindingFlags.NonPublic);
                handle.Invoke(client, new object[] { @"{""type"":""MINI_GAME_RECEIPT"",""seq"":1,""payload"":{""status"":""queued""}}" });
                if (receipt == null || !receipt.Contains(@"""status"":""queued"""))
                    throw new InvalidOperationException("Unity discarded the mini-game queue admission status.");
                Debug.Log("MINIGAME RECEIPT Unity preserves server queue admission status.");
            }
            finally
            {
                NetworkRuntimeState.DirectorMessage -= Receive;
                Object.DestroyImmediate(host);
            }
        }

        static (string, Func<MonoBehaviour>, bool) Resolve<T>(string id, bool proxy = false) where T : MonoBehaviour =>
            (id, () => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include), proxy);
    }
}
