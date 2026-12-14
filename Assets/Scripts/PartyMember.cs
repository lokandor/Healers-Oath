using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class PartyMember : MonoBehaviour
{
    [SerializeField] private bool alive = true;
    private readonly HashSet<AoeTelegraph> threateningAoes = new HashSet<AoeTelegraph>();

    public IReadOnlyCollection<AoeTelegraph> ThreateningAoes => threateningAoes;
    public event Action<AoeTelegraph, bool> AoeThreatChanged;

    internal bool CanTrackAoes => isActiveAndEnabled && Alive && !BelongsToPlayer(transform);

    // Setting Alive allows healing again; it does not restore HP by itself.
    public bool Alive
    {
        get => alive;
        set
        {
            if (alive == value) return;
            alive = value;
            RefreshAoeThreats();
        }
    }

    private HealthBarTarget bar;

    private void OnEnable() => RefreshAoeThreats();

    private void OnDisable() => RefreshAoeThreats();

    private void RefreshAoeThreats()
    {
        foreach (AoeTelegraph telegraph in AoeTelegraph.ActiveTelegraphs)
            telegraph.RefreshThreatFor(this);
    }

    internal void SetAoeThreat(AoeTelegraph telegraph, bool isThreatened)
    {
        bool changed = isThreatened ? threateningAoes.Add(telegraph) : threateningAoes.Remove(telegraph);
        if (changed) AoeThreatChanged?.Invoke(telegraph, isThreatened);
    }

    internal static bool BelongsToPlayer(Transform unit)
    {
        // The scene player has its PartyMember component on a child.
        for (Transform current = unit; current != null; current = current.parent)
            if (current.CompareTag("Player")) return true;
        return false;
    }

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
