using UnityEngine;
using UnityEngine.SceneManagement;

public class ResultScreen : MonoBehaviour
{
    [SerializeField] private bool victory;

    private Vector2 deathLogScroll;

    private void OnGUI()
    {
        CombatSnapshot stats = CombatStats.LastRun;
        Matrix4x4 previous = MenuVisuals.BeginCanvas();
        MenuVisuals.DrawTitle();

        Color accent = victory ? MenuVisuals.Heal : MenuVisuals.Danger;
        MenuVisuals.Text(new Rect(150f, 185f, 500f, 56f),
            victory ? "VICTORY" : "DEFEAT", 45, accent, FontStyle.Bold);

        MenuVisuals.Panel(new Rect(120f, 250f, 560f, 273f), MenuVisuals.Gold);
        MenuVisuals.Text(new Rect(150f, 258f, 500f, 25f),
            "DUNGEON STATS", 16, MenuVisuals.Gold, FontStyle.Bold);

        DrawStat(145f, 292f, "HPS", stats.Hps.ToString("0.0"));
        DrawStat(315f, 292f, "HEALING DONE", stats.HealingDone.ToString());
        DrawStat(485f, 292f, "OVERHEAL", stats.Overheal.ToString());
        DrawStat(145f, 356f, "MANA SPENT", stats.ManaSpent.ToString());
        DrawStat(315f, 356f, "FIGHT TIME", FormatTime(stats.FightSeconds));
        DrawStat(485f, 356f, "DEATHS", stats.Deaths.ToString());

        MenuVisuals.Text(new Rect(154f, 424f, 490f, 19f),
            "DEATH LOG", 12, MenuVisuals.Gold, FontStyle.Bold, TextAnchor.MiddleLeft);
        float logHeight = Mathf.Max(60f, stats.DeathLog.Count * 22f);
        deathLogScroll = GUI.BeginScrollView(new Rect(154f, 447f, 492f, 62f), deathLogScroll,
            new Rect(0f, 0f, 470f, logHeight));
        if (stats.DeathLog.Count == 0)
            MenuVisuals.Text(new Rect(0f, 0f, 460f, 22f), "No deaths", 13,
                MenuVisuals.Muted, alignment: TextAnchor.MiddleLeft);
        else
            for (int i = 0; i < stats.DeathLog.Count; i++)
                MenuVisuals.Text(new Rect(0f, i * 22f, 460f, 22f), stats.DeathLog[i], 13,
                    MenuVisuals.Muted, alignment: TextAnchor.MiddleLeft);
        GUI.EndScrollView();

        bool retry = MenuVisuals.Action(new Rect(192f, 540f, 194f, 42f), "RETRY BOSS", accent);
        bool menu = MenuVisuals.Action(new Rect(414f, 540f, 194f, 42f), "MAIN MENU", MenuVisuals.Gold);
        MenuVisuals.EndCanvas(previous);

        if (retry)
        {
            Time.timeScale = 1f;
            RunSelection.RetryBoss();
        }
        else if (menu)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }

    private static void DrawStat(float x, float y, string label, string value)
    {
        MenuVisuals.Text(new Rect(x, y, 170f, 20f), label, 12,
            MenuVisuals.Muted, FontStyle.Bold);
        MenuVisuals.Text(new Rect(x, y + 20f, 170f, 34f), value, 23,
            MenuVisuals.Cream, FontStyle.Bold);
    }

    private static string FormatTime(float seconds)
    {
        int elapsed = Mathf.FloorToInt(seconds);
        return string.Format("{0:00}:{1:00}", elapsed / 60, elapsed % 60);
    }
}
