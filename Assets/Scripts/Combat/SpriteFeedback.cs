using UnityEngine;

// Shakes and tints a sprite by drawing a copy of it, so the colliders don't move
public class SpriteFeedback : MonoBehaviour
{
    private const float PulseSpeed = 5f;
    private const float PulseStrength = 0.6f;

    private SpriteRenderer source;
    private SpriteRenderer copy;
    private float shakeEndsAt;
    private float shakeStrength;
    private float heldShake;
    private bool pulsing;
    private Color pulseColor;
    private float flashEndsAt;
    private float flashLength;
    private Color flashColor;
    private float lungeEndsAt;
    private float lungeLength;
    private Vector2 lunge;
    private Vector2 movementOffset;

    public static SpriteFeedback On(Component unit)
    {
        if (!unit.TryGetComponent(out SpriteFeedback feedback)) feedback = unit.gameObject.AddComponent<SpriteFeedback>();
        return feedback;
    }

    public void Shake(float seconds, float strength)
    {
        if (Time.time >= shakeEndsAt || strength >= shakeStrength) shakeStrength = strength;
        shakeEndsAt = Mathf.Max(shakeEndsAt, Time.time + seconds);
    }

    // keeps shaking until set back to 0
    public void HoldShake(float strength) => heldShake = strength;

    internal void SetMovementOffset(Vector2 offset) => movementOffset = offset;

    // one blink that fades back, e.g. red when hit
    public void Flash(Color color, float seconds)
    {
        flashColor = color;
        flashLength = seconds;
        flashEndsAt = Time.time + seconds;
    }

    // quick jump towards a point and back
    public void Lunge(Vector2 towards, float distance, float seconds)
    {
        if (source == null) return;
        Vector2 direction = towards - (Vector2)source.transform.position;
        if (direction == Vector2.zero) return;
        lunge = direction.normalized * distance;
        lungeLength = seconds;
        lungeEndsAt = Time.time + seconds;
    }

    public void Pulse(bool on, Color color)
    {
        pulsing = on;
        pulseColor = color;
    }

    private void Awake()
    {
        // same search as PartyMember
        for (Transform current = transform; current != null && source == null; current = current.parent)
            source = current.GetComponentInChildren<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (source == null) return;
        float shake = Mathf.Max(heldShake, Time.time < shakeEndsAt ? shakeStrength : 0f);
        bool flashing = Time.time < flashEndsAt;
        bool lunging = Time.time < lungeEndsAt;
        if ((shake <= 0f && !pulsing && !flashing && !lunging && movementOffset == Vector2.zero) || source.sprite == null)
        {
            ShowSource();
            return;
        }

        if (copy == null)
        {
            copy = new GameObject("Feedback").AddComponent<SpriteRenderer>();
            copy.transform.SetParent(source.transform, false);
            copy.sharedMaterial = source.sharedMaterial;
        }
        copy.sprite = source.sprite;
        copy.flipX = source.flipX;
        copy.flipY = source.flipY;
        copy.sortingLayerID = source.sortingLayerID;
        copy.sortingOrder = source.sortingOrder;

        Color color = source.color;
        if (pulsing)
        {
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * PulseSpeed);
            color = Color.Lerp(color, new Color(pulseColor.r, pulseColor.g, pulseColor.b, color.a), PulseStrength * wave);
        }
        if (flashing)
        {
            float left = (flashEndsAt - Time.time) / flashLength;
            color = Color.Lerp(color, new Color(flashColor.r, flashColor.g, flashColor.b, color.a), left);
        }
        copy.color = color;

        Vector2 offset = movementOffset;
        if (shake > 0f) offset += Random.insideUnitCircle * shake;
        if (lunging)
        {
            float t = 1f - (lungeEndsAt - Time.time) / lungeLength;
            offset += lunge * Mathf.Sin(t * Mathf.PI);
        }
        copy.transform.position = source.transform.position + (Vector3)offset;
        copy.enabled = true;
        source.enabled = false;
    }

    private void OnDisable() => ShowSource();

    private void ShowSource()
    {
        if (copy == null || !copy.enabled) return;
        copy.enabled = false;
        if (source != null) source.enabled = true;
    }
}
