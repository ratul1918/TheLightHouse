# The LightHouse Thomas Crane supernatural encounter

## Campaign activation update

Production now enables the approved Act 3 darkness milestone, A3-B04. The generator-failure checkpoint retains normal Crane. The darkness checkpoint and later acts reconstruct the supernatural form from the committed story flag. The photograph continues to own Crane’s protective behavior, and the farewell retains the supernatural appearance. The remainder of this report describes the earlier preview and its evidence. [Campaign activation report](LIGHTHOUSE_SUPERNATURAL_CAMPAIGN_ACTIVATION_REPORT.md)

## Preview production baseline

The production scenes already bind the normal and supernatural Humanoid prefabs to one Crane actor. Act 1 leaves its source actor dormant. Act 2 uses the normal form and the existing footprint activation. The two appearances share navigation, locomotion, acoustic investigation, attack and stagger cues, damage, catch, story and saves. The alternate mesh uses the existing 17,450 and 8,799 triangle LODs and the same clip library. The inactive visual GameObject and its Animator are disabled. The rig stays in place and the existing NavMeshAgent owns movement.

In the preview phase, the proposed Act 3 reveal was the post-generator darkness milestone A3-B04. The production profile defaulted off pending timing approval. The preview changes presentation alone. It preserves Act 4 protection and the Act 5 intervention, dawn, lullaby, kneel and sinking sequence. The profile carries the chosen presentation across Acts 3–5 from the committed story snapshot when opted in. Earlier saves restore normal form. This phase introduces no story beat, changed combat rules or new actor.

## Implemented presentation

- The opted-in live cue starts the existing positional broken lullaby once, applies the brief localized mist, and swaps the visuals on the same root. Default mist is 12 particles. Reduced flashing caps mist at four and suppresses the eye flare. There is no runtime light or camera added by the reveal.
- The presentation transfers the current Animator state, speed and normalized position. It evaluates the retained pose once before restoring normal Animator culling and preserves the accepted hit, catch or farewell cue. It clamps non-looping clips to avoid transferring an out-of-range phase. Both rigs reuse the existing footsteps, turn/navigation, search, stagger and farewell clips.
- Crane's existing spatial system selects the normal or processed breath by visible form. It stops the outgoing loop before requesting the incoming loop. The reveal uses the existing hum, and the father-and-son and farewell audio keep their authored routing. Direct checkpoint restoration clears staged visual effects and plays no reveal cue.
- Rig weights, coat topology and source animation clips were reused. Sustained foot contact, extreme coat folds, wrists and close-up kneel deformation still need an animation review on target.

## Gameplay checks

The focused Play Mode fixture checks dormant Act 1, Act 3's real generator failure, the disabled release setting, a staged A3-B04 preview, both forms on a single actor, accessibility, audio selection, heavy stagger and timed recovery. A live balcony probe starts beside the closed, unlocked door and places a sound on the other side. The normal AI opens the door and traverses it on the baked route with its regular door handling enabled. This probe begins at the landing. Continuous pursuit coverage from the generator through storage and the lower stairs remains open. The Act 4 probe stages the alternate form and an active hunt. The photograph ends the hunt. The existing contact path cannot trigger a hostile catch afterward. Act 5 stages the intervention and first-light cues and uses the actual protective navigation, Drowned lure and shoreline trigger.

Defensive mechanics retain the existing axe pickup/equip, stamina, hit ownership and retreat behavior. The encounter fixture tests the accepted heavy hit and form continuity through its recovery. Normal input fixtures cover equipment, storm and finale interactions. The current campaign regression covers the existing intervention, fourteen Drowned, retreat and ending. At the end of the preview phase the supernatural form still required production approval. Full input-driven supernatural traversal from the storm to the credits, exhaustive hit/block/shove and deformation sampling, and a continuous unstaged run through every pursuit room remain open.

## Regression and performance status

| Check | Result |
| --- | --- |
| Scripted campaign | 34 story beats, 29 objectives, six transition checks, death/Retry and credits passed. |
| Movement, interior routes and saves | 51 movement and AI assertions and 25 interior route checks passed. Save hardening passed. |
| Weather | 44 checks passed, including generator blackout, rain shelter, thunder masking, dawn, retreat and ferry boarding. |
| Focused Crane preview and regeneration | 32 checks passed on the rebuilt scenes. They cover default-off behavior, one Animator, routed breath, stagger, committed scene-entry restore, the live balcony route, photo protection, the protective lure, kneeling, sinking, actor retirement, and all fourteen Drowned returning at dawn. The full scene builder completed with no C# errors. |
| Input-driven gameplay | The broad run passed 12 of 13 cases, including the investigation through credits. The short Act 5 hold recharge assertion failed once during the concurrent build. The isolated rerun passed. The long input-driven finale also reached dawn and credits. |
| Backend | Six Spring Boot tests passed for the existing REST, WebSocket, storm and cloud-save slices. Unity exercised offline fallback without embedded demo login data. |
| Performance | A reveal uses one active Animator, one skinned LOD per view, a short mist burst and two small emission property blocks. The hidden F4 overlay skips its periodic scene light scan. The staged M3 Editor probe recorded 37.20 ms P95 in Act 3 and 20.97 ms in Act 5. Standalone metrics remain open. |

## Gameplay camera evidence

The same actor and first-person camera were staged in the Act 3 courtyard. A QA-only fill light isolates the change in model and eye presentation. [Normal form](docs/reference-previews/crane-encounter/01-act3-normal.png) · [Supernatural form](docs/reference-previews/crane-encounter/02-act3-supernatural.png)

## Manual verification

1. Open an isolated copy with the project-pinned Unity version. Go to Act 3 and use **Preview Boss Form** and **Preview Normal Form** on the existing Stalker’s CraneForms component.
2. To test the proposed live staging, enable the shared Crane Form Settings only in that copy, wait for the real generator failure and progress to the existing darkness cue. Verify one hum, one active visual and no eye flare when reduced flashing is on. Retry at the generator-failure checkpoint and then test Continue after a committed reveal.
3. Check the alternate form during axe stagger, through the unlocked balcony door, after the photograph, and during the protective lure and farewell. Keep the navigation/AI actor, inventory and beacon bound to their existing owners.

## Modified files

- Encounter presentation uses CraneForms, CraneFormSettings, CraneAnimation, the shared form settings asset, and the existing StalkerAI and SpatialAudio bindings.
- The new CraneEncounterValidation fixture exercises the two forms in the production scenes. Captures use the first-person camera with a controlled comparison light in the QA process.
- Desktop build entry points, quality preset mapping, networking bootstrap and optional launcher configuration, package dependencies, and release and gameplay contracts were updated. [Desktop build and profiler requirements](LIGHTHOUSE_CROSS_PLATFORM_60FPS_REQUIREMENTS.md)

Local Unity evidence logs are /tmp/lh-crane-regression.log, /tmp/lh-crane-weather.log, /tmp/lh-crane-minigames.log, /tmp/lh-crane-finale-dynamo-retest.log, /tmp/lh-crane-rebuild.log and /tmp/lh-crane-farewell-retest.log. Backend test output is /tmp/lh-crane-server-tests.log.
