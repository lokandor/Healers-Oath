using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public class TooltipPanel : MonoBehaviour
{
    private const float Inset = 16f;
    private const float MaxWidth = 344f;

    [SerializeField] private Canvas overlayCanvas;

    private RectTransform panel;
    private Text title;
    private Text description;
    private Text mana;
    private Text stats;
    private TooltipHover currentSource;
    private Spell currentSpell;
    private SpellCaster currentCaster;
    private int displayedManaCost = -1;

    private void Awake()
    {
        if (overlayCanvas == null) overlayCanvas = GetComponent<Canvas>();

        var root = new GameObject("Tooltip", typeof(RectTransform), typeof(Image),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        root.SetActive(false);
        root.layer = gameObject.layer;
        panel = (RectTransform)root.transform;
        panel.SetParent(overlayCanvas.transform, false);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 0f);
        panel.anchoredPosition = new Vector2(-Inset, Inset);

        Image background = root.GetComponent<Image>();
        background.color = new Color(0.06f, 0.07f, 0.09f, 0.97f);
        background.raycastTarget = false;

        VerticalLayoutGroup layout = root.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 12, 12);
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        root.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        title = CreateLabel("Title", font, 20, FontStyle.Bold, Color.white);
        description = CreateLabel("Description", font, 16, FontStyle.Normal, Color.white);
        mana = CreateLabel("Mana Cost", font, 16, FontStyle.Normal, new Color(0.65f, 0.84f, 1f));
        stats = CreateLabel("Stats", font, 16, FontStyle.Normal, new Color(0.82f, 0.9f, 0.82f));
        UpdateWidth();
    }

    public void ShowSpell(TooltipHover source, Spell spell, SpellCaster caster)
    {
        if (!isActiveAndEnabled) return;

        currentSpell = spell;
        currentCaster = caster;
        Show(source, spell.DisplayName, spell.Description, GetSpellDetails(spell));
    }

    public void ShowEffect(TooltipHover source, StatusEffects.ActiveEffect activeEffect)
    {
        if (!isActiveAndEnabled) return;

        currentSpell = null;
        currentCaster = null;
        StatusEffect effect = activeEffect.effect;
        int damagePerTick = activeEffect.DamagePerTick;
        string damage = damagePerTick > 0
            ? $"Damage per tick: {damagePerTick} HP every {effect.tickInterval:g} s"
            : string.Empty;
        Show(source, effect.DisplayName, effect.Description, damage);
    }

    private void Show(TooltipHover source, string displayName, string details, string statText)
    {
        currentSource = source;
        title.text = displayName;
        description.text = details;
        description.gameObject.SetActive(!string.IsNullOrWhiteSpace(details));
        mana.gameObject.SetActive(currentSpell != null);
        stats.text = statText;
        stats.gameObject.SetActive(!string.IsNullOrEmpty(statText));
        UpdateManaCost();
        UpdateWidth();
        panel.gameObject.SetActive(true);
    }

    public void Hide(TooltipHover source)
    {
        if (currentSource == source) Clear();
    }

    private void OnDisable() => Clear();

    private void OnDestroy()
    {
        if (panel != null) Destroy(panel.gameObject);
    }

    private void LateUpdate()
    {
        if (currentSource == null) return;

        UpdateManaCost();
        UpdateWidth();
    }

    private void Clear()
    {
        currentSource = null;
        currentSpell = null;
        currentCaster = null;
        if (panel != null) panel.gameObject.SetActive(false);
    }

    private void UpdateManaCost()
    {
        if (currentSpell == null) return;

        int cost = currentSpell.ManaCost;
        if (currentCaster != null)
            cost = currentCaster.UsesMana ? currentCaster.GetManaCost(currentSpell) : 0;
        if (cost == displayedManaCost) return;

        displayedManaCost = cost;
        mana.text = $"Mana cost: {cost}";
    }

    private static string GetSpellDetails(Spell spell)
    {
        string range = spell.RequiresGroundTarget ? $"Cast range to center: {spell.Range:g} units"
            : spell.TargetType == SpellTargetType.Self ? "Range: Self" : $"Range: {spell.Range:g} units";
        var lines = new List<string>(4) { range };
        if (spell.RequiresGroundTarget)
            lines.Add($"Area radius: {spell.GroundRadius:g} units");
        if (!(spell is SongSpell) && spell.CastTime > 0f)
            lines.Add($"Base cast time: {spell.CastTime:g}s");
        string effects = SpellEffectText.Format(spell, "\n");
        if (!string.IsNullOrEmpty(effects)) lines.Add(effects);
        if (spell.TargetType != SpellTargetType.DeadPartyMember && spell.StatusEffect != null)
            lines.Add($"Applies: {spell.StatusEffect.DisplayName}");

        return string.Join("\n", lines);
    }

    private void UpdateWidth()
    {
        float canvasWidth = ((RectTransform)overlayCanvas.transform).rect.width;
        float width = Mathf.Clamp(canvasWidth - Inset * 2f, 0f, MaxWidth);
        if (panel.rect.width != width)
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    }

    private Text CreateLabel(string labelName, Font font, int size, FontStyle style, Color color)
    {
        var label = new GameObject(labelName, typeof(RectTransform), typeof(Text));
        label.layer = gameObject.layer;
        label.transform.SetParent(panel, false);

        Text text = label.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }
}
