using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

/// <summary>
/// 简单的 UI 按钮悬停与点击反馈。
/// 功能：
///   1. 鼠标悬停时，按钮平滑放大。
///   2. 鼠标移出时，按钮平滑缩回原始大小。
///   3. 点击时，播放一次缩放脉冲（Q 弹效果）并播放音效。
/// 用法：直接挂载到任何 UI 物体（Image/Text/TMP 等）上。
/// </summary>
[RequireComponent(typeof(RectTransform))] // 强制要求挂载物必须有 RectTransform，UI 必需
public class UIButtonHoverPunch : MonoBehaviour,
    IPointerEnterHandler, // 鼠标移入接口
    IPointerExitHandler,  // 鼠标移出接口
    IPointerClickHandler  // 鼠标点击接口
{
    [Header("缩放设置")]
    [Tooltip("鼠标悬停时放大到的倍率（1.1 表示放大 10%）")]
    public float hoverScale = 1.1f;

    [Tooltip("悬停放大/缩小的动画时长（秒）")]
    public float hoverDuration = 0.15f;

    [Tooltip("点击脉冲的幅度（0.1 表示瞬间额外放大 10%）")]
    public float punchScale = 0.1f;

    [Tooltip("点击脉冲的动画时长（秒）")]
    public float punchDuration = 0.2f;

    [Header("音效设置")]
    [Tooltip("点击时播放的音效文件（拖入 AudioClip）")]
    public AudioClip clickSound;

    // ============================================================
    // ===== 内部缓存 =====
    // ============================================================
    private RectTransform rt;            // UI 的 RectTransform，用于修改 localScale
    private Vector3 originalScale;       // 记录物体最初的缩放值（基准）
    private Tween scaleTween;            // 缓存当前正在执行的缩放 Tween
    private AudioSource audioSource;     // 用于播放音效的 AudioSource
    private Button button;               // 如果物体上挂了 Button，用于判断是否可交互

    void Awake()
    {
        rt = GetComponent<RectTransform>();

        // 记录初始缩放值，作为所有动画的基准点
        originalScale = rt.localScale;

        // 尝试获取 Button 组件（如果没挂，button 为 null，不影响功能）
        button = GetComponent<Button>();

        // 尝试获取 AudioSource，如果没有就动态添加一个
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false; // 确保一开始不自动播放
        }
    }

    void OnDisable()
    {
        // 物体被隐藏或销毁时，杀掉所有缩放动画
        scaleTween?.Kill();

        // 强制复位到初始大小，防止下次启用时大小错乱
        if (rt != null)
            rt.localScale = originalScale;
    }

    // ============================================================
    // ===== 鼠标事件响应 =====
    // ============================================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        // 如果挂了 Button 并且是不可点击状态，就不做悬停放大
        if (button != null && !button.interactable) return;

        // 杀掉当前正在进行的动画（比如快速划过时还没缩回一半的动画）
        scaleTween?.Kill();

        // 缓动到目标放大值：Ease.OutQuad（起步快，末端慢）
        scaleTween = rt.DOScale(originalScale * hoverScale, hoverDuration)
                       .SetEase(Ease.OutQuad)
                       .SetUpdate(true); // SetUpdate(true) 忽略 Time.timeScale，游戏暂停时也能播放
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;

        scaleTween?.Kill();

        // 缓动回初始缩放值
        scaleTween = rt.DOScale(originalScale, hoverDuration)
                       .SetEase(Ease.OutQuad)
                       .SetUpdate(true);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // 不可交互时不响应
        if (button != null && !button.interactable) return;

        // 只响应鼠标左键点击（如果是移动端触摸，pointerId 也是左键）
        if (eventData.button != PointerEventData.InputButton.Left) return;

        // 1. 播放音效
        if (clickSound != null)
        {
            // PlayOneShot 允许音效叠加播放，适合快速连点
            audioSource.PlayOneShot(clickSound);
        }

        // 2. 播放点击脉冲
        // ★ DOPunchScale 是“叠加”效果：它会在当前的缩放基础上，产生一个瞬间放大再回弹的振荡
        // 这里的 punchScale 传的是一个相对偏移向量。
        // 注意：我们不能直接把 scaleTween.Kill() 掉，否则悬停放大效果会丢失。
        // 此时按钮由于悬停，可能正处于 originalScale * hoverScale 的状态。
        // DOPunchScale 会在当前的 localScale 基础上执行脉冲，结束后回到它执行前的状态。
        rt.DOPunchScale(Vector3.one * punchScale, punchDuration, vibrato: 5, elasticity: 0.5f)
          .SetUpdate(true);
    }
}