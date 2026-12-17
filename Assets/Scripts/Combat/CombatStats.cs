using System.Collections.Generic;
using UnityEngine;

public sealed class CombatSnapshot
{
    public static readonly CombatSnapshot Empty = new CombatSnapshot(0, 0, 0, 0f, 0,
        new List<string>());

    public int HealingDone { get; }
    public int Overheal { get; }
    public int ManaSpent { get; }
    public float FightSeconds { get; }
    public int Deaths { get; }
    public IReadOnlyList<string> DeathLog { get; }
    public float Hps => FightSeconds > 0f ? HealingDone / FightSeconds : 0f;

    public CombatSnapshot(int healingDone, int overheal, int manaSpent, float fightSeconds,
        int deaths, List<string> deathLog)
    {
        HealingDone = healingDone;
        Overheal = overheal;
        ManaSpent = manaSpent;
        FightSeconds = fightSeconds;
        Deaths = deaths;
        DeathLog = new List<string>(deathLog);
    }

    public static CombatSnapshot Sum(IEnumerable<CombatSnapshot> fights)
    {
        int healing = 0, overheal = 0, mana = 0, deaths = 0;
        float seconds = 0f;
        var log = new List<string>();
        foreach (CombatSnapshot fight in fights)
        {
            healing += fight.HealingDone;
            overheal += fight.Overheal;
            mana += fight.ManaSpent;
            seconds += fight.FightSeconds;
            deaths += fight.Deaths;
            log.AddRange(fight.DeathLog);
        }
        return new CombatSnapshot(healing, overheal, mana, seconds, deaths, log);
    }
}

public class CombatStats : MonoBehaviour
{
    public static CombatSnapshot LastRun { get; private set; } = CombatSnapshot.Empty;

    private readonly Dictionary<Health, string> tracked = new Dictionary<Health, string>();
    private readonly List<string> deathLog = new List<string>();
    private SpellCaster caster;
    private float startedAt;
    private int healingDone;
    private int overheal;
    private int manaSpent;
    private int deaths;

    private void Awake()
    {
        LastRun = CombatSnapshot.Empty;
    }

    private void Start()
    {
        startedAt = Time.time;
        caster = FindAnyObjectByType<SpellCaster>();
        if (caster != null)
        {
            Register(caster.GetComponentInChildren<Health>(), "Healer");
            caster.SpellCast += OnSpellCast;
        }

        int companion = 0;
        foreach (PartyMember member in FindObjectsByType<PartyMember>())
        {
            Health health = member.GetComponent<Health>();
            if (health == null || tracked.ContainsKey(health)) continue;
            companion++;
            Register(health, member.name == "PartyMember" ? "Companion " + companion : member.name);
        }
    }

    private void OnDestroy()
    {
        if (caster != null) caster.SpellCast -= OnSpellCast;
        foreach (Health health in tracked.Keys)
        {
            if (health == null) continue;
            health.Healed -= OnHealed;
            health.Died -= OnDied;
        }
    }

    private void Register(Health health, string label)
    {
        if (health == null || tracked.ContainsKey(health)) return;
        tracked.Add(health, label);
        health.Healed += OnHealed;
        health.Died += OnDied;
    }

    private void OnHealed(Health target, int restored, int wasted)
    {
        healingDone += restored;
        overheal += wasted;
    }

    private void OnDied(Health target)
    {
        deaths++;
        int elapsed = Mathf.FloorToInt(Time.time - startedAt);
        deathLog.Add(string.Format("{0:00}:{1:00}  {2}", elapsed / 60, elapsed % 60,
            tracked.TryGetValue(target, out string label) ? label : target.name));
    }

    private void OnSpellCast(Spell spell)
    {
        // Counts successful casts' base costs until the mana resource is in this branch.
        if (spell != null) manaSpent += spell.ManaCost;
    }

    public void Finish()
    {
        LastRun = new CombatSnapshot(healingDone, overheal, manaSpent,
            Mathf.Max(0f, Time.time - startedAt), deaths, deathLog);
    }
}
