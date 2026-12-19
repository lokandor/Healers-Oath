using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The scene owns the Canvas layout; this component only handles selection and navigation.
public class MainMenu : MonoBehaviour
{
    [SerializeField, Tooltip("Dungeons 1, 2 and 3 in order. A dungeon without bosses shows as locked.")]
    private DungeonData[] dungeons = new DungeonData[3];
    [SerializeField] private GameObject homePage;
    [SerializeField] private GameObject spellbookPage;
    [SerializeField] private GameObject creditsPage;
    [SerializeField] private GameObject priestSpellList;
    [SerializeField] private GameObject bardSpellList;
    [SerializeField] private Button[] healerButtons;
    [SerializeField] private Button[] dungeonButtons;
    [SerializeField] private Button[] difficultyButtons;
    [SerializeField] private Button[] spellbookTabs;
    [SerializeField] private Button enterButton;
    [SerializeField] private Button spellbookButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private Button spellbookBackButton;
    [SerializeField] private Button creditsBackButton;
    [SerializeField] private Text dungeonName;
    [SerializeField] private Text difficultyDescription;

    private HealerChoice healer = HealerChoice.Priest;
    private int dungeon = 1;
    private int difficulty = 1;

    private void Awake()
    {
        for (int i = 0; i < healerButtons.Length; i++)
        {
            int choice = i;
            healerButtons[i].onClick.AddListener(() => SelectHealer(choice));
        }
        for (int i = 0; i < dungeonButtons.Length; i++)
        {
            int number = i + 1;
            dungeonButtons[i].onClick.AddListener(() => SelectDungeon(number));
        }
        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            int level = i + 1;
            difficultyButtons[i].onClick.AddListener(() => SelectDifficulty(level));
        }

        spellbookTabs[0].onClick.AddListener(() => ShowSpells(HealerChoice.Priest));
        spellbookTabs[1].onClick.AddListener(() => ShowSpells(HealerChoice.Bard));
        enterButton.onClick.AddListener(EnterDungeon);
        spellbookButton.onClick.AddListener(OpenSpellbook);
        creditsButton.onClick.AddListener(OpenCredits);
        exitButton.onClick.AddListener(ExitGame);
        spellbookBackButton.onClick.AddListener(ShowHome);
        creditsBackButton.onClick.AddListener(ShowHome);

        RefreshHome();
        ShowHome();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame
            && (spellbookPage.activeSelf || creditsPage.activeSelf))
            ShowHome();
    }

    private void SelectHealer(int choice)
    {
        healer = (HealerChoice)choice;
        RefreshHome();
    }

    private void SelectDungeon(int number)
    {
        if (!IsPlayable(number)) return;
        dungeon = number;
        RefreshHome();
    }

    private void SelectDifficulty(int level)
    {
        difficulty = level;
        RefreshHome();
    }

    private void RefreshHome()
    {
        if (!IsPlayable(dungeon)) dungeon = 1;
        for (int i = 0; i < healerButtons.Length; i++)
            StyleButton(healerButtons[i], i == (int)healer, true,
                i == 0 ? MenuVisuals.Heal : MenuVisuals.Gold);
        for (int i = 0; i < dungeonButtons.Length; i++)
            StyleButton(dungeonButtons[i], i + 1 == dungeon, IsPlayable(i + 1),
                i == 0 ? MenuVisuals.Heal : i == 1 ? MenuVisuals.Gold : MenuVisuals.Danger);
        for (int i = 0; i < difficultyButtons.Length; i++)
            StyleButton(difficultyButtons[i], i + 1 == difficulty, true,
                i == 0 ? MenuVisuals.Heal : i == 1 ? MenuVisuals.Gold : MenuVisuals.Danger);

        DungeonData selected = Dungeon(dungeon);
        dungeonName.text = selected != null ? selected.displayName.ToUpperInvariant() : "";
        difficultyDescription.text = difficulty == 1 ? "Standard pace"
            : difficulty == 2 ? "Slower party, faster boss" : "Braindead party, good luck";
        enterButton.interactable = IsPlayable(dungeon);
    }

    private static void StyleButton(Button button, bool selected, bool available, Color accent)
    {
        button.interactable = available;
        Transform border = button.transform.Find("Border");
        if (border != null) border.GetComponent<Image>().color = selected ? accent
            : available ? MenuVisuals.StoneLight : MenuVisuals.Muted;
        Text label = button.GetComponentInChildren<Text>();
        if (label != null) label.color = available ? MenuVisuals.Cream : MenuVisuals.Muted;
        Transform lockIcon = button.transform.Find("Lock");
        if (lockIcon != null) lockIcon.gameObject.SetActive(!available);
    }

    private void OpenSpellbook()
    {
        homePage.SetActive(false);
        creditsPage.SetActive(false);
        spellbookPage.SetActive(true);
        ShowSpells(healer);
    }

    private void ShowSpells(HealerChoice choice)
    {
        bool priest = choice == HealerChoice.Priest;
        priestSpellList.SetActive(priest);
        bardSpellList.SetActive(!priest);
        StyleButton(spellbookTabs[0], priest, true, MenuVisuals.Heal);
        StyleButton(spellbookTabs[1], !priest, true, MenuVisuals.Gold);
    }

    private void OpenCredits()
    {
        homePage.SetActive(false);
        spellbookPage.SetActive(false);
        creditsPage.SetActive(true);
    }

    private void ShowHome()
    {
        homePage.SetActive(true);
        spellbookPage.SetActive(false);
        creditsPage.SetActive(false);
    }

    private DungeonData Dungeon(int number)
    {
        return dungeons != null && number >= 1 && number <= dungeons.Length ? dungeons[number - 1] : null;
    }

    private bool IsPlayable(int number)
    {
        DungeonData data = Dungeon(number);
        return data != null && data.IsPlayable;
    }

    private void EnterDungeon()
    {
        RunSelection.StartDungeon(Dungeon(dungeon), dungeon, healer, difficulty);
    }

    private static void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
