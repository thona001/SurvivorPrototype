using UnityEngine;

// 스프링클러: 플레이어 주변 원 안의 모든 적에게 주기적으로 물을 뿌립니다.
// 단계별 효과 설명은 Catalog.Weapons 에 있어요 (아래 OnLevelUp 과 맞춰 주세요).
public class Sprinkler : Weapon
{
    public override string DisplayName => "스프링클러";

    float damage = 4f;
    float radius = 1.6f;
    float tickInterval = 0.5f;
    float timer;
    float pulse; // 물 뿌릴 때 원이 살짝 커짐
    SpriteRenderer visual;

    protected override void OnLevelUp()
    {
        switch (level)
        {
            case 2: radius *= 1.2f; break;
            case 3: damage += 3f; break;
            case 4: radius *= 1.2f; tickInterval *= 0.8f; break;
            case 5: damage += 4f; break;
        }
    }

    void Start()
    {
        visual = SpriteFactory.CreateSpriteObject("SprinklerVisual", SpriteFactory.Circle, new Color(0.5f, 0.8f, 1f, 0.16f), 1f, 1);
    }

    void Update()
    {
        if (visual == null) return;
        visual.gameObject.SetActive(player != null && !player.IsDead);
        if (!CanAct) return;

        float r = radius * player.areaMultiplier;
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 4f);
        visual.transform.position = player.transform.position;
        visual.transform.localScale = Vector3.one * r * 2f * (1f + 0.06f * pulse);
        visual.color = new Color(0.5f, 0.8f, 1f, 0.16f + 0.12f * pulse);

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = tickInterval * player.cooldownMultiplier;
        pulse = 1f;

        Vector2 center = player.transform.position;
        var enemies = Enemy.All;
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (e == null || e.IsDead) continue;
            float hitDist = r + e.Radius;
            Vector2 ePos = e.transform.position;
            if ((ePos - center).sqrMagnitude <= hitDist * hitDist)
                e.TakeDamage(damage * player.damageMultiplier, ePos - center);
        }
    }

    void OnDestroy()
    {
        if (visual != null) Destroy(visual.gameObject);
    }
}
