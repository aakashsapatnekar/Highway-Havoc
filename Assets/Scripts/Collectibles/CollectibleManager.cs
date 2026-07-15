using System.Collections.Generic;
using HighwayHavoc.Core;
using HighwayHavoc.Traffic;
using UnityEngine;

namespace HighwayHavoc.Collectibles
{
    /// <summary>Inspector settings for one collectible type.</summary>
    [System.Serializable]
    public class CollectibleTypeSettings
    {
        public CollectibleModels.Type type;
        [Tooltip("Pooled instances (created once at startup).")]
        public int poolSize = 10;
    }

    /// <summary>
    /// Collectible lifecycle, mirroring TrafficManager/ObstacleManager:
    /// per-type prewarmed pools, spawn API, despawn sweep. Also maintains a
    /// live coin list for the CoinMagnet (cheap iteration, no physics queries).
    /// </summary>
    public class CollectibleManager : MonoBehaviour
    {
        [Header("References")]
        public Transform player;
        public LaneConfig laneConfig;
        public LaneOccupancy occupancy;

        [Header("Despawning")]
        [Tooltip("Meters behind the player at which an uncollected item returns to its pool.")]
        [SerializeField] private float despawnBehindDistance = 35f;

        [Header("Types & Pool Sizes")]
        [SerializeField] private CollectibleTypeSettings[] types =
        {
            new CollectibleTypeSettings { type = CollectibleModels.Type.Coin,   poolSize = 30 },
            new CollectibleTypeSettings { type = CollectibleModels.Type.Shield, poolSize = 3 },
            new CollectibleTypeSettings { type = CollectibleModels.Type.Magnet, poolSize = 3 },
        };

        private SimplePool<Collectible>[] _pools;
        private readonly List<Collectible> _active = new List<Collectible>();
        private readonly List<Coin> _activeCoins = new List<Coin>(); // magnet's fast path

        /// <summary>Live coins for the CoinMagnet.</summary>
        public IReadOnlyList<Coin> ActiveCoins => _activeCoins;

        private void Start()
        {
            _pools = new SimplePool<Collectible>[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                int idx = i;
                _pools[i] = new SimplePool<Collectible>(
                    types[i].type.ToString(),
                    types[i].poolSize,
                    () => CreatePooled(idx));
            }
        }

        private Collectible CreatePooled(int typeIndex)
        {
            var t = types[typeIndex].type;
            var go = new GameObject("Collectible_" + t);
            go.transform.SetParent(transform, false);

            // Component per type (each carries its own pickup effect).
            Collectible c;
            switch (t)
            {
                case CollectibleModels.Type.Coin:   c = go.AddComponent<Coin>(); break;
                case CollectibleModels.Type.Shield: c = go.AddComponent<ShieldPowerup>(); break;
                default:                            c = go.AddComponent<MagnetPowerup>(); break;
            }

            float halfLength = CollectibleModels.Build(t, go.transform);

            // Pickup trigger on the root (art parts are collider-free).
            var sphere = go.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.center = new Vector3(0f, 0.85f, 0f);
            sphere.radius = 0.75f; // slightly generous — pickups should feel easy

            c.Setup(this, typeIndex, halfLength);
            return c;
        }

        /// <summary>Nominal footprint for the spawner's clearance checks.</summary>
        public float NominalHalfLength(int typeIndex) =>
            types[typeIndex].type == CollectibleModels.Type.Coin ? 0.35f : 0.45f;

        public int TypeIndexOf(CollectibleModels.Type t)
        {
            for (int i = 0; i < types.Length; i++)
                if (types[i].type == t) return i;
            return 0;
        }

        /// <summary>Spawns one collectible at (lane, z). False if its pool is dry.</summary>
        public bool Spawn(int typeIndex, int lane, float z)
        {
            Collectible c = _pools[typeIndex].Get();
            if (c == null) return false;

            float x = laneConfig != null ? laneConfig.LaneToX(lane)
                                         : (lane - 1) * LaneConfig.FallbackLaneWidth;
            c.transform.position = new Vector3(x, 0f, z);
            c.ResetForSpawn(lane);

            _active.Add(c);
            if (c is Coin coin) _activeCoins.Add(coin);
            occupancy.Register(c);
            return true;
        }

        /// <summary>Collectible calls this after its collect animation finishes.</summary>
        public void ReleaseCollected(Collectible c) => Release(c);

        private void Release(Collectible c)
        {
            occupancy.Unregister(c);
            _active.Remove(c);
            if (c is Coin coin) _activeCoins.Remove(coin);
            _pools[c.TypeIndex].Release(c);
        }

        private void Update()
        {
            if (player == null) return;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Collectible c = _active[i];
                if (player.position.z - c.Z > despawnBehindDistance)
                    Release(c); // uncollected — quietly recycle
            }
        }
    }
}
