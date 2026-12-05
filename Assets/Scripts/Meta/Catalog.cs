using System;
using UnityEngine;

// 상점에서 파는 모든 것: 무기, 스테이지 아이템, 사진(뽑기).
// 숫자와 설명을 여기서 바꾸면 상점과 게임에 바로 반영됩니다.
public static class Catalog
{
    // ================= 무기 =================
    public class WeaponDef
    {
        public string id;
        public string name;
        public Type type;
        public string description;   // 무기 설명
        public string[] levelNotes;  // levelNotes[n] = n+1 단계로 강화할 때 좋아지는 것 (0번은 비워 둠)
        public int buyCost;          // 처음 살 때 (0 = 처음부터 가지고 있음)
        public int[] upgradeCosts;   // upgradeCosts[n] = n+1 단계로 강화하는 가격 (0번은 비워 둠)
    }

    public static readonly WeaponDef[] Weapons =
    {
        new WeaponDef
        {
            id = "watergun", name = "물총", type = typeof(WaterGun), buyCost = 0,
            description = "가장 가까운 적에게 물줄기를 쏩니다",
            levelNotes = new[] { "", "물줄기 +1발", "세척력 +5", "적 1마리 관통", "물줄기 +1발, 연사 +20%" },
            upgradeCosts = new[] { 0, 40, 90, 160, 260 },
        },
        new WeaponDef
        {
            id = "bubbles", name = "비누방울", type = typeof(SoapBubbles), buyCost = 120,
            description = "주위를 도는 비누방울이 닿는 적을 씻깁니다",
            levelNotes = new[] { "", "방울 +1개", "세척력 +5, 회전 속도 +25%", "방울 +1개", "회전 반경 +30%, 세척력 +5" },
            upgradeCosts = new[] { 0, 60, 120, 200, 300 },
        },
        new WeaponDef
        {
            id = "sprinkler", name = "스프링클러", type = typeof(Sprinkler), buyCost = 160,
            description = "주변의 모든 적에게 계속 물을 뿌립니다",
            levelNotes = new[] { "", "범위 +20%", "세척력 +3", "범위 +20%, 뿌리는 간격 -20%", "세척력 +4" },
            upgradeCosts = new[] { 0, 70, 140, 220, 320 },
        },
        new WeaponDef
        {
            id = "balloon", name = "물풍선", type = typeof(WaterBalloon), buyCost = 220,
            description = "근처 적에게 풍선을 던져 펑! 주변을 한꺼번에 씻깁니다",
            levelNotes = new[] { "", "풍선 +1개", "터지는 범위 +25%", "세척력 +8", "풍선 +1개, 던지는 간격 -20%" },
            upgradeCosts = new[] { 0, 80, 160, 250, 360 },
        },
    };

    // 장착 칸: 처음 2칸, 사서 늘림
    public const int StartSlots = 2;
    public static readonly int[] SlotCosts = { 250, 500 }; // 3번째, 4번째 칸

    // ================= 스테이지 아이템 =================
    public class ItemDef
    {
        public string id;
        public string name;
        public string perLevel;      // 단계마다 효과
        public int maxLevel;
        public int baseCost;
        public int costStep;
        public bool toggleable;      // 켜고 끌 수 있는지 (어려워지는 아이템)

        public int CostAt(int level) => baseCost + costStep * level;
    }

    public static readonly ItemDef[] Items =
    {
        new ItemDef { id = "crowd",  name = "더러운 손님 증가", perLevel = "적이 25% 더 많이 나옴 (더 많이 씻기면 골드도 더!)", maxLevel = 5, baseCost = 60, costStep = 60, toggleable = true },
        new ItemDef { id = "grime",  name = "찌든 때",          perLevel = "적 체력 +40%, 대신 경험치 +50%",                   maxLevel = 5, baseCost = 80, costStep = 70, toggleable = true },
        new ItemDef { id = "xp",     name = "깨끗한 마음",      perLevel = "얻는 경험치 +10%",                                 maxLevel = 5, baseCost = 50, costStep = 50 },
    };

    // ================= 사진 (뽑기) =================
    public enum Rarity { Common, Rare, Legendary }

    // 사진이 주는 보유 효과 종류
    public enum Stat { Damage, Speed, Magnet, MaxHp, Xp, Gold, Armor, Area, Haste, Regen, StageTime, Choices, Projectiles, Revive }

    public class PhotoDef
    {
        public string id;
        public string name;
        public Rarity rarity;
        public Stat stat;
        public float perCopy;        // 한 장당 효과
        public int maxStack;         // 몇 장까지 효과가 쌓이는지 (넘으면 골드로 돌려받음)
        public Color tint;           // 그림이 없을 때 쓰는 색 (Resources/Photos/<id> 그림을 넣으면 그걸 씀)
    }

    public static readonly PhotoDef[] Photos =
    {
        // 일반
        new PhotoDef { id = "slime",   name = "말끔해진 슬라임", rarity = Rarity.Common, stat = Stat.Damage, perCopy = 0.03f, maxStack = 5, tint = new Color(0.55f, 0.9f, 0.5f) },
        new PhotoDef { id = "bat",     name = "웃는 박쥐",       rarity = Rarity.Common, stat = Stat.Speed,  perCopy = 0.03f, maxStack = 5, tint = new Color(0.75f, 0.6f, 1f) },
        new PhotoDef { id = "foam",    name = "몽글몽글 거품",   rarity = Rarity.Common, stat = Stat.Magnet, perCopy = 0.08f, maxStack = 5, tint = new Color(0.85f, 0.95f, 1f) },
        new PhotoDef { id = "line",    name = "바람 부는 빨랫줄", rarity = Rarity.Common, stat = Stat.MaxHp,  perCopy = 8f,    maxStack = 5, tint = new Color(1f, 0.85f, 0.6f) },
        new PhotoDef { id = "bucket",  name = "물 양동이",       rarity = Rarity.Common, stat = Stat.Xp,     perCopy = 0.04f, maxStack = 5, tint = new Color(0.5f, 0.75f, 1f) },
        new PhotoDef { id = "sponge",  name = "노란 스펀지",     rarity = Rarity.Common, stat = Stat.Gold,   perCopy = 0.05f, maxStack = 5, tint = new Color(1f, 0.9f, 0.4f) },
        // 희귀
        new PhotoDef { id = "golem",   name = "반짝이는 골렘",   rarity = Rarity.Rare, stat = Stat.Armor,  perCopy = 1f,    maxStack = 3, tint = new Color(0.8f, 0.7f, 0.55f) },
        new PhotoDef { id = "rainbow", name = "무지개 물줄기",   rarity = Rarity.Rare, stat = Stat.Area,   perCopy = 0.06f, maxStack = 5, tint = new Color(1f, 0.6f, 0.8f) },
        new PhotoDef { id = "sunny",   name = "햇볕 아래 빨래",  rarity = Rarity.Rare, stat = Stat.Haste,  perCopy = 0.04f, maxStack = 5, tint = new Color(1f, 0.8f, 0.35f) },
        new PhotoDef { id = "bath",    name = "거품 목욕",       rarity = Rarity.Rare, stat = Stat.Regen,  perCopy = 0.15f, maxStack = 5, tint = new Color(0.6f, 0.9f, 0.95f) },
        // 전설
        new PhotoDef { id = "duck",    name = "고무 오리",       rarity = Rarity.Legendary, stat = Stat.StageTime,   perCopy = 3f, maxStack = 3, tint = new Color(1f, 0.85f, 0.2f) },
        new PhotoDef { id = "clover",  name = "네잎클로버",      rarity = Rarity.Legendary, stat = Stat.Choices,     perCopy = 1f, maxStack = 1, tint = new Color(0.4f, 0.85f, 0.45f) },
        new PhotoDef { id = "twins",   name = "쌍둥이 물총",     rarity = Rarity.Legendary, stat = Stat.Projectiles, perCopy = 1f, maxStack = 1, tint = new Color(0.4f, 0.7f, 1f) },
        new PhotoDef { id = "angel",   name = "천사 세탁부",     rarity = Rarity.Legendary, stat = Stat.Revive,      perCopy = 1f, maxStack = 1, tint = new Color(1f, 0.95f, 0.85f) },
    };

    // 뽑기 확률 (합이 1)
    public const float CommonChance = 0.65f;
    public const float RareChance = 0.28f;   // 나머지 0.07 = 전설
    public const int DrawCost = 100;
    public const int DrawFiveCost = 450;
    public static readonly int[] DuplicateRefund = { 20, 50, 150 }; // 효과가 다 쌓인 사진이 또 나오면 돌려주는 골드 (일반/희귀/전설)

    public static string RarityName(Rarity r) => r == Rarity.Common ? "일반" : r == Rarity.Rare ? "희귀" : "전설";

    public static Color RarityColor(Rarity r) =>
        r == Rarity.Common ? new Color(0.75f, 0.78f, 0.85f) :
        r == Rarity.Rare ? new Color(0.45f, 0.72f, 1f) :
        new Color(1f, 0.8f, 0.3f);

    // 효과 설명 (value = 쌓인 총량)
    public static string FormatStat(Stat s, float value)
    {
        switch (s)
        {
            case Stat.Damage: return $"세척력 +{value * 100f:0}%";
            case Stat.Speed: return $"이동 속도 +{value * 100f:0}%";
            case Stat.Magnet: return $"보석 줍기 범위 +{value * 100f:0}%";
            case Stat.MaxHp: return $"최대 체력 +{value:0}";
            case Stat.Xp: return $"얻는 경험치 +{value * 100f:0}%";
            case Stat.Gold: return $"얻는 골드 +{value * 100f:0}%";
            case Stat.Armor: return $"받는 피해 -{value:0}";
            case Stat.Area: return $"무기 범위 +{value * 100f:0}%";
            case Stat.Haste: return $"무기 재사용 -{value * 100f:0}%";
            case Stat.Regen: return $"초당 체력 {value:0.##} 회복";
            case Stat.StageTime: return $"스테이지 시간 +{value:0}초";
            case Stat.Choices: return $"레벨업 선택지 +{value:0}";
            case Stat.Projectiles: return $"물줄기 +{value:0}발";
            case Stat.Revive: return "쓰러지면 한 번 다시 일어남";
        }
        return "";
    }

    // 플레이어에게 효과 적용 (value = 쌓인 총량)
    public static void ApplyStat(Player p, Stat s, float value)
    {
        switch (s)
        {
            case Stat.Damage: p.damageMultiplier += value; break;
            case Stat.Speed: p.moveSpeed *= 1f + value; break;
            case Stat.Magnet: p.pickupRadius *= 1f + value; break;
            case Stat.MaxHp: p.maxHp += value; break;
            case Stat.Xp: p.xpMultiplier += value; break;
            case Stat.Armor: p.armor += value; break;
            case Stat.Area: p.areaMultiplier += value; break;
            case Stat.Haste: p.cooldownMultiplier *= 1f - value; break;
            case Stat.Regen: p.regen += value; break;
            case Stat.Choices: p.extraChoices += Mathf.RoundToInt(value); break;
            case Stat.Projectiles: p.extraProjectiles += Mathf.RoundToInt(value); break;
            case Stat.Revive: p.revives += Mathf.RoundToInt(value); break;
            // Gold, StageTime 은 GameManager 가 MetaProgress 에서 직접 읽음
        }
    }

    public static int WeaponIndex(string id) => Array.FindIndex(Weapons, w => w.id == id);
    public static int ItemIndex(string id) => Array.FindIndex(Items, w => w.id == id);
    public static int PhotoIndex(string id) => Array.FindIndex(Photos, w => w.id == id);
}
