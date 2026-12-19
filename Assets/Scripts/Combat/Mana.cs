using System;
using UnityEngine;

public class Mana : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxMana = 100;
    [SerializeField, Min(0f)] private float regenPerSecond = 2.5f;

    private Health health;
    private float outOfManaUntil;

    public int MaxMana => Mathf.Max(1, maxMana);
    public float CurrentMana { get; private set; }
    public float RegenPerSecond => Mathf.Max(0f, regenPerSecond);
    public event Action Changed;

    private void Awake()
    {
        health = GetComponent<Health>();
        if (health == null) health = GetComponentInChildren<Health>();
        CurrentMana = MaxMana;
    }

    private void Update()
    {
        if (health != null && health.CurrentHP <= 0) return;
        Restore(RegenPerSecond * Time.deltaTime);
    }

    public bool CanAfford(int cost)
    {
        return CurrentMana >= Mathf.Max(0, cost);
    }

    public bool TrySpend(int cost)
    {
        if (!CanAfford(cost)) return false;
        Drain(Mathf.Max(0, cost));
        return true;
    }

    public void Drain(float amount)
    {
        if (amount <= 0f) return;
        float remaining = Mathf.Max(0f, CurrentMana - amount);
        if (Mathf.Approximately(remaining, CurrentMana)) return;
        CurrentMana = remaining;
        Changed?.Invoke();
    }

    public void Restore(float amount)
    {
        if (amount <= 0f) return;
        float restored = Mathf.Min(MaxMana, CurrentMana + amount);
        if (Mathf.Approximately(restored, CurrentMana)) return;
        CurrentMana = restored;
        Changed?.Invoke();
    }

    public void ShowOutOfMana()
    {
        outOfManaUntil = Time.unscaledTime + 2f;
        Debug.Log("Out of mana", this);
    }

    private void OnGUI()
    {
        if (PauseMenu.IsPaused) return;
        GameFont.UseInGUI();
        float scale = GameFont.GUIScale;
        Rect bar = new Rect(Screen.width / 2f - 120f * scale, Screen.height - 100f * scale, 240f * scale, 20f * scale);
        DrawBox(bar, new Color(0f, 0f, 0f, 0.75f));
        DrawBox(new Rect(bar.x, bar.y, bar.width * CurrentMana / MaxMana, bar.height),
            new Color(0.2f, 0.45f, 1f));

        GUIStyle centered = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(13f * scale)
        };
        centered.normal.textColor = Color.white;
        GUI.Label(bar, "Mana " + Mathf.CeilToInt(CurrentMana) + " / " + MaxMana, centered);

        if (Time.unscaledTime < outOfManaUntil)
            GUI.Label(new Rect(bar.x, bar.y - 27f * scale, bar.width, 25f * scale), "Out of mana", centered);
    }

    private static void DrawBox(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void OnValidate()
    {
        maxMana = Mathf.Max(1, maxMana);
        regenPerSecond = Mathf.Max(0f, regenPerSecond);
    }
}
