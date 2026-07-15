using System.Collections.Generic;
using System.Linq;
using HighwayHavoc.Core;
using HighwayHavoc.Player;
using HighwayHavoc.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HighwayHavoc.EditorTools
{
    /// <summary>
    /// One-click project scene setup.
    ///
    /// Run via:  Tools > Highway Havoc > Create Project Scenes
    ///
    /// What it does:
    /// 1. Creates Assets/Scenes/MainMenu.unity with a Canvas, title, and the seven
    ///    placeholder buttons (Play, Garage, Missions, High Scores, Settings,
    ///    Credits, Quit), each wired to MainMenuController via persistent
    ///    UnityEvents (so the wiring is saved into the scene, exactly as if you
    ///    had dragged it in the Inspector).
    /// 2. Creates Assets/Scenes/Gameplay.unity containing only a camera, a light,
    ///    and the GameplayController stub.
    /// 3. Adds both scenes to Build Settings (MainMenu first, index 0).
    ///
    /// Why build scenes from code instead of shipping .unity files?
    /// Unity scene files are version-fragile YAML; generating them in YOUR editor
    /// version guarantees they open cleanly. Safe to re-run: it overwrites the
    /// two scenes with a fresh copy.
    ///
    /// Uses legacy UI Text (not TextMeshPro) deliberately: placeholder buttons
    /// shouldn't force the TMP Essentials import. Swap to TMP when real UI art
    /// arrives.
    /// </summary>
    public static class ProjectSceneBuilder
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string MainMenuPath = ScenesFolder + "/MainMenu.unity";
        private const string GameplayPath = ScenesFolder + "/Gameplay.unity";

        [MenuItem("Tools/Highway Havoc/Create Project Scenes")]
        public static void CreateProjectScenes()
        {
            if (!AssetDatabase.IsValidFolder(ScenesFolder))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            // Build-safety (v1.0): the base material every procedural visual clones.
            // It lives in Resources so builds always include it AND its shader —
            // without this, builds strip the shader and render everything magenta.
            EnsureBaseMaterial();

            // Roster assets must exist before scenes reference them (Feature 008:
            // the mission database joins the vehicle database in this pipeline).
            var vehicleDb = VehicleDatabaseBuilder.EnsureDatabase();
            var missionDb = MissionDatabaseBuilder.EnsureDatabase();

            BuildMainMenuScene(vehicleDb, missionDb);
            BuildGameplayScene(vehicleDb, missionDb);
            RegisterScenesInBuildSettings();
            VerifyRequiredAssets();

            // Feature 010 release settings: name + version travel with the build.
            PlayerSettings.productName = "Highway Havoc";
            PlayerSettings.bundleVersion = Core.GameConstants.GameVersion;

            EditorSceneManager.OpenScene(MainMenuPath);
            Debug.Log("[ProjectSceneBuilder] Done. MainMenu + Gameplay created and added to Build Settings.");
        }

        /// <summary>Creates Assets/Resources/BaseLit.mat if missing (see call site).</summary>
        private static void EnsureBaseMaterial()
        {
            const string path = "Assets/Resources/BaseLit.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            AssetDatabase.CreateAsset(new Material(shader), path);
            Debug.Log("[ProjectSceneBuilder] Created Assets/Resources/BaseLit.mat (build-safe base material).");
        }

        /// <summary>Feature 008 (Part 12): sanity-check every asset the scenes depend on.</summary>
        private static void VerifyRequiredAssets()
        {
            Check("Assets/Resources/BaseLit.mat", typeof(Material));
            Check("Assets/Settings/LaneConfig.asset", typeof(Core.LaneConfig));
            Check("Assets/Settings/VehicleDatabase.asset", typeof(Vehicles.VehicleDatabase));
            Check("Assets/Settings/MissionDatabase.asset", typeof(Missions.MissionDatabase));
            Check(MainMenuPath, typeof(SceneAsset));
            Check(GameplayPath, typeof(SceneAsset));

            void Check(string path, System.Type type)
            {
                if (AssetDatabase.LoadAssetAtPath(path, type) == null)
                    Debug.LogError($"[ProjectSceneBuilder] VERIFY FAILED — missing required asset: {path}");
            }
        }

        // ------------------------------------------------------------------ //
        //  Main Menu
        // ------------------------------------------------------------------ //

        private static void BuildMainMenuScene(Vehicles.VehicleDatabase vehicleDb,
                                               Missions.MissionDatabase missionDb)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Root controller object.
            var controllerGo = new GameObject("MainMenuController");
            var controller = controllerGo.AddComponent<MainMenuController>();

            // ---- Canvas ----
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); // design once, scale everywhere
            canvasGo.AddComponent<GraphicRaycaster>();

            // ---- EventSystem (required for UI clicks) ----
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

            // ---- MenuRoot: title + buttons, hidden while the Garage is open ----
            var menuRoot = new GameObject("MenuRoot");
            menuRoot.transform.SetParent(canvasGo.transform, false);
            var menuRt = menuRoot.AddComponent<RectTransform>();
            menuRt.anchorMin = Vector2.zero;
            menuRt.anchorMax = Vector2.one;
            menuRt.offsetMin = menuRt.offsetMax = Vector2.zero;

            // ---- Title ----
            var title = CreateText(menuRoot.transform, "Title", "HIGHWAY HAVOC", 72, FontStyle.Bold);
            var titleRt = title.rectTransform;
            titleRt.anchorMin = titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0, -80);
            titleRt.sizeDelta = new Vector2(1200, 100);

            // ---- Buttons ----
            // (label, handler) pairs, in menu order top-to-bottom.
            var buttons = new (string label, UnityAction handler)[]
            {
                ("Play",        controller.OnPlayClicked),
                ("Garage",      controller.OnGarageClicked),
                ("Missions",    controller.OnMissionsClicked),
                ("High Scores", controller.OnHighScoresClicked),
                ("Statistics",  controller.OnStatisticsClicked), // Feature 009
                ("Settings",    controller.OnSettingsClicked),
                ("Credits",     controller.OnCreditsClicked),
                ("Quit",        controller.OnQuitClicked),
            };

            const float buttonHeight = 72f;
            const float spacing = 16f;
            float totalHeight = buttons.Length * buttonHeight + (buttons.Length - 1) * spacing;
            float startY = totalHeight / 2f - buttonHeight / 2f - 60f; // nudged down under the title

            for (int i = 0; i < buttons.Length; i++)
            {
                float y = startY - i * (buttonHeight + spacing);
                CreateMenuButton(menuRoot.transform, buttons[i].label, buttons[i].handler,
                                 new Vector2(0, y), new Vector2(420, buttonHeight));
            }

            // ---- Version label (Feature 010) ----
            var version = CreateText(menuRoot.transform, "Version",
                                     "v" + Core.GameConstants.GameVersion, 22, FontStyle.Normal);
            version.color = new Color(1f, 1f, 1f, 0.45f);
            var verRt = version.rectTransform;
            verRt.anchorMin = verRt.anchorMax = new Vector2(1f, 0f);
            verRt.pivot = new Vector2(1f, 0f);
            verRt.anchoredPosition = new Vector2(-16f, 10f);
            verRt.sizeDelta = new Vector2(240f, 30f);
            version.alignment = TextAnchor.LowerRight;

            // ---- Garage screen (Feature 007) ----
            BuildGaragePanel(canvasGo.transform, menuRoot, controller, vehicleDb);

            // ---- Missions + High Scores screens (Feature 008) ----
            BuildMissionsPanel(canvasGo, menuRoot, controller, missionDb);
            BuildHighScoresPanel(canvasGo, menuRoot, controller);

            // ---- Statistics + Settings screens, audio, lighting (Feature 009) ----
            BuildStatisticsPanel(canvasGo, menuRoot, controller);
            controller.settingsUI = BuildSettingsPanel(canvasGo, menuRoot, includeReset: true);
            new GameObject("[AudioManager]").AddComponent<AudioManager>();
            TuneSceneLight();

            EditorSceneManager.SaveScene(scene, MainMenuPath);
        }

        /// <summary>Warm, slightly stronger sun — the Feature 009 lighting pass (both scenes).</summary>
        private static void TuneSceneLight()
        {
            var lightGo = GameObject.Find("Directional Light");
            if (lightGo == null) return;
            var light = lightGo.GetComponent<Light>();
            light.color = new Color(1f, 0.96f, 0.88f); // warm sunlight
            light.intensity = 1.05f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        /// <summary>Statistics screen (Feature 009): read-only lifetime stats.</summary>
        private static void BuildStatisticsPanel(GameObject canvasGo, GameObject menuRoot,
                                                 MainMenuController menuController)
        {
            var ui = canvasGo.AddComponent<StatisticsUI>();
            ui.menuRoot = menuRoot;
            menuController.statisticsUI = ui;

            var panelGo = new GameObject("StatisticsPanel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            panelGo.AddComponent<Image>().color = new Color(0.06f, 0.07f, 0.1f, 0.97f);
            Stretch(panelGo.GetComponent<RectTransform>());
            ui.panel = panelGo;

            var header = CreateText(panelGo.transform, "StatisticsTitle", "STATISTICS", 56, FontStyle.Bold);
            TopCenter(header.rectTransform, -40, new Vector2(700, 80));

            ui.listText = CreateText(panelGo.transform, "StatsList", "", 32, FontStyle.Normal);
            var listRt = ui.listText.rectTransform;
            listRt.anchorMin = listRt.anchorMax = new Vector2(0.5f, 0.5f);
            listRt.anchoredPosition = new Vector2(0, -10);
            listRt.sizeDelta = new Vector2(1000, 680);
            ui.listText.alignment = TextAnchor.UpperCenter;

            var back = CreateMenuButton(panelGo.transform, "Back", ui.OnBackClicked,
                                        Vector2.zero, new Vector2(220, 60));
            BottomRow(back.GetComponent<RectTransform>(), new Vector2(0, 24));

            panelGo.SetActive(false);
        }

        /// <summary>
        /// Settings screen (Feature 009). Reused in both scenes: the menu variant
        /// returns to the menu buttons and offers Reset Progress; the gameplay
        /// variant returns to the pause panel (no reset mid-run).
        /// </summary>
        private static SettingsUI BuildSettingsPanel(GameObject canvasGo, GameObject returnRoot,
                                                     bool includeReset)
        {
            var ui = canvasGo.AddComponent<SettingsUI>();
            ui.menuRoot = returnRoot;

            var panelGo = new GameObject("SettingsPanel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            panelGo.AddComponent<Image>().color = new Color(0.06f, 0.07f, 0.1f, 0.97f);
            Stretch(panelGo.GetComponent<RectTransform>());
            ui.panel = panelGo;

            var header = CreateText(panelGo.transform, "SettingsTitle", "SETTINGS", 56, FontStyle.Bold);
            TopCenter(header.rectTransform, -40, new Vector2(600, 80));

            // -- Volume sliders: label left, slider right, one row each --
            float y = -200f;
            ui.masterSlider = SettingsSliderRow(panelGo.transform, ui, "Master Volume", ref y,
                (UnityEngine.Events.UnityAction<float>)ui.OnMasterChanged);
            ui.musicSlider = SettingsSliderRow(panelGo.transform, ui, "Music Volume", ref y,
                (UnityEngine.Events.UnityAction<float>)ui.OnMusicChanged);
            ui.sfxSlider = SettingsSliderRow(panelGo.transform, ui, "SFX Volume", ref y,
                (UnityEngine.Events.UnityAction<float>)ui.OnSfxChanged);

            // -- Fullscreen toggle (label updated by SettingsUI) --
            y -= 20f;
            var fsButton = CreateMenuButton(panelGo.transform, "Fullscreen: ON", ui.OnFullscreenClicked,
                                            Vector2.zero, new Vector2(460, 64));
            TopCenter(fsButton.GetComponent<RectTransform>(), y, new Vector2(460, 64));
            ui.fullscreenLabel = fsButton.GetComponentInChildren<Text>();
            y -= 90f;

            // -- Resolution and Quality: < label > rows --
            ui.resolutionLabel = ArrowRow(panelGo.transform, "Resolution", ref y,
                ui.OnResolutionPrevClicked, ui.OnResolutionNextClicked);
            ui.qualityLabel = ArrowRow(panelGo.transform, "Quality", ref y,
                ui.OnQualityPrevClicked, ui.OnQualityNextClicked);

            // -- Reset progress with confirmation (menu only) --
            if (includeReset)
            {
                y -= 20f;
                var reset = CreateMenuButton(panelGo.transform, "Reset Progress", ui.OnResetClicked,
                                             Vector2.zero, new Vector2(460, 64));
                TopCenter(reset.GetComponent<RectTransform>(), y, new Vector2(460, 64));
                reset.GetComponent<Image>().color = new Color(0.45f, 0.14f, 0.14f, 0.95f);
                ui.resetButton = reset;

                var confirmGo = new GameObject("ResetConfirm");
                confirmGo.transform.SetParent(panelGo.transform, false);
                confirmGo.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.98f);
                var confirmRt = confirmGo.GetComponent<RectTransform>();
                CenterRect(confirmRt, Vector2.zero, new Vector2(760, 300));
                ui.resetConfirmRoot = confirmGo;

                var warn = CreateText(confirmGo.transform, "Warning",
                    "Delete ALL progress?\nCoins, cars, missions and scores will be lost.", 30, FontStyle.Bold);
                CenterRect(warn.rectTransform, new Vector2(0, 60), new Vector2(700, 120));

                var yes = CreateMenuButton(confirmGo.transform, "YES, DELETE", ui.OnResetConfirmClicked,
                                           new Vector2(-170, -70), new Vector2(280, 64));
                yes.GetComponent<Image>().color = new Color(0.45f, 0.14f, 0.14f, 0.95f);
                CreateMenuButton(confirmGo.transform, "Cancel", ui.OnResetCancelClicked,
                                 new Vector2(170, -70), new Vector2(280, 64));

                confirmGo.SetActive(false);
            }

            var back = CreateMenuButton(panelGo.transform, "Back", ui.OnBackClicked,
                                        Vector2.zero, new Vector2(220, 60));
            BottomRow(back.GetComponent<RectTransform>(), new Vector2(0, 24));

            panelGo.SetActive(false);
            return ui;
        }

        /// <summary>Label + procedural slider row; advances the running Y cursor.</summary>
        private static Slider SettingsSliderRow(Transform parent, SettingsUI ui, string label,
                                                ref float y, UnityEngine.Events.UnityAction<float> handler)
        {
            var text = CreateText(parent, label.Replace(" ", "") + "Label", label, 30, FontStyle.Normal);
            var textRt = text.rectTransform;
            textRt.anchorMin = textRt.anchorMax = new Vector2(0.5f, 1f);
            textRt.pivot = new Vector2(1f, 0.5f);
            textRt.anchoredPosition = new Vector2(-60, y);
            textRt.sizeDelta = new Vector2(420, 44);
            text.alignment = TextAnchor.MiddleRight;

            var slider = CreateSlider(parent, label.Replace(" ", "") + "Slider",
                                      new Vector2(280, y), new Vector2(520, 40));
            UnityEventTools.AddPersistentListener(slider.onValueChanged, handler);

            y -= 80f;
            return slider;
        }

        /// <summary>"&lt; value &gt;" selector row; advances the running Y cursor.</summary>
        private static Text ArrowRow(Transform parent, string title, ref float y,
                                     UnityAction onPrev, UnityAction onNext)
        {
            var caption = CreateText(parent, title + "Caption", title, 30, FontStyle.Normal);
            var capRt = caption.rectTransform;
            capRt.anchorMin = capRt.anchorMax = new Vector2(0.5f, 1f);
            capRt.pivot = new Vector2(1f, 0.5f);
            capRt.anchoredPosition = new Vector2(-60, y);
            capRt.sizeDelta = new Vector2(420, 44);
            caption.alignment = TextAnchor.MiddleRight;

            var prev = CreateMenuButton(parent, "<", onPrev, Vector2.zero, new Vector2(64, 56));
            var prevRt = prev.GetComponent<RectTransform>();
            prevRt.anchorMin = prevRt.anchorMax = new Vector2(0.5f, 1f);
            prevRt.anchoredPosition = new Vector2(60, y);

            var value = CreateText(parent, title + "Value", "", 30, FontStyle.Bold);
            var valRt = value.rectTransform;
            valRt.anchorMin = valRt.anchorMax = new Vector2(0.5f, 1f);
            valRt.pivot = new Vector2(0.5f, 0.5f);
            valRt.anchoredPosition = new Vector2(280, y);
            valRt.sizeDelta = new Vector2(340, 44);

            var next = CreateMenuButton(parent, ">", onNext, Vector2.zero, new Vector2(64, 56));
            next.GetComponent<RectTransform>().anchorMin =
                next.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 1f);
            next.GetComponent<RectTransform>().anchoredPosition = new Vector2(500, y);

            y -= 80f;
            return value;
        }

        /// <summary>Procedural legacy-UI Slider (track, fill, handle) — no sprites needed.</summary>
        private static Slider CreateSlider(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var bg = new GameObject("Background");
            bg.transform.SetParent(go.transform, false);
            var bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.32f);
            bgRt.anchorMax = new Vector2(1f, 0.68f);
            bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.13f, 1f);

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.32f);
            faRt.anchorMax = new Vector2(1f, 0.68f);
            faRt.offsetMin = faRt.offsetMax = Vector2.zero;

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fillRt = fill.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0f, 1f); // slider widens this
            fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
            fill.AddComponent<Image>().color = new Color(0.35f, 0.65f, 0.95f, 1f);

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            Stretch(haRt);
            haRt.offsetMin = new Vector2(12f, 0f);
            haRt.offsetMax = new Vector2(-12f, 0f);

            var handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            var handleRt = handle.AddComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(24f, 0f);
            var handleImage = handle.AddComponent<Image>();
            handleImage.color = new Color(0.9f, 0.92f, 0.96f, 1f);

            var slider = go.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImage;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        /// <summary>
        /// Missions screen: scrollable rows cloned at runtime by MissionsUI from
        /// an inactive template authored here. The MissionsUI component sits on
        /// the CANVAS (always active) so its Awake initializes MissionManager
        /// for garage-purchase events even if the panel never opens.
        /// </summary>
        private static void BuildMissionsPanel(GameObject canvasGo, GameObject menuRoot,
                                               MainMenuController menuController,
                                               Missions.MissionDatabase missionDb)
        {
            var ui = canvasGo.AddComponent<MissionsUI>();
            ui.database = missionDb;
            ui.menuRoot = menuRoot;
            menuController.missionsUI = ui;

            // Full-screen dim panel (hidden until opened).
            var panelGo = new GameObject("MissionsPanel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            var dim = panelGo.AddComponent<Image>();
            dim.color = new Color(0.06f, 0.07f, 0.1f, 0.97f);
            Stretch(panelGo.GetComponent<RectTransform>());
            ui.panel = panelGo;

            var header = CreateText(panelGo.transform, "MissionsTitle", "MISSIONS", 56, FontStyle.Bold);
            TopCenter(header.rectTransform, -30, new Vector2(600, 80));

            ui.bankText = CreateText(panelGo.transform, "Bank", "Bank: 0 coins", 32, FontStyle.Bold);
            var bankRt = ui.bankText.rectTransform;
            bankRt.anchorMin = bankRt.anchorMax = new Vector2(1f, 1f);
            bankRt.pivot = new Vector2(1f, 1f);
            bankRt.anchoredPosition = new Vector2(-30, -30);
            bankRt.sizeDelta = new Vector2(500, 44);
            ui.bankText.alignment = TextAnchor.MiddleRight;

            // -- Scroll view: viewport (masked) > content (vertical layout) --
            var scrollGo = new GameObject("MissionScroll");
            scrollGo.transform.SetParent(panelGo.transform, false);
            var scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0.5f, 0f);
            scrollRt.anchorMax = new Vector2(0.5f, 1f);
            scrollRt.pivot = new Vector2(0.5f, 0.5f);
            scrollRt.sizeDelta = new Vector2(1400, -260); // inset: title above, Back below
            scrollRt.anchoredPosition = new Vector2(0, -20);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;

            var viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var viewportRt = viewportGo.AddComponent<RectTransform>();
            Stretch(viewportRt);
            viewportGo.AddComponent<RectMask2D>(); // spriteless clipping
            scroll.viewport = viewportRt;

            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.sizeDelta = new Vector2(0, 0);
            var layout = contentGo.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            var fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRt;
            ui.listContent = contentRt;

            // -- Inactive row template (MissionsUI clones one per mission) --
            ui.rowTemplate = BuildMissionRowTemplate(contentGo.transform);

            var back = CreateMenuButton(panelGo.transform, "Back", ui.OnBackClicked,
                                        Vector2.zero, new Vector2(220, 60));
            BottomRow(back.GetComponent<RectTransform>(), new Vector2(0, 24));

            panelGo.SetActive(false); // MissionsUI.Open() shows it
        }

        /// <summary>One mission row: name/desc left, difficulty+reward+bar middle, action right.</summary>
        private static GameObject BuildMissionRowTemplate(Transform content)
        {
            var row = new GameObject("RowTemplate");
            row.transform.SetParent(content, false);
            var rowRt = row.AddComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(0, 116);
            var bg = row.AddComponent<Image>();
            bg.color = new Color(0.14f, 0.15f, 0.2f, 0.95f);

            Text T(string name, string txt, int size, FontStyle style, Vector2 aMin, Vector2 aMax,
                   Vector2 offMin, Vector2 offMax, TextAnchor align)
            {
                var t = CreateText(row.transform, name, txt, size, style);
                var rt = t.rectTransform;
                rt.anchorMin = aMin; rt.anchorMax = aMax;
                rt.offsetMin = offMin; rt.offsetMax = offMax;
                t.alignment = align;
                return t;
            }

            T("Name",       "", 28, FontStyle.Bold,   new Vector2(0, 1), new Vector2(0.55f, 1), new Vector2(20, -46),  new Vector2(0, -8),   TextAnchor.MiddleLeft);
            T("Desc",       "", 21, FontStyle.Normal, new Vector2(0, 1), new Vector2(0.55f, 1), new Vector2(20, -82),  new Vector2(0, -48),  TextAnchor.MiddleLeft).color = new Color(0.75f, 0.78f, 0.85f);
            T("Difficulty", "", 21, FontStyle.Italic, new Vector2(0.55f, 1), new Vector2(0.72f, 1), new Vector2(0, -46), new Vector2(0, -8),  TextAnchor.MiddleLeft).color = new Color(0.65f, 0.7f, 0.8f);
            T("Reward",     "", 24, FontStyle.Bold,   new Vector2(0.55f, 1), new Vector2(0.8f, 1),  new Vector2(0, -82), new Vector2(0, -48), TextAnchor.MiddleLeft).color = new Color(1f, 0.85f, 0.35f);
            T("Progress",   "", 20, FontStyle.Normal, new Vector2(0, 0), new Vector2(0.55f, 0), new Vector2(20, 10),   new Vector2(0, 34),   TextAnchor.MiddleLeft);

            // Progress bar: dark strip + fill whose anchorMax.x = fraction done.
            var barBg = new GameObject("BarBackground");
            barBg.transform.SetParent(row.transform, false);
            var barBgRt = barBg.AddComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0.32f, 0f);
            barBgRt.anchorMax = new Vector2(0.78f, 0f);
            barBgRt.offsetMin = new Vector2(0, 14);
            barBgRt.offsetMax = new Vector2(0, 30);
            barBg.AddComponent<Image>().color = new Color(0.06f, 0.06f, 0.09f, 1f);

            var barFill = new GameObject("BarFill");
            barFill.transform.SetParent(barBg.transform, false);
            var barFillRt = barFill.AddComponent<RectTransform>();
            barFillRt.anchorMin = Vector2.zero;
            barFillRt.anchorMax = new Vector2(0f, 1f); // MissionsUI widens this
            barFillRt.offsetMin = barFillRt.offsetMax = Vector2.zero;
            barFill.AddComponent<Image>().color = new Color(0.3f, 0.8f, 0.4f, 1f);

            // Claim button (runtime listener — rows are clones, so no persistent wiring).
            var claimGo = new GameObject("ClaimButton");
            claimGo.transform.SetParent(row.transform, false);
            var claimRt = claimGo.AddComponent<RectTransform>();
            claimRt.anchorMin = new Vector2(1f, 0.5f);
            claimRt.anchorMax = new Vector2(1f, 0.5f);
            claimRt.pivot = new Vector2(1f, 0.5f);
            claimRt.anchoredPosition = new Vector2(-20, 0);
            claimRt.sizeDelta = new Vector2(190, 64);
            claimGo.AddComponent<Image>().color = new Color(0.2f, 0.5f, 0.25f, 1f);
            claimGo.AddComponent<Button>();
            var claimLabel = CreateText(claimGo.transform, "Label", "CLAIM", 26, FontStyle.Bold);
            Stretch(claimLabel.rectTransform);

            var badge = CreateText(row.transform, "CompletedBadge", "COMPLETED", 24, FontStyle.Bold);
            badge.color = new Color(0.4f, 0.85f, 0.5f);
            var badgeRt = badge.rectTransform;
            badgeRt.anchorMin = new Vector2(1f, 0.5f);
            badgeRt.anchorMax = new Vector2(1f, 0.5f);
            badgeRt.pivot = new Vector2(1f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(-20, 0);
            badgeRt.sizeDelta = new Vector2(220, 50);
            badge.alignment = TextAnchor.MiddleRight;

            row.SetActive(false); // template only — MissionsUI activates clones
            return row;
        }

        /// <summary>High Scores screen: the saved Top 10 as one text block + Back.</summary>
        private static void BuildHighScoresPanel(GameObject canvasGo, GameObject menuRoot,
                                                 MainMenuController menuController)
        {
            var ui = canvasGo.AddComponent<HighScoresUI>();
            ui.menuRoot = menuRoot;
            menuController.highScoresUI = ui;

            var panelGo = new GameObject("HighScoresPanel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            var dim = panelGo.AddComponent<Image>();
            dim.color = new Color(0.06f, 0.07f, 0.1f, 0.97f);
            Stretch(panelGo.GetComponent<RectTransform>());
            ui.panel = panelGo;

            var header = CreateText(panelGo.transform, "HighScoresTitle", "HIGH SCORES", 56, FontStyle.Bold);
            TopCenter(header.rectTransform, -40, new Vector2(700, 80));

            ui.listText = CreateText(panelGo.transform, "ScoreList", "", 34, FontStyle.Normal);
            var listRt = ui.listText.rectTransform;
            listRt.anchorMin = listRt.anchorMax = new Vector2(0.5f, 0.5f);
            listRt.anchoredPosition = new Vector2(0, -10);
            listRt.sizeDelta = new Vector2(900, 640);
            ui.listText.alignment = TextAnchor.UpperCenter;

            var back = CreateMenuButton(panelGo.transform, "Back", ui.OnBackClicked,
                                        Vector2.zero, new Vector2(220, 60));
            BottomRow(back.GetComponent<RectTransform>(), new Vector2(0, 24));

            panelGo.SetActive(false); // HighScoresUI.Open() shows it
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Garage panel: side UI columns leave the screen center open for the
        /// 3D turntable preview (the menu camera looks straight at it).
        /// </summary>
        private static void BuildGaragePanel(Transform canvas, GameObject menuRoot,
                                             MainMenuController menuController,
                                             Vehicles.VehicleDatabase vehicleDb)
        {
            var previewGo = new GameObject("VehiclePreview");
            var preview = previewGo.AddComponent<VehiclePreview>();

            var panelGo = new GameObject("GaragePanel");
            panelGo.transform.SetParent(canvas, false);
            var panelRt = panelGo.AddComponent<RectTransform>();
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.offsetMin = panelRt.offsetMax = Vector2.zero;

            var garage = panelGo.AddComponent<GarageUI>();
            garage.database = vehicleDb;
            garage.preview = preview;
            garage.panel = panelGo;
            garage.menuRoot = menuRoot;
            menuController.garageUI = garage;

            // -- Header --
            var header = CreateText(panelGo.transform, "GarageTitle", "GARAGE", 56, FontStyle.Bold);
            TopCenter(header.rectTransform, -40, new Vector2(600, 80));

            garage.coinsText = CreateText(panelGo.transform, "Coins", "Coins: 0", 32, FontStyle.Bold);
            var coinsRt = garage.coinsText.rectTransform;
            coinsRt.anchorMin = coinsRt.anchorMax = new Vector2(1f, 1f);
            coinsRt.pivot = new Vector2(1f, 1f);
            coinsRt.anchoredPosition = new Vector2(-30, -30);
            coinsRt.sizeDelta = new Vector2(400, 44);
            garage.coinsText.alignment = TextAnchor.MiddleRight;

            // -- Left column: identity & stats --
            garage.nameText = CreateText(panelGo.transform, "Name", "", 42, FontStyle.Bold);
            LeftColumn(garage.nameText.rectTransform, -160, new Vector2(520, 60));

            garage.descriptionText = CreateText(panelGo.transform, "Desc", "", 26, FontStyle.Italic);
            LeftColumn(garage.descriptionText.rectTransform, -230, new Vector2(520, 90));

            garage.statsText = CreateText(panelGo.transform, "Stats", "", 28, FontStyle.Normal);
            LeftColumn(garage.statsText.rectTransform, -360, new Vector2(520, 130));

            garage.priceText = CreateText(panelGo.transform, "Price", "", 32, FontStyle.Bold);
            LeftColumn(garage.priceText.rectTransform, -470, new Vector2(520, 46));

            garage.statusText = CreateText(panelGo.transform, "Status", "", 32, FontStyle.Bold);
            LeftColumn(garage.statusText.rectTransform, -520, new Vector2(520, 46));

            // -- Carousel arrows (mid-height, screen edges) --
            var prev = CreateMenuButton(panelGo.transform, "<", garage.OnPrevClicked,
                                        Vector2.zero, new Vector2(90, 90));
            SideCenter(prev.GetComponent<RectTransform>(), 0f, 80f);
            var next = CreateMenuButton(panelGo.transform, ">", garage.OnNextClicked,
                                        Vector2.zero, new Vector2(90, 90));
            SideCenter(next.GetComponent<RectTransform>(), 1f, -80f);

            // -- Bottom action row --
            var buy = CreateMenuButton(panelGo.transform, "Buy", garage.OnBuyClicked,
                                       new Vector2(-220, 0), new Vector2(300, 70));
            BottomRow(buy.GetComponent<RectTransform>(), new Vector2(-220, 70));
            garage.buyButton = buy.GetComponent<Button>();

            var select = CreateMenuButton(panelGo.transform, "Select", garage.OnSelectClicked,
                                          new Vector2(220, 0), new Vector2(300, 70));
            BottomRow(select.GetComponent<RectTransform>(), new Vector2(220, 70));
            garage.selectButton = select.GetComponent<Button>();

            var back = CreateMenuButton(panelGo.transform, "Back", garage.OnBackClicked,
                                        Vector2.zero, new Vector2(220, 60));
            BottomRow(back.GetComponent<RectTransform>(), new Vector2(0, 160));

            panelGo.SetActive(false); // GarageUI.Open() shows it
        }

        // -- Layout helpers for the garage panel --
        private static void TopCenter(RectTransform rt, float y, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, y);
            rt.sizeDelta = size;
        }

        private static void LeftColumn(RectTransform rt, float y, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(40, y);
            rt.sizeDelta = size;
            var text = rt.GetComponent<Text>();
            if (text != null) text.alignment = TextAnchor.UpperLeft;
        }

        private static void SideCenter(RectTransform rt, float anchorX, float xOffset)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(anchorX, 0.5f);
            rt.anchoredPosition = new Vector2(xOffset, 0);
        }

        private static void BottomRow(RectTransform rt, Vector2 pos)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
        }

        /// <summary>Creates one menu button with a persistent (scene-serialized) onClick binding. Returns the button object.</summary>
        private static GameObject CreateMenuButton(Transform parent, string label, UnityAction handler,
                                                   Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject($"Button_{label.Replace(" ", "")}");
            go.transform.SetParent(parent, false);

            var image = go.AddComponent<Image>();
            image.color = new Color(0.15f, 0.15f, 0.2f, 0.9f); // dark placeholder styling

            var button = go.AddComponent<Button>();
            // Persistent listener: serialized into the scene file, visible in the
            // Inspector — identical to wiring it by hand.
            UnityEventTools.AddPersistentListener(button.onClick, handler);

            // Feature 009: every generated button clicks (component, no wiring).
            go.AddComponent<UIClickSound>();

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var text = CreateText(go.transform, "Label", label, 32, FontStyle.Normal);
            var textRt = text.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            return go;
        }

        /// <summary>Creates a centered legacy-UI Text element.</summary>
        private static Text CreateText(Transform parent, string name, string content,
                                       int fontSize, FontStyle style)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.font = GetDefaultFont();
            return text;
        }

        /// <summary>
        /// Returns the built-in UI font. The resource name changed across Unity
        /// versions ("Arial.ttf" pre-2022.2, "LegacyRuntime.ttf" after), and
        /// GetBuiltinResource THROWS on a missing name rather than returning null,
        /// so we probe with try/catch.
        /// </summary>
        private static Font GetDefaultFont()
        {
            try { return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch
            {
                try { return Resources.GetBuiltinResource<Font>("Arial.ttf"); }
                catch { return Font.CreateDynamicFontFromOSFont("Arial", 16); }
            }
        }

        // ------------------------------------------------------------------ //
        //  Gameplay (empty stub scene)
        // ------------------------------------------------------------------ //

        private static void BuildGameplayScene(Vehicles.VehicleDatabase vehicleDb,
                                               Missions.MissionDatabase missionDb)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // ---- Scene controller (ESC -> menu stub, from Phase 1) ----
            var controllerGo = new GameObject("GameplayController");
            controllerGo.AddComponent<GameplayController>();

            // ---- Player rig ----
            // Visual model is spawned at RUNTIME by PlayerController via
            // VehicleModelFactory from the SELECTED VehicleData (Feature 007).
            var playerGo = new GameObject("Player");
            playerGo.transform.position = Vector3.zero;
            var player = playerGo.AddComponent<PlayerController>(); // RequireComponent
                                                                    // auto-adds Movement,
                                                                    // Data, SpeedProgression.
            player.vehicleDatabase = vehicleDb;

            // ---- Shared lane geometry asset (Feature 003) ----
            var laneConfig = GetOrCreateLaneConfig();
            playerGo.GetComponent<PlayerMovement>().laneConfig = laneConfig;

            // ---- Camera: fixed isometric smooth follow ----
            var cam = Camera.main;
            if (cam != null)
            {
                var camCtrl = cam.gameObject.AddComponent<IsometricCameraController>();
                camCtrl.target = playerGo.transform;

                // Feature 009 game feel: subtle crash shake, driven by the same
                // PlayerData.OnCrashed event the mission system uses.
                var shake = cam.gameObject.AddComponent<CameraShake>();
                shake.playerData = playerGo.GetComponent<PlayerData>();
            }

            // ---- Infinite highway (Feature 003) ----
            // Segments are built procedurally at RUNTIME by RoadManager, so the
            // scene stays tiny; only the managers and their wiring live here.
            var roadGo = new GameObject("RoadManager");
            var road = roadGo.AddComponent<Environment.RoadManager>();
            road.player = playerGo.transform;
            road.laneConfig = laneConfig;

            var envGo = new GameObject("EnvironmentManager");
            var env = envGo.AddComponent<Environment.EnvironmentManager>();
            env.player = playerGo.transform;

            // ---- Traffic & obstacles (Feature 004) ----
            // One shared LaneOccupancy: both spawners check the SAME registry,
            // which is what makes the joint fairness rules enforceable.
            var occupancyGo = new GameObject("LaneOccupancy");
            var occupancy = occupancyGo.AddComponent<Traffic.LaneOccupancy>();

            var trafficGo = new GameObject("TrafficSystem");
            var trafficManager = trafficGo.AddComponent<Traffic.TrafficManager>();
            trafficManager.player = playerGo.transform;
            trafficManager.laneConfig = laneConfig;
            trafficManager.occupancy = occupancy;

            var trafficSpawner = trafficGo.AddComponent<Traffic.TrafficSpawner>();
            trafficSpawner.player = playerGo.transform;
            trafficSpawner.trafficManager = trafficManager;
            trafficSpawner.occupancy = occupancy;

            var obstacleGo = new GameObject("ObstacleSystem");
            var obstacleManager = obstacleGo.AddComponent<Traffic.ObstacleManager>();
            obstacleManager.player = playerGo.transform;
            obstacleManager.laneConfig = laneConfig;
            obstacleManager.occupancy = occupancy;

            var obstacleSpawner = obstacleGo.AddComponent<Traffic.ObstacleSpawner>();
            obstacleSpawner.player = playerGo.transform;
            obstacleSpawner.obstacleManager = obstacleManager;
            obstacleSpawner.occupancy = occupancy;

            // ---- Collectibles (Feature 006) ----
            var collectibleGo = new GameObject("CollectibleSystem");
            var collectibleManager = collectibleGo.AddComponent<Collectibles.CollectibleManager>();
            collectibleManager.player = playerGo.transform;
            collectibleManager.laneConfig = laneConfig;
            collectibleManager.occupancy = occupancy;

            var collectibleSpawner = collectibleGo.AddComponent<Collectibles.CollectibleSpawner>();
            collectibleSpawner.player = playerGo.transform;
            collectibleSpawner.manager = collectibleManager;
            collectibleSpawner.occupancy = occupancy;

            // Magnet lives on the player; needs the manager's live coin list.
            var magnet = playerGo.AddComponent<Collectibles.CoinMagnet>();
            magnet.collectibleManager = collectibleManager;

            // ---- Mission tracking (Feature 008) ----
            // The tracker is the ONLY gameplay object that knows missions exist:
            // it observes PlayerData session events and reports to MissionManager.
            var tracker = playerGo.AddComponent<Missions.MissionRunTracker>();
            tracker.playerData = playerGo.GetComponent<PlayerData>();
            tracker.missionDatabase = missionDb;

            // ---- HUD ----
            BuildHud(player, magnet);

            // ---- Audio + lighting (Feature 009) ----
            new GameObject("[AudioManager]").AddComponent<AudioManager>();
            TuneSceneLight();

            EditorSceneManager.SaveScene(scene, GameplayPath);
        }

        /// <summary>Loads the shared LaneConfig asset, creating it on first run.</summary>
        private static Core.LaneConfig GetOrCreateLaneConfig()
        {
            const string path = "Assets/Settings/LaneConfig.asset";

            var config = AssetDatabase.LoadAssetAtPath<Core.LaneConfig>(path);
            if (config != null) return config;

            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");

            config = ScriptableObject.CreateInstance<Core.LaneConfig>();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        /// <summary>Builds the placeholder HUD (speed / distance / lives / coins / power-up indicators).</summary>
        private static void BuildHud(PlayerController player, Collectibles.CoinMagnet magnet)
        {
            var canvasGo = new GameObject("HUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            // UI clicks need an EventSystem (Game Over buttons — Feature 005).
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

            var hud = canvasGo.AddComponent<GameplayHUD>();
            hud.player = player;
            hud.playerHealth = player.GetComponent<PlayerHealth>();
            hud.coinMagnet = magnet;

            // Four stacked readouts, anchored top-left.
            hud.speedText    = CreateHudLine(canvasGo.transform, "SpeedText",    "Speed: 0 km/h", 0);
            hud.distanceText = CreateHudLine(canvasGo.transform, "DistanceText", "Distance: 0 m", 1);
            hud.livesText    = CreateHudLine(canvasGo.transform, "LivesText",    "Lives: 3",      2);
            hud.coinsText    = CreateHudLine(canvasGo.transform, "CoinsText",    "Coins: 0",      3);

            // Power-up indicators, top-right (empty string = hidden).
            hud.shieldText = CreateHudLine(canvasGo.transform, "ShieldText", "", 0);
            AnchorTopRight(hud.shieldText.rectTransform, 0);
            hud.magnetText = CreateHudLine(canvasGo.transform, "MagnetText", "", 1);
            AnchorTopRight(hud.magnetText.rectTransform, 1);

            BuildMissionHud(canvasGo);
            BuildGameOverPanel(canvasGo.transform, player);
            BuildPauseMenu(canvasGo, player);
        }

        /// <summary>
        /// Pause menu (Feature 009 — MDD: Escape = Pause Menu) + the gameplay
        /// Settings screen. SettingsUI is the same script as the menu's; its
        /// "menuRoot" here is the pause panel, so Back returns to PAUSED.
        /// </summary>
        private static void BuildPauseMenu(GameObject canvasGo, PlayerController player)
        {
            var pause = canvasGo.AddComponent<PauseMenuController>();
            pause.playerData = player.GetComponent<PlayerData>();

            var panelGo = new GameObject("PausePanel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            panelGo.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
            Stretch(panelGo.GetComponent<RectTransform>());
            pause.panel = panelGo;

            var title = CreateText(panelGo.transform, "Title", "PAUSED", 64, FontStyle.Bold);
            CenterRect(title.rectTransform, new Vector2(0, 230), new Vector2(800, 90));

            var buttons = new (string label, UnityAction handler)[]
            {
                ("Resume",      pause.OnResumeClicked),
                ("Restart Run", pause.OnRestartClicked),
                ("Settings",    pause.OnSettingsClicked),
                ("Main Menu",   pause.OnMainMenuClicked),
                ("Quit Game",   pause.OnQuitClicked),
            };
            for (int i = 0; i < buttons.Length; i++)
                CreateMenuButton(panelGo.transform, buttons[i].label, buttons[i].handler,
                                 new Vector2(0, 110 - i * 88), new Vector2(420, 72));

            panelGo.SetActive(false); // ESC shows it

            // Gameplay settings screen: Back returns to the pause panel;
            // no Reset Progress mid-run (menu-only action).
            pause.settingsUI = BuildSettingsPanel(canvasGo, panelGo, includeReset: false);
        }

        /// <summary>
        /// Mission readout (top-center) + "MISSION COMPLETE" popup (Feature 008).
        /// Separate MissionHUD component: GameplayHUD keeps its single
        /// responsibility (speed/distance/lives/coins) untouched.
        /// </summary>
        private static void BuildMissionHud(GameObject canvasGo)
        {
            var missionHud = canvasGo.AddComponent<MissionHUD>();

            missionHud.missionText = CreateText(canvasGo.transform, "MissionText", "", 26, FontStyle.Bold);
            var mtRt = missionHud.missionText.rectTransform;
            mtRt.anchorMin = mtRt.anchorMax = new Vector2(0.5f, 1f);
            mtRt.pivot = new Vector2(0.5f, 1f);
            mtRt.anchoredPosition = new Vector2(0, -20);
            mtRt.sizeDelta = new Vector2(1000, 40);
            missionHud.missionText.color = new Color(1f, 0.92f, 0.55f);

            // Popup: dark card in the upper-middle, CanvasGroup for the fade.
            var popupGo = new GameObject("MissionPopup");
            popupGo.transform.SetParent(canvasGo.transform, false);
            var popupRt = popupGo.AddComponent<RectTransform>();
            popupRt.anchorMin = popupRt.anchorMax = new Vector2(0.5f, 0.72f);
            popupRt.anchoredPosition = Vector2.zero;
            popupRt.sizeDelta = new Vector2(760, 180);
            popupGo.AddComponent<Image>().color = new Color(0.08f, 0.1f, 0.14f, 0.92f);
            popupGo.AddComponent<CanvasGroup>();
            missionHud.popupRoot = popupGo;

            missionHud.popupText = CreateText(popupGo.transform, "PopupText", "", 30, FontStyle.Bold);
            Stretch(missionHud.popupText.rectTransform);
            missionHud.popupText.color = new Color(0.55f, 1f, 0.65f);

            popupGo.SetActive(false); // MissionHUD shows it on completion
        }

        private static void AnchorTopRight(RectTransform rt, int row)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -24f - row * 44f);
            var text = rt.GetComponent<Text>();
            if (text != null) text.alignment = TextAnchor.MiddleRight;
        }

        /// <summary>Hidden Game Over panel: dim background, stats, Restart + Main Menu (Feature 005).</summary>
        private static void BuildGameOverPanel(Transform canvas, PlayerController player)
        {
            var controller = canvas.gameObject.AddComponent<GameOverController>();
            controller.playerHealth = player.GetComponent<PlayerHealth>();
            controller.playerData = player.GetComponent<PlayerData>();

            // Full-screen dim panel.
            var panelGo = new GameObject("GameOverPanel");
            panelGo.transform.SetParent(canvas, false);
            var dim = panelGo.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.72f);
            var panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.offsetMin = panelRt.offsetMax = Vector2.zero;
            controller.panel = panelGo;

            // Title + stat lines, centered column (Feature 008: full run summary).
            var title = CreateText(panelGo.transform, "Title", "GAME OVER", 64, FontStyle.Bold);
            CenterRect(title.rectTransform, new Vector2(0, 240), new Vector2(800, 90));

            controller.newBestText = CreateText(panelGo.transform, "NewBest", "NEW BEST!", 42, FontStyle.Bold);
            controller.newBestText.color = new Color(1f, 0.85f, 0.25f);
            CenterRect(controller.newBestText.rectTransform, new Vector2(0, 172), new Vector2(800, 52));
            controller.newBestText.gameObject.SetActive(false); // shown only when earned

            controller.distanceText = CreateText(panelGo.transform, "Distance", "Distance: 0 m", 36, FontStyle.Normal);
            CenterRect(controller.distanceText.rectTransform, new Vector2(0, 110), new Vector2(800, 46));

            controller.coinsText = CreateText(panelGo.transform, "Coins", "Coins Earned: 0", 36, FontStyle.Normal);
            CenterRect(controller.coinsText.rectTransform, new Vector2(0, 60), new Vector2(800, 46));

            controller.bankText = CreateText(panelGo.transform, "Bank", "Bank: 0 coins", 36, FontStyle.Normal);
            CenterRect(controller.bankText.rectTransform, new Vector2(0, 10), new Vector2(800, 46));

            controller.highScoreText = CreateText(panelGo.transform, "BestDistance", "Best Distance: 0 m", 36, FontStyle.Normal);
            CenterRect(controller.highScoreText.rectTransform, new Vector2(0, -40), new Vector2(800, 46));

            // Buttons (reuse the Main Menu button factory).
            CreateMenuButton(panelGo.transform, "Restart",
                controller.OnRestartClicked, new Vector2(0, -130), new Vector2(380, 70));
            CreateMenuButton(panelGo.transform, "Main Menu",
                controller.OnMainMenuClicked, new Vector2(0, -220), new Vector2(380, 70));

            panelGo.SetActive(false); // GameOverController shows it on death
        }

        private static void CenterRect(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        /// <summary>One top-left-anchored HUD text row.</summary>
        private static Text CreateHudLine(Transform parent, string name, string content, int row)
        {
            var text = CreateText(parent, name, content, 30, FontStyle.Bold);
            text.alignment = TextAnchor.MiddleLeft;

            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(24f, -24f - row * 44f);
            rt.sizeDelta = new Vector2(500f, 40f);
            return text;
        }

        // ------------------------------------------------------------------ //
        //  Build Settings
        // ------------------------------------------------------------------ //

        private static void RegisterScenesInBuildSettings()
        {
            var desired = new List<string> { MainMenuPath, GameplayPath };

            // Keep any other scenes already registered; ensure ours exist and
            // MainMenu is index 0 (the scene a built .exe boots into).
            var existing = EditorBuildSettings.scenes
                .Where(s => !desired.Contains(s.path))
                .ToList();

            var final = desired.Select(p => new EditorBuildSettingsScene(p, true)).ToList();
            final.AddRange(existing);

            EditorBuildSettings.scenes = final.ToArray();
        }
    }
}
