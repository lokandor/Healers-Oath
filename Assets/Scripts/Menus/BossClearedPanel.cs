using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Shown between bosses: how the fight went, then on to the next boss.
// Lives on the BossClearedPanel prefab; Encounter shows it when a boss dies and more remain.
public class BossClearedPanel : MonoBehaviour
{
    [SerializeField] private Text heading;
    [SerializeField] private Text progress;

    [Header("Stats")]
    [SerializeField] private StatDisplay hps;
    [SerializeField] private StatDisplay healingDone;
    [SerializeField] private StatDisplay overheal;
    [SerializeField] private StatDisplay manaSpent;
    [SerializeField] private StatDisplay fightTime;
    [SerializeField] private StatDisplay deaths;

    public void Show(string bossName, CombatSnapshot stats)
    {
        heading.text = bossName.ToUpperInvariant() + " DEFEATED";
        progress.text = "Boss " + (DungeonRun.BossIndex + 1) + " of " + DungeonRun.BossCount + " cleared"
            + "  ·  the party is restored before the next fight";

        hps.Set(stats.Hps.ToString("0.0"));
        healingDone.Set(stats.HealingDone.ToString());
        overheal.Set(stats.Overheal.ToString());
        manaSpent.Set(stats.ManaSpent.ToString());
        fightTime.Set(MenuVisuals.FormatTime(stats.FightSeconds));
        deaths.Set(stats.Deaths.ToString());

        gameObject.SetActive(true);
    }

    // Button targets, wired in the prefab.
    public void NextBoss() => RunSelection.ContinueToNextBoss();

    public void MainMenu() => SceneManager.LoadScene("MainMenu");
}
