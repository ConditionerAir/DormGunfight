using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI; // 用于 Button 组件

public class CutsceneController : MonoBehaviour
{
    [Header("Timeline 组件")]
    public PlayableDirector cutsceneDirector;

    [Header("UI 元素")]
    public GameObject gameUI;                   // 游戏内 HUD（血条、弹药等）
    public Button skipButton;                   // 改为 Button 类型，直接用代码绑定

    [Header("过场专用物体")]
    public GameObject[] cutsceneObjects;        // 过场中需要激活的物体
    public GameObject[] objectsToDisable;       // 过场中需要暂时禁用的物体

    [Header("摄像机")]
    public Camera mainCamera;
    public Camera cutsceneCamera;

    [Header("Audio Listener 管理")]
    public GameObject mainAudioListenerObject;  // 挂载主 AudioListener 的物体

    [Header("玩家控制")]
    public MonoBehaviour[] playerScriptsToDisable; // 过场时禁用的玩家脚本

    [Header("播放速度")]
    public bool modifySpeed = false;
    public float speed = 0.7f;

    private bool isPlaying = false;
    private float currentSpeed = 1f;
    private AudioListener mainListener;
    private AudioListener cutsceneListener;

    void Start()
    {
        if (mainAudioListenerObject != null)
            mainListener = mainAudioListenerObject.GetComponent<AudioListener>();
        if (cutsceneCamera != null)
            cutsceneListener = cutsceneCamera.GetComponent<AudioListener>();

        cutsceneDirector.played += OnDirectorPlayed;
        cutsceneDirector.stopped += OnDirectorStopped;
        SetCutsceneActive(false);

        // 用代码绑定跳过按钮事件
        if (skipButton != null)
        {
            skipButton.onClick.AddListener(SkipCutscene);
            skipButton.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (!isPlaying) return;

        // 上箭头：跳过过场（保留电脑端测试用）
        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            SkipCutscene();
            return;
        }

        // 空格：暂停/继续
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (cutsceneDirector.state == PlayState.Playing)
                cutsceneDirector.Pause();
            else if (cutsceneDirector.state == PlayState.Paused)
                cutsceneDirector.Play();
        }

        // 左箭头：倒退3秒
        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            float newTime = Mathf.Max(0f, (float)(cutsceneDirector.time - 3.0));
            cutsceneDirector.time = newTime;
        }

        // 右箭头：切换速度（1倍 ↔ 2倍）
        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            float targetSpeed = Mathf.Approximately((float)cutsceneDirector.playableGraph.GetRootPlayable(0).GetSpeed(), 1f) ? 2f : 1f;
            SetSpeed(targetSpeed);
        }
    }

    // 供跳过按钮调用的公共方法
    public void SkipCutscene()
    {
        if (isPlaying)
        {
            cutsceneDirector.Stop();   // 停止播放，自动触发 OnDirectorStopped
        }
    }

    void OnDestroy()
    {
        if (cutsceneDirector != null)
        {
            cutsceneDirector.played -= OnDirectorPlayed;
            cutsceneDirector.stopped -= OnDirectorStopped;
        }
        if (mainListener != null) mainListener.enabled = true;

        // 销毁时移除监听，防止内存泄漏
        if (skipButton != null)
            skipButton.onClick.RemoveListener(SkipCutscene);
    }

    void OnDirectorPlayed(PlayableDirector director)
    {
        if (isPlaying) return;
        isPlaying = true;

        SetCutsceneActive(true);

        if (mainCamera != null) mainCamera.gameObject.SetActive(false);
        if (cutsceneCamera != null) cutsceneCamera.gameObject.SetActive(true);

        SwitchAudioListener(true);
        SetPlayerScriptsEnabled(false);

        if (gameUI != null)
            gameUI.SetActive(false);

        // 过场开始，显示跳过按钮
        if (skipButton != null)
            skipButton.gameObject.SetActive(true);
    }

    void OnDirectorStopped(PlayableDirector director)
    {
        if (!isPlaying) return;
        isPlaying = false;

        SetCutsceneActive(false);
        if (mainCamera != null) mainCamera.gameObject.SetActive(true);
        if (cutsceneCamera != null) cutsceneCamera.gameObject.SetActive(false);
        SwitchAudioListener(false);
        SetPlayerScriptsEnabled(true);

        if (gameUI != null)
            gameUI.SetActive(true);

        // 过场结束，隐藏跳过按钮
        if (skipButton != null)
            skipButton.gameObject.SetActive(false);
    }

    void SetSpeed(float newSpeed)
    {
        if (cutsceneDirector.state == PlayState.Playing)
        {
            var graph = cutsceneDirector.playableGraph;
            var root = graph.GetRootPlayable(0);
            if (root.IsValid())
            {
                root.SetSpeed(newSpeed);
                currentSpeed = newSpeed;
            }
        }
    }

    void SetCutsceneActive(bool active)
    {
        foreach (var obj in cutsceneObjects)
            if (obj != null) obj.SetActive(active);
        foreach (var obj in objectsToDisable)
            if (obj != null) obj.SetActive(!active);
    }

    void SwitchAudioListener(bool toCutscene)
    {
        if (mainListener != null)
            mainListener.enabled = !toCutscene;

        if (cutsceneListener == null && cutsceneCamera != null)
            cutsceneListener = cutsceneCamera.gameObject.AddComponent<AudioListener>();

        if (cutsceneListener != null)
            cutsceneListener.enabled = toCutscene;
    }

    void SetPlayerScriptsToEnable(bool enabled)
    {
        foreach (var script in playerScriptsToDisable)
        {
            if (script != null)
                script.enabled = enabled;
        }
    }

    // 兼容旧代码方法名
    void SetPlayerScriptsEnabled(bool enabled)
    {
        SetPlayerScriptsToEnable(enabled);
    }
}