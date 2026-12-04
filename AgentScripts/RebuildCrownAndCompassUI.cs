using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class RebuildCrownAndCompassUI
{
    private const string ArtRoot = "Assets/Art/CrownAndCompass";

    private static readonly string[] ForbiddenPlaceholders =
    {
        "New Text", "Button", "XX", "XXX", "Text (TMP)", "Placeholder"
    };

    public static string RunAll()
    {
        int scrubbed = 0;
        scrubbed += UpdateMainMenuScene();
        scrubbed += UpdateSelectNationScene();
        scrubbed += UpdateMap01Scene();
        scrubbed += ScrubUIPrefabs();

        AssetDatabase.SaveAssets();
        return $"RebuildCrownAndCompassUI OK: scrubbed {scrubbed} placeholder texts across all 3 scenes & prefabs.";
    }

    private static Sprite LoadSprite(string rel)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/{rel}");
    }

    private static int UpdateMainMenuScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        var bgSp = LoadSprite("UI/Screens/Backgrounds/01_Main_Menu.png");
        var primaryBtnSp = LoadSprite("UI/Screens/Buttons/Menu_Primary.png");
        var secondaryBtnSp = LoadSprite("UI/Screens/Buttons/Menu_Secondary.png");

        // Disable old world-space Background SpriteRenderer ("New World" ship/banner)
        foreach (var sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sr.gameObject.SetActive(false);

        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            // Ensure full-screen 01_Main_Menu background sits at sibling 0
            Transform bgTr = canvas.transform.Find("CrownMainMenuBg");
            GameObject bgGo = bgTr != null ? bgTr.gameObject : new GameObject("CrownMainMenuBg");
            bgGo.transform.SetParent(canvas.transform, false);
            bgGo.transform.SetSiblingIndex(0);
            var bgRt = bgGo.GetComponent<RectTransform>();
            if (bgRt == null) bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgGo.GetComponent<Image>();
            if (bgImg == null) bgImg = bgGo.AddComponent<Image>();
            if (bgSp != null) bgImg.sprite = bgSp;
            bgImg.color = Color.white;

            // Hide decorative legacy LineImages
            foreach (var img in canvas.GetComponentsInChildren<Image>(true))
            {
                if (img.gameObject.name.StartsWith("LineImage"))
                    img.gameObject.SetActive(false);
            }

            // Style FramePanel & MenuPanel cleanly on the left dark-teal area of 01_Main_Menu.png
            var frameTr = canvas.transform.Find("FramePanel");
            if (frameTr != null)
            {
                var fRt = frameTr.GetComponent<RectTransform>();
                fRt.anchorMin = new Vector2(0.055f, 0.14f);
                fRt.anchorMax = new Vector2(0.34f, 0.56f);
                fRt.offsetMin = Vector2.zero;
                fRt.offsetMax = Vector2.zero;
                var fImg = frameTr.GetComponent<Image>();
                if (fImg != null) { fImg.sprite = null; fImg.color = new Color(0, 0, 0, 0); }

                var menuTr = frameTr.Find("MenuPanel");
                var exitTr = frameTr.Find("ExitButton");
                if (menuTr != null)
                {
                    if (exitTr != null) exitTr.SetParent(menuTr, false);

                    var mRt = menuTr.GetComponent<RectTransform>();
                    mRt.anchorMin = Vector2.zero;
                    mRt.anchorMax = Vector2.one;
                    mRt.offsetMin = Vector2.zero;
                    mRt.offsetMax = Vector2.zero;
                    var mImg = menuTr.GetComponent<Image>();
                    if (mImg != null) { mImg.sprite = null; mImg.color = new Color(0, 0, 0, 0); }

                    var vlg = menuTr.GetComponent<VerticalLayoutGroup>();
                    if (vlg == null) vlg = menuTr.gameObject.AddComponent<VerticalLayoutGroup>();
                    vlg.spacing = 14f;
                    vlg.padding = new RectOffset(0, 0, 8, 8);
                    vlg.childControlWidth = true;
                    vlg.childControlHeight = true;
                    vlg.childForceExpandWidth = true;
                    vlg.childForceExpandHeight = true;

                    foreach (var btn in menuTr.GetComponentsInChildren<Button>(true))
                    {
                        var img = btn.GetComponent<Image>();
                        var txt = btn.GetComponentInChildren<TMP_Text>(true);
                        bool isStart = btn.gameObject.name.Contains("NewGame") || btn.gameObject.name.Contains("Start");
                        if (img != null)
                        {
                            img.sprite = isStart ? primaryBtnSp : secondaryBtnSp;
                            img.color = Color.white;
                        }
                        if (txt != null)
                        {
                            txt.fontSize = 24;
                            txt.fontStyle = FontStyles.Bold;
                            txt.color = isStart ? UIThemePalette.InkDark : UIThemePalette.Parchment;
                            txt.alignment = TextAlignmentOptions.Center;
                        }
                    }
                }
            }

            // Position CROWN & COMPASS title cleanly in upper-left dark zone
            foreach (var txt in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                if (txt.GetComponentInParent<Button>() != null) continue;
                txt.text = "<color=#F2EAD7>CROWN</color>\n<color=#D9B46E>& COMPASS</color>\n<size=17><color=#C4BAA4>EXPLORATION & TRADE  /  1492</color></size>";
                txt.fontSize = 60;
                txt.fontStyle = FontStyles.Bold;
                txt.alignment = TextAlignmentOptions.TopLeft;
                var rt = txt.rectTransform;
                rt.anchorMin = new Vector2(0.055f, 0.58f);
                rt.anchorMax = new Vector2(0.45f, 0.88f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }

        int fixedCount = ScrubTextsInActiveScene("MainMenu");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return fixedCount;
    }

    private static int UpdateSelectNationScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SelectNation.unity", OpenSceneMode.Single);
        var sel = UnityEngine.Object.FindAnyObjectByType<SelectNation>();

        var euSprites = new[]
        {
            LoadSprite("Factions/European/England_Viceroy.png"),
            LoadSprite("Factions/European/France_Viceroy.png"),
            LoadSprite("Factions/European/Spain_Viceroy.png"),
            LoadSprite("Factions/European/Netherlands_Viceroy.png"),
            LoadSprite("Factions/European/Portugal_Viceroy.png"),
        };

        if (sel != null)
        {
            var so = new SerializedObject(sel);
            var arr = so.FindProperty("leaderSprites");
            if (arr != null)
            {
                arr.arraySize = euSprites.Length;
                for (int i = 0; i < euSprites.Length; i++)
                    if (euSprites[i] != null)
                        arr.GetArrayElementAtIndex(i).objectReferenceValue = euSprites[i];
            }

            // Default initial leader image to England Viceroy
            var leaderImgProp = so.FindProperty("leaderImage");
            if (leaderImgProp != null && leaderImgProp.objectReferenceValue is Image lImg && euSprites[0] != null)
            {
                lImg.sprite = euSprites[0];
                lImg.preserveAspect = true;
                EditorUtility.SetDirty(lImg);
            }

            // Replace intro story splash backgrounds with Crown & Compass painted art
            var panelsProp = so.FindProperty("panels");
            var splashSprites = new[]
            {
                LoadSprite("UI/Screens/Backgrounds/02_Royal_Commission.png"),
                LoadSprite("UI/Screens/Backgrounds/03_Departure.png"),
                LoadSprite("UI/Dialogs/02_Departure_Splash/Background.png"),
            };
            if (panelsProp != null)
            {
                for (int i = 0; i < panelsProp.arraySize && i < splashSprites.Length; i++)
                {
                    if (panelsProp.GetArrayElementAtIndex(i).objectReferenceValue is GameObject panelGo && splashSprites[i] != null)
                    {
                        var img = panelGo.GetComponent<Image>();
                        if (img != null)
                        {
                            img.sprite = splashSprites[i];
                            img.color = Color.white;
                            EditorUtility.SetDirty(img);
                        }
                    }
                }
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(sel);
        }

        // Restyle SelectNation gray containers, 5 NationCard leader icons, and 3 intro splash child Images
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        var splashChildSprites = new Dictionary<string, Sprite>
        {
            { "KingsCommandPanel",   LoadSprite("UI/Screens/Backgrounds/02_Royal_Commission.png") },
            { "PrepareToLeavePanel", LoadSprite("UI/Screens/Backgrounds/03_Departure.png") },
            { "LeftThePortPanel",    LoadSprite("UI/Dialogs/02_Departure_Splash/Background.png") },
        };
        var cardLeaderMap = new Dictionary<string, Sprite>
        {
            { "NationCard",     euSprites[0] },
            { "NationCard (1)", euSprites[1] },
            { "NationCard (2)", euSprites[2] },
            { "NationCard (3)", euSprites[3] },
            { "NationCard (4)", euSprites[4] },
        };

        if (canvas != null)
        {
            foreach (var img in canvas.GetComponentsInChildren<Image>(true))
            {
                string n = img.gameObject.name;
                string parentName = img.transform.parent != null ? img.transform.parent.name : string.Empty;

                if (n == "LeaderPanel" || n == "Scroll View" || n == "NationAttributesPanel")
                {
                    img.sprite = null;
                    img.color = UIThemePalette.DeepTeal;
                    EditorUtility.SetDirty(img);
                }
                else if (n == "LeaderImage" && cardLeaderMap.TryGetValue(parentName, out var cardSp) && cardSp != null)
                {
                    img.sprite = cardSp;
                    img.preserveAspect = true;
                    EditorUtility.SetDirty(img);
                }
                else if (n == "Image" && splashChildSprites.TryGetValue(parentName, out var splSp) && splSp != null)
                {
                    img.sprite = splSp;
                    img.color = Color.white;
                    EditorUtility.SetDirty(img);
                }
            }
        }

        int fixedCount = ScrubTextsInActiveScene("SelectNation");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return fixedCount;
    }

    private static int UpdateMap01Scene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Map01.unity", OpenSceneMode.Single);
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();

        // 1. EuropePanel & TownPanel visual restyle
        var europeBg = LoadSprite("UI/Dialogs/01_European_Port/Background.png");
        var discoveryBg = LoadSprite("UI/Screens/Backgrounds/04_Discovery.png");
        var landingBg = LoadSprite("UI/Screens/Backgrounds/05_First_Landing.png");

        var dialogMap = new Dictionary<string, (string bg, string ch)>
        {
            { "NavalDialog",     ("UI/Dialogs/04_Naval/Background.png",    "UI/Dialogs/04_Naval/Character.png") },
            { "ArmyDialog",      ("UI/Dialogs/07_Military/Background.png", "UI/Dialogs/07_Military/Character.png") },
            { "ScoutDialog",     ("UI/Dialogs/03_Scout/Background.png",    "UI/Dialogs/03_Scout/Character.png") },
            { "KingDialog",      ("UI/Dialogs/05_King/Background.png",     "UI/Dialogs/05_King/Character.png") },
            { "ColonyDialog",    ("UI/Dialogs/06_Colony/Background.png",   "UI/Dialogs/06_Colony/Character.png") },
            { "TradeDialog",     ("UI/Dialogs/09_Trade/Background.png",    "UI/Dialogs/09_Trade/Character.png") },
            { "ReligiousDialog", ("UI/Dialogs/08_Religion/Background.png", "UI/Dialogs/08_Religion/Character.png") },
        };

        if (canvas != null)
        {
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;

                if (n == "EuropePanel" && europeBg != null)
                {
                    var img = t.GetComponent<Image>();
                    if (img != null) { img.sprite = europeBg; img.color = Color.white; }
                    RestyleLegacyGrayContainers(t);
                }
                else if (n == "TownPanel")
                {
                    var img = t.GetComponent<Image>();
                    if (img != null) { img.sprite = null; img.color = UIThemePalette.DeepTeal; }
                    RestyleLegacyGrayContainers(t);
                }
                else if (n == "NewLandPanel" && discoveryBg != null)
                {
                    var img = t.GetComponent<Image>();
                    if (img != null) { img.sprite = discoveryBg; img.color = Color.white; }
                }
                else if (n == "LandFirstTimePanel" && landingBg != null)
                {
                    var img = t.GetComponent<Image>();
                    if (img != null) { img.sprite = landingBg; img.color = Color.white; }
                }
                else if (dialogMap.TryGetValue(n, out var pair))
                {
                    var bgSp = LoadSprite(pair.bg);
                    var chSp = LoadSprite(pair.ch);
                    var bgImg = t.GetComponent<Image>();
                    if (bgImg != null && bgSp != null)
                    {
                        bgImg.sprite = bgSp;
                        bgImg.color = Color.white;
                    }
                    var dlg = t.GetComponent<Dialog>();
                    if (dlg != null && chSp != null)
                    {
                        var so = new SerializedObject(dlg);
                        var charProp = so.FindProperty("charImage");
                        if (charProp != null && charProp.objectReferenceValue is Image cImg)
                        {
                            cImg.sprite = chSp;
                            cImg.preserveAspect = true;
                            EditorUtility.SetDirty(cImg);
                        }
                    }
                }
            }

            // 2. Mount Crown & Compass HUD & Splash controllers directly on Canvas if not present
            EnsureChildComponent<CrownCompassHUDController>(canvas.transform, "CrownCompassHUD");
            var splash = EnsureChildComponent<MilestoneSplashController>(canvas.transform, "MilestoneSplashController");
            if (splash != null)
            {
                var so = new SerializedObject(splash);
                var cSp = LoadSprite("UI/Screens/Backgrounds/06_First_Colony.png");
                var sSp = LoadSprite("UI/Screens/Backgrounds/07_First_Sale.png");
                if (cSp != null) so.FindProperty("firstColonyBg").objectReferenceValue = cSp;
                if (sSp != null) so.FindProperty("firstSaleBg").objectReferenceValue = sSp;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(splash);
            }
        }

        // 3. Ensure AudioManager exists in Map01
        if (UnityEngine.Object.FindAnyObjectByType<AudioManager>() == null)
        {
            var audioGo = new GameObject("AudioManager");
            audioGo.AddComponent<AudioManager>();
        }

        int fixedCount = ScrubTextsInActiveScene("Map01");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return fixedCount;
    }

    private static void RestyleLegacyGrayContainers(Transform root)
    {
        foreach (var img in root.GetComponentsInChildren<Image>(true))
        {
            if (img.transform == root) continue;
            // Never paint opaque boxes over TerrainSlot drop/yield overlays
            if (img.GetComponentInParent<TerrainSlot>() != null)
            {
                if (img.sprite == null && img.gameObject.name.IndexOf("Terrain", StringComparison.OrdinalIgnoreCase) < 0
                    && img.gameObject.name.IndexOf("Forest", StringComparison.OrdinalIgnoreCase) < 0
                    && img.gameObject.name.IndexOf("Town", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    img.color = new Color(0f, 0f, 0f, 0f);
                    var o = img.GetComponent<Outline>();
                    if (o != null) UnityEngine.Object.DestroyImmediate(o);
                    EditorUtility.SetDirty(img);
                }
                continue;
            }
            string spName = img.sprite != null ? img.sprite.name : string.Empty;
            bool isDefaultUnitySprite = string.IsNullOrEmpty(spName) || spName == "Background" || spName == "UISprite";
            if (!isDefaultUnitySprite) continue;

            if (img.GetComponent<Button>() != null)
            {
                img.sprite = null;
                img.color = UIThemePalette.PanelCard;
                var outl = img.GetComponent<Outline>();
                if (outl == null) outl = img.gameObject.AddComponent<Outline>();
                outl.effectColor = UIThemePalette.BrushedGold;
                foreach (var t in img.GetComponentsInChildren<TMP_Text>(true))
                    t.color = UIThemePalette.Parchment;
            }
            else if (img.GetComponent<StockSlot>() != null || img.GetComponent<CargoSlot>() != null)
            {
                img.sprite = null;
                img.color = new Color32(16, 38, 48, 235);
                var outl = img.GetComponent<Outline>();
                if (outl == null) outl = img.gameObject.AddComponent<Outline>();
                outl.effectColor = UIThemePalette.WarmGoldDark;
            }
            else if (img.color.r > 0.55f && img.color.g > 0.55f && img.color.b > 0.55f)
            {
                img.sprite = null;
                img.color = new Color32(11, 31, 40, 212);
                var outl = img.GetComponent<Outline>();
                if (outl == null) outl = img.gameObject.AddComponent<Outline>();
                outl.effectColor = UIThemePalette.WarmGoldDark;
            }
            EditorUtility.SetDirty(img);
        }
    }

    private static T EnsureChildComponent<T>(Transform parent, string name) where T : Component
    {
        var existing = UnityEngine.Object.FindAnyObjectByType<T>();
        if (existing != null) return existing;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<T>();
    }

    private static int ScrubTextsInActiveScene(string sceneName)
    {
        int count = 0;
        var allTexts = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var txt in allTexts)
        {
            if (txt == null) continue;
            string raw = (txt.text ?? string.Empty).Trim();
            if (!IsForbiddenPlaceholder(raw)) continue;

            string replacement = InferMeaningfulText(txt);
            txt.text = replacement;
            EditorUtility.SetDirty(txt);
            count++;
        }
        return count;
    }

    private static int ScrubUIPrefabs()
    {
        int count = 0;
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            bool dirty = false;
            try
            {
                foreach (var txt in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    string raw = (txt.text ?? string.Empty).Trim();
                    if (!IsForbiddenPlaceholder(raw)) continue;
                    txt.text = InferMeaningfulText(txt);
                    dirty = true;
                    count++;
                }
                if (dirty) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        return count;
    }

    private static bool IsForbiddenPlaceholder(string s)
    {
        foreach (var bad in ForbiddenPlaceholders)
            if (string.Equals(s, bad, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    private static string InferMeaningfulText(TMP_Text txt)
    {
        string objName = txt.gameObject.name;
        string parentName = txt.transform.parent != null ? txt.transform.parent.name : string.Empty;
        string combined = (parentName + " " + objName).ToLowerInvariant();

        if (combined.Contains("yes")) return "Confirm";
        if (combined.Contains("no")) return "Cancel";
        if (combined.Contains("ok") || combined.Contains("close") || combined.Contains("exit")) return "Continue";
        if (combined.Contains("money") || combined.Contains("gold")) return "1000";
        if (combined.Contains("food") || combined.Contains("yield") || combined.Contains("stock") || combined.Contains("cargo") || combined.Contains("str")) return "0";
        if (combined.Contains("turn")) return "1 Turn";
        if (combined.Contains("noti") || combined.Contains("label") || combined.Contains("info") || combined.Contains("name")) return string.Empty;
        if (txt.GetComponentInParent<Button>() != null)
        {
            string clean = parentName.Replace("Button", "").Replace("Btn", "").Trim();
            return string.IsNullOrEmpty(clean) ? "Select" : clean;
        }
        return string.Empty;
    }
}
