using UnityEngine;
using UnityEngine.UI;
using IronFront.Core;
using IronFront.SaveSystem;
using IronFront.Missions;

namespace IronFront.UI
{
    /// <summary>
    /// Main menu, built entirely at runtime: title, SOLO / DUO / SQUAD mode
    /// selection, chapter + stage picker (3x20), player level/XP readout,
    /// settings panel (audio, graphics tier, sensitivity) and PLAY.
    /// Every button is wired to a real action.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        GameManager.MatchMode _mode = GameManager.MatchMode.Solo;
        int _selectedStage;
        int _chapter = 1;

        Text _levelLabel, _stageLabel, _modeLabel, _chapterLabel;
        Button _soloBtn, _duoBtn, _squadBtn, _playBtn;
        GameObject _settingsPanel, _stagesPanel;

        void Start()
        {
            var root = UIRoot.Instance != null && UIRoot.Instance.MenuCanvas != null
                ? UIRoot.Instance.MenuCanvas.transform
                : transform;
            Build(root);
            RefreshLabels();
        }

        void Build(Transform root)
        {
            // Background
            var bg = UIFactory.Panel(root, "Background", new Color(0.06f, 0.08f, 0.09f, 1f), true);
            UIFactory.Fill(bg.rectTransform);

            // Decorative diagonal bands (pure colour, no assets).
            var band1 = UIFactory.Panel(root, "Band1", new Color(0.85f, 0.45f, 0.12f, 0.9f), false);
            UIFactory.Anchor(band1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1920f, 6f));
            var band2 = UIFactory.Panel(root, "Band2", new Color(0.85f, 0.45f, 0.12f, 0.35f), false);
            UIFactory.Anchor(band2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 282f), new Vector2(1920f, 2f));

            // Title
            var title = UIFactory.Label(root, "Title", "IRON FRONT", 130, UITheme.Text);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 380f), new Vector2(1600f, 150f));
            var subtitle = UIFactory.Label(root, "Subtitle", "3 D   ·   T A C T I C A L   B A T T L E   R O Y A L E", 30, UITheme.Accent);
            UIFactory.Anchor(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1600f, 50f));

            // Mode row
            _modeLabel = UIFactory.Label(root, "ModeLabel", "MODE: SOLO", 36, UITheme.Text);
            UIFactory.Anchor(_modeLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(600f, 50f));

            _soloBtn = ModeButton(root, "Solo", "SOLO", 0, () => SelectMode(GameManager.MatchMode.Solo));
            _duoBtn = ModeButton(root, "Duo", "DUO", 1, () => SelectMode(GameManager.MatchMode.Duo));
            _squadBtn = ModeButton(root, "Squad", "SQUAD", 2, () => SelectMode(GameManager.MatchMode.Squad));

            // Left info column
            _levelLabel = UIFactory.Label(root, "Level", "Level 1", 30, UITheme.TextDim, TextAnchor.MiddleLeft);
            UIFactory.Anchor(_levelLabel.rectTransform, new Vector2(0f, 0f), new Vector2(70f, 420f), new Vector2(500f, 44f));

            var stagesBtn = UIFactory.Button(root, "StagesButton", "STAGES  (3 × 20)", new Vector2(0f, 0f),
                new Vector2(70f, 330f), new Vector2(420f, 74f), UITheme.PanelSoft, 28);
            stagesBtn.onClick.AddListener(() => _stagesPanel.SetActive(true));

            var settingsBtn = UIFactory.Button(root, "SettingsButton", "SETTINGS", new Vector2(0f, 0f),
                new Vector2(70f, 240f), new Vector2(420f, 74f), UITheme.PanelSoft, 28);
            settingsBtn.onClick.AddListener(() => _settingsPanel.SetActive(true));

            var quitBtn = UIFactory.Button(root, "QuitButton", "QUIT", new Vector2(0f, 0f),
                new Vector2(70f, 150f), new Vector2(420f, 74f), new Color(0.35f, 0.12f, 0.1f, 0.9f), 28);
            quitBtn.onClick.AddListener(() =>
            {
                Audio.AudioManager.Instance?.PlayClick();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });

            // Stage label + play
            _stageLabel = UIFactory.Label(root, "StageLabel", "STAGE 1 / 60", 30, UITheme.TextDim, TextAnchor.MiddleRight);
            UIFactory.Anchor(_stageLabel.rectTransform, new Vector2(1f, 0f), new Vector2(-70f, 400f), new Vector2(600f, 44f));

            _playBtn = UIFactory.Button(root, "PlayButton", "PLAY", new Vector2(1f, 0f),
                new Vector2(-70f, 180f), new Vector2(560f, 170f), UITheme.Accent, 64);
            _playBtn.onClick.AddListener(Play);

            var footer = UIFactory.Label(root, "Footer",
                "Offline bot battle · 50 fighters · 2400×1600m map · 4 air drops", 22, UITheme.TextDim);
            UIFactory.Anchor(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1600f, 30f));

            BuildStagesPanel(root);
            BuildSettingsPanel(root);
        }

        Button ModeButton(Transform root, string name, string label, int index, UnityEngine.Events.UnityAction onClick)
        {
            float x = -380f + index * 380f;
            var btn = UIFactory.Button(root, name, label, new Vector2(0.5f, 0.5f), new Vector2(x, 110f),
                new Vector2(340f, 90f), UITheme.PanelSoft, 38);
            btn.onClick.AddListener(onClick);
            return btn;
        }

        void BuildStagesPanel(Transform root)
        {
            var panel = UIFactory.Panel(root, "StagesPanel", UITheme.Panel);
            UIFactory.Fill(panel.rectTransform, 240, 140, 240, 140);
            _stagesPanel = panel.gameObject;

            var title = UIFactory.Label(panel.transform, "Title", "CHAPTERS & STAGES", 54, UITheme.Text);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1200f, 70f));

            _chapterLabel = UIFactory.Label(panel.transform, "ChapterLabel", "CHAPTER 1", 34, UITheme.Accent);
            UIFactory.Anchor(_chapterLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(600f, 44f));

            var prev = UIFactory.Button(panel.transform, "Prev", "<", new Vector2(0.5f, 1f), new Vector2(-320f, -130f), new Vector2(70f, 60f), UITheme.PanelSoft, 34);
            prev.onClick.AddListener(() => { _chapter = _chapter <= 1 ? 3 : _chapter - 1; RefreshStageButtons(); });

            var next = UIFactory.Button(panel.transform, "Next", ">", new Vector2(0.5f, 1f), new Vector2(320f, -130f), new Vector2(70f, 60f), UITheme.PanelSoft, 34);
            next.onClick.AddListener(() => { _chapter = _chapter >= 3 ? 1 : _chapter + 1; RefreshStageButtons(); });

            _stageContainer = UIFactory.Rect(panel.transform, "StageGrid");
            UIFactory.Fill(_stageContainer, 60, 130, 60, 200);
            var grid = _stageContainer.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(160f, 76f);
            grid.spacing = new Vector2(18f, 18f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 7;

            var close = UIFactory.Button(panel.transform, "Close", "CLOSE", new Vector2(1f, 0f), new Vector2(-40f, 34f), new Vector2(220f, 66f), UITheme.PanelSoft, 28);
            close.onClick.AddListener(() => _stagesPanel.SetActive(false));

            RefreshStageButtons();
            _stagesPanel.SetActive(false);
        }

        RectTransform _stageContainer;
        readonly System.Collections.Generic.List<GameObject> _stageButtons = new System.Collections.Generic.List<GameObject>();

        void RefreshStageButtons()
        {
            foreach (var go in _stageButtons) Destroy(go);
            _stageButtons.Clear();
            _chapterLabel.text = "CHAPTER " + _chapter + "  —  " + (Missions.ChapterManager.TotalStages) + " STAGES TOTAL";

            var chapters = Missions.ChapterManager.Instance;
            int start = (_chapter - 1) * Missions.ChapterManager.StagesPerChapter;
            for (int i = 0; i < Missions.ChapterManager.StagesPerChapter; i++)
            {
                int index = start + i;
                bool unlocked = chapters == null || chapters.IsUnlocked(index);
                bool completed = chapters != null && chapters.IsCompleted(index);
                string label = (index + 1) + (completed ? " [DONE]" : unlocked ? "" : " [LOCK]");
                var btn = UIFactory.Button(_stageContainer, "Stage" + index, label, new Vector2(0f, 1f), Vector2.zero,
                    new Vector2(160f, 76f), completed ? new Color(0.18f, 0.4f, 0.22f, 0.9f) : UITheme.PanelSoft, 26);
                btn.interactable = unlocked;
                int captured = index;
                btn.onClick.AddListener(() => { _selectedStage = captured; RefreshLabels(); _stagesPanel.SetActive(false); });
                _stageButtons.Add(btn.gameObject);
            }
        }

        void BuildSettingsPanel(Transform root)
        {
            var panel = UIFactory.Panel(root, "SettingsPanel", UITheme.Panel);
            UIFactory.Fill(panel.rectTransform, 480, 120, 480, 120);
            _settingsPanel = panel.gameObject;

            var title = UIFactory.Label(panel.transform, "Title", "SETTINGS", 54, UITheme.Text);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(800f, 70f));

            var data = SaveSystem.SaveSystem.Data;
            float y = -160f;

            var master = LabeledSlider(panel.transform, "Master Volume", 0f, 1f, data.masterVolume, y);
            master.onValueChanged.AddListener(v => { data.masterVolume = v; AudioListener.volume = v; SaveSystem.SaveSystem.Save(); });
            y -= 90f;

            var sfx = LabeledSlider(panel.transform, "SFX Volume", 0f, 1f, data.sfxVolume, y);
            sfx.onValueChanged.AddListener(v => { data.sfxVolume = v; SaveSystem.SaveSystem.Save(); });
            y -= 90f;

            var sens = LabeledSlider(panel.transform, "Camera Sensitivity", 0.3f, 2.5f, data.cameraSensitivity, y);
            sens.onValueChanged.AddListener(v => { data.cameraSensitivity = v; SaveSystem.SaveSystem.Save(); });
            y -= 90f;

            var graphics = LabeledSlider(panel.transform, "Graphics: 0 Perf · 1 Balanced · 2 High", 0f, 2f, data.graphicsTier, y);
            graphics.wholeNumbers = true;
            graphics.onValueChanged.AddListener(v =>
            {
                data.graphicsTier = Mathf.RoundToInt(v);
                Object.FindFirstObjectByType<QualityManager>()?.Apply((QualityManager.Tier)data.graphicsTier);
                SaveSystem.SaveSystem.Save();
            });
            y -= 96f;

            var invert = UIFactory.Label(panel.transform, "ScaleLabel", "Button scale / opacity are adjustable in-match (Pause > Settings).", 22, UITheme.TextDim);
            UIFactory.Anchor(invert.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(860f, 34f));

            var close = UIFactory.Button(panel.transform, "Close", "CLOSE", new Vector2(1f, 0f), new Vector2(-40f, 34f), new Vector2(220f, 66f), UITheme.PanelSoft, 28);
            close.onClick.AddListener(() => _settingsPanel.SetActive(false));

            _settingsPanel.SetActive(false);
        }

        Slider LabeledSlider(Transform parent, string label, float min, float max, float value, float y)
        {
            var text = UIFactory.Label(parent, "L_" + label, label, 26, UITheme.Text, TextAnchor.MiddleLeft);
            UIFactory.Anchor(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(-200f, y), new Vector2(440f, 40f));
            var slider = UIFactory.Slider(parent, "S_" + label, min, max, value,
                new Vector2(0.5f, 1f), new Vector2(260f, y), new Vector2(420f, 44f));
            return slider;
        }

        // ------------------------------------------------------------ actions
        void SelectMode(GameManager.MatchMode mode)
        {
            _mode = mode;
            Audio.AudioManager.Instance?.PlayClick();
            RefreshLabels();
        }

        void Play()
        {
            Audio.AudioManager.Instance?.PlayClick();
            if (GameManager.Instance != null)
                GameManager.Instance.StartMatch(_mode, _selectedStage);
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene("Game");
        }

        void RefreshLabels()
        {
            if (_levelLabel != null)
                _levelLabel.text = "PILOT LV " + SaveSystem.SaveSystem.Data.playerLevel +
                                   "   ·   XP " + SaveSystem.SaveSystem.Data.xp;
            if (_stageLabel != null)
                _stageLabel.text = "STAGE " + (_selectedStage + 1) + " / " + Missions.ChapterManager.TotalStages;
            if (_modeLabel != null) _modeLabel.text = "MODE: " + _mode.ToString().ToUpperInvariant();

            SetButtonColor(_soloBtn, _mode == GameManager.MatchMode.Solo);
            SetButtonColor(_duoBtn, _mode == GameManager.MatchMode.Duo);
            SetButtonColor(_squadBtn, _mode == GameManager.MatchMode.Squad);
        }

        static void SetButtonColor(Button btn, bool accent)
        {
            if (btn != null && btn.targetGraphic != null)
                btn.targetGraphic.color = accent ? UITheme.Accent : UITheme.PanelSoft;
        }
    }
}
