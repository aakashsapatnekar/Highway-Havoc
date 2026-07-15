using UnityEngine;

namespace HighwayHavoc.Player
{
    /// <summary>
    /// Moves the player: constant automatic forward travel plus discrete
    /// 3-lane switching (MDD controls: Left/Right Arrow = one lane).
    ///
    /// Responsibilities are intentionally narrow:
    /// - Reads lane-change input.
    /// - Owns the transform's position (lateral smoothing + forward motion).
    /// - Does NOT know about speed ramps (PlayerController feeds speed in) or
    ///   lives/score (PlayerData) — so each piece can change independently.
    ///
    /// Lane model: index 0 (left), 1 (center), 2 (right). World X of a lane is
    /// (laneIndex - 1) * laneWidth, i.e. the center lane sits on X = 0. Lane
    /// geometry comes from the shared LaneConfig asset (Feature 003), the same
    /// source the road builder and future traffic system read.
    /// </summary>
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Lanes")]
        [Tooltip("Shared lane geometry asset (Assets/Settings/LaneConfig). " +
                 "Also used by the road builder and future traffic system, so " +
                 "lane width is defined in exactly one place (Feature 003).")]
        public Core.LaneConfig laneConfig;

        [Tooltip("Lane the player starts in (0 = left, 1 = center, 2 = right).")]
        [SerializeField] private int startingLane = 1;

        [Header("Lane Change Feel")]
        [Tooltip("Approx. seconds to settle into the target lane. Lower = snappier.")]
        [SerializeField] private float laneChangeSmoothTime = 0.12f;

        private const int LaneCount = Core.LaneConfig.LaneCount;

        private int _currentLane;
        private float _xVelocity;      // SmoothDamp state
        private float _forwardSpeed;   // set each frame by PlayerController

        /// <summary>Current target lane index (0..2). Traffic/missions may read this later.</summary>
        public int CurrentLane => _currentLane;

        private void Awake()
        {
            _currentLane = Mathf.Clamp(startingLane, 0, LaneCount - 1);
            var p = transform.position;
            transform.position = new Vector3(LaneToX(_currentLane), p.y, p.z);
        }

        /// <summary>PlayerController calls this every frame with the ramped speed (m/s).</summary>
        public void SetForwardSpeed(float metersPerSecond) =>
            _forwardSpeed = Mathf.Max(0f, metersPerSecond);

        private void Update()
        {
            ReadLaneInput();

            // Lateral: smooth, responsive glide toward the target lane's X.
            // SmoothDamp (vs. Lerp) gives natural ease-in/ease-out and handles
            // direction changes mid-switch gracefully.
            var pos = transform.position;
            float targetX = LaneToX(_currentLane);
            pos.x = Mathf.SmoothDamp(pos.x, targetX, ref _xVelocity, laneChangeSmoothTime);

            // Forward: automatic, always.
            pos.z += _forwardSpeed * Time.deltaTime;

            transform.position = pos;
        }

        private void ReadLaneInput()
        {
            // GetKeyDown = one lane per press (MDD). Input is accepted even
            // mid-switch, which is what makes it feel responsive.
            if (Input.GetKeyDown(KeyCode.LeftArrow))
                _currentLane = Mathf.Max(0, _currentLane - 1);

            if (Input.GetKeyDown(KeyCode.RightArrow))
                _currentLane = Mathf.Min(LaneCount - 1, _currentLane + 1);
        }

        /// <summary>Lane X comes from the shared config; falls back to the default width if unassigned.</summary>
        private float LaneToX(int lane) =>
            laneConfig != null
                ? laneConfig.LaneToX(lane)
                : (lane - 1) * Core.LaneConfig.FallbackLaneWidth;
    }
}
