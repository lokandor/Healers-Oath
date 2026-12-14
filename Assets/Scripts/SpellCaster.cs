using System;
using System.Collections;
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
    AlreadyCasting,
    OutOfMana
}

[RequireComponent(typeof(CrowdControl))]
[RequireComponent(typeof(Mana))]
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
    private Mana mana;
    private PlayerMovement movement;
    private StatusEffects ownEffects;
    private float globalCooldownEndsAt;
    private Health currentTarget;
    private SpriteRenderer selectedSprite;
    private Color selectedSpriteColor;
    private Spell activeSpell;
    private Health activePrimaryTarget;
    private float castProgress;
    private Vector3 castStartPosition;

    public event Action<Spell> SpellCast;

    public float GlobalCooldownRemaining => Mathf.Max(0f, globalCooldownEndsAt - Time.time);
    public Health CurrentTarget => IsLiving(currentTarget) ? currentTarget : null;
    public bool IsCasting => activeSpell != null;
    public float CastProgress => activeSpell != null && activeSpell.CastTime > 0f
        ? Mathf.Clamp01(castProgress / activeSpell.CastTime) : 0f;

    private void Awake()
    {
        crowdControl = GetComponent<CrowdControl>();
        mana = GetComponent<Mana>();
        movement = GetComponent<PlayerMovement>();
        ownEffects = GetComponent<StatusEffects>();
        if (selfHealth == null) selfHealth = GetComponent<Health>();
        if (selfHealth == null) selfHealth = GetComponentInChildren<Health>();
    }

    private void Update()
    {
        if (PauseMenu.IsPaused) return;
        UpdateTargetSelection();
        UpdateCast();
    }

    private void OnDisable()
    {
        SelectTarget(null);
        CancelCast();
    }

    private void UpdateTargetSelection()
    {
        if (currentTarget != null && !IsLiving(currentTarget)) SelectTarget(null);
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

        Health hovered = GetHoveredTarget();
        if (IsLiving(hovered)) SelectTarget(hovered);
    }

    public void SelectTarget(Health target)
    {
        if (target != null && (!IsLiving(target)
            || (target != selfHealth && target.GetComponent<PartyMember>() == null))) return;
        if (currentTarget == target) return;

        if (selectedSprite != null) selectedSprite.color = selectedSpriteColor;
        currentTarget = target;
        selectedSprite = currentTarget != null
            ? currentTarget.GetComponentInChildren<SpriteRenderer>() : null;
        if (selectedSprite != null)
        {
            selectedSpriteColor = selectedSprite.color;
            selectedSprite.color = Color.Lerp(selectedSpriteColor, Color.yellow, 0.45f);
        }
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

    public int GetManaCost(Spell spell)
    {
        if (spell == null) return 0;
        float multiplier = ownEffects != null ? ownEffects.ManaCostMultiplier() : 1f;
        if (selfHealth != null && selfHealth.gameObject != gameObject)
        {
            StatusEffects healthEffects = selfHealth.GetComponent<StatusEffects>();
            if (healthEffects != null) multiplier += healthEffects.ManaCostMultiplier() - 1f;
        }
        return Mathf.CeilToInt(spell.ManaCost * multiplier);
    }

    public bool TryCast(Spell spell)
    {
        Health primaryTarget = null;
        if (spell != null && spell.TargetType == SpellTargetType.Single)
            primaryTarget = ResolvePreferredTarget(GetHoveredTarget());
        else if (spell != null && spell.TargetType == SpellTargetType.DeadPartyMember)
            primaryTarget = GetHoveredTarget();
        return TryCast(spell, primaryTarget, out _);
    }

    public Health ResolvePreferredTarget(Health hovered)
    {
        if (IsLiving(hovered)) return hovered;
        if (CurrentTarget != null) return CurrentTarget;
        return IsLiving(selfHealth) ? selfHealth : null;
    }

    public bool TryCast(Spell spell, Health primaryTarget, out SpellCastFailure failure)
    {
        if (!PrepareCast(spell, primaryTarget, out failure))
        {
            if (failure == SpellCastFailure.OutOfMana && mana != null) mana.ShowOutOfMana();
            return false;
        }

        if (spell.CastTime > 0f)
        {
            activeSpell = spell;
            activePrimaryTarget = primaryTarget;
            castProgress = 0f;
            castStartPosition = transform.position;
            return true;
        }

        return CompleteCast(spell, out failure);
    }

    private bool CompleteCast(Spell spell, out SpellCastFailure failure)
    {
        if (mana != null && !mana.TrySpend(GetManaCost(spell)))
        {
            failure = SpellCastFailure.OutOfMana;
            mana.ShowOutOfMana();
            return false;
        }

        foreach (Health target in resolvedTargets)
        {
            spell.Apply(target);
            if (spell.DispelsHarmful && Application.isPlaying)
                StartCoroutine(FlashDispelTarget(target));
        }

        float now = Time.time;
        cooldownEndsAt[spell] = now + spell.Cooldown;
        globalCooldownEndsAt = now + Mathf.Max(0f, globalCooldownDuration);
        SpellCast?.Invoke(spell);
        failure = SpellCastFailure.None;
        return true;
    }

    private void UpdateCast()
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
        CompleteCast(completedSpell, out _);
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

    public bool CanCast(Spell spell, Health primaryTarget, out SpellCastFailure failure)
    {
        return PrepareCast(spell, primaryTarget, out failure);
    }

    private bool PrepareCast(Spell spell, Health primaryTarget, out SpellCastFailure failure)
    {
        resolvedTargets.Clear();

        if (PauseMenu.IsPaused)
        {
            failure = SpellCastFailure.CastingBlocked;
            return false;
        }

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

        if (!ResolveTargets(spell, primaryTarget, out failure)) return false;
        if (mana != null && !mana.CanAfford(GetManaCost(spell)))
        {
            failure = SpellCastFailure.OutOfMana;
            return false;
        }
        return true;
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
                if (spell.DispelsHarmful && !CanDispel(primaryTarget))
                {
                    failure = SpellCastFailure.InvalidTarget;
                    return false;
                }
                resolvedTargets.Add(primaryTarget);
                break;

            case SpellTargetType.DeadPartyMember:
                if (!IsDeadCompanion(primaryTarget))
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

    private bool IsDeadCompanion(Health health)
    {
        if (health == null || health == selfHealth || !health.isActiveAndEnabled
            || health.CurrentHP != 0) return false;
        PartyMember member = health.GetComponent<PartyMember>();
        return member != null && member.isActiveAndEnabled && !member.Alive;
    }

    private bool CanDispel(Health target)
    {
        if (target != selfHealth && target.GetComponent<PartyMember>() == null) return false;
        StatusEffects effects = target.GetComponent<StatusEffects>();
        return effects != null && effects.HasDispellableHarmful();
    }

    private static IEnumerator FlashDispelTarget(Health target)
    {
        SpriteRenderer sprite = target.GetComponentInChildren<SpriteRenderer>();
        if (sprite == null) yield break;

        Color original = sprite.color;
        sprite.color = new Color(0.45f, 1f, 0.9f, original.a);
        yield return new WaitForSeconds(0.35f);
        if (sprite != null) sprite.color = original;
    }

    private Health GetHoveredTarget()
    {
        if (Mouse.current == null) return null;
        Vector2 screenPosition = Mouse.current.position.ReadValue();
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null)
        {
            var pointer = new PointerEventData(eventSystem) { position = screenPosition };
            pointerHits.Clear();
            eventSystem.RaycastAll(pointer, pointerHits);
            foreach (RaycastResult hit in pointerHits)
            {
                if (!(hit.module is GraphicRaycaster)) continue;
                HealthBarTarget bar = hit.gameObject.GetComponentInParent<HealthBarTarget>();
                return bar != null && bar.isActiveAndEnabled ? bar.Target : null;
            }
        }

        Camera camera = Camera.main;
        if (camera == null) return null;
        Vector2 worldPosition = camera.ScreenToWorldPoint(screenPosition);
        foreach (Collider2D hit in Physics2D.OverlapPointAll(worldPosition))
        {
            Health health = hit.GetComponentInParent<Health>();
            if (health == selfHealth || (health != null && health.GetComponent<PartyMember>() != null))
                return health;
        }
        foreach (PartyMember member in FindObjectsByType<PartyMember>(FindObjectsInactive.Exclude))
        {
            Health health = member.GetComponent<Health>();
            if (IsOverCharacter(health, worldPosition)) return health;
        }
        if (IsOverCharacter(selfHealth, worldPosition)) return selfHealth;
        return null;
    }

    private static bool IsOverCharacter(Health health, Vector2 worldPosition)
    {
        if (health == null) return false;
        SpriteRenderer sprite = health.GetComponentInChildren<SpriteRenderer>();
        if (sprite == null) return false;
        Vector3 point = new Vector3(worldPosition.x, worldPosition.y, sprite.bounds.center.z);
        return sprite.bounds.Contains(point);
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
