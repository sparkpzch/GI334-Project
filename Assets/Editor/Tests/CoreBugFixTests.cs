using NUnit.Framework;
using UnityEngine;

public class CoreBugFixTests
{
    [Test]
    public void HexCalculator_FindNextHexToGo_DoesNotThrowAtMapEdge_AndAllowsExactMovePoint()
    {
        var allHexes = new Hex[GameManager.WIDTH, GameManager.HEIGHT];
        var goA = new GameObject("HexA");
        var goB = new GameObject("HexB");
        var unitGo = new GameObject("TestLandUnit");

        try
        {
            var hexA = goA.AddComponent<Hex>();
            hexA.X = 0;
            hexA.Y = 0;
            allHexes[0, 0] = hexA;

            var hexB = goB.AddComponent<Hex>();
            hexB.X = 1;
            hexB.Y = 0;
            allHexes[1, 0] = hexB;

            var unit = unitGo.AddComponent<LandUnit>();
            unit.MovePoint = 1; // Equals default MoveCost (1)

            Hex next = HexCalculator.FindNextHexToGo(unit, hexA, hexB, allHexes);
            Assert.AreEqual(hexB, next, "Unit with exact MovePoint == MoveCost must be allowed to advance.");
        }
        finally
        {
            Object.DestroyImmediate(goA);
            Object.DestroyImmediate(goB);
            Object.DestroyImmediate(unitGo);
        }
    }

    [Test]
    public void EuropeStock_UpdatePrice_ClampsWithinBounds()
    {
        var stock = new EUStock(0, 1, 3, 500);
        stock.UpdatePrice(-10);
        Assert.GreaterOrEqual(stock.BidPrice, 0);
        Assert.GreaterOrEqual(stock.AskPrice, 0);

        stock.UpdatePrice(50);
        Assert.LessOrEqual(stock.BidPrice, 19);
        Assert.LessOrEqual(stock.AskPrice, 20);
    }
}
