using System.Collections.Generic;
using UnityEngine;

public static class Party
{
    public static List<Health> AliveMembers()
    {
        List<Health> alive = new List<Health>();
        foreach (PartyMember member in Object.FindObjectsByType<PartyMember>())
        {
            Health health = member.GetComponent<Health>();
            if (member.isActiveAndEnabled && member.Alive && health.CurrentHP > 0)
                alive.Add(health);
        }
        return alive;
    }
}
