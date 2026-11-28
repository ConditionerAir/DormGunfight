using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [Header("本地化 Key")]
    [Tooltip("输入 JSON 里定义的 key，例如：menu.start")]
    public string localizationKey;

    private TMP_Text textComponent;

    private void Awake()
    {
        textComponent = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        // 如果管理器存在，订阅事件
        if (LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.OnLanguageChanged += RefreshText;
            RefreshText(); // 启用时立即刷新一次
        }
    }

    private void Start()
    {
        // 兜底：防止 OnEnable 时 LocalizationManager 还没 Awake
        if (LocalizationManager.Instance != null)
        {
            RefreshText();
        }
    }

    private void OnDisable()
    {
        // 销毁/隐藏时一定要退订，防止内存泄漏
        if (LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.OnLanguageChanged -= RefreshText;
        }
    }

    /// <summary>
    /// 从管理器拉取最新文本并覆盖到 UI 上
    /// </summary>
    public void RefreshText()
    {
        if (textComponent == null || LocalizationManager.Instance == null) return;

        if (string.IsNullOrEmpty(localizationKey))
        {
            textComponent.text = "";
            return;
        }

        textComponent.text = LocalizationManager.Instance.GetTranslation(localizationKey);
    }
}