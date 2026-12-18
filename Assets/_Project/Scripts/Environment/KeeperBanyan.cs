using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    public static class KeeperBanyan
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bind()
        {
            SceneManager.sceneLoaded -= Plant;
            SceneManager.sceneLoaded += Plant;
        }

        static void Plant(Scene scene, LoadSceneMode mode)
        {
            if (scene.name is not ("Act1" or "Act2" or "Act3" or "Act4" or "Act5")) return;
            var prefab = Resources.Load<GameObject>("HarrowBanyan/KeeperBanyan");
            var tree = Object.Instantiate(prefab, scene);
            tree.name = prefab.name;
        }
    }
}
