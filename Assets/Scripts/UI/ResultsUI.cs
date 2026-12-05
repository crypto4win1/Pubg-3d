using UnityEngine;
using UnityEngine.UI;
using IronFront.Core;
using IronFront.SaveSystem;
using IronFront.Missions;

namespace IronFront.UI
{
    /// <summary>
    /// Win/lose results: placement, kills, XP earned, stage progress and the
    /// buttons to play again or return to the menu. Awards XP and completes
    /// the selected stage when its objective is met.
    /// </summary>
    public class ResultsUI : MonoBehaviour
    {
        GameObject _panel;
        Text _title, _stats;

        void Start()
        {
            var root = UIRoot.Instance != null ? UIRoot.Instance.Canvas.transform : transform;
            bool wasActive = UIFactory.BeginBuild(root);
            Build(root);
            UIFactory.EndBuild(root, wasActive);
            EventBus.Subscribe<MatchEndEvent>(OnMatchEnd);
        }

        void OnDestroy() => EventBus.Unsubscribe<MatchEndEvent>(OnMatchEnd);

        void Build(Transform root)
        {
            var panel = UIFactory.Panel(root, "ResultsPanel", new Color(0.03f, 0.04f, 0.05f, 0.95f));
            UIFactory.Fill(panel.rectTransform);
            _panel = panel.gameObject;

            _title = UIFactory.Label(panel.transform, "Title", "WINNER", 100, UITheme.Accent);
            UIFactory.Anchor(_title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(1400f, 130f));

            _stats = UIFactory.Label(panel.transform, "Stats", "", 40, UITheme.Text);
            UIFactory.Anchor(_stats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1000f, 260f));

            var again = UIFactory.Button(panel.transform, "Again", "PLAY AGAIN", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -160f), new Vector2(480f, 90f), UITheme.Accent, 34);
            again.onClick.AddListener(() =>
            {
                Time.timeScale = 1f;
                _panel.SetActive(false);
                GameManager.Instance?.StartMatch();
            });

            var menu = UIFactory.Button(panel.transform, "Menu", "MAIN MENU", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -270f), new Vector2(480f, 90f), UITheme.PanelSoft, 34);
            menu.onClick.AddListener(() =>
            {
                Time.timeScale = 1f;
                _panel.SetActive(false);
                GameManager.Instance?.QuitToMenu();
            });

            _panel.SetActive(false);
        }

        void OnMatchEnd(MatchEndEvent e)
        {
            Time.timeScale = 0f;
            _panel.SetActive(true);
            _title.text = e.PlayerWon ? "WINNER WINNER!" : "ELIMINATED";
            _title.color = e.PlayerWon ? UITheme.Accent : UITheme.Danger;

            int xp = e.PlayerWon ? 150 : 40 + e.Kills * 10;
            string stageLine = "";

            // Stage objective check (offline chapter progression).
            var gm = GameManager.Instance;
            var chapters = Missions.ChapterManager.Instance;
            if (chapters != null && gm != null)
            {
                int stage = Mathf.Clamp(gm.selectedStageIndex, 0, Missions.ChapterManager.TotalStages - 1);
                bool met = chapters.CheckObjective(stage, e.Kills, e.Placement, 0, e.PlayerWon || e.Placement <= 1);
                if (met && !chapters.IsCompleted(stage))
                {
                    chapters.CompleteStage(stage);
                    xp += 0;
                    stageLine = "\n\nSTAGE " + (stage + 1) + " COMPLETE  —  " + chapters.Stages[stage].xpReward + " XP";
                }
                else if (met) stageLine = "\n\nSTAGE " + (stage + 1) + " already completed";
                else
                {
                    var obj = chapters.Stages[stage];
                    stageLine = "\n\nSTAGE " + (stage + 1) + " goal: " + obj.objective + " " + obj.targetValue;
                }
            }

            _stats.text =
                "PLACEMENT  #" + e.Placement + " / 50\n" +
                "KILLS  " + e.Kills + "\n" +
                "XP EARNED  +" + xp + stageLine;

            SaveSystem.SaveSystem.AddXp(xp);
            SaveSystem.SaveSystem.AddStat("matches", 1);
            SaveSystem.SaveSystem.AddStat("kills", e.Kills);
            if (e.PlayerWon) SaveSystem.SaveSystem.AddStat("wins", 1);
            SaveSystem.SaveSystem.Save();
        }
    }
}
