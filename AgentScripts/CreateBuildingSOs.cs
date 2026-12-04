using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CreateBuildingSOs
{
    private const string IsoRoot = "Assets/Art/CrownAndCompass/Buildings/Isolated";
    private const string BanRoot = "Assets/Art/CrownAndCompass/Buildings/Banners";
    private const string OutDir = "Assets/Scripts/BuildingSO";

    public static string RunAll()
    {
        if (!AssetDatabase.IsValidFolder(OutDir))
            AssetDatabase.CreateFolder("Assets/Scripts", "BuildingSO");

        var specs = new (
            string file, BuildingType type, string name, string desc, string png,
            bool startsBuilt, int hammers, int tools,
            int inId, int outId, bool prodHammers, bool prodCrosses, bool prodBells,
            int baseOut, int maxW, LandUnitType expert, bool hasExpert,
            int defBonus, int capOverride, int coastalFood, int bellsPct,
            bool horses, bool customHouse, bool school
        )[]
        {
            ("00_TownHall.asset",           BuildingType.TownHall,           "Town Hall",             "Produces Liberty Bells",             "Town Hall.png",           true,  0,  0, -1, -1, false, false, true,  3, 3, LandUnitType.Statesmen,          true,  0, 0,   0, 0,  false, false, false),
            ("01_CarpentersShop.asset",     BuildingType.CarpentersShop,     "Carpenter's Shop",      "Lumber -> Hammers",                  "Carpenters Shop.png",     true,  0,  0,  5, -1, true,  false, false, 3, 3, LandUnitType.Carpenters,         true,  0, 0,   0, 0,  false, false, false),
            ("02_BlacksmithsHouse.asset",   BuildingType.BlacksmithsHouse,   "Blacksmith's House",    "Iron Ore -> Tools",                  "Blacksmiths House.png",   true,  0,  0,  6, 14, false, false, false, 3, 3, LandUnitType.Blacksmiths,        true,  0, 0,   0, 0,  false, false, false),
            ("03_RumDistillersHouse.asset", BuildingType.RumDistillersHouse, "Rum Distiller's House", "Sugar -> Rum",                       "Rum Distillers House.png",true,  0,  0,  1,  9, false, false, false, 3, 3, LandUnitType.RumDistillers,      true,  0, 0,   0, 0,  false, false, false),
            ("04_TobacconistsHouse.asset",  BuildingType.TobacconistsHouse,  "Tobacconist's House",   "Tobacco -> Cigars",                  "Tobacconists House.png",  true,  0,  0,  2, 10, false, false, false, 3, 3, LandUnitType.Tobacconists,       true,  0, 0,   0, 0,  false, false, false),
            ("05_WeaversHouse.asset",       BuildingType.WeaversHouse,       "Weaver's House",        "Cotton -> Cloth",                    "Weavers House.png",       true,  0,  0,  3, 11, false, false, false, 3, 3, LandUnitType.CottonWeavers,      true,  0, 0,   0, 0,  false, false, false),
            ("06_FurTradersHouse.asset",    BuildingType.FurTradersHouse,    "Fur Trader's House",    "Furs -> Coats",                      "Fur Traders House.png",   true,  0,  0,  4, 12, false, false, false, 3, 3, LandUnitType.FurTraders,         true,  0, 0,   0, 0,  false, false, false),
            ("07_Armory.asset",             BuildingType.Armory,             "Armory",                "Tools -> Muskets",                   "Armory.png",              false, 40, 0, 14, 15, false, false, false, 3, 3, LandUnitType.Gunsmiths,          true,  0, 0,   0, 0,  false, false, false),
            ("08_Church.asset",             BuildingType.Church,             "Church",                "Crosses -> Auto Immigrants",         "Church.png",              false, 48, 0, -1, -1, false, true,  false, 3, 3, LandUnitType.FirebrandPreachers, true,  0, 0,   0, 0,  false, false, false),
            ("09_Dock.asset",               BuildingType.Dock,               "Dock",                  "+2 Coastal Food/turn",               "Dock.png",                false, 36, 0, -1, -1, false, false, false, 0, 0, LandUnitType.Fishermen,          false, 0, 0,   2, 0,  false, false, false),
            ("10_Warehouse.asset",          BuildingType.Warehouse,          "Warehouse",             "Storage Cap 100 -> 200",             "Warehouse.png",           false, 40, 0, -1, -1, false, false, false, 0, 0, LandUnitType.FreeColonists,      false, 0, 200, 0, 0,  false, false, false),
            ("11_Stable.asset",             BuildingType.Stable,             "Stable",                "Breeds +2 Horses/turn",              "Stable.png",              false, 40, 0, -1,  8, false, false, false, 0, 0, LandUnitType.Ranchers,           false, 0, 0,   0, 0,  true,  false, false),
            ("12_Stockade.asset",           BuildingType.Stockade,           "Stockade",              "+50% Colony Defense",                "Stockade.png",            false, 48, 0, -1, -1, false, false, false, 0, 0, LandUnitType.VeteranSoldiers,    false, 50,0,   0, 0,  false, false, false),
            ("13_Schoolhouse.asset",        BuildingType.Schoolhouse,        "Schoolhouse",           "Trains Experts (3 turns)",           "Schoolhouse.png",         false, 60, 0, -1, -1, false, false, false, 0, 1, LandUnitType.FreeColonists,      false, 0, 0,   0, 0,  false, false, true),
            ("14_PrintingPress.asset",      BuildingType.PrintingPress,      "Printing Press",        "+50% Liberty Bells",                 "Printing Press.png",      false, 52, 20,-1, -1, false, false, false, 0, 0, LandUnitType.Statesmen,          false, 0, 0,   0, 50, false, false, false),
            ("15_CustomHouse.asset",        BuildingType.CustomHouse,        "Custom House",          "Auto-sells surplus >50",             "Custom House.png",        false, 80, 40,-1, -1, false, false, false, 0, 0, LandUnitType.FreeColonists,      false, 0, 0,   0, 0,  false, true,  false),
        };

        var list = new List<BuildingData>();
        foreach (var s in specs)
        {
            string path = $"{OutDir}/{s.file}";
            var data = AssetDatabase.LoadAssetAtPath<BuildingData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<BuildingData>();
                AssetDatabase.CreateAsset(data, path);
            }

            data.buildingType = s.type;
            data.buildingName = s.name;
            data.shortDescription = s.desc;
            data.isolatedSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{IsoRoot}/{s.png}");
            data.bannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BanRoot}/{s.png}");
            data.startsBuilt = s.startsBuilt;
            data.hammerCost = s.hammers;
            data.toolCost = s.tools;
            data.inputProductId = s.inId;
            data.outputProductId = s.outId;
            data.producesHammers = s.prodHammers;
            data.producesCrosses = s.prodCrosses;
            data.producesBells = s.prodBells;
            data.baseOutputPerWorker = s.baseOut;
            data.maxWorkers = s.maxW;
            data.expertJob = s.expert;
            data.hasExpertJob = s.hasExpert;
            data.defenseBonusPercent = s.defBonus;
            data.warehouseCapOverride = s.capOverride;
            data.coastalFoodBonus = s.coastalFood;
            data.bellsPercentBonus = s.bellsPct;
            data.breedsHorses = s.horses;
            data.autoSellsSurplus = s.customHouse;
            data.trainsExperts = s.school;

            EditorUtility.SetDirty(data);
            list.Add(data);
        }

        // Bind to GameManager in Map01.unity
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Map01.unity", OpenSceneMode.Single);
        var gm = Object.FindAnyObjectByType<GameManager>();
        if (gm != null)
        {
            var so = new SerializedObject(gm);
            var prop = so.FindProperty("buildingDatabase");
            prop.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(gm);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        AssetDatabase.SaveAssets();
        return $"Created and wired {list.Count} BuildingData SOs.";
    }
}
