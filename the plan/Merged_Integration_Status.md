# Last Light — Integrated Branch Summary (M3 + M4 + M6)

**Branch:** `main` (local integration merge of `origin/feature/m3-blackout-system`, `feature/m4-culprit-ai`, and `origin/feature/member-6-ui`)  
**Unity Version:** `6000.6.11f1`

---

## 1. What Was Merged & Connected

### Branches Merged Into `main`
- **`origin/feature/m3-blackout-system` (`8c49bb3`)**: `GameClockManager.cs`, `RoomLightsController.cs`, `BlackoutSystem.prefab`, `Test_M3.unity`
- **`feature/m4-culprit-ai` (`3683a40`)**: `CulpritAI.cs`, `CulpritAudio.cs`, `CulpritAnimator.controller`, `Culprit.prefab`, `CulpritTestHarness.cs`, `Test_M4.unity`, `Toon Killers & Survivors/`, audio clips, `the plan/M4_Culprit_Handoff.md`
- **`origin/feature/member-6-ui` (`a3d80a5`)**: `GameHUDController.cs`, `MainMenuController.cs`, `StartMenu.unity`, `Test_M6.unity`, `TextMesh Pro/`

### Live Cross-System Connections Implemented
1. **[GameHUDController.cs](../Game%20project/Assets/Scripts/UI/GameHUDController.cs) <-> M3 (`GameServices.Clock`, `GameEvents`)**
   - Reads `GameServices.Clock.LightTimer` and `GameServices.Clock.IsBlackout` every frame to drive the HUD timer (`LIGHTS: Xs` / `BLACKOUT! Press F`).
   - Displays feedback banners on `OnBlackoutStarted`, `OnLightsRestored`, and `OnFeedbackMessage`.
2. **[GameHUDController.cs](../Game%20project/Assets/Scripts/UI/GameHUDController.cs) <-> M4 (`GameEvents.OnPlayerCaught`)**
   - Subscribes to `OnPlayerCaught`: freezes gameplay via `GameSessionState.SetState(GameState.GameOver)`, hides interaction/evidence overlays, unlocks cursor, shows Game Over banner (`Press R to Retry | M for Menu`), and handles `R` / `M` scene transitions safely.
3. **[GameHUDController.cs](../Game%20project/Assets/Scripts/UI/GameHUDController.cs) <-> M5 & M2 (`GameServices.Inventory`, `GameEvents`)**
   - Already subscribed to `OnInventoryChanged` (updates all 6 slots, selected slot highlight, `KEY CLUES: current / required`, and `EvidencePanel` text) and `OnInteractPrompt` (shows/hides prompt + slider bar).
   - `Tab` toggles Evidence View; `Esc` toggles Pause (`GameSessionState`).
4. **[MainMenuController.cs](../Game%20project/Assets/Scripts/UI/MainMenuController.cs) & [EditorBuildSettings.asset](../Game%20project/ProjectSettings/EditorBuildSettings.asset)**
   - Registers `Assets/Scenes/StartMenu.unity` (index `0`) and `Assets/Scenes/Integration_M3_M4_M6.unity` (index `1`).
   - Clicking **Play** in `StartMenu.unity` resets cursor/time state and loads `Level01` if present in Build Settings, or falls back cleanly to `Integration_M3_M4_M6`.
5. **Combined Test Scene: [Integration_M3_M4_M6.unity](../Game%20project/Assets/Scenes/Integration_M3_M4_M6.unity)**
   - Combines M6's `GameHUD_Canvas` + `GameHUDManager`, M3's `BlackoutSystem.prefab` + `RoomLights` (`RoomLight_South`, `RoomLight_North`), and M4's `Culprit.prefab` + `CulpritSpawns` + `Floor` (`Layer = Wall`) + `Wall` (`Layer = Wall`) + `DummyPlayer` (`Tag = Player` + `TestFlashlight`).

---

## 2. How to Test the Connected Loop in Unity
1. Open `Assets/Scenes/StartMenu.unity` and press **Play** -> click **Play** button -> loads `Integration_M3_M4_M6`.
2. Watch M6's top-left timer count down from `LIGHTS: 60s` *(or select `BlackoutSystem` in Hierarchy during Play and right-click `GameClockManager` -> `Test: Force Blackout` to test immediately)*.
3. When Blackout triggers (`0s`): M3 turns off `RoomLights`, M6 updates timer to `BLACKOUT! Press F`, M4's `Culprit` begins patrolling -> spots `DummyPlayer` -> sprints (`Chase.fbx`) with `culbrit_walk.wav` and `culibert_is_near.wav`.
4. Press **`F`** to restore lights (`mockBatteries = 2`): M3 restores `RoomLights` + resets timer to `60s`, M6 shows feedback, and M4's `Culprit` retreats `>= 30 m` to `Idle`.
5. Let `Culprit` reach `<= 1.0 m` in open sight -> M4 fires `OnPlayerCaught` -> M6 triggers Game Over -> press **`R`** to retry or **`M`** to return to `StartMenu`.

---

## 3. Remaining Branches Not Yet Committed by Teammates
- **M1 (`زياد`)**: `Level01–03.unity` scenes (once ready, replace `Integration_M3_M4_M6` in Build Settings and delete `Test_M3/M4/M6` + `Integration_M3_M4_M6`).
- **M2 (`ياسمين`)**: `Player.prefab` (First-person movement, mouse look, `Spot Light` flashlight, `E` raycast pickup — replace `DummyPlayer`).
- **M5 (`عمر`)**: `InventorySystem.prefab` (`InventoryManager` implementing `IInventoryService` + `WorldItem` clues/batteries + `LevelItemSpawner`).
