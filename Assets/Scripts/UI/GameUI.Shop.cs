using System.Collections.Generic;
using UnityEngine;

// 상점 화면 (스테이지가 끝난 뒤 결과 화면의 "상점"에서 열림)
// 탭: 무기(사기/강화/장착) · 스테이지(적 수, 찌든 때, 경험치) · 사진 뽑기 · 사진첩
// 파는 물건의 숫자는 Catalog.cs, 저장은 MetaProgress.cs 에 있어요.
public partial class GameUI
{
    enum ShopTab { Weapons, Stage, Draw, Album }
    static readonly string[] TabNames = { "무기", "스테이지", "사진 뽑기", "사진첩" };

    ShopTab shopTab = ShopTab.Weapons;
    float tabChangedAt;
    bool shopMessageGood;     // 좋은 소식이면 금색, 아니면 빨간색
    float shopMessageAt = -10f;
    int popCard = -1;         // 방금 산 카드 (통통 튀게)
    List<MetaProgress.DrawResult> lastDraw;
    float drawAt = -10f;
    GUIStyle shopBtn, cardRight, cardCenter;
    readonly Dictionary<string, Texture2D> photoImages = new Dictionary<string, Texture2D>();

    void HandleShopKeys(Event e)
    {
        int n = -1;
        if (e.keyCode == KeyCode.Alpha1 || e.keyCode == KeyCode.Keypad1) n = 0;
        else if (e.keyCode == KeyCode.Alpha2 || e.keyCode == KeyCode.Keypad2) n = 1;
        else if (e.keyCode == KeyCode.Alpha3 || e.keyCode == KeyCode.Keypad3) n = 2;
        else if (e.keyCode == KeyCode.Alpha4 || e.keyCode == KeyCode.Keypad4) n = 3;
        if (n < 0) return;
        SetTab((ShopTab)n);
        e.Use();
    }

    void SetTab(ShopTab tab)
    {
        if (shopTab == tab) return;
        shopTab = tab;
        tabChangedAt = Time.unscaledTime;
        popCard = -1;
    }

    void DestroyShopTextures() => photoImages.Clear(); // Resources 에서 불러온 그림은 Unity가 관리

    void DrawShop(GameManager gm, float W, float H)
    {
        if (shopBtn == null)
        {
            shopBtn = new GUIStyle(GUI.skin.button) { fontSize = 15, richText = true };
            cardRight = new GUIStyle(cardSmall) { alignment = TextAnchor.UpperRight };
            cardCenter = new GUIStyle(cardText) { alignment = TextAnchor.MiddleCenter };
        }

        float now = Time.unscaledTime;
        Dim(W, H, 1.45f);

        GUI.Label(new Rect(24, 10, 400, 50), "상점", shopTitleStyle);

        // 보유 골드 (살 때마다 통통)
        float gk = (now - boughtAt) / 0.3f;
        float gpop = gk > 0f && gk < 1f ? 1f + 0.2f * Mathf.Sin(gk * Mathf.PI) : 1f;
        ScaleAround(new Vector2(W - 130, 34), gpop);
        GUI.Label(new Rect(W - 260, 12, 240, 44), $"{MetaProgress.Gold} 골드", goldStyle);
        ResetMatrix();

        // 탭
        var old = GUI.color;
        for (int i = 0; i < TabNames.Length; i++)
        {
            bool active = (int)shopTab == i;
            GUI.color = active ? GoldColor : new Color(0.75f, 0.78f, 0.85f);
            if (GUI.Button(new Rect(24 + i * 164, 66, 156, 40), $"{TabNames[i]} ({i + 1})", tabStyle)) SetTab((ShopTab)i);
        }
        GUI.color = old;

        // 내용 (탭을 바꾸면 살짝 올라오며 나타남)
        float ta = Ease.OutCubic((now - tabChangedAt) / 0.2f);
        var area = new Rect(24, 122 + (1f - ta) * 12f, W - 48, 500);
        GUI.color = new Color(1f, 1f, 1f, ta);
        switch (shopTab)
        {
            case ShopTab.Weapons: DrawWeaponsTab(area, now); break;
            case ShopTab.Stage: DrawStageTab(area, now); break;
            case ShopTab.Draw: DrawDrawTab(area, now); break;
            case ShopTab.Album: DrawAlbumTab(area, now); break;
        }
        GUI.color = old;

        // 안내 문구
        float ma = 1f - Mathf.Clamp01((now - shopMessageAt - 1.4f) / 0.5f);
        if (!string.IsNullOrEmpty(shopMessage) && ma > 0f)
        {
            Color mc = shopMessageGood ? GoldColor : new Color(1f, 0.6f, 0.55f);
            GUI.color = new Color(mc.r, mc.g, mc.b, ma);
            GUI.Label(new Rect(24, H - 52, W - 470, 30), shopMessage, labelCentered);
            GUI.color = old;
        }

        if (GUI.Button(new Rect(W - 420, H - 62, 190, 46), "뒤로 (Esc)", buttonStyle)) shopOpen = false;
        if (GUI.Button(new Rect(W - 220, H - 62, 200, 46), "다음 스테이지 (R)", buttonStyle)) gm.Restart();
    }

    // ================= 무기 =================

    void DrawWeaponsTab(Rect area, float now)
    {
        var old = GUI.color;
        GUI.Label(new Rect(area.x, area.y, 600, 28),
            $"장착 칸  <color=#{Hex(WaterColor)}>{MetaProgress.EquippedCount} / {MetaProgress.Slots}</color>   <size=14><color=#9aa4b2>장착한 무기만 스테이지에 들고 가요</color></size>", cardTitle);
        int slotCost = MetaProgress.NextSlotCost;
        if (slotCost > 0)
        {
            if (GUI.Button(new Rect(area.x + 560, area.y - 2, 220, 32), $"장착 칸 늘리기  {CostText(slotCost)}", shopBtn))
            {
                if (MetaProgress.BuySlot()) Bought(-1, "장착 칸이 늘었어요!");
                else NotEnough(slotCost);
            }
        }

        var ws = Catalog.Weapons;
        float gap = 16f;
        float cw = (area.width - gap * (ws.Length - 1)) / ws.Length;
        float ch = 420f;
        for (int i = 0; i < ws.Length; i++)
        {
            var def = ws[i];
            int lv = MetaProgress.WeaponLevel(i);
            bool owned = lv > 0;
            bool equipped = MetaProgress.IsEquipped(i);
            var r = new Rect(area.x + i * (cw + gap), area.y + 44, cw, ch);
            PopScale(i, r, now);

            Color border = equipped ? WaterColor : owned ? new Color(0.45f, 0.48f, 0.55f) : new Color(0.28f, 0.3f, 0.34f);
            Panel(r, border, new Color(0.1f, 0.11f, 0.14f, 0.97f), equipped ? 3f : 2f);

            float x = r.x + 16, w = r.width - 32, y = r.y + 14;
            GUI.Label(new Rect(x, y, w, 30), $"<b>{def.name}</b>", cardTitle);
            if (equipped)
            {
                GUI.color = WaterColor;
                GUI.Label(new Rect(x, y + 2, w, 26), $"<color=#{Hex(WaterColor)}>장착 중</color>", cardRight);
                GUI.color = old;
            }
            y += 34;
            GUI.Label(new Rect(x, y, w, 50), def.description, cardText);
            y += 56;

            // 단계 칸
            GUI.Label(new Rect(x, y, w, 22), owned ? $"강화 단계  Lv {lv} / {Weapon.MaxLevel}" : "아직 없음", cardSmall);
            y += 22;
            Pips(new Rect(x, y, w, 8), lv, Weapon.MaxLevel, GoldColor);
            y += 22;

            // 단계별 효과 목록 (찍은 단계는 밝게)
            for (int L = 2; L <= Weapon.MaxLevel; L++)
            {
                bool got = lv >= L;
                string c = got ? Hex(GoldColor) : "7d8696";
                GUI.Label(new Rect(x, y, w, 22), $"<color=#{c}>Lv {L}  {def.levelNotes[L - 1]}</color>", cardSmall);
                y += 22;
            }

            // 버튼
            float by = r.yMax - 98;
            if (!owned)
            {
                if (GUI.Button(new Rect(x, by + 46, w, 40), $"사기  {CostText(def.buyCost)}", shopBtn))
                {
                    if (MetaProgress.BuyWeapon(i)) Bought(i, $"{def.name}을(를) 샀어요!" + (MetaProgress.IsEquipped(i) ? " 바로 장착했어요" : " 장착 칸이 꽉 차서 가방에 넣었어요"));
                    else NotEnough(def.buyCost);
                }
            }
            else
            {
                int up = MetaProgress.WeaponUpgradeCost(i);
                if (up > 0)
                {
                    if (GUI.Button(new Rect(x, by, w, 40), $"강화  {CostText(up)}", shopBtn))
                    {
                        if (MetaProgress.UpgradeWeapon(i)) Bought(i, $"{def.name} Lv {MetaProgress.WeaponLevel(i)}!  {def.levelNotes[MetaProgress.WeaponLevel(i) - 1]}");
                        else NotEnough(up);
                    }
                }
                else
                {
                    GUI.Label(new Rect(x, by + 8, w, 26), $"<color=#{Hex(GoldColor)}>최대 단계</color>", cardCenter);
                }
                if (GUI.Button(new Rect(x, by + 46, w, 40), equipped ? "장착 해제" : "장착하기", shopBtn))
                {
                    string err = MetaProgress.ToggleEquip(i);
                    if (err != null) ShowShopMessage(err);
                    else ShowShopMessage(MetaProgress.IsEquipped(i) ? $"{def.name} 장착!" : $"{def.name}을(를) 뺐어요", true);
                }
            }
        }
    }

    // ================= 스테이지 아이템 =================

    void DrawStageTab(Rect area, float now)
    {
        float baseSecs = GameManager.Instance != null ? GameManager.Instance.stageSeconds : 30f;
        float bonus = MetaProgress.PhotoTotal(Catalog.Stat.StageTime);
        string time = bonus > 0f ? $"{baseSecs:0}초 <color=#{Hex(GoldColor)}>+{bonus:0}초</color>" : $"{baseSecs:0}초";
        GUI.Label(new Rect(area.x, area.y, area.width, 28), $"스테이지 시간 {time}   <size=14><color=#9aa4b2>적이 많고 강할수록 위험하지만, 더 많이 씻겨서 골드와 경험치를 더 벌어요</color></size>", cardTitle);

        var items = Catalog.Items;
        float gap = 16f;
        float cw = Mathf.Min(380f, (area.width - gap * (items.Length - 1)) / items.Length);
        float ch = 300f;
        var old = GUI.color;
        for (int i = 0; i < items.Length; i++)
        {
            var def = items[i];
            int lv = MetaProgress.ItemLevel(i);
            bool on = MetaProgress.ItemOn(i);
            var r = new Rect(area.x + i * (cw + gap), area.y + 44, cw, ch);
            PopScale(i, r, now);

            bool active = lv > 0 && on;
            Panel(r, active ? GoldColor : new Color(0.32f, 0.34f, 0.4f), new Color(0.1f, 0.11f, 0.14f, 0.97f), active ? 3f : 2f);

            float x = r.x + 16, w = r.width - 32, y = r.y + 14;
            GUI.Label(new Rect(x, y, w, 30), $"<b>{def.name}</b>", cardTitle);
            y += 36;
            GUI.Label(new Rect(x, y, w, 46), $"단계마다: {def.perLevel}", cardText);
            y += 54;
            GUI.Label(new Rect(x, y, w, 22), $"Lv {lv} / {def.maxLevel}" + (def.toggleable && lv > 0 ? (on ? "   <color=#8fe39a>켜짐</color>" : "   <color=#ff8a7a>꺼짐</color>") : ""), cardSmall);
            y += 22;
            Pips(new Rect(x, y, w, 8), lv, def.maxLevel, active ? GoldColor : new Color(0.6f, 0.62f, 0.68f));
            y += 22;
            GUI.Label(new Rect(x, y, w, 40), "지금: " + ItemEffectNow(def.id), cardText);

            float by = r.yMax - 98;
            int cost = MetaProgress.ItemCost(i);
            if (cost > 0)
            {
                if (GUI.Button(new Rect(x, by, w, 40), $"올리기  {CostText(cost)}", shopBtn))
                {
                    if (MetaProgress.BuyItem(i)) Bought(i, $"{def.name} Lv {MetaProgress.ItemLevel(i)}!");
                    else NotEnough(cost);
                }
            }
            else
            {
                GUI.Label(new Rect(x, by + 8, w, 26), $"<color=#{Hex(GoldColor)}>최대 단계</color>", cardCenter);
            }
            if (def.toggleable && lv > 0)
            {
                if (GUI.Button(new Rect(x, by + 46, w, 40), on ? "끄기 (다음 스테이지에 안 씀)" : "켜기", shopBtn))
                {
                    MetaProgress.ToggleItem(i);
                    ShowShopMessage($"{def.name} {(MetaProgress.ItemOn(i) ? "켜짐" : "꺼짐")}", true);
                }
            }
        }
        GUI.color = old;
    }

    static string ItemEffectNow(string id)
    {
        switch (id)
        {
            case "crowd": return MetaProgress.ActiveItemLevel(id) > 0 ? $"적 +{(MetaProgress.CrowdMultiplier - 1f) * 100f:0}%" : "없음";
            case "grime": return MetaProgress.ActiveItemLevel(id) > 0 ? $"적 체력 +{(MetaProgress.GrimeHpMultiplier - 1f) * 100f:0}%, 경험치 +{(MetaProgress.GrimeXpMultiplier - 1f) * 100f:0}%" : "없음";
            case "xp": return MetaProgress.ActiveItemLevel(id) > 0 ? $"경험치 +{MetaProgress.ActiveItemLevel(id) * 10}%" : "없음";
        }
        return "";
    }

    // ================= 사진 뽑기 =================

    void DrawDrawTab(Rect area, float now)
    {
        var old = GUI.color;
        var left = new Rect(area.x, area.y, 360, 440);
        Panel(left, new Color(0.45f, 0.48f, 0.55f), new Color(0.1f, 0.11f, 0.14f, 0.97f), 2f);
        float x = left.x + 18, w = left.width - 36, y = left.y + 16;
        GUI.Label(new Rect(x, y, w, 30), "<b>사진 뽑기</b>", cardTitle);
        y += 38;
        GUI.Label(new Rect(x, y, w, 70), "씻겨 준 친구들의 사진을 모아요.\n<color=#8fe39a>꽝은 없어요!</color> 같은 사진이 또 나오면 보유 효과가 쌓여요.", cardText);
        y += 78;
        foreach (Catalog.Rarity rar in new[] { Catalog.Rarity.Common, Catalog.Rarity.Rare, Catalog.Rarity.Legendary })
        {
            float chance = rar == Catalog.Rarity.Common ? Catalog.CommonChance : rar == Catalog.Rarity.Rare ? Catalog.RareChance : 1f - Catalog.CommonChance - Catalog.RareChance;
            GUI.Label(new Rect(x, y, w, 24), $"<color=#{Hex(Catalog.RarityColor(rar))}>{Catalog.RarityName(rar)}</color>   {chance * 100f:0}%", cardText);
            y += 24;
        }
        y += 8;
        GUI.Label(new Rect(x, y, w, 44), "효과가 다 쌓인 사진이 또 나오면 골드로 조금 돌려받아요.", cardSmall);

        if (GUI.Button(new Rect(x, left.yMax - 112, w, 44), $"1장 뽑기  {CostText(Catalog.DrawCost)}", shopBtn)) DoDraw(1, Catalog.DrawCost);
        if (GUI.Button(new Rect(x, left.yMax - 60, w, 44), $"5장 뽑기  {CostText(Catalog.DrawFiveCost)}  <size=12>(50 할인)</size>", shopBtn)) DoDraw(5, Catalog.DrawFiveCost);

        // 오른쪽: 방금 뽑은 사진들이 한 장씩 뒤집히며 나타남
        var right = new Rect(left.xMax + 24, area.y, area.width - left.width - 24, 440);
        if (lastDraw == null || lastDraw.Count == 0)
        {
            GUI.color = new Color(1f, 1f, 1f, 0.5f);
            GUI.Label(new Rect(right.x, right.y + 180, right.width, 30), "뽑은 사진이 여기에 나와요", labelCentered);
            GUI.color = old;
            return;
        }

        float pw = 150f, ph = 200f, gap = 18f;
        float total = lastDraw.Count * pw + (lastDraw.Count - 1) * gap;
        float px0 = right.x + (right.width - total) / 2f;
        float py = right.y + 90;
        for (int i = 0; i < lastDraw.Count; i++)
        {
            var res = lastDraw[i];
            var def = Catalog.Photos[res.photo];
            float k = (now - drawAt - i * 0.18f) / 0.35f;
            if (k <= 0f) continue;
            var r = new Rect(px0 + i * (pw + gap), py, pw, ph);

            // 뒤집기: 가로로 납작했다가 펴짐, 펴지는 순간 살짝 커짐
            float flip = Mathf.Clamp01(k);
            float sx = Mathf.Max(0.02f, Ease.OutCubic(flip));
            float pop = k > 1f && k < 1.6f ? 1f + 0.1f * Mathf.Sin((k - 1f) / 0.6f * Mathf.PI) : 1f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f))
                * Matrix4x4.Translate(new Vector3(r.center.x, r.center.y, 0f))
                * Matrix4x4.Scale(new Vector3(sx * pop, pop, 1f))
                * Matrix4x4.Translate(new Vector3(-r.center.x, -r.center.y, 0f));

            // 전설은 뒤에서 빛남
            if (def.rarity == Catalog.Rarity.Legendary)
            {
                float glow = 0.35f + 0.25f * Mathf.Sin(now * 5f);
                GUI.color = new Color(GoldColor.r, GoldColor.g, GoldColor.b, glow);
                GUI.DrawTexture(new Rect(r.x - 10, r.y - 10, r.width + 20, r.height + 20), Texture2D.whiteTexture);
                GUI.color = old;
            }
            DrawPhotoCard(r, res.photo, true);

            // 꼬리표: NEW! / x장 / +골드
            string tag = res.isNew ? $"<color=#{Hex(GoldColor)}><b>NEW!</b></color>"
                       : res.refund > 0 ? $"<color=#9aa4b2>중복  +{res.refund} 골드</color>"
                       : $"<color=#{Hex(WaterColor)}>중복! 효과 쌓임 ({res.copies}장)</color>";
            GUI.Label(new Rect(r.x - 20, r.yMax + 6, r.width + 40, 24), tag, cardCenter);
            ResetMatrix();
        }
    }

    void DoDraw(int count, int cost)
    {
        var res = MetaProgress.Draw(count, cost);
        if (res == null)
        {
            NotEnough(cost);
            return;
        }
        lastDraw = res;
        drawAt = Time.unscaledTime;
        boughtAt = drawAt;
        bool legend = false;
        int news = 0;
        foreach (var r in res)
        {
            if (Catalog.Photos[r.photo].rarity == Catalog.Rarity.Legendary) legend = true;
            if (r.isNew) news++;
        }
        Juice.OnShopCelebrate(legend);
        ShowShopMessage(legend ? "전설 사진이 나왔어요!" : news > 0 ? $"새 사진 {news}장!" : "사진첩에 추가했어요", true);
    }

    // ================= 사진첩 =================

    void DrawAlbumTab(Rect area, float now)
    {
        var photos = Catalog.Photos;
        GUI.Label(new Rect(area.x, area.y, area.width, 28),
            $"모은 사진  <color=#{Hex(GoldColor)}>{MetaProgress.PhotosCollected} / {photos.Length}</color>   <size=14><color=#9aa4b2>가지고만 있어도 효과가 적용돼요 · 마우스를 올리면 자세히</color></size>", cardTitle);

        const int cols = 7;
        float gap = 12f;
        float pw = Mathf.Min(140f, (area.width - 300f - gap * (cols - 1)) / cols);
        float ph = pw * 1.3f;
        int hovered = -1;
        Vector2 mouse = Event.current.mousePosition;
        for (int i = 0; i < photos.Length; i++)
        {
            var r = new Rect(area.x + (i % cols) * (pw + gap), area.y + 44 + (i / cols) * (ph + gap + 18), pw, ph);
            float a = Ease.OutCubic((now - tabChangedAt - i * 0.025f) / 0.25f);
            if (a <= 0f) continue;
            ScaleAround(r.center, 0.85f + 0.15f * a);
            DrawPhotoCard(r, i, MetaProgress.PhotoCount(i) > 0);
            int copies = MetaProgress.PhotoCount(i);
            if (copies > 0)
            {
                var def = photos[i];
                Pips(new Rect(r.x + 8, r.yMax + 6, r.width - 16, 6), Mathf.Min(copies, def.maxStack), def.maxStack, Catalog.RarityColor(def.rarity));
            }
            ResetMatrix();
            if (r.Contains(mouse)) hovered = i;
        }

        // 오른쪽: 보유 효과 합계
        var sum = new Rect(area.xMax - 280, area.y + 44, 280, 2 * (ph + gap + 18) - gap);
        Panel(sum, new Color(0.45f, 0.48f, 0.55f), new Color(0.1f, 0.11f, 0.14f, 0.97f), 2f);
        float y = sum.y + 12;
        GUI.Label(new Rect(sum.x + 14, y, sum.width - 28, 28), "<b>보유 효과 합계</b>", cardTitle);
        y += 34;
        bool any = false;
        foreach (Catalog.Stat stat in System.Enum.GetValues(typeof(Catalog.Stat)))
        {
            float v = MetaProgress.PhotoTotal(stat);
            if (v <= 0f) continue;
            any = true;
            GUI.Label(new Rect(sum.x + 14, y, sum.width - 28, 22), Catalog.FormatStat(stat, v), cardText);
            y += 22;
        }
        if (!any) GUI.Label(new Rect(sum.x + 14, y, sum.width - 28, 44), "아직 없어요. 사진 뽑기 탭에서 사진을 모아 보세요!", cardSmall);

        if (hovered >= 0) DrawPhotoTooltip(hovered, mouse);
    }

    void DrawPhotoTooltip(int i, Vector2 mouse)
    {
        var def = Catalog.Photos[i];
        int copies = MetaProgress.PhotoCount(i);
        string rc = Hex(Catalog.RarityColor(def.rarity));
        string text = copies > 0
            ? $"<b><color=#{rc}>{def.name}</color></b>   <size=13><color=#9aa4b2>{Catalog.RarityName(def.rarity)}</color></size>\n" +
              $"한 장마다: {Catalog.FormatStat(def.stat, def.perCopy)}\n" +
              $"지금: <color=#{Hex(GoldColor)}>{Catalog.FormatStat(def.stat, def.perCopy * Mathf.Min(copies, def.maxStack))}</color>\n" +
              $"<size=13><color=#9aa4b2>{copies}장 가짐 · 효과는 {def.maxStack}장까지 쌓여요</color></size>"
            : $"<b><color=#{rc}>???</color></b>   <size=13><color=#9aa4b2>{Catalog.RarityName(def.rarity)}</color></size>\n아직 못 모은 사진이에요";
        var content = new GUIContent(text);
        const float w = 290f;
        float h = shopDescStyle.CalcHeight(content, w);
        float x = mouse.x + 18f, y = mouse.y + 18f;
        float W = Screen.width / scale;
        if (x + w > W - 10f) x = mouse.x - 18f - w;
        if (y + h > ReferenceHeight - 10f) y = mouse.y - 18f - h;
        Panel(new Rect(x, y, w, h), new Color(GoldColor.r, GoldColor.g, GoldColor.b, 0.8f), new Color(0.08f, 0.09f, 0.11f, 0.97f), 1f);
        GUI.Label(new Rect(x, y, w, h), content, shopDescStyle);
    }

    // 사진 카드 하나 (그림이 Resources/Photos/<id> 에 있으면 그 그림, 없으면 색 + 글자)
    void DrawPhotoCard(Rect r, int index, bool revealed)
    {
        var def = Catalog.Photos[index];
        var old = GUI.color;
        Color rc = Catalog.RarityColor(def.rarity);
        Panel(r, revealed ? rc : rc * 0.45f, new Color(0.96f, 0.95f, 0.92f, revealed ? 1f : 0.12f), def.rarity == Catalog.Rarity.Legendary ? 4f : 3f);

        // 폴라로이드처럼: 위쪽 사진 칸 + 아래 이름
        var pic = new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 48);
        if (revealed)
        {
            var img = PhotoImage(def.id);
            if (img != null)
            {
                GUI.color = old;
                GUI.DrawTexture(pic, img, ScaleMode.ScaleAndCrop);
            }
            else
            {
                GUI.color = def.tint;
                GUI.DrawTexture(pic, Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, 0.35f);
                GUI.DrawTexture(new Rect(pic.x, pic.y, pic.width, pic.height * 0.45f), Texture2D.whiteTexture);
                GUI.color = new Color(0.2f, 0.18f, 0.2f, 0.85f);
                GUI.Label(pic, def.name.Substring(0, 1), photoGlyph);
            }
            GUI.color = new Color(0.15f, 0.15f, 0.18f, 1f);
            GUI.Label(new Rect(r.x + 4, pic.yMax + 2, r.width - 8, 38), def.name, photoName);
        }
        else
        {
            GUI.color = new Color(1f, 1f, 1f, 0.06f);
            GUI.DrawTexture(pic, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, 0.35f);
            GUI.Label(pic, "?", photoGlyph);
        }
        GUI.color = old;
    }

    Texture2D PhotoImage(string id)
    {
        if (!photoImages.TryGetValue(id, out var tex))
        {
            tex = Resources.Load<Texture2D>("Photos/" + id);
            photoImages[id] = tex;
        }
        return tex;
    }

    // ================= 도우미 =================

    void Bought(int card, string message)
    {
        boughtAt = Time.unscaledTime;
        popCard = card;
        ShowShopMessage(message, true);
    }

    void NotEnough(int cost)
    {
        ShowShopMessage($"골드가 {cost - MetaProgress.Gold} 부족해요");
    }

    void ShowShopMessage(string message, bool good = false)
    {
        shopMessage = message;
        shopMessageGood = good;
        shopMessageAt = Time.unscaledTime;
    }

    // 방금 산 카드는 통통 튐
    void PopScale(int card, Rect r, float now)
    {
        float k = (now - boughtAt) / 0.3f;
        float s = card == popCard && k >= 0f && k < 1f ? 1f + 0.05f * Mathf.Sin(k * Mathf.PI) : 1f;
        ScaleAround(r.center, s);
    }

    static string CostText(int cost) =>
        MetaProgress.Gold >= cost ? $"<color=#{Hex(GoldColor)}>{cost} 골드</color>" : $"<color=#ff8a7a>{cost} 골드</color>";

    static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

    static void Panel(Rect r, Color border, Color fill, float thickness)
    {
        var old = GUI.color;
        GUI.color = new Color(border.r, border.g, border.b, border.a * old.a);
        GUI.DrawTexture(new Rect(r.x - thickness, r.y - thickness, r.width + thickness * 2, r.height + thickness * 2), Texture2D.whiteTexture);
        GUI.color = new Color(fill.r, fill.g, fill.b, fill.a * old.a);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    static void Pips(Rect r, int filled, int max, Color color)
    {
        var old = GUI.color;
        float gap = 4f;
        float pw = Mathf.Min(26f, (r.width - gap * (max - 1)) / max);
        for (int i = 0; i < max; i++)
        {
            GUI.color = i < filled ? new Color(color.r, color.g, color.b, old.a) : new Color(1f, 1f, 1f, 0.15f * old.a);
            GUI.DrawTexture(new Rect(r.x + i * (pw + gap), r.y, pw, r.height), Texture2D.whiteTexture);
        }
        GUI.color = old;
    }
}
