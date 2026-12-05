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

// 스테이지 안에서 레벨업할 때 고르는 능력치.
// 무기는 상점에서 사고 장착하므로 여기에는 능력치만 있어요.
// 스테이지가 끝나면 사라지는 효과라 상점 강화보다 작게 잡았습니다.
// 새 능력치를 추가하려면 아래 목록에 한 줄씩 추가하세요.
public static class UpgradeSystem
{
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
        new PassiveDef { id = "might",  name = "세척력",       description = "모든 무기 세척력 +8%",   maxStacks = 5, apply = p => p.damageMultiplier += 0.08f },
        new PassiveDef { id = "haste",  name = "빠른 손놀림",  description = "무기 재사용 시간 -5%",   maxStacks = 5, apply = p => p.cooldownMultiplier *= 0.95f },
        new PassiveDef { id = "boots",  name = "미끄럼 신발",  description = "이동 속도 +6%",          maxStacks = 5, apply = p => p.moveSpeed *= 1.06f },
        new PassiveDef { id = "heart",  name = "튼튼함",       description = "최대 체력 +10, 체력 10 회복", maxStacks = 5, apply = p => { p.maxHp += 10f; p.Heal(10f); } },
        new PassiveDef { id = "magnet", name = "흡수 스펀지",  description = "보석 줍기 범위 +20%",     maxStacks = 5, apply = p => p.pickupRadius *= 1.2f },
        new PassiveDef { id = "area",   name = "넓은 물줄기",  description = "무기 범위/크기 +6%",      maxStacks = 5, apply = p => p.areaMultiplier += 0.06f },
        new PassiveDef { id = "armor",  name = "방수 앞치마",  description = "받는 피해 -1",           maxStacks = 3, apply = p => p.armor += 1f },
        new PassiveDef { id = "regen",  name = "상쾌함",       description = "초당 체력 0.2 회복",      maxStacks = 5, apply = p => p.regen += 0.2f },
    };

    // 이번 스테이지에서 각 능력치를 몇 번 골랐는지
    static readonly Dictionary<string, int> passiveStacks = new Dictionary<string, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => passiveStacks.Clear();

    public static void ResetRun() => passiveStacks.Clear();

    public static int GetStacks(string id) => passiveStacks.TryGetValue(id, out int n) ? n : 0;

    public static List<UpgradeOption> Roll(Player player, int count)
    {
        var pool = new List<UpgradeOption>();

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
