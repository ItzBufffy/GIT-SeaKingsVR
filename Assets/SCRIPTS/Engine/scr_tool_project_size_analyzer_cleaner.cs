using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class scr_tool_project_size_analyzer_cleaner : EditorWindow
{
    private class AssetEntry
    {
        public string assetPath;
        public long sizeBytes;
        public string extension;
        public bool isUsed;
        public bool selectedForDelete;
    }

    private Vector2 scrollPos;
    private string summaryReport = "Натисніть 'Проаналізувати розмір проєкту', щоб знайти важкі та невикористані файли в Assets.";
    private List<AssetEntry> heavyAssets = new List<AssetEntry>();
    private List<AssetEntry> unusedHeavyAssets = new List<AssetEntry>();
    private bool checkAllScenesInBuild = true;
    private float minUnusedSizeMB = 0.5f;
    private int tabIndex = 0;

    [MenuItem("Tools/Project Size & Assets Cleaner")]
    public static void OpenWindow()
    {
        var w = GetWindow<scr_tool_project_size_analyzer_cleaner>("Assets Size Cleaner");
        w.minSize = new Vector2(680, 460);
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Аналіз розміру проєкту та очищення Assets", EditorStyles.boldLabel);

        checkAllScenesInBuild = EditorGUILayout.ToggleLeft("Враховувати залежності всіх сцен із Build Settings (інакше — лише відкрита сцена)", checkAllScenesInBuild);
        minUnusedSizeMB = EditorGUILayout.Slider("Поріг для невикористаних файлів (МБ):", minUnusedSizeMB, 0.05f, 50f);

        EditorGUILayout.Space(6);
        if (GUILayout.Button("Проаналізувати розмір проєкту та Assets", GUILayout.Height(32)))
        {
            RunAnalysis();
        }

        EditorGUILayout.Space(6);
        tabIndex = GUILayout.Toolbar(tabIndex, new[]
        {
            "1. Загальна сводка папок",
            $"2. ТОП важких файлів ({heavyAssets.Count})",
            $"3. Невикористані важкі файли ({unusedHeavyAssets.Count})"
        });

        EditorGUILayout.Space(6);
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.ExpandHeight(true));

        if (tabIndex == 0)
        {
            EditorGUILayout.TextArea(summaryReport, GUILayout.ExpandHeight(true));
        }
        else if (tabIndex == 1)
        {
            DrawAssetList(heavyAssets, allowDelete: false);
        }
        else if (tabIndex == 2)
        {
            DrawUnusedActions();
            DrawAssetList(unusedHeavyAssets, allowDelete: true);
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawUnusedActions()
    {
        if (unusedHeavyAssets.Count == 0)
        {
            EditorGUILayout.HelpBox("Невикористаних файлів понад вказаний поріг не знайдено або аналіз ще не запускався.", MessageType.Info);
            return;
        }

        long selectedBytes = unusedHeavyAssets.Where(a => a.selectedForDelete).Sum(a => a.sizeBytes);
        int selectedCount = unusedHeavyAssets.Count(a => a.selectedForDelete);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Виділити всі", GUILayout.Width(110)))
        {
            foreach (var a in unusedHeavyAssets) a.selectedForDelete = true;
        }
        if (GUILayout.Button("Зняти виділення", GUILayout.Width(120)))
        {
            foreach (var a in unusedHeavyAssets) a.selectedForDelete = false;
        }

        GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
        using (new EditorGUI.DisabledScope(selectedCount == 0))
        {
            if (GUILayout.Button($"Перемістити в кошик ({selectedCount} шт. / {FormatBytes(selectedBytes)})"))
            {
                if (EditorUtility.DisplayDialog(
                    "Видалення невикористаних ассетів",
                    $"Перемістити {selectedCount} файлів ({FormatBytes(selectedBytes)}) у системний кошик?\n\nУвага: файли, що завантажуються лише динамічно через Resources.Load або Addressables за рядком, можуть не потрапити у статичні залежності сцен.",
                    "Так, в кошик",
                    "Скасувати"))
                {
                    DeleteSelectedUnused();
                }
            }
        }
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(4);
    }

    private void DrawAssetList(List<AssetEntry> list, bool allowDelete)
    {
        for (int i = 0; i < list.Count; i++)
        {
            var entry = list[i];
            EditorGUILayout.BeginHorizontal("box");

            if (allowDelete)
            {
                entry.selectedForDelete = EditorGUILayout.Toggle(entry.selectedForDelete, GUILayout.Width(18));
            }

            EditorGUILayout.LabelField(FormatBytes(entry.sizeBytes), EditorStyles.boldLabel, GUILayout.Width(85));
            EditorGUILayout.LabelField(entry.assetPath);

            if (GUILayout.Button("Ping", GUILayout.Width(45)))
            {
                var obj = AssetDatabase.LoadMainAssetAtPath(entry.assetPath);
                if (obj != null)
                {
                    EditorGUIUtility.PingObject(obj);
                    Selection.activeObject = obj;
                }
            }

            EditorGUILayout.EndHorizontal();
        }
    }

    private void RunAnalysis()
    {
        heavyAssets.Clear();
        unusedHeavyAssets.Clear();

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        var sb = new StringBuilder();
        sb.AppendLine("=== РОЗМІР ПАПОК ПРОЄКТУ ===");

        long totalProjectBytes = 0;
        foreach (var dir in Directory.GetDirectories(projectRoot))
        {
            string dirName = Path.GetFileName(dir);
            long dirSize = GetDirectorySize(dir);
            totalProjectBytes += dirSize;
            sb.AppendLine($"* {dirName,-22} : {FormatBytes(dirSize)}");
        }
        sb.AppendLine($"РАЗОМ ПРОЄКТ НА ДИСКУ   : {FormatBytes(totalProjectBytes)}");
        sb.AppendLine();

        // Підпапки всередині Assets
        sb.AppendLine("=== ПІДПАПКИ В ASSETS ===");
        long assetsRootFilesSize = Directory.GetFiles(Application.dataPath)
            .Where(f => !f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
            .Sum(f => new FileInfo(f).Length);
        sb.AppendLine($"* [Кореневі файли Assets] : {FormatBytes(assetsRootFilesSize)}");

        var subDirs = Directory.GetDirectories(Application.dataPath)
            .Select(d => new { Name = Path.GetFileName(d), Size = GetDirectorySize(d) })
            .OrderByDescending(x => x.Size)
            .ToList();

        foreach (var d in subDirs)
        {
            sb.AppendLine($"* Assets/{d.Name,-28} : {FormatBytes(d.Size)}");
        }
        sb.AppendLine();

        // Збір залежностей сцен
        HashSet<string> usedPaths = CollectUsedAssetPaths();

        // Усі файли в Assets (крім .meta і .cs/.asmdef)
        string[] allAssetPaths = AssetDatabase.GetAllAssetPaths()
            .Where(p => p.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) && !AssetDatabase.IsValidFolder(p))
            .ToArray();

        var allEntries = new List<AssetEntry>();
        foreach (string assetPath in allAssetPaths)
        {
            string fullPath = Path.Combine(projectRoot, assetPath);
            if (!File.Exists(fullPath)) continue;

            long size = new FileInfo(fullPath).Length;
            string ext = Path.GetExtension(assetPath).ToLowerInvariant();
            bool isScript = ext == ".cs" || ext == ".asmdef" || ext == ".asmref" || ext == ".dll";
            bool isInResources = assetPath.IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase) >= 0;
            bool used = isScript || isInResources || usedPaths.Contains(assetPath);

            allEntries.Add(new AssetEntry
            {
                assetPath = assetPath,
                sizeBytes = size,
                extension = ext,
                isUsed = used,
                selectedForDelete = !used
            });
        }

        heavyAssets = allEntries
            .OrderByDescending(e => e.sizeBytes)
            .Take(60)
            .ToList();

        long minBytes = (long)(minUnusedSizeMB * 1024f * 1024f);
        unusedHeavyAssets = allEntries
            .Where(e => !e.isUsed && e.sizeBytes >= minBytes)
            .OrderByDescending(e => e.sizeBytes)
            .ToList();

        long totalUnusedBytes = allEntries.Where(e => !e.isUsed).Sum(e => e.sizeBytes);
        sb.AppendLine("=== ПІДСУМОК ПО ASSETS ===");
        sb.AppendLine($"* Всього файлів в Assets: {allEntries.Count}");
        sb.AppendLine($"* Потенційно невикористаних файлів (сумарно): {FormatBytes(totalUnusedBytes)}");
        sb.AppendLine($"* Знайдено невикористаних файлів >= {minUnusedSizeMB:0.##} МБ: {unusedHeavyAssets.Count} шт. ({FormatBytes(unusedHeavyAssets.Sum(x => x.sizeBytes))})");

        summaryReport = sb.ToString();
        EditorGUIUtility.systemCopyBuffer = summaryReport;
    }

    private HashSet<string> CollectUsedAssetPaths()
    {
        var roots = new List<string>();

        if (checkAllScenesInBuild)
        {
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled && !string.IsNullOrEmpty(s.path) && File.Exists(s.path))
                {
                    roots.Add(s.path);
                }
            }
        }

        string activeScenePath = SceneManager.GetActiveScene().path;
        if (!string.IsNullOrEmpty(activeScenePath) && !roots.Contains(activeScenePath))
        {
            roots.Add(activeScenePath);
        }

        string[] deps = AssetDatabase.GetDependencies(roots.ToArray(), true);
        return new HashSet<string>(deps, StringComparer.OrdinalIgnoreCase);
    }

    private void DeleteSelectedUnused()
    {
        var toDelete = unusedHeavyAssets.Where(a => a.selectedForDelete).Select(a => a.assetPath).ToList();
        if (toDelete.Count == 0) return;

        var failed = new List<string>();
        AssetDatabase.MoveAssetsToTrash(toDelete.ToArray(), failed);
        AssetDatabase.Refresh();
        RunAnalysis();
    }

    private long GetDirectorySize(string path)
    {
        long size = 0;
        try
        {
            foreach (var file in Directory.GetFiles(path))
            {
                size += new FileInfo(file).Length;
            }
            foreach (var dir in Directory.GetDirectories(path))
            {
                size += GetDirectorySize(dir);
            }
        }
        catch { }
        return size;
    }

    private string FormatBytes(long bytes)
    {
        if (bytes >= 1024L * 1024L * 1024L)
            return $"{bytes / (1024.0 * 1024.0 * 1024.0):0.00} ГБ";
        if (bytes >= 1024L * 1024L)
            return $"{bytes / (1024.0 * 1024.0):0.00} МБ";
        if (bytes >= 1024L)
            return $"{bytes / 1024.0:0.0} КБ";
        return $"{bytes} Б";
    }
}