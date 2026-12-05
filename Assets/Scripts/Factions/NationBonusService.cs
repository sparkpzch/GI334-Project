using System.Collections.Generic;
using UnityEngine;

public static class NationBonusService
{
    public const int PRODUCT_SUGAR = 1;
    public const int PRODUCT_TOBACCO = 2;
    public const int PRODUCT_COTTON = 3;
    public const int PRODUCT_LUMBER = 5;
    public const int PRODUCT_SILVER = 7;

    // 1. Great Britain — Roanoke Pioneer Charter (-30% first colony tools, +2 starting colonists)
    public static int GetBuildSettlementToolCost(Nation nation, bool isFirstColony)
    {
        if (nation == Nation.England && isFirstColony)
            return 14; // -30% of 20 tools
        return 20;
    }

    public static int GetFirstColonyBonusColonists(Nation nation, bool isFirstColony)
    {
        return (nation == Nation.England && isFirstColony) ? 2 : 0;
    }

    // 2. Kingdom of Portugal — First Colony Founding (free Sugar processing building)
    public static BuildingType? GetFirstColonyFreeBuilding(Nation nation, bool isFirstColony)
    {
        return (nation == Nation.Portugal && isFirstColony)
            ? BuildingType.RumDistillersHouse
            : (BuildingType?)null;
    }

    // 3. Kingdom of France — Northwest Passage Ambition (+2 Naval Movement)
    public static int GetNavalMovementBonus(Nation nation)
    {
        return nation == Nation.France ? 2 : 0;
    }

    // 4. Trade & Export Multipliers (Great Britain, Dutch Republic, Portugal)
    public static float GetEuropeSaleMultiplier(Nation nation, int productId)
    {
        switch (nation)
        {
            case Nation.England:
                if (productId == PRODUCT_TOBACCO || productId == PRODUCT_COTTON)
                    return 1.35f; // Virginia Tobacco & Merchant Adventurers (+35%)
                return 1.0f;

            case Nation.Netherland:
                return 1.20f; // Commercial Order (+20% custom duty revenue)

            case Nation.Portugal:
                if (productId == PRODUCT_SUGAR || productId == PRODUCT_LUMBER)
                    return 1.35f; // Casa da India & Feitoria Outposts (+35%)
                return 1.0f;

            default:
                return 1.0f;
        }
    }

    public static string GetEuropeSaleBonusLabel(Nation nation, int productId)
    {
        switch (nation)
        {
            case Nation.England when (productId == PRODUCT_TOBACCO || productId == PRODUCT_COTTON):
                return "Virginia Cash Crops (+35%)";
            case Nation.Netherland:
                return "Commercial Order (+20%)";
            case Nation.Portugal when (productId == PRODUCT_SUGAR || productId == PRODUCT_LUMBER):
                return "Casa da India (+35%)";
            default:
                return string.Empty;
        }
    }

    // 5. Spanish Empire — Viceroyalty of Silver & Potosí Vein (+60% Silver output)
    public static float GetSilverYieldMultiplier(Nation nation)
    {
        return nation == Nation.Spain ? 1.60f : 1.0f;
    }

    // 6. Construction Hammer Speed Bonuses (Dutch Stockade +50%, Portugal First Colony +30%)
    public static float GetConstructionHammerMultiplier(Nation nation, BuildingType targetBuilding, bool isFirstColony)
    {
        if (nation == Nation.Netherland && targetBuilding == BuildingType.Stockade)
            return 1.50f; // Wall Street Fortification
        if (nation == Nation.Portugal && isFirstColony)
            return 1.30f; // First Colony Founding infrastructure speed
        return 1.0f;
    }

    // 7. Kingdom of France — River Fortress Network (+15 Gold toll per turn for coastal/dock colonies)
    public static int GetPassiveColonyTollGold(Nation nation, bool isCoastalOrHasDock)
    {
        return (nation == Nation.France && isCoastalOrHasDock) ? 15 : 0;
    }

    // 8. Spanish Empire — Ransom Room of Cajamarca (+150 Gold on defeating indigenous forces)
    public static int GetNativeCombatRansomGold(Nation winnerNation, bool defeatedIsNative)
    {
        return (winnerNation == Nation.Spain && defeatedIsNative) ? 150 : 0;
    }

    // 9. Kingdom of Portugal — Anti-Corsair Coastal Patrol (+100 Gold & +20 Lumber on sinking enemy ship)
    public static (int gold, int lumber) GetNavalVictoryBounty(Nation winnerNation, bool defeatedIsNaval)
    {
        return (winnerNation == Nation.Portugal && defeatedIsNaval) ? (100, 20) : (0, 0);
    }

    // 10. Kingdom of Portugal — Nau Great Carrack (immune to Atlantic Storm cargo loss)
    public static bool IsImmuneToStormCargoLoss(Nation nation)
    {
        return nation == Nation.Portugal;
    }

    // 11. Nation Combat Modifiers (shown directly inside CombatAnalysisPanelController)
    public static void ApplyCombatModifiers(
        Nation? attackerNation,
        Nation? defenderNation,
        CombatUnitSnapshot attacker,
        CombatUnitSnapshot defender,
        HexType defenderTerrain,
        bool defenderInTown,
        bool defenderTownHasStockade,
        List<CombatModifier> atkMods,
        List<CombatModifier> defMods,
        ref int atkPct,
        ref int defPct)
    {
        // Portugal: Anti-Corsair Coastal Patrol (+25% Armed Warships)
        if (attackerNation == Nation.Portugal && attacker.UnitType == UnitType.Naval && attacker.Armed)
        {
            atkMods.Add(new CombatModifier("Anti-Corsair Patrol (Portugal)", 25));
            atkPct += 25;
        }
        if (defenderNation == Nation.Portugal && defender.UnitType == UnitType.Naval && defender.Armed)
        {
            defMods.Add(new CombatModifier("Anti-Corsair Patrol (Portugal)", 25));
            defPct += 25;
        }

        if (defender.UnitType == UnitType.Land)
        {
            // Spain: High Andes March (+25% Defense on Mountains/Hills)
            if (defenderNation == Nation.Spain && (defenderTerrain == HexType.Mountains || defenderTerrain == HexType.Hills))
            {
                defMods.Add(new CombatModifier("High Andes March (Spain)", 25));
                defPct += 25;
            }

            // France: River Fortress Network (+25% Defense in colonies)
            if (defenderNation == Nation.France && defenderInTown)
            {
                defMods.Add(new CombatModifier("River Fortress Network (France)", 25));
                defPct += 25;
            }

            // Dutch Republic: Burgher Militia Guard (+40% Defense behind Stockade walls)
            if (defenderNation == Nation.Netherland && defenderInTown && defenderTownHasStockade)
            {
                defMods.Add(new CombatModifier("Burgher Militia Guard (Dutch)", 40));
                defPct += 40;
            }
        }
    }

    public static string[] GetColonialTownNames(Nation nation)
    {
        switch (nation)
        {
            case Nation.England:
                return new[] { "Roanoke", "Jamestown", "Plymouth", "Boston", "Charleston", "Savannah" };
            case Nation.France:
                return new[] { "Quebec", "Montreal", "Port Royal", "Trois-Rivieres", "Tadoussac", "Louisbourg" };
            case Nation.Spain:
                return new[] { "Lima", "Cusco", "Cajamarca", "Potosi", "Veracruz", "Havana" };
            case Nation.Netherland:
                return new[] { "New Amsterdam", "Fort Orange", "Willemstad", "Fort Nassau", "Esopus", "Bergen" };
            case Nation.Portugal:
                return new[] { "Sao Vicente", "Salvador", "Recife", "Rio de Janeiro", "Olinda", "Belem" };
            default:
                return new[] { "New Colony", "Port Hope", "Fort Crown", "Haven" };
        }
    }

    public static string GetHudSummaryTooltip(Nation nation)
    {
        switch (nation)
        {
            case Nation.England:
                return "<b>Great Britain — Sir Walter Raleigh</b>\n" +
                       "• <b>Roanoke Pioneer Charter:</b> First colony costs 14 Tools (-30%) & starts with +2 Colonists.\n" +
                       "• <b>Virginia Cash Crops:</b> Tobacco & Cotton sell for +35% Gold in Europe.";
            case Nation.France:
                return "<b>Kingdom of France — Jacques Cartier</b>\n" +
                       "• <b>Northwest Passage:</b> All ships gain +2 Naval Movement.\n" +
                       "• <b>River Fortress Network:</b> +25% Colony Defense & +15 Gold/turn coastal toll.";
            case Nation.Spain:
                return "<b>Spanish Empire — Francisco Pizarro</b>\n" +
                       "• <b>Ransom of Cajamarca:</b> +150 Gold bounty on indigenous combat victories.\n" +
                       "• <b>High Andes & Potosi:</b> +25% Mountain/Hill Defense & +60% Silver yield.";
            case Nation.Netherland:
                return "<b>Dutch Republic — Peter Stuyvesant</b>\n" +
                       "• <b>Wall Street & Burgher Guard:</b> Stockades build +50% faster; +40% Defense behind Stockades.\n" +
                       "• <b>Commercial Order:</b> +20% Gold revenue on all European sales.";
            case Nation.Portugal:
                return "<b>Kingdom of Portugal — Martim Afonso de Sousa</b>\n" +
                       "• <b>First Colony Founding:</b> Free Rum Distiller's House & +30% build speed in first colony.\n" +
                       "• <b>Anti-Corsair & Nau:</b> +25% Warship Strength, +100g/+20 Lumber per ship sunk, +35% Sugar/Lumber sales, Storm Cargo Immunity.";
            default:
                return nation.ToString();
        }
    }
}
