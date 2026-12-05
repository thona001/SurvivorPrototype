using System.Collections.Generic;
using UnityEngine;

// 회전 칼날: 플레이어 주위를 빙글빙글 돌며 닿는 적에게 피해.
public class OrbitBlades : Weapon
{
    public override string DisplayName => "회전 칼날";

    int bladeCount = 2;
    float damage = 8f;
    float orbitRadius = 1.8f;
    float rotateSpeed = 180f; // 초당 회전 각도
    const float HitInterval = 0.4f; // 같은 적을 다시 때리기까지 대기 시간

    float angle;
    readonly List<Transform> blades = new List<Transform>();
    readonly Dictionary<Enemy, float> nextHitTime = new Dictionary<Enemy, float>();
    float cleanupTimer;

    public override string NextLevelDescription
    {
        get
        {
            switch (level + 1)
            {
                case 2: return "칼날 +1개";
                case 3: return "피해 +5, 회전 속도 +25%";
                case 4: return "칼날 +1개";
                case 5: return "회전 반경 +30%, 피해 +5";
                default: return "";
            }
        }
    }

    protected override void OnLevelUp()
    {
        switch (level)
        {
            case 2: bladeCount++; break;
            case 3: damage += 5f; rotateSpeed *= 1.25f; break;
            case 4: bladeCount++; break;
            case 5: orbitRadius *= 1.3f; damage += 5f; break;
        }
        RebuildBlades();
    }

    void Start()
    {
        RebuildBlades();
    }

    void RebuildBlades()
    {
        foreach (var b in blades) if (b != null) Destroy(b.gameObject);
        blades.Clear();
        for (int i = 0; i < bladeCount; i++)
        {
            var sr = SpriteFactory.CreateSpriteObject("Blade", SpriteFactory.Square, new Color(1f, 0.85f, 0.3f), 0.45f, 4);
            blades.Add(sr.transform);
        }
    }

    void Update()
    {
        bool active = CanAct;
        foreach (var b in blades) b.gameObject.SetActive(player != null && !player.IsDead);
        if (!active) return;

        angle += rotateSpeed * Time.deltaTime;
        float radius = orbitRadius * player.areaMultiplier;
        float bladeSize = 0.45f * player.areaMultiplier;
        Vector2 center = player.transform.position;

        for (int i = 0; i < blades.Count; i++)
        {
            float a = (angle + 360f * i / blades.Count) * Mathf.Deg2Rad;
            Vector2 pos = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            blades[i].position = pos;
            blades[i].rotation = Quaternion.Euler(0f, 0f, angle * 2f);
            blades[i].localScale = Vector3.one * bladeSize;
            HitEnemiesAt(pos, bladeSize * 0.6f, center);
        }

        // 죽은 적 정리 (메모리 관리)
        cleanupTimer -= Time.deltaTime;
        if (cleanupTimer <= 0f)
        {
            cleanupTimer = 3f;
            var dead = new List<Enemy>();
            foreach (var kv in nextHitTime) if (kv.Key == null) dead.Add(kv.Key);
            foreach (var d in dead) nextHitTime.Remove(d);
        }
    }

    void HitEnemiesAt(Vector2 pos, float bladeRadius, Vector2 center)
    {
        var enemies = Enemy.All;
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (e == null || e.IsDead) continue;
            float hitDist = bladeRadius + e.Radius;
            Vector2 ePos = e.transform.position;
            if ((ePos - pos).sqrMagnitude > hitDist * hitDist) continue;
            if (nextHitTime.TryGetValue(e, out float t) && Time.time < t) continue;

            nextHitTime[e] = Time.time + HitInterval;
            e.TakeDamage(damage * player.damageMultiplier, ePos - center);
        }
    }

    void OnDestroy()
    {
        foreach (var b in blades) if (b != null) Destroy(b.gameObject);
    }
}
