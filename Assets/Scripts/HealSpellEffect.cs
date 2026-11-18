using UnityEngine;

[CreateAssetMenu(menuName = "Healer's Oath/Spell Effects/Heal")]
public class HealSpellEffect : SpellEffect
{
    [SerializeField, Min(1)] private int amount = 10;

    public int Amount => Mathf.Max(1, amount);

    public override void Apply(GameObject caster, Health target)
    {
        if (target != null) target.Heal(Amount);
    }

    private void OnValidate()
    {
        amount = Mathf.Max(1, amount);
    }
}
