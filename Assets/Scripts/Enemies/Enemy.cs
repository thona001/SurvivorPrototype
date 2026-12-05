using System.Collections.Generic;
using UnityEngine;

// 적 한 마리. 플레이어를 쫓아가고, 닿으면 피해를 줍니다.
[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    // 살아있는 모든 적 목록 (무기들이 목표를 찾을 때 사용)
    public static readonly List<Enemy> All = new List<Enemy>();

    public float maxHp;
    public float hp;
    public float speed;
    public float damage;
    public float xpValue;
    public bool isBoss;

    public bool IsDead { get; private set; }
    public float Radius => transform.localScale.x * 0.5f;

    Rigidbody2D rb;
    SpriteRenderer sr;
    Color baseColor;
    float hitFlash;
    float attackCooldown;
    Vector2 knockback;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Init(EnemyType type, float hpMultiplier)
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        maxHp = type.hp * hpMultiplier;
        hp = maxHp;
        speed = type.speed;
        damage = type.damage;
        xpValue = type.xp;
        isBoss = type.isBoss;
        baseColor = type.color;
        sr.color = baseColor;
    }

    void FixedUpdate()
    {
        var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
        if (player == null || player.IsDead || IsDead)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 dir = ((Vector2)player.transform.position - rb.position).normalized;
        rb.linearVelocity = dir * speed + knockback;
        knockback = Vector2.MoveTowards(knockback, Vector2.zero, 25f * Time.fixedDeltaTime);
    }

    void Update()
    {
        if (IsDead) return;

        hitFlash -= Time.deltaTime;
        sr.color = hitFlash > 0f ? Color.white : baseColor;

        var gm = GameManager.Instance;
        if (gm == null || gm.Player == null) return;
        var player = gm.Player;

        Vector2 toPlayer = player.transform.position - transform.position;
        float dist = toPlayer.magnitude;

        // 플레이어와 닿아 있으면 0.5초마다 피해
        attackCooldown -= Time.deltaTime;
        if (dist < Radius + 0.45f && attackCooldown <= 0f)
        {
            player.TakeDamage(damage);
            attackCooldown = 0.5f;
        }

        // 너무 멀어진 적은 플레이어 근처(화면 밖)로 다시 데려옵니다
        if (dist > 28f && !isBoss)
        {
            transform.position = (Vector2)player.transform.position + EnemySpawner.RandomOffscreenOffset();
        }
    }

    public void TakeDamage(float amount, Vector2 hitDirection)
    {
        if (IsDead) return;
        hp -= amount;
        hitFlash = 0.08f;
        if (!isBoss) knockback = hitDirection.normalized * 4f;
        if (hp <= 0f) Die();
    }

    void Die()
    {
        IsDead = true;
        XpGem.Spawn(transform.position, xpValue);
        if (GameManager.Instance != null) GameManager.Instance.OnEnemyKilled(this);
        Destroy(gameObject);
    }

    // pos에서 maxDistance 안에 있는 가장 가까운 적 (없으면 null)
    public static Enemy FindNearest(Vector2 pos, float maxDistance)
    {
        Enemy best = null;
        float bestSqr = maxDistance * maxDistance;
        for (int i = 0; i < All.Count; i++)
        {
            var e = All[i];
            if (e == null || e.IsDead) continue;
            float d = ((Vector2)e.transform.position - pos).sqrMagnitude;
            if (d < bestSqr)
            {
                bestSqr = d;
                best = e;
            }
        }
        return best;
    }
}
