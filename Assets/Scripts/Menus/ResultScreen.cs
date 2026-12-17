using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Victory shows the whole run; defeat shows the last fight.
public class ResultScreen : MonoBehaviour
{
    [SerializeField] private bool victory;
    [SerializeField] private Text resultTitle;
    [SerializeField] private Text subtitle;
    [SerializeField] private Text statsHeading;
    [SerializeField] private StatDisplay hps;
    [SerializeField] private StatDisplay healingDone;
    [SerializeField] private StatDisplay overheal;
    [SerializeField] private StatDisplay manaSpent;
    [SerializeField] private StatDisplay fightTime;
    [SerializeField] private Text fightTimeLabel;
    [SerializeField] private StatDisplay deaths;
    [SerializeField] private Text logHeading;
    [SerializeField] private Text logText;
    [SerializeField] private ScrollRect logScroll;
    [SerializeField] private Button retryButton;
    [SerializeField] private Text retryLabel;
    [SerializeField] private Button mainMenuButton;

    private bool ShowsDungeon => victory && DungeonRun.Cleared.Count > 0;

    private void Start()
    {
        retryButton.onClick.AddListener(Retry);
        mainMenuButton.onClick.AddListener(ExitToMainMenu);
        Refresh();
    }

    private void Refresh()
    {
        bool showsDungeon = ShowsDungeon;
        CombatSnapshot stats = showsDungeon ? DungeonRun.TotalStats() : CombatStats.LastRun;
        resultTitle.text = victory ? "VICTORY" : "DEFEAT";
        resultTitle.color = victory ? MenuVisuals.Heal : MenuVisuals.Danger;
        subtitle.text = Subtitle();
        statsHeading.text = showsDungeon ? "DUNGEON STATS" : "FIGHT STATS";
        hps.Set(stats.Hps.ToString("0.0"));
        healingDone.Set(stats.HealingDone.ToString());
        overheal.Set(stats.Overheal.ToString());
        manaSpent.Set(stats.ManaSpent.ToString());
        fightTimeLabel.text = showsDungeon ? "TOTAL TIME" : "FIGHT TIME";
        fightTime.Set(MenuVisuals.FormatTime(stats.FightSeconds));
        deaths.Set(stats.Deaths.ToString());

        logHeading.text = showsDungeon ? "BOSSES" : "DEATH LOG";
        IReadOnlyList<string> rows = showsDungeon ? BossRows() : stats.DeathLog;
        if (rows.Count == 0) logText.text = showsDungeon ? "No bosses" : "No deaths";
        else
        {
            var text = new StringBuilder();
            for (int i = 0; i < rows.Count; i++)
            {
                if (i > 0) text.Append('\n');
                text.Append(rows[i]);
            }
            logText.text = text.ToString();
        }
        Canvas.ForceUpdateCanvases();
        RectTransform content = logScroll.content;
        content.sizeDelta = new Vector2(content.sizeDelta.x,
            Mathf.Max(logScroll.viewport.rect.height, logText.preferredHeight));
        logScroll.verticalNormalizedPosition = 1f;
        retryLabel.text = showsDungeon ? "PLAY AGAIN" : "RETRY BOSS";
        Transform border = retryButton.transform.Find("Border");
        if (border != null)
            border.GetComponent<Image>().color = victory ? MenuVisuals.Heal : MenuVisuals.Danger;
    }

    private void Retry()
    {
        if (ShowsDungeon) RunSelection.RestartDungeon();
        else RunSelection.RetryBoss();
    }

    private static void ExitToMainMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene("MainMenu");
    }

    private static string Subtitle()
    {
        if (!DungeonRun.IsActive) return "";
        string dungeon = DungeonRun.Dungeon.displayName;
        BossData boss = DungeonRun.CurrentBoss;
        return DungeonRun.OnLastBoss && DungeonRun.Cleared.Count == DungeonRun.BossCount
            ? dungeon + " cleared"
            : dungeon + "  ·  boss " + (DungeonRun.BossIndex + 1) + " / " + DungeonRun.BossCount
                + (boss != null ? ": " + boss.displayName : "");
    }

    private static List<string> BossRows()
    {
        var rows = new List<string>();
        for (int i = 0; i < DungeonRun.Cleared.Count; i++)
        {
            DungeonRun.ClearedBoss boss = DungeonRun.Cleared[i];
            rows.Add(string.Format("{0}. {1}    {2}    {3} {4}", i + 1, boss.Name,
                MenuVisuals.FormatTime(boss.Stats.FightSeconds), boss.Stats.Deaths,
                boss.Stats.Deaths == 1 ? "death" : "deaths"));
        }
        return rows;
    }
}
