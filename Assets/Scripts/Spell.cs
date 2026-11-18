using System.Collections.Generic;
using UnityEngine;

public enum SpellTargetType
{
    Single,
    Self,
    Party,
    Area
}

// Defines one spell. Runtime state such as cooldowns belongs to SpellCaster.
[CreateAssetMenu(menuName = "Healer's Oath/Spell")]
public class Spell : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField] private Sprite icon;
    [SerializeField, Min(0f)] private float cooldown;
    [SerializeField, Min(0)] private int manaCost;
    [SerializeField, Min(0f)] private float castTime;
    [SerializeField, Min(0f)] private float range = 30f;
    [SerializeField] private SpellTargetType targetType = SpellTargetType.Single;
    [SerializeField] private List<SpellEffect> effects = new List<SpellEffect>();

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    public Sprite Icon => icon;
    public float Cooldown => Mathf.Max(0f, cooldown);
    public int ManaCost => Mathf.Max(0, manaCost);
    public float CastTime => Mathf.Max(0f, castTime);
    public float Range => Mathf.Max(0f, range);
    public SpellTargetType TargetType => targetType;
    public IReadOnlyList<SpellEffect> Effects => effects;

    private void OnValidate()
    {
        cooldown = Mathf.Max(0f, cooldown);
        manaCost = Mathf.Max(0, manaCost);
        castTime = Mathf.Max(0f, castTime);
        range = Mathf.Max(0f, range);
    }
}
