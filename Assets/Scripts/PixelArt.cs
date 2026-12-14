using UnityEngine;

// Tiny point-filtered textures for the Bard's note highway, built in code.
public static class PixelArt
{
    public const int ArrowSize = 9;

    // An arrow pointing up. X outline, O light fill, o shaded fill.
    private static readonly string[] Arrow =
    {
        "....X....",
        "...XOX...",
        "..XOOOX..",
        ".XOOOOOX.",
        "XOOOOOOOX",
        "XXXOooXXX",
        "..XoooX..",
        "..XoooX..",
        "..XXXXX.."
    };

    private static Texture2D[] notes;
    private static Texture2D[] receptors;

    // Lanes are left, down, up, right.
    public static Texture2D Note(int lane) => (notes ??= BuildAll(false))[lane];
    public static Texture2D Receptor(int lane) => (receptors ??= BuildAll(true))[lane];

    public static void Box(Rect rect, Color color) => GuiDraw.Box(rect, color);

    // A filled box with a one-pixel border and cut corners.
    public static void Panel(Rect rect, int scale, Color fill, Color border)
    {
        Box(new Rect(rect.x + scale, rect.y + scale, rect.width - 2 * scale, rect.height - 2 * scale), fill);
        Box(new Rect(rect.x + scale, rect.y, rect.width - 2 * scale, scale), border);
        Box(new Rect(rect.x + scale, rect.yMax - scale, rect.width - 2 * scale, scale), border);
        Box(new Rect(rect.x, rect.y + scale, scale, rect.height - 2 * scale), border);
        Box(new Rect(rect.xMax - scale, rect.y + scale, scale, rect.height - 2 * scale), border);
    }

    private static Texture2D[] BuildAll(bool hollow)
    {
        var textures = new Texture2D[4];
        for (int lane = 0; lane < textures.Length; lane++) textures[lane] = Build(lane, hollow);
        return textures;
    }

    private static Texture2D Build(int lane, bool hollow)
    {
        var texture = new Texture2D(ArrowSize, ArrowSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        int last = ArrowSize - 1;
        for (int y = 0; y < ArrowSize; y++)
        {
            for (int x = 0; x < ArrowSize; x++)
            {
                int row = last - y;
                int patternRow = lane == 0 ? x : lane == 1 ? last - row : lane == 2 ? row : last - x;
                int patternColumn = lane == 0 || lane == 3 ? row : x;
                texture.SetPixel(x, y, PixelColor(Arrow[patternRow][patternColumn], hollow));
            }
        }
        texture.Apply();
        return texture;
    }

    private static Color PixelColor(char pixel, bool hollow)
    {
        if (pixel == 'X') return hollow ? new Color(0.85f, 0.82f, 0.72f) : new Color(0.08f, 0.06f, 0.1f);
        if (pixel == 'O') return hollow ? new Color(0f, 0f, 0f, 0.35f) : Color.white;
        if (pixel == 'o') return hollow ? new Color(0f, 0f, 0f, 0.35f) : new Color(0.7f, 0.7f, 0.7f);
        return Color.clear;
    }
}
