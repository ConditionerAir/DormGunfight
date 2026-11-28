using StarterAssets;
using System;
using UnityEngine;

public class PlayerStatus : MonoBehaviour
{
    [Header("血量")]
    public float maxHealth = 100f;
    public float currentHealth;
    public event Action<float, float> onHealthChanged;

    [Header("耐力")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaDrainSprint = 15f;
    public float staminaDrainJump = 20f;
    public float staminaRecover = 10f;
    public float staminaRecoverDelay = 0.5f;
    public event Action<float, float> onStaminaChanged;

    [Header("Hud")]
    public HUDManager hudmanger;
    [Header("玩家控制器")]
    public StarterAssets.FirstPersonController fpsController;
    private float staminaRecoverTimer;
    private bool isDead;

    //  缓存 FirstPersonController 引用
    

    void Start()
    {
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        onHealthChanged?.Invoke(currentHealth, maxHealth);
        onStaminaChanged?.Invoke(currentStamina, maxStamina);

        // ★ 获取 FirstPersonController
        fpsController = GetComponent<StarterAssets.FirstPersonController>();
    }

    void Update()
    {
        if (isDead) return;

        if (staminaRecoverTimer > 0f)
        {
            staminaRecoverTimer -= Time.deltaTime;
        }
        else if (currentStamina <= maxStamina)
        {
            currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRecover * Time.deltaTime);
            onStaminaChanged?.Invoke(currentStamina, maxStamina);
        }
    }

    public void TakeDamage(float damage)
    {
        if (isDead) return;
        currentHealth = Mathf.Max(0f, currentHealth - damage);
        hudmanger?.TriggerDamageFlash();
        onHealthChanged?.Invoke(currentHealth, maxHealth);
        if (currentHealth <= 0f) Die();
    }

    public void Heal(float amount)
    {
        if (isDead) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        onHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public bool ConsumeStamina(float amount)
    {
        if (currentStamina >= amount)
        {
            currentStamina -= amount;
            staminaRecoverTimer = staminaRecoverDelay;
            onStaminaChanged?.Invoke(currentStamina, maxStamina);
            return true;
        }
        return false;
    }

    public bool HasStamina(float amount) => currentStamina >= amount;

    public void ResetPlayer()
    {
        isDead = false;
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        staminaRecoverTimer = 0f;

        // 恢复玩家输入
        StarterAssetsInputs input = GetComponent<StarterAssetsInputs>();
        if (input != null)
            input.enabled = true;

        // 恢复玩家控制
        if (fpsController != null)
            fpsController.enabled = true;

        onHealthChanged?.Invoke(currentHealth, maxHealth);
        onStaminaChanged?.Invoke(currentStamina, maxStamina);
    }
    void Die()
    {
        isDead = true;
        // 强制清理所有动态 UI 效果（击中提示、受伤闪红等）
        if (HUDManager.Instance != null)
            HUDManager.Instance.ForceClearAllMarkers();
        // 禁用玩家移动和视角控制
        if (fpsController != null)
            fpsController.enabled = false;
        // 禁用玩家输入（包括开火、投掷、换弹等），防止死后还能开枪
        // 实现方式：直接禁用 StarterAssetsInputs 组件，所有输入读取返回默认值
        StarterAssetsInputs input = GetComponent<StarterAssetsInputs>();
        if (input != null)
            input.enabled = false;
        // 找到 LevelManager 并显示死亡面板
        UI_LevelManager levelManager = FindObjectOfType<UI_LevelManager>();
        if (levelManager != null)
            levelManager.ShowDeathPanel();
    }
}