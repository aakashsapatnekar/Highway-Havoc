using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace HighwayHavoc.SaveSystem
{
    /// <summary>
    /// Central persistence service for Highway Havoc.
    ///
    /// Responsibilities:
    /// - Owns the single in-memory SaveData instance.
    /// - Loads from / saves to a JSON file in Application.persistentDataPath
    ///   (on Windows: %USERPROFILE%\AppData\LocalLow\<Company>\<Product>\).
    /// - Exposes small, typed helper methods (AddCoins, TrySubmitHighScore, ...)
    ///   so gameplay code never touches the file format directly.
    ///
    /// Design notes:
    /// - Singleton + DontDestroyOnLoad: exactly one instance survives all scene
    ///   loads. It is created automatically on first access (see Instance getter),
    ///   so no scene needs a hand-placed SaveManager object.
    /// - JSON via JsonUtility: zero dependencies, human-readable for debugging.
    ///   If save data gets complex later, swapping to Newtonsoft or binary only
    ///   requires changing Load()/Save() here — callers are unaffected.
    /// - Atomic writes: we write to a temp file then replace the real one, so a
    ///   crash mid-save can't corrupt the existing save.
    /// - This class deliberately contains NO gameplay logic. It stores what other
    ///   systems tell it to store.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Singleton plumbing
        // ------------------------------------------------------------------ //

        private static SaveManager _instance;

        /// <summary>
        /// Global access point. Lazily creates the manager the first time any
        /// system asks for it, so initialization order is never a problem.
        /// </summary>
        public static SaveManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("[SaveManager]");
                    _instance = go.AddComponent<SaveManager>();
                    DontDestroyOnLoad(go);
                    _instance.Load();
                }
                return _instance;
            }
        }

        private void Awake()
        {
            // Guard against duplicates if someone places one in a scene manually.
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ------------------------------------------------------------------ //
        //  State & constants
        // ------------------------------------------------------------------ //

        private const string SaveFileName = "highwayhavoc_save.json";
        // v2 = Feature 008: stats block + mission progress/rewardClaimed fields.
        // Backward compatible: JsonUtility leaves new fields at their defaults
        // when loading a v1 file, so no migration body is needed.
        private const int CurrentSaveVersion = 2;
        private const int MaxHighScores = 10;

        /// <summary>The live save data. Never null after Load().</summary>
        public SaveData Data { get; private set; } = new SaveData();

        /// <summary>Raised after every successful Save(). UI can listen to show a "saved" toast.</summary>
        public event Action OnSaved;

        /// <summary>Raised after Load() completes (including first-run defaults).</summary>
        public event Action OnLoaded;

        private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        // ------------------------------------------------------------------ //
        //  Load / Save
        // ------------------------------------------------------------------ //

        /// <summary>Loads the save file, or creates fresh defaults if none exists or it's unreadable.</summary>
        public void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    var loaded = JsonUtility.FromJson<SaveData>(json);
                    Data = loaded ?? new SaveData();
                    MigrateIfNeeded();
                    Debug.Log($"[SaveManager] Loaded save (v{Data.saveVersion}) from {SavePath}");
                }
                else
                {
                    Data = CreateDefaultData();
                    Debug.Log("[SaveManager] No save file found — starting with defaults (starter car unlocked).");
                }
            }
            catch (Exception e)
            {
                // A corrupt save should never hard-crash the game. Keep the bad
                // file for post-mortem, then start clean.
                Debug.LogError($"[SaveManager] Failed to load save, resetting to defaults. {e}");
                TryBackupCorruptFile();
                Data = CreateDefaultData();
            }

            OnLoaded?.Invoke();
        }

        /// <summary>Writes the current Data to disk atomically.</summary>
        public void Save()
        {
            try
            {
                Data.saveVersion = CurrentSaveVersion;
                Data.lastSavedUtc = DateTime.UtcNow.ToString("o");

                string json = JsonUtility.ToJson(Data, prettyPrint: true);
                string tmpPath = SavePath + ".tmp";

                File.WriteAllText(tmpPath, json);

                // Replace is atomic on NTFS; falls back to delete+move if the
                // destination doesn't exist yet (first save).
                if (File.Exists(SavePath))
                    File.Replace(tmpPath, SavePath, null);
                else
                    File.Move(tmpPath, SavePath);

                OnSaved?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Save failed: {e}");
            }
        }

        /// <summary>Deletes all progress and starts fresh. Intended for a Settings > Reset button.</summary>
        public void ResetAll()
        {
            Data = CreateDefaultData();
            Save();
            Debug.Log("[SaveManager] Save data reset.");
        }

        /// <summary>
        /// Factory for a brand-new save. Per the MDD, the player always owns the
        /// starter Volkswagen New Beetle, and it starts selected.
        /// All three "fresh save" paths (first run, corrupt-file recovery,
        /// ResetAll) go through here so the rule lives in exactly one place.
        /// </summary>
        private static SaveData CreateDefaultData()
        {
            var data = new SaveData { saveVersion = CurrentSaveVersion };
            data.unlockedCarIds.Add(Core.GameConstants.StarterCarId);
            data.selectedCarId = Core.GameConstants.StarterCarId;
            return data;
        }

        /// <summary>Placeholder for future save-format migrations (v1 -> v2, etc.).</summary>
        private void MigrateIfNeeded()
        {
            if (Data.saveVersion < CurrentSaveVersion)
            {
                // switch (Data.saveVersion) { case 1: ...; break; }
                Data.saveVersion = CurrentSaveVersion;
            }

            // Repair pass: guarantee the MDD invariant "player always owns the
            // starter car" even for saves written before this rule existed
            // (e.g. a save created during Step 1 of development).
            if (!Data.unlockedCarIds.Contains(Core.GameConstants.StarterCarId))
                Data.unlockedCarIds.Insert(0, Core.GameConstants.StarterCarId);
            if (string.IsNullOrEmpty(Data.selectedCarId) ||
                !Data.unlockedCarIds.Contains(Data.selectedCarId))
                Data.selectedCarId = Core.GameConstants.StarterCarId;
        }

        private void TryBackupCorruptFile()
        {
            try
            {
                if (File.Exists(SavePath))
                    File.Copy(SavePath, SavePath + ".corrupt", overwrite: true);
            }
            catch { /* best effort only */ }
        }

        /// <summary>Safety net: persist when the app quits, so nothing is lost.</summary>
        private void OnApplicationQuit() => Save();

        // ------------------------------------------------------------------ //
        //  Typed helpers — gameplay code should use these, not Data directly,
        //  wherever a rule is involved (caps, sorting, validation).
        // ------------------------------------------------------------------ //

        // ---- Coins ----

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Data.coins += amount;
            Save();
        }

        /// <summary>Attempts to spend coins. Returns false (and changes nothing) if the player can't afford it.</summary>
        public bool TrySpendCoins(int amount)
        {
            if (amount <= 0 || Data.coins < amount) return false;
            Data.coins -= amount;
            Save();
            return true;
        }

        // ---- High scores ----

        /// <summary>
        /// Submits a score. Inserts it into the table (sorted descending, capped at
        /// MaxHighScores) and returns true if it made the board.
        /// </summary>
        public bool TrySubmitHighScore(string playerName, int score)
        {
            var entry = new HighScoreEntry
            {
                playerName = string.IsNullOrWhiteSpace(playerName) ? "PLAYER" : playerName,
                score = score,
                dateUtc = DateTime.UtcNow.ToString("o")
            };

            Data.highScores.Add(entry);
            Data.highScores = Data.highScores
                .OrderByDescending(h => h.score)
                .ThenBy(h => h.dateUtc) // earlier score wins ties
                .Take(MaxHighScores)
                .ToList();

            bool madeTheBoard = Data.highScores.Contains(entry);
            Save();
            return madeTheBoard;
        }

        // ---- Cars ----

        public bool IsCarUnlocked(string carId) => Data.unlockedCarIds.Contains(carId);

        public void UnlockCar(string carId)
        {
            if (string.IsNullOrEmpty(carId) || IsCarUnlocked(carId)) return;
            Data.unlockedCarIds.Add(carId);
            Save();
        }

        public void SelectCar(string carId)
        {
            if (!IsCarUnlocked(carId)) return; // can't select what you don't own
            Data.selectedCarId = carId;
            Save();
        }

        /// <summary>Vehicles the player owns. Derived from unlockedCarIds so it can never desync.</summary>
        public int VehiclesOwned => Data.unlockedCarIds.Count;

        // ---- Missions ----

        public MissionProgressEntry GetMissionProgress(string missionId)
        {
            var entry = Data.missionProgress.FirstOrDefault(m => m.missionId == missionId);
            if (entry == null)
            {
                entry = new MissionProgressEntry { missionId = missionId };
                Data.missionProgress.Add(entry);
            }
            return entry;
        }

        // (Feature 010 cleanup: the pre-mission-framework SetMissionResult helper
        // was removed — UpdateMissionProgress/TryClaimMissionReward replaced it.
        // MissionProgressEntry.bestResult stays for save-file compatibility.)

        /// <summary>
        /// Records mission progress (max semantics — progress never goes down,
        /// completion never reverts). MissionManager calls this on gameplay
        /// events with saveImmediately=false and flushes ONE disk write at
        /// run end; completions save immediately so they can't be lost.
        /// </summary>
        public void UpdateMissionProgress(string missionId, float progress, bool completed,
                                          bool saveImmediately = true)
        {
            var entry = GetMissionProgress(missionId);
            entry.progress = Mathf.Max(entry.progress, progress);
            entry.completed |= completed;
            if (saveImmediately) Save();
        }

        /// <summary>
        /// Pays out a mission reward EXACTLY ONCE: only succeeds if the mission
        /// is completed and unclaimed. Reward goes straight into bank coins and
        /// saves immediately (Feature 008 rule: rewards can never be claimed twice).
        /// </summary>
        public bool TryClaimMissionReward(string missionId, int rewardCoins)
        {
            var entry = GetMissionProgress(missionId);
            if (!entry.completed || entry.rewardClaimed) return false;

            entry.rewardClaimed = true;
            Data.coins += Mathf.Max(0, rewardCoins);
            Save();
            return true;
        }

        /// <summary>Resets a REPEATABLE mission after claiming so it can be earned again.</summary>
        public void ResetMission(string missionId)
        {
            var entry = GetMissionProgress(missionId);
            entry.progress = 0f;
            entry.completed = false;
            entry.rewardClaimed = false;
            Save();
        }

        // ---- Statistics (Feature 008) ----

        /// <summary>
        /// Records one finished run into the lifetime statistics — the single
        /// write point for PlayerStatistics (one disk write per run).
        /// Call BEFORE mission run-completion reporting so lifetime missions
        /// (total distance/coins/runs) see up-to-date totals.
        /// </summary>
        public void RecordRunStats(float distanceMeters, int coinsCollected, int crashes,
                                   int shields, int magnets, float runSeconds)
        {
            var s = Data.stats;
            s.totalDistanceMeters += Mathf.Max(0f, distanceMeters);
            s.totalCoinsCollected += Mathf.Max(0, coinsCollected);
            s.totalRuns += 1;
            s.totalCrashes += Mathf.Max(0, crashes);
            s.shieldsCollected += Mathf.Max(0, shields);
            s.magnetsCollected += Mathf.Max(0, magnets);
            s.longestRunSeconds = Mathf.Max(s.longestRunSeconds, runSeconds);
            s.bestDistanceMeters = Mathf.Max(s.bestDistanceMeters, distanceMeters);
            s.highestCoinsInOneRun = Mathf.Max(s.highestCoinsInOneRun, coinsCollected);
            s.totalPlayTimeSeconds += Mathf.Max(0f, runSeconds);
            Save();
        }

        // ---- Settings ----

        /// <summary>Call after mutating Data.settings from the Settings screen.</summary>
        public void SaveSettings() => Save();
    }
}
