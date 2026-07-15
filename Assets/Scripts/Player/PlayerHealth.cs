using System;
using System.Collections;
using UnityEngine;

namespace HighwayHavoc.Player
{
    /// <summary>
    /// Owns the player's damage state: applying hits, temporary invincibility,
    /// and the crash response (slowdown + knockback). Lives themselves stay in
    /// PlayerData (single source of session state); this class is the LOGIC
    /// around them.
    ///
    /// Crash flow:
    ///   TakeHit() -> life lost -> invincibility starts (ignore further hits)
    ///             -> DamageFlash blinks the model
    ///             -> SpeedMultiplier drops to crashSlowdown, eases back to 1
    ///             -> small backward knockback slide
    ///             -> OnDied fires if lives hit zero (GameOverController listens)
    ///
    /// PlayerController multiplies the ramped speed by SpeedMultiplier, so
    /// this class never touches PlayerMovement — modules stay independent.
    /// All timings use SCALED time, so Time.timeScale = 0 (game over / future
    /// pause) freezes everything here automatically.
    /// </summary>
    [RequireComponent(typeof(PlayerData))]
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Invincibility")]
        [Tooltip("Seconds of invincibility after a hit (further hits ignored).")]
        [SerializeField] private float invincibilityDuration = 2.0f;

        [Header("Crash Response")]
        [Tooltip("Forward speed multiplier immediately after a crash. 0 = full stop.")]
        [Range(0f, 1f)]
        [SerializeField] private float crashSlowdown = 0f;

        [Tooltip("Seconds to ease from the slowdown back to full speed.")]
        [SerializeField] private float crashRecoveryTime = 1.2f;

        [Tooltip("MAXIMUM backward slide after a crash, in meters.")]
        [SerializeField] private float maxKnockback = 2.5f;

        /// <summary>Multiplier PlayerController applies to the ramped speed (1 = normal).</summary>
        public float SpeedMultiplier { get; private set; } = 1f;

        /// <summary>True while post-hit invincibility is active.</summary>
        public bool IsInvincible { get; private set; }

        /// <summary>True while a collected Shield power-up is unspent (MDD: blocks ONE collision).</summary>
        public bool HasShield { get; private set; }

        /// <summary>Fired once when lives reach zero.</summary>
        public event Action OnDied;

        private PlayerData _data;
        private DamageFlash _flash;
        private GameObject _shieldVisual;

        private void Awake()
        {
            _data = GetComponent<PlayerData>();
            _flash = GetComponent<DamageFlash>();
        }

        /// <summary>Called by ShieldPowerup on pickup. Collecting again while shielded just refreshes.</summary>
        public void GrantShield()
        {
            HasShield = true;
            SetShieldVisual(true);
        }

        /// <summary>
        /// Called by PlayerCollisionDetector. Order of filters:
        /// 1. Invincible -> ignore entirely (single crash = single life).
        /// 2. Shield -> consume it INSTEAD of a life; feedback and follow-up
        ///    protection reuse the existing invincibility + flash (no
        ///    duplicated invincibility logic — Feature 006 requirement).
        /// 3. Otherwise -> normal crash.
        /// </summary>
        public void TakeHit()
        {
            if (IsInvincible) return;

            Core.AudioManager.Play(Core.Sfx.Crash); // any impact sounds like one (Feature 009)

            if (HasShield)
            {
                HasShield = false;
                SetShieldVisual(false);
                StartCoroutine(InvincibilityRoutine()); // brief grace, same system
                if (_flash != null) _flash.Play(invincibilityDuration);
                return; // no life lost, no crash slowdown — the shield absorbed it
            }

            int remaining = _data.LoseLife();
            _data.RecordCrash(); // session counter for statistics + missions (Feature 008)

            StartCoroutine(InvincibilityRoutine());
            StartCoroutine(CrashRoutine());
            if (_flash != null) _flash.Play(invincibilityDuration);

            if (remaining <= 0)
                OnDied?.Invoke();
        }

        /// <summary>
        /// Lazily-built glowing pad under the car marking the shield as active.
        /// Kept here (not a separate script) because it's two lines of state
        /// tied 1:1 to HasShield.
        /// </summary>
        private void SetShieldVisual(bool on)
        {
            if (_shieldVisual == null)
            {
                _shieldVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _shieldVisual.name = "ShieldVisual";
                Destroy(_shieldVisual.GetComponent<Collider>());
                _shieldVisual.transform.SetParent(transform, false);
                _shieldVisual.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                _shieldVisual.transform.localScale = new Vector3(2.6f, 0.08f, 5.2f); // flat halo pad
                _shieldVisual.GetComponent<MeshRenderer>().sharedMaterial =
                    Core.SimpleMaterialLibrary.Get(new Color(0.25f, 0.75f, 1f));
            }
            _shieldVisual.SetActive(on);
        }

        private IEnumerator InvincibilityRoutine()
        {
            IsInvincible = true;
            yield return new WaitForSeconds(invincibilityDuration);
            IsInvincible = false;
        }

        /// <summary>Slowdown ease-back + knockback slide, together over the recovery time.</summary>
        private IEnumerator CrashRoutine()
        {
            float t = 0f;
            float knockbackApplied = 0f;

            while (t < crashRecoveryTime)
            {
                t += Time.deltaTime;
                float progress = Mathf.Clamp01(t / crashRecoveryTime);

                // Speed: ease from crashSlowdown back to 1 (SmoothStep = gentle).
                SpeedMultiplier = Mathf.Lerp(crashSlowdown, 1f, Mathf.SmoothStep(0f, 1f, progress));

                // Knockback: front-loaded — most of the slide happens early,
                // easing out to a total of maxKnockback meters.
                float targetKnockback = maxKnockback * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, progress * 2f));
                float delta = targetKnockback - knockbackApplied;
                knockbackApplied = targetKnockback;
                transform.position += Vector3.back * delta; // additive with PlayerMovement's forward motion

                yield return null;
            }

            SpeedMultiplier = 1f;
        }
    }
}
