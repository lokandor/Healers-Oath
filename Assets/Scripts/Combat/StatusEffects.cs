using System.Collections.Generic;
using UnityEngine;

// Keeps track of the status effects on one unit (player, party member or boss).
public class StatusEffects : MonoBehaviour
{
    // One effect that is currently on this unit.
    [System.Serializable]
    public class ActiveEffect
    {
        public StatusEffect effect;
        public float timeLeft;
        public int stacks;
        public float timeToNextTick;
        public int remainingAbsorb;

        public int DamagePerTick => effect.damagePerTick * stacks;
    }

    // Everything that is on the unit right now. The UI can read this list to draw icons.
    public List<ActiveEffect> active = new List<ActiveEffect>();

    public long RemainingAbsorb
    {
        get
        {
            if (!isActiveAndEnabled) return 0;

            long total = 0;
            foreach (ActiveEffect current in active)
            {
                if (current != null && current.effect != null && current.timeLeft > 0f && current.remainingAbsorb > 0)
                    total += current.remainingAbsorb;
            }
            return total;
        }
    }

    // debuff feedback for party members
    private static readonly Color DebuffPulse = new Color(0.35f, 0.9f, 0.25f);
    private const float LandShakeSeconds = 0.3f;
    private const float LandShake = 0.08f;
    private const float TickShakeSeconds = 0.15f;
    private const float TickShake = 0.05f;

    private PartyMember member;
    private SpriteFeedback feedback;
    private Health ownerHealth;

    private void Awake()
    {
        member = GetComponent<PartyMember>();
        if (member != null) feedback = SpriteFeedback.On(this);

        // The player carries effects on both the movement root and its health child.
        ownerHealth = GetComponentInChildren<Health>(true);
        if (ownerHealth != null) ownerHealth.Died += ClearOnDeath;
    }

    private void OnDestroy()
    {
        if (ownerHealth != null) ownerHealth.Died -= ClearOnDeath;
    }

    private void ClearOnDeath(Health _)
    {
        active.Clear();
        if (feedback != null) feedback.Pulse(false, DebuffPulse);
    }

    private bool ShowsFeedback => feedback != null && member.Alive;

    // Puts the effect on the unit. If it is already there, the duration starts again
    // and one stack is added (up to the effect's maxStacks).
    public void Apply(StatusEffect effect)
    {
        if (effect == null || (ownerHealth != null && ownerHealth.CurrentHP <= 0)) return;
        ActiveEffect existing = Find(effect);

        if (existing != null)
        {
            existing.timeLeft = effect.duration;
            existing.stacks = Mathf.Min(existing.stacks + 1, effect.maxStacks);
            int absorb = Mathf.Max(0, effect.absorbAmount);
            existing.remainingAbsorb = Mathf.Min(existing.remainingAbsorb + absorb, absorb * existing.stacks);
        }
        else
        {
            ActiveEffect added = new ActiveEffect();
            added.effect = effect;
            added.timeLeft = effect.duration;
            added.stacks = 1;
            added.timeToNextTick = effect.tickInterval;
            added.remainingAbsorb = Mathf.Max(0, effect.absorbAmount);
            active.Add(added);
        }

        if (effect.isHarmful && ShowsFeedback) feedback.Shake(LandShakeSeconds, LandShake);

        if (effect.lethalStacks > 0 && GetStacks(effect) >= effect.lethalStacks)
        {
            Remove(effect);
            Health health = GetComponent<Health>();
            if (health != null) health.Kill();
        }
    }

    public int AbsorbDamage(int damage)
    {
        int remaining = Mathf.Max(0, damage);
        for (int i = 0; i < active.Count && remaining > 0; i++)
        {
            ActiveEffect current = active[i];
            if (current.effect == null || current.timeLeft <= 0f || current.remainingAbsorb <= 0)
                continue;

            int absorbed = Mathf.Min(remaining, current.remainingAbsorb);
            current.remainingAbsorb -= absorbed;
            remaining -= absorbed;
            if (current.remainingAbsorb == 0 && current.effect.absorbAmount > 0)
            {
                active.RemoveAt(i);
                i--;
            }
        }
        return remaining;
    }

    // Takes the effect off the unit (for dispel).
    public void Remove(StatusEffect effect)
    {
        ActiveEffect existing = Find(effect);
        if (existing != null)
        {
            active.Remove(existing);
        }
    }

    public bool HasDispellableHarmful()
    {
        return FindDispellableHarmful() != null;
    }

    public StatusEffect DispelOneHarmful()
    {
        ActiveEffect chosen = FindDispellableHarmful();
        if (chosen == null) return null;

        active.Remove(chosen);
        return chosen.effect;
    }

    public bool Has(StatusEffect effect)
    {
        return Find(effect) != null;
    }

    // Returns 0 if the unit doesn't have the effect.
    public int GetStacks(StatusEffect effect)
    {
        ActiveEffect existing = Find(effect);
        if (existing == null)
        {
            return 0;
        }
        return existing.stacks;
    }

    // True if any effect on the unit stops it from moving (root, stun).
    public bool BlocksMovement()
    {
        foreach (ActiveEffect current in active)
        {
            if (current.effect.blocksMovement)
            {
                return true;
            }
        }
        return false;
    }

    // True if any effect on the unit stops it from casting (stun).
    public bool BlocksCasting()
    {
        foreach (ActiveEffect current in active)
        {
            if (current.effect.blocksCasting)
            {
                return true;
            }
        }
        return false;
    }

    public float CastSpeedMultiplier()
    {
        int percent = 100;
        foreach (ActiveEffect current in active)
            if (current.effect != null && current.timeLeft > 0f)
                percent += current.effect.castSpeedPercentPerStack * current.stacks;
        return Mathf.Clamp(percent / 100f, 0.1f, 3f);
    }

    public float ManaCostMultiplier()
    {
        int percent = 100;
        foreach (ActiveEffect current in active)
            if (current.effect != null && current.timeLeft > 0f)
                percent += current.effect.manaCostPercentPerStack * current.stacks;
        return Mathf.Clamp(percent / 100f, 0.1f, 5f);
    }

    public float HealingReceivedMultiplier()
    {
        int percent = 100;
        foreach (ActiveEffect current in active)
            if (current.effect != null && current.timeLeft > 0f)
                percent += current.effect.healingReceivedPercentPerStack * current.stacks;
        return Mathf.Clamp(percent / 100f, 0f, 3f);
    }

    private void Update()
    {
        if (PauseMenu.IsPaused) return;

        // Go backwards so we can remove finished effects while looping.
        for (int i = active.Count - 1; i >= 0; i--)
        {
            ActiveEffect current = active[i];

            // Only count time while the effect is active, including its final tick.
            if (current.effect.damagePerTick > 0 || current.effect.healingPerTick > 0)
            {
                current.timeToNextTick -= Mathf.Min(Time.deltaTime, Mathf.Max(0f, current.timeLeft));
                while (current.timeToNextTick <= 0f)
                {
                    current.timeToNextTick += Mathf.Max(0.01f, current.effect.tickInterval);
                    ApplyTick(current);
                    // A tick can clear every effect on death or consume an earlier shield.
                    i = active.IndexOf(current);
                    if (i < 0) return;
                }
            }

            // Remove the effect when its time is up.
            current.timeLeft -= Time.deltaTime;
            if (current.timeLeft <= 0f)
            {
                active.RemoveAt(i);
                if (current.effect.jumpsWhenExpired) JumpToNearestAlly(current.effect);
            }
        }

        if (feedback != null) feedback.Pulse(ShowsFeedback && HasHarmful(), DebuffPulse);
    }

    private bool HasHarmful()
    {
        foreach (ActiveEffect current in active)
            if (current.effect != null && current.effect.isHarmful && current.timeLeft > 0f) return true;
        return false;
    }

    // jumps to the closest ally that doesn't have it yet
    private void JumpToNearestAlly(StatusEffect effect)
    {
        if (GetComponent<PartyMember>() == null) return;

        Health nearest = null;
        float nearestDistance = effect.jumpRange > 0f ? effect.jumpRange : float.PositiveInfinity;
        foreach (Health ally in PartyMember.AliveMembers())
        {
            if (ally.gameObject == gameObject) continue;
            StatusEffects allyEffects = ally.GetComponent<StatusEffects>();
            if (allyEffects != null && allyEffects.Has(effect)) continue;

            float distance = Vector2.Distance(GetComponent<PartyMember>().BodyCenter, ally.GetComponent<PartyMember>().BodyCenter);
            if (distance > nearestDistance) continue;
            nearest = ally;
            nearestDistance = distance;
        }
        if (nearest == null) return;

        StatusEffects receiver = nearest.GetComponent<StatusEffects>();
        if (receiver == null) receiver = nearest.gameObject.AddComponent<StatusEffects>();
        receiver.Apply(effect);
    }

    private void ApplyTick(ActiveEffect current)
    {
        Health health = GetComponent<Health>();
        if (health == null || !health.isActiveAndEnabled || health.CurrentHP <= 0) return;
        if (member != null && !member.Alive) return;

        health.Damage(current.DamagePerTick);
        if (current.effect.damagePerTick > 0 && ShowsFeedback) feedback.Shake(TickShakeSeconds, TickShake);
        if (health.CurrentHP > 0)
            health.Heal(current.effect.healingPerTick * current.stacks);
    }

    private ActiveEffect Find(StatusEffect effect)
    {
        foreach (ActiveEffect current in active)
        {
            if (current.effect == effect)
            {
                return current;
            }
        }
        return null;
    }

    private ActiveEffect FindDispellableHarmful()
    {
        ActiveEffect chosen = null;
        foreach (ActiveEffect current in active)
        {
            if (current.effect == null || !current.effect.isHarmful
                || !current.effect.isDispellable || current.timeLeft <= 0f) continue;
            if (chosen == null || current.timeLeft < chosen.timeLeft) chosen = current;
        }
        return chosen;
    }
}
