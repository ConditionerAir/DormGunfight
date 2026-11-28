using UnityEngine;

public class FootstepController : MonoBehaviour
{
    [Header("脚步音效")]
    public AudioClip[] walkSounds;
    public AudioClip[] runSounds;
    public AudioClip[] crouchSounds;
    public AudioClip jumpSound;
    public AudioClip landSound;

    [Header("脚步间隔（秒）")]
    public float walkStepInterval = 0.5f;
    public float runStepInterval = 0.35f;
    public float crouchStepInterval = 0.6f;

    [Header("最小移动速度阈值")]
    public float minSpeedToPlay = 0.1f;

    [Header("落地后脚步静默时间（秒）")]
    public float landSilenceDuration = 0.2f;   // 落地后 0.2 秒内不播放脚步声

    private AudioSource audioSource;
    private StarterAssets.FirstPersonController fpsController;
    private CharacterController characterController;

    private float stepTimer;
    private bool wasGrounded;
    private float landSilenceTimer;   // 落地静默计时器

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        fpsController = GetComponent<StarterAssets.FirstPersonController>();
        characterController = GetComponent<CharacterController>();

        wasGrounded = true;
        stepTimer = 0f;
        landSilenceTimer = 0f;
    }

    void Update()
    {
        if (fpsController == null) return;

        bool isGrounded = fpsController.Grounded;
        bool isMoving = fpsController.Velocity.magnitude > minSpeedToPlay;

        // ---------- 落地静默计时器 ----------
        if (landSilenceTimer > 0f)
            landSilenceTimer -= Time.deltaTime;

        // ---------- 跳跃与落地 ----------
        if (isGrounded && !wasGrounded)
        {
            // 刚落地
            PlaySound(landSound);
            landSilenceTimer = landSilenceDuration;   // 落地后进入静默期
        }
        else if (!isGrounded && wasGrounded && fpsController.Velocity.y > 0.1f)
        {
            // 刚起跳
            PlaySound(jumpSound);
        }
        wasGrounded = isGrounded;

        // ---------- 脚步循环（仅在地面移动且不在静默期） ----------
        if (isGrounded && isMoving && landSilenceTimer <= 0f)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                AudioClip[] currentSounds = null;
                float interval = 0f;

                if (fpsController.IsCrouching)
                {
                    currentSounds = crouchSounds;
                    interval = crouchStepInterval;
                }
                else if (fpsController.IsSprinting)
                {
                    currentSounds = runSounds;
                    interval = runStepInterval;
                }
                else
                {
                    currentSounds = walkSounds;
                    interval = walkStepInterval;
                }

                if (currentSounds != null && currentSounds.Length > 0)
                {
                    AudioClip clip = currentSounds[Random.Range(0, currentSounds.Length)];
                    PlaySound(clip);
                }

                stepTimer = interval;
            }
        }
        else if (isGrounded && !isMoving)
        {
            // 静止时重置计时器，下一次移动时立刻播放脚步
            stepTimer = 0f;
        }
    }

    void PlaySound(AudioClip clip)
    {
        if (clip == null || audioSource == null) return;
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.PlayOneShot(clip);
    }
}