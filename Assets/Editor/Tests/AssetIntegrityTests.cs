using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class AssetIntegrityTests
{
    [Test]
    public void AllHexSOs_HaveNonNullTerrainSprites()
    {
        string[] guids = AssetDatabase.FindAssets("t:HexData", new[] { "Assets/Scripts/HexSO" });
        Assert.AreEqual(11, guids.Length, "Expected 11 HexSO assets.");
        foreach (string guid in guids)
        {
            var data = AssetDatabase.LoadAssetAtPath<HexData>(AssetDatabase.GUIDToAssetPath(guid));
            Assert.IsNotNull(data);
            Assert.IsNotNull(data.terrainSprites);
            Assert.Greater(data.terrainSprites.Length, 0, $"{data.name} missing terrainSprites");
            Assert.IsNotNull(data.terrainSprites[0], $"{data.name} terrainSprites[0] is null");
        }
    }

    [Test]
    public void AllNavalUnitSOs_AreBalancedAndHaveSprites()
    {
        string[] guids = AssetDatabase.FindAssets("t:NavalUnitData", new[] { "Assets/Scripts/NavalUnitSO" });
        Assert.AreEqual(6, guids.Length, "Expected 6 NavalUnitSO assets.");

        var ships = guids.Select(g => AssetDatabase.LoadAssetAtPath<NavalUnitData>(AssetDatabase.GUIDToAssetPath(g))).ToList();
        foreach (var s in ships)
        {
            Assert.IsNotNull(s.shipIcon, $"{s.unitName} missing shipIcon");
            Assert.Greater(s.price, 0, $"{s.unitName} price must be positive");
            Assert.Greater(s.cargoHoldNum, 0, $"{s.unitName} cargoHoldNum must be positive");
        }

        var manOWar = ships.First(s => s.navalUnitType == NavalUnitType.ManOWar);
        var frigate = ships.First(s => s.navalUnitType == NavalUnitType.Frigate);
        var privateer = ships.First(s => s.navalUnitType == NavalUnitType.Privateer);
        Assert.Greater(manOWar.strength, frigate.strength, "Man-O-War must be stronger than Frigate");
        Assert.Greater(frigate.strength, privateer.strength, "Frigate must be stronger than Privateer");
    }

    [Test]
    public void AllLandUnitSOs_CoverFullRosterWithSpritesAndValidPrices()
    {
        string[] guids = AssetDatabase.FindAssets("t:LandUnitData", new[] { "Assets/Scripts/LandUnitSO" });
        Assert.GreaterOrEqual(guids.Length, 27, "Expected full 27-unit LandUnitSO roster.");
        foreach (string guid in guids)
        {
            var u = AssetDatabase.LoadAssetAtPath<LandUnitData>(AssetDatabase.GUIDToAssetPath(guid));
            Assert.IsNotNull(u.unitIcon, $"{u.unitName} missing unitIcon");
            if (u.landUnitType != LandUnitType.PlainIndians && u.landUnitType != LandUnitType.TropicalIndians)
                Assert.Greater(u.price, 0, $"Trainable European unit {u.unitName} must have price > 0");
        }
    }

    [Test]
    public void All16ProductSOs_And13FactionSOs_HaveSprites()
    {
        string[] pGuids = AssetDatabase.FindAssets("t:ProductData", new[] { "Assets/Scripts/ProductSO" });
        Assert.AreEqual(16, pGuids.Length);
        foreach (string g in pGuids)
        {
            var p = AssetDatabase.LoadAssetAtPath<ProductData>(AssetDatabase.GUIDToAssetPath(g));
            Assert.IsNotNull(p.icons);
            Assert.Greater(p.icons.Length, 0);
            Assert.IsNotNull(p.icons[0], $"{p.productName} missing icon");
        }

        string[] fGuids = AssetDatabase.FindAssets("t:FactionData", new[] { "Assets/Scripts/FactionSO" });
        Assert.AreEqual(13, fGuids.Length);
        foreach (string g in fGuids)
        {
            var f = AssetDatabase.LoadAssetAtPath<FactionData>(AssetDatabase.GUIDToAssetPath(g));
            Assert.IsNotNull(f.leaderSprite, $"{f.nation} missing leaderSprite");
            Assert.IsNotNull(f.flagIcon, $"{f.nation} missing flagIcon");
            Assert.IsNotNull(f.townIcon, $"{f.nation} missing townIcon");
            Assert.IsFalse(string.IsNullOrEmpty(f.leaderName), $"{f.nation} missing leaderName");
        }
    }

    [Test]
    public void All16BuildingsArt_PresentInBothIsolatedAndBannerFolders()
    {
        var iso = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Art/CrownAndCompass/Buildings/Isolated" });
        var ban = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Art/CrownAndCompass/Buildings/Banners" });
        Assert.AreEqual(16, iso.Length, "Expected 16 isolated building sprites");
        Assert.AreEqual(16, ban.Length, "Expected 16 UI banner building sprites");
    }
}
