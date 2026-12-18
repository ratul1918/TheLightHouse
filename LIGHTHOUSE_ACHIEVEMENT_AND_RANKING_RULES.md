# Watch distinctions and ranking rules

## Personal distinctions

The first eight are player-reported. Each key is unique within a checkpoint. Authenticated saves merge those keys into the account's watch_badges table under the existing player lock. Replaying a save cannot earn a second copy. Offline progress stays in the guest save. Switching accounts never silently transfers it.

| Distinction | Trigger |
|---|---|
| First Light | A1-B06, the physical ignition milestone |
| Silent Keeper | After A2-B05 enter cover and reach A2-B07 without a player noise registration, spotting or death in the interval |
| Storm Survivor | Record the start and end of the storm in this campaign with zero recorded deaths in Act III |
| Master Mechanic | Complete each of the six finite campaign devices and actually deliver Power Rush charge in the same campaign. A cancelled crank with retained charge counts for delivery only. Practice and online races do not count. |
| The Truth | All six Act IV evidence milestones including the last entry |
| Explorer | Visit the courtyard, boat shed and vestibule or entry hall during Act I |
| Last Light | Close the departure ledger and receive A5-B06 |
| Beacon Master | Maintain CrankPowered continuously for 15 scaled seconds during the active finale threat |
| Harrow Rock Record | A persisted current-edition story result belonging to the signed-in user |
| Coastguard Crew | Approved operator answers a distress request with nonempty advice, keeper resolves it, eligible assisted run reaches the next required chapter boundary. A pending invitation or self-cancelled request is insufficient. |

The profile derives the last two from authenticated server rows. An arbitrary save flag cannot grant them. The server verifies ownership, edition, ordered milestones, timing floors and the assistance exchange. The game reports what happened in the world. There is no independent server simulation of an encounter.

## Review and grading

Open Profile → Watch records, then choose a chapter or Distinctions. In play use Journal → Watch log. Timing starts when the act loads, carries elapsed whole seconds at save boundaries and includes active-session retries. Time outside the game is excluded locally. An old checkpoint without measurements starts recording on load. Local personal bests live on this device by keeper, edition, difficulty and assistance. Online positions are queried for the current difficulty in both brackets.

The default scale gives one point for reaching the last required milestone, one for no deaths, one for completing equipment work or finding evidence or reaching night cover, and one per optional goal. S needs five, A four, B three and C covers lower totals. Speed does not earn points. The settings are provisional. The optional descent can be dangerous and is never needed to progress. The log stores one report per completed act per checkpoint, while the server retains each ranked split.

## Competitive clock

New clients request edition 2.2 when starting ranked play. Requests without an edition retain 2.1. Existing runs keep their edition through Continue. Reads can filter historical 2.1 or legacy entries. Challenge configuration and scores remain on 3.0. The server uses the original start and split timestamps across retries, clamps death and retry counts against previous submissions and rejects out-of-order milestones. Board publication follows persistence. Neither local grades nor optional work changes standings.
