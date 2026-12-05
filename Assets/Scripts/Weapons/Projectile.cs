using System.Collections.Generic;
using UnityEngine;

// 일직선으로 날아가 적을 맞히는 투사체.
public class Projectile : MonoBehaviour
{
    Vector2 direction;
    float speed;
    float damage;
    float lifetime;
    int pierceLeft; // 몇 마리를 더 뚫고 지나갈 수 있는지
    float radius;
    readonly HashSet<Enemy> alreadyHit = new HashSet<Enemy>();

    public static Projectile Spawn(Vector2 position, Vector2 direction, float speed, float damage, int pierce, float size, Color color)
    {
        var sr = SpriteFactory.CreateSpriteObject("Projectile", SpriteFactory.Circle, color, size, 4);
        sr.transform.position = position;
        var p = sr.gameObject.AddComponent<Projectile>();
        p.direction = direction.normalized;
        p.speed = speed;
        p.damage = damage;
        p.pierceLeft = pierce;
        p.lifetime = 2.5f;
        p.radius = size * 0.5f;
        return p;
    }

    void Update()
    {
        transform.position += (Vector3)(direction * speed * Time.deltaTime);

        lifetime -= Time.deltaTime;
        if (lifetime <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 pos = transform.position;
        var enemies = Enemy.All;
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (e == null || e.IsDead || alreadyHit.Contains(e)) continue;

            float hitDist = radius + e.Radius;
            if (((Vector2)e.transform.position - pos).sqrMagnitude > hitDist * hitDist) continue;

            alreadyHit.Add(e);
            e.TakeDamage(damage, direction);
            pierceLeft--;
            if (pierceLeft < 0)
            {
                Destroy(gameObject);
                return;
            }
        }
    }
}
