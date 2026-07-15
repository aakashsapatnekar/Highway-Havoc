using System.Text;
using HighwayHavoc.SaveSystem;
using UnityEngine;
using UnityEngine.UI;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// The High Scores screen (Main Menu): the saved Top 10, highest first.
    /// The data layer has existed since Feature 001 (SaveManager keeps the
    /// table sorted and capped at 10) — this is only the missing view.
    /// Same panel pattern as GarageUI/MissionsUI.
    /// </summary>
    public class HighScoresUI : MonoBehaviour
    {
        [Header("References (wired by the scene builder)")]
        public GameObject panel;     // whole screen (starts hidden)
        public GameObject menuRoot;  // main-menu buttons to hide while open
        public Text listText;        // one multi-line text = the whole table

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

            var scores = SaveManager.Instance.Data.highScores;
            if (scores.Count == 0)
            {
                listText.text = "No runs yet.\nHit PLAY and set the first record!";
                return;
            }

            var sb = new StringBuilder();
            for (int i = 0; i < scores.Count; i++)
            {
                // dateUtc is ISO 8601; the date part is its first 10 characters.
                string date = scores[i].dateUtc.Length >= 10 ? scores[i].dateUtc.Substring(0, 10) : "";
                string line = $"{i + 1,2}.   {scores[i].score:n0} m      {date}";

                // Feature 009: the reigning best gets the gold treatment.
                if (i == 0) line = $"<color=#FFD84B><b>{line}</b></color>";
                sb.AppendLine(line);
            }
            listText.supportRichText = true;
            listText.text = sb.ToString();
        }
    }
}
