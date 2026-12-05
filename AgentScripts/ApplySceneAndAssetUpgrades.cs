using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ApplySceneAndAssetUpgrades
{
    public static string RunAll()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        ConfigureAudioImporters();
        PopulateEuropeanFactionSOs();
        UpgradeMainMenuScene();
        UpgradeSelectNationScene();
        UpgradeMap01Scene();

        AssetDatabase.SaveAssets();
        return "ALL_UPGRADES_APPLIED_OK";
    }

    private static void ConfigureAudioImporters()
    {
        // BGM -> Streaming + Vorbis
        SetAudioSettings("Assets/Resources/Audio/BGM", AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, 0.7f);
        // Ambient -> CompressedInMemory + Vorbis
        SetAudioSettings("Assets/Resources/Audio/Ambient", AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, 0.7f);
        // SFX -> DecompressOnLoad + Vorbis
        SetAudioSettings("Assets/Resources/Audio/SFX", AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.Vorbis, 0.85f);
    }

    private static void SetAudioSettings(string folder, AudioClipLoadType loadType, AudioCompressionFormat format, float quality)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return;
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) continue;
            var settings = importer.defaultSampleSettings;
            bool changed = settings.loadType != loadType || settings.compressionFormat != format;
            if (changed)
            {
                settings.loadType = loadType;
                settings.compressionFormat = format;
                settings.quality = quality;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }
    }

    private static void PopulateEuropeanFactionSOs()
    {
        // 0. Great Britain
        UpdateFaction("Assets/Scripts/FactionSO/England.asset", d =>
        {
            d.leaderName = "Sir Walter Raleigh";
            d.displayNationTitle = "Great Britain";
            d.leaderTitleAndYears = "Sir Walter Raleigh, 1552–1618";
            d.leaderBiography = "An English nobleman, explorer, and favorite of Queen Elizabeth I, who was granted a Royal Charter to explore and establish the Roanoke Colony in Virginia and led an expedition to the Orinoco River basin in South America in search of the legendary city of gold.";
            d.homePortName = "Plymouth";
            d.nationAccentColor = new Color32(179, 38, 46, 255);
            d.playstyleTag = "Exploration & Cash Crops";
            d.difficultyLevel = 1;
            d.leaderTraits = new[]
            {
                new NationTraitEntry("Roanoke Pioneer Charter", "Founding the first colony on a new continent costs -30% Tools (14 instead of 20) and immediately starts with +2 Population (Free Colonists)."),
                new NationTraitEntry("The Golden Quest of Manoa (El Dorado)", "Reconnaissance expeditions gain +100% Gold and Science rewards from discovering Natural Wonders and ancient ruins.")
            };
            d.economyTitle = "Virginia Tobacco & Merchant Adventurers";
            d.economyBullets = new[]
            {
                "England focuses on exporting commercial cash crops—such as Tobacco and Cotton—back to Europe to generate massive profits.",
                "Cash crop exports (Tobacco / Cotton) yield +35% Gold when sold via sea trade routes back to Europe."
            };
            d.uniqueUnitName = "Virginia Long-Rifle Ranger";
            d.uniqueUnitSubtitle = "Colonial Recon Marksman";
            d.uniqueUnitDescription = "A ranger equipped with a rifled long gun, possessing +1 Range compared to standard infantry and the ability to snipe from stealth without revealing their position while in forest terrain.";
            d.kingCommissionQuote = "By Royal Charter of Her Majesty Queen Elizabeth I, Sir Walter Raleigh is commissioned to establish the Roanoke settlement in Virginia, cultivate rich Tobacco and Cotton plantations, and claim new realms for the English Crown.";
            d.departureQuote = "At Plymouth Harbor, English pioneers and royal veterans stow muskets, axes, and royal charter seals aboard your Caravel. The Merchant Adventurers await your first shipment of Virginia cash crops.";
            d.openingMandateGoods = "<color=#D9B46E>Tobacco</color> (+35% English bonus), <color=#D9B46E>Cotton</color> (+35%), and <color=#D9B46E>Sugar</color>";
        });

        // 1. Kingdom of France
        UpdateFaction("Assets/Scripts/FactionSO/France.asset", d =>
        {
            d.leaderName = "Jacques Cartier";
            d.displayNationTitle = "Kingdom of France";
            d.leaderTitleAndYears = "Jacques Cartier, 1491–1557";
            d.leaderBiography = "A Breton navigator commissioned by King Francis I in 1534 to lead a fleet exploring northern territories in search of a shortcut to Asia. He discovered the Gulf of Saint Lawrence and the Saint Lawrence River, officially introducing the name \"Canada\" to refer to this region.";
            d.homePortName = "Saint-Malo";
            d.nationAccentColor = new Color32(43, 91, 158, 255);
            d.playstyleTag = "Naval Speed & River Control";
            d.difficultyLevel = 2;
            d.leaderTraits = new[]
            {
                new NationTraitEntry("Saint Lawrence Gateway", "Cities settled at river mouths gain +50% faster Border Expansion and immediately reveal visibility along the entire adjacent river."),
                new NationTraitEntry("Northwest Passage Ambition", "All naval vessels navigate cold or icy waters with no movement penalty and gain +2 Naval Movement across the seas.")
            };
            d.economyTitle = "River Fortress Network";
            d.economyBullets = new[]
            {
                "France focuses on establishing strategic outposts along riverways and coasts to control traffic and trade.",
                "Coastal colonies and river forts collect a +15 Gold toll per turn and grant +25% Defense to allied units garrisoned inside."
            };
            d.uniqueUnitName = "Compagnies Franches de la Marine";
            d.uniqueUnitSubtitle = "Independent Colonial Marine Companies";
            d.uniqueUnitDescription = "A colonial marine infantry force under the French Naval Ministry, specialized in guerrilla tactics and able to cross rivers and marshlands with no movement penalty.";
            d.kingCommissionQuote = "By royal mandate of King Francis I of France, navigator Jacques Cartier is dispatched to chart the Saint Lawrence waterways, seek the Northwest Passage, and build a prosperous fortress network across New France.";
            d.departureQuote = "In the walled port of Saint-Malo, swift French mariners rig the Caravel for high-speed Atlantic passage. Traders and trappers stand ready to open the great northern rivers.";
            d.openingMandateGoods = "<color=#D9B46E>Furs</color>, <color=#D9B46E>Coats</color>, and <color=#D9B46E>Sugar</color> along strategic coastal ports";
        });

        // 2. Spanish Empire
        UpdateFaction("Assets/Scripts/FactionSO/Spain.asset", d =>
        {
            d.leaderName = "Francisco Pizarro";
            d.displayNationTitle = "Spanish Empire";
            d.leaderTitleAndYears = "Francisco Pizarro, 1478–1541";
            d.leaderBiography = "A Conquistador commander granted the Capitulación de Toledo by Emperor Charles V to lead the conquest of the Inca Empire in the Andes Mountains, capture the city of Cusco, and found Lima, the capital of the Viceroyalty of Peru.";
            d.homePortName = "Seville";
            d.nationAccentColor = new Color32(166, 40, 40, 255);
            d.playstyleTag = "Highland Silver & Conquest";
            d.difficultyLevel = 2;
            d.leaderTraits = new[]
            {
                new NationTraitEntry("Ransom Room of Cajamarca", "Capturing a major settlement or defeating indigenous forces grants a massive +150 Gold ransom directly to the royal treasury."),
                new NationTraitEntry("High Andes March", "Infantry and cavalry move across mountainous terrain with ease and receive a +25% Defense bonus when stationed on Mountains or Hills.")
            };
            d.economyTitle = "Viceroyalty of Silver & Potosí Vein";
            d.economyBullets = new[]
            {
                "Spain controls vast silver deposits in the South American highlands, repatriating wealth through the Royal Fifth (Quinto Real) tax system.",
                "Silver mines yield +60% more Silver output per turn across Spanish colonies and stabilize royal finances."
            };
            d.uniqueUnitName = "Rodelero";
            d.uniqueUnitSubtitle = "Sword and Buckler Veteran";
            d.uniqueUnitDescription = "An armored melee infantry unit equipped with a steel sword and buckler shield, specialized in close-quarters combat within chokepoints, mountain passes, and fortified defenses, dealing +35% bonus damage against spearmen and archers.";
            d.kingCommissionQuote = "Under the Capitulación de Toledo sealed by Emperor Charles V, Francisco Pizarro is empowered to march across the highlands, claim the fabled Potosí silver veins, and expand the Viceroyalty of Spain.";
            d.departureQuote = "Along the Guadalquivir docks of Seville, conquistadors and royal assay masters load arms and mining gear aboard your vessel. Glory and mountain silver await across the sea.";
            d.openingMandateGoods = "<color=#D9B46E>Silver</color> (+60% Potosí yield), <color=#D9B46E>Sugar</color>, and <color=#D9B46E>Tobacco</color>";
        });

        // 3. Dutch Republic
        UpdateFaction("Assets/Scripts/FactionSO/Netherland.asset", d =>
        {
            d.leaderName = "Peter Stuyvesant";
            d.displayNationTitle = "Dutch Republic";
            d.leaderTitleAndYears = "Peter Stuyvesant, 1612–1672";
            d.leaderBiography = "Director-General of New Netherland, appointed by the Dutch West India Company (WIC) and the States-General of the Netherlands. He laid out the city plan, constructed defensive city walls (the origin of Wall Street), and developed New Amsterdam into an international trading hub.";
            d.homePortName = "Amsterdam";
            d.nationAccentColor = new Color32(224, 122, 31, 255);
            d.playstyleTag = "Commerce & Fortified Ports";
            d.difficultyLevel = 1;
            d.leaderTraits = new[]
            {
                new NationTraitEntry("Wall Street Fortification", "City Stockades and defensive walls in colonial settlements are constructed +50% faster, securing prosperous merchant ports."),
                new NationTraitEntry("Commercial Order", "Reduces Unrest in colonial cities by 50% and increases custom duty revenue on all European trade sales by +20% Gold.")
            };
            d.economyTitle = "Cosmopolitan Trading Hub";
            d.economyBullets = new[]
            {
                "Dutch colonies welcome merchants and immigrants of diverse backgrounds to drive maritime commerce.",
                "Colonial port cities grow faster from connected trade routes and can support +2 additional Luxury Resources per market."
            };
            d.uniqueUnitName = "Burgher Militia Guard";
            d.uniqueUnitSubtitle = "Civic Musketeer Garrison";
            d.uniqueUnitDescription = "A civilian musketeer militia stationed in colonial cities. Requires no per-turn maintenance while garrisoned in friendly territory and gains a +40% Defense bonus when defending behind Stockade walls.";
            d.kingCommissionQuote = "Appointed Director-General by the Dutch West India Company and the States-General, Peter Stuyvesant is charged with fortifying New Amsterdam and turning the colony into the wealthiest free-trading hub of the Atlantic.";
            d.departureQuote = "At the bustling wharves of Amsterdam, WIC merchants inspect cargo manifests while civic guards and pioneers board your expedition ship. Every guilder invested shall return twofold.";
            d.openingMandateGoods = "<color=#D9B46E>all European exports</color> (+20% Dutch Commercial Order duty bonus)";
        });

        // 4. Kingdom of Portugal
        UpdateFaction("Assets/Scripts/FactionSO/Portugal.asset", d =>
        {
            d.leaderName = "Martim Afonso de Sousa";
            d.displayNationTitle = "Kingdom of Portugal";
            d.leaderTitleAndYears = "Martim Afonso de Sousa, 1500–1564";
            d.leaderBiography = "A naval commander commissioned by King John III to lead a royal fleet to expel French corsairs, demarcate the Rio de la Plata basin, and establish the first permanent settlement in Brazil (São Vicente, 1532) while pioneering commercial sugarcane cultivation.";
            d.homePortName = "Lisbon";
            d.nationAccentColor = new Color32(31, 122, 90, 255);
            d.playstyleTag = "Maritime Empire & Sugar Trade";
            d.difficultyLevel = 2;
            d.leaderTraits = new[]
            {
                new NationTraitEntry("First Colony Founding", "Upon founding your first colony, immediately receive 1 free Rum Distiller's House (sugar processing) and construct all infrastructure in that colony +30% faster."),
                new NationTraitEntry("Anti-Corsair Coastal Patrol", "Armed warships gain +25% Combat Strength in battle. Sinking an enemy vessel awards +100 Gold and +20 Lumber.")
            };
            d.economyTitle = "Casa da India & Feitoria Outposts";
            d.economyBullets = new[]
            {
                "Portugal establishes fortified coastal trading posts (Feitorias) to channel prized Sugar and Brazilwood Lumber directly back to Lisbon.",
                "Transatlantic sales of Sugar and Lumber yield +35% Gold in European ports."
            };
            d.uniqueUnitName = "Nau";
            d.uniqueUnitSubtitle = "Portuguese Great Carrack";
            d.uniqueUnitDescription = "A large ocean-going carrack built with exceptional durability, granting full immunity to deep-ocean Atlantic Storm cargo loss while transporting colonists and colonial commodities across continents.";
            d.kingCommissionQuote = "By royal commission of King John III of Portugal, Admiral Martim Afonso de Sousa is ordered to patrol the American coast, pioneer commercial sugarcane estates at São Vicente, and guard the Crown's transatlantic feitorias.";
            d.departureQuote = "From the Tagus estuary of Lisbon, master shipwrights launch your storm-hardened expedition vessel. Sugar planters, navigators, and naval gunners salute the Crown as the anchor rises.";
            d.openingMandateGoods = "<color=#D9B46E>Sugar</color> (+35% Casa da India bonus), <color=#D9B46E>Rum</color>, and <color=#D9B46E>Lumber</color> (+35%)";
        });
    }

    private static void UpdateFaction(string path, Action<FactionData> mutator)
    {
        var data = AssetDatabase.LoadAssetAtPath<FactionData>(path);
        if (data == null) throw new Exception("FactionData not found: " + path);
        mutator(data);
        EditorUtility.SetDirty(data);
    }

    private static void ConfigureScaler(Canvas canvas)
    {
        if (canvas == null) return;
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    private static void UpgradeMainMenuScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        ConfigureScaler(canvas);

        if (canvas != null)
        {
            // Ensure decorative background & title don't block raycasts and fill cleanly
            var bg = canvas.transform.Find("CrownMainMenuBg");
            if (bg != null)
            {
                var bgImg = bg.GetComponent<UnityEngine.UI.Image>();
                if (bgImg != null) bgImg.raycastTarget = false;
            }
            var title = canvas.transform.Find("NameText (TMP)");
            if (title != null)
            {
                var tmp = title.GetComponent<TMP_Text>();
                if (tmp != null) tmp.raycastTarget = false;
            }

            // Ensure uniform MenuPanel layout for all 4 buttons
            var menuPanel = canvas.transform.Find("FramePanel/MenuPanel");
            if (menuPanel != null)
            {
                var vlg = menuPanel.GetComponent<VerticalLayoutGroup>();
                if (vlg != null)
                {
                    vlg.spacing = 16f;
                    vlg.padding = new RectOffset(16, 16, 16, 16);
                    vlg.childAlignment = TextAnchor.MiddleCenter;
                    vlg.childControlWidth = true;
                    vlg.childControlHeight = true;
                    vlg.childForceExpandWidth = true;
                    vlg.childForceExpandHeight = false;
                }

                string[] order = { "NewGameButton", "LoadGameButton", "OptionsButton", "ExitButton" };
                for (int i = 0; i < order.Length; i++)
                {
                    var btnTf = menuPanel.Find(order[i]);
                    if (btnTf == null) continue;
                    btnTf.SetSiblingIndex(i);
                    var le = btnTf.GetComponent<LayoutElement>();
                    if (le == null) le = btnTf.gameObject.AddComponent<LayoutElement>();
                    le.preferredHeight = 68f;
                    le.minHeight = 58f;
                    var tmp = btnTf.GetComponentInChildren<TMP_Text>(true);
                    if (tmp != null)
                    {
                        tmp.raycastTarget = false;
                        if (order[i] == "OptionsButton") tmp.text = "Options";
                        if (order[i] == "LoadGameButton") tmp.text = "Load Game (No Save)";
                    }
                }
            }
        }

        // Wire MainMenu component references
        var mm = UnityEngine.Object.FindAnyObjectByType<MainMenu>();
        if (mm != null && canvas != null)
        {
            var so = new SerializedObject(mm);
            var nextProp = so.FindProperty("nextScene");
            if (nextProp != null && string.IsNullOrEmpty(nextProp.stringValue))
                nextProp.stringValue = "SelectNation";
            AssignButtonProp(so, "newGameButton", canvas.transform.Find("FramePanel/MenuPanel/NewGameButton"));
            AssignButtonProp(so, "loadGameButton", canvas.transform.Find("FramePanel/MenuPanel/LoadGameButton"));
            AssignButtonProp(so, "optionsButton", canvas.transform.Find("FramePanel/MenuPanel/OptionsButton"));
            AssignButtonProp(so, "exitButton", canvas.transform.Find("FramePanel/MenuPanel/ExitButton"));
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mm);
        }

        EditorSceneManager.SaveScene(scene);
    }

    private static void AssignButtonProp(SerializedObject so, string propName, Transform tf)
    {
        var p = so.FindProperty(propName);
        if (p != null && tf != null)
            p.objectReferenceValue = tf.GetComponent<UnityEngine.UI.Button>();
    }

    private static void UpgradeSelectNationScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SelectNation.unity", OpenSceneMode.Single);
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        ConfigureScaler(canvas);

        var sn = UnityEngine.Object.FindAnyObjectByType<SelectNation>();
        if (sn != null)
        {
            var so = new SerializedObject(sn);

            string[] factionPaths =
            {
                "Assets/Scripts/FactionSO/England.asset",
                "Assets/Scripts/FactionSO/France.asset",
                "Assets/Scripts/FactionSO/Spain.asset",
                "Assets/Scripts/FactionSO/Netherland.asset",
                "Assets/Scripts/FactionSO/Portugal.asset"
            };
            var nationsProp = so.FindProperty("nationProfiles");
            nationsProp.arraySize = factionPaths.Length;
            var flagsProp = so.FindProperty("flagSprites");
            flagsProp.arraySize = factionPaths.Length;
            var leadersProp = so.FindProperty("leaderSprites");
            leadersProp.arraySize = factionPaths.Length;

            for (int i = 0; i < factionPaths.Length; i++)
            {
                var fd = AssetDatabase.LoadAssetAtPath<FactionData>(factionPaths[i]);
                nationsProp.GetArrayElementAtIndex(i).objectReferenceValue = fd;
                if (fd != null)
                {
                    flagsProp.GetArrayElementAtIndex(i).objectReferenceValue = fd.flagIcon;
                    leadersProp.GetArrayElementAtIndex(i).objectReferenceValue = fd.leaderSprite;
                }
            }

            so.FindProperty("selectionBackdrop").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/CrownAndCompass/UI/Screens/Backgrounds/01_Main_Menu.png");
            so.FindProperty("royalCommissionBg").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/CrownAndCompass/UI/Screens/Backgrounds/02_Royal_Commission.png");
            so.FindProperty("prepareToLeaveBg").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/CrownAndCompass/UI/Screens/Backgrounds/03_Departure.png");
            so.FindProperty("leftThePortBg").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/CrownAndCompass/UI/Dialogs/02_Departure_Splash/Background.png");
            so.FindProperty("nextScene").stringValue = "Map01";
            so.FindProperty("mainMenuScene").stringValue = "MainMenu";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sn);
        }

        // Also fix legacy panels inside SelectNation so even in EditMode preview nothing is pillarboxed 1620x1080
        if (canvas != null)
        {
            string[] legacySplashes = { "KingsCommandPanel", "PrepareToLeavePanel", "LeftThePortPanel" };
            string[] newBgs =
            {
                "Assets/Art/CrownAndCompass/UI/Screens/Backgrounds/02_Royal_Commission.png",
                "Assets/Art/CrownAndCompass/UI/Screens/Backgrounds/03_Departure.png",
                "Assets/Art/CrownAndCompass/UI/Dialogs/02_Departure_Splash/Background.png"
            };
            for (int i = 0; i < legacySplashes.Length; i++)
            {
                var p = canvas.transform.Find(legacySplashes[i]);
                if (p == null) continue;
                var imgChild = p.Find("Image");
                if (imgChild != null)
                {
                    var rt = imgChild.GetComponent<RectTransform>();
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    var img = imgChild.GetComponent<UnityEngine.UI.Image>();
                    var sp = AssetDatabase.LoadAssetAtPath<Sprite>(newBgs[i]);
                    if (img != null && sp != null) img.sprite = sp;
                }
            }
        }

        EditorSceneManager.SaveScene(scene);
    }

    private static void UpgradeMap01Scene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Map01.unity", OpenSceneMode.Single);

        // 1. Fix CanvasScaler from Match=1.0 -> Match=0.5 (prevents clipping on 16:10 / narrower screens)
        var allCanvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Canvas mainCanvas = null;
        foreach (var c in allCanvases)
        {
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                mainCanvas = c;
                ConfigureScaler(c);
            }
        }

        // 2. Verify GameManager.townPrefab reference (saw MissingReferenceException earlier)
        var gm = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        if (gm != null)
        {
            var gmSo = new SerializedObject(gm);
            var tp = gmSo.FindProperty("townPrefab");
            if (tp != null && tp.objectReferenceValue == null)
            {
                var townPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Town/Town.prefab");
                if (townPrefab != null)
                {
                    tp.objectReferenceValue = townPrefab;
                    gmSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(gm);
                }
            }
        }

        if (mainCanvas != null)
        {
            // 3. Make Dialogs parent fullscreen stretch so backdrop covers 100% of screen
            var dialogsRoot = mainCanvas.transform.Find("Dialogs");
            if (dialogsRoot != null)
            {
                var dRt = dialogsRoot.GetComponent<RectTransform>();
                dRt.anchorMin = Vector2.zero;
                dRt.anchorMax = Vector2.one;
                dRt.offsetMin = Vector2.zero;
                dRt.offsetMax = Vector2.zero;

                // 3a. Convert all 8 advisor/diplomacy dialogs to clean FULLSCREEN (100% viewport) with bottom Crown & Compass Story Band
                string[] fullscreenDialogs =
                {
                    "KingDialog", "NavalDialog", "ArmyDialog", "ScoutDialog",
                    "ColonyDialog", "TradeDialog", "ReligiousDialog", "ForeignDialog"
                };
                foreach (string dName in fullscreenDialogs)
                {
                    var dTf = dialogsRoot.Find(dName);
                    if (dTf == null) continue;
                    var rt = dTf.GetComponent<RectTransform>();
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    rt.localScale = Vector3.one;

                    var noti = dTf.Find("NotiPanel");
                    if (noti != null)
                    {
                        var nRt = noti.GetComponent<RectTransform>();
                        nRt.anchorMin = new Vector2(0.035f, 0.045f);
                        nRt.anchorMax = new Vector2(0.685f, 0.295f);
                        nRt.offsetMin = Vector2.zero;
                        nRt.offsetMax = Vector2.zero;
                    }

                    var ans = dTf.Find("AnswerPanel");
                    if (ans != null)
                    {
                        var aRt = ans.GetComponent<RectTransform>();
                        aRt.anchorMin = new Vector2(0.70f, 0.045f);
                        aRt.anchorMax = new Vector2(0.965f, 0.295f);
                        aRt.offsetMin = Vector2.zero;
                        aRt.offsetMax = Vector2.zero;

                        var vlg = ans.GetComponent<VerticalLayoutGroup>();
                        if (vlg != null)
                        {
                            vlg.padding = new RectOffset(14, 14, 14, 14);
                            vlg.spacing = 12f;
                            vlg.childAlignment = TextAnchor.MiddleCenter;
                            vlg.childControlWidth = true;
                            vlg.childControlHeight = true;
                            vlg.childForceExpandWidth = true;
                            vlg.childForceExpandHeight = true;
                        }
                    }

                    if (dName == "ForeignDialog")
                    {
                        var portrait = dTf.Find("Image");
                        if (portrait != null)
                        {
                            var pRt = portrait.GetComponent<RectTransform>();
                            pRt.anchorMin = new Vector2(0.58f, 0.31f);
                            pRt.anchorMax = new Vector2(0.94f, 0.96f);
                            pRt.offsetMin = Vector2.zero;
                            pRt.offsetMax = Vector2.zero;
                            var pImg = portrait.GetComponent<UnityEngine.UI.Image>();
                            if (pImg != null) { pImg.preserveAspect = true; pImg.raycastTarget = false; }
                        }
                    }
                }
            }

            // 4. Fix EuropePanel responsive anchoring (prevent right-edge ButtonPanel clipping on 16:10 screens)
            var europePanel = mainCanvas.transform.Find("EuropePanel");
            if (europePanel != null)
            {
                StretchWidthKeepHeight(europePanel.Find("NamePanel"), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), 50f);
                var btnPanel = europePanel.Find("ButtonPanel");
                if (btnPanel != null)
                {
                    var rt = btnPanel.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(1f, 0.5f);
                    rt.anchorMax = new Vector2(1f, 0.5f);
                    rt.pivot = new Vector2(1f, 0.5f);
                    rt.anchoredPosition = new Vector2(-18f, 75f);
                }
            }

            // 5. Fix TownPanel NamePanel horizontal stretch & hide legacy BuildingPanel underneath TownBuildingPanelController
            var townPanel = mainCanvas.transform.Find("TownPanel");
            if (townPanel != null)
            {
                StretchWidthKeepHeight(townPanel.Find("NamePanel"), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), 50f);
            }

            // 6. Upgrade NewLandPanel & LandFirstTimePanel to Crown & Compass painted 16:9 splashes + Story Band
            UpgradeSplashPanel(
                mainCanvas.transform.Find("NewLandPanel"),
                "Assets/Art/CrownAndCompass/UI/Screens/Backgrounds/04_Discovery.png",
                "THE NEW WORLD DISCOVERED",
                "Land Ho! An Uncharted Continent Lies Ahead",
                "Lookouts from the crow's nest hail a distant coastline of dense forests and natural harbors. Sail closer and prepare your pioneers to disembark.",
                "Land Ho!");

            UpgradeSplashPanel(
                mainCanvas.transform.Find("LandFirstTimePanel"),
                "Assets/Art/CrownAndCompass/UI/Screens/Backgrounds/05_First_Landing.png",
                "FIRST LANDFALL",
                "Ashore in the New World",
                "Your expedition steps onto untouched shores. Survey the surrounding terrain for fertile plains, timber, and mineral hills before raising your first colony.",
                "Claim the Shore");
        }

        EditorSceneManager.SaveScene(scene);
    }

    private static void StretchWidthKeepHeight(Transform tf, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, float height)
    {
        if (tf == null) return;
        var rt = tf.GetComponent<RectTransform>();
        if (rt == null) return;
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(0f, height);
    }

    private static void UpgradeSplashPanel(Transform panelTf, string bgAssetPath, string kicker, string headline, string body, string buttonLabel)
    {
        if (panelTf == null) return;
        var bgImg = panelTf.GetComponent<UnityEngine.UI.Image>();
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(bgAssetPath);
        if (bgImg != null && sp != null)
        {
            bgImg.sprite = sp;
            bgImg.color = Color.white;
        }

        // Reposition existing headline TMP text cleanly inside the bottom Story Band (instead of y=+469 near top edge)
        var titleTf = panelTf.Find("Text (TMP)");
        if (titleTf != null)
        {
            var tRt = titleTf.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.06f, 0.065f);
            tRt.anchorMax = new Vector2(0.69f, 0.25f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            var tmp = titleTf.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                tmp.text = $"<size=14><color=#D9B46E><b>{kicker}</b></color></size>\n<size=28><color=#F2EAD7><b>{headline}</b></color></size>\n<size=15><color=#C4BAA4>{body}</color></size>";
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.raycastTarget = false;
            }
        }

        // Restyle existing Button cleanly in right side of Story Band (preserving existing onClick listener!)
        var btnTf = panelTf.Find("Button");
        if (btnTf != null)
        {
            var bRt = btnTf.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.73f, 0.095f);
            bRt.anchorMax = new Vector2(0.935f, 0.22f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
            var bImg = btnTf.GetComponent<UnityEngine.UI.Image>();
            if (bImg != null)
            {
                bImg.sprite = null;
                bImg.color = UIThemePalette.BrushedGold;
            }
            var lbl = btnTf.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                lbl.text = buttonLabel;
                lbl.fontSize = 19;
                lbl.fontStyle = FontStyles.Bold;
                lbl.color = UIThemePalette.InkDark;
                lbl.raycastTarget = false;
            }
        }
    }
}
