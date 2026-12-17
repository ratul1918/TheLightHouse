using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class KeeperStrideBake
    {
        const string Art="Assets/_Project/Art/Characters/";
        const string PathName="Assets/_Project/Resources/KeeperStride.asset";

        [MenuItem("TheLightHouse/Art/Bake first person body")]
        public static void Run()
        {
            var keeper=Resources.Load<KeeperAssets>("KeeperAssets");
            var model=Object.Instantiate(keeper.model);
            try
            {
                var rig=model.GetComponent<Animator>();
                rig.Rebind();
                var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
                var bones=skin.bones;
                var source=skin.sharedMesh;
                var weights=source.boneWeights;
                var vertices=source.vertices;
                var excluded=new HashSet<int>();
                foreach(var part in new[]{HumanBodyBones.Neck,HumanBodyBones.Head,HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm})
                {
                    var root=rig.GetBoneTransform(part);
                    if(!root) continue;
                    for(int i=0;i<bones.Length;i++) if(bones[i].IsChildOf(root)) excluded.Add(i);
                }
                if(excluded.Count<5 || weights.Length!=source.vertexCount) throw new InvalidDataException("Keeper binding changed");
                var mesh=Object.Instantiate(source);
                mesh.name="Daniel jacket and lower body";
                var omit=new bool[vertices.Length];
                for(int i=0;i<vertices.Length;i++)
                {
                    var w=weights[i];
                    float Arm(int bone,float amount) => excluded.Contains(bone) ? amount : 0;
                    float outside=Arm(w.boneIndex0,w.weight0)+Arm(w.boneIndex1,w.weight1)+
                        Arm(w.boneIndex2,w.weight2)+Arm(w.boneIndex3,w.weight3);
                    var point=model.transform.InverseTransformPoint(skin.transform.TransformPoint(vertices[i]));
                    omit[i]=outside>.19f || point.y>1.34f || Mathf.Abs(point.x)>.25f;
                }
                // The original coat projects past the eye on a steep look down. Tuck
                // its upper edge behind the near plane while keeping the hem and feet.
                Vector3 behind=skin.transform.InverseTransformVector(-model.transform.forward);
                for(int i=0;i<vertices.Length;i++)
                {
                    float y=model.transform.InverseTransformPoint(skin.transform.TransformPoint(vertices[i])).y;
                    vertices[i]+=behind*(.285f*Mathf.InverseLerp(.90f,1.32f,y));
                }
                mesh.vertices=vertices;
                for(int m=0;m<mesh.subMeshCount;m++)
                {
                    var src=source.GetTriangles(m);
                    var kept=new List<int>();
                    if(keeper.materials[m].name!="Skin")
                        for(int i=0;i<src.Length;i+=3)
                        {
                            if(omit[src[i]] || omit[src[i+1]] || omit[src[i+2]]) continue;
                            kept.Add(src[i]); kept.Add(src[i+1]); kept.Add(src[i+2]);
                        }
                    mesh.SetTriangles(kept,m,false);
                    Debug.Log($"BODY PART {keeper.materials[m].name} {kept.Count/3} / {src.Length/3}");
                }
                AnimationClip Clip(string path) => AssetDatabase.LoadAllAssetsAtPath(Art+path+".fbx")
                    .OfType<AnimationClip>().First(c=>c.humanMotion && !c.name.StartsWith("__"));
                var set=AssetDatabase.LoadAssetAtPath<KeeperStride>(PathName);
                if(!set) { set=ScriptableObject.CreateInstance<KeeperStride>(); AssetDatabase.CreateAsset(set,PathName); }
                if(set.torsoAndLegs)
                {
                    EditorUtility.CopySerialized(mesh,set.torsoAndLegs);
                    Object.DestroyImmediate(mesh);
                }
                else { AssetDatabase.AddObjectToAsset(mesh,set); set.torsoAndLegs=mesh; }
                set.walk=Clip("Boatman/Animations/Boatman_Walk");
                set.run=Clip("ThomasCrane_Stalker/Animations/Running");
                EditorUtility.SetDirty(set);
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(model); }
            var inventory=new List<string>{"source | avatar | skinned meshes | clips (seconds) | controller states"};
            foreach(string path in AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith(Art) &&
                (p.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase) || p.EndsWith(".controller") || p.EndsWith(".anim"))).OrderBy(p=>p))
            {
                var assets=AssetDatabase.LoadAllAssetsAtPath(path);
                var avatar=assets.OfType<Avatar>().FirstOrDefault();
                var root=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var skins=root ? string.Join(", ",root.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Select(m=>$"{m.sharedMesh.name} {m.bones.Length} bones {m.sharedMesh.blendShapeCount} shapes")) : "";
                var clips=assets.OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__"));
                var states=assets.OfType<UnityEditor.Animations.AnimatorState>();
                inventory.Add($"{path.Substring(Art.Length)} | {(avatar ? (avatar.isHuman?"human":"generic")+" valid="+avatar.isValid : "")} | {skins} | "+
                    string.Join(", ",clips.Select(c=>$"{c.name} {c.length:F3}s loop={c.isLooping}"))+" | "+string.Join(", ",states.Select(s=>s.name)));
            }
            Directory.CreateDirectory("evidence");
            File.WriteAllLines("evidence/body-assets.txt",inventory);
        }
    }
}
