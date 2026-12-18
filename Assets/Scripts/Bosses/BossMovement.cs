using System.Collections.Generic;
using UnityEngine;

public enum BossMovementType { None, Teleport, Dash, Leap }

[DisallowMultipleComponent]
[RequireComponent(typeof(Boss))]
public class BossMovement : MonoBehaviour
{
    private const float WallClearance = 0.03f;
    private const float MinimumMovement = 0.01f;
    private const float PositionTolerance = 0.001f;
    private const int RandomDestinationAttempts = 32;
    private const int TargetLandingDirections = 16;
    private readonly ContactFilter2D solidFilter = new ContactFilter2D { useTriggers = false };
    private readonly List<RaycastHit2D> obstacleHits = new List<RaycastHit2D>();

    private Boss boss;
    private SpriteFeedback feedback;
    private BossMovementType movementType;
    private Vector2 origin;
    private Vector2 destination;
    private float duration;
    private float elapsed;
    private float leapHeight;

    public bool IsMoving { get; private set; }
    public bool ReachedDestination { get; private set; }

    private void Awake()
    {
        boss = GetComponent<Boss>();
        feedback = SpriteFeedback.On(this);
    }

    // Choose a reachable point within the requested distance band around the boss.
    public bool TryChooseRandomDestination(float minDistance, float maxDistance, out Vector2 position)
    {
        position = transform.position;
        minDistance = Mathf.Max(MinimumMovement, minDistance);
        if (maxDistance < minDistance) return false;

        Physics2D.SyncTransforms();
        Vector2 start = transform.position;
        for (int i = 0; i < RandomDestinationAttempts; i++)
        {
            float angle = Random.Range(0f, 2f * Mathf.PI);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            // Sample uniformly across the area of the ring.
            float distance = Mathf.Sqrt(Random.Range(minDistance * minDistance, maxDistance * maxDistance));
            Vector2 candidate = ReachablePosition(start, start + direction * distance);
            float travelled = Vector2.Distance(start, candidate);
            if (travelled < MinimumMovement || travelled < minDistance - PositionTolerance ||
                travelled > maxDistance + PositionTolerance) continue;

            position = candidate;
            return true;
        }

        return false;
    }

    // Use the member already selected by the boss's ability targeting rules.
    // Landing offset is the gap between the boss footprint and the member's hitbox.
    // A maximum distance of zero leaves targeted movement unrestricted.
    public bool TryChooseTargetDestination(Health target, float minDistance, float maxDistance,
        float landingOffset, out Vector2 position)
    {
        position = transform.position;
        if (target == null || !target.isActiveAndEnabled || target.CurrentHP <= 0 ||
            !target.TryGetComponent(out PartyMember member) || !member.isActiveAndEnabled || !member.Alive)
            return false;

        minDistance = Mathf.Max(MinimumMovement, minDistance);
        if (maxDistance > 0f && maxDistance < minDistance) return false;

        Physics2D.SyncTransforms();
        Collider2D hitbox = member.TargetingHitbox;
        Vector2 targetCenter = member.CombatCenter;
        float targetRadius = hitbox is CircleCollider2D circle ? PartyMember.HitboxRadius(circle) : 0f;
        Vector2 targetExtents = hitbox != null && !(hitbox is CircleCollider2D) ? hitbox.bounds.extents : Vector2.zero;
        Bounds bounds = boss.MeleeBounds;
        Vector2 start = transform.position;
        Vector2 centerOffset = (Vector2)bounds.center - start;
        Vector2 towardsBoss = (Vector2)bounds.center - targetCenter;
        float preferredAngle = Mathf.Atan2(towardsBoss.y, towardsBoss.x);
        float clearance = targetRadius + Mathf.Max(WallClearance, landingOffset);
        float shortestDistance = float.PositiveInfinity;

        // Check the near side first, then alternative landing positions around the member.
        // A member near a wall can still be approached from another side.
        for (int i = 0; i < TargetLandingDirections; i++)
        {
            float angle = preferredAngle + i * (2f * Mathf.PI / TargetLandingDirections);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            // Find the distance along this ray where the target hitbox clears the boss box.
            Vector2 extents = (Vector2)bounds.extents + targetExtents;
            Vector2 axis = new Vector2(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
            float inner = 0f;
            float outer = extents.magnitude + clearance;
            for (int step = 0; step < 16; step++)
            {
                float radius = (inner + outer) / 2f;
                Vector2 gap = Vector2.Max(Vector2.zero, axis * radius - extents);
                if (gap.sqrMagnitude < clearance * clearance) inner = radius;
                else outer = radius;
            }
            Vector2 candidate = targetCenter + direction * outer - centerOffset;
            float distance = Vector2.Distance(start, candidate);
            if (distance < minDistance || (maxDistance > 0f && distance > maxDistance) || distance >= shortestDistance)
                continue;

            Vector2 reachable = ReachablePosition(start, candidate);
            if ((reachable - candidate).sqrMagnitude > PositionTolerance * PositionTolerance) continue;

            shortestDistance = distance;
            position = candidate;
        }

        return shortestDistance < float.PositiveInfinity;
    }

    // The caller chooses a destination. Returns false if movement cannot start.
    public bool TryMoveTo(Vector2 position, BossMovementType type, float travelDuration, float jumpHeight = 1f,
        bool requireExactDestination = false)
    {
        if (!isActiveAndEnabled || !boss.IsFighting || PauseMenu.IsPaused || IsMoving || type == BossMovementType.None)
            return false;

        Physics2D.SyncTransforms();
        ReachedDestination = false;
        origin = transform.position;
        destination = ReachablePosition(origin, position);
        if (Vector2.Distance(origin, destination) < MinimumMovement) return false;
        if (requireExactDestination && (destination - position).sqrMagnitude > PositionTolerance * PositionTolerance)
            return false;

        if (type == BossMovementType.Teleport || travelDuration <= 0f)
        {
            SetPosition(destination);
            ReachedDestination = true;
            return true;
        }

        movementType = type;
        duration = travelDuration;
        leapHeight = Mathf.Max(0f, jumpHeight);
        elapsed = 0f;
        IsMoving = true;
        return true;
    }

    private void Update()
    {
        if (!IsMoving) return;
        if (!boss.IsFighting)
        {
            Cancel();
            return;
        }
        if (PauseMenu.IsPaused) return;

        elapsed = Mathf.Min(duration, elapsed + Time.deltaTime);
        float progress = elapsed / duration;
        Vector2 next = Vector2.Lerp(origin, destination, progress);
        Vector2 reachable = ReachablePosition(transform.position, next);
        SetPosition(reachable);

        if ((reachable - next).sqrMagnitude > PositionTolerance * PositionTolerance)
        {
            Cancel();
            return;
        }
        if (progress >= 1f)
        {
            Cancel();
            ReachedDestination = true;
            return;
        }

        if (movementType == BossMovementType.Leap)
            feedback.SetMovementOffset(Vector2.up * (Mathf.Sin(progress * Mathf.PI) * leapHeight));
    }

    // Sweep the boss footprint along the intended route so it stays inside arena walls.
    // Party members are ignored to let the boss move through the group.
    private Vector2 ReachablePosition(Vector2 from, Vector2 to)
    {
        Vector2 offset = to - from;
        float distance = offset.magnitude;
        if (distance <= Mathf.Epsilon) return from;

        Bounds bounds = boss.MeleeBounds;
        Vector2 direction = offset / distance;
        Physics2D.BoxCast(bounds.center, bounds.size, 0f, direction, solidFilter, obstacleHits, distance + WallClearance);
        float allowedDistance = distance;
        foreach (RaycastHit2D hit in obstacleHits)
        {
            Collider2D obstacle = hit.collider;
            if (obstacle == null || obstacle.transform.IsChildOf(transform) ||
                obstacle.GetComponentInParent<PartyMember>() != null || PartyMember.BelongsToPlayer(obstacle.transform))
                continue;

            allowedDistance = Mathf.Min(allowedDistance, Mathf.Max(0f, hit.distance - WallClearance));
        }
        return from + direction * allowedDistance;
    }

    private void SetPosition(Vector2 position)
    {
        transform.position = new Vector3(position.x, position.y, transform.position.z);
        Physics2D.SyncTransforms();
    }

    internal void Cancel()
    {
        IsMoving = false;
        ReachedDestination = false;
        if (feedback != null) feedback.SetMovementOffset(Vector2.zero);
    }

    private void OnDisable() => Cancel();
}
