using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Attach to the HealthBar parent so both images resolve to the same unit.
public class HealthBarTarget : MonoBehaviour
{
    [SerializeField] private Health target;
    [SerializeField] private RectTransform hpImage;
    [SerializeField] private Image shieldStrip;
    [SerializeField, Min(12f)] private float effectIconSize = 22f;
    [SerializeField, Min(0f)] private float effectIconSpacing = 2f;
    [SerializeField] private Vector2 effectIconOffset = new Vector2(3f, -3f);

    private class EffectIcon
    {
        public RectTransform rect;
        public Image image;
        public Text countdown;
        public Text stacks;
        public TooltipHover tooltip;
        public int seconds = -1;
        public int stackCount = -1;
    }

    private readonly List<EffectIcon> effectIcons = new List<EffectIcon>();

    private Vector3 fullScale;
    private bool initialized;
    private SpellCaster caster;
    private Boss boss;
    private CanvasGroup frameOpacity;
    private float fullOpacity;
    private Outline selectionOutline;
    private GameObject bossTargetBorder;
    private Image background;
    private Color backgroundColor;
    private Text nameLabel;

    private static readonly Color DeadBackground = new Color(0.35f, 0.35f, 0.35f);
    private static readonly Color BossTargetColor = new Color(1f, 0.15f, 0.15f);
    private const float BossTargetBorderWidth = 4f;
    private const float OutOfRangeOpacity = 0.30f;

    public Health Target => target;

    public void Bind(Health health)
    {
        if (target != null) target.Changed -= Refresh;
        target = health;

        if (target != null && hpImage != null)
        {
            SpriteRenderer sprite = target.GetComponentInChildren<SpriteRenderer>(true);
            Image foreground = hpImage.GetComponent<Image>();

            if (foreground != null && target.TryGetComponent(out PartyMember member))
                foreground.color = member.FrameColor;
            else if (sprite != null && foreground != null)
                foreground.color = sprite.color;
        }

        if (isActiveAndEnabled && target != null) target.Changed += Refresh;
        Refresh();
        RefreshEffects();
    }

    private void Awake()
    {
        frameOpacity = GetComponent<CanvasGroup>();
        if (frameOpacity == null) frameOpacity = gameObject.AddComponent<CanvasGroup>();
        fullOpacity = frameOpacity.alpha;
        nameLabel = CreateNameLabel();
        background = transform.Find("Background")?.GetComponent<Image>();
        if (background != null)
        {
            backgroundColor = background.color;
            selectionOutline = background.GetComponent<Outline>();
            if (selectionOutline == null) selectionOutline = background.gameObject.AddComponent<Outline>();
            selectionOutline.effectColor = Color.yellow;
            selectionOutline.effectDistance = new Vector2(2f, -2f);
            selectionOutline.enabled = false;
            bossTargetBorder = CreateBossTargetBorder();
        }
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
        RefreshEffects();
    }

    private void Start()
    {
        boss = FindAnyObjectByType<Boss>();
        // Scene-assigned targets have all initialized their maximum HP by now.
        Refresh();
    }

    private void OnDisable()
    {
        if (target != null) target.Changed -= Refresh;
        if (frameOpacity != null) frameOpacity.alpha = fullOpacity;
        if (bossTargetBorder != null) bossTargetBorder.SetActive(false);
        foreach (EffectIcon icon in effectIcons) icon.rect.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (caster == null) caster = FindAnyObjectByType<SpellCaster>();
        if (selectionOutline != null)
            selectionOutline.enabled = caster != null && target != null && caster.CurrentTarget == target;
        if (bossTargetBorder != null)
            bossTargetBorder.SetActive(boss != null && boss.IsHighlightingTarget(target));
        // heal range doesn't matter for the boss
        bool isBoss = boss != null && target != null && target.gameObject == boss.gameObject;
        bool outOfRange = caster != null && caster.isActiveAndEnabled && target != null
            && !isBoss && !caster.IsInPreviewRange(target);
        frameOpacity.alpha = outOfRange ? fullOpacity * OutOfRangeOpacity : fullOpacity;
        RefreshEffects();
    }

    private GameObject CreateBossTargetBorder()
    {
        var border = new GameObject("Boss Target Border", typeof(RectTransform));
        border.layer = gameObject.layer;
        RectTransform rect = (RectTransform)border.transform;
        rect.SetParent(transform, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        float width = BossTargetBorderWidth;
        CreateBorderEdge(rect, "Top", Vector2.up, Vector2.one, new Vector2(-width, 0f), new Vector2(width, width));
        CreateBorderEdge(rect, "Bottom", Vector2.zero, Vector2.right, new Vector2(-width, -width), new Vector2(width, 0f));
        CreateBorderEdge(rect, "Left", Vector2.zero, Vector2.up, new Vector2(-width, 0f), Vector2.zero);
        CreateBorderEdge(rect, "Right", Vector2.right, Vector2.one, Vector2.zero, new Vector2(width, 0f));
        border.SetActive(false);
        return border;
    }

    private void CreateBorderEdge(RectTransform parent, string edgeName, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        var edge = new GameObject(edgeName, typeof(RectTransform), typeof(Image));
        edge.layer = gameObject.layer;
        RectTransform rect = (RectTransform)edge.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        Image image = edge.GetComponent<Image>();
        image.color = BossTargetColor;
        image.raycastTarget = false;
    }

    private void RefreshShieldStrip(float fill)
    {
        if (shieldStrip == null) return;

        shieldStrip.enabled = fill > 0f;
        RectTransform rect = shieldStrip.rectTransform;
        Vector2 anchorMin = rect.anchorMin;
        anchorMin.x = 1f - Mathf.Clamp01(fill);
        rect.anchorMin = anchorMin;
    }

    private void RefreshEffects()
    {
        int visible = 0;
        StatusEffects effects = target != null ? target.GetComponent<StatusEffects>() : null;
        bool showEffects = effects != null && effects.isActiveAndEnabled
            && target.isActiveAndEnabled && target.CurrentHP > 0;
        RefreshShieldStrip(showEffects ? (float)effects.RemainingAbsorb / target.MaxHP : 0f);

        RectTransform barRect = transform as RectTransform;
        if (barRect != null && showEffects)
        {
            float size = Mathf.Max(12f, effectIconSize);
            float step = size + Mathf.Max(0f, effectIconSpacing);
            int columns = Mathf.Max(1, Mathf.FloorToInt(
                (barRect.rect.width - Mathf.Max(0f, effectIconOffset.x) + effectIconSpacing) / step));
            foreach (StatusEffects.ActiveEffect active in effects.active)
            {
                if (active == null || active.effect == null || active.timeLeft <= 0f) continue;
                if (visible == effectIcons.Count) effectIcons.Add(CreateEffectIcon());
                EffectIcon icon = effectIcons[visible];
                icon.rect.sizeDelta = Vector2.one * size;
                icon.rect.anchoredPosition = effectIconOffset
                    + new Vector2((visible % columns) * step, -(visible / columns) * step);
                icon.image.sprite = active.effect.icon;
                // Assets without an icon still show a colored countdown tile.
                icon.image.color = active.effect.icon != null ? Color.white
                    : active.effect.isHarmful ? new Color(0.6f, 0.12f, 0.12f)
                    : new Color(0.12f, 0.45f, 0.25f);
                if (icon.tooltip != null)
                    icon.tooltip.SetEffect(active);
                int seconds = Mathf.CeilToInt(active.timeLeft);
                if (icon.seconds != seconds)
                {
                    icon.countdown.text = seconds.ToString();
                    icon.seconds = seconds;
                }
                if (icon.stackCount != active.stacks)
                {
                    icon.stacks.text = active.stacks > 1 ? active.stacks.ToString() : string.Empty;
                    icon.stackCount = active.stacks;
                }
                icon.rect.gameObject.SetActive(true);
                visible++;
            }
        }
        for (int i = visible; i < effectIcons.Count; i++)
            effectIcons[i].rect.gameObject.SetActive(false);
    }

    private EffectIcon CreateEffectIcon()
    {
        var root = new GameObject("Status Effect", typeof(RectTransform), typeof(Image));
        root.layer = gameObject.layer;
        root.transform.SetParent(transform, false);
        var icon = new EffectIcon
        {
            rect = (RectTransform)root.transform,
            image = root.GetComponent<Image>()
        };
        icon.rect.anchorMin = icon.rect.anchorMax = new Vector2(0f, 1f);
        icon.rect.pivot = new Vector2(0f, 1f);
        icon.image.raycastTarget = false;
        icon.tooltip = TooltipHover.AttachTo(icon.image);
        icon.image.preserveAspect = true;
        icon.countdown = CreateEffectLabel("Seconds Remaining", root.transform, TextAnchor.MiddleCenter, 14);
        icon.stacks = CreateEffectLabel("Stacks", root.transform, TextAnchor.UpperRight, 10);
        return icon;
    }

    private static Text CreateEffectLabel(string labelName, Transform parent, TextAnchor alignment, int size)
    {
        var label = new GameObject(labelName, typeof(RectTransform), typeof(Text), typeof(Outline));
        label.layer = parent.gameObject.layer;
        label.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)label.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Text text = label.GetComponent<Text>();
        text.font = GameFont.Font;
        text.fontStyle = FontStyle.Bold;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 7;
        text.resizeTextMaxSize = size;
        Outline outline = label.GetComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(1f, -1f);
        return text;
    }

    // Member name along the bottom of the frame. Only party members get one.
    private Text CreateNameLabel()
    {
        // Bars cloned from the template already have one.
        Transform existing = transform.Find("Name");
        if (existing != null) return existing.GetComponent<Text>();

        Text label = CreateEffectLabel("Name", transform, TextAnchor.MiddleCenter, 12);
        RectTransform rect = (RectTransform)label.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(0f, 16f);
        rect.anchoredPosition = new Vector2(0f, 2f);
        return label;
    }

    private void Refresh()
    {
        if (!initialized || target == null) return;
        hpImage.localScale = new Vector3(
            fullScale.x * target.CurrentHP / target.MaxHP, fullScale.y, fullScale.z);
        RefreshName();
    }

    // Dead members get a grey frame and "(dead)" after their name.
    private void RefreshName()
    {
        PartyMember member = target.GetComponent<PartyMember>();
        bool dead = target.CurrentHP <= 0;
        if (background != null) background.color = dead && member != null ? DeadBackground : backgroundColor;
        if (nameLabel == null) return;

        nameLabel.enabled = member != null;
        if (member == null) return;
        nameLabel.text = dead ? member.DisplayName + " (dead)" : member.DisplayName;
        nameLabel.color = dead ? new Color(0.75f, 0.75f, 0.75f) : Color.white;
    }
}
