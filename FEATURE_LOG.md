# Highway Havoc — Feature Log

The complete build history. Claude Code: read this to know exactly what exists;
append an entry when a feature is completed.

## ✅ Feature 001 — Project Foundation
- Folder structure (`Assets/Scripts/{Core,Player,Vehicles,Traffic,Collectibles,
  Environment,SaveSystem,UI}`, Audio, UI, Prefabs, Materials, Scenes, Art, Editor).
- `SaveManager` (self-bootstrapping singleton, JSON in persistentDataPath,
  atomic writes, corrupt-file backup, save-version field, typed helpers) +
  `SaveData` model (coins, top-10 high scores, unlocked/selected car, mission
  progress, settings). Fresh saves own + select the starter Beetle
  (`GameConstants.StarterCarId`), enforced in one factory + a load-time repair.
- `SceneLoader` (singleton, fade-to-black on UNSCALED time, async loads,
  `SceneNames` constants). `MainMenuController` (7 buttons), `GameplayController`.
- `ProjectSceneBuilder` editor tool generates both scenes + Build Settings.
- Settings model matches MDD exactly (3 volumes + fullscreen).

## ✅ Feature 002 — Player Driving System
- `PlayerController` (orchestrator), `PlayerMovement` (3-lane arrow-key
  switching via SmoothDamp + auto-forward), `PlayerData` (session lives/coins/
  distance — distance IS the score), `SpeedProgression` (linear ramp 12→40 m/s
  @ 0.25 m/s², Inspector-tunable, scaled time).
- `IsometricCameraController` (rotation set once — never rotates; SmoothDamp
  follow in LateUpdate; lateral follow weight; ortho toggle).
- `VehicleModelFactory` seam between gameplay and car art. `GameplayHUD`
  (speed/distance/lives/coins).

## ✅ Feature 003 — Infinite Highway
- `LaneConfig` ScriptableObject (`Assets/Settings/LaneConfig.asset`) — THE
  lane-geometry source for player + road + traffic.
- `RoadManager` (pool of 8×60 m segments, Queue-based recycle rear→front at
  30 m behind, zero runtime instantiation), `RoadSegment` (+
  `RandomizableDecoration` — trees/signs re-roll placement on recycle),
  `RoadSegmentBuilder` (asphalt, shoulders, phase-aligned dashes, edge lines,
  guard rails + posts, grass, trees, signs; `RoadSegmentSettings` on the
  manager).
- `EnvironmentManager` (grid-snapped mountains/hills for pool-free parallax,
  linear fog tuned to hide segment pop-in, sky color).
- `SimpleMaterialLibrary` (shared batched materials, URP/Standard fallback).

## ✅ Feature 004 — Traffic & Obstacles
- `SimplePool<T>` (generic prewarmed pool; dry pool = skipped spawn + warning).
- `LaneHazard` base (lane + half-length footprint) + `LaneOccupancy` — the ONE
  shared fairness registry. `IsAreaClear` (edge-to-edge clearance),
  `WouldBlockAllLanes` (±window, guaranteed escape lane).
- `TrafficVehicle` (straight, +Z, never rotates/changes lanes) +
  `TrafficVehicleModels` (compact/sedan/SUV/pickup/box truck, size + palette
  variation). `TrafficManager` (per-category pools, UNIFORM speed 8 m/s —
  variation defaults 0 to keep fairness permanent, despawn 35 m behind) +
  `TrafficSpawner` (distance slots 18–40 m, random-order lane tries, max 4
  consecutive then forced gap).
- `StaticObstacle` + `ObstacleModels` (cone, pothole) + `ObstacleManager` +
  `ObstacleSpawner` (slots 35–80 m, max 2 consecutive).
- Known cosmetic limitation: moving trucks can pass over static obstacles/
  coins in their lane over time (spawn-time fairness only).

## ✅ Feature 005 — Collision, Lives & Game Over
- `PlayerCollisionDetector` (kinematic Rigidbody + trigger hitbox ~10% smaller
  than visual; hazards identified by LaneHazard component, not layers).
- `PlayerHealth` (invincibility 2 s guarantees 1 crash = 1 life;
  `SpeedMultiplier` crash slowdown 0→1 over 1.2 s; ≤2.5 m knockback; `OnDied`).
- `DamageFlash` (renderer blinking). Hazard pooled roots got trigger
  BoxColliders (sized per category).
- `GameOverController`: death → `Time.timeScale = 0` freezes EVERYTHING
  (all gameplay is scaled-time by design); panel with distance/coins/
  placeholder high score; Restart/Main Menu = scene reload via SceneLoader
  (resets everything by construction). `GameplayController` defensively
  restores timeScale.

## ✅ Feature 006 — Coins & Power-ups
- `Collectible` base = LaneHazard with `IsDangerous=false, BlocksLanes=false`
  (registered in occupancy so hazards avoid them; ignored by fairness rule and
  collision detector). Self-pickup via own OnTriggerEnter, shrink animation,
  pool return. `CollectibleModels` (coin disc, shield orb, magnet horseshoe).
- `Coin` (spins; `PlayerData.AddCoins`), `ShieldPowerup`, `MagnetPowerup`.
- Shield lives INSIDE `PlayerHealth.TakeHit()`: consumes instead of a life,
  reuses the existing invincibility + flash. Blue pad visual while held.
- `CoinMagnet` on player (6 s, 9 m radius, 22 m/s MoveTowards over the
  manager's live coin list; collection stays the normal contact flow).
- `CollectibleManager` (pools 30/3/3) + `CollectibleSpawner` (coin trails 3–6
  @ 2.6 m spacing, slots 30–70 m; power-ups 180–320 m; per-position clearance
  checks, blocked positions skipped). HUD: SHIELD / MAGNET countdown top-right.

## ✅ Feature 007 — Garage, Car Database & Vehicle Selection (+ MDD v1.3)
- `VehicleData` SO (id, name, desc, cost, unlockOrder, silhouette, stat fields,
  category/rarity) + `VehicleDatabase` SO. `VehicleDatabaseBuilder` editor tool
  authors all 16 assets in `Assets/Settings/Vehicles/` (re-run resets balance).
- `VehicleSilhouettes`: 16 recognizable procedural cars (tilted-cube slopes,
  sphere bodies, parameterized wings; iconic colors; no branding). Replaced/
  deleted `BeetlePlaceholderModel`.
- `GarageManager` static service over SaveManager (`TryPurchase` =
  TrySpendCoins + UnlockCar + auto-SelectCar). `GarageUI` carousel panel in
  MainMenu (hides MenuRoot; name/desc/stats/price/status/coins; contextual
  Buy/Select; Back) + `VehiclePreview` rotating world-space turntable.
- Gameplay spawn: selectedCarId → database → factory. **MDD v1.3:** stat
  fields are presentation-only; modifier application removed from
  PlayerController/SpeedProgression/PlayerMovement — all cars identical.

## 🛠 Bugfix — One class per file (2026-07-09)
- Unity failed to bind scene components whose class name didn't match the .cs
  file name ("The referenced script (Unknown) on this Behaviour is missing!"),
  which silently disabled ALL spawning (no traffic/obstacles/collectibles).
- Split into their own files: `LaneOccupancy` (from LaneHazard.cs),
  `ObstacleSpawner` (from ObstacleManager.cs), `CollectibleSpawner` (from
  CollectibleManager.cs), `ShieldPowerup`/`MagnetPowerup` (from Coin.cs),
  `VehiclePreview` (from GarageUI.cs), `VehicleDatabase` (from VehicleData.cs),
  `RandomizableDecoration` (from RoadSegment.cs). No logic changes.
- Deleted stale `Assets/Settings/VehicleDatabase.asset` (rebound to the moved
  class); regenerated by `EnsureDatabase()` on next scene build. RULE going
  forward: every MonoBehaviour/ScriptableObject gets its own matching file.

## ✅ Feature 008 — Progression System (economy, saves, high scores, missions, stats)
- **Economy split**: SESSION coins in `PlayerData` (HUD, resets with scene);
  BANK coins in `SaveManager.Data.coins` (Garage, purchases). Game Over
  auto-transfers session -> bank (`AddCoins`), no claim button.
- **Save extension** (v2, backward compatible): `PlayerStatistics` block
  (total distance/coins/runs/crashes/shields/magnets, longest run, best
  distance, best coin run, play time — written ONLY by `RecordRunStats`, one
  call per run); `MissionProgressEntry` gained `progress` + `rewardClaimed`.
  New helpers: `UpdateMissionProgress` (max semantics, optional deferred
  save), `TryClaimMissionReward` (THE no-double-claim gate), `ResetMission`
  (repeatables), `VehiclesOwned` (derived from unlockedCarIds — never stored).
- **High scores live**: Game Over submits distance, panel shows Distance /
  Coins Earned / Bank / Best Distance / "NEW BEST!"; new `HighScoresUI` menu
  screen shows the saved Top 10.
- **Missions**: `MissionData`/`MissionDatabase` SOs + `MissionDatabaseBuilder`
  (32 authored missions, `Assets/Settings/Missions/`). Static `MissionManager`
  (GarageManager pattern): event-driven Report* API, per-type mission lists,
  in-memory progress with one save at run end (completions save instantly).
  13 mission types; adding a type = enum value + one switch case.
  `MissionRunTracker` (player) is the only gameplay object aware of missions:
  observes PlayerData events + throttled distance/time reports (10 m / 1 s).
  `MissionsUI` menu screen (scroll list, progress bars, CLAIM buttons,
  COMPLETED badges) + `MissionHUD` (live mission line + animated popup).
- **Session events**: `PlayerData` gained shields/magnets/crashes counters and
  C# events; `PlayerHealth`/`ShieldPowerup`/`MagnetPowerup` record into it
  (1 line each). `GarageManager.TryPurchase` reports purchases to missions.
- **Garage economy**: Part 5 prices (300 -> 25 000, new unlock order) in
  `VehicleDatabaseBuilder`; stats render as 1-5 stars (visual only, MDD v1.3);
  BUY disabled + "Not Enough Coins" when unaffordable; bank balance shown.
- Verified: no Feature 007 gameplay modifiers remain (grep of Player/ — only
  the crash SpeedMultiplier mechanic, which is not a car stat).
- Scene builder now also generates the mission database, Missions + High
  Scores panels, mission HUD/popup, run tracker, and verifies required assets.

## ✅ Feature 009 — Polish, Audio, Settings & Player Experience
- **Audio**: `AudioManager` (Core) — self-bootstrapping singleton, scene-placed
  for Inspector-assignable clips; one music + one SFX channel; volumes =
  saved master × music/sfx. EMPTY clip slots get PROCEDURAL placeholder tones
  (`ToneSynth`: blips/jingles/noise/looping pads) so the game is fully audible
  with zero audio files. `UIClickSound` on every generated button. Hook sites:
  coin/shield/magnet pickups, crashes, purchase/select/error, mission complete,
  reward claim, game over vs NEW BEST fanfare, menu/gameplay music.
- **Settings**: `SettingsUI` (menu + pause variants, same script) — volume
  sliders, fullscreen, resolution cycle, quality cycle, Reset Progress with
  confirmation (menu only). Applies immediately (`AudioManager.ApplyVolumes` +
  `SettingsApplier`) and persists immediately (`SaveSettings`). `GameSettings`
  gained resolutionWidth/Height + qualityLevel.
- **Pause menu**: `PauseMenuController` — ESC toggles (per MDD), reusing the
  proven timeScale=0 freeze (all gameplay is scaled-time, so traffic, coins,
  missions, distance, road all stop for free). Resume/Restart/Settings/
  Main Menu/Quit. ESC ignored after death; ESC in Settings backs out first.
  GameplayController's ESC-to-menu stub retired.
- **Statistics screen**: `StatisticsUI` (menu) — read-only view of all 11
  Feature 008 stats; new "Statistics" main-menu button (menu is 8 buttons now).
- **Mission polish**: difficulty colors (green/yellow/orange/purple),
  CLAIMED ✓ badge, claim sound; popup (already animated) now plays a jingle.
- **Garage polish**: PURCHASED!/Not Enough Coins feedback + purchase/select/
  error sounds (star ratings, disabled BUY, bank display landed in 008).
- **Game feel**: `CameraShake` (Core) — subtle decaying crash shake off
  PlayerData.OnCrashed, runs after IsometricCameraController via
  DefaultExecutionOrder; scaled time so freezes stop it.
- **Visual polish**: warmer sky/fog (0.78,0.85,0.94), richer mountain/hill
  tints, warm sun (1, .96, .88 @ 1.05, soft shadows) in both scenes.
- **High scores**: rank/distance/date kept; #1 row highlighted gold (rich text).
- **Balancing pass**: evaluated prices, rewards, coin income (~90 coins/km +
  ~21k total mission rewards vs ~127k total car cost), difficulty ramp,
  traffic density, power-up frequency — NO numeric changes; the Feature 008
  economy was freshly specified and plays correctly per playtest.
- MDD note: "Statistics" main-menu entry is a Feature 009 spec addition on
  top of the MDD v1.3 menu list.

## ✅ Feature 010 — Final QA, Optimization & Version 1.0
- **Balancing (documented)**: run now STARTS with a populated road — new
  `firstSlotDistance` on TrafficSpawner (35 m) / ObstacleSpawner (70 m,
  farther so the opening never demands an instant dodge) and coins at 45 m;
  previously the road was empty ~20 s until 8 m/s traffic drifted into view.
  All other Feature 008 economy numbers confirmed unchanged.
- **Performance**: GameplayHUD rebuilt as change-detected — zero string
  allocations in steady state (was 4-6 interpolated strings per frame).
  Audit confirmed: no gameplay Instantiate/Destroy (all pooled), no
  FindObjectOfType, no per-frame GetComponent, shared materials, event-driven
  missions, two float compares/frame in the tracker.
- **Cleanup**: dead `SetMissionResult` removed (superseded in 008;
  `bestResult` field kept for save compatibility); CLAUDE.md helper list
  updated; Materials folder verified clean.
- **Release**: `GameConstants.GameVersion = "1.0.0"`, shown bottom-right of
  the Main Menu; scene builder now sets PlayerSettings.productName
  ("Highway Havoc") + bundleVersion. Scenes registered (MainMenu index 0).
- **Audit findings verified safe**: SceneLoader double-click guard exists;
  save writes atomic + corrupt-file backup + v1->v2 migration; single
  OnDied path (no double banking); claim gate in SaveManager (no double
  rewards); all timeScale paths restore; ESC ignored after death; pooled
  coroutines return-to-pool safe.

- **v1.0 build hotfix**: shipped .exe rendered everything magenta — builds
  strip shaders that no saved asset references, and ALL materials were
  runtime-created via Shader.Find. Fix: builder authors
  `Assets/Resources/BaseLit.mat` (always included in builds with its shader);
  `SimpleMaterialLibrary` clones it, keeping Shader.Find only as an
  editor-only fallback. Editor was never affected (editors don't strip).

## Version 1.0 — feature complete. Future (v1.1) ideas
- Credits screen (last placeholder button), real audio clips into the
  AudioManager Inspector slots, real low-poly models via the VehicleData
  prefab seam, mission icons, TMP swap, keyboard menu navigation,
  player-name entry for high scores, daily/repeatable missions (framework
  already supports), Statistics screen v2 with per-car stats.
