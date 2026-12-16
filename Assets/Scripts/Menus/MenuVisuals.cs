using UnityEngine;

public static class MenuVisuals
{
    public static readonly Color Ink = new Color32(16, 20, 29, 255);
    public static readonly Color Stone = new Color32(36, 42, 52, 255);
    public static readonly Color StoneLight = new Color32(54, 62, 70, 255);
    public static readonly Color Cream = new Color32(238, 230, 207, 255);
    public static readonly Color Muted = new Color32(155, 164, 163, 255);
    public static readonly Color Gold = new Color32(205, 164, 94, 255);
    public static readonly Color Heal = new Color32(111, 218, 174, 255);
    public static readonly Color Danger = new Color32(207, 105, 99, 255);

    public static Matrix4x4 BeginCanvas()
    {
        Matrix4x4 previous = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 800f, Screen.height / 640f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 800f * scale) / 2f,
            (Screen.height - 640f * scale) / 2f, 0f), Quaternion.identity, Vector3.one * scale);

        DrawRect(new Rect(0f, 0f, 800f, 640f), Ink);
        for (int row = 0; row < 8; row++)
        {
            float offset = row % 2 == 0 ? 0f : -50f;
            for (int column = 0; column < 9; column++)
                DrawRect(new Rect(column * 100f + offset + 2f, row * 80f + 2f, 96f, 76f),
                    row % 2 == 0 ? new Color32(27, 34, 43, 255) : new Color32(30, 37, 46, 255));
        }
        DrawRect(new Rect(70f, 43f, 672f, 568f), new Color32(5, 8, 14, 255));
        DrawRect(new Rect(62f, 35f, 672f, 568f), Gold);
        DrawRect(new Rect(66f, 39f, 664f, 560f), Stone);
        DrawRect(new Rect(72f, 45f, 652f, 548f), new Color32(30, 36, 45, 255));
        return previous;
    }

    public static void EndCanvas(Matrix4x4 previous)
    {
        GUI.matrix = previous;
    }

    public static void DrawTitle()
    {
        Text(new Rect(116f, 70f, 568f, 58f), "HEALER'S OATH", 43, Cream, FontStyle.Bold);
        DrawRect(new Rect(180f, 165f, 440f, 2f), Gold);
    }

    public static void Text(Rect rect, string value, int size, Color color,
        FontStyle weight = FontStyle.Normal, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = alignment,
            fontSize = size,
            fontStyle = weight,
            wordWrap = true
        };
        style.normal.textColor = style.hover.textColor = color;
        GUI.Label(rect, value, style);
    }

    // A small label with a big value under it, as on the result screens.
    public static void Stat(float x, float y, string label, string value)
    {
        Text(new Rect(x, y, 170f, 20f), label, 12, Muted, FontStyle.Bold);
        Text(new Rect(x, y + 20f, 170f, 34f), value, 23, Cream, FontStyle.Bold);
    }

    public static string FormatTime(float seconds)
    {
        int elapsed = Mathf.FloorToInt(seconds);
        return string.Format("{0:00}:{1:00}", elapsed / 60, elapsed % 60);
    }

    public static void Section(Rect rect, string title)
    {
        Text(rect, title, 13, Gold, FontStyle.Bold, TextAnchor.MiddleLeft);
    }

    public static bool Button(Rect rect, string title, Color accent,
        bool selected = false, bool locked = false)
    {
        DrawRect(new Rect(rect.x + 4f, rect.y + 5f, rect.width, rect.height), Ink);
        DrawRect(rect, selected ? accent : StoneLight);
        DrawRect(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f),
            locked ? new Color32(39, 43, 48, 255) : new Color32(31, 39, 47, 255));
        bool clicked = !locked && GUI.Button(rect, GUIContent.none, GUIStyle.none);
        Text(new Rect(rect.x + 8f, rect.y, rect.width - 16f, rect.height), title, 18,
            locked ? Muted : Cream, FontStyle.Bold);
        if (locked) DrawLock(rect.x + rect.width - 20f, rect.y + 17f);
        return clicked;
    }

    public static bool Action(Rect rect, string label, Color accent)
    {
        DrawRect(new Rect(rect.x + 5f, rect.y + 5f, rect.width, rect.height), Ink);
        DrawRect(rect, accent);
        DrawRect(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f),
            new Color32(31, 39, 47, 255));
        bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        Text(rect, label, 19, Cream, FontStyle.Bold);
        return clicked;
    }

    public static bool Option(Rect rect, string label, Color accent, bool selected)
    {
        DrawRect(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), Ink);
        DrawRect(rect, selected ? accent : StoneLight);
        DrawRect(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f),
            new Color32(31, 39, 47, 255));
        bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        Text(rect, label, 15, selected ? Cream : Muted, FontStyle.Bold);
        return clicked;
    }

    public static void Panel(Rect rect, Color border)
    {
        DrawRect(new Rect(rect.x + 5f, rect.y + 5f, rect.width, rect.height), Ink);
        DrawRect(rect, border);
        DrawRect(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f),
            new Color32(25, 32, 41, 255));
    }

    private static void DrawLock(float x, float y)
    {
        DrawRect(new Rect(x - 5f, y - 6f, 10f, 8f), Muted);
        DrawRect(new Rect(x - 2f, y - 3f, 4f, 6f), Stone);
        DrawRect(new Rect(x - 7f, y + 1f, 14f, 10f), Muted);
    }

    private static void DrawRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
