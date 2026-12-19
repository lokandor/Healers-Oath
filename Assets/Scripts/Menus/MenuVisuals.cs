using UnityEngine;

// Menu colors
public static class MenuVisuals
{
    public static readonly Color StoneLight = new Color32(54, 62, 70, 255);
    public static readonly Color Cream = new Color32(238, 230, 207, 255);
    public static readonly Color Muted = new Color32(155, 164, 163, 255);
    public static readonly Color Gold = new Color32(205, 164, 94, 255);
    public static readonly Color Heal = new Color32(111, 218, 174, 255);
    public static readonly Color Danger = new Color32(207, 105, 99, 255);

    public static string FormatTime(float seconds)
    {
        int elapsed = Mathf.FloorToInt(seconds);
        return string.Format("{0:00}:{1:00}", elapsed / 60, elapsed % 60);
    }
}
