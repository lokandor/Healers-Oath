using UnityEngine;
using UnityEngine.SceneManagement;

// Ends the fight: on to the next boss of the dungeon, or to the result screen.
[RequireComponent(typeof(CombatStats))]
public class Encounter : MonoBehaviour
{
    public enum Result { Fighting, Victory, Defeat }

    [SerializeField, Tooltip("Shown between bosses. Empty = straight on to the next boss.")]
    private BossClearedPanel clearedPanel;

    public Result Outcome { get; private set; }
    // A boss died and more remain; BossClearedPanel offers the next one.
    public bool BetweenBosses { get; private set; }
    public string BossName => boss != null ? boss.DisplayName : "Boss";

    private Boss boss;
    private Health bossHealth;

    private void Start()
    {
        boss = FindAnyObjectByType<Boss>();
        if (boss == null)
        {
            Debug.LogError("Encounter needs a Boss in the scene.", this);
            enabled = false;
            return;
        }
        bossHealth = boss.GetComponent<Health>();
    }

    private void Update()
    {
        if (Outcome != Result.Fighting || PauseMenu.IsPaused)
            return;

        if (bossHealth.CurrentHP <= 0) End(Result.Victory);
        else if (PartyMember.AliveMembers().Count == 0) End(Result.Defeat);
    }

    private void End(Result result)
    {
        Outcome = result;
        boss.enabled = false;
        foreach (DamagePattern attacker in FindObjectsByType<DamagePattern>())
            attacker.enabled = false;
        // Mana draws its bar with OnGUI, which would sit on top of the uGUI cleared panel.
        foreach (Mana mana in FindObjectsByType<Mana>())
            mana.enabled = false;
        GetComponent<CombatStats>().Finish();

        if (result == Result.Victory)
        {
            DungeonRun.RecordBossDefeated(BossName, CombatStats.LastRun);
            if (!DungeonRun.OnLastBoss)
            {
                BetweenBosses = true;
                if (clearedPanel != null) clearedPanel.Show(BossName, CombatStats.LastRun);
                else RunSelection.ContinueToNextBoss();
                return;
            }
        }
        SceneManager.LoadScene(result == Result.Victory ? "Victory" : "Defeat");
    }
}
