using UnityEngine;

namespace HighwayHavoc.Core
{
    /// <summary>
    /// Scene-level controller for Gameplay: restores time scale defensively and
    /// starts the gameplay music. ESC is handled by PauseMenuController now
    /// (Feature 009 — the MDD's "Escape = Pause Menu" is finally real; the old
    /// ESC-to-menu stub from Feature 001 is retired).
    /// </summary>
    public class GameplayController : MonoBehaviour
    {
        private void Start()
        {
            // Defensive: no path (restart, menu round-trip) may leave the game
            // frozen from a previous Game Over or Pause (both use timeScale = 0).
            Time.timeScale = 1f;

            AudioManager.PlayMusic(MusicTrack.Gameplay);
        }
    }
}
