# The LightHouse · Phase 13B

**Pending visual approval.** This is a working-project review. There is no standalone build, release preparation, commit, push or merge.

[Open the comparison gallery](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/index.html) · [Watch the five-act run](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/Campaign.mp4) · [Watch both challenge clients](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/Challenge-pair.mp4)

## What changed

- The [asset pipeline](LIGHTHOUSE_ASSET_ACQUISITION_REPORT.md) stages, verifies and prepares approved free artwork. Of 34 source IDs, 33 supplied usable art and one was vaulted. [Licenses](LIGHTHOUSE_ASSET_LICENSES.md), [source file manifest](LIGHTHOUSE_FREE_ASSET_MANIFEST.json), [import register](LIGHTHOUSE_ASSET_PACK_MANIFEST.md) and [production hashes](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/imports.tsv) are separate from the game.
- The [visual pass](LIGHTHOUSE_VISUAL_INTEGRATION_REPORT.md) changes coastal geometry, tree silhouettes, ground, masonry, stairs, timbers, marine hardware, household furnishings, sky detail, foam, cellar readability and character micro-motion. It retains the existing island layout and narrative assets.
- [Guidance](LIGHTHOUSE_FINAL_INSTRUCTION_SYSTEM_REPORT.md) adds location clues before explicit procedures, a lighter contrast treatment, acquired-item context, device-specific recovery text and less intrusive companion status. [Campaign flow](LIGHTHOUSE_GAMIFIED_CAMPAIGN_FLOW.md) maps those changes to the existing story. It contains spoilers.
- [Regression results](LIGHTHOUSE_ASSET_REGRESSION_REPORT.md) distinguish scripted assertions, virtual player input, two real clients, browser and server observations. [Frame samples](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/performance.md) document the cost. No game sound was played. Sound validation is structural only.

## Acceptance tracker

| Area | State | Gate |
|---|---|---|
| Approved art and URP import | Integrated | 133 source payloads verified. No optional pack entitlement assumed. |
| World and characters | Review required | Check sight lines, repeated forms, shadow quality, skin, wrists, mouths and animation in motion. |
| Instructions and campaign | Automated evidence available | Verify usability without route knowledge, including minimal guidance and large subtitles. |
| Mini-games | Paired results verified | Human camera, interruption, difficulty and device feedback review remains. |
| Save and connected services | Scoped validation | Recheck every legacy format, production networking and restart conditions before release. |
| Audio | Listening deferred | Approved speech and effects retained. A person must review timing and intelligibility with sound on. |
| Frame budget | Open | Native 60 FPS has not been demonstrated. |
| Release | On hold | Requires your personal approval. |

## Human review checklist

- [ ] Compare the dock approach, rocks, foliage, tower and shed with the slider. Look for floating props, stretching or tree cards breaking against the horizon.
- [ ] Walk through the house. Check the meal contact, enamel cabinet, radio sight line, door clearances, hiding view and ability to reach the fuel can.
- [ ] Verify readability in sunlight, at the last wet print, during blackout and during dawn. Check the torch beam against wet stone.
- [ ] Check Daniel’s hand position, Boatman and Crane’s eye lines, family photograph timing and the final shore sequence.
- [ ] Try a missed input, cancel and retry at every device. Check operation with a controller, rebound keys and large HUD text.
- [ ] Confirm a departing companion no longer blocks the view. Review indoor and exterior frame pacing separately with recording disabled.
- [ ] Decide whether the scene changes are ready, or identify frames for a further pass.

The gallery holds real Editor images. Comparison captures and the movie were made at different points in this iteration. A fixed-camera image cannot establish reachability. The movie is useful for motion and order, while the latest stills are the better reference for final materials and hardware.

## Final observations

The normal-speed, assisted session completed all five chapters, reached the original ending and returned from credits to Main Menu. PostgreSQL and the Unity profile agree on **16m 42.558s**, one death and one Retry. [Sampled connected replay](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/Connected-review.mp4) · [profile](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/profile.json) · [database](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/database.txt).

The last [serial matrix](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/reviewed.txt) passed 26 restores with the six upright cabinet fittings and revised enamel casing in place. The latest matched views supersede earlier stills. Five-act character animation and audio are not signed off. The last serial Act 3 P95 exceeds 16.67 ms and the Editor running the connected session recorded stalls. Keep hardware qualification open.

[Generator branch](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/Generator.mp4) and [darkness branch](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/Dark-courtyard.mp4) add the two conditional encounters missing from the 32-event route. Together the three input runs cover **34 distinct story events and seven campaign devices**. Two separate Unity clients also finished all seven online events and Beacon Survival, with 16 results verified in PostgreSQL. The full return climb after a generator restart and the exhaustive interruption matrix remain unchecked.
