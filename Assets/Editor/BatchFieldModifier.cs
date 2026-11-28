using UnityEngine;
using UnityEditor;
using System;
using System.Linq;

/// <summary>
/// 批量修改场景中某个组件的某个字段的值。
/// 必须放在 Assets/Editor 文件夹下。
/// </summary>
public class BatchFieldModifier : EditorWindow
{
    // 目标组件的类名（比如 "UIButtonHoverPunch"）
    private string componentName = "UIButtonHoverPunch";
    // 目标字段名（比如 "clickSound"）
    private string fieldName = "clickSound";

    // 我们要赋的新值的类型
    private enum ValueType { Object引用, Float浮点, Int整数, String字符串, Bool布尔 }
    private ValueType valueType = ValueType.Object引用;

    // 各种类型的具体输入值
    private UnityEngine.Object objValue;
    private float floatValue;
    private int intValue;
    private string stringValue = "";
    private bool boolValue;

    private Vector2 scrollPos;

    [MenuItem("Tools/批量修改组件字段")]
    public static void ShowWindow()
    {
        GetWindow<BatchFieldModifier>("批量修改器");
    }

    private void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        GUILayout.Label("目标设置", EditorStyles.boldLabel);
        componentName = EditorGUILayout.TextField("组件类名 (如 UIButtonHoverPunch)", componentName);
        fieldName = EditorGUILayout.TextField("字段名 (如 clickSound)", fieldName);

        GUILayout.Space(10);
        GUILayout.Label("要赋的值", EditorStyles.boldLabel);
        valueType = (ValueType)EditorGUILayout.EnumPopup("值类型", valueType);

        // 根据选中的类型，显示不同的输入框
        switch (valueType)
        {
            case ValueType.Object引用:
                objValue = EditorGUILayout.ObjectField("对象/资产引用", objValue, typeof(UnityEngine.Object), true);
                break;
            case ValueType.Float浮点:
                floatValue = EditorGUILayout.FloatField("浮点数", floatValue);
                break;
            case ValueType.Int整数:
                intValue = EditorGUILayout.IntField("整数", intValue);
                break;
            case ValueType.String字符串:
                stringValue = EditorGUILayout.TextField("字符串", stringValue);
                break;
            case ValueType.Bool布尔:
                boolValue = EditorGUILayout.Toggle("布尔值", boolValue);
                break;
        }

        GUILayout.Space(20);
        if (GUILayout.Button("在场景中执行批量替换", GUILayout.Height(30)))
        {
            Execute();
        }

        EditorGUILayout.EndScrollView();
    }

    private void Execute()
    {
        // 1. 在所有程序集里找这个类型名
        Type type = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => a.GetTypes())
            .FirstOrDefault(t => t.Name == componentName);

        if (type == null)
        {
            Debug.LogError($"找不到类型: {componentName}，请检查类名是否拼写正确。");
            return;
        }

        // 2. 找出场景里所有该类型的组件
        UnityEngine.Object[] targets = UnityEngine.Object.FindObjectsOfType(type);
        int count = 0;

        foreach (var target in targets)
        {
            if (target is not Component component) continue;

            // 3. 用 SerializedObject 修改字段（能处理 public 和 private 序列化字段）
            SerializedObject so = new SerializedObject(component);
            SerializedProperty prop = so.FindProperty(fieldName);

            if (prop == null) continue;

            // ★ 记录 Undo，支持 Ctrl+Z 撤销
            Undo.RecordObject(component, "Batch Assign Field");

            // 4. 赋值
            switch (valueType)
            {
                case ValueType.Object引用:
                    if (prop.propertyType == SerializedPropertyType.ObjectReference)
                        prop.objectReferenceValue = objValue;
                    break;
                case ValueType.Float浮点:
                    if (prop.propertyType == SerializedPropertyType.Float)
                        prop.floatValue = floatValue;
                    break;
                case ValueType.Int整数:
                    if (prop.propertyType == SerializedPropertyType.Integer)
                        prop.intValue = intValue;
                    break;
                case ValueType.String字符串:
                    if (prop.propertyType == SerializedPropertyType.String)
                        prop.stringValue = stringValue;
                    break;
                case ValueType.Bool布尔:
                    if (prop.propertyType == SerializedPropertyType.Boolean)
                        prop.boolValue = boolValue;
                    break;
            }

            // 应用修改并标记物体已脏（确保改动能保存）
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(component);
            count++;
        }

        Debug.Log($"[批量修改] 完成！在场景中修改了 {count} 个 {componentName} 的 {fieldName} 字段。");
    }
}