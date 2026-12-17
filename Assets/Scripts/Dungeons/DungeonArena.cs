using UnityEngine;
using UnityEngine.UI;

// Sets up the arena for the current dungeon
// has to run before Boss
[DefaultExecutionOrder(-100)]
public class DungeonArena : MonoBehaviour
{
    [SerializeField, Tooltip("Played when the Game scene is started directly, without the main menu.")]
    private DungeonData editorDungeon;
    [SerializeField, Tooltip("Optional. Defaults to the main camera.")]
    private Camera arenaCamera;

    [SerializeField, Tooltip("Optional. Shows the dungeon name and which boss this is.")]
    private Text label;

    private void Awake()
    {
        if (!DungeonRun.IsActive && editorDungeon != null && editorDungeon.IsPlayable)
            DungeonRun.Begin(editorDungeon);

        DungeonData dungeon = DungeonRun.Dungeon;
        if (label != null) label.gameObject.SetActive(dungeon != null);
        if (dungeon == null) return;

        if (label != null)
            label.text = dungeon.displayName.ToUpperInvariant()
                + "   ·   BOSS " + (DungeonRun.BossIndex + 1) + " / " + DungeonRun.BossCount;

        if (arenaCamera == null) arenaCamera = Camera.main;
        if (arenaCamera != null) arenaCamera.backgroundColor = dungeon.backgroundColor;
        if (dungeon.arenaPrefab != null) Instantiate(dungeon.arenaPrefab, transform);
    }
}
