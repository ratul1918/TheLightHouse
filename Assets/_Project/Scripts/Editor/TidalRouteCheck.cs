using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLightHouse.Editor
{
    // Validate swept clearance independently of the cinematic view or observation gate.
    public static class TidalRouteCheck
    {
        [Serializable] sealed class Atlas { public Lane[] lanes=Array.Empty<Lane>(); }
        [Serializable] sealed class Lane { public string id=""; public Vector3[] p=Array.Empty<Vector3>(); }

        public static void Run()
        {
            if(!Application.isBatchMode || !PlayerSettings.productName.EndsWith(" Subjective QA",StringComparison.Ordinal))
                throw new InvalidOperationException("Use an isolated Subjective QA copy");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act5.unity");
            var lanes=JsonUtility.FromJson<Atlas>(Resources.Load<TextAsset>("HarrowTides").text).lanes;
            var sea=GameObject.Find("Open Sea").GetComponent<MeshFilter>();
            var actors=UnityEngine.Object.FindObjectsByType<DrownedFigure>();
            var ids=new HashSet<string>();
            foreach(var f in actors) ids.Add(new SerializedObject(f).FindProperty("figureId").stringValue);
            if(lanes.Length!=14 || ids.Count!=14) throw new InvalidOperationException("Expected fourteen lanes and figures");
            var water=sea.gameObject.AddComponent<MeshCollider>();
            water.sharedMesh=sea.sharedMesh;
            int mask=Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player","Viewmodel","Props","Triggers","Drowned");
            var obstacles=new List<MeshCollider>();
            foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>())
            {
                if(!f.sharedMesh || !f.TryGetComponent<Renderer>(out var r) || !r.enabled) continue;
                var name=f.name.ToLowerInvariant();
                if(!name.Contains("tidal") && !name.Contains("scree") && !name.Contains("outcrop") &&
                   !name.Contains("rock") && !name.Contains("coastal road") &&
                   !name.Contains("rail ") && !name.Contains("support stake") && !name.Contains("mooring pile") &&
                   !name.Contains("fence post")) continue;
                var extra=f.gameObject.AddComponent<MeshCollider>();
                extra.sharedMesh=f.sharedMesh;
                obstacles.Add(extra);
            }
            Physics.SyncTransforms();
            int faults=0;
            float separation=float.MaxValue;
            var hits=new Collider[24];
            for(int j=0;j<lanes.Length;j++)
            {
                var lane=lanes[j];
                var path=lane.p;
                if(!ids.Remove(lane.id) || path.Length<2) throw new InvalidOperationException(lane.id);
                if(!water.Raycast(new Ray(path[0]+Vector3.up*5,Vector3.down),out var tide,6) ||
                   tide.point.y-path[0].y<2.05f) throw new InvalidOperationException("No deep water at "+lane.id);
                float length=0;
                var blockers=new HashSet<string>();
                for(int i=1;i<path.Length;i++)
                {
                    float span=Vector3.Distance(path[i-1],path[i]);
                    length+=span;
                    int n=Mathf.CeilToInt(span/.09f);
                    for(int k=0;k<=n;k++)
                    {
                        Vector3 v=Vector3.Lerp(path[i-1],path[i],(float)k/n);
                        int count=Physics.OverlapCapsuleNonAlloc(v+Vector3.up*.48f,v+Vector3.up*1.47f,.245f,hits,mask,QueryTriggerInteraction.Ignore);
                        for(int m=0;m<count;m++)
                            if(hits[m]!=water) blockers.Add(hits[m].name+" at "+v.ToString("F1"));
                        for(int earlier=0;earlier<j;earlier++)
                        {
                            var other=lanes[earlier].p;
                            for(int q=1;q<other.Length;q++)
                            {
                                Vector3 edge=other[q]-other[q-1];
                                float t=Vector3.Dot(v-other[q-1],edge)/Mathf.Max(.00001f,edge.sqrMagnitude);
                                separation=Mathf.Min(separation,Vector3.Distance(v,Vector3.Lerp(other[q-1],other[q],t)));
                            }
                        }
                    }
                }
                Debug.Log($"COAST {lane.id} metres={length:F2} depth={tide.point.y-path[0].y:F2} from={path[0]:F2} to={path[^1]:F2} collisions={blockers.Count}");
                foreach(string item in blockers) Debug.Log("COAST HIT "+lane.id+" "+item);
                faults+=blockers.Count;
            }
            Debug.Log($"COAST swept {lanes.Length} separation={separation:F3} obstructions={faults}");
            if(faults!=0 || separation<.75f) throw new InvalidOperationException("Clearance check failed");
        }
    }
}
