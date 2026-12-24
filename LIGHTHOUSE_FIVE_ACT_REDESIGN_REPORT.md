# Five-act gameplay redesign

[Audit and baseline](LIGHTHOUSE_COMPLETE_GAMEPLAY_LOGIC_AUDIT.md) · [Service matrix](LIGHTHOUSE_MINIGAME_LOGIC_MATRIX.md) · [Acceptance](LIGHTHOUSE_FINAL_CAMPAIGN_ACCEPTANCE_REPORT.md) · [Story contract](docs/story-beats.md)

## I — First Light

Crane has gone silent. The meal and radio make the tower feel recently occupied. Follow the pier to the entrance, inspect the table and answer the radio. At the lantern, take the spare, remove burnt C, fit the spare and verify the three live contacts. The shed can supplies fuel. The valve meters actual litres. Close the instrument and use the burner to ignite. A short loses an attempt and an open line prevents pouring. Neither can light the lamp.

WatchCourse reads the actual circuit, inventory and lamp. The panel retains identity through DeviceSession and LanternInteract. The course now describes the physical sequence. The order of the meal, call and first ignition remains with StoryDirector.

## II — Night Watch

The fuel supply will not last. Find the locker and west gate on the descent, enter the keeper’s house and check the cellar handle. This starts the reserve investigation even if there is still fuel above the low mark. A player who stays upstairs still receives the automatic warning. The hum and last wet print lead into the stalking encounter. Read the tag only if searching for supplies. A wrong combination holds the shackle. Take the can separately. Turn inland after observing the shallows, seek cover and stay quiet through the knocks.

The Act II handle sends reserve-inspection. Only an active night lamp can convert it to the existing one-shot reserve request. The new checkpoint recorded 46.77 L and an open cellar door at A2-B01. No fuel was removed to invent scarcity. Actual time until the Drowned advance still depends on fuel, observation and sight lines. This is a remaining pacing risk.

## III — The Storm

The electric lights flicker out. Testing the stalled engine is optional and risky. A meshed drive reveals the flooded starter. A loud restart attracts attention. Use cover or the existing defensive axe, then take the spiral to the dynamo. Make the first turn, step away and allow the canonical darkness cue. Restore at least 35% charge and earn 90 healthy seconds in total. Release the handle between bursts. Exit the panel to take cover when Crane climbs. The recording includes a real catch, Retry, the upper cabinet and the storm ending.

The storm clock belongs to StormEndCondition. CrankStation owns actual rotation, fatigue, sound and energy. The interface shows saved charge separately from new work. Story manual accuracy counts deliberate input only. Existing voice, transformation cues, enemy routes and accessibility settings were retained.

## IV — The Keeper’s Trail

Read the wreck account by the window and the beam entry in the storeroom. Use the radio desk to locate a carrier. Static means the dial needs correction. A stable signal points to the cellar. Search behind the shelving, reconstruct the reel and confirm the played line. The ledger supplies the reason Daniel was selected. The shed key opens the first landing room. The photograph changes what Daniel understands about Crane. Read the final entry.

The radio and archive are distinct. RadioSignalTracker persists the carrier. RecordedTransmitter checks access, suppresses premature speech and commits only after playback confirmation. The existing photograph, memory actor, A4-B05 protection switch and final entry were preserved. No new faces or speech were generated.

## V — Until Dawn

Entering the flooded yard starts the last watch. Return to the lantern. Only a working light earns the 75-second hold. Crane’s intervention draws the figures away. Keep power through first light, then descend to the pier. Watch the farewell and board the ferry. Close the final ledger to reach credits. A blackout pauses protected progress and leaves the doorway vulnerable.

FinaleDirector and DawnController retain separate timers. Restore distinguishes flood, hold, intervention, dawn and escape. A3-B09 and A5-B04 close the occupied crank. The existing atmosphere transition, shoreline passages, Crane’s walk and final departure remain in use.

## Shared systems and limits

CourseRoute retains the next turn for the marker and measures the full corner chain for distance. The chart shows up or down and the destination layer when elevations differ. Closed doors and incomplete paths can still suppress a marker. No scene or landmark art was replaced. Physical landing signage remains open.

PlayerHealthState cancels an in-progress device as interrupted on damage. Existing hiding poses, physical camera limits, stamina, injury recovery, noise masking and AI hearing were preserved. NoiseManager derives the heard event from gameplay emitters. StealthMeter uses that sound and only reports detection on NoiseRegistered. No new hearing radius or damage tuning was introduced.

The Coastguard hint library follows the new controls. Competitive games retain the race variants and the same seven IDs. Test results belong to the acceptance report. A successful automated route does not establish first-time comprehension or animation quality.
