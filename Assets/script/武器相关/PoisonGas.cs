using StarterAssets;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 毒气区域脚本：在指定位置生成盒形毒气区域，对范围内目标造成持续伤害和减速。
/// 离开范围后减速立刻恢复，伤害停止后或物体销毁时也会自动恢复所有减速。
/// </summary>
public class PoisonGasZone : MonoBehaviour
{
    [Header("伤害参数")]
    public float damagePerTick = 5f;            // 每次伤害跳多少
    public float tickInterval = 0.5f;           // 伤害间隔（秒）
    public LayerMask targetLayers;              // 可被伤害的层（敌人、玩家）
    public LayerMask obstacleMask;              // 阻挡毒气的障碍物层（墙壁等），当前未使用视线检测

    [Header("减速参数")]
    public float slowMultiplier = 0.5f;         // 减速倍率，0.5 = 减速50%

    [Header("范围")]
    public Vector3 gasAreaSize = new Vector3(4f, 2f, 4f);  // 盒形范围的长宽高

    [Header("时间参数")]
    public float gasLifetime = 8f;              // 毒气总持续时间（秒）
    public float particleStartDelay = 0.3f;     // 粒子效果启动延迟
    public float damageStartDelay = 0.6f;       // 伤害开始延迟（晚于粒子启动）
    public float damageEndBefore = 0.4f;        // 伤害提前结束时间（早于粒子消失）

    [Header("特效")]
    public GameObject gasParticlePrefab;         // 毒气粒子特效预制体
    public float particleScale = 3f;            // 粒子缩放大小

    [Header("音效")]
    public AudioClip gasLeakSound;              // 泄气音效（循环播放）
    public float soundFadeInDuration = 0.5f;    // 音效淡入时长
    public float soundFadeOutDuration = 0.5f;   // 音效淡出时长
    public float maxVolume = 0.8f;              // 最大音量

    // 内部状态
    private bool damageEnabled = false;                     // 伤害是否已启用
    private GameObject activeParticle;                      // 当前播放的粒子实例
    private AudioSource audioSource;                        // 音效组件
    private Coroutine damageCoroutine;                      // 伤害协程引用，用于停止
    private HashSet<FirstPersonController> slowedPlayers = new HashSet<FirstPersonController>(); // 被此毒气减速的玩家集合

    /// <summary>
    /// 初始化音效、粒子、伤害和销毁逻辑。
    /// 实现方式：延迟调用粒子、音效和伤害，通过 Invoke 控制时间轴，
    /// 并在 gasLifetime 后销毁整个物体。
    /// </summary>
    void Start()
    {
        // 获取或添加音效组件，设为循环播放、3D音效，初始静音
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.clip = gasLeakSound;
        audioSource.loop = true;
        audioSource.volume = 0f;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = gasAreaSize.magnitude;
        audioSource.playOnAwake = false;

        // 生成毒气粒子特效，方向朝世界坐标上方
        if (gasParticlePrefab != null)
        {
            activeParticle = Instantiate(gasParticlePrefab, transform.position, Quaternion.Euler(-90f, 0, 0), transform);
            activeParticle.transform.localScale = Vector3.one * particleScale;
        }
        else
        {
            // 尝试从子物体获取已有的粒子系统
            ParticleSystem ps = GetComponentInChildren<ParticleSystem>();
            if (ps != null) activeParticle = ps.gameObject;
        }

        // 延迟启动粒子特效
        if (activeParticle != null)
        {
            activeParticle.SetActive(false);
            Invoke(nameof(StartParticle), particleStartDelay);
        }

        // 延迟启动音效（淡入）和伤害
        Invoke(nameof(StartSound), particleStartDelay);
        Invoke(nameof(EnableDamage), damageStartDelay);

        // 计算伤害提前结束的时间点，并安排停止伤害和音效
        float damageEndTime = gasLifetime - damageEndBefore;
        if (damageEndTime > damageStartDelay)
            Invoke(nameof(DisableDamage), damageEndTime);

        // 总生命周期结束后销毁物体
        Destroy(gameObject, gasLifetime);
    }

    /// <summary>
    /// 物体被销毁时，确保恢复所有被减速的玩家，并停止伤害协程。
    /// 实现方式：遍历 slowedPlayers 集合，将每个玩家的 speedMultiplier 设回 1。
    /// </summary>
    void OnDestroy()
    {
        RestoreAllSlowedPlayers();
        if (damageCoroutine != null)
            StopCoroutine(damageCoroutine);
    }

    /// <summary>
    /// 激活粒子特效。
    /// </summary>
    void StartParticle()
    {
        if (activeParticle != null)
            activeParticle.SetActive(true);
    }

    /// <summary>
    /// 启动泄气音效，带淡入效果。
    /// </summary>
    void StartSound()
    {
        if (gasLeakSound == null) return;
        audioSource.Play();
        StartCoroutine(FadeSound(true, soundFadeInDuration));
    }

    /// <summary>
    /// 停止泄气音效，带淡出效果。
    /// </summary>
    void StopSound()
    {
        if (gasLeakSound == null) return;
        StartCoroutine(FadeSound(false, soundFadeOutDuration));
    }

    /// <summary>
    /// 音效淡入/淡出协程：控制音量的平滑过渡。
    /// </summary>
    System.Collections.IEnumerator FadeSound(bool fadeIn, float duration)
    {
        float startVolume = fadeIn ? 0f : maxVolume;
        float endVolume = fadeIn ? maxVolume : 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(startVolume, endVolume, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        audioSource.volume = endVolume;
        if (!fadeIn) audioSource.Stop();
    }

    /// <summary>
    /// 启用伤害判定，启动伤害协程。
    /// </summary>
    void EnableDamage()
    {
        damageEnabled = true;
        damageCoroutine = StartCoroutine(DamageRoutine());
    }

    /// <summary>
    /// 停止伤害判定，停止协程、音效，并恢复所有减速。
    /// </summary>
    void DisableDamage()
    {
        damageEnabled = false;
        if (damageCoroutine != null)
        {
            StopCoroutine(damageCoroutine);
            damageCoroutine = null;
        }
        StopSound();
        RestoreAllSlowedPlayers();
    }

    /// <summary>
    /// 伤害协程：每隔 tickInterval 秒，对盒形范围内的所有有效目标造成一次伤害，
    /// 并对玩家施加减速。离开范围的玩家立刻恢复速度。
    /// 实现方式：使用 Physics.OverlapBox 检测盒形区域，区域中心向上偏移一半高度，
    /// 旋转锁定为 Quaternion.identity 保持水平。用 HashSet 跟踪当前被减速的玩家，
    /// 不在范围内的立即恢复。
    /// </summary>
    System.Collections.IEnumerator DamageRoutine()
    {
        while (damageEnabled)
        {
            // 检测中心点向上偏移一半高度，使判定范围从烟雾弹位置向上延伸
            Vector3 detectionCenter = transform.position + Vector3.up * (gasAreaSize.y * 0.5f);
            Collider[] hits = Physics.OverlapBox(detectionCenter, gasAreaSize * 0.5f, Quaternion.identity, targetLayers);

            HashSet<GameObject> processedTargets = new HashSet<GameObject>();
            HashSet<FirstPersonController> currentInRange = new HashSet<FirstPersonController>();

            foreach (Collider hit in hits)
            {
                if (processedTargets.Contains(hit.gameObject))
                    continue;
                processedTargets.Add(hit.gameObject);

                // 造成伤害
                ApplyDamageToTarget(hit.gameObject);

                // 检查是否是玩家，施加减速
                PlayerStatus player = hit.GetComponent<PlayerStatus>();
                if (player == null) player = hit.GetComponentInParent<PlayerStatus>();
                if (player != null)
                {
                    FirstPersonController fps = player.GetComponent<FirstPersonController>();
                    if (fps != null)
                    {
                        fps.speedMultiplier = slowMultiplier;
                        currentInRange.Add(fps);
                        slowedPlayers.Add(fps);
                    }
                }
            }

            // 恢复不在当前范围内的玩家速度
            List<FirstPersonController> toRestore = new List<FirstPersonController>();
            foreach (var slowedPlayer in slowedPlayers)
            {
                if (!currentInRange.Contains(slowedPlayer))
                {
                    slowedPlayer.speedMultiplier = 1f;
                    toRestore.Add(slowedPlayer);
                }
            }
            foreach (var p in toRestore)
                slowedPlayers.Remove(p);

            yield return new WaitForSeconds(tickInterval);
        }
    }

    /// <summary>
    /// 对目标造成伤害，优先检测敌人，再检测玩家。
    /// </summary>
    void ApplyDamageToTarget(GameObject target)
    {
        EnemyAI enemy = target.GetComponent<EnemyAI>();
        if (enemy != null)
        {
            enemy.TakeDamage(damagePerTick);
            return;
        }

        PlayerStatus player = target.GetComponent<PlayerStatus>();
        if (player == null) player = target.GetComponentInParent<PlayerStatus>();
        if (player != null)
        {
            player.TakeDamage(damagePerTick);
        }
    }

    /// <summary>
    /// 恢复所有被此毒气弹减速的玩家速度。
    /// 实现方式：遍历 slowedPlayers 集合，逐一恢复 speedMultiplier 为 1，然后清空集合。
    /// </summary>
    private void RestoreAllSlowedPlayers()
    {
        foreach (var fps in slowedPlayers)
        {
            if (fps != null)
                fps.speedMultiplier = 1f;
        }
        slowedPlayers.Clear();
    }

    /// <summary>
    /// 在编辑器中可视化毒气盒形范围，中心点向上偏移以匹配实际检测区域，
    /// 旋转锁定为 Quaternion.identity 保持水平。
    /// </summary>
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 detectionCenter = transform.position + Vector3.up * (gasAreaSize.y * 0.5f);
        Gizmos.matrix = Matrix4x4.TRS(detectionCenter, Quaternion.identity, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, gasAreaSize);
    }
}