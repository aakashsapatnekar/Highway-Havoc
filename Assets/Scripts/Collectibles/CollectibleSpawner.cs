using HighwayHavoc.Traffic;
using UnityEngine;

namespace HighwayHavoc.Collectibles
{
    /// <summary>
    /// WHEN/WHERE for collectibles — same slot pattern as the other spawners.
    /// Coins spawn in configurable GROUPS: one slot places 1..N coins in a
    /// straight line down one lane (classic runner pickup trail). Power-ups
    /// use their own, much sparser slot track.
    ///
    /// Every individual position is clearance-checked against the shared
    /// LaneOccupancy (traffic, obstacles, AND other collectibles), so nothing
    /// spawns inside anything else. Positions that fail are simply skipped.
    /// </summary>
    public class CollectibleSpawner : MonoBehaviour
    {
        [Header("References")]
        public Transform player;
        public CollectibleManager manager;
        public LaneOccupancy occupancy;

        [Header("Coins")]
        [Tooltip("How far ahead coins appear.")]
        [SerializeField] private float spawnAheadDistance = 150f;

        [Tooltip("Min/max distance between coin-group slots (spawn rate).")]
        [SerializeField] private Vector2 coinSlotGap = new Vector2(30f, 70f);

        [Tooltip("Coins per group: min (x) to max (y).")]
        [SerializeField] private Vector2Int coinGroupSize = new Vector2Int(3, 6);

        [Tooltip("Spacing between coins within a group, meters.")]
        [SerializeField] private float coinSpacing = 2.6f;

        [Tooltip("Required clear space around each coin (edge-to-edge).")]
        [SerializeField] private float coinClearance = 1.0f;

        [Header("Power-ups")]
        [Tooltip("Min/max distance between power-up slots (spawn rate — sparse!).")]
        [SerializeField] private Vector2 powerupSlotGap = new Vector2(180f, 320f);

        [Tooltip("Required clear space around a power-up.")]
        [SerializeField] private float powerupClearance = 4f;

        [Tooltip("Relative chance of Shield vs Magnet.")]
        [SerializeField] private float shieldWeight = 1f;
        [SerializeField] private float magnetWeight = 1f;

        private float _nextCoinSlotZ;
        private float _nextPowerupSlotZ;

        private void Start()
        {
            if (player == null || manager == null || occupancy == null)
            {
                Debug.LogError("[CollectibleSpawner] Missing references — collectibles disabled.");
                enabled = false;
                return;
            }
            // Feature 010 balancing: first coins appear just ahead at run start
            // (the road begins populated); power-ups keep their sparse cadence.
            _nextCoinSlotZ = player.position.z + 45f;
            _nextPowerupSlotZ = player.position.z + spawnAheadDistance * 1.5f;
        }

        private void Update()
        {
            while (player.position.z + spawnAheadDistance >= _nextCoinSlotZ)
            {
                SpawnCoinGroup(_nextCoinSlotZ);
                _nextCoinSlotZ += Random.Range(coinSlotGap.x, coinSlotGap.y);
            }

            while (player.position.z + spawnAheadDistance >= _nextPowerupSlotZ)
            {
                SpawnPowerup(_nextPowerupSlotZ);
                _nextPowerupSlotZ += Random.Range(powerupSlotGap.x, powerupSlotGap.y);
            }
        }

        private void SpawnCoinGroup(float startZ)
        {
            int coinType = manager.TypeIndexOf(CollectibleModels.Type.Coin);
            float halfLength = manager.NominalHalfLength(coinType);
            int count = Random.Range(coinGroupSize.x, coinGroupSize.y + 1);
            int lane = Random.Range(0, 3);

            // A straight trail down ONE lane. Each position is checked
            // individually; blocked positions are skipped, not relocated —
            // partial trails look intentional.
            for (int i = 0; i < count; i++)
            {
                float z = startZ + i * coinSpacing;
                if (!occupancy.IsAreaClear(lane, z, halfLength, coinClearance)) continue;
                manager.Spawn(coinType, lane, z);
            }
        }

        private void SpawnPowerup(float z)
        {
            float total = Mathf.Max(0.01f, shieldWeight + magnetWeight);
            var t = Random.value * total < shieldWeight
                ? CollectibleModels.Type.Shield
                : CollectibleModels.Type.Magnet;

            int typeIndex = manager.TypeIndexOf(t);
            float halfLength = manager.NominalHalfLength(typeIndex);

            // Try lanes in random order; skip the slot if none is clear.
            int firstLane = Random.Range(0, 3);
            for (int i = 0; i < 3; i++)
            {
                int lane = (firstLane + i) % 3;
                if (!occupancy.IsAreaClear(lane, z, halfLength, powerupClearance)) continue;
                manager.Spawn(typeIndex, lane, z);
                return;
            }
        }

        /// <summary>Debug: collectible spawn horizon (yellow).</summary>
        private void OnDrawGizmosSelected()
        {
            if (player == null) return;
            Gizmos.color = Color.yellow;
            float horizonZ = player.position.z + spawnAheadDistance;
            Gizmos.DrawLine(new Vector3(-8f, 0.8f, horizonZ), new Vector3(8f, 0.8f, horizonZ));
        }
    }
}
