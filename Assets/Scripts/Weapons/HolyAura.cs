using UnityEngine;

// 성스러운 오라: 플레이어 주변 원 안의 모든 적에게 주기적으로 피해.
public class HolyAura : Weapon
{
    public override string DisplayName => "성스러운 오라";

    float damage = 4f;
    float radius = 1.6f;
    float tickInterval = 0.5f;
    float timer;
    SpriteRenderer visual;

    public override string NextLevelDescription
    {
        get
        {
            switch (level + 1)
            {
                case 2: return "범위 +20%";
                case 3: return "피해 +3";
                case 4: return "범위 +20%, 피해 간격 -20%";
                case 5: return "피해 +4";
                default: return "";
            }
        }
    }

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
        visual = SpriteFactory.CreateSpriteObject("AuraVisual", SpriteFactory.Circle, new Color(1f, 0.95f, 0.5f, 0.18f), 1f, 1);
    }

    void Update()
    {
        if (visual == null) return;
        visual.gameObject.SetActive(player != null && !player.IsDead);
        if (!CanAct) return;

        float r = radius * player.areaMultiplier;
        visual.transform.position = player.transform.position;
        visual.transform.localScale = Vector3.one * r * 2f;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = tickInterval * player.cooldownMultiplier;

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
