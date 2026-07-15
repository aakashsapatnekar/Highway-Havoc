using HighwayHavoc.Player;
using UnityEngine;

namespace HighwayHavoc.Missions
{
    /// <summary>
    /// The gameplay-side bridge to the mission system: subscribes to
    /// PlayerData's session events and forwards them to MissionManager, plus
    /// throttled distance/time reports (every 10 m / 1 s crossed — cheap
    /// comparisons per frame, mission scans only when a threshold is crossed,
    /// never a per-frame search).
    ///
    /// This is the ONLY gameplay object that knows missions exist. Player,
    /// collectibles and health just maintain their own session facts.
    /// Runs on SCALED time, so the Game Over freeze stops reporting naturally.
    /// </summary>
    public class MissionRunTracker : MonoBehaviour
    {
        [Header("References (wired by the scene builder)")]
        [Tooltip("Session data source for coins/shields/magnets/crashes/distance.")]
        public PlayerData playerData;
        [Tooltip("The authored mission roster asset.")]
        public MissionDatabase missionDatabase;

        [Header("Reporting cadence")]
        [Tooltip("Report distance to missions every time this many meters are crossed.")]
        [SerializeField] private float distanceReportStep = 10f;
        [Tooltip("Report survival time every time this many seconds are crossed.")]
        [SerializeField] private float timeReportStep = 1f;

        private float _nextDistanceReport;
        private float _nextTimeReport;
        private float _runSeconds;

        private void Start()
        {
            if (playerData == null || missionDatabase == null)
            {
                Debug.LogError("[MissionRunTracker] Missing references — mission tracking disabled.");
                enabled = false;
                return;
            }

            MissionManager.Initialize(missionDatabase);
            MissionManager.BeginRun();

            playerData.OnCoinsCollected += MissionManager.ReportCoinCollected;
            playerData.OnShieldCollected += MissionManager.ReportShieldCollected;
            playerData.OnMagnetCollected += MissionManager.ReportMagnetCollected;
            playerData.OnCrashed += MissionManager.ReportCrash;

            _nextDistanceReport = distanceReportStep;
            _nextTimeReport = timeReportStep;
        }

        private void OnDestroy()
        {
            if (playerData == null) return;
            playerData.OnCoinsCollected -= MissionManager.ReportCoinCollected;
            playerData.OnShieldCollected -= MissionManager.ReportShieldCollected;
            playerData.OnMagnetCollected -= MissionManager.ReportMagnetCollected;
            playerData.OnCrashed -= MissionManager.ReportCrash;
        }

        private void Update()
        {
            // Two float comparisons per frame; actual mission work only on crossings.
            if (playerData.DistanceMeters >= _nextDistanceReport)
            {
                MissionManager.ReportDistance(playerData.DistanceMeters);
                _nextDistanceReport += distanceReportStep;
            }

            _runSeconds += Time.deltaTime; // scaled — frozen world = frozen timer
            if (_runSeconds >= _nextTimeReport)
            {
                MissionManager.ReportSurvivalTime(_runSeconds);
                _nextTimeReport += timeReportStep;
            }
        }
    }
}
