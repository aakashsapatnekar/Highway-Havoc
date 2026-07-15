using System.Collections.Generic;
using HighwayHavoc.Core;
using UnityEngine;

namespace HighwayHavoc.Traffic
{
    /// <summary>Inspector settings for one obstacle type.</summary>
    [System.Serializable]
    public class ObstacleTypeSettings
    {
        public ObstacleModels.Type type;
        [Tooltip("Relative spawn weight.")]
        public float weight = 1f;
        [Tooltip("Pooled instances (created once at startup).")]
        public int poolSize = 8;
    }

    /// <summary>
    /// Obstacle lifecycle: per-type pools, spawn on request, despawn sweep.
    /// Mirrors TrafficManager exactly (same Manager/Spawner split), minus
    /// movement — obstacles sit still until the player leaves them behind.
    /// </summary>
    public class ObstacleManager : MonoBehaviour
    {
        [Header("References")]
        public Transform player;
        public LaneConfig laneConfig;
        public LaneOccupancy occupancy;

        [Header("Despawning")]
        [Tooltip("Meters behind the player at which an obstacle returns to its pool.")]
        [SerializeField] private float despawnBehindDistance = 35f;

        [Header("Types (weights & pool sizes)")]
        [SerializeField] private ObstacleTypeSettings[] types =
        {
            new ObstacleTypeSettings { type = ObstacleModels.Type.Cone,    weight = 2f, poolSize = 10 },
            new ObstacleTypeSettings { type = ObstacleModels.Type.Pothole, weight = 1.5f, poolSize = 8 },
        };

        private SimplePool<StaticObstacle>[] _pools;
        private readonly List<StaticObstacle> _active = new List<StaticObstacle>();

        private void Start()
        {
            _pools = new SimplePool<StaticObstacle>[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                int idx = i;
                _pools[i] = new SimplePool<StaticObstacle>(
                    types[i].type.ToString(),
                    types[i].poolSize,
                    () => CreatePooledObstacle(idx));
            }
        }

        private StaticObstacle CreatePooledObstacle(int typeIndex)
        {
            var go = new GameObject("Obstacle_" + types[typeIndex].type);
            go.transform.SetParent(transform, false);

            var obstacle = go.AddComponent<StaticObstacle>();
            float halfLength = ObstacleModels.Build(types[typeIndex].type, go.transform);

            // Gameplay collider (Feature 005): trigger box on the root.
            // Pothole box is flat but tall enough (0.5) to overlap the
            // player's hitbox, which starts near the ground.
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            bool isCone = types[typeIndex].type == ObstacleModels.Type.Cone;
            box.size = isCone ? new Vector3(0.5f, 0.8f, 0.6f) : new Vector3(1.1f, 0.5f, 1.4f);
            box.center = new Vector3(0f, box.size.y * 0.5f, 0f);

            obstacle.Place(0, halfLength, typeIndex);
            return obstacle;
        }

        public int PickTypeIndex()
        {
            float total = 0f;
            foreach (var t in types) total += Mathf.Max(0f, t.weight);

            float roll = Random.value * total;
            for (int i = 0; i < types.Length; i++)
            {
                roll -= Mathf.Max(0f, types[i].weight);
                if (roll <= 0f) return i;
            }
            return types.Length - 1;
        }

        public float NominalHalfLength(int typeIndex) =>
            types[typeIndex].type == ObstacleModels.Type.Cone ? 0.35f : 0.85f;

        /// <summary>Spawns an obstacle of the given type at (lane, z). False if pool dry.</summary>
        public bool Spawn(int typeIndex, int lane, float z)
        {
            StaticObstacle o = _pools[typeIndex].Get();
            if (o == null) return false;

            float x = laneConfig != null ? laneConfig.LaneToX(lane)
                                         : (lane - 1) * LaneConfig.FallbackLaneWidth;
            o.transform.position = new Vector3(x, 0f, z);
            o.Place(lane, o.HalfLength, typeIndex);

            _active.Add(o);
            occupancy.Register(o);
            return true;
        }

        private void Update()
        {
            if (player == null) return;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                StaticObstacle o = _active[i];
                if (player.position.z - o.Z > despawnBehindDistance)
                {
                    occupancy.Unregister(o);
                    _active.RemoveAt(i);
                    _pools[o.TypeIndex].Release(o);
                }
            }
        }
    }
}
