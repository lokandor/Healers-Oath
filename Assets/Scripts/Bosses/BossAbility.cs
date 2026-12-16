using System.Collections.Generic;
using UnityEngine;

public enum BossTarget { Tank, RandomMember, FurthestMember, LowestHealth, EveryMember, Healer }
public enum AoeShape { None, Circle, Cone, Donut, Line }
public enum AoePlacement { AtBoss, OnTargets, RandomInArena }

[CreateAssetMenu(menuName = "Healer's Oath/Boss Ability")]
public class BossAbility : ScriptableObject
{
    public string displayName = "Attack";
    [Tooltip("Instant abilities: briefly show the name and target under the boss. Turn off for the auto attack.")]
    public bool announce = true;
    [Min(0f), Tooltip("0 = instant. Telegraphs stay on the ground for the whole cast.")]
    public float castTime;
    [Min(0f)] public float cooldown = 5f;
    [Min(0f), Tooltip("Seconds after the phase starts before the first use.")]
    public float firstUseAfter;

    [Header("Damage")]
    public DamagePattern.DamageMode damageMode;
    [Min(0)] public int damage = 10;
    [Min(0), Tooltip("Mana removed from the healer on hit.")]
    public int manaDrain;
    public List<StatusEffect> statusEffects = new List<StatusEffect>();

    [Header("Targets")]
    public BossTarget target;
    [Min(0f), Tooltip("For tank-targeted abilities, maximum gap between the boss and target hitboxes. Zero leaves targeting unrestricted.")]
    public float meleeRange;
    internal bool RequiresMeleeTarget => target == BossTarget.Tank && meleeRange > 0f;

    [Header("Area (None = direct hit on the targets)")]
    public AoeShape shape;
    [Tooltip("Circles and donuts are centered on the spot. Cones and lines start at the boss and point at the spot.")]
    public AoePlacement placement;
    [Min(0.1f)] public float radius = 2f;
    [Min(0f), Tooltip("Donut only: the safe circle in the middle.")]
    public float innerRadius = 1f;
    [Range(1f, 360f)] public float coneAngle = 90f;
    [Min(0.1f)] public float lineLength = 10f;
    [Min(0.1f)] public float lineWidth = 2f;

    [Header("Pattern")]
    [Min(1), Tooltip("RandomMember: how many members. AtBoss: copies turned by Angle Step. RandomInArena: how many spots.")]
    public int count = 1;
    [Tooltip("AtBoss: degrees between copies. 4 lines at 90 = a cross.")]
    public float angleStep = 90f;
    [Min(0f), Tooltip("RandomInArena: how far from the boss the spots can be.")]
    public float arenaRadius = 8f;
    [Min(1), Tooltip("Repeats the pattern, picking new spots each time.")]
    public int waves = 1;
    [Min(0f)] public float waveInterval = 1f;

    public void Hit(Health target)
    {
        if (damageMode == DamagePattern.DamageMode.PercentOfMaxHealth)
            target.DamagePercent(damage);
        else
            target.Damage(damage);

        if (target.CurrentHP <= 0) return;

        if (manaDrain > 0)
        {
            Mana mana = target.GetComponentInParent<Mana>();
            if (mana != null) mana.Drain(manaDrain);
        }

        foreach (StatusEffect effect in statusEffects)
        {
            if (effect == null) continue;
            StatusEffects receiver = target.GetComponent<StatusEffects>();
            if (receiver == null) receiver = target.gameObject.AddComponent<StatusEffects>();
            receiver.Apply(effect);
        }
    }
}
