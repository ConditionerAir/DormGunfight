using System;
using System.Collections;
using System.Collections.Generic; // 引入字典用于缓存 CanvasGroup
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;
using DG.Tweening; // ★ 引入 DOTween

public class UI_LevelManager : MonoBehaviour
{
    [Header("关卡配置")]
    public LevelData[] levels;

    [Header("玩家")]
    public GameObject player;

    // ===== 所有 UI 面板 =====
    [Header("UI 面板")]
    public GameObject mainMenuPanel;
    public GameObject hudPanel;
    public GameObject levelSelectPanel;
    public CanvasGroup victoryPanel;
    public GameObject settingsPanel;

    [Header("胜利面板文本")]
    public TextMeshProUGUI victoryTimeText;
    public string fallbackTimeFormat = "本关耗时：{0:F1} 秒";
    public float fadeInDuration = 0.5f;

    [Header("全屏过渡遮罩")]
    public CanvasGroup transitionMask;
    public float transitionDuration = 0.5f;

    // ===== 主菜单按钮 =====
    [Header("主菜单按钮")]
    public Button newGameButton;
    public Button continueButton;
    public Button levelSelectButton;
    public Button quitButton;
    public Button languageSwitchButton;

    // ===== 选关面板按钮 =====
    [Header("选关面板按钮")]
    public Button[] levelButtons;
    public Button closeLevelSelectButton;

    // ===== 胜利面板按钮 =====
    [Header("胜利面板按钮")]
    public Button nextLevelButton;
    public Button restartButton;
    public Button backToMenuButton;

    [Header("设置面板按钮")]
    public Button openSettingsButton;
    public Button closeSettingsButton;
    public Button backToMenuFromSettingsButton;

    // ===== 死亡面板 =====
    [Header("死亡面板")]
    public GameObject deathPanel;
    public Button replayFromDeathButton;
    public Button backToMenuFromDeathButton;

    [Header("动画面板")]
    public GameObject 过场动画Panel;

    [Header("通关评级")]
    public Image ratingImage;
    public Sprite ratingS;
    public Sprite ratingA;
    public Sprite ratingB;
    public Sprite ratingC;
    public Sprite ratingF;
    public float ratingSThreshold = 60f;
    public float ratingAThreshold = 120f;
    public float ratingBThreshold = 180f;
    public float ratingCThreshold = 240f;

    private const string PROGRESS_KEY = "UnlockedLevel";
    private float levelStartTime;
    private bool levelCompleted = false;
    private int currentLevelIndex = -1;
    private bool isTransitioning = false;

    // ★ 新增：用于每 3 秒刷新选关面板的计时器
    private float refreshTimer = 0f;
    private const float REFRESH_INTERVAL = 3f;

    private Dictionary<GameObject, CanvasGroup> panelCanvasGroups = new Dictionary<GameObject, CanvasGroup>();

    void Awake()
    {
        // ===== 主菜单按钮 =====
        if (newGameButton != null) newGameButton.onClick.AddListener(StartNewGame);
        if (continueButton != null) continueButton.onClick.AddListener(ContinueGame);
        if (levelSelectButton != null) levelSelectButton.onClick.AddListener(OpenLevelSelect);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        if (languageSwitchButton != null) languageSwitchButton.onClick.AddListener(OnLanguageSwitchClicked);

        // ===== 死亡面板按钮 =====
        if (replayFromDeathButton != null) replayFromDeathButton.onClick.AddListener(ReplayFromDeath);
        if (backToMenuFromDeathButton != null) backToMenuFromDeathButton.onClick.AddListener(BackToMainMenuFromDeath);

        // ===== 选关面板按钮 =====
        if (closeLevelSelectButton != null) closeLevelSelectButton.onClick.AddListener(CloseLevelSelect);
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int index = i;
            if (levelButtons[i] != null)
                levelButtons[i].onClick.AddListener(() => LoadLevel(index));
        }

        // ===== 胜利面板按钮 =====
        if (nextLevelButton != null) nextLevelButton.onClick.AddListener(LoadNextLevel);
        if (restartButton != null) restartButton.onClick.AddListener(RestartLevel);
        if (backToMenuButton != null) backToMenuButton.onClick.AddListener(ReturnToMainMenu);

        // ===== 设置面板按钮 =====
        if (openSettingsButton != null) openSettingsButton.onClick.AddListener(OpenSettings);
        if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(CloseSettings);
        if (backToMenuFromSettingsButton != null) backToMenuFromSettingsButton.onClick.AddListener(BackToMainMenuFromSettings);

        // 初始隐藏过渡遮罩
        if (transitionMask != null)
        {
            transitionMask.alpha = 0f;
            transitionMask.blocksRaycasts = false;
            transitionMask.gameObject.SetActive(false);
        }
    }

    void Start()
    {
        ShowMainMenu();
    }

    // ★ 新增：如果选关面板开着，每 3 秒刷新一次按钮数据
    void Update()
    {
        if (levelSelectPanel != null && levelSelectPanel.activeInHierarchy)
        {
            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= REFRESH_INTERVAL)
            {
                refreshTimer = 0f;
                UpdateLevelButtons();
            }
        }
    }

    // ==================== 语言切换逻辑 ====================
    void OnLanguageSwitchClicked()
    {
        if (LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.ToggleLanguage();
        }
    }

    // ==================== UI 动画通用方法 ====================
    private CanvasGroup GetOrAddCanvasGroup(GameObject panel)
    {
        if (panel == null) return null;
        if (panelCanvasGroups.TryGetValue(panel, out var cg))
            return cg;

        cg = panel.GetComponent<CanvasGroup>();
        if (cg == null) cg = panel.AddComponent<CanvasGroup>();
        panelCanvasGroups[panel] = cg;
        return cg;
    }

    public void ShowPanel(GameObject panel, float duration = 0.3f)
    {
        if (panel == null) return;
        CanvasGroup cg = GetOrAddCanvasGroup(panel);
        cg.DOKill();
        if (panel.activeSelf && cg.alpha >= 1f)
        {
            cg.blocksRaycasts = true;
            cg.interactable = true;
            return;
        }

        panel.SetActive(true);
        cg.alpha = 0f;
        cg.blocksRaycasts = true;
        cg.interactable = true;
        cg.DOFade(1f, duration).SetUpdate(true);
    }

    public void HidePanel(GameObject panel, float duration = 0.2f)
    {
        if (panel == null) return;
        CanvasGroup cg = GetOrAddCanvasGroup(panel);
        cg.DOKill();
        cg.blocksRaycasts = false;
        cg.interactable = false;

        if (!panel.activeSelf || cg.alpha <= 0f)
        {
            panel.SetActive(false);
            return;
        }

        cg.DOFade(0f, duration).SetUpdate(true)
            .OnComplete(() =>
            {
                if (cg.alpha <= 0.01f) panel.SetActive(false);
            });
    }

    // ==================== 面板显示/隐藏逻辑 ====================
    void ShowMainMenu()
    {
        ShowPanel(mainMenuPanel);
        HidePanel(hudPanel);
        HidePanel(levelSelectPanel);
        HidePanel(settingsPanel);
        HidePanel(过场动画Panel);
        HideVictoryPanel();
        HidePanel(deathPanel);

        if (player != null) player.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
    }

    void StartGame()
    {
        ResetLevel();
        ShowPanel(hudPanel);
        HidePanel(levelSelectPanel);
        HidePanel(settingsPanel);

        if (HUDManager.Instance != null)
            HUDManager.Instance.ForceClearAllMarkers();

        HideVictoryPanel();
        HidePanel(deathPanel);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void HideVictoryPanel()
    {
        if (victoryPanel != null) HidePanel(victoryPanel.gameObject);
    }

    void OpenLevelSelect()
    {
        if (levelSelectPanel.activeSelf) levelSelectPanel.SetActive(false);
        HidePanel(mainMenuPanel);
        ShowPanel(levelSelectPanel);

        refreshTimer = 0f; // 打开时重置计时器
        UpdateLevelButtons();
    }

    void CloseLevelSelect()
    {
        HidePanel(levelSelectPanel);
        ShowPanel(mainMenuPanel);
    }

    void ReturnToMainMenu()
    {
        if (currentLevelIndex >= 0 && currentLevelIndex < levels.Length)
        {
            LevelData current = levels[currentLevelIndex];
            if (current.objectsToActivate != null)
                foreach (var obj in current.objectsToActivate) if (obj != null) obj.SetActive(false);
            if (current.objectsToDeactivate != null)
                foreach (var obj in current.objectsToDeactivate) if (obj != null) obj.SetActive(false);
            ClearDynamicObjects();
        }

        currentLevelIndex = -1;
        ShowMainMenu();
    }

    // ==================== 游戏流程 ====================
    void StartNewGame()
    {
        PlayerPrefs.DeleteKey(PROGRESS_KEY);
        PlayerPrefs.Save();
        StartGame();
        LoadLevel(0);
    }

    void ContinueGame()
    {
        StartGame();
        LoadProgress();
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void LoadLevel(int index)
    {
        if (isTransitioning || index < 0 || index >= levels.Length) return;
        StartCoroutine(LoadLevelRoutine(index));
    }

    private IEnumerator LoadLevelRoutine(int index)
    {
        isTransitioning = true;
        yield return StartCoroutine(FadeTransitionMask(0f, 1f));

        HidePanel(mainMenuPanel);
        HidePanel(levelSelectPanel);
        if (player != null) player.SetActive(true);

        PerformLevelSwitch(index);

        yield return StartCoroutine(FadeTransitionMask(1f, 0f));
        isTransitioning = false;
    }

    private void PerformLevelSwitch(int index)
    {
        if (currentLevelIndex >= 0 && currentLevelIndex < levels.Length)
        {
            ClearDynamicObjects();
            GameObject[] crates = GameObject.FindGameObjectsWithTag("AmmoCrate");
            foreach (GameObject crate in crates) Destroy(crate);
        }

        foreach (var level in levels)
        {
            if (level.objectsToActivate != null)
                foreach (var obj in level.objectsToActivate) if (obj != null) obj.SetActive(false);
        }

        if (currentLevelIndex >= 0 && currentLevelIndex < levels.Length)
        {
            LevelData prev = levels[currentLevelIndex];
            if (prev.objectsToDeactivate != null)
                foreach (var obj in prev.objectsToDeactivate) if (obj != null) obj.SetActive(false);
        }

        LevelData target = levels[index];
        if (target.objectsToActivate != null)
        {
            foreach (var obj in target.objectsToActivate)
            {
                if (obj == null) continue;
                obj.SetActive(true);

                EnemyAI[] enemys = obj.GetComponentsInChildren<EnemyAI>();
                foreach (EnemyAI enemyAIScript in enemys) enemyAIScript.ResetEnemy();

                Scarecrow[] scarecrows = obj.GetComponentsInChildren<Scarecrow>(true);
                foreach (Scarecrow scarecrow in scarecrows) scarecrow.ResetScarecrow();
            }
        }

        if (target.objectsToDeactivate != null)
            foreach (var obj in target.objectsToDeactivate) if (obj != null) obj.SetActive(false);

        int totalEnemies = 0;
        if (target.objectsToActivate != null)
        {
            foreach (var obj in target.objectsToActivate)
            {
                if (obj == null) continue;
                EnemyAI[] enemies = obj.GetComponentsInChildren<EnemyAI>(true);
                totalEnemies += enemies.Length;
                Scarecrow[] scarecrows = obj.GetComponentsInChildren<Scarecrow>(true);
                totalEnemies += scarecrows.Length;
            }
        }

        GameManager.Instance?.ResetForNewLevel(totalEnemies);

        if (target.spawnPoint != null && player != null)
        {
            player.transform.position = target.spawnPoint.position;
            player.transform.rotation = target.spawnPoint.rotation;
        }

        PlayableDirector director = target.CutsceneDirector;
        if (director != null)
        {
            director.time = 0;
            director.Play();
        }

        currentLevelIndex = index;
        levelCompleted = false;
        levelStartTime = Time.time;

        HideVictoryPanel();
        SaveProgress(currentLevelIndex);
        StartGame();
    }

    private IEnumerator FadeTransitionMask(float from, float to)
    {
        if (transitionMask == null) yield break;
        transitionMask.gameObject.SetActive(true);
        transitionMask.blocksRaycasts = true;

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            transitionMask.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / transitionDuration));
            yield return null;
        }

        transitionMask.alpha = to;
        transitionMask.blocksRaycasts = false;

        if (Mathf.Approximately(to, 0f)) transitionMask.gameObject.SetActive(false);
    }

    public void LoadNextLevel() => LoadLevel(currentLevelIndex + 1);
    public void RestartLevel() => LoadLevel(currentLevelIndex);

    // ==================== 进度管理 ====================
    public void LoadProgress()
    {
        int savedLevel = PlayerPrefs.GetInt(PROGRESS_KEY, 0);
        LoadLevel(savedLevel);
    }

    public void ResetProgress()
    {
        PlayerPrefs.DeleteKey(PROGRESS_KEY);
        PlayerPrefs.Save();
        LoadLevel(0);
    }

    private void SaveProgress(int levelIndex = -1)
    {
        int saveIndex = levelIndex >= 0 ? levelIndex : currentLevelIndex;
        int existingProgress = PlayerPrefs.GetInt(PROGRESS_KEY, 0);
        if (saveIndex <= existingProgress) return;
        PlayerPrefs.SetInt(PROGRESS_KEY, saveIndex);
        PlayerPrefs.Save();
    }

    // ★ 修改：通知按钮更新时间和评级
    private void UpdateLevelButtons()
    {
        int unlocked = PlayerPrefs.GetInt(PROGRESS_KEY, 0);
        for (int i = 0; i < levelButtons.Length; i++)
        {
            if (levelButtons[i] != null)
            {
                levelButtons[i].interactable = (i <= unlocked);

                // 读取并应用时间和评级（依赖挂载了 LevelButtonUI 脚本）
                LevelButtonUI levelBtnUI = levelButtons[i].GetComponent<LevelButtonUI>();
                if (levelBtnUI != null)
                {
                    levelBtnUI.RefreshData(i);
                }
            }
        }
    }

    // ==================== 胜利面板 ====================
    public void ShowVictoryPanel()
    {
        if (levelCompleted) return;
        levelCompleted = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SaveProgress(currentLevelIndex + 1);

        float elapsed = Time.time - levelStartTime;

        // ★ 核心逻辑：存档最佳时间和评级
        string timeKey = $"Level_{currentLevelIndex}_Time";
        string ratingKey = $"Level_{currentLevelIndex}_Rating";

        float oldBestTime = PlayerPrefs.GetFloat(timeKey, -1f);
        // 如果之前没通关过，或者这次时间更短，则覆盖记录
        if (oldBestTime < 0f || elapsed < oldBestTime)
        {
            PlayerPrefs.SetFloat(timeKey, elapsed);
            PlayerPrefs.SetInt(ratingKey, GetRatingInt(elapsed));
            PlayerPrefs.Save();
        }

        if (victoryTimeText != null)
        {
            string format = fallbackTimeFormat;
            if (LocalizationManager.Instance != null)
            {
                format = LocalizationManager.Instance.GetTranslation("victory.time_format");
            }
            victoryTimeText.text = string.Format(format, elapsed);
        }

        Sprite ratingSprite = GetRatingSprite(elapsed);
        if (ratingImage != null && ratingSprite != null)
        {
            ratingImage.sprite = ratingSprite;
            ratingImage.gameObject.SetActive(true);
        }

        if (victoryPanel != null)
        {
            ShowPanel(victoryPanel.gameObject, fadeInDuration);
        }
    }

    // ★ 新增：把时间映射为评级数字存入 PlayerPrefs (1=S, 2=A, 3=B, 4=C, 5=F)
    private int GetRatingInt(float elapsedTime)
    {
        if (elapsedTime <= ratingSThreshold) return 1;
        else if (elapsedTime <= ratingAThreshold) return 2;
        else if (elapsedTime <= ratingBThreshold) return 3;
        else if (elapsedTime <= ratingCThreshold) return 4;
        else return 5;
    }

    private Sprite GetRatingSprite(float elapsedTime)
    {
        if (elapsedTime <= ratingSThreshold) return ratingS;
        else if (elapsedTime <= ratingAThreshold) return ratingA;
        else if (elapsedTime <= ratingBThreshold) return ratingB;
        else if (elapsedTime <= ratingCThreshold) return ratingC;
        else return ratingF;
    }

    //=====================设置面板==========================
    void OpenSettings()
    {
        ShowPanel(settingsPanel);
        if (player != null)
        {
            var fps = player.GetComponent<StarterAssets.FirstPersonController>();
            if (fps != null) fps.enabled = false;
        }
        HidePanel(hudPanel);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseSettings()
    {
        ShowPanel(hudPanel);
        if (player != null && player.activeSelf)
        {
            var fps = player.GetComponent<StarterAssets.FirstPersonController>();
            if (fps != null) fps.enabled = true;
        }
        HidePanel(settingsPanel);
    }

    void BackToMainMenuFromSettings()
    {
        HidePanel(settingsPanel);
        ShowMainMenu();
    }

    // ==================== 死亡面板与动态物体 ====================
    public void ShowDeathPanel()
    {
        ShowPanel(deathPanel);
        HidePanel(hudPanel);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void HideDeathPanel()
    {
        HidePanel(deathPanel);
    }

    void ReplayFromDeath()
    {
        HideDeathPanel();
        RestartLevel();
    }

    void BackToMainMenuFromDeath()
    {
        HideDeathPanel();
        ReturnToMainMenu();
    }

    private void ResetLevel()
    {
        if (player != null)
        {
            PlayerStatus playerStatus = player.GetComponent<PlayerStatus>();
            if (playerStatus != null) playerStatus.ResetPlayer();
        }

        WeaponManager weaponManager = player?.GetComponent<WeaponManager>();
        if (weaponManager != null)
        {
            if (weaponManager.rifle != null)
            {
                if (weaponManager.rifle is Gun rifleGun) rifleGun.ResetAmmo();
                else if (weaponManager.rifle is Throwable rifleThrowable) rifleThrowable.ResetCount();
            }

            if (weaponManager.pistol != null)
            {
                if (weaponManager.pistol is Gun pistolGun) pistolGun.ResetAmmo();
                else if (weaponManager.pistol is Throwable pistolThrowable) pistolThrowable.ResetCount();
            }

            if (weaponManager.smokeGrenade is Throwable smoke) smoke.ResetCount();
            if (weaponManager.fragGrenade is Throwable frag) frag.ResetCount();

            HUDManager hud = FindObjectOfType<HUDManager>();
            if (hud != null && weaponManager.GetCurrentItem() != null)
                hud.SetCurrentWeapon(weaponManager.GetCurrentItem());
        }
    }

    private void ClearDynamicObjects()
    {
        GameObject[] containers = GameObject.FindGameObjectsWithTag("DynamicObject");
        foreach (GameObject container in containers)
        {
            foreach (Transform child in container.transform)
            {
                Destroy(child.gameObject);
            }
        }
    }
}