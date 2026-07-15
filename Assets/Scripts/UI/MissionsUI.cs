using System.Collections.Generic;
using HighwayHavoc.Missions;
using HighwayHavoc.SaveSystem;
using UnityEngine;
using UnityEngine.UI;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// The Missions screen (Main Menu): a scrollable list of every mission with
    /// progress bar, reward, difficulty, and a contextual CLAIM button /
    /// COMPLETED badge. Same panel pattern as GarageUI: opening hides the menu
    /// buttons, Back restores them.
    ///
    /// Rows are cloned from an inactive template the scene builder authored
    /// (Instantiate is fine here — menus may instantiate freely; the pooling
    /// rule is for gameplay loops). All rules live in MissionManager /
    /// SaveManager; this is pure view + button glue.
    ///
    /// This component lives on an ACTIVE object so its Awake initializes
    /// MissionManager as soon as the menu loads — purchases in the Garage can
    /// then progress "own N cars" missions even if this panel never opens.
    /// </summary>
    public class MissionsUI : MonoBehaviour
    {
        [Header("References (wired by the scene builder)")]
        public MissionDatabase database;
        public GameObject panel;        // whole missions screen (starts hidden)
        public GameObject menuRoot;     // main-menu buttons to hide while open
        public Transform listContent;  // ScrollRect content the rows go under
        public GameObject rowTemplate; // inactive template row to clone
        public Text bankText;          // bank balance readout

        private readonly List<GameObject> _rows = new List<GameObject>();

        private void Awake()
        {
            MissionManager.Initialize(database);
        }

        // ---- Open / close (wired to menu buttons) ----

        public void Open()
        {
            if (database == null || database.missions.Count == 0)
            {
                Debug.LogError("[MissionsUI] No MissionDatabase — run Tools > Highway Havoc > Create Project Scenes.");
                return;
            }

            if (menuRoot != null) menuRoot.SetActive(false);
            if (panel != null) panel.SetActive(true);
            Rebuild();
        }

        public void OnBackClicked()
        {
            if (panel != null) panel.SetActive(false);
            if (menuRoot != null) menuRoot.SetActive(true);
        }

        // ---- List building ----

        /// <summary>Clears and rebuilds every row from the database + save state.</summary>
        private void Rebuild()
        {
            foreach (var row in _rows) Destroy(row);
            _rows.Clear();

            if (bankText != null)
                bankText.text = $"Bank: {SaveManager.Instance.Data.coins} coins";

            database.missions.Sort((a, b) => a.sortOrder.CompareTo(b.sortOrder));

            foreach (var mission in database.missions)
            {
                if (mission == null) continue;
                _rows.Add(BuildRow(mission));
            }
        }

        private GameObject BuildRow(MissionData mission)
        {
            var row = Instantiate(rowTemplate, listContent);
            row.name = $"Row_{mission.id}";
            row.SetActive(true);

            bool completed = MissionManager.IsCompleted(mission);
            bool claimed = MissionManager.IsClaimed(mission);
            float progress = completed ? mission.target
                                       : MissionManager.GetProgress(mission);

            // Template children are found by name — authored by the scene builder.
            SetText(row, "Name", mission.displayName);
            SetText(row, "Desc", mission.description);
            SetText(row, "Reward", $"{mission.rewardCoins} coins");
            SetText(row, "Difficulty", mission.difficulty.ToString());
            SetText(row, "Progress", mission.FormatProgress(progress));

            // Feature 009: difficulty gets its color, so the list scans at a glance.
            var difficultyText = row.transform.Find("Difficulty");
            if (difficultyText != null)
                difficultyText.GetComponent<Text>().color = DifficultyColor(mission.difficulty);

            // Progress bar: fill width = fraction of target reached.
            var fill = row.transform.Find("BarBackground/BarFill");
            if (fill != null)
            {
                var fillRt = fill.GetComponent<RectTransform>();
                fillRt.anchorMax = new Vector2(Mathf.Clamp01(progress / Mathf.Max(1f, mission.target)), 1f);
                fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
            }

            // Contextual action: CLAIM (completed, unclaimed) / COMPLETED badge / hidden.
            var claimTf = row.transform.Find("ClaimButton");
            var badgeTf = row.transform.Find("CompletedBadge");
            if (claimTf != null)
            {
                bool claimable = completed && !claimed;
                claimTf.gameObject.SetActive(claimable);
                if (claimable)
                {
                    var button = claimTf.GetComponent<Button>();
                    button.onClick.RemoveAllListeners(); // template rows are runtime clones
                    button.onClick.AddListener(() => OnClaimClicked(mission));
                }
            }
            if (badgeTf != null)
            {
                badgeTf.gameObject.SetActive(completed && claimed);
                SetText(row, "CompletedBadge", "CLAIMED ✓"); // completed-unclaimed shows CLAIM instead
            }

            return row;
        }

        private static Color DifficultyColor(MissionDifficulty d)
        {
            switch (d)
            {
                case MissionDifficulty.Easy:      return new Color(0.45f, 0.85f, 0.5f);
                case MissionDifficulty.Medium:    return new Color(0.95f, 0.85f, 0.35f);
                case MissionDifficulty.Hard:      return new Color(0.95f, 0.55f, 0.3f);
                default: /* Legendary */          return new Color(0.75f, 0.55f, 1f);
            }
        }

        private void OnClaimClicked(MissionData mission)
        {
            if (MissionManager.TryClaim(mission))
            {
                Core.AudioManager.Play(Core.Sfx.RewardClaim);
                Rebuild(); // reward banked & saved — refresh balances and badges
            }
        }

        private static void SetText(GameObject row, string childName, string value)
        {
            var child = row.transform.Find(childName);
            if (child != null)
            {
                var text = child.GetComponent<Text>();
                if (text != null) text.text = value;
            }
        }
    }
}
