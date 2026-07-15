using HighwayHavoc.Player;

namespace HighwayHavoc.Collectibles
{
    /// <summary>Shield power-up: hands the state to PlayerHealth (which owns ALL damage logic).</summary>
    public class ShieldPowerup : Collectible
    {
        protected override void OnCollected(PlayerController player)
        {
            var health = player.GetComponent<PlayerHealth>();
            if (health != null) health.GrantShield();
            player.Data.RecordShieldPickup(); // session counter (stats + missions)
            Core.AudioManager.Play(Core.Sfx.Shield);
        }
    }
}
