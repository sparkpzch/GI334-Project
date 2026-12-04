using System;
using NUnit.Framework;
using UnityEngine;

public class ValidationAndShipTests
{
    [Test]
    public void EuropePurchase_InsufficientGold_IsRejectedWithError()
    {
        var res = ValidationService.ValidateEuropeCargoPurchase(
            playerMoney: 200,
            unitAskPrice: 10,
            quantity: 50,
            productName: "Tools",
            cargoSlotCount: 0,
            passengerCount: 0,
            maxHoldSlots: 2,
            canMergeIntoExistingSlot: false);

        Assert.IsFalse(res.Allowed);
        Assert.AreEqual(AlertSeverity.Error, res.Severity);
        StringAssert.Contains("500 gold", res.Reason);
    }

    [Test]
    public void EuropePurchase_CombinedCargoAndPassengersFull_IsRejected()
    {
        var res = ValidationService.ValidateEuropeCargoPurchase(
            playerMoney: 5000,
            unitAskPrice: 5,
            quantity: 20,
            productName: "Sugar",
            cargoSlotCount: 1,
            passengerCount: 1,
            maxHoldSlots: 2,
            canMergeIntoExistingSlot: false);

        Assert.IsFalse(res.Allowed);
        Assert.AreEqual(AlertSeverity.Warning, res.Severity);
        StringAssert.Contains("2/2", res.Reason);
    }

    [Test]
    public void NavalUnit_AddCargo_CountsPassengersAndCargoTogether()
    {
        var shipGo = new GameObject("TestCaravel");
        var passGo = new GameObject("TestPassenger");
        try
        {
            var ship = shipGo.AddComponent<NavalUnit>();
            var field = typeof(NavalUnit).GetField("cargoHoldNum", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field.SetValue(ship, 2);

            var passenger = passGo.AddComponent<LandUnit>();
            ship.Passengers.Add(passenger);

            Assert.AreEqual(1, ship.UsedSlots);
            Assert.AreEqual(1, ship.FreeSlots);

            // First cargo slot fits (1 passenger + 1 cargo = 2/2)
            int left1 = ship.AddCargo(0, new Cargo(1, 60));
            Assert.AreEqual(0, left1);
            Assert.AreEqual(2, ship.UsedSlots);
            Assert.IsFalse(ship.HasFreeSlot);

            // Second distinct product MUST be rejected (full)
            int left2 = ship.AddCargo(1, new Cargo(2, 40));
            Assert.AreEqual(40, left2);
            Assert.AreEqual(1, ship.CargoList.Count);

            // Merging same product (id 1) into partial stack up to 100 succeeds without using extra slot
            int left3 = ship.AddCargo(0, new Cargo(1, 50));
            Assert.AreEqual(10, left3);
            Assert.AreEqual(100, ship.CargoList[0].Quantity);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(shipGo);
            UnityEngine.Object.DestroyImmediate(passGo);
        }
    }

    [Test]
    public void BuildSettlementValidation_ExplainsForestAndAdjacentTown()
    {
        var forestRes = ValidationService.ValidateBuildSettlement(
            LandUnitType.HardyPioneers, UnitStatus.None, HexType.Grassland,
            hasForest: true, hasTown: false, hasAdjacentTown: false, toolsNum: 100);
        Assert.IsFalse(forestRes.Allowed);
        StringAssert.Contains("Clear Forest", forestRes.Suggestion);

        var adjRes = ValidationService.ValidateBuildSettlement(
            LandUnitType.HardyPioneers, UnitStatus.None, HexType.Grassland,
            hasForest: false, hasTown: false, hasAdjacentTown: true, toolsNum: 100);
        Assert.IsFalse(adjRes.Allowed);
        StringAssert.Contains("adjacent", adjRes.Reason);
    }

    [Test]
    public void VoyageEventSystem_ResolvesAllBranchesDeterministically()
    {
        var rng = new System.Random(42);

        var safeStorm = VoyageEventSystem.ResolveStorm(true, rng);
        Assert.AreEqual(1, safeStorm.TurnDelta);
        Assert.AreEqual(0f, safeStorm.CargoLossFraction);

        var payPirates = VoyageEventSystem.ResolvePirateAmbush(PirateResponse.PayTribute, 2, false, 4, 1000, rng);
        Assert.AreEqual(-VoyageEventSystem.PIRATE_TRIBUTE_COST, payPirates.GoldDelta);

        var winds = VoyageEventSystem.ResolveTradeWinds();
        Assert.AreEqual(-1, winds.TurnDelta);

        var castawayFull = VoyageEventSystem.ResolveCastaways(false);
        Assert.IsFalse(castawayFull.GrantCastawayColonist);
        Assert.Greater(castawayFull.GoldDelta, 0);

        var castawayFree = VoyageEventSystem.ResolveCastaways(true);
        Assert.IsTrue(castawayFree.GrantCastawayColonist);
    }
}
