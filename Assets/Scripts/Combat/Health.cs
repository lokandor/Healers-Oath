using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHP = 100;
    public int MaxHP => Mathf.Max(1, maxHP);

    [SerializeField] private RectTransform hpImage;

    public int CurrentHP { get; private set; }

    public event System.Action Changed;
    public event System.Action<Health, int, int> Healed;
    public event System.Action<Health> Died;

    private Vector3 fullBarScale;

    private void Awake()
    {
        CurrentHP = MaxHP;
        if (hpImage != null)
        {
            fullBarScale = hpImage.localScale;

            // Keep the bar in place while moving its pivot to the left edge.
            Vector3 leftEdge = hpImage.TransformPoint(new Vector3(hpImage.rect.xMin, 0f, 0f));
            hpImage.pivot = new Vector2(0f, hpImage.pivot.y);
            hpImage.position += leftEdge
                - hpImage.TransformPoint(new Vector3(hpImage.rect.xMin, 0f, 0f));
        }

        UpdateHealthBar();
    }

    // Changes the maximum and fills up to it. Bosses use it to take their HP from BossData.
    public void SetMaxHP(int value)
    {
        maxHP = Mathf.Max(1, value);
        CurrentHP = MaxHP;
        // Before Awake the bar's full size isn't known yet; Awake draws it then.
        if (fullBarScale != Vector3.zero) UpdateHealthBar();
        Changed?.Invoke();
    }

    public void Heal(int amount)
    {
        if (amount <= 0) return;

        PartyMember member = GetComponent<PartyMember>();
        if (member != null && !member.Alive) return;

        StatusEffects effects = GetComponent<StatusEffects>();
        if (effects != null && effects.isActiveAndEnabled)
            amount = Mathf.RoundToInt(amount * effects.HealingReceivedMultiplier());
        if (amount <= 0) return;

        int restored = Mathf.Min(amount, MaxHP - CurrentHP);
        CurrentHP += restored;
        UpdateHealthBar();
        Healed?.Invoke(this, restored, amount - restored);
        Changed?.Invoke();
    }

    public bool Revive(int healthPercent)
    {
        PartyMember member = GetComponent<PartyMember>();
        if (member == null || !member.isActiveAndEnabled || member.Alive || CurrentHP > 0)
            return false;

        int restoredHP = Mathf.CeilToInt(MaxHP * Mathf.Clamp(healthPercent, 1, 100) / 100f);
        CurrentHP = Mathf.Clamp(restoredHP, 1, MaxHP);
        member.Alive = true;
        UpdateHealthBar();
        Changed?.Invoke();
        return true;
    }

    public void Damage(int amount)
    {
        if (amount <= 0 || CurrentHP <= 0) return;

        StatusEffects effects = GetComponent<StatusEffects>();
        if (effects != null && effects.isActiveAndEnabled)
            amount = effects.AbsorbDamage(amount);
        if (amount <= 0) return;

        LoseHP(amount);
    }

    // Instant death that shields can't absorb, e.g. a lethal debuff stack.
    public void Kill()
    {
        if (CurrentHP > 0) LoseHP(CurrentHP);
    }

    private void LoseHP(int amount)
    {
        CurrentHP -= Mathf.Min(amount, CurrentHP);

        if (CurrentHP == 0)
        {
            PartyMember member = GetComponent<PartyMember>();
            if (member != null) member.Alive = false;
            Died?.Invoke(this);
        }

        UpdateHealthBar();
        Changed?.Invoke();
    }

    // Pass 30 to deal 30% of maximum HP, regardless of current HP.
    public void DamagePercent(int percentage)
    {
        int amount = Mathf.RoundToInt(MaxHP * (Mathf.Clamp(percentage, 0, 100) / 100f));
        Damage(amount);
    }

    private void UpdateHealthBar()
    {
        if (hpImage == null) return;

        hpImage.localScale = new Vector3(
            fullBarScale.x * CurrentHP / MaxHP,
            fullBarScale.y,
            fullBarScale.z);
    }
}
