using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MouseoverHeal : MonoBehaviour
{
    [SerializeField, Min(1)] private int healAmount = 10;

    private readonly List<RaycastResult> hits = new List<RaycastResult>();

    private void Update()
    {
        if (Keyboard.current == null || Mouse.current == null
            || !Keyboard.current.digit1Key.wasPressedThisFrame)
            return;

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        var pointer = new PointerEventData(eventSystem)
        {
            position = Mouse.current.position.ReadValue()
        };

        hits.Clear();
        eventSystem.RaycastAll(pointer, hits);

        foreach (RaycastResult hit in hits)
        {
            if (!(hit.module is GraphicRaycaster)) continue;

            HealthBarTarget bar = hit.gameObject.GetComponentInParent<HealthBarTarget>();
            if (bar != null && bar.isActiveAndEnabled && bar.Target != null)
                bar.Target.Heal(healAmount);

            // Only target the frontmost UI element; do not heal through overlays.
            return;
        }
    }
}
