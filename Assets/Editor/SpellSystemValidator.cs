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

    private static readonly string[] SpellAssetNames =
    {
        "QuickHeal", "GreaterHeal", "Regeneration", "ProtectiveWard",
        "PartyHeal", "Dispel", "Revive"
    };

    [MenuItem("Tools/Healer's Oath/Validate Spell System")]
    public static void Validate()
    {
        Spell quickHeal = ValidateSpell(
            "QuickHeal", 3f, 20, null, SpellTargetType.Single, 30f, 0f, 10);
        ValidateSpell(
            "GreaterHeal", 5f, 60, null, SpellTargetType.Single, 30f, 2f, 18);
        ValidateSpell(
            "Regeneration", 6f, 0, "Regeneration", SpellTargetType.Single, 30f);
        ValidateSpell("SelfHeal", 5f, 20, null, SpellTargetType.Self);
        ValidateSpell(
            "ProtectiveWard", 6f, 0, "ProtectiveWard", SpellTargetType.Single, 30f);
        ValidateSpell("PartyHeal", 8f, 15, null, SpellTargetType.Party);
        ValidateSpell("AreaHeal", 6f, 25, null, SpellTargetType.Area, 4f);
        ValidateSpell("PartyRegeneration", 10f, 0, "Regeneration", SpellTargetType.Party);
        Spell revive = ValidateSpell("Revive", 60f, 0, null,
            SpellTargetType.DeadPartyMember, 30f);
        Require(revive.ReviveHealthPercent == 30,
            "Revive must restore 30% of maximum HP.");
        Spell dispel = ValidateSpell("Dispel", 12f, 0, null, SpellTargetType.Single, 30f);
        Require(dispel.DispelsHarmful, "Dispel must remove harmful status effects.");
        ValidateCastingEffects();
        ValidateInputActions();
        ValidatePrefabs();
        ValidatePrototypeScene();
        ValidateDemoScene();
        RunRuntimeSmokeTest(quickHeal);
        ValidateBeneficialEffects();
        RunTargetingSmokeTest();
        RunReviveSmokeTest(quickHeal, revive);
        RunDispelSmokeTest();
        RunCastingSmokeTest();
        Debug.Log("Spell system validation passed.");
    }

    private static Spell ValidateSpell(
        string assetName, float cooldown, int healAmount, string statusEffectName,
        SpellTargetType targetType = SpellTargetType.Single, float range = 0f,
        float castTime = 0f, int manaCost = 0)
    {
        string path = "Assets/ScriptableObjects/Spells/" + assetName + ".asset";
        Spell spell = AssetDatabase.LoadAssetAtPath<Spell>(path);
        Require(spell != null, "Missing spell asset: " + path);
        Require(spell.Icon != null, spell.DisplayName + " has no icon.");
        Require(Mathf.Approximately(spell.Cooldown, cooldown),
            spell.DisplayName + " has an unexpected cooldown.");
        Require(Mathf.Approximately(spell.CastTime, castTime),
            spell.DisplayName + " has an unexpected cast time.");
        Require(spell.ManaCost == manaCost,
            spell.DisplayName + " has an unexpected mana cost.");
        Require(spell.TargetType == targetType,
            spell.DisplayName + " has an unexpected target type.");
        Require(Mathf.Approximately(spell.Range, range),
            spell.DisplayName + " has an unexpected range.");
        Require(spell.HealAmount == healAmount && spell.DamageAmount == 0,
            spell.DisplayName + " has unexpected healing or damage values.");
        StatusEffect expectedStatus = statusEffectName == null ? null
            : AssetDatabase.LoadAssetAtPath<StatusEffect>(
                "Assets/ScriptableObjects/StatusEffects/" + statusEffectName + ".asset");
        if (statusEffectName != null)
            Require(expectedStatus != null, "Missing status effect asset: " + statusEffectName);
        Require(spell.StatusEffect == expectedStatus,
            spell.DisplayName + " has an unexpected status effect.");
        return spell;
    }

    private static void ValidateCastingEffects()
    {
        StatusEffect chill = AssetDatabase.LoadAssetAtPath<StatusEffect>(
            "Assets/ScriptableObjects/StatusEffects/Chill.asset");
        StatusEffect silence = AssetDatabase.LoadAssetAtPath<StatusEffect>(
            "Assets/ScriptableObjects/StatusEffects/Silence.asset");
        Require(chill != null && chill.maxStacks == 5 && chill.castSpeedPercentPerStack == -10,
            "Chill must slow cast speed by 10% per stack.");
        Require(silence != null && silence.blocksCasting && !silence.blocksMovement,
            "Silence must block casting without stopping movement.");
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
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(player);
        }

        GameObject slotPrefab = PrefabUtility.LoadPrefabContents("Assets/Prefabs/SpellSlot.prefab");
        try
        {
            SpellSlotUI slot = slotPrefab.GetComponent<SpellSlotUI>();
            Require(slot != null, "SpellSlot prefab has no SpellSlotUI component.");
            Require(slot.Spell == null && slot.InputAction == null,
                "The generic SpellSlot prefab must not contain a specific spell or input.");
            Require(slotPrefab.GetComponent<Image>().color == Color.white,
                "The generic SpellSlot prefab must use a white image tint.");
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

        for (int i = 0; i < 3; i++)
            ValidateSlot(scene, i);
    }

    private static void ValidateDemoScene()
    {
        const string scenePath = "Assets/Scenes/Data-Driven Spells.unity";
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject player = FindInScene(scene, "Player");
        Require(player != null, "Data-Driven Spells scene has no Player.");
        SpellCaster caster = player.GetComponent<SpellCaster>();
        Require(caster != null, "Data-Driven Spells Player has no SpellCaster.");

        for (int i = 0; i < SpellCaster.SlotCount; i++)
        {
            ValidateSlot(scene, i);
            string slotName = "Spell Slot " + (i + 1);
            GameObject slotObject = FindInScene(scene, slotName);
            Text keyLabel = slotObject.transform.Find("Key Label")?.GetComponent<Text>();
            Require(keyLabel != null && !string.IsNullOrWhiteSpace(keyLabel.text),
                slotName + " has no visible key label.");
        }

        Require(FindInScene(scene, "Spell Demo Instructions") != null,
            "Data-Driven Spells scene has no instructions panel.");
        GameObject bossObject = FindInScene(scene, "Boss");
        Boss boss = bossObject != null ? bossObject.GetComponent<Boss>() : null;
        Require(boss != null && new SerializedObject(boss).FindProperty("data").objectReferenceValue != null,
            "Data-Driven Spells scene needs a Boss with BossData to damage and debuff the party.");
        Require(player.GetComponent<StatusEffectsDebugControls>() != null,
            "Data-Driven Spells Player needs F5 controls to test self-dispel.");
        Require(player.GetComponent<MovementDebugControls>() != null,
            "Data-Driven Spells Player needs casting test controls.");

        bool enabledInBuild = false;
        foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            if (buildScene.path == scenePath && buildScene.enabled) enabledInBuild = true;
        Require(enabledInBuild, "Data-Driven Spells scene is not enabled in Build Settings.");
    }

    private static void ValidateSlot(Scene scene, int slotIndex)
    {
        string objectName = "Spell Slot " + (slotIndex + 1);
        GameObject gameObject = FindInScene(scene, objectName);
        Require(gameObject != null, "Missing spell slot: " + objectName);
        SpellSlotUI slot = gameObject.GetComponent<SpellSlotUI>();
        Require(slot != null, objectName + " has no SpellSlotUI component.");
        Require(gameObject.GetComponent<Image>().color == Color.white,
            objectName + " must use a white image tint.");
        Spell expectedSpell = AssetDatabase.LoadAssetAtPath<Spell>(
            "Assets/ScriptableObjects/Spells/" + SpellAssetNames[slotIndex] + ".asset");
        Require(slot.Spell == expectedSpell,
            objectName + " has the wrong Spell asset.");
        Require(slot.InputAction != null && slot.InputAction.action != null,
            objectName + " has no InputActionReference.");
        Require(slot.InputAction.action.name == ActionNames[slotIndex],
            objectName + " has the wrong input action.");
    }

    private static void RunRuntimeSmokeTest(Spell quickHeal)
    {
        Spell greaterHeal = AssetDatabase.LoadAssetAtPath<Spell>(
            "Assets/ScriptableObjects/Spells/GreaterHeal.asset");
        GameObject casterObject = new GameObject("Spell Caster Test");
        GameObject targetObject = new GameObject("Spell Target Test");
        StatusEffect castingBlock = null;
        Spell damageSpell = null;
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

            damageSpell = ScriptableObject.CreateInstance<Spell>();
            var damageData = new SerializedObject(damageSpell);
            damageData.FindProperty("damageAmount").intValue = 10;
            damageData.ApplyModifiedPropertiesWithoutUndo();
            damageSpell.Apply(targetHealth);
            Require(targetHealth.CurrentHP == 80, "Spell damage did not reduce HP.");

            Spell regeneration = AssetDatabase.LoadAssetAtPath<Spell>(
                "Assets/ScriptableObjects/Spells/Regeneration.asset");
            regeneration.Apply(targetHealth);
            Require(targetHealth.GetComponent<StatusEffects>().Has(regeneration.StatusEffect),
                "Spell status effect was not applied.");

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
            if (damageSpell != null) Object.DestroyImmediate(damageSpell);
            Object.DestroyImmediate(targetObject);
            Object.DestroyImmediate(casterObject);
        }
    }

    private static void ValidateBeneficialEffects()
    {
        Spell ward = AssetDatabase.LoadAssetAtPath<Spell>(
            "Assets/ScriptableObjects/Spells/ProtectiveWard.asset");
        StatusEffect regeneration = AssetDatabase.LoadAssetAtPath<StatusEffect>(
            "Assets/ScriptableObjects/StatusEffects/Regeneration.asset");
        Require(regeneration != null && !regeneration.isHarmful && regeneration.healingPerTick > 0,
            "Regeneration must be a beneficial heal over time.");
        Require(ward.StatusEffect != null, "Protective Ward has no status effect.");
        Require(!ward.StatusEffect.isHarmful, "Protective Ward must be beneficial.");
        Require(ward.StatusEffect.absorbAmount == 40, "Protective Ward has the wrong absorb amount.");
        Require(ward.StatusEffect.duration > 0f, "Protective Ward must be temporary.");
        Require(ward.StatusEffect.icon != null, "Protective Ward has no buff icon.");

        GameObject targetObject = new GameObject("Shield Test Target");
        try
        {
            Health health = targetObject.AddComponent<Health>();
            InvokeAwake(health);
            ward.Apply(health);
            StatusEffects effects = targetObject.GetComponent<StatusEffects>();
            Require(effects != null && effects.Has(ward.StatusEffect),
                "Ward was not applied through the spell.");

            health.Damage(25);
            Require(health.CurrentHP == 100 && effects.active[0].remainingAbsorb == 15,
                "The shield did not absorb damage before health.");
            health.DamagePercent(20);
            Require(health.CurrentHP == 95 && !effects.Has(ward.StatusEffect),
                "The exhausted shield did not pass through excess damage.");

            ward.Apply(health);
            health.Damage(10);
            ward.Apply(health);
            Require(health.CurrentHP == 95 && effects.active[0].remainingAbsorb == 40,
                "Reapplying the shield did not refresh its absorb pool.");
            effects.active[0].timeLeft = 0f;
            health.Damage(10);
            Require(health.CurrentHP == 85, "An expired shield absorbed damage.");

            effects.Apply(regeneration);
            MethodInfo applyTick = typeof(StatusEffects).GetMethod(
                "ApplyTick", BindingFlags.Instance | BindingFlags.NonPublic);
            applyTick.Invoke(effects, new object[] { effects.active[effects.active.Count - 1] });
            Require(health.CurrentHP == 95, "Regeneration did not heal on its tick.");
        }
        finally
        {
            Object.DestroyImmediate(targetObject);
        }
    }

    private static void RunReviveSmokeTest(Spell quickHeal, Spell revive)
    {
        // Opening scenes earlier in Validate can unload assets held only by
        // locals, so load them again like the other smoke tests do.
        if (quickHeal == null)
            quickHeal = AssetDatabase.LoadAssetAtPath<Spell>("Assets/ScriptableObjects/Spells/QuickHeal.asset");
        if (revive == null)
            revive = AssetDatabase.LoadAssetAtPath<Spell>("Assets/ScriptableObjects/Spells/Revive.asset");
        Require(quickHeal != null && revive != null, "Revive test spell assets are missing.");

        BossAbility gnaw = AssetDatabase.LoadAssetAtPath<BossAbility>(
            "Assets/ScriptableObjects/Bosses/TrainingBoss/Abilities/Gnaw.asset");
        Require(gnaw != null && gnaw.damage > 0,
            "Training boss Gnaw ability must deal damage.");

        GameObject casterObject = new GameObject("Revive Caster Test");
        GameObject allyObject = new GameObject("Revive Ally Test");
        try
        {
            Health casterHealth = casterObject.AddComponent<Health>();
            CrowdControl crowdControl = casterObject.AddComponent<CrowdControl>();
            SpellCaster caster = casterObject.AddComponent<SpellCaster>();
            Health allyHealth = allyObject.AddComponent<Health>();
            PartyMember ally = allyObject.AddComponent<PartyMember>();
            DamagePattern allyAI = allyObject.AddComponent<DamagePattern>();

            InvokeAwake(casterHealth);
            InvokeAwake(crowdControl);
            InvokeAwake(caster);
            InvokeAwake(allyHealth);
            InvokeAwake(allyAI);

            Require(!caster.CanCast(revive, allyHealth, out SpellCastFailure failure)
                && failure == SpellCastFailure.InvalidTarget,
                "Revive accepted a living companion: " + failure);
            for (int i = 0; i < allyHealth.MaxHP && allyHealth.CurrentHP > 0; i++)
                gnaw.Hit(allyHealth);
            Require(!ally.Alive && !PartyMember.AliveMembers().Contains(allyHealth),
                "Boss damage did not remove the dead companion from the active party.");
            Require(!(bool)typeof(DamagePattern).GetMethod("CanAct",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(allyAI, null),
                "Dead companion AI is still active.");
            Require(!caster.CanCast(quickHeal, allyHealth, out failure)
                && failure == SpellCastFailure.InvalidTarget,
                "A regular heal accepted a dead companion.");
            Require(caster.TryCast(revive, allyHealth, out failure),
                "Revive failed on a dead companion: " + failure);
            Require(ally.Alive && allyHealth.CurrentHP == 30
                && PartyMember.AliveMembers().Contains(allyHealth),
                "Revive did not restore the companion to the active party at 30% HP.");
            Require((bool)typeof(DamagePattern).GetMethod("CanAct",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(allyAI, null),
                "Companion AI did not resume after revive.");
            Require(!caster.CanCast(revive, allyHealth, out failure)
                && failure == SpellCastFailure.SpellCooldown,
                "Revive cooldown did not block a repeated cast.");
        }
        finally
        {
            Object.DestroyImmediate(allyObject);
            Object.DestroyImmediate(casterObject);
        }
    }

    private static void RunDispelSmokeTest()
    {
        Spell dispel = AssetDatabase.LoadAssetAtPath<Spell>(
            "Assets/ScriptableObjects/Spells/Dispel.asset");
        Require(dispel != null, "Dispel asset is missing from the runtime test.");
        StatusEffect wound = AssetDatabase.LoadAssetAtPath<StatusEffect>(
            "Assets/ScriptableObjects/StatusEffects/InfectedWound.asset");
        StatusEffect root = AssetDatabase.LoadAssetAtPath<StatusEffect>(
            "Assets/ScriptableObjects/StatusEffects/Root.asset");
        StatusEffect stun = AssetDatabase.LoadAssetAtPath<StatusEffect>(
            "Assets/ScriptableObjects/StatusEffects/Stun.asset");
        StatusEffect regeneration = AssetDatabase.LoadAssetAtPath<StatusEffect>(
            "Assets/ScriptableObjects/StatusEffects/Regeneration.asset");
        Require(wound != null && root != null && stun != null && regeneration != null,
            "Dispel test status effect assets are missing.");

        GameObject casterObject = new GameObject("Dispel Caster Test");
        GameObject allyObject = new GameObject("Dispel Ally Test");
        GameObject selfObject = new GameObject("Self Dispel Test");
        try
        {
            Health casterHealth = casterObject.AddComponent<Health>();
            casterObject.AddComponent<StatusEffects>();
            CrowdControl crowdControl = casterObject.AddComponent<CrowdControl>();
            SpellCaster caster = casterObject.AddComponent<SpellCaster>();
            Health allyHealth = allyObject.AddComponent<Health>();
            StatusEffects allyEffects = allyObject.AddComponent<StatusEffects>();
            allyObject.AddComponent<PartyMember>();

            InvokeAwake(casterHealth);
            InvokeAwake(crowdControl);
            InvokeAwake(caster);
            InvokeAwake(allyHealth);

            bool canCastWithoutDebuff = caster.CanCast(dispel, allyHealth,
                out SpellCastFailure failure);
            Require(!canCastWithoutDebuff && failure == SpellCastFailure.InvalidTarget,
                "Dispel accepted a target without an eligible debuff: " + failure);
            allyEffects.Apply(wound);
            allyEffects.Apply(root);
            allyEffects.Apply(stun);
            allyEffects.Apply(regeneration);
            Require(caster.TryCast(dispel, allyHealth, out failure),
                "Dispel failed on a debuffed companion: " + failure);
            Require(!allyEffects.Has(root) && allyEffects.Has(wound)
                && allyEffects.Has(stun) && allyEffects.Has(regeneration),
                "Dispel must remove only the soonest-expiring eligible debuff.");
            Require(!caster.CanCast(dispel, allyHealth, out failure)
                && failure == SpellCastFailure.SpellCooldown,
                "Dispel cooldown did not block a repeated cast.");

            Health selfHealth = selfObject.AddComponent<Health>();
            StatusEffects selfEffects = selfObject.AddComponent<StatusEffects>();
            CrowdControl selfControl = selfObject.AddComponent<CrowdControl>();
            SpellCaster selfCaster = selfObject.AddComponent<SpellCaster>();
            InvokeAwake(selfHealth);
            InvokeAwake(selfControl);
            InvokeAwake(selfCaster);
            selfEffects.Apply(regeneration);
            Require(!selfCaster.CanCast(dispel, selfHealth, out failure)
                && failure == SpellCastFailure.InvalidTarget,
                "Dispel accepted a beneficial effect without a debuff.");
            selfEffects.Apply(wound);
            Require(selfCaster.TryCast(dispel, selfHealth, out failure)
                && !selfEffects.Has(wound) && selfEffects.Has(regeneration),
                "Dispel failed to remove a harmful effect from the caster.");
        }
        finally
        {
            Object.DestroyImmediate(selfObject);
            Object.DestroyImmediate(allyObject);
            Object.DestroyImmediate(casterObject);
        }
    }

    private static void RunCastingSmokeTest()
    {
        Spell greaterHeal = AssetDatabase.LoadAssetAtPath<Spell>(
            "Assets/ScriptableObjects/Spells/GreaterHeal.asset");
        Spell quickHeal = AssetDatabase.LoadAssetAtPath<Spell>(
            "Assets/ScriptableObjects/Spells/QuickHeal.asset");
        StatusEffect chill = AssetDatabase.LoadAssetAtPath<StatusEffect>(
            "Assets/ScriptableObjects/StatusEffects/Chill.asset");
        StatusEffect silence = AssetDatabase.LoadAssetAtPath<StatusEffect>(
            "Assets/ScriptableObjects/StatusEffects/Silence.asset");
        StatusEffect stun = AssetDatabase.LoadAssetAtPath<StatusEffect>(
            "Assets/ScriptableObjects/StatusEffects/Stun.asset");
        Require(greaterHeal != null && quickHeal != null && chill != null
            && silence != null && stun != null, "Casting test assets are missing.");

        GameObject casterObject = new GameObject("Casting Test Player");
        GameObject targetObject = new GameObject("Casting Test Ally");
        try
        {
            Health casterHealth = casterObject.AddComponent<Health>();
            StatusEffects effects = casterObject.AddComponent<StatusEffects>();
            CrowdControl control = casterObject.AddComponent<CrowdControl>();
            SpellCaster caster = casterObject.AddComponent<SpellCaster>();
            Health targetHealth = targetObject.AddComponent<Health>();
            InvokeAwake(casterHealth);
            InvokeAwake(control);
            InvokeAwake(caster);
            InvokeAwake(targetHealth);
            targetHealth.Damage(80);

            Require(caster.TryCast(greaterHeal, targetHealth, out SpellCastFailure failure)
                && caster.IsCasting && targetHealth.CurrentHP == 20,
                "Greater Heal must start a cast without healing immediately.");
            Require(!caster.CanCast(quickHeal, targetHealth, out failure)
                && failure == SpellCastFailure.AlreadyCasting,
                "An instant spell was allowed during a cast.");
            caster.CancelCast();
            Require(!caster.IsCasting && caster.GetCooldownRemaining(greaterHeal) == 0f
                && targetHealth.CurrentHP == 20,
                "A cancelled cast healed or started cooldown.");

            Require(caster.TryCast(greaterHeal, targetHealth, out failure),
                "Greater Heal could not restart after cancellation.");
            casterObject.transform.position = Vector3.right;
            InvokeUpdate(caster);
            Require(!caster.IsCasting && targetHealth.CurrentHP == 20,
                "Moving did not cancel the cast.");
            casterObject.transform.position = Vector3.zero;

            Require(caster.TryCast(greaterHeal, targetHealth, out failure),
                "Greater Heal could not start before stun.");
            effects.Apply(stun);
            InvokeUpdate(caster);
            Require(!caster.IsCasting && targetHealth.CurrentHP == 20,
                "Stun did not cancel the cast.");
            effects.Remove(stun);

            Require(caster.TryCast(greaterHeal, targetHealth, out failure),
                "Greater Heal could not start before silence.");
            effects.Apply(silence);
            InvokeUpdate(caster);
            Require(!caster.IsCasting && targetHealth.CurrentHP == 20,
                "Silence did not cancel the cast.");
            effects.Remove(silence);

            effects.Apply(chill);
            effects.Apply(chill);
            Require(Mathf.Approximately(effects.CastSpeedMultiplier(), 0.8f)
                && Mathf.Approximately(caster.GetCastDuration(greaterHeal), 2.5f),
                "Two Chill stacks did not slow the cast by 20%.");
            Require(caster.TryCast(greaterHeal, targetHealth, out failure),
                "Greater Heal could not start under Chill.");
            typeof(SpellCaster).GetField("castProgress",
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(caster, greaterHeal.CastTime);
            InvokeUpdate(caster);
            Require(!caster.IsCasting && targetHealth.CurrentHP == 80
                && caster.GetCooldownRemaining(greaterHeal) > 0f,
                "Completed Greater Heal did not heal 60 HP and start cooldown.");
        }
        finally
        {
            Object.DestroyImmediate(targetObject);
            Object.DestroyImmediate(casterObject);
        }
    }

    private static void InvokeUpdate(MonoBehaviour component)
    {
        MethodInfo update = component.GetType().GetMethod(
            "Update", BindingFlags.Instance | BindingFlags.NonPublic);
        if (update != null) update.Invoke(component, null);
    }

    private static void InvokeAwake(MonoBehaviour component)
    {
        MethodInfo awake = component.GetType().GetMethod(
            "Awake", BindingFlags.Instance | BindingFlags.NonPublic);
        if (awake != null) awake.Invoke(component, null);
    }

    private static void RunTargetingSmokeTest()
    {
        GameObject casterObject = new GameObject("Targeting Test Caster");
        GameObject allyObject = new GameObject("Targeting Test Ally");
        try
        {
            Health self = casterObject.AddComponent<Health>();
            casterObject.AddComponent<StatusEffects>();
            casterObject.AddComponent<CrowdControl>();
            SpellCaster caster = casterObject.AddComponent<SpellCaster>();
            Health ally = allyObject.AddComponent<Health>();
            allyObject.AddComponent<PartyMember>();
            SpriteRenderer sprite = allyObject.AddComponent<SpriteRenderer>();
            sprite.color = Color.blue;
            InvokeAwake(self);
            InvokeAwake(ally);
            InvokeAwake(caster);

            Require(caster.ResolvePreferredTarget(null) == self,
                "Without a target, a single-target spell must fall back to self.");
            caster.SelectTarget(ally);
            Require(caster.CurrentTarget == ally && caster.ResolvePreferredTarget(null) == ally,
                "The selected party member was not used as fallback.");
            Require(sprite.color != Color.blue, "The selected character was not highlighted.");
            Require(caster.ResolvePreferredTarget(self) == self,
                "Mouseover must take priority over the selected target.");
            caster.SelectTarget(null);
            Require(sprite.color == Color.blue && caster.ResolvePreferredTarget(null) == self,
                "Clearing selection did not restore the character highlight or self fallback.");
        }
        finally
        {
            Object.DestroyImmediate(allyObject);
            Object.DestroyImmediate(casterObject);
        }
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
