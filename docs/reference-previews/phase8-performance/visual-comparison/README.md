# Phase 8 Unity render comparisons

The Editor comparisons use the same moving camera routes and a 2560 × 1398 output. The game state advances during the capture windows, so rain and actor positions can differ. These display copies were resized to 1100 pixels wide from Unity’s output.

| Preset and workload | Baseline | Optimized |
| --- | --- | --- |
| Low, Main Menu | [Render](editor-baseline-Low-MainMenu.jpg) | [Render](editor-optimized-Low-MainMenu.jpg) |
| Low, first ferry | [Render](editor-baseline-Low-Act1.jpg) | [Render](editor-optimized-Low-Act1.jpg) |
| Low, Act 3 storm | [Render](editor-baseline-Low-Act3.jpg) | [Render](editor-optimized-Low-Act3.jpg) |
| Low, Act 5 finale | [Render](editor-baseline-Low-Act5.jpg) | [Render](editor-optimized-Low-Act5.jpg) |
| Medium, Main Menu | [Render](editor-baseline-Mac-MainMenu.jpg) | [Render](editor-optimized-Mac-MainMenu.jpg) |
| Medium, first ferry | [Render](editor-baseline-Mac-Act1.jpg) | [Render](editor-optimized-Mac-Act1.jpg) |
| Medium, Act 3 storm | [Render](editor-baseline-Mac-Act3.jpg) | [Render](editor-optimized-Mac-Act3.jpg) |
| Medium, Act 5 finale | [Render](editor-baseline-Mac-Act5.jpg) | [Render](editor-optimized-Mac-Act5.jpg) |

## Native Metal player at 1280 × 720

| Workload | Baseline Low | Optimized Low | Baseline Medium | Optimized Medium |
| --- | --- | --- | --- | --- |
| Main Menu | [Render](player-baseline-Low-MainMenu.jpg) | [Render](player-optimized-Low-MainMenu.jpg) | [Render](player-baseline-Mac-MainMenu.jpg) | [Render](player-optimized-Mac-MainMenu.jpg) |
| Dawn ferry | [Render](player-baseline-Low-Act1.jpg) | [Render](player-optimized-Low-Act1.jpg) | [Render](player-baseline-Mac-Act1.jpg) | [Render](player-optimized-Mac-Act1.jpg) |
| Act 2 | [Render](player-baseline-Low-Act2.jpg) | [Render](player-optimized-Low-Act2.jpg) | [Render](player-baseline-Mac-Act2.jpg) | [Render](player-optimized-Mac-Act2.jpg) |
| Act 3 storm | [Render](player-baseline-Low-Act3.jpg) | [Render](player-optimized-Low-Act3.jpg) | [Render](player-baseline-Mac-Act3.jpg) | [Render](player-optimized-Mac-Act3.jpg) |
| Act 4 | [Render](player-baseline-Low-Act4.jpg) | [Render](player-optimized-Low-Act4.jpg) | [Render](player-baseline-Mac-Act4.jpg) | [Render](player-optimized-Mac-Act4.jpg) |
| Act 5 finale | [Render](player-baseline-Low-Act5.jpg) | [Render](player-optimized-Low-Act5.jpg) | [Render](player-baseline-Mac-Act5.jpg) | [Render](player-optimized-Mac-Act5.jpg) |

High and Ultra also rendered the two stress scenes at 1280 × 720. [High storm](player-optimized-PC-Act3.jpg) · [High finale](player-optimized-PC-Act5.jpg) · [Ultra storm](player-optimized-Ultra-Act3.jpg) · [Ultra finale](player-optimized-Ultra-Act5.jpg)

The native storm and finale spot checks showed the expected materials, rain, lamp cues and HUD. A saturated-magenta pixel check found no hits across the 28 native frames. The sample covers visible surfaces in the captured views and complements the player’s startup diagnostics. [Native diagnostic extracts](../standalone/)
