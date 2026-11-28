using System.Collections;
using UnityEngine;

public class WeaponManager : MonoBehaviour
{
    [Header("Item Slots")]
    public Item rifle;
    public Item pistol;
    public Item smokeGrenade;
    public Item fragGrenade;

    [Header("HUD 引用")]
    public HUDManager hudManager;   // 拖入场景中的 HUDManager

    private Item[] _items;
    private int _currentIndex = -1;
    private int _lastGunIndex = 0;

    private StarterAssets.StarterAssetsInputs _input;
    public bool IsSwitching { get; private set; }

    public static WeaponManager Instance {  get; private set; }
    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    void Start()
    {
        _input = GetComponent<StarterAssets.StarterAssetsInputs>();
        _items = new Item[] { rifle, pistol, smokeGrenade, fragGrenade };

        // 强制隐藏所有武器
        foreach (var item in _items)
        {
            if (item != null)
                item.gameObject.SetActive(false);
        }

        // 初始装备步枪（索引0），不播放掏出动画
        SwitchTo(0, false);
        // 初始装备的枪也要通知 HUD
        if (hudManager != null && _items[0] is Gun startGun)
            hudManager.SetCurrentWeapon(startGun);
    }

    void Update()
    {
        if (IsSwitching) return;

        int targetIndex = -1;

        if (_input.weapon1) targetIndex = 0;
        else if (_input.weapon2) targetIndex = 1;
        else if (_input.weapon3) targetIndex = 2;
        else if (_input.weapon4) targetIndex = 3;

        _input.weapon1 = false;
        _input.weapon2 = false;
        _input.weapon3 = false;
        _input.weapon4 = false;

        if (targetIndex != -1)
        {
            SwitchTo(targetIndex, true);
        }
    }

    public void SwitchTo(int index, bool playAnim)
    {
        if (IsSwitching || index == _currentIndex) return;
        StartCoroutine(SwitchRoutine(index, playAnim));
    }

    public void SwitchToLastGun()
    {
        SwitchTo(_lastGunIndex, true);
    }

    private IEnumerator SwitchRoutine(int targetIndex, bool playAnim)
    {
        IsSwitching = true;

        // 收起当前物品
        if (_currentIndex >= 0 && _items[_currentIndex] != null)
        {
            Item current = _items[_currentIndex];
            if (playAnim)
            {
                current.OnHolster();
                yield return new WaitForSeconds(current.switchOutDuration);
            }
            current.gameObject.SetActive(false);
        }

        // 记录上一次枪的索引
        if (targetIndex < 2)
            _lastGunIndex = targetIndex;
        else if (_currentIndex < 2)
            _lastGunIndex = _currentIndex;

        // 掏出新物品
        _currentIndex = targetIndex;
        Item nextItem = _items[targetIndex];
        if (nextItem != null)
        {
            if (playAnim)
            {
                nextItem.gameObject.SetActive(true);
                nextItem.OnEquip();
                yield return new WaitForSeconds(nextItem.switchInDuration);
            }
            else
            {
                nextItem.gameObject.SetActive(true);
                nextItem.OnEquip();
            }
        }

        // 通知 HUD 更新消耗品显示
        if (hudManager != null && nextItem != null)
        {
            hudManager.SetCurrentWeapon(nextItem);
        }
        IsSwitching = false;
    }
    // 在 WeaponManager.cs 中添加
    public Item GetCurrentItem()
    {
        if (_currentIndex >= 0 && _currentIndex < _items.Length)
            return _items[_currentIndex];
        return null;
    }
}