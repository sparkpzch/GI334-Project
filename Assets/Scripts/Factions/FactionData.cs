using System;
using UnityEngine;

[Serializable]
public struct NationTraitEntry
{
    public string title;
    [TextArea(2, 4)]
    public string description;

    public NationTraitEntry(string title, string description)
    {
        this.title = title;
        this.description = description;
    }
}

[CreateAssetMenu(fileName = "FactionData", menuName = "Scriptable Objects/FactionData")]
public class FactionData : ScriptableObject
{
    public Nation nation;
    public string leaderName;
    public bool isEuropean;
    public Sprite flagIcon;
    public Sprite shieldIcon;
    public Sprite unitIcon;
    public Sprite townIcon;
    public bool isTropicalNatives;
    public Sprite leaderSprite;

    [Header("Nation Selection Profile (National.pdf)")]
    public string displayNationTitle;
    public string leaderTitleAndYears;
    [TextArea(3, 6)]
    public string leaderBiography;
    public string homePortName;
    public Color nationAccentColor = new Color32(217, 180, 110, 255);
    public string playstyleTag;
    [Range(1, 3)]
    public int difficultyLevel = 1;

    [Header("Tab 1: Leader Traits")]
    public NationTraitEntry[] leaderTraits;

    [Header("Tab 2: National Economy")]
    public string economyTitle;
    [TextArea(2, 4)]
    public string[] economyBullets;

    [Header("Tab 3: Unique Unit")]
    public string uniqueUnitName;
    public string uniqueUnitSubtitle;
    [TextArea(2, 5)]
    public string uniqueUnitDescription;

    [Header("Narrative & Opening Dialogue")]
    [TextArea(2, 5)]
    public string kingCommissionQuote;
    [TextArea(2, 5)]
    public string departureQuote;
    public string openingMandateGoods;
}
