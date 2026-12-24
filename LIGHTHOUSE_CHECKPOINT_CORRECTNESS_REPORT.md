# Checkpoint correctness — release gate

## Semantics

An automatic save is a committed story or device boundary. It does not continuously follow the player. A permitted manual save captures the live safe pose. Entry to the next act uses that scene’s start. Continue resolves the active profile and slot. Load Game selects a slot explicitly. Retry uses the failed attempt’s committed boundary. No change to ranked timing or save format was necessary for this pass.

SaveSystem reads validated local candidates and resolves the selected slot with CloudSaveClient. A callback could still arrive after a same-slot replacement or a session change. The request now captures the original data reference, version and session in addition to the owner and slot. A stale reply is rejected. The conflict choice checks cancellation again and accepts only one decision. The existing local replacement, backup, emergency write and legacy import paths remain. ActFlowController checks timeout and selection before entering the destination scene.

## Reproduction and results

Isolated project copies used separate product names, guest namespaces and captured QA saves. No personal save was used. Initial dock, meal, radio and service records showed coherent committed flags and distinct locations. The older reported mismatch did not recur in the sampled production reloads. The delayed conflict hazard was identified by code inspection. It has not been reproduced against a live interrupted connection.

- [28 scene loads](Logs/ArtQA/reloads.txt) passed. The 24 records with explicit poses reported zero position and rotation deltas at logged precision. The other four were Act 2–5 entries. Their unused zero pose differs from the entrance by 26.707 m and 180 degrees. The fixture excluded these sentinels from the pose comparison.
- The probe checked saved item inclusion, HP, meal, beat, door open bits and applicable fuel, charge, circuit, footprint, Crane, generator and storm conditions. It did not compare every transient enemy pose, lock angle, visual effect or animation frame.
- Manual slot 2 recovered 55 HP and the saved inventory and facing after mutation. Interrupting a pour restored 10.42 L in the lamp and 54.58 L in the can. The finale hold rejected an unsafe overwrite. An attempted catch during photo inspection was suppressed.
- [Fresh offline route](Logs/ArtQA/campaign.txt) completed one death and a normal Retry. The final ledger and credits returned to the menu. [Scripted checks](Logs/ArtQA/regressions.txt) include damaged primary, fallback, failed writes, offline load and cloud ordering. [Backend results](Logs/ArtQA/backend.txt) cover the existing integration suite.
- [Prior cloud-only and Continue evidence](Logs/FinalPolish/initial-checks.txt) predates this callback change. Explicit slot loads in this round used production APIs, not a separate menu click per saved point.

## Open release checks

Repeat authenticated Continue, cloud-only recovery, token replacement during conflict, server interruption and reconnect against PostgreSQL. Exercise the interactive conflict and slot menus across a cold process restart. Check existing historical profiles on a disposable backup. The local matrix is green. Full connected checkpoint acceptance remains open.
