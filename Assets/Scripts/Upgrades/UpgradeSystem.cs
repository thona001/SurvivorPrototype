using System;
using System.Collections.Generic;
using UnityEngine;

// 레벨업할 때 보여줄 선택지 하나
public class UpgradeOption
{
    public string title;
    public string description;
    public Action apply;
}

// 레벨업 선택지를 만들어 주는 곳.
// 새 무기/새 능력치를 추가하려면 아래 목록에 한 줄씩 추가하세요.
public static class UpgradeSystem
{
    class WeaponDef
    {
        public Type type;
        public string name;
        public string newDescription;
    }

    static readonly WeaponDef[] Weapons =
    {
        new WeaponDef { type = typeof(MagicBolt),   name = "마법 화살",     newDescription = "가장 가까운 적에게 화살을 자동 발사" },
        new WeaponDef { type = typeof(OrbitBlades), name = "회전 칼날",     newDescription = "주위를 도는 칼날이 닿는 적을 벱니다" },
        new WeaponDef { type = typeof(HolyAura),    name = "성스러운 오라", newDescription = "주변의 모든 적에게 지속 피해" },
    };

    class PassiveDef
    {
        public string id;
        public string name;
        public string description;
        public int maxStacks;
        public Action<Player> apply;
    }

    static readonly PassiveDef[] Passives =
    {
        new PassiveDef { id = "might",  name = "힘",        description = "모든 무기 피해 +15%",     maxStacks = 5, apply = p => p.damageMultiplier += 0.15f },
        new PassiveDef { id = "haste",  name = "속사",      description = "무기 재사용 시간 -8%",    maxStacks = 5, apply = p => p.cooldownMultiplier *= 0.92f },
        new PassiveDef { id = "boots",  name = "신발",      description = "이동 속도 +10%",          maxStacks = 5, apply = p => p.moveSpeed *= 1.1f },
        new PassiveDef { id = "heart",  name = "심장",      description = "최대 체력 +20, 체력 20 회복", maxStacks = 5, apply = p => { p.maxHp += 20f; p.Heal(20f); } },
        new PassiveDef { id = "magnet", name = "자석",      description = "보석 줍기 범위 +30%",      maxStacks = 5, apply = p => p.pickupRadius *= 1.3f },
        new PassiveDef { id = "area",   name = "확장",      description = "무기 범위/크기 +10%",       maxStacks = 5, apply = p => p.areaMultiplier += 0.1f },
        new PassiveDef { id = "multi",  name = "분신술",    description = "투사체 +1",               maxStacks = 2, apply = p => p.extraProjectiles += 1 },
        new PassiveDef { id = "armor",  name = "갑옷",      description = "받는 피해 -1",            maxStacks = 5, apply = p => p.armor += 1f },
        new PassiveDef { id = "regen",  name = "재생",      description = "초당 체력 0.3 회복",       maxStacks = 5, apply = p => p.regen += 0.3f },
    };

    // 이번 판에서 각 능력치를 몇 번 골랐는지
    static readonly Dictionary<string, int> passiveStacks = new Dictionary<string, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => passiveStacks.Clear();

    public static void ResetRun() => passiveStacks.Clear();

    public static int GetStacks(string id) => passiveStacks.TryGetValue(id, out int n) ? n : 0;

    public static List<UpgradeOption> Roll(Player player, int count)
    {
        var pool = new List<UpgradeOption>();

        foreach (var def in Weapons)
        {
            var owned = player.GetComponent(def.type) as Weapon;
            if (owned == null)
            {
                var d = def;
                pool.Add(new UpgradeOption
                {
                    title = $"<color=#ffd75e>새 무기</color>  {d.name}",
                    description = d.newDescription,
                    apply = () => player.gameObject.AddComponent(d.type),
                });
            }
            else if (!owned.IsMaxLevel)
            {
                var w = owned;
                pool.Add(new UpgradeOption
                {
                    title = $"{w.DisplayName}  Lv {w.level + 1}",
                    description = w.NextLevelDescription,
                    apply = () => w.LevelUp(),
                });
            }
        }

        foreach (var def in Passives)
        {
            int stacks = GetStacks(def.id);
            if (stacks >= def.maxStacks) continue;
            var d = def;
            pool.Add(new UpgradeOption
            {
                title = $"{d.name}  Lv {stacks + 1}",
                description = d.description,
                apply = () =>
                {
                    d.apply(player);
                    passiveStacks[d.id] = GetStacks(d.id) + 1;
                },
            });
        }

        // 섞어서 앞에서부터 count개
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }
        if (pool.Count > count) pool.RemoveRange(count, pool.Count - count);

        // 모든 걸 다 올렸으면 회복으로 대신
        if (pool.Count == 0)
        {
            pool.Add(new UpgradeOption { title = "회복", description = "체력 30 회복", apply = () => player.Heal(30f) });
        }
        return pool;
    }
}
