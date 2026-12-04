using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

public class PlaceholderTextAuditTests
{
    private static readonly string[] Forbidden = { "New Text", "Button", "XX", "XXX", "Text (TMP)", "Placeholder" };
    private static readonly Regex TextLineRx = new Regex(@"^\s*m_text:\s*(.+?)\s*$", RegexOptions.Multiline);

    [Test]
    public void AllBuildScenes_AndUIPrefabs_HaveZeroPlaceholderTexts()
    {
        var violations = new List<string>();

        string[] scenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/SelectNation.unity",
            "Assets/Scenes/Map01.unity"
        };

        foreach (string sPath in scenes)
        {
            Assert.IsTrue(File.Exists(sPath), $"Scene missing: {sPath}");
            string yaml = File.ReadAllText(sPath);
            foreach (Match m in TextLineRx.Matches(yaml))
            {
                string raw = m.Groups[1].Value.Trim().Trim('\'', '"');
                foreach (var bad in Forbidden)
                {
                    if (string.Equals(raw, bad, StringComparison.OrdinalIgnoreCase))
                        violations.Add($"{sPath} :: m_text='{raw}'");
                }
            }
        }

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI" });
        foreach (string g in prefabGuids)
        {
            string pPath = AssetDatabase.GUIDToAssetPath(g);
            var root = PrefabUtility.LoadPrefabContents(pPath);
            try
            {
                foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    string raw = (t.text ?? string.Empty).Trim();
                    foreach (var bad in Forbidden)
                    {
                        if (string.Equals(raw, bad, StringComparison.OrdinalIgnoreCase))
                            violations.Add($"{pPath} :: {t.gameObject.name}='{raw}'");
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        Assert.IsEmpty(violations, "Found placeholder UI texts:\n" + string.Join("\n", violations));
    }
}
