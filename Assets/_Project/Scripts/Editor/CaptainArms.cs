using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    /// <summary>
    /// The captain arrived with the arms of a much smaller man: his forearm was shorter than his hand.
    /// Lengthens both sleeves in the bind pose. CaptainReach moves the same joints on the living rig.
    /// </summary>
    public static class CaptainArms
    {
        [MenuItem("TheLightHouse/Characters/Lengthen the Captain's Arms")]
        public static void Run()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Characters/ThomasCrane_Boss/Models/ThomasCrane_Boss_Rigged.fbx");
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!skin.sharedMesh) continue;
                var mesh = Object.Instantiate(skin.sharedMesh);
                var names = skin.bones.Select(b => b.name).ToArray();
                var binds = mesh.bindposes; var points = mesh.vertices; var weights = mesh.boneWeights;
                var moved = new Vector3[points.Length];
                foreach (string side in new[] { "Left", "Right" })
                {
                    int Bone(string part) => System.Array.IndexOf(names, side + part);
                    Vector3 At(int bone) => binds[bone].inverse.GetColumn(3);
                    int arm = Bone("UpperArm"), fore = Bone("LowerArm"), hand = Bone("Hand");
                    Vector3 shoulder = At(arm), elbow = At(fore), wrist = At(hand);
                    Vector3 upper = (elbow - shoulder) * (CaptainReach.Upper - 1), lower = (wrist - elbow) * (CaptainReach.Fore - 1);
                    var hands = Enumerable.Range(0, names.Length).Where(i => names[i].StartsWith(side) && new[] { "Hand", "Thumb", "Index", "Middle", "Ring", "Little" }.Any(names[i].Contains)).ToHashSet();
                    float Along(Vector3 p, Vector3 a, Vector3 b) => Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude);
                    for (int i = 0; i < points.Length; i++)
                    {
                        var w = weights[i];
                        foreach (var (bone, weight) in new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) })
                        {
                            if (weight <= 0) continue;
                            if (bone == arm) moved[i] += weight * Along(points[i], shoulder, elbow) * upper;
                            else if (bone == fore) moved[i] += weight * (upper + Along(points[i], elbow, wrist) * lower);
                            else if (hands.Contains(bone)) moved[i] += weight * (upper + lower);
                        }
                    }
                    binds[fore] *= Matrix4x4.Translate(-upper);
                    foreach (int i in hands) binds[i] *= Matrix4x4.Translate(-(upper + lower));
                }
                for (int i = 0; i < points.Length; i++) points[i] += moved[i];
                mesh.vertices = points;
                mesh.bindposes = binds;
                mesh.RecalculateBounds();
                mesh.name = skin.sharedMesh.name + " Reach";
                string path = "Assets/_Project/Art/Characters/ThomasCrane_Boss/Resources/" + mesh.name + ".asset";
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                DrownedWardrobeBake.Save(mesh, path);
                Debug.Log("ARMS " + path);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
