using HighwayHavoc.Player;
using UnityEngine;

namespace HighwayHavoc.Collectibles
{
    /// <summary>
    /// A coin: spins for visibility, adds one to the session count on pickup.
    /// The HUD polls PlayerData every frame, so the counter updates the same
    /// frame it's collected. Attraction is done TO the coin by CoinMagnet —
    /// the coin itself stays dumb.
    /// </summary>
    public class Coin : Collectible
    {
        [Tooltip("Spin speed in degrees/second (visibility, per the spec).")]
        [SerializeField] private float rotationSpeed = 140f;

        [Tooltip("Coins granted on pickup.")]
        [SerializeField] private int value = 1;

        private void Update()
        {
            transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f, Space.World);
        }

        protected override void OnCollected(PlayerController player)
        {
            player.Data.AddCoins(value);
            Core.AudioManager.Play(Core.Sfx.Coin);
        }
    }
}
