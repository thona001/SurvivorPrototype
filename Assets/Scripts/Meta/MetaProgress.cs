using System;
using System.Collections.Generic;
using UnityEngine;

// 스테이지가 끝나도 남는 것: 골드, 무기(보유/강화/장착), 스테이지 아이템, 사진, 최고 기록.
// 상점에서 사고, 다음 스테이지를 시작할 때 플레이어에게 적용됩니다.
// 저장은 PlayerPrefs(이 컴퓨터의 Unity 저장소)에 JSON 한 덩어리로 됩니다.
// 파는 물건의 이름/가격/효과는 Catalog.cs 에 있어요.
public static class MetaProgress
{
    [Serializable]
    class IdValue
    {
        public string id;
        public int value;
    }

    [Serializable]
    class SaveData
    {
        public int version = 2;
        public int gold;
        public int bestWashed;
        public int slots = Catalog.StartSlots;
        public List<IdValue> weapons = new List<IdValue>();   // 무기 단계 (0 = 없음)
        public List<string> equipped = new List<string>();    // 장착한 무기 id
        public List<IdValue> items = new List<IdValue>();     // 스테이지 아이템 단계
        public List<string> itemsOff = new List<string>();    // 꺼 둔 아이템 id
        public List<IdValue> photos = new List<IdValue>();    // 사진 장수
    }

    const string SaveKey = "survivor.save.v2";

    static SaveData data;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => data = null; // 다음에 쓸 때 저장된 값을 다시 읽음

    static SaveData D
    {
        get
        {
            if (data != null) return data;
            string json = PlayerPrefs.GetString(SaveKey, "");
            data = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<SaveData>(json);
            if (data == null)
            {
                // 처음 시작: 물총 1단계를 가지고 장착한 상태
                data = new SaveData();
                Set(data.weapons, "watergun", 1);
                data.equipped.Add("watergun");
            }
            return data;
        }
    }

    static void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(D));
        PlayerPrefs.Save();
    }

    static int Get(List<IdValue> list, string id)
    {
        foreach (var e in list) if (e.id == id) return e.value;
        return 0;
    }

    static void Set(List<IdValue> list, string id, int value)
    {
        foreach (var e in list)
        {
            if (e.id != id) continue;
            e.value = value;
            return;
        }
        list.Add(new IdValue { id = id, value = value });
    }

    static bool TrySpend(int cost)
    {
        if (D.gold < cost) return false;
        D.gold -= cost;
        return true;
    }

    // ================= 골드 / 기록 =================

    public static int Gold => D.gold;
    public static int BestWashed => D.bestWashed;

    public static void AddGold(int amount)
    {
        D.gold = Mathf.Max(0, D.gold + amount);
        Save();
    }

    // ================= 무기 =================

    public static int WeaponLevel(int i) => Get(D.weapons, Catalog.Weapons[i].id);
    public static bool OwnsWeapon(int i) => WeaponLevel(i) > 0;
    public static bool IsEquipped(int i) => D.equipped.Contains(Catalog.Weapons[i].id);
    public static int EquippedCount => D.equipped.Count;
    public static int Slots => D.slots;

    public static int NextSlotCost => D.slots - Catalog.StartSlots < Catalog.SlotCosts.Length ? Catalog.SlotCosts[D.slots - Catalog.StartSlots] : -1;

    public static int WeaponUpgradeCost(int i)
    {
        int lv = WeaponLevel(i);
        var costs = Catalog.Weapons[i].upgradeCosts;
        return lv > 0 && lv < costs.Length ? costs[lv] : -1; // -1 = 최대
    }

    public static bool BuyWeapon(int i)
    {
        if (OwnsWeapon(i) || !TrySpend(Catalog.Weapons[i].buyCost)) return false;
        Set(D.weapons, Catalog.Weapons[i].id, 1);
        if (D.equipped.Count < D.slots) D.equipped.Add(Catalog.Weapons[i].id); // 빈 칸이 있으면 바로 장착
        Save();
        return true;
    }

    public static bool UpgradeWeapon(int i)
    {
        int cost = WeaponUpgradeCost(i);
        if (cost < 0 || !TrySpend(cost)) return false;
        Set(D.weapons, Catalog.Weapons[i].id, WeaponLevel(i) + 1);
        Save();
        return true;
    }

    // 장착/해제. 실패하면 이유를 돌려줌 (성공하면 null)
    public static string ToggleEquip(int i)
    {
        string id = Catalog.Weapons[i].id;
        if (!OwnsWeapon(i)) return "먼저 무기를 사야 해요";
        if (D.equipped.Contains(id))
        {
            if (D.equipped.Count <= 1) return "무기는 하나 이상 장착해야 해요";
            D.equipped.Remove(id);
        }
        else
        {
            if (D.equipped.Count >= D.slots) return "장착 칸이 꽉 찼어요. 다른 무기를 빼거나 칸을 늘려 주세요";
            D.equipped.Add(id);
        }
        Save();
        return null;
    }

    public static bool BuySlot()
    {
        int cost = NextSlotCost;
        if (cost < 0 || !TrySpend(cost)) return false;
        D.slots++;
        Save();
        return true;
    }

    // ================= 스테이지 아이템 =================

    public static int ItemLevel(int i) => Get(D.items, Catalog.Items[i].id);
    public static bool ItemOn(int i) => !D.itemsOff.Contains(Catalog.Items[i].id);
    public static int ActiveItemLevel(string id)
    {
        int i = Catalog.ItemIndex(id);
        return i < 0 || !ItemOn(i) ? 0 : ItemLevel(i);
    }

    public static int ItemCost(int i)
    {
        int lv = ItemLevel(i);
        return lv >= Catalog.Items[i].maxLevel ? -1 : Catalog.Items[i].CostAt(lv);
    }

    public static bool BuyItem(int i)
    {
        int cost = ItemCost(i);
        if (cost < 0 || !TrySpend(cost)) return false;
        Set(D.items, Catalog.Items[i].id, ItemLevel(i) + 1);
        D.itemsOff.Remove(Catalog.Items[i].id); // 사면 켜짐
        Save();
        return true;
    }

    public static void ToggleItem(int i)
    {
        string id = Catalog.Items[i].id;
        if (!D.itemsOff.Remove(id)) D.itemsOff.Add(id);
        Save();
    }

    // 스테이지에 쓰는 배율
    public static float CrowdMultiplier => 1f + 0.25f * ActiveItemLevel("crowd");
    public static float GrimeHpMultiplier => 1f + 0.4f * ActiveItemLevel("grime");
    public static float GrimeXpMultiplier => 1f + 0.5f * ActiveItemLevel("grime");

    // ================= 사진 =================

    public static int PhotoCount(int i) => Get(D.photos, Catalog.Photos[i].id);

    public static int PhotosCollected
    {
        get
        {
            int n = 0;
            for (int i = 0; i < Catalog.Photos.Length; i++) if (PhotoCount(i) > 0) n++;
            return n;
        }
    }

    // 사진 보유 효과 총량
    public static float PhotoTotal(Catalog.Stat stat)
    {
        float v = 0f;
        for (int i = 0; i < Catalog.Photos.Length; i++)
        {
            var p = Catalog.Photos[i];
            if (p.stat == stat) v += p.perCopy * Mathf.Min(PhotoCount(i), p.maxStack);
        }
        return v;
    }

    public struct DrawResult
    {
        public int photo;     // Catalog.Photos 번호
        public bool isNew;    // 처음 나온 사진
        public int copies;    // 뽑은 뒤 가진 장수
        public int refund;    // 효과가 다 쌓여서 돌려받은 골드 (0이면 효과가 쌓임)
    }

    // 사진 뽑기. 골드가 모자라면 null
    public static List<DrawResult> Draw(int count, int cost)
    {
        if (!TrySpend(cost)) return null;
        var results = new List<DrawResult>();
        for (int n = 0; n < count; n++)
        {
            float r = UnityEngine.Random.value;
            var rarity = r < Catalog.CommonChance ? Catalog.Rarity.Common
                       : r < Catalog.CommonChance + Catalog.RareChance ? Catalog.Rarity.Rare
                       : Catalog.Rarity.Legendary;
            var pool = new List<int>();
            for (int i = 0; i < Catalog.Photos.Length; i++) if (Catalog.Photos[i].rarity == rarity) pool.Add(i);
            int pick = pool[UnityEngine.Random.Range(0, pool.Count)];

            int before = PhotoCount(pick);
            var def = Catalog.Photos[pick];
            var res = new DrawResult { photo = pick, isNew = before == 0, copies = before + 1 };
            if (before >= def.maxStack)
            {
                res.refund = Catalog.DuplicateRefund[(int)def.rarity];
                D.gold += res.refund;
            }
            Set(D.photos, def.id, before + 1);
            results.Add(res);
        }
        Save();
        return results;
    }

    // ================= 스테이지 시작 / 끝 =================

    public static float StageSeconds(float baseSeconds) => baseSeconds + PhotoTotal(Catalog.Stat.StageTime);
    public static float GoldMultiplier => 1f + PhotoTotal(Catalog.Stat.Gold);

    // 새 스테이지를 시작할 때: 사진 효과, 아이템, 장착한 무기를 플레이어에게 적용
    public static void ApplyTo(Player player)
    {
        foreach (Catalog.Stat stat in Enum.GetValues(typeof(Catalog.Stat)))
        {
            float v = PhotoTotal(stat);
            if (v > 0f) Catalog.ApplyStat(player, stat, v);
        }
        player.xpMultiplier += 0.1f * ActiveItemLevel("xp");

        foreach (var id in D.equipped)
        {
            int i = Catalog.WeaponIndex(id);
            if (i < 0) continue;
            var w = (Weapon)player.gameObject.AddComponent(Catalog.Weapons[i].type);
            w.SetLevel(WeaponLevel(i));
        }
        player.hp = player.maxHp;
    }

    public struct StageReward
    {
        public int washed;
        public int baseGold;
        public float multiplier;
        public int total;
        public bool newBest;
        public int previousBest;
    }

    // 스테이지가 끝났을 때 한 번 부름: 골드를 계산해서 저장
    public static StageReward AwardStage(int washed, int baseGold)
    {
        var r = new StageReward
        {
            washed = washed,
            baseGold = baseGold,
            multiplier = GoldMultiplier,
            previousBest = D.bestWashed,
        };
        r.total = Mathf.RoundToInt(baseGold * r.multiplier);
        r.newBest = washed > D.bestWashed;
        if (r.newBest) D.bestWashed = washed;
        D.gold += r.total;
        Save();
        return r;
    }

    // 테스트용: 저장을 모두 지움
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
        data = null;
    }
}
