using System.Collections.Generic;
using UnityEngine;

public enum SongScaling
{
    PerPhrase = 1,
    PerNote = 2,
    Threshold = 3,
    Endless = 4
}

public enum SongLane { Left, Down, Up, Right }

// A Bard spell played as a note phrase instead of a cast bar.
[CreateAssetMenu(menuName = "Healer's Oath/Song Spell")]
public class SongSpell : Spell
{
    [Header("Song")]
    [SerializeField] private SongScaling songScaling = SongScaling.PerPhrase;
    [SerializeField, Min(30f)] private float songTempo = 120f;
    [SerializeField, Range(0f, 1f), Tooltip("Accuracy needed when scaling is Threshold.")]
    private float songThreshold = 0.75f;
    [SerializeField, Tooltip("One note per beat. Endless songs repeat it.")]
    private SongLane[] songPattern = { SongLane.Left, SongLane.Right };

    public SongScaling Scaling => songScaling;
    public float Tempo => Mathf.Max(30f, songTempo);
    public float Threshold => Mathf.Clamp01(songThreshold);
    public IReadOnlyList<SongLane> Pattern => songPattern;
    public int NoteCount => Mathf.Max(1, songPattern.Length);
    public int LaneAt(int index) => songPattern.Length > 0 ? (int)songPattern[index % songPattern.Length] : 0;
}
