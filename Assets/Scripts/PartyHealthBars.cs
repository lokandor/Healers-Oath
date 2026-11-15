using UnityEngine;
using UnityEngine.UI;

public class PartyHealthBars : MonoBehaviour
{
    [SerializeField] private HealthBarTarget template;

    private void Awake()
    {
        if (GetComponent<LayoutGroup>() == null)
        {
            var layout = gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.spacing = 8f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        if (template == null)
            template = GetComponentInChildren<HealthBarTarget>(true);

        if (template != null)
            template.gameObject.SetActive(false);
    }

    public HealthBarTarget CreateBar(Health member)
    {
        if (template == null)
        {
            Debug.LogError("Assign a HealthBar template to PartyHealthBars.", this);
            return null;
        }

        HealthBarTarget bar = Instantiate(template, transform, false);
        bar.name = member.name + " HealthBar";
        bar.Bind(member);
        // Layout groups display children in sibling order, regardless of spawn order.
        if (BelongsToPlayer(member.transform))
            bar.transform.SetAsFirstSibling();
        bar.gameObject.SetActive(true);
        return bar;
    }

    private static bool BelongsToPlayer(Transform unit)
    {
        // Health may live on a child PartyMember of the tagged Player object.
        for (Transform current = unit; current != null; current = current.parent)
            if (current.CompareTag("Player")) return true;
        return false;
    }
}
