using UnityEngine;
using UnityEngine.UI;

// Writes the boss name, phase and HP % on the boss health bar
public class BossHealthLabel : MonoBehaviour
{
    [SerializeField] private Boss boss;
    [SerializeField] private Health health;
    [SerializeField] private Text title;
    [SerializeField] private Text percent;

    private void Update()
    {
        // phases can also change by time, so this can't wait for a health change
        string phase = boss.PhaseName;
        title.text = phase.Length > 0 ? boss.DisplayName + " - " + phase : boss.DisplayName;
        percent.text = Mathf.CeilToInt(100f * health.CurrentHP / health.MaxHP) + "%";
    }
}
