using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum SpellCastFailure
{
    None,
    EmptySlot,
    CasterDead,
    CastingBlocked,
    SpellCooldown,
    GlobalCooldown,
    InvalidTarget,
    OutOfRange
}

[RequireComponent(typeof(CrowdControl))]
public class SpellCaster : MonoBehaviour
{
    public const int SlotCount = 7;

    private static readonly string[] ActionNames =
    {
        "Player/Spell1",
        "Player/Spell2",
        "Player/Spell3",
        "Player/Spell4",
        "Player/Spell5",
        "Player/SpellQ",
        "Player/SpellE"
    };

    [SerializeField] private List<Spell> spells = new List<Spell>(SlotCount);
    [SerializeField, Min(0f)] private float globalCooldownDuration = 1.5f;
    [SerializeField] private Transform partyRoot;
    [SerializeField] private Health selfHealth;

    private readonly Dictionary<Spell, float> cooldownEndsAt = new Dictionary<Spell, float>();
    private readonly List<Health> resolvedTargets = new List<Health>();
    private readonly List<Health> partyCandidates = new List<Health>();
    private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
    private readonly InputAction[] spellActions = new InputAction[SlotCount];

    private CrowdControl crowdControl;
    private float globalCooldownEndsAt;

    public event Action<Spell> SpellCast;

    public float GlobalCooldownRemaining => Mathf.Max(0f, globalCooldownEndsAt - Time.time);

    private void Awake()
    {
        EnsureSlotCount();
        crowdControl = GetComponent<CrowdControl>();
        if (selfHealth == null) selfHealth = GetComponent<Health>();
        if (selfHealth == null) selfHealth = GetComponentInChildren<Health>();

        if (InputSystem.actions == null) return;
        for (int i = 0; i < SlotCount; i++)
            spellActions[i] = InputSystem.actions.FindAction(ActionNames[i], false);
    }

    private void Update()
    {
        for (int i = 0; i < spellActions.Length; i++)
        {
            InputAction action = spellActions[i];
            if (action != null && action.WasPressedThisFrame()) TryCastSlot(i);
        }
    }

    public Spell GetSpell(int slotIndex)
    {
        return slotIndex >= 0 && slotIndex < spells.Count ? spells[slotIndex] : null;
    }

    public float GetCooldownRemaining(Spell spell)
    {
        if (spell == null || !cooldownEndsAt.TryGetValue(spell, out float endTime)) return 0f;
        return Mathf.Max(0f, endTime - Time.time);
    }

    public bool TryCastSlot(int slotIndex)
    {
        Spell spell = GetSpell(slotIndex);
        Health primaryTarget = spell != null && spell.TargetType == SpellTargetType.Single
            ? GetHoveredTarget()
            : null;
        return TryCast(spell, primaryTarget, out _);
    }

    public bool TryCast(Spell spell, Health primaryTarget, out SpellCastFailure failure)
    {
        if (!PrepareCast(spell, primaryTarget, out failure)) return false;

        foreach (Health target in resolvedTargets)
        {
            foreach (SpellEffect effect in spell.Effects)
                if (effect != null) effect.Apply(gameObject, target);
        }

        float now = Time.time;
        cooldownEndsAt[spell] = now + spell.Cooldown;
        globalCooldownEndsAt = now + Mathf.Max(0f, globalCooldownDuration);
        SpellCast?.Invoke(spell);
        return true;
    }

    public bool CanCast(Spell spell, Health primaryTarget, out SpellCastFailure failure)
    {
        return PrepareCast(spell, primaryTarget, out failure);
    }

    private bool PrepareCast(Spell spell, Health primaryTarget, out SpellCastFailure failure)
    {
        resolvedTargets.Clear();

        if (spell == null)
        {
            failure = SpellCastFailure.EmptySlot;
            return false;
        }
        if (selfHealth != null && !IsLiving(selfHealth))
        {
            failure = SpellCastFailure.CasterDead;
            return false;
        }
        if (crowdControl != null && !crowdControl.CanCast)
        {
            failure = SpellCastFailure.CastingBlocked;
            return false;
        }
        if (GetCooldownRemaining(spell) > 0f)
        {
            failure = SpellCastFailure.SpellCooldown;
            return false;
        }
        if (GlobalCooldownRemaining > 0f)
        {
            failure = SpellCastFailure.GlobalCooldown;
            return false;
        }

        return ResolveTargets(spell, primaryTarget, out failure);
    }

    private bool ResolveTargets(Spell spell, Health primaryTarget, out SpellCastFailure failure)
    {
        switch (spell.TargetType)
        {
            case SpellTargetType.Single:
                if (!IsLiving(primaryTarget))
                {
                    failure = SpellCastFailure.InvalidTarget;
                    return false;
                }
                if (!IsWithinRange(primaryTarget.transform, spell.Range))
                {
                    failure = SpellCastFailure.OutOfRange;
                    return false;
                }
                resolvedTargets.Add(primaryTarget);
                break;

            case SpellTargetType.Self:
                if (!IsLiving(selfHealth))
                {
                    failure = SpellCastFailure.InvalidTarget;
                    return false;
                }
                resolvedTargets.Add(selfHealth);
                break;

            case SpellTargetType.Party:
                CollectPartyTargets(false, spell.Range);
                break;

            case SpellTargetType.Area:
                CollectPartyTargets(true, spell.Range);
                break;
        }

        if (resolvedTargets.Count == 0)
        {
            failure = SpellCastFailure.InvalidTarget;
            return false;
        }

        failure = SpellCastFailure.None;
        return true;
    }

    private void CollectPartyTargets(bool requireRange, float range)
    {
        partyCandidates.Clear();
        if (partyRoot != null)
        {
            partyRoot.GetComponentsInChildren(false, partyCandidates);
        }
        else
        {
            PartyMember[] members = FindObjectsByType<PartyMember>(FindObjectsInactive.Exclude);
            foreach (PartyMember member in members)
            {
                Health health = member.GetComponent<Health>();
                if (health != null) partyCandidates.Add(health);
            }
        }

        AddPartyTarget(selfHealth, requireRange, range);
        foreach (Health candidate in partyCandidates)
            AddPartyTarget(candidate, requireRange, range);
    }

    private void AddPartyTarget(Health target, bool requireRange, float range)
    {
        if (!IsLiving(target) || resolvedTargets.Contains(target)) return;
        if (requireRange && !IsWithinRange(target.transform, range)) return;
        resolvedTargets.Add(target);
    }

    private bool IsWithinRange(Transform target, float range)
    {
        return Vector2.Distance(transform.position, target.position) <= range;
    }

    private static bool IsLiving(Health health)
    {
        if (health == null || !health.isActiveAndEnabled || health.CurrentHP <= 0) return false;
        PartyMember member = health.GetComponent<PartyMember>();
        return member == null || (member.isActiveAndEnabled && member.Alive);
    }

    private Health GetHoveredTarget()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || Mouse.current == null) return null;

        var pointer = new PointerEventData(eventSystem)
        {
            position = Mouse.current.position.ReadValue()
        };

        pointerHits.Clear();
        eventSystem.RaycastAll(pointer, pointerHits);
        foreach (RaycastResult hit in pointerHits)
        {
            if (!(hit.module is GraphicRaycaster)) continue;
            HealthBarTarget bar = hit.gameObject.GetComponentInParent<HealthBarTarget>();
            return bar != null && bar.isActiveAndEnabled ? bar.Target : null;
        }
        return null;
    }

    private void EnsureSlotCount()
    {
        if (spells == null) spells = new List<Spell>(SlotCount);
        while (spells.Count < SlotCount) spells.Add(null);
        if (spells.Count > SlotCount) spells.RemoveRange(SlotCount, spells.Count - SlotCount);
    }

    private void OnValidate()
    {
        globalCooldownDuration = Mathf.Max(0f, globalCooldownDuration);
        EnsureSlotCount();
    }
}
