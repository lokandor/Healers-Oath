using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MouseoverHeal : MonoBehaviour
{
    [SerializeField, Tooltip("Keyboard key used to cast this spell. None disables casting.")]
    private Key activationKey = Key.Digit1;
    [SerializeField, Min(0)] private int healAmount = 10;
    [SerializeField, Tooltip("Effects applied to the healed target. Set Heal Amount to zero for an effect-only spell.")]
    private List<StatusEffect> statusEffects = new List<StatusEffect>();
    [SerializeField, Min(0f)] private float cooldownDuration = 3f;
    [SerializeField] private Image spellImage;
    [SerializeField] private Text cooldownText;

    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private Color readyColor;
    private Color cooldownColor;
    private float cooldownEndsAt;
    private int displayedSeconds = -1;

    public float CooldownRemaining => Mathf.Max(0f, cooldownEndsAt - Time.time);
    public bool IsOnCooldown => CooldownRemaining > 0f;

    private void Awake()
    {
        if (spellImage == null) spellImage = GetComponent<Image>();
        if (spellImage != null)
        {
            readyColor = spellImage.color;
            float gray = readyColor.grayscale;
            cooldownColor = new Color(gray, gray, gray, readyColor.a);
        }

        if (cooldownText == null) CreateCooldownText();
        if (cooldownText != null) cooldownText.raycastTarget = false;
    }

    private void OnEnable()
    {
        UpdateCooldownVisual();
    }

    private void OnDisable()
    {
        if (spellImage != null) spellImage.color = readyColor;
        if (cooldownText != null) cooldownText.enabled = false;
    }

    private void Update()
    {
        UpdateCooldownVisual();

        if (IsOnCooldown || activationKey == Key.None
            || Keyboard.current == null || Mouse.current == null
            || !Keyboard.current[activationKey].wasPressedThisFrame)
            return;

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        var pointer = new PointerEventData(eventSystem)
        {
            position = Mouse.current.position.ReadValue()
        };

        hits.Clear();
        eventSystem.RaycastAll(pointer, hits);

        foreach (RaycastResult hit in hits)
        {
            if (!(hit.module is GraphicRaycaster)) continue;

            HealthBarTarget bar = hit.gameObject.GetComponentInParent<HealthBarTarget>();
            if (bar != null && bar.isActiveAndEnabled && bar.Target != null)
            {
                PartyMember member = bar.Target.GetComponent<PartyMember>();
                if ((member != null && !member.Alive) || !bar.Target.isActiveAndEnabled
                    || bar.Target.CurrentHP <= 0) return;

                bar.Target.Heal(healAmount);
                if (statusEffects != null)
                {
                    StatusEffects receiver = bar.Target.GetComponent<StatusEffects>();
                    foreach (StatusEffect effect in statusEffects)
                    {
                        if (effect == null) continue;
                        if (receiver == null) receiver = bar.Target.gameObject.AddComponent<StatusEffects>();
                        receiver.Apply(effect);
                    }
                }
                cooldownEndsAt = Time.time + Mathf.Max(0f, cooldownDuration);
                UpdateCooldownVisual();
            }

            // Only target the frontmost UI element; do not heal through overlays.
            return;
        }
    }

    private void UpdateCooldownVisual()
    {
        float remaining = CooldownRemaining;
        bool coolingDown = remaining > 0f;
        if (spellImage != null)
            spellImage.color = coolingDown ? cooldownColor : readyColor;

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
