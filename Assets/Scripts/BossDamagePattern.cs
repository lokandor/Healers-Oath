using System.Collections.Generic;
using UnityEngine;

public class BossDamagePattern : MonoBehaviour
{
    [SerializeField] private Transform party;

    private readonly List<PartyMember> members = new List<PartyMember>();
    private readonly List<Health> targets = new List<Health>();

    private void OnEnable()
    {
        InvokeRepeating(nameof(DealDamage), 1f, 1f);
    }

    private void OnDisable()
    {
        CancelInvoke(nameof(DealDamage));
    }

    private void DealDamage()
    {
        if (party == null) return;

        // Refresh each tick to include spawned members and exclude removed ones.
        party.GetComponentsInChildren<PartyMember>(false, members);
        targets.Clear();

        foreach (PartyMember member in members)
        {
            if (!member.isActiveAndEnabled || !member.Alive) continue;

            Health health = member.GetComponent<Health>();
            if (health != null && health.isActiveAndEnabled && health.CurrentHP > 0)
                targets.Add(health);
        }

        if (targets.Count == 0) return;

        Health target = targets[Random.Range(0, targets.Count)];
        if (Random.Range(0, 10) == 0)
            target.DamagePercent(30);
        else
            target.Damage(10);
    }
}
