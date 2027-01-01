using UnityEngine;
using UnityEngine.InputSystem;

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
        readonly DrownedManager shore;
        readonly DoorKnocker knocks;
        readonly WetFootprints trail;
        readonly Door stairs, gate, mainDoor;
        readonly PlayerHealthState health;
        internal DrownedManager Shore => shore;
        bool WaitingForDimLight => Beat == "A2-B05" && shore && shore.Observed && !shore.Watching &&
            !Danger && beacon && beacon.CurrentState == LampState.FuelLit;
        internal int ReserveReading => beacon && (Beat == "A2-B01" || WaitingForDimLight)
            ? Mathf.CeilToInt(beacon.CurrentFuel) : -1;
        internal string ReserveLabel => WaitingForDimLight
            ? $"{ReserveReading} L   ·   Beam dims at {beacon.WeakBeamMark:0.#} L"
            : ReserveReading<=beacon.ReserveMark ? $"Low fuel · {ReserveReading} L" : $"Fuel {ReserveReading} L · reserve at {beacon.ReserveMark:0} L";
        readonly StoryDirector story = Object.FindAnyObjectByType<StoryDirector>();
        readonly Inventory inventory;
        readonly LanternInteract inlet = Object.FindAnyObjectByType<LanternInteract>();
        readonly RadioSignalTracker radio = Object.FindAnyObjectByType<RadioSignalTracker>();
        readonly HiddenCellarRoom cellar = Object.FindAnyObjectByType<HiddenCellarRoom>();
        readonly LockedRoomDoor quarters = Object.FindAnyObjectByType<LockedRoomDoor>();
        readonly CrankStation dynamo = Object.FindAnyObjectByType<CrankStation>();
        readonly Generator generator = Object.FindAnyObjectByType<Generator>();
        readonly StormEndCondition storm = Object.FindAnyObjectByType<StormEndCondition>();
        readonly DawnController dawn = Object.FindAnyObjectByType<DawnController>();
        readonly FinaleDirector finale = Object.FindAnyObjectByType<FinaleDirector>();
        readonly StalkerAI stalker = Object.FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
        readonly FuelStorageLock cabinet = Object.FindAnyObjectByType<FuelStorageLock>();
        readonly HidingSpot[] shelters = Object.FindObjectsByType<HidingSpot>();
        readonly Interactor interactor;
        readonly SaveSystem chart=Object.FindAnyObjectByType<SaveSystem>();
        bool Scouted(string id) => chart && chart.KnowsChartEntry("chart/cover/"+id);

        internal bool InspectCover(out string key)
        {
            key = null;
            if (Beat is not ("A1-B06" or "A2-B01" or "A3-B03" or "A3-B04" or "A3-B09") || Danger || !interactor || owner.IsHidden) return false;
            foreach (var spot in shelters)
                if (spot && interactor.IsFocusedOn(spot))
                {
                    key = "chart/cover/" + spot.Id;
                    return true;
                }
            return false;
        }

        internal Transform NearestCover()
        {
            float best = float.PositiveInfinity;
            Transform result = null;
            foreach (var spot in shelters)
            {
                if (!spot || !spot.isActiveAndEnabled || spot.Occupied) continue;
                Vector3 offset=spot.transform.position-owner.transform.position;
                // Avoid steering a chase to a locker directly through the ceiling.
                float distance=offset.sqrMagnitude+offset.y*offset.y*4;
                if(Scouted(spot.Id)) distance*=.72f;
                if (distance >= best) continue;
                result = spot.transform;
                best = distance;
            }
            return result;
        }
        readonly FirstPersonController owner;
        internal WatchCourse(FirstPersonController player)
        {
            owner = player;
            if (player.gameObject.scene.name is "Act1" or "Act3" or "Act5")
                mainDoor = System.Array.Find(Object.FindObjectsByType<Door>(), door => door.DoorId == "tower-front-door");
            interactor = player.GetComponent<Interactor>();
            health = player.GetComponent<PlayerHealthState>();
            if (player.gameObject.scene.name == "Act5") shore=Object.FindAnyObjectByType<DrownedManager>();
            if (player.gameObject.scene.name == "Act2")
            {
                shore = Object.FindAnyObjectByType<DrownedManager>();
                knocks = Object.FindAnyObjectByType<DoorKnocker>();
                trail = Object.FindAnyObjectByType<WetFootprints>();
                var doors = Object.FindObjectsByType<Door>();
                mainDoor = System.Array.Find(doors, d => d.DoorId=="tower-front-door");
                stairs = System.Array.Find(doors, d => d.DoorId=="cellar-door");
                gate = System.Array.Find(doors, d => d.DoorId=="keeper-tower-gate");
                stalker = Object.FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
            }
            inventory = player.GetComponent<Inventory>();
        }

        internal string Beat => !story ? null : story.NextBeat ??
            (Done("A3-B04") && !Done("A3-B09") ? "A3-B09" : null);
        const float climbWarning=8.5f;
        internal bool Danger => stalker && stalker.isActiveAndEnabled && !stalker.PostRevealMode &&
            stalker.CurrentState is StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.CheckHidingSpot or StalkerAI.StalkerState.Climb;
        internal bool InCover => owner && owner.IsHidden && health && health.CurrentSpot;
        internal bool SeenEntry => InCover && health.CurrentSpot.EntrySeen && health.CurrentSpot.CloseBreathing;
        internal bool Pursued => Danger && stalker.CurrentState == StalkerAI.StalkerState.Hunt;
        internal bool Emergency => !InCover && (Pursued && (stalker.Attacking || stalker.CanBrace) || Clutched);
        internal bool Clutch => Clutched;
        static bool Clutched => DrownedGrasp.Current is { } dead && (dead.Holding || dead.Reaching);
        internal bool Done(string id) => story && story.HasCompleted(id);
        internal int Progress => Beat switch
        {
            "A2-B06" when shore && !Danger => shore.ApproachPercent,
            "A3-B09" when storm => Mathf.FloorToInt(storm.Progress * 100),
            "A5-B04" when KeeperChoice.Pending => 101,
            "A5-B04" when dawn => Mathf.FloorToInt(dawn.Progress * 100),
            "A5-B02" when finale => Mathf.FloorToInt(finale.HealthySeconds),
            _ => -1
        };
        internal static string Mission(char act) => $"{ActNames.Numeral(act - '0')}   /   {ActNames.Name(act - '0')}";

        internal static string Goal(char act) => act switch
        {
            '1' => "Restore the lighthouse",
            '2' => "Investigate the disturbance",
            '3' => "Keep the beacon alive through the blackout",
            '4' => "Find out what happened to the keeper",
            _ => "Keep the light burning until dawn"
        };

        internal static string Context(char act) => act switch
        {
            '1' => "The keeper has been silent for three weeks.",
            '2' => "The lamp is burning, but the reserve is falling.",
            '3' => "The storm threatens the tower’s power.",
            '4' => "The beam held. The keeper left a trail of entries.",
            _ => "Water is rising below the tower."
        };

        bool CollectOnWay => inlet && inlet.ReceivingLamp && inlet.ReceivingLamp.NeedsIgnitionFuel &&
            !inlet.ReceivingLamp.CircuitReady && inlet.FuelRemaining<=0 && mainDoor &&
            owner.transform.position.y<=mainDoor.transform.position.y+owner.Settings.standingHeight;
        internal string Reason => Beat switch
        {
            "A1-B06" when CollectOnWay => "Take fuel now so you can repair and light the lamp in one climb.",
            "A1-B06" when inlet && inlet.ReceivingLamp && !inlet.ReceivingLamp.CircuitReady => "The starter needs a working circuit before it can ignite the fuel.",
            "A1-B06" when inlet && inlet.ReceivingLamp && inlet.ReceivingLamp.NeedsIgnitionFuel => "The circuit is live. The burner still needs fuel.",
            "A1-B06" => "Fuel and current are ready. The burner needs a spark.",
            "A2-B02" => "The humming comes from below the keeper’s house.",
            "A2-B03" => "The trail runs into the cellar. Find where it ends.",
            "A2-B04" => "Someone left wet prints. Listen for footsteps that answer yours.",
            "A2-B05" when shore && shore.Observed => "The figure moves when you look away. Listen for a wet step.",
            "A2-B05" => "Check the water for the source of the movement.",
            "A2-B06" or "A2-B07" => "The figures move when unseen. Stay out of reach.",
            "A3-B03" when generator && generator.RestartAttempted => "The flooded starter cannot turn the engine. The dynamo bypasses it.",
            "A3-B03" => "The dynamo powers the lamp directly. Testing the starter downstairs is optional.",
            "A3-B04" => "The failing beam changes how the figures move.",
            "A3-B09" => storm && storm.Blocked ? "They heard the crank. Deal with it, then go on turning." : "The turning holds the light and calls them. Let go and it is quiet.",
            "A4-B02" => "The wreck account leaves the purpose of the light unexplained.",
            "A4-B03" => "Trace the voice to its source before trusting it.",
            "A4-B04" => "The recording leaves one question. Who chose you?",
            "A4-B05" => "The ledger names you. Search the keeper’s private effects for a connection.",
            "A4-B06" => "The photograph connects you to Crane. Find out why he stayed.",
            "A5-B02" or "A5-B03" or "A5-B04" => "The flooded yard is exposed. Keep the Drowned at bay with the beam.",
            "A5-B05" or "A5-B06" => "Daylight has opened the way to the pier.",
            _ => Beat == null ? "" : Context(Beat[1])
        };

        /// <summary>What he would say he is doing, in one line. Everything finer waits for the hint key.</summary>
        internal string Aim => Beat switch
        {
            "A1-B01" or "A1-B02" => "Go ashore",
            "A1-B03" => "Go to the lighthouse",
            "A1-B04" or "A1-B05" => "Look for the keeper",
            "A1-B06" => "Light the lamp",
            "A2-B01" or "A2-B02" => "Find who is humming in the cellar",
            "A2-B03" => "Follow the wet prints",
            "A2-B04" => "Find out who walks outside",
            "A2-B05" => "Look to the east shore",
            "A2-B06" or "A2-B07" => "Hide, and do not answer the door",
            "A3-B01" or "A3-B02" => "Climb to the lamp",
            "A3-B03" => "Power is out. Turn the lamp by hand",
            "A3-B04" => "Let go of the crank and listen",
            "A3-B09" when storm && storm.Completed => "The storm is passing",
            "A3-B09" when storm && storm.Blocked && storm.Trouble => storm.Trouble.Aim,
            "A3-B09" when storm => storm.TurnsDone switch { 0 => "Turn the crank through the storm", 1 => "Two turns left", _ => "One turn left" },
            "A4-B01" or "A4-B02" => "Read what the keepers left",
            "A4-B03" => "Find the voice on the radio",
            "A4-B04" => "Find out who sent you",
            "A4-B05" => "Get into Crane’s room",
            "A4-B06" => "Read Crane’s last page",
            "A5-B01" => "Cross the yard",
            "A5-B04" when KeeperChoice.Choosing => "One lamp. Crane, or the door",
            "A5-B02" or "A5-B03" or "A5-B04" => "Keep the light burning until dawn",
            "A5-B05" or "A5-B06" => "Go down to the boat",
            _ => null
        };

        internal string Counter => ReserveReading >= 0 ? ReserveLabel : Beat switch
        {
            "A3-B09" => StormTime,
            "A5-B02" when finale => finale.HoldTime,
            "A5-B04" when KeeperChoice.Choosing => "One lamp",
            "A5-B04" when dawn && !KeeperChoice.Pending => $"Dawn {Progress}%",
            "A2-B06" when shore && !Danger => shore.FiguresAtDoor>0 ? "At the door" : "Closing in",
            _ => ""
        };

        internal string StormTime => storm ? storm.TurnLabel : "";
        internal const string BarTarget = "siege-door", PinTarget = "siege-pin", ShutterTarget = "siege-shutter";

        Course StormCourse(string beat)
        {
            const string crank = "Crank Station";
            const string room = "Lantern room";
            // The first landing is still several storeys below the dynamo.
            bool upstairs = dynamo && Mathf.Abs(owner.transform.position.y - dynamo.transform.position.y) <= owner.Settings.standingHeight;
            if (beat is "A3-B01" or "A3-B02")
                return upstairs
                    ? new("Check the beacon", "Diesel power · stand by the lamp",
                        "The generator is still running. The emergency dynamo engages if power fails.", crank)
                    : new("Reach the lantern room", "Top floor · check the beacon",
                        "Follow the spiral up. The emergency dynamo is beside the lamp.", crank);
            if (owner.IsHidden)
                return new("Listen for the stairs to clear", "Stay quiet",
                    "Leave cover when the footsteps fade. Return to the crank at the top of the tower.");
            if (beat=="A3-B03" && !upstairs && generator && !generator.RestartAttempted && generator.IsDead &&
                generator.TryGetComponent<GeneratorBay>(out var bay) && (owner.transform.position-generator.transform.position).sqrMagnitude<25)
            {
                if(bay.Inside(owner.transform.position))
                    return new("Test the starter (optional)","Generator room · noisy gears","Fit the gears. The starter makes noise. Esc releases it if Crane approaches.","Flooded Generator");
                return new("Reach the lantern room","Optional starter test · utility room","Power is out. Climb to the emergency dynamo or test the starter in the utility room.",crank);
            }
            if (storm && storm.Blocked && storm.Trouble)
                return storm.Trouble.Trouble switch
                {
                    1 => new("Bar the balcony door", "Lantern room · behind the lamp",
                        "One of them has climbed the gallery ladder. Drop the bar across the door before you go on.", BarTarget),
                    2 when storm.Trouble.PinHeld => new("Fit the new pin", "Lantern room · hand crank",
                        "Push the spare pin through the crank shaft. Keep away from whoever is on the stairs.", crank),
                    2 when storm.Trouble.Barred => new("Lift the bar", "Balcony door · the stairs are behind it",
                        "The pin of the crank has sheared. A spare lies in the keeper’s quarters. Lift the bar and go down.", BarTarget),
                    2 => new("Fetch the spare pin", "Keeper’s quarters · down the stairs to 2, the lit door",
                        "Follow the signs down to 2, Quarters. The door stands open with a lamp beside it and the pin is on the dresser. Crane is in the tower. There is a locker beside it.", PinTarget),
                    _ when storm.Trouble.ShutterRound > 0 => new(storm.Trouble.ShutterRound == 1 ? "Lash the second shutter" : "Lash the last shutter",
                        storm.Trouble.ShutterRound == 1 ? "Gallery · further round" : "Gallery · back by the door",
                        "Another one has torn loose. Crouch and hold the rail when the wind rises.", ShutterTarget + storm.Trouble.ShutterRound),
                    _ => new("Go out and lash the shutter", "Gallery · round the far side of the lamp",
                        "The storm shutters have torn loose and cover the glass. Crouch and hold the rail when the wind rises.", ShutterTarget)
                };
            if (beat is "A3-B03" or "A3-B04" or "A3-B09" && AtLadderBase)
                return ToCrank;
            // Reuse the place line in the spiral. Keep threat prompts, cover
            // and the exterior ladder in control when the player leaves it.
            var pos = owner.transform.position;
            if (beat=="A3-B03" && !upstairs && pos.y>3.1f && pos.x*pos.x+pos.z*pos.z<25f)
            {
                string landing = pos.y switch
                {
                    < 6.45f => "1 · Study   /   Climb past quarters",
                    < 10f => "2 · Quarters   /   Follow the iron stairs",
                    < 16.5f => "Above 2 · keep climbing to 3",
                    < 23f => "Upper turn · lantern ahead",
                    _ => "3 · Lantern   /   Dynamo by the lamp"
                };
                return new("Reach the lantern room", landing, "Follow the rail up to the dynamo beside the lamp.", crank);
            }
            if (beat=="A3-B03" && generator && generator.RestartAttempted && !upstairs)
                return new("Reach the lantern room", "Starter flooded · climb the tower",
                    "The gears turn but the engine is flooded. The hand crank beside the lamp bypasses it.",crank);
            if (beat=="A3-B03")
                return upstairs
                    ? new("Start the emergency dynamo", "Hand crank beside the lamp",
                        "Hold the handle and turn it a little. Let go and listen. The noise carries down the stairs.",crank)
                    : new("Reach the lantern room", "Power out · climb the spiral",
                        "Leave the generator. Use the dynamo beside the lantern at the top of the tower.",crank);
            if (!storm) return new("Return to the hand crank",room,"Use the dynamo beside the lamp.",crank);
            if (beat=="A3-B04")
                return storm.Counting
                    ? new("Let the beam dim once", $"Stop cranking · below {storm.MinimumCharge}%",
                        "Exit the crank. Watch the stairs and listen for a wet step. The timer pauses while the lamp is dim.")
                    : new("Turn away from the windows", "Face the stairs · listen",
                        "Leave the crank alone until a Drowned moves. Then restore the light.");
            if (owner.Stamina && owner.Stamina.Normalized<.2f)
                return new("Let go to rest", "Release the crank",
                    "Recover stamina. The turn you have started is kept.",crank);
            if (!upstairs)
                return new("Return to the dynamo", "Top floor · follow the spiral",
                    "The generator cannot restart. Use the crank beside the lamp.",crank);
            return storm.Counting
                ? new("Turn the crank", $"{storm.TurnLabel} · hold to turn",
                    "Three turns carry the light through the storm. The noise brings them. Let go to be quiet, and hide if Crane climbs.",crank)
                : new("Restore the beam", $"{storm.TurnLabel} · hold to turn",
                    "Use the dynamo beside the lamp. The turn goes on from where you stopped.",crank);
        }

        internal string OpenWork()
        {
            var now = Read();
            if (now.Task == null) return "No unresolved tasks.";
            string text = now.Task + "\n" + now.Hint;
            if (Counter.Length > 0) return text + "\n\n" + Counter;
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
            if (CollectOnWay)
                return new("Take fuel before climbing","Boat shed · left door","Leave by the house front door. Cross the yard for fuel, then climb to repair the lamp.","Fuel Can");
            if (lamp && !lamp.CircuitReady && lamp.IgnitionCircuit)
            {
                var panel = lamp.IgnitionCircuit;
                if (panel.Cartridge == 0)
                    return new("Inspect the lamp’s failed circuit","Lantern room","Climb past the study and quarters. Inspect the fuse panel and replace the burnt cartridge.","Lamp");
                if (panel.Cartridge == 1 && !panel.HasSpare)
                    return new("Take the spare inside the cover","Lantern room","Check the inside of the fuse box lid.","Lamp");
                if (panel.Cartridge == 1)
                    return new("Fit the spare in slot C","Lantern room","Seat the cartridge before closing the circuit.","Lamp");
                return new("Restore the electrical circuit","Lantern room","Select Test circuit. Trace all three contacts and finish at the square on the right.","Lamp");
            }
            if (inlet && inlet.CanTransferFuel)
                return new(inlet.PartlyTransferred ? "Finish transferring fuel" : "Connect the fuel line", "Lantern room", "Join the can to the inlet. Test the hose, then select Open valve.", "Lamp");
            if (lamp && lamp.NeedsIgnitionFuel && mainDoor && owner.transform.position.y>mainDoor.transform.position.y+owner.Settings.standingHeight)
                return new("Descend for fuel","Tower · front door","The circuit holds. Take the spiral down and cross the yard to the boat shed.","tower-front-door");
            if (lamp && lamp.NeedsIgnitionFuel)
                return new("Collect the fuel can", "Boat shed", "Cross the yard to the wooden shed. Open the left door and take the can.", "Fuel Can");
            return new("Ignite the lamp by hand", "Lantern room", "Use the lamp itself. Check the cabinet for cover before nightfall.", "Lamp");
        }

        Course Transmission()
        {
            if (radio && !radio.SignalLocated)
                return new("Trace the radio signal", "Keeper’s house · radio desk", "Tune to the highest peak, hold steady and follow the carrier downstairs.", "receiver");
            if (cellar && !cellar.IsRevealed)
                return new("Search the cellar shelves", "Cellar", "Descend the cellar stairs and inspect the shelving.", "shelf");
            return new("Reconstruct the recording", "Behind the cellar shelves", "Rebuild the tape, listen and press Stop.", "recorder");
        }

        Course Quarters()
        {
            if (quarters && quarters.IsLocked)
            {
                if (!inventory || !inventory.Contains("CraneRoomKey"))
                    return new("Collect Crane’s room key", "Boat shed", "Find out what Crane knew. Cross the yard to the boat shed for his room key.", "Crane Room Key");
                return new("Unlock Crane’s room", "Tower landing", "Climb past the study to the upper landing. Turn the key at the quarters.", "Crane's Room Door");
            }
            if (quarters && !quarters.IsOpen)
                return new("Open Crane’s room", "Tower landing", "Open the unlocked door above the study.", "Crane's Room Door");
            return new("Inspect the photograph", "Crane’s room", "Take the photograph beside the bed. Look closely at the child.", "photograph");
        }

        enum CellarRoute { Unknown, Spiral, Outside, Tower, House, Below }
        CellarRoute route, candidate;
        float since;
        CellarRoute LocateCellar(Vector3 here)
        {
            // Latch either side of the sill. A turn inside the frame or the gate
            // swinging past the player must not switch the route back and forth.
            float x=here.x-gate.transform.position.x;
            float z=mainDoor ? here.z-mainDoor.transform.position.z : 10;
            float floor=here.y-stairs.transform.position.y;
            CellarRoute next=floor < (route==CellarRoute.Below ? -.64f : -1.04f) ? CellarRoute.Below :
                floor>owner.Settings.standingHeight+(route==CellarRoute.Spiral ? -.31f : .12f) ? CellarRoute.Spiral :
                x<(route==CellarRoute.House ? .33f : -.22f) && here.z>-9 ? CellarRoute.House :
                z<(route==CellarRoute.Outside ? .18f : -.65f) ? CellarRoute.Outside : CellarRoute.Tower;
            if(candidate!=next) { candidate=next; since=Time.time; }
            if(route==CellarRoute.Unknown || Time.time-since>=.21f) route=candidate;
            return route;
        }

        Course NightWatch(string beat)
        {
            var spot = health ? health.CurrentSpot : null;
            if (spot && beat == "A2-B07" && spot.AfterKnocks)
                return new("Stay hidden until safe", spot.CloseBreathing ? "Footsteps close · hold your breath" : "Listen for retreating steps",
                    "Stay quiet. Let your breath recover between passes.");
            if (spot && shore && shore.Observed && beat is "A2-B05" or "A2-B06")
                return shore.Advancing
                    ? new("Listen for wet footsteps", "Stay out of sight",
                        "Listen through the slats. Save your breath until someone checks your hiding place.")
                    : new("Stay hidden and listen", "The light holds them back",
                        "Listen for footsteps as the beam fades. Breathe between passes.");
            var here = owner.transform.position;
            bool below=stairs && here.y<stairs.transform.position.y-1;
            if (beat is ("A2-B01" or "A2-B02" or "A2-B03") && stairs && gate)
            {
                var place=LocateCellar(here);
                string task=beat=="A2-B01" ? "Reach the keeper’s cellar" :
                    beat=="A2-B02" ? "Follow the sound downstairs" : "Return to the wet trail";
                if (place==CellarRoute.Spiral)
                {
                    string descent=here.y switch
                    {
                        > 24 => "3 Lantern  ·  Spiral down to 2",
                        > 7 => "Down to 2  ·  Quarters",
                        > 4 => "2 Quarters  ·  Down to 1",
                        _ => "1 Study  ·  Down to G"
                    };
                    return new(task,descent,"Follow the rail to G. The west gate leads to the keeper’s house.","keeper-tower-gate");
                }
                if(place==CellarRoute.Outside)
                    return new(task,"Go back through the tower to the west gate","Enter the tower through the front door. Turn left at G.","tower-front-door");
                if(place==CellarRoute.Tower || place==CellarRoute.House && !gate.IsOpen && here.x>gate.transform.position.x)
                    return new(task,gate.IsOpen ? "Through the west gate  ·  Past the table" : "G  ·  Open the west gate",
                        "Use the side gate at the foot of the spiral. Look beyond the dining table.",
                        gate.IsOpen ? "cellar-door" : "keeper-tower-gate");
                if(place==CellarRoute.House && !stairs.IsOpen)
                    return new(beat=="A2-B01" ? "Enter the cellar" : task,"Open the door beyond the dining table",
                        "Listen for the hum below the keeper’s house.","cellar-door");
                if(place!=CellarRoute.Below || beat=="A2-B01")
                    return new(task,"Descend the cellar stairs","Follow the hum below the house.","hum");
            }
            switch (beat)
            {
                case "A2-B01":
                    return new("Reach the keeper’s cellar","West gate  ·  Keeper’s house","At the foot of the spiral take the side gate.","keeper-tower-gate");
                case "A2-B02":
                    return new("Follow the sound downstairs", "Cellar stairs", "Walk down to the humming at the foot of the stairs.", "hum");
                case "A2-B03":
                    if (trail && trail.NearEnd)
                        return new("Look at the wet prints", "Cellar · aim at the floor",
                            "Aim down at any of the prints.", "Wet footprints (Act 2)");
                    return new("Follow the wet trail", trail && trail.TorchOn ? "Cellar · follow the glints" : "Cellar · use the torch",
                        "Sweep the floor with the torch. Look closely at any print.", "Wet footprints (Act 2)");
                case "A2-B04":
                    if (spot) return new("Leave cover when clear", "Move quietly", "Walk back toward the stairs. Listen for steps.");
                    if (below)
                        return new("Leave the cellar quietly", "Stairs · loud steps carry",
                            cabinet && inventory && !inventory.Contains("FuelCan")
                                ? cabinet.Unlocked ? "Optional reserve can inside the open cabinet. Crouch back to the stairs."
                                    : "Optional reserve in the cellar cabinet. Read its service tag if safe. Crouch to leave."
                                : "Walk up the stairs. Avoid sprinting.", "cellar-door");
                    if (gate && here.x < gate.transform.position.x)
                        return new("Return through the side gate", "Keeper’s house", "Walk toward the tower. Loud steps carry.", "keeper-tower-gate");
                    if (shore && !shore.AtLookout(here) && !shore.Observed)
                        return new("Walk to the east lookout", "Tower base · listen", "Walk outside to the marker. If the steps go unanswered, run a few paces and take cover.", "lookout");
                    return new("Draw out a response", "Run briefly · then take cover", "Run a few steps near the east lookout. When you hear him, crouch and head back to the locker.", "cover");
                case "A2-B05":
                    if (!shore || !shore.Observed)
                    {
                        if (spot) return new("Leave cover when clear", "East courtyard", "Walk to the gold marker outside the tower.", "lookout");
                        if (below) return new("Climb out of the cellar", "Keeper’s house", "Take the stairs back to the house.", "cellar-door");
                        if (gate && here.x < gate.transform.position.x)
                            return new("Return through the side gate", "Tower base", "Walk through the house toward the tower.", "keeper-tower-gate");
                        if (!shore || !shore.AtLookout(here))
                            return new("Walk to the east courtyard", "Follow the gold marker", "Go outside at the tower base. Stop at the marker.", "lookout");
                        return new("Find a pale figure", shore.ScanDirection, "Face east at eye level. Just look, no button needed.");
                    }
                    if (shore.Watching)
                        return new("Turn your back to the sea", "Figure spotted", "Face inland toward the locker. Watching keeps them still.", "cover");
                    if (!shore.Advancing)
                        return new("Stay facing inland", "The lamp holds them back", "Face away from the water. As fuel falls, listen for the first wet step.", spot ? null : "cover");
                    return new("Listen for a wet step", "Keep facing inland", "Stay turned away until you hear it move.", spot ? null : "cover");
                case "A2-B06":
                    if (shore && shore.Watching)
                        return new("Turn inland and retreat", "Tower base", "It only moves unseen. Face away and find cover.", "cover");
                    if (shore && !shore.Advancing)
                        return new("Find cover near the stairs", "Keep the shore out of sight", "The light holds it back. Listen for footsteps and save your breath.", spot ? null : "cover");
                    return spot ? new("Stay hidden and listen", "Keep still until the knocking stops", "Pan toward the stairs. Hold your breath when the footsteps get close.") :
                        new("Hide in the generator locker", "Approach · turn inland", "Use the locker or other cover. Wait for knocking.", "cover");
                default:
                    if (!spot) return new("Hide in the generator locker", "Tower base · use cover",
                        "Enter a locker or cabinet. Leave the front door alone.", "cover");
                    return new("Stay hidden through knocks", knocks && knocks.IsKnocking ? "At the door · stay out of sight" : "In cover · stay still",
                        "Hold breath in bursts. Stay after the last knock.");
            }
        }

        internal string Clue(Course course)
        {
            if (Beat is "A3-B03" or "A3-B04" or "A3-B09") return course.Hint;
            string clue = course.Target switch
            {
                "Hot Meal" => "Look for the kettle and the two bowls.",
                "Radio" => "Follow the glow on the writing desk.",
                "Wet footprints (Act 2)" => "Wet stone catches the torchlight.",
                "Crank Station" => "The brass handle is beside the lens.",
                "marguerite-wreck" => "Look by the window.",
                "Harbor board ledger" => "Check the desk by the recorder.",
                "Dock Trigger" when Beat=="A5-B05" => "Follow the pier lights to the water.",
                _ => null
            };
            return clue == null ? course.Hint : course.Place + "   ·   " + clue;
        }

        bool AtLadderBase => owner.Escape && owner.Escape.Ready && !owner.IsHidden &&
            Mathf.Abs(owner.transform.position.y-owner.Escape.Landing(false).y)<owner.Settings.standingHeight &&
            owner.transform.position.z < (mainDoor ? mainDoor.transform.position.z : owner.Escape.Landing(false).z);

        Course ToCrank => new("Reach the lantern room","Exterior ladder · beside tower door",
            "Face the rungs and climb up. Go through the gallery door to power the lamp.","ladder-up");

        string upPath, downPath, upKey, downKey, leftPath, rightPath, leftKey, rightKey;
        string ClimbKey(string part, ref string path, ref string label)
        {
            var move = owner.MiniGameMoveInput;
            if (move != null)
            {
                var bindings = move.bindings;
                for (int i=0; i<bindings.Count; i++)
                {
                    var binding = bindings[i];
                    if (!binding.isPartOfComposite || binding.name != part || string.IsNullOrEmpty(binding.effectivePath)) continue;
                    if (binding.effectivePath != path)
                    {
                        path = binding.effectivePath;
                        label = move.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontIncludeInteractions);
                    }
                    return label;
                }
            }
            return part switch { "up"=>"Forward", "down"=>"Back", "left"=>"Left", _=>"Right" };
        }

        const float FearHolds=5;
        float fearUntil;
        bool wary;

        internal Course Read(bool preview = false)
        {
            // Transient danger never becomes a checkpoint objective or a story signal.
            if (!preview && Clutched)
                return DrownedGrasp.Current.Holding
                    ? new("Shove it off", Controls.Label("Shove","Right mouse"), "It has hold of you. Push it away before it does more harm.")
                    : new("Step back", "It is reaching for you", "Get out of arm's reach.");
            var escape=owner.Escape;
            if(escape && escape.Active)
                return new("Emergency ladder",
                    $"{ClimbKey("up",ref upPath,ref upKey)} up   ·   {ClimbKey("down",ref downPath,ref downKey)} down",
                    "Keep climbing to step onto the landing.");
            if (Beat=="A5-B05" && shore && shore.ShoreCue)
            {
                if(escape && escape.CanDescend && Mathf.Abs(owner.transform.position.y-escape.Landing(true).y)<owner.Settings.standingHeight)
                    return new("Look toward the shoreline","Ladder to the pier  ·  The Drowned are retreating",
                        "Take the gallery ladder for a closer look, or follow the spiral to the pier.","ladder-down");
                if(owner.transform.position.y<owner.Settings.standingHeight)
                    return new("Look toward the shoreline","Pier  ·  The Drowned are retreating",
                        "Follow the pier lights toward the water.","Dock Trigger");
            }
            if (Beat is "A5-B01" or "A5-B05" && escape && escape.CanDescend &&
                Mathf.Abs(owner.transform.position.y-escape.Landing(true).y)<owner.Settings.standingHeight)
                return new("Take the gallery ladder",Beat=="A5-B01"?"Down to the courtyard":"Down to the pier",
                    Beat=="A5-B05" ? "Look down through the rail toward the boat to watch them return to sea. The ladder is in the gap on the left." :
                    "Open the balcony door. Face out at the gap on the left and climb down.","ladder-down");
            if(Beat=="A5-B02" && AtLadderBase && (!finale || !finale.Breaching)) return ToCrank;
            // The watch can finish inside cover before the scene handoff.
            // Do not send the player back to a completed station.
            if(storm && owner.gameObject.scene.name=="Act3" && (storm.Completed || Done("A3-B09")))
                return new("Watch complete","Storm easing","The beacon held. Wait for the storm to pass.");
            if(finale && finale.Breaching)
                return new("Crank now",finale.BreachWarning,"The dark lets them through. Restore the beam upstairs to stop the breach.","Crank Station");
            if(GateInterception.AwaitingExit)
                return GateInterception.Defending ? new("Stay behind Crane","Tower entrance","He is holding the way out.")
                    : new("Follow Crane to the courtyard","Tower front door","Take the spiral down and step through the front door. Crane is guarding the entrance.","tower-front-door");
            if (!preview && Beat!=null && stalker && stalker.isActiveAndEnabled && !stalker.PostRevealMode)
            {
                var state=stalker.CurrentState;
                var spot=health ? health.CurrentSpot : null;
                if (owner.IsHidden && spot)
                {
                    if(spot.EntrySeen && spot.CloseBreathing)
                        return new("He saw you enter","Leave cover and run","Turn a corner before hiding again.");
                    if(storm && storm.DarknessPassed && !storm.Counting && (spot.BeingChecked || spot.CloseBreathing || Danger || spot.Approaching))
                        return new("Stay hidden","Low power  ·  Progress retained","Resume at the dynamo when the footsteps fade.");
                    if(spot.BeingChecked || spot.CloseBreathing || Danger || spot.Approaching)
                        return new("Stay hidden",spot.BeingChecked ? "Hold still" : "Wait for the steps to fade",
                            "Listen through the slats. Keep still until he moves away.");
                    if(storm && owner.gameObject.scene.name=="Act3" && storm.DarknessPassed && !spot.EntrySeen &&
                       dynamo && Mathf.Abs(dynamo.transform.position.y-owner.transform.position.y)<2.5f &&
                       (stalker.transform.position-owner.transform.position).sqrMagnitude>49)
                        return new("Return to the dynamo",storm.Counting ? "Clear  ·  Leave cover and crank" : $"Restore charge to {storm.MinimumCharge}%  ·  Progress retained",
                            "Leave cover and resume cranking. Your watch progress is saved.", "Crank Station");
                    if(storm && owner.gameObject.scene.name=="Act3" && storm.DarknessPassed)
                        return new("Stay hidden", "Wait for the steps to fade", "Leave when the way to the crank is clear.");
                    // The mandatory listening and knock sequence owns the locker until it resolves.
                    if(Beat is not ("A2-B05" or "A2-B06" or "A2-B07") &&
                       !spot.AfterKnocks && (!knocks || !knocks.IsKnocking))
                        return new("Leave cover when ready","Listen before stepping out","Resume your search once the way is clear.");
                }
                else if(stalker.Staggered)
                    return new("Back away while he reels","Find cover","Break sight before he recovers. Save your stamina.","near-cover");
                else if(state==StalkerAI.StalkerState.Climb && storm && storm.DarknessPassed && !storm.Completed && dynamo &&
                    Mathf.Abs(dynamo.transform.position.y-owner.transform.position.y)<2.5f &&
                    owner.transform.position.y-stalker.transform.position.y>climbWarning)
                    // Sending the player to cover at the first footfall left no time to charge the lamp at all.
                    return new("Charge the lamp, then hide","Crane is on the stairs",
                        "He needs time on the stairs. Crank until the steps are close, then take cover.","Crank Station");
                else if(state==StalkerAI.StalkerState.Climb)
                    return new("Hide before Crane arrives","Break sight  ·  Find cover","Use cover before he reaches the landing. Resume cranking when the stairs are clear.","near-cover");
                // One steady line for the whole chase. It used to change with his every step.
                else if(Danger || Time.time<fearUntil)
                {
                    if(Danger)fearUntil=Time.time+FearHolds;
                    return new("Get away from Crane",$"Break his sight, then hide   ·   {Controls.Label("Shove","Right mouse")} shoves him",
                        "Put a corner between you before you use a hiding place. Step sideways when he raises his arm.","near-cover");
                }
                else if(state is StalkerAI.StalkerState.Investigate or StalkerAI.StalkerState.Search &&
                    (stalker.transform.position-owner.transform.position).sqrMagnitude<(wary ? 121 : 49) &&
                    Mathf.Abs(stalker.transform.position.y-owner.transform.position.y)<2.5f)
                {
                    wary=true;
                    return new("Stay quiet","Footsteps nearby","Move slowly and keep out of sight.");
                }
                wary=false;
            }
            if (Beat is string id && id.StartsWith("A2-", System.StringComparison.Ordinal)) return NightWatch(id);
            return Beat switch
            {
                "A1-B01" => new("Listen to the boatman","Ferry","Listen for the rule that keeps the island safe after dark."),
                "A1-B02" => new("Step onto the dock","Pier","Follow the planks toward the island.","Dock Trigger"),
                "A1-B03" => new("Open the tower door","Stone tower · facing the pier","Follow the pier to the round tower. Use the door below the spiral stairs.","tower-front-door"),
                "A1-B04" => new("Inspect the warm meal","Keeper’s house","Enter the house beside the tower and check the table.","Hot Meal"),
                "A1-B05" => new("Answer the radio","Keeper’s house","Check the desk beside the dining area.","Radio"),
                "A1-B06" => FirstLight(),
                "A3-B01" or "A3-B02" or "A3-B03" or "A3-B04" or "A3-B09" => StormCourse(Beat),
                "A5-B02" when owner.Stamina && owner.Stamina.Normalized<.2f =>
                    new("Ease off the crank","Lantern room","Catch your breath. Resume before the light fails.","Crank Station"),
                "A4-B01" => new("Read the Marguerite page","Keeper’s room · ground floor","Descend the tower. Search the window bench in the keeper’s house.","marguerite-wreck"),
                "A4-B02" => new("Read the lighthouse page","Storeroom · ground floor","Check the floor in the storeroom for the page about the beam.","lighthouse-leash"),
                "A4-B03" => Transmission(),
                "A4-B04" => new("Read the harbor ledger","Hidden room","Look for Daniel’s name in the ledger beside the tape deck.","Harbor board ledger"),
                "A4-B05" => Quarters(),
                "A4-B06" => new("Read Crane’s final entry","Crane’s room","Check the last diary entry in the room.","Crane's final entry"),
                "A5-B01" or "A5-B05" when owner.transform.position.y > owner.Settings.standingHeight ||
                    (mainDoor && !mainDoor.IsOpen && owner.transform.position.z > mainDoor.transform.position.z) =>
                    new(Beat == "A5-B01" ? "Descend to the courtyard" : "Take the spiral down to the pier",
                        "Tower entrance","Leave through the tower front door. Avoid the side gate.","tower-front-door"),
                "A5-B01" => new("Enter the flooded courtyard","Courtyard","Walk into the open yard between the tower and pier.","Courtyard Trigger"),
                "A5-B02" when mainDoor && !mainDoor.IsOpen &&
                    owner.transform.position.y <= owner.Settings.standingHeight &&
                    owner.transform.position.z < mainDoor.transform.position.z =>
                    new("Return through the tower door","Courtyard · front entrance","Go inside and climb the spiral to the crank beside the lamp.","tower-front-door"),
                "A5-B02" when finale && !finale.HoldingLight =>
                    new("Restore the beam","Lantern room · timer paused","Use the crank upstairs. The hold resumes as soon as the beam is steady.","Crank Station"),
                "A5-B02" => new("Keep the light steady","Lantern room · hand crank","Crank in short bursts. Only time with a steady light counts.","Crank Station"),
                "A5-B04" when KeeperChoice.Choosing => new("Choose where the light goes","Lantern room","Look at Crane down in the yard, or at the balcony door. Keep looking for five seconds. The dark side pays for it."),
                "A5-B04" when KeeperChoice.CraneGone => new("Keep the beam steady until dawn","Lantern room","The door is holding. Nobody is drawing them away now, so keep the light up.","Crank Station"),
                "A5-B04" when KeeperChoice.Result == KeeperChoice.Fate.CraneLives => new("Keep the beam steady until dawn","Lantern room","They have the stairs. Shove off whatever reaches you and go back to the crank.","Crank Station"),
                "A5-B03" or "A5-B04" => new("Keep the beam steady until dawn","Lantern room","Crane is covering you. Keep the light steady while he draws them away.","Crank Station"),
                "A5-B05" => new("Return to the pier","Dock","Descend through the yard and follow the pier.","Dock Trigger"),
                "A5-B06" => new("Board the morning boat","Pier","Approach the boat at the end of the pier.","boat"),
                _ => default
            };
        }
    }
}
