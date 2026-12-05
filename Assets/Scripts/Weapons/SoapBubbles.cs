using System.Collections.Generic;
using UnityEngine;

// 비누방울: 플레이어 주위를 빙글빙글 돌며 닿는 적을 씻깁니다.
// 단계별 효과 설명은 Catalog.Weapons 에 있어요 (아래 OnLevelUp 과 맞춰 주세요).
public class SoapBubbles : Weapon
{
    public override string DisplayName => "비누방울";

    int bubbleCount = 2;
    float damage = 8f;
    float orbitRadius = 1.8f;
    float rotateSpeed = 180f; // 초당 회전 각도
    const float HitInterval = 0.4f; // 같은 적을 다시 씻기까지 대기 시간
    const float BaseSize = 0.55f;

    float angle;
    readonly List<Transform> bubbles = new List<Transform>();
    readonly Dictionary<Enemy, float> nextHitTime = new Dictionary<Enemy, float>();
    float cleanupTimer;

    protected override void OnLevelUp()
    {
        switch (level)
        {
            case 2: bubbleCount++; break;
            case 3: damage += 5f; rotateSpeed *= 1.25f; break;
            case 4: bubbleCount++; break;
            case 5: orbitRadius *= 1.3f; damage += 5f; break;
        }
        RebuildBubbles();
    }

    void Start()
    {
        RebuildBubbles();
    }

    void RebuildBubbles()
    {
        foreach (var b in bubbles) if (b != null) Destroy(b.gameObject);
        bubbles.Clear();
        for (int i = 0; i < bubbleCount; i++)
        {
            var sr = SpriteFactory.CreateSpriteObject("Bubble", SpriteFactory.Circle, new Color(0.8f, 0.95f, 1f, 0.75f), BaseSize, 4);
            // 반짝이는 하이라이트
            var shine = SpriteFactory.CreateSpriteObject("Shine", SpriteFactory.Circle, new Color(1f, 1f, 1f, 0.9f), 0.28f, 5, sr.transform);
            shine.transform.localPosition = new Vector3(-0.18f, 0.18f, 0f);
            bubbles.Add(sr.transform);
        }
    }

    void Update()
    {
        bool active = CanAct;
        foreach (var b in bubbles) b.gameObject.SetActive(player != null && !player.IsDead);
        if (!active) return;

        angle += rotateSpeed * Time.deltaTime;
        float radius = orbitRadius * player.areaMultiplier;
        float size = BaseSize * player.areaMultiplier;
        Vector2 center = player.transform.position;

        for (int i = 0; i < bubbles.Count; i++)
        {
            float a = (angle + 360f * i / bubbles.Count) * Mathf.Deg2Rad;
            Vector2 pos = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            bubbles[i].position = pos;
            float wobble = 1f + 0.06f * Mathf.Sin(Time.time * 9f + i); // 말랑말랑
            bubbles[i].localScale = new Vector3(size * wobble, size / wobble, 1f);
            HitEnemiesAt(pos, size * 0.5f, center);
        }

        // 사라진 적 정리 (메모리 관리)
        cleanupTimer -= Time.deltaTime;
        if (cleanupTimer <= 0f)
        {
            cleanupTimer = 3f;
            var gone = new List<Enemy>();
            foreach (var kv in nextHitTime) if (kv.Key == null) gone.Add(kv.Key);
            foreach (var d in gone) nextHitTime.Remove(d);
        }
    }

    void HitEnemiesAt(Vector2 pos, float bubbleRadius, Vector2 center)
    {
        var enemies = Enemy.All;
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (e == null || e.IsDead) continue;
            float hitDist = bubbleRadius + e.Radius;
            Vector2 ePos = e.transform.position;
            if ((ePos - pos).sqrMagnitude > hitDist * hitDist) continue;
            if (nextHitTime.TryGetValue(e, out float t) && Time.time < t) continue;

            nextHitTime[e] = Time.time + HitInterval;
            e.TakeDamage(damage * player.damageMultiplier, ePos - center);
        }
    }

    void OnDestroy()
    {
        foreach (var b in bubbles) if (b != null) Destroy(b.gameObject);
    }
}
