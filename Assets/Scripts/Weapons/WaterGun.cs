using UnityEngine;

// 물총: 가장 가까운 더러운 적에게 물줄기를 자동으로 쏩니다.
// 단계별 효과 설명은 Catalog.Weapons 에 있어요 (아래 OnLevelUp 과 맞춰 주세요).
public class WaterGun : Weapon
{
    public override string DisplayName => "물총";

    float baseDamage = 10f;
    float baseCooldown = 0.9f;
    int baseCount = 1;
    int pierce = 0;
    float timer;

    protected override void OnLevelUp()
    {
        switch (level)
        {
            case 2: baseCount += 1; break;
            case 3: baseDamage += 5f; break;
            case 4: pierce += 1; break;
            case 5: baseCount += 1; baseCooldown *= 0.8f; break;
        }
    }

    void Update()
    {
        if (!CanAct) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        Vector2 origin = player.transform.position;
        var target = Enemy.FindNearest(origin, 12f);
        if (target == null)
        {
            timer = 0.1f; // 적이 없으면 잠깐 뒤 다시 확인
            return;
        }

        timer = baseCooldown * player.cooldownMultiplier;

        Vector2 aim = ((Vector2)target.transform.position - origin).normalized;
        int count = baseCount + player.extraProjectiles;
        const float spread = 12f; // 여러 발일 때 부채꼴 각도 간격
        float start = -spread * (count - 1) / 2f;
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Quaternion.Euler(0f, 0f, start + spread * i) * aim;
            Projectile.Spawn(origin, dir, 12f, baseDamage * player.damageMultiplier, pierce, 0.3f * player.areaMultiplier, new Color(0.55f, 0.85f, 1f));
        }
    }
}
