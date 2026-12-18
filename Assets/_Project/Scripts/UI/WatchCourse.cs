using UnityEngine;

namespace TheLightHouse
{
    internal readonly struct Course
    {
        internal readonly string Task, Place, Hint, Target;
        internal Course(string task, string place, string hint, string target = null)
        {
            Task = task;
            Place = place;
            Hint = hint;
            Target = target;
        }
    }

    // Read only. In particular, physical service can happen before the radio beat.
    internal sealed class WatchCourse
    {
        readonly LampController beacon = Object.FindAnyObjectByType<LampController>();
        readonly SaveSystem records = Object.FindAnyObjectByType<SaveSystem>();
        internal int ReserveReading => Beat=="A2-B01" && beacon ? Mathf.CeilToInt(beacon.CurrentFuel) : -1;
        internal string ReserveLabel => $"{ReserveReading} L   ·   Reserve {beacon.ReserveMark:0} L";
        readonly StoryDirector story = Object.FindAnyObjectByType<StoryDirector>();
        readonly Inventory inventory;
        readonly LanternInteract inlet = Object.FindAnyObjectByType<LanternInteract>();
        readonly RadioSignalTracker radio = Object.FindAnyObjectByType<RadioSignalTracker>();
        readonly HiddenCellarRoom cellar = Object.FindAnyObjectByType<HiddenCellarRoom>();
        readonly LockedRoomDoor quarters = Object.FindAnyObjectByType<LockedRoomDoor>();
        readonly StormEndCondition storm = Object.FindAnyObjectByType<StormEndCondition>();
        readonly FinaleDirector finale = Object.FindAnyObjectByType<FinaleDirector>();
        readonly StalkerAI stalker = Object.FindAnyObjectByType<StalkerAI>();
        readonly FirstPersonController owner;
        internal WatchCourse(FirstPersonController player)
        {
            owner = player;
            inventory = player.GetComponent<Inventory>();
        }

        internal string Beat => !story ? null : story.NextBeat ??
            (Done("A3-B04") && !Done("A3-B09") ? "A3-B09" : null);
        internal bool Danger => stalker && !stalker.PostRevealMode &&
            stalker.CurrentState is StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.CheckHidingSpot;
        internal bool Done(string id) => story && story.HasCompleted(id);
        internal int Progress => Beat switch
        {
            "A3-B09" when storm => Mathf.FloorToInt(storm.Progress * 100),
            "A5-B02" when finale => Mathf.FloorToInt(finale.HoldProgress * 100),
            _ => -1
        };
        internal static string Mission(char act) => act switch
        {
            '1' => "I   /   First light", '2' => "II   /   Night watch",
            '3' => "III   /   The storm", '4' => "IV   /   The keeper’s trail",
            _ => "V   /   Until dawn"
        };

        internal string OpenWork()
        {
            var now = Read();
            if (now.Task == null) return "No unresolved tasks.";
            string text = now.Task + "\n" + now.Hint;
            if (Danger || Beat != "A1-B06" || !inlet || !inlet.ReceivingLamp) return text;
            var lamp = inlet.ReceivingLamp;
            text += lamp.CircuitReady ? "\n\nCircuit restored" : "\n\nCircuit incomplete";
            text += $"\nTank   {lamp.CurrentFuel:0.0} / {lamp.FuelCapacity:0} L";
            if (inlet.FuelRemaining > 0) text += $"\nCan   {inlet.FuelRemaining:0.0} L remaining";
            else if (lamp.NeedsIgnitionFuel) text += "\nFuel required";
            return text;
        }

        Course FirstLight()
        {
            var lamp = inlet ? inlet.ReceivingLamp : null;
            if (inlet && inlet.CanTransferFuel)
                return new("Connect the fuel line", "Lantern room", "Align the pipes and transfer fuel into the tank.", "Lamp");
            if (lamp && !lamp.CircuitReady)
                return new("Repair the lamp circuit", "Lantern room",
                    lamp.IgnitionCircuit.Cartridge < 2 && !lamp.IgnitionCircuit.HasSpare
                        ? "Climb to the lamp. Take the spare inside the cover."
                        : "Connect all three rings to the square terminal.", "Lamp");
            if (lamp && lamp.NeedsIgnitionFuel)
                return new("Collect the fuel can", "Boat shed", "Descend to the yard. Open the left shed door.", "Fuel Can");
            return new("Light the lamp", "Lantern room", "Use the lamp itself after disconnecting the line.", "Lamp");
        }

        Course Transmission()
        {
            if (radio && !radio.SignalLocated)
                return new("Trace the radio signal", "Receiver", "Tune the receiver before searching below.", "receiver");
            if (cellar && !cellar.IsRevealed)
                return new("Search the cellar shelves", "Cellar", "Descend the cellar stairs and inspect the shelving.", "shelf");
            return new("Recover the original line", "Cellar", "Rebuild the tape, listen and press Stop.", "recorder");
        }

        Course Quarters()
        {
            if (quarters && quarters.IsLocked)
            {
                if (!inventory || !inventory.Contains("CraneRoomKey"))
                    return new("Collect Crane’s room key", "Boat shed", "Return through the yard and search the shed.", "Crane Room Key");
                return new("Unlock Crane’s room", "Tower landing", "Climb one floor and turn the key in the lock.", "Crane's Room Door");
            }
            if (quarters && !quarters.IsOpen)
                return new("Open Crane’s room", "Tower landing", "Open the unlocked door on the first landing.", "Crane's Room Door");
            return new("Inspect the photograph", "Crane’s room", "Examine the picture inside the room.", "photograph");
        }

        internal Course Read()
        {
            if (stalker && stalker.Staggered && Beat!=null)
                return new("Back away while he reels","Find cover","Break sight before he recovers. Save your stamina.");
            if (Danger && Beat != null)
                return owner.IsHidden ? new("Stay still and listen", "Under cover", "Keep quiet until the search passes.") :
                    new("Break sight and hide", "Find cover", "Turn a corner before entering a locker or cabinet.");
            return Beat switch
            {
                "A1-B01" => new("Listen to the boatman","Ferry","Wait for the crossing."),
                "A1-B02" => new("Step onto the dock","Pier","Follow the planks toward the island.","Dock Trigger"),
                "A1-B03" => new("Open the tower door","Tower entrance","Cross the pier to the round stone tower.","tower-front-door"),
                "A1-B04" => new("Inspect the warm meal","Keeper’s house","Enter the house beside the tower and check the table.","Hot Meal"),
                "A1-B05" => new("Answer the radio","Keeper’s house","Use the radio near the meal.","Radio"),
                "A1-B06" => FirstLight(),
                "A2-B01" when records && records.KnowsChartEntry("chart/room/generator-room") =>
                    new("Keep watch over the shallows","Cover charted","Check the water from a window. Listen for a change below."),
                "A2-B01" => new("Keep watch as the fuel falls","Scout cover if you wish","Find the generator room locker while the lamp still burns."),
                "A2-B02" => new("Follow the sound downstairs","Cellar stairs","Enter the cellar from the keeper’s house.","hum"),
                "A2-B03" => new("Inspect the last wet print","Cellar","Sweep the torch from the first wet print to the last. Inspect the end.","Wet footprints (Act 2)"),
                "A2-B04" => new("Listen for a response","Cellar stairs","Move along the passage. Your footsteps carry."),
                "A2-B05" => new("Watch the shallows, then look away","Seaward view","Leave by the tower door and face the water.","tower-front-door"),
                "A2-B06" when owner.IsHidden => new("Listen for the knocks","Under cover","Stay inside and keep quiet."),
                "A2-B06" => new("Take cover away from the door","Generator room","Use the locker and listen for knocking.","cover"),
                "A2-B07" when owner.IsHidden => new("Stay hidden through the knocks","Under cover","After the last knock, control your breathing. Stay inside."),
                "A2-B07" => new("Hide without opening the front door","Generator room","Enter the locker and wait through the knocking.","cover"),
                "A3-B01" => new("Check the light","Lantern room","Use the tower spiral to reach the lamp.","Lamp"),
                "A3-B02" => new("Watch the storm","Lantern room","Stand by the emergency crank.","Crank Station"),
                "A3-B03" => new("Work the emergency crank","Lantern room","The generator is down. Complete a crank stroke.","Crank Station"),
                "A3-B04" => new("Watch the windows as charge falls","Lantern room","Pause between strokes. Stay near cover.","Crank Station"),
                "A3-B09" or "A5-B02" when owner.Stamina && owner.Stamina.Normalized<.2f =>
                    new("Ease off the crank","Lantern room","Catch your breath. Resume before the light fails.","Crank Station"),
                "A3-B09" => new("Keep the beacon charged","Lantern room","Crank in bursts. Noise carries down the stairs. Use the cabinet to recover.","Crank Station"),
                "A4-B01" => new("Read the Marguerite page","Keeper’s room","Search the keeper’s room for the logbook page.","marguerite-wreck"),
                "A4-B02" => new("Read the lighthouse page","Storeroom","Find the second page in the storeroom.","lighthouse-leash"),
                "A4-B03" => Transmission(),
                "A4-B04" => new("Read the harbor ledger","Hidden room","Inspect the ledger beside the recording.","Harbor board ledger"),
                "A4-B05" => Quarters(),
                "A4-B06" => new("Read Crane’s final entry","Crane’s room","Check the last diary entry in the room.","Crane's final entry"),
                "A5-B01" => new("Enter the flooded courtyard","Courtyard","Descend the tower and cross the yard.","Courtyard Trigger"),
                "A5-B02" => new("Hold the light until dawn","Lantern room","Climb to the dynamo. Only healthy light counts.","Crank Station"),
                "A5-B03" or "A5-B04" => new("Guard the light until first light","Lantern room","Crane is covering you. Keep the light steady while he draws them away.","Crank Station"),
                "A5-B05" => new("Return to the pier","Dock","Descend through the yard and follow the pier.","Dock Trigger"),
                "A5-B06" => new("Board the morning boat","Pier","Use the boat and finish reading the ledger.","boat"),
                _ => default
            };
        }
    }
}
