using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CrowdControl))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D body;
    private CrowdControl crowdControl;
    private InputAction moveAction;
    private Vector2 input;

    private Vector2 knockbackVelocity;
    private float knockbackEndTime;

    // True while the player walks on their own (not while rooted, stunned or knocked back).
    // Spells with a cast time check this and cancel the cast when it becomes true.
    public bool IsMoving { get; private set; }

    // Set while the Bard plays a song: the move keys play notes instead.
    // When released, keys still held from the song are ignored until let go.
    public bool HeldInPlace
    {
        get => heldInPlace;
        set
        {
            if (heldInPlace && !value) waitForKeyRelease = true;
            heldInPlace = value;
        }
    }

    private bool heldInPlace;
    private bool waitForKeyRelease;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        crowdControl = GetComponent<CrowdControl>();

        // "Move" action from Assets/Settings/InputSystem_Actions (WASD, arrow keys, gamepad stick).
        moveAction = InputSystem.actions.FindAction("Player/Move");
    }

    private void Update()
    {
        if (PauseMenu.IsPaused || HeldInPlace)
        {
            input = Vector2.zero;
            IsMoving = false;
            return;
        }

        input = moveAction.ReadValue<Vector2>();
        if (waitForKeyRelease)
        {
            if (input != Vector2.zero) input = Vector2.zero;
            else waitForKeyRelease = false;
        }

        bool knockedBack = Time.time < knockbackEndTime;
        IsMoving = input != Vector2.zero && crowdControl.CanMove && !knockedBack;
    }

    private void FixedUpdate()
    {
        if (Time.time < knockbackEndTime)
        {
            // Being knocked back: ignore the keys.
            body.linearVelocity = knockbackVelocity;
        }
        else if (crowdControl.CanMove)
        {
            body.linearVelocity = input * moveSpeed;
        }
        else
        {
            // Rooted or stunned.
            body.linearVelocity = Vector2.zero;
        }
    }

    // Pushes the player `distance` units in `direction` over `seconds`. Walls stop the push.
    public void Knockback(Vector2 direction, float distance, float seconds)
    {
        knockbackVelocity = direction.normalized * (distance / seconds);
        knockbackEndTime = Time.time + seconds;
    }
}
