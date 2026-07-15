using System.Collections.Generic;
using HighwayHavoc.Missions;
using UnityEditor;
using UnityEngine;

namespace HighwayHavoc.EditorTools
{
    /// <summary>
    /// Generates (or updates) the mission roster as real assets:
    /// Assets/Settings/Missions/*.asset + Assets/Settings/MissionDatabase.asset.
    /// Mirrors VehicleDatabaseBuilder exactly (same authored-table pattern).
    ///
    /// Run via Tools > Highway Havoc > Create Mission Database, and it's also
    /// invoked automatically by Create Project Scenes. Safe to re-run: it
    /// overwrites fields with these authored defaults (re-running resets
    /// balance edits made on the assets). Player PROGRESS is untouched — it
    /// lives in the save file, keyed by mission id.
    ///
    /// Reward bands (Feature 008): Easy 25-75, Medium 100-300, Hard 400-1200,
    /// Legendary 1500+ — sized against car prices (300 -> 25 000 coins).
    /// </summary>
    public static class MissionDatabaseBuilder
    {
        private const string Folder = "Assets/Settings/Missions";
        private const string DatabasePath = "Assets/Settings/MissionDatabase.asset";

        private struct Row
        {
            public string id, name, desc, vehicleId;
            public MissionType type;
            public float target;
            public int reward, order;
            public MissionDifficulty diff;
        }

        private static Row R(string id, string name, MissionType type, float target,
                             int reward, MissionDifficulty diff, int order, string desc,
                             string vehicleId = "") =>
            new Row { id = id, name = name, type = type, target = target, reward = reward,
                      diff = diff, order = order, desc = desc, vehicleId = vehicleId };

        /// <summary>The authored mission roster (~30 missions, natural progression).</summary>
        private static readonly Row[] Roster =
        {
            // ---- Drive distance in one run ----
            R("m_drive_500",    "First Stretch",       MissionType.DriveDistance, 500f,    25,   MissionDifficulty.Easy,      10, "Drive 500 m in a single run."),
            R("m_drive_1000",   "Getting Warm",        MissionType.DriveDistance, 1000f,   50,   MissionDifficulty.Easy,      20, "Drive 1 km in a single run."),
            R("m_drive_2000",   "Cruise Control",      MissionType.DriveDistance, 2000f,   150,  MissionDifficulty.Medium,    30, "Drive 2 km in a single run."),
            R("m_drive_5000",   "Marathon Machine",    MissionType.DriveDistance, 5000f,   600,  MissionDifficulty.Hard,      40, "Drive 5 km in a single run."),
            R("m_drive_10000",  "Iron Highway",        MissionType.DriveDistance, 10000f,  1800, MissionDifficulty.Legendary, 50, "Drive 10 km in a single run."),

            // ---- Coins in one run ----
            R("m_coins_25",     "Pocket Money",        MissionType.CollectCoins,  25f,     25,   MissionDifficulty.Easy,      60, "Collect 25 coins in a single run."),
            R("m_coins_100",    "Coin Collector",      MissionType.CollectCoins,  100f,    150,  MissionDifficulty.Medium,    70, "Collect 100 coins in a single run."),
            R("m_coins_250",    "Treasure Hauler",     MissionType.CollectCoins,  250f,    500,  MissionDifficulty.Hard,      80, "Collect 250 coins in a single run."),
            R("m_coins_500",    "Vault Filler",        MissionType.CollectCoins,  500f,    1200, MissionDifficulty.Hard,      90, "Collect 500 coins in a single run."),

            // ---- Survive time in one run ----
            R("m_survive_60",   "One Minute Wonder",   MissionType.SurviveTime,   60f,     40,   MissionDifficulty.Easy,      100, "Survive for 1 minute."),
            R("m_survive_180",  "Three-Minute Hero",   MissionType.SurviveTime,   180f,    200,  MissionDifficulty.Medium,    110, "Survive for 3 minutes."),
            R("m_survive_480",  "Untouchable Eight",   MissionType.SurviveTime,   480f,    1000, MissionDifficulty.Hard,      120, "Survive for 8 minutes."),

            // ---- Crash-free driving (distance without a crash, in one run) ----
            R("m_nocrash_500",  "Clean Start",         MissionType.AvoidCrashes,  500f,    75,   MissionDifficulty.Easy,      130, "Drive 500 m without crashing."),
            R("m_nocrash_2000", "Flawless Driver",     MissionType.AvoidCrashes,  2000f,   300,  MissionDifficulty.Medium,    140, "Drive 2 km without crashing."),
            R("m_nocrash_5000", "Ghost on the Road",   MissionType.AvoidCrashes,  5000f,   1500, MissionDifficulty.Legendary, 150, "Drive 5 km without crashing."),

            // ---- Power-ups (lifetime totals) ----
            R("m_shields_5",    "Guardian",            MissionType.CollectShields, 5f,     100,  MissionDifficulty.Medium,    160, "Collect 5 Shields in total."),
            R("m_shields_15",   "Fortress",            MissionType.CollectShields, 15f,    400,  MissionDifficulty.Hard,      170, "Collect 15 Shields in total."),
            R("m_magnets_5",    "Attractive",          MissionType.CollectMagnets, 5f,     100,  MissionDifficulty.Medium,    180, "Collect 5 Magnets in total."),
            R("m_magnets_15",   "Magnetic Personality",MissionType.CollectMagnets, 15f,    400,  MissionDifficulty.Hard,      190, "Collect 15 Magnets in total."),

            // ---- Completed runs (lifetime) ----
            R("m_runs_1",       "Baptism by Asphalt",  MissionType.CompleteRuns,  1f,      25,   MissionDifficulty.Easy,      200, "Complete your first run."),
            R("m_runs_10",      "Regular",             MissionType.CompleteRuns,  10f,     150,  MissionDifficulty.Medium,    210, "Complete 10 runs."),
            R("m_runs_25",      "Road Veteran",        MissionType.CompleteRuns,  25f,     500,  MissionDifficulty.Hard,      220, "Complete 25 runs."),
            R("m_runs_100",     "Highway Legend",      MissionType.CompleteRuns,  100f,    2500, MissionDifficulty.Legendary, 230, "Complete 100 runs."),

            // ---- Garage (lifetime) ----
            R("m_buy_first",    "New Wheels",          MissionType.PurchaseVehicle, 1f,    75,   MissionDifficulty.Easy,      240, "Buy your first vehicle."),
            R("m_own_5",        "Collector",           MissionType.OwnVehicles,   5f,      600,  MissionDifficulty.Hard,      250, "Own 5 vehicles."),
            R("m_own_16",       "Full Garage",         MissionType.OwnVehicles,   16f,     5000, MissionDifficulty.Legendary, 260, "Own every vehicle in the game."),
            R("m_own_mustang",  "Pony Express",        MissionType.OwnSpecificVehicle, 1f, 200,  MissionDifficulty.Medium,    270, "Own the Ford Mustang GT.", "car_ford_mustang_gt"),
            R("m_own_veyron",   "Crown Jewel",         MissionType.OwnSpecificVehicle, 1f, 3000, MissionDifficulty.Legendary, 280, "Own the Bugatti Veyron.",  "car_bugatti_veyron"),

            // ---- Lifetime totals ----
            R("m_total_coins_1000",   "Piggy Bank",       MissionType.CollectTotalCoins,  1000f,   200,  MissionDifficulty.Medium,    290, "Collect 1,000 coins in total."),
            R("m_total_coins_10000",  "Gold Rush",        MissionType.CollectTotalCoins,  10000f,  1200, MissionDifficulty.Hard,      300, "Collect 10,000 coins in total."),
            R("m_total_dist_25000",   "Frequent Driver",  MissionType.DriveTotalDistance, 25000f,  300,  MissionDifficulty.Medium,    310, "Drive 25 km in total."),
            R("m_total_dist_100000",  "Continental Drift",MissionType.DriveTotalDistance, 100000f, 1800, MissionDifficulty.Legendary, 320, "Drive 100 km in total."),
        };

        [MenuItem("Tools/Highway Havoc/Create Mission Database")]
        public static void CreateMenuItem() => EnsureDatabase();

        /// <summary>Creates/updates every asset. Returns the database (also called by ProjectSceneBuilder).</summary>
        public static MissionDatabase EnsureDatabase()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Settings", "Missions");

            var list = new List<MissionData>();
            foreach (var r in Roster)
            {
                string path = $"{Folder}/{r.id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<MissionData>(path);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<MissionData>();
                    AssetDatabase.CreateAsset(data, path);
                }

                data.id = r.id;
                data.displayName = r.name;
                data.description = r.desc;
                data.type = r.type;
                data.target = r.target;
                data.targetVehicleId = r.vehicleId;
                data.rewardCoins = r.reward;
                data.difficulty = r.diff;
                data.repeatable = false;
                data.sortOrder = r.order;
                EditorUtility.SetDirty(data);
                list.Add(data);
            }

            var db = AssetDatabase.LoadAssetAtPath<MissionDatabase>(DatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<MissionDatabase>();
                AssetDatabase.CreateAsset(db, DatabasePath);
            }
            db.missions = list;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();

            Debug.Log($"[MissionDatabaseBuilder] {list.Count} missions ready at {Folder}.");
            return db;
        }
    }
}
