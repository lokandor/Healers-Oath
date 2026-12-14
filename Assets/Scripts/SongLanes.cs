using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The four note lanes, bound to whatever keys move the player (W A S D by default).
public class SongLanes : MonoBehaviour
{
    public const int Count = 4;
    private static readonly string[] Directions = { "left", "down", "up", "right" };

    private readonly InputAction[] actions = new InputAction[Count];
    private readonly string[] labels = new string[Count];
    private readonly Queue<(int lane, double time)> presses = new Queue<(int, double)>();

    public string Label(int lane) => labels[lane];

    private void Awake()
    {
        for (int lane = 0; lane < Count; lane++)
        {
            int captured = lane;
            actions[lane] = new InputAction("Lane " + Directions[lane], InputActionType.Button);
            actions[lane].performed += context => presses.Enqueue((captured, context.time));
        }

        InputAction move = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Move") : null;
        if (move == null) return;
        foreach (InputBinding binding in move.bindings)
        {
            int lane = Array.IndexOf(Directions, binding.name);
            if (!binding.isPartOfComposite || lane < 0) continue;
            actions[lane].AddBinding(binding.effectivePath);
            if (labels[lane] == null)
                labels[lane] = InputControlPath.ToHumanReadableString(binding.effectivePath,
                    InputControlPath.HumanReadableStringOptions.OmitDevice);
        }
    }

    private void OnEnable()
    {
        foreach (InputAction action in actions) action.Enable();
    }

    private void OnDisable()
    {
        foreach (InputAction action in actions) action.Disable();
        presses.Clear();
    }

    private void OnDestroy()
    {
        foreach (InputAction action in actions) action.Dispose();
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
