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
[RequireComponent(typeof(TimedCast))]
public class SpellCaster : MonoBehaviour
{
    public const int SlotCount = 7;

    [SerializeField, Min(0f)] private float globalCooldownDuration = 1.5f;
    [SerializeField] private Transform partyRoot;
    [SerializeField] private Health selfHealth;

    private readonly Dictionary<Spell, float> cooldownEndsAt = new Dictionary<Spell, float>();
    private readonly List<Health> resolvedTargets = new List<Health>();
    private readonly List<Health> partyCandidates = new List<Health>();
    private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
    private CrowdControl crowdControl;
    private Mana mana;
    private StatusEffects ownEffects;
    private TimedCast timedCast;
    private SongCast songCast;
    private float globalCooldownEndsAt;
    private Health currentTarget;
    private SpellSlotUI rangePreviewSlot;
    private SpriteRenderer selectedSprite;
    private Color selectedSpriteColor;

    public event Action<Spell> SpellCast;

    public float GlobalCooldownRemaining => Mathf.Max(0f, globalCooldownEndsAt - Time.time);
    public Health CurrentTarget => IsLiving(currentTarget) ? currentTarget : null;
    public bool IsCasting => timedCast.Active || (songCast != null && songCast.Active);
    public float CastProgress => timedCast.Progress;
    public float CastSpeed => ownEffects != null ? ownEffects.CastSpeedMultiplier() : 1f;
    public bool CanKeepCasting => (selfHealth == null || IsLiving(selfHealth))
        && (crowdControl == null || crowdControl.CanCast);
    internal bool UsesMana => mana != null && mana.enabled;

    private void Awake()
    {
        crowdControl = GetComponent<CrowdControl>();
        mana = GetComponent<Mana>();
        ownEffects = GetComponent<StatusEffects>();
        timedCast = GetComponent<TimedCast>();
        songCast = GetComponent<SongCast>();
        if (selfHealth == null) selfHealth = GetComponent<Health>();
        if (selfHealth == null) selfHealth = GetComponentInChildren<Health>();
    }

    private void Update()
    {
        if (PauseMenu.IsPaused) return;
        UpdateTargetSelection();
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
        return spell.CastTime / CastSpeed;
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

    internal bool CanAffordMana(Spell spell) => !UsesMana || mana.CanAfford(GetManaCost(spell));

    internal void BeginRangePreview(SpellSlotUI slot) => rangePreviewSlot = slot;

    internal void EndRangePreview(SpellSlotUI slot)
    {
        if (rangePreviewSlot == slot) rangePreviewSlot = null;
    }

    internal bool IsInPreviewRange(Health target)
    {
        Spell preview = rangePreviewSlot != null ? rangePreviewSlot.Spell : null;
        if (preview == null) preview = timedCast.Spell ?? songCast?.Spell;
        if (preview != null && preview.TargetType == SpellTargetType.Self) return target == selfHealth;

        return IsWithinRange(target, preview != null ? preview.Range : Spell.DefaultRange);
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
        if (spell != null && songCast != null && songCast.Spell == spell
            && songCast.Spell.Scaling == SongScaling.Endless)
        {
            songCast.Finish();
            failure = SpellCastFailure.None;
            return true;
        }

        if (!PrepareCast(spell, primaryTarget, out failure))
        {
            if (failure == SpellCastFailure.OutOfMana && mana != null) mana.ShowOutOfMana();
            return false;
        }

        if (spell is SongSpell song && songCast != null)
        {
            songCast.Begin(song, primaryTarget);
            return true;
        }
        if (spell.CastTime > 0f)
        {
            timedCast.Begin(spell, primaryTarget);
            return true;
        }

        return CompleteCast(spell, 1f, out failure);
    }

    // Ends a cast that took time. Songs start their cooldown even when nothing is left to affect.
    public bool FinishCast(Spell spell, Health primaryTarget, float scale)
    {
        resolvedTargets.Clear();
        if (ResolveTargets(spell, primaryTarget, out _)) return CompleteCast(spell, scale, out _);
        if (spell is SongSpell) StartCooldown(spell);
        return false;
    }

    // Applies a spell right away without a cooldown, as each note of a song does.
    public void ApplyNow(Spell spell, Health primaryTarget, float scale)
    {
        resolvedTargets.Clear();
        if (!ResolveTargets(spell, primaryTarget, out _)) return;
        foreach (Health target in resolvedTargets) spell.Apply(target, scale);
    }

    public Health FindLowestAlly(Spell spell)
    {
        resolvedTargets.Clear();
        if (!ResolveTargets(spell, null, out _)) return null;
        Health lowest = null;
        foreach (Health target in resolvedTargets)
            if (lowest == null || (float)target.CurrentHP / target.MaxHP
                < (float)lowest.CurrentHP / lowest.MaxHP) lowest = target;
        return lowest;
    }

    private bool CompleteCast(Spell spell, float scale, out SpellCastFailure failure)
    {
        if (UsesMana && !mana.TrySpend(GetManaCost(spell)))
        {
            failure = SpellCastFailure.OutOfMana;
            mana.ShowOutOfMana();
            return false;
        }

        if (scale > 0f)
        {
            foreach (Health target in resolvedTargets)
            {
                spell.Apply(target, scale);
                if (spell.DispelsHarmful && Application.isPlaying)
                    StartCoroutine(FlashDispelTarget(target));
            }
        }

        StartCooldown(spell);
        SpellCast?.Invoke(spell);
        failure = SpellCastFailure.None;
        return true;
    }

    private void StartCooldown(Spell spell)
    {
        float now = Time.time;
        cooldownEndsAt[spell] = now + spell.Cooldown;
        globalCooldownEndsAt = now + Mathf.Max(0f, globalCooldownDuration);
    }

    public void CancelCast()
    {
        if (timedCast != null) timedCast.Cancel();
        if (songCast != null) songCast.Cancel();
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
        if (!CanAffordMana(spell))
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
                if (!IsWithinRange(primaryTarget, spell.Range))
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
                if (!IsWithinRange(primaryTarget, spell.Range))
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
            case SpellTargetType.Area:
                CollectPartyTargets(spell.Range);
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

    private void CollectPartyTargets(float range)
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

        AddPartyTarget(selfHealth, range);
        foreach (Health candidate in partyCandidates)
            AddPartyTarget(candidate, range);
    }

    private void AddPartyTarget(Health target, float range)
    {
        if (!IsLiving(target) || resolvedTargets.Contains(target)) return;
        if (!IsWithinRange(target, range)) return;
        resolvedTargets.Add(target);
    }

    private bool IsWithinRange(Health target, float range)
    {
        return target != null && (target == selfHealth
            || ((Vector2)(target.transform.position - transform.position)).sqrMagnitude <= range * range);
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
}
