using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class DamagePattern : MonoBehaviour
{
    public enum TargetMode { Party = 0, SingleUnit = 1, Boss = 2 }
    public enum DamageMode { Flat, PercentOfMaxHealth }

    [System.Serializable]
    public class Attack
    {
        public string name = "Attack";
        public DamageMode damageMode;
        [Min(0)] public int damage = 10;
        [Tooltip("Effects applied to the selected target on hit. Duration and stacking come from each asset.")]
        public List<StatusEffect> statusEffects = new List<StatusEffect>();
        [Min(0f)] public float cooldown = 1f;
        [Min(0f), Tooltip("Relative selection chance among ready attacks. Zero disables the attack.")]
        public float weight = 1f;
        [System.NonSerialized] internal float readyAt;
    }

    [SerializeField] private TargetMode targetMode;
    [SerializeField, FormerlySerializedAs("party")] private Transform targetRoot;
    [SerializeField] private Health singleTarget;
    [SerializeField, Min(0.01f)] private float attackInterval = 1f;
    [SerializeField, Min(0f)] private float initialDelay = 1f;
    [SerializeField] private List<Attack> attacks = new List<Attack>
    {
        new Attack { name = "Basic Attack", damage = 10, weight = 9f },
        new Attack { name = "Heavy Attack", damageMode = DamageMode.PercentOfMaxHealth,
            damage = 30, weight = 1f }
    };

    private readonly List<PartyMember> members = new List<PartyMember>();
    private readonly List<Health> targets = new List<Health>();
    private Health ownHealth;
    private PartyMember ownMember;
    private StatusEffects ownStatusEffects;
    private float nextAttackAt;
    private Health bossTarget;

    private void Awake()
    {
        ownHealth = GetComponent<Health>();
        ownMember = GetComponent<PartyMember>();
        ownStatusEffects = GetComponent<StatusEffects>();
    }

    private void Start()
    {
        nextAttackAt = Time.time + Mathf.Max(0f, initialDelay);
    }

    private void Update()
    {
        // An incoming attack can add this component after Awake.
        if (ownStatusEffects == null) ownStatusEffects = GetComponent<StatusEffects>();

        if (Time.time < nextAttackAt
            || (ownHealth != null && ownHealth.CurrentHP <= 0)
            || (ownMember != null && !ownMember.Alive)
            || (ownStatusEffects != null && ownStatusEffects.isActiveAndEnabled
                && ownStatusEffects.BlocksCasting())) return;

        RefreshTargets();
        if (targets.Count == 0) return;
        Attack attack = ChooseAttack();
        if (attack == null) return;

        Health target = targets[Random.Range(0, targets.Count)];
        if (attack.damageMode == DamageMode.PercentOfMaxHealth)
            target.DamagePercent(Mathf.Clamp(attack.damage, 0, 100));
        else
            target.Damage(attack.damage);

        if (IsValidTarget(target) && attack.statusEffects != null)
        {
            StatusEffects receiver = target.GetComponent<StatusEffects>();
            foreach (StatusEffect effect in attack.statusEffects)
            {
                if (effect == null) continue;
                if (receiver == null) receiver = target.gameObject.AddComponent<StatusEffects>();
                receiver.Apply(effect);
            }
        }

        attack.readyAt = Time.time + Mathf.Max(0f, attack.cooldown);
        nextAttackAt = Time.time + Mathf.Max(0.01f, attackInterval);
    }

    private void RefreshTargets()
    {
        targets.Clear();
        if (targetMode == TargetMode.Boss)
        {
            if (!IsValidTarget(bossTarget))
            {
                bossTarget = null;
                foreach (GameObject boss in GameObject.FindGameObjectsWithTag("Boss"))
                {
                    Health health = boss.GetComponent<Health>();
                    if (!IsValidTarget(health)) continue;
                    bossTarget = health;
                    break;
                }
            }
            if (IsValidTarget(bossTarget)) targets.Add(bossTarget);
            return;
        }

        if (targetMode == TargetMode.SingleUnit)
        {
            if (IsValidTarget(singleTarget)) targets.Add(singleTarget);
            return;
        }

        if (targetRoot == null) return;
        targetRoot.GetComponentsInChildren<PartyMember>(false, members);
        foreach (PartyMember member in members)
        {
            if (!member.isActiveAndEnabled || !member.Alive) continue;

            Health health = member.GetComponent<Health>();
            if (IsValidTarget(health)) targets.Add(health);
        }
    }

    private bool IsValidTarget(Health health)
    {
        if (health == null || health == ownHealth || !health.isActiveAndEnabled
            || health.CurrentHP <= 0) return false;
        PartyMember member = health.GetComponent<PartyMember>();
        return member == null || (member.isActiveAndEnabled && member.Alive);
    }

    private Attack ChooseAttack()
    {
        if (attacks == null) return null;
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
        if (attack == null || attack.weight <= 0f || Time.time < attack.readyAt)
            return false;
        if (attack.damage > 0) return true;
        if (attack.statusEffects != null)
            foreach (StatusEffect effect in attack.statusEffects)
                if (effect != null) return true;
        return false;
    }
}
