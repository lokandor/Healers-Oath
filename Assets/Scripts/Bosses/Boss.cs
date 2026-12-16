using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class Boss : MonoBehaviour
{
    [SerializeField] private BossData data;
    [SerializeField, Tooltip("Preferred target for tank-targeted abilities.")]
    private Health tank;
    [SerializeField, Tooltip("Optional combat footprint. Defaults to the bounds of the boss sprite.")]
    private Collider2D meleeFootprint;
    [SerializeField, Tooltip("Material for the red ground markers, e.g. Sprite-Lit-Default.")]
    private Material telegraphMaterial;
    [SerializeField, Min(0f), Tooltip("Pause after each ability, in seconds.")]
    private float globalCooldown = 1f;

    [Header("Cast bar (OnGUI placeholder until the HUD card)")]
    [SerializeField] private Vector2 castBarSize = new Vector2(120f, 14f);
    [SerializeField, Tooltip("World units from the boss's center to the cast bar below it.")]
    private float castBarOffset = 0.9f;
    [SerializeField] private Color castBarColor = new Color(1f, 0.6f, 0.1f);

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
    private int phaseIndex;
    private float fightStartedAt;
    private float nextAbilityAt;
    private readonly Dictionary<BossAbility, float> readyAt = new Dictionary<BossAbility, float>();

    private string castName;
    private float castEndsAt;
    private float castDuration;

    private BossPhase CurrentPhase => data.phases[phaseIndex];
    private float Speed => CurrentPhase.speedMultiplier * RunSelection.BossSpeedMultiplier;
    private float HealthPercent => 100f * health.CurrentHP / health.MaxHP;
    private bool IsCasting => Time.time < castEndsAt;

    private void Awake()
    {
        health = GetComponent<Health>();
        UseRunBoss();
        if (meleeFootprint != null || !TryGetComponent(out SpriteRenderer renderer) || renderer.sprite == null) return;

        Bounds spriteBounds = renderer.sprite.bounds;
        BoxCollider2D footprint = gameObject.AddComponent<BoxCollider2D>();
        footprint.isTrigger = true;
        footprint.offset = spriteBounds.center;
        footprint.size = spriteBounds.size;
        meleeFootprint = footprint;
    }

    // In a dungeon run the boss comes from the run; the Inspector's data is the fallback.
    private void UseRunBoss()
    {
        if (DungeonRun.CurrentBoss != null) data = DungeonRun.CurrentBoss;
        if (data != null && data.sprite != null && TryGetComponent(out SpriteRenderer renderer))
            renderer.sprite = data.sprite;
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

    private void Update()
    {
        if (PauseMenu.IsPaused || !IsFighting) return;

        bool hasNextPhase = phaseIndex + 1 < data.phases.Count;
        if (hasNextPhase && data.phases[phaseIndex + 1].ShouldStart(HealthPercent, Time.time - fightStartedAt))
            EnterPhase(phaseIndex + 1);

        if (Time.time < nextAbilityAt) return;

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
        Health meleeTarget = null;
        if (ability.RequiresMeleeTarget)
        {
            meleeTarget = ChooseMeleeTarget(ability.meleeRange);
            if (meleeTarget == null) return false;
        }

        readyAt[ability] = Time.time + ability.cooldown / Speed;
        castName = ability.displayName;
        castDuration = ability.castTime / Speed;
        castEndsAt = Time.time + castDuration;
        nextAbilityAt = castEndsAt + globalCooldown / Speed;
        StartCoroutine(RunWaves(ability, castDuration, meleeTarget));
        return true;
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
            ability.Hit(target);
        }
    }

    // Targets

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
            return healer != null && healer.CurrentHP > 0
                ? new List<Health> { healer } : new List<Health>();
        }

        List<Health> alive = PartyMember.AliveMembers();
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
        return Vector2.Distance(transform.position, member.transform.position);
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
        if (!IsFighting || Camera.main == null) return;

        Vector2 aboveBoss = ScreenPoint(Vector3.up * castBarOffset);
        Vector2 belowBoss = ScreenPoint(Vector3.down * castBarOffset);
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
        if (!IsCasting) return;

        float progress = 1f - (castEndsAt - Time.time) / castDuration;
        DrawBox(bar, new Color(0f, 0f, 0f, 0.7f));
        DrawBox(new Rect(bar.x, bar.y, bar.width * progress, bar.height), castBarColor);
        GUI.Label(bar, castName, centered);
    }

    // Screen y counts up from the bottom, GUI y counts down from the top.
    private Vector2 ScreenPoint(Vector3 offsetFromBoss)
    {
        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + offsetFromBoss);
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
