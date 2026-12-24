# Mini-game reward contract

The local challenge authorizes the existing device operation. Results report the operation’s actual outcome. Showcase uses new instances of the same authorities and suppresses campaign persistence and story routing.

| Game | Prerequisite and authority | Persistence and repeat policy |
|---|---|---|
| Circuit Runner | Open cover and collect its existing `AuxiliarySpareFuse` if needed. `FusePanel` consumes it through `Inventory.Consume` when slot C is fitted. The panel closes the three switches and the lantern service publishes its existing objective. | `beacon-circuit` checkpoint state and the existing inventory item ID. Already repaired circuits do not repeat. |
| Fuel Flow | Can in inventory, lamp able to accept fuel. `LanternInteract` performs the timed physical transfer against `LampController` capacity. | `fuel-pour`, existing lamp fuel and `FuelCan` inventory persist through the current save. Partial pours are repeatable. |
| Gear Factory | Generator must already be dead. `Generator.Interact` submits the existing failed-restart signal. | Uses `generator-restart` physical state or the older A3-B05 flag. Act 3 remains on emergency power. |
| Power Rush | `CrankStation` must be available. A matched note submits one stroke. Interact or Assist submits the existing continuous hold. | Charge and fatigue follow existing checkpoint and live rules. Each run works from the current device state. |
| Signal Escape | Act 4 `RadioSignalTracker` must be in reach. It tunes to its authored target and sends the existing cellar signal. Story tuning does not play the archived greeting. | `signal-escape` physical state. Act 1’s opening call and Act 4’s recorder have independent gates. |
| Mechanical Labyrinth | A deliberate tag inspection records reserve-lock-tag. Actual service combination must match. `FuelStorageLock` owns the shackle. `ReserveFuel` separately controls when its existing pickup is available. | `reserve-lock`. The reserve fuel remains a physical pickup. |
| Lost Memories | The hidden shelf must authorize recorder access. The evidence transaction runs through `RecordedTransmitter` after the original line and a confirmatory Stop. | A4-B03 restores access and exposes the existing recording transcript once in the journal. Family evidence still requires A4-B05. |

In Story the starter contacts follow manual cartridge replacement. A sealed hose must still be opened at the valve. An interrupted puzzle discards its board. The already-collected physical spare and the recorded lock digits retain their existing save behavior. Real fuel already transferred and real charge generated remain subject to the usual device rules. Local and cloud saves use the existing schema and revision handling. Telemetry IDs identify submissions and have no reward authority.

In Act 1, the transfer receipt shows the measured delivery and next physical action. Close Fuel Flow and interact again to light a fueled, repaired lamp. Stop or Escape keeps the actual fuel delivered so far. First Light can only commit through a lit lamp and the ordered meal and radio beats.

An earned Gear Factory restart stays flooded on Continue and retains its committed restart beat. Closing a device refreshes objective visibility without issuing the reward again. Lost Memories cannot authorize the ledger from unrelated pages. Signal Escape does not skip the required logbook clues. Journal pages already in a checkpoint cannot grant reading charge again.

The Signal Escape receipt reflects the current investigation step, even if the radio was tuned out of order. During reconstruction the player can interrupt playback. The tape must finish, including queued dialogue, before Stop confirms evidence.

Circuit authorization starts a sequence of discrete physical operations. Before each contact the session checks the owner and next control. Each accepted step persists through FusePanel. Closing early stops the sequence. A fitted cartridge remains fitted, so returning to the unfinished switches never requires a second spare. Report success only after Ready. A terminal screen cannot submit further input or publish another transaction.

Radio signal recovery persists at the first successful tuning threshold, regardless of whether the receiver was operated by the signal board or the physical tuning control. Loading the receiver must restore the dial without replaying the discovery event.

Presentation uses the existing transaction result and equipment state. Report cancellation or interruption separately from rejection. A follow-up course is informational only and never dispatches a reward or a second telemetry outcome.
