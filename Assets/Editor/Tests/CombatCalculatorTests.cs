using System;
using NUnit.Framework;

public class CombatCalculatorTests
{
    [Test]
    public void TerrainAndFortificationModifiers_IncreaseDefenderEffectiveStrength()
    {
        var atk = new CombatUnitSnapshot("Soldier", UnitType.Land, LandUnitType.FreeColonists, 3, UnitStatus.None, true, true, false);
        var def = new CombatUnitSnapshot("Indian", UnitType.Land, LandUnitType.PlainIndians, 2, UnitStatus.Fortified, true, false, false);

        var clear = CombatCalculator.Evaluate(atk, def, HexType.Plain, false, false, false);
        var forest = CombatCalculator.Evaluate(atk, def, HexType.Grassland, true, false, false);
        var mountain = CombatCalculator.Evaluate(atk, def, HexType.Mountains, false, false, false);

        Assert.Greater(forest.EffectiveDefenderStrength, clear.EffectiveDefenderStrength);
        Assert.Greater(mountain.EffectiveDefenderStrength, forest.EffectiveDefenderStrength);
        Assert.Less(mountain.AttackerWinChancePercent, clear.AttackerWinChancePercent);
    }

    [Test]
    public void Stockade_AndVeteranMusket_ApplyExactExpectedBonuses()
    {
        var vet = new CombatUnitSnapshot("Veteran", UnitType.Land, LandUnitType.VeteranSoldiers, 4, UnitStatus.None, true, true, false);
        var guard = new CombatUnitSnapshot("Defender", UnitType.Land, LandUnitType.FreeColonists, 2, UnitStatus.None, false, false, false);

        var preview = CombatCalculator.Evaluate(vet, guard, HexType.Plain, false, true, true);
        // Veteran (4) + 50% Musket + 50% Veteran = 4 * 2.0 = 8.0
        Assert.AreEqual(8.0f, preview.EffectiveAttackerStrength, 0.01f);
        // Defender (2) + 75% Stockade = 2 * 1.75 = 3.5
        Assert.AreEqual(3.5f, preview.EffectiveDefenderStrength, 0.01f);
        Assert.GreaterOrEqual(preview.AttackerWinChancePercent, 65);
    }

    [Test]
    public void NavalCombat_ManOWarDominatesUnarmedMerchantman()
    {
        var manOWar = new CombatUnitSnapshot("Man-O-War", UnitType.Naval, LandUnitType.FreeColonists, 28, UnitStatus.None, true, false, false);
        var caravel = new CombatUnitSnapshot("Caravel", UnitType.Naval, LandUnitType.FreeColonists, 2, UnitStatus.None, false, false, false);

        var preview = CombatCalculator.Evaluate(manOWar, caravel, HexType.Ocean, false, false, false);
        Assert.AreEqual(95, preview.AttackerWinChancePercent);
    }

    [Test]
    public void Cavalry_BonusOnOpenGround_PenaltyInForest()
    {
        var cav = new CombatUnitSnapshot("Scout", UnitType.Land, LandUnitType.SeasonedScouts, 4, UnitStatus.None, true, false, true);
        var def = new CombatUnitSnapshot("Defender", UnitType.Land, LandUnitType.PlainIndians, 2, UnitStatus.None, true, false, false);

        var openPreview = CombatCalculator.Evaluate(cav, def, HexType.Plain, false, false, false);
        var forestPreview = CombatCalculator.Evaluate(cav, def, HexType.Grassland, true, false, false);

        Assert.AreEqual(5.0f, openPreview.EffectiveAttackerStrength, 0.01f);   // +25%
        Assert.AreEqual(3.0f, forestPreview.EffectiveAttackerStrength, 0.01f); // -25%
    }
}
