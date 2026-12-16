using UnityEngine;
using UnityEngine.SceneManagement;

public enum HealerChoice { Priest, Bard }

// What the player picked in the main menu, and the scene loads that move a dungeon run along.
public static class RunSelection
{
    // Every boss of every dungeon is fought here; DungeonArena dresses it for the dungeon.
    public const string GameScene = "Game";

    public static int Difficulty { get; private set; } = 1;
    public static int DungeonNumber { get; private set; } = 1;
    public static HealerChoice Healer { get; private set; } = HealerChoice.Priest;

    public static float BossSpeedMultiplier => Difficulty == 2 ? 1.25f : 1f;

    public static void StartDungeon(DungeonData dungeon, int dungeonNumber, HealerChoice healer, int difficulty)
    {
        if (dungeon == null || !dungeon.IsPlayable)
        {
            Debug.LogWarning("Dungeon " + dungeonNumber + " has no bosses set up.");
            return;
        }

        DungeonNumber = dungeonNumber;
        Healer = healer;
        Difficulty = difficulty == 2 ? 2 : 1;
        DungeonRun.Begin(dungeon);
        LoadGame();
    }

    // After a wipe: the same boss again, bosses already beaten stay beaten.
    public static void RetryBoss() => LoadGame();

    public static void ContinueToNextBoss()
    {
        DungeonRun.AdvanceToNextBoss();
        LoadGame();
    }

    public static void RestartDungeon()
    {
        DungeonRun.Begin(DungeonRun.Dungeon);
        LoadGame();
    }

    private static void LoadGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(GameScene);
    }
}
