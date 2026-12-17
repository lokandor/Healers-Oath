using UnityEngine;
using UnityEngine.UI;

// A Canvas row backed by a spell asset, with its description stored on that asset.
public class SpellbookEntryUI : MonoBehaviour
{
    [SerializeField] private Spell spell;
    [SerializeField] private string binding;
    [SerializeField] private Text bindingText;
    [SerializeField] private Text nameText;
    [SerializeField] private Text descriptionText;
    [SerializeField] private Text detailsText;
    [SerializeField] private Image iconImage;

    private void Awake() => Refresh();

    public void Configure(Spell entrySpell, string key)
    {
        spell = entrySpell;
        binding = key;
        Refresh();
    }

    public void Refresh()
    {
        if (spell == null) return;
        bindingText.text = binding;
        nameText.text = spell.DisplayName;
        descriptionText.text = spell.Description;
        iconImage.sprite = spell.Icon;
        iconImage.enabled = spell.Icon != null;
        detailsText.text = spell is SongSpell
            ? "SONG  |  " + spell.Cooldown.ToString("0.#") + "s COOLDOWN"
            : spell.ManaCost + " MANA  |  " + spell.Cooldown.ToString("0.#") + "s COOLDOWN" +
                (spell.CastTime > 0f ? "  |  " + spell.CastTime.ToString("0.#") + "s CAST" : "");
    }
}
