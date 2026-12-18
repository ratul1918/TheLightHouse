# Final classroom demonstration

Prepare the [host and clients](LIGHTHOUSE_LAN_SETUP_GUIDE.md) before class. Use separate demonstration accounts and a fresh local save slot. Keep the watch operator and rival on their own accounts. Confirm offline launch before disconnecting any service.

| Step | Demonstrate | Evidence to point out |
|---|---|---|
| A | Register and sign in from Unity. Choose Daniel’s outfit. | Profile shows the account, equipment colours, local checkpoint when available and recorded totals. Keep the password field out of view. |
| B | Start a new story and reach a real checkpoint. | StoryDirector owns the story beats. RunTracker submits ordered milestones. Local play and saves work without a socket. |
| C | From Modes open Coastguard and create a watch. Have another player sign into /coastguard.html, enter the six-character code and request access. Approve with F6. | Show the pending state and the approved telemetry. Explain assisted classification. |
| D | Select a call with F9, transmit with F3 and acknowledge in the browser. Raise distress with F8 and respond. | Compare the message and receipt on both screens. |
| E | Open a campaign device and request advice. | The operator can send a hint about the active device. Only the keeper can perform the task and earn the reward. Save, return to title and leave the watch. |
| F | Run the [two-client procedure](LIGHTHOUSE_MULTICLIENT_COMPETITION_DEMO.md). | Show both clients ready, one host start, independent inputs and live standings. |
| G | Use a third signed-in browser to watch Power Rush, current edition, matching difficulty and assistance. | Show the live refresh after commit and compare the Unity result. |
| H | In a read-only SQL session run the query below before and after restarting Spring. | Check that one row per participant remains with the same start, score and place. |
| I | Show the [thread sample](docs/reference-previews/phase34/concurrency.txt) or run the load harness on a separate test database. | Explain why the scheduled worker checks deadlines, socket senders run independently and row locks serialize competing updates to one room. |
| J | During a watch stop Spring, keep playing offline, then restart it with the same database and signing key. | Check the reconnect indicator, retained radio history and a new acknowledged message. Confirm the local save before accepting any cloud conflict. |

```sql
SELECT game, started, edition, difficulty, assisted, outcome, score, place
FROM race_attempts
ORDER BY started DESC, place
LIMIT 12;
```

Use [the test record](LIGHTHOUSE_CONNECTED_SURVIVAL_FINAL_ACCEPTANCE.md) to distinguish what was measured from what the audience is seeing live. Scores are server timed and based on client input reports. Use the [earlier watch recording](docs/reference-previews/phase12/watch.mp4) as a labelled fallback if a second machine is unavailable. Never substitute simulated clients for a live human demonstration.
