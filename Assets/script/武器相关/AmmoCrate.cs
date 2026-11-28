using UnityEngine;

/// <summary>
/// 弹药箱脚本：挂载到弹药箱预制体上。
/// 敌人死亡时生成，持续播放提示粒子，玩家触碰后随机给予补给品（步枪子弹、手枪子弹、毒气弹、手雷），
/// 然后播放拾取特效并消失。
/// </summary>
public class AmmoCrate : MonoBehaviour
{
    [Header("拾取特效")]
    public GameObject pickupEffectPrefab;       // 拾取瞬间播放的粒子特效
    public AudioClip pickupSound;               // 拾取音效
    public float destroyDelay = 1.5f;           // 拾取特效播放多久后销毁物体

    [Header("补给数量")]
    public int rifleAmmoAmount = 30;            // 步枪子弹补给数量
    public int pistolAmmoAmount = 15;           // 手枪子弹补给数量
    public int gasGrenadeAmount = 1;            // 毒气弹补给数量
    public int fragGrenadeAmount = 1;           // 手雷补给数量

    // 内部状态
    private bool isCollected = false;           // 是否已被拾取，防止重复触发
    private ParticleSystem hintParticle;        // 持续播放的提示粒子

    void Start()
    {
        // 获取子物体上的提示粒子（如果有）
        hintParticle = GetComponentInChildren<ParticleSystem>();
    }

    /// <summary>
    /// 玩家进入触发器范围时调用，处理拾取逻辑。
    /// 实现方式：检测玩家碰撞体，随机选取补给类型，调用 WeaponManager 增加对应库存，
    /// 然后播放拾取特效和音效，禁用提示粒子和碰撞体，延迟销毁物体。
    /// </summary>
    void OnTriggerEnter(Collider other)
    {
        // 防止重复拾取
        if (isCollected) return;

        // 检测是否是玩家
        PlayerStatus player = other.GetComponent<PlayerStatus>();
        if (player == null) player = other.GetComponentInParent<PlayerStatus>();
        if (player == null) return;

        isCollected = true;

        // 随机选择补给类型，共四种可能：步枪子弹、手枪子弹、毒气弹、手雷
        int randomType = Random.Range(0, 4);
        ApplySupplyToPlayer(randomType);

        // 播放拾取特效
        if (pickupEffectPrefab != null)
        {
            Instantiate(pickupEffectPrefab, transform.position, Quaternion.identity);
        }

        // 播放拾取音效
        if (pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        }

        // 停止提示粒子
        if (hintParticle != null)
        {
            hintParticle.Stop();
        }

        // 禁用碰撞体，防止再次触发
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        // 隐藏模型（如果有 MeshRenderer）
        MeshRenderer renderer = GetComponentInChildren<MeshRenderer>();
        if (renderer != null) renderer.enabled = false;

        // 延迟销毁，给拾取特效预留播放时间
        Destroy(gameObject, destroyDelay);
    }

    /// <summary>
    /// 根据随机结果，向玩家的武器库存增加对应补给。
    /// 实现方式：通过查找玩家身上的 WeaponManager，找到对应的武器或投掷物，直接增加库存数量。
    /// </summary>
    void ApplySupplyToPlayer(int type)
    {
        // 获取玩家身上的 WeaponManager
        WeaponManager weaponManager = FindObjectOfType<WeaponManager>();
        if (weaponManager == null) return;
        switch (type)
        {
            case 0: // 步枪子弹
                if (weaponManager.rifle is Gun rifleGun)
                {
                    rifleGun.totalAmmo += rifleAmmoAmount;
                    rifleGun.NotifyAmmoChanged(); // 调用公开方法代替直接 Invoke 事件
                   
                }
                break;

            case 1: // 手枪子弹
                if (weaponManager.pistol is Gun pistolGun)
                {
                    pistolGun.totalAmmo += pistolAmmoAmount;
                    pistolGun.NotifyAmmoChanged();
                }
                break;
            case 2: // 毒气弹
                if (weaponManager.smokeGrenade is Throwable gasThrowable)
                {
                    gasThrowable.maxCount += gasGrenadeAmount;
                    gasThrowable.currentCount += gasGrenadeAmount;
                    gasThrowable.NotifyCountChanged();
                }
                break;

            case 3: // 手雷
                if (weaponManager.fragGrenade is Throwable fragThrowable)
                {
                    fragThrowable.maxCount += fragGrenadeAmount;
                    fragThrowable.currentCount += fragGrenadeAmount;
                    fragThrowable.NotifyCountChanged();
                }
                break;
        }
        //将玩家获取的物品名称传给HUD脚本
        // 在 ApplySupplyToPlayer 方法的末尾，根据补给类型确定提示文本和数量
        string itemName = "";
        int supplyAmount = 0;

        switch (type)
        {
            case 0: // 步枪子弹
                itemName = "步枪子弹";
                supplyAmount = rifleAmmoAmount;
                break;
            case 1: // 手枪子弹
                itemName = "手枪子弹";
                supplyAmount = pistolAmmoAmount;
                break;
            case 2: // 毒气弹
                itemName = "毒气弹";
                supplyAmount = gasGrenadeAmount;
                break;
            case 3: // 手雷
                itemName = "手雷";
                supplyAmount = fragGrenadeAmount;
                break;
        }

        // 调用 HUDManager 显示补给提示
        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.ShowSupplyPrompt(itemName, supplyAmount);
        }
    }
}