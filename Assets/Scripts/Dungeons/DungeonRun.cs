using System.Collections.Generic;
using UnityEngine;

// Keeps track of the current dungeon run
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

    // domain reload is off, so reset this on play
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
