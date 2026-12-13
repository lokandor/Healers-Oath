using UnityEngine;
using UnityEngine.SceneManagement;

// Ends the fight and opens its result screen.
[RequireComponent(typeof(CombatStats))]
public class Encounter : MonoBehaviour
{
    public enum Result { Fighting, Victory, Defeat }

    public Result Outcome { get; private set; }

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
        GetComponent<CombatStats>().Finish();
        SceneManager.LoadScene(result == Result.Victory ? "Victory" : "Defeat");
    }
}
