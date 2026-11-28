// Grenade.cs (挂载到手雷预制体上)
using UnityEngine;

public class Grenade : MonoBehaviour
{
    [Header("爆炸参数")]
    public float fuseTime = 3f;               // 引爆时间（秒）
    public float explosionRadius = 5f;        // 爆炸范围半径
    public float maxDamage = 80f;             // 爆炸中心最高伤害
    public float minDamage = 20f;             // 爆炸边缘最低伤害
    public LayerMask hittableLayers;          // 可被伤害的层（敌人、玩家等）

    [Header("特效与音效")]
    public GameObject explosionEffect;        // 爆炸粒子特效
    [Header("爆炸声音随着爆炸特效产生而出现,不需要audioSource")]
    public AudioClip explosionSound;          // 爆炸音效（可选）

    private bool hasExploded = false;

    void Start()
    {
        Invoke(nameof(Explode), fuseTime);
    }

    void OnDestroy()
    {
        if (!hasExploded)
            Explode();
    }

    void Explode()
    {
       
        if (hasExploded) return;
        hasExploded = true;

        // 1. 播放爆炸特效
        if (explosionEffect != null)
            Instantiate(explosionEffect, transform.position, Quaternion.identity);

        // 2. 播放爆炸音效
     //   if (explosionSound != null)
      //      AudioSource.PlayClipAtPoint(explosionSound, transform.position);

        // 3. 检测范围内的所有可伤害目标
        Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius, hittableLayers);
        foreach (Collider hit in hits)
        {
            // 计算距离和伤害
            float distance = Vector3.Distance(transform.position, hit.transform.position);
            float t = Mathf.Clamp01(distance / explosionRadius);
            float damage = Mathf.Lerp(maxDamage, minDamage, t);
          
            // --- 对敌人造成伤害 ---
            EnemyAI enemy = hit.GetComponent<EnemyAI>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage);
                continue;
            }

            // --- 对玩家造成伤害 ---
            PlayerStatus player = hit.GetComponent<PlayerStatus>();
            if (player != null)
            {
                
                player.TakeDamage(damage);
            }
        }

        // 4. 销毁手雷物体
        if (this != null && gameObject != null)
            Destroy(gameObject);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}