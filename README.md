# Last Light — Unity 6 Game Project

**Tagline:** *Find the truth. Get out alive.*  
**Engine:** Unity `6000.6.11f1` (Built-in Render Pipeline, Legacy Input Manager `activeInputHandler: 0`)  
**Repository Branch:** `main`

Last Light is a single-player first-person detective survival-puzzle game. You explore a dark crime scene with a flashlight, manage a 6-slot inventory, restore failing room power at physical Power Boxes using scarce batteries, collect key clues, and escape alive before the patrolling culprit spots and catches you.

---

## Team Members & Module Status

| Member | Student ID | System Ownership | Status on `main` |
| :--- | :--- | :--- | :--- |
| **M1 — زياد وائل السيد عباس** | `2023170246` | Mansion Levels (`Level01–03`), Walls/Lighting, Item & Culprit Spawns | Pending (test arena active in `Integration_M3_M4_M6.unity`) |
| **M2 — ياسمين محمد عبيد محمد** | `2023170698` | First-Person Player, Flashlight & World Pickup Raycast | Starter FPS `PlayerMovement` + `MouseLook` + `Flashlight` integrated |
| **M3 — يحيى محمد فتحي مدبولي** | `2023170705` | Clocks, Blackout Loop, `RoomLightsController` & `BatterySpot` Power Boxes | Merged (`origin/feature/m3-blackout-system`) + extended with Power Boxes |
| **M4 — سيف الدين محمد حسن** | `2023170283` | Culprit AI (Patrol, Vision, 4s Lose-Sight Chase, Speed Escalation) & Proximity Audio | Merged (`feature/m4-culprit-ai`) + lights-on wander & blackout speed boost |
| **M5 — عمر عبدالنبي جبر** | `2023170391` | Inventory System, Clues/Battery World Pickups & Level Spawner | Starter `HotbarInventory` (`IInventoryService`) integrated; world pickups pending |
| **M6 — سيف ضياء الدين محمد** | `2023170287` | Start Menu, HUD (`GameHUDController`), Icons, Pause & Game Over Flow | Merged (`origin/feature/member-6-ui`) + wired to shared events & Sprite icons |

---

## Everything Implemented & Connected So Far

### 1. Shared Core Contracts (`Game project/Assets/Scripts/Core/`)
- **`GameContracts.cs`** (`namespace LastLight.Core`):
  - `ItemType` (`Battery`, `KeyClue`, `DecoyClue`, `Flashlight`) and `GameState` (`Playing`, `Paused`, `LevelComplete`, `GameOver`).
  - `GameLayers`: `"Player"` tag, Layer 6 `"Wall"`, Layer 7 `"Interactable"`, and helper LayerMasks (`WallMask`, `InteractableMask`, `PickupRaycastMask`) synced with `ProjectSettings/TagManager.asset`.
  - `GameEvents`: `OnBlackoutStarted`, `OnLightsRestored`, `OnPlayerCaught`, `OnInventoryChanged`, `OnFeedbackMessage`, `OnInteractPrompt`.
  - `GameSessionState`: handles `Time.timeScale`, `Cursor.lockState`, `Cursor.visible`, and clean scene-load resets (`PrepareForSceneLoad`).
  - `GameServices`: shared runtime service registry (`IClockService Clock`, `IInventoryService Inventory`).
- **`ItemSpawnPoint.cs` & `LevelConfig.cs`**: shared spawn markers and per-level parameters (`requiredKeyClues`, `culpritBaseSpeed`, case text).

### 2. First-Person Player & Minecraft-Style Hotbar (`Assets/Scripts/Player/` & `Assets/Scripts/Inventory/`)
- **`PlayerMovement.cs`**: Lab 2 `CharacterController` movement (`3.0 m/s` with lights on, `2.5 m/s` during blackout) gated by `GameSessionState.IsGameplayActive`.
- **`MouseLook.cs`**: Lab 2 first-person look (`Mouse X` / `Mouse Y`, pitch clamped `-90..90`, locked cursor while playing).
- **`HotbarInventory.cs`**: implements `IInventoryService` with 6 hotbar slots:
  - Starts with **Flashlight** in Slot 1 (`Assets/Free-FlashLight/Prefabs/FlashLight.prefab` held in hand + `FlashlightBeam` SpotLight) and 1 starting **Battery** in Slot 2 (`HandBattery` visual).
  - Switch active slot with **`1`–`6`** number keys or the **Mouse Scroll Wheel**.
  - **Left Click** toggles the flashlight beam on/off when holding the flashlight, playing a click SFX (`SFX_UI_Click_Designed_Plastic_Metallic_Negative_Close_1.wav`).

### 3. Lighting, Blackout Loop & Power Boxes (`Assets/Scripts/Lighting/`)
- **`BlackoutSystem.prefab` (`GameClockManager.cs` + `RoomLightsController.cs`)**:
  - Tracks total `ElapsedTime` (`ElapsedMinutes`) and `LightTimer` (`60 s -> 0 s` while lights are on).
  - At `0 s`, shuts off all lights under `RoomLights` and dims ambient light (`BLACKOUT`), leaving only the player's flashlight cone, subtle visibility ring, and Power Box status lights.
  - **No automatic restore timer:** once lights go out, they stay off until the player physically restores power at a Power Box.
- **`BatterySpot.cs` (`PowerBox_Wall`, `PowerBox_North` in `Integration_M3_M4_M6.unity`)**:
  - Glows **Red** during blackout and **Green** when lights are on.
  - Walking within `2.5 m` during blackout prompts **`Press F or E to insert Battery`**, consumes 1 Battery from `HotbarInventory`, plays the breaker click SFX, restores room lights, and drives the Culprit back `>= 30 m`.

### 4. Culprit AI, Animations & Proximity Audio (`Assets/Scripts/Culprit/`)
- **`Culprit.prefab`** (root `Y = 0` pivot, `CharacterController`, unpacked `Killer2` model from `Toon Killers & Survivors`, two `AudioSource` components, no `Camera` or `AudioListener`).
- **`CulpritAnimator.controller`**: 3-state machine (`Idle`, `Walk` via `Walk.fbx`, `Run` via `Chase.fbx`) driven by Bools `isWalking` and `isRunning` (`Has Exit Time = false`).
- **`CulpritAI.cs`**:
  - Spawns at a `CulpritSpawns` marker `>= 30 m` from the player.
  - **Lights ON:** Wanders across patrol waypoints (`1.5 m/s` Walk) and chases on clear line-of-sight (`<= 2.5 m/s` Run).
  - **Lights OUT:** Moves faster (`2.2 m/s` patrol Walk, and `min(baseSpeed + 0.9 + 0.2 * ElapsedMinutes, 3.4 m/s)` Run chase).
  - **Vision & 4-Second Lose-Sight Rule:** Detects the player within `18 m` and `140°` FOV (or `2.5 m` close sense) unless blocked by Layer `Wall` (`Physics.Linecast`). Breaking sight behind a wall makes the Culprit sprint to your last seen spot and count `4.0 s` before returning to patrol.
  - **Catch:** Fires `GameEvents.RaisePlayerCaught()` once at `<= 1.0 m` with unobstructed sight.
- **`CulpritAudio.cs`**: plays `Assets/culbrit_walk.wav` pulses inside `20 m` (`volume = 1 - d/20`, `interval = max(0.3, 1.5 * d/20)`) and loops `culibert_is_near.wav` inside `10 m`; silences on power restore or catch.

### 5. Menus, Live HUD & Custom UI Icons (`Assets/Scripts/UI/` & `Assets/UI/Icons/`)
- **`MainMenuController.cs` (`StartMenu.unity`)**: resets cursor/time state cleanly; **Play** loads `Level01` if present in Build Settings or falls back to `Integration_M3_M4_M6`.
- **`GameHUDController.cs`**:
  - Displays live Light Timer / Blackout warning from `GameServices.Clock`.
  - Updates all 6 inventory slots with selection highlights, slot numbers, and **4 transparent `256x256` Sprite icons**:
    - `FlashlightIcon.png`, `BatteryIcon.png`, `KeyClueIcon.png`, `DecoyClueIcon.png`.
  - Displays `KEY CLUES: current / required`, Evidence panel (`Tab`), interaction progress bar (`OnInteractPrompt`), timed feedback messages, `Esc` Pause/Resume, and Game Over on `OnPlayerCaught`.

---

## Controls

| Action | Input | Notes |
| :--- | :--- | :--- |
| Move | `W` `A` `S` `D` | `3.0 m/s` with lights on, `2.5 m/s` in blackout |
| Look | `Mouse` | First-person look (`Esc` unlocks cursor) |
| Select Hotbar Slot | `1`–`6` or `Mouse Scroll Wheel` | Equips Flashlight / Battery / Clues in hand |
| Toggle Flashlight Beam | `Left Click` | Only when Flashlight is selected in hand |
| Insert Battery at Power Box | `F` or `E` | Must stand within `2.5 m` of a red `PowerBox` during blackout |
| Toggle Evidence Panel | `Tab` | Opens/closes collected clue details |
| Pause / Resume | `Esc` | Freezes time and unlocks cursor |
| Retry Scene (on Game Over) | `R` | Reloads current scene |
| Return to Main Menu | `M` | Loads `StartMenu.unity` and unlocks cursor |

---

## How to Open & Playtest in Unity (`6000.6.11f1`)
1. Open **`Game project/`** in Unity Hub (`6000.6.11f1`).
2. Check **File -> Build Settings**: `Assets/Scenes/StartMenu.unity` (`0`) and `Assets/Scenes/Integration_M3_M4_M6.unity` (`1`) are registered.
3. Open `Assets/Scenes/StartMenu.unity`, press **Play**, and click **Play**.
   - *(Tip: to trigger an immediate blackout without waiting 60 s, select `BlackoutSystem` in the Hierarchy during Play and right-click `GameClockManager` -> **Test: Force Blackout**.)*

---

## Project Layout

```text
.
├── .gitignore                        # Ignores Unity Library/, Temp/, Logs/, UserSettings/, IDE files
├── README.md
├── labs/                             # Course lab PDFs (Labs 1–6)
├── project idea/                     # High Concept, Gameplay HP2, Mechanics HP3 documents
├── the plan/                         # Team guide & integration/handoff notes
└── Game project/                     # Unity 6 project root
    ├── Assets/
    │   ├── Audios/                   # Near-threat Culprit warning audio
    │   ├── Free UI Click Sound Effects Pack/
    │   ├── Free-FlashLight/          # Held 3D Flashlight prefab + materials/textures
    │   ├── Materials/                # DarkFloor, DarkWall, BatteryPlaceholder
    │   ├── Prefabs/                  # BlackoutSystem.prefab, Culprit.prefab
    │   ├── Scenes/                   # StartMenu.unity, Integration_M3_M4_M6.unity, Test_M3/M6.unity
    │   ├── Scripts/
    │   │   ├── Core/                 # GameContracts.cs, ItemSpawnPoint.cs, LevelConfig.cs
    │   │   ├── Culprit/              # CulpritAI.cs, CulpritAudio.cs, CulpritAnimator.controller
    │   │   ├── Inventory/            # HotbarInventory.cs
    │   │   ├── Lighting/             # GameClockManager.cs, RoomLightsController.cs, BatterySpot.cs
    │   │   ├── Player/               # PlayerMovement.cs, MouseLook.cs
    │   │   └── UI/                   # GameHUDController.cs, MainMenuController.cs
    │   ├── TextMesh Pro/             # TMP Essentials resources & shaders
    │   ├── Toon Killers & Survivors/ # Culprit character model (Killer2) & Idle/Walk/Chase anims
    │   └── UI/Icons/                 # Sprite UI icons (Flashlight, Battery, KeyClue, DecoyClue)
    ├── Packages/
    └── ProjectSettings/
```

---

## Remaining Work for Full Game Completion
- **M1 (`زياد`):** Build `Level01.unity`, `Level02.unity`, and `Level03.unity` with `RoomLights`, `CulpritSpawns`, `PatrolPoints`, `PowerBox` stations, and `LevelConfig`, then replace `Integration_M3_M4_M6.unity` in Build Settings and delete temporary `Test_M3/M4/M6` scenes.
- **M5 (`عمر`) & M2 (`ياسمين`):** Add world pickup prefabs (`WorldItem` implementing `IWorldItem` on Layer `Interactable`), `E` raycast pickup / `Q` discard, random level spawner, and `ExitDoor` win/case-report completion screen (**M6**).
