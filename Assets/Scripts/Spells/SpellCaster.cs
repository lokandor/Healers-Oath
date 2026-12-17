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
    private const float GroundIndicatorWidth = 0.1f;
    private const int GroundIndicatorSegments = 64;
    private static readonly Color GroundInRangeColor = new Color(0.35f, 1f, 0.65f);
    private static readonly Color GroundOutOfRangeColor = new Color(1f, 0.35f, 0.25f);

    [SerializeField, Min(0f)] private float globalCooldownDuration = 1.5f;
    [SerializeField] private Transform partyRoot;
    [SerializeField] private Health selfHealth;
    [SerializeField] private Material groundTargetMaterial;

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
    private Spell pendingGroundSpell;
    private int groundAimStartedFrame;
    private LineRenderer groundTargetIndicator;
    private float groundIndicatorRadius = -1f;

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

    private void LateUpdate()
    {
        if (pendingGroundSpell == null)
        {
            if (!PauseMenu.IsPaused) UpdateTargetSelection();
            return;
        }

        Mouse mouse = Mouse.current;
        if (PauseMenu.IsPaused || !CanKeepCasting || mouse == null || mouse.rightButton.wasPressedThisFrame)
        {
            CancelGroundTargeting();
            return;
        }

        Camera camera = Camera.main;
        var ground = new Plane(Vector3.forward, transform.position);
        Ray ray = camera != null ? camera.ScreenPointToRay(mouse.position.ReadValue()) : default;
        if (camera == null || !ground.Raycast(ray, out float distance))
        {
            if (groundTargetIndicator != null) groundTargetIndicator.enabled = false;
            return;
        }

        Vector3 position = ray.GetPoint(distance);
        ShowGroundTargetIndicator(position, pendingGroundSpell.GroundRadius,
            IsWithinRange((Vector2)position, pendingGroundSpell.Range));

        if (groundAimStartedFrame == Time.frameCount || !mouse.leftButton.wasPressedThisFrame) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(mouse.deviceId)) return;

        TryCast(pendingGroundSpell, null, (Vector2)position, out _);
    }

    private void ShowGroundTargetIndicator(Vector3 position, float radius, bool inRange)
    {
        if (groundTargetIndicator == null)
        {
            var marker = new GameObject("Ground Target Indicator");
            marker.transform.SetParent(transform, true);
            groundTargetIndicator = marker.AddComponent<LineRenderer>();
            groundTargetIndicator.sharedMaterial = groundTargetMaterial;
            groundTargetIndicator.useWorldSpace = false;
            groundTargetIndicator.alignment = LineAlignment.TransformZ;
            groundTargetIndicator.loop = true;
            groundTargetIndicator.widthMultiplier = GroundIndicatorWidth;
            groundTargetIndicator.sortingOrder = -40;
            groundTargetIndicator.positionCount = GroundIndicatorSegments;
            groundIndicatorRadius = -1f;
        }

        if (groundIndicatorRadius != radius)
        {
            for (int i = 0; i < GroundIndicatorSegments; i++)
            {
                float angle = 2f * Mathf.PI * i / GroundIndicatorSegments;
                groundTargetIndicator.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
            }
            groundIndicatorRadius = radius;
        }

        groundTargetIndicator.startColor = groundTargetIndicator.endColor =
            inRange ? GroundInRangeColor : GroundOutOfRangeColor;
        groundTargetIndicator.transform.position = position;
        groundTargetIndicator.enabled = true;
    }

    private void CancelGroundTargeting()
    {
        pendingGroundSpell = null;
        if (groundTargetIndicator != null) groundTargetIndicator.enabled = false;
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
        if (songCast != null && !songCast.AllowsSpellShortcut(spell)) return false;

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

    public bool TryCast(Spell spell, Health primaryTarget, out SpellCastFailure failure) =>
        TryCast(spell, primaryTarget, null, out failure);

    private bool TryCast(Spell spell, Health primaryTarget, Vector2? groundTarget, out SpellCastFailure failure)
    {
        if (!PauseMenu.IsPaused && spell != null && songCast != null && songCast.Spell == spell
            && !songCast.IsMoving
            && songCast.Spell.Scaling == SongScaling.Endless)
        {
            songCast.Finish();
            failure = SpellCastFailure.None;
            return true;
        }

        if (!PrepareCast(spell, primaryTarget, groundTarget, out failure))
        {
            if (failure == SpellCastFailure.OutOfMana && mana != null) mana.ShowOutOfMana();
            return false;
        }

        if (spell.RequiresGroundTarget && !groundTarget.HasValue)
        {
            pendingGroundSpell = spell;
            groundAimStartedFrame = Time.frameCount;
            return true;
        }

        CancelGroundTargeting();
        if (spell is SongSpell song && songCast != null)
        {
            songCast.Begin(song, primaryTarget);
            return true;
        }
        if (spell.CastTime > 0f)
        {
            timedCast.Begin(spell, primaryTarget, groundTarget);
            return true;
        }

        return CompleteCast(spell, 1f, out failure);
    }

    // Ends a cast that took time. Songs start their cooldown even when nothing is left to affect.
    public bool FinishCast(Spell spell, Health primaryTarget, float scale, Vector2? groundTarget = null)
    {
        resolvedTargets.Clear();
        if (ResolveTargets(spell, primaryTarget, out _, groundTarget)) return CompleteCast(spell, scale, out _);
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

    internal void StartCooldown(Spell spell)
    {
        float now = Time.time;
        cooldownEndsAt[spell] = now + spell.Cooldown;
        globalCooldownEndsAt = now + Mathf.Max(0f, globalCooldownDuration);
    }

    public void CancelCast()
    {
        CancelGroundTargeting();
        if (timedCast != null) timedCast.Cancel();
        if (songCast != null) songCast.Cancel();
    }

    public bool CanCast(Spell spell, Health primaryTarget, out SpellCastFailure failure)
    {
        return PrepareCast(spell, primaryTarget, null, out failure);
    }

    private bool PrepareCast(Spell spell, Health primaryTarget, Vector2? groundTarget, out SpellCastFailure failure)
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
        if ((crowdControl != null && !crowdControl.CanCast)
            || (spell is SongSpell && songCast != null && songCast.IsMoving))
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

        if ((!spell.RequiresGroundTarget || groundTarget.HasValue)
            && !ResolveTargets(spell, primaryTarget, out failure, groundTarget)) return false;
        if (!CanAffordMana(spell))
        {
            failure = SpellCastFailure.OutOfMana;
            return false;
        }
        failure = SpellCastFailure.None;
        return true;
    }

    private bool ResolveTargets(Spell spell, Health primaryTarget, out SpellCastFailure failure,
        Vector2? groundTarget = null)
    {
        if (spell.RequiresGroundTarget)
        {
            if (!groundTarget.HasValue)
            {
                failure = SpellCastFailure.InvalidTarget;
                return false;
            }
            if (!IsWithinRange(groundTarget.Value, spell.Range))
            {
                failure = SpellCastFailure.OutOfRange;
                return false;
            }

            CollectPartyTargets(spell.GroundRadius, groundTarget.Value);
            // A valid ground placement commits the cast even if the circle is empty.
            failure = SpellCastFailure.None;
            return true;
        }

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

    private void CollectPartyTargets(float radius, Vector2? groundCenter = null)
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

        Vector2 center = groundCenter ?? (Vector2)transform.position;
        float radiusSquared = radius * radius;
        if (groundCenter.HasValue)
            AddPartyTarget(selfHealth, center, radiusSquared);
        else if (IsLiving(selfHealth))
            resolvedTargets.Add(selfHealth);

        foreach (Health candidate in partyCandidates)
            AddPartyTarget(candidate, center, radiusSquared);
    }

    private void AddPartyTarget(Health target, Vector2 center, float radiusSquared)
    {
        if (!IsLiving(target) || resolvedTargets.Contains(target)) return;
        if (((Vector2)target.transform.position - center).sqrMagnitude > radiusSquared) return;
        resolvedTargets.Add(target);
    }

    private bool IsWithinRange(Health target, float range)
    {
        return target != null && (target == selfHealth || IsWithinRange((Vector2)target.transform.position, range));
    }

    private bool IsWithinRange(Vector2 position, float range) =>
        (position - (Vector2)transform.position).sqrMagnitude <= range * range;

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
