using System;
using UnityEngine;

// Swaps the spell bar for the healer picked in the main menu.
// Bard spells replace the Priest spells at the same index; the Bard has no mana.
[RequireComponent(typeof(SpellCaster))]
public class HealerKit : MonoBehaviour
{
    [SerializeField] private Spell[] priestSpells = new Spell[SpellCaster.SlotCount];
    [SerializeField] private Spell[] bardSpells = new Spell[SpellCaster.SlotCount];

    [Header("Bard note art (left, down, up, right)")]
    [SerializeField] private Texture2D[] noteArt = new Texture2D[SongLanes.Count];
    [SerializeField] private Texture2D[] receptorArt = new Texture2D[SongLanes.Count];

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
        strip.SetArt(noteArt, receptorArt);
    }
}
