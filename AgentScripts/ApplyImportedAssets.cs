using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ApplyImportedAssets
{
    private const string ArtRoot = "Assets/Art/CrownAndCompass";

    public static string RunAll()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        int configured = ConfigureTextureImporters();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        WireHexSOs();
        WireHexPrefab();
        WireNavalUnitSOs();
        var allLandSOs = WireAndCreateLandUnitSOs();
        WireProductSOs();
        var allFactionSOs = WireFactionSOs();
        NormalizeUnitAndTownPrefabs();
        WireMap01SceneReferences(allLandSOs, allFactionSOs);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"ApplyImportedAssets OK: configured={configured} textures, landSOs={allLandSOs.Count}, factionSOs={allFactionSOs.Count}";
    }

    private static int ConfigureTextureImporters()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot });
        int count = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }

                float targetPpu = 100f;
                int targetMaxSize = 1024;
                if (path.Contains("/Terrain/")) { targetPpu = 200f; targetMaxSize = 512; }
                else if (path.Contains("/Ships/") || path.Contains("/Units/") || path.Contains("/Villages/") || path.EndsWith("European_Colony_Town.png"))
                {
                    targetPpu = 150f; targetMaxSize = 512;
                }
                else if (path.Contains("/Products/")) { targetPpu = 100f; targetMaxSize = 256; }
                else if (path.Contains("/Buildings/")) { targetPpu = 100f; targetMaxSize = 512; }
                else if (path.Contains("/UI/")) { targetPpu = 100f; targetMaxSize = 2048; }

                if (Mathf.Abs(importer.spritePixelsPerUnit - targetPpu) > 0.01f) { importer.spritePixelsPerUnit = targetPpu; changed = true; }
                if (importer.maxTextureSize != targetMaxSize) { importer.maxTextureSize = targetMaxSize; changed = true; }

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.FullRect)
                {
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    count++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        return count;
    }

    private static Sprite LoadSprite(string relPath)
    {
        string full = $"{ArtRoot}/{relPath}";
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(full);
        if (sp == null)
            Debug.LogWarning($"[ApplyImportedAssets] Missing sprite at {full}");
        return sp;
    }

    private static void WireHexSOs()
    {
        // Map each HexSO file to (base terrain PNG, optional forest PNG)
        var map = new (string so, string basePng, string forestPng)[]
        {
            ("00_Ocean.asset",     "Terrain/Ocean.png",     null),
            ("01_Grassland.asset", "Terrain/Grassland.png", "Terrain/Broadleaf Forest.png"),
            ("02_Prairie.asset",   "Terrain/Prairie.png",   "Terrain/Mixed Forest.png"),
            ("03_Savanna.asset",   "Terrain/Savanna.png",   "Terrain/Savanna Woodland.png"),
            ("04_Plain.asset",     "Terrain/Plain.png",     "Terrain/Conifer Forest.png"),
            ("05_Tundra.asset",    "Terrain/Tundra.png",    "Terrain/Boreal Forest.png"),
            ("06_Desert.asset",    "Terrain/Desert.png",    "Terrain/Scrub Forest.png"),
            ("07_Swamp.asset",     "Terrain/Swamp.png",     "Terrain/Tropical Rainforest.png"),
            ("08_Arctic.asset",    "Terrain/Arctic.png",    null),
            ("09_Hills.asset",     "Terrain/Hills.png",     null),
            ("10_Mountain.asset",  "Terrain/Mountains.png", null),
        };

        foreach (var entry in map)
        {
            var data = AssetDatabase.LoadAssetAtPath<HexData>($"Assets/Scripts/HexSO/{entry.so}");
            if (data == null) continue;

            var baseSp = LoadSprite(entry.basePng);
            if (baseSp != null) data.terrainSprites = new[] { baseSp };

            if (!string.IsNullOrEmpty(entry.forestPng))
            {
                var forestSp = LoadSprite(entry.forestPng);
                if (forestSp != null) data.forestSprites = new[] { forestSp };
            }
            else
            {
                data.forestSprites = Array.Empty<Sprite>();
            }
            EditorUtility.SetDirty(data);
        }
    }

    private static void WireHexPrefab()
    {
        string prefabPath = "Assets/Prefabs/Hex.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var fogSp = LoadSprite("Terrain/HexFog_Normalized.png");
            var darkSp = LoadSprite("Terrain/HexDark_Normalized.png");
            var defaultTerrain = LoadSprite("Terrain/Plain.png");

            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.name == "HexFog" && fogSp != null) sr.sprite = fogSp;
                else if (sr.name == "HexDark" && darkSp != null) sr.sprite = darkSp;
                else if (sr.name == "HexTerrain" && defaultTerrain != null) sr.sprite = defaultTerrain;
                sr.transform.localScale = Vector3.one;
            }

            // Ensure PolygonCollider2D matches pointy-top hex (2.54 x 2.93)
            var poly = root.GetComponent<PolygonCollider2D>();
            if (poly != null)
            {
                float rx = 1.25f;
                float ry = 1.44f;
                poly.points = new[]
                {
                    new Vector2(0f, ry),
                    new Vector2(rx, ry * 0.5f),
                    new Vector2(rx, -ry * 0.5f),
                    new Vector2(0f, -ry),
                    new Vector2(-rx, -ry * 0.5f),
                    new Vector2(-rx, ry * 0.5f),
                };
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireNavalUnitSOs()
    {
        var specs = new (string file, string name, NavalUnitType type, int str, int mp, int hold, bool armed, int price, string png)[]
        {
            ("000_Caravel.asset",     "Caravel",     NavalUnitType.Caravel,     2,  4, 2, false, 1000,  "Ships/Caravel.png"),
            ("001_Merchantman.asset", "Merchantman", NavalUnitType.Merchantman, 6,  5, 4, false, 2000,  "Ships/Merchantman.png"),
            ("002_Galleon.asset",     "Galleon",     NavalUnitType.Galleon,     10, 6, 6, false, 3500,  "Ships/Galleon.png"),
            ("003_Privateer.asset",   "Privateer",   NavalUnitType.Privateer,   10, 8, 2, true,  2500,  "Ships/Privateer.png"),
            ("004_Frigate.asset",     "Frigate",     NavalUnitType.Frigate,     16, 6, 4, true,  5000,  "Ships/Frigate.png"),
            ("005_ManOWar.asset",     "Man-O-War",   NavalUnitType.ManOWar,     28, 6, 6, true,  10000, "Ships/Man_Of_War.png"),
        };

        foreach (var s in specs)
        {
            var data = AssetDatabase.LoadAssetAtPath<NavalUnitData>($"Assets/Scripts/NavalUnitSO/{s.file}");
            if (data == null) continue;
            data.unitName = s.name;
            data.navalUnitType = s.type;
            data.strength = s.str;
            data.movePointMax = s.mp;
            data.cargoHoldNum = s.hold;
            data.armed = s.armed;
            data.price = s.price;
            var sp = LoadSprite(s.png);
            if (sp != null) data.shipIcon = sp;
            EditorUtility.SetDirty(data);
        }
    }

    private static List<LandUnitData> WireAndCreateLandUnitSOs()
    {
        var specs = new (string file, string name, LandUnitType type, int str, int mp, bool armed, bool musket, bool horse, int price, string png)[]
        {
            ("000_FreeColonists.asset",      "Free Colonists",     LandUnitType.FreeColonists,      1, 3, false, false, false, 500,  "Units/Free Colonist.png"),
            ("001_VeteranSoldiers.asset",    "Veteran Soldiers",   LandUnitType.VeteranSoldiers,    4, 3, true,  true,  false, 2000, "Units/Veteran Soldier.png"),
            ("002_HardyPioneers.asset",      "Hardy Pioneers",     LandUnitType.HardyPioneers,      1, 3, false, false, false, 1200, "Units/Hardy Pioneers.png"),
            ("003_PlainIndians.asset",       "Plain Indians",      LandUnitType.PlainIndians,       2, 3, true,  false, false, 0,    "Units/Plain Indians.png"),
            ("004_TropicalIndians.asset",    "Tropical Indians",   LandUnitType.TropicalIndians,    2, 3, true,  false, false, 0,    "Units/Tropical Indians.png"),
            ("005_SeasonedScouts.asset",     "Seasoned Scouts",    LandUnitType.SeasonedScouts,     2, 6, true,  false, true,  1100, "Units/Scouts.png"),
            ("006_Farmers.asset",            "Expert Farmers",     LandUnitType.Farmers,            1, 3, false, false, false, 900,  "Units/Farmer.png"),
            ("007_Fishermen.asset",          "Expert Fishermen",   LandUnitType.Fishermen,          1, 3, false, false, false, 900,  "Units/Fisherman.png"),
            ("008_Lumberjacks.asset",        "Expert Lumberjacks", LandUnitType.Lumberjacks,        1, 3, false, false, false, 1000, "Units/Lumberjack.png"),
            ("009_Carpenters.asset",         "Master Carpenters",  LandUnitType.Carpenters,         1, 3, false, false, false, 1400, "Units/Carpenter.png"),
            ("010_OreMiners.asset",          "Expert Ore Miners",  LandUnitType.OreMiners,          1, 3, false, false, false, 1000, "Units/Ore Miner.png"),
            ("011_Blacksmiths.asset",        "Master Blacksmiths", LandUnitType.Blacksmiths,        1, 3, false, false, false, 1200, "Units/Blacksmith.png"),
            ("012_SugarPlanters.asset",      "Master Sugar Planters",   LandUnitType.SugarPlanters,   1, 3, false, false, false, 1100, "Units/Sugar Planter.png"),
            ("013_TobaccoPlanters.asset",    "Master Tobacco Planters", LandUnitType.TobaccoPlanters, 1, 3, false, false, false, 1100, "Units/Tobacco Planter.png"),
            ("014_CottonPlanters.asset",     "Master Cotton Planters",  LandUnitType.CottonPlanters,  1, 3, false, false, false, 1100, "Units/Cotton Planter.png"),
            ("015_FurTrappers.asset",        "Expert Fur Trappers",     LandUnitType.FurTrappers,     1, 3, false, false, false, 1100, "Units/Fur Trapper.png"),
            ("016_SilverMiners.asset",       "Expert Silver Miners",    LandUnitType.SilverMiners,    1, 3, false, false, false, 1500, "Units/Silver Miner.png"),
            ("017_Ranchers.asset",           "Master Ranchers",         LandUnitType.Ranchers,        1, 3, false, false, false, 1100, "Units/Rancher.png"),
            ("018_RumDistillers.asset",      "Master Distillers",       LandUnitType.RumDistillers,   1, 3, false, false, false, 1400, "Units/Rum Distiller.png"),
            ("019_Tobacconists.asset",       "Master Tobacconists",     LandUnitType.Tobacconists,    1, 3, false, false, false, 1400, "Units/Tobacconist.png"),
            ("020_CottonWeavers.asset",      "Master Weavers",          LandUnitType.CottonWeavers,   1, 3, false, false, false, 1400, "Units/Cotton Weaver.png"),
            ("021_FurTraders.asset",         "Master Fur Traders",      LandUnitType.FurTraders,      1, 3, false, false, false, 1400, "Units/Fur Trader.png"),
            ("022_Missionaries.asset",       "Jesuit Missionaries",     LandUnitType.Missionaries,    1, 4, false, false, false, 1200, "Units/Missionary.png"),
            ("023_FirebrandPreachers.asset", "Firebrand Preachers",     LandUnitType.FirebrandPreachers, 1, 3, false, false, false, 1500, "Units/Firebrand Preacher.png"),
            ("024_Statesmen.asset",          "Elder Statesmen",         LandUnitType.Statesmen,       1, 3, false, false, false, 1800, "Units/Statesman.png"),
            ("025_Gunsmiths.asset",          "Master Gunsmiths",        LandUnitType.Gunsmiths,       1, 3, false, false, false, 1600, "Units/Gunsmith.png"),
            ("026_PettyCriminals.asset",     "Petty Criminals",         LandUnitType.PettyCriminals,  1, 3, false, false, false, 300,  "Units/Criminal.png"),
        };

        var result = new List<LandUnitData>();
        foreach (var s in specs)
        {
            string path = $"Assets/Scripts/LandUnitSO/{s.file}";
            var data = AssetDatabase.LoadAssetAtPath<LandUnitData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<LandUnitData>();
                AssetDatabase.CreateAsset(data, path);
            }
            data.unitName = s.name;
            data.landUnitType = s.type;
            data.strength = s.str;
            data.movePointMax = s.mp;
            data.visualRange = s.type == LandUnitType.SeasonedScouts ? 2 : 1;
            data.armed = s.armed;
            data.hasMusket = s.musket;
            data.hasHorse = s.horse;
            data.price = s.price;
            var sp = LoadSprite(s.png);
            if (sp != null) data.unitIcon = sp;
            EditorUtility.SetDirty(data);
            result.Add(data);
        }
        return result;
    }

    private static void WireProductSOs()
    {
        var specs = new (string file, string png)[]
        {
            ("00_Food.asset",       "Products/Corn.png"),
            ("01_Sugar.asset",      "Products/Sugar.png"),
            ("02_Tobacco.asset",    "Products/Tobacco.png"),
            ("03_Cotton.asset",     "Products/Cotton.png"),
            ("04_Furs.asset",       "Products/Furs.png"),
            ("05_Lumber.asset",     "Products/Lumber.png"),
            ("06_IronOres.asset",   "Products/Iron Ore.png"),
            ("07_Silver.asset",     "Products/Silver.png"),
            ("08_Horse.asset",      "Products/Horse.png"),
            ("09_Rum.asset",        "Products/Rum.png"),
            ("10_Cigar.asset",      "Products/Cigar.png"),
            ("11_Cloth.asset",      "Products/Cloth.png"),
            ("12_Coat.asset",       "Products/Coat.png"),
            ("13_TradeGoods.asset", "Products/Trade Goods.png"),
            ("14_Tools.asset",      "Products/Tools.png"),
            ("15_Musket.asset",     "Products/Musket.png"),
        };

        var fishFallback = LoadSprite("Products/Badges/Food.png");
        foreach (var s in specs)
        {
            var data = AssetDatabase.LoadAssetAtPath<ProductData>($"Assets/Scripts/ProductSO/{s.file}");
            if (data == null) continue;
            var sp = LoadSprite(s.png);
            if (sp != null)
            {
                if (s.file == "00_Food.asset")
                    data.icons = new[] { sp, fishFallback != null ? fishFallback : sp };
                else
                    data.icons = new[] { sp };
                EditorUtility.SetDirty(data);
            }
        }
    }

    private static List<FactionData> WireFactionSOs()
    {
        var euTown = LoadSprite("Factions/European/European_Colony_Town.png");
        var euSpecs = new (string file, Nation nation, string leader, string leaderPng)[]
        {
            ("England.asset",    Nation.England,    "Lord William",      "Factions/European/England_Viceroy.png"),
            ("France.asset",     Nation.France,     "Marquis de Frontenac", "Factions/European/France_Viceroy.png"),
            ("Spain.asset",      Nation.Spain,      "Don Hernan",        "Factions/European/Spain_Viceroy.png"),
            ("Netherland.asset", Nation.Netherland, "Peter Stuyvesant",  "Factions/European/Netherlands_Viceroy.png"),
            ("Portugal.asset",   Nation.Portugal,   "Tome de Sousa",     "Factions/European/Portugal_Viceroy.png"),
        };

        var result = new List<FactionData>();
        foreach (var e in euSpecs)
        {
            var data = AssetDatabase.LoadAssetAtPath<FactionData>($"Assets/Scripts/FactionSO/{e.file}");
            if (data == null) continue;
            data.nation = e.nation;
            data.leaderName = e.leader;
            data.isEuropean = true;
            data.isTropicalNatives = false;
            var leaderSp = LoadSprite(e.leaderPng);
            if (leaderSp != null) data.leaderSprite = leaderSp;
            if (euTown != null) data.townIcon = euTown;
            EditorUtility.SetDirty(data);
            result.Add(data);
        }

        // Reuse the 8 existing native SO asset slots in exact order so scene references stay clean,
        // updating their Nation enum, Leader Name, Flag, Shield, Village, and Leader portrait to the 8 Serious Game tribes.
        var nativeSpecs = new (string existingFile, Nation nation, string leader, bool tropical, string flagPng, string leaderPng, string villagePng)[]
        {
            ("Sioux.asset",    Nation.Cherokee,   "John Ross",        false, "Factions/Native/Flags/Cherokee.png",    "Factions/Native/Leaders/John Ross.png",        "Factions/Native/Villages/Cherokee.png"),
            ("Tupi.asset",     Nation.Tupinamba,  "Cunhambebe",       true,  "Factions/Native/Flags/Tupinamba.png",   "Factions/Native/Leaders/Cunhambebe.png",       "Factions/Native/Villages/Tupinamba.png"),
            ("Iroquois.asset", Nation.Mohawk,     "Joseph Brant",     false, "Factions/Native/Flags/Mohawk.png",      "Factions/Native/Leaders/Joseph Brant.png",     "Factions/Native/Villages/Mohawk.png"),
            ("Apache.asset",   Nation.PlainsCree, "Big Bear",         false, "Factions/Native/Flags/Plains Cree.png", "Factions/Native/Leaders/Big Bear.png",         "Factions/Native/Villages/Plains Cree.png"),
            ("Aztec.asset",    Nation.Muisca,     "Tisquesusa",       true,  "Factions/Native/Flags/Muisca.png",      "Factions/Native/Leaders/Tisquesusa.png",       "Factions/Native/Villages/Muisca.png"),
            ("Huron.asset",    Nation.Mandan,     "Four Bears",       false, "Factions/Native/Flags/Mandan.png",      "Factions/Native/Leaders/Four Bears.png",       "Factions/Native/Villages/Mandan.png"),
            ("Maya.asset",     Nation.Mapuche,    "Lautaro Leftraru", false, "Factions/Native/Flags/Mapuche.png",     "Factions/Native/Leaders/Lautaro_Leftraru.png", "Factions/Native/Villages/Mapuche.png"),
            ("Inca.asset",     Nation.Inka,       "Pachacutic",       true,  "Factions/Native/Flags/Inka.png",        "Factions/Native/Leaders/Pachacutic.png",       "Factions/Native/Villages/Inka.png"),
        };

        foreach (var n in nativeSpecs)
        {
            var data = AssetDatabase.LoadAssetAtPath<FactionData>($"Assets/Scripts/FactionSO/{n.existingFile}");
            if (data == null) continue;
            data.nation = n.nation;
            data.leaderName = n.leader;
            data.isEuropean = false;
            data.isTropicalNatives = n.tropical;
            var flag = LoadSprite(n.flagPng);
            var leader = LoadSprite(n.leaderPng);
            var village = LoadSprite(n.villagePng);
            if (flag != null) { data.flagIcon = flag; data.shieldIcon = flag; }
            if (leader != null) data.leaderSprite = leader;
            if (village != null) data.townIcon = village;
            EditorUtility.SetDirty(data);
            result.Add(data);
        }

        return result;
    }

    private static void NormalizeUnitAndTownPrefabs()
    {
        // Make sure LandUnit, NavalUnit, and Town sprites render cleanly inside 2.54-wide hexes
        SetPrefabSpriteScale("Assets/Prefabs/Units/LandUnit.prefab", "Unit", new Vector3(0.95f, 0.95f, 1f));
        SetPrefabSpriteScale("Assets/Prefabs/Units/NavalUnit.prefab", "Unit", new Vector3(1.1f, 1.1f, 1f));
        SetPrefabSpriteScale("Assets/Prefabs/Town/Town.prefab", "Town", new Vector3(1.1f, 1.1f, 1f));
    }

    private static void SetPrefabSpriteScale(string prefabPath, string childHint, Vector3 scale)
    {
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null) return;
        try
        {
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.name.IndexOf(childHint, StringComparison.OrdinalIgnoreCase) >= 0 || sr.gameObject == root)
                {
                    if (sr.name.IndexOf("Flag", StringComparison.OrdinalIgnoreCase) < 0 &&
                        sr.name.IndexOf("Border", StringComparison.OrdinalIgnoreCase) < 0 &&
                        sr.name.IndexOf("Status", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        sr.transform.localScale = scale;
                    }
                }
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireMap01SceneReferences(List<LandUnitData> allLandSOs, List<FactionData> allFactionSOs)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Map01.unity", OpenSceneMode.Single);

        // Update Grid cellSize for regular pointy-top 512x590 hexes at PPU=200 (2.56 x 2.95 with 0.02 overlap)
        var grid = UnityEngine.Object.FindAnyObjectByType<Grid>();
        if (grid != null)
        {
            grid.cellSize = new Vector3(2.54f, 2.93f, 1f);
            EditorUtility.SetDirty(grid);
        }

        // Wire GameManager.landUnitData to full 27-unit array and factionData to all 13 factions
        var gm = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        if (gm != null)
        {
            var so = new SerializedObject(gm);
            var landProp = so.FindProperty("landUnitData");
            landProp.arraySize = allLandSOs.Count;
            for (int i = 0; i < allLandSOs.Count; i++)
                landProp.GetArrayElementAtIndex(i).objectReferenceValue = allLandSOs[i];

            var factProp = so.FindProperty("factionData");
            factProp.arraySize = allFactionSOs.Count;
            for (int i = 0; i < allFactionSOs.Count; i++)
                factProp.GetArrayElementAtIndex(i).objectReferenceValue = allFactionSOs[i];

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(gm);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
