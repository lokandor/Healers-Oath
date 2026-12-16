using UnityEngine;
using UnityEngine.UI;

// Dresses the Game scene for the dungeon being played and shows where in it the party is.
// Runs before the Boss so a run started here is in place when the Boss picks its data.
[DefaultExecutionOrder(-100)]
public class DungeonArena : MonoBehaviour
{
    [SerializeField, Tooltip("Played when the Game scene is started directly, without the main menu.")]
    private DungeonData editorDungeon;
    [SerializeField, Tooltip("Optional. Defaults to the main camera.")]
    private Camera arenaCamera;
    [SerializeField, Tooltip("Ground used while a dungeon has no arena art: tinted per dungeon, hidden when art exists.")]
    private SpriteRenderer placeholderGround;

    [SerializeField, Tooltip("Optional. Shows the dungeon name and which boss this is.")]
    private Text label;

    private void Awake()
    {
        if (!DungeonRun.IsActive && editorDungeon != null && editorDungeon.IsPlayable)
            DungeonRun.Begin(editorDungeon);

        DungeonData dungeon = DungeonRun.Dungeon;
        if (label != null) label.gameObject.SetActive(dungeon != null);
        if (dungeon == null) return;

        // The scene is reloaded for every boss, so the label is set once here.
        if (label != null)
            label.text = dungeon.displayName.ToUpperInvariant()
                + "   ·   BOSS " + (DungeonRun.BossIndex + 1) + " / " + DungeonRun.BossCount;

        if (arenaCamera == null) arenaCamera = Camera.main;
        if (arenaCamera != null) arenaCamera.backgroundColor = dungeon.backgroundColor;
        if (dungeon.arenaPrefab != null) Instantiate(dungeon.arenaPrefab, transform);
        if (placeholderGround != null)
        {
            placeholderGround.color = dungeon.groundTint;
            placeholderGround.gameObject.SetActive(dungeon.arenaPrefab == null);
        }
    }
}
