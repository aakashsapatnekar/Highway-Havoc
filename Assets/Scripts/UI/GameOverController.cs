using HighwayHavoc.Core;
using HighwayHavoc.Missions;
using HighwayHavoc.Player;
using HighwayHavoc.SaveSystem;
using UnityEngine;
using UnityEngine.UI;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// Game Over flow. Listens for PlayerHealth.OnDied, then:
    /// 1. Freezes the game with Time.timeScale = 0 — every gameplay system
    ///    (movement, speed ramp, traffic, spawners) runs on scaled time, so
    ///    one line stops the whole world consistently. UI is unaffected.
    /// 2. Runs the Feature 008 run-end sequence, IN THIS ORDER:
    ///      a. RecordRunStats   — lifetime statistics (one write point)
    ///      b. ReportRunCompleted — missions read the fresh totals + flush
    ///      c. AddCoins         — session coins transfer into the BANK
    ///      d. TrySubmitHighScore — distance into the Top 10
    ///    All automatic, no claim button (mission REWARDS are the only thing
    ///    claimed manually, in the Missions screen).
    /// 3. Shows the panel: distance, coins earned, bank total, best distance,
    ///    and "NEW BEST!" when this run beat the record.
    ///
    /// Restart = reload the Gameplay scene via SceneLoader. A full scene
    /// reload resets player, traffic, road, distance, lives, and all session
    /// values BY CONSTRUCTION — no per-system reset code to write or maintain.
    /// </summary>
    public class GameOverController : MonoBehaviour
    {
        [Header("References (wired by the scene builder)")]
        public PlayerHealth playerHealth;
        public PlayerData playerData;
        public GameObject panel;         // hidden until death
        public Text distanceText;
        public Text coinsText;
        public Text bankText;
        public Text highScoreText;       // best distance line
        public Text newBestText;         // "NEW BEST!" — hidden unless earned

        private void Start()
        {
            if (panel != null) panel.SetActive(false);

            if (playerHealth != null)
                playerHealth.OnDied += HandleDied;
        }

        private void OnDestroy()
        {
            if (playerHealth != null)
                playerHealth.OnDied -= HandleDied;
        }

        private void HandleDied()
        {
            // Read the run BEFORE freezing (timeSinceLevelLoad is scaled time).
            float runSeconds = Time.timeSinceLevelLoad;
            Time.timeScale = 0f; // freeze the world (see class comment)

            var save = SaveManager.Instance;
            int runDistance = playerData != null ? Mathf.RoundToInt(playerData.DistanceMeters) : 0;
            int runCoins = playerData != null ? playerData.Coins : 0;

            // Previous record: stats are the source going forward; the high-score
            // table covers saves from before statistics existed.
            float previousBest = save.Data.stats.bestDistanceMeters;
            if (save.Data.highScores.Count > 0)
                previousBest = Mathf.Max(previousBest, save.Data.highScores[0].score);
            bool isNewBest = runDistance > previousBest;

            // ---- Run-end sequence (order matters — see class comment) ----
            if (playerData != null)
            {
                save.RecordRunStats(playerData.DistanceMeters, runCoins, playerData.Crashes,
                                    playerData.ShieldsCollected, playerData.MagnetsCollected,
                                    runSeconds);
                MissionManager.ReportRunCompleted();
                save.AddCoins(runCoins);                    // session -> bank, saved
                save.TrySubmitHighScore("PLAYER", runDistance);
            }

            // Feature 009: a new record gets the fanfare, otherwise the game-over sting.
            AudioManager.Play(isNewBest ? Sfx.NewHighScore : Sfx.GameOver);

            // ---- Panel ----
            if (distanceText != null) distanceText.text = $"Distance: {runDistance:n0} m";
            if (coinsText != null) coinsText.text = $"Coins Earned: {runCoins}";
            if (bankText != null) bankText.text = $"Bank: {save.Data.coins:n0} coins";
            if (highScoreText != null)
                highScoreText.text = $"Best Distance: {Mathf.RoundToInt(save.Data.stats.bestDistanceMeters):n0} m";
            if (newBestText != null) newBestText.gameObject.SetActive(isNewBest);

            if (panel != null) panel.SetActive(true);
        }

        // ---- Button handlers (persistent listeners wired by the builder) ----

        public void OnRestartClicked()
        {
            Time.timeScale = 1f;
            SceneLoader.Instance.LoadScene(SceneNames.Gameplay);
        }

        public void OnMainMenuClicked()
        {
            Time.timeScale = 1f;
            SceneLoader.Instance.LoadScene(SceneNames.MainMenu);
        }
    }
}
