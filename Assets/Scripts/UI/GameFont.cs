using UnityEngine;

// The game's one UI font. It lives in Resources so OnGUI code and code-built
// uGUI text can reach it without an Inspector reference in every scene.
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

    // Call at the top of OnGUI. Every label style copies GUI.skin, so this one line covers them.
    public static void UseInGUI() => GUI.skin.font = Font;
}
