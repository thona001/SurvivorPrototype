using UnityEngine;

// 마법 화살: 가장 가까운 적을 향해 자동으로 발사.
public class MagicBolt : Weapon
{
    public override string DisplayName => "마법 화살";

    float baseDamage = 10f;
    float baseCooldown = 1.0f;
    int baseCount = 1;
    int pierce = 0;
    float timer;

    public override string NextLevelDescription
    {
        get
        {
            switch (level + 1)
            {
                case 2: return "화살 +1발";
                case 3: return "피해 +5";
                case 4: return "적 1마리 관통";
                case 5: return "화살 +1발, 발사 속도 +20%";
                default: return "";
            }
        }
    }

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
            Projectile.Spawn(origin, dir, 11f, baseDamage * player.damageMultiplier, pierce, 0.3f * player.areaMultiplier, new Color(0.75f, 0.9f, 1f));
        }
    }
}
