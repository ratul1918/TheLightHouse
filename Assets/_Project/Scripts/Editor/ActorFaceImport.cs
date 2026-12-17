using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    sealed class ActorFaceImport : AssetPostprocessor
    {
        const string Art = "Assets/_Project/Art/Characters/";
        const string Boat = Art+"Boatman/Models/Boatman_Rigged.fbx";
        const string Keeper = Art+"ThomasCrane_Stalker/Models/Idle.fbx";
        const string Shore = Art+"ThomasCrane_Boss/Models/ThomasCrane_Boss_Rigged.fbx";
        const string Templates = "Assets/_Project/Scripts/Editor/";
        public override uint GetVersion() => 5;

        void OnPostprocessModel(GameObject root)
        {
            if (assetPath!=Boat && assetPath!=Keeper && assetPath!=Shore) return;
            string lid=Templates+"eyelid.obj.txt", lips=Templates+"aperture.obj.txt";
            context.DependsOnSourceAsset(lid);
            context.DependsOnSourceAsset(lips);
            foreach (var part in new[]{"crown","tongue","sclera","iris","reflection"})
                context.DependsOnSourceAsset(Templates+part+".obj.txt");
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh=skin.sharedMesh;
                if (!mesh || mesh.GetBlendShapeIndex("SpeechOpen")>=0) continue;
                bool matched = assetPath switch
                {
                    Boat => mesh.name=="Boatman Skin" && mesh.vertexCount==9368 && mesh.GetBlendShapeIndex("FerrySeat")>=0,
                    Keeper => mesh.name=="tripo_node_6ac9dd3c" && mesh.vertexCount==15255,
                    _ => mesh.name=="Crane Boss LOD0" && mesh.vertexCount==21842 ||
                         mesh.name=="Crane Boss LOD1" && mesh.vertexCount==12987
                };
                if (!matched || mesh.subMeshCount!=1)
                {
                    Debug.LogWarning($"Facial controls require recalibration for {mesh.name}");
                    continue;
                }
                // Measured in the FBX rest pose, in millimetres. Idle has a Z-up unit-height mesh.
                Matrix4x4 basis = assetPath==Keeper
                    ? Matrix4x4.TRS(Vector3.zero,Quaternion.Euler(-90,0,0),Vector3.one*1840f)
                    : Matrix4x4.Scale(Vector3.one*1000f);
                var rig=new FaceSurface(mesh,basis*root.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix);
                if (assetPath==Boat)
                    rig.Fit(new(-65,1689),new(-2,1679),new(-46,1616),-.155f,new(.59961f,.92773f),new(.64844f,.82227f),lid,lips);
                else if (assetPath==Keeper)
                    rig.Fit(new(-34,1708),new(27,1708),new(-4,1642),0,new(.92383f,.35938f),new(.03125f,.61523f),lid,lips);
                else
                    rig.Fit(new(-31,1743),new(35,1742),new(1,1670),-.015f,new(.72070f,.94922f),new(.46094f,.79883f),lid,lips);
            }
        }
    }
}
