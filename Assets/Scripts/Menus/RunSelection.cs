using UnityEngine;
using UnityEngine.SceneManagement;

public enum HealerChoice { Priest, Bard }

// What the player picked in the menu
public static class RunSelection
{
    public const string GameScene = "Game";

    public static int Difficulty { get; private set; } = 1;
    public static int DungeonNumber { get; private set; } = 1;
    public static HealerChoice Healer { get; private set; } = HealerChoice.Priest;

    // one value per difficulty: Normal, Heroic, Mythic
    private static readonly float[] bossSpeed = { 1f, 1.1f, 1.25f };
    private static readonly float[] partyReaction = { 1f, 2f, 3.5f };
    private static readonly float[] partyMistakes = { 0f, 0.15f, 0.4f };
    private static readonly float[] partyDamage = { 1f, 0.9f, 0.75f };

    public static float BossSpeedMultiplier => bossSpeed[Difficulty - 1];
    public static float PartyReactionMultiplier => partyReaction[Difficulty - 1];
    public static float PartyMistakeBonus => partyMistakes[Difficulty - 1];
    public static float PartyDamageMultiplier => partyDamage[Difficulty - 1];

    public static void StartDungeon(DungeonData dungeon, int dungeonNumber, HealerChoice healer, int difficulty)
    {
        if (dungeon == null || !dungeon.IsPlayable)
        {
            Debug.LogWarning("Dungeon " + dungeonNumber + " has no bosses set up.");
            return;
        }

        DungeonNumber = dungeonNumber;
        Healer = healer;
        Difficulty = Mathf.Clamp(difficulty, 1, bossSpeed.Length);
        DungeonRun.Begin(dungeon);
        LoadGame();
    }

    // retry the same boss after a wipe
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
