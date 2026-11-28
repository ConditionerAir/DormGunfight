using System;
using System.Collections.Generic;
using UnityEngine;

public class LocalizationManager : MonoBehaviour
{
    public static LocalizationManager Instance { get; private set; }

    // ★ 广播事件：语言改变时通知所有 UI
    public event Action OnLanguageChanged;

    [Header("默认语言设置")]
    public string defaultLanguage = "zh-CN";
    public readonly string[] supportedLanguages = { "zh-CN", "en" };

    public string CurrentLanguage { get; private set; }

    private Dictionary<string, string> translationDict = new Dictionary<string, string>();

    [Serializable]
    private class TranslationEntry { public string key; public string value; }
    [Serializable]
    private class TranslationData { public List<TranslationEntry> entries; }

    // ★ 核心优化：不需要你在场景里手动建空物体挂它，游戏启动自动生成并常驻
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitialize()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("[LocalizationManager]");
            go.AddComponent<LocalizationManager>();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        string savedLang = PlayerPrefs.GetString("Language", defaultLanguage);
        LoadLanguage(savedLang, broadcast: false); // 初始化时不广播
    }

    public void ToggleLanguage()
    {
        int index = Array.IndexOf(supportedLanguages, CurrentLanguage);
        int nextIndex = (index + 1) % supportedLanguages.Length;
        LoadLanguage(supportedLanguages[nextIndex], broadcast: true);
    }

    public void LoadLanguage(string langCode, bool broadcast = true)
    {
        if (string.IsNullOrEmpty(langCode)) return;

        TextAsset jsonFile = Resources.Load<TextAsset>($"Localization/{langCode}");
        if (jsonFile == null)
        {
            Debug.LogError($"[Localization] 找不到语言文件：Resources/Localization/{langCode}.json");
            return;
        }

        TranslationData data = JsonUtility.FromJson<TranslationData>(jsonFile.text);
        translationDict.Clear();

        if (data != null && data.entries != null)
        {
            foreach (var entry in data.entries)
            {
                if (!string.IsNullOrEmpty(entry.key))
                    translationDict[entry.key] = entry.value;
            }
        }

        CurrentLanguage = langCode;
        PlayerPrefs.SetString("Language", langCode);
        PlayerPrefs.Save();

        if (broadcast)
            OnLanguageChanged?.Invoke();
    }

    public string GetTranslation(string key)
    {
        if (string.IsNullOrEmpty(key)) return "";
        if (translationDict.TryGetValue(key, out string value)) return value;
        
        Debug.LogWarning($"[Localization] 找不到翻译 Key: {key}");
        return $"[{key}]";
    }
}