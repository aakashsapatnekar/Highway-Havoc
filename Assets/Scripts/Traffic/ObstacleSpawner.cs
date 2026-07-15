using UnityEngine;

namespace HighwayHavoc.Traffic
{
    /// <summary>
    /// WHEN/WHERE for obstacles. Same slot pattern as TrafficSpawner, checked
    /// against the SAME LaneOccupancy — that shared registry is what prevents
    /// a pothole under a freshly spawned truck and joint lane-walls formed by
    /// one vehicle + two obstacles.
    /// </summary>
    public class ObstacleSpawner : MonoBehaviour
    {
        [Header("References")]
        public Transform player;
        public ObstacleManager obstacleManager;
        public LaneOccupancy occupancy;

        [Header("Spawn Distances (meters)")]
        [Tooltip("How far ahead of the player obstacles appear.")]
        [SerializeField] private float spawnAheadDistance = 150f;

        [Tooltip("Minimum distance between consecutive obstacle slots.")]
        [SerializeField] private float minSlotGap = 35f;

        [Tooltip("Maximum distance between consecutive obstacle slots.")]
        [SerializeField] private float maxSlotGap = 80f;

        [Tooltip("Where the FIRST slot sits at run start (Feature 010: populated road " +
                 "from second one; kept farther out than traffic so the opening " +
                 "seconds never demand an instant dodge).")]
        [SerializeField] private float firstSlotDistance = 70f;

        [Header("Fairness")]
        [Tooltip("Required clear space (edge-to-edge) around a new obstacle in its lane.")]
        [SerializeField] private float minObstacleClearance = 14f;

        [Tooltip("Z-window used for the 'never block all lanes' rule.")]
        [SerializeField] private float blockCheckWindow = 22f;

        [Tooltip("Forced empty slot after this many obstacles in a row.")]
        [SerializeField] private int maxConsecutiveObstacles = 2;

        private float _nextSlotZ;
        private int _consecutiveSpawns;

        private void Start()
        {
            if (player == null || obstacleManager == null || occupancy == null)
            {
                Debug.LogError("[ObstacleSpawner] Missing references — obstacles disabled.");
                enabled = false;
                return;
            }
            _nextSlotZ = player.position.z + firstSlotDistance; // road starts populated
        }

        private void Update()
        {
            while (player.position.z + spawnAheadDistance >= _nextSlotZ)
            {
                ProcessSlot(_nextSlotZ);
                _nextSlotZ += Random.Range(minSlotGap, maxSlotGap);
            }
        }

        private void ProcessSlot(float z)
        {
            if (_consecutiveSpawns >= maxConsecutiveObstacles)
            {
                _consecutiveSpawns = 0;
                return;
            }

            int typeIndex = obstacleManager.PickTypeIndex();
            float halfLength = obstacleManager.NominalHalfLength(typeIndex);

            int firstLane = Random.Range(0, 3);
            for (int i = 0; i < 3; i++)
            {
                int lane = (firstLane + i) % 3;

                if (!occupancy.IsAreaClear(lane, z, halfLength, minObstacleClearance)) continue;
                if (occupancy.WouldBlockAllLanes(lane, z, blockCheckWindow)) continue;

                if (obstacleManager.Spawn(typeIndex, lane, z))
                    _consecutiveSpawns++;
                return;
            }

            _consecutiveSpawns = 0; // no fair lane — skip the slot
        }

        /// <summary>Debug: obstacle spawn horizon (red).</summary>
        private void OnDrawGizmosSelected()
        {
            if (player == null) return;
            Gizmos.color = Color.red;
            float horizonZ = player.position.z + spawnAheadDistance;
            Gizmos.DrawLine(new Vector3(-8f, 0.3f, horizonZ), new Vector3(8f, 0.3f, horizonZ));
        }
    }
}
