using System.Collections.Generic;

internal static class SpellEffectText
{
    internal static string Format(Spell spell, string separator)
    {
        var stats = new List<string>(4);
        SongSpell song = spell as SongSpell;
        if (spell.TargetType == SpellTargetType.DeadPartyMember)
        {
            stats.Add($"Revive: {spell.ReviveHealthPercent}% health");
        }
        else
        {
            bool targetsGroup = spell.TargetType == SpellTargetType.Party || spell.TargetType == SpellTargetType.Area;
            string perTarget = targetsGroup ? " per target" : string.Empty;
            if (spell.HealAmount > 0)
            {
                string label = song != null ? "Base healing" : "Healing";
                string unit = perTarget;
                if (song != null && song.Scaling == SongScaling.PerNote) unit = $" per note{perTarget}";
                if (song != null && song.Scaling == SongScaling.Endless) unit = " per note";
                stats.Add($"{label}: {spell.HealAmount} HP{unit}");
            }

            StatusEffect effect = spell.StatusEffect;
            if (effect != null)
            {
                string perStack = effect.maxStacks > 1 ? " per stack" : string.Empty;
                if (effect.healingPerTick > 0)
                    stats.Add($"Healing: {effect.healingPerTick} HP/{effect.tickInterval:g}s{perStack}{perTarget} for {effect.duration:g}s");
                if (effect.absorbAmount > 0)
                    stats.Add($"Absorb: {effect.absorbAmount} damage{perStack} for up to {effect.duration:g}s");
            }
        }

        if (song != null && song.Scaling == SongScaling.Threshold)
            stats.Add($"Accuracy required: {song.Threshold:0.#%}");

        return string.Join(separator, stats);
    }
}
