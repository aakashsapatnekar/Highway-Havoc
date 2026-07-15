using UnityEngine;

namespace HighwayHavoc.Core
{
    /// <summary>
    /// The MDD camera: fixed isometric angle, smooth follow, NEVER rotates.
    ///
    /// - Rotation is set exactly once (from Inspector-configurable pitch/yaw)
    ///   and never touched again — guaranteed non-rotating by construction.
    /// - Position smoothly follows the target with a configurable offset
    ///   (height / distance behind), using SmoothDamp in LateUpdate so the
    ///   camera moves after the player has moved this frame (no jitter).
    /// - Lateral follow is weighted: 0 keeps the camera centered over the road
    ///   (classic isometric-runner feel), 1 tracks the player's lane fully.
    /// - Optional orthographic projection for a true isometric look; default
    ///   is perspective, which reads better with low-poly depth. Both are
    ///   Inspector-switchable per the Configurable Game Variables guideline.
    /// </summary>
    public class IsometricCameraController : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("What to follow — the player. Assigned by the scene builder.")]
        public Transform target;

        [Header("Framing (Inspector-configurable)")]
        [Tooltip("Camera height above the target, in meters.")]
        [SerializeField] private float height = 11f;

        [Tooltip("How far BEHIND the target the camera sits, in meters.")]
        [SerializeField] private float distanceBehind = 9f;

        [Tooltip("Downward tilt in degrees. ~40–50 reads as isometric.")]
        [SerializeField] private float pitchDegrees = 45f;

        [Tooltip("Yaw in degrees. 0 = looking straight down the highway.")]
        [SerializeField] private float yawDegrees = 0f;

        [Header("Follow Feel")]
        [Tooltip("0 = camera stays centered over the road; 1 = fully follows lane changes.")]
        [Range(0f, 1f)]
        [SerializeField] private float lateralFollowWeight = 0.35f;

        [Tooltip("Approx. seconds for the camera to catch up. Lower = tighter.")]
        [SerializeField] private float smoothTime = 0.20f;

        [Header("Projection")]
        [Tooltip("True isometric uses orthographic projection; perspective shows more depth.")]
        [SerializeField] private bool useOrthographic = false;

        [Tooltip("Orthographic size (half of vertical view height) when orthographic.")]
        [SerializeField] private float orthographicSize = 8f;

        private Vector3 _velocity; // SmoothDamp state

        private void Start()
        {
            // The one and only place rotation is set. Never rotates afterwards.
            transform.rotation = Quaternion.Euler(pitchDegrees, yawDegrees, 0f);

            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.orthographic = useOrthographic;
                if (useOrthographic) cam.orthographicSize = orthographicSize;
            }

            // Snap to the correct spot on scene start (no swoop-in).
            if (target != null)
                transform.position = DesiredPosition();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = Vector3.SmoothDamp(
                transform.position, DesiredPosition(), ref _velocity, smoothTime);
        }

        private Vector3 DesiredPosition() => new Vector3(
            target.position.x * lateralFollowWeight,
            height,
            target.position.z - distanceBehind);
    }
}
