using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    public static class HarrowArtBake
    {
        const string Art = "Assets/_Project/Art/External/Harrow/";
        const string Bank = "Assets/_Project/Resources/HarrowDress/";
        static string Source => Environment.GetEnvironmentVariable("HARROW_STAGE") ?? "Logs/13B/Prepared";

        public static void Bake()
        {
            Directory.CreateDirectory(Art);
            Directory.CreateDirectory(Bank);
            foreach (var file in Directory.GetFiles(Source).Where(f => f.EndsWith(".jpg") || f.EndsWith(".png")))
                File.Copy(file, (file.EndsWith("SkyDensity.png") ? Bank : Art) + Path.GetFileName(file), true);
            AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var path in Directory.GetFiles(Art).Append(Bank+"SkyDensity.png").Where(f => !f.EndsWith(".meta")))
                {
                    var t = (TextureImporter)AssetImporter.GetAtPath(path);
                    bool normal = path.Contains("_normal"), color = path.Contains("_color");
                    t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    t.sRGBTexture = color;
                    t.textureCompression = TextureImporterCompression.Compressed;
                    t.mipmapEnabled = true;
                    t.anisoLevel = 4;
                    t.isReadable = false;
                    t.alphaIsTransparency = color && path.EndsWith(".png");
                    t.mipMapsPreserveCoverage = t.alphaIsTransparency;
                    t.alphaTestReferenceValue = .32f;
                    t.maxTextureSize = 2048;
                    t.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            foreach (var file in Directory.GetFiles(Art,"*_color.*").Where(f=>!f.EndsWith(".meta")))
                BakeMaterial(Path.GetFileNameWithoutExtension(file).Replace("_color",""),file);
            foreach (string line in File.ReadAllLines(Path.Combine(Source,"meshes.txt")))
                BakeMesh(line.Split(' ')[0]);
            AssetDatabase.SaveAssets();
            Debug.Log("HARROW BAKE complete");
        }

        static Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        static void BakeMaterial(string key, string file)
        {
            var path=Bank+key+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            bool clip=file.EndsWith(".png");
            var shader=Shader.Find(clip ? "Universal Render Pipeline/Lit" : "TheLightHouse/Maritime Lit");
            if (!mat) { mat=new Material(shader); AssetDatabase.CreateAsset(mat,path); }
            mat.shader=shader;
            mat.enableInstancing=true;
            mat.SetTexture("_BaseMap",Tex(file));
            var normal=Tex(Art+key+"_normal.jpg");
            if(normal) {mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");}
            var mask=Tex(Art+key+"_mask.png");
            if(clip)
            {
                mat.SetFloat("_AlphaClip",1);
                mat.SetFloat("_Cutoff",.32f);
                mat.SetFloat("_Cull",0);
                mat.SetFloat("_Smoothness",.29f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType","TransparentCutout");
                mat.renderQueue=2450;
                if(mask)
                {
                    mat.SetTexture("_MetallicGlossMap",mask);
                    mat.SetTexture("_OcclusionMap",mask);
                    mat.EnableKeyword("_OCCLUSIONMAP");
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
            }
            else
            {
                if(mask)mat.SetTexture("_Mask",mask);
                mat.SetFloat("_Patina",0);
                mat.SetFloat("_Smoothness",.18f);
                mat.SetFloat("_Response",mask ? .85f : 0);
                mat.SetFloat("_Exposure",.35f);
            }
            EditorUtility.SetDirty(mat);
        }

        static void BakeMesh(string key)
        {
            using var r=new BinaryReader(File.OpenRead(Path.Combine(Source,key+".bin")));
            var path=Bank+key+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh){mesh=new Mesh{name=key};AssetDatabase.CreateAsset(mesh,path);}
            mesh.Clear();
            int count=r.ReadInt32();
            var indices=new int[count][];
            var verts=new System.Collections.Generic.List<Vector3>();
            var normals=new System.Collections.Generic.List<Vector3>();
            var uv=new System.Collections.Generic.List<Vector2>();
            for(int i=0;i<count;i++)
            {
                int n=r.ReadInt32(), triangles=r.ReadInt32(), offset=verts.Count;
                for(int j=0;j<n;j++)
                {
                    verts.Add(new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
                    normals.Add(new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
                    uv.Add(new(r.ReadSingle(),r.ReadSingle()));
                }
                indices[i]=new int[3*triangles];
                for(int j=0;j<indices[i].Length;j++)indices[i][j]=offset+r.ReadInt32();
            }
            mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            mesh.subMeshCount=count;
            for(int i=0;i<count;i++)mesh.SetTriangles(indices[i],i);
            mesh.RecalculateTangents();mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }
    }
}
