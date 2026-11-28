using StarterAssets;
using UnityEngine;
using System.Collections.Generic;

public class ChannelAoeSkill : EnemySkill
{
    [Header("触发距离")]
    public float activationRange = 8f;

    [Header("伤害参数")]
    public float aoeRadius = 5f;
    public float damagePerTick = 15f;
    public float tickInterval = 0.5f;
    public LayerMask targetLayers;

    [Header("时间参数")]
    public float channelDuration = 2f;
    public float damageDuration = 4f;

    [Header("减速参数")]
    public float slowMultiplier = 0.3f;

    [Header("音效(audioSource你手动赋值防止动态赋值到脚步声的AudioSource)")]
    public AudioClip[] skillMusicClips;
    public AudioSource audioSource;
    [Header("特效")]
    public ParticleSystem skillParticle;

    [Header("动画")]
    public string skillLayerName = "SkillLayer";
    public string channelTrigger = "Channel";
    public string damageTrigger = "Damage";
    public float layerWeightTransitionSpeed = 5f;

    private int skillLayerIndex = -1;

    // 记录当前被减速的玩家，用于离开范围时恢复速度
    private HashSet<FirstPersonController> slowedPlayers = new HashSet<FirstPersonController>();

    protected override void Awake()
    {
        base.Awake();
        audioSource.loop = false;
        audioSource.playOnAwake = false;

        if (owner != null && owner.animator != null)
        {
            skillLayerIndex = owner.animator.GetLayerIndex(skillLayerName);
            if (skillLayerIndex == -1)
                Debug.LogWarning($"Animator 中没有名为 '{skillLayerName}' 的层，请检查 Animator Controller 配置。");
        }
    }

    protected override void Update()
    {
        base.Update();
    }

    public override bool CanActivate()
    {
        if (!base.CanActivate()) return false;
        if (owner == null || owner.player == null) return false;

        float dist = Vector3.Distance(transform.position, owner.player.position);
        return dist <= activationRange && owner.CanSeePlayer();
    }

    public override void Activate()
    {
        IsActive = true;
        cooldownTimer = cooldown;

        if (skillParticle != null)
            skillParticle.Play();

        // 通过 EnemyAI 的公共字段禁止移动
        if (owner != null)
            owner.isMovementDisabled = true;

        StartCoroutine(ExecuteSkill());
    }

    System.Collections.IEnumerator ExecuteSkill()
    {
       

        yield return StartCoroutine(TransitionLayerWeight(0f, 1f, 0.3f));

        if (owner.animator != null && !string.IsNullOrEmpty(channelTrigger))
            owner.animator.SetTrigger(channelTrigger);

        if (skillMusicClips != null && skillMusicClips.Length > 0)
        {
            int randomIndex = Random.Range(0, skillMusicClips.Length);
            audioSource.clip = skillMusicClips[randomIndex];
            audioSource.Play();
        }

        yield return new WaitForSeconds(channelDuration);

       
        if (owner.animator != null && !string.IsNullOrEmpty(damageTrigger))
            owner.animator.SetTrigger(damageTrigger);

        float damageEndTime = Time.time + damageDuration;
        while (Time.time < damageEndTime)
        {
            ApplyAoeDamageAndSlow();
            yield return new WaitForSeconds(tickInterval);
        }

        // 技能结束，停止粒子、音乐，恢复所有剩余减速
     
        IsActive = false;

        if (skillParticle != null && skillParticle.isPlaying)
            skillParticle.Stop();

        yield return StartCoroutine(TransitionLayerWeight(1f, 0f, 0.3f));

        if (audioSource.isPlaying)
            audioSource.Stop();

        // 恢复所有被减速的玩家
        RestoreAllSlowedPlayers();
        // 技能结束，恢复移动
        if (owner != null)
            owner.isMovementDisabled = false;
        if (owner != null && owner.agent != null && !owner.isDead)
            owner.agent.isStopped = false;
    }

    System.Collections.IEnumerator TransitionLayerWeight(float from, float to, float duration)
    {
        if (skillLayerIndex == -1) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float weight = Mathf.Lerp(from, to, t);
            owner.animator.SetLayerWeight(skillLayerIndex, weight);
            yield return null;
        }
        owner.animator.SetLayerWeight(skillLayerIndex, to);
    }

    private void ApplyAoeDamageAndSlow()
    {
        if (owner == null) return;

        Collider[] hits = Physics.OverlapSphere(transform.position, aoeRadius, targetLayers);
        HashSet<FirstPersonController> currentInRange = new HashSet<FirstPersonController>();

        // 对当前范围内的玩家造成伤害并施加减速
        foreach (Collider hit in hits)
        {
            PlayerStatus player = hit.GetComponent<PlayerStatus>();
            if (player == null) player = hit.GetComponentInParent<PlayerStatus>();
            if (player != null)
            {
                player.TakeDamage(damagePerTick);

                FirstPersonController fps = player.GetComponent<FirstPersonController>();
                if (fps != null)
                {
                    fps.speedMultiplier = slowMultiplier;
                    currentInRange.Add(fps);
                    slowedPlayers.Add(fps);  // 加入已减速集合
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
        // 从集合中移除已恢复的玩家
        foreach (var p in toRestore)
            slowedPlayers.Remove(p);
    }

    private void RestoreAllSlowedPlayers()
    {
        foreach (var fps in slowedPlayers)
        {
            if (fps != null)
                fps.speedMultiplier = 1f;
        }
        slowedPlayers.Clear();
    }

    void OnDestroy()
    {
        RestoreAllSlowedPlayers();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, aoeRadius);
    }
}