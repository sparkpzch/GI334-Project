using UnityEngine;

public enum AlertSeverity
{
    Info,
    Success,
    Warning,
    Error
}

public readonly struct ActionValidationResult
{
    public readonly bool Allowed;
    public readonly AlertSeverity Severity;
    public readonly string Title;
    public readonly string Reason;
    public readonly string Suggestion;

    public ActionValidationResult(bool allowed, AlertSeverity severity, string title, string reason, string suggestion)
    {
        Allowed = allowed;
        Severity = severity;
        Title = title;
        Reason = reason;
        Suggestion = suggestion;
    }

    public static ActionValidationResult Ok() =>
        new ActionValidationResult(true, AlertSeverity.Info, string.Empty, string.Empty, string.Empty);

    public static ActionValidationResult Fail(AlertSeverity severity, string title, string reason, string suggestion) =>
        new ActionValidationResult(false, severity, title, reason, suggestion);

    public string FormatMessage()
    {
        if (string.IsNullOrEmpty(Suggestion))
            return Reason;
        return $"{Reason} {Suggestion}";
    }
}

public static class ValidationService
{
    public static ActionValidationResult ValidateEuropeCargoPurchase(
        int playerMoney,
        int unitAskPrice,
        int quantity,
        string productName,
        int cargoSlotCount,
        int passengerCount,
        int maxHoldSlots,
        bool canMergeIntoExistingSlot)
    {
        if (quantity <= 0)
            return ActionValidationResult.Fail(
                AlertSeverity.Warning,
                "No Goods Selected",
                $"There is no {productName} available to load.",
                "Select another commodity with available stock.");

        int usedSlots = cargoSlotCount + passengerCount;
        if (!canMergeIntoExistingSlot && usedSlots >= maxHoldSlots)
            return ActionValidationResult.Fail(
                AlertSeverity.Warning,
                "Ship Cargo Hold Full",
                $"This ship is at full capacity ({cargoSlotCount} cargo + {passengerCount} passengers = {usedSlots}/{maxHoldSlots} slots).",
                "Unload cargo/passengers or switch to a larger vessel such as a Merchantman or Galleon.");

        int totalCost = unitAskPrice * quantity;
        if (playerMoney < totalCost)
            return ActionValidationResult.Fail(
                AlertSeverity.Error,
                "Insufficient Treasury Gold",
                $"Buying {quantity} {productName} costs {totalCost} gold, but you only have {playerMoney} gold.",
                "Sell colonial goods in Europe or reduce the purchase size.");

        return ActionValidationResult.Ok();
    }

    public static ActionValidationResult ValidateUnitPurchase(int playerMoney, int price, string itemName)
    {
        if (playerMoney < price)
            return ActionValidationResult.Fail(
                AlertSeverity.Error,
                "Insufficient Treasury Gold",
                $"Recruiting {itemName} requires {price} gold, but you only have {playerMoney} gold.",
                "Sell cargo in the European Port to raise more gold first.");

        return ActionValidationResult.Ok();
    }

    public static ActionValidationResult ValidateMovement(int unitMovePoints, int targetMoveCost, string unitName)
    {
        if (unitMovePoints <= 0)
            return ActionValidationResult.Fail(
                AlertSeverity.Warning,
                "No Movement Points Left",
                $"{unitName} has 0 movement points remaining this turn.",
                "Press Tab to select another unit or click End Turn (Backspace) to restore movement.");

        if (unitMovePoints < targetMoveCost)
            return ActionValidationResult.Fail(
                AlertSeverity.Warning,
                "Not Enough Movement Points",
                $"{unitName} needs {targetMoveCost} MP to enter this terrain, but only has {unitMovePoints} MP left.",
                "End turn to restore full movement points or choose a lower-cost tile.");

        return ActionValidationResult.Ok();
    }

    public static ActionValidationResult ValidateBoardShip(
        int cargoSlotCount,
        int passengerCount,
        int maxHoldSlots,
        string shipName)
    {
        int usedSlots = cargoSlotCount + passengerCount;
        if (usedSlots >= maxHoldSlots)
            return ActionValidationResult.Fail(
                AlertSeverity.Warning,
                "Ship Capacity Reached",
                $"{shipName} is full ({cargoSlotCount} cargo + {passengerCount} passengers = {usedSlots}/{maxHoldSlots} slots).",
                "Unload cargo or passengers at a colony before boarding more units.");

        return ActionValidationResult.Ok();
    }

    public static ActionValidationResult ValidateClearForest(
        LandUnitType unitType,
        UnitStatus status,
        HexType hexType,
        bool hasForest,
        int toolsNum)
    {
        if (status == UnitStatus.Clearing)
            return ActionValidationResult.Fail(
                AlertSeverity.Info,
                "Already Clearing",
                "This unit is already clearing the forest.",
                "End turn to finish clearing.");

        if (unitType != LandUnitType.HardyPioneers)
            return ActionValidationResult.Fail(
                AlertSeverity.Warning,
                "Pioneer Required",
                "Only Hardy Pioneers equipped with Tools can clear forests.",
                "Select a Hardy Pioneer or train one in Europe.");

        if (hexType == HexType.Ocean || hexType == HexType.Mountains || hexType == HexType.Hills || !hasForest)
            return ActionValidationResult.Fail(
                AlertSeverity.Warning,
                "No Forest to Clear",
                "This tile does not contain a clearable forest.",
                "Move your Hardy Pioneer onto a forested land tile first.");

        if (toolsNum < 20)
            return ActionValidationResult.Fail(
                AlertSeverity.Error,
                "Not Enough Tools",
                $"Clearing forest requires 20 tools, but this Pioneer only carries {toolsNum} tools.",
                "Resupply tools from a Blacksmith's House or buy Tools in Europe.");

        return ActionValidationResult.Ok();
    }

    public static ActionValidationResult ValidateBuildSettlement(
        LandUnitType unitType,
        UnitStatus status,
        HexType hexType,
        bool hasForest,
        bool hasTown,
        bool hasAdjacentTown,
        int toolsNum,
        int requiredTools = 20)
    {
        if (hasTown)
            return ActionValidationResult.Fail(
                AlertSeverity.Warning,
                "Settlement Exists",
                "A settlement already occupies this tile.",
                "Press Enter or click the town to manage it.");

        if (status == UnitStatus.Building)
            return ActionValidationResult.Fail(
                AlertSeverity.Info,
                "Already Building",
                "This Pioneer is already founding a settlement here.",
                "End turn to complete founding the colony.");

        if (unitType != LandUnitType.HardyPioneers)
            return ActionValidationResult.Fail(
                AlertSeverity.Warning,
                "Pioneer Required",
                "Only a Hardy Pioneer can establish a new colony.",
                "Select your Hardy Pioneer unit (press Tab) to build a settlement.");

        if (hexType == HexType.Ocean || hexType == HexType.Mountains || hasForest)
            return ActionValidationResult.Fail(
                AlertSeverity.Warning,
                "Invalid Colony Terrain",
                hasForest
                    ? "You cannot found a colony on uncleared forest."
                    : $"You cannot found a colony on {hexType} terrain.",
                hasForest
                    ? "Click Clear Forest (P) first, then build on the cleared tile."
                    : "Move onto cleared Grassland, Plains, Prairie, Savanna, or Hills.");

        if (hasAdjacentTown)
            return ActionValidationResult.Fail(
                AlertSeverity.Warning,
                "Too Close to Another Settlement",
                "Colonies cannot be founded directly adjacent to another colony or native village.",
                "Move at least two tiles away from existing settlements.");

        if (toolsNum < requiredTools)
            return ActionValidationResult.Fail(
                AlertSeverity.Error,
                "Not Enough Tools",
                $"Founding a colony requires {requiredTools} tools, but this Pioneer only carries {toolsNum} tools.",
                "Buy Tools in Europe or forge them in a Blacksmith's House.");

        return ActionValidationResult.Ok();
    }
}
