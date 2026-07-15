using System.Collections;
using HighwayHavoc.Core;
using HighwayHavoc.Player;
using HighwayHavoc.Traffic;
using UnityEngine;

namespace HighwayHavoc.Collectibles
{
    /// <summary>
    /// Base class for anything the player picks up (coins, power-ups).
    ///
    /// Extends LaneHazard so collectibles live in the SAME LaneOccupancy
    /// registry as traffic and obstacles — one registry keeps everything
    /// overlap-free. The two overridden flags define their nature:
    /// - IsDangerous  = false : the collision detector ignores them.
    /// - BlocksLanes  = false : they never trip the fairness rule.
    ///
    /// Pickup is self-detected (OnTriggerEnter fires here too because the
    /// player carries the Rigidbody). Collect flow: collider off -> subclass
    /// effect -> shrink animation -> return to pool via the manager.
    /// </summary>
    public abstract class Collectible : LaneHazard
    {
        public override bool IsDangerous => false;
        public override bool BlocksLanes => false;

        [Tooltip("Seconds for the shrink-out collection animation.")]
        [SerializeField] private float collectAnimDuration = 0.15f;

        /// <summary>Which type pool this belongs to (for correct release).</summary>
        public int TypeIndex { get; private set; }

        protected CollectibleManager Manager { get; private set; }
        private Collider _trigger;
        private bool _collected;

        /// <summary>Manager calls once at pool build time.</summary>
        public void Setup(CollectibleManager manager, int typeIndex, float halfLength)
        {
            Manager = manager;
            TypeIndex = typeIndex;
            SetPlacement(0, halfLength);
            _trigger = GetComponent<Collider>();
        }

        /// <summary>Manager calls at spawn: reset for reuse.</summary>
        public void ResetForSpawn(int lane)
        {
            SetPlacement(lane, HalfLength);
            _collected = false;
            transform.localScale = Vector3.one;
            if (_trigger != null) _trigger.enabled = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;

            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            _collected = true;
            if (_trigger != null) _trigger.enabled = false; // no double-collect
            OnCollected(player);
            StartCoroutine(CollectAnimation());
        }

        /// <summary>Subclass effect (add coin, grant shield, start magnet...).</summary>
        protected abstract void OnCollected(PlayerController player);

        /// <summary>Simple scale-out, then back to the pool.</summary>
        private IEnumerator CollectAnimation()
        {
            Vector3 start = transform.localScale;
            float t = 0f;
            while (t < collectAnimDuration)
            {
                t += Time.deltaTime;
                transform.localScale = start * (1f - Mathf.Clamp01(t / collectAnimDuration));
                yield return null;
            }
            Manager.ReleaseCollected(this);
        }
    }

    /// <summary>
    /// Procedural placeholder visuals: gold coin disc, blue shield orb,
    /// red horseshoe magnet. Same swappable-primitive pattern as every other
    /// model builder in the project. Returns half-length for occupancy checks.
    /// </summary>
    public static class CollectibleModels
    {
        public enum Type { Coin = 0, Shield = 1, Magnet = 2 }

        private static readonly Color Gold = new Color(1.00f, 0.82f, 0.20f);
        private static readonly Color ShieldBlue = new Color(0.25f, 0.65f, 1.00f);
        private static readonly Color MagnetRed = new Color(0.90f, 0.20f, 0.20f);
        private static readonly Color MagnetTip = new Color(0.92f, 0.92f, 0.92f);

        public static float Build(Type type, Transform parent)
        {
            switch (type)
            {
                case Type.Coin:
                    // Upright spinning disc at grab height.
                    Part(parent, PrimitiveType.Cylinder, new Vector3(0, 0.8f, 0),
                         new Vector3(0.7f, 0.05f, 0.7f), Quaternion.Euler(90, 0, 0), Gold);
                    return 0.35f;

                case Type.Shield:
                    Part(parent, PrimitiveType.Sphere, new Vector3(0, 0.9f, 0),
                         new Vector3(0.9f, 0.9f, 0.9f), Quaternion.identity, ShieldBlue);
                    return 0.45f;

                default: // Magnet: red U (two legs + bridge) with white tips.
                    Part(parent, PrimitiveType.Cube, new Vector3(-0.28f, 0.85f, 0),
                         new Vector3(0.22f, 0.6f, 0.22f), Quaternion.identity, MagnetRed);
                    Part(parent, PrimitiveType.Cube, new Vector3(0.28f, 0.85f, 0),
                         new Vector3(0.22f, 0.6f, 0.22f), Quaternion.identity, MagnetRed);
                    Part(parent, PrimitiveType.Cube, new Vector3(0, 1.25f, 0),
                         new Vector3(0.78f, 0.22f, 0.22f), Quaternion.identity, MagnetRed);
                    Part(parent, PrimitiveType.Cube, new Vector3(-0.28f, 0.52f, 0),
                         new Vector3(0.24f, 0.10f, 0.24f), Quaternion.identity, MagnetTip);
                    Part(parent, PrimitiveType.Cube, new Vector3(0.28f, 0.52f, 0),
                         new Vector3(0.24f, 0.10f, 0.24f), Quaternion.identity, MagnetTip);
                    return 0.45f;
            }
        }

        private static void Part(Transform p, PrimitiveType type, Vector3 pos,
                                 Vector3 scale, Quaternion rot, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = rot;
            Object.Destroy(go.GetComponent<Collider>()); // pickup collider lives on the root
            go.GetComponent<MeshRenderer>().sharedMaterial = SimpleMaterialLibrary.Get(color);
        }
    }
}
