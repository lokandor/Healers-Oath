using UnityEngine;

// Placeholder cast bar drawn with OnGUI until the HUD card adds the real one.
public class BossCastBar : MonoBehaviour
{
    [SerializeField] private Vector2 size = new Vector2(320f, 26f);
    [SerializeField] private float distanceFromTop = 40f;
    [SerializeField] private Color fillColor = new Color(1f, 0.6f, 0.1f);

    private Boss boss;

    private void Start()
    {
        boss = FindAnyObjectByType<Boss>();
    }

    private void OnGUI()
    {
        if (boss == null || !boss.IsFighting) return;

        Rect bar = new Rect((Screen.width - size.x) / 2f, distanceFromTop, size.x, size.y);
        GUIStyle centered = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

        Rect title = new Rect(bar.x, bar.y - size.y, bar.width, size.y);
        GUI.Label(title, boss.DisplayName + " - " + boss.CurrentPhase.name, centered);

        if (!boss.IsCasting) return;

        Rect filled = new Rect(bar.x, bar.y, bar.width * boss.CastProgress, bar.height);
        DrawBox(bar, new Color(0f, 0f, 0f, 0.7f));
        DrawBox(filled, fillColor);
        GUI.Label(bar, boss.CastName, centered);
    }

    private static void DrawBox(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
