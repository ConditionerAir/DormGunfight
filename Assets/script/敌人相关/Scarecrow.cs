using UnityEngine;

public class Scarecrow : MonoBehaviour
{
    [Header("音效")]
    public AudioClip hitSound;          // 击中音效

    private AudioSource audioSource;
    private bool isBroken = false;

    public GameManager gameManager;     // 如果使用 GameManager 计数，可拖入

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    void OnCollisionEnter(Collision collision)
    {
        // 检查碰到的是否是子弹
        Bullet bullet = collision.gameObject.GetComponent<Bullet>();
        if (bullet != null)
        {
            Break();
        }
    }

    /// <summary>
    /// 子弹击中时调用：播放音效、通知 GameManager、隐藏物体。
    /// </summary>
    public void Break()
    {
        if (isBroken) return;           // 防止重复触发
        isBroken = true;

        // 播放音效
        if (hitSound != null)
            audioSource.PlayOneShot(hitSound);

        // 通知 GameManager 计数+1（如果有引用）
        if (gameManager != null)
            gameManager.AddKill();

        // 不再销毁，而是隐藏物体。音效结束后物体将保持禁用状态。
        // 使用 Invoke 延迟隐藏，确保音效能够完整播放。
        Invoke(nameof(HideScarecrow), hitSound != null ? hitSound.length : 0f);
    }

    /// <summary>
    /// 隐藏稻草人（禁用 GameObject）。
    /// </summary>
    private void HideScarecrow()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 重置稻草人状态（在关卡重新开始时调用）。
    /// 实现方式：重新激活物体，恢复未破坏状态。
    /// </summary>
    public void ResetScarecrow()
    {
        isBroken = false;
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
    }
}