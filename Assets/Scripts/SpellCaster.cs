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
    OutOfRange,
    AlreadyCasting
}

[RequireComponent(typeof(CrowdControl))]
public class SpellCaster : MonoBehaviour
{
    public const int SlotCount = 7;

    [SerializeField, Min(0f)] private float globalCooldownDuration = 1.5f;
    [SerializeField] private Transform partyRoot;
    [SerializeField] private Health selfHealth;
    [SerializeField] private Vector2 castBarSize = new Vector2(120f, 14f);
    [SerializeField] private float castBarOffset = 0.9f;
    [SerializeField] private Color castBarColor = new Color(0.35f, 0.85f, 1f);

    private readonly Dictionary<Spell, float> cooldownEndsAt = new Dictionary<Spell, float>();
    private readonly List<Health> resolvedTargets = new List<Health>();
    private readonly List<Health> partyCandidates = new List<Health>();
    private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
    private CrowdControl crowdControl;
    private PlayerMovement movement;
    private StatusEffects ownEffects;
    private float globalCooldownEndsAt;
    private Spell activeSpell;
    private Health activePrimaryTarget;
    private float castProgress;
    private Vector3 castStartPosition;

    public event Action<Spell> SpellCast;

    public float GlobalCooldownRemaining => Mathf.Max(0f, globalCooldownEndsAt - Time.time);
    public bool IsCasting => activeSpell != null;
    public float CastProgress => activeSpell != null && activeSpell.CastTime > 0f
        ? Mathf.Clamp01(castProgress / activeSpell.CastTime) : 0f;

    private void Awake()
    {
        crowdControl = GetComponent<CrowdControl>();
        movement = GetComponent<PlayerMovement>();
        ownEffects = GetComponent<StatusEffects>();
        if (selfHealth == null) selfHealth = GetComponent<Health>();
        if (selfHealth == null) selfHealth = GetComponentInChildren<Health>();
    }

    public float GetCooldownRemaining(Spell spell)
    {
        if (spell == null || !cooldownEndsAt.TryGetValue(spell, out float endTime)) return 0f;
        return Mathf.Max(0f, endTime - Time.time);
    }

    public float GetCastDuration(Spell spell)
    {
        if (spell == null) return 0f;
        float speed = ownEffects != null ? ownEffects.CastSpeedMultiplier() : 1f;
        return spell.CastTime / speed;
    }

    public bool TryCast(Spell spell)
    {
        Health primaryTarget = spell != null && spell.TargetType == SpellTargetType.Single
            ? GetHoveredTarget()
            : null;
        return TryCast(spell, primaryTarget, out _);
    }

    public bool TryCast(Spell spell, Health primaryTarget, out SpellCastFailure failure)
    {
        if (!PrepareCast(spell, primaryTarget, out failure)) return false;

        if (spell.CastTime > 0f)
        {
            activeSpell = spell;
            activePrimaryTarget = primaryTarget;
            castProgress = 0f;
            castStartPosition = transform.position;
            return true;
        }

        CompleteCast(spell);
        return true;
    }

    private void CompleteCast(Spell spell)
    {
        foreach (Health target in resolvedTargets)
            spell.Apply(target);

        float now = Time.time;
        cooldownEndsAt[spell] = now + spell.Cooldown;
        globalCooldownEndsAt = now + Mathf.Max(0f, globalCooldownDuration);
        SpellCast?.Invoke(spell);
    }

    private void Update()
    {
        if (activeSpell == null) return;
        if (ShouldCancelCast())
        {
            CancelCast();
            return;
        }

        float speed = ownEffects != null ? ownEffects.CastSpeedMultiplier() : 1f;
        castProgress += Time.deltaTime * speed;
        if (castProgress < activeSpell.CastTime) return;

        Spell completedSpell = activeSpell;
        Health primaryTarget = activePrimaryTarget;
        CancelCast();
        resolvedTargets.Clear();
        if (!ResolveTargets(completedSpell, primaryTarget, out _)) return;
        CompleteCast(completedSpell);
    }

    public void CancelCast()
    {
        activeSpell = null;
        activePrimaryTarget = null;
        castProgress = 0f;
    }

    private bool ShouldCancelCast()
    {
        return (selfHealth != null && !IsLiving(selfHealth))
            || (crowdControl != null && !crowdControl.CanCast)
            || (movement != null && movement.IsMoving)
            || Vector2.Distance(castStartPosition, transform.position) > 0.01f;
    }

    private void OnDisable()
    {
        CancelCast();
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
        if (IsCasting)
        {
            failure = SpellCastFailure.AlreadyCasting;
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

    private void OnValidate()
    {
        globalCooldownDuration = Mathf.Max(0f, globalCooldownDuration);
    }

    private void OnGUI()
    {
        if (!IsCasting || Camera.main == null) return;

        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.down * castBarOffset);
        Rect bar = new Rect(screen.x - castBarSize.x / 2f, Screen.height - screen.y,
            castBarSize.x, castBarSize.y);
        DrawBox(bar, new Color(0f, 0f, 0f, 0.7f));
        DrawBox(new Rect(bar.x, bar.y, bar.width * CastProgress, bar.height), castBarColor);
        GUIStyle centered = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(castBarSize.y * 0.8f),
            clipping = TextClipping.Overflow
        };
        GUI.Label(bar, activeSpell.DisplayName, centered);
    }

    private static void DrawBox(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
