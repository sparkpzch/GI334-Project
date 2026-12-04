using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class TownEconomyTests
{
    private List<BuildingData> LoadCatalog()
    {
        string[] guids = AssetDatabase.FindAssets("t:BuildingData", new[] { "Assets/Scripts/BuildingSO" });
        var list = new List<BuildingData>();
        foreach (var g in guids)
            list.Add(AssetDatabase.LoadAssetAtPath<BuildingData>(AssetDatabase.GUIDToAssetPath(g)));
        return list;
    }

    private List<TownBuildingState> BuildAllStates(bool allBuilt = true)
    {
        var list = new List<TownBuildingState>();
        for (int i = 0; i < 16; i++)
            list.Add(new TownBuildingState((BuildingType)i, allBuilt, i));
        return list;
    }

    [Test]
    public void All16BuildingSOs_ExistWithIsolatedAndBannerSprites()
    {
        var catalog = LoadCatalog();
        Assert.AreEqual(16, catalog.Count, "Expected all 16 BuildingData SOs.");
        foreach (var b in catalog)
        {
            Assert.IsNotNull(b.isolatedSprite, $"{b.buildingName} missing isolatedSprite");
            Assert.IsNotNull(b.bannerSprite, $"{b.buildingName} missing bannerSprite");
        }
    }

    [Test]
    public void FoodConsumption_GrowthAt200_AndStarvationPenaltyOnDeficit()
    {
        var catalog = LoadCatalog();
        var states = BuildAllStates(false);
        int[] wh = new int[16];
        wh[0] = 198;
        int[] yield = new int[16];
        yield[0] = 8; // Pop 2 consumes 4 -> net +4 -> reaches 202 -> grows!
        int starveTurns = 0;
        BuildingType? active = null;
        int prog = 0;

        var rep = TownEconomyProcessor.ProcessTurn("Jamestown", wh, yield, 2, ref starveTurns, catalog, states, false, ref active, ref prog);
        Assert.IsTrue(rep.GrewNewColonist);
        Assert.IsFalse(rep.IsStarving);
        Assert.AreEqual(2, wh[0]);

        // Now test Starvation over 2 consecutive turns
        wh[0] = 0;
        yield[0] = 0;
        var s1 = TownEconomyProcessor.ProcessTurn("Jamestown", wh, yield, 2, ref starveTurns, catalog, states, false, ref active, ref prog);
        Assert.IsTrue(s1.IsStarving);
        Assert.IsFalse(s1.LostColonistToStarvation);
        Assert.AreEqual(1, starveTurns);

        var s2 = TownEconomyProcessor.ProcessTurn("Jamestown", wh, yield, 2, ref starveTurns, catalog, states, false, ref active, ref prog);
        Assert.IsTrue(s2.IsStarving);
        Assert.IsTrue(s2.LostColonistToStarvation);
    }

    [Test]
    public void ProcessingChains_AndExpertX2_ProduceExpectedGoods()
    {
        var catalog = LoadCatalog();
        var states = BuildAllStates(true);
        var w1Go = new GameObject("Distiller");
        var w2Go = new GameObject("FreeColonist");
        try
        {
            var expertDistiller = w1Go.AddComponent<LandUnit>();
            expertDistiller.LandUnitType = LandUnitType.RumDistillers;

            var freeWeaver = w2Go.AddComponent<LandUnit>();
            freeWeaver.LandUnitType = LandUnitType.FreeColonists;

            TownEconomyProcessor.FindState(states, BuildingType.RumDistillersHouse).assignedWorkers.Add(expertDistiller);
            TownEconomyProcessor.FindState(states, BuildingType.WeaversHouse).assignedWorkers.Add(freeWeaver);

            int[] wh = new int[16];
            wh[0] = 50; // Food
            wh[1] = 10; // Sugar
            wh[3] = 10; // Cotton
            int[] yield = new int[16];
            yield[0] = 6;

            int starve = 0;
            BuildingType? active = null;
            int prog = 0;

            TownEconomyProcessor.ProcessTurn("Jamestown", wh, yield, 2, ref starve, catalog, states, false, ref active, ref prog);

            // Master Distiller produces 3 * 2 = 6 Rum from 6 Sugar
            Assert.AreEqual(4, wh[1], "Sugar should decrease by 6");
            Assert.AreEqual(6, wh[9], "Expert Distiller should produce 6 Rum (x2)");

            // Free Colonist Weaver produces base 3 Cloth from 3 Cotton
            Assert.AreEqual(7, wh[3], "Cotton should decrease by 3");
            Assert.AreEqual(3, wh[11], "Free Colonist should produce 3 Cloth");
        }
        finally
        {
            Object.DestroyImmediate(w1Go);
            Object.DestroyImmediate(w2Go);
        }
    }

    [Test]
    public void EconomyProcessor_PerformanceFor20Towns_Under5Ms()
    {
        var catalog = LoadCatalog();
        var states = BuildAllStates(true);
        var sw = Stopwatch.StartNew();

        for (int t = 0; t < 20; t++)
        {
            int[] wh = new int[16];
            wh[0] = 60; wh[1] = 20; wh[5] = 20; wh[6] = 20;
            int[] yield = new int[16];
            yield[0] = 6;
            int starve = 0;
            BuildingType? active = BuildingType.Stockade;
            int prog = 0;
            TownEconomyProcessor.ProcessTurn($"Town{t}", wh, yield, 3, ref starve, catalog, states, true, ref active, ref prog, _ => 5);
        }

        sw.Stop();
        Assert.Less(sw.Elapsed.TotalMilliseconds, 5.0, $"20 towns took {sw.Elapsed.TotalMilliseconds:F2} ms");
    }
}
