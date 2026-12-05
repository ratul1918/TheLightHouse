// Install in the disposable project's Editor folder. Opens the saved acts without moving the player.
using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace TheLightHouse.Editor
{
    public static class LivingRoomViews
    {
        public static void Capture()
        {
            string folder = Environment.GetEnvironmentVariable("LIGHTHOUSE_LIVING_VIEWS");
            Directory.CreateDirectory(folder);
            string scenes = Environment.GetEnvironmentVariable("LIGHTHOUSE_VIEW_SCENES") ?? "Assets/_Project/Scenes";
            void Open(int act) => EditorSceneManager.OpenScene($"{scenes}/Act{act}.unity");
            void Shot(string name, Vector3 eye, Vector3 aim, float fov = 60)
            {
                var go = new GameObject("QA still camera");
                var camera = go.AddComponent<Camera>();
                camera.nearClipPlane = .035f;
                camera.fieldOfView = fov;
                camera.aspect = 16f/9f;
                go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(aim-eye));
                var previous = RenderTexture.active;
                var surface = RenderTexture.GetTemporary(1280,720,24);
                var texture = new Texture2D(1280,720,TextureFormat.RGB24,false);
                try
                {
                    camera.targetTexture = surface;
                    camera.Render();
                    RenderTexture.active = surface;
                    texture.ReadPixels(new Rect(0,0,1280,720),0,0);
                    File.WriteAllBytes(Path.Combine(folder,name+".jpg"),texture.EncodeToJPG(90));
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(surface);
                    UnityEngine.Object.DestroyImmediate(texture);
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
            Open(1);
            Shot("01-meal",new(-9.68f,1.43f,-6.39f),new(-10.17f,.88f,-7.10f),51);
            Shot("02-dining",new(-8.72f,1.56f,-5.66f),new(-10.25f,.86f,-7.12f));
            Shot("03-kitchen",new(-13.88f,1.71f,-2.35f),new(-14.75f,.96f,-1.80f));
            Shot("04-quarters",new(.23f,8.13f,-.64f),new(1.85f,7.14f,.67f));
            Shot("05-personal-belongings",new(2.13f,7.66f,-.74f),new(2.82f,7.03f,.07f),49);
            Shot("06-storage",new(-8.12f,-2.25f,2.46f),new(-9.10f,-2.48f,3.15f));
            Shot("07-maintenance",new(-.65f,1.68f,-1.10f),new(-2.12f,1.57f,.26f));
            Shot("08-boat-shed",new(10.76f,2.05f,-15.67f),new(10.93f,1.15f,-16.14f));
            Shot("09-dock",new(-3.08f,2.01f,-30.36f),new(-3.8f,.85f,-31.50f));
            Shot("10-chair",new(-11.42f,1.38f,-6.32f),new(-10.88f,.54f,-7.46f),53);
            Open(3);
            Shot("11-storm-interior",new(-8.72f,1.56f,-5.66f),new(-10.25f,.86f,-7.12f));
            Open(4);
            Shot("12-investigation",new(.03f,8.18f,-.74f),new(1.19f,7.35f,1.34f));
        }
    }
}
