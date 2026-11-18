using UnityEngine;

// One reusable operation performed by a spell on every resolved target.
public abstract class SpellEffect : ScriptableObject
{
    public abstract void Apply(GameObject caster, Health target);
}
