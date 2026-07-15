using System;
using System.Text;
using HighwayHavoc.SaveSystem;
using UnityEngine;
using UnityEngine.UI;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// The Statistics screen (Main Menu, Feature 009): a read-only view over
    /// the PlayerStatistics block Feature 008 has been persisting. Pure view —
    /// nothing here writes anything. Same panel pattern as the other screens.
    /// </summary>
    public class StatisticsUI : MonoBehaviour
    {
        [Header("References (wired by the scene builder)")]
        public GameObject panel;
        public GameObject menuRoot;
        public Text listText;

        public void Open()
        {
            if (menuRoot != null) menuRoot.SetActive(false);
            if (panel != null) panel.SetActive(true);
            Refresh();
        }

        public void OnBackClicked()
        {
            if (panel != null) panel.SetActive(false);
            if (menuRoot != null) menuRoot.SetActive(true);
        }

        private void Refresh()
        {
            if (listText == null) return;

            var save = SaveManager.Instance;
            var s = save.Data.stats;

            var sb = new StringBuilder();
            Line(sb, "Total Distance Driven", FormatDistance(s.totalDistanceMeters));
            Line(sb, "Total Coins Collected", s.totalCoinsCollected.ToString("n0"));
            Line(sb, "Total Runs", s.totalRuns.ToString("n0"));
            Line(sb, "Total Crashes", s.totalCrashes.ToString("n0"));
            Line(sb, "Vehicles Owned", $"{save.VehiclesOwned} / 16");
            Line(sb, "Longest Run", FormatTime(s.longestRunSeconds));
            Line(sb, "Best Distance", FormatDistance(s.bestDistanceMeters));
            Line(sb, "Highest Coins In One Run", s.highestCoinsInOneRun.ToString("n0"));
            Line(sb, "Total Play Time", FormatTime(s.totalPlayTimeSeconds));
            Line(sb, "Shields Collected", s.shieldsCollected.ToString("n0"));
            Line(sb, "Magnets Collected", s.magnetsCollected.ToString("n0"));
            listText.text = sb.ToString();
        }

        private static void Line(StringBuilder sb, string label, string value) =>
            sb.AppendLine($"{label}:  {value}");

        private static string FormatDistance(float meters) =>
            meters >= 1000f ? $"{meters / 1000f:0.00} km" : $"{meters:0} m";

        private static string FormatTime(float seconds)
        {
            var t = TimeSpan.FromSeconds(seconds);
            return t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes:00}m {t.Seconds:00}s"
                                     : $"{t.Minutes}m {t.Seconds:00}s";
        }
    }
}
