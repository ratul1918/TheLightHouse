# Phase 7B manual playtest checklist

1. Open a disposable copy of the project in Unity **6000.6.6f1**. Under **Edit → Project Settings → Player**, give the copy a unique Product Name before entering Play Mode. Use a second unused name for a separate attempt without deaths.
2. Open `Assets/_Project/Scenes/MainMenu.unity` from the Project window. Set the Game view to 1920 × 1080 and click **Play**. Start **New Game** from the title. Use the on-screen prompts or check the current bindings in Settings. Start the first pass without a route guide.
3. Record the revision, profile, elapsed time, deaths, retries, checkpoint IDs and any unclear objective. On a failure, save a screenshot or short recording and describe the last input, location, prompt and outcome. Use the normal **Retry** button if caught.

| Check | Expected result | Pass / Fail |
| --- | --- | --- |
| Ferry, dock and first objective | The Boatman's warning is intelligible. The camera returns control and the objective leads to the cottage, radio, fuse C, fuel and first light without an external guide. | ___ |
| Act 2 staging and hiding fairness | Find the reserve clue, the shanty and the prints. Identify a reachable hide on the current floor. Hear Crane and the knock, lose pursuit, hold breath when needed and advance after the knocking ends. Record the route, any catch and whether the last actionable prompt was clear. | ___ |
| Act 3 difficulty | The failed generator directs attention to the dynamo. Tap and accessible hold are readable. A3-B04 changes Crane at the authored moment. The healthy-beacon hold lasts 90 seconds of healthy time, with understandable pressure and recovery opportunities. | ___ |
| Defensive input | Equip the carried axe with the configured slot. Tap left mouse for light, hold and release for heavy, hold right mouse to block and press the configured shove key. Check both forms during pursuit, the effect of cover, stamina and durability, stagger recovery and a route out. | ___ |
| Physical interactions and hands | Flashlight and axe grips contact the handles. Fuse removal and insertion, switch use, padlock wheels, radio, tape, key, photo, diary and ledger have stable wrists, readable fingers, coat clearance and a clean return to neutral. | ___ |
| Act 4 investigation | The radio tuning, shelf, tape, ledger, key, photograph and diary make sense in order. The photograph reveal lands and control returns. A repeated page appears once in the journal. | ___ |
| Act 5 and finale | Fourteen Drowned remain in the encounter. A5-B04 follows the 75 healthy seconds. Protective movement, kneel, sinking and departure read clearly. The ferry leads to the ledger, credits and the Main Menu. The final entry visibly crosses out Daniel and shows the next keeper. | ___ |
| Characters and contact | Watch both forms cross stairs, attack, stagger and recover. Look for toe sliding, coat or sleeve clipping, collapsed wrists, Boatman seat/hand contact and Crane or Drowned intersecting the water during motion. | ___ |
| Atmosphere and audio | On headphones and speakers, judge intelligibility, direction, sharp peaks, repetition and subtitle timing at arrival, pursuit, storm, tape, reveal, farewell and credits. Record the device and listening level. | ___ |
| Input, checkpoints and display | Pause, resume, inventory, reading, skip, Retry and Continue restore controls and camera. On a separate test profile, apply a display change and let rollback expire. Repeat with Keep and verify persistence after a reload. | ___ |
| Overall experience | Note the most confusing objective, the strongest horror moment, any pacing break and whether Crane's farewell was understandable and emotionally effective. | ___ |

Use the [campaign test matrix](FULL_CAMPAIGN_TEST_MATRIX.md) for regression coverage and the [hand review](FIRST_PERSON_HAND_POSTURE.md) for existing visual evidence. The previously verified Act 4 service outage can be reproduced with the [backend runbook](../backend/ACADEMIC_DEMO_RUNBOOK.md).


## Phase 7C visual follow-up

- Approach the Act 2 axe standing and crouched. Check for an unobstructed prompt and visible contact at the handle. Pause during the reach and after contact. Repeat Interact and check inventory after Continue and Retry.
- Swap F and 2 in both directions and toggle equipment from Inventory. Check right-palm wrap during a light swing, heavy swing, guard and shove. Check the previous equipment state after the fuse panel, radio and diary.
- Review the Boatman’s seated contact and authored gestures at arrival and departure. Review Crane’s foot plants and coat during starts, turns, both gait speeds and both forms. Watch Drowned advance, hold when observed, retreat and submerge.
- Enter the dock through ordinary gameplay after first light. Check the kneel meets actual geometry, the body disappears beneath the visible sea and your first-person camera remains above the surface. Continue through the morning ferry, final ledger and credits.

## Final human review

1. Use a disposable project copy with **Company Name DefaultCompany** and **Product Name The LightHouse Final Human Review QA**. Use a different unused product name for the unassisted first-time playtest. Stay offline so the playtest uses local saves.
2. Open the Main Menu scene and start Play Mode. For a first-time run, choose **New Game**. Record actual human time, deaths, retries, prompts and navigation confusion separately from the automation log.
3. For repeat views on the same Mac, stop Play Mode and quit the disposable editor. From the project root, run `sh docs/reference-previews/final-human-acceptance/12-campaign/checkpoint.sh` to list earned checkpoints. Pass one listed ID as the sole argument to restore it in the dedicated review profile, then reopen Unity and choose **Continue**. The helper backs up the existing review save. Checkpoint snapshots remain with the local Unity profile.
4. Use these anchors when present. `A1-B05` covers lamp service, `A2-B02` covers the cellar and pursuit, `A3-B02` starts the storm sequence and `A3-B04` restores the supernatural encounter. `A4-B03` covers the ledger and key, `A4-B05` restores the journal image and diary, and `A5-B04` opens the dock path. Click Continue after choosing any snapshot. If a checkpoint is unavailable, use the nearest earlier earned checkpoint or play to the objective.
5. Record the location, last input, timestamp, observed problem and severity. Where reachable, replay with the normal first-person camera and lighting. Judge audio on headphones and speakers and note listening device and level.
6. Open the [local review gallery](../reference-previews/final-human-acceptance/index.html). Use **Pass**, **Needs correction**, **Not reviewed** or **Approved with minor limitation**, then export the review JSON. Keep playtest observations separate from visual and audio decisions. An automated pass and an empty notes field leave human approval pending.
