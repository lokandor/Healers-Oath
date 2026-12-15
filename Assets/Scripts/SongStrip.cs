using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The Bard's note highway on the HUD. The layout lives in the SongHighway prefab;
// this moves the falling notes and updates the texts.
public class SongStrip : MonoBehaviour
{
    [SerializeField] private SongCast song;

    [Header("Layout")]
    [SerializeField] private CanvasGroup body;
    [SerializeField, Tooltip("Notes fall inside this; y = 0 is the receptor line.")] private RectTransform notesArea;
    [SerializeField] private Image notePrefab;
    [SerializeField, Tooltip("Left, down, up, right.")] private Sprite[] noteSprites = new Sprite[SongLanes.Count];
    [SerializeField] private Image[] receptors = new Image[SongLanes.Count];
    [SerializeField] private Text[] keyLabels = new Text[SongLanes.Count];
    [SerializeField] private Text title;
    [SerializeField] private Text counter;
    [SerializeField] private Text judgement;
    [SerializeField] private GameObject tempoMeter;
    [SerializeField] private Image tempoFill;
    [SerializeField] private Text tempoLabel;

    [Header("Motion")]
    [SerializeField] private float pixelsPerBeat = 60f;
    [SerializeField, Tooltip("Positions snap to this so the pixel art stays crisp.")] private float pixelSnap = 3f;
    [SerializeField] private float inactiveAlpha = 0.5f;
    [SerializeField] private float tempoMeterMax = 240f;
    [SerializeField, Min(1)] private int tempoBlocks = 28;
    [SerializeField, Tooltip("How long a missed note stays on its receptor.")] private float missShowTime = 0.5f;
    [SerializeField] private float missShake = 3f;

    [Header("Colors")]
    [SerializeField] private Color[] laneColors = new Color[SongLanes.Count];
    [SerializeField] private Color receptorColor = new Color32(205, 164, 94, 217);
    [SerializeField] private Color textColor = new Color32(238, 230, 207, 255);
    [SerializeField] private Color crescendoColor = new Color32(205, 164, 94, 255);
    [SerializeField] private Color perfectColor = new Color(1f, 0.9f, 0.4f);
    [SerializeField] private Color goodColor = new Color(0.55f, 0.95f, 0.55f);
    [SerializeField] private Color missColor = new Color(1f, 0.4f, 0.4f);

    private readonly List<Image> pool = new List<Image>();
    private readonly List<(int lane, float at)> misses = new List<(int, float)>();
    private readonly HashSet<SongNote> shownMisses = new HashSet<SongNote>();

    private void Start()
    {
        for (int lane = 0; lane < SongLanes.Count; lane++)
            if (keyLabels[lane] != null) keyLabels[lane].text = song.Lanes.Label(lane) ?? "?";
    }

    private void Update()
    {
        if (song == null) return;
        body.alpha = song.Active ? 1f : inactiveAlpha;
        for (int lane = 0; lane < SongLanes.Count; lane++) receptors[lane].color = ReceptorTint(lane);
        UpdateNotes();
        UpdateTexts();
    }

    private void UpdateNotes()
    {
        int used = 0;
        float now = Time.unscaledTime;
        if (song.Active)
        {
            float top = notesArea.rect.height;
            foreach (SongNote note in song.Notes)
            {
                if (note.Result == NoteJudgement.Miss && shownMisses.Add(note)) misses.Add((note.Lane, note.JudgedAt));
                if (note.Result != NoteJudgement.None) continue;
                float y = Snap((float)(note.Beat - song.Beat) * pixelsPerBeat);
                if (y > top) continue;
                ShowNote(used++, note.Lane, new Vector2(LaneX(note.Lane), y), laneColors[note.Lane]);
            }
        }
        else shownMisses.Clear();

        // Missed notes stay on their receptor, red and shaking, then fade.
        misses.RemoveAll(miss => now - miss.at > missShowTime);
        foreach ((int lane, float at) in misses)
        {
            float age = (now - at) / missShowTime;
            float shake = Snap(Mathf.Sin((now - at) * 60f) * missShake * (1f - age));
            ShowNote(used++, lane, new Vector2(LaneX(lane) + shake, 0f), missColor * new Color(1f, 1f, 1f, 1f - age));
        }
        for (int i = used; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
    }

    private void ShowNote(int index, int lane, Vector2 position, Color color)
    {
        Image image = Note(index);
        image.sprite = noteSprites[lane];
        image.color = color;
        image.rectTransform.anchoredPosition = position;
        image.gameObject.SetActive(true);
    }

    private float LaneX(int lane) => receptors[lane].rectTransform.anchoredPosition.x;

    private Image Note(int index)
    {
        if (index < pool.Count) return pool[index];
        Image image = Instantiate(notePrefab, notesArea);
        image.gameObject.SetActive(false);
        pool.Add(image);
        return image;
    }

    private void UpdateTexts()
    {
        float now = Time.unscaledTime;
        string heading = null;
        Color headingColor = textColor;
        if (song.Active) heading = song.Spell.DisplayName + (song.Empowered ? " *" : "");
        else if (now - song.SummaryAt < 1.5f) heading = song.Summary;
        else if (song.CrescendoReady)
        {
            heading = "Crescendo!";
            headingColor = crescendoColor;
        }
        title.text = heading ?? "";
        title.color = headingColor;

        bool showJudgement = now - song.LastJudgementAt < 0.5f
            && song.LastJudgement != NoteJudgement.None;
        judgement.text = showJudgement ? song.LastJudgement.ToString().ToUpperInvariant() : "";
        judgement.color = JudgementColor(song.LastJudgement);

        counter.text = !song.Active ? ""
            : song.Endless ? song.Hits + " notes  " + song.Misses + "/" + song.MaxMisses + " miss"
            : "streak " + song.PerfectStreak;

        bool endless = song.Active && song.Endless;
        if (tempoMeter.activeSelf != endless) tempoMeter.SetActive(endless);
        if (!endless) return;
        int lit = Mathf.RoundToInt(Mathf.Clamp01(song.Tempo / tempoMeterMax) * tempoBlocks);
        tempoFill.fillAmount = (float)lit / tempoBlocks;
        tempoLabel.text = Mathf.RoundToInt(song.Tempo) + "bpm";
    }

    private Color ReceptorTint(int lane)
    {
        float flashTime = song.LastJudgement == NoteJudgement.Miss ? 0.3f : 0.15f;
        bool flash = lane == song.LastLane && Time.unscaledTime - song.LastJudgementAt < flashTime;
        return flash ? JudgementColor(song.LastJudgement) : receptorColor;
    }

    private Color JudgementColor(NoteJudgement result)
    {
        if (result == NoteJudgement.Perfect) return perfectColor;
        if (result == NoteJudgement.Good) return goodColor;
        return missColor;
    }

    private float Snap(float value) => pixelSnap > 0f ? Mathf.Round(value / pixelSnap) * pixelSnap : value;
}
