using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class BossPhase
{
    public string name = "Phase";
    [Range(0f, 100f), Tooltip("Starts when the boss drops below this HP %. 0 = not used.")]
    public float startsBelowHealthPercent;
    [Min(0f), Tooltip("Starts this many seconds into the fight. 0 = not used.")]
    public float startsAfterSeconds;
    [Tooltip("Optional. Used once, right when the phase starts.")]
    public BossAbility onEnter;
    [Tooltip("Top of the list = highest priority. Put the auto attack last.")]
    public List<BossAbility> abilities = new List<BossAbility>();
    [Min(0.1f), Tooltip("1.5 = cooldowns and casts are 50% faster.")]
    public float speedMultiplier = 1f;

    public bool ShouldStart(float healthPercent, float fightTime)
    {
        bool lowEnoughHealth = startsBelowHealthPercent > 0f && healthPercent < startsBelowHealthPercent;
        bool lateEnough = startsAfterSeconds > 0f && fightTime >= startsAfterSeconds;
        return lowEnoughHealth || lateEnough;
    }
}

[CreateAssetMenu(menuName = "Healer's Oath/Boss Data")]
public class BossData : ScriptableObject
{
    public string displayName = "Boss";
    [Tooltip("Optional. Empty = keep the sprite already on the Boss object.")]
    public Sprite sprite;
    [Tooltip("Optional. Idle as the default state, plus Attack and Death triggers.")]
    public RuntimeAnimatorController animations;
    [Min(0), Tooltip("0 = keep the HP set on the Boss object.")]
    public int maxHealth;
    [Tooltip("The fight starts in the first phase and moves down the list, never back.")]
    public List<BossPhase> phases = new List<BossPhase>();
}
