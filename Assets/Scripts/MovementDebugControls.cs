using UnityEngine;
using UnityEngine.InputSystem;

// Only for test scenes: F1 = root, F2 = stun, F3 = knockback.
// Add it to the Player in the Movement scene, not to the Player prefab.
[RequireComponent(typeof(PlayerMovement))]
public class MovementDebugControls : MonoBehaviour
{
    private PlayerMovement movement;
    private CrowdControl crowdControl;
    private bool wasMoving;

    private void Start()
    {
        movement = GetComponent<PlayerMovement>();
        crowdControl = GetComponent<CrowdControl>();
    }

    private void Update()
    {
        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            crowdControl.Root(2f);
            Debug.Log("Rooted for 2 seconds");
        }

        if (Keyboard.current.f2Key.wasPressedThisFrame)
        {
            crowdControl.Stun(2f);
            Debug.Log("Stunned for 2 seconds");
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
