using UnityEngine;

// A cast bar that fills over the spell's cast time. Moving, stun or silence cancels it.
[RequireComponent(typeof(SpellCaster))]
public class TimedCast : MonoBehaviour
{
    [SerializeField] private Vector2 barSize = new Vector2(120f, 14f);
    [SerializeField] private float barOffset = 0.9f;
    [SerializeField] private Color barColor = new Color(0.35f, 0.85f, 1f);

    private SpellCaster caster;
    private PlayerMovement movement;
    private Spell spell;
    private Health target;
    private float progress;
    private Vector3 startPosition;

    public bool Active => spell != null;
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

    private void OnGUI()
    {
        if (spell == null || Camera.main == null) return;

        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.down * barOffset);
        Rect bar = new Rect(screen.x - barSize.x / 2f, Screen.height - screen.y, barSize.x, barSize.y);
        GuiDraw.Box(bar, new Color(0f, 0f, 0f, 0.7f));
        GuiDraw.Box(new Rect(bar.x, bar.y, bar.width * Progress, bar.height), barColor);
        GuiDraw.Label(bar, spell.DisplayName, Mathf.RoundToInt(barSize.y * 0.8f), Color.white);
    }
}
