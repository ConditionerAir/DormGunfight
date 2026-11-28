using StarterAssets;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class Volume和灵敏度Controller : MonoBehaviour
{
    [Header("Audio Mixer")]
    public AudioMixer audioMixer;   // 拖入你创建的 AudioMixer

    [Header("UI Sliders")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("灵敏度设置")]
    public Slider sensitivitySlider;               // 灵敏度滑动条
    public FirstPersonController playerController;  // 玩家控制器引用，用于修改灵敏度

    void Start()
    {
        // 加载保存的音量（默认 0.8）
        masterSlider.value = PlayerPrefs.GetFloat("Master", 0.8f);
        musicSlider.value = PlayerPrefs.GetFloat("背景音乐", 0.8f);
        sfxSlider.value = PlayerPrefs.GetFloat("音效", 0.8f);

        // 加载灵敏度（默认 1.0）
        sensitivitySlider.value = PlayerPrefs.GetFloat("MouseSensitivity", 1.0f);

        // 监听滑动条事件
        masterSlider.onValueChanged.AddListener(SetMasterVolume);
        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        sensitivitySlider.onValueChanged.AddListener(SetSensitivity);

        // 初始化音量
        SetMasterVolume(masterSlider.value);
        SetMusicVolume(musicSlider.value);
        SetSFXVolume(sfxSlider.value);
        // 初始化灵敏度
        SetSensitivity(sensitivitySlider.value);
    }

    // ===== 音量控制方法 =====
    public void SetMasterVolume(float linearValue)
    {
        float dB = LinearToDecibel(linearValue);
        audioMixer.SetFloat("Master", dB);
        PlayerPrefs.SetFloat("Master", linearValue);
    }

    public void SetMusicVolume(float linearValue)
    {
        float dB = LinearToDecibel(linearValue);
        audioMixer.SetFloat("背景音乐", dB);
        PlayerPrefs.SetFloat("背景音乐", linearValue);
    }

    public void SetSFXVolume(float linearValue)
    {
        float dB = LinearToDecibel(linearValue);
        audioMixer.SetFloat("音效", dB);
        PlayerPrefs.SetFloat("音效", linearValue);
    }

    // ===== 灵敏度控制方法 =====
    public void SetSensitivity(float value)
    {
        if (playerController != null)
            playerController.RotationSpeed = value;

        PlayerPrefs.SetFloat("MouseSensitivity", value);
    }

    // 线性值转换为分贝（0 → -80dB, 1 → 0dB）
    private float LinearToDecibel(float linear)
    {
        return linear > 0.0001f ? 20f * Mathf.Log10(linear) : -80f;
    }
}