using System.Collections;
using UnityEngine;

namespace HighwayHavoc.Player
{
    /// <summary>
    /// Invincibility feedback: blinks the whole vehicle model by toggling its
    /// renderers on/off. Chosen over transparency or color flashing because it
    /// needs no material changes at all — the simplest, most maintainable of
    /// the spec's three options, and it works identically with any future
    /// replacement car model.
    ///
    /// Renderers are cached on first use (the model is spawned at runtime by
    /// VehicleModelFactory, so they don't exist at Awake).
    /// </summary>
    public class DamageFlash : MonoBehaviour
    {
        [Tooltip("Blink toggles per second during invincibility.")]
        [SerializeField] private float blinkFrequency = 8f;

        private Renderer[] _renderers;
        private Coroutine _running;

        /// <summary>Blinks for the given duration, always ending visible.</summary>
        public void Play(float duration)
        {
            if (_renderers == null || _renderers.Length == 0)
                _renderers = GetComponentsInChildren<Renderer>();

            if (_running != null) StopCoroutine(_running);
            _running = StartCoroutine(BlinkRoutine(duration));
        }

        private IEnumerator BlinkRoutine(float duration)
        {
            float interval = 1f / Mathf.Max(1f, blinkFrequency);
            float elapsed = 0f;
            bool visible = false;

            while (elapsed < duration)
            {
                SetVisible(visible = !visible);
                yield return new WaitForSeconds(interval);
                elapsed += interval;
            }

            SetVisible(true); // never end invisible
            _running = null;
        }

        private void SetVisible(bool visible)
        {
            foreach (var r in _renderers)
                if (r != null) r.enabled = visible;
        }
    }
}
