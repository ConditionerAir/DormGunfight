using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelButtonUI : MonoBehaviour
{
    [Header("UI 引用")]
    public Button button;
    public TMP_Text timeText;        // 显示时间（如 "最佳: 01:23"）
    public Image ratingImage;        // 显示评级图标

    [Header("评级图片素材")]
    public Sprite ratingS;
    public Sprite ratingA;
    public Sprite ratingB;
    public Sprite ratingC;
    public Sprite ratingF;

    private void Awake()
    {
        // 如果没有手动拖，自动获取
        if (button == null) button = GetComponent<Button>();
    }

    /// <summary>
    /// 由 UI_LevelManager 在打开选关面板时调用，刷新此按钮的数据
    /// </summary>
    public void RefreshData(int levelIndex)
    {
        // 1. 读档
        float bestTime = PlayerPrefs.GetFloat($"Level_{levelIndex}_Time", -1f);
        int ratingInt = PlayerPrefs.GetInt($"Level_{levelIndex}_Rating", 0);

        // 2. 如果没通关过，隐藏时间和评级
        if (bestTime < 0f)
        {
            if (timeText != null) timeText.text = "";
            if (ratingImage != null) ratingImage.gameObject.SetActive(false);
            return;
        }

        // 3. 显示时间
        if (timeText != null)
        {
            timeText.text = FormatTime(bestTime);
        }

        // 4. 显示评级
        if (ratingImage != null)
        {
            ratingImage.gameObject.SetActive(true);
            ratingImage.sprite = GetRatingSprite(ratingInt);
        }
    }

    // 把秒数格式化为 "mm:ss"
    private string FormatTime(float seconds)
    {
        int totalSec = Mathf.FloorToInt(seconds);
        int min = totalSec / 60;
        int sec = totalSec % 60;
        return $"{min:D2}:{sec:D2}";
    }

    // 1=S, 2=A, 3=B, 4=C, 5=F
    private Sprite GetRatingSprite(int ratingInt)
    {
        switch (ratingInt)
        {
            case 1: return ratingS;
            case 2: return ratingA;
            case 3: return ratingB;
            case 4: return ratingC;
            case 5: return ratingF;
            default: return null;
        }
    }
}