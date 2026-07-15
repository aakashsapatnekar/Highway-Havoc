using System;
using System.Collections.Generic;
using HighwayHavoc.SaveSystem;
using UnityEngine;

namespace HighwayHavoc.Missions
{
    /// <summary>
    /// The mission brain — a static service over SaveManager, following the
    /// GarageManager pattern (no scene object, no Update loop, survives scene
    /// loads for free).
    ///
    /// EVENT DRIVEN (Feature 008 performance rule): gameplay calls the
    /// Report* methods when something happens; missions are only scanned at
    /// those moments, never per frame. Gameplay contains ZERO mission logic —
    /// it reports facts, this class decides which missions progress.
    ///
    /// Persistence strategy (avoids disk writes during gameplay):
    /// - Progress updates during a run are written in-memory only.
    /// - A mission COMPLETING saves immediately (can't be lost to a crash).
    /// - ReportRunCompleted flushes everything with ONE disk write.
    /// - Claims save immediately inside SaveManager.TryClaimMissionReward,
    ///   which is also the single no-double-claim gate.
    /// </summary>
    public static class MissionManager
    {
        private static MissionDatabase _db;

        // Missions grouped by type once at Initialize, so each Report only
        // touches the handful of missions that care about that event.
        private static readonly Dictionary<MissionType, List<MissionData>> _byType =
            new Dictionary<MissionType, List<MissionData>>();

        // ---- Current-run session state ----
        private static float _runDistance;
        private static float _runSeconds;
        private static float _lastCrashDistance; // for "drive X without crashing"
        private static int _runCoins;
        private static int _runShields;
        private static int _runMagnets;

        /// <summary>Fired the moment a mission completes (gameplay popup listens).</summary>
        public static event Action<MissionData> OnMissionCompleted;

        /// <summary>Fired whenever any mission progress changes (HUD refresh hook).</summary>
        public static event Action OnProgressChanged;

        public static bool IsInitialized => _db != null;

        /// <summary>Called by MissionRunTracker (gameplay) and MissionsUI (menu) on startup.</summary>
        public static void Initialize(MissionDatabase db)
        {
            if (db == null || db == _db) return;
            _db = db;

            _byType.Clear();
            foreach (var m in _db.missions)
            {
                if (m == null) continue;
                if (!_byType.TryGetValue(m.type, out var list))
                    _byType[m.type] = list = new List<MissionData>();
                list.Add(m);
            }
        }

        /// <summary>Resets session counters at the start of a run.</summary>
        public static void BeginRun()
        {
            _runDistance = 0f;
            _runSeconds = 0f;
            _lastCrashDistance = 0f;
            _runCoins = 0;
            _runShields = 0;
            _runMagnets = 0;
        }

        // ------------------------------------------------------------------ //
        //  Gameplay events (the ONLY way missions learn anything)
        // ------------------------------------------------------------------ //

        public static void ReportDistance(float totalRunMeters)
        {
            _runDistance = Mathf.Max(_runDistance, totalRunMeters);
            Progress(MissionType.DriveDistance, _runDistance);
            Progress(MissionType.AvoidCrashes, _runDistance - _lastCrashDistance);
            Progress(MissionType.DriveTotalDistance, Stats.totalDistanceMeters + _runDistance);
        }

        public static void ReportSurvivalTime(float totalRunSeconds)
        {
            _runSeconds = Mathf.Max(_runSeconds, totalRunSeconds);
            Progress(MissionType.SurviveTime, _runSeconds);
        }

        public static void ReportCoinCollected(int amount)
        {
            _runCoins += Mathf.Max(0, amount);
            Progress(MissionType.CollectCoins, _runCoins);
            Progress(MissionType.CollectTotalCoins, Stats.totalCoinsCollected + _runCoins);
        }

        public static void ReportShieldCollected()
        {
            _runShields++;
            Progress(MissionType.CollectShields, Stats.shieldsCollected + _runShields);
        }

        public static void ReportMagnetCollected()
        {
            _runMagnets++;
            Progress(MissionType.CollectMagnets, Stats.magnetsCollected + _runMagnets);
        }

        /// <summary>A crash resets the "distance without crashing" anchor.</summary>
        public static void ReportCrash()
        {
            _lastCrashDistance = _runDistance;
            OnProgressChanged?.Invoke(); // avoid-crash progress just dropped
        }

        /// <summary>Called by GarageManager after a successful purchase.</summary>
        public static void ReportVehiclePurchased(string vehicleId)
        {
            // Owned count includes the free starter; purchases exclude it.
            Progress(MissionType.PurchaseVehicle, SaveManager.Instance.VehiclesOwned - 1);
            ReportVehicleUnlocked(vehicleId);
        }

        /// <summary>Called whenever a vehicle becomes owned (currently: purchases).</summary>
        public static void ReportVehicleUnlocked(string vehicleId)
        {
            int owned = SaveManager.Instance.VehiclesOwned;
            Progress(MissionType.UnlockVehicles, owned);
            Progress(MissionType.OwnVehicles, owned);
            ProgressOwnSpecific();
        }

        /// <summary>
        /// Called ONCE by GameOverController, AFTER SaveManager.RecordRunStats —
        /// lifetime missions read the freshly updated totals. Ends with one
        /// disk write that flushes all in-memory session progress.
        /// </summary>
        public static void ReportRunCompleted()
        {
            if (_db == null) return;

            Progress(MissionType.CompleteRuns, Stats.totalRuns);
            // Re-assert lifetime values from the now-final statistics.
            Progress(MissionType.DriveTotalDistance, Stats.totalDistanceMeters);
            Progress(MissionType.CollectTotalCoins, Stats.totalCoinsCollected);
            Progress(MissionType.CollectShields, Stats.shieldsCollected);
            Progress(MissionType.CollectMagnets, Stats.magnetsCollected);

            SaveManager.Instance.Save(); // one flush for everything unsaved above
        }

        // ------------------------------------------------------------------ //
        //  Queries (Missions UI + gameplay HUD)
        // ------------------------------------------------------------------ //

        /// <summary>Best persisted progress for a mission (for menu progress bars).</summary>
        public static float GetProgress(MissionData m) =>
            SaveManager.Instance.GetMissionProgress(m.id).progress;

        public static bool IsCompleted(MissionData m) =>
            SaveManager.Instance.GetMissionProgress(m.id).completed;

        public static bool IsClaimed(MissionData m) =>
            SaveManager.Instance.GetMissionProgress(m.id).rewardClaimed;

        /// <summary>
        /// Pays the reward into the bank exactly once (gate lives in SaveManager).
        /// Repeatable missions reset afterwards so they can be earned again.
        /// </summary>
        public static bool TryClaim(MissionData m)
        {
            if (m == null) return false;
            if (!SaveManager.Instance.TryClaimMissionReward(m.id, m.rewardCoins)) return false;

            if (m.repeatable) SaveManager.Instance.ResetMission(m.id);
            OnProgressChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// The mission the gameplay HUD shows: the first (by sortOrder)
        /// uncompleted mission that can progress while driving. Includes the
        /// LIVE session value so the readout moves in real time.
        /// </summary>
        public static bool TryGetActiveMission(out MissionData mission, out float liveValue)
        {
            mission = null;
            liveValue = 0f;
            if (_db == null) return false;

            MissionData best = null;
            foreach (var m in _db.missions)
            {
                if (m == null || IsCompleted(m)) continue;
                if (!ProgressesDuringRun(m.type)) continue;
                if (best == null || m.sortOrder < best.sortOrder) best = m;
            }

            if (best == null) return false;
            mission = best;
            liveValue = Mathf.Max(CurrentValueFor(best), GetProgress(best));
            return true;
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private static PlayerStatistics Stats => SaveManager.Instance.Data.stats;

        private static bool ProgressesDuringRun(MissionType t) =>
            t != MissionType.PurchaseVehicle && t != MissionType.UnlockVehicles &&
            t != MissionType.OwnVehicles && t != MissionType.OwnSpecificVehicle &&
            t != MissionType.CompleteRuns;

        /// <summary>Live value for a mission type right now (session + lifetime).</summary>
        private static float CurrentValueFor(MissionData m)
        {
            switch (m.type)
            {
                case MissionType.DriveDistance:      return _runDistance;
                case MissionType.CollectCoins:       return _runCoins;
                case MissionType.AvoidCrashes:       return _runDistance - _lastCrashDistance;
                case MissionType.SurviveTime:        return _runSeconds;
                case MissionType.CollectShields:     return Stats.shieldsCollected + _runShields;
                case MissionType.CollectMagnets:     return Stats.magnetsCollected + _runMagnets;
                case MissionType.CollectTotalCoins:  return Stats.totalCoinsCollected + _runCoins;
                case MissionType.DriveTotalDistance: return Stats.totalDistanceMeters + _runDistance;
                case MissionType.CompleteRuns:       return Stats.totalRuns;
                case MissionType.PurchaseVehicle:    return SaveManager.Instance.VehiclesOwned - 1;
                case MissionType.UnlockVehicles:
                case MissionType.OwnVehicles:        return SaveManager.Instance.VehiclesOwned;
                case MissionType.OwnSpecificVehicle:
                    return SaveManager.Instance.IsCarUnlocked(m.targetVehicleId) ? 1f : 0f;
                default:                             return 0f;
            }
        }

        /// <summary>
        /// Advances every uncompleted mission of the given type toward the new
        /// value. Completions fire the event and save immediately; plain
        /// progress stays in memory until the run-end flush.
        /// </summary>
        private static void Progress(MissionType type, float value)
        {
            if (_db == null || !_byType.TryGetValue(type, out var list)) return;

            bool anyChange = false;
            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i];
                var entry = SaveManager.Instance.GetMissionProgress(m.id);
                if (entry.completed) continue;
                if (value <= entry.progress && value < m.target) continue; // nothing new

                bool completedNow = value >= m.target;
                SaveManager.Instance.UpdateMissionProgress(
                    m.id, value, completedNow, saveImmediately: completedNow);
                anyChange = true;

                if (completedNow)
                {
                    Debug.Log($"[Missions] Completed: {m.displayName} (+{m.rewardCoins} coins to claim)");
                    OnMissionCompleted?.Invoke(m);
                }
            }

            if (anyChange) OnProgressChanged?.Invoke();
        }

        /// <summary>OwnSpecificVehicle missions complete the moment their car is owned.</summary>
        private static void ProgressOwnSpecific()
        {
            if (_db == null || !_byType.TryGetValue(MissionType.OwnSpecificVehicle, out var list)) return;

            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i];
                if (IsCompleted(m)) continue;
                if (!SaveManager.Instance.IsCarUnlocked(m.targetVehicleId)) continue;

                SaveManager.Instance.UpdateMissionProgress(m.id, 1f, true, saveImmediately: true);
                Debug.Log($"[Missions] Completed: {m.displayName} (+{m.rewardCoins} coins to claim)");
                OnMissionCompleted?.Invoke(m);
                OnProgressChanged?.Invoke();
            }
        }
    }
}
