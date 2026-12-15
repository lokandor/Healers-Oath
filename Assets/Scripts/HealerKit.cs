using UnityEngine;
using UnityEngine.UI;

// Sets up the player for the healer picked in the main menu.
[RequireComponent(typeof(SpellCaster))]
public class HealerKit : MonoBehaviour
{
    [SerializeField] private HealerClass[] healers;
    [SerializeField, Tooltip("In spell bar order: 1-5, Q, E.")] private SpellSlotUI[] slots;
    [SerializeField] private Mana mana;
    [SerializeField] private SongCast song;
    [SerializeField] private GameObject songHighway;
    [SerializeField, Tooltip("Shows the picked healer's controls help.")] private Text controlsHelp;

    private void Start()
    {
        HealerClass healer = Selected();
        if (healer == null) return;

        for (int i = 0; i < slots.Length; i++)
            if (slots[i] != null) slots[i].SetSpell(i < healer.Spells.Count ? healer.Spells[i] : null);

        if (mana != null) mana.enabled = healer.UsesMana;
        if (song != null) song.enabled = healer.UsesSongs;
        if (songHighway != null) songHighway.SetActive(healer.UsesSongs);
        if (controlsHelp != null && !string.IsNullOrEmpty(healer.ControlsHelp)) controlsHelp.text = healer.ControlsHelp;
    }

    private HealerClass Selected()
    {
        foreach (HealerClass healer in healers)
            if (healer != null && healer.Choice == RunSelection.Healer) return healer;
        return healers.Length > 0 ? healers[0] : null;
    }
}
