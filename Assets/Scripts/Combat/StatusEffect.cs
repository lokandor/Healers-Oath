using UnityEngine;

// One status effect (a DoT, a buff, a debuff...), saved as an asset.
// Create one in the Project window: right-click > Create > Healer's Oath > Status Effect.
[CreateAssetMenu(menuName = "Healer's Oath/Status Effect")]
public class StatusEffect : ScriptableObject
{
    public string displayName;
    [SerializeField, TextArea(2, 4)] private string description;
    public Sprite icon;

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    public string Description => description;

    // How long the effect stays on the unit, in seconds.
    public float duration = 6f;

    public bool isHarmful = true;
    public bool isDispellable = true;

    // How many times the effect can stack on one unit.
    public int maxStacks = 1;

    // Damage over time: every tickInterval seconds the unit loses damagePerTick HP per stack.
    // Leave damagePerTick at 0 for effects that deal no damage.
    [Min(0.01f)] public float tickInterval = 1f;
    [Min(0)] public int damagePerTick = 0;
    [Min(0), Tooltip("HP restored each tick per stack. Set damagePerTick to zero for a healing-only effect.")]
    public int healingPerTick = 0;

    [Min(0), Tooltip("Damage absorbed when this effect is applied. Zero disables the shield.")]
    public int absorbAmount = 0;

    // Crowd control: a root blocks movement, a stun blocks movement and casting.
    public bool blocksMovement = false;
    public bool blocksCasting = false;

    [Range(-90, 100), Tooltip("Cast speed change per stack, in percent.")]
    public int castSpeedPercentPerStack;

    [Range(-90, 200), Tooltip("Spell mana cost change per stack, in percent.")]
    public int manaCostPercentPerStack;

    [Range(-100, 100), Tooltip("Healing received change per stack, in percent. -50 = heals do half.")]
    public int healingReceivedPercentPerStack;

    [Min(0), Tooltip("The unit dies when the effect reaches this many stacks. 0 = never.")]
    public int lethalStacks;

    [Tooltip("When the effect runs out without being dispelled, it jumps to the nearest other party member.")]
    public bool jumpsWhenExpired;
    [Min(0f), Tooltip("How far it can jump, in world units. 0 = any distance.")]
    public float jumpRange;
}
