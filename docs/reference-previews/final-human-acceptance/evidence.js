const evidence = [
  {
    "id": "01-first-person-hands",
    "title": "First-person hands",
    "rows": [
      {
        "id": "hands-motion",
        "title": "Empty hands, walk and sprint",
        "inspect": "Watch hand visibility, swing, camera obstruction, sleeves and transitions at both speeds.",
        "source": "Unity production gameplay camera",
        "media": [
          {
            "label": "Empty hands, walk and sprint",
            "path": "01-first-person-hands/idle-walk-sprint-and-torch.mp4"
          },
          {
            "label": "Earlier neutral frame",
            "path": "../daniel-fpv/act2-empty.png"
          }
        ],
        "limit": "The Unity sample measures walk and sprint at 4 and 7 m/s. Dynamic finger and sleeve sign-off stays open.",
        "test": "01-first-person-hands/input-trace.txt",
        "kind": "visual"
      },
      {
        "id": "hands-torch",
        "title": "Pocket torch",
        "inspect": "Draw, switch the beam, then stow. Check palm socket, thumb reach, sleight of hand and return to empty hands.",
        "source": "Unity staged gameplay input",
        "media": [
          {
            "label": "Pocket torch",
            "path": "../phase7c-interaction-polish/axe/flashlight-draw.mp4"
          },
          {
            "label": "Torch stow",
            "path": "../phase7c-interaction-polish/axe/flashlight-pocket.mp4"
          }
        ],
        "limit": "Uses the carried pocket torch flow. Running grip and beam timing need live review.",
        "test": "../phase7c-interaction-polish/campaign-regression/physical-minigames.txt",
        "kind": "visual"
      }
    ]
  },
  {
    "id": "02-axe-and-combat",
    "title": "Axe and combat",
    "rows": [
      {
        "id": "axe-pickup",
        "title": "Axe pickup",
        "inspect": "Watch the world axe stay visible until contact, then follow the returning left hand.",
        "source": "Unity Player Camera in staged input fixtures",
        "media": [
          {
            "label": "Before pickup",
            "path": "../phase7c-interaction-polish/axe/before-pickup.mp4"
          },
          {
            "label": "After pickup",
            "path": "../phase7c-interaction-polish/axe/after-pickup.mp4"
          }
        ],
        "limit": "Takes sample the normal game view. Final judgement includes live combat.",
        "test": "../phase7c-interaction-polish/axe/targeted-pickup-regression.txt",
        "kind": "visual"
      },
      {
        "id": "axe-transition",
        "title": "Draw, holster and equipment swap",
        "inspect": "Look for jumps at the palm socket, handoff from the torch, sleeve clipping and recovery.",
        "source": "Unity Player Camera in staged input fixtures",
        "media": [
          {
            "label": "Draw, holster and equipment swap",
            "path": "../phase7c-interaction-polish/axe/axe-draw.mp4"
          },
          {
            "label": "Holster",
            "path": "../phase7c-interaction-polish/axe/axe-pocket.mp4"
          }
        ],
        "limit": "Takes sample the normal game view. Final judgement includes live combat.",
        "test": "../phase7c-interaction-polish/campaign-regression/raw-combat.txt",
        "kind": "visual"
      },
      {
        "id": "axe-light",
        "title": "Light attack and recovery",
        "inspect": "Watch wrist alignment, strike follow-through and return to ready in both forms.",
        "source": "Unity Player Camera in staged input fixtures",
        "media": [
          {
            "label": "Light attack and recovery",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/crane-raw-light.mp4"
          }
        ],
        "limit": "Takes sample the normal game view. Final judgement includes live combat.",
        "test": "../phase7c-interaction-polish/campaign-regression/raw-combat.txt",
        "kind": "visual"
      },
      {
        "id": "axe-heavy",
        "title": "Heavy attack",
        "inspect": "Watch the hands remain on the shaft through the wind-up, swing and recovery.",
        "source": "Unity Player Camera in staged input fixtures",
        "media": [
          {
            "label": "Normal form",
            "path": "02-axe-and-combat/heavy-normal.mp4"
          },
          {
            "label": "Supernatural form",
            "path": "02-axe-and-combat/heavy-supernatural.mp4"
          }
        ],
        "limit": "Takes show an impact and sample recovery. A human pass still needs full-body and fine grip review.",
        "test": "02-axe-and-combat/heavy-regression.txt",
        "kind": "visual"
      },
      {
        "id": "axe-block",
        "title": "Guard and stagger",
        "inspect": "Watch both hands and Crane’s response at contact and after release.",
        "source": "Unity Player Camera in staged input fixtures",
        "media": [
          {
            "label": "Guard and stagger",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/crane-raw-block.mp4"
          }
        ],
        "limit": "Takes sample the normal game view. Final judgement includes live combat.",
        "test": "../phase7c-interaction-polish/campaign-regression/raw-combat.txt",
        "kind": "visual"
      },
      {
        "id": "axe-shove",
        "title": "Shove",
        "inspect": "Check palm presentation, sleeve clearance and rapid recovery when Crane retreats.",
        "source": "Unity Player Camera in staged input fixtures",
        "media": [
          {
            "label": "Shove",
            "path": "../phase7c-interaction-polish/axe/shove-motion.mp4"
          }
        ],
        "limit": "Takes sample the normal game view. Final judgement includes live combat.",
        "test": "../phase7c-interaction-polish/campaign-regression/raw-combat.txt",
        "kind": "visual"
      }
    ]
  },
  {
    "id": "03-physical-interactions",
    "title": "Physical interactions",
    "rows": [
      {
        "id": "prop-door",
        "title": "Tower door",
        "inspect": "Track the hand against the real handle, then the door swing and release.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Tower door",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/tower-door.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-cabinet",
        "title": "Cabinet and hiding",
        "inspect": "Review the approach, entering the cabinet, breath UI, leaving and recovered movement.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Cabinet and hiding",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/lantern-cabinet.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-latch",
        "title": "Fuse box latch",
        "inspect": "Look for thumb placement against the opening latch.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Fuse box latch",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/fuse-box-latch-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-fuse-out",
        "title": "Burned fuse removal",
        "inspect": "Track the pinch and cartridge travel.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Burned fuse removal",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/select-fuse-c-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-fuse-in",
        "title": "Replacement fuse insertion",
        "inspect": "Check cartridge orientation, fingertip spacing and release.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Replacement fuse insertion",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/select-fuse-c-2.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-fuse-spare",
        "title": "Spare fuse pickup",
        "inspect": "Check simple contextual pickup and return.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Spare fuse pickup",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/spare-cartridge-holder-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-circuit",
        "title": "Electrical switch",
        "inspect": "Check the hand follows the actual lever and the task feedback belongs to the panel.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Electrical switch",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/set-switch-a-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-fuel-pickup",
        "title": "Fuel can pickup",
        "inspect": "Check weight, handle contact and recovery.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Fuel can pickup",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/fuel-pickup-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-fuel-pour",
        "title": "Fuel pouring",
        "inspect": "Follow support, tilt and returning to neutral.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Fuel pouring",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/fuel-pour-0.mp4"
          },
          {
            "label": "Cap preparation",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/fuel-cap-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-beacon",
        "title": "Beacon activation",
        "inspect": "Check switch feedback and the actual rebound prompt.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Beacon activation",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/beacon-switch.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-padlock",
        "title": "Combination lock",
        "inspect": "Check the digits follow the selected wheel and cancel restores look.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Combination lock",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/dial-1-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-generator",
        "title": "Generator restart",
        "inspect": "Check handle reach, sound and the authored failure.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Generator restart",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/generator-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-dynamo",
        "title": "Emergency dynamo",
        "inspect": "Watch both wrists throughout travel, weather visibility and release.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Emergency dynamo",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/dynamo-1.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-radio",
        "title": "Radio tuning",
        "inspect": "Watch pinch, the tuning HUD and correct input context.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Radio tuning",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/radio-dial-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-recorder",
        "title": "Tape recorder",
        "inspect": "Watch transport control motion, caption timing and release.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Tape recorder",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/play-control-0.mp4"
          },
          {
            "label": "Stop",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/stop-control-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-key",
        "title": "Physical key and lock",
        "inspect": "Watch key insertion, wrist rotation and return.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Physical key and lock",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/key-turn-0.mp4"
          },
          {
            "label": "Key pickup",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/key-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      },
      {
        "id": "prop-page",
        "title": "Loose page",
        "inspect": "Check that the page uses the simple reading flow and normal return to movement.",
        "source": "Matched Unity Player Camera fixtures, baseline left and Phase 7C right",
        "media": [
          {
            "label": "Loose page",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/page-0.mp4"
          }
        ],
        "limit": "Capture samples the action. Evaluate cancellation, full recovery and the equipped item in Unity.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt",
        "kind": "visual"
      }
    ]
  },
  {
    "id": "04-evidence-and-photograph",
    "title": "Evidence and photograph",
    "rows": [
      {
        "id": "photo",
        "title": "Interim family photograph",
        "inspect": "Compare source, room frame/inspection and journal. Check legibility and choose a decision for the interim image only.",
        "source": "Developer attachment and Act 4 Unity Play Mode",
        "media": [
          {
            "label": "Developer-supplied source",
            "path": "04-evidence-and-photograph/developer-supplied-photo.png"
          },
          {
            "label": "Live approach to the physical frame",
            "path": "04-evidence-and-photograph/physical-frame-first-person.jpg"
          },
          {
            "label": "Live cinematic inspection",
            "path": "04-evidence-and-photograph/live-photo-inspection.mp4"
          },
          {
            "label": "Detailed inspection frame",
            "path": "../phase7c-interaction-polish/contact-and-waterline/temporary-photo-inspection.jpg"
          },
          {
            "label": "Journal after revelation",
            "path": "../phase7c-interaction-polish/contact-and-waterline/temporary-photo-journal.jpg"
          }
        ],
        "limit": "Daniel’s approved identity is pending. The physical frame and inspection share the authored 3D print.",
        "test": "../phase7c-interaction-polish/contact-and-waterline/photo-regression.txt",
        "kind": "visual"
      },
      {
        "id": "diary",
        "title": "Crane’s diary",
        "inspect": "Inspect readability, camera comfort, closing controls and equipment recovery.",
        "source": "Matched Unity reader and input fixtures",
        "media": [
          {
            "label": "Crane’s diary",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/diary-reach-0.mp4"
          },
          {
            "label": "Crane’s diary",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/diary-reading-0.mp4"
          }
        ],
        "limit": "The recorded view samples entry or reading. Cancel and reopen during a manual run.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/readers-after.txt",
        "kind": "visual"
      },
      {
        "id": "keeper-ledger",
        "title": "Keeper’s ledger",
        "inspect": "Inspect readability, camera comfort, closing controls and equipment recovery.",
        "source": "Matched Unity reader and input fixtures",
        "media": [
          {
            "label": "Keeper’s ledger",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/harbor-ledger-0.mp4"
          },
          {
            "label": "Keeper’s ledger",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/ledger-reading-0.mp4"
          }
        ],
        "limit": "The recorded view samples entry or reading. Cancel and reopen during a manual run.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/readers-after.txt",
        "kind": "visual"
      },
      {
        "id": "ferry-ledger",
        "title": "Final ferry ledger",
        "inspect": "Inspect readability, camera comfort, closing controls and equipment recovery.",
        "source": "Matched Unity reader and input fixtures",
        "media": [
          {
            "label": "Final ferry ledger",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/interactions/ferry-ledger-0.mp4"
          }
        ],
        "limit": "The recorded view samples entry or reading. Cancel and reopen during a manual run.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/interactions/readers-after.txt",
        "kind": "visual"
      }
    ]
  },
  {
    "id": "05-crane-animation",
    "title": "Crane animation",
    "rows": [
      {
        "id": "crane-normal",
        "title": "Normal gait and stairs",
        "inspect": "Watch foot plants, coat hem, shoulders, elbows, wrists, fingers and blending at changes in speed and direction.",
        "source": "Unity production rigs. Staged courtyard, staircase, protective route or raw combat fixture.",
        "media": [
          {
            "label": "Normal gait and stairs",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/crane-normal-court.mp4"
          },
          {
            "label": "Normal gait and stairs",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/crane-normal-stair.mp4"
          }
        ],
        "limit": "Stair rails can cross feet. Dedicated search, door traversal and full heavy-stagger silhouette still require direct review.",
        "test": "../phase7c-interaction-polish/contact-and-waterline/crane-regression.txt",
        "kind": "visual"
      },
      {
        "id": "crane-super",
        "title": "Supernatural gait and stairs",
        "inspect": "Watch foot plants, coat hem, shoulders, elbows, wrists, fingers and blending at changes in speed and direction.",
        "source": "Unity production rigs. Staged courtyard, staircase, protective route or raw combat fixture.",
        "media": [
          {
            "label": "Supernatural gait and stairs",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/crane-supernatural-court.mp4"
          },
          {
            "label": "Supernatural gait and stairs",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/crane-supernatural-stair.mp4"
          }
        ],
        "limit": "Stair rails can cross feet. Dedicated search, door traversal and full heavy-stagger silhouette still require direct review.",
        "test": "../phase7c-interaction-polish/contact-and-waterline/crane-regression.txt",
        "kind": "visual"
      },
      {
        "id": "crane-protect",
        "title": "Protective locomotion",
        "inspect": "Watch foot plants, coat hem, shoulders, elbows, wrists, fingers and blending at changes in speed and direction.",
        "source": "Unity production rigs. Staged courtyard, staircase, protective route or raw combat fixture.",
        "media": [
          {
            "label": "Protective locomotion",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/crane-protective.mp4"
          }
        ],
        "limit": "Stair rails can cross feet. Dedicated search, door traversal and full heavy-stagger silhouette still require direct review.",
        "test": "../phase7c-interaction-polish/contact-and-waterline/crane-regression.txt",
        "kind": "visual"
      },
      {
        "id": "crane-transitions",
        "title": "Attack, stagger and recovery",
        "inspect": "Watch foot plants, coat hem, shoulders, elbows, wrists, fingers and blending at changes in speed and direction.",
        "source": "Unity production rigs. Staged courtyard, staircase, protective route or raw combat fixture.",
        "media": [
          {
            "label": "Attack, stagger and recovery",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/crane-raw-block.mp4"
          },
          {
            "label": "Attack, stagger and recovery",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/crane-raw-light.mp4"
          },
          {
            "label": "Heavy stagger, supernatural form",
            "path": "02-axe-and-combat/heavy-supernatural.mp4"
          }
        ],
        "limit": "Stair rails can cross feet. Dedicated search, door traversal and full heavy-stagger silhouette still require direct review.",
        "test": "../phase7c-interaction-polish/contact-and-waterline/crane-regression.txt",
        "kind": "visual"
      },
      {
        "id": "crane-coat",
        "title": "Coat and skin",
        "inspect": "Check rear cloth and hand-to-coat contact through kneel, turn and departure.",
        "source": "Unity normal-camera farewell and Blender FBX round trip",
        "media": [
          {
            "label": "Legacy pass",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/farewell/cove-contact-after.mp4"
          },
          {
            "label": "Coat and hand correction",
            "path": "../phase7c-interaction-polish/contact-and-waterline/live-farewell.mp4"
          }
        ],
        "limit": "Rear hem and individual fingertip clearance remain open.",
        "test": "../phase7c-interaction-polish/contact-and-waterline/coat-roundtrip.txt",
        "kind": "visual"
      }
    ]
  },
  {
    "id": "06-boatman",
    "title": "Boatman",
    "rows": [
      {
        "id": "boatman",
        "title": "Seated contact, warning and wave",
        "inspect": "Watch hips and soles against the thwart and floorboards, lantern grip, eye line, speech and gestures. The oar is stowed.",
        "source": "Actual arrival and staged close-up takes with the production rig",
        "media": [
          {
            "label": "Normal ferry",
            "path": "../phase7-qa/dawn-ferry.mp4"
          },
          {
            "label": "SeatedIdle",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/boatman-SeatedIdle.mp4"
          },
          {
            "label": "SeatedTalking",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/boatman-SeatedTalking.mp4"
          },
          {
            "label": "Pointing",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/boatman-Pointing.mp4"
          },
          {
            "label": "Waving",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/boatman-Waving.mp4"
          }
        ],
        "limit": "Close-up takes aid diagnosis. Review the morning departure overlap and soles in the production camera.",
        "test": "../phase7c-interaction-polish/final-visual-acceptance/characters/ferry-and-drowned-trace.txt",
        "kind": "visual"
      }
    ]
  },
  {
    "id": "07-drowned",
    "title": "Drowned",
    "rows": [
      {
        "id": "drowned",
        "title": "All fourteen, observation and retreat",
        "inspect": "Watch advance on look-away, freeze on observation, resume, lure, shoreline and water contact. Compare model travel to the committed position.",
        "source": "Unity staged movement samples and the compiled crane regression",
        "media": [
          {
            "label": "Earlier stride",
            "path": "../phase7c-interaction-polish/character-motion/drowned-before.mp4"
          },
          {
            "label": "Corrected stride",
            "path": "../phase7c-interaction-polish/character-motion/drowned-after.mp4"
          },
          {
            "label": "Staged water crossing",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/characters/drowned-submersion.mp4"
          },
          {
            "label": "Live flooded courtyard",
            "path": "09-environment/act-5-motion.mp4"
          },
          {
            "label": "Live protective pursuit",
            "path": "09-environment/protective-crane.mp4"
          }
        ],
        "limit": "One staged close-up does not isolate all fourteen meshes. Review the live finale as a group.",
        "test": "../phase7c-interaction-polish/contact-and-waterline/crane-regression.txt",
        "kind": "visual"
      }
    ]
  },
  {
    "id": "08-farewell",
    "title": "Farewell",
    "rows": [
      {
        "id": "farewell",
        "title": "Kneel through submersion",
        "inspect": "Watch the planted leg, right palm, coat, rail passage, waterline, actor retirement and ferry progression.",
        "source": "Normal Continue from earned dawn checkpoint with ordinary first-person movement",
        "media": [
          {
            "label": "Earlier pass",
            "path": "../phase7c-interaction-polish/final-visual-acceptance/farewell/cove-contact-after.mp4"
          },
          {
            "label": "Current path and contact",
            "path": "../phase7c-interaction-polish/contact-and-waterline/live-farewell.mp4"
          },
          {
            "label": "Fresh campaign approach and farewell",
            "path": "09-environment/farewell-and-ferry.mp4"
          }
        ],
        "limit": "The mooring line can briefly cross the low silhouette. Hand and hem approval stays open.",
        "test": "../phase7c-interaction-polish/contact-and-waterline/live-farewell-trace.txt",
        "kind": "visual"
      }
    ]
  },
  {
    "id": "09-environment",
    "title": "Environment",
    "rows": [
      {
        "id": "environment-act1",
        "title": "Act 1 · Dawn ferry, dock and first light",
        "inspect": "Check lighting readability, materials, prop grounding, gaps, shadows, transparency, waterline and camera clipping.",
        "source": "Production environment Play Mode frames and fresh excerpts where available",
        "media": [
          {
            "label": "Fresh input run motion excerpt",
            "path": "09-environment/act-1-motion.mp4"
          },
          {
            "label": "Dock handoff",
            "path": "09-environment/dock.mp4"
          },
          {
            "label": "Act 1 · Dawn ferry, dock and first light",
            "path": "../final-environment/after/01-opening-dawn-ferry.jpg"
          },
          {
            "label": "Act 1 · Dawn ferry, dock and first light",
            "path": "../final-environment/after/04-lighthouse-exterior.jpg"
          },
          {
            "label": "Act 1 · Dawn ferry, dock and first light",
            "path": "../final-environment/after/10-lantern-room.jpg"
          }
        ],
        "limit": "Representative frames and excerpts. The full manual route covers unfilmed corridors and view angles.",
        "test": "",
        "kind": "visual"
      },
      {
        "id": "environment-act2",
        "title": "Act 2 · Sunset, interiors and hiding",
        "inspect": "Check lighting readability, materials, prop grounding, gaps, shadows, transparency, waterline and camera clipping.",
        "source": "Production environment Play Mode frames and fresh excerpts where available",
        "media": [
          {
            "label": "Fresh input run motion excerpt",
            "path": "09-environment/act-2-motion.mp4"
          },
          {
            "label": "Live knocking",
            "path": "09-environment/normal-pursuit.mp4"
          },
          {
            "label": "Act 2 · Sunset, interiors and hiding",
            "path": "../final-environment/after/06-interior-corridor.jpg"
          },
          {
            "label": "Act 2 · Sunset, interiors and hiding",
            "path": "../final-environment/after/12-reserve-fuel-storage.jpg"
          }
        ],
        "limit": "Representative frames and excerpts. The full manual route covers unfilmed corridors and view angles.",
        "test": "",
        "kind": "visual"
      },
      {
        "id": "environment-act3",
        "title": "Act 3 · Midnight storm and blackout",
        "inspect": "Check lighting readability, materials, prop grounding, gaps, shadows, transparency, waterline and camera clipping.",
        "source": "Production environment Play Mode frames and fresh excerpts where available",
        "media": [
          {
            "label": "Fresh input run motion excerpt",
            "path": "09-environment/act-3-motion.mp4"
          },
          {
            "label": "Generator failure and first crank",
            "path": "09-environment/storm-generator.mp4"
          },
          {
            "label": "Act 3 · Midnight storm and blackout",
            "path": "../final-environment/after/08-diesel-generator-bay.jpg"
          },
          {
            "label": "Act 3 · Midnight storm and blackout",
            "path": "../final-environment/after/11-window-in-peak-storm.jpg"
          },
          {
            "label": "Act 3 · Midnight storm and blackout",
            "path": "../final-environment/after/16-midnight-storm.jpg"
          }
        ],
        "limit": "Representative frames and excerpts. The full manual route covers unfilmed corridors and view angles.",
        "test": "",
        "kind": "visual"
      },
      {
        "id": "environment-act4",
        "title": "Act 4 · Investigation lighting and evidence",
        "inspect": "Check lighting readability, materials, prop grounding, gaps, shadows, transparency, waterline and camera clipping.",
        "source": "Production environment Play Mode frames and fresh excerpts where available",
        "media": [
          {
            "label": "Fresh input run motion excerpt",
            "path": "09-environment/act-4-motion.mp4"
          },
          {
            "label": "Photograph and diary",
            "path": "09-environment/photo-and-diary.mp4"
          },
          {
            "label": "Act 4 · Investigation lighting and evidence",
            "path": "../final-environment/after/13-radio-investigation.jpg"
          },
          {
            "label": "Act 4 · Investigation lighting and evidence",
            "path": "../final-environment/after/14-keeper-quarters.jpg"
          }
        ],
        "limit": "Representative frames and excerpts. The full manual route covers unfilmed corridors and view angles.",
        "test": "",
        "kind": "visual"
      },
      {
        "id": "environment-act5",
        "title": "Act 5 · Flood, sunrise and departure",
        "inspect": "Check lighting readability, materials, prop grounding, gaps, shadows, transparency, waterline and camera clipping.",
        "source": "Production environment Play Mode frames and fresh excerpts where available",
        "media": [
          {
            "label": "Fresh input run motion excerpt",
            "path": "09-environment/act-5-motion.mp4"
          },
          {
            "label": "Farewell approach and boarding",
            "path": "09-environment/farewell-and-ferry.mp4"
          },
          {
            "label": "Act 5 · Flood, sunrise and departure",
            "path": "../final-environment/after/17-flooded-courtyard.jpg"
          },
          {
            "label": "Act 5 · Flood, sunrise and departure",
            "path": "../final-environment/after/18-predawn-finale.jpg"
          },
          {
            "label": "Act 5 · Flood, sunrise and departure",
            "path": "../final-environment/after/20-sunrise-ferry-departure.jpg"
          }
        ],
        "limit": "Representative frames and excerpts. The full manual route covers unfilmed corridors and view angles.",
        "test": "",
        "kind": "visual"
      }
    ]
  },
  {
    "id": "10-ui",
    "title": "Game interfaces",
    "rows": [
      {
        "id": "ui-menu",
        "title": "Main Menu and account",
        "inspect": "Check contrast, spacing, controller or mouse focus, rebound prompts, text size and recovery.",
        "source": "Unity interface captures over the production game",
        "media": [
          {
            "label": "Main Menu and account",
            "path": "../final-ui-cinematic/title-1920x1080.jpg"
          },
          {
            "label": "Main Menu and account",
            "path": "../ui-production/04-account.png"
          }
        ],
        "limit": "Opening, interaction and cancellation need live pointer and input review.",
        "test": "../phase7c-interaction-polish/campaign-regression/ui-cinematic.txt",
        "kind": "visual"
      },
      {
        "id": "ui-load",
        "title": "Load and loading",
        "inspect": "Check contrast, spacing, controller or mouse focus, rebound prompts, text size and recovery.",
        "source": "Unity interface captures over the production game",
        "media": [
          {
            "label": "Load and loading",
            "path": "../final-ui-cinematic/load-game.jpg"
          },
          {
            "label": "Load and loading",
            "path": "../final-ui-cinematic/loading-dissolve.jpg"
          }
        ],
        "limit": "Opening, interaction and cancellation need live pointer and input review.",
        "test": "../phase7c-interaction-polish/campaign-regression/ui-cinematic.txt",
        "kind": "visual"
      },
      {
        "id": "ui-settings",
        "title": "Settings and display rollback",
        "inspect": "Check contrast, spacing, controller or mouse focus, rebound prompts, text size and recovery.",
        "source": "Unity interface captures over the production game",
        "media": [
          {
            "label": "Settings and display rollback",
            "path": "../final-ui-cinematic/settings-1920x1080.jpg"
          },
          {
            "label": "Settings and display rollback",
            "path": "../final-ui-cinematic/settings-controls.jpg"
          },
          {
            "label": "Settings and display rollback",
            "path": "../final-ui-cinematic/display-confirmation.jpg"
          }
        ],
        "limit": "Opening, interaction and cancellation need live pointer and input review.",
        "test": "../phase7c-interaction-polish/campaign-regression/ui-cinematic.txt",
        "kind": "visual"
      },
      {
        "id": "ui-pause",
        "title": "Pause and Inventory",
        "inspect": "Check contrast, spacing, controller or mouse focus, rebound prompts, text size and recovery.",
        "source": "Unity interface captures over the production game",
        "media": [
          {
            "label": "Pause and Inventory",
            "path": "../final-ui-cinematic/pause-1920x1080.jpg"
          },
          {
            "label": "Pause and Inventory",
            "path": "../final-ui-cinematic/inventory-axe.jpg"
          }
        ],
        "limit": "Opening, interaction and cancellation need live pointer and input review.",
        "test": "../phase7c-interaction-polish/campaign-regression/ui-cinematic.txt",
        "kind": "visual"
      },
      {
        "id": "ui-hud",
        "title": "HUD, subtitles and mini-game feedback",
        "inspect": "Check contrast, spacing, controller or mouse focus, rebound prompts, text size and recovery.",
        "source": "Unity interface captures over the production game",
        "media": [
          {
            "label": "HUD, subtitles and mini-game feedback",
            "path": "../phase7-qa/act4-subtitles-after.jpg"
          },
          {
            "label": "HUD, subtitles and mini-game feedback",
            "path": "../final-ui-cinematic/auxiliary-circuit.jpg"
          }
        ],
        "limit": "Opening, interaction and cancellation need live pointer and input review.",
        "test": "../phase7c-interaction-polish/campaign-regression/ui-cinematic.txt",
        "kind": "visual"
      },
      {
        "id": "ui-credits",
        "title": "Death recovery and credits",
        "inspect": "Check contrast, spacing, controller or mouse focus, rebound prompts, text size and recovery.",
        "source": "Unity interface captures over the production game",
        "media": [
          {
            "label": "Death recovery and credits",
            "path": "../ui-production/19-death-retry.png"
          },
          {
            "label": "Death recovery and credits",
            "path": "10-ui/fresh-credits.jpg"
          }
        ],
        "limit": "Opening, interaction and cancellation need live pointer and input review.",
        "test": "../phase7c-interaction-polish/campaign-regression/ui-cinematic.txt",
        "kind": "visual"
      }
    ]
  },
  {
    "id": "11-audio",
    "title": "Audio excerpts",
    "rows": [
      {
        "id": "audio-ferry",
        "title": "Morning ferry and Boatman warning",
        "inspect": "Listen for audible positioning, dialogue intelligibility, timing, dynamics, loops and clipping.",
        "source": "Unity AudioListener baseline capture",
        "media": [
          {
            "label": "Morning ferry and Boatman warning",
            "path": "../audio-production/01-morning-ferry.wav"
          }
        ],
        "limit": "A mix excerpt contains ambient and dialogue layers. Record listening device and any timestamped issues.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-storm",
        "title": "Rain, thunder and generator failure",
        "inspect": "Listen for audible positioning, dialogue intelligibility, timing, dynamics, loops and clipping.",
        "source": "Unity AudioListener baseline capture",
        "media": [
          {
            "label": "Rain, thunder and generator failure",
            "path": "../audio-production/02-storm-and-generator.wav"
          }
        ],
        "limit": "A mix excerpt contains ambient and dialogue layers. Record listening device and any timestamped issues.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-investigation",
        "title": "Investigation and tape",
        "inspect": "Listen for audible positioning, dialogue intelligibility, timing, dynamics, loops and clipping.",
        "source": "Unity AudioListener baseline capture",
        "media": [
          {
            "label": "Investigation and tape",
            "path": "../audio-production/03-investigation-tape.wav"
          }
        ],
        "limit": "A mix excerpt contains ambient and dialogue layers. Record listening device and any timestamped issues.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-reveal",
        "title": "Supernatural transformation and lullaby",
        "inspect": "Listen for audible positioning, dialogue intelligibility, timing, dynamics, loops and clipping.",
        "source": "Unity AudioListener baseline capture",
        "media": [
          {
            "label": "Supernatural transformation and lullaby",
            "path": "../phase7b-closure/04-supernatural-reveal-staged.m4a"
          }
        ],
        "limit": "A mix excerpt contains ambient and dialogue layers. Record listening device and any timestamped issues.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-crank",
        "title": "Dynamo, pursuit and footstep mix",
        "inspect": "Listen for audible positioning, dialogue intelligibility, timing, dynamics, loops and clipping.",
        "source": "Unity AudioListener baseline capture",
        "media": [
          {
            "label": "Dynamo, pursuit and footstep mix",
            "path": "../phase7b-closure/05-live-crank-pursuit-staged.m4a"
          }
        ],
        "limit": "A mix excerpt contains ambient and dialogue layers. Record listening device and any timestamped issues.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-farewell-audio",
        "title": "Farewell dialogue",
        "inspect": "Listen for audible positioning, dialogue intelligibility, timing, dynamics, loops and clipping.",
        "source": "Unity AudioListener baseline capture",
        "media": [
          {
            "label": "Farewell dialogue",
            "path": "../phase7b-closure/06-crane-farewell-staged.m4a"
          }
        ],
        "limit": "A mix excerpt contains ambient and dialogue layers. Record listening device and any timestamped issues.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-credits-audio",
        "title": "Ending music",
        "inspect": "Listen for audible positioning, dialogue intelligibility, timing, dynamics, loops and clipping.",
        "source": "Unity AudioListener baseline capture",
        "media": [
          {
            "label": "Ending music",
            "path": "../phase7b-closure/07-credits-staged.m4a"
          }
        ],
        "limit": "A mix excerpt contains ambient and dialogue layers. Record listening device and any timestamped issues.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-live-blackout-and-dynamo",
        "title": "Blackout and dynamo",
        "inspect": "Listen for location changes, dialogue and cue placement. Record timestamps with your feedback.",
        "source": "Fresh Unity AudioListener excerpt during the normal-input campaign",
        "media": [
          {
            "label": "Blackout and dynamo",
            "path": "11-audio/live-blackout-and-dynamo.m4a"
          }
        ],
        "limit": "Twenty-second listener window. The capture timing is documented in the audio index.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-live-farewell-and-boarding",
        "title": "Farewell and boarding",
        "inspect": "Listen for location changes, dialogue and cue placement. Record timestamps with your feedback.",
        "source": "Fresh Unity AudioListener excerpt during the normal-input campaign",
        "media": [
          {
            "label": "Farewell and boarding",
            "path": "11-audio/live-farewell-and-boarding.m4a"
          }
        ],
        "limit": "Twenty-second listener window. The capture timing is documented in the audio index.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-live-flooded-finale",
        "title": "Flooded finale",
        "inspect": "Listen for location changes, dialogue and cue placement. Record timestamps with your feedback.",
        "source": "Fresh Unity AudioListener excerpt during the normal-input campaign",
        "media": [
          {
            "label": "Flooded finale",
            "path": "11-audio/live-flooded-finale.m4a"
          }
        ],
        "limit": "Twenty-second listener window. The capture timing is documented in the audio index.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-live-island-dock-ambience",
        "title": "Island dock ambience",
        "inspect": "Listen for location changes, dialogue and cue placement. Record timestamps with your feedback.",
        "source": "Fresh Unity AudioListener excerpt during the normal-input campaign",
        "media": [
          {
            "label": "Island dock ambience",
            "path": "11-audio/live-island-dock-ambience.m4a"
          }
        ],
        "limit": "Twenty-second listener window. The capture timing is documented in the audio index.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-live-marta-radio-and-tape",
        "title": "Marta radio and tape",
        "inspect": "Listen for location changes, dialogue and cue placement. Record timestamps with your feedback.",
        "source": "Fresh Unity AudioListener excerpt during the normal-input campaign",
        "media": [
          {
            "label": "Marta radio and tape",
            "path": "11-audio/live-marta-radio-and-tape.m4a"
          }
        ],
        "limit": "Twenty-second listener window. The capture timing is documented in the audio index.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-live-normal-crane-and-knock",
        "title": "Normal crane and knock",
        "inspect": "Listen for location changes, dialogue and cue placement. Record timestamps with your feedback.",
        "source": "Fresh Unity AudioListener excerpt during the normal-input campaign",
        "media": [
          {
            "label": "Normal crane and knock",
            "path": "11-audio/live-normal-crane-and-knock.m4a"
          }
        ],
        "limit": "Twenty-second listener window. The capture timing is documented in the audio index.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-live-normal-crane-approach",
        "title": "Normal crane approach",
        "inspect": "Listen for location changes, dialogue and cue placement. Record timestamps with your feedback.",
        "source": "Fresh Unity AudioListener excerpt during the normal-input campaign",
        "media": [
          {
            "label": "Normal crane approach",
            "path": "11-audio/live-normal-crane-approach.m4a"
          }
        ],
        "limit": "Twenty-second listener window. The capture timing is documented in the audio index.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-live-opening-ferry-warning",
        "title": "Opening ferry warning",
        "inspect": "Listen for location changes, dialogue and cue placement. Record timestamps with your feedback.",
        "source": "Fresh Unity AudioListener excerpt during the normal-input campaign",
        "media": [
          {
            "label": "Opening ferry warning",
            "path": "11-audio/live-opening-ferry-warning.m4a"
          }
        ],
        "limit": "Twenty-second listener window. The capture timing is documented in the audio index.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-live-storm-and-generator",
        "title": "Storm and generator",
        "inspect": "Listen for location changes, dialogue and cue placement. Record timestamps with your feedback.",
        "source": "Fresh Unity AudioListener excerpt during the normal-input campaign",
        "media": [
          {
            "label": "Storm and generator",
            "path": "11-audio/live-storm-and-generator.m4a"
          }
        ],
        "limit": "Twenty-second listener window. The capture timing is documented in the audio index.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      },
      {
        "id": "audio-spatial-review",
        "title": "Cue isolation and spatial review",
        "inspect": "In Unity, compare normal and supernatural breathing, enemy footsteps, radio voice, indoor/outdoor ambience and the flooded finale. Test on headphones and speakers.",
        "source": "Live gameplay listening task",
        "media": [],
        "limit": "Isolated cues and motion-to-audio sync still need a reviewer.",
        "test": "11-audio/measurements.md",
        "kind": "audio"
      }
    ]
  },
  {
    "id": "12-campaign",
    "title": "Fresh campaign",
    "rows": [
      {
        "id": "campaign-human",
        "title": "First-time campaign",
        "inspect": "Start a New Game with no route guide. Record confusion, puzzle discoverability, fairness, camera comfort, emotional clarity and pacing.",
        "source": "Unity normal-input test traces and developer-run playtest",
        "media": [],
        "limit": "Automated route timing does not represent first-time play. Record human feedback separately.",
        "test": "12-campaign/fresh-normal-input.txt",
        "kind": "visual"
      }
    ]
  }
];
