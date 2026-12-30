#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    /// <summary>
    /// The Editor reads a texture from disk the first time something using it is drawn, which stalls that
    /// frame. A player loads them with the scene. Do the same here, while the chapter cover is still up.
    /// </summary>
    static class TextureWarmup
    {
        static readonly Unity.Profiling.ProfilerMarker Sample = new("Keeper.TextureWarmup");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        static async void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (!SaveSystem.IsAct(scene.name)) return;
            // Dressing and figures add their renderers in Awake and Start.
            await Awaitable.NextFrameAsync();
            if (!Application.isPlaying || !scene.isLoaded) return;
            using var sample = Sample.Auto();
            var seen = new HashSet<Material>();
            var ids = new List<int>();
            var materials = new List<Material>();
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                renderer.GetSharedMaterials(materials);
                foreach (var material in materials)
                {
                    if (!material || !seen.Add(material)) continue;
                    material.GetTexturePropertyNameIDs(ids);
                    foreach (int id in ids)
                        if (material.GetTexture(id) is { } texture && texture) _ = texture.width;
                }
            }
        }
    }
}
#endif
