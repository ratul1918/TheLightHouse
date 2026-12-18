# Phase 8 Unity render comparisons

The Editor comparisons use the same moving camera routes and a 2560 × 1398 output. The game state advances during the capture windows, so rain and actor positions can differ. These display copies were resized to 1100 pixels wide from Unity’s output.

| Preset and workload | Baseline | Optimized |
| --- | --- | --- |
| Low, Main Menu | Render | Render |
| Low, first ferry | Render | Render |
| Low, Act 3 storm | Render | Render |
| Low, Act 5 finale | Render | Render |
| Medium, Main Menu | Render | Render |
| Medium, first ferry | Render | Render |
| Medium, Act 3 storm | Render | Render |
| Medium, Act 5 finale | Render | Render |

## Native Metal player at 1280 × 720

| Workload | Baseline Low | Optimized Low | Baseline Medium | Optimized Medium |
| --- | --- | --- | --- | --- |
| Main Menu | Render | Render | Render | Render |
| Dawn ferry | Render | Render | Render | Render |
| Act 2 | Render | Render | Render | Render |
| Act 3 storm | Render | Render | Render | Render |
| Act 4 | Render | Render | Render | Render |
| Act 5 finale | Render | Render | Render | Render |

High and Ultra also rendered the two stress scenes at 1280 × 720. High storm · High finale · Ultra storm · Ultra finale

The native storm and finale spot checks showed the expected materials, rain, lamp cues and HUD. A saturated-magenta pixel check found no hits across the 28 native frames. The sample covers visible surfaces in the captured views and complements the player’s startup diagnostics. [Native diagnostic extracts](../standalone/)
