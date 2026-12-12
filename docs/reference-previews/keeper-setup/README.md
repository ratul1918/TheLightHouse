# Daniel Hale · faculty walkthrough

Use Unity 6000.6.6f1 in the Editor for this local demonstration. Release builds require HTTPS and WSS. Run the following from the repository root on the demo Mac with Maven, Java 21 and Homebrew PostgreSQL 16 installed.

```sh
./scripts/keeper-demo.sh
```

Wait for **Started LighthouseServerApplication**. Leave the terminal open. The script keeps credentials and a dedicated PostgreSQL cluster in `~/Library/Application Support/TheLightHouse-Demo`. It listens on loopback with port 55438 for PostgreSQL and 8080 for Spring. Keep the default Unity endpoints and leave automatic demo credentials unset.

1. Select **TheLightHouse → Play Game (MainMenu)**. After the studio card, show the validation message with a short password. Choose **Create account**. Pick a unique username and enter the same disposable password twice. Use at least eight characters and at most 72 UTF-8 bytes. Use **Account → Sign Out** and sign in again.
2. Use an expendable local save slot for **New Game**. Existing local saves are shared on this device. Check the confirmation prompt before proceeding. Drag Daniel, toggle **Close-up**, and select Atlantic, Ochre, Slate and Oxblood from top to bottom.
3. Choose **Story** and **Board the ferry**. Point out **Profile synced** on the crossing. The server can still save via REST if the socket is down. Watch the ferry arrival and press **F** to draw the pocket torch to see the sleeves.
4. In the Spring terminal, compare **Keeper profile committed** on a Tomcat request thread with **PROFILE_SAVED** on a Java 21 virtual thread. In a second terminal at the repository root, run `./scripts/keeper-demo.sh records`. The selected account should show **1, 4, 5, 3, 0**. The palette and difficulty IDs are documented in the [API reference](../../backend/API_REFERENCE.md).
5. Restart Play Mode, sign in and reopen New Game to see the restored swatches. Back out before boarding. Use **Account → Sign Out → Offline Guest** to show local access.
6. Stop the server with Ctrl+C and run `./scripts/keeper-demo.sh stop` to stop the demo database. Data survives restarts.

## Captures

The account screens use a [transparent portrait](../../../Assets/_Project/Resources/Interface/CranePortrait.png) of Thomas Crane in his boss form. The [Blender script](../../../tools/crane-boss/render_account.py) uses the original boss FBX, colour map and eye emission mask. Unity draws the portrait beneath the fog and excludes it from pointer input.

[Studio](01-studio.jpg) · [Sign in](02-account.jpg) · [Register](02-register.jpg) · [Confirmation error](03-mismatch.jpg) · [Validation](03-validation.jpg) · [Menu](04-menu.jpg) · [Outfit](05-outfit.jpg) · [Rotation](06-turned.jpg) · [Close-up](07-closeup.jpg) · [Difficulty](08-difficulty.jpg) · [Crossing](09-intro.jpg) · [Campaign](10-ferry.jpg)

## Implementation and verification

[Recorded checks, server logs and matching row](verification.txt) · [Source hashes](source.sha256)

The supplied Tripo FBX contained a skeleton. The [Blender script](../../../tools/daniel-keeper/build.py) refines its weights around shoulders, hips and knees, normalizes up to four influences, and assigns five face regions. The derived [Blender file](../../../tools/daniel-keeper/Daniel.blend) has a packed atlas. To regenerate, run the script from the repository root with Blender 4.5.3 bpy, allow Unity to import, then select **TheLightHouse → Art → Bake Daniel keeper**. The model uses 26,755 triangles, a 2K runtime atlas and an existing retargeted Humanoid idle. The 640 × 768 portrait render target and animation graph are released when setup closes.

The Unity Play Mode check runs in a disposable project copy with a unique product name prefixed by `KeeperQA-` to isolate preferences and saves. Run Unity with `-batchmode -projectPath <copy> -executeMethod TheLightHouse.Editor.KeeperFlowCheck.Run` and graphics enabled. It creates a disposable server account. Static binding checks across all acts complement the Act 1 smoke test. Full campaign replay, sustained frame pacing, memory and standalone release qualification remain open.
