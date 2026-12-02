using UnityEngine;

public class BombExplosion : MonoBehaviour
{
    [Header("爆炸物理與傷害設定")]
    public float explosionRadius = 3.5f;
    public float explosionForce = 20f;
    public float maxDamage = 35f;      // 炸彈正中心的最大傷害（100血約炸3下死）
    public float contactFuseTime = 2f;

    private bool hasExploded = false;
    private bool isLaunched = false;
    private bool hasTouchedGround = false;

    public void OnLaunch() => isLaunched = true;

    void OnCollisionEnter2D(Collision2D col)
    {
        if (isLaunched && !hasExploded && !hasTouchedGround)
        {
            hasTouchedGround = true;
            Invoke(nameof(Explode), contactFuseTime);
        }
    }

    public void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
        foreach (var hit in hits)
        {
            if (hit.gameObject == gameObject) continue;

            Vector2 dir = ((Vector2)hit.transform.position - (Vector2)transform.position).normalized + Vector2.up * 0.6f;
            float dist = Vector2.Distance(hit.transform.position, transform.position);
            // 距離衰減：中心 100% 威力，最外圍保底 40% 威力
            float falloff = Mathf.Lerp(1f, 0.4f, Mathf.Clamp01(dist / explosionRadius));
            Vector2 finalForce = dir.normalized * (explosionForce * falloff);

            // 1. 扣除生命值（GG 與 RR 都會扣血）
            CharacterHealth health = hit.GetComponentInParent<CharacterHealth>();
            if (health != null)
            {
                health.TakeDamage(maxDamage * falloff);
            }

            // 2. 檢查是不是主角或角色（套用擊飛失控緩衝與閃紅）
            CharacterMovement2D playerMove = hit.GetComponentInParent<CharacterMovement2D>();
            if (playerMove != null)
            {
                playerMove.ApplyExplosionKnockback(finalForce, 0.35f);
                continue;
            }

            // 3. 其他動態剛體物體
            var rb = hit.GetComponent<Rigidbody2D>();
            if (rb == null) rb = hit.GetComponentInParent<Rigidbody2D>();

            if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
            {
                rb.linearVelocity = Vector2.zero;
                rb.AddForce(finalForce, ForceMode2D.Impulse);
            }
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}