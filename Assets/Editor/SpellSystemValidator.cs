using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SpellSystemValidator
{
    private static readonly string[] ActionNames =
    {
        "Spell1", "Spell2", "Spell3", "Spell4", "Spell5", "SpellQ", "SpellE"
    };

    private static readonly string[] BindingPaths =
    {
        "<Keyboard>/1", "<Keyboard>/2", "<Keyboard>/3", "<Keyboard>/4",
        "<Keyboard>/5", "<Keyboard>/q", "<Keyboard>/e"
    };

    [MenuItem("Tools/Healer's Oath/Validate Spell System")]
    public static void Validate()
    {
        Spell quickHeal = ValidateSpell(
            "QuickHeal", 3f, typeof(HealSpellEffect), SpellTargetType.Single, 30f);
        ValidateSpell(
            "GreaterHeal", 5f, typeof(HealSpellEffect), SpellTargetType.Single, 30f);
        ValidateSpell(
            "Regeneration", 6f, typeof(ApplyStatusEffectSpellEffect), SpellTargetType.Single, 30f);
        ValidateSpell("SelfHeal", 5f, typeof(HealSpellEffect), SpellTargetType.Self);
        ValidateSpell("PartyHeal", 8f, typeof(HealSpellEffect), SpellTargetType.Party);
        ValidateSpell("AreaHeal", 6f, typeof(HealSpellEffect), SpellTargetType.Area, 4f);
        ValidateSpell("PartyRegeneration", 10f,
            typeof(ApplyStatusEffectSpellEffect), SpellTargetType.Party);
        ValidateInputActions();
        ValidatePrefabs();
        ValidatePrototypeScene();
        ValidateDemoScene();
        RunRuntimeSmokeTest(quickHeal);
        Debug.Log("Spell system validation passed.");
    }

    private static Spell ValidateSpell(
        string assetName, float cooldown, System.Type effectType,
        SpellTargetType targetType = SpellTargetType.Single, float range = 0f)
    {
        string path = "Assets/ScriptableObjects/Spells/" + assetName + ".asset";
        Spell spell = AssetDatabase.LoadAssetAtPath<Spell>(path);
        Require(spell != null, "Missing spell asset: " + path);
        Require(spell.Icon != null, spell.DisplayName + " has no icon.");
        Require(Mathf.Approximately(spell.Cooldown, cooldown),
            spell.DisplayName + " has an unexpected cooldown.");
        Require(Mathf.Approximately(spell.CastTime, 0f),
            spell.DisplayName + " must be instant in the current tier.");
        Require(spell.TargetType == targetType,
            spell.DisplayName + " has an unexpected target type.");
        Require(Mathf.Approximately(spell.Range, range),
            spell.DisplayName + " has an unexpected range.");
        Require(spell.Effects.Count == 1 && spell.Effects[0] != null
            && spell.Effects[0].GetType() == effectType,
            spell.DisplayName + " has an unexpected effect list.");
        return spell;
    }

    private static void ValidateInputActions()
    {
        InputActionAsset input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
            "Assets/Settings/InputSystem_Actions.inputactions");
        Require(input != null, "Input System actions asset is missing.");

        for (int i = 0; i < ActionNames.Length; i++)
        {
            InputAction action = input.FindAction("Player/" + ActionNames[i], false);
            Require(action != null, "Missing input action: Player/" + ActionNames[i]);

            bool hasBinding = false;
            foreach (InputBinding binding in action.bindings)
                if (binding.path == BindingPaths[i]) hasBinding = true;
            Require(hasBinding, ActionNames[i] + " is not bound to " + BindingPaths[i]);
        }
    }

    private static void ValidatePrefabs()
    {
        GameObject player = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Player.prefab");
        try
        {
            Require(player.GetComponent<Health>() != null, "Player prefab has no Health component.");
            SpellCaster caster = player.GetComponent<SpellCaster>();
            Require(caster != null, "Player prefab has no SpellCaster component.");
            ValidateLoadout(caster);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(player);
        }

        GameObject slotPrefab = PrefabUtility.LoadPrefabContents("Assets/Prefabs/HealSpell.prefab");
        try
        {
            Require(slotPrefab.GetComponent<SpellSlotUI>() != null,
                "HealSpell prefab has no SpellSlotUI component.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(slotPrefab);
        }
    }

    private static void ValidatePrototypeScene()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/Scenes/Prototype Health.unity", OpenSceneMode.Single);
        GameObject player = FindInScene(scene, "Player");
        Require(player != null, "Prototype Health scene has no Player.");
        SpellCaster caster = player.GetComponent<SpellCaster>();
        Require(caster != null, "Prototype Health Player has no SpellCaster.");
        ValidateLoadout(caster);

        ValidateSlot(scene, "HealSpell 1", 0);
        ValidateSlot(scene, "HealSpell 2", 1);
        ValidateSlot(scene, "HoT", 2);
    }

    private static void ValidateDemoScene()
    {
        const string scenePath = "Assets/Scenes/Data-Driven Spells.unity";
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject player = FindInScene(scene, "Player");
        Require(player != null, "Data-Driven Spells scene has no Player.");
        SpellCaster caster = player.GetComponent<SpellCaster>();
        Require(caster != null, "Data-Driven Spells Player has no SpellCaster.");
        ValidateLoadout(caster, SpellCaster.SlotCount);

        string[] slotNames =
        {
            "Quick Heal Slot", "Greater Heal Slot", "Regeneration Slot", "Self Heal Slot",
            "Party Heal Slot", "Area Heal Slot", "Party Regeneration Slot"
        };
        for (int i = 0; i < slotNames.Length; i++)
        {
            ValidateSlot(scene, slotNames[i], i);
            GameObject slotObject = FindInScene(scene, slotNames[i]);
            Text keyLabel = slotObject.transform.Find("Key Label")?.GetComponent<Text>();
            Require(keyLabel != null && !string.IsNullOrWhiteSpace(keyLabel.text),
                slotNames[i] + " has no visible key label.");
        }

        Require(FindInScene(scene, "Spell Demo Instructions") != null,
            "Data-Driven Spells scene has no instructions panel.");

        bool enabledInBuild = false;
        foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            if (buildScene.path == scenePath && buildScene.enabled) enabledInBuild = true;
        Require(enabledInBuild, "Data-Driven Spells scene is not enabled in Build Settings.");
    }

    private static void ValidateLoadout(SpellCaster caster, int requiredSpellCount = 3)
    {
        var serialized = new SerializedObject(caster);
        SerializedProperty spells = serialized.FindProperty("spells");
        Require(spells.arraySize == SpellCaster.SlotCount,
            "SpellCaster must expose exactly seven slots.");
        for (int i = 0; i < requiredSpellCount; i++)
            Require(spells.GetArrayElementAtIndex(i).objectReferenceValue != null,
                "SpellCaster slot " + (i + 1) + " is empty.");
    }

    private static void ValidateSlot(Scene scene, string objectName, int expectedIndex)
    {
        GameObject gameObject = FindInScene(scene, objectName);
        Require(gameObject != null, "Missing spell slot: " + objectName);
        SpellSlotUI slot = gameObject.GetComponent<SpellSlotUI>();
        Require(slot != null, objectName + " has no SpellSlotUI component.");
        var serialized = new SerializedObject(slot);
        Require(serialized.FindProperty("slotIndex").intValue == expectedIndex,
            objectName + " points at the wrong spell slot.");
    }

    private static void RunRuntimeSmokeTest(Spell quickHeal)
    {
        Spell greaterHeal = AssetDatabase.LoadAssetAtPath<Spell>(
            "Assets/ScriptableObjects/Spells/GreaterHeal.asset");
        GameObject casterObject = new GameObject("Spell Caster Test");
        GameObject targetObject = new GameObject("Spell Target Test");
        StatusEffect castingBlock = null;
        try
        {
            Health casterHealth = casterObject.AddComponent<Health>();
            StatusEffects statusEffects = casterObject.AddComponent<StatusEffects>();
            CrowdControl crowdControl = casterObject.AddComponent<CrowdControl>();
            SpellCaster caster = casterObject.AddComponent<SpellCaster>();
            Health targetHealth = targetObject.AddComponent<Health>();

            InvokeAwake(casterHealth);
            InvokeAwake(targetHealth);
            InvokeAwake(crowdControl);
            InvokeAwake(caster);

            targetHealth.Damage(30);
            Require(caster.TryCast(quickHeal, targetHealth, out SpellCastFailure failure),
                "Quick Heal failed: " + failure);
            Require(targetHealth.CurrentHP == 90, "Quick Heal did not restore 20 HP.");
            Require(!caster.TryCast(quickHeal, targetHealth, out failure)
                && failure == SpellCastFailure.SpellCooldown,
                "Personal cooldown did not block a repeated cast.");
            Require(!caster.TryCast(greaterHeal, targetHealth, out failure)
                && failure == SpellCastFailure.GlobalCooldown,
                "Global cooldown did not block a different spell.");

            castingBlock = ScriptableObject.CreateInstance<StatusEffect>();
            castingBlock.blocksCasting = true;
            statusEffects.Apply(castingBlock);
            Require(!caster.CanCast(quickHeal, targetHealth, out failure)
                && failure == SpellCastFailure.CastingBlocked,
                "A casting-blocking status effect did not prevent casting.");

            casterHealth.Damage(casterHealth.MaxHP);
            Require(!caster.CanCast(quickHeal, targetHealth, out failure)
                && failure == SpellCastFailure.CasterDead,
                "A dead caster was allowed to cast.");
        }
        finally
        {
            if (castingBlock != null) Object.DestroyImmediate(castingBlock);
            Object.DestroyImmediate(targetObject);
            Object.DestroyImmediate(casterObject);
        }
    }

    private static void InvokeAwake(MonoBehaviour component)
    {
        MethodInfo awake = component.GetType().GetMethod(
            "Awake", BindingFlags.Instance | BindingFlags.NonPublic);
        if (awake != null) awake.Invoke(component, null);
    }

    private static GameObject FindInScene(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform current in root.GetComponentsInChildren<Transform>(true))
                if (current.name == objectName) return current.gameObject;
        }
        return null;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new System.InvalidOperationException(message);
    }
}
