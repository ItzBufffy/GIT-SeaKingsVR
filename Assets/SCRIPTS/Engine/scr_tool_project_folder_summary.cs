using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public class scr_tool_project_folder_summary : EditorWindow
{
    private Vector2 scrollPos;
    private string lastReport = "Выделите папку в окне Project и нажмите кнопку генерации сводки.";
    private string lastSavedPath = "";
    private bool includeMetaFiles = false;
    private bool includeFileSizes = true;
    private bool copyToClipboard = true;
    private bool saveToFile = true;

    [MenuItem("Tools/Folder Structure Summary")]
    public static void OpenWindow()
    {
        var window = GetWindow<scr_tool_project_folder_summary>("Folder Summary");
        window.minSize = new Vector2(460, 340);
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Анализатор структуры папки (Project)", EditorStyles.boldLabel);

        includeMetaFiles = EditorGUILayout.ToggleLeft("Включать .meta файлы", includeMetaFiles);
        includeFileSizes = EditorGUILayout.ToggleLeft("Показывать размер файлов", includeFileSizes);
        copyToClipboard = EditorGUILayout.ToggleLeft("Копировать сводку в буфер обміну", copyToClipboard);
        saveToFile = EditorGUILayout.ToggleLeft("Сохранять отчёт в .txt (Assets/TempReports)", saveToFile);

        EditorGUILayout.Space(6);

        string selectedFolderAssetPath = GetSelectedFolderPath();
        bool isValidFolder = !string.IsNullOrEmpty(selectedFolderAssetPath);

        using (new EditorGUI.DisabledScope(!isValidFolder))
        {
            string buttonLabel = isValidFolder
                ? $"Сделать сводку для: {selectedFolderAssetPath}"
                : "Выделите папку в окне Project";

            if (GUILayout.Button(buttonLabel, GUILayout.Height(32)))
            {
                lastReport = BuildReport(selectedFolderAssetPath);

                if (copyToClipboard)
                {
                    EditorGUIUtility.systemCopyBuffer = lastReport;
                }

                if (saveToFile)
                {
                    string folderName = Path.GetFileName(selectedFolderAssetPath);
                    lastSavedPath = SaveReportToFile(folderName, lastReport);
                }
            }
        }

        if (!string.IsNullOrEmpty(lastSavedPath))
        {
            EditorGUILayout.HelpBox($"Сохранено: {lastSavedPath}", MessageType.Info);
        }

        EditorGUILayout.Space(6);
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.ExpandHeight(true));
        EditorGUILayout.TextArea(lastReport, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    private string GetSelectedFolderPath()
    {
        if (Selection.activeObject == null)
            return null;

        string assetPath = AssetDatabase.GetAssetPath(Selection.activeObject);
        if (string.IsNullOrEmpty(assetPath))
            return null;

        if (AssetDatabase.IsValidFolder(assetPath))
            return assetPath;

        return null;
    }

    private string BuildReport(string rootAssetPath)
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string fullRootPath = Path.Combine(projectRoot, rootAssetPath).Replace("\\", "/");

        var sb = new StringBuilder();
        var extensionCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int totalFolders = 0;
        int totalFiles = 0;
        long totalBytes = 0;

        CollectStats(fullRootPath, ref totalFolders, ref totalFiles, ref totalBytes, extensionCounts);

        sb.AppendLine($"=== FOLDER STRUCTURE SUMMARY: {rootAssetPath} ===");
        sb.AppendLine($"Date: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
        sb.AppendLine($"Total Subfolders: {totalFolders}");
        sb.AppendLine($"Total Files: {totalFiles}");
        if (includeFileSizes)
        {
            sb.AppendLine($"Total Size: {FormatBytes(totalBytes)}");
        }
        sb.AppendLine();

        sb.AppendLine("--- FILE TYPES BREAKDOWN ---");
        if (extensionCounts.Count == 0)
        {
            sb.AppendLine("* None");
        }
        else
        {
            foreach (var kvp in extensionCounts.OrderByDescending(k => k.Value).ThenBy(k => k.Key))
            {
                sb.AppendLine($"* {kvp.Key}: {kvp.Value}");
            }
        }
        sb.AppendLine();

        sb.AppendLine("--- DIRECTORY TREE ---");
        sb.AppendLine($"[{Path.GetFileName(rootAssetPath)}/]");
        AppendDirectoryNode(sb, fullRootPath, 1);

        return sb.ToString();
    }

    private void CollectStats(
        string currentDir,
        ref int totalFolders,
        ref int totalFiles,
        ref long totalBytes,
        Dictionary<string, int> extensionCounts)
    {
        string[] subDirs = Directory.GetDirectories(currentDir);
        totalFolders += subDirs.Length;

        string[] files = Directory.GetFiles(currentDir);
        foreach (string file in files)
        {
            string ext = Path.GetExtension(file);
            if (!includeMetaFiles && string.Equals(ext, ".meta", StringComparison.OrdinalIgnoreCase))
                continue;

            totalFiles++;
            var info = new FileInfo(file);
            totalBytes += info.Length;

            string extKey = string.IsNullOrEmpty(ext) ? "(no extension)" : ext.ToLowerInvariant();
            if (!extensionCounts.ContainsKey(extKey))
                extensionCounts[extKey] = 0;
            extensionCounts[extKey]++;
        }

        foreach (string subDir in subDirs)
        {
            CollectStats(subDir, ref totalFolders, ref totalFiles, ref totalBytes, extensionCounts);
        }
    }

    private void AppendDirectoryNode(StringBuilder sb, string currentDir, int depth)
    {
        string indent = new string(' ', depth * 2);

        string[] subDirs = Directory.GetDirectories(currentDir)
            .OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase)
            .ToArray();

        string[] files = Directory.GetFiles(currentDir)
            .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (string subDir in subDirs)
        {
            string dirName = Path.GetFileName(subDir);
            sb.AppendLine($"{indent}+ [{dirName}/]");
            AppendDirectoryNode(sb, subDir, depth + 1);
        }

        foreach (string file in files)
        {
            string ext = Path.GetExtension(file);
            if (!includeMetaFiles && string.Equals(ext, ".meta", StringComparison.OrdinalIgnoreCase))
                continue;

            string fileName = Path.GetFileName(file);
            if (includeFileSizes)
            {
                long size = new FileInfo(file).Length;
                sb.AppendLine($"{indent}- {fileName} ({FormatBytes(size)})");
            }
            else
            {
                sb.AppendLine($"{indent}- {fileName}");
            }
        }
    }

    private string SaveReportToFile(string folderName, string content)
    {
        string folder = "Assets/TempReports";
        if (!Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }

        string safeName = string.Join("_", folderName.Split(Path.GetInvalidFileNameChars()));
        string filePath = Path.Combine(folder, $"FolderSummary_{safeName}_{DateTime.Now:yyyyMMdd_HHmmss}.txt").Replace("\\", "/");
        File.WriteAllText(filePath, content, Encoding.UTF8);
        AssetDatabase.Refresh();
        return filePath;
    }

    private string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024f:0.##} KB";
        if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024f * 1024f):0.##} MB";
        return $"{bytes / (1024f * 1024f * 1024f):0.##} GB";
    }
}