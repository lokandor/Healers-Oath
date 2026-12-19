using UnityEngine;

// Loads the game font from Resources
public static class GameFont
{
    private const string ResourcePath = "Fonts/BitcountGridDouble/BitcountGridDouble";
    private static Font font;

    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.Load<Font>(ResourcePath);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    // call this at the start of OnGUI
    public static void UseInGUI() => GUI.skin.font = Font;

    // same scale as the HUD canvas (1280x720), so OnGUI bars grow with the screen
    public static float GUIScale => Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
}
