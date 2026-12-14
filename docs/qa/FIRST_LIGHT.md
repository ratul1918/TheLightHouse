# First Light regression

## Recover an existing save

Select **Continue**. If your objective is **Inspect the meal**, inspect the warm meal in the keeper’s house, then operate the radio there. Marta’s automatic greeting alone does not complete the radio interaction.

A repaired lamp with at least 30 L offers **Light lamp**. Press the bound Interact key, **E** by default, at the lamp or its power switch. A saved flame stays lit while you finish the missing clues. If the can is only partly emptied and the lamp is below the threshold, resume Fuel Flow. No checkpoint edits, replacement item or chapter selection are needed.

## What failed

The affected checkpoint had A1-B03, the repaired circuit, about 65 L in the tank, zero remaining in the can and no can in inventory. The save still had the lamp unlit. The meal and radio were uncommitted.

The old pour saved the physical transfer and then attempted ignition inside the mini-game. An early ignition could display the required objective under the result panel, and it had no separate save transaction. The next use of an already lit lamp did not change its state, so there was no new state event to repeat the objective. An independent ordering issue allowed the Act 2 snapshot to be taken before the save listener saw A1-B06.

## Coverage

Unity 6000.6.6f1 Play Mode, Metal, Low, offline guest, in an isolated copy. The campaign driver used Unity Input System movement, mouse look and interaction keys, with raycast-checked UI pointer events. It used normal world navigation, played Circuit Runner and Fuel Flow, and waited for the campaign to load Act 2. No fuel injection, simulated story beats or direct act loading. The interrupted New Game ran at normal speed through low fuel. Follow-up runs accelerated the wait after Act 2 loaded.

| Case | Observed result |
| --- | --- |
| Uninterrupted New Game | Circuit Runner repaired the circuit. The shed can delivered 60 L into the 5 L tank. The result closed, the can was removed, and the visible prompt showed **E** and **Light lamp** at full opacity. Pressing E committed First Light once. The Act 2 checkpoint contained the lit 65 L tank and one A1-B06 flag. Low fuel issued the storeroom objective. |
| New Game and Escape during Fuel Flow | The failed pressure test had no reward. Escape left 12.799 L in the lamp and 52.201 L in the can. Solving again delivered the remainder, stowed the can and returned input. One ignition advanced to Act 2. Low fuel triggered about 70 seconds after entry. |
| Continue at the interrupted checkpoint | The same tank and can values returned. The physical can was consumed once on empty. The tank reached 65 L. The Act 2 entry contained one A1-B06 and the lit 65 L tank. |
| Continue from the affected A1-B03 | The original fuel, circuit and missing meal objective were preserved. Using the lamp twice left the meal pending. |
| Continue again after early ignition | The lamp was already lit. Inspecting the meal and using the radio committed A1-B04, A1-B05 and A1-B06 in order. Act 2 loaded with one First Light flag, then issued the storeroom objective. |

[Selected Play Mode log lines](../reference-previews/first-night/first-light-input.txt)

Unity’s editor search index raised an exception during import in the disposable project. It did not interrupt the gameplay runs. These tests cover the Act 1 handoff and first low-fuel objective. They do not requalify desktop builds, the online service or later acts.
