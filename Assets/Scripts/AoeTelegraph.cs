using System.Collections.Generic;
using UnityEngine;

// A red marker on the ground. It fills up while the boss casts and
// hits every party member still inside when it is full.
public class AoeTelegraph : MonoBehaviour
{
    private static readonly Color OutlineColor = new Color(1f, 0.1f, 0.1f, 0.25f);
    private static readonly Color FillColor = new Color(1f, 0.2f, 0.1f, 0.35f);
    private const int SortingOrder = -50;

    private Boss owner;
    private BossAbility ability;
    private float startedAt;
    private float duration;
    private Transform fill;

    public static void Spawn(Boss owner, BossAbility ability, Vector2 origin, float angle,
        float duration, Material material)
    {
        GameObject marker = new GameObject(ability.displayName);
        marker.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, 0f, angle));

        AoeTelegraph telegraph = marker.AddComponent<AoeTelegraph>();
        telegraph.owner = owner;
        telegraph.ability = ability;
        telegraph.startedAt = Time.time;
        telegraph.duration = duration;

        AddShape(marker, ability, OutlineColor, material);
        GameObject fillObject = new GameObject("Fill");
        fillObject.transform.SetParent(marker.transform, false);
        AddShape(fillObject, ability, FillColor, material);
        telegraph.fill = fillObject.transform;
        telegraph.UpdateFill(0f);
    }

    private void Update()
    {
        if (owner == null || !owner.IsFighting)
        {
            Destroy(gameObject);
            return;
        }

        float progress = duration <= 0f ? 1f : (Time.time - startedAt) / duration;
        UpdateFill(Mathf.Clamp01(progress));
        if (progress < 1f) return;

        foreach (Health member in PartyMember.AliveMembers())
            if (Contains(member.transform.position)) ability.Hit(member);
        Destroy(gameObject);
    }

    private void UpdateFill(float progress)
    {
        bool isLine = ability.shape == AoeShape.Line;
        fill.localScale = isLine ? new Vector3(progress, 1f, 1f) : new Vector3(progress, progress, 1f);
    }

    public bool Contains(Vector2 worldPoint)
    {
        Vector2 local = transform.InverseTransformPoint(worldPoint);

        if (ability.shape == AoeShape.Line)
            return local.x >= 0f && local.x <= ability.lineLength && Mathf.Abs(local.y) <= ability.lineWidth / 2f;

        float distance = local.magnitude;
        bool insideRing = distance <= ability.radius && distance >= InnerRadius(ability);
        bool insideAngle = Mathf.Abs(Vector2.SignedAngle(Vector2.right, local)) <= SectorAngle(ability) / 2f;
        return insideRing && insideAngle;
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

    private static void AddShape(GameObject target, BossAbility ability, Color color, Material material)
    {
        Mesh mesh = ability.shape == AoeShape.Line
            ? RectangleMesh(ability.lineLength, ability.lineWidth)
            : RingSectorMesh(InnerRadius(ability), ability.radius, SectorAngle(ability));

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

    private static Mesh RingSectorMesh(float innerRadius, float outerRadius, float angle)
    {
        int segments = Mathf.Max(3, Mathf.CeilToInt(angle / 6f));
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        for (int i = 0; i <= segments; i++)
        {
            float radians = Mathf.Deg2Rad * (-angle / 2f + angle * i / segments);
            Vector3 direction = new Vector3(Mathf.Cos(radians), Mathf.Sin(radians));
            vertices.Add(direction * innerRadius);
            vertices.Add(direction * outerRadius);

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
