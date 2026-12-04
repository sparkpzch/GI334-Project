using System;

public enum VoyageEventType
{
    None,
    AtlanticStorm,
    PirateAmbush,
    TradeWinds,
    Castaways
}

public enum PirateResponse
{
    Fight,
    PayTribute,
    Escape
}

public readonly struct VoyageEventOutcome
{
    public readonly string Summary;
    public readonly AlertSeverity Severity;
    public readonly int TurnDelta;
    public readonly int GoldDelta;
    public readonly float CargoLossFraction;
    public readonly bool GrantCastawayColonist;

    public VoyageEventOutcome(
        string summary,
        AlertSeverity severity,
        int turnDelta = 0,
        int goldDelta = 0,
        float cargoLossFraction = 0f,
        bool grantCastawayColonist = false)
    {
        Summary = summary;
        Severity = severity;
        TurnDelta = turnDelta;
        GoldDelta = goldDelta;
        CargoLossFraction = cargoLossFraction;
        GrantCastawayColonist = grantCastawayColonist;
    }
}

public static class VoyageEventSystem
{
    public const int PIRATE_TRIBUTE_COST = 150;
    public const int PIRATE_BASE_STRENGTH = 9;
    public const int PIRATE_BOUNTY_GOLD = 250;

    public static VoyageEventType RollVoyageEvent(System.Random rng, float triggerChance = 0.25f)
    {
        if (rng == null) rng = new System.Random();
        if (rng.NextDouble() > triggerChance)
            return VoyageEventType.None;

        int roll = rng.Next(0, 100);
        if (roll < 35) return VoyageEventType.AtlanticStorm;
        if (roll < 65) return VoyageEventType.PirateAmbush;
        if (roll < 85) return VoyageEventType.TradeWinds;
        return VoyageEventType.Castaways;
    }

    public static VoyageEventOutcome ResolveStorm(bool rideOutSafely, System.Random rng)
    {
        if (rideOutSafely)
            return new VoyageEventOutcome(
                "Your captain drops anchor and rides out the Atlantic gale safely. Arrival delayed by 1 turn.",
                AlertSeverity.Warning,
                turnDelta: 1);

        if (rng == null) rng = new System.Random();
        bool survivedClean = rng.NextDouble() < 0.55;
        if (survivedClean)
            return new VoyageEventOutcome(
                "Bold seamanship carried the ship through the storm on schedule with no cargo lost!",
                AlertSeverity.Success,
                turnDelta: 0);

        return new VoyageEventOutcome(
            "Heavy swells battered the hull! You kept schedule, but 25% of one cargo hold was washed overboard.",
            AlertSeverity.Error,
            turnDelta: 0,
            cargoLossFraction: 0.25f);
    }

    public static VoyageEventOutcome ResolvePirateAmbush(
        PirateResponse response,
        int shipStrength,
        bool shipArmed,
        int shipMovePointMax,
        int playerMoney,
        System.Random rng)
    {
        if (rng == null) rng = new System.Random();

        switch (response)
        {
            case PirateResponse.PayTribute:
                int paid = Math.Min(playerMoney, PIRATE_TRIBUTE_COST);
                return new VoyageEventOutcome(
                    $"You paid {paid} gold in safe-passage tribute. The pirates broke off the chase.",
                    AlertSeverity.Warning,
                    goldDelta: -paid);

            case PirateResponse.Escape:
                double escapeChance = Math.Clamp(0.25 + (shipMovePointMax - 3) * 0.14, 0.25, 0.90);
                if (rng.NextDouble() < escapeChance)
                    return new VoyageEventOutcome(
                        "Your helmsman caught the wind and outran the pirate sloop unscathed!",
                        AlertSeverity.Success);
                return new VoyageEventOutcome(
                    "The pirates clipped your rigging during the chase! Voyage delayed by 1 turn and 20% of one cargo stack plundered.",
                    AlertSeverity.Error,
                    turnDelta: 1,
                    cargoLossFraction: 0.20f);

            case PirateResponse.Fight:
            default:
                float effectiveStr = shipArmed ? shipStrength * 1.25f : shipStrength * 0.6f;
                double winChance = Math.Clamp(effectiveStr / (effectiveStr + PIRATE_BASE_STRENGTH), 0.10, 0.95);
                if (rng.NextDouble() < winChance)
                    return new VoyageEventOutcome(
                        $"Broadside victory! Your crew defeated the pirates and seized {PIRATE_BOUNTY_GOLD} gold in bounty.",
                        AlertSeverity.Success,
                        goldDelta: PIRATE_BOUNTY_GOLD);
                return new VoyageEventOutcome(
                    "The pirate raid overwhelmed your deck defenses! 35% of one cargo stack was looted and repairs add 1 turn.",
                    AlertSeverity.Error,
                    turnDelta: 1,
                    cargoLossFraction: 0.35f);
        }
    }

    public static VoyageEventOutcome ResolveTradeWinds()
    {
        return new VoyageEventOutcome(
            "Strong Atlantic trade winds fill your sails! Voyage shortened by 1 turn.",
            AlertSeverity.Success,
            turnDelta: -1);
    }

    public static VoyageEventOutcome ResolveCastaways(bool hasFreeHoldSlot)
    {
        if (hasFreeHoldSlot)
            return new VoyageEventOutcome(
                "Your lookout rescued a stranded Free Colonist from a drifting raft! They joined your crew.",
                AlertSeverity.Success,
                grantCastawayColonist: true);

        return new VoyageEventOutcome(
            "You rescued castaways and shared supplies; their gratitude yields 100 gold in salvaged coins (ship hold was full).",
            AlertSeverity.Info,
            goldDelta: 100);
    }
}
