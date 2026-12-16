using System.Collections.Generic;
using UnityEngine;

// One dungeon: its bosses in order and how its arena looks.
[CreateAssetMenu(menuName = "Healer's Oath/Dungeon Data")]
public class DungeonData : ScriptableObject
{
    public string displayName = "Dungeon";
    [Tooltip("Fought in this order. The dungeon is cleared when the last one dies.")]
    public List<BossData> bosses = new List<BossData>();

    [Header("Look")]
    [Tooltip("Camera background behind the arena.")]
    public Color backgroundColor = new Color(0.08f, 0.08f, 0.1f);
    [Tooltip("Tints the placeholder ground until the dungeon has its own arena art.")]
    public Color groundTint = Color.white;
    [Tooltip("Optional. Arena art (tilemap, props) placed in the Game scene; it replaces the placeholder ground.")]
    public GameObject arenaPrefab;

    public bool IsPlayable => bosses.Count > 0 && !bosses.Contains(null);
}
