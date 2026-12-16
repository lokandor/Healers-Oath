using System.Collections.Generic;
using UnityEngine;

// The dungeon being played: which boss is next and how the beaten ones went.
// Each boss is its own load of the Game scene, so everything else resets between bosses.
public static class DungeonRun
{
    public readonly struct ClearedBoss
    {
        public string Name { get; }
        public CombatSnapshot Stats { get; }

        public ClearedBoss(string name, CombatSnapshot stats)
        {
            Name = name;
            Stats = stats;
        }
    }

    private static readonly List<ClearedBoss> cleared = new List<ClearedBoss>();

    public static DungeonData Dungeon { get; private set; }
    public static int BossIndex { get; private set; }

    public static bool IsActive => Dungeon != null;
    public static int BossCount => IsActive ? Dungeon.bosses.Count : 1;
    public static bool OnLastBoss => !IsActive || BossIndex >= Dungeon.bosses.Count - 1;
    public static BossData CurrentBoss => IsActive && BossIndex < Dungeon.bosses.Count ? Dungeon.bosses[BossIndex] : null;
    public static IReadOnlyList<ClearedBoss> Cleared => cleared;

    // Domain reload is off in this project, so statics survive between play sessions.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() => Begin(null);

    public static void Begin(DungeonData dungeon)
    {
        Dungeon = dungeon;
        BossIndex = 0;
        cleared.Clear();
    }

    public static void RecordBossDefeated(string bossName, CombatSnapshot stats)
    {
        if (IsActive) cleared.Add(new ClearedBoss(bossName, stats));
    }

    public static void AdvanceToNextBoss()
    {
        if (!OnLastBoss) BossIndex++;
    }

    public static CombatSnapshot TotalStats()
    {
        var stats = new List<CombatSnapshot>();
        foreach (ClearedBoss boss in cleared) stats.Add(boss.Stats);
        return CombatSnapshot.Sum(stats);
    }
}
