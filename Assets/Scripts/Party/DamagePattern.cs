using System.Collections.Generic;
using UnityEngine;

// Party member attacks on the boss. The boss itself attacks with Boss + BossData.
public class DamagePattern : MonoBehaviour
{
    public enum DamageMode { Flat, PercentOfMaxHealth }

    [System.Serializable]
    public class Attack
    {
        public string name = "Attack";
        public DamageMode damageMode;
        [Min(0)] public int damage = 10;
        [Tooltip("Effects applied to the boss on hit. Duration and stacking come from each asset.")]
        public List<StatusEffect> statusEffects = new List<StatusEffect>();
        [Min(0f)] public float cooldown = 1f;
        [Min(0f), Tooltip("Relative selection chance among ready attacks. Zero disables the attack.")]
        public float weight = 1f;
        [System.NonSerialized] internal float readyAt;
    }

    [SerializeField, Min(0.01f)] private float attackInterval = 1f;
    [SerializeField, Min(0f)] private float initialDelay = 1f;
    [SerializeField, Min(0.1f), Tooltip("Distance from this unit's hitbox to the boss's footprint for melee attacks.")]
    private float meleeReach = 0.75f;
    [SerializeField, Min(0.1f), Tooltip("Maximum distance from a ranged unit's hitbox to the boss's footprint.")]
    private float rangedReach = 8f;
    [SerializeField] private List<Attack> attacks = new List<Attack>
    {
        new Attack { name = "Basic Attack", damage = 10, weight = 9f },
        new Attack { name = "Heavy Attack", damageMode = DamageMode.PercentOfMaxHealth,
            damage = 30, weight = 1f }
    };

    private PartyMember ownMember;
    private StatusEffects ownStatusEffects;
    private Boss boss;
    private Health bossHealth;
    private float nextAttackAt;
    private SpriteFeedback feedback;
    private float attackLunge = 0.3f;
    private float attackLungeDuration = 0.18f;

    internal bool HasAttackRange => ownMember != null && ownMember.Role != PartyRole.Healer;
    internal float AttackReach => ownMember.Role == PartyRole.RangedDps ? rangedReach : meleeReach;
    internal Boss TargetBoss
    {
        get
        {
            if (boss == null)
            {
                boss = FindAnyObjectByType<Boss>();
                bossHealth = boss != null ? boss.GetComponent<Health>() : null;
            }
            return boss;
        }
    }

    internal bool IsInAttackRange(Boss target, Vector2 center, float radius)
        => target.MeleeDistance(center, radius) <= AttackReach;

    private void Awake()
    {
        ownMember = GetComponent<PartyMember>();
        ownStatusEffects = GetComponent<StatusEffects>();
        feedback = GetComponent<SpriteFeedback>();
        // less party damage = slower attacks
        attackInterval /= RunSelection.PartyDamageMultiplier;
    }

    private void Start()
    {
        nextAttackAt = Time.time + initialDelay;
    }

    private void Update()
    {
        if (PauseMenu.IsPaused) return;

        // An incoming attack can add this component after Awake.
        if (ownStatusEffects == null) ownStatusEffects = GetComponent<StatusEffects>();

        if (Time.time < nextAttackAt || !CanAct()) return;
        Boss target = TargetBoss;
        if (target == null || bossHealth == null || bossHealth.CurrentHP <= 0) return;
        if (HasAttackRange && target.MeleeDistance(ownMember.CombatHitbox) > AttackReach) return;

        Attack attack = ChooseAttack();
        if (attack == null) return;
        
        feedback.Lunge(
            boss.transform.position,
            attackLunge,
            attackLungeDuration
        );
        Hit(bossHealth, attack);
        attack.readyAt = Time.time + attack.cooldown;
        nextAttackAt = Time.time + attackInterval;
    }

    private bool CanAct()
    {
        bool alive = ownMember == null || ownMember.Alive;
        bool stunned = ownStatusEffects != null && ownStatusEffects.isActiveAndEnabled && ownStatusEffects.BlocksCasting();
        return alive && !stunned;
    }

    private static void Hit(Health target, Attack attack)
    {
        if (attack.damageMode == DamageMode.PercentOfMaxHealth)
            target.DamagePercent(attack.damage);
        else
            target.Damage(attack.damage);

        if (target.CurrentHP <= 0) return;

        foreach (StatusEffect effect in attack.statusEffects)
        {
            if (effect == null) continue;
            StatusEffects receiver = target.GetComponent<StatusEffects>();
            if (receiver == null) receiver = target.gameObject.AddComponent<StatusEffects>();
            receiver.Apply(effect);
        }
    }

    private Attack ChooseAttack()
    {
        float totalWeight = 0f;
        foreach (Attack attack in attacks)
            if (IsReady(attack)) totalWeight += attack.weight;
        if (totalWeight <= 0f) return null;

        float roll = Random.value * totalWeight;
        Attack lastReady = null;
        foreach (Attack attack in attacks)
        {
            if (!IsReady(attack)) continue;
            lastReady = attack;
            roll -= attack.weight;
            if (roll < 0f) return attack;
        }
        return lastReady;
    }

    private static bool IsReady(Attack attack)
    {
        if (attack == null || attack.weight <= 0f || Time.time < attack.readyAt) return false;
        if (attack.damage > 0) return true;
        foreach (StatusEffect effect in attack.statusEffects)
            if (effect != null) return true;
        return false;
    }
}
