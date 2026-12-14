using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class Boss : MonoBehaviour
{
    [SerializeField] private BossData data;
    [SerializeField, Tooltip("Empty = the party member closest to the boss.")]
    private Health tank;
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

        BossAbility ability = NextReadyAbility();
        if (ability != null) Use(ability);
    }

    private void EnterPhase(int index)
    {
        phaseIndex = index;
        readyAt.Clear();
        foreach (BossAbility ability in CurrentPhase.abilities)
            if (ability != null) readyAt[ability] = Time.time + ability.firstUseAfter / Speed;

        if (CurrentPhase.onEnter != null) Use(CurrentPhase.onEnter);
    }

    private BossAbility NextReadyAbility()
    {
        foreach (BossAbility ability in CurrentPhase.abilities)
            if (ability != null && Time.time >= readyAt[ability]) return ability;
        return null;
    }

    private void Use(BossAbility ability)
    {
        readyAt[ability] = Time.time + ability.cooldown / Speed;
        castName = ability.displayName;
        castDuration = ability.castTime / Speed;
        castEndsAt = Time.time + castDuration;
        nextAbilityAt = castEndsAt + globalCooldown / Speed;
        StartCoroutine(RunWaves(ability, castDuration));
    }

    private IEnumerator RunWaves(BossAbility ability, float telegraphTime)
    {
        for (int wave = 0; wave < ability.waves; wave++)
        {
            if (wave > 0) yield return new WaitForSeconds(ability.waveInterval / Speed);
            if (!IsFighting) yield break;

            List<Health> targets = ChooseTargets(ability);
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

        foreach (Health target in targets)
            if (target != null && target.CurrentHP > 0) ability.Hit(target);
    }

    // Targets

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
                Vector2 aim = targets.Count > 0 ? (Vector2)targets[0].transform.position : bossPosition + Vector2.right;
                for (int i = 0; i < ability.count; i++)
                    spots.Add(bossPosition + Rotate(aim - bossPosition, i * ability.angleStep));
                break;

            case AoePlacement.OnTargets:
                foreach (Health target in targets)
                    spots.Add(target.transform.position);
                break;

            case AoePlacement.RandomInArena:
                for (int i = 0; i < ability.count; i++)
                    spots.Add(bossPosition + Random.insideUnitCircle * ability.arenaRadius);
                break;
        }
        return spots;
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
