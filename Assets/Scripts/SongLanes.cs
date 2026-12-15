using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The four note lanes, read from the Lane actions in the Input Actions asset.
public class SongLanes : MonoBehaviour
{
    public const int Count = 4;

    [SerializeField, Tooltip("Left, down, up, right.")]
    private InputActionReference[] laneActions = new InputActionReference[Count];

    private readonly Queue<(int lane, double time)> presses = new Queue<(int, double)>();
    private readonly System.Action<InputAction.CallbackContext>[] handlers =
        new System.Action<InputAction.CallbackContext>[Count];

    public string Label(int lane)
    {
        InputAction action = Action(lane);
        return action != null && action.bindings.Count > 0 ? action.GetBindingDisplayString(0) : null;
    }

    private InputAction Action(int lane) =>
        lane < laneActions.Length && laneActions[lane] != null ? laneActions[lane].action : null;

    private void OnEnable()
    {
        for (int lane = 0; lane < Count; lane++)
        {
            InputAction action = Action(lane);
            if (action == null) continue;
            int captured = lane;
            handlers[lane] = context => presses.Enqueue((captured, context.time));
            action.performed += handlers[lane];
            action.Enable();
        }
    }

    private void OnDisable()
    {
        for (int lane = 0; lane < Count; lane++)
        {
            InputAction action = Action(lane);
            if (action != null && handlers[lane] != null) action.performed -= handlers[lane];
        }
        presses.Clear();
    }

    public bool TryTakePress(out int lane, out double time)
    {
        lane = 0;
        time = 0.0;
        if (presses.Count == 0) return false;
        (lane, time) = presses.Dequeue();
        return true;
    }

    public void ClearPresses() => presses.Clear();
}
