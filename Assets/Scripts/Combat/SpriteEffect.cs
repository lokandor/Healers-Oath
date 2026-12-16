using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Plays a sprite animation clip once at a spot, then removes itself.
public class SpriteEffect : MonoBehaviour
{
    private const int SortingOrder = 50; // above the units

    private PlayableGraph graph;

    public static void Play(AnimationClip clip, Vector3 position)
    {
        if (clip == null) return;

        GameObject effectObject = new GameObject(clip.name);
        effectObject.transform.position = position;
        effectObject.AddComponent<SpriteRenderer>().sortingOrder = SortingOrder;
        Animator animator = effectObject.AddComponent<Animator>();
        SpriteEffect effect = effectObject.AddComponent<SpriteEffect>();
        AnimationPlayableUtilities.PlayClip(animator, clip, out effect.graph);
        Destroy(effectObject, clip.length);
    }

    private void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }
}
