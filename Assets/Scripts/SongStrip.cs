using UnityEngine;

// The Bard's note lanes, drawn above the spell bar.
[RequireComponent(typeof(SongCast))]
public class SongStrip : MonoBehaviour
{
    [SerializeField] private float width = 460f;
    [SerializeField] private float laneHeight = 18f;
    [SerializeField] private float gapAboveSpellBar = 8f;
    [SerializeField] private float pixelsPerBeat = 72f;
    [SerializeField] private float tempoMeterMax = 240f;

    private static readonly Color[] LaneColors =
    {
        new Color(0.95f, 0.45f, 0.45f), new Color(0.45f, 0.75f, 1f),
        new Color(0.55f, 0.95f, 0.55f), new Color(1f, 0.85f, 0.4f)
    };

    private readonly Vector3[] corners = new Vector3[4];
    private SongCast song;
    private SpellSlotUI[] slots;

    public float Height => laneHeight * SongLanes.Count + 26f;

    private void Awake() => song = GetComponent<SongCast>();

    private void Start() => slots = FindObjectsByType<SpellSlotUI>(FindObjectsInactive.Exclude);

    private float SpellBarTop()
    {
        float top = 0f;
        foreach (SpellSlotUI slot in slots)
        {
            if (slot == null) continue;
            ((RectTransform)slot.transform).GetWorldCorners(corners);
            top = Mathf.Max(top, corners[1].y);
        }
        return top > 0f ? Screen.height - top : Screen.height - 80f;
    }

    private void OnGUI()
    {
        float height = laneHeight * SongLanes.Count;
        Rect area = new Rect(Screen.width / 2f - width / 2f, SpellBarTop() - gapAboveSpellBar - height, width, height);
        float alpha = song.Active ? 1f : 0.45f;
        GuiDraw.Box(area, new Color(0f, 0f, 0f, 0.7f * alpha));

        float keyWidth = 34f;
        float hitX = area.x + keyWidth + 16f;
        for (int lane = 0; lane < SongLanes.Count; lane++)
        {
            Rect row = new Rect(area.x, area.y + lane * laneHeight, area.width, laneHeight);
            Color color = LaneColors[lane];
            GuiDraw.Box(new Rect(row.x + keyWidth, row.yMax - 1f, row.width - keyWidth, 1f), new Color(1f, 1f, 1f, 0.12f));
            GuiDraw.Box(new Rect(row.x + 2f, row.y + 2f, keyWidth - 4f, laneHeight - 4f), color * new Color(0.55f, 0.55f, 0.55f, alpha));
            GuiDraw.Label(new Rect(row.x, row.y, keyWidth, laneHeight), song.Lanes.Label(lane) ?? "?", 13,
                new Color(1f, 1f, 1f, alpha));
        }
        GuiDraw.Box(new Rect(hitX - 1f, area.y, 2f, area.height), new Color(1f, 1f, 1f, 0.8f * alpha));

        if (song.Active) DrawNotes(area, keyWidth, hitX);
        DrawStatus(area);
    }

    private void DrawNotes(Rect area, float keyWidth, float hitX)
    {
        foreach (SongNote note in song.Notes)
        {
            if (note.Result == NoteJudgement.Perfect || note.Result == NoteJudgement.Good) continue;
            float x = hitX + (float)(note.Beat - song.Beat) * pixelsPerBeat;
            if (x < area.x + keyWidth + 6f || x > area.xMax - 6f) continue;
            Color color = note.Result == NoteJudgement.Miss ? new Color(0.4f, 0.1f, 0.1f) : LaneColors[note.Lane];
            float size = laneHeight - 6f;
            GuiDraw.Box(new Rect(x - size / 2f, area.y + note.Lane * laneHeight + 3f, size, size), color);
        }
    }

    private void DrawStatus(Rect area)
    {
        Rect header = new Rect(area.x, area.y - 24f, area.width, 22f);
        float now = Time.unscaledTime;
        if (song.Active)
            GuiDraw.Label(header, song.Spell.DisplayName + (song.Empowered ? "  (Crescendo)" : ""), 14,
                Color.white, TextAnchor.MiddleLeft);
        else if (now - song.SummaryAt < 1.5f)
            GuiDraw.Label(header, song.Summary, 14, Color.white, TextAnchor.MiddleLeft);
        else if (song.CrescendoReady)
            GuiDraw.Label(header, "Crescendo ready", 14, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleLeft);

        if (song.Active && now - song.LastJudgementAt < 0.5f && song.LastJudgement != NoteJudgement.None)
            GuiDraw.Label(header, song.LastJudgement.ToString().ToUpperInvariant(), 16,
                JudgementColor(song.LastJudgement));

        if (!song.Active) return;
        string counter = song.Endless
            ? "Notes " + song.Hits + "   Misses " + song.Misses + "/" + song.MaxMisses
            : "Streak " + song.PerfectStreak;
        GuiDraw.Label(header, counter, 13, Color.white, TextAnchor.MiddleRight);
        if (song.Endless) DrawTempoMeter(new Rect(area.xMax + 8f, area.y, 14f, area.height));
    }

    private void DrawTempoMeter(Rect meter)
    {
        GuiDraw.Box(meter, new Color(0f, 0f, 0f, 0.7f));
        float fill = Mathf.Clamp01(song.Tempo / tempoMeterMax) * meter.height;
        GuiDraw.Box(new Rect(meter.x, meter.yMax - fill, meter.width, fill), new Color(1f, 0.55f, 0.25f));
        GuiDraw.Label(new Rect(meter.xMax + 4f, meter.yMax - 18f, 60f, 18f),
            Mathf.RoundToInt(song.Tempo) + " BPM", 11, Color.white, TextAnchor.MiddleLeft);
    }

    private static Color JudgementColor(NoteJudgement judgement)
    {
        if (judgement == NoteJudgement.Perfect) return new Color(1f, 0.9f, 0.4f);
        if (judgement == NoteJudgement.Good) return new Color(0.55f, 0.95f, 0.55f);
        return new Color(1f, 0.4f, 0.4f);
    }
}
