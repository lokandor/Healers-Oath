using UnityEngine;
using UnityEngine.InputSystem;

// Only for test scenes: F1 = root, F2 = stun, F3 = knockback.
// Add it to the Player in the Movement scene, not to the Player prefab.
[RequireComponent(typeof(PlayerMovement))]
public class MovementDebugControls : MonoBehaviour
{
    // Drag the Root and Stun assets here in the Inspector.
    [SerializeField] private StatusEffect rootEffect;
    [SerializeField] private StatusEffect stunEffect;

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

        // This is how a spell would notice that it has to cancel its cast.
        if (movement.IsMoving && !wasMoving)
        {
            Debug.Log("Started moving: a cast would be cancelled here");
        }
        wasMoving = movement.IsMoving;
    }
}
