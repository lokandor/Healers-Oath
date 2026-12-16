using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Victory: the whole dungeon run, boss by boss. Defeat: the fight that was lost.
public class ResultScreen : MonoBehaviour
{
    [SerializeField] private bool victory;

    private Vector2 listScroll;

    private bool ShowsDungeon => victory && DungeonRun.Cleared.Count > 0;

    private void OnGUI()
    {
        GameFont.UseInGUI();
        CombatSnapshot stats = ShowsDungeon ? DungeonRun.TotalStats() : CombatStats.LastRun;
        Matrix4x4 previous = MenuVisuals.BeginCanvas();
        MenuVisuals.DrawTitle();

        Color accent = victory ? MenuVisuals.Heal : MenuVisuals.Danger;
        MenuVisuals.Text(new Rect(150f, 178f, 500f, 52f),
            victory ? "VICTORY" : "DEFEAT", 45, accent, FontStyle.Bold);
        MenuVisuals.Text(new Rect(150f, 226f, 500f, 20f), Subtitle(), 13, MenuVisuals.Muted);

        MenuVisuals.Panel(new Rect(120f, 250f, 560f, 273f), MenuVisuals.Gold);
        MenuVisuals.Text(new Rect(150f, 258f, 500f, 25f),
            ShowsDungeon ? "DUNGEON STATS" : "FIGHT STATS", 16, MenuVisuals.Gold, FontStyle.Bold);

        MenuVisuals.Stat(145f, 292f, "HPS", stats.Hps.ToString("0.0"));
        MenuVisuals.Stat(315f, 292f, "HEALING DONE", stats.HealingDone.ToString());
        MenuVisuals.Stat(485f, 292f, "OVERHEAL", stats.Overheal.ToString());
        MenuVisuals.Stat(145f, 356f, "MANA SPENT", stats.ManaSpent.ToString());
        MenuVisuals.Stat(315f, 356f, ShowsDungeon ? "TOTAL TIME" : "FIGHT TIME",
            MenuVisuals.FormatTime(stats.FightSeconds));
        MenuVisuals.Stat(485f, 356f, "DEATHS", stats.Deaths.ToString());

        if (ShowsDungeon) DrawList("BOSSES", BossRows(), "No bosses");
        else DrawList("DEATH LOG", stats.DeathLog, "No deaths");

        bool again = MenuVisuals.Action(new Rect(192f, 540f, 194f, 42f),
            ShowsDungeon ? "PLAY AGAIN" : "RETRY BOSS", accent);
        bool menu = MenuVisuals.Action(new Rect(414f, 540f, 194f, 42f), "MAIN MENU", MenuVisuals.Gold);
        MenuVisuals.EndCanvas(previous);

        if (again)
        {
            if (ShowsDungeon) RunSelection.RestartDungeon();
            else RunSelection.RetryBoss();
        }
        else if (menu)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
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

    private void DrawList(string title, IReadOnlyList<string> rows, string emptyText)
    {
        MenuVisuals.Text(new Rect(154f, 424f, 490f, 19f),
            title, 12, MenuVisuals.Gold, FontStyle.Bold, TextAnchor.MiddleLeft);
        float listHeight = Mathf.Max(60f, rows.Count * 22f);
        listScroll = GUI.BeginScrollView(new Rect(154f, 447f, 492f, 62f), listScroll,
            new Rect(0f, 0f, 470f, listHeight));
        if (rows.Count == 0)
            MenuVisuals.Text(new Rect(0f, 0f, 460f, 22f), emptyText, 13,
                MenuVisuals.Muted, alignment: TextAnchor.MiddleLeft);
        else
            for (int i = 0; i < rows.Count; i++)
                MenuVisuals.Text(new Rect(0f, i * 22f, 460f, 22f), rows[i], 13,
                    MenuVisuals.Muted, alignment: TextAnchor.MiddleLeft);
        GUI.EndScrollView();
    }
}
