using UnityEngine;
using UnityEngine.UI;

// One spell in the spellbook
public class SpellbookEntryUI : MonoBehaviour
{
    [SerializeField] private Spell spell;
    [SerializeField] private string binding;
    [SerializeField] private Text bindingText;
    [SerializeField] private Text nameText;
    [SerializeField] private Text descriptionText;
    [SerializeField] private Text detailsText;
    [SerializeField] private Image iconImage;

    private void OnEnable() => Refresh();

    private void Refresh()
    {
        if (spell == null) return;
        bindingText.text = binding;
        nameText.text = spell.DisplayName;
        descriptionText.text = spell.Description;
        iconImage.sprite = spell.Icon;
        iconImage.enabled = spell.Icon != null;
        const string separator = " | ";
        string casting = spell is SongSpell ? "Song" : $"{spell.ManaCost} mana";
        string details = $"{casting}{separator}{spell.Cooldown:0.#}s cooldown";
        if (!(spell is SongSpell) && spell.CastTime > 0f)
            details += $"{separator}{spell.CastTime:0.#}s cast";
        string effects = SpellEffectText.Format(spell, separator);
        if (!string.IsNullOrEmpty(effects)) details += separator + effects;

        detailsText.resizeTextForBestFit = true;
        detailsText.resizeTextMinSize = Mathf.Min(9, detailsText.fontSize);
        detailsText.resizeTextMaxSize = detailsText.fontSize;
        detailsText.text = details;
    }
}
