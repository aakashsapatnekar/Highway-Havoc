using UnityEngine;

namespace HighwayHavoc.Player
{
    /// <summary>
    /// Difficulty via forward speed, per the MDD: speed increases continuously
    /// over time (Chrome Dino style), smoothly, with a cap.
    ///
    /// Curve model: linear ramp — CurrentSpeed = start + acceleration * elapsed,
    /// clamped to maxSpeed. Chosen as the simplest maintainable option; if the
    /// MDD later wants easing, swap the formula here (or promote to an
    /// AnimationCurve field) without touching any caller.
    ///
    /// All values are Inspector-configurable per the Configurable Game
    /// Variables guideline. Units are meters/second (multiply by 3.6 for km/h).
    /// </summary>
    public class SpeedProgression : MonoBehaviour
    {
        [Header("Speed Curve (m/s)")]
        [Tooltip("Forward speed at the start of a run.")]
        [SerializeField] private float startingSpeed = 12f;

        [Tooltip("Hard cap on forward speed.")]
        [SerializeField] private float maxSpeed = 40f;

        [Tooltip("Speed gained per second of survival (m/s per second).")]
        [SerializeField] private float accelerationPerSecond = 0.25f;

        private float _elapsed;

        /// <summary>
        /// Current forward speed in m/s. Read by PlayerController each frame.
        /// Per MDD v1.3 this curve is IDENTICAL for all 16 vehicles — vehicle
        /// stats are Garage presentation only and never touch gameplay.
        /// </summary>
        public float CurrentSpeed =>
            Mathf.Min(maxSpeed, startingSpeed + accelerationPerSecond * _elapsed);

        private void Update()
        {
            // Time.deltaTime (scaled) so a future pause menu (timeScale = 0)
            // automatically freezes the ramp too.
            _elapsed += Time.deltaTime;
        }
    }
}
