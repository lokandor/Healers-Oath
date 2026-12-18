using System;
using System.Collections.Generic;
using UnityEngine;

public enum PartyRole { RangedDps, Tank, MeleeDps, Healer }

[RequireComponent(typeof(Health))]
public class PartyMember : MonoBehaviour
{
    [SerializeField] private bool alive = true;
    [SerializeField] private PartyRole role = PartyRole.RangedDps;
    // colour of this member's party frame
    [SerializeField] private Color frameColor = Color.white;
    private static readonly Color DeadColor = new Color(0.3f, 0.3f, 0.3f, 0.6f);
    private readonly HashSet<AoeTelegraph> threateningAoes = new HashSet<AoeTelegraph>();
    private CircleCollider2D combatHitbox;

    public IReadOnlyCollection<AoeTelegraph> ThreateningAoes => threateningAoes;
    public event Action<AoeTelegraph, bool> AoeThreatChanged;
    public Color FrameColor => frameColor;
    public PartyRole Role => BelongsToPlayer(transform) ? PartyRole.Healer : role;
    internal CircleCollider2D CombatHitbox
        => combatHitbox != null ? combatHitbox : combatHitbox = GetComponentInChildren<CircleCollider2D>();

    internal Collider2D TargetingHitbox
    {
        get
        {
            CircleCollider2D circle = CombatHitbox;
            if (circle != null && circle.isActiveAndEnabled) return circle;

            // The healer's health component is on a child, but its collider is on the player root.
            PlayerMovement player = GetComponentInParent<PlayerMovement>();
            Collider2D playerHitbox = player != null ? player.GetComponent<Collider2D>() : null;
            return playerHitbox != null && playerHitbox.isActiveAndEnabled ? playerHitbox : null;
        }
    }

    internal Vector2 CombatCenter
    {
        get
        {
            Collider2D hitbox = TargetingHitbox;
            return hitbox != null ? (Vector2)hitbox.transform.TransformPoint(hitbox.offset) : (Vector2)BodyCenter;
        }
    }

    internal static float HitboxRadius(CircleCollider2D hitbox)
        => Mathf.Max(hitbox.bounds.extents.x, hitbox.bounds.extents.y);

    // center of the sprite
    public Vector3 BodyCenter => body != null ? body.bounds.center : transform.position;

    // Shown on the party frame. The player's own member is the healer.
    public string DisplayName => BelongsToPlayer(transform) ? "Healer" : name;

    internal bool CanTrackAoes => isActiveAndEnabled && Alive && !BelongsToPlayer(transform);

    // Setting Alive allows healing again; it does not restore HP by itself.
    public bool Alive
    {
        get => alive;
        set
        {
            if (alive == value) return;
            alive = value;
            RefreshAoeThreats();
            ShowAlive();
        }
    }

    private HealthBarTarget bar;
    private SpriteRenderer body;
    private Color bodyColor;

    private void Awake()
    {
        // The player's sprite sits elsewhere under the Player object, so look upward too.
        for (Transform current = transform; current != null && body == null; current = current.parent)
            body = current.GetComponentInChildren<SpriteRenderer>();
        if (body != null) bodyColor = body.color;
    }

    // Dead members are greyed out until revived.
    private void ShowAlive()
    {
        if (body != null) body.color = alive ? bodyColor : DeadColor;
    }

    private void OnEnable() => RefreshAoeThreats();

    private void OnDisable() => RefreshAoeThreats();

    private void RefreshAoeThreats()
    {
        foreach (AoeTelegraph telegraph in AoeTelegraph.ActiveTelegraphs)
            telegraph.RefreshThreatFor(this);
    }

    internal void SetAoeThreat(AoeTelegraph telegraph, bool isThreatened)
    {
        bool changed = isThreatened ? threateningAoes.Add(telegraph) : threateningAoes.Remove(telegraph);
        if (changed) AoeThreatChanged?.Invoke(telegraph, isThreatened);
    }

    internal static bool BelongsToPlayer(Transform unit)
    {
        // The scene player has its PartyMember component on a child.
        for (Transform current = unit; current != null; current = current.parent)
            if (current.CompareTag("Player")) return true;
        return false;
    }

    public static List<Health> AliveMembers()
    {
        List<Health> alive = new List<Health>();
        foreach (PartyMember member in FindObjectsByType<PartyMember>())
        {
            Health health = member.GetComponent<Health>();
            if (member.isActiveAndEnabled && member.Alive && health.CurrentHP > 0)
                alive.Add(health);
        }
        return alive;
    }

    private void Start()
    {
        PartyHealthBars panel = FindAnyObjectByType<PartyHealthBars>();
        if (panel == null)
        {
            Debug.LogError("No PartyHealthBars component found in the scene.", this);
            return;
        }

        bar = panel.CreateBar(GetComponent<Health>());
    }

    private void OnDestroy()
    {
        if (bar != null) Destroy(bar.gameObject);
    }
}
