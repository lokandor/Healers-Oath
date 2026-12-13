using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Ends the fight with Victory or Defeat, then lets the player restart it
// (R or the Restart button). The result text is an OnGUI placeholder until
// the Victory/Defeat screen card.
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
        if (Outcome != Result.Fighting)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Restart();
            return;
        }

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

    // Reloads the current scene, so every unit starts the fight fresh.
    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnGUI()
    {
        if (Outcome == Result.Fighting) return;

        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 64, alignment = TextAnchor.MiddleCenter };
        // Same colour on hover, or the text turns white under the mouse.
        style.normal.textColor = style.hover.textColor = Outcome == Result.Victory ? Color.yellow : Color.red;
        GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), Outcome.ToString(), style);

        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 24 };
        Rect button = new Rect((Screen.width - 220f) / 2f, Screen.height / 2f + 60f, 220f, 50f);
        if (GUI.Button(button, "Restart (R)", buttonStyle)) Restart();
    }
}
