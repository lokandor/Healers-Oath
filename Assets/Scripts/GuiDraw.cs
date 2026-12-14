using UnityEngine;

public static class GuiDraw
{
    private static GUIStyle label;

    public static void Box(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    // A filled box with a border of the given thickness and cut corners.
    public static void Panel(Rect rect, int border, Color fill, Color edge)
    {
        Box(new Rect(rect.x + border, rect.y + border, rect.width - 2 * border, rect.height - 2 * border), fill);
        Box(new Rect(rect.x + border, rect.y, rect.width - 2 * border, border), edge);
        Box(new Rect(rect.x + border, rect.yMax - border, rect.width - 2 * border, border), edge);
        Box(new Rect(rect.x, rect.y + border, border, rect.height - 2 * border), edge);
        Box(new Rect(rect.xMax - border, rect.y + border, border, rect.height - 2 * border), edge);
    }

    public static void Label(Rect rect, string text, int size, Color color,
        TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        if (label == null)
            label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
        label.fontSize = size;
        label.alignment = alignment;
        label.normal.textColor = color;
        GUI.Label(rect, text, label);
    }
}
