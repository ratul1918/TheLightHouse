using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse.Editor
{
    internal static class ThomasCraneBinding
    {
        internal const string VisualPath = "Assets/_Project/Prefabs/Characters/ThomasCraneVisual.prefab";
        internal const string ActorPath = "Assets/_Project/Prefabs/Characters/ThomasCrane.prefab";

        internal static void Apply(GameObject actor)
        {
            var visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VisualPath);
            if (!visualPrefab) return;

            var visual = actor.transform.Find("Visual")?.gameObject;
            if (!visual)
            {
                visual = (GameObject)PrefabUtility.InstantiatePrefab(visualPrefab, actor.transform);
                visual.name = "Visual";
            }

            var animator = visual.GetComponentInChildren<Animator>(true);
            var fallback = actor.transform.Find("Placeholder Cube")?.gameObject;
            var binding = actor.GetComponent<CraneAnimation>() ?? actor.AddComponent<CraneAnimation>();
            var serialized = new SerializedObject(binding);
            serialized.FindProperty("visual").objectReferenceValue = visual;
            serialized.FindProperty("fallback").objectReferenceValue = fallback;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (fallback) fallback.SetActive(!animator);
            if (!actor.GetComponent<Collider>())
            {
                var agent = actor.GetComponent<NavMeshAgent>();
                var capsule = actor.AddComponent<CapsuleCollider>();
                capsule.isTrigger = true;
                capsule.height = agent.height;
                capsule.radius = agent.radius;
                capsule.center = Vector3.up * (agent.height * .5f - agent.baseOffset);
            }
            actor.layer = LayerMask.NameToLayer("Stalker");
            CraneBossAssets.Bind(actor);
        }
    }
}
