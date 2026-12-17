using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static partial class SubjectivePlayMode
    {
        static async Awaitable Listen(string label,int seconds,Action<int> action=null)
        {
            var audio=SpatialAudio.Instance;
            int peak=0,total=0,unrouted=0,untracked=0,listenerErrors=0;
            using var take=new CinematicTake(label,Eye);
            void Cue(AudioCueEvent cue)
            {
                total++;
                if(total<=30) Debug.Log($"EAR {label} frame={take.Frame} {cue.Id}");
            }
            GameEvents.AudioCueRequested+=Cue;
            try
            {
                for(int f=0;f<seconds*CinematicTake.Fps;f++)
                {
                    action?.Invoke(f);
                    await take.Next();
                    if(f%24!=0) continue;
                    var active=Object.FindObjectsByType<AudioSource>().Where(x=>x.isPlaying).ToArray();
                    peak=Mathf.Max(peak,active.Length);
                    unrouted+=active.Count(x=>!x.outputAudioMixerGroup);
                    untracked+=active.Count(x=>x.spatialBlend>0 && !audio.HasWorldProfile(x));
                    if(Object.FindObjectsByType<AudioListener>().Count(x=>x.isActiveAndEnabled)!=1) listenerErrors++;
                    if(f==24) Debug.Log($"EAR {label} location={audio.Listener.position} room={audio.Rooms.Room}");
                }
                Debug.Log($"MIX {label} requests={total} peakSampledSources={peak} unrouted={unrouted} untracked={untracked} listenerErrors={listenerErrors}");
            }
            finally { GameEvents.AudioCueRequested-=Cue; }
        }

        static void StandIn(string id)
        {
            var room=Object.FindObjectsByType<RoomTrigger>().First(r=>r.RoomId==id);
            var bounds=room.GetComponent<Collider>().bounds;
            var at=bounds.center;
            at.y=bounds.min.y+.24f;
            Stage(at,at+Vector3.forward*4+Vector3.up);
        }

        static async Awaitable SoundReview(Keyboard keys)
        {
            var save=Find<SaveSystem>();
            if(Mode=="soundEnd") { save.NewGame(); await LastLight(save); return; }
            Find<ActFlowController>().StartNew();
            await Until(()=>Find<FerryVoyage>(),"new crossing");
            var body=Find<FirstPersonController>();
            await FinalUiCinematicValidation.HoldSkip(keys);
            await Until(()=>body.MovementEnabled && save.Data.checkpointId=="A1-B02","landed");
            await Awaitable.WaitForSecondsAsync(2);
            if(Mode=="soundPanel") { body.enabled=false; await CapturePanel(); return; }
            await Listen("01_Dock_Ambience",18);
            await Listen("07_Footsteps",9,i=>{
                if(i==8 || i==78 || i==144 || i==192)
                    InputState.Change(keys,i==8 ? new KeyboardState(Key.W) : i==78 ? new KeyboardState(Key.S) :
                        i==144 ? new KeyboardState(Key.W,Key.LeftShift) : new KeyboardState(),InputUpdateType.Dynamic);
            });
            body.enabled=false;
            StandIn("keeper-room");
            await Awaitable.WaitForSecondsAsync(1);
            await Listen("03_House_Interior",17);
            await CapturePanel();
            save.SaveActEntry("Act2");
            await Load("Act2");
            body=Find<FirstPersonController>();
            body.enabled=false;
            var pad=Find<FuelStorageLock>();
            Stage(pad.transform.position+Vector3.left,pad.transform.position);
            await Listen("lock",6,i=>{
                if(i>=22 && i<117 && i%18==0) pad.Operate((i/18)%4);
                if(i==118) pad.Operate(4);
            });
            var pine=Object.FindObjectsByType<Transform>().Where(t=>t.name=="Wind-bent coastal pine")
                .OrderBy(t=>t.position.sqrMagnitude).First();
            Stage(pine.position+Vector3.up*.4f+Vector3.right*1.5f,pine.position+Vector3.up);
            await Awaitable.WaitForSecondsAsync(1);
            await Listen("02_Forest_Ambience",18);
            StandIn("lantern-room");
            await Awaitable.WaitForSecondsAsync(1);
            await Listen("04_Lighthouse_Atmosphere",17);
            body.enabled=true;
            GameEvents.RaiseStorySignal("fuel-low");
            GameEvents.RaiseStorySignal("cellar-hum");
            GameEvents.RaiseStorySignal("footprints");
            await Until(()=>Find<StalkerAI>(),"Crane emerges");
            var actor=Find<StalkerAI>();
            Stage(new Vector3(-2.7f,.36f,9.1f),actor.transform.position+Vector3.up);
            await Listen("10_Crane_Pursuit",9,i=>Follow(actor.transform,i,true));
            save.SaveActEntry("Act3");
            await Load("Act3");
            await Until(()=>save.Data.checkpointId=="A3-B02","storm");
            await Listen("09_Rain_And_Storm",17);
            save.SaveActEntry("Act4");
            await Load("Act4");
            Find<FirstPersonController>().enabled=false;
            var key=Find<KeyItem>();
            var can=Find<FuelCan>();
            GameEvents.RaiseStoryBeatTriggered(new("A4-B04"));
            Stage(can.transform.position+Vector3.left,can.transform.position);
            await Listen("05_Item_Pickups",7,i=>{
                if(i==22) can.Interact();
                if(i==65) Stage(key.transform.position+Vector3.right,key.transform.position);
                if(i==96) key.Interact();
            });
            Check(!key.gameObject.activeSelf && !can.gameObject.activeSelf,"both items collected");
            var door=Find<LockedRoomDoor>();
            Stage(door.transform.position+door.transform.forward*2,door.transform.position);
            await Listen("06_Door_And_Key_Interactions",9,i=>{
                if(i>=16 && i<39) door.Interact();
                if(i==39) door.StopInteract();
                if(i==94 || i==157){door.Interact();door.StopInteract();}
            });
        }

        static async Awaitable CapturePanel()
        {
            var panel=Find<FusePanel>();
            Stage(panel.transform.position+Vector3.back,panel.transform.position);
            await Listen("08_MiniGame_Sounds",7,i=>{
                if(i==4) panel.Operate(0);
                if(i>=12 && i<162 && (i-12)%24==0 && !panel.Ready)
                {
                    var prop=typeof(FusePanel).GetProperty("NextRepairControl",Private);
                    int c=(int)prop.GetValue(panel);
                    if(panel.CanOperate(c)) panel.Operate(c);
                }
            });
        }

        static async Awaitable LastLight(SaveSystem save)
        {
            save.SaveActEntry("Act5");
            await Load("Act5");
            var father=Find<CraneFinale>();
            if(!Find<CraneForms>().IsBoss) Find<CraneForms>().RequestBoss(true,false);
            Stage(new(-6,.21f,-18),new(0,1,0));
            var lamp=Find<LampController>();
            await Listen("11_Drowned_Emergence",16,i=>{
                if(i==8){GameEvents.RaiseStorySignal("courtyard-floods");lamp.SetCharge(0);}
            });
            lamp.SetCharge(.94f);
            GameEvents.RaiseStorySignal("hold-light");
            await Until(()=>save.Data.flags.Contains("A5-B03"),"intervention",30);
            Stage(new(-4,.27f,-13.9f),new(-4,1,-22));
            await Listen("12_Final_Water_Retreat",19,i=>{if(i==18) GameEvents.RaiseDawnThresholdReached(90);});
            await Until(()=>save.Data.checkpointId=="A5-B04","dawn");
            await Until(()=>!SubtitleUI.Instance || !SubtitleUI.Instance.Busy,"shore is clear");
            var point=Find<ShorelineEnding>().GetComponent<Collider>().bounds.center;
            var boat=Find<BoatEnding>();
            var book=Find<LogbookReaderUI>();
            int reading=0,ready=0;
            await Listen("13_Complete_Emotional_Ending",40,i=>{
                if(i==6) Stage(point,father.transform.position+Vector3.up);
                if(boat && boat.Prompt!=null && ++ready==19) boat.Interact();
                if(book && book.IsOpen && ++reading==84) book.Close();
            });
            Check(GameObject.Find("Return to Main Menu"),"farewell through credits");
        }
    }
}
