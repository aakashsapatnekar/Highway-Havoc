using HighwayHavoc.Traffic;
using UnityEngine;

namespace HighwayHavoc.Player
{
    /// <summary>
    /// The player's collision sensing (the "CollisionManager" role from the
    /// Feature 005 spec, living on the player because collisions here are
    /// inherently player-vs-hazard — hazards never hit each other).
    ///
    /// Physics setup (the minimum, per spec):
    /// - Player: kinematic Rigidbody + trigger BoxCollider (configured here in
    ///   Awake, sized to the Beetle's footprint, slightly forgiving).
    /// - Hazards: trigger BoxCollider on each pooled root (added by their
    ///   managers). Trigger-vs-trigger with one Rigidbody fires OnTriggerEnter
    ///   with zero physics simulation — no forces, no bounce, no tunneling
    ///   worries at our speeds.
    ///
    /// Hazards are identified by their LaneHazard component rather than a
    /// physics layer: no TagManager setup needed, and anything dangerous is
    /// already a LaneHazard by construction (Feature 004).
    /// </summary>
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerCollisionDetector : MonoBehaviour
    {
        [Header("Player Hitbox (Inspector-configurable)")]
        [Tooltip("Trigger box size. Slightly smaller than the visual model = forgiving, feels fair.")]
        [SerializeField] private Vector3 hitboxSize = new Vector3(1.45f, 1.4f, 3.7f);

        [Tooltip("Hitbox center offset from the player root.")]
        [SerializeField] private Vector3 hitboxCenter = new Vector3(0f, 0.8f, 0f);

        private PlayerHealth _health;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();

            // Kinematic Rigidbody: makes trigger events fire; never simulated.
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = hitboxSize;
            box.center = hitboxCenter;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Only DANGEROUS hazards hurt (vehicles, obstacles). Collectibles
            // are also LaneHazards (for overlap checks) but handle their own
            // pickup — IsDangerous is the dividing line (Feature 006).
            var hazard = other.GetComponentInParent<LaneHazard>();
            if (hazard == null || !hazard.IsDangerous) return;

            _health.TakeHit(); // shield & invincibility filtering happen inside
        }
    }
}
