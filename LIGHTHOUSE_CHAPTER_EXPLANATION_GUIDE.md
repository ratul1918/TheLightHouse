# The LightHouse | Project Show chapter guide

This guide contains ending spoilers. Keep it with the presenter during a blind playtest.

## How to read the watch

The large line gives the current action. The smaller line names the destination. The chart triangle shows Daniel, the diamond shows a route point and a vertical arrow indicates a different floor. Distance is to the route point, so it can increase when a corner is reached. The compact map heading identifies the current area. Follow the prompt on the object for the assigned interaction key. Use the displayed hint binding again for more detail or open the Watch log and choose **Task hint**. **Evidence** reopens collected documents. **Items** handles equipment.

## I · First light

Daniel has come to replace a silent keeper. Look around on the ferry, walk up the pier and open the tower. Visit the adjoining house, inspect the meal and answer the desk radio. The warm meal makes the silence suspicious.

Climb the spiral. Take out the burnt cartridge, use the spare from the panel and complete **Circuit Runner**. The circuit can make a spark, but the burner still needs fuel. Leave through the tower front door and cross the yard to the wooden boat shed. Use the left door, take the can and return to the lamp. Connect and seal the pipes in **Fuel Flow**. Once the fuel is in the tank, close the device and ignite the lamp itself. The beam and the night watch confirm success.

The FusePanel, LanternInteract and LampController components own those three changes. First ignition advances the story. Finishing either puzzle alone cannot do that.

## II · Night watch

Use the falling reserve to prepare. Descend, find the locker by the generator and check the route through the west gate to the house. When the humming begins, follow it down the cellar stairs. Shine the torch along the wet trail and aim down at the last mark. For spare fuel, inspect the cabinet tag and use **Mechanical Labyrinth**. The lock gives access. Pick up the can separately. Skip the detour under pursuit.

Walk back toward the tower. Movement can draw the hunter. Once heard, break sight, crouch and use cover. At the east lookout face the figures at eye level. When one registers, turn inland and hide. Let the knocks finish and stay hidden through the quiet interval. The front door is a threat here.

WetFootprints, StalkerAI, DrownedManager and DoorKnocker own the sequence. The noise indicator reports acoustic activity. A loud bar alone does not prove that the enemy heard Daniel.

## III · The storm

The failed generator puts the beam at risk. **Gear Factory** downstairs is optional. A successful test confirms the drive is flooded. Use the emergency dynamo beside the lamp at the top of the tower.

Start **Power Rush**. Match an arrow at the brass line or hold the displayed interaction key or Assist. After one effective stroke, release, exit and face the stairs. Let charge fall below 35% until the Drowned advance. Then work in bursts to hold at least 35% charge for 90 seconds in total. Break sight and hide when Crane climbs. Time already earned survives a dip.

StormEndCondition tracks healthy seconds separately from charge. The advance is required. Allowing the courtyard to fill is an optional danger branch.

## IV · The keeper’s trail

Look for the Marguerite page at the window bench in the keeper’s house and the warning in the ground-floor storeroom. The first explains the wreck. The second explains the beam. Use **Signal Escape** on the house radio to trace Marta. Inspect the cellar shelves, reconstruct the recording in **Lost Memories**, play it through and press Stop. Read the nearby ledger.

Leave the house, cross to the shed and take the room key. Enter the tower from the front, climb to the first landing and use the lock. Inspect the photograph before reading the last entry. The photograph lets Daniel recognize his father. The diary explains Crane’s choice.

LogbookJournal and WatchLog track discovered evidence. RadioSignalTracker, RecordedTransmitter, FamilyPhoto and the story director commit the actual discoveries.

## V · Until dawn

Descend through the front door into the flooded courtyard. Return upstairs and power the beacon. Keep the light healthy for 75 accumulated seconds. When Crane draws the figures away, keep the beam alive until first light. There is no kill quota.

Return to the pier after dawn. Walk into the farewell, wait for the boarding prompt, then leave on the ferry. Finish the ledger and credits to return to the menu.

FinaleDirector tracks the hold. DawnController tracks first light separately. DrownedManager controls withdrawal. ShorelineEnding and BoatEnding own the farewell and departure. RunTracker handles eligible connected results. Offline chapter reports stay local.
