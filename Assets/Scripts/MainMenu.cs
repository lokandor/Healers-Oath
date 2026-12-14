using UnityEngine;

public class MainMenu : MonoBehaviour
{
    [SerializeField, Tooltip("Enable when Bard gameplay is ready to use RunSelection.Healer.")]
    private bool bardUnlocked;
    [SerializeField, Tooltip("Scene name for Dungeon 2. Add it to Build Settings to unlock.")]
    private string dungeonTwoScene;
    [SerializeField, Tooltip("Scene name for Dungeon 3. Add it to Build Settings to unlock.")]
    private string dungeonThreeScene;

    private HealerChoice healer = HealerChoice.Priest;
    private int dungeon = 1;
    private int difficulty = 1;

    private void OnGUI()
    {
        bool dungeonTwoReady = HasDungeonScene(dungeonTwoScene);
        bool dungeonThreeReady = HasDungeonScene(dungeonThreeScene);
        if (!bardUnlocked) healer = HealerChoice.Priest;
        if ((dungeon == 2 && !dungeonTwoReady) || (dungeon == 3 && !dungeonThreeReady))
            dungeon = 1;

        Matrix4x4 previous = MenuVisuals.BeginCanvas();
        MenuVisuals.DrawTitle();

        MenuVisuals.Section(new Rect(130f, 190f, 540f, 22f), "HEALER");
        if (MenuVisuals.Button(new Rect(130f, 219f, 250f, 64f), "PRIEST",
                MenuVisuals.Heal, selected: healer == HealerChoice.Priest))
            healer = HealerChoice.Priest;
        if (MenuVisuals.Button(new Rect(420f, 219f, 250f, 64f), "BARD",
                MenuVisuals.Gold, selected: healer == HealerChoice.Bard, locked: !bardUnlocked))
            healer = HealerChoice.Bard;

        MenuVisuals.Section(new Rect(130f, 303f, 540f, 22f), "DUNGEON");
        if (MenuVisuals.Button(new Rect(130f, 333f, 165f, 76f), "1",
                MenuVisuals.Heal, selected: dungeon == 1))
            dungeon = 1;
        if (MenuVisuals.Button(new Rect(318f, 333f, 165f, 76f), "2",
                MenuVisuals.Gold, selected: dungeon == 2, locked: !dungeonTwoReady))
            dungeon = 2;
        if (MenuVisuals.Button(new Rect(506f, 333f, 165f, 76f), "3",
                MenuVisuals.Danger, selected: dungeon == 3, locked: !dungeonThreeReady))
            dungeon = 3;

        MenuVisuals.Section(new Rect(130f, 431f, 540f, 22f), "DIFFICULTY");
        if (MenuVisuals.Option(new Rect(229f, 461f, 162f, 48f), "INITIATE",
                MenuVisuals.Heal, difficulty == 1))
            difficulty = 1;
        if (MenuVisuals.Option(new Rect(409f, 461f, 162f, 48f), "VETERAN",
                MenuVisuals.Danger, difficulty == 2))
            difficulty = 2;
        MenuVisuals.Text(new Rect(208f, 507f, 384f, 22f),
            difficulty == 1 ? "Standard pace" : "Boss abilities 25% faster",
            12, MenuVisuals.Muted);

        bool start = MenuVisuals.Action(new Rect(238f, 535f, 324f, 43f),
            "ENTER", MenuVisuals.Heal);
        bool exit = MenuVisuals.Option(new Rect(588f, 541f, 92f, 33f),
            "EXIT", MenuVisuals.Gold, false);
        MenuVisuals.EndCanvas(previous);

        if (start) RunSelection.StartDungeon(SelectedScene(), dungeon, healer, difficulty);
        else if (exit) ExitGame();
    }

    private static bool HasDungeonScene(string sceneName)
    {
        return !string.IsNullOrWhiteSpace(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
    }

    private string SelectedScene()
    {
        if (dungeon == 2) return dungeonTwoScene;
        if (dungeon == 3) return dungeonThreeScene;
        return "Game";
    }

    private static void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
