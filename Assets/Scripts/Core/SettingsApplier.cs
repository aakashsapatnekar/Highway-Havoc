using HighwayHavoc.SaveSystem;
using UnityEngine;

namespace HighwayHavoc.Core
{
    /// <summary>
    /// Applies saved display/quality settings to the engine (Feature 009).
    /// Static like GarageManager/MissionManager: no scene object needed.
    /// Called on menu load (boot) and by SettingsUI on every change, so
    /// settings apply immediately AND survive restarts. Audio volumes are
    /// AudioManager.ApplyVolumes' job — one system per concern.
    /// </summary>
    public static class SettingsApplier
    {
        public static void ApplyAll(GameSettings s)
        {
            // Quality: -1 = "keep the project default" (fresh saves).
            if (s.qualityLevel >= 0 && s.qualityLevel < QualitySettings.names.Length)
                QualitySettings.SetQualityLevel(s.qualityLevel, applyExpensiveChanges: true);

            // Resolution: 0 = "keep whatever the player launched with".
            if (s.resolutionWidth > 0 && s.resolutionHeight > 0)
                Screen.SetResolution(s.resolutionWidth, s.resolutionHeight, s.fullscreen);
            else
                Screen.fullScreen = s.fullscreen;
        }
    }
}
