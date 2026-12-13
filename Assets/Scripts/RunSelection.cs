using UnityEngine;
using UnityEngine.SceneManagement;

public enum HealerChoice { Priest, Bard }

public static class RunSelection
{
    public static int Difficulty { get; private set; } = 1;
    public static int DungeonNumber { get; private set; } = 1;
    public static HealerChoice Healer { get; private set; } = HealerChoice.Priest;
    public static string DungeonSceneName { get; private set; } = "Game";

    public static float BossSpeedMultiplier => Difficulty == 2 ? 1.25f : 1f;

    public static void StartDungeon(string sceneName, int dungeonNumber, HealerChoice healer, int difficulty)
    {
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning("Dungeon scene is not available in Build Settings: " + sceneName);
            return;
        }

        DungeonNumber = dungeonNumber;
        Healer = healer;
        Difficulty = difficulty == 2 ? 2 : 1;
        DungeonSceneName = sceneName;
        SceneManager.LoadScene(sceneName);
    }

    public static void RetryBoss()
    {
        if (Application.CanStreamedLevelBeLoaded(DungeonSceneName))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(DungeonSceneName);
        }
    }
}
