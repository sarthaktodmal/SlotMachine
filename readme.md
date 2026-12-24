# Unity Slot Machine

A 3-reel slot machine built in Unity.

## Overview

- Starting credits: **1000** | Bet range: **10–100** (step of 10)
- Match all 3 symbols on the middle row to win (`bet × multiplier`).
- **SPIN** or **Space** pulls the lever and spins the reels.
- **<** / **>** adjust the bet between spins.
- Running below the minimum bet triggers **GAME OVER** — press **R** to restart.

| Symbol | Payout | Chance |
| :--- | :--- | :--- |
| 7 | x2 | 22% |
| Cherry | x4 | 6% |
| Bell | x6 | 2% |
| BAR | x10 | 1% |

## Run the WebGL Build

```bash
cd Build/WebGL
python -m http.server 8000
```
Open `http://localhost:8000`.

To run from source, open the project in Unity, load `Assets/Scenes/Main.unity`, and press **Play**.

## Bonus Features

- Adjustable bet controls locked during spins.
- On-screen paytable with custom cel-shaded multiplier badges (`x2`, `x4`, `x6`, `x10`).
- 2-sprite handle pull animation synced with each spin.
- Cryptographic RNG (`RandomNumberGenerator.GetInt32`) with a `UnityEngine.Random` fallback for restricted runtimes.
- `GAME OVER` state with `R` to restart (only active when out of credits).

## Approach

- **UI Canvas & Masking:** Built the cabinet, background, handle, reels, and HUD inside a single `1920x1080` scaled `Canvas` so layout scales cleanly on WebGL and reels clip with `RectMask2D`.
- **Separation of Concerns:**
  - `SlotRng.cs` — RNG wrapper.
  - `ReelController.cs` — 5-slot strip, scrolling animation, validation.
  - `SlotMachine.cs` — credits, betting, staggered stops, payout logic, handle trigger, HUD.
- **Input Safety:** Button listeners bind in `OnEnable`/`OnDisable` and clear UI focus after clicks so pressing `Space` won't re-trigger the last clicked arrow button.

### Smooth Reel Scrolling

The first version swapped random sprites on a `WaitForSeconds(0.06f)` timer and snapped to the result on stop. That caused timer drift, repeated symbols popping back-to-back, and a flicker at the end.

- **5-slot recycled strip:** 3 visible slots (`+1`, `0`, `-1`) plus 2 hidden buffers (`+2`, `-2`) clipped by `RectMask2D`. No objects are created or destroyed while spinning.
- **Continuous scrolling:** One float `position` updates with `Time.deltaTime` — its fractional part shifts all 5 slots smoothly downward, while sprites only swap when `Mathf.FloorToInt(position)` crosses a symbol boundary.
- **No gaps or flicker:** Buffers keep symbols entering/exiting off-screen, even during the stop overshoot.
- **Deterministic stop & speed:** Forward steps to the RNG target plus duration-scaled full loops keep staggered reels (`1.0s`, `1.5s`, `2.0s`) spinning at the same visual speed.
- **Two-phase settle:** `EaseOutCubic` decelerates to `0.18` symbols past the payline, then `EaseOutQuad` settles back over `0.12s`. The index wraps after each stop so float precision never drifts.

### Weighted RNG Odds

Uniform random rolls across 4 symbols only hit a 3-of-a-kind `6.25%` of the time (`34.4%` RTP), which drains credits quickly. `SlotMachine.GenerateOutcome()` uses a weighted outcome table driven by `SlotRng`:

- **Outcome weights:** `winWeights = { 22, 6, 2, 1 }` and `loseWeight = 69` (`31%` win rate, `90%` RTP).
- **Frequent small wins, rare big wins:** Low multipliers (`x2`/`x4`) hit often enough to keep sessions engaging, while `x6`/`x10` stay rare.
- **No accidental extra wins:** Losing rolls pick random symbols and shift the last reel by a random non-zero offset only if all 3 happen to match.
- **Inspector-tunable:** Adjust `winWeights` and `loseWeight` directly on `SlotMachine` without changing code.

## Project Structure

```text
Assets/
  Animations/   # HandlePull clip & Animator Controller
  Prefabs/      # Reusable Reel prefab
  Scenes/       # Main scene
  Scripts/      # SlotRng.cs, ReelController.cs, SlotMachine.cs
  Sprites/      # Cabinet, symbols, handle, background, badges
  UI/           # UI assets
Build/
  WebGL/        # Uncompressed WebGL build
```