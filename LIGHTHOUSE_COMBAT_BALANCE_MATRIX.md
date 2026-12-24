# Crane combat balance

The initial defaults below live in StalkerAI.Encounter.cs, StalkerAI.cs, PlayerHealthState.cs and AxeCombat.cs. Timings use scaled gameplay seconds. Scene overrides can differ.

| Actor and attack | Damage | Anticipation | Recovery after impact or miss | Observed |
|---|---:|---:|---:|---|
| Normal Crane grab | 15 | 0.56 | 1.35 | Act II unguarded 100 → 85 → 70 |
| Supernatural reach | 25 | 0.76 | 1.70 | Act III 100 → 75 → 50 |
| Every third supernatural attempt | 40 | 1.05 | 2.25 | Act III 50 → 10 |
| Drowned pressure at the door | 25 | Existing extinguished-lamp grace | Grace restarts | Code path only for damage value |

Crane tracks during the first 55% of anticipation. The impact rechecks the 1.38 m reach, 44° half-angle, 0.83 m vertical difference, torso visibility and player state. Recovery begins before callbacks can fire. The health component has a separate 0.22 s repeat-hit guard. The existing fatal camera takes over at zero HP. Taking a single attack at full health cannot kill Daniel.

| Input | Stamina | Effect |
|---|---:|---|
| Hold right mouse, face Crane within 60° either side | 15 on contact | Block, no damage, two-second opening |
| Tap left mouse | 15 | Light swing, two-second stagger |
| Hold and release left mouse | 35 | Heavy swing, four-second stagger |
| Shove | 20 | Short disruption |
| Single follow-up during a guard stagger | Cost of chosen swing | Four-second stagger from the counter hit |

Counter hits cannot chain indefinitely during one retreat. Crane has no kill reward. Axe attacks make noise. Holstering, being busy, poor facing and exhaustion can deny a block. The safe recovery configuration is unchanged. Health does not regenerate during pursuit. The exact rates and difficulty overrides still need live balance testing.

The selected values are starting points. Player-facing readability of an attack from behind, close-range coat clearance, heavy timing on stairs and the hardest difficulty have no owner sign-off.
