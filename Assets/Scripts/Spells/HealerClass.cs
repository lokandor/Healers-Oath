using System.Collections.Generic;
using UnityEngine;

// One playable healer: its spell bar and which systems it uses.
[CreateAssetMenu(menuName = "Healer's Oath/Healer Class")]
public class HealerClass : ScriptableObject
{
    [SerializeField, Tooltip("The main menu choice that picks this healer.")] private HealerChoice choice;
    [SerializeField, Tooltip("In spell bar order: 1-5, Q, E.")]
    private Spell[] spells = new Spell[SpellCaster.SlotCount];
    [SerializeField] private bool usesMana = true;
    [SerializeField, Tooltip("Plays spells as songs on the note highway.")] private bool usesSongs;
    [SerializeField, TextArea(4, 10), Tooltip("Controls help shown in the Game scene.")] private string controlsHelp;

    public HealerChoice Choice => choice;
    public string ControlsHelp => controlsHelp;
    public IReadOnlyList<Spell> Spells => spells;
    public bool UsesMana => usesMana;
    public bool UsesSongs => usesSongs;
}
