using UnityEngine;

// Checks if a root, stun or silence stops the unit
[RequireComponent(typeof(StatusEffects))]
public class CrowdControl : MonoBehaviour
{
    private StatusEffects statusEffects;

    public bool CanMove => !statusEffects.BlocksMovement();
    public bool CanCast => !statusEffects.BlocksCasting();

    private void Awake()
    {
        statusEffects = GetComponent<StatusEffects>();
    }
}
