using UnityEngine;
using UnityEngine.InputSystem;

// Only for test scenes: F1 = root, F2 = stun, F3 = knockback,
// F4 = silence, F7 = Chill. Add it to a scene Player, not the prefab.
[RequireComponent(typeof(PlayerMovement))]
public class MovementDebugControls : MonoBehaviour
{
    // Assign effects in the test scene Inspector.
    [SerializeField] private StatusEffect rootEffect;
    [SerializeField] private StatusEffect stunEffect;
    [SerializeField] private StatusEffect silenceEffect;
    [SerializeField] private StatusEffect chillEffect;

    private PlayerMovement movement;
    private StatusEffects statusEffects;
    private bool wasMoving;

    private void Start()
    {
        movement = GetComponent<PlayerMovement>();
        statusEffects = GetComponent<StatusEffects>();
    }

    private void Update()
    {
        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            statusEffects.Apply(rootEffect);
            Debug.Log("Rooted for " + rootEffect.duration + " seconds");
        }

        if (Keyboard.current.f2Key.wasPressedThisFrame)
        {
            statusEffects.Apply(stunEffect);
            Debug.Log("Stunned for " + stunEffect.duration + " seconds");
        }

        if (Keyboard.current.f3Key.wasPressedThisFrame)
        {
            movement.Knockback(Vector2.down, 3f, 0.25f);
            Debug.Log("Knocked back");
        }

        if (silenceEffect != null && Keyboard.current.f4Key.wasPressedThisFrame)
        {
            statusEffects.Apply(silenceEffect);
            Debug.Log("Silenced for " + silenceEffect.duration + " seconds");
        }

        if (chillEffect != null && Keyboard.current.f7Key.wasPressedThisFrame)
        {
            statusEffects.Apply(chillEffect);
            Debug.Log("Chill stacks: " + statusEffects.GetStacks(chillEffect));
        }

        if (movement.IsMoving && !wasMoving)
        {
            Debug.Log("Started moving");
        }
        wasMoving = movement.IsMoving;
    }
}
