using UnityEngine;

// Ends the fight with Victory or Defeat. The result text is an OnGUI
// placeholder until the Victory/Defeat screen card.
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
        if (Outcome != Result.Fighting) return;

        if (bossHealth.CurrentHP <= 0) End(Result.Victory);
        else if (PartyMember.AliveMembers().Count == 0) End(Result.Defeat);
    }

    private void End(Result result)
    {
        Outcome = result;
        boss.enabled = false;
        foreach (DamagePattern attacker in FindObjectsByType<DamagePattern>())
            attacker.enabled = false;
    }

    private void OnGUI()
    {
        if (Outcome == Result.Fighting) return;

        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 64, alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = Outcome == Result.Victory ? Color.yellow : Color.red;
        GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), Outcome.ToString(), style);
    }
}
