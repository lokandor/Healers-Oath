using UnityEngine;

public class SongAudio : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float noteVolume = 0.5f;
    [SerializeField, Range(0f, 1f)] private float missVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float beatVolume = 0.35f;

    private readonly AudioSource[] beatSources = new AudioSource[4];
    private readonly double[] beatTimes = new double[4];
    private AudioClip[] notes;
    private AudioClip[] misses;
    private AudioClip kick;
    private AudioClip tick;
    private AudioSource voice;
    private int nextBeatSource;

    private void Awake()
    {
        notes = new AudioClip[SongLanes.Count];
        misses = new AudioClip[SongLanes.Count];
        for (int lane = 0; lane < SongLanes.Count; lane++)
        {
            float pitch = NoteSynth.LanePitch(lane);
            notes[lane] = NoteSynth.Pluck(pitch, 1.4f, 0.996f, lane + 1);
            misses[lane] = NoteSynth.Pluck(pitch * 0.53f, 0.3f, 0.93f, lane + 11);
        }
        kick = NoteSynth.Drum(140f, 48f, 0.28f, 0.05f, 21);
        tick = NoteSynth.Drum(2400f, 1800f, 0.05f, 0.6f, 22);

        voice = CreateSource();
        for (int i = 0; i < beatSources.Length; i++) beatSources[i] = CreateSource();
    }

    public void PlayNote(int lane) => voice.PlayOneShot(notes[lane], noteVolume);

    public void PlayMiss(int lane) => voice.PlayOneShot(misses[lane], missVolume);

    public void ScheduleBeat(double dspTime, bool downbeat)
    {
        AudioSource source = beatSources[nextBeatSource];
        source.clip = downbeat ? kick : tick;
        source.volume = beatVolume;
        source.PlayScheduled(dspTime);
        beatTimes[nextBeatSource] = dspTime;
        nextBeatSource = (nextBeatSource + 1) % beatSources.Length;
    }

    public void StopScheduledBeats()
    {
        double now = AudioSettings.dspTime;
        for (int i = 0; i < beatSources.Length; i++)
            if (beatTimes[i] > now) beatSources[i].Stop();
    }

    private AudioSource CreateSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return source;
    }

    private void OnDestroy()
    {
        foreach (AudioClip clip in notes) Destroy(clip);
        foreach (AudioClip clip in misses) Destroy(clip);
        Destroy(kick);
        Destroy(tick);
    }
}
