using HighwayHavoc.Player;
using UnityEngine;
using UnityEngine.UI;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// Placeholder gameplay HUD, per Phase 2 scope: Current Speed, Distance
    /// Traveled, Remaining Lives, Coins (placeholder counter).
    ///
    /// Pure VIEW: reads from PlayerController/PlayerData every frame and writes
    /// text. It changes nothing and owns no state, so gameplay systems can
    /// evolve without ever caring that a HUD exists. Text fields and the player
    /// reference are assigned by the scene builder (or by hand in the
    /// Inspector). Uses legacy UI Text, same as the menu placeholders; the
    /// styled MDD UI (minimal/modern/rounded) replaces this in a UI pass.
    /// </summary>
    public class GameplayHUD : MonoBehaviour
    {
        [Header("Data Source")]
        public PlayerController player;
        public Player.PlayerHealth playerHealth;          // shield state (Feature 006)
        public Collectibles.CoinMagnet coinMagnet;        // magnet state (Feature 006)

        [Header("Readouts")]
        public Text speedText;
        public Text distanceText;
        public Text livesText;
        public Text coinsText;
        public Text shieldText;
        public Text magnetText;

        // Last displayed values — text (and its string allocation) only updates
        // when a value actually changes (Feature 010: GC-free steady state).
        private int _lastSpeed = -1, _lastDistance = -1, _lastLives = -1, _lastCoins = -1;
        private bool _lastShield;
        private int _lastMagnetTenths = -1;

        private void Update()
        {
            if (player == null) return;

            int speed = Mathf.RoundToInt(player.CurrentSpeed * 3.6f); // m/s -> km/h
            if (speedText != null && speed != _lastSpeed)
            {
                _lastSpeed = speed;
                speedText.text = $"Speed: {speed} km/h";
            }

            int distance = Mathf.FloorToInt(player.Data.DistanceMeters);
            if (distanceText != null && distance != _lastDistance)
            {
                _lastDistance = distance;
                distanceText.text = $"Distance: {distance} m";
            }

            if (livesText != null && player.Data.Lives != _lastLives)
            {
                _lastLives = player.Data.Lives;
                livesText.text = $"Lives: {_lastLives}";
            }

            if (coinsText != null && player.Data.Coins != _lastCoins)
            {
                _lastCoins = player.Data.Coins;
                coinsText.text = $"Coins: {_lastCoins}";
            }

            // Power-up indicators: hidden entirely when inactive (clean HUD).
            if (shieldText != null && playerHealth != null && playerHealth.HasShield != _lastShield)
            {
                _lastShield = playerHealth.HasShield;
                shieldText.text = _lastShield ? "SHIELD" : "";
            }

            if (magnetText != null && coinMagnet != null)
            {
                int tenths = coinMagnet.IsActive ? Mathf.CeilToInt(coinMagnet.Remaining * 10f) : -1;
                if (tenths != _lastMagnetTenths)
                {
                    _lastMagnetTenths = tenths;
                    magnetText.text = tenths < 0 ? "" : $"MAGNET {tenths / 10f:0.0}s";
                }
            }
        }
    }
}
