using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CrowdControl))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D body;
    private CrowdControl crowdControl;
    private Health health;
    private InputAction moveAction;
    private Vector2 input;

    private Vector2 knockbackVelocity;
    private float knockbackEndTime;

    // reads the keys directly so casts cancel right away
    public bool IsMoving => isActiveAndEnabled && !IsDead && !PauseMenu.IsPaused
        && Time.time >= knockbackEndTime && crowdControl.CanMove && ReadMoveInput() != Vector2.zero;

    private bool IsDead => health != null && health.CurrentHP <= 0;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        crowdControl = GetComponent<CrowdControl>();
        health = GetComponentInChildren<Health>(true);
        if (health != null) health.Died += StopOnDeath;

        // WASD, arrows or gamepad
        moveAction = InputSystem.actions.FindAction("Player/Move");
    }

    private void OnDestroy()
    {
        if (health != null) health.Died -= StopOnDeath;
    }

    private void StopOnDeath(Health _)
    {
        input = Vector2.zero;
        knockbackEndTime = 0f;
        body.linearVelocity = Vector2.zero;
    }

    private void Update()
    {
        input = IsDead || PauseMenu.IsPaused ? Vector2.zero : ReadMoveInput();
    }

    private Vector2 ReadMoveInput() => moveAction.ReadValue<Vector2>();

    private void FixedUpdate()
    {
        if (IsDead)
        {
            body.linearVelocity = Vector2.zero;
        }
        else if (Time.time < knockbackEndTime)
        {
            body.linearVelocity = knockbackVelocity;
        }
        else if (crowdControl.CanMove)
        {
            body.linearVelocity = input * moveSpeed;
        }
        else
        {
            // rooted or stunned
            body.linearVelocity = Vector2.zero;
        }
    }

    // pushes the player away
    public void Knockback(Vector2 direction, float distance, float seconds)
    {
        if (IsDead) return;
        knockbackVelocity = direction.normalized * (distance / seconds);
        knockbackEndTime = Time.time + seconds;
    }
}
