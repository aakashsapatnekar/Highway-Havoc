using HighwayHavoc.Core;
using HighwayHavoc.Player;
using HighwayHavoc.SaveSystem;
using UnityEngine;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// The Pause Menu (Feature 009 — fulfills the MDD's "Escape = Pause Menu").
    /// ESC toggles pause. Freezing reuses the proven Game Over mechanism:
    /// Time.timeScale = 0 stops EVERY gameplay system (traffic, spawners,
    /// coins, missions, distance, road, animations) because they all run on
    /// scaled time by design — nothing needs individual pause handling.
    /// UI stays interactive because it runs on unscaled time.
    ///
    /// ESC is ignored after death (the Game Over panel owns the screen), and
    /// while the Settings sub-panel is open ESC backs out of it instead.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        [Header("References (wired by the scene builder)")]
        public GameObject panel;         // the pause overlay (hidden while driving)
        public PlayerData playerData;    // to ignore ESC once the player is dead
        public SettingsUI settingsUI;    // gameplay settings sub-screen

        public bool IsPaused { get; private set; }

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            // Dead = Game Over owns the freeze and the screen.
            if (playerData != null && playerData.Lives <= 0) return;

            // ESC inside Settings backs out to the pause panel first.
            if (settingsUI != null && settingsUI.IsOpen)
            {
                settingsUI.OnBackClicked();
                return;
            }

            if (IsPaused) Resume();
            else Pause();
        }

        private void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            if (panel != null) panel.SetActive(true);
        }

        private void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (panel != null) panel.SetActive(false);
        }

        // ---- Button handlers (persistent listeners wired by the builder) ----

        public void OnResumeClicked() => Resume();

        public void OnRestartClicked()
        {
            Time.timeScale = 1f;
            SceneLoader.Instance.LoadScene(SceneNames.Gameplay);
        }

        public void OnSettingsClicked()
        {
            if (settingsUI != null) settingsUI.Open(); // its menuRoot IS this panel
        }

        public void OnMainMenuClicked()
        {
            Time.timeScale = 1f;
            SceneLoader.Instance.LoadScene(SceneNames.MainMenu);
        }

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
