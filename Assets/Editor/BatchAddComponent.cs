using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 批量挂载组件工具。
/// 给所有挂有【源类型】组件的物体，追加一个【目标类型】组件。
/// 目标类型已存在时跳过。
/// 
/// 菜单：Tools/批量挂载组件
/// 
/// ★ 使用前请先提交 git，工具会直接改文件。
/// </summary>
public class BatchAddComponent : EditorWindow
{
    private string sourceTypeName = "TMP_Text";
    private string targetTypeName = "LocalizedText";

    private bool processScenes = true;
    private bool processPrefabs = true;
    private bool clearTMPText = true;

    [MenuItem("Tools/批量挂载组件")]
    static void Open()
    {
        var w = GetWindow<BatchAddComponent>("批量挂载组件");
        w.minSize = new Vector2(460, 260);
    }

    void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "给所有挂有【源类型】组件的物体，追加一个【目标类型】组件。\n" +
            "目标类型已存在时跳过。\n\n" +
            "★ 使用前先提交 git。",
            MessageType.Info
        );

        GUILayout.Space(6);

        sourceTypeName = EditorGUILayout.TextField("源类型", sourceTypeName);
        targetTypeName = EditorGUILayout.TextField("目标类型", targetTypeName);

        GUILayout.Space(6);

        processScenes = EditorGUILayout.Toggle("处理所有场景", processScenes);
        processPrefabs = EditorGUILayout.Toggle("处理所有预制体", processPrefabs);

        GUILayout.Space(6);

        clearTMPText = EditorGUILayout.Toggle("清空 TMP 文字（仅源类型是 TMP_Text 时生效）", clearTMPText);

        GUILayout.Space(10);

        if (GUILayout.Button("执行", GUILayout.Height(40)))
        {
            if (EditorUtility.DisplayDialog(
                "确认",
                "开始批量挂载？建议先提交 git。\n继续？",
                "执行", "取消"))
            {
                Execute();
            }
        }
    }

    void Execute()
    {
        Type sourceType = FindType(sourceTypeName);
        Type targetType = FindType(targetTypeName);

        if (sourceType == null)
        {
            EditorUtility.DisplayDialog("错误", $"找不到类型 '{sourceTypeName}'", "OK");
            return;
        }

        if (targetType == null)
        {
            EditorUtility.DisplayDialog("错误", $"找不到类型 '{targetTypeName}'", "OK");
            return;
        }

        // 新增：校验源类型必须是组件，防止GetComponentsInChildren报错
        if (!typeof(Component).IsAssignableFrom(sourceType))
        {
            EditorUtility.DisplayDialog("错误", $"'{sourceTypeName}' 不是合法的组件类型", "OK");
            return;
        }

        if (!typeof(Component).IsAssignableFrom(targetType))
        {
            EditorUtility.DisplayDialog("错误", $"'{targetTypeName}' 不是 Component", "OK");
            return;
        }

        int addedCount = 0;
        int modifiedFiles = 0;

        // 保存当前打开的场景
        EditorSceneManager.SaveOpenScenes();

        // ===== 1. 处理所有场景 =====
        if (processScenes)
        {
            string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");
            string currentScenePath = SceneManager.GetActiveScene().path;

            try
            {
                for (int i = 0; i < sceneGuids.Length; i++)
                {
                    string scenePath = AssetDatabase.GUIDToAssetPath(sceneGuids[i]);

                    // 跳过只读包
                    if (!scenePath.StartsWith("Assets/")) continue;

                    EditorUtility.DisplayProgressBar(
                        "批量挂载",
                        $"场景 {i + 1}/{sceneGuids.Length}: {scenePath}",
                        (float)i / sceneGuids.Length
                    );

                    try
                    {
                        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

                        bool dirty = ProcessRoots(
                            scene.GetRootGameObjects(),
                            sourceType, targetType,
                            ref addedCount
                        );

                        if (dirty)
                        {
                            EditorSceneManager.MarkSceneDirty(scene);
                            EditorSceneManager.SaveScene(scene);
                            modifiedFiles++;
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[批量挂载] 场景 '{scenePath}' 失败：{e.Message}");
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            // 恢复原场景
            if (!string.IsNullOrEmpty(currentScenePath))
                EditorSceneManager.OpenScene(currentScenePath, OpenSceneMode.Single);
        }

        // ===== 2. 处理所有预制体 =====
        if (processPrefabs)
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");

            try
            {
                for (int i = 0; i < prefabGuids.Length; i++)
                {
                    string prefabPath = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);

                    if (!prefabPath.StartsWith("Assets/")) continue;

                    EditorUtility.DisplayProgressBar(
                        "批量挂载",
                        $"预制体 {i + 1}/{prefabGuids.Length}: {prefabPath}",
                        (float)i / prefabGuids.Length
                    );

                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (prefab == null) continue;

                    bool dirty = ProcessRoots(
                        new[] { prefab },
                        sourceType, targetType,
                        ref addedCount
                    );

                    if (dirty)
                    {
                        EditorUtility.SetDirty(prefab);
                        modifiedFiles++;
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "完成",
            $"扫描修改 {modifiedFiles} 个文件\n新增 {addedCount} 个 {targetTypeName}",
            "OK"
        );

    }

    /// <summary>
    /// 处理一组根物体：给所有带源类型的组件追加目标类型。
    /// 返回 true 表示有修改。
    /// </summary>
    bool ProcessRoots(
        GameObject[] roots,
        Type sourceType, Type targetType,
        ref int addedCount)
    {
        bool dirty = false;

        foreach (var root in roots)
        {
            if (root == null) continue;

            // 找所有源类型组件（包括子物体）
            var comps = root.GetComponentsInChildren(sourceType, true);

            foreach (var comp in comps)
            {
                // 已经有目标组件就跳过
                if (comp.GetComponent(targetType) != null) continue;

                // 追加目标组件
                comp.gameObject.AddComponent(targetType);
                addedCount++;
                dirty = true;

                // 清空 TMP 文字（源类型是 TMP_Text 时）
                if (clearTMPText)
                {
                    var tmp = comp as TMPro.TMP_Text;
                    if (tmp != null)
                        tmp.text = "";
                }
            }
        }

        return dirty;
    }

    /// <summary>
    /// 按类名查找类型（全名优先，其次短名）
    /// 优化：短名匹配时只返回继承自Component的类型，避免匹配到非组件同名类
    /// </summary>
    Type FindType(string typeName)
    {
        if (string.IsNullOrEmpty(typeName)) return null;

        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            // 全名匹配
            var t = asm.GetType(typeName);
            // 全名匹配也校验是否为组件，保证安全
            if (t != null && typeof(Component).IsAssignableFrom(t)) return t;

            // 短名匹配：只返回组件类型，自动过滤UI Toolkit等非组件同名类
            try
            {
                foreach (var innerT in asm.GetTypes())
                {
                    if (innerT.Name == typeName && typeof(Component).IsAssignableFrom(innerT))
                    {
                        return innerT;
                    }
                }
            }
            catch (Exception) { }
        }

        return null;
    }
}
