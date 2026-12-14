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
