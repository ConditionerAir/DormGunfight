using UnityEngine;

/// <summary>
/// 投掷毒气弹技能：在距离玩家一定范围时投掷毒气弹，播放投掷动画，期间不攻击。
/// 实现方式：通过独立的动画层播放投掷动作，投掷期间该层权重为1，结束后权重归零。
/// </summary>
public class ThrowGasGrenadeSkill : EnemySkill
{
    [Header("投掷距离")]
    public float minThrowDistance = 8f;         // 开始投掷的最小距离
    public float maxThrowDistance = 15f;        // 最远投掷距离

    [Header("投掷物")]
    public GameObject gasGrenadePrefab;         // 毒气弹预制体
    public Transform throwPoint;                // 投掷出手点（如右手骨骼）
    public float throwForce = 12f;
    public float fuseTime = 2f;                 // 毒气弹引爆时间

    [Header("动画")]
    public string throwLayerName = "ThrowLayer";   // Animator 中投掷动画层名称
    public string throwTrigger = "Throw";          // Animator 中投掷动作的 Trigger 名称
    public float animationDuration = 1.2f;         // 投掷动画总时长（用于锁定技能状态）
    public float throwLayerWeightTransitionSpeed = 5f; // 权重过渡速度

    // 内部状态
    private int throwLayerIndex = -1;           // 投掷动画层的索引
    private float currentThrowLayerWeight;      // 当前投掷层权重（用于平滑过渡）

    protected override void Awake()
    {
        base.Awake();
        // 获取投掷动画层索引
        if (owner != null && owner.animator != null)
        {
            throwLayerIndex = owner.animator.GetLayerIndex(throwLayerName);
            if (throwLayerIndex == -1)
                Debug.LogWarning($"Animator 中没有名为 '{throwLayerName}' 的层，请检查 Animator Controller 配置。");
        }
    }

    /// <summary>
    /// 检查技能是否可以激活：冷却结束、距离合适、且能看到玩家。
    /// </summary>
    public override bool CanActivate()
    {
        if (!base.CanActivate())
            return false;
        if (owner == null || owner.player == null)
            return false;

        float dist = Vector3.Distance(transform.position, owner.player.position);
        return dist >= minThrowDistance && dist <= maxThrowDistance && owner.CanSeePlayer();
    }

    /// <summary>
    /// 激活技能：设置冷却，触发动画，启动投掷协程。
    /// </summary>
    public override void Activate()
    {
        IsActive = true;
        cooldownTimer = cooldown;

        // 触发投掷动画的 Trigger
        if (owner.animator != null)
            owner.animator.SetTrigger(throwTrigger);

        // 启动投掷协程，负责生成毒气弹和结束技能
        StartCoroutine(ExecuteThrow());
    }

    /// <summary>
    /// 投掷协程：在动画中间生成毒气弹，在动画结束后关闭技能。
    /// 同时负责平滑过渡投掷动画层的权重。
    /// </summary>
    System.Collections.IEnumerator ExecuteThrow()
    {
        float halfDuration = animationDuration * 0.5f;

        // 前半段：平滑增加投掷层权重到 1（同时播放投掷动画）
        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float targetWeight = Mathf.Clamp01(elapsed / halfDuration);
            SetThrowLayerWeight(targetWeight);
            yield return null;
        }
        SetThrowLayerWeight(1f);

        // 在动画中点生成毒气弹（模拟出手时机）
        if (gasGrenadePrefab != null && throwPoint != null)
        {
            Vector3 targetDir = (owner.player.position - throwPoint.position).normalized;
            GameObject grenade = Instantiate(gasGrenadePrefab, throwPoint.position, Quaternion.LookRotation(targetDir));
            Rigidbody rb = grenade.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = targetDir * throwForce;
                // 设置引爆时间
                Grenade grenadeScript = grenade.GetComponent<Grenade>();
                if (grenadeScript != null)
                    grenadeScript.fuseTime = fuseTime;
            }
        }

        // 后半段：平滑减少投掷层权重到 0（动画播完回到基础层）
        elapsed = 0f;
        float remainingDuration = animationDuration - halfDuration;
        while (elapsed < remainingDuration)
        {
            elapsed += Time.deltaTime;
            float targetWeight = 1f - Mathf.Clamp01(elapsed / remainingDuration);
            SetThrowLayerWeight(targetWeight);
            yield return null;
        }
        SetThrowLayerWeight(0f);

        // 技能结束
        IsActive = false;
    }

    /// <summary>
    /// 设置投掷动画层的权重。
    /// </summary>
    private void SetThrowLayerWeight(float weight)
    {
        if (throwLayerIndex != -1 && owner.animator != null)
        {
            owner.animator.SetLayerWeight(throwLayerIndex, weight);
        }
        currentThrowLayerWeight = weight;
    }
}