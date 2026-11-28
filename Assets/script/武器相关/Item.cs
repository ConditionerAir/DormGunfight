// Item.cs
using UnityEngine;

public abstract class Item : MonoBehaviour
{
    public string itemName;
    public float switchInDuration = 0.3f;  // 掏出动画时长
    public float switchOutDuration = 0.3f; // 收起动画时长

    protected Animator _animator;

    protected virtual void Awake()
    {
        _animator = GetComponentInChildren<Animator>();
    }

    // 当此物品被切换到前台时调用
    public virtual void OnEquip()
    {
        gameObject.SetActive(true);
        _animator?.SetTrigger("Draw");
    }

    // 当此物品被收起到后台时调用
    public virtual void OnHolster()
    {
        _animator?.SetTrigger("Holster");
    }

    // 主使用（开火/投掷）
    public abstract void Use();
    // 副使用（换弹/拉环等），枪用R，投掷物可忽略
    public virtual void SecondaryUse() { }
}