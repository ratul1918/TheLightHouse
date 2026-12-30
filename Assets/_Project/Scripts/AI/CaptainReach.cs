using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>Fits the captain's lengthened sleeves and carries his elbows and wrists out to meet them.</summary>
    internal sealed class CaptainReach
    {
        internal const float Upper = 1.38f, Fore = 1.36f;
        readonly List<(Transform bone, Vector3 full)> joints = new();

        internal static CaptainReach Fit(GameObject visual, Animator rig)
        {
            var skins = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.sharedMesh).ToArray();
            var sleeves = skins.Select(s => s.sharedMesh.name.EndsWith(" Reach") ? s.sharedMesh : Resources.Load<Mesh>(s.sharedMesh.name + " Reach")).ToArray();
            if (skins.Length == 0 || sleeves.Any(m => !m)) return null;
            var reach = new CaptainReach();
            for (int i = 0; i < skins.Length; i++) skins[i].sharedMesh = sleeves[i];
            foreach (var (bone, scale) in new[] { (HumanBodyBones.LeftLowerArm, Upper), (HumanBodyBones.RightLowerArm, Upper), (HumanBodyBones.LeftHand, Fore), (HumanBodyBones.RightHand, Fore) })
            {
                var joint = rig.GetBoneTransform(bone);
                reach.joints.Add((joint, joint.localPosition * scale));
            }
            reach.Extend();
            return reach;
        }

        // The Animator puts every joint back where the avatar says it belongs.
        internal void Extend()
        {
            foreach (var (bone, full) in joints) bone.localPosition = full;
        }
    }
}
