using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;
public class ResolutionSettings : MonoBehaviour
{
    public Toggle fullscreenToggle;
    public TextMeshProUGUI toggleLable;
    public TMP_Dropdown resolutionDropdown;

    private Resolution[] availableResolution;
    private Resolution defaultResolution;

    void Start()
    {
        InitializeResolution();
        UpdateToggleLabel(fullscreenToggle.isOn);
        fullscreenToggle.isOn = (Screen.fullScreenMode == FullScreenMode.FullScreenWindow);
        fullscreenToggle.onValueChanged.AddListener(SetDisplayMode);
        resolutionDropdown.onValueChanged.AddListener(SetResolution);

        // ★ 新增：订阅本地化切换事件
        if (LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.OnLanguageChanged += RefreshLocalization;
        }
    }

    // ★ 新增：销毁时退订事件，防止内存泄漏
    void OnDestroy()
    {
        if (LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.OnLanguageChanged -= RefreshLocalization;
        }
    }

    void InitializeResolution()
    {
        availableResolution = Screen.resolutions;
        resolutionDropdown.ClearOptions();

        var resolutionMap = new Dictionary<string, Resolution>();
        int currentResolutionIndex = 0;

        foreach (Resolution res in availableResolution)//让玩家只能选择16：9的分辨率   Resolution res等价var res
        {
            const float aspectRatio = 16f / 9f;
            const float epsilon = 0.01f;

            if (Mathf.Abs((float)res.width / res.height - aspectRatio) > epsilon)
            {
                continue;
            }
            string option = res.width + "X" + res.height;
            if (!resolutionMap.ContainsKey(option))
            {
                resolutionMap[option] = res;
                resolutionDropdown.options.Add(new TMP_Dropdown.OptionData(option));
                if (res.width == Screen.currentResolution.width && res.height == Screen.currentResolution.height)//获取默认值
                {
                    currentResolutionIndex = resolutionDropdown.options.Count - 1;
                    defaultResolution = res;
                }
            }
        }
        resolutionDropdown.value = currentResolutionIndex;//下拉菜单的值等于当前分辨率的大小
        resolutionDropdown.RefreshShownValue();//更细下拉菜单的显示
    }

    void SetDisplayMode(bool isFullscreen)
    {
        Screen.fullScreenMode = isFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        UpdateToggleLabel(isFullscreen);
    }

    void SetResolution(int index)
    {
        string[] dimenions = resolutionDropdown.options[index].text.Split('X');
        int width = int.Parse(dimenions[0].Trim());
        int height = int.Parse(dimenions[1].Trim());
        Screen.SetResolution(width, height, Screen.fullScreenMode);
    }

    // ★ 修改：文字走本地化管理器
    void UpdateToggleLabel(bool isFullscreen)
    {
        string key = isFullscreen ? "settings.fullscreen" : "settings.windowed";

        if (LocalizationManager.Instance != null)
        {
            toggleLable.text = LocalizationManager.Instance.GetTranslation(key);
        }
        else
        {
            // 兜底逻辑
            toggleLable.text = isFullscreen ? "全屏" : "窗口";
        }
    }

    // ★ 新增：语言切换时的回调
    void RefreshLocalization()
    {
        if (fullscreenToggle != null)
        {
            UpdateToggleLabel(fullscreenToggle.isOn);
        }
    }
}