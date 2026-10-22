using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the movement prototype scene: checkerboard ground, a few walls,
/// a rectangle player moved with WASD, and a camera that follows it.
/// Menu: Tools > Healer's Oath > Build Prototype Scene
/// </summary>
public static class PrototypeSceneBuilder
{
    private const string ArtFolder = "Assets/Art/Prototype";
    private const string SquarePath = ArtFolder + "/Square.png";
    private const string GroundPath = ArtFolder + "/Ground.png";
    private const string ScenePath = "Assets/Scenes/Prototype.unity";

    private const int GroundSize = 40; // tiles (1 tile = 1 unit)

    [MenuItem("Tools/Healer's Oath/Build Prototype Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Build Prototype Scene", "Stop Play mode first, then run this again.", "OK");
            return;
        }

        var square = CreateSprite(SquarePath, MakeSquareTexture(), 16);
        var ground = CreateSprite(GroundPath, MakeCheckerTexture(GroundSize), 1);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Lighting (URP 2D renderer needs a light, otherwise lit sprites are black)
        var light = new GameObject("Global Light 2D");
        var light2D = light.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
        light2D.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;

        // Ground
        var groundGo = new GameObject("Ground");
        var groundRenderer = groundGo.AddComponent<SpriteRenderer>();
        groundRenderer.sprite = ground;
        groundRenderer.sortingOrder = -100;

        // Walls around the edge + a few obstacles, so movement and collision are visible
        var walls = new GameObject("Walls").transform;
        float half = GroundSize / 2f;
        CreateBlock("Wall N", square, new Vector2(0, half), new Vector2(GroundSize, 1), walls);
        CreateBlock("Wall S", square, new Vector2(0, -half), new Vector2(GroundSize, 1), walls);
        CreateBlock("Wall E", square, new Vector2(half, 0), new Vector2(1, GroundSize), walls);
        CreateBlock("Wall W", square, new Vector2(-half, 0), new Vector2(1, GroundSize), walls);
        CreateBlock("Pillar 1", square, new Vector2(4, 3), new Vector2(2, 2), walls);
        CreateBlock("Pillar 2", square, new Vector2(-6, -4), new Vector2(3, 1), walls);
        CreateBlock("Pillar 3", square, new Vector2(-3, 7), new Vector2(1, 3), walls);
        CreateBlock("Pillar 4", square, new Vector2(9, -8), new Vector2(2, 2), walls);

        // Player
        var player = new GameObject("Player");
        player.transform.localScale = new Vector3(0.8f, 1.2f, 1f);
        var playerRenderer = player.AddComponent<SpriteRenderer>();
        playerRenderer.sprite = square;
        playerRenderer.color = new Color(0.35f, 0.75f, 1f);
        playerRenderer.sortingOrder = 10;
        var body = player.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        player.AddComponent<BoxCollider2D>();
        player.AddComponent<PlayerMovement>();

        // Camera
        var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
        cameraGo.transform.position = new Vector3(0, 0, -10);
        var camera = cameraGo.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 6f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
        cameraGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        cameraGo.AddComponent<AudioListener>();
        cameraGo.AddComponent<CameraFollow>().Target = player.transform;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettingsFirst(ScenePath);
        Debug.Log($"Prototype scene built at {ScenePath}");
    }

    private static void CreateBlock(string name, Sprite sprite, Vector2 position, Vector2 size, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = position;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(0.45f, 0.38f, 0.32f);
        go.AddComponent<BoxCollider2D>();
    }

    private static Texture2D MakeSquareTexture()
    {
        var tex = new Texture2D(16, 16);
        tex.SetPixels(Enumerable.Repeat(Color.white, 16 * 16).ToArray());
        return tex;
    }

    private static Texture2D MakeCheckerTexture(int size)
    {
        var a = new Color(0.36f, 0.55f, 0.30f);
        var b = new Color(0.32f, 0.50f, 0.27f);
        var tex = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, (x + y) % 2 == 0 ? a : b);
        return tex;
    }

    private static Sprite CreateSprite(string path, Texture2D texture, int pixelsPerUnit)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void AddSceneToBuildSettingsFirst(string path)
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
