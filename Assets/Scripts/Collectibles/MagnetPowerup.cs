using HighwayHavoc.Player;

namespace HighwayHavoc.Collectibles
{
    /// <summary>Magnet power-up: starts/refreshes the player's CoinMagnet.</summary>
    public class MagnetPowerup : Collectible
    {
        protected override void OnCollected(PlayerController player)
        {
            var magnet = player.GetComponent<CoinMagnet>();
            if (magnet != null) magnet.Activate();
            player.Data.RecordMagnetPickup(); // session counter (stats + missions)
            Core.AudioManager.Play(Core.Sfx.Magnet);
        }
    }
}
