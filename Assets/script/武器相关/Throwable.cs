// Throwable.cs
using UnityEngine;
using System;

public class Throwable : Item
{
    public GameObject projectilePrefab;
    public float throwForce = 15f;
    public float fuseTime = 3f;
    public AudioClip throwSound;

    public AudioSource _audioSource;//爆炸声音随着爆炸特效产生而出现

    [Header("数量限制")]
    public int maxCount = 3;              // 最大持有数量
    public int currentCount;             // 当前剩余数量

    public event Action<int, int> onCountChanged;   // 当前数量, 最大数量，给UI用

    private StarterAssets.StarterAssetsInputs _input;
    private WeaponManager _weaponManager;
    private bool _thrownThisFrame;

    private int _initialMaxCount;
    protected override void Awake()
    {
        base.Awake();
        _input = GetComponentInParent<StarterAssets.StarterAssetsInputs>();
        _weaponManager = GetComponentInParent<WeaponManager>();
        _audioSource = GetComponent<AudioSource>();

        currentCount = maxCount;
        onCountChanged?.Invoke(currentCount, maxCount);

        // ★ 记录初始数量
        _initialMaxCount = maxCount;
        currentCount = maxCount;
    }

    void Update()
    {
        if (!gameObject.activeInHierarchy || _weaponManager.IsSwitching) return;

        if (_input.fire && !_thrownThisFrame && currentCount > 0) // 有库存才能投掷
        {
            _thrownThisFrame = true;
            _animator?.SetTrigger("Throw");
            Invoke(nameof(ThrowProjectile), 0.8f);
        }
        else if (_input.fire && !_thrownThisFrame && currentCount <= 0)
        {
            // 可播放空投音效，用_dryFireSound类似，这里留给你扩展
        }

        
    }

   

    void ThrowProjectile()
    {
        if (projectilePrefab == null) return;

        _audioSource?.PlayOneShot(throwSound);

        Vector3 spawnPos = Camera.main.transform.position + Camera.main.transform.forward * 0.5f;
        GameObject proj = Instantiate(projectilePrefab, spawnPos, Camera.main.transform.rotation);
        Rigidbody rb = proj.GetComponent<Rigidbody>();
        if (rb != null)
            rb.AddForce(Camera.main.transform.forward * throwForce, ForceMode.Impulse);

        currentCount--;
        onCountChanged?.Invoke(currentCount, maxCount);
        _thrownThisFrame = false;
        // 消耗完后自动切回上一把枪，如果还有剩余则不切枪（保持当前物品）
       
            _weaponManager?.SwitchToLastGun();
        
    }
    // ★ 新增数量重置方法
    public void ResetCount()
    {
        maxCount = _initialMaxCount;
        currentCount = _initialMaxCount;
        // 通知UI更新
        onCountChanged?.Invoke(currentCount, maxCount);
    }
    // 在 Throwable 类中添加
    public void NotifyCountChanged()
    {
        onCountChanged?.Invoke(currentCount, maxCount);
    }
    public override void Use() { }
}