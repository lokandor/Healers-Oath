using UnityEngine;

public static class CreditsPage
{
    private static readonly (string section, string[] lines)[] Entries =
    {
        ("TEAM", new[] { "Marek Lešňovský  ·  Serhii Kuklych  ·  Martin Chreno" }),
        ("SPELL ICONS", new[] { "\"250 Magical Pixel-art Icons\" by Batareya" }),
        ("BARD INSTRUMENTS", new[] { "\"The Musical\" by bitsmall  ·  CC BY 4.0" }),
        ("STATUS ICONS", new[] { "\"Free RPG Icons Pack\"" }),
        ("BARD SOUNDS", new[] { "Versilian Community Sample Library  ·  CC0" }),
        ("BOSS SPRITES", new[]
        {
            "\"Dungeon Rat\" by Originum  ·  originum.itch.io",
            "\"Plague Doctor\" + VFX by elie automata",
        }),
        ("FONT", new[] { "\"Bitcount Grid Double\" by Petr van Blokland  ·  OFL" }),
    };

    // Returns true when Back is pressed.
    public static bool Draw()
    {
        MenuVisuals.DrawTitle();
        MenuVisuals.Section(new Rect(130f, 182f, 540f, 22f), "CREDITS");

        float y = 214f;
        foreach (var (section, lines) in Entries)
        {
            MenuVisuals.Text(new Rect(130f, y, 540f, 18f), section, 12, MenuVisuals.Gold,
                FontStyle.Bold, TextAnchor.MiddleLeft);
            y += 18f;
            foreach (string line in lines)
            {
                MenuVisuals.Text(new Rect(146f, y, 524f, 20f), line, 15, MenuVisuals.Cream,
                    alignment: TextAnchor.MiddleLeft);
                y += 20f;
            }
            y += 3f;
        }

        return MenuVisuals.Action(new Rect(238f, 535f, 324f, 43f), "BACK", MenuVisuals.Gold);
    }
}
