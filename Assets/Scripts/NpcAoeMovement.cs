using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PartyMember))]
public class NpcAoeMovement : MonoBehaviour
{
    private const int DirectionCount = 32;
    private const float SampleSpacing = 0.2f;
    private const float ObstacleGap = 0.03f;
    private const float BlockedRetryInterval = 0.15f;

    private static readonly List<MovementStep> reservedSteps = new List<MovementStep>();
    private static readonly System.Random dodgeSeeds = new System.Random();
    private static double reservationTime = double.NegativeInfinity;

    [SerializeField, Min(0.1f)] private float moveSpeed = 4f;
    [SerializeField, Min(0f)] private float aoeClearance = 0.08f;
    [SerializeField, Min(0f), InspectorName("Minimum Reaction Delay (seconds)")]
    private float minimumReactionDelaySeconds = 0.08f;
    [SerializeField, Min(0f), InspectorName("Maximum Reaction Delay (seconds)")]
    private float maximumReactionDelaySeconds = 0.3f;
    [SerializeField, Range(0f, 1f), Tooltip("Chance to take a slightly longer route if it still avoids every hit.")]
    private float longerRouteChance = 0.2f;
    [SerializeField, Range(0f, 1f), Tooltip("Chance to stop short on an escape route and remain exposed at impact.")]
    private float mistakeChance = 0.1f;
    [SerializeField] private CircleCollider2D hitbox;

    private readonly List<RaycastHit2D> obstacleHits = new List<RaycastHit2D>();
    private readonly List<Collider2D> areaHits = new List<Collider2D>();
    private readonly List<Collider2D> obstacles = new List<Collider2D>();
    private readonly List<Hazard> hazards = new List<Hazard>();
    private readonly ContactFilter2D solidFilter = new ContactFilter2D { useTriggers = false };
    private readonly ContactFilter2D areaFilter = new ContactFilter2D { useTriggers = true };

    private PartyMember member;
    private Health health;
    private CrowdControl crowdControl;
    private Rigidbody2D body;
    private System.Random dodgeRandom;
    private Route route;
    private bool goingToCorner;
    private bool hasRoute;
    private bool needsPlan = true;
    private int plannedRevision;
    private float nextPlanAt;
    private float reactAt = -1f;
    private bool tryLongerRoute;
    private bool tryMistake;
    private AoeTelegraph mistakeCast;

    private void Awake()
    {
        member = GetComponent<PartyMember>();
        if (PartyMember.BelongsToPlayer(transform) || hitbox == null)
        {
            enabled = false;
            return;
        }

        health = GetComponent<Health>();
        // Dodges have their own randomness so they do not change the boss's attack rolls.
        dodgeRandom = new System.Random(dodgeSeeds.Next());
        crowdControl = GetComponent<CrowdControl>();
        if (crowdControl == null) crowdControl = gameObject.AddComponent<CrowdControl>();

        body = GetComponent<Rigidbody2D>();
        if (body == null)
        {
            body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    private void OnEnable()
    {
        if (body == null) return;
        member.AoeThreatChanged += OnThreatChanged;
        needsPlan = true;
    }

    private void OnDisable()
    {
        if (body == null) return;
        member.AoeThreatChanged -= OnThreatChanged;
        hasRoute = false;
        reactAt = -1f;
        tryLongerRoute = false;
        tryMistake = false;
        mistakeCast = null;
    }

    private void OnThreatChanged(AoeTelegraph telegraph, bool isThreatened)
    {
        if (isThreatened && !hasRoute) needsPlan = true;
        if (!isThreatened && member.ThreateningAoes.Count == 0)
        {
            reactAt = -1f;
            tryLongerRoute = false;
            tryMistake = false;
        }
    }

    private void FixedUpdate()
    {
        if (!member.isActiveAndEnabled || !member.Alive || !hitbox.isActiveAndEnabled)
        {
            hasRoute = false;
            needsPlan = true;
            mistakeCast = null;
            return;
        }

        bool isThreatened = member.ThreateningAoes.Count > 0;
        if (isThreatened && reactAt < 0f) BeginReaction();
        if (!crowdControl.CanMove)
        {
            hasRoute = false;
            needsPlan = true;
            mistakeCast = null;
            return;
        }
        if (!hasRoute && (!isThreatened || Time.time < reactAt)) return;

        Vector2 center = hitbox.transform.TransformPoint(hitbox.offset);
        float radius = Mathf.Max(hitbox.bounds.extents.x, hitbox.bounds.extents.y);
        // Let the NPC commit to its mistaken stop until the attack resolves or is canceled.
        if (mistakeCast != null && mistakeCast.IsIncoming)
        {
            if (hasRoute) FollowRoute(center, radius);
            return;
        }

        bool castsChanged = plannedRevision != AoeTelegraph.ActiveRevision;
        plannedRevision = AoeTelegraph.ActiveRevision;
        if (needsPlan || (castsChanged && (!hasRoute || RouteHazardsChanged(center, radius))) ||
            (!hasRoute && isThreatened && Time.time >= nextPlanAt))
        {
            needsPlan = false;
            nextPlanAt = Time.time + BlockedRetryInterval;
            if (hasRoute || isThreatened) PlanEscape(center, radius);
        }

        if (hasRoute) FollowRoute(center, radius);
    }

    private void BeginReaction()
    {
        reactAt = Time.time;
        if (hasRoute) return;

        float min = Mathf.Max(0f, minimumReactionDelaySeconds);
        float max = Mathf.Max(min, maximumReactionDelaySeconds);
        reactAt += Mathf.Lerp(min, max, (float)dodgeRandom.NextDouble());
        tryLongerRoute = dodgeRandom.NextDouble() < longerRouteChance;
        tryMistake = dodgeRandom.NextDouble() < mistakeChance;
    }

    private bool RouteHazardsChanged(Vector2 center, float radius)
    {
        int knownCount = 0;
        foreach (AoeTelegraph telegraph in AoeTelegraph.ActiveTelegraphs)
        {
            Collider2D area = telegraph.Area;
            if (!area.isActiveAndEnabled) continue;

            if (hazards.Exists(hazard => hazard.Area == area))
                knownCount++;
            else if (NearBounds(area.bounds, center, TravelDistanceBeforeImpact(telegraph) + radius + aoeClearance))
                return true;
        }
        return knownCount != hazards.Count;
    }

    private float TravelDistanceBeforeImpact(AoeTelegraph telegraph)
    {
        // Leave a physics step for a cast that resolves between movement ticks.
        return Mathf.Max(0f, telegraph.ImpactTime - Time.time - Time.fixedDeltaTime) * moveSpeed;
    }

    private void PlanEscape(Vector2 start, float radius)
    {
        Physics2D.SyncTransforms();
        hazards.Clear();
        obstacles.Clear();
        float maxDistance = 0f;
        foreach (AoeTelegraph telegraph in AoeTelegraph.ActiveTelegraphs)
        {
            if (!telegraph.Area.isActiveAndEnabled) continue;

            float distance = TravelDistanceBeforeImpact(telegraph);
            Bounds bounds = telegraph.Area.bounds;
            if (!NearBounds(bounds, start, distance + radius + aoeClearance)) continue;

            BossAbility ability = telegraph.Ability;
            int damage = ability.damageMode == DamagePattern.DamageMode.PercentOfMaxHealth
                ? Mathf.RoundToInt(health.MaxHP * (Mathf.Clamp(ability.damage, 0, 100) / 100f))
                : ability.damage;
            hazards.Add(new Hazard(telegraph, bounds, distance, damage));
            maxDistance = Mathf.Max(maxDistance, distance);
        }

        Route best = new Route(start, start, start);
        RouteRisk bestRisk = Assess(best, radius);
        if (!bestRisk.IsClear && maxDistance > 0f)
        {
            ScanDirections(start, start, radius, maxDistance, true, ref best, ref bestRisk);
            foreach (Collider2D obstacle in obstacles)
            {
                Bounds bounds = obstacle.bounds;
                Vector2 padding = Vector2.one * (radius + 2f * ObstacleGap);
                Vector2 min = (Vector2)bounds.min - padding;
                Vector2 max = (Vector2)bounds.max + padding;
                TryCorner(start, min, radius, maxDistance, ref best, ref bestRisk);
                TryCorner(start, new Vector2(min.x, max.y), radius, maxDistance, ref best, ref bestRisk);
                TryCorner(start, new Vector2(max.x, min.y), radius, maxDistance, ref best, ref bestRisk);
                TryCorner(start, max, radius, maxDistance, ref best, ref bestRisk);
            }
        }

        mistakeCast = null;
        route = best;
        if (best.Length > 0f && bestRisk.Hits == 0)
        {
            if (tryMistake) route = PickMistakeRoute(best, radius);
            if (mistakeCast == null && tryLongerRoute && bestRisk.IsClear)
                route = PickLongerRoute(start, best, radius, maxDistance);
        }
        tryLongerRoute = false;
        tryMistake = false;
        hasRoute = route.Length > 0f;
        goingToCorner = route.FirstLeg > 0f;
    }

    private Route PickMistakeRoute(Route safeRoute, float radius)
    {
        float fraction = Mathf.Lerp(0.55f, 0.9f, (float)dodgeRandom.NextDouble());
        for (; fraction >= 0.45f; fraction -= 0.1f)
        {
            Route candidate = safeRoute.Shorten(safeRoute.Length * fraction);
            AoeTelegraph firstHit = Assess(candidate, radius).FirstHit;
            if (firstHit == null) continue;

            mistakeCast = firstHit;
            return candidate;
        }
        return safeRoute;
    }

    private Route PickLongerRoute(Vector2 start, Route shortest, float radius, float maxDistance)
    {
        float extraDistance = Mathf.Min(0.6f, shortest.Length * 0.35f, maxDistance - shortest.Length);
        if (extraDistance <= 0f) return shortest;

        Vector2 finalLeg = shortest.End - shortest.Corner;
        Vector2 heading = finalLeg.sqrMagnitude > 0f ? finalLeg : shortest.Corner - start;
        float headingAngle = Mathf.Atan2(heading.y, heading.x);
        float side = dodgeRandom.Next(2) == 0 ? -1f : 1f;
        float angleStep = side * Mathf.PI / 16f;
        float distance = finalLeg.magnitude + extraDistance;
        for (int i = 1; i <= 4; i++)
        {
            float angle = headingAngle + i * angleStep;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            if (FindObstacle(shortest.Corner, radius, direction, distance).collider != null) continue;

            var candidate = new Route(start, shortest.Corner, shortest.Corner + direction * distance);
            if (Assess(candidate, radius).IsClear) return candidate;
        }
        return shortest;
    }

    private void TryCorner(Vector2 start, Vector2 corner, float radius, float maxDistance,
        ref Route best, ref RouteRisk bestRisk)
    {
        Vector2 offset = corner - start;
        float distance = offset.magnitude;
        if (distance == 0f || distance > maxDistance || (bestRisk.IsClear && distance >= best.Length)) return;
        if (FindObstacle(start, radius, offset / distance, distance).collider != null) return;

        Consider(new Route(start, corner, corner), radius, ref best, ref bestRisk);
        ScanDirections(start, corner, radius, maxDistance, false, ref best, ref bestRisk);
    }

    private void ScanDirections(Vector2 start, Vector2 corner, float radius, float maxDistance,
        bool collectObstacles, ref Route best, ref RouteRisk bestRisk)
    {
        float firstLeg = Vector2.Distance(start, corner);
        for (int i = 0; i < DirectionCount; i++)
        {
            float limit = (bestRisk.IsClear ? Mathf.Min(best.Length, maxDistance) : maxDistance) - firstLeg;
            if (limit <= 0f) return;

            float angle = i * (2f * Mathf.PI / DirectionCount);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            RaycastHit2D hit = FindObstacle(corner, radius, direction, limit);
            if (hit.collider != null)
            {
                if (collectObstacles && !obstacles.Contains(hit.collider)) obstacles.Add(hit.collider);
                limit = Mathf.Max(0f, hit.distance - ObstacleGap);
            }

            for (float distance = SampleSpacing; distance < limit; distance += SampleSpacing)
            {
                Consider(new Route(start, corner, corner + direction * distance), radius, ref best, ref bestRisk);
                if (bestRisk.IsClear && best.Length <= firstLeg + distance) break;
            }

            if (limit > 0f)
                Consider(new Route(start, corner, corner + direction * limit), radius, ref best, ref bestRisk);
        }
    }

    private void Consider(Route candidate, float radius, ref Route best, ref RouteRisk bestRisk)
    {
        if (bestRisk.IsClear && candidate.Length >= best.Length) return;

        RouteRisk risk = Assess(candidate, radius);
        int comparison = risk.CompareTo(bestRisk);
        if (comparison < 0 || (comparison == 0 && candidate.Length < best.Length))
        {
            best = candidate;
            bestRisk = risk;
        }
    }

    private RouteRisk Assess(Route candidate, float radius)
    {
        RouteRisk risk = default;
        foreach (Hazard hazard in hazards)
        {
            Vector2 position = candidate.PositionAt(hazard.TravelDistance, moveSpeed * Time.fixedDeltaTime);
            if (!Overlaps(hazard, position, radius + aoeClearance)) continue;

            risk.NearHits++;
            if (aoeClearance == 0f || Overlaps(hazard, position, radius))
            {
                risk.Damage += hazard.Damage;
                risk.Hits++;
                if (risk.FirstHit == null || hazard.Telegraph.ImpactTime < risk.FirstHit.ImpactTime)
                    risk.FirstHit = hazard.Telegraph;
            }
        }
        return risk;
    }

    private bool Overlaps(Hazard hazard, Vector2 position, float radius)
    {
        if (!NearBounds(hazard.Bounds, position, radius)) return false;
        Physics2D.OverlapCircle(position, radius, areaFilter, areaHits);
        return areaHits.Contains(hazard.Area);
    }

    private static bool NearBounds(Bounds bounds, Vector2 position, float radius)
        => bounds.SqrDistance(new Vector3(position.x, position.y, bounds.center.z)) <= radius * radius;

    private RaycastHit2D FindObstacle(Vector2 origin, float radius, Vector2 direction, float distance)
    {
        Physics2D.CircleCast(origin, radius, direction, solidFilter, obstacleHits, distance);
        foreach (RaycastHit2D hit in obstacleHits)
        {
            if (hit.collider.attachedRigidbody == body) continue;

            // A touching convex collider can report a zero-distance hit even when moving away.
            if (hit.distance == 0f && (hit.collider is CircleCollider2D || hit.collider is BoxCollider2D))
            {
                Vector2 away = origin - hit.collider.ClosestPoint(origin);
                if (Vector2.Dot(away, direction) > 0f) continue;
            }
            return hit;
        }
        return default;
    }

    private void FollowRoute(Vector2 center, float radius)
    {
        Vector2 target = goingToCorner ? route.Corner : route.End;
        Vector2 offset = target - center;
        float distance = offset.magnitude;
        if (distance <= 0.001f)
        {
            hasRoute = goingToCorner;
            goingToCorner = false;
            return;
        }

        float step = Mathf.Min(distance, moveSpeed * Time.fixedDeltaTime);
        Vector2 direction = offset / distance;
        Vector2 displacement = direction * step;
        if (FindObstacle(center, radius, direction, step).collider != null ||
            !ReserveStep(center, displacement, radius))
        {
            hasRoute = false;
            needsPlan = true;
            mistakeCast = null;
            return;
        }
        body.MovePosition(body.position + displacement);
        if (step < distance) return;

        hasRoute = goingToCorner;
        goingToCorner = false;
    }

    private static bool ReserveStep(Vector2 center, Vector2 displacement, float radius)
    {
        double now = Time.fixedTimeAsDouble;
        if (reservationTime != now)
        {
            reservationTime = now;
            reservedSteps.Clear();
        }

        // A circle cast sees the current poses. Also check movement queued by other NPCs this tick.
        foreach (MovementStep other in reservedSteps)
        {
            Vector2 start = center - other.Center;
            Vector2 delta = displacement - other.Displacement;
            float closestTime = delta.sqrMagnitude > 0f
                ? Mathf.Clamp01(-Vector2.Dot(start, delta) / delta.sqrMagnitude)
                : 0f;
            float separation = radius + other.Radius;
            if ((start + closestTime * delta).sqrMagnitude < separation * separation)
                return false;
        }

        reservedSteps.Add(new MovementStep(center, displacement, radius));
        return true;
    }

    private readonly struct MovementStep
    {
        public readonly Vector2 Center;
        public readonly Vector2 Displacement;
        public readonly float Radius;

        public MovementStep(Vector2 center, Vector2 displacement, float radius)
        {
            Center = center;
            Displacement = displacement;
            Radius = radius;
        }
    }

    private readonly struct Hazard
    {
        public readonly AoeTelegraph Telegraph;
        public Collider2D Area => Telegraph.Area;
        public readonly Bounds Bounds;
        public readonly float TravelDistance;
        public readonly int Damage;

        public Hazard(AoeTelegraph telegraph, Bounds bounds, float travelDistance, int damage)
        {
            Telegraph = telegraph;
            Bounds = bounds;
            TravelDistance = travelDistance;
            Damage = damage;
        }
    }

    private readonly struct Route
    {
        private readonly Vector2 start;
        public readonly Vector2 Corner;
        public readonly Vector2 End;
        public readonly float FirstLeg;
        public readonly float Length;

        public Route(Vector2 start, Vector2 corner, Vector2 end)
        {
            this.start = start;
            Corner = corner;
            End = end;
            FirstLeg = Vector2.Distance(start, corner);
            Length = FirstLeg + Vector2.Distance(corner, end);
        }

        public Route Shorten(float distance)
        {
            if (distance < FirstLeg)
                return new Route(start, start, Vector2.MoveTowards(start, Corner, distance));

            return new Route(start, Corner, Vector2.MoveTowards(Corner, End, distance - FirstLeg));
        }

        public Vector2 PositionAt(float distance, float step)
        {
            if (distance < FirstLeg) return Vector2.MoveTowards(start, Corner, distance);

            // Movement stops at the corner for the remainder of that physics step.
            float spentAtCorner = Mathf.Ceil(FirstLeg / step) * step;
            return Vector2.MoveTowards(Corner, End, Mathf.Max(0f, distance - spentAtCorner));
        }
    }

    private struct RouteRisk
    {
        public int Damage;
        public int Hits;
        public int NearHits;
        public AoeTelegraph FirstHit;
        public bool IsClear => NearHits == 0;

        public int CompareTo(RouteRisk other)
        {
            int damage = Damage.CompareTo(other.Damage);
            if (damage != 0) return damage;
            int hits = Hits.CompareTo(other.Hits);
            return hits != 0 ? hits : NearHits.CompareTo(other.NearHits);
        }
    }
}
