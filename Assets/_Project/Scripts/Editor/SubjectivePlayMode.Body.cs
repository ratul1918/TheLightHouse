using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static partial class SubjectivePlayMode
    {
        static async Awaitable MovementTakes(Keyboard keys)
        {
            var save=Find<SaveSystem>();
            save.NewGame();
            save.SaveActEntry("Act2");
            await Load("Act2");
            await Until(()=>Find<FirstPersonController>().MovementEnabled,"controller ready");
            var player=Find<FirstPersonController>();
            var camera=Eye;
            var interact=Find<Interactor>();
            var aim=typeof(FirstPersonController).GetMethod("FramePeek",Private);
            void Face(Vector3 dir) => aim.Invoke(player,new object[]{camera.transform.position+dir});
            void Press(params Key[] codes)
            {
                void Apply()
                {
                    if(InputState.currentUpdateType!=InputUpdateType.Dynamic) return;
                    InputSystem.onAfterUpdate-=Apply;
                    keys.MakeCurrent();
                    InputState.Change(keys,new KeyboardState(codes),InputUpdateType.Dynamic);
                }
                InputSystem.onAfterUpdate+=Apply;
            }
            async Awaitable Wait(int n)
            {
                for(int i=0;i<n;i++) await Awaitable.NextFrameAsync();
            }
            async Awaitable Route(string id,Vector3 start,Vector3 direction,int frames,int steps,bool run=false)
            {
                Stage(start,start+direction+Vector3.up*1.55f);
                await Wait(12);
                var origin=player.transform.position;
                using var take=new CinematicTake(id,camera);
                for(int i=0;i<frames;i++)
                {
                    if(i==9 && steps>0) { if(run) Press(Key.W,Key.LeftShift); else Press(Key.W); }
                    if(i==steps+9) Press();
                    float pitch=id=="down" ? Mathf.SmoothStep(10,84,Mathf.InverseLerp(0,36,i)) :
                        id=="stairs" ? 65 : Mathf.SmoothStep(19,61,Mathf.InverseLerp(10,62,i));
                    Face(direction-Vector3.up*Mathf.Tan(pitch*Mathf.Deg2Rad));
                    await take.Next();
                    if(i%24==0) Debug.Log($"BODY {id} {i} {player.transform.position:F2} speed={player.Speed:F2}");
                }
                Press();
                Debug.Log($"BODY ROUTE {id} {origin:F2} to {player.transform.position:F2}");
            }
            if(Mode is "body" or "bodyMove")
            {
                await Route("walk",new(-3.3f,.24f,-33),new(.08f,0,1),87,56);
                await Route("run",new(-3.3f,.24f,-33),new(.12f,0,1),84,52,true);
                await Route("down",new(-3.3f,.24f,-31),Vector3.forward,92,0);
                if(Mode=="bodyMove") return;
            }
            async Awaitable<bool> Contact(Component target,Vector3 point,string label,int length)
            {
                var field=typeof(Interactor).GetField("focusedInteractable",Private);
                for(int j=0;j<12;j++)
                {
                    var dir=Quaternion.Euler(0,30*j,0)*Vector3.back;
                    Vector3 from=point+dir*(label=="item" ? 1.35f : 1.17f);
                    if(!Physics.Raycast(from+Vector3.up*.35f,Vector3.down,out var hit,2.45f,
                        Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player","Props","Viewmodel","Triggers"),QueryTriggerInteraction.Ignore) || hit.normal.y<.66f) continue;
                    if(label=="item" && hit.point.y>point.y-.22f) continue;
                    Stage(hit.point+Vector3.up*.07f,point);
                    await Wait(3);
                    Face(point-camera.transform.position);
                    await Wait(17);
                    if(!ReferenceEquals(field.GetValue(interact),target)) continue;
                    Debug.Log($"BODY CONTACT {label} {target.name} from {player.transform.position:F2} to {point:F2}");
                    using var take=new CinematicTake(label,camera);
                    for(int i=0;i<length;i++)
                    {
                        if(i==14 || label=="hide" && i==66) Press(Key.E);
                        if(i==18 || i==70) Press();
                        await take.Next();
                        if(i==12 || i==19) Debug.Log($"BODY FOCUS {label} {i} {field.GetValue(interact)} feet={player.transform.position}");
                        if(i==40) Debug.Log($"BODY RESULT {label} hidden={player.GetComponent<PlayerHealthState>().IsHidden} open={(target is Door door && door.IsOpen)} collected={(!target || !target.gameObject.activeInHierarchy)}");
                    }
                    return true;
                }
                return false;
            }
            var door=Object.FindObjectsByType<Door>().First(d=>d.DoorId=="Keeper House Front Door");
            var leaf=door.GetComponentsInChildren<BoxCollider>().Where(c=>!c.isTrigger).OrderByDescending(c=>c.bounds.size.sqrMagnitude).First();
            Debug.Log($"BODY DOOR {door.transform.position} {leaf.bounds} locked={door.IsLocked}");
            if(door.IsLocked) door.SetLocked(false);
            if(!await Contact(door,leaf.bounds.center+Vector3.ProjectOnPlane(leaf.bounds.center-door.transform.position,Vector3.up)*.68f-Vector3.up*.12f,"door",68))
                Debug.LogWarning("BODY MISS door");
            if(Mode=="bodyHide") return;
            await Route("stairs",new(-8,-.12f,-4.26f),Vector3.forward,84,53);
            foreach(var p in Object.FindObjectsByType<Pickup>().OrderBy(p=>p.name))
            {
                if(Mode=="bodyContact") break;
                if(p.transform.position.y<.15f || !p.CanReach || p.ItemId.ToLowerInvariant().Contains("axe")) continue;
                var anchor=((IDanielInteractionPose)p).ViewmodelAnchor;
                if(await Contact(p,anchor ? anchor.position : p.transform.position,"item",66)) break;
            }
            foreach(var spot in Object.FindObjectsByType<HidingSpot>().OrderBy(s=>s.Id=="cellar-coal-bin" ? "" : s.Id))
            {
                var box=spot.GetComponentInChildren<Collider>();
                if(box && await Contact(spot,box.bounds.center,"hide",97)) break;
            }
        }
    }
}
