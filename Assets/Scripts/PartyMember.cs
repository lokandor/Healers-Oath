using UnityEngine;

[RequireComponent(typeof(Health))]
public class PartyMember : MonoBehaviour
{
    [SerializeField] private bool alive = true;

    // Setting Alive allows healing again; it does not restore HP by itself.
    public bool Alive
    {
        get => alive;
        set => alive = value;
    }

    private HealthBarTarget bar;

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
