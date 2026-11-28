using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// UI 点击调试器。
/// 功能：当玩家点击屏幕时，打印出 EventSystem 射线检测到的所有 UI 物体。
/// 用于排查按钮点不动是因为被什么透明面板挡住了，还是根本没检测到 UI。
/// </summary>
public class UIClickDebugger : MonoBehaviour
{
    void Update()
    {
        // 检测鼠标左键按下（在 Device Simulator 中，鼠标点击会被模拟为触摸/鼠标点击）
        if (Input.GetMouseButtonDown(0))
        {
            CheckClickedUI();
        }
    }

    /// <summary>
    /// 检测当前点击位置下有哪些 UI 物体，并打印到控制台。
    /// 实现方式：构造一个 PointerEventData，使用 EventSystem.current.RaycastAll 获取所有被点击的 UI。
    /// </summary>
    private void CheckClickedUI()
    {
        // 如果场景里没有 EventSystem，直接提示
        if (EventSystem.current == null)
        {
            Debug.LogError("场景中没有 EventSystem！UI 无法被点击。");
            return;
        }

        // 创建当前鼠标/触摸位置的事件数据
        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = Input.mousePosition;

        // 用于存放射线击中的所有 UI 物体
        System.Collections.Generic.List<RaycastResult> results = new System.Collections.Generic.List<RaycastResult>();

        // 执行射线检测，结果会按层级从高到低（从最上层到最下层）存入 results
        EventSystem.current.RaycastAll(eventData, results);

        // 如果没有任何结果，说明没点到任何 UI
        if (results.Count == 0)
        {
            Debug.Log("点击位置没有检测到任何 UI（射线穿透了）。");
            return;
        }

        // 打印所有被击中的 UI，第一个就是真正吃掉点击的“元凶”
        Debug.Log($"--- 点击检测到 {results.Count} 个 UI ---");
        for (int i = 0; i < results.Count; i++)
        {
            // 打印每个 UI 的名字和层级深度（越靠前越先拦截点击）
            Debug.Log($"第 {i + 1} 层拦截: {results[i].gameObject.name} (Layer: {LayerMask.LayerToName(results[i].gameObject.layer)})");
        }
    }
}