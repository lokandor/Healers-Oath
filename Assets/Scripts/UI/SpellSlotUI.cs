using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SpellSlotUI : MonoBehaviour
{
    [SerializeField] private SpellCaster caster;
    [SerializeField] private Spell spell;
    [SerializeField] private InputActionReference inputAction;
    [SerializeField] private Image spellImage;
    [SerializeField] private Text cooldownText;

    private Color readyColor;
    private Color cooldownColor;
    private Spell displayedSpell;
    private int displayedSeconds = -1;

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
            readyColor = spellImage.color;
            float gray = readyColor.grayscale;
            cooldownColor = new Color(gray, gray, gray, readyColor.a);
        }

        if (cooldownText == null) CreateCooldownText();
        if (cooldownText != null) cooldownText.raycastTarget = false;
        RefreshSpell();
    }

    private void OnEnable()
    {
        if (inputAction != null && inputAction.action != null) inputAction.action.Enable();
        UpdateCooldownVisual();
    }

    private void OnDisable()
    {
        if (spellImage != null) spellImage.color = readyColor;
        if (cooldownText != null) cooldownText.enabled = false;
    }

    private void Update()
    {
        if (caster != null && spell != null && inputAction != null && inputAction.action != null
            && inputAction.action.WasPressedThisFrame())
            caster.TryCast(spell);

        RefreshSpell();
        UpdateCooldownVisual();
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
    }

    private void UpdateCooldownVisual()
    {
        float remaining = 0f;
        if (caster != null && displayedSpell != null)
            remaining = Mathf.Max(caster.GetCooldownRemaining(displayedSpell), caster.GlobalCooldownRemaining);

        bool coolingDown = remaining > 0f;
        if (spellImage != null) spellImage.color = coolingDown ? cooldownColor : readyColor;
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
        cooldownText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
