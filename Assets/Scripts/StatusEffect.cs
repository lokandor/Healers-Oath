using UnityEngine;

// One status effect (a DoT, a buff, a debuff...), saved as an asset.
// Create one in the Project window: right-click > Create > Healer's Oath > Status Effect.
[CreateAssetMenu(menuName = "Healer's Oath/Status Effect")]
public class StatusEffect : ScriptableObject
{
    public string displayName;
    public Sprite icon;

    // How long the effect stays on the unit, in seconds.
    public float duration = 6f;

    public bool isHarmful = true;
    public bool isDispellable = true;

    // How many times the effect can stack on one unit.
    public int maxStacks = 1;

    // Damage over time: every tickInterval seconds the unit loses damagePerTick HP per stack.
    // Leave damagePerTick at 0 for effects that deal no damage.
    public float tickInterval = 1f;
    public int damagePerTick = 0;

    // Crowd control: a root blocks movement, a stun blocks movement and casting.
    public bool blocksMovement = false;
    public bool blocksCasting = false;
}
