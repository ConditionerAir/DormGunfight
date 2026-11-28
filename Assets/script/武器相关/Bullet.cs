using StarterAssets;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 100f;
    public float damage = 10f;
    public float lifetime = 5f;
    public GameObject impactEffect;        // 击中墙壁/地面的通用特效（弹孔、火花）
    public GameObject bloodEffectPrefab;   // 击中敌人时的血粒子特效
    public LayerMask hitLayerMask;

    private Rigidbody _rb;
    private float raycastDistance;

    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.velocity = transform.forward * speed;
        Destroy(gameObject, lifetime);
        raycastDistance = speed * Time.fixedDeltaTime * 1.5f;
    }

    void Update()
    {
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, raycastDistance, hitLayerMask))
        {
            // 造成伤害
            ApplyDamage(hit.collider);

            // 根据是否敌人选择特效
            if (hit.collider.GetComponent<EnemyAI>() != null)
            {
                HUDManager hud = FindObjectOfType<HUDManager>();//通过实时查找的方式显示光标如果用单例没法使用空值判断
                if (hud != null) hud.ShowHitMarker();
                if (bloodEffectPrefab != null)
                    Instantiate(bloodEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal));
            }
            else
            {
                if (impactEffect != null)
                    Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal));
            }
            Destroy(gameObject);
        }
    }
    //以下是碰撞检测代码,但不知为何碰撞检测失效所以改用上方射线检测,作此保留
    //void OnCollisionEnter(Collision collision)
    //{
    //    int targetLayer = collision.collider.gameObject.layer;
    //    if ((hitLayerMask.value & (1 << targetLayer)) == 0) return;

    //    ApplyDamage(collision.collider);

    //    ContactPoint contact = collision.GetContact(0);

    //    if (collision.collider.GetComponent<EnemyAI>() != null|| collision.collider.GetComponent<FirstPersonController>() != null)
    //    {
    //        if (bloodEffectPrefab != null)
    //            Instantiate(bloodEffectPrefab, contact.point, Quaternion.LookRotation(contact.normal));
    //    }
    //    else 
    //    {
    //        if (impactEffect != null)
    //            Instantiate(impactEffect, contact.point, Quaternion.LookRotation(contact.normal));
    //    }

    //    _rb.velocity = Vector3.zero;
    //    _rb.Sleep();
    //    Destroy(gameObject);
    //}

    void ApplyDamage(Collider hitCollider)
    {
        // 检查是否击中头部标记
        HeadshotHitbox headshot = hitCollider.GetComponent<HeadshotHitbox>();
        if (headshot != null)
        {
            // 击中了头部，从父物体获取 EnemyAI 并调用爆头伤害
            EnemyAI enemy = hitCollider.GetComponentInParent<EnemyAI>();
            if (enemy != null)
            {
                enemy.TakeHeadshotDamage(damage);

                // 显示爆头提示
                HUDManager hud = FindObjectOfType<HUDManager>();
                if (hud != null) hud.ShowHeadshotMarker();

                return;
            }
        }

        // 普通命中逻辑
        EnemyAI enemyNormal = hitCollider.GetComponent<EnemyAI>();
        if (enemyNormal != null)
        {
            enemyNormal.TakeDamage(damage);
            return;
        }

        PlayerStatus player = hitCollider.GetComponent<PlayerStatus>();
        if (player == null) player = hitCollider.GetComponentInParent<PlayerStatus>();
        if (player != null)
        {
            player.TakeDamage(damage);
        }
    }
}