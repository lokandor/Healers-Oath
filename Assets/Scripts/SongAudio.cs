using UnityEngine;

// Bard sounds. Beats are scheduled ahead on a small pool of sources so they land exactly on time.
public class SongAudio : MonoBehaviour
{
    [SerializeField, Tooltip("Left, down, up, right.")] private AudioClip[] noteSounds = new AudioClip[SongLanes.Count];
    [SerializeField] private AudioClip missSound;
    [SerializeField] private AudioClip downbeatSound;
    [SerializeField] private AudioClip beatSound;

    [SerializeField, Range(0f, 1f)] private float noteVolume = 0.5f;
    [SerializeField, Range(0f, 1f)] private float missVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float beatVolume = 0.35f;

    private readonly AudioSource[] beatSources = new AudioSource[4];
    private readonly double[] beatTimes = new double[4];
    private AudioSource voice;
    private int nextBeatSource;

    private void Awake()
    {
        voice = CreateSource();
        for (int i = 0; i < beatSources.Length; i++) beatSources[i] = CreateSource();
    }

    public void PlayNote(int lane) => PlayOneShot(lane < noteSounds.Length ? noteSounds[lane] : null, noteVolume);

    public void PlayMiss(int lane) => PlayOneShot(missSound, missVolume);

    public void ScheduleBeat(double dspTime, bool isDownbeat)
    {
        AudioClip clip = isDownbeat ? downbeatSound : beatSound;
        if (clip == null) return;
        AudioSource source = beatSources[nextBeatSource];
        source.clip = clip;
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

    private void PlayOneShot(AudioClip clip, float volume)
    {
        if (clip != null) voice.PlayOneShot(clip, volume);
    }

    private AudioSource CreateSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return source;
    }
}
