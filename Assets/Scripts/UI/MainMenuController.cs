using HighwayHavoc.Core;
using HighwayHavoc.SaveSystem;
using UnityEngine;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// Behaviour for the Main Menu scene. Each public method maps 1:1 to a button.
    ///
    /// Design notes:
    /// - This controller knows NOTHING about how scenes load or how saves work;
    ///   it just delegates to SceneLoader / SaveManager. That keeps the menu thin
    ///   and lets those systems evolve independently.
    /// - Garage / Missions / High Scores / Settings / Credits are placeholders for
    ///   now. They log to the console; each will later either load its own scene
    ///   or open a panel within this scene, per the MDD.
    /// - Buttons are wired in the editor setup script (Tools > Highway Havoc >
    ///   Create Project Scenes), but you can also wire them manually via the
    ///   Button component's OnClick list.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Tooltip("Garage screen controller (wired by the scene builder).")]
        public GarageUI garageUI;

        [Tooltip("Missions screen controller (wired by the scene builder).")]
        public MissionsUI missionsUI;

        [Tooltip("High Scores screen controller (wired by the scene builder).")]
        public HighScoresUI highScoresUI;

        [Tooltip("Statistics screen controller (wired by the scene builder).")]
        public StatisticsUI statisticsUI;

        [Tooltip("Settings screen controller (wired by the scene builder).")]
        public SettingsUI settingsUI;
        private void Start()
        {
            // Touch the SaveManager on menu load so the save file is read early
            // and the singleton exists before gameplay ever starts.
            var save = SaveManager.Instance;
            Debug.Log($"[MainMenu] Save loaded. Coins: {save.Data.coins}, " +
                      $"High scores: {save.Data.highScores.Count}");

            // Feature 009: apply persisted display/quality settings at boot and
            // start the menu music (AudioManager applies saved volumes itself).
            SettingsApplier.ApplyAll(save.Data.settings);
            AudioManager.PlayMusic(MusicTrack.Menu);
        }

        // ---- Button handlers (hooked up via Button.onClick) ----

        /// <summary>Play: transition to the Gameplay scene.</summary>
        public void OnPlayClicked()
        {
            SceneLoader.Instance.LoadScene(SceneNames.Gameplay);
        }

        /// <summary>Garage: car browsing, purchases, selection (Feature 007).</summary>
        public void OnGarageClicked()
        {
            if (garageUI != null) garageUI.Open();
            else Debug.LogError("[MainMenu] GarageUI not wired — regenerate scenes.");
        }

        /// <summary>Missions: progress, rewards, claims (Feature 008).</summary>
        public void OnMissionsClicked()
        {
            if (missionsUI != null) missionsUI.Open();
            else Debug.LogError("[MainMenu] MissionsUI not wired — regenerate scenes.");
        }

        /// <summary>High Scores: the saved Top 10 (Feature 008).</summary>
        public void OnHighScoresClicked()
        {
            if (highScoresUI != null) highScoresUI.Open();
            else Debug.LogError("[MainMenu] HighScoresUI not wired — regenerate scenes.");
        }

        /// <summary>Statistics: lifetime stats view (Feature 009).</summary>
        public void OnStatisticsClicked()
        {
            if (statisticsUI != null) statisticsUI.Open();
            else Debug.LogError("[MainMenu] StatisticsUI not wired — regenerate scenes.");
        }

        /// <summary>Settings: volumes, display, quality, reset (Feature 009).</summary>
        public void OnSettingsClicked()
        {
            if (settingsUI != null) settingsUI.Open();
            else Debug.LogError("[MainMenu] SettingsUI not wired — regenerate scenes.");
        }

        /// <summary>Credits: placeholder.</summary>
        public void OnCreditsClicked()
        {
            Debug.Log("[MainMenu] Credits — not implemented yet.");
        }

        /// <summary>Quit: saves, then exits the application (stops Play Mode in-editor).</summary>
        public void OnQuitClicked()
        {
            SaveManager.Instance.Save();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
