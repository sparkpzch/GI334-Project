using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class PlaytestHelper
{
    public static string Step1_MainMenuAndOptions()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Scene={SceneManager.GetActiveScene().name}");
        var am = AudioManager.Instance;
        sb.AppendLine($"Audio: bgm={am?.CurrentBgm}, amb={am?.CurrentAmbient}, muted={am?.IsMuted}, musicVol={am?.MusicVolume:F2}");

        var mm = Object.FindAnyObjectByType<MainMenu>();
        sb.AppendLine($"MainMenuFound={mm != null}");

        // Open Options
        mm.OpenOptions();
        Canvas.ForceUpdateCanvases();
        bool optOpen = AudioSettingsModalController.Instance != null && AudioSettingsModalController.Instance.IsOpen;
        sb.AppendLine($"OptionsOpened={optOpen}");

        // Adjust music & dialogue speed inside Options and verify it stays open
        var ctrl = AudioSettingsModalController.Instance;
        ctrl.CycleDialogueSpeed();
        bool stillOpen = ctrl.IsOpen;
        ctrl.ResetDefaults();
        ctrl.Close();
        sb.AppendLine($"OptionsStayedOpenOnEdit={stillOpen}, ClosedCleanly={!ctrl.IsOpen}");

        // Click New Game -> transitions to SelectNation
        mm.LoadNextScene();
        sb.AppendLine("Triggered NewGame -> SelectNation");
        return sb.ToString();
    }

    public static string Step2_SelectNationAndIntro()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Scene={SceneManager.GetActiveScene().name}");
        var am = AudioManager.Instance;
        sb.AppendLine($"Audio: bgm={am?.CurrentBgm}, amb={am?.CurrentAmbient}");

        var sn = Object.FindAnyObjectByType<SelectNation>();
        if (sn == null) return "ERROR: SelectNation not found!";

        // Cycle through all 5 nations and all 3 tabs
        for (int n = 0; n < 5; n++)
        {
            sn.SelectEuropeNation(n);
            for (int t = 0; t < 3; t++)
                sn.SelectTab(t);
        }
        // Pick Great Britain (0) for playthrough
        sn.SelectEuropeNation(0);
        sn.SelectTab(0);
        sb.AppendLine($"SelectedNation={sn.CurrentNationIndex} (Settings.playerNationId={Settings.playerNationId})");

        // Trigger 3-step Intro
        sn.ShowKingsCommand();
        sb.AppendLine($"IntroStepAfterStart={sn.CurrentIntroStep}");
        return sb.ToString();
    }

    public static string Step2b_AdvanceIntroToMap01()
    {
        var sn = Object.FindAnyObjectByType<SelectNation>();
        if (sn == null) return "ERROR: SelectNation not found!";
        sn.ShowPrepareToLeave();
        sn.ShowLeftThePort();
        sn.StartGame();
        return "Launched Map01 via 3-step Intro";
    }

    public static string Step3_Map01StartAndSailToLand()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Scene={SceneManager.GetActiveScene().name}");
        var gm = GameManager.instance;
        if (gm == null) return "ERROR: GameManager.instance is null!";

        var pf = gm.PlayerFaction;
        sb.AppendLine($"PlayerFaction={pf.DisplayNationName} ({pf.LeaderName}), Gold={pf.Money}, Units={pf.Units.Count}, Turn={gm.GameTurn}, Year={gm.Year}");
        sb.AppendLine($"Audio: bgm={AudioManager.Instance?.CurrentBgm}, CursorVisible={Cursor.visible}, Lock={Cursor.lockState}");

        // Dismiss opening King Mandate
        DialogManager.instance?.ToggleKingDialog(false);

        // Find player's Caravel
        NavalUnit ship = pf.Units.OfType<NavalUnit>().FirstOrDefault();
        if (ship == null) return sb.AppendLine("ERROR: No player ship!").ToString();
        sb.AppendLine($"Ship={ship.UnitName} at ({ship.CurHex.X},{ship.CurHex.Y}), MP={ship.MovePoint}/{ship.MovePointMax}, Passengers={ship.Passengers.Count}");

        // Sail west step-by-step until adjacent to land (triggers NewLandEvent!)
        int safety = 0;
        while (!gm.FoundNewLand && safety < 20)
        {
            safety++;
            if (ship.MovePoint <= 0)
                ship.MovePoint = ship.MovePointMax; // simulate multi-turn sailing west
            int nextX = Mathf.Max(0, ship.CurHex.X - 1);
            Hex target = gm.AllHexes[nextX, ship.CurHex.Y];
            if (target.HexType == HexType.Ocean)
            {
                ship.PrepareMoveToHex(target);
                ship.StayOnHex(target);
            }
            else
            {
                gm.CheckIfFoundNewLand(ship.CurHex);
                break;
            }
        }
        sb.AppendLine($"After sailing west ({safety} steps): Ship at ({ship.CurHex.X},{ship.CurHex.Y}), FoundNewLand={gm.FoundNewLand}");
        return sb.ToString();
    }

    public static string Step4_LandfallAndFoundFirstColony()
    {
        var sb = new StringBuilder();
        var gm = GameManager.instance;
        var pf = gm.PlayerFaction;

        // Dismiss NewLand splash if open
        DialogManager.instance?.ToggleNewLandEvent(false);

        NavalUnit ship = pf.Units.OfType<NavalUnit>().FirstOrDefault();
        LandUnit pioneer = pf.Units.OfType<LandUnit>().FirstOrDefault(u => u.LandUnitType == LandUnitType.HardyPioneers);
        if (ship == null || pioneer == null) return "ERROR: Missing ship or pioneer!";

        // Find an adjacent buildable land hex (not Ocean, not Mountain, no adjacent town)
        Hex landHex = null;
        var adj = HexCalculator.GetHexAround(gm.AllHexes, ship.CurHex);
        foreach (var h in adj)
        {
            if (h != null && h.HexType != HexType.Ocean && h.HexType != HexType.Mountains && !h.HasTown && !gm.CheckIfAroundHexHasTown(h))
            {
                landHex = h;
                break;
            }
        }
        // Fallback: scan nearby land hexes
        if (landHex == null)
        {
            for (int x = Mathf.Max(0, ship.CurHex.X - 4); x <= ship.CurHex.X; x++)
            {
                for (int y = Mathf.Max(0, ship.CurHex.Y - 4); y < Mathf.Min(GameManager.HEIGHT, ship.CurHex.Y + 5); y++)
                {
                    var h = gm.AllHexes[x, y];
                    if (h != null && h.HexType != HexType.Ocean && h.HexType != HexType.Mountains && !h.HasTown && !gm.CheckIfAroundHexHasTown(h))
                    {
                        landHex = h;
                        break;
                    }
                }
                if (landHex != null) break;
            }
        }
        if (landHex == null) return "ERROR: Could not find valid buildable land hex!";

        // Select pioneer & disembark onto landHex
        gm.SelectPlayerUnit(pioneer);
        pioneer.PrepareMoveToHex(landHex);
        pioneer.StayOnHex(landHex);
        sb.AppendLine($"Disembarked {pioneer.UnitName} onto ({landHex.X},{landHex.Y}) [{landHex.HexType}, forest={landHex.HasForest}], FirstLandfall={gm.FirstTimeMakeLandfall}");

        // Dismiss MakeLandfall splash if open
        DialogManager.instance?.ToggleMakeLandfallEvent(false);

        // If forested, test Clear Forest [P]
        if (landHex.HasForest)
        {
            int toolsBefore = pioneer.ToolsNum;
            pioneer.ClearingLand();
            gm.CheckUnitClearingLand(pf, pioneer);
            sb.AppendLine($"Cleared forest: hasForest={landHex.HasForest}, tools {toolsBefore}->{pioneer.ToolsNum}");
        }

        // Now test Build Settlement [B] -> check Great Britain Roanoke Charter (-30% tools = 14!)
        int toolsBeforeBuild = pioneer.ToolsNum;
        pioneer.BuildSettlement();
        int toolsAfterBuild = pioneer.ToolsNum;
        gm.CheckUnitBuildingSettlement(pf, pioneer);

        Town firstTown = pf.Towns.FirstOrDefault();
        sb.AppendLine($"Built 1st Colony: {firstTown?.TownName ?? "NONE"}, ToolsSpent={toolsBeforeBuild - toolsAfterBuild} (Expected 14 for Britain), Pop={firstTown?.GetPopulationCount()}, TotalPlayerUnits={pf.Units.Count}");
        sb.AppendLine($"MilestoneSplashActive={MilestoneSplashController.Instance != null}");
        return sb.ToString();
    }

    public static string Step5_TownPanelAndEconomy()
    {
        var sb = new StringBuilder();
        var gm = GameManager.instance;
        var pf = gm.PlayerFaction;

        // Dismiss Milestone Splash if active
        MilestoneSplashController.Instance?.Hide();

        Town town = pf.Towns.FirstOrDefault();
        if (town == null) return "ERROR: No town to open!";

        gm.SetupCurrentTown(town);
        Canvas.ForceUpdateCanvases();
        sb.AppendLine($"Opened TownPanel for {town.TownName}: Pop={town.GetPopulationCount()}, WarehouseFood={town.Warehouse[0]}, Lumber={town.Warehouse[5]}, Cap={town.GetWarehouseCap()}");
        sb.AppendLine($"TownBuildingPanelActive={TownBuildingPanelController.Instance != null}");
        sb.AppendLine($"ShipDetailHiddenWhileInTown={ShipDetailPanelController.Instance == null || !ShipDetailPanelController.Instance.gameObject.activeInHierarchy}");

        // Simulate 1 turn of town economy
        town.TotalYieldThisTurn[0] = 8; // Food
        town.TotalYieldThisTurn[2] = 10; // Tobacco
        town.AccumulateToWarehouse();
        sb.AppendLine($"After 1 turn economy: Food={town.Warehouse[0]}, Tobacco={town.Warehouse[2]}, NetFood={town.LastTurnReport.NetFood}, Starving={town.IsStarving}");
        return sb.ToString();
    }

    public static string Step6_EuropePortTradeAndEndTurn()
    {
        var sb = new StringBuilder();
        var gm = GameManager.instance;
        var ui = UIManager.instance;
        var pf = gm.PlayerFaction;

        ui.ToggleTownPanel(false);
        ui.ToggleEuropePanel(true);
        Canvas.ForceUpdateCanvases();

        sb.AppendLine($"EuropePanel Open={ui.InEurope}, BGM={AudioManager.Instance?.CurrentBgm}");
        sb.AppendLine($"Gold={pf.Money}, Crosses={EuropeManager.instance.CrossesAccumulated}/{EuropeManager.instance.CrossesRequiredForNextImmigrant}");

        // Close Europe & verify BGM switches back to NewWorld
        ui.ToggleEuropePanel(false);
        sb.AppendLine($"Closed Europe -> BGM={AudioManager.Instance?.CurrentBgm}");

        // Test Combat Preview against first native unit
        Unit playerUnit = pf.Units.OfType<LandUnit>().FirstOrDefault(u => u.CurHex != null);
        Unit nativeUnit = gm.Factions.Skip(5).SelectMany(f => f.Units).FirstOrDefault(u => u != null && u.CurHex != null);
        if (playerUnit != null && nativeUnit != null)
        {
            var preview = CombatCalculator.Evaluate(playerUnit, nativeUnit);
            sb.AppendLine($"CombatPreview ({playerUnit.UnitName} vs {nativeUnit.UnitName}): AtkEff={preview.EffectiveAttackerStrength:F1}, DefEff={preview.EffectiveDefenderStrength:F1}, WinChance={preview.AttackerWinChancePercent}%");
        }

        // Trigger real End Turn (AI Turn) and verify cursor stays visible & unlocked!
        int turnBefore = gm.GameTurn;
        gm.Endturn();
        sb.AppendLine($"Triggered EndTurn (Turn {turnBefore} -> AI moving): PlayerTurn={gm.PlayerTurn}, CursorVisible={Cursor.visible}, CursorLock={Cursor.lockState}");
        return sb.ToString();
    }

    public static string Step7_VerifyAfterAITurn()
    {
        var gm = GameManager.instance;
        return $"After AI Turn: GameTurn={gm.GameTurn}, Year={gm.Year}, PlayerTurn={gm.PlayerTurn}, CursorVisible={Cursor.visible}, CursorLock={Cursor.lockState}, Gold={gm.PlayerFaction?.Money}";
    }
}
