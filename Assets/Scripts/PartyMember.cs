using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class PartyMember : MonoBehaviour
{
    [SerializeField] private bool alive = true;

    // Setting Alive allows healing again; it does not restore HP by itself.
    public bool Alive
    {
        get => alive;
        set => alive = value;
    }

    private HealthBarTarget bar;

    public static List<Health> AliveMembers()
    {
        List<Health> alive = new List<Health>();
        foreach (PartyMember member in FindObjectsByType<PartyMember>())
        {
            Health health = member.GetComponent<Health>();
            if (member.isActiveAndEnabled && member.Alive && health.CurrentHP > 0)
                alive.Add(health);
        }
        return alive;
    }

    private void Start()
    {
        PartyHealthBars panel = FindAnyObjectByType<PartyHealthBars>();
        if (panel == null)
        {
            Debug.LogError("No PartyHealthBars component found in the scene.", this);
            return;
        }

        bar = panel.CreateBar(GetComponent<Health>());
    }

    private void OnDestroy()
    {
        if (bar != null) Destroy(bar.gameObject);
    }
}
