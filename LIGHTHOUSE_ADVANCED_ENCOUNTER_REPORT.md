# Advanced encounter implementation

Status is partial acceptance. See [audit](LIGHTHOUSE_ENEMY_AI_AUDIT.md), [balance](LIGHTHOUSE_COMBAT_BALANCE_MATRIX.md) and [test record](LIGHTHOUSE_ENCOUNTER_QA_REPORT.md).

## Ownership and flow

The production StalkerAI owns the NavMeshAgent and the encounter clock. Its partial file adds no separate actor. Patrol varies waypoint selection and observation time. Noise samples must pass range, attenuation and path checks. A player sound can earn a registration and investigation. Only fresh sight drives pursuit. The last observed position expires after 3.2 seconds. The existing storm crank can draw Crane up the stairs across floors. A sound on an inaccessible rung does not send him to an arbitrary floor. Neither route warps Crane to Daniel.

CraneAnimation retains the rig and locomotion clips. The clock feeds an additive upper-arm and elbow solve toward Daniel. The agent accelerates and turns within limits. Foot planting, water speed adjustment, authored form swap and the existing coat rig remain in place. The attack contact test uses a cone and fresh physics query, not anatomical fingertip collision. Health owns injuries. CatchSequence only presents a fatal impact. Darkness damage is a single group pulse. Controls, save schema, canonical beat IDs and online protocols remain unchanged.

The restore path releases a ladder or occupied cabinet before moving Daniel and clears pending strikes. The restored axe requires the committed FireAxe item. A torch and axe cannot occupy the same grip. The ladder uses existing ground, gallery and progression gates. The optional axe returns under the new defensive-combat brief. Swing checks handle a target already inside the initial sweep, select the nearest solid and consume at most one impact per swing.

## Act changes

1. The introduction keeps the existing safe activation gates.
2. Footprints activate Crane. Sound triggers investigation, distinct from sight. The meter consumes masked player events and confirmed registrations. Cover retains limited look input with dark edges, breathing motion, a breath prompt and positional audio. Entry checks the position left outside. A witnessed entry or loud, localized breath can prompt a search. The quiet interval after the knocks stops counting during inspection or uncontrolled nearby breathing.
3. The darkness milestone still owns transformation. A visible, in-range threat warns an active device user for 1.75 seconds before interruption and windup. Completed results are excluded from that interruption path. The generator and spiral remain usable. The gallery ladder holsters equipment while climbing.
4. The photograph clears pending contact, targeting and hostile navigation. Restored recognition also disables hostility. The father revelation remains on A4-B05.
5. The original 14 shore curves retain stagger, footing and depth release. Neighbours sample forward traffic at staggered intervals and yield by changing speed along the surveyed lane. This is local spacing, not a dynamic obstacle planner. The beacon pulse can recoil a visible paused chest. Dawn uses the original reverse traversal. The existing intervention and return views have softened edges and safer teardown. The farewell, original voices and ending remain in place.

## Scope

No replacement assets, scene edits, standalone builds, backend changes, commits, pushes or merges in this pass. The encounter changes do not require a network connection. The cached hit buffers, limited perception cadence and per-lane timing avoid frame-by-frame path searches for every actor. These measures do not establish a frame budget. Human animation acceptance, sustained performance and the outstanding cases in the QA record remain open.
