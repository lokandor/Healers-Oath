using UnityEngine;

// The Bard's note highway: pixel arrows fall into receptors beside the spell bar.
[RequireComponent(typeof(SongCast))]
public class SongStrip : MonoBehaviour
{
    [SerializeField, Tooltip("Highway height in art pixels.")] private int heightInPixels = 100;
    [SerializeField, Tooltip("Art pixels a note falls per beat.")] private int pixelsPerBeat = 20;
    [SerializeField] private float gapBesideSpellBar = 12f;
    [SerializeField] private float tempoMeterMax = 240f;

    private const int ColumnWidth = 11;
    private const int LabelHeight = 9;

    private static readonly Color[] LaneColors =
    {
        new Color(0.95f, 0.4f, 0.45f), new Color(0.4f, 0.7f, 1f),
        new Color(0.45f, 0.9f, 0.5f), new Color(1f, 0.8f, 0.3f)
    };
    private static readonly Color Ink = new Color(0.07f, 0.06f, 0.1f, 0.85f);
    private static readonly Color Trim = new Color(0.85f, 0.82f, 0.72f);

    private readonly Vector3[] corners = new Vector3[4];
    private SongCast song;
    private SpellSlotUI[] slots;

    private void Awake() => song = GetComponent<SongCast>();

    private void Start() => slots = FindObjectsByType<SpellSlotUI>(FindObjectsInactive.Exclude);

    private static int PixelScale => Mathf.Clamp(Mathf.RoundToInt(Screen.height / 300f), 2, 4);

    private Rect SpellBarRect()
    {
        float left = float.MaxValue, bottom = 0f;
        foreach (SpellSlotUI slot in slots)
        {
            if (slot == null) continue;
            Canvas canvas = slot.GetComponentInParent<Canvas>();
            Camera canvasCamera = canvas != null ? canvas.worldCamera : null;
            ((RectTransform)slot.transform).GetWorldCorners(corners);
            Vector2 corner = RectTransformUtility.WorldToScreenPoint(canvasCamera, corners[0]);
            left = Mathf.Min(left, corner.x);
            bottom = Mathf.Max(bottom, Screen.height - corner.y);
        }
        if (left == float.MaxValue) return new Rect(Screen.width / 2f - 200f, Screen.height - 80f, 400f, 70f);
        return new Rect(left, bottom, 0f, 0f);
    }

    private void OnGUI()
    {
        int s = PixelScale;
        float width = (ColumnWidth * SongLanes.Count + 4) * s;
        float height = heightInPixels * s;
        Rect bar = SpellBarRect();
        Rect area = new Rect(Snap(bar.x - gapBesideSpellBar - width, s), Snap(bar.y - height, s), width, height);

        float alpha = song.Active ? 1f : 0.55f;
        PixelArt.Panel(area, s, Ink * new Color(1f, 1f, 1f, alpha), Trim * new Color(1f, 1f, 1f, alpha));

        float receptorY = area.yMax - (LabelHeight + 2 + PixelArt.ArrowSize) * s;
        for (int lane = 0; lane < SongLanes.Count; lane++)
        {
            float x = ColumnX(area, lane, s);
            if (lane % 2 == 1)
                PixelArt.Box(new Rect(x - s, area.y + 2 * s, ColumnWidth * s, area.height - 4 * s),
                    new Color(1f, 1f, 1f, 0.04f));
            DrawTexture(new Rect(x, receptorY, PixelArt.ArrowSize * s, PixelArt.ArrowSize * s),
                PixelArt.Receptor(lane), ReceptorTint(lane, alpha));
            GuiDraw.Label(new Rect(x, receptorY + (PixelArt.ArrowSize + 1) * s, PixelArt.ArrowSize * s, LabelHeight * s),
                song.Lanes.Label(lane) ?? "?", 4 * s, LaneColors[lane] * new Color(1f, 1f, 1f, alpha));
        }

        if (song.Active) DrawNotes(area, receptorY, s);
        DrawStatus(area, receptorY, s);
    }

    private void DrawNotes(Rect area, float receptorY, int s)
    {
        float size = PixelArt.ArrowSize * s;
        foreach (SongNote note in song.Notes)
        {
            if (note.Result == NoteJudgement.Perfect || note.Result == NoteJudgement.Good) continue;
            float y = Snap(receptorY - (float)(note.Beat - song.Beat) * pixelsPerBeat * s, s);
            if (y < area.y + 2 * s || y > receptorY + size) continue;
            Color tint = note.Result == NoteJudgement.Miss ? new Color(0.35f, 0.2f, 0.2f) : LaneColors[note.Lane];
            DrawTexture(new Rect(ColumnX(area, note.Lane, s), y, size, size), PixelArt.Note(note.Lane), tint);
        }
    }

    private void DrawStatus(Rect area, float receptorY, int s)
    {
        float now = Time.unscaledTime;
        Rect header = new Rect(area.x, area.y - 7 * s, area.width, 6 * s);
        string title = null;
        Color titleColor = Color.white;
        if (song.Active) title = song.Spell.DisplayName + (song.Empowered ? " *" : "");
        else if (now - song.SummaryAt < 1.5f) title = song.Summary;
        else if (song.CrescendoReady)
        {
            title = "Crescendo!";
            titleColor = LaneColors[3];
        }
        if (title != null) GuiDraw.Label(header, title, 5 * s, titleColor);

        if (!song.Active) return;
        if (now - song.LastJudgementAt < 0.5f && song.LastJudgement != NoteJudgement.None)
            GuiDraw.Label(new Rect(area.x, receptorY - 10 * s, area.width, 8 * s),
                song.LastJudgement.ToString().ToUpperInvariant(), 5 * s, JudgementColor(song.LastJudgement));

        string counter = song.Endless
            ? song.Hits + " notes  " + song.Misses + "/" + song.MaxMisses + " miss"
            : "streak " + song.PerfectStreak;
        GuiDraw.Label(new Rect(area.x, area.y + 3 * s, area.width, 6 * s), counter, 4 * s, Trim);
        if (song.Endless) DrawTempoMeter(area, s);
    }

    private void DrawTempoMeter(Rect area, int s)
    {
        Rect meter = new Rect(area.x - 8 * s, area.y, 6 * s, area.height);
        PixelArt.Panel(meter, s, Ink, Trim);
        int blocks = (int)((area.height / s - 4) / 3);
        int lit = Mathf.RoundToInt(Mathf.Clamp01(song.Tempo / tempoMeterMax) * blocks);
        for (int i = 0; i < lit; i++)
        {
            Color color = Color.Lerp(LaneColors[2], LaneColors[0], (float)i / blocks);
            PixelArt.Box(new Rect(meter.x + 2 * s, meter.yMax - (4 + i * 3) * s, 2 * s, 2 * s), color);
        }
        GuiDraw.Label(new Rect(meter.x - 6 * s, meter.y - 7 * s, 18 * s, 6 * s),
            Mathf.RoundToInt(song.Tempo) + "bpm", 4 * s, Trim);
    }

    private Color ReceptorTint(int lane, float alpha)
    {
        bool flash = song.Active && lane == song.LastLane && Time.unscaledTime - song.LastJudgementAt < 0.15f;
        return flash ? JudgementColor(song.LastJudgement) : new Color(1f, 1f, 1f, alpha);
    }

    private static float ColumnX(Rect area, int lane, int s) => area.x + (3 + lane * ColumnWidth) * s;

    private static float Snap(float value, int s) => Mathf.Round(value / s) * s;

    private static void DrawTexture(Rect rect, Texture texture, Color tint)
    {
        Color previous = GUI.color;
        GUI.color = tint;
        GUI.DrawTexture(rect, texture);
        GUI.color = previous;
    }

    private static Color JudgementColor(NoteJudgement judgement)
    {
        if (judgement == NoteJudgement.Perfect) return new Color(1f, 0.9f, 0.4f);
        if (judgement == NoteJudgement.Good) return new Color(0.55f, 0.95f, 0.55f);
        return new Color(1f, 0.4f, 0.4f);
    }
}
