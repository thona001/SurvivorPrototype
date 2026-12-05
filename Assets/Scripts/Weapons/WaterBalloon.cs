using UnityEngine;

// 물풍선: 근처의 무작위 적에게 풍선을 던지고, 떨어진 자리에서 펑 터져 주변을 씻깁니다.
// 단계별 효과 설명은 Catalog.Weapons 에 있어요 (아래 OnLevelUp 과 맞춰 주세요).
public class WaterBalloon : Weapon
{
    public override string DisplayName => "물풍선";

    float damage = 14f;
    float splashRadius = 1.4f;
    float cooldown = 1.6f;
    int count = 1;
    float timer = 0.5f;

    protected override void OnLevelUp()
    {
        switch (level)
        {
            case 2: count += 1; break;
            case 3: splashRadius *= 1.25f; break;
            case 4: damage += 8f; break;
            case 5: count += 1; cooldown *= 0.8f; break;
        }
    }

    void Update()
    {
        if (!CanAct) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = cooldown * player.cooldownMultiplier;

        Vector2 origin = player.transform.position;
        for (int i = 0; i < count; i++)
        {
            Vector2 target = PickTarget(origin);
            BalloonShot.Throw(origin, target, damage * player.damageMultiplier, splashRadius * player.areaMultiplier);
        }
    }

    // 8칸 안의 무작위 적 (없으면 주변 아무 곳)
    static Vector2 PickTarget(Vector2 origin)
    {
        var all = Enemy.All;
        for (int tries = 0; tries < 8 && all.Count > 0; tries++)
        {
            var e = all[Random.Range(0, all.Count)];
            if (e == null || e.IsDead) continue;
            Vector2 p = e.transform.position;
            if ((p - origin).sqrMagnitude <= 64f) return p;
        }
        var near = Enemy.FindNearest(origin, 8f);
        if (near != null) return near.transform.position;
        return origin + Random.insideUnitCircle * 4f;
    }
}

// 날아가는 물풍선 하나: 포물선을 그리며 날아가 떨어지면 터짐
public class BalloonShot : MonoBehaviour
{
    const float FlightTime = 0.5f;
    const float ArcHeight = 1.4f;

    Vector2 from, to;
    float damage, radius, age;
    Transform shadow;

    public static void Throw(Vector2 from, Vector2 to, float damage, float radius)
    {
        var sr = SpriteFactory.CreateSpriteObject("WaterBalloon", SpriteFactory.Circle, new Color(0.45f, 0.75f, 1f), 0.45f, 7);
        sr.transform.position = from;
        var shot = sr.gameObject.AddComponent<BalloonShot>();
        shot.from = from;
        shot.to = to;
        shot.damage = damage;
        shot.radius = radius;
        shot.shadow = SpriteFactory.CreateSpriteObject("BalloonShadow", SpriteFactory.Circle, new Color(0f, 0f, 0f, 0.25f), 0.35f, 3).transform;
        shot.shadow.position = from;
    }

    void Update()
    {
        age += Time.deltaTime;
        float k = Mathf.Clamp01(age / FlightTime);
        Vector2 ground = Vector2.Lerp(from, to, k);
        float height = Mathf.Sin(k * Mathf.PI) * ArcHeight;
        transform.position = ground + Vector2.up * height;
        transform.localScale = Vector3.one * (0.45f + 0.15f * Mathf.Sin(k * Mathf.PI));
        if (shadow != null) shadow.position = ground;

        if (k >= 1f) Burst(ground);
    }

    void Burst(Vector2 at)
    {
        var enemies = Enemy.All;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            var e = enemies[i];
            if (e == null || e.IsDead) continue;
            Vector2 d = (Vector2)e.transform.position - at;
            float hitDist = radius + e.Radius;
            if (d.sqrMagnitude <= hitDist * hitDist) e.TakeDamage(damage, d);
        }
        Juice.OnSplash(at, radius);
        if (shadow != null) Destroy(shadow.gameObject);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (shadow != null) Destroy(shadow.gameObject);
    }
}
