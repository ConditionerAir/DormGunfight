using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("敌人总数量(请保持为0，脚本会自动盘点)")]
    public int totalEnemies = 0;

    [Header("UI 文本")]
    public TextMeshProUGUI killCountText;

    [Header("胜利面板")]
    public UI_LevelManager levelManager;

    public int killedCount = 0;

    private int lastKilledCount = -1;
    private int lastTotalEnemies = -1;
    private float refreshTimer = 0f;
    private const float REFRESH_INTERVAL = 1.0f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        // 开局先扫描一次真正的敌人数量
        int realCount = CountActiveEnemiesInScene();
        if (realCount > 0)
        {
            totalEnemies = realCount;
            killedCount = 0;
        }
        UpdateUI(true);
    }

    /// <summary>
    /// 扫描场景中所有存活的敌人（包括未激活的父节点下的子物体）
    /// </summary>
    public int CountActiveEnemiesInScene()
    {
        int count = 0;

        // 1. 统计普通的 EnemyAI
        EnemyAI[] enemies = FindObjectsOfType<EnemyAI>(true);
        foreach (var e in enemies)
        {
            if (e.gameObject.activeInHierarchy) count++;
        }

        // 2. 统计 Scarecrow（防止它没继承 EnemyAI 导致漏算）
        Scarecrow[] scarecrows = FindObjectsOfType<Scarecrow>(true);
        foreach (var s in scarecrows)
        {
            if (s.GetComponent<EnemyAI>() == null && s.gameObject.activeInHierarchy)
                count++;
        }

        return count;
    }

    private void OnEnable()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.OnLanguageChanged += ForceUpdateUI;
    }

    private void OnDisable()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.OnLanguageChanged -= ForceUpdateUI;
    }

    void Update()
    {
        refreshTimer += Time.deltaTime;
        if (refreshTimer >= REFRESH_INTERVAL)
        {
            refreshTimer = 0f;
            UpdateUI();
        }
    }

    public void AddKill()
    {
        killedCount++;
        UpdateUI(true);

        if (killedCount >= totalEnemies && totalEnemies > 0)
        {
            Debug.Log("所有敌人已被击杀！");
            if (levelManager != null)
                levelManager.ShowVictoryPanel();
            else
            {
                levelManager = FindObjectOfType<UI_LevelManager>();
                if (levelManager != null)
                    levelManager.ShowVictoryPanel();
            }
        }
    }

    /// <summary>
    /// 由 UI_LevelManager 在加载关卡时调用
    /// </summary>
    public void ResetForNewLevel(int enemyCount)
    {
        // ★ 核心：不管 UI 传过来几，强行扫描一次场景真实数量
        // 如果真实场景里找到了 3 个，就以 3 为准；如果场景还在加载，才用传过来的值
        int realCount = CountActiveEnemiesInScene();

        if (realCount > 0)
            totalEnemies = realCount;
        else
            totalEnemies = enemyCount;

        killedCount = 0;
        UpdateUI(true);
    }

    private void ForceUpdateUI() => UpdateUI(true);

    void UpdateUI(bool forceUpdate = false)
    {
        if (killCountText == null) return;

        if (!forceUpdate && killedCount == lastKilledCount && totalEnemies == lastTotalEnemies)
            return;

        lastKilledCount = killedCount;
        lastTotalEnemies = totalEnemies;

        // 数据没准备好时，隐藏文本
        if (totalEnemies <= 0)
        {
            killCountText.text = "";
            return;
        }

        if (LocalizationManager.Instance != null)
        {
            string format = LocalizationManager.Instance.GetTranslation("hud.enemy_format");
            killCountText.text = string.Format(format, killedCount, totalEnemies);
        }
        else
        {
            killCountText.text = $"敌人：{killedCount} / {totalEnemies}";
        }
    }
}