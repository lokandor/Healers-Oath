using UnityEngine;
using UnityEngine.InputSystem;

// Only for test scenes: F5 = apply the test effect, F6 = remove it.
[RequireComponent(typeof(StatusEffects))]
public class StatusEffectsDebugControls : MonoBehaviour
{
    // Drag a Status Effect asset here in the Inspector.
    [SerializeField] private StatusEffect testEffect;

    private StatusEffects statusEffects;

    private void Start()
    {
        statusEffects = GetComponent<StatusEffects>();
    }

    private void Update()
    {
        if (Keyboard.current.f5Key.wasPressedThisFrame)
        {
            statusEffects.Apply(testEffect);
            Debug.Log("Applied " + testEffect.displayName + ", stacks: " + statusEffects.GetStacks(testEffect));
        }

        if (Keyboard.current.f6Key.wasPressedThisFrame)
        {
            statusEffects.Remove(testEffect);
            Debug.Log("Removed " + testEffect.displayName);
        }
    }
}
