using System.Collections;
using System.Collections.Generic;
using HighwayHavoc.Missions;
using UnityEngine;
using UnityEngine.UI;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// Gameplay mission readout: one line showing the current mission and its
    /// live progress, plus a short animated "MISSION COMPLETE" popup.
    ///
    /// Pure view, fully event-driven: it redraws ONLY when MissionManager
    /// raises OnProgressChanged (no per-frame polling or string building —
    /// Feature 008 performance rule). Kept separate from GameplayHUD so each
    /// script keeps a single responsibility.
    ///
    /// The popup animates on UNSCALED time so it finishes cleanly even if the
    /// world freezes (Game Over) right after a completion.
    /// </summary>
    public class MissionHUD : MonoBehaviour
    {
        [Header("References (wired by the scene builder)")]
        [Tooltip("Single line under the top edge: current mission + progress.")]
        public Text missionText;
        [Tooltip("Popup root (inactive until a mission completes). Needs a CanvasGroup.")]
        public GameObject popupRoot;
        public Text popupText;

        [Header("Popup timing (seconds)")]
        [SerializeField] private float popupGrowTime = 0.25f;
        [SerializeField] private float popupHoldTime = 2.2f;
        [SerializeField] private float popupFadeTime = 0.5f;

        private readonly Queue<MissionData> _pendingPopups = new Queue<MissionData>();
        private bool _popupPlaying;

        private void Start()
        {
            MissionManager.OnProgressChanged += RefreshMissionLine;
            MissionManager.OnMissionCompleted += HandleMissionCompleted;

            if (popupRoot != null) popupRoot.SetActive(false);
            RefreshMissionLine();
        }

        private void OnDestroy()
        {
            MissionManager.OnProgressChanged -= RefreshMissionLine;
            MissionManager.OnMissionCompleted -= HandleMissionCompleted;
        }

        private void RefreshMissionLine()
        {
            if (missionText == null) return;

            if (MissionManager.TryGetActiveMission(out var mission, out float value))
                missionText.text = $"Mission: {mission.displayName}  —  {mission.FormatProgress(value)}";
            else
                missionText.text = ""; // all driving missions done — clean HUD
        }

        private void HandleMissionCompleted(MissionData mission)
        {
            Core.AudioManager.Play(Core.Sfx.MissionComplete);
            _pendingPopups.Enqueue(mission);
            if (!_popupPlaying) StartCoroutine(PopupQueueRoutine());
        }

        /// <summary>Plays queued popups one after another (multiple completions in one moment).</summary>
        private IEnumerator PopupQueueRoutine()
        {
            _popupPlaying = true;

            while (_pendingPopups.Count > 0)
            {
                var mission = _pendingPopups.Dequeue();
                if (popupRoot == null || popupText == null) break;

                popupText.text = $"MISSION COMPLETE!\n{mission.displayName}\n" +
                                 $"Reward: {mission.rewardCoins} coins — claim in Missions";
                popupRoot.SetActive(true);

                var group = popupRoot.GetComponent<CanvasGroup>();
                var rt = popupRoot.transform;

                // Grow in.
                for (float t = 0f; t < popupGrowTime; t += Time.unscaledDeltaTime)
                {
                    float p = Mathf.SmoothStep(0f, 1f, t / popupGrowTime);
                    rt.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, p);
                    if (group != null) group.alpha = p;
                    yield return null;
                }
                rt.localScale = Vector3.one;
                if (group != null) group.alpha = 1f;

                yield return new WaitForSecondsRealtime(popupHoldTime);

                // Fade out.
                for (float t = 0f; t < popupFadeTime; t += Time.unscaledDeltaTime)
                {
                    if (group != null) group.alpha = 1f - t / popupFadeTime;
                    yield return null;
                }
                popupRoot.SetActive(false);
                if (group != null) group.alpha = 1f;
            }

            _popupPlaying = false;
        }
    }
}
