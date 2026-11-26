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
    [SerializeField] private Vector2 castBarSize = new Vector2(320f, 26f);
    [SerializeField] private float castBarDistanceFromTop = 40f;
    [SerializeField] private Color castBarColor = new Color(1f, 0.6f, 0.1f);

    public string DisplayName => data != null ? data.displayName : name;
    public BossPhase CurrentPhase => data.phases[phaseIndex];
    public string CastName { get; private set; }
    public bool IsCasting => Time.time < castEndsAt;
    public float CastProgress => castDuration <= 0f ? 1f : 1f - (castEndsAt - Time.time) / castDuration;
    public bool IsFighting => enabled && health.CurrentHP > 0;

    private Health health;
    private int phaseIndex;
    private float fightStartedAt;
    private float nextAbilityAt;
    private float castEndsAt;
    private float castDuration;
    private readonly Dictionary<BossAbility, float> readyAt = new Dictionary<BossAbility, float>();

    private float Speed => CurrentPhase.speedMultiplier;
    private float HealthPercent => 100f * health.CurrentHP / health.MaxHP;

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
        if (!IsFighting) return;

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
        castDuration = ability.castTime / Speed;
        castEndsAt = Time.time + castDuration;
        nextAbilityAt = castEndsAt + globalCooldown / Speed;
        CastName = ability.displayName;
        StartCoroutine(RunWaves(ability));
    }

    private IEnumerator RunWaves(BossAbility ability)
    {
        float telegraphTime = ability.castTime / Speed;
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
        foreach (Health target in targets)
            if (IsFighting && target != null && target.CurrentHP > 0) ability.Hit(target);
    }

    private void SpawnTelegraphs(BossAbility ability, List<Health> targets, float duration)
    {
        Vector2 bossPosition = transform.position;
        bool startsAtBoss = ability.shape == AoeShape.Cone
            || ability.shape == AoeShape.Line
            || ability.placement == AoePlacement.AtBoss;

        foreach (Vector2 spot in ChooseSpots(ability, targets))
        {
            Vector2 origin = startsAtBoss ? bossPosition : spot;
            float angle = AngleFromBoss(spot);
            AoeTelegraph.Spawn(this, ability, origin, angle, duration, telegraphMaterial);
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

    private List<Health> ChooseTargets(BossAbility ability)
    {
        List<Health> alive = PartyMember.AliveMembers();
        if (alive.Count == 0) return alive;

        switch (ability.target)
        {
            case BossTarget.Tank:
                return new List<Health> { CurrentTank(alive) };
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

    private Health CurrentTank(List<Health> alive)
    {
        if (tank != null && alive.Contains(tank)) return tank;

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
            if ((float)member.CurrentHP / member.MaxHP < (float)lowest.CurrentHP / lowest.MaxHP) lowest = member;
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

    private void OnGUI()
    {
        if (!IsFighting) return;

        Rect bar = new Rect((Screen.width - castBarSize.x) / 2f, castBarDistanceFromTop, castBarSize.x, castBarSize.y);
        GUIStyle centered = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

        Rect title = new Rect(bar.x, bar.y - castBarSize.y, bar.width, castBarSize.y);
        GUI.Label(title, DisplayName + " - " + CurrentPhase.name, centered);

        if (!IsCasting) return;

        Rect filled = new Rect(bar.x, bar.y, bar.width * CastProgress, bar.height);
        DrawBox(bar, new Color(0f, 0f, 0f, 0.7f));
        DrawBox(filled, castBarColor);
        GUI.Label(bar, CastName, centered);
    }

    private static void DrawBox(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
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
}
