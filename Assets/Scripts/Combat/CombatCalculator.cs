using System;
using System.Collections.Generic;
using UnityEngine;

public readonly struct CombatModifier
{
    public readonly string Label;
    public readonly int PercentDelta;

    public CombatModifier(string label, int percentDelta)
    {
        Label = label;
        PercentDelta = percentDelta;
    }

    public string FormatLine()
    {
        string sign = PercentDelta >= 0 ? "+" : "";
        string col = PercentDelta >= 0 ? "#5FD18B" : "#E05252";
        return $"<color={col}>{sign}{PercentDelta}%</color> {Label}";
    }
}

public sealed class CombatPreviewData
{
    public string AttackerName;
    public string DefenderName;
    public int AttackerBaseStrength;
    public int DefenderBaseStrength;
    public List<CombatModifier> AttackerModifiers = new List<CombatModifier>();
    public List<CombatModifier> DefenderModifiers = new List<CombatModifier>();
    public float EffectiveAttackerStrength;
    public float EffectiveDefenderStrength;
    public int AttackerWinChancePercent;
}

public readonly struct CombatUnitSnapshot
{
    public readonly string Name;
    public readonly UnitType UnitType;
    public readonly LandUnitType LandUnitType;
    public readonly int BaseStrength;
    public readonly UnitStatus Status;
    public readonly bool Armed;
    public readonly bool HasMusket;
    public readonly bool HasHorse;

    public CombatUnitSnapshot(
        string name,
        UnitType unitType,
        LandUnitType landUnitType,
        int baseStrength,
        UnitStatus status,
        bool armed,
        bool hasMusket,
        bool hasHorse)
    {
        Name = name;
        UnitType = unitType;
        LandUnitType = landUnitType;
        BaseStrength = Mathf.Max(1, baseStrength);
        Status = status;
        Armed = armed;
        HasMusket = hasMusket;
        HasHorse = hasHorse;
    }

    public static CombatUnitSnapshot FromUnit(Unit unit)
    {
        if (unit is LandUnit lu)
        {
            return new CombatUnitSnapshot(
                lu.UnitName,
                UnitType.Land,
                lu.LandUnitType,
                lu.Strength,
                lu.UnitStatus,
                lu.Armed,
                lu.HasMusket,
                lu.HasHorse);
        }
        if (unit is NavalUnit nu)
        {
            return new CombatUnitSnapshot(
                nu.UnitName,
                UnitType.Naval,
                LandUnitType.FreeColonists,
                nu.Strength,
                nu.UnitStatus,
                nu.Armed,
                false,
                false);
        }
        return new CombatUnitSnapshot(unit.UnitName, unit.UnitType, LandUnitType.FreeColonists, unit.Strength, unit.UnitStatus, false, false, false);
    }
}

public static class CombatCalculator
{
    public static CombatPreviewData Evaluate(
        CombatUnitSnapshot attacker,
        CombatUnitSnapshot defender,
        HexType defenderTerrain,
        bool defenderHasForest,
        bool defenderInTown,
        bool defenderTownHasStockade,
        Nation? attackerNation = null,
        Nation? defenderNation = null)
    {
        var data = new CombatPreviewData
        {
            AttackerName = attacker.Name,
            DefenderName = defender.Name,
            AttackerBaseStrength = attacker.BaseStrength,
            DefenderBaseStrength = defender.BaseStrength
        };

        int atkPct = 0;
        int defPct = 0;

        // 1. Equipment & Unit Class Modifiers
        if (attacker.UnitType == UnitType.Land)
        {
            if (attacker.HasMusket)
            {
                data.AttackerModifiers.Add(new CombatModifier("Musket Firepower", 50));
                atkPct += 50;
            }
            if (attacker.LandUnitType == LandUnitType.VeteranSoldiers)
            {
                data.AttackerModifiers.Add(new CombatModifier("Veteran Training", 50));
                atkPct += 50;
            }
            if (attacker.HasHorse)
            {
                if (defenderHasForest || defenderTerrain == HexType.Mountains)
                {
                    data.AttackerModifiers.Add(new CombatModifier("Cavalry in Rough Terrain", -25));
                    atkPct -= 25;
                }
                else
                {
                    data.AttackerModifiers.Add(new CombatModifier("Cavalry Charge (Open)", 25));
                    atkPct += 25;
                }
            }
        }
        else // Naval attacker
        {
            if (attacker.Armed)
            {
                data.AttackerModifiers.Add(new CombatModifier("Naval Broadside", 25));
                atkPct += 25;
            }
        }

        // 2. Defender Terrain Modifiers
        if (defender.UnitType == UnitType.Land)
        {
            if (defenderTerrain == HexType.Mountains)
            {
                data.DefenderModifiers.Add(new CombatModifier("Mountain Defense", 100));
                defPct += 100;
            }
            else if (defenderTerrain == HexType.Hills && defenderHasForest)
            {
                data.DefenderModifiers.Add(new CombatModifier("Forested Hills Defense", 75));
                defPct += 75;
            }
            else if (defenderTerrain == HexType.Hills)
            {
                data.DefenderModifiers.Add(new CombatModifier("Hills Defense", 50));
                defPct += 50;
            }
            else if (defenderHasForest)
            {
                data.DefenderModifiers.Add(new CombatModifier("Forest Cover", 50));
                defPct += 50;
            }
            else if (defenderTerrain == HexType.Swamp)
            {
                data.DefenderModifiers.Add(new CombatModifier("Swamp Terrain", 50));
                defPct += 50;
            }

            if (defender.Status == UnitStatus.Fortified)
            {
                data.DefenderModifiers.Add(new CombatModifier("Fortified Position", 50));
                defPct += 50;
            }

            if (defenderInTown)
            {
                if (defenderTownHasStockade)
                {
                    data.DefenderModifiers.Add(new CombatModifier("Colony Stockade", 75));
                    defPct += 75;
                }
                else
                {
                    data.DefenderModifiers.Add(new CombatModifier("Colony Defense", 25));
                    defPct += 25;
                }
            }

            if (defender.HasMusket)
            {
                data.DefenderModifiers.Add(new CombatModifier("Musket Firepower", 50));
                defPct += 50;
            }
            if (defender.LandUnitType == LandUnitType.VeteranSoldiers)
            {
                data.DefenderModifiers.Add(new CombatModifier("Veteran Training", 50));
                defPct += 50;
            }
        }
        else // Naval defender
        {
            if (!defender.Armed && attacker.Armed)
            {
                data.DefenderModifiers.Add(new CombatModifier("Unarmed Merchant Hull", -50));
                defPct -= 50;
            }
            else if (defender.Armed)
            {
                data.DefenderModifiers.Add(new CombatModifier("Armed Warship", 25));
                defPct += 25;
            }
        }

        NationBonusService.ApplyCombatModifiers(
            attackerNation,
            defenderNation,
            attacker,
            defender,
            defenderTerrain,
            defenderInTown,
            defenderTownHasStockade,
            data.AttackerModifiers,
            data.DefenderModifiers,
            ref atkPct,
            ref defPct);

        data.EffectiveAttackerStrength = Mathf.Max(0.5f, attacker.BaseStrength * (1f + atkPct / 100f));
        data.EffectiveDefenderStrength = Mathf.Max(0.5f, defender.BaseStrength * (1f + defPct / 100f));

        float rawChance = data.EffectiveAttackerStrength / (data.EffectiveAttackerStrength + data.EffectiveDefenderStrength);
        data.AttackerWinChancePercent = Mathf.Clamp(Mathf.RoundToInt(rawChance * 100f), 5, 95);
        return data;
    }

    public static CombatPreviewData Evaluate(Unit attacker, Unit defender)
    {
        var aSnap = CombatUnitSnapshot.FromUnit(attacker);
        var dSnap = CombatUnitSnapshot.FromUnit(defender);
        Hex dHex = defender != null ? defender.CurHex : null;
        HexType terrain = dHex != null ? dHex.HexType : HexType.Plain;
        bool hasForest = dHex != null && dHex.HasForest;
        bool inTown = dHex != null && dHex.HasTown && dHex.Town != null;
        bool hasStockade = inTown && dHex.Town.HasBuilding(BuildingType.Stockade);
        Nation? atkNation = attacker != null && attacker.Faction != null ? (Nation?)attacker.Faction.Nation : null;
        Nation? defNation = defender != null && defender.Faction != null ? (Nation?)defender.Faction.Nation : null;
        return Evaluate(aSnap, dSnap, terrain, hasForest, inTown, hasStockade, atkNation, defNation);
    }

    public static bool ResolveAttackerWins(CombatPreviewData preview, System.Random rng = null)
    {
        if (preview == null) return true;
        int roll = rng != null ? rng.Next(0, 100) : UnityEngine.Random.Range(0, 100);
        return roll < preview.AttackerWinChancePercent;
    }
}
