using System;
using System.Collections.Generic;
using UnityEngine;

public enum NoteJudgement { None, Perfect, Good, Miss }

public class SongNote
{
    public int Lane;
    public double Beat;
    public NoteJudgement Result;
    public float JudgedAt;
}

// Plays a spell as a short note phrase instead of a cast bar. The song clock follows
// AudioSettings.dspTime and skips paused time; key presses are judged by their timestamps.
[RequireComponent(typeof(SpellCaster), typeof(SongLanes), typeof(SongAudio))]
public class SongCast : MonoBehaviour
{
    [SerializeField] private float perfectWindow = 0.06f;
    [SerializeField] private float goodWindow = 0.14f;
    [SerializeField, Range(0f, 1f)] private float goodWeight = 0.6f;
    [SerializeField, Min(0)] private int leadInBeats = 2;
    [SerializeField, Min(0f)] private float scheduleAhead = 0.15f;

    [Header("Encore")]
    [SerializeField] private float encoreTempoGain = 3f;
    [SerializeField] private float encoreMissSlowdown = 8f;
    [SerializeField] private float encoreMinTempo = 60f;
    [SerializeField, Min(1)] private int encoreMaxMisses = 3;

    [Header("Crescendo")]
    [SerializeField, Min(1)] private int crescendoStreak = 8;
    [SerializeField, Min(1f)] private float crescendoBonus = 1.5f;

    private readonly List<SongNote> notes = new List<SongNote>();
    private SpellCaster caster;
    private SongLanes lanes;
    private SongAudio songAudio;
    private PlayerMovement movement;
    private Health target;
    private double lastClock;
    private double dspAnchor;
    private double realAnchor;
    private int nextTick;
    private double nextEncoreBeat;
    private int encoreNote;
    private float score;
    private float power = 1f;
    private bool paused;
    private int stoppedFrame = -1;

    public SongSpell Spell { get; private set; }
    public bool Active => Spell != null;
    public bool Endless => Spell != null && Spell.Scaling == SongScaling.Endless;
    public IReadOnlyList<SongNote> Notes => notes;
    public SongLanes Lanes => lanes;
    public double Beat { get; private set; }
    public float Tempo { get; private set; }
    public int Hits { get; private set; }
    public int Misses { get; private set; }
    public int MaxMisses => encoreMaxMisses;
    public int PerfectStreak { get; private set; }
    public bool CrescendoReady => PerfectStreak >= crescendoStreak;
    public bool Empowered => power > 1f;
    public NoteJudgement LastJudgement { get; private set; }
    public int LastLane { get; private set; }
    public float LastJudgementAt { get; private set; } = -10f;
    public string Summary { get; private set; }
    public float SummaryAt { get; private set; } = -10f;

    private double BeatsPerSecond => Tempo * caster.CastSpeed / 60.0;
    internal bool IsMoving => movement != null && movement.IsMoving;

    // A note press belongs to the song even if the song ends on that frame.
    internal bool AllowsSpellShortcut(Spell spell) =>
        stoppedFrame != Time.frameCount && (!Active || (Endless && Spell == spell));

    private void Awake()
    {
        caster = GetComponent<SpellCaster>();
        lanes = GetComponent<SongLanes>();
        songAudio = GetComponent<SongAudio>();
        movement = GetComponent<PlayerMovement>();
    }

    public void Begin(SongSpell spell, Health songTarget)
    {
        Spell = spell;
        target = songTarget;
        Tempo = spell.Tempo;
        Beat = 0.0;
        Hits = 0;
        Misses = 0;
        score = 0f;
        nextTick = 0;
        notes.Clear();
        power = CrescendoReady ? crescendoBonus : 1f;
        if (CrescendoReady) PerfectStreak = 0;

        encoreNote = 0;
        if (Endless) nextEncoreBeat = leadInBeats;
        else
            for (int i = 0; i < spell.NoteCount; i++)
                notes.Add(new SongNote { Lane = spell.LaneAt(i), Beat = leadInBeats + i });

        lastClock = Clock();
        paused = false;
        lanes.ClearPresses();
    }

    public void Cancel()
    {
        if (!Active) return;
        Summary = Spell.DisplayName + " interrupted";
        SummaryAt = Time.unscaledTime;
        Stop();
    }

    public void Finish()
    {
        if (!Active) return;
        SongSpell spell = Spell;
        Health songTarget = target;
        float accuracy = Endless ? 0f : score / spell.NoteCount;
        float scale = 0f;
        if (spell.Scaling == SongScaling.PerPhrase) scale = accuracy * power;
        else if (spell.Scaling == SongScaling.Threshold && accuracy >= spell.Threshold) scale = power;

        Summary = Endless
            ? spell.DisplayName + ": " + Hits + " notes"
            : spell.DisplayName + " " + Mathf.RoundToInt(accuracy * 100f) + "%"
                + (spell.Scaling == SongScaling.Threshold && scale <= 0f ? " - failed" : "");
        SummaryAt = Time.unscaledTime;
        Stop();
        caster.FinishCast(spell, songTarget, scale);
    }

    private void Stop()
    {
        stoppedFrame = Time.frameCount;
        Spell = null;
        target = null;
        notes.Clear();
        power = 1f;
        songAudio.StopScheduledBeats();
    }

    private void OnDisable() => Cancel();

    private void Update()
    {
        if (!Active)
        {
            lanes.ClearPresses();
            return;
        }
        if (PauseMenu.IsPaused)
        {
            if (!paused) songAudio.StopScheduledBeats();
            paused = true;
            lastClock = Clock();
            lanes.ClearPresses();
            return;
        }
        if (paused)
        {
            paused = false;
            nextTick = (int)Math.Ceiling(Beat);
        }
        if (IsMoving)
        {
            // Encore and per-note spells can already have applied their effects.
            if (Endless || (Spell.Scaling == SongScaling.PerNote && Hits > 0))
                caster.StartCooldown(Spell);
            Cancel();
            return;
        }
        if (!caster.CanKeepCasting)
        {
            if (Endless) Finish();
            else Cancel();
            return;
        }

        double now = Clock();
        double beatsPerSecond = BeatsPerSecond;
        Beat += Math.Max(0.0, now - lastClock) * beatsPerSecond;
        lastClock = now;

        JudgePresses(beatsPerSecond);
        if (Active) MissLateNotes(beatsPerSecond);
        if (!Active) return;

        if (Endless) AddEncoreNotes();
        else if (notes.TrueForAll(note => note.Result != NoteJudgement.None))
        {
            Finish();
            return;
        }
        notes.RemoveAll(note => note.Result != NoteJudgement.None && note.Beat < Beat - 2.0);
        ScheduleBeats(now, beatsPerSecond);
    }

    // dspTime moves in audio-buffer steps, so it is smoothed with the real-time clock.
    private double Clock()
    {
        double dsp = AudioSettings.dspTime;
        double real = Time.realtimeSinceStartupAsDouble;
        if (dsp != dspAnchor)
        {
            dspAnchor = dsp;
            realAnchor = real;
        }
        return dspAnchor + (real - realAnchor);
    }

    private void JudgePresses(double beatsPerSecond)
    {
        double realNow = Time.realtimeSinceStartupAsDouble;
        while (Active && lanes.TryTakePress(out int lane, out double time))
        {
            double pressBeat = Beat - Math.Max(0.0, realNow - time) * beatsPerSecond;
            SongNote sameLane = null;
            SongNote nearest = null;
            double sameLaneError = double.MaxValue;
            double nearestError = double.MaxValue;
            foreach (SongNote note in notes)
            {
                if (note.Result != NoteJudgement.None) continue;
                double error = Math.Abs(note.Beat - pressBeat) / beatsPerSecond;
                if (error > goodWindow) continue;
                if (error < nearestError) { nearest = note; nearestError = error; }
                if (note.Lane == lane && error < sameLaneError) { sameLane = note; sameLaneError = error; }
            }

            if (sameLane != null)
                Judge(sameLane, sameLaneError <= perfectWindow ? NoteJudgement.Perfect : NoteJudgement.Good);
            else if (nearest != null)
                Judge(nearest, NoteJudgement.Miss);
        }
    }

    private void MissLateNotes(double beatsPerSecond)
    {
        for (int i = 0; i < notes.Count && Active; i++)
            if (notes[i].Result == NoteJudgement.None && (Beat - notes[i].Beat) / beatsPerSecond > goodWindow)
                Judge(notes[i], NoteJudgement.Miss);
    }

    private void Judge(SongNote note, NoteJudgement judgement)
    {
        note.Result = judgement;
        note.JudgedAt = Time.unscaledTime;
        LastJudgement = judgement;
        LastLane = note.Lane;
        LastJudgementAt = Time.unscaledTime;

        if (judgement == NoteJudgement.Miss)
        {
            Misses++;
            PerfectStreak = 0;
            songAudio.PlayMiss(note.Lane);
            if (!Endless) return;
            Tempo = Mathf.Max(encoreMinTempo, Tempo - encoreMissSlowdown);
            if (Misses >= encoreMaxMisses) Finish();
            return;
        }

        float weight = judgement == NoteJudgement.Perfect ? 1f : goodWeight;
        PerfectStreak = judgement == NoteJudgement.Perfect ? PerfectStreak + 1 : 0;
        Hits++;
        score += weight;
        songAudio.PlayNote(note.Lane);

        if (Spell.Scaling == SongScaling.PerNote)
            caster.ApplyNow(Spell, target, weight * power);
        else if (Endless)
        {
            Health lowest = caster.FindLowestAlly(Spell);
            if (lowest != null) Spell.Apply(lowest, weight * power);
            Tempo += encoreTempoGain;
        }
    }

    private void AddEncoreNotes()
    {
        while (nextEncoreBeat < Beat + 8.0)
        {
            notes.Add(new SongNote { Lane = Spell.LaneAt(encoreNote++), Beat = nextEncoreBeat });
            nextEncoreBeat += 1.0;
        }
    }

    private void ScheduleBeats(double now, double beatsPerSecond)
    {
        while ((nextTick - Beat) / beatsPerSecond < scheduleAhead)
        {
            double at = now + (nextTick - Beat) / beatsPerSecond;
            songAudio.ScheduleBeat(Math.Max(at, AudioSettings.dspTime), nextTick % 4 == 0);
            nextTick++;
        }
    }
}
