using UnityEngine;

/// <summary>
/// 敌人技能基类：所有特殊技能（毒气弹、冲刺等）都应继承此类。
/// 通过 CanActivate() 检查条件，Activate() 执行技能，OnUpdate() 每帧由敌人AI调用。
/// </summary>
public abstract class EnemySkill : MonoBehaviour
{
    public float cooldown = 5f;             // 技能冷却时间
    protected float cooldownTimer;          // 当前冷却剩余时间
    public bool IsOnCooldown => cooldownTimer > 0f;

    /// <summary> 技能是否正在执行中（例如播放动画期间） </summary>
    public bool IsActive { get; protected set; }

    /// <summary> 投掷技能通常需要禁止同时开枪 </summary>
    public bool ShouldDisableShooting => IsActive;

    protected EnemyAI owner;

    protected virtual void Awake()
    {
        owner = GetComponent<EnemyAI>();
    }

    protected virtual void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;
    }

    /// <summary> 检查技能是否可以激活（由敌人AI调用） </summary>
    public virtual bool CanActivate()
    {
        return !IsOnCooldown && !IsActive && owner != null;
    }

    /// <summary> 激活技能（由敌人AI调用） </summary>
    public abstract void Activate();

    /// <summary> 每帧更新（由敌人AI在Update中调用） </summary>
    public virtual void OnUpdate() { }
}