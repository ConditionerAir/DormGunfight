// Gun.cs
using StarterAssets;
using System;
using UnityEngine;

public class Gun : Item
{
    [Header("玩家相关")]
    public FirstPersonController fps;
    [Header("Stats")]
    //public float damage = 10f;
    public float range = 100f;
    public float fireRate = 0.1f;
    public int maxAmmo = 30;
    public int totalAmmo = 90;
    public float reloadTime = 2f;

    [Header("Recoil")]
    public float recoilX = -2f;
    public float recoilY = 0.5f;

    [Header("Projectile")]
    public GameObject bulletPrefab;
    public Transform muzzlePoint;
    // public float bulletSpeed = 100f;

    [Header("Spread (degrees)")]
    public float airSpread = 3f;
    public float hipSpread = 2f;
    public float walkSpread = 1f;
    public float standSpread = 0.5f;
    public float crouchSpread = 0.2f;

    // ★ 新增：动态连发散布相关
    [Header("Dynamic Fire Spread (开火动态散布)")]
    public float spreadIncreasePerShot = 0.15f;     // 每次开火增加的散布度数
    public float spreadRecoverySpeed = 2f;          // 散布每秒恢复的速度
    public float maxSpreadMultiplier = 3f;          // 最大散布倍数（3倍）
    private float currentDynamicSpread = 0f;        // 当前累积的动态散布值

    [Header("Effects")]
    public ParticleSystem muzzleFlash;
    public GameObject impactEffect;
    public AudioClip fireSound, reloadSound, dryFireSound;

    // ------ 枪械晃动相关字段 ------
    [Header("Weapon Bob (Movement Sway)")]
    public float walkBobSpeed = 8f;         // 走路晃动速度
    public float walkBobAmount = 0.02f;     // 走路晃动幅度
    public float sprintBobSpeed = 12f;      // 跑步晃动速度
    public float sprintBobAmount = 0.05f;   // 跑步晃动幅度
    public float idleBobAmount = 0.005f;    // 静止呼吸晃动幅度
    public float crouchBobAmount = 0.01f;   // 蹲下移动晃动幅度
    public float airBobAmount = 0.02f;      // 空中晃动幅度
    public float airBobSpeed = 5f;          // 空中晃动速度

    [Header("Fire Kick (Gun Recoil)")]
    public float fireKickBack = 0.05f;      // 开枪向后位移
    public float fireKickUp = 0.03f;        // 开枪向上位移
    public float fireKickRotation = 3f;     // 开枪旋转角度（绕X轴）
    public float fireKickRecoverySpeed = 8f; // 恢复速度
                                             // 在 Gun 类中添加
    [Header("枪声噪音等级")]
    public float gunNoiseLevel = 4f;            // 这把枪的噪音等级，开枪时 EnemyAI 的听觉系统会读取
    public float gunNoiseDuration = 0.3f;       // 枪声噪音持续多久（秒）

    private float gunNoiseTimer = 0f;           // 计时器，用来控制噪音持续时间
    public float CurrentNoiseLevel => gunNoiseTimer > 0f ? gunNoiseLevel : 0f; // 当前噪音等级，计时结束返回0
    // 内部状态
    private int _currentAmmo;
    private float _nextFireTime;
    private bool _isReloading;
    private AudioSource _audioSource;
    private StarterAssets.FirstPersonController _fpsController;
    private StarterAssets.StarterAssetsInputs _input;
    private WeaponManager _weaponManager;

    // 公开事件
    public event Action<int, int> onAmmoChanged;
    // ------ 晃动内部变量 ------
    private Vector3 _weaponBasePosition;          // 枪械初始本地位置
    private Quaternion _weaponBaseRotation;       // 枪械初始本地旋转
    private Vector3 _currentBobPosition;          // 移动晃动位移
    private Vector3 _currentFireKickPosition;     // 开火后坐力位移
    private Quaternion _currentFireKickRotation;  // 开火后坐力旋转
    private float _bobTimer;                      // 晃动计时器
    private int _initialMaxAmmo;   // 记录初始弹匣容量
    private int _initialTotalAmmo;  // 记录初始备用弹药总量

    // 公开属性（给UI用）
    public int CurrentAmmo => _currentAmmo;
    public int TotalAmmo => totalAmmo;

    protected override void Awake()
    {
        base.Awake();
        _currentAmmo = maxAmmo;
        _audioSource = GetComponent<AudioSource>();
        _fpsController = GetComponentInParent<StarterAssets.FirstPersonController>();
        _input = GetComponentInParent<StarterAssets.StarterAssetsInputs>();
        _weaponManager = GetComponentInParent<WeaponManager>();

        // 记录枪械初始 Transform
        _weaponBasePosition = transform.localPosition;
        _weaponBaseRotation = transform.localRotation;

        onAmmoChanged?.Invoke(_currentAmmo, totalAmmo);

        _initialMaxAmmo = maxAmmo;
        _initialTotalAmmo = totalAmmo;
    }

    void Update()
    {
        if (gunNoiseTimer > 0f)//当噪音持续时间大于0持续减少枪支噪音持续时间
            gunNoiseTimer -= Time.deltaTime;

        // ★ 新增：动态散布随时间恢复
        if (currentDynamicSpread > 0f)
        {
            currentDynamicSpread = Mathf.Max(0f, currentDynamicSpread - spreadRecoverySpeed * Time.deltaTime);
        }

        if (!gameObject.activeInHierarchy || _weaponManager.IsSwitching)
            return;

        // 射击
        if (_input.fire && Time.time >= _nextFireTime && !_isReloading)
        {
            if (_currentAmmo > 0)
            {
                Shoot();
                _nextFireTime = Time.time + fireRate;
            }
            else
            {
                _audioSource?.PlayOneShot(dryFireSound);
                _nextFireTime = Time.time + fireRate;
                TryReload();
            }
        }

        // 换弹
        if (_input.reload)
            TryReload();

        // 更新晃动效果
        UpdateWeaponBob();
        UpdateFireKick();

        // 应用晃动与后坐力到枪械 Transform
        transform.localPosition = _weaponBasePosition + _currentBobPosition + _currentFireKickPosition;
        transform.localRotation = _weaponBaseRotation * _currentFireKickRotation;

    }

    void Shoot()
    {
        if (!fps.enabled || Cursor.lockState == CursorLockMode.None)//玩家移动控制器被禁用或者光标显现不开枪
            return;

        _currentAmmo--;

        // ★ 新增：每次开火增加动态散布
        currentDynamicSpread += spreadIncreasePerShot;

        muzzleFlash?.Play();
        _audioSource?.PlayOneShot(fireSound);
        _fpsController?.ApplyRecoil(recoilX, recoilY);

        _currentFireKickPosition += new Vector3(0f, fireKickUp, -fireKickBack);//开枪子弹散步逻辑
        _currentFireKickRotation *= Quaternion.Euler(-fireKickRotation, UnityEngine.Random.Range(-1f, 1f), 0f);

        onAmmoChanged?.Invoke(_currentAmmo, totalAmmo);

        gunNoiseTimer = gunNoiseDuration;//重置噪声计时器

        // ---- 修正子弹方向：从枪口指向屏幕中心瞄准点 ----
        Ray aimRay = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        Vector3 targetPoint;

        if (Physics.Raycast(aimRay, out RaycastHit hit, range))
        {
            targetPoint = hit.point;       // 打中了物体

        }
        else
        {
            targetPoint = aimRay.GetPoint(range); // 没打中，取远处一个虚拟点

        }

        // 子弹飞行方向 = 从枪口指向那个瞄准点
        Vector3 shootDir = (targetPoint - muzzlePoint.position).normalized;

        // 应用散布（围绕这个正确方向）
        float currentSpread = GetSpreadAngle();
        if (currentSpread > 0f)
        {
            float spreadRad = currentSpread * Mathf.Deg2Rad;
            Vector2 randomCircle = UnityEngine.Random.insideUnitCircle * Mathf.Tan(spreadRad);

            // 用 shootDir 构建基向量，保证散布圆锥围绕飞行方向
            Vector3 up = Mathf.Abs(shootDir.y) < 0.99f ? Vector3.up : Vector3.forward;
            Vector3 right = Vector3.Cross(shootDir, up).normalized;
            up = Vector3.Cross(right, shootDir).normalized;

            shootDir = (shootDir + right * randomCircle.x + up * randomCircle.y).normalized;
        }

        if (bulletPrefab != null && muzzlePoint != null)
        {
            GameObject bullet = Instantiate(bulletPrefab, muzzlePoint.position, Quaternion.LookRotation(shootDir));
            // Bullet bulletScript = bullet.GetComponent<Bullet>();
            //  if (bulletScript != null)
            // {
            //     bulletScript.speed = bulletSpeed;
            //      bulletScript.damage = damage;
            //  }
        }
        else
        {
            //如果子弹发射失败则在枪口指向屏幕中心瞄准点触发击中特效
            // 回退射线检测：用刚才的 aimRay 做检测，而不是用 shootDir
            if (Physics.Raycast(aimRay, out RaycastHit fallbackHit, range))
            {
                if (impactEffect)
                    Instantiate(impactEffect, fallbackHit.point, Quaternion.LookRotation(fallbackHit.normal));
            }
        }

    }

    // 移动/静止/空中晃动计算
    void UpdateWeaponBob()
    {
        if (_fpsController == null) return;

        Vector3 velocity = _fpsController.Velocity;
        float horizontalSpeed = new Vector3(velocity.x, 0, velocity.z).magnitude;
        bool isGrounded = _fpsController.Grounded;
        bool isCrouching = _fpsController.IsCrouching;

        float bobSpeed = walkBobSpeed;
        float bobAmount = walkBobAmount;

        if (!isGrounded)
        {
            // 空中晃动
            bobAmount = airBobAmount;
            bobSpeed = airBobSpeed;
        }
        else if (isCrouching && horizontalSpeed > 0.1f)
        {
            bobSpeed = walkBobSpeed * 0.8f;
            bobAmount = crouchBobAmount;
        }
        else if (_fpsController.IsSprinting && horizontalSpeed > 0.1f)
        {
            bobSpeed = sprintBobSpeed;
            bobAmount = sprintBobAmount;
        }
        else if (horizontalSpeed > 0.1f)
        {
            bobSpeed = walkBobSpeed;
            bobAmount = walkBobAmount;
        }
        else
        {
            // 静止呼吸晃动
            bobAmount = idleBobAmount;
            bobSpeed = 2f;
        }

        if (bobAmount > 0)
        {
            _bobTimer += Time.deltaTime * bobSpeed;
            float sinY = Mathf.Sin(_bobTimer);
            float sinX = Mathf.Sin(_bobTimer * 0.5f); // 左右晃动频率减半

            float yOffset = sinY * bobAmount;          // 上下
            float xOffset = sinX * bobAmount * 0.5f;   // 左右（幅度减半）

            _currentBobPosition = new Vector3(xOffset, yOffset, 0f);
        }
        else
        {
            _currentBobPosition = Vector3.zero;
        }
    }

    // 射击后坐力衰减
    void UpdateFireKick()
    {
        _currentFireKickPosition = Vector3.Lerp(_currentFireKickPosition, Vector3.zero, Time.deltaTime * fireKickRecoverySpeed);
        _currentFireKickRotation = Quaternion.Slerp(_currentFireKickRotation, Quaternion.identity, Time.deltaTime * fireKickRecoverySpeed);
    }

    // 获取当前散布角度
    public float GetSpreadAngle()
    {
        // ★ 新增大括号包裹，确保 baseSpread 局部变量能正确计算并返回最终值
        float baseSpread;

        if (_fpsController == null) baseSpread = standSpread;
        else if (!_fpsController.Grounded) baseSpread = airSpread;
        else if (_fpsController.IsCrouching) baseSpread = crouchSpread;
        else
        {
            Vector3 horizontalVelocity = new Vector3(_fpsController.Velocity.x, 0, _fpsController.Velocity.z);
            float speed = horizontalVelocity.magnitude;

            if (_fpsController.IsSprinting && speed > _fpsController.SprintSpeed * 0.5f) baseSpread = hipSpread;
            else if (speed > 0.1f) baseSpread = walkSpread;
            else baseSpread = standSpread;
        }

        // ★ 新增：计算最终散布 = 基础散布 + 动态累加散布，并限制最大不超过基础散布的 3 倍
        float maxAllowedSpread = baseSpread * maxSpreadMultiplier;
        float finalSpread = baseSpread + currentDynamicSpread;

        return Mathf.Min(finalSpread, maxAllowedSpread);
    }

    public void TryReload()
    {
        if (_isReloading || _currentAmmo >= maxAmmo || totalAmmo <= 0)
            return;
        StartCoroutine(ReloadSequence());
    }

    System.Collections.IEnumerator ReloadSequence()
    {
        _isReloading = true;
        _animator?.SetBool("Reload", true);
        _audioSource?.PlayOneShot(reloadSound);
        yield return new WaitForSeconds(reloadTime);

        int ammoNeeded = maxAmmo - _currentAmmo;
        int ammoToLoad = Mathf.Min(ammoNeeded, totalAmmo);
        _currentAmmo += ammoToLoad;
        totalAmmo -= ammoToLoad;

        _animator?.SetBool("Reload", false);
        _isReloading = false;
        onAmmoChanged?.Invoke(_currentAmmo, totalAmmo);
    }
    // ★ 新增弹药重置方法
    public void ResetAmmo()
    {
        _currentAmmo = _initialMaxAmmo;
        maxAmmo = _initialMaxAmmo;
        totalAmmo = _initialTotalAmmo;
        // ★ 重置武器时，同时清空动态累积的散布
        currentDynamicSpread = 0f;
        // 通知UI更新，确保弹药显示正确
        onAmmoChanged?.Invoke(_currentAmmo, totalAmmo);
    }
    // 在 Gun 类中添加：通知 UI 更新弹药显示，用于外部补给时调用
    public void NotifyAmmoChanged()
    {
        onAmmoChanged?.Invoke(_currentAmmo, totalAmmo);
    }


    void OnDisable()
    {
        // 强制中断换弹，防止换弹时切枪后再切回来无法开火
        if (_isReloading)
        {
            _isReloading = false;
            // 停止换弹动画
            if (_animator != null)
                _animator.SetBool("Reload", false);
            // 停止可能残留的 Invoke 调用
            CancelInvoke();
        }
    }
    public override void Use() { }
}