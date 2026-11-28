using UnityEngine;
using System.Collections;

public class LightningController : MonoBehaviour
{
    [Header("灯光控制")]
    public Light directionalLight;      // 你的主定向光（太阳）
    public float normalIntensity = 2f;  // 正常亮度
    public float flashIntensity = 8f;   // 闪电时的亮度

    [Header("闪电视觉")]  // 新增：粒子效果
    public ParticleSystem lightningParticle;   // 拖入你做好的闪电粒子系统

    [Header("闪电效果")]
    public float flashDuration = 0.1f;  // 单次闪白持续多久
    public int flashCount = 2;          // 闪几次（真实闪电常有2-3次）
    public float intervalBetweenFlashes = 0.05f; // 多次闪之间的间隔

    [Header("雷声")]
    public AudioSource thunderAudio;    // 播放雷声的 AudioSource
    public AudioClip[] thunderClips;    // 雷声音效（可放多个随机选）
    public float minThunderDelay = 1f;  // 雷声最小延迟（秒）
    public float maxThunderDelay = 4f;  // 雷声最大延迟（秒）

    [Header("自动触发")]
    public float minInterval = 5f;      // 两次闪电最小间隔
    public float maxInterval = 15f;     // 两次闪电最大间隔

    void Start()
    {
        // 记录正常亮度
        if (directionalLight != null)
            normalIntensity = directionalLight.intensity;

        // 初始停止粒子，清空残留
        if (lightningParticle != null)
            lightningParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // 开始自动循环
        StartCoroutine(AutoLightning());
    }

    // 自动循环，随机间隔触发闪电
    IEnumerator AutoLightning()
    {
        while (true)
        {
            float waitTime = Random.Range(minInterval, maxInterval);
            yield return new WaitForSeconds(waitTime);
            TriggerLightning();
        }
    }

    // 手动触发闪电（也可以从其他脚本调用这个方法）
    public void TriggerLightning()
    {
        StopAllCoroutines();
        StartCoroutine(FlashCoroutine());
        StartCoroutine(ThunderCoroutine());
        // 重新开始自动循环
        StartCoroutine(AutoLightning());
    }

    // 闪电闪烁协程（含粒子）
    IEnumerator FlashCoroutine()
    {
        for (int i = 0; i < flashCount; i++)
        {
            // 瞬间变亮
            directionalLight.intensity = flashIntensity;

            // 播放闪电粒子
            if (lightningParticle != null)
                lightningParticle.Play();

            yield return new WaitForSeconds(flashDuration);

            // 光恢复
            directionalLight.intensity = normalIntensity;

            // 如果还有下一次闪，等一小会儿
            if (i < flashCount - 1)
                yield return new WaitForSeconds(intervalBetweenFlashes);

            // 停止粒子（清除残留）
            if (lightningParticle != null)
                lightningParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    // 雷声延迟协程
    IEnumerator ThunderCoroutine()
    {
        // 随机延迟（模拟光速快，音速慢）
        float delay = Random.Range(minThunderDelay, maxThunderDelay);
        yield return new WaitForSeconds(delay);

        // 随机选一个雷声音效播放
        if (thunderAudio != null && thunderClips.Length > 0)
        {
            AudioClip clip = thunderClips[Random.Range(0, thunderClips.Length)];
            thunderAudio.PlayOneShot(clip);
        }
    }
}