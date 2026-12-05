using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveGameData
{
    public int version = 1;
    public int playerNationId;
    public string nationDisplayName;
    public int gameTurn;
    public int year;
    public int playerMoney;
    public int oceanEdgeIndex;
    public bool foundNewLand;
    public bool firstTimeMakeLandfall;
    public bool firstColonyFounded;
    public bool firstSaleCompleted;
    public string savedAtUtc;

    public List<HexSaveRecord> hexes = new List<HexSaveRecord>();
    public List<FactionDiplomacyRecord> diplomacy = new List<FactionDiplomacyRecord>();
    public List<TownSaveRecord> playerTowns = new List<TownSaveRecord>();
    public List<UnitSaveRecord> playerUnits = new List<UnitSaveRecord>();
}

[Serializable]
public class HexSaveRecord
{
    public int x;
    public int y;
    public int hexType;
    public bool hasForest;
    public bool isDiscovered;
}

[Serializable]
public class FactionDiplomacyRecord
{
    public int factionIndex;
    public bool metByPlayer;
    public bool atPeaceWithPlayer;
    public int money;
}

[Serializable]
public class TownSaveRecord
{
    public string townName;
    public int x;
    public int y;
    public int[] warehouse = new int[16];
    public int crossNum;
    public int bellNum;
    public int activeConstruction = -1;
    public int constructionProgress;
    public List<int> builtBuildingTypes = new List<int>();
}

[Serializable]
public class UnitSaveRecord
{
    public int unitType; // 0=Land, 1=Naval
    public int subTypeIndex; // LandUnitData index or NavalUnitData index
    public int x;
    public int y;
    public int movePoint;
    public int unitStatus;
    public int toolsNum;
    public bool hasMusket;
    public bool hasHorse;
    public int hostShipIndex = -1; // index into playerUnits if OnBoard
    public List<int> cargoProductIds = new List<int>();
    public List<int> cargoAmounts = new List<int>();
}

public static class SaveGameManager
{
    public static string SavePath => Path.Combine(Application.persistentDataPath, "crown_compass_save.json");

    public static bool HasSaveFile() => File.Exists(SavePath);

    public static SaveGameData PeekMetadata()
    {
        if (!HasSaveFile()) return null;
        try
        {
            string json = File.ReadAllText(SavePath);
            return JsonUtility.FromJson<SaveGameData>(json);
        }
        catch
        {
            return null;
        }
    }

    public static string GetSaveSummaryLabel()
    {
        var meta = PeekMetadata();
        if (meta == null) return "Load Game (No Save)";
        string nation = string.IsNullOrEmpty(meta.nationDisplayName) ? "Saved Voyage" : meta.nationDisplayName;
        return $"Load Game (Turn {meta.gameTurn} • {nation})";
    }

    public static bool SaveCurrentGame()
    {
        var gm = GameManager.instance;
        if (gm == null || gm.PlayerFaction == null)
            return false;

        try
        {
            var pf = gm.PlayerFaction;
            var data = new SaveGameData
            {
                playerNationId = Settings.playerNationId,
                nationDisplayName = pf.DisplayNationName,
                gameTurn = gm.GameTurn,
                year = gm.Year,
                playerMoney = pf.Money,
                oceanEdgeIndex = gm.OceanEdgeIndex,
                foundNewLand = gm.FoundNewLand,
                firstTimeMakeLandfall = gm.FirstTimeMakeLandfall,
                firstColonyFounded = gm.FirstColonyFounded,
                firstSaleCompleted = gm.FirstSaleCompleted,
                savedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")
            };

            // Save map tiles
            for (int x = 0; x < GameManager.WIDTH; x++)
            {
                for (int y = 0; y < GameManager.HEIGHT; y++)
                {
                    var h = gm.AllHexes[x, y];
                    if (h == null) continue;
                    data.hexes.Add(new HexSaveRecord
                    {
                        x = x,
                        y = y,
                        hexType = (int)h.HexType,
                        hasForest = h.HasForest,
                        isDiscovered = h.Visible
                    });
                }
            }

            // Save diplomacy
            if (gm.Factions != null)
            {
                for (int i = 0; i < gm.Factions.Length; i++)
                {
                    var f = gm.Factions[i];
                    if (f == null) continue;
                    data.diplomacy.Add(new FactionDiplomacyRecord
                    {
                        factionIndex = i,
                        metByPlayer = f.MetByPlayer,
                        atPeaceWithPlayer = f.AtPeaceWithPlayer,
                        money = f.Money
                    });
                }
            }

            // Save player towns
            foreach (var town in pf.Towns)
            {
                if (town == null || town.CurHex == null) continue;
                var tr = new TownSaveRecord
                {
                    townName = town.TownName,
                    x = town.CurHex.X,
                    y = town.CurHex.Y,
                    crossNum = town.CrossNum,
                    bellNum = town.BellNum,
                    activeConstruction = town.ActiveConstruction.HasValue ? (int)town.ActiveConstruction.Value : -1,
                    constructionProgress = town.ConstructionProgress
                };
                Array.Copy(town.Warehouse, tr.warehouse, Mathf.Min(16, town.Warehouse.Length));
                foreach (var bs in town.BuildingStates)
                {
                    if (bs.isBuilt) tr.builtBuildingTypes.Add((int)bs.buildingType);
                }
                data.playerTowns.Add(tr);
            }

            // Save player units (ships first so passengers can reference hostShipIndex)
            var shipToRecordIndex = new Dictionary<NavalUnit, int>();
            foreach (var u in pf.Units)
            {
                if (u is NavalUnit ship && ship.CurHex != null)
                {
                    int idx = data.playerUnits.Count;
                    shipToRecordIndex[ship] = idx;
                    var ur = new UnitSaveRecord
                    {
                        unitType = (int)UnitType.Naval,
                        subTypeIndex = FindNavalDataIndex(gm, ship.NavalUnitType),
                        x = ship.CurHex.X,
                        y = ship.CurHex.Y,
                        movePoint = ship.MovePoint,
                        unitStatus = (int)ship.UnitStatus
                    };
                    if (ship.CargoList != null)
                    {
                        foreach (var c in ship.CargoList)
                        {
                            ur.cargoProductIds.Add(c.ProductID);
                            ur.cargoAmounts.Add(c.Quantity);
                        }
                    }
                    data.playerUnits.Add(ur);
                }
            }

            foreach (var u in pf.Units)
            {
                if (u is LandUnit lu && lu.CurHex != null)
                {
                    int hostIdx = -1;
                    if (lu.TransportShip != null && shipToRecordIndex.TryGetValue(lu.TransportShip, out int sIdx))
                        hostIdx = sIdx;

                    data.playerUnits.Add(new UnitSaveRecord
                    {
                        unitType = (int)UnitType.Land,
                        subTypeIndex = FindLandDataIndex(gm, lu.LandUnitType),
                        x = lu.CurHex.X,
                        y = lu.CurHex.Y,
                        movePoint = lu.MovePoint,
                        unitStatus = (int)lu.UnitStatus,
                        toolsNum = lu.ToolsNum,
                        hasMusket = lu.HasMusket,
                        hasHorse = lu.HasHorse,
                        hostShipIndex = hostIdx
                    });
                }
            }

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"SaveGameManager.SaveCurrentGame failed: {ex.Message}");
            return false;
        }
    }

    public static bool LoadIntoGame(GameManager gm)
    {
        if (gm == null || !HasSaveFile()) return false;

        try
        {
            string json = File.ReadAllText(SavePath);
            var data = JsonUtility.FromJson<SaveGameData>(json);
            if (data == null || data.hexes == null || data.hexes.Count == 0)
                return false;

            Settings.playerNationId = data.playerNationId;
            gm.OceanEdgeIndex = data.oceanEdgeIndex;
            gm.SelectPlayerFaction();

            // Rebuild exact saved hex map
            gm.RebuildHexesFromSave(data.hexes);

            // Restore diplomacy & gold
            if (data.diplomacy != null)
            {
                foreach (var d in data.diplomacy)
                {
                    if (d.factionIndex >= 0 && d.factionIndex < gm.Factions.Length && gm.Factions[d.factionIndex] != null)
                    {
                        gm.Factions[d.factionIndex].MetByPlayer = d.metByPlayer;
                        gm.Factions[d.factionIndex].AtPeaceWithPlayer = d.atPeaceWithPlayer;
                        gm.Factions[d.factionIndex].Money = d.money;
                    }
                }
            }

            var pf = gm.PlayerFaction;
            pf.Money = data.playerMoney;
            gm.GameTurn = Mathf.Max(1, data.gameTurn);
            gm.Year = data.year;
            gm.FoundNewLand = data.foundNewLand;
            gm.FirstTimeMakeLandfall = data.firstTimeMakeLandfall;
            gm.FirstColonyFounded = data.firstColonyFounded;
            gm.FirstSaleCompleted = data.firstSaleCompleted;

            // Spawn player towns
            if (data.playerTowns != null)
            {
                foreach (var tr in data.playerTowns)
                    gm.RestorePlayerTownFromSave(tr);
            }

            // Spawn player units (ships first, then land units)
            var spawnedShips = new Dictionary<int, NavalUnit>();
            if (data.playerUnits != null)
            {
                for (int i = 0; i < data.playerUnits.Count; i++)
                {
                    var ur = data.playerUnits[i];
                    if (ur.unitType == (int)UnitType.Naval)
                    {
                        var ship = gm.RestorePlayerNavalUnitFromSave(ur);
                        if (ship != null) spawnedShips[i] = ship;
                    }
                }
                for (int i = 0; i < data.playerUnits.Count; i++)
                {
                    var ur = data.playerUnits[i];
                    if (ur.unitType == (int)UnitType.Land)
                    {
                        NavalUnit hostShip = null;
                        if (ur.hostShipIndex >= 0) spawnedShips.TryGetValue(ur.hostShipIndex, out hostShip);
                        gm.RestorePlayerLandUnitFromSave(ur, hostShip);
                    }
                }
            }

            // Populate AI factions cleanly
            gm.PopulateRivalAndNativeFactionsForLoadedGame();

            if (pf.Units.Count > 0 && pf.Units[0] != null)
            {
                gm.SelectPlayerUnit(pf.Units[0]);
                CameraController.instance?.MoveCamera(pf.Units[0].CurPos);
            }
            else if (pf.Towns.Count > 0 && pf.Towns[0] != null)
            {
                CameraController.instance?.MoveCamera(pf.Towns[0].CurPos);
            }

            gm.NotifyGameStateChanged();
            AlertBannerController.Show(AlertSeverity.Success, "Voyage Restored", $"Loaded {pf.DisplayNationName} — Year {gm.Year}, Turn {gm.GameTurn}.");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"SaveGameManager.LoadIntoGame failed: {ex.Message}");
            return false;
        }
    }

    private static int FindLandDataIndex(GameManager gm, LandUnitType type)
    {
        for (int i = 0; i < gm.LandUnitData.Length; i++)
            if (gm.LandUnitData[i] != null && gm.LandUnitData[i].landUnitType == type)
                return i;
        return 0;
    }

    private static int FindNavalDataIndex(GameManager gm, NavalUnitType type)
    {
        for (int i = 0; i < gm.NavalUnitData.Length; i++)
            if (gm.NavalUnitData[i] != null && gm.NavalUnitData[i].navalUnitType == type)
                return i;
        return 0;
    }
}
