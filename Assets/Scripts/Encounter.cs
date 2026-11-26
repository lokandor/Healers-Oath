using UnityEngine;

// Ends the fight with Victory or Defeat. The cast bar and result text are
// OnGUI placeholders until the HUD and Victory/Defeat screen cards.
public class Encounter : MonoBehaviour
{
    public enum Result { Fighting, Victory, Defeat }

    [SerializeField] private Vector2 castBarSize = new Vector2(320f, 26f);
    [SerializeField] private float castBarDistanceFromTop = 40f;
    [SerializeField] private Color castBarColor = new Color(1f, 0.6f, 0.1f);

    public Result Outcome { get; private set; }

    private Boss boss;
    private Health bossHealth;

    private void Start()
    {
        boss = FindAnyObjectByType<Boss>();
        if (boss == null)
        {
            Debug.LogError("Encounter needs a Boss in the scene.", this);
            enabled = false;
            return;
        }
        bossHealth = boss.GetComponent<Health>();
    }

    private void Update()
    {
        if (Outcome != Result.Fighting) return;

        if (bossHealth.CurrentHP <= 0) End(Result.Victory);
        else if (PartyMember.AliveMembers().Count == 0) End(Result.Defeat);
    }

    private void End(Result result)
    {
        Outcome = result;
        boss.enabled = false;
        foreach (DamagePattern attacker in FindObjectsByType<DamagePattern>())
            attacker.enabled = false;
    }

    private void OnGUI()
    {
        if (Outcome == Result.Fighting) DrawCastBar();
        else DrawResult();
    }

    private void DrawCastBar()
    {
        Rect bar = new Rect((Screen.width - castBarSize.x) / 2f, castBarDistanceFromTop, castBarSize.x, castBarSize.y);
        GUIStyle centered = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

        Rect title = new Rect(bar.x, bar.y - castBarSize.y, bar.width, castBarSize.y);
        GUI.Label(title, boss.DisplayName + " - " + boss.CurrentPhase.name, centered);

        if (!boss.IsCasting) return;

        Rect filled = new Rect(bar.x, bar.y, bar.width * boss.CastProgress, bar.height);
        DrawBox(bar, new Color(0f, 0f, 0f, 0.7f));
        DrawBox(filled, castBarColor);
        GUI.Label(bar, boss.CastName, centered);
    }

    private void DrawResult()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 64, alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = Outcome == Result.Victory ? Color.yellow : Color.red;
        GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), Outcome.ToString(), style);
    }

    private static void DrawBox(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
