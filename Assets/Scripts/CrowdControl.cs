using UnityEngine;

// Root and stun effects on the player.
// Rooted: can't move, can still cast. Stunned: can't move or cast.
public class CrowdControl : MonoBehaviour
{
    // The game time (Time.time) when each effect wears off.
    private float rootEndTime;
    private float stunEndTime;

    public bool IsRooted => Time.time < rootEndTime;
    public bool IsStunned => Time.time < stunEndTime;
    public bool CanMove => !IsRooted && !IsStunned;
    public bool CanCast => !IsStunned;

    // If the player is already rooted, the longer of the two roots is kept.
    public void Root(float seconds)
    {
        rootEndTime = Mathf.Max(rootEndTime, Time.time + seconds);
    }

    // If the player is already stunned, the longer of the two stuns is kept.
    public void Stun(float seconds)
    {
        stunEndTime = Mathf.Max(stunEndTime, Time.time + seconds);
    }

    // For dispel.
    public void RemoveRoot()
    {
        rootEndTime = 0f;
    }

    public void RemoveStun()
    {
        stunEndTime = 0f;
    }
}
