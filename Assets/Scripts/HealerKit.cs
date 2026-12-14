using System;
using UnityEngine;

// Swaps the spell bar for the healer picked in the main menu.
// Bard spells replace the Priest spells at the same index; the Bard has no mana.
[RequireComponent(typeof(SpellCaster))]
public class HealerKit : MonoBehaviour
{
    [SerializeField] private Spell[] priestSpells = new Spell[SpellCaster.SlotCount];
    [SerializeField] private Spell[] bardSpells = new Spell[SpellCaster.SlotCount];

    private void Start()
    {
        if (RunSelection.Healer != HealerChoice.Bard) return;

        foreach (SpellSlotUI slot in FindObjectsByType<SpellSlotUI>(FindObjectsInactive.Include))
        {
            int index = Array.IndexOf(priestSpells, slot.Spell);
            if (index >= 0 && index < bardSpells.Length && bardSpells[index] != null)
                slot.SetSpell(bardSpells[index]);
        }

        Mana mana = GetComponent<Mana>();
        if (mana != null) mana.enabled = false;
        SongStrip strip = GetComponent<SongStrip>();
        if (strip == null) strip = gameObject.AddComponent<SongStrip>();

        PartyHealthBars frames = FindAnyObjectByType<PartyHealthBars>();
        if (frames != null) ((RectTransform)frames.transform).anchoredPosition += Vector2.up * strip.Height;
    }
}
