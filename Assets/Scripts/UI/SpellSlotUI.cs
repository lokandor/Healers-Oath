using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class SpellSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private SpellCaster caster;
    [SerializeField] private Spell spell;
    [SerializeField] private InputActionReference inputAction;
    [SerializeField] private Image spellImage;
    [SerializeField] private Text cooldownText;
    [SerializeField] private Material insufficientManaMaterial;

    private Color readyColor;
    private Color cooldownColor;
    private Material readyMaterial;
    private Spell displayedSpell;
    private int displayedSeconds = -1;
    private TooltipHover tooltip;

    public Spell Spell => spell;
    public InputActionReference InputAction => inputAction;

    public void SetSpell(Spell newSpell)
    {
        spell = newSpell;
        RefreshSpell();
    }

    private void Awake()
    {
        if (caster == null) caster = FindAnyObjectByType<SpellCaster>();
        if (spellImage == null) spellImage = GetComponent<Image>();
        if (spellImage != null)
        {
            tooltip = TooltipHover.AttachTo(spellImage);
            readyColor = spellImage.color;
            readyMaterial = spellImage.material;
            float gray = readyColor.grayscale;
            cooldownColor = new Color(gray, gray, gray, readyColor.a);
        }

        if (cooldownText == null) CreateCooldownText();
        if (cooldownText != null) cooldownText.raycastTarget = false;
        RefreshSpell();
    }

    private void OnEnable()
    {
        UpdateTooltip();
        if (inputAction != null && inputAction.action != null) inputAction.action.Enable();
        UpdateCastVisuals();
    }

    private void OnDisable()
    {
        if (caster != null) caster.EndRangePreview(this);
        if (tooltip != null) tooltip.SetSpell(null, null);
        if (spellImage != null)
        {
            spellImage.color = readyColor;
            spellImage.material = readyMaterial;
        }
        if (cooldownText != null) cooldownText.enabled = false;
    }

    private void Update()
    {
        if (caster != null && spell != null && inputAction != null && inputAction.action != null
            && inputAction.action.WasPressedThisFrame())
            caster.TryCast(spell);

        RefreshSpell();
    }

    private void LateUpdate() => UpdateCastVisuals();

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (eventData is ExtendedPointerEventData inputEvent && !(inputEvent.device is Mouse)) return;
        if (caster != null) caster.BeginRangePreview(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (eventData is ExtendedPointerEventData inputEvent && !(inputEvent.device is Mouse)) return;
        if (caster != null) caster.EndRangePreview(this);
    }

#if UNITY_EDITOR
    // Shows the spell's icon in Edit mode too, not only once Play starts.
    // Delayed because UI changes are not allowed inside OnValidate.
    private void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += ShowIconInEditor;
    }

    private void ShowIconInEditor()
    {
        if (this == null || Application.isPlaying || spell == null) return;
        Image image = spellImage != null ? spellImage : GetComponent<Image>();
        if (image != null && image.sprite != spell.Icon) image.sprite = spell.Icon;
    }
#endif

    private void RefreshSpell()
    {
        if (spell == displayedSpell) return;

        displayedSpell = spell;
        if (spellImage != null) spellImage.sprite = displayedSpell != null ? displayedSpell.Icon : null;
        UpdateTooltip();
    }

    private void UpdateTooltip()
    {
        if (tooltip == null || !isActiveAndEnabled) return;

        tooltip.SetSpell(displayedSpell, caster);
    }

    private void UpdateCastVisuals()
    {
        float remaining = 0f;
        bool insufficientMana = false;
        if (caster != null && displayedSpell != null)
        {
            remaining = Mathf.Max(caster.GetCooldownRemaining(displayedSpell), caster.GlobalCooldownRemaining);
            insufficientMana = !caster.CanAffordMana(displayedSpell);
        }

        bool coolingDown = remaining > 0f;
        if (spellImage != null)
        {
            spellImage.material = insufficientMana && insufficientManaMaterial != null
                ? insufficientManaMaterial : readyMaterial;
            spellImage.color = coolingDown ? cooldownColor : readyColor;
        }
        if (cooldownText == null) return;

        cooldownText.enabled = coolingDown;
        int seconds = Mathf.CeilToInt(remaining);
        if (seconds != displayedSeconds)
        {
            cooldownText.text = coolingDown ? seconds.ToString() : string.Empty;
            displayedSeconds = seconds;
        }
    }

    private void CreateCooldownText()
    {
        Transform parent = spellImage != null ? spellImage.transform : transform;
        if (!(parent is RectTransform)) return;

        var label = new GameObject("Cooldown Countdown", typeof(RectTransform));
        label.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)label.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        cooldownText = label.AddComponent<Text>();
        cooldownText.font = GameFont.Font;
        cooldownText.fontSize = 28;
        cooldownText.fontStyle = FontStyle.Bold;
        cooldownText.alignment = TextAnchor.MiddleCenter;
        cooldownText.resizeTextForBestFit = true;
        cooldownText.resizeTextMinSize = 10;
        cooldownText.resizeTextMaxSize = 28;
        cooldownText.color = Color.white;
        cooldownText.raycastTarget = false;

        Outline outline = label.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(1f, -1f);
    }
}
