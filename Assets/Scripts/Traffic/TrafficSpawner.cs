using UnityEngine;

namespace HighwayHavoc.Traffic
{
    /// <summary>
    /// Decides WHEN and WHERE traffic spawns; TrafficManager does the actual
    /// spawning. Distance-driven: the spawner maintains a "next slot Z" line
    /// ahead of the player and attempts one spawn each time the player's
    /// spawn horizon crosses it. Spawn rate is therefore expressed in meters
    /// between vehicles — stable and intuitive to tune.
    ///
    /// Fairness at every attempt (via the shared LaneOccupancy):
    /// 1. Candidate lanes are tried in random order.
    /// 2. A lane is rejected if the area isn't clear (min gap, incl. obstacles).
    /// 3. A lane is rejected if occupying it would block all 3 lanes in a window.
    /// 4. After maxConsecutiveVehicles successful spawns, one slot is skipped
    ///    (a guaranteed breathing gap).
    /// If every lane fails, the slot is simply skipped — the game must always
    /// remain fair; missing one vehicle is invisible.
    /// </summary>
    public class TrafficSpawner : MonoBehaviour
    {
        [Header("References")]
        public Transform player;
        public TrafficManager trafficManager;
        public LaneOccupancy occupancy;

        [Header("Spawn Distances (meters)")]
        [Tooltip("How far ahead of the player vehicles appear. Keep beyond fog start so spawns are never visible.")]
        [SerializeField] private float spawnAheadDistance = 150f;

        [Tooltip("Minimum distance between consecutive spawn slots.")]
        [SerializeField] private float minSlotGap = 18f;

        [Tooltip("Maximum distance between consecutive spawn slots.")]
        [SerializeField] private float maxSlotGap = 40f;

        [Tooltip("Where the FIRST slot sits at run start. Feature 010 balancing: " +
                 "smaller than spawnAheadDistance so the road starts populated instead " +
                 "of empty for the first ~20 s while slow traffic drifts into view.")]
        [SerializeField] private float firstSlotDistance = 35f;

        [Header("Fairness")]
        [Tooltip("Required clear space (edge-to-edge) around a new vehicle in its lane.")]
        [SerializeField] private float minVehicleClearance = 10f;

        [Tooltip("Z-window used for the 'never block all lanes' rule.")]
        [SerializeField] private float blockCheckWindow = 22f;

        [Tooltip("Forced empty slot after this many vehicles in a row.")]
        [SerializeField] private int maxConsecutiveVehicles = 4;

        private float _nextSlotZ;
        private int _consecutiveSpawns;

        private void Start()
        {
            if (player == null || trafficManager == null || occupancy == null)
            {
                Debug.LogError("[TrafficSpawner] Missing references — traffic disabled.");
                enabled = false;
                return;
            }
            // First frame's Update fills every slot from here to the spawn
            // horizon, so the run begins with traffic already on the road.
            _nextSlotZ = player.position.z + firstSlotDistance;
        }

        private void Update()
        {
            // While-loop: a fast player (or frame hitch) may cross several
            // slots in one frame; each is processed exactly once.
            while (player.position.z + spawnAheadDistance >= _nextSlotZ)
            {
                ProcessSlot(_nextSlotZ);
                _nextSlotZ += Random.Range(minSlotGap, maxSlotGap);
            }
        }

        private void ProcessSlot(float z)
        {
            // Rule 4: guaranteed breathing gap.
            if (_consecutiveSpawns >= maxConsecutiveVehicles)
            {
                _consecutiveSpawns = 0;
                return;
            }

            int categoryIndex = trafficManager.PickCategoryIndex();
            float halfLength = trafficManager.NominalHalfLength(categoryIndex);

            // Rules 1–3: try lanes in random order, first fair lane wins.
            int firstLane = Random.Range(0, 3);
            for (int i = 0; i < 3; i++)
            {
                int lane = (firstLane + i) % 3;

                if (!occupancy.IsAreaClear(lane, z, halfLength, minVehicleClearance)) continue;
                if (occupancy.WouldBlockAllLanes(lane, z, blockCheckWindow)) continue;

                if (trafficManager.Spawn(categoryIndex, lane, z))
                    _consecutiveSpawns++;
                return;
            }

            // No fair lane: skip the slot entirely (never force an unfair spawn).
            _consecutiveSpawns = 0;
        }

        /// <summary>Debug: spawn horizon (green) and next slot (cyan).</summary>
        private void OnDrawGizmosSelected()
        {
            if (player == null) return;

            float horizonZ = player.position.z + spawnAheadDistance;
            Gizmos.color = Color.green;
            Gizmos.DrawLine(new Vector3(-8f, 0.5f, horizonZ), new Vector3(8f, 0.5f, horizonZ));

            if (Application.isPlaying)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(new Vector3(-8f, 0.5f, _nextSlotZ), new Vector3(8f, 0.5f, _nextSlotZ));
            }
        }
    }
}
