using System;
using UnityEngine;

namespace HighwayHavoc.Player
{
    /// <summary>
    /// Runtime data for the CURRENT run only (session state, not persistence).
    ///
    /// - Lives: starts at the MDD's 3; collision logic decrements it.
    /// - Coins: SESSION coins earned this run (the Feature 008 economy split:
    ///   session coins live here and reset with the scene; BANK coins live in
    ///   SaveManager and only change at run end / in the Garage).
    /// - Distance: the score, per the MDD ("score is based entirely on distance
    ///   traveled"). Accumulated by PlayerController each frame.
    /// - Shields/Magnets/Crashes: session counters consumed by the statistics
    ///   and mission systems at run end.
    ///
    /// The events below let observers (MissionRunTracker) react to session
    /// changes without this class knowing missions exist — gameplay stays free
    /// of mission logic (Feature 008 rule).
    /// </summary>
    public class PlayerData : MonoBehaviour
    {
        [Header("Config")]
        [Tooltip("Lives at the start of a run (MDD: 3).")]
        [SerializeField] private int startingLives = 3;

        // ---- Session state ----
        public int Lives { get; private set; }
        public int Coins { get; private set; }
        public float DistanceMeters { get; private set; }
        public int ShieldsCollected { get; private set; }
        public int MagnetsCollected { get; private set; }
        public int Crashes { get; private set; }

        // ---- Session events (Feature 008: observed by MissionRunTracker) ----
        public event Action<int> OnCoinsCollected;   // amount just collected
        public event Action OnShieldCollected;
        public event Action OnMagnetCollected;
        public event Action OnCrashed;

        private void Awake()
        {
            Lives = startingLives;
            Coins = 0;
            DistanceMeters = 0f;
            ShieldsCollected = 0;
            MagnetsCollected = 0;
            Crashes = 0;
        }

        /// <summary>Called by PlayerController every frame with the distance covered this frame.</summary>
        public void AddDistance(float meters) => DistanceMeters += Mathf.Max(0f, meters);

        /// <summary>Called by Coin on pickup.</summary>
        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Coins += amount;
            OnCoinsCollected?.Invoke(amount);
        }

        /// <summary>Called by ShieldPowerup on pickup (session counter for stats/missions).</summary>
        public void RecordShieldPickup()
        {
            ShieldsCollected++;
            OnShieldCollected?.Invoke();
        }

        /// <summary>Called by MagnetPowerup on pickup (session counter for stats/missions).</summary>
        public void RecordMagnetPickup()
        {
            MagnetsCollected++;
            OnMagnetCollected?.Invoke();
        }

        /// <summary>Called by PlayerHealth when a life is actually lost (shield-absorbed hits don't count).</summary>
        public void RecordCrash()
        {
            Crashes++;
            OnCrashed?.Invoke();
        }

        /// <summary>Called by the collision system. Returns remaining lives.</summary>
        public int LoseLife() => Lives = Mathf.Max(0, Lives - 1);
    }
}
