using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using StarterAssets; // 引入玩家控制命名空间

public class HUDManager : MonoBehaviour
{
    [Header("血量条")]
    public Image healthFillImage;
    public Gradient healthColorGradient;

    [Header("耐力条")]
    public Image staminaFillImage;
    public Gradient staminaColorGradient;

    [Header("弹药与敌人计数")]
    public TextMeshProUGUI ammoText;
    public TextMeshProUGUI enemyText;

    [Header("准心 (全新逻辑)")]
    public RectTransform crosshairRect;
    public float baseCrosshairSize = 20f;    // 基础大小（对应“地上是1”）
    public float crosshairSmoothSpeed = 15f; // 平滑过渡速度

    [Header("受伤效果")]
    public CanvasGroup damageOverlay;
    public float damageFlashMaxAlpha = 0.5f;
    public float damageFlashDuration = 0.3f;
    public float lowHealthThreshold = 30f;
    public float lowHealthMaxAlpha = 0.25f;

    [Header("PlayerStatus脚本")]
    public PlayerStatus playerStatus;

    [Header("技能面板（占位）")]
    public GameObject skillPanel;
    public Image[] skillIcons;

    [Header("击中提示")]
    public Image hitMarkerImage;
    public float hitMarkerDuration = 0.2f;
    public float hitMarkerFadeInDuration = 0.15f;
    public Color normalHitColor = Color.yellow;
    public float normalHitScaleMultiplier = 1f;

    [Header("爆头提示增强")]
    public float headshotScaleMultiplier = 1.5f;
    public float headshotDurationMultiplier = 1.5f;
    public Color headshotColor = Color.red;

    private Coroutine hitMarkerCoroutine;

    [Header("显示子弹或投掷物数量和射击准心用到的变量")]
    public Gun currentGun;
    public Throwable currentThrowable;

    [Header("补给提示")]
    public CanvasGroup supplyPromptPanel;
    public TextMeshProUGUI supplyPromptText;
    public float supplyPromptFadeInDuration = 0.3f;
    public float supplyPromptStayDuration = 1.5f;
    public float supplyPromptFadeOutDuration = 0.5f;

    private float currentCrosshairSize;
    private Coroutine flashCoroutine;
    private Coroutine supplyPromptCoroutine;

    private int currentAmmo = 0;
    private int totalAmmo = 0;
    private int currentEnemy = 0;
    private int totalEnemy = 0;

    private string currentSupplyItemName;
    private int currentSupplyAmount;

    private float pollTimer = 0f;
    private const float POLL_INTERVAL = 1.0f;

    // ★ 全新准心逻辑变量
    private FirstPersonController fpsController;
    private int fireCount = 0;               // 当前开火叠加次数 (0-10)
    private float lastFireTime = -999f;      // 上次开火时间
    private const float FIRE_SPREAD_DECAY = 0.25f; // 停火多久后开始恢复准心
    private float jumpTimer = 0f;            // 跳跃瞬间计时器
    private bool lastGrounded = true;        // 记录上一帧的落地状态

    public static HUDManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    private void OnEnable()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.OnLanguageChanged += RefreshLocalization;
    }

    private void OnDisable()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.OnLanguageChanged -= RefreshLocalization;
    }

    void Start()
    {
        if (skillPanel != null) skillPanel.SetActive(false);

        if (hitMarkerImage != null)
        {
            Color c = hitMarkerImage.color;
            c.a = 0f;
            hitMarkerImage.color = c;
        }

        if (crosshairRect != null)
        {
            currentCrosshairSize = baseCrosshairSize;
            crosshairRect.sizeDelta = new Vector2(currentCrosshairSize, currentCrosshairSize);
        }

        if (damageOverlay != null)
            damageOverlay.alpha = 0f;

        if (supplyPromptPanel != null)
            supplyPromptPanel.alpha = 0f;

        if (playerStatus != null)
        {
            UpdateHealth(playerStatus.currentHealth, playerStatus.maxHealth);
            UpdateStamina(playerStatus.currentStamina, playerStatus.maxStamina);
            playerStatus.onHealthChanged += UpdateHealth;
            playerStatus.onStaminaChanged += UpdateStamina;
        }

        if (ammoText != null) ammoText.text = "";
        if (enemyText != null) enemyText.text = "";
    }

    void Update()
    {
        UpdateCrosshairNew();
        UpdateDamageOverlay();

        pollTimer += Time.deltaTime;
        if (pollTimer >= POLL_INTERVAL)
        {
            pollTimer = 0f;
            PollDataFallback();
        }
    }

    // ==================== ★ 全新准心逻辑 ====================
    private void UpdateCrosshairNew()
    {
        if (crosshairRect == null) return;

        // 1. 获取玩家控制器
        if (fpsController == null)
        {
            fpsController = FindObjectOfType<FirstPersonController>();
        }

        // 2. 计算基础倍率（跳跃/空中/蹲下/地上）
        float stateMultiplier = 1.0f;
        if (fpsController != null)
        {
            // 检测起跳瞬间（上一帧在地上，这一帧不在地上了）
            if (lastGrounded && !fpsController.Grounded)
            {
                jumpTimer = 0.15f; // 起跳瞬间给 0.15 秒的 2.0 倍率
            }
            lastGrounded = fpsController.Grounded;

            if (jumpTimer > 0f)
            {
                jumpTimer -= Time.deltaTime;
                stateMultiplier = 2.0f; // 起跳瞬间 2倍
            }
            else if (!fpsController.Grounded)
            {
                stateMultiplier = 1.5f; // 空中 1.5倍
            }
            else if (fpsController.IsCrouching)
            {
                stateMultiplier = 0.5f; // 蹲下 0.5倍
            }
            else
            {
                stateMultiplier = 1.0f; // 地上 1倍
            }
        }

        // 3. 计算开火恢复
        if (Time.time - lastFireTime > FIRE_SPREAD_DECAY)
        {
            fireCount = 0; // 超过 0.25 秒没开火，清零扩散
        }

        // 开火倍率：每层增加 5% (1 + 0.05 * 层数)
        float fireMultiplier = 1.0f + (fireCount * 0.05f);

        // 4. 计算最终大小 = 基础大小 * 状态倍率 * 开火倍率
        float targetSize = baseCrosshairSize * stateMultiplier * fireMultiplier;

        // 5. 平滑过渡并应用
        currentCrosshairSize = Mathf.Lerp(currentCrosshairSize, targetSize, Time.deltaTime * crosshairSmoothSpeed);
        crosshairRect.sizeDelta = new Vector2(currentCrosshairSize, currentCrosshairSize);
    }

    private void PollDataFallback()
    {
        if (currentGun == null && currentThrowable == null)
        {
            WeaponManager wm = FindObjectOfType<WeaponManager>();
            if (wm != null)
            {
                var item = wm.GetCurrentItem();
                if (item != null) SetCurrentWeapon(item);
            }
        }

        if (GameManager.Instance != null)
        {
            if (currentEnemy != GameManager.Instance.killedCount || totalEnemy != GameManager.Instance.totalEnemies)
                UpdateEnemyCount(GameManager.Instance.killedCount, GameManager.Instance.totalEnemies);
        }
    }

    private void RefreshLocalization()
    {
        FormatAndSetText(ammoText, "hud.ammo_format", currentAmmo, totalAmmo, $"弹药: {currentAmmo} / {totalAmmo}");
        FormatAndSetText(enemyText, "hud.enemy_format", currentEnemy, totalEnemy, $"敌人: {currentEnemy} / {totalEnemy}");
        if (supplyPromptPanel != null && supplyPromptPanel.alpha > 0.01f)
            FormatAndSetText(supplyPromptText, "hud.supply_prompt", currentSupplyItemName, currentSupplyAmount, $"获得 {currentSupplyItemName} x{currentSupplyAmount}");
    }

    private void FormatAndSetText(TextMeshProUGUI textComp, string key, object arg0, object arg1, string fallback)
    {
        if (textComp == null) return;

        if (arg1 is int total && total <= 0)
        {
            textComp.text = "";
            return;
        }

        if (LocalizationManager.Instance != null)
        {
            string format = LocalizationManager.Instance.GetTranslation(key);
            textComp.text = string.Format(format, arg0, arg1);
        }
        else
        {
            textComp.text = fallback;
        }
    }

    public void SetCurrentWeapon(Item item)
    {
        if (currentGun != null) currentGun.onAmmoChanged -= UpdateAmmo;
        if (currentThrowable != null) currentThrowable.onCountChanged -= UpdateThrowable;

        currentGun = null;
        currentThrowable = null;
        fireCount = 0; // 切枪时重置开火扩散

        if (item is Gun gun)
        {
            currentGun = gun;
            currentGun.onAmmoChanged += UpdateAmmo;
            UpdateAmmo(gun.CurrentAmmo, gun.TotalAmmo);
        }
        else if (item is Throwable throwable)
        {
            currentThrowable = throwable;
            currentThrowable.onCountChanged += UpdateThrowable;
            UpdateThrowable(throwable.currentCount, throwable.maxCount);
        }
    }

    void UpdateAmmo(int current, int total)
    {
        // ★ 核心修复：如果当前弹药变少了，说明开火了
        if (current < currentAmmo)
        {
            lastFireTime = Time.time;
            fireCount = Mathf.Min(fireCount + 1, 10); // 最多叠加10次
        }

        currentAmmo = current;
        totalAmmo = total;
        FormatAndSetText(ammoText, "hud.ammo_format", currentAmmo, totalAmmo, $"弹药: {currentAmmo} / {totalAmmo}");
    }

    void UpdateThrowable(int current, int max)
    {
        currentAmmo = current;
        totalAmmo = max;
        FormatAndSetText(ammoText, "hud.ammo_format", currentAmmo, totalAmmo, $"弹药: {currentAmmo} / {totalAmmo}");
    }

    public void UpdateEnemyCount(int current, int total)
    {
        currentEnemy = current;
        totalEnemy = total;
        FormatAndSetText(enemyText, "hud.enemy_format", currentEnemy, totalEnemy, $"敌人: {currentEnemy} / {totalEnemy}");
    }

    // ==================== 其他 UI ====================

    public void TriggerDamageFlash()
    {
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(FlashCoroutine());
    }

    IEnumerator FlashCoroutine()
    {
        if (damageOverlay == null) yield break;
        damageOverlay.alpha = damageFlashMaxAlpha;
        float elapsed = 0f;
        while (elapsed < damageFlashDuration)
        {
            elapsed += Time.deltaTime;
            damageOverlay.alpha = Mathf.Lerp(damageFlashMaxAlpha, 0f, elapsed / damageFlashDuration);
            yield return null;
        }
        damageOverlay.alpha = 0f;
        flashCoroutine = null;
    }

    void UpdateDamageOverlay()
    {
        if (damageOverlay == null || playerStatus == null) return;

        if (flashCoroutine == null && playerStatus.currentHealth < lowHealthThreshold && playerStatus.currentHealth > 0)
        {
            float t = 1f - (playerStatus.currentHealth / lowHealthThreshold);
            float targetAlpha = t * lowHealthMaxAlpha;
            damageOverlay.alpha = Mathf.Lerp(damageOverlay.alpha, targetAlpha, Time.deltaTime * 3f);
        }
        else if (flashCoroutine == null && playerStatus.currentHealth >= lowHealthThreshold)
        {
            damageOverlay.alpha = Mathf.Lerp(damageOverlay.alpha, 0f, Time.deltaTime * 3f);
        }
    }

    void UpdateHealth(float current, float max)
    {
        if (healthFillImage != null)
        {
            float fill = max > 0 ? current / max : 0f;
            healthFillImage.fillAmount = fill;
            if (healthColorGradient != null) healthFillImage.color = healthColorGradient.Evaluate(fill);
        }
    }

    void UpdateStamina(float current, float max)
    {
        if (staminaFillImage != null)
        {
            float fill = max > 0 ? current / max : 0f;
            staminaFillImage.fillAmount = fill;
            if (staminaColorGradient != null) staminaFillImage.color = staminaColorGradient.Evaluate(fill);
        }
    }

    public void ShowHitMarker() => ShowHitMarkerInternal(normalHitColor, normalHitScaleMultiplier, hitMarkerDuration);
    public void ShowHeadshotMarker() => ShowHitMarkerInternal(headshotColor, headshotScaleMultiplier, hitMarkerDuration * headshotDurationMultiplier);

    private void ShowHitMarkerInternal(Color color, float scaleMultiplier, float displayDuration)
    {
        if (hitMarkerImage == null) return;
        if (hitMarkerCoroutine != null) StopCoroutine(hitMarkerCoroutine);
        hitMarkerCoroutine = StartCoroutine(HitMarkerRoutine(color, scaleMultiplier, displayDuration));
    }

    IEnumerator HitMarkerRoutine(Color color, float scaleMultiplier, float displayDuration)
    {
        float currentCrosshairSize = crosshairRect != null ? crosshairRect.sizeDelta.x : 16f;
        float startScale = 0.8f * scaleMultiplier;
        float endScale = 1.2f * scaleMultiplier;
        float startAlpha = 0f;
        float endAlpha = 1f;

        hitMarkerImage.color = new Color(color.r, color.g, color.b, startAlpha);
        hitMarkerImage.rectTransform.sizeDelta = new Vector2(currentCrosshairSize * startScale, currentCrosshairSize * startScale);

        float elapsed = 0f;
        while (elapsed < hitMarkerFadeInDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / hitMarkerFadeInDuration);
            float currentScale = Mathf.Lerp(startScale, endScale, t);
            hitMarkerImage.rectTransform.sizeDelta = new Vector2(currentCrosshairSize * currentScale, currentCrosshairSize * currentScale);
            hitMarkerImage.color = new Color(color.r, color.g, color.b, Mathf.Lerp(startAlpha, endAlpha, t));
            yield return null;
        }

        hitMarkerImage.color = new Color(color.r, color.g, color.b, endAlpha);
        hitMarkerImage.rectTransform.sizeDelta = new Vector2(currentCrosshairSize * endScale, currentCrosshairSize * endScale);

        yield return new WaitForSeconds(displayDuration);
        hitMarkerImage.color = new Color(color.r, color.g, color.b, 0f);
    }

    public void ForceClearAllMarkers()
    {
        if (hitMarkerCoroutine != null) { StopCoroutine(hitMarkerCoroutine); hitMarkerCoroutine = null; }
        if (hitMarkerImage != null) { Color c = hitMarkerImage.color; c.a = 0f; hitMarkerImage.color = c; }
        if (flashCoroutine != null) { StopCoroutine(flashCoroutine); flashCoroutine = null; }
        if (damageOverlay != null) damageOverlay.alpha = 0f;
    }

    public void ShowSupplyPrompt(string itemName, int amount)
    {
        if (supplyPromptPanel == null || supplyPromptText == null) return;
        currentSupplyItemName = itemName;
        currentSupplyAmount = amount;
        FormatAndSetText(supplyPromptText, "hud.supply_prompt", currentSupplyItemName, currentSupplyAmount, $"获得 {currentSupplyItemName} x{currentSupplyAmount}");
        if (supplyPromptCoroutine != null) StopCoroutine(supplyPromptCoroutine);
        supplyPromptCoroutine = StartCoroutine(SupplyPromptRoutine());
    }

    IEnumerator SupplyPromptRoutine()
    {
        float elapsed = 0f;
        while (elapsed < supplyPromptFadeInDuration)
        {
            elapsed += Time.deltaTime;
            supplyPromptPanel.alpha = Mathf.Clamp01(elapsed / supplyPromptFadeInDuration);
            yield return null;
        }
        supplyPromptPanel.alpha = 1f;
        yield return new WaitForSeconds(supplyPromptStayDuration);
        elapsed = 0f;
        while (elapsed < supplyPromptFadeOutDuration)
        {
            elapsed += Time.deltaTime;
            supplyPromptPanel.alpha = 1f - Mathf.Clamp01(elapsed / supplyPromptFadeOutDuration);
            yield return null;
        }
        supplyPromptPanel.alpha = 0f;
        supplyPromptCoroutine = null;
    }
}