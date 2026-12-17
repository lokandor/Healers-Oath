using UnityEngine;

public enum SpellTargetType
{
    Single,
    Self,
    Party,
    Area,
    DeadPartyMember
}

// Defines one spell. Runtime state such as cooldowns belongs to SpellCaster.
[CreateAssetMenu(menuName = "Healer's Oath/Spell")]
public class Spell : ScriptableObject
{
    public const float DefaultRange = 12f;

    [SerializeField] private string displayName;
    [SerializeField, TextArea(2, 4)] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField, Min(0f)] private float cooldown;
    [SerializeField, Min(0)] private int manaCost;
    [SerializeField, Min(0f)] private float castTime;
    [SerializeField, Min(0f), Tooltip("Maximum distance to the target or ground circle center. Party spells with zero range use the default.")]
    private float range = DefaultRange;
    [SerializeField] private SpellTargetType targetType = SpellTargetType.Single;
    [SerializeField, Tooltip("Requires a click on the ground to confirm the cast.")]
    private bool requiresGroundTarget;
    [SerializeField, Min(0f), Tooltip("Radius of the ground-targeting circle in world units.")]
    private float groundRadius = 4f;
    [SerializeField, Min(0)] private int healAmount;
    [SerializeField, Min(0)] private int damageAmount;
    [SerializeField] private StatusEffect statusEffect;
    [SerializeField, Range(1, 100)] private int reviveHealthPercent = 30;
    [SerializeField] private bool dispelsHarmful;

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public float Cooldown => Mathf.Max(0f, cooldown);
    public int ManaCost => Mathf.Max(0, manaCost);
    public float CastTime => Mathf.Max(0f, castTime);
    public float Range => targetType == SpellTargetType.Party && range <= 0f ? DefaultRange : Mathf.Max(0f, range);
    public SpellTargetType TargetType => targetType;
    public bool RequiresGroundTarget => requiresGroundTarget;
    public float GroundRadius => Mathf.Max(0f, groundRadius);
    public int HealAmount => Mathf.Max(0, healAmount);
    public int DamageAmount => Mathf.Max(0, damageAmount);
    public StatusEffect StatusEffect => statusEffect;
    public int ReviveHealthPercent => Mathf.Clamp(reviveHealthPercent, 1, 100);
    public bool DispelsHarmful => dispelsHarmful;

    public void Apply(Health target) => Apply(target, 1f);

    // Scale multiplies the heal; any scale above zero applies the rest of the spell.
    public void Apply(Health target, float scale)
    {
        if (target == null || scale <= 0f) return;

        if (TargetType == SpellTargetType.DeadPartyMember)
        {
            target.Revive(ReviveHealthPercent);
            return;
        }

        if (DamageAmount > 0) target.Damage(DamageAmount);
        if (target.CurrentHP <= 0) return;
        if (HealAmount > 0) target.Heal(Mathf.Max(1, Mathf.RoundToInt(HealAmount * scale)));

        if (dispelsHarmful)
        {
            StatusEffects effects = target.GetComponent<StatusEffects>();
            StatusEffect removed = effects != null ? effects.DispelOneHarmful() : null;
            if (removed != null)
                Debug.Log("Dispel removed " + removed.displayName + " from " + target.name, target);
        }

        if (statusEffect == null) return;
        StatusEffects receiver = target.GetComponent<StatusEffects>();
        if (receiver == null) receiver = target.gameObject.AddComponent<StatusEffects>();
        receiver.Apply(statusEffect);
    }

    private void OnValidate()
    {
        cooldown = Mathf.Max(0f, cooldown);
        manaCost = Mathf.Max(0, manaCost);
        castTime = Mathf.Max(0f, castTime);
        range = Mathf.Max(0f, range);
        groundRadius = Mathf.Max(0f, groundRadius);
        healAmount = Mathf.Max(0, healAmount);
        damageAmount = Mathf.Max(0, damageAmount);
    }
}
