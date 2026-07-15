using UnityEngine;

namespace HighwayHavoc.Collectibles
{
    /// <summary>
    /// Lives on the player. While active, smoothly pulls every active coin
    /// within the radius toward the player using MoveTowards — no teleporting,
    /// and collection still happens through the coin's normal trigger contact,
    /// so there is exactly one collection code path.
    ///
    /// The magnet queries CollectibleManager's live coin list (no per-frame
    /// physics queries, no allocation). Collecting a second magnet while one
    /// is active simply refreshes the timer.
    /// </summary>
    public class CoinMagnet : MonoBehaviour
    {
        [Header("References (wired by the scene builder)")]
        public CollectibleManager collectibleManager;

        [Header("Magnet (Inspector-configurable)")]
        [Tooltip("Seconds the magnet stays active per pickup.")]
        [SerializeField] private float duration = 6f;

        [Tooltip("Attraction radius in meters.")]
        [SerializeField] private float radius = 9f;

        [Tooltip("Coin travel speed toward the player, m/s.")]
        [SerializeField] private float attractionSpeed = 22f;

        /// <summary>True while attracting (HUD indicator reads this).</summary>
        public bool IsActive => _remaining > 0f;

        /// <summary>Seconds left (HUD countdown).</summary>
        public float Remaining => Mathf.Max(0f, _remaining);

        private float _remaining;

        /// <summary>Called by MagnetPowerup on pickup (re-pickup refreshes).</summary>
        public void Activate() => _remaining = duration;

        private void Update()
        {
            if (_remaining <= 0f || collectibleManager == null) return;
            _remaining -= Time.deltaTime;

            // Pull point slightly above the root so coins glide into the car body.
            Vector3 target = transform.position + Vector3.up * 0.7f;
            float sqrRadius = radius * radius;
            float step = attractionSpeed * Time.deltaTime;

            var coins = collectibleManager.ActiveCoins;
            for (int i = 0; i < coins.Count; i++)
            {
                Transform coin = coins[i].transform;
                if ((coin.position - target).sqrMagnitude > sqrRadius) continue;

                coin.position = Vector3.MoveTowards(coin.position, target, step);
            }
        }

        /// <summary>Debug: attraction radius.</summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
