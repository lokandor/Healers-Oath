using UnityEngine;
using UnityEngine.UI;

// Attach to the HealthBar parent so both images resolve to the same unit.
public class HealthBarTarget : MonoBehaviour
{
    [SerializeField] private Health target;
    [SerializeField] private RectTransform hpImage;

    private Vector3 fullScale;
    private bool initialized;

    public Health Target => target;

    public void Bind(Health health)
    {
        if (target != null) target.Changed -= Refresh;
        target = health;

        if (target != null && hpImage != null)
        {
            SpriteRenderer sprite = target.GetComponentInChildren<SpriteRenderer>(true);
            Image foreground = hpImage.GetComponent<Image>();
            if (sprite != null && foreground != null)
                foreground.color = sprite.color;
        }

        if (isActiveAndEnabled && target != null) target.Changed += Refresh;
        Refresh();
    }

    private void Awake()
    {
        if (hpImage == null) return;

        fullScale = hpImage.localScale;
        Vector3 left = hpImage.TransformPoint(new Vector3(hpImage.rect.xMin, 0f, 0f));
        hpImage.pivot = new Vector2(0f, hpImage.pivot.y);
        hpImage.position += left - hpImage.TransformPoint(new Vector3(hpImage.rect.xMin, 0f, 0f));
        initialized = true;
    }

    private void OnEnable()
    {
        if (target != null) target.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (target != null) target.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (!initialized || target == null) return;
        hpImage.localScale = new Vector3(
            fullScale.x * target.CurrentHP / Health.MaxHP, fullScale.y, fullScale.z);
    }
}
