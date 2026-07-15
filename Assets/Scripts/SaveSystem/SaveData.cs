using System;
using System.Collections.Generic;

namespace HighwayHavoc.SaveSystem
{
    /// <summary>
    /// Plain serializable data container for EVERYTHING that persists between sessions.
    ///
    /// Design notes:
    /// - This class holds DATA ONLY. No logic, no Unity references. That keeps it
    ///   trivially serializable with JsonUtility and easy to version later.
    /// - When you add a new field, also bump SAVE_VERSION in SaveManager and (if needed)
    ///   handle migration there. New fields with sensible defaults are usually
    ///   backward-compatible automatically because JsonUtility leaves missing
    ///   fields at their initialized values.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        // ---- Meta ----
        /// <summary>Schema version of this save file. Used for future migrations.</summary>
        public int saveVersion = 1;

        /// <summary>UTC timestamp (ISO 8601) of the last save. Useful for debugging/cloud sync later.</summary>
        public string lastSavedUtc = "";

        // ---- Economy ----
        /// <summary>Player's coin balance, earned in runs and spent in the Garage.</summary>
        public int coins = 0;

        // ---- High scores ----
        /// <summary>
        /// Top scores, highest first. Capped in SaveManager (default 10) so the file
        /// never grows unbounded.
        /// </summary>
        public List<HighScoreEntry> highScores = new List<HighScoreEntry>();

        // ---- Garage / unlocks ----
        /// <summary>
        /// IDs of cars the player owns. IDs are strings (e.g. "car_beetle") rather than
        /// array indices so the car roster can be reordered/extended without corrupting saves.
        /// </summary>
        public List<string> unlockedCarIds = new List<string>();

        /// <summary>Car the player currently has selected in the Garage.</summary>
        public string selectedCarId = "";

        // ---- Missions ----
        /// <summary>
        /// Per-mission progress, keyed by mission ID. Stored as a list because
        /// JsonUtility cannot serialize Dictionaries; SaveManager exposes
        /// dictionary-style helpers on top of this.
        /// </summary>
        public List<MissionProgressEntry> missionProgress = new List<MissionProgressEntry>();

        // ---- Settings ----
        public GameSettings settings = new GameSettings();

        // ---- Statistics (Feature 008) ----
        /// <summary>Lifetime player statistics. Not shown in UI yet; they feed
        /// lifetime missions now and future stat screens later.</summary>
        public PlayerStatistics stats = new PlayerStatistics();
    }

    /// <summary>A single high-score table row.</summary>
    [Serializable]
    public class HighScoreEntry
    {
        public string playerName = "PLAYER";
        public int score = 0;
        /// <summary>ISO 8601 UTC date the score was achieved (display + tie-breaking).</summary>
        public string dateUtc = "";
    }

    /// <summary>Progress for one mission (Feature 008 mission framework).</summary>
    [Serializable]
    public class MissionProgressEntry
    {
        public string missionId = "";
        public bool completed = false;
        /// <summary>Best result on this mission (meaning defined per-mission, e.g. stars or score).</summary>
        public int bestResult = 0;
        /// <summary>Best progress toward the mission target (units defined by the mission type,
        /// e.g. meters, coins, seconds). Only ever increases — except when a repeatable
        /// mission is claimed and reset.</summary>
        public float progress = 0f;
        /// <summary>True once the reward coins were paid out. The claim gate lives in
        /// SaveManager.TryClaimMissionReward so a reward can NEVER be paid twice.</summary>
        public bool rewardClaimed = false;
    }

    /// <summary>
    /// Lifetime statistics (Feature 008). Written ONLY through
    /// SaveManager.RecordRunStats (one call at Game Over) so every field
    /// updates atomically with one disk write.
    ///
    /// Deliberately NOT stored: "vehicles owned" — that is always
    /// unlockedCarIds.Count. Storing it twice invites desync bugs;
    /// SaveManager exposes it as a property instead.
    /// </summary>
    [Serializable]
    public class PlayerStatistics
    {
        public float totalDistanceMeters = 0f;
        public int totalCoinsCollected = 0;   // earned in runs (spending doesn't reduce this)
        public int totalRuns = 0;
        public int totalCrashes = 0;
        public int shieldsCollected = 0;
        public int magnetsCollected = 0;
        public float longestRunSeconds = 0f;
        public float bestDistanceMeters = 0f;
        public int highestCoinsInOneRun = 0;
        /// <summary>Sum of run durations. Menu/idle time is deliberately excluded.</summary>
        public float totalPlayTimeSeconds = 0f;
    }

    /// <summary>
    /// Player-adjustable settings, matching the MDD's Settings spec exactly:
    /// Master Volume, Music Volume, SFX Volume, Fullscreen/Windowed.
    /// Kept inside the save file so one file backs up/restores the whole
    /// player state. Add fields here only if the MDD grows.
    /// </summary>
    [Serializable]
    public class GameSettings
    {
        // Volumes are 0..1, consumed by AudioManager (master x music/sfx).
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float sfxVolume = 1f;

        /// <summary>true = Fullscreen, false = Windowed (the MDD's two display modes).</summary>
        public bool fullscreen = true;

        // ---- Feature 009: display settings ----
        /// <summary>Chosen resolution; 0 = keep whatever the player launched with.</summary>
        public int resolutionWidth = 0;
        public int resolutionHeight = 0;
        /// <summary>QualitySettings level index; -1 = keep the project default.</summary>
        public int qualityLevel = -1;
    }
}
