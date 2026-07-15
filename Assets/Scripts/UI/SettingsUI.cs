using System.Collections.Generic;
using HighwayHavoc.Core;
using HighwayHavoc.SaveSystem;
using UnityEngine;
using UnityEngine.UI;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// The Settings screen (Feature 009): Master/Music/SFX volumes, fullscreen,
    /// resolution, quality preset, and Reset Progress (with confirmation).
    ///
    /// Every change applies IMMEDIATELY (AudioManager / SettingsApplier) and
    /// persists IMMEDIATELY (SaveManager.SaveSettings) — closing the panel is
    /// never required. The same script drives both instances: the one in the
    /// Main Menu (menuRoot = menu buttons) and the one in Gameplay
    /// (menuRoot = pause panel), so the pause menu gets real settings for free.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        [Header("References (wired by the scene builder)")]
        public GameObject panel;
        public GameObject menuRoot;      // what Back returns to (menu buttons / pause panel)
        public Slider masterSlider;
        public Slider musicSlider;
        public Slider sfxSlider;
        public Text fullscreenLabel;     // label on the fullscreen toggle button
        public Text resolutionLabel;
        public Text qualityLabel;
        public GameObject resetConfirmRoot; // "Are you sure?" sub-panel
        public GameObject resetButton;      // hidden in gameplay (menu-only action)

        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private int _resolutionIndex;

        private static GameSettings Settings => SaveManager.Instance.Data.settings;

        public bool IsOpen => panel != null && panel.activeSelf;

        // ---- Open / close ----

        public void Open()
        {
            BuildResolutionList();
            SyncControlsFromSettings();

            if (resetConfirmRoot != null) resetConfirmRoot.SetActive(false);
            if (menuRoot != null) menuRoot.SetActive(false);
            if (panel != null) panel.SetActive(true);
        }

        public void OnBackClicked()
        {
            if (panel != null) panel.SetActive(false);
            if (menuRoot != null) menuRoot.SetActive(true);
        }

        /// <summary>Pushes saved values into the controls WITHOUT firing their change events.</summary>
        private void SyncControlsFromSettings()
        {
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(Settings.masterVolume);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(Settings.musicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(Settings.sfxVolume);
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            if (fullscreenLabel != null)
                fullscreenLabel.text = Settings.fullscreen ? "Fullscreen: ON" : "Fullscreen: OFF";

            if (resolutionLabel != null)
            {
                var r = _resolutions.Count > 0 ? _resolutions[_resolutionIndex]
                                               : new Vector2Int(Screen.width, Screen.height);
                resolutionLabel.text = $"{r.x} x {r.y}";
            }

            if (qualityLabel != null)
                qualityLabel.text = QualitySettings.names[QualitySettings.GetQualityLevel()];
        }

        // ---- Volume sliders (persistent listeners send the new value) ----

        public void OnMasterChanged(float value) { Settings.masterVolume = value; ApplyAudio(); }
        public void OnMusicChanged(float value) { Settings.musicVolume = value; ApplyAudio(); }
        public void OnSfxChanged(float value) { Settings.sfxVolume = value; ApplyAudio(); }

        private void ApplyAudio()
        {
            AudioManager.Instance.ApplyVolumes();
            SaveManager.Instance.SaveSettings();
        }

        // ---- Display ----

        public void OnFullscreenClicked()
        {
            Settings.fullscreen = !Settings.fullscreen;
            ApplyDisplay();
        }

        public void OnResolutionPrevClicked() => StepResolution(-1);
        public void OnResolutionNextClicked() => StepResolution(1);

        private void StepResolution(int dir)
        {
            if (_resolutions.Count == 0) return;
            _resolutionIndex = (_resolutionIndex + dir + _resolutions.Count) % _resolutions.Count;
            var r = _resolutions[_resolutionIndex];
            Settings.resolutionWidth = r.x;
            Settings.resolutionHeight = r.y;
            ApplyDisplay();
        }

        public void OnQualityPrevClicked() => StepQuality(-1);
        public void OnQualityNextClicked() => StepQuality(1);

        private void StepQuality(int dir)
        {
            int count = QualitySettings.names.Length;
            int level = (QualitySettings.GetQualityLevel() + dir + count) % count;
            Settings.qualityLevel = level;
            ApplyDisplay();
        }

        private void ApplyDisplay()
        {
            SettingsApplier.ApplyAll(Settings);
            SaveManager.Instance.SaveSettings();
            RefreshLabels();
        }

        /// <summary>Distinct width x height pairs the display supports, small to large.</summary>
        private void BuildResolutionList()
        {
            _resolutions.Clear();
            foreach (var r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (!_resolutions.Contains(size)) _resolutions.Add(size); // dedupe refresh rates
            }

            var current = new Vector2Int(
                Settings.resolutionWidth > 0 ? Settings.resolutionWidth : Screen.width,
                Settings.resolutionHeight > 0 ? Settings.resolutionHeight : Screen.height);
            _resolutionIndex = Mathf.Max(0, _resolutions.IndexOf(current));
        }

        // ---- Reset progress (two-step confirmation — Feature 009 QoL) ----

        public void OnResetClicked()
        {
            if (resetConfirmRoot != null) resetConfirmRoot.SetActive(true);
        }

        public void OnResetConfirmClicked()
        {
            SaveManager.Instance.ResetAll();
            AudioManager.Instance.ApplyVolumes(); // defaults are back — re-apply
            SettingsApplier.ApplyAll(Settings);
            if (resetConfirmRoot != null) resetConfirmRoot.SetActive(false);
            SyncControlsFromSettings();
        }

        public void OnResetCancelClicked()
        {
            if (resetConfirmRoot != null) resetConfirmRoot.SetActive(false);
        }
    }
}
