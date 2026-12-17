using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Encounter))]
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [SerializeField] private GameObject pausePage;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button mainMenuButton;

    private Encounter encounter;

    private void Awake()
    {
        encounter = GetComponent<Encounter>();
        resumeButton.onClick.AddListener(Resume);
        mainMenuButton.onClick.AddListener(ExitToMainMenu);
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

    private void Resume() => SetPaused(false);

    private void ExitToMainMenu()
    {
        SetPaused(false);
        SceneManager.LoadScene("MainMenu");
    }

    private void SetPaused(bool paused)
    {
        IsPaused = paused;
        if (pausePage != null) pausePage.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
    }
}
