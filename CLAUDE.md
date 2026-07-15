# Highway Havoc — Claude Code Instructions

Unity (C#) endless driving game for Windows PC. Beginner-friendly learning +
portfolio project. Developer: Aakash.

## Source of truth

1. `MDD.md` (Master Design Document, currently v1.3) defines the game. Read it
   before any feature work. If a request conflicts with the MDD, say so and ask
   before proceeding. Amendments are appended to MDD.md with version numbers.
2. `FEATURE_LOG.md` records what is built (Features 001–007) and what's next.
   Update it at the end of every completed feature.

## Workflow rules (established Features 001–007)

- One feature at a time. Complete it before starting another.
- BEFORE making changes: briefly explain the implementation plan.
- If an EXISTING system must change to support the feature, explain why FIRST,
  then change it. Never refactor unrelated code.
- AFTER implementing: list every created/modified/deleted file, explain how the
  new system works, and recommend the next feature.
- Do not rewrite working systems unless necessary.
- Prefer the simplest maintainable solution.

## Architecture invariants (do not violate)

- **No `Instantiate()`/`Destroy()` during gameplay loops.** Everything pooled
  via `SimplePool<T>` (prewarmed at Start). Menus may instantiate freely.
- **All lane occupants go through `LaneOccupancy`** (one shared registry).
  Dangerous things extend `LaneHazard`; collectibles extend `Collectible`
  (a LaneHazard with `IsDangerous=false, BlocksLanes=false`).
- **Fairness**: never block all 3 lanes (`WouldBlockAllLanes`), min clearances
  (`IsAreaClear`), forced breathing gaps. Traffic speed is UNIFORM (variation
  defaults to 0) so spawn-time fairness holds forever.
- **Lane geometry** comes ONLY from `Assets/Settings/LaneConfig.asset`
  (`LaneConfig` ScriptableObject). Never duplicate lane width.
- **Vehicle roster is data**: `VehicleData` assets + `VehicleDatabase.asset`
  in `Assets/Settings/Vehicles/`. Gameplay never references car names; it
  resolves `SaveManager.Data.selectedCarId` -> database -> `VehicleModelFactory`.
- **MDD v1.3: all 16 cars drive IDENTICALLY.** VehicleData's stat fields are
  Garage presentation only. Never wire them into gameplay.
- **Persistence** only via `SaveManager` typed helpers (`AddCoins`,
  `TrySpendCoins`, `TrySubmitHighScore`, `UnlockCar`, `SelectCar`,
  `UpdateMissionProgress`, `TryClaimMissionReward`, `RecordRunStats`,
  `SaveSettings`). Never touch the JSON or `Data` fields
  directly from gameplay/UI when a helper exists. Saves live in
  `Application.persistentDataPath` (JSON, atomic writes) — never in Assets/.
- **Time**: gameplay runs on SCALED time (so `Time.timeScale = 0` freezes the
  whole world — that IS the game-over/pause mechanism). UI/fades use UNSCALED
  time. Preserve this split.
- **Configurable over hardcoded**: gameplay values are `[SerializeField]`
  Inspector fields with `[Tooltip]`s, or ScriptableObject assets.
- **Managers/Spawners split**: Managers own lifecycle (pools, despawn sweeps);
  Spawners own policy (when/where/fairness). Follow this for new systems.
- **Singletons** (`SaveManager`, `SceneLoader`) self-bootstrap on first access
  with `DontDestroyOnLoad`; never hand-place them in scenes.
- **Art is never physical**: procedural model parts get their colliders
  stripped; the single gameplay collider lives on the object root (trigger).
  Player has the only Rigidbody (kinematic).
- **Materials** via `SimpleMaterialLibrary.Get(color)` (batched, URP/Standard
  fallback).

## Scenes & editor tooling

- Scenes are GENERATED, not hand-edited: `Tools > Highway Havoc > Create
  Project Scenes` (`Assets/Editor/ProjectSceneBuilder.cs`) rebuilds
  MainMenu.unity and Gameplay.unity with all wiring (persistent listeners) and
  registers Build Settings. It also runs `VehicleDatabaseBuilder.EnsureDatabase()`.
- When a feature adds scene objects/wiring, extend ProjectSceneBuilder — then
  tell the user to re-run the menu item. Manual Inspector tweaks the user made
  will be overwritten by regeneration; warn them.
- `Tools > Highway Havoc > Create Vehicle Database` regenerates the 16
  VehicleData assets from the authored table in
  `Assets/Editor/VehicleDatabaseBuilder.cs` (re-running resets balance edits
  made on the assets).

## Code style

- Namespaces: `HighwayHavoc.{Core,Player,Vehicles,Traffic,Collectibles,
  Environment,SaveSystem,UI,EditorTools}` matching folders under
  `Assets/Scripts/`.
- Readable over clever. XML doc comments on classes explaining the WHY and the
  design decision, `[Tooltip]` on every Inspector field. Single responsibility
  per script.
- Legacy UI Text (not TextMeshPro) for placeholder UI — don't introduce TMP
  until the real UI art pass.
- String IDs (e.g. `car_vw_new_beetle`) for cars/missions, never indices.

## Testing a change

Unity must compile with zero errors/warnings introduced. After scene-affecting
changes: regenerate scenes, enter Play Mode from MainMenu, verify Play ->
Gameplay -> crash x3 -> Game Over -> Restart round-trips. There is no automated
test suite; reason carefully about edge cases (pool exhaustion, timeScale=0,
corrupt saves).

## Current state / next up

Features 001–009 complete (see FEATURE_LOG.md). 008 added the progression
loop (session/bank coins, stats, high scores, mission framework via static
MissionManager + Report* events — gameplay never contains mission logic).
009 added AudioManager (procedural placeholder tones until real clips are
assigned in the Inspector), SettingsUI (applies + persists immediately;
reused by the pause menu), PauseMenuController (ESC, per the MDD),
StatisticsUI, camera shake, and the polish pass. ONE CLASS PER FILE for
every MonoBehaviour/ScriptableObject — Unity silently breaks scene bindings
otherwise (see the 2026-07-09 bugfix entry). Remaining roadmap: Feature 010
— Credits + release pass (real audio clips, real car models via the
VehicleData prefab seam, TMP swap, final build).
