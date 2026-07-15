using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HighwayHavoc.Core
{
    /// <summary>
    /// Handles all scene transitions with a simple fade-to-black.
    ///
    /// Usage from anywhere:
    ///     SceneLoader.Instance.LoadScene(SceneNames.Gameplay);
    ///
    /// Design notes:
    /// - Self-bootstrapping singleton, same pattern as SaveManager: the first call
    ///   creates it (including its own overlay Canvas), and DontDestroyOnLoad keeps
    ///   it alive across scenes. No scene setup required, no prefab dependency.
    /// - Scene names are centralized in SceneNames so a rename touches one file.
    /// - Loads asynchronously so the fade animates smoothly even while Unity is
    ///   loading heavier scenes later in development.
    /// - The fade overlay lives on a very high sorting order so it covers all UI.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Singleton plumbing
        // ------------------------------------------------------------------ //

        private static SceneLoader _instance;

        public static SceneLoader Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("[SceneLoader]");
                    _instance = go.AddComponent<SceneLoader>();
                    DontDestroyOnLoad(go);
                    _instance.BuildFadeOverlay();
                }
                return _instance;
            }
        }

        // ------------------------------------------------------------------ //
        //  Config & state
        // ------------------------------------------------------------------ //

        [Tooltip("Seconds for each half of the transition (fade out, then fade in).")]
        [SerializeField] private float fadeDuration = 0.35f;

        private CanvasGroup _fadeGroup;   // alpha 0 = invisible, 1 = fully black
        private bool _isTransitioning;    // prevents double-clicks queueing loads

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>Fades to black, loads the scene asynchronously, then fades back in.</summary>
        public void LoadScene(string sceneName)
        {
            if (_isTransitioning)
            {
                Debug.LogWarning($"[SceneLoader] Ignored LoadScene('{sceneName}') — already transitioning.");
                return;
            }
            StartCoroutine(TransitionRoutine(sceneName));
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private IEnumerator TransitionRoutine(string sceneName)
        {
            _isTransitioning = true;
            _fadeGroup.blocksRaycasts = true; // swallow clicks during the fade

            yield return Fade(0f, 1f); // fade OUT (to black)

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            while (!op.isDone)
                yield return null;

            yield return Fade(1f, 0f); // fade IN (reveal new scene)

            _fadeGroup.blocksRaycasts = false;
            _isTransitioning = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            float t = 0f;
            while (t < fadeDuration)
            {
                // unscaledDeltaTime: fades still work if the game is paused (timeScale = 0)
                t += Time.unscaledDeltaTime;
                _fadeGroup.alpha = Mathf.Lerp(from, to, t / fadeDuration);
                yield return null;
            }
            _fadeGroup.alpha = to;
        }

        /// <summary>Builds the persistent full-screen black overlay used for fading.</summary>
        private void BuildFadeOverlay()
        {
            // Canvas that renders above everything else in the game.
            var canvasGo = new GameObject("FadeCanvas");
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999;

            _fadeGroup = canvasGo.AddComponent<CanvasGroup>();
            _fadeGroup.alpha = 0f;
            _fadeGroup.blocksRaycasts = false;
            _fadeGroup.interactable = false;

            // Full-screen black image child.
            var imgGo = new GameObject("FadeImage");
            imgGo.transform.SetParent(canvasGo.transform, false);

            var img = imgGo.AddComponent<Image>();
            img.color = Color.black;

            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// Single source of truth for scene name strings.
    /// Add new scenes here as the game grows (Garage, Missions, etc.).
    /// </summary>
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string Gameplay = "Gameplay";
    }
}
