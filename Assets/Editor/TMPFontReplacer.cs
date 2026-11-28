#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// 批量替换场景里所有 TMP 组件的 Font Asset。
/// 菜单：Tools/TMP 字体批量替换
/// </summary>
public class TMPFontReplacer : EditorWindow
{
    private TMP_FontAsset targetFont;
    private bool includeInactive = true;

    [MenuItem("Tools/TMP 字体批量替换")]
    static void Open()
    {
        GetWindow<TMPFontReplacer>("TMP 字体替换");
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("把当前场景所有 TMP 的字体替换成指定字体", EditorStyles.wordWrappedLabel);
        EditorGUILayout.Space(10);

        targetFont = (TMP_FontAsset)EditorGUILayout.ObjectField(
            "目标字体", targetFont, typeof(TMP_FontAsset), false);

        includeInactive = EditorGUILayout.Toggle("包含未激活的物体", includeInactive);

        EditorGUILayout.Space(20);

        if (GUILayout.Button("替换当前场景", GUILayout.Height(30)))
        {
            ReplaceInCurrentScene();
        }

        EditorGUILayout.Space(10);

        if (GUILayout.Button("替换所有打开的场景", GUILayout.Height(30)))
        {
            ReplaceInAllLoadedScenes();
        }
    }

    // ============================================================
    // ===== 替换逻辑 =====
    // ============================================================

    private void ReplaceInCurrentScene()
    {
        if (targetFont == null)
        {
            EditorUtility.DisplayDialog("错误", "请先指定目标字体", "确定");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();

        int count = 0;
        foreach (var root in roots)
        {
            count += ReplaceInGameObject(root);
        }

        EditorUtility.DisplayDialog("完成", $"替换了 {count} 个 TMP 组件", "确定");
    }

    private void ReplaceInAllLoadedScenes()
    {
        if (targetFont == null)
        {
            EditorUtility.DisplayDialog("错误", "请先指定目标字体", "确定");
            return;
        }

        int total = 0;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;

            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                total += ReplaceInGameObject(root);
            }
        }

        EditorUtility.DisplayDialog("完成", $"替换了 {total} 个 TMP 组件", "确定");
    }

    /// <summary>
    /// 递归替换一个 GameObject 及其子物体里所有 TMP 的字体。
    /// </summary>
    private int ReplaceInGameObject(GameObject go)
    {
        int count = 0;

        // 普通 TMP
        var tmps = go.GetComponentsInChildren<TextMeshProUGUI>(includeInactive);
        foreach (var t in tmps)
        {
            if (t.font != targetFont)
            {
                Undo.RecordObject(t, "Replace TMP Font");
                t.font = targetFont;
                EditorUtility.SetDirty(t);
                count++;
            }
        }

        // 3D TMP（可选）
        var tmps3D = go.GetComponentsInChildren<TextMeshPro>(includeInactive);
        foreach (var t in tmps3D)
        {
            if (t.font != targetFont)
            {
                Undo.RecordObject(t, "Replace TMP Font");
                t.font = targetFont;
                EditorUtility.SetDirty(t);
                count++;
            }
        }

        return count;
    }
}
#endif