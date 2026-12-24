# The LightHouse | Phase 13H campaign review

**Decision — ready for a supervised rehearsal. Human and visual acceptance remain open.** A fresh offline journey reached the ending and returned to the menu. It recorded 33 different story beats. A separate Continue run triggered the optional warning at four figures, covering the 34th beat. Tests used Unity’s input system with automated keyboard and mouse events. No independent participant took part.

## Review evidence

- [One uninterrupted journey with chapter navigation](LIGHTHOUSE_PHASE13H_EVIDENCE/Journey.mp4) covers menu, all five acts, two deaths and retries, credits and menu return. It is a 17 minute 50.5 second review recording. [Frame verification](LIGHTHOUSE_PHASE13H_EVIDENCE/video.json) and [input events](LIGHTHOUSE_PHASE13H_EVIDENCE/input.txt) accompany it.
- [Separate darkness branch](LIGHTHOUSE_PHASE13H_EVIDENCE/Darkness.mp4) starts from the earned storm checkpoint. [Trigger evidence](LIGHTHOUSE_PHASE13H_EVIDENCE/darkness.txt) shows the pressure increasing.
- [Later recognition and finale replay](LIGHTHOUSE_PHASE13H_EVIDENCE/Recognition-to-credits.mp4) uses Continue from the room checkpoint. Use this take to assess the revised memory and finale instructions. The first film retains the defects that prompted these changes.
- [Mission matrix](LIGHTHOUSE_FINAL_MISSION_MATRIX.md) indexes 34 callbacks. [Chapter guide](LIGHTHOUSE_CHAPTER_EXPLANATION_GUIDE.md) connects equipment with story purpose. [Regression results](LIGHTHOUSE_FINAL_REGRESSION_REPORT.md) separate methods. [Blind test sheet](LIGHTHOUSE_FIRST_TIME_PLAYER_QA.md) remains unfilled by design.

## Implementation and review

| Act | What changed | Evidence |
|---|---|---|
| First light | Introduced the keeper’s absence on entry. Explained why circuit service, transfer and ignition each matter. Made the route to the left shed entrance explicit. | [Ferry](LIGHTHOUSE_PHASE13H_EVIDENCE/Ferry.jpg) · [Shed](LIGHTHOUSE_PHASE13H_EVIDENCE/Shed.jpg) · [Lit lamp](LIGHTHOUSE_PHASE13H_EVIDENCE/Ignition.jpg) |
| Night watch | Kept the preparation route and listening test. Added conditional reserve guidance when leaving the cellar and kept pursuit above optional work. | [Reserve lock](LIGHTHOUSE_PHASE13H_EVIDENCE/Reserve.jpg) · [Cover](LIGHTHOUSE_PHASE13H_EVIDENCE/Hiding.jpg) |
| The storm | Explained the flooded starter and bypass. Distinguished the first dip, charge threshold, earned seconds and subsequent recovery. Removed the unearned starting accuracy percentage. | [Storm clock after load](LIGHTHOUSE_PHASE13H_EVIDENCE/clock-Act3.jpg) · [Power Rush](LIGHTHOUSE_PHASE13H_EVIDENCE/Power.jpg) |
| The keeper’s trail | Used the live window bench, storeroom and radio desk. Explained the meaning of evidence after discovery. Raised the print’s reflected brightness only while held. | [Recorder](LIGHTHOUSE_PHASE13H_EVIDENCE/Tape.jpg) · [Approved print](LIGHTHOUSE_PHASE13H_EVIDENCE/held-print.jpg) |
| Until dawn | Separated the 75-second hold from the following protection and dawn phases. Directed the player back inside after entering the courtyard and down the spiral after dawn. | [Reopened clock](LIGHTHOUSE_PHASE13H_EVIDENCE/clock-Act5.jpg) · [Active hold](LIGHTHOUSE_PHASE13H_EVIDENCE/active-finale.jpg) · [Farewell](LIGHTHOUSE_PHASE13H_EVIDENCE/Farewell.jpg) |

In a restored photograph inspection, the moving hunter pulled Crane’s remembered model out of shot. Compare [the empty frame](LIGHTHOUSE_PHASE13H_EVIDENCE/memory-before.jpg) with [the repaired shot](LIGHTHOUSE_PHASE13H_EVIDENCE/memory.jpg). CraneMemory now temporarily separates the human visual from the navigation root, frames the posed head, shifts attention from a lowered gaze to the child and adds a short-range warm fill. It restores the original hierarchy and pose on exit. The reveal still depends on the photograph and the original dialogue. [Pose samples](LIGHTHOUSE_PHASE13H_EVIDENCE/memory.txt) document the repair.

## Shared mission presentation

StoryDirector, checkpoint flags and live equipment still determine progress. WatchCourse supplies the chapter, reason, current task, destination, hint and counters. IslandChart uses the route waypoint for distance and the local area for the compact chart heading. The expanded chart includes the destination. The objective backing has more contrast over bright sky. Guided and minimal settings remain available.

The bound Journal action opens the Watch log. Active work and detailed hints refresh during reading. Completed tasks, discovered locations and evidence are separate entries. Remaining work is described through current requirements without exposing future story beats. The journal does not list an upcoming chapter checklist. Review [Act I](LIGHTHOUSE_PHASE13H_EVIDENCE/watch-Act1.jpg), [II](LIGHTHOUSE_PHASE13H_EVIDENCE/watch-Act2.jpg), [III](LIGHTHOUSE_PHASE13H_EVIDENCE/watch-Act3.jpg), [IV](LIGHTHOUSE_PHASE13H_EVIDENCE/watch-Act4.jpg) and [V](LIGHTHOUSE_PHASE13H_EVIDENCE/watch-Act5.jpg).

WatchLog reuses elapsed time and committed device flags to name serviced devices in the chapter summary. Completed objectives remain in History. RunTracker retains ownership of eligible online submissions. CoastClient sends the same active task and place without broadcasting the full procedural hint. No new reward path, save schema, backend service, scene asset, quality preset or additional mode was introduced.

## Outstanding review

The campaign film is silent. Native 1920 × 1080 images were rendered through the gameplay camera into a render target. The Editor host was 640 × 480. The camera-space substitution for overlay canvases can clip the UI near geometry, particularly on the radio screen. Confirm it in an ordinary Game view. Shadows were automatically downscaled under the existing atlas budget. A pier post can cross the lower part of the farewell shot. Finger contact, walking, all fourteen individual retreats, knee and water contact and the final facial performance need full-rate visual review. The retained screenshots are samples.

The initial night reserve can still feel slow to someone who stays at the lamp. Test the scouting prompt with a first-time player. No new waiting period was added. No standalone build, Git publication or deployment was performed.
