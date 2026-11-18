using UnityEngine;

[CreateAssetMenu(menuName = "Healer's Oath/Spell Effects/Apply Status Effect")]
public class ApplyStatusEffectSpellEffect : SpellEffect
{
    [SerializeField] private StatusEffect statusEffect;

    public StatusEffect StatusEffect => statusEffect;

    public override void Apply(GameObject caster, Health target)
    {
        if (target == null || statusEffect == null) return;

        StatusEffects receiver = target.GetComponent<StatusEffects>();
        if (receiver == null) receiver = target.gameObject.AddComponent<StatusEffects>();
        receiver.Apply(statusEffect);
    }
}
