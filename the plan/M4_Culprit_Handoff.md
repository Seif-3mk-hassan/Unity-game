# Last Light — Member 4 (Culprit AI & Audio) Handoff Summary

**Owner:** Member 4 — `سيف الدين محمد حسن` (`2023170283`)  
**Branch:** `feature/m4-culprit-ai`  
**Unity Version:** `6000.6.11f1` (Input Handling: Legacy Input Manager, `activeInputHandler: 0`)  
**Compatibility Baseline:** Uses [GameContracts.cs](../Game%20project/Assets/Scripts/Core/GameContracts.cs) (`LastLight.Core`), [LevelConfig.cs](../Game%20project/Assets/Scripts/Core/LevelConfig.cs), and [TagManager.asset](../Game%20project/ProjectSettings/TagManager.asset).

---

## 1. Purpose of This File (For Other Teammates & AI Agents)
Read this document before integrating **M1 (Mansion/Level01–03)**, **M2 (Player/Flashlight)**, **M3 (Clocks/Blackout)**, **M5 (Inventory/Pickups)**, or **M6 (HUD/Exit/Menus)** with Member 4's Culprit system. All runtime scripts below follow **course Lab 1–6 patterns** (`CharacterController`, `Transform[]` waypoints, `Vector3.Distance`, `LayerMask`, `AudioSource`, `Canvas` + `UI.Text`, `SceneManager`, and `Animator` booleans) and avoid un-taught `UnityEngine.AI` / `NavMesh` APIs.

---

## 2. Delivered Files (What Was Built)

### Permanent M4 Deliverables (Keep for `Level01–03`)
| File | Role |
| :--- | :--- |
| `Game project/Assets/Prefabs/Culprit.prefab` | Root `Culprit` prefab (`Y = 0` feet pivot, `CharacterController`, two `AudioSource` components, `CulpritAI`, `CulpritAudio`, unpacked `Killer2` child mesh with `Animator`—**no `Camera` and no `AudioListener`**). |
| `Game project/Assets/Scripts/Culprit/CulpritAI.cs` | Blackout-activated state logic, `>= 30 m` spawn selection, waypoint patrol, line-of-sight sprint chase, 4-second lose-sight reset, time-scaled speed, and wall-safe catch. |
| `Game project/Assets/Scripts/Culprit/CulpritAudio.cs` | Dual-clip proximity sound system (`walkAudio` + `nearAudio`) synced to distance and blackout/catch events. |
| `Game project/Assets/Scripts/Culprit/CulpritAnimator.controller` | 3-state `AnimatorController` (`Idle`, `Walk`, `Run`) controlled by Bools `isWalking` and `isRunning` (`Has Exit Time = false`). |
| `Game project/Assets/culbrit_walk.wav` | Footstep audio clip (`0.51 s`) played via `CulpritAudio.walkAudio`. |
| `Game project/Assets/Audios/Character/Surfaces/Scrapes/culibert_is_near.wav` | Near-threat warning loop (`1.89 s`) played via `CulpritAudio.nearAudio`. |
| `Game project/Assets/Toon Killers & Survivors/` | Imported Asset Store character pack (`Killer2`, `Idle.fbx`, `Walk.fbx`, `Chase.fbx`, materials/textures). Demo scripts were unpacked/stripped off `Culprit.prefab`. |

### Temporary Test-Only Files (Do NOT Ship in Final `Level01–03` / Build Settings)
| File | Role | When to Remove |
| :--- | :--- | :--- |
| `Game project/Assets/Test_M4.unity` | Standalone test scene (`Floor`, `Wall`, `DummyPlayer`, `CulpritSpawns`, `Culprit`, `M4_DebugCanvas`, `TestHarness_M4`). | Delete (or exclude from Build Settings) once M4 is verified inside M1's `Level01`. |
| `Game project/Assets/Scripts/Culprit/CulpritTestHarness.cs` | Implements mock `IClockService`, `K` blackout toggle, `0–6` mock minute hotkeys, `WASD` `DummyPlayer` movement, `R` scene reload, and debug `UI.Text` HUD. | Delete once M3's real clock and M2's real `Player.prefab` are active in `Level01–03`. |

*(Cleanup already completed: temporary `Assets/Audio/culprit_step.wav`, `Assets/Editor/TempSetupM4.cs`, `Footsteps - Essentials/`, and unused `Scrape_WOOD_*` clips were removed.)*

---

## 3. How `CulpritAI` Works (`LastLight.Culprit.CulpritAI`)

1. **Before Blackout (`!isHunting`):**
   - On `Start()`, reads `LevelConfig.Active.culpritBaseSpeed` if present (default `1.8f`), resolves `Player` via `GameLayers.PlayerTag` (`"Player"`), resolves `"CulpritSpawns"` children if `spawnPoints` is empty, and resolves optional `"PatrolPoints"` children if `patrolPoints` is empty.
   - Warps to a `spawnPoints` marker at `Vector3.Distance >= 30 m` (`minSpawnDistance = 30f`) from the player (falls back to farthest marker with a warning if no marker reaches `30 m`).
   - Faces the player horizontally, plays **`Idle`** (`isWalking = false`, `isRunning = false`), and stays motionless.
2. **During Blackout (`GameEvents.OnBlackoutStarted` -> `isHunting = true`):**
   - **Searching / Patrol (`isChasingPlayer == false`):**
     - Walks between `patrolPoints` (or `spawnPoints` if `PatrolPoints` is not present) at `patrolWalkSpeed = 1.6f` using `Walk.fbx` (`isWalking = true`, `isRunning = false`).
     - Advances randomly to another waypoint on arrival (`<= 1.0 m`) or if blocked against a wall for `>= 1.5 s`.
   - **Line-of-Sight Detection (`CheckLineOfSight()`):**
     - Sees the player when `distance <= 18 m` (`sightRange`), horizontal angle `<= 70 deg` (`fieldOfView = 140 deg`) OR within `2.5 m` (`closeSenseRange`), **and** `!Physics.Linecast(eyePos, playerChestPos, wallLayer, QueryTriggerInteraction.Ignore)` (auto-defaults `wallLayer` to `GameLayers.WallMask`, Layer 6 `"Wall"`).
   - **Running Chase (`isChasingPlayer == true`):**
     - Switches to `Run` state (`Chase.fbx`, `isRunning = true`) and moves via `CharacterController.Move` toward the player (or `lastSeenPosition` when sight breaks) with downward grounding (`motion.y = -2f`).
     - Speed formula while chasing: `min(baseSpeed + runSpeedBonus + speedPerMinute * ElapsedMinutes, maxRunSpeed)` (defaults: `baseSpeed = 1.8`, `runSpeedBonus = 0.8`, `speedPerMinute = 0.2`, `maxRunSpeed = 3.2`).
     - Reads `GameServices.Clock.ElapsedMinutes` if M3 is registered; otherwise uses `fallbackElapsedMinutes`.
   - **4-Second Lose-Sight Rule:**
     - While `canSeePlayer == false`, runs to `lastSeenPosition` and increments `lostSightTimer`.
     - If `lostSightTimer >= 4.0 s` (`loseSightDuration`), drops chase (`isChasingPlayer = false`), picks a new patrol waypoint, and returns to `Walk` patrol. Seeing the player again resets `lostSightTimer = 0f`.
3. **Catch (`GameEvents.OnPlayerCaught`):**
   - Fires `GameEvents.RaisePlayerCaught()` strictly **once** when `isHunting && currentDistanceToPlayer <= 1.0f` (or `OnTriggerEnter` with `"Player"`) **and** `!Physics.Linecast(..., wallLayer)`.
4. **Lights Restored (`GameEvents.OnLightsRestored`):**
   - Stops chasing/patrolling immediately, resets `isWalking = false`, `isRunning = false`, warps back to a `>= 30 m` spawn point, and returns to `Idle`.
5. **Pause / End-State Safety:**
   - Every frame checks `GameSessionState.IsGameplayActive`. When paused, Game Over, or Level Complete, `CulpritAI` stops moving and sets animations to `Idle`.

---

## 4. How `CulpritAudio` Works (`LastLight.Culprit.CulpritAudio`)
Uses two `AudioSource` components (`spatialBlend = 0f`, `playOnAwake = false`):
- **`walkAudio` (`culbrit_walk.wav`):** Plays whenever `isHunting && d <= 20 m` with `volume = Mathf.Clamp01(1f - d / 20f)` and interval `Mathf.Max(0.3f, 1.5f * d / 20f)` seconds.
- **`nearAudio` (`culibert_is_near.wav`):** Loops while `isHunting && d <= 10 m` with `volume = Mathf.Clamp01(1f - d / 10f)`; stops immediately when `d > 10 m`.
- Both audio sources silence immediately when `!GameSessionState.IsGameplayActive`, `!isHunting`, on `GameEvents.OnLightsRestored`, or on `GameEvents.OnPlayerCaught`.

---

## 5. Integration Requirements for Other Team Members / AI Agents

### For M1 (`زياد` — Levels & Scenes)
- Drop `Assets/Prefabs/Culprit.prefab` into `Level01`, `Level02`, and `Level03`.
- Set `LevelConfig.culpritBaseSpeed` (`1.8` / `2.0` / `2.2`).
- Create an empty object named **`CulpritSpawns`** with **3+ child transforms** at `Y = 0` at least **`30 m`** away from `PlayerStart` *(auto-resolved by name)*.
- Optional: Create an empty object named **`PatrolPoints`** with child transforms across rooms/corridors *(if omitted, `CulpritAI` patrols between `CulpritSpawns` automatically)*.
- Put all solid walls and floors on Layer **`Wall`** (Layer 6, `TagManager.asset`) so Culprit vision (`Physics.Linecast`) and `CharacterController` collisions work cleanly around rooms; keep doorways `>= 1.6 m` wide (`Culprit` radius is `0.4 m`).
- Exclude `Test_M4.unity` from Build Settings.

### For M2 (`ياسمين` — Player)
- Keep `Player.prefab` root tagged **`Player`** (`GameLayers.PlayerTag`) with root pivot at `Y = 0`. Do not rename or remove that tag.

### For M3 (`يحيى` — Clock & Blackout)
- Register your clock service into `GameServices.Clock = this;` (implementing `IClockService.ElapsedMinutes`).
- Fire `GameEvents.RaiseBlackoutStarted()` when `LightTimer` reaches `0`, and `GameEvents.RaiseLightsRestored()` when the player spends a battery with `F`.

### For M6 (`سيف ضياء` — HUD, Exit, Menus)
- Subscribe to `GameEvents.OnPlayerCaught` to trigger Game Over UI and call `GameSessionState.SetState(GameState.GameOver)`.
- Always call `GameSessionState.PrepareForSceneLoad(...)` before `SceneManager.LoadScene(...)` on retry/next level.
