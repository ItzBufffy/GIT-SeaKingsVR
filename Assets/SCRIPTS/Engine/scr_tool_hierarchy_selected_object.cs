using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public class scr_tool_hierarchy_selected_object : EditorWindow
{
    private Vector2 scrollPos;
    private string lastReport = "Виділіть об'єкт у Hierarchy і натисніть кнопку генерації сводки.";
    private string lastSavedPath = "";
    private bool includeInactive = true;
    private bool copyToClipboard = true;
    private bool saveToFile = true;

    [MenuItem("Tools/Hierarchy Summary Analyzer")]
    public static void OpenWindow()
    {
        var window = GetWindow<scr_tool_hierarchy_selected_object>("Hierarchy Summary");
        window.minSize = new Vector2(460, 320);
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Аналізатор об'єкта з Hierarchy", EditorStyles.boldLabel);

        includeInactive = EditorGUILayout.ToggleLeft("Враховувати неактивні об'єкти", includeInactive);
        copyToClipboard = EditorGUILayout.ToggleLeft("Копіювати сводку в буфер обміну", copyToClipboard);
        saveToFile = EditorGUILayout.ToggleLeft("Зберігати звіт у .txt файл (Assets/TempReports)", saveToFile);

        EditorGUILayout.Space(6);

        GameObject selected = Selection.activeGameObject;
        using (new EditorGUI.DisabledScope(selected == null))
        {
            if (GUILayout.Button(selected != null ? $"Зробити сводку для: {selected.name}" : "Нічого не виділено в Hierarchy", GUILayout.Height(32)))
            {
                lastReport = BuildReport(selected);

                if (copyToClipboard)
                {
                    EditorGUIUtility.systemCopyBuffer = lastReport;
                }

                if (saveToFile)
                {
                    lastSavedPath = SaveReportToFile(selected.name, lastReport);
                }
            }
        }

        if (!string.IsNullOrEmpty(lastSavedPath))
        {
            EditorGUILayout.HelpBox($"Збережено: {lastSavedPath}", MessageType.Info);
        }

        EditorGUILayout.Space(6);
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.ExpandHeight(true));
        EditorGUILayout.TextArea(lastReport, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    private string BuildReport(GameObject root)
    {
        var sb = new StringBuilder();
        var allTransforms = new List<Transform>();
        CollectTransforms(root.transform, allTransforms);

        var componentTypeCounts = new Dictionary<string, int>();
        var missingScriptsCount = 0;
        var totalVertices = 0;
        var totalTriangles = 0;
        var shaderUsage = new Dictionary<string, int>();
        var nonUniformScales = new List<string>();
        var emptySkinnedMeshes = new List<string>();

        foreach (var t in allTransforms)
        {
            Component[] comps = t.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
            {
                Component c = comps[i];
                if (c == null)
                {
                    missingScriptsCount++;
                    continue;
                }

                string typeName = c.GetType().Name;
                if (!componentTypeCounts.ContainsKey(typeName))
                    componentTypeCounts[typeName] = 0;
                componentTypeCounts[typeName]++;

                if (c is MeshFilter mf && mf.sharedMesh != null)
                {
                    totalVertices += mf.sharedMesh.vertexCount;
                    totalTriangles += mf.sharedMesh.triangles.Length / 3;
                }
                else if (c is SkinnedMeshRenderer smr)
                {
                    if (smr.sharedMesh != null)
                    {
                        totalVertices += smr.sharedMesh.vertexCount;
                        totalTriangles += smr.sharedMesh.triangles.Length / 3;
                    }

                    if (smr.bones == null || smr.bones.Length == 0)
                    {
                        emptySkinnedMeshes.Add(GetRelativePath(root.transform, t));
                    }

                    CountShaders(smr.sharedMaterials, shaderUsage);
                }

                if (c is Renderer r && !(c is SkinnedMeshRenderer))
                {
                    CountShaders(r.sharedMaterials, shaderUsage);
                }
            }

            Vector3 ls = t.localScale;
            if (!ApproximatelyEqual(ls.x, ls.y) || !ApproximatelyEqual(ls.y, ls.z) || !ApproximatelyEqual(ls.x, 1f))
            {
                nonUniformScales.Add($"{GetRelativePath(root.transform, t)} -> scale {FormatVec3(ls)}");
            }
        }

        sb.AppendLine($"=== HIERARCHY SUMMARY: {root.name} ===");
        sb.AppendLine($"Date: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
        sb.AppendLine($"Total GameObjects: {allTransforms.Count}");
        sb.AppendLine($"Root ActiveSelf / ActiveInHierarchy: {root.activeSelf} / {root.activeInHierarchy}");
        sb.AppendLine($"Root Tag / Layer: {root.tag} / {LayerMask.LayerToName(root.layer)} ({root.layer})");
        sb.AppendLine($"Root Pos / Rot / Scale: {FormatVec3(root.transform.localPosition)} / {FormatVec3(root.transform.localEulerAngles)} / {FormatVec3(root.transform.localScale)}");
        sb.AppendLine($"Missing Scripts: {missingScriptsCount}");
        sb.AppendLine($"Total Mesh Vertices / Triangles (approx): {totalVertices} / {totalTriangles}");
        sb.AppendLine();

        sb.AppendLine("--- COMPONENT COUNTS ---");
        foreach (var kvp in componentTypeCounts)
        {
            sb.AppendLine($"* {kvp.Key}: {kvp.Value}");
        }
        sb.AppendLine();

        sb.AppendLine("--- SHADERS USED ---");
        if (shaderUsage.Count == 0)
        {
            sb.AppendLine("* None");
        }
        else
        {
            foreach (var kvp in shaderUsage)
            {
                sb.AppendLine($"* {kvp.Key}: {kvp.Value} material slot(s)");
            }
        }
        sb.AppendLine();

        sb.AppendLine("--- QUICK ANOMALY CHECKS ---");
        sb.AppendLine($"* Non-(1,1,1) or non-uniform local scales: {nonUniformScales.Count}");
        foreach (var item in nonUniformScales)
            sb.AppendLine($"    - {item}");

        sb.AppendLine($"* SkinnedMeshRenderer with 0 bones: {emptySkinnedMeshes.Count}");
        foreach (var item in emptySkinnedMeshes)
            sb.AppendLine($"    - {item}");
        sb.AppendLine();

        sb.AppendLine("--- FULL HIERARCHY & COMPONENTS ---");
        AppendHierarchyNode(sb, root.transform, root.transform, 0);

        return sb.ToString();
    }

    private void CollectTransforms(Transform current, List<Transform> result)
    {
        if (!includeInactive && !current.gameObject.activeSelf)
            return;

        result.Add(current);
        for (int i = 0; i < current.childCount; i++)
        {
            CollectTransforms(current.GetChild(i), result);
        }
    }

    private void AppendHierarchyNode(StringBuilder sb, Transform root, Transform current, int depth)
    {
        if (!includeInactive && !current.gameObject.activeSelf)
            return;

        string indent = new string(' ', depth * 2);
        string activeFlag = current.gameObject.activeSelf ? "" : " [INACTIVE]";
        string layerName = LayerMask.LayerToName(current.gameObject.layer);

        sb.AppendLine($"{indent}- {current.name}{activeFlag} (Tag: {current.tag}, Layer: {layerName}, Pos: {FormatVec3(current.localPosition)}, Rot: {FormatVec3(current.localEulerAngles)}, Scale: {FormatVec3(current.localScale)})");

        Component[] comps = current.GetComponents<Component>();
        foreach (var c in comps)
        {
            if (c is Transform) continue;

            string compIndent = indent + "    ";
            if (c == null)
            {
                sb.AppendLine($"{compIndent}[MISSING SCRIPT]");
                continue;
            }

            if (c is Behaviour b)
            {
                sb.AppendLine($"{compIndent}* {c.GetType().Name} (enabled: {b.enabled})");
            }
            else if (c is Collider col)
            {
                sb.AppendLine($"{compIndent}* {c.GetType().Name} (isTrigger: {col.isTrigger})");
            }
            else if (c is Rigidbody rb)
            {
                sb.AppendLine($"{compIndent}* {c.GetType().Name} (isKinematic: {rb.isKinematic}, useGravity: {rb.useGravity})");
            }
            else if (c is Animator anim)
            {
                string ctrlName = anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "None";
                string avatarName = anim.avatar != null ? anim.avatar.name : "None";
                sb.AppendLine($"{compIndent}* Animator (Controller: {ctrlName}, Avatar: {avatarName})");
            }
            else if (c is MeshFilter mf)
            {
                string meshName = mf.sharedMesh != null ? $"{mf.sharedMesh.name} (verts: {mf.sharedMesh.vertexCount})" : "None";
                sb.AppendLine($"{compIndent}* MeshFilter ({meshName})");
            }
            else if (c is SkinnedMeshRenderer smr)
            {
                string meshName = smr.sharedMesh != null ? $"{smr.sharedMesh.name} (verts: {smr.sharedMesh.vertexCount})" : "None";
                int boneCount = smr.bones != null ? smr.bones.Length : 0;
                string rootBone = smr.rootBone != null ? smr.rootBone.name : "None";
                sb.AppendLine($"{compIndent}* SkinnedMeshRenderer ({meshName}, bones: {boneCount}, rootBone: {rootBone})");
            }
            else if (c is Renderer r)
            {
                var matNames = new List<string>();
                if (r.sharedMaterials != null)
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        matNames.Add(m != null ? $"{m.name} [{m.shader.name}]" : "None");
                    }
                }
                sb.AppendLine($"{compIndent}* {c.GetType().Name} (Mats: {string.Join(", ", matNames)})");
            }
            else
            {
                sb.AppendLine($"{compIndent}* {c.GetType().Name}");
            }
        }

        for (int i = 0; i < current.childCount; i++)
        {
            AppendHierarchyNode(sb, root, current.GetChild(i), depth + 1);
        }
    }

    private void CountShaders(Material[] materials, Dictionary<string, int> shaderUsage)
    {
        if (materials == null) return;
        foreach (var mat in materials)
        {
            string shaderName = (mat != null && mat.shader != null) ? mat.shader.name : "Missing Material / Shader";
            if (!shaderUsage.ContainsKey(shaderName))
                shaderUsage[shaderName] = 0;
            shaderUsage[shaderName]++;
        }
    }

    private string GetRelativePath(Transform root, Transform target)
    {
        if (root == target) return target.name;
        var stack = new Stack<string>();
        Transform curr = target;
        while (curr != null && curr != root)
        {
            stack.Push(curr.name);
            curr = curr.parent;
        }
        return root.name + "/" + string.Join("/", stack);
    }

    private string SaveReportToFile(string objectName, string content)
    {
        string folder = "Assets/TempReports";
        if (!Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }

        string safeName = string.Join("_", objectName.Split(Path.GetInvalidFileNameChars()));
        string filePath = Path.Combine(folder, $"Summary_{safeName}_{DateTime.Now:yyyyMMdd_HHmmss}.txt").Replace("\\", "/");
        File.WriteAllText(filePath, content, Encoding.UTF8);
        AssetDatabase.Refresh();
        return filePath;
    }

    private bool ApproximatelyEqual(float a, float b) => Mathf.Abs(a - b) < 0.0001f;

    private string FormatVec3(Vector3 v) => $"({v.x:0.##}, {v.y:0.##}, {v.z:0.##})";
}