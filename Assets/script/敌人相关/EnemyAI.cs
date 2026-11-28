using UnityEngine;
using UnityEngine.AI;

public enum EnemyState
{
    Idle,
    Patrol,
    Investigate,
    Chase,
    Attack
}

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("子弹瞄准点和视觉检测点的玩家位置")]
    public Transform player;
    public StarterAssets.FirstPersonController playerController;
    [Header("基础属性")]
    public float maxHealth = 100f;      // 最大血量
    private float currentHealth;        // 当前血量

    [Header("视觉感知")]
    public float sightRange = 15f;
    public float attackRange = 10f;
    public LayerMask obstacleMask;

    [Header("攻击")]
    public float fireRate = 0.5f;
    public GameObject bulletPrefab;
    public Transform muzzlePoint;
    public float bulletSpeed = 100f;
    public float damage = 10f;
    public float spreadAngle = 2f;
    public AudioClip fireSound;
    [Header("爆头伤害倍数")]
    public float headshotMultiplier = 2.5f;         // 爆头伤害倍数，击中头部时伤害乘以这个值
    [Header("攻击时移动")]
    public bool moveWhileAttacking = true;
    public float attackMoveInterval = 3f;
    public float attackMoveRange = 4f;

    [Header("巡逻")]
    public Transform[] patrolPoints;
    public float waitAtPoint = 2f;

    [Header("听觉感知")]
    public float hearingBaseRange = 10f;
    public float hearingWalkingMultiplier = 1.5f;
    public float hearingRunMultiplier = 2f;
    public float hearingJumpMultiplier = 3f;
    public float hearingInvestigateTime = 4f;

    [Header("脚步声")]
    public AudioSource audioSource;
    public AudioClip[] walkSounds;
    public float walkStepInterval = 0.55f;
    [Range(0f, 1f)] public float walkVolume = 0.6f;

    public AudioClip[] runSounds;
    public float runStepInterval = 0.35f;
    [Range(0f, 1f)] public float runVolume = 1.0f;

    public float runSpeedThreshold = 3.5f;

    [Header("动画")]
    public Animator animator;
    public string speedParameter = "Speed";
    public string deathTrigger = "Death";
    [Tooltip("攻击层名称")]
    public string attackLayerName = "AttackLayer";

    [Header("持枪状态")]
    [Tooltip("丢失目标后持枪保持的时间（秒）")]
    public float gunPutAwayDelay = 2.5f;

    [Header("死亡设置(数值为0尸体永不消失)(最好不要消失怕技能协程没执行完敌人就没了)")]
    public float corpseLifetime = 0f;               // 0 = 永不消失
    [Header("掉落子弹箱相关")]
    public GameObject ammoCratePrefab;
    public float dropChance;
    [Header("该数值影响向上的程度")]
    public float ejectionUpwardModifier;
    [Header("抛射力度")]
    public float ejectionForce;
    [Header("抛射后物体旋转速度")]
    public float ejectionTorque;
    [Header("敌人技能")]
    public EnemySkill[] skills;
    [Header("导航系统")]
    public NavMeshAgent agent;
    [Header("是否死亡(为了ChannelAoeSkill脚本用了public)")]
    public bool isDead;
    [Header("外部技能脚本控制")]
    public bool isMovementDisabled = false;   // 外部技能脚本控制，为 true 时强制停止一切移动
    // 内部组件
    private EnemyState currentState = EnemyState.Idle;
    private float nextFireTime;
    private float waitTimer;
    

    private Vector3 investigatePosition;
    private float investigateTimer;
    // 记录关卡加载时的初始位置和朝向，用于重置时瞬移回出生点
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;

    private float stepTimer;//脚步声触发间隔

    private int attackLayerIndex = -1;
    private bool isHoldingGun = false;
    private float gunHoldTimer = 0f;

    private float attackMoveTimer = 0f;
    private bool isMovingToNewPosition = false;

    private float currentAnimSpeed = 0f;
    private float animSpeedSmoothVelocity = 0f;

    void Start()
    {
        currentHealth = maxHealth;      // 初始化血量

        agent = GetComponent<NavMeshAgent>();

        // 记录出生点用于后续复位
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;


        skills = GetComponents<EnemySkill>();

        if (playerController == null)
            playerController = player.GetComponent<StarterAssets.FirstPersonController>();//现在自身获取对应组件
        if (playerController == null)
            playerController = player.GetComponentInParent<StarterAssets.FirstPersonController>();//如果自身没找到在父物体里寻找

        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator != null)
            attackLayerIndex = animator.GetLayerIndex(attackLayerName);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) 
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1.0f;
        stepTimer = 0f;

        if (patrolPoints.Length > 0)
        {
            currentState = EnemyState.Patrol;
            GoToRandomPatrolPoint();
        }
        else
        {
            currentState = EnemyState.Idle;
        }
    }

    void Update()
    {
        if (isDead) return;
        if (player.gameObject.activeSelf == false)
            return;
        if (playerController != null && !playerController.enabled)
        {
            if (agent != null && !agent.isStopped)
                agent.isStopped = true;
                UpdateAnimatorSpeed(0f);
                SetAttackLayerWeight(0f);
            return;
        }

        bool canSee = CanSeePlayer();
        float distToPlayer = Vector3.Distance(transform.position, player.position);
        float noiseLevel = GetPlayerNoiseLevel();
        float hearingRange = hearingBaseRange * noiseLevel;

        // 状态切换：根据视觉感知、与玩家的距离、听觉感知以及当前状态，决定敌人的下一个行为状态。
        // 实现逻辑：优先级从高到低依次为 攻击 > 追击 > 丢失视野调查 > 听觉调查 > 调查结束返回。

        // 条件：能看到玩家 且 玩家在攻击范围内，进入攻击状态，站定射击或移动射击。
        if (canSee && distToPlayer <= attackRange)
        {
            currentState = EnemyState.Attack;
        }
        // 条件：能看到玩家 但 玩家超出攻击范围，进入追击状态，朝玩家移动。
        else if (canSee && distToPlayer > attackRange)
        {
            currentState = EnemyState.Chase;
        }
        // 正在攻击或追击时丢失玩家视野，前往最后出现的位置进行调查。
        // 实现方式：记录玩家当前位置作为调查目标，设置调查计时器，进入调查状态。
        // 这样敌人在丢失视野后不会立刻返回巡逻，而是会搜索玩家最后出现的位置，行为更真实。
        else if (currentState == EnemyState.Attack || currentState == EnemyState.Chase)
        {
            // 有巡逻点时进入调查，没有巡逻点则原地待机。
            if (patrolPoints.Length > 0)
            {
                // 记录声音发生的位置（就是玩家最后出现的位置），用于导航目标。
                investigatePosition = player.position;
                // 设置调查持续时间，使用听觉调查的时长参数。
                investigateTimer = hearingInvestigateTime;
                // 进入调查状态。
                currentState = EnemyState.Investigate;
            }
            else
            {
                // 没有巡逻点的敌人原地待机。
                currentState = EnemyState.Idle;
            }
        }
        // 听觉感知：听到玩家发出的声音，且声音等级足够大时，前往声源位置调查。
        // 实现方式：通过玩家当前噪音等级计算听觉范围，当玩家在此范围内且声音足够大时触发调查。
        else if (distToPlayer <= hearingRange && noiseLevel >= 1.0f)
        {
            // 如果当前已经不在调查状态，才重新设置调查目标，避免覆盖正在进行的调查。
            if (currentState != EnemyState.Investigate)
            {
                // 记录声源位置作为调查目标。
                investigatePosition = player.position;
                // 设置调查持续时间。
                investigateTimer = hearingInvestigateTime;
                // 进入调查状态。
                currentState = EnemyState.Investigate;
            }
        }
        // 调查状态结束条件：调查计时器耗尽 或 玩家跑出听觉范围，返回巡逻或待机。
        else if (currentState == EnemyState.Investigate)
        {
            // 调查时间到了还没发现玩家，或者玩家已经跑远了，结束调查。
            if (investigateTimer <= 0f || distToPlayer > hearingRange)
                // 有巡逻点则返回巡逻，没有则待机。
                currentState = (patrolPoints.Length > 0) ? EnemyState.Patrol : EnemyState.Idle;
        }

        bool wantToHoldGun = (currentState == EnemyState.Chase ||
                              currentState == EnemyState.Attack ||
                              currentState == EnemyState.Investigate);
        UpdateGunState(wantToHoldGun);

        switch (currentState)
        {
            case EnemyState.Idle: Idle(); break;
            case EnemyState.Patrol: Patrol(); break;
            case EnemyState.Investigate: Investigate(); break;
            case EnemyState.Chase: Chase(); break;
            case EnemyState.Attack: Attack(); break;
        }

        foreach(var skill in skills)
        {
            skill.OnUpdate();//对所以的技能进行每帧调用(不管他有没有每帧更新的代码)
        }

        float currentSpeed = agent.velocity.magnitude;
        float normalizedSpeed = 0f;
        if (currentSpeed > runSpeedThreshold)
            normalizedSpeed = 1f;
        else if (currentSpeed > 0.1f)
            normalizedSpeed = 0.5f;
        UpdateAnimatorSpeed(normalizedSpeed);
        UpdateFootstep();
    }

    // ==================== 持枪状态控制 ====================
    void UpdateGunState(bool wantToHold)
    {
        if (wantToHold)
        {
            isHoldingGun = true;
            gunHoldTimer = gunPutAwayDelay;
        }
        else
        {
            if (isHoldingGun)
            {
                gunHoldTimer -= Time.deltaTime;
                if (gunHoldTimer <= 0f)
                    isHoldingGun = false;
            }
        }
        SetAttackLayerWeight(isHoldingGun ? 1f : 0f);
    }

    void SetAttackLayerWeight(float weight)
    {
        if (attackLayerIndex != -1 && animator != null)
            animator.SetLayerWeight(attackLayerIndex, weight);
    }

    void UpdateAnimatorSpeed(float targetSpeed)
    {
        if (animator == null) return;
        currentAnimSpeed = Mathf.SmoothDamp(currentAnimSpeed, targetSpeed, ref animSpeedSmoothVelocity, 0.1f);
        animator.SetFloat(speedParameter, currentAnimSpeed);
    }

    float GetPlayerNoiseLevel()
    {
        WeaponManager weaponManager = playerController.GetComponent<WeaponManager>();
        if (weaponManager != null)
        {
            // 获取当前装备的物品
            Item currentItem = weaponManager.GetCurrentItem();
            if (currentItem is Gun currentGun)
            {
                float gunNoise = currentGun.CurrentNoiseLevel;
                if (gunNoise > 0f)
                    return gunNoise; // 直接返回枪的噪音等级
            }
        }
        if (playerController == null) return 0f;
        if (!playerController.Grounded) return hearingJumpMultiplier;
        float speed = new Vector3(playerController.Velocity.x, 0, playerController.Velocity.z).magnitude;
        if (speed > runSpeedThreshold) return hearingRunMultiplier;
        else if (speed > 0.1f) return hearingWalkingMultiplier;
        else return 0f;
    }

    void Idle() => agent.isStopped = true;

    void Patrol()
    {
        if (isMovementDisabled)
        {
            agent.isStopped = true;
            return;
        }
        agent.isStopped = false;
        if (agent.remainingDistance <= agent.stoppingDistance)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f) GoToRandomPatrolPoint();
        }
    }

    void Investigate()
    {
        if (isMovementDisabled)
        {
            agent.isStopped = true;
            return;
        }
        agent.isStopped = false;
        agent.SetDestination(investigatePosition);
        if (agent.remainingDistance <= agent.stoppingDistance)
            investigateTimer -= Time.deltaTime;
    }

    void Chase()
    {
        if (isMovementDisabled)
        {
            agent.isStopped = true;
            return;
        }
        // 追击过程中也尝试激活技能
        if (skills != null)
        {
            foreach (var skill in skills)
            {
                if (skill.CanActivate())
                {
                    skill.Activate();
                    break;
                }
            }
        }
        agent.isStopped = false;
        agent.SetDestination(player.position);
    }

    void Attack()
    {
        if (isMovementDisabled)
        {
            agent.isStopped = true;
            return;
        }
        // 优先尝试激活技能（如投掷毒气弹）
        // 技能激活后会进入冷却并可能播放动画，期间自动禁止射击
        if (skills != null)
        {
            foreach (var skill in skills)
            {
                if (skill.CanActivate())
                {
                    skill.Activate();
                    break; // 一次只激活一个技能
                }
            }
        }

        // 移动射击逻辑保持不变
        if (moveWhileAttacking)
        {
            attackMoveTimer -= Time.deltaTime;

            if (agent.remainingDistance <= agent.stoppingDistance && isMovingToNewPosition)
            {
                isMovingToNewPosition = false;
                attackMoveTimer = attackMoveInterval;
            }

            if (attackMoveTimer <= 0f && !isMovingToNewPosition)
            {
                Vector3 randomDirection = Random.insideUnitSphere * attackMoveRange;
                randomDirection.y = 0;
                Vector3 targetPosition = player.position + randomDirection;

                NavMeshHit hit;
                if (NavMesh.SamplePosition(targetPosition, out hit, attackMoveRange, NavMesh.AllAreas))
                {
                    agent.isStopped = false;
                    agent.SetDestination(hit.position);
                    isMovingToNewPosition = true;
                }
                else
                {
                    attackMoveTimer = 1f;
                }
            }
            else if (!isMovingToNewPosition)
            {
                agent.isStopped = true;
            }
        }
        else
        {
            agent.isStopped = true;
        }

        Vector3 dir = (player.position - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero) transform.rotation = Quaternion.LookRotation(dir);

        // 检查是否有技能正在执行中，若技能禁止射击（如投掷动画期间）则不进行射击

        bool shootingDisabled = false;
        if (skills != null)
        {
            foreach (var skill in skills)
            {
                if (skill.ShouldDisableShooting)
                {
                    shootingDisabled = true;
                    break;
                }
            }
        }

        // 射击判定：满足冷却、持枪、且未被技能禁用射击时，才能开火
        if (Time.time >= nextFireTime && isHoldingGun && !shootingDisabled)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }
    void Shoot()
    {
        if (bulletPrefab == null || muzzlePoint == null) return;

        Vector3 baseDir = (player.position - muzzlePoint.position).normalized;
        Vector3 shootDir = ApplySpread(baseDir);

        GameObject bullet = Instantiate(bulletPrefab, muzzlePoint.position, Quaternion.LookRotation(shootDir));
        Bullet bulletScript = bullet.GetComponent<Bullet>();
        if (bulletScript != null)
        {
            bulletScript.speed = bulletSpeed;//子弹速度和伤害可以被EnemyAI脚本改变
            bulletScript.damage = damage;
        }

        if (fireSound != null)
            audioSource.PlayOneShot(fireSound, 0.8f);
    }

    Vector3 ApplySpread(Vector3 direction)
    {
        if (spreadAngle <= 0f) return direction;
        float spreadRad = spreadAngle * Mathf.Deg2Rad;
        Vector2 randomCircle = Random.insideUnitCircle * Mathf.Tan(spreadRad);
        Vector3 up = Mathf.Abs(direction.y) < 0.99f ? Vector3.up : Vector3.forward;
        Vector3 right = Vector3.Cross(direction, up).normalized;
        up = Vector3.Cross(right, direction).normalized;
        return (direction + right * randomCircle.x + up * randomCircle.y).normalized;
    }

    void GoToRandomPatrolPoint()
    {
        if (patrolPoints.Length == 0) return;
        int randomIndex = Random.Range(0, patrolPoints.Length);
        agent.SetDestination(patrolPoints[randomIndex].position);
        waitTimer = waitAtPoint;
    }

    void UpdateFootstep()
    {
        float speed = agent.velocity.magnitude;
        bool isMoving = speed > 0.1f;
        if (!isMoving) { stepTimer = 0f; return; }
        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            bool isRunning = speed >= runSpeedThreshold;
            AudioClip[] clips = isRunning ? runSounds : walkSounds;
            float interval = isRunning ? runStepInterval : walkStepInterval;
            float volume = isRunning ? runVolume : walkVolume;
            if (clips != null && clips.Length > 0)
            {
                AudioClip clip = clips[Random.Range(0, clips.Length)];
                audioSource.pitch = Random.Range(0.9f, 1.1f);
                audioSource.PlayOneShot(clip, volume);
            }
            stepTimer = interval;
        }
    }
   public  bool CanSeePlayer()
    {
        Vector3 eye = transform.position;
        Vector3 playerEye = player.position;
        if (Vector3.Distance(eye, playerEye) > sightRange)
            return false;
        return !Physics.Linecast(eye, playerEye, obstacleMask);
    }

    public void TakeDamage(float damage)
    {
        if (isDead) return;
        currentHealth -= damage;

        if (!isDead)
        {
            float distToPlayer = Vector3.Distance(transform.position, player.position);
            if (distToPlayer <= attackRange)
            {
                currentState = EnemyState.Attack;
                nextFireTime = 0f;
            }
            else
            {
                currentState = EnemyState.Chase;
            }
        }

        if (currentHealth <= 0) Die();
    }
    public void TakeHeadshotDamage(float baseDamage)
    {
        if (isDead) return;
        float totalDamage = baseDamage * headshotMultiplier;
        currentHealth -= totalDamage;

        if (!isDead)
        {
            // 受到爆头伤害后立刻反击
            float distToPlayer = Vector3.Distance(transform.position, player.position);
            if (distToPlayer <= attackRange)
            {
                currentState = EnemyState.Attack;
                nextFireTime = 0f;
            }
            else
            {
                currentState = EnemyState.Chase;
            }
        }

        if (currentHealth <= 0) Die();
    }
    void Die()
    {
        if (isDead) return;
        isDead = true;

        // 停止导航
        agent.isStopped = true;
        SetAttackLayerWeight(0f);

        // 概率掉落弹药箱，并赋予物理弹射效果
        // 实现方式：在敌人位置生成弹药箱，给弹药箱的 Rigidbody 施加随机方向的力和旋转，
        // 使其看起来是从敌人身上弹开飞出的，而不是直接出现在原地。
        if (ammoCratePrefab != null && Random.value < dropChance)
        {
            GameObject crate = Instantiate(ammoCratePrefab, transform.position + Vector3.up * 0.5f, Random.rotation);

            // 获取或添加 Rigidbody，用于物理运动
            Rigidbody rb = crate.GetComponent<Rigidbody>();
            if (rb == null) rb = crate.AddComponent<Rigidbody>();

            // 计算随机弹射方向（水平方向随机，向上有额外加成）
            Vector3 randomDirection = Random.insideUnitSphere;
            randomDirection.y = Mathf.Abs(randomDirection.y); // 绝对值后确保方向向上
            Vector3 ejectionDirection = (randomDirection + Vector3.up * ejectionUpwardModifier).normalized;

            // 施加弹射力
            rb.AddForce(ejectionDirection * ejectionForce, ForceMode.Impulse);

            // 施加随机旋转力矩，让弹药箱翻滚飞出
            Vector3 randomTorque = new Vector3(
                Random.Range(-1f, 1f),
                Random.Range(-1f, 1f),
                Random.Range(-1f, 1f)
            ) * ejectionTorque;
            rb.AddTorque(randomTorque, ForceMode.Impulse);
        }

        // 触发死亡动画
        if (animator != null && !string.IsNullOrEmpty(deathTrigger))
            animator.SetTrigger(deathTrigger);

        // 禁用碰撞体，防止尸体挡子弹
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        // 禁用此脚本，停止所有 AI 逻辑
        this.enabled = false;

        // 定时销毁尸体
        if (corpseLifetime > 0f)//如果销毁时间小于等于0就永久不销毁
            Destroy(gameObject, corpseLifetime);

        GameManager.Instance?.AddKill();
    }
    // ★ 重置敌人状态（在关卡重新开始时调用）
    public void ResetEnemy()
    {
        // 血量恢复
        currentHealth = maxHealth;
        isDead = false;
        this.enabled = true;

        // 碰撞体恢复
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = true;

        // 动画重置
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0);
        }
        if (gameObject.activeSelf)
        {
            if (agent != null)
            {
                // 导航重置
                agent.isStopped = false;
                agent.ResetPath();
                // 瞬移回出生点，同时更新导航系统内部状态
                agent.Warp(spawnPosition);
                transform.rotation = spawnRotation;
            }
        }
        // 状态重置
        if (patrolPoints.Length > 0)
        {
            currentState = EnemyState.Patrol;
            GoToRandomPatrolPoint();
        }
        else
        {
            currentState = EnemyState.Idle;
        }

        // 所有计时器和标志位重置
        waitTimer = 0f;
        investigateTimer = 0f;
        nextFireTime = 0f;
        stepTimer = 0f;
        attackMoveTimer = 0f;
        isMovingToNewPosition = false;
        isHoldingGun = false;
        gunHoldTimer = 0f;
        currentAnimSpeed = 0f;
        animSpeedSmoothVelocity = 0f;

        // 攻击层关闭
        SetAttackLayerWeight(0f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, hearingBaseRange);
    }
}