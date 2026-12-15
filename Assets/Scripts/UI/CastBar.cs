using UnityEngine;
using UnityEngine.UI;

// HUD bar that follows the caster while a timed spell is being cast.
public class CastBar : MonoBehaviour
{
    [SerializeField] private TimedCast cast;
    [SerializeField] private RectTransform bar;
    [SerializeField, Tooltip("Stretched from the left; its width follows the cast progress.")] private RectTransform fill;
    [SerializeField] private Text label;
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, -0.9f, 0f);

    private RectTransform area;
    private Canvas canvas;

    private void Awake()
    {
        area = (RectTransform)bar.parent;
        canvas = GetComponentInParent<Canvas>().rootCanvas;
    }

    private void LateUpdate()
    {
        Camera view = Camera.main;
        bool show = cast != null && cast.Active && view != null;
        if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
        if (!show) return;

        fill.anchorMax = new Vector2(cast.Progress, 1f);
        label.text = cast.Spell.DisplayName;
        Vector2 screen = view.WorldToScreenPoint(cast.transform.position + worldOffset);
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, uiCamera, out Vector2 local))
            bar.anchoredPosition = local;
    }
}
