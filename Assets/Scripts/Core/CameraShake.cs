using HighwayHavoc.Player;
using UnityEngine;

namespace HighwayHavoc.Core
{
    /// <summary>
    /// Subtle crash feedback: a short decaying positional jitter added AFTER
    /// IsometricCameraController has placed the camera each frame (the
    /// DefaultExecutionOrder guarantees our LateUpdate runs later).
    ///
    /// Listens to PlayerData.OnCrashed — the same session event missions use —
    /// so no gameplay script knows this exists. Scaled time: the Game Over
    /// freeze stops the shake with everything else. Deliberately tiny
    /// (Feature 009: "do not overdo effects").
    /// </summary>
    [DefaultExecutionOrder(100)] // after IsometricCameraController's LateUpdate
    public class CameraShake : MonoBehaviour
    {
        [Tooltip("Session data whose crash event triggers the shake (wired by the scene builder).")]
        public PlayerData playerData;

        [Tooltip("Maximum positional offset at the start of the shake, in meters.")]
        [SerializeField] private float magnitude = 0.22f;

        [Tooltip("How long the shake takes to decay to nothing, in seconds.")]
        [SerializeField] private float duration = 0.4f;

        private float _remaining;

        private void Start()
        {
            if (playerData != null)
                playerData.OnCrashed += HandleCrashed;
        }

        private void OnDestroy()
        {
            if (playerData != null)
                playerData.OnCrashed -= HandleCrashed;
        }

        private void HandleCrashed() => _remaining = duration;

        private void LateUpdate()
        {
            if (_remaining <= 0f) return;

            _remaining -= Time.deltaTime;
            float strength = Mathf.Clamp01(_remaining / duration);
            // Random offset shrinking to zero; camera controller re-anchors the
            // position every frame, so offsets never accumulate.
            transform.position += Random.insideUnitSphere * (magnitude * strength * strength);
        }
    }
}
