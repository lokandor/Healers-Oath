using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class Boss : MonoBehaviour
{
    private const float InstantTargetHighlightDuration = 0.45f;

    [SerializeField] private BossData data;
    [SerializeField, Tooltip("Preferred target for tank-targeted abilities.")]
    private Health tank;
    [SerializeField, Tooltip("Optional combat footprint. Defaults to the bounds of the boss sprite.")]
    private Collider2D meleeFootprint;
    [SerializeField, Tooltip("Material for the red ground markers, e.g. Sprite-Lit-Default.")]
    private Material telegraphMaterial;
    [SerializeField, Min(0f), Tooltip("Pause after each ability, in seconds.")]
    private float globalCooldown = 1f;
    [SerializeField, Min(0f)] private float castShake = 0.08f;
    [SerializeField, Min(0f)] private float attackLunge = 0.3f;

    [Header("Cast bar (OnGUI placeholder until the HUD card)")]
    [SerializeField] private Vector2 castBarSize = new Vector2(120f, 14f);
    [SerializeField, Tooltip("World units between the boss sprite and its name above / cast bar below.")]
    private float castBarOffset = 0.2f;
    [SerializeField] private Color castBarColor = new Color(1f, 0.6f, 0.1f);
    [SerializeField, Min(0.1f), Tooltip("Seconds an instant ability's name stays under the boss.")]
    private float calloutDuration = 1.5f;

    public bool IsFighting => enabled && health.CurrentHP > 0;
    public string DisplayName => data != null ? data.displayName : name;
    internal Collider2D MeleeFootprint => meleeFootprint != null && meleeFootprint.isActiveAndEnabled ? meleeFootprint : null;
    internal Bounds MeleeBounds => MeleeFootprint != null ? MeleeFootprint.bounds : new Bounds(transform.position, Vector3.zero);

    internal float MeleeDistance(Vector2 center, float radius)
    {
        Collider2D footprint = MeleeFootprint;
        Vector2 closest = footprint != null ? footprint.ClosestPoint(center) : (Vector2)transform.position;
        return Mathf.Max(0f, Vector2.Distance(center, closest) - radius);
    }

    internal float MeleeDistance(CircleCollider2D hitbox)
        => hitbox != null && hitbox.isActiveAndEnabled
            ? MeleeDistance(hitbox.transform.TransformPoint(hitbox.offset), PartyMember.HitboxRadius(hitbox))
            : float.PositiveInfinity;

    private Health health;
    private SpriteFeedback feedback;
    private BossMovement movement;
    private bool movementAbilityActive;
    private AoeTelegraph landingTelegraph;
    // used to place the name and cast bar
    private Bounds body = new Bounds(Vector3.zero, Vector3.one);
    private int phaseIndex;
    private float fightStartedAt;
    private float nextAbilityAt;
    private readonly Dictionary<BossAbility, float> readyAt = new Dictionary<BossAbility, float>();
    private readonly Dictionary<Health, float> targetHighlightEndsAt = new Dictionary<Health, float>();

    private string castName;
    private float castEndsAt;
    private float castDuration;
    private string calloutText;
    private float calloutEndsAt;

    private BossPhase CurrentPhase => data.phases[phaseIndex];
    private float Speed => CurrentPhase.speedMultiplier * RunSelection.BossSpeedMultiplier;
    private float HealthPercent => 100f * health.CurrentHP / health.MaxHP;
    private bool IsCasting => Time.time < castEndsAt;
    private float CastProgress => castDuration > 0f ? Mathf.Clamp01(1f - (castEndsAt - Time.time) / castDuration) : 1f;

    private void Awake()
    {
        health = GetComponent<Health>();
        feedback = SpriteFeedback.On(this);
        if (!TryGetComponent(out movement)) movement = gameObject.AddComponent<BossMovement>();
        UseRunBoss();
        if (!TryGetComponent(out SpriteRenderer renderer) || renderer.sprite == null) return;

        body = renderer.sprite.bounds;
        // solid copy of the body so the player can't walk over the boss
        BoxCollider2D blocker = gameObject.AddComponent<BoxCollider2D>();
        blocker.offset = body.center;
        blocker.size = body.size;
        if (meleeFootprint != null) return;
        BoxCollider2D footprint = gameObject.AddComponent<BoxCollider2D>();
        footprint.isTrigger = true;
        footprint.offset = body.center;
        footprint.size = body.size;
        meleeFootprint = footprint;
    }

    // in a dungeon run, use that run's boss
    private void UseRunBoss()
    {
        if (DungeonRun.CurrentBoss != null) data = DungeonRun.CurrentBoss;
        if (data == null) return;
        if (data.maxHealth > 0) health.SetMaxHP(data.maxHealth);
        if (data.sprite != null && TryGetComponent(out SpriteRenderer renderer))
        {
            renderer.sprite = data.sprite;
            renderer.color = Color.white; // remove the placeholder's red tint
        }
    }

    private void Start()
    {
        if (data == null || data.phases.Count == 0)
        {
            Debug.LogError("Boss needs a BossData with at least one phase.", this);
            enabled = false;
            return;
        }

        fightStartedAt = Time.time;
        EnterPhase(0);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        movementAbilityActive = false;
        CompleteLandingTelegraph(false);
        targetHighlightEndsAt.Clear();
        if (feedback != null) feedback.HoldShake(0f);
        if (movement != null) movement.Cancel();
    }

    private void Update()
    {
        // shake while casting
        bool shaking = !PauseMenu.IsPaused && IsFighting && IsCasting;
        feedback.HoldShake(shaking ? castShake * (0.4f + 0.6f * CastProgress) : 0f);
        if (PauseMenu.IsPaused || !IsFighting || movement.IsMoving || movementAbilityActive) return;

        bool hasNextPhase = phaseIndex + 1 < data.phases.Count;
        if (hasNextPhase && data.phases[phaseIndex + 1].ShouldStart(HealthPercent, Time.time - fightStartedAt))
            EnterPhase(phaseIndex + 1);

        if (movementAbilityActive || Time.time < nextAbilityAt) return;

        foreach (BossAbility ability in CurrentPhase.abilities)
            if (ability != null && Time.time >= readyAt[ability] && TryUse(ability)) break;
    }

    private void EnterPhase(int index)
    {
        phaseIndex = index;
        readyAt.Clear();
        foreach (BossAbility ability in CurrentPhase.abilities)
            if (ability != null) readyAt[ability] = Time.time + ability.firstUseAfter / Speed;

        if (CurrentPhase.onEnter != null) TryUse(CurrentPhase.onEnter);
    }

    private bool TryUse(BossAbility ability)
    {
        if (ability.movementType != BossMovementType.None) return TryUseMovement(ability);

        Health meleeTarget = null;
        if (ability.RequiresMeleeTarget)
        {
            meleeTarget = ChooseMeleeTarget(ability.meleeRange);
            if (meleeTarget == null) return false;
        }
        else if (ability.targetsBelowHealthPercent > 0f && ChooseTargets(ability).Count == 0)
        {
            return false;
        }

        readyAt[ability] = Time.time + ability.cooldown / Speed;
        castName = ability.displayName;
        castDuration = ability.castTime / Speed;
        castEndsAt = Time.time + castDuration;
        nextAbilityAt = castEndsAt + globalCooldown / Speed;
        StartCoroutine(RunWaves(ability, castDuration, meleeTarget));
        return true;
    }

    private bool TryUseMovement(BossAbility ability)
    {
        if (ability.waves < 1 || !movement.isActiveAndEnabled ||
            !TryPlanMovement(ability, out List<Health> targets, out Vector2 destination)) return false;

        float speed = Speed;
        readyAt[ability] = Time.time + ability.cooldown / speed;
        movementAbilityActive = true;
        StartCoroutine(RunMovementWaves(ability, speed, targets, destination));
        return true;
    }

    private bool TryPlanMovement(BossAbility ability, out List<Health> targets, out Vector2 destination)
    {
        targets = ChooseTargets(ability);
        destination = transform.position;
        if (ability.movementDestination == BossMovementDestination.RandomInArena)
        {
            if (ability.targetsBelowHealthPercent > 0f && targets.Count == 0) return false;
            bool hasHitEffect = ability.damage > 0 || ability.manaDrain > 0 || ability.statusEffects.Count > 0;
            if (!hasHitEffect) targets.Clear();
            return movement.TryChooseRandomDestination(ability.minimumMovementDistance,
                ability.maximumMovementDistance, out destination);
        }

        foreach (Health target in targets)
        {
            if (!TryChooseLanding(ability, target, out destination)) continue;
            targets = new List<Health> { target };
            return true;
        }
        return false;
    }

    private bool TryChooseLanding(BossAbility ability, Health target, out Vector2 destination)
        => movement.TryChooseTargetDestination(target, ability.minimumMovementDistance,
            ability.maximumMovementDistance, ability.landingOffset, out destination);

    private IEnumerator RunMovementWaves(BossAbility ability, float speed, List<Health> targets, Vector2 destination)
    {
        float travelTime = ability.movementType == BossMovementType.Teleport ? 0f : ability.movementDuration / speed;
        bool hasLandingArea = ability.shape != AoeShape.None;
        for (int wave = 0; wave < ability.waves; wave++)
        {
            if (wave > 0)
            {
                yield return new WaitForSeconds(ability.waveInterval / speed);
                if (!IsFighting) break;
                if (!TryPlanMovement(ability, out targets, out destination)) continue;
            }

            castName = ability.displayName;
            castDuration = ability.castTime / speed;
            castEndsAt = Time.time + castDuration;
            if (hasLandingArea)
                landingTelegraph = AoeTelegraph.Spawn(this, ability, destination, AngleFromBoss(destination),
                    castDuration + travelTime, telegraphMaterial, resolveOnArrival: true);
            else
                HighlightTargets(ability, targets, castDuration + travelTime);
            if (castDuration <= 0f && ability.announce) Announce(ability, targets);
            if (castDuration > 0f) yield return new WaitForSeconds(castDuration);
            if (!IsFighting) break;

            // Direct hits aim at the selected member's current position. Landing areas
            // stay at the original marked spot so the party can dodge them.
            if (!hasLandingArea && ability.movementDestination == BossMovementDestination.OnTarget &&
                !TryChooseLanding(ability, targets[0], out destination)) continue;

            if (!movement.TryMoveTo(destination, ability.movementType, travelTime, ability.leapHeight,
                requireExactDestination: true))
            {
                CompleteLandingTelegraph(false);
                continue;
            }
            while (movement.IsMoving && IsFighting) yield return null;
            if (!IsFighting) break;
            if (hasLandingArea)
            {
                CompleteLandingTelegraph(movement.ReachedDestination);
                continue;
            }
            if (!movement.ReachedDestination) continue;

            foreach (Health target in targets)
            {
                if (target == null || !target.isActiveAndEnabled || target.CurrentHP <= 0) continue;
                if (ability.RequiresMeleeTarget && TargetMeleeDistance(target) > ability.meleeRange) continue;
                ability.Hit(target, health);
            }
        }

        CompleteLandingTelegraph(false);
        movementAbilityActive = false;
        nextAbilityAt = Time.time + globalCooldown / speed;
    }

    private void CompleteLandingTelegraph(bool hit)
    {
        if (landingTelegraph != null) landingTelegraph.Complete(hit);
        landingTelegraph = null;
    }

    private IEnumerator RunWaves(BossAbility ability, float telegraphTime, Health firstMeleeTarget)
    {
        for (int wave = 0; wave < ability.waves; wave++)
        {
            if (wave > 0) yield return new WaitForSeconds(ability.waveInterval / Speed);
            if (!IsFighting) yield break;

            List<Health> targets;
            if (ability.RequiresMeleeTarget)
            {
                Health target = wave == 0 ? firstMeleeTarget : ChooseMeleeTarget(ability.meleeRange);
                if (target == null) continue;
                targets = new List<Health> { target };
            }
            else
            {
                targets = ChooseTargets(ability);
            }
            HighlightTargets(ability, targets, telegraphTime);
            // casts already show on the cast bar
            if (wave == 0 && telegraphTime <= 0f && ability.announce) Announce(ability, targets);
            // instant attacks lunge at the first target
            if (wave == 0 && telegraphTime <= 0f && targets.Count > 0 && targets[0] != null)
            {
                PartyMember member = targets[0].GetComponent<PartyMember>();
                Vector3 at = member != null ? member.BodyCenter : targets[0].transform.position;
                feedback.Lunge(at, attackLunge, 0.18f);
            }
            if (ability.shape == AoeShape.None)
                StartCoroutine(HitAfter(telegraphTime, ability, targets));
            else
                SpawnTelegraphs(ability, targets, telegraphTime);
        }
    }

    private IEnumerator HitAfter(float delay, BossAbility ability, List<Health> targets)
    {
        yield return new WaitForSeconds(delay);
        if (!IsFighting) yield break;

        if (ability.RequiresMeleeTarget) Physics2D.SyncTransforms();
        foreach (Health target in targets)
        {
            if (target == null || target.CurrentHP <= 0) continue;
            if (ability.RequiresMeleeTarget && TargetMeleeDistance(target) > ability.meleeRange) continue;
            ability.Hit(target, health);
        }
    }

    private void Announce(BossAbility ability, List<Health> targets)
    {
        if (targets.Count == 0)
        {
            if (ability.movementType != BossMovementType.None)
            {
                calloutText = ability.displayName;
                calloutEndsAt = Time.time + calloutDuration;
            }
            return;
        }

        List<string> names = new List<string>();
        if (ability.target == BossTarget.EveryMember &&
            (ability.movementType == BossMovementType.None || ability.movementDestination == BossMovementDestination.RandomInArena))
            names.Add("everyone");
        else
            foreach (Health target in targets)
                names.Add(target.TryGetComponent(out PartyMember member) ? member.DisplayName : target.name);

        calloutText = ability.displayName + " → " + string.Join(", ", names);
        calloutEndsAt = Time.time + calloutDuration;
    }

    // Targets

    internal bool IsHighlightingTarget(Health target)
    {
        return isActiveAndEnabled && IsFighting && target != null && target.isActiveAndEnabled
            && target.CurrentHP > 0 && targetHighlightEndsAt.TryGetValue(target, out float endTime)
            && Time.time < endTime;
    }

    private void HighlightTargets(BossAbility ability, List<Health> targets, float castTime)
    {
        float endTime = Time.time + (castTime > 0f ? castTime : InstantTargetHighlightDuration);
        if (ability.shape == AoeShape.None || ability.placement == AoePlacement.OnTargets)
        {
            foreach (Health target in targets) HighlightTarget(target, endTime);
        }
        else if (ability.placement == AoePlacement.AtBoss && targets.Count > 0
            && (ability.shape == AoeShape.Cone || ability.shape == AoeShape.Line))
        {
            HighlightTarget(targets[0], endTime);
        }
    }

    private void HighlightTarget(Health target, float endTime)
    {
        if (target == null) return;

        if (!targetHighlightEndsAt.TryGetValue(target, out float currentEnd) || endTime > currentEnd)
            targetHighlightEndsAt[target] = endTime;
    }

    private Health ChooseMeleeTarget(float range)
    {
        Physics2D.SyncTransforms();
        if (TargetMeleeDistance(tank) <= range) return tank;

        Health closestDps = null;
        float closestDistance = float.PositiveInfinity;
        foreach (Health candidate in PartyMember.AliveMembers())
        {
            PartyMember member = candidate.GetComponent<PartyMember>();
            PartyRole role = member.Role;
            if (role == PartyRole.Healer) continue;

            float distance = MeleeDistance(member.CombatHitbox);
            if (distance > range) continue;
            if (role == PartyRole.Tank) return candidate;
            if (distance >= closestDistance) continue;
            closestDps = candidate;
            closestDistance = distance;
        }
        return closestDps;
    }

    private float TargetMeleeDistance(Health target)
    {
        if (target == null || target.CurrentHP <= 0 || !target.TryGetComponent(out PartyMember member) ||
            !member.isActiveAndEnabled || !member.Alive || member.Role == PartyRole.Healer)
            return float.PositiveInfinity;

        return MeleeDistance(member.CombatHitbox);
    }

    private List<Health> ChooseTargets(BossAbility ability)
    {
        if (ability.target == BossTarget.Healer)
        {
            SpellCaster caster = FindAnyObjectByType<SpellCaster>();
            Health healer = caster != null ? caster.GetComponentInChildren<Health>() : null;
            return healer != null && healer.CurrentHP > 0 && IsLowEnough(ability, healer)
                ? new List<Health> { healer } : new List<Health>();
        }

        List<Health> alive = PartyMember.AliveMembers();
        alive.RemoveAll(member => !IsLowEnough(ability, member));
        if (alive.Count == 0) return alive;

        switch (ability.target)
        {
            case BossTarget.Tank:
                bool tankAlive = tank != null && alive.Contains(tank);
                return new List<Health> { tankAlive ? tank : Closest(alive) };
            case BossTarget.RandomMember:
                return PickRandom(alive, ability.count);
            case BossTarget.FurthestMember:
                return new List<Health> { Furthest(alive) };
            case BossTarget.LowestHealth:
                return new List<Health> { LowestHealth(alive) };
            default:
                return alive;
        }
    }

    private static bool IsLowEnough(BossAbility ability, Health member)
    {
        return ability.targetsBelowHealthPercent <= 0f
            || HealthFraction(member) * 100f < ability.targetsBelowHealthPercent;
    }

    private Health Closest(List<Health> alive)
    {
        Health closest = alive[0];
        foreach (Health member in alive)
            if (DistanceTo(member) < DistanceTo(closest)) closest = member;
        return closest;
    }

    private Health Furthest(List<Health> alive)
    {
        Health furthest = alive[0];
        foreach (Health member in alive)
            if (DistanceTo(member) > DistanceTo(furthest)) furthest = member;
        return furthest;
    }

    private static Health LowestHealth(List<Health> alive)
    {
        Health lowest = alive[0];
        foreach (Health member in alive)
            if (HealthFraction(member) < HealthFraction(lowest)) lowest = member;
        return lowest;
    }

    private static List<Health> PickRandom(List<Health> alive, int count)
    {
        List<Health> picked = new List<Health>();
        while (picked.Count < count && alive.Count > 0)
        {
            int index = Random.Range(0, alive.Count);
            picked.Add(alive[index]);
            alive.RemoveAt(index);
        }
        return picked;
    }

    private float DistanceTo(Health member)
    {
        Vector2 center = member.TryGetComponent(out PartyMember partyMember)
            ? partyMember.CombatCenter : (Vector2)member.transform.position;
        return Vector2.Distance(transform.position, center);
    }

    private static float HealthFraction(Health member)
    {
        return (float)member.CurrentHP / member.MaxHP;
    }

    // Telegraphs

    private void SpawnTelegraphs(BossAbility ability, List<Health> targets, float duration)
    {
        Vector2 bossPosition = transform.position;
        bool startsAtBoss = ability.shape == AoeShape.Cone
            || ability.shape == AoeShape.Line
            || ability.placement == AoePlacement.AtBoss;

        foreach (Vector2 spot in ChooseSpots(ability, targets))
        {
            Vector2 origin = startsAtBoss ? bossPosition : spot;
            AoeTelegraph.Spawn(this, ability, origin, AngleFromBoss(spot), duration, telegraphMaterial);
        }
    }

    private List<Vector2> ChooseSpots(BossAbility ability, List<Health> targets)
    {
        Vector2 bossPosition = transform.position;
        List<Vector2> spots = new List<Vector2>();

        switch (ability.placement)
        {
            case AoePlacement.AtBoss:
                Vector2 aim = targets.Count > 0 ? AimSpot(ability, targets[0]) : bossPosition + Vector2.right;
                for (int i = 0; i < ability.count; i++)
                    spots.Add(bossPosition + Rotate(aim - bossPosition, i * ability.angleStep));
                break;

            case AoePlacement.OnTargets:
                foreach (Health target in targets)
                    spots.Add(AimSpot(ability, target));
                break;

            case AoePlacement.RandomInArena:
                for (int i = 0; i < ability.count; i++)
                    spots.Add(bossPosition + Random.insideUnitCircle * ability.arenaRadius);
                break;
        }
        return spots;
    }

    private static Vector2 AimSpot(BossAbility ability, Health target)
    {
        if (ability.RequiresMeleeTarget && target.TryGetComponent(out PartyMember member) && member.CombatHitbox != null)
            return member.CombatHitbox.transform.TransformPoint(member.CombatHitbox.offset);

        return target.transform.position;
    }

    private float AngleFromBoss(Vector2 spot)
    {
        Vector2 direction = spot - (Vector2)transform.position;
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    private static Vector2 Rotate(Vector2 vector, float degrees)
    {
        return Quaternion.Euler(0f, 0f, degrees) * vector;
    }

    // Cast bar

    private void OnGUI()
    {
        if (PauseMenu.IsPaused) return;
        GameFont.UseInGUI();
        if (!IsFighting || Camera.main == null) return;

        Vector2 aboveBoss = ScreenPoint(new Vector3(body.center.x, body.max.y + castBarOffset));
        Vector2 belowBoss = ScreenPoint(new Vector3(body.center.x, body.min.y - castBarOffset));
        Rect title = new Rect(aboveBoss.x - castBarSize.x / 2f, aboveBoss.y - castBarSize.y, castBarSize.x, castBarSize.y);
        Rect bar = new Rect(belowBoss.x - castBarSize.x / 2f, belowBoss.y, castBarSize.x, castBarSize.y);
        GUIStyle centered = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(castBarSize.y * 0.8f),
            wordWrap = false,
            clipping = TextClipping.Overflow
        };

        GUI.Label(title, data.displayName + " - " + CurrentPhase.name, centered);
        if (!IsCasting)
        {
            DrawCallout(bar, centered);
            return;
        }

        float progress = CastProgress;
        DrawBox(bar, new Color(0f, 0f, 0f, 0.7f));
        DrawBox(new Rect(bar.x, bar.y, bar.width * progress, bar.height), castBarColor);
        GUI.Label(bar, castName, centered);
    }

    // fades out at the end
    private void DrawCallout(Rect rect, GUIStyle style)
    {
        float timeLeft = calloutEndsAt - Time.time;
        if (timeLeft <= 0f || string.IsNullOrEmpty(calloutText)) return;

        float alpha = Mathf.Clamp01(timeLeft / 0.4f);
        Color previous = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, alpha * 0.8f);
        GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), calloutText, style);
        GUI.color = new Color(castBarColor.r, castBarColor.g, castBarColor.b, alpha);
        GUI.Label(rect, calloutText, style);
        GUI.color = previous;
    }

    // Screen y counts up from the bottom, GUI y counts down from the top.
    private Vector2 ScreenPoint(Vector3 localPoint)
    {
        Vector3 screen = Camera.main.WorldToScreenPoint(transform.TransformPoint(localPoint));
        return new Vector2(screen.x, Screen.height - screen.y);
    }

    private static void DrawBox(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
