using System.Collections.Generic;
using UnityEngine;

// A dungeon and its bosses
[CreateAssetMenu(menuName = "Healer's Oath/Dungeon Data")]
public class DungeonData : ScriptableObject
{
    public string displayName = "Dungeon";
    [Tooltip("Fought in this order. The dungeon is cleared when the last one dies.")]
    public List<BossData> bosses = new List<BossData>();

    [Header("Look")]
    [Tooltip("Camera background behind the arena.")]
    public Color backgroundColor = new Color(0.08f, 0.08f, 0.1f);
    [Tooltip("The arena: ground tilemap, props and the walls that keep the party in.")]
    public GameObject arenaPrefab;

    [Header("Music")]
    [Tooltip("Loop played during this dungeon and its result screen.")]
    public AudioClip music;

    public bool IsPlayable => bosses.Count > 0 && !bosses.Contains(null);
}
