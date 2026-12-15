using UnityEngine;

// Casts a spell over its cast time; CastBar shows it. Moving, stun or silence cancels it.
public class TimedCast : MonoBehaviour
{
    private SpellCaster caster;
    private PlayerMovement movement;
    private Spell spell;
    private Health target;
    private float progress;
    private Vector3 startPosition;

    public bool Active => spell != null;
    public Spell Spell => spell;
    public float Progress => spell != null && spell.CastTime > 0f
        ? Mathf.Clamp01(progress / spell.CastTime) : 0f;

    private void Awake()
    {
        caster = GetComponent<SpellCaster>();
        movement = GetComponent<PlayerMovement>();
    }

    public void Begin(Spell newSpell, Health newTarget)
    {
        spell = newSpell;
        target = newTarget;
        progress = 0f;
        startPosition = transform.position;
    }

    public void Cancel()
    {
        spell = null;
        target = null;
        progress = 0f;
    }

    private void Update()
    {
        if (spell == null || PauseMenu.IsPaused) return;
        if (!caster.CanKeepCasting || (movement != null && movement.IsMoving)
            || Vector2.Distance(startPosition, transform.position) > 0.01f)
        {
            Cancel();
            return;
        }

        progress += Time.deltaTime * caster.CastSpeed;
        if (progress < spell.CastTime) return;

        Spell completed = spell;
        Health completedTarget = target;
        Cancel();
        caster.FinishCast(completed, completedTarget, 1f);
    }
}
