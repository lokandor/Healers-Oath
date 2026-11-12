using UnityEngine;

// Answers "can this unit move?" and "can this unit cast?".
// Root and stun are status effects (see the Root and Stun assets in
// Assets/ScriptableObjects/StatusEffects). Apply them with StatusEffects.Apply.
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
