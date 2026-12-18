using System.Collections.Generic;
using UnityEngine;

// A red marker on the ground. It fills up while the boss casts and
// hits every party member still inside when it is full.
public class AoeTelegraph : MonoBehaviour
{
    private static readonly Color OutlineColor = new Color(1f, 0.1f, 0.1f, 0.25f);
    private static readonly Color FillColor = new Color(1f, 0.2f, 0.1f, 0.35f);
    private const int SortingOrder = -50;
    private static readonly List<AoeTelegraph> activeTelegraphs = new List<AoeTelegraph>();
    public static IReadOnlyList<AoeTelegraph> ActiveTelegraphs { get; } = activeTelegraphs.AsReadOnly();
    public static int ActiveRevision { get; private set; }

    private readonly HashSet<PartyMember> threatenedMembers = new HashSet<PartyMember>();
    private bool trackingThreats;

    private Boss owner;
    private BossAbility ability;
    private float startedAt;
    private float duration;
    private Transform fill;
    private Collider2D trigger;
    private bool resolveOnArrival;
    private bool resolved;

    public Collider2D Area => trigger;
    public float ImpactTime => startedAt + duration;
    public BossAbility Ability => ability;
    internal bool IsIncoming => trackingThreats;

    public static AoeTelegraph Spawn(Boss owner, BossAbility ability, Vector2 origin, float angle,
        float duration, Material material, bool resolveOnArrival = false)
    {
        GameObject marker = new GameObject(ability.displayName);
        marker.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, 0f, angle));

        AoeTelegraph telegraph = marker.AddComponent<AoeTelegraph>();
        telegraph.owner = owner;
        telegraph.ability = ability;
        telegraph.startedAt = Time.time;
        telegraph.duration = duration;
        telegraph.resolveOnArrival = resolveOnArrival;

        float innerRadius = InnerRadius(ability);
        float sectorAngle = SectorAngle(ability);
        Vector2[] arc = ability.shape == AoeShape.Line ? null : SectorDirections(sectorAngle);
        Mesh outline = ability.shape == AoeShape.Line
            ? RectangleMesh(ability.lineLength, ability.lineWidth)
            : RingSectorMesh(innerRadius, ability.radius, arc);
        AddShape(marker, outline, OutlineColor, material);
        // A body on the telegraph gives trigger callbacks against stationary NPC hitboxes.
        marker.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        telegraph.trigger = AddTrigger(marker, ability, innerRadius, sectorAngle, arc);

        GameObject fillObject = new GameObject("Fill");
        fillObject.transform.SetParent(marker.transform, false);
        AddShape(fillObject, Instantiate(outline), FillColor, material);
        telegraph.fill = fillObject.transform;
        telegraph.UpdateFill(0f);
        telegraph.BeginThreatTracking();
        return telegraph;
    }

    private void Update()
    {
        if (resolved) return;
        if (owner == null || !owner.IsFighting)
        {
            Complete(false);
            return;
        }

        float progress = duration <= 0f ? 1f : (Time.time - startedAt) / duration;
        UpdateFill(Mathf.Clamp01(progress));
        if (progress >= 1f && !resolveOnArrival) Complete(true);
    }

    // The impact time guides NPC dodging, but a movement attack resolves on arrival.
    internal void Complete(bool hit)
    {
        if (resolved) return;
        resolved = true;
        if (hit && isActiveAndEnabled && owner != null && owner.IsFighting) ResolveHits();
        EndThreatTracking();
        if (trigger != null) trigger.enabled = false;
        Destroy(gameObject);
    }

    private void OnEnable() => BeginThreatTracking();

    private void OnDisable() => EndThreatTracking();

    private void BeginThreatTracking()
    {
        if (resolved || trackingThreats || trigger == null || !trigger.enabled || owner == null ||
            !owner.IsFighting || Time.time >= ImpactTime) return;

        trackingThreats = true;
        activeTelegraphs.Add(this);
        ActiveRevision++;
        foreach (Collider2D overlap in QueryOverlaps())
            OnTriggerEnter2D(overlap);
    }

    private void EndThreatTracking()
    {
        if (!trackingThreats) return;

        trackingThreats = false;
        activeTelegraphs.Remove(this);
        ActiveRevision++;
        foreach (PartyMember member in threatenedMembers)
            if (member != null) member.SetAoeThreat(this, false);
        threatenedMembers.Clear();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!trackingThreats) return;

        PartyMember member = other.GetComponentInParent<PartyMember>();
        if (member != null && member.CanTrackAoes)
            SetThreat(member, true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!trackingThreats) return;

        PartyMember member = other.GetComponentInParent<PartyMember>();
        if (member != null && threatenedMembers.Contains(member))
            RefreshThreatFor(member);
    }

    internal void RefreshThreatFor(PartyMember member)
    {
        if (!trackingThreats) return;

        if (member.CanTrackAoes && trigger.enabled)
        {
            // A member can leave with one collider while another still overlaps.
            foreach (Collider2D overlap in QueryOverlaps())
            {
                if (overlap.GetComponentInParent<PartyMember>() != member) continue;
                SetThreat(member, true);
                return;
            }
        }

        SetThreat(member, false);
    }

    private void SetThreat(PartyMember member, bool isThreatened)
    {
        bool changed = isThreatened ? threatenedMembers.Add(member) : threatenedMembers.Remove(member);
        if (changed) member.SetAoeThreat(this, isThreatened);
    }

    private void UpdateFill(float progress)
    {
        bool isLine = ability.shape == AoeShape.Line;
        fill.localScale = isLine ? new Vector3(progress, 1f, 1f) : new Vector3(progress, progress, 1f);
    }

    private void ResolveHits()
    {
        if (!trigger.enabled) return;

        HashSet<Health> hitTargets = new HashSet<Health>();
        foreach (Collider2D overlap in QueryOverlaps())
        {
            Health target = FindTarget(overlap);
            if (target != null && target.CurrentHP > 0 && hitTargets.Add(target))
                ability.Hit(target, owner != null ? owner.GetComponent<Health>() : null);
        }
    }

    private List<Collider2D> QueryOverlaps()
    {
        Physics2D.SyncTransforms();
        List<Collider2D> overlaps = new List<Collider2D>();
        trigger.Overlap(new ContactFilter2D { useTriggers = true }, overlaps);
        return overlaps;
    }

    private static Health FindTarget(Collider2D overlap)
    {
        PartyMember member = overlap.GetComponentInParent<PartyMember>();
        GameObject body = overlap.attachedRigidbody != null ? overlap.attachedRigidbody.gameObject : overlap.gameObject;
        if (member == null && body.CompareTag("Player"))
        {
            // The scene player has a body collider on the root and a PartyMember on a child.
            member = body.GetComponentInChildren<PartyMember>();
            if (member == null) return body.GetComponent<Health>();
        }

        return member != null && member.isActiveAndEnabled && member.Alive
            ? member.GetComponent<Health>()
            : null;
    }

    // Circle, cone and donut are all a "ring sector": a ring cut to an angle.
    private static float InnerRadius(BossAbility ability)
    {
        return ability.shape == AoeShape.Donut ? Mathf.Min(ability.innerRadius, ability.radius) : 0f;
    }

    private static float SectorAngle(BossAbility ability)
    {
        return ability.shape == AoeShape.Cone ? ability.coneAngle : 360f;
    }

    private static Collider2D AddTrigger(GameObject target, BossAbility ability, float innerRadius,
        float sectorAngle, Vector2[] arc)
    {
        if (ability.shape == AoeShape.Line)
        {
            BoxCollider2D line = target.AddComponent<BoxCollider2D>();
            line.isTrigger = true;
            line.size = new Vector2(ability.lineLength, ability.lineWidth);
            line.offset = new Vector2(ability.lineLength / 2f, 0f);
            return line;
        }

        if (innerRadius > 0f)
            return AddRingTrigger(target, innerRadius, ability.radius, arc);

        if (sectorAngle >= 360f)
        {
            CircleCollider2D circle = target.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = ability.radius;
            return circle;
        }

        PolygonCollider2D cone = target.AddComponent<PolygonCollider2D>();
        cone.isTrigger = true;
        Vector2[] points = new Vector2[arc.Length + 1];
        points[0] = Vector2.zero;
        for (int i = 0; i < arc.Length; i++)
            points[i + 1] = arc[i] * ability.radius;
        cone.SetPath(0, points);
        return cone;
    }

    private static PolygonCollider2D AddRingTrigger(GameObject target, float innerRadius, float outerRadius, Vector2[] arc)
    {
        PolygonCollider2D ring = target.AddComponent<PolygonCollider2D>();
        ring.isTrigger = true;
        if (innerRadius >= outerRadius)
        {
            ring.enabled = false;
            return ring;
        }

        // The last arc point repeats the first. Reverse the inner path to preserve the hole.
        int pointCount = arc.Length - 1;
        Vector2[] outerPath = new Vector2[pointCount];
        Vector2[] innerPath = new Vector2[pointCount];
        for (int i = 0; i < pointCount; i++)
        {
            outerPath[i] = arc[i] * outerRadius;
            innerPath[i] = arc[pointCount - i] * innerRadius;
        }
        ring.pathCount = 2;
        ring.SetPath(0, outerPath);
        ring.SetPath(1, innerPath);
        return ring;
    }

    private static void AddShape(GameObject target, Mesh mesh, Color color, Material material)
    {
        Color[] colors = new Color[mesh.vertexCount];
        for (int i = 0; i < colors.Length; i++) colors[i] = color;
        mesh.colors = colors;

        target.AddComponent<MeshFilter>().mesh = mesh;
        MeshRenderer meshRenderer = target.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.sortingOrder = SortingOrder;
    }

    private static Mesh RectangleMesh(float length, float width)
    {
        Mesh mesh = new Mesh();
        mesh.vertices = new[]
        {
            new Vector3(0f, -width / 2f), new Vector3(0f, width / 2f),
            new Vector3(length, width / 2f), new Vector3(length, -width / 2f)
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        return mesh;
    }

    private static Vector2[] SectorDirections(float angle)
    {
        int segments = Mathf.Max(3, Mathf.CeilToInt(angle / 6f));
        Vector2[] directions = new Vector2[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float radians = Mathf.Deg2Rad * (-angle / 2f + angle * i / segments);
            directions[i] = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
        if (angle >= 360f) directions[segments] = directions[0];
        return directions;
    }

    private static Mesh RingSectorMesh(float innerRadius, float outerRadius, Vector2[] arc)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        for (int i = 0; i < arc.Length; i++)
        {
            vertices.Add(arc[i] * innerRadius);
            vertices.Add(arc[i] * outerRadius);

            if (i == 0) continue;
            int inner = vertices.Count - 2;
            int previousInner = inner - 2;
            triangles.AddRange(new[] { previousInner, previousInner + 1, inner + 1, previousInner, inner + 1, inner });
        }

        Mesh mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }
}
