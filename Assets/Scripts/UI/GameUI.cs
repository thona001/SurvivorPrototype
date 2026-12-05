using UnityEngine;

// 화면 UI (체력바, 경험치바, 남은 시간, 레벨업 선택창, 결과 화면).
// 상점 화면은 GameUI.Shop.cs 에 따로 있어요.
// 프로토타입이라 Unity의 간단한 IMGUI(OnGUI)로 그립니다. 나중에 예쁜 UI로 교체할 부분입니다.
// 데미지 숫자, 맞았을 때 빨간 테두리 같은 연출은 Juice 의 값을 읽어서 그립니다.
public partial class GameUI : MonoBehaviour
{
    const float ReferenceHeight = 720f; // 이 높이를 기준으로 UI 크기를 맞춤
    const float ChoiceInputDelay = 0.3f; // 레벨업 창이 뜬 직후 실수로 고르지 않게 잠깐 기다림
    static readonly Color GoldColor = new Color(1f, 0.82f, 0.3f);
    static readonly Color WaterColor = new Color(0.55f, 0.85f, 1f);

    GUIStyle labelStyle, bigStyle, titleStyle, cardStyle, smallStyle, buttonStyle;
    GUIStyle labelCentered, labelRight, popupStyle, popupBigStyle, bossStyle;
    GUIStyle resultTitleStyle, rowLeft, rowRight, goldStyle, shopDescStyle, smallButtonStyle;
    GUIStyle shopTitleStyle, tabStyle, cardTitle, cardText, cardSmall, photoName, photoGlyph;
    float scale;

    // 결과 화면 / 상점
    bool resultSeen;
    float resultShownAt;
    bool shopOpen;
    float shopOpenedAt;
    float boughtAt = -10f;
    string shopMessage;

    float shownXp;            // 화면에 보이는 경험치 바 (실제 값을 부드럽게 따라감)
    int shownLevel = -1;
    float levelPopAt = -10f;  // 레벨 글자가 통통 튄 시각
    float hpTrail = 1f;       // 체력바 뒤에 남는 하얀 '깎인 양'
    float choicesShownAt;     // 레벨업 선택지가 나타난 시각
    object lastChoices;
    Texture2D vignette;
    float washedPopAt = -10f; // 씻긴 수 글자가 통통 튄 시각
    int shownWashed;

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.Player == null) return;
        float udt = Time.unscaledDeltaTime;

        // 경험치 바: 레벨이 오르면 0부터 다시 차오름
        float targetXp = gm.XpToNext > 0f ? gm.Xp / gm.XpToNext : 0f;
        if (shownLevel != gm.Level)
        {
            if (shownLevel >= 0)
            {
                shownXp = 0f;
                levelPopAt = Time.unscaledTime;
            }
            shownLevel = gm.Level;
        }
        shownXp = Mathf.Lerp(shownXp, targetXp, 1f - Mathf.Exp(-12f * udt));

        // 체력바: 하얀 부분이 천천히 따라 줄어듦
        float hp01 = gm.Player.maxHp > 0f ? gm.Player.hp / gm.Player.maxHp : 0f;
        hpTrail = hpTrail < hp01 ? hp01 : Mathf.MoveTowards(hpTrail, hp01, 0.6f * udt);

        if (gm.IsEnded && !resultSeen)
        {
            resultSeen = true;
            resultShownAt = Time.unscaledTime;
        }

        if (gm.Washed != shownWashed)
        {
            shownWashed = gm.Washed;
            washedPopAt = Time.unscaledTime;
        }

        // 새 선택지가 뜰 때마다 등장 애니메이션 다시 시작
        if (gm.state == GameManager.State.LevelUp && !ReferenceEquals(gm.CurrentChoices, lastChoices))
        {
            lastChoices = gm.CurrentChoices;
            choicesShownAt = Time.unscaledTime;
        }
    }

    void OnDestroy()
    {
        if (vignette != null) Destroy(vignette);
        DestroyShopTextures();
    }

    void OnGUI()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.Player == null) return;

        EnsureStyles();
        scale = Screen.height / ReferenceHeight;
        ResetMatrix();
        float W = Screen.width / scale;
        float H = ReferenceHeight;

        HandleKeys(gm);
        DrawPopups();
        if (!shopOpen) DrawHud(gm, W);
        DrawBossBanner(W, H);
        DrawHurtVignette(W, H);

        switch (gm.state)
        {
            case GameManager.State.LevelUp: DrawLevelUp(gm, W, H); break;
            case GameManager.State.Paused: DrawPause(gm, W, H); break;
            case GameManager.State.GameOver:
            case GameManager.State.TimeUp:
                if (shopOpen) DrawShop(gm, W, H);
                else DrawResult(gm, W, H);
                break;
        }

        DrawLevelFlash(W, H);
    }

    bool ChoicesReady => Time.unscaledTime - choicesShownAt >= ChoiceInputDelay;

    void HandleKeys(GameManager gm)
    {
        var e = Event.current;
        if (e.type != EventType.KeyDown) return;

        if (gm.IsEnded)
        {
            if (e.keyCode == KeyCode.R) { gm.Restart(); e.Use(); }
            else if (e.keyCode == KeyCode.U && !shopOpen) { OpenShop(); e.Use(); }
            else if (e.keyCode == KeyCode.Escape && shopOpen) { shopOpen = false; e.Use(); }
            else if (shopOpen) HandleShopKeys(e);
            return;
        }

        if (gm.state == GameManager.State.LevelUp)
        {
            if (!ChoicesReady) return;
            if (e.keyCode == KeyCode.Alpha1 || e.keyCode == KeyCode.Keypad1) { gm.Choose(0); e.Use(); }
            else if (e.keyCode == KeyCode.Alpha2 || e.keyCode == KeyCode.Keypad2) { gm.Choose(1); e.Use(); }
            else if (e.keyCode == KeyCode.Alpha3 || e.keyCode == KeyCode.Keypad3) { gm.Choose(2); e.Use(); }
            else if (e.keyCode == KeyCode.Alpha4 || e.keyCode == KeyCode.Keypad4) { gm.Choose(3); e.Use(); }
        }
        else if (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.P)
        {
            gm.TogglePause();
            e.Use();
        }
    }

    void OpenShop()
    {
        shopOpen = true;
        shopOpenedAt = Time.unscaledTime;
        shopMessage = null;
    }

    void DrawHud(GameManager gm, float W)
    {
        // 경험치 바 (화면 맨 위)
        Bar(new Rect(0, 0, W, 14), shownXp, new Color(0f, 0f, 0f, 0.6f), new Color(0.35f, 0.65f, 1f));

        // 레벨이 오르면 글자가 통통 튐
        float lvT = (Time.unscaledTime - levelPopAt) / 0.4f;
        float lvScale = lvT < 1f ? 1f + 0.5f * Mathf.Sin(Mathf.Clamp01(lvT) * Mathf.PI) : 1f;
        ScaleAround(new Vector2(40, 30), lvScale);
        GUI.Label(new Rect(10, 16, 200, 30), $"Lv {gm.Level}", labelStyle);
        ResetMatrix();

        var oldColor = GUI.color;

        // 남은 시간 (마지막 5초는 빨갛게 두근두근)
        float left = gm.TimeLeft;
        int secs = Mathf.CeilToInt(left);
        bool hurry = left <= 5f && gm.IsPlaying;
        float beat = hurry ? 1f + 0.18f * Mathf.Max(0f, Mathf.Sin((left % 1f) * Mathf.PI)) : 1f;
        ScaleAround(new Vector2(W / 2, 36), beat);
        GUI.color = hurry ? new Color(1f, 0.45f, 0.4f) : Color.white;
        GUI.Label(new Rect(W / 2 - 100, 16, 200, 40), $"{secs / 60}:{secs % 60:00}", bigStyle);
        ResetMatrix();
        GUI.color = oldColor;

        // 씻긴 수 (늘 때마다 통통) + 모은 골드
        float wk = (Time.unscaledTime - washedPopAt) / 0.2f;
        float wpop = wk >= 0f && wk < 1f ? 1f + 0.25f * Mathf.Sin(wk * Mathf.PI) : 1f;
        ScaleAround(new Vector2(W - 16, 30), wpop); // 오른쪽 끝 기준으로 커져서 화면 밖으로 안 나감
        GUI.color = WaterColor;
        GUI.Label(new Rect(W - 266, 16, 250, 30), $"씻긴 적 {gm.Washed}", labelRight);
        ResetMatrix();
        GUI.color = GoldColor;
        GUI.Label(new Rect(W - 266, 44, 250, 30), $"골드 +{gm.StageGold}", labelRight);
        if (gm.Player.revives > 0) GUI.Label(new Rect(W - 266, 72, 250, 30), $"부활 {gm.Player.revives}", labelRight);
        GUI.color = oldColor;

        // 플레이어 발밑 체력바
        var cam = Camera.main;
        var p = gm.Player;
        if (cam != null && !p.IsDead)
        {
            Vector3 sp = cam.WorldToScreenPoint(p.transform.position + Vector3.down * 0.7f);
            float x = sp.x / scale;
            float y = (Screen.height - sp.y) / scale;
            var r = new Rect(x - 25, y, 50, 6);
            Bar(r, hpTrail, new Color(0f, 0f, 0f, 0.7f), new Color(1f, 1f, 1f, 0.85f));
            Bar(r, p.hp / p.maxHp, Color.clear, new Color(1f, 0.3f, 0.3f));
        }

        // 보유 무기 목록 (왼쪽 아래)
        float wy = ReferenceHeight - 24;
        foreach (var w in p.GetComponents<Weapon>())
        {
            GUI.Label(new Rect(10, wy, 300, 24), $"{w.DisplayName}  Lv {w.level}", smallStyle);
            wy -= 22;
        }
    }

    // 적 머리 위로 떠오르는 데미지 숫자
    void DrawPopups()
    {
        var j = Juice.Instance;
        var cam = Camera.main;
        if (j == null || cam == null || Event.current.type != EventType.Repaint) return;

        var old = GUI.color;
        for (int i = 0; i < Juice.PopupCount; i++)
        {
            var p = Juice.Popups[i];
            float k = p.age / p.life;
            Vector3 wp = p.worldPos + Vector3.up * (j.popupRise * Ease.OutCubic(k));
            Vector3 sp = cam.WorldToScreenPoint(wp);
            float x = sp.x / scale;
            float y = (Screen.height - sp.y) / scale;

            float alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            float pop = p.big
                ? Mathf.Lerp(1.7f, 1f, Ease.OutCubic(k / 0.25f))
                : Mathf.Lerp(1.3f, 1f, Ease.OutCubic(k / 0.2f));
            var style = p.big ? popupBigStyle : popupStyle;
            var r = new Rect(x - 60, y - 20, 120, 40);

            ScaleAround(new Vector2(x, y), pop);
            GUI.color = new Color(0f, 0f, 0f, alpha * 0.8f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), p.text, style);
            GUI.color = new Color(p.color.r, p.color.g, p.color.b, alpha);
            GUI.Label(r, p.text, style);
        }
        ResetMatrix();
        GUI.color = old;
    }

    void DrawBossBanner(float W, float H)
    {
        if (Juice.BossBanner <= 0f) return;

        float elapsed = Juice.BossBannerDuration - Juice.BossBanner;
        float s = Mathf.Max(0.01f, Ease.OutBack(elapsed / 0.35f));
        float alpha = Mathf.Clamp01(Juice.BossBanner / 0.4f);

        var old = GUI.color;
        ScaleAround(new Vector2(W / 2, H * 0.28f), s);
        GUI.color = new Color(0f, 0f, 0f, alpha * 0.8f);
        GUI.Label(new Rect(2, H * 0.28f - 28, W, 60), "보스 등장!", bossStyle);
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(new Rect(0, H * 0.28f - 30, W, 60), "보스 등장!", bossStyle);
        ResetMatrix();
        GUI.color = old;
    }

    void DrawHurtVignette(float W, float H)
    {
        if (Juice.HurtFlash <= 0f) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 0.15f, 0.15f, Juice.HurtFlash * 0.5f);
        GUI.DrawTexture(new Rect(0, 0, W, H), Vignette);
        GUI.color = old;
    }

    void DrawLevelFlash(float W, float H)
    {
        if (Juice.LevelFlash <= 0f) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 0.95f, 0.6f, Ease.OutCubic(Juice.LevelFlash) * 0.55f);
        GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
        GUI.color = old;
    }

    void DrawLevelUp(GameManager gm, float W, float H)
    {
        float t = Time.unscaledTime - choicesShownAt;
        Dim(W, H, Mathf.Clamp01(t / 0.15f));

        // 제목이 튀어나옴
        float titleY = H * 0.18f;
        ScaleAround(new Vector2(W / 2, titleY + 30), Mathf.Max(0.01f, Ease.OutBack(t / 0.35f)));
        GUI.Label(new Rect(0, titleY, W, 60), "레벨 업!", titleStyle);
        ResetMatrix();

        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((t - 0.1f) / 0.2f));
        var choices = gm.CurrentChoices;
        string keys = choices.Count >= 4 ? "1 · 2 · 3 · 4" : "1 · 2 · 3";
        GUI.Label(new Rect(0, titleY + 60, W, 30), $"하나를 고르세요  (마우스 클릭 또는 숫자키 {keys})", labelCentered);

        // 카드가 하나씩 아래에서 올라옴 (선택지가 많으면 카드를 좁게)
        float gap = 24f, cardH = 170f;
        float cardW = Mathf.Min(260f, (W - 40f - (choices.Count - 1) * gap) / Mathf.Max(1, choices.Count));
        float totalW = choices.Count * cardW + (choices.Count - 1) * gap;
        float x0 = (W - totalW) / 2f;
        float y = H * 0.4f;
        bool ready = ChoicesReady;

        for (int i = 0; i < choices.Count; i++)
        {
            float a = Ease.OutCubic((t - 0.12f - i * 0.06f) / 0.25f);
            var c = choices[i];
            var r = new Rect(x0 + i * (cardW + gap), y + (1f - a) * 40f, cardW, cardH);
            GUI.color = new Color(1f, 1f, 1f, a);
            string text = $"<size=13><color=#9aa4b2>[{i + 1}]</color></size>\n<b>{c.title}</b>\n\n<size=15>{c.description}</size>";
            if (GUI.Button(r, text, cardStyle) && ready) gm.Choose(i);
        }
        GUI.color = old;
    }

    void DrawPause(GameManager gm, float W, float H)
    {
        Dim(W, H, 1f);
        GUI.Label(new Rect(0, H * 0.3f, W, 60), "일시정지", titleStyle);
        if (GUI.Button(new Rect(W / 2 - 110, H * 0.3f + 90, 220, 50), "계속하기 (Esc)", buttonStyle)) gm.TogglePause();
    }

    // 결과 화면: 이번 스테이지 기록 + 받은 골드 정산
    void DrawResult(GameManager gm, float W, float H)
    {
        bool timeUp = gm.state == GameManager.State.TimeUp;
        string title = timeUp ? "스테이지 끝!" : "쓰러졌어요";
        Color color = timeUp ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.45f, 0.45f);

        float t = Time.unscaledTime - resultShownAt;
        Dim(W, H, Mathf.Clamp01(t / 0.3f));

        float y = H * 0.1f;
        resultTitleStyle.normal.textColor = color;
        ScaleAround(new Vector2(W / 2, y + 30), Mathf.Max(0.01f, Ease.OutBack(t / 0.4f)));
        GUI.Label(new Rect(0, y, W, 60), title, resultTitleStyle);
        ResetMatrix();

        var r = gm.LastReward;
        var old = GUI.color;

        // 씻긴 수 (크게) + 최고 기록
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((t - 0.15f) / 0.2f));
        GUI.Label(new Rect(0, y + 70, W, 40), $"씻긴 적  {r.washed}마리", bigStyle);
        if (r.newBest)
        {
            float bp = 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);
            ScaleAround(new Vector2(W / 2, y + 126), bp);
            GUI.color = new Color(GoldColor.r, GoldColor.g, GoldColor.b, GUI.color.a);
            GUI.Label(new Rect(0, y + 112, W, 28), $"최고 기록!  (이전 {r.previousBest}마리)", labelCentered);
            ResetMatrix();
        }
        else
        {
            GUI.Label(new Rect(0, y + 112, W, 28), $"최고 기록 {MetaProgress.BestWashed}마리", labelCentered);
        }
        GUI.color = old;

        // 골드 정산 줄들이 하나씩 나타남
        float boxW = 400f, rowH = 30f;
        float bx = (W - boxW) / 2f;
        float by = y + 160;
        int row = 0;
        RewardRow(bx, by, boxW, rowH, row++, t, $"씻긴 적이 준 골드", $"+{r.baseGold}");
        if (r.multiplier > 1.001f) RewardRow(bx, by, boxW, rowH, row++, t, "사진 골드 보너스", $"x{r.multiplier:0.00}");

        // 합계가 0부터 올라감
        float countStart = 0.35f + row * 0.12f;
        float k = Mathf.Clamp01((t - countStart) / 0.8f);
        int shown = Mathf.RoundToInt(r.total * Ease.OutCubic(k));
        float totalY = by + row * rowH + 14;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((t - countStart) / 0.15f));
        float landed = (t - countStart - 0.8f) / 0.3f; // 다 올라간 순간 한 번 튐
        float pop = landed > 0f && landed < 1f ? 1f + 0.25f * Mathf.Sin(landed * Mathf.PI) : 1f;
        ScaleAround(new Vector2(W / 2, totalY + 22), pop);
        GUI.Label(new Rect(0, totalY, W, 44), $"+{shown} 골드", goldStyle);
        ResetMatrix();
        GUI.Label(new Rect(0, totalY + 44, W, 26), $"보유 골드  {MetaProgress.Gold}", labelCentered);
        GUI.color = old;

        float btnY = totalY + 90;
        if (GUI.Button(new Rect(W / 2 - 230, btnY, 220, 50), "상점 (U)", buttonStyle)) OpenShop();
        if (GUI.Button(new Rect(W / 2 + 10, btnY, 220, 50), "다음 스테이지 (R)", buttonStyle)) gm.Restart();
    }

    void RewardRow(float x, float y, float w, float h, int index, float t, string label, string value)
    {
        var old = GUI.color;
        float a = Ease.OutCubic((t - 0.35f - index * 0.12f) / 0.2f);
        GUI.color = new Color(1f, 1f, 1f, a);
        var r = new Rect(x + (1f - a) * 30f, y + index * h, w, h);
        GUI.Label(r, label, rowLeft);
        GUI.Label(r, value, rowRight);
        GUI.color = old;
    }

    // ---- 그리기 도우미 ----

    void ResetMatrix()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
    }

    // pivot(UI 좌표)을 중심으로 s배 확대해서 그리도록 설정
    void ScaleAround(Vector2 pivot, float s)
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f))
            * Matrix4x4.Translate(new Vector3(pivot.x, pivot.y, 0f))
            * Matrix4x4.Scale(new Vector3(s, s, 1f))
            * Matrix4x4.Translate(new Vector3(-pivot.x, -pivot.y, 0f));
    }

    void EnsureStyles()
    {
        if (labelStyle != null) return;

        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        labelStyle.normal.textColor = Color.white;

        labelRight = new GUIStyle(labelStyle) { alignment = TextAnchor.UpperRight };

        labelCentered = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Normal, fontSize = 18 };

        smallStyle = new GUIStyle(labelStyle) { fontSize = 15, fontStyle = FontStyle.Normal };
        smallStyle.normal.textColor = new Color(0.85f, 0.9f, 1f);

        bigStyle = new GUIStyle(labelStyle) { fontSize = 30, alignment = TextAnchor.UpperCenter };

        titleStyle = new GUIStyle(labelStyle) { fontSize = 44, alignment = TextAnchor.MiddleCenter };
        titleStyle.normal.textColor = new Color(1f, 0.9f, 0.4f);

        bossStyle = new GUIStyle(titleStyle) { fontSize = 40 };
        bossStyle.normal.textColor = new Color(1f, 0.35f, 0.35f);

        popupStyle = new GUIStyle(labelStyle) { fontSize = 16, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
        popupBigStyle = new GUIStyle(popupStyle) { fontSize = 22 };

        cardStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 19,
            wordWrap = true,
            richText = true,
            alignment = TextAnchor.UpperCenter,
            padding = new RectOffset(14, 14, 16, 14),
        };
        cardStyle.normal.textColor = Color.white;
        cardStyle.hover.textColor = new Color(1f, 0.95f, 0.6f);

        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20 };
        smallButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = 15 };

        resultTitleStyle = new GUIStyle(titleStyle);

        rowLeft = new GUIStyle(labelStyle) { fontSize = 18, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleLeft };
        rowRight = new GUIStyle(rowLeft) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
        rowRight.normal.textColor = GoldColor;

        goldStyle = new GUIStyle(labelStyle) { fontSize = 32, alignment = TextAnchor.MiddleCenter };
        goldStyle.normal.textColor = GoldColor;

        // 노드 설명 말풍선
        shopDescStyle = new GUIStyle(labelStyle)
        {
            fontSize = 16,
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            richText = true,
            padding = new RectOffset(12, 12, 10, 10),
        };
        shopDescStyle.normal.textColor = new Color(0.85f, 0.9f, 1f);

        // 상점
        shopTitleStyle = new GUIStyle(titleStyle) { fontSize = 36, alignment = TextAnchor.UpperLeft };
        tabStyle = new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
        cardTitle = new GUIStyle(labelStyle) { fontSize = 20, richText = true, alignment = TextAnchor.UpperLeft };
        cardText = new GUIStyle(labelStyle) { fontSize = 15, fontStyle = FontStyle.Normal, richText = true, wordWrap = true, alignment = TextAnchor.UpperLeft };
        cardText.normal.textColor = new Color(0.85f, 0.9f, 1f);
        cardSmall = new GUIStyle(cardText) { fontSize = 13 };
        cardSmall.normal.textColor = new Color(0.65f, 0.7f, 0.8f);
        photoName = new GUIStyle(labelStyle) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
        photoGlyph = new GUIStyle(labelStyle) { fontSize = 34, alignment = TextAnchor.MiddleCenter };
    }

    // 가장자리로 갈수록 진해지는 테두리 그림 (맞았을 때 빨간 효과용)
    Texture2D Vignette
    {
        get
        {
            if (vignette != null) return vignette;
            const int size = 128;
            vignette = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1.4f, d));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }
            vignette.SetPixels32(px);
            vignette.Apply();
            return vignette;
        }
    }

    static void Bar(Rect r, float t, Color background, Color fill)
    {
        var old = GUI.color;
        if (background.a > 0f)
        {
            GUI.color = background;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
        }
        GUI.color = fill;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(t), r.height), Texture2D.whiteTexture);
        GUI.color = old;
    }

    static void Dim(float W, float H, float amount)
    {
        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.65f * amount);
        GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
