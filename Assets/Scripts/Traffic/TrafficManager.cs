using System.Collections.Generic;
using HighwayHavoc.Core;
using UnityEngine;

namespace HighwayHavoc.Traffic
{
    /// <summary>
    /// Inspector-editable settings for one vehicle category: how likely it is
    /// to spawn and how many pooled instances exist.
    /// </summary>
    [System.Serializable]
    public class TrafficCategorySettings
    {
        public TrafficVehicleModels.Category category;
        [Tooltip("Relative spawn weight (probabilities are weights normalized).")]
        public float weight = 1f;
        [Tooltip("Pooled instances of this category (created once at startup).")]
        public int poolSize = 6;
    }

    /// <summary>
    /// Owns traffic LIFECYCLE: per-category pools (prewarmed at startup),
    /// spawning on request, the uniform traffic speed, and the despawn sweep
    /// that returns vehicles to their pool once far enough behind the player.
    /// WHERE/WHEN to spawn is TrafficSpawner's job.
    ///
    /// Speed design: one shared speed (+ optional variation, DEFAULT 0). With
    /// uniform speed, all vehicle-to-vehicle gaps are frozen at spawn, so the
    /// fairness rules checked at spawn time hold forever. Nonzero variation
    /// makes traffic drift relative to each other and initially-fair patterns
    /// can converge into walls — turn it up only with eyes open.
    /// </summary>
    public class TrafficManager : MonoBehaviour
    {
        [Header("References")]
        public Transform player;
        public LaneConfig laneConfig;
        public LaneOccupancy occupancy;

        [Header("Traffic Speed (m/s)")]
        [Tooltip("Uniform forward speed of all traffic.")]
        [SerializeField] private float trafficSpeed = 8f;

        [Tooltip("± random variation per vehicle. Keep 0 to guarantee fairness (see class comment).")]
        [SerializeField] private float speedVariation = 0f;

        [Header("Despawning")]
        [Tooltip("Meters behind the player at which a vehicle returns to its pool.")]
        [SerializeField] private float despawnBehindDistance = 35f;

        [Header("Categories (weights & pool sizes)")]
        [SerializeField] private TrafficCategorySettings[] categories =
        {
            new TrafficCategorySettings { category = TrafficVehicleModels.Category.Compact,  weight = 3f, poolSize = 6 },
            new TrafficCategorySettings { category = TrafficVehicleModels.Category.Sedan,    weight = 3f, poolSize = 6 },
            new TrafficCategorySettings { category = TrafficVehicleModels.Category.Suv,      weight = 2f, poolSize = 5 },
            new TrafficCategorySettings { category = TrafficVehicleModels.Category.Pickup,   weight = 1.5f, poolSize = 4 },
            new TrafficCategorySettings { category = TrafficVehicleModels.Category.BoxTruck, weight = 1f, poolSize = 3 },
        };

        private SimplePool<TrafficVehicle>[] _pools;
        private readonly List<TrafficVehicle> _active = new List<TrafficVehicle>();

        private void Start()
        {
            // Prewarm one pool per category. Each pooled root gets its model
            // built ONCE here; spawning later is activate + reposition only.
            _pools = new SimplePool<TrafficVehicle>[categories.Length];
            for (int i = 0; i < categories.Length; i++)
            {
                int idx = i; // capture for the factory closure
                _pools[i] = new SimplePool<TrafficVehicle>(
                    categories[i].category.ToString(),
                    categories[i].poolSize,
                    () => CreatePooledVehicle(idx));
            }
        }

        private TrafficVehicle CreatePooledVehicle(int categoryIndex)
        {
            var go = new GameObject("Traffic_" + categories[categoryIndex].category);
            go.transform.SetParent(transform, false);

            var vehicle = go.AddComponent<TrafficVehicle>();
            float halfLength = TrafficVehicleModels.Build(categories[categoryIndex].category, go.transform);

            // Gameplay collider (Feature 005): ONE trigger box on the root,
            // sized per category and shrunk ~10% versus the visual so grazes
            // feel fair. Art meshes stay collider-free.
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            Vector3 size = CategoryColliderSize(categories[categoryIndex].category, halfLength);
            box.size = size;
            box.center = new Vector3(0f, size.y * 0.5f, 0f);

            // Footprint is fixed per pooled instance; record it via Launch at
            // spawn (lane changes each time, halfLength doesn't — stash it).
            vehicle.Launch(0, halfLength, 0f, categoryIndex);
            return vehicle;
        }

        /// <summary>Trigger-box size per category (width, height, length ≈ 90% of visual).</summary>
        private static Vector3 CategoryColliderSize(TrafficVehicleModels.Category c, float halfLength)
        {
            float length = halfLength * 2f * 0.9f;
            switch (c)
            {
                case TrafficVehicleModels.Category.Compact:  return new Vector3(1.5f, 1.5f, length);
                case TrafficVehicleModels.Category.Sedan:    return new Vector3(1.6f, 1.4f, length);
                case TrafficVehicleModels.Category.Suv:      return new Vector3(1.7f, 1.8f, length);
                case TrafficVehicleModels.Category.Pickup:   return new Vector3(1.7f, 1.7f, length);
                default:                                     return new Vector3(1.9f, 2.6f, length); // box truck
            }
        }

        /// <summary>Weighted random category index (Inspector weights).</summary>
        public int PickCategoryIndex()
        {
            float total = 0f;
            foreach (var c in categories) total += Mathf.Max(0f, c.weight);

            float roll = Random.value * total;
            for (int i = 0; i < categories.Length; i++)
            {
                roll -= Mathf.Max(0f, categories[i].weight);
                if (roll <= 0f) return i;
            }
            return categories.Length - 1;
        }

        /// <summary>
        /// Peeks the footprint of a category without spawning (spawner needs
        /// the half-length for clearance checks BEFORE committing).
        /// Uses the category's nominal length; per-instance variation is small
        /// enough that the extra clearance margin absorbs it.
        /// </summary>
        public float NominalHalfLength(int categoryIndex)
        {
            switch (categories[categoryIndex].category)
            {
                case TrafficVehicleModels.Category.Compact:  return 1.8f;
                case TrafficVehicleModels.Category.Sedan:    return 2.3f;
                case TrafficVehicleModels.Category.Suv:      return 2.4f;
                case TrafficVehicleModels.Category.Pickup:   return 2.7f;
                default:                                     return 3.8f;
            }
        }

        /// <summary>Spawns a vehicle of the given category at (lane, z). Returns false if its pool is dry.</summary>
        public bool Spawn(int categoryIndex, int lane, float z)
        {
            TrafficVehicle v = _pools[categoryIndex].Get();
            if (v == null) return false;

            float x = laneConfig != null ? laneConfig.LaneToX(lane)
                                         : (lane - 1) * LaneConfig.FallbackLaneWidth;
            v.transform.position = new Vector3(x, 0f, z);

            float speed = trafficSpeed + Random.Range(-speedVariation, speedVariation);
            v.Launch(lane, v.HalfLength, Mathf.Max(0.5f, speed), categoryIndex);

            _active.Add(v);
            occupancy.Register(v);
            return true;
        }

        private void Update()
        {
            if (player == null) return;

            // Despawn sweep (backwards: safe removal while iterating).
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                TrafficVehicle v = _active[i];
                if (player.position.z - v.Z > despawnBehindDistance)
                {
                    occupancy.Unregister(v);
                    _active.RemoveAt(i);
                    _pools[v.CategoryIndex].Release(v);
                }
            }
        }
    }
}
