using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Encounter))]
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    private Encounter encounter;

    private void Awake()
    {
        encounter = GetComponent<Encounter>();
        SetPaused(false);
    }

    private void Update()
    {
        if (encounter.Outcome != Encounter.Result.Fighting || Keyboard.current == null
            || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        SetPaused(!IsPaused);
    }

    private void OnDisable()
    {
        if (IsPaused) SetPaused(false);
    }

    private void OnGUI()
    {
        GameFont.UseInGUI();
        if (!IsPaused) return;

        // Draw above the mana bar and boss labels. Unity reads the depth when
        // OnGUI returns, so it must not be reset at the end.
        GUI.depth = -100;
        Matrix4x4 previous = MenuVisuals.BeginCanvas();
        MenuVisuals.DrawTitle();
        MenuVisuals.Text(new Rect(160f, 226f, 480f, 70f),
            "PAUSED", 46, MenuVisuals.Cream, FontStyle.Bold);

        bool resume = MenuVisuals.Action(new Rect(266f, 360f, 268f, 52f),
            "RESUME", MenuVisuals.Heal);
        bool exit = MenuVisuals.Action(new Rect(266f, 435f, 268f, 52f),
            "MAIN MENU", MenuVisuals.Gold);
        MenuVisuals.EndCanvas(previous);

        if (resume) SetPaused(false);
        else if (exit)
        {
            SetPaused(false);
            SceneManager.LoadScene("MainMenu");
        }
    }

    private static void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
    }
}
