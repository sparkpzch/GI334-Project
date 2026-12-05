using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class NationBonusTests
{
    [Test]
    public void GreatBritain_RoanokeCharter_AndCashCropSales_ApplyExpectedBonuses()
    {
        Assert.AreEqual(14, NationBonusService.GetBuildSettlementToolCost(Nation.England, isFirstColony: true));
        Assert.AreEqual(20, NationBonusService.GetBuildSettlementToolCost(Nation.England, isFirstColony: false));
        Assert.AreEqual(2, NationBonusService.GetFirstColonyBonusColonists(Nation.England, isFirstColony: true));
        Assert.AreEqual(0, NationBonusService.GetFirstColonyBonusColonists(Nation.England, isFirstColony: false));

        Assert.AreEqual(1.35f, NationBonusService.GetEuropeSaleMultiplier(Nation.England, NationBonusService.PRODUCT_TOBACCO), 0.001f);
        Assert.AreEqual(1.35f, NationBonusService.GetEuropeSaleMultiplier(Nation.England, NationBonusService.PRODUCT_COTTON), 0.001f);
        Assert.AreEqual(1.00f, NationBonusService.GetEuropeSaleMultiplier(Nation.England, NationBonusService.PRODUCT_SUGAR), 0.001f);
    }

    [Test]
    public void France_NavalMovement_ColonyDefense_AndCoastalToll_ApplyExpectedBonuses()
    {
        Assert.AreEqual(2, NationBonusService.GetNavalMovementBonus(Nation.France));
        Assert.AreEqual(0, NationBonusService.GetNavalMovementBonus(Nation.England));
        Assert.AreEqual(15, NationBonusService.GetPassiveColonyTollGold(Nation.France, isCoastalOrHasDock: true));

        var atk = new CombatUnitSnapshot("Soldier", UnitType.Land, LandUnitType.FreeColonists, 4, UnitStatus.None, true, false, false);
        var def = new CombatUnitSnapshot("Garrison", UnitType.Land, LandUnitType.FreeColonists, 2, UnitStatus.None, false, false, false);

        var baseline = CombatCalculator.Evaluate(atk, def, HexType.Plain, false, true, false, Nation.England, Nation.England);
        var franceDef = CombatCalculator.Evaluate(atk, def, HexType.Plain, false, true, false, Nation.England, Nation.France);

        Assert.Greater(franceDef.EffectiveDefenderStrength, baseline.EffectiveDefenderStrength);
        Assert.IsTrue(franceDef.DefenderModifiers.Any(m => m.Label.Contains("River Fortress")));
    }

    [Test]
    public void Spain_AndesDefense_NativeRansom_AndPotosiSilverYield_ApplyExpectedBonuses()
    {
        Assert.AreEqual(150, NationBonusService.GetNativeCombatRansomGold(Nation.Spain, defeatedIsNative: true));
        Assert.AreEqual(0, NationBonusService.GetNativeCombatRansomGold(Nation.Spain, defeatedIsNative: false));
        Assert.AreEqual(1.60f, NationBonusService.GetSilverYieldMultiplier(Nation.Spain), 0.001f);

        var atk = new CombatUnitSnapshot("Soldier", UnitType.Land, LandUnitType.FreeColonists, 4, UnitStatus.None, true, false, false);
        var def = new CombatUnitSnapshot("Rodelero", UnitType.Land, LandUnitType.FreeColonists, 2, UnitStatus.None, true, false, false);
        var baseMtn = CombatCalculator.Evaluate(atk, def, HexType.Mountains, false, false, false, Nation.England, Nation.England);
        var spainMtn = CombatCalculator.Evaluate(atk, def, HexType.Mountains, false, false, false, Nation.England, Nation.Spain);

        Assert.Greater(spainMtn.EffectiveDefenderStrength, baseMtn.EffectiveDefenderStrength);
        Assert.IsTrue(spainMtn.DefenderModifiers.Any(m => m.Label.Contains("High Andes")));
    }

    [Test]
    public void Dutch_WallStreetStockadeSpeed_BurgherDefense_AndCommercialOrder_ApplyExpectedBonuses()
    {
        Assert.AreEqual(1.50f, NationBonusService.GetConstructionHammerMultiplier(Nation.Netherland, BuildingType.Stockade, false), 0.001f);
        Assert.AreEqual(1.20f, NationBonusService.GetEuropeSaleMultiplier(Nation.Netherland, NationBonusService.PRODUCT_SUGAR), 0.001f);

        var atk = new CombatUnitSnapshot("Soldier", UnitType.Land, LandUnitType.FreeColonists, 4, UnitStatus.None, true, false, false);
        var def = new CombatUnitSnapshot("Burgher", UnitType.Land, LandUnitType.FreeColonists, 2, UnitStatus.None, true, false, false);
        var baseWall = CombatCalculator.Evaluate(atk, def, HexType.Plain, false, true, true, Nation.England, Nation.England);
        var dutchWall = CombatCalculator.Evaluate(atk, def, HexType.Plain, false, true, true, Nation.England, Nation.Netherland);

        Assert.Greater(dutchWall.EffectiveDefenderStrength, baseWall.EffectiveDefenderStrength);
        Assert.IsTrue(dutchWall.DefenderModifiers.Any(m => m.Label.Contains("Burgher Militia")));
    }

    [Test]
    public void Portugal_FirstColonyBuilding_AntiCorsairNaval_AndStormImmunity_ApplyExpectedBonuses()
    {
        Assert.AreEqual(BuildingType.RumDistillersHouse, NationBonusService.GetFirstColonyFreeBuilding(Nation.Portugal, isFirstColony: true));
        Assert.IsNull(NationBonusService.GetFirstColonyFreeBuilding(Nation.Portugal, isFirstColony: false));
        Assert.AreEqual(1.30f, NationBonusService.GetConstructionHammerMultiplier(Nation.Portugal, BuildingType.Church, isFirstColony: true), 0.001f);
        Assert.IsTrue(NationBonusService.IsImmuneToStormCargoLoss(Nation.Portugal));
        Assert.IsFalse(NationBonusService.IsImmuneToStormCargoLoss(Nation.England));

        var (gold, lumber) = NationBonusService.GetNavalVictoryBounty(Nation.Portugal, defeatedIsNaval: true);
        Assert.AreEqual(100, gold);
        Assert.AreEqual(20, lumber);

        var frigate = new CombatUnitSnapshot("Frigate", UnitType.Naval, LandUnitType.FreeColonists, 16, UnitStatus.None, true, false, false);
        var enemy = new CombatUnitSnapshot("Privateer", UnitType.Naval, LandUnitType.FreeColonists, 8, UnitStatus.None, true, false, false);
        var baseNaval = CombatCalculator.Evaluate(frigate, enemy, HexType.Ocean, false, false, false, Nation.England, Nation.Spain);
        var portNaval = CombatCalculator.Evaluate(frigate, enemy, HexType.Ocean, false, false, false, Nation.Portugal, Nation.Spain);

        Assert.Greater(portNaval.EffectiveAttackerStrength, baseNaval.EffectiveAttackerStrength);
    }

    [Test]
    public void All5EuropeanFactionSOs_MatchNationalPdfProfiles()
    {
        var expected = new Dictionary<string, (string title, string leader, string unit)>
        {
            { "Assets/Scripts/FactionSO/England.asset", ("Great Britain", "Sir Walter Raleigh", "Virginia Long-Rifle Ranger") },
            { "Assets/Scripts/FactionSO/France.asset", ("Kingdom of France", "Jacques Cartier", "Compagnies Franches de la Marine") },
            { "Assets/Scripts/FactionSO/Spain.asset", ("Spanish Empire", "Francisco Pizarro", "Rodelero") },
            { "Assets/Scripts/FactionSO/Netherland.asset", ("Dutch Republic", "Peter Stuyvesant", "Burgher Militia Guard") },
            { "Assets/Scripts/FactionSO/Portugal.asset", ("Kingdom of Portugal", "Martim Afonso de Sousa", "Nau") },
        };

        foreach (var kv in expected)
        {
            var data = AssetDatabase.LoadAssetAtPath<FactionData>(kv.Key);
            Assert.IsNotNull(data, $"Missing FactionData at {kv.Key}");
            Assert.AreEqual(kv.Value.title, data.displayNationTitle, $"{kv.Key} title mismatch");
            Assert.AreEqual(kv.Value.leader, data.leaderName, $"{kv.Key} leaderName mismatch");
            Assert.IsFalse(string.IsNullOrEmpty(data.leaderBiography), $"{kv.Key} missing biography");
            Assert.IsNotNull(data.leaderTraits, $"{kv.Key} missing leaderTraits");
            Assert.AreEqual(2, data.leaderTraits.Length, $"{kv.Key} should have 2 leader traits");
            Assert.IsFalse(string.IsNullOrEmpty(data.economyTitle), $"{kv.Key} missing economyTitle");
            StringAssert.Contains(kv.Value.unit, data.uniqueUnitName, $"{kv.Key} unique unit mismatch");
        }
    }

    [Test]
    public void AllBgmAmbientAndNewSfxClips_LoadWithPositiveLength()
    {
        string[] requiredPaths =
        {
            "Audio/BGM/bgm_main_menu",
            "Audio/BGM/bgm_select_nation",
            "Audio/BGM/bgm_new_world",
            "Audio/BGM/bgm_europe_port",
            "Audio/Ambient/amb_ocean_breeze",
            "Audio/SFX/sfx_click",
            "Audio/SFX/sfx_ui_hover",
            "Audio/SFX/sfx_tab_switch",
            "Audio/SFX/sfx_nation_select",
            "Audio/SFX/sfx_start_voyage",
            "Audio/SFX/sfx_parchment_open",
            "Audio/SFX/sfx_end_turn"
        };

        foreach (string resPath in requiredPaths)
        {
            var clip = Resources.Load<AudioClip>(resPath);
            Assert.IsNotNull(clip, $"Missing AudioClip at Resources/{resPath}");
            Assert.Greater(clip.length, 0f, $"AudioClip at Resources/{resPath} has zero length");
        }
    }

    [Test]
    public void All3BuildScenes_UseScaleWithScreenSize1920x1080()
    {
        string[] scenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/SelectNation.unity",
            "Assets/Scenes/Map01.unity"
        };

        foreach (string sPath in scenes)
        {
            string yaml = File.ReadAllText(sPath);
            StringAssert.Contains("m_UiScaleMode: 1", yaml, $"{sPath} CanvasScaler must use ScaleWithScreenSize (1)");
            StringAssert.Contains("m_ReferenceResolution: {x: 1920, y: 1080}", yaml, $"{sPath} CanvasScaler reference must be 1920x1080");
        }
    }
}
