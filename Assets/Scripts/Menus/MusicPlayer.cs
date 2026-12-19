using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    [SerializeField] private bool useDungeonMusic;
    [SerializeField] private AudioClip menuMusic;
    [SerializeField, Range(0f, 1f)] private float volume = 0.3f;

    private static MusicPlayer current;
    private AudioSource source;

    private void Awake()
    {
        AudioClip clip = useDungeonMusic ? DungeonRun.Dungeon?.music : menuMusic;
        if (current != null && current != this)
        {
            current.Play(clip);
            Destroy(gameObject);
            return;
        }

        current = this;
        DontDestroyOnLoad(gameObject);
        source = GetComponent<AudioSource>();
        source.ignoreListenerPause = true;
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = volume;
        Play(clip);
    }

    private void Play(AudioClip clip)
    {
        if (source.clip == clip && source.isPlaying) return;
        source.Stop();
        source.clip = clip;
        if (clip != null) source.Play();
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
    }
}
