using UnityEngine;

// 화면 UI (체력바, 경험치바, 시간, 레벨업 선택창, 결과 화면).
// 프로토타입이라 Unity의 간단한 IMGUI(OnGUI)로 그립니다. 나중에 예쁜 UI로 교체할 부분입니다.
public class GameUI : MonoBehaviour
{
    const float ReferenceHeight = 720f; // 이 높이를 기준으로 UI 크기를 맞춤

    GUIStyle labelStyle, bigStyle, titleStyle, cardStyle, smallStyle, buttonStyle;
    float scale;

    void OnGUI()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.Player == null) return;

        EnsureStyles();
        scale = Screen.height / ReferenceHeight;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float W = Screen.width / scale;
        float H = ReferenceHeight;

        HandleKeys(gm);
        DrawHud(gm, W);

        switch (gm.state)
        {
            case GameManager.State.LevelUp: DrawLevelUp(gm, W, H); break;
            case GameManager.State.Paused: DrawPause(gm, W, H); break;
            case GameManager.State.GameOver: DrawResult(gm, W, H, "게임 오버", new Color(1f, 0.45f, 0.45f)); break;
            case GameManager.State.Victory: DrawResult(gm, W, H, "생존 성공!", new Color(1f, 0.9f, 0.4f)); break;
        }
    }

    void HandleKeys(GameManager gm)
    {
        var e = Event.current;
        if (e.type != EventType.KeyDown) return;

        if (gm.state == GameManager.State.LevelUp)
        {
            if (e.keyCode == KeyCode.Alpha1 || e.keyCode == KeyCode.Keypad1) { gm.Choose(0); e.Use(); }
            else if (e.keyCode == KeyCode.Alpha2 || e.keyCode == KeyCode.Keypad2) { gm.Choose(1); e.Use(); }
            else if (e.keyCode == KeyCode.Alpha3 || e.keyCode == KeyCode.Keypad3) { gm.Choose(2); e.Use(); }
        }
        else if (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.P)
        {
            gm.TogglePause();
            e.Use();
        }
        else if (e.keyCode == KeyCode.R && (gm.state == GameManager.State.GameOver || gm.state == GameManager.State.Victory))
        {
            gm.Restart();
            e.Use();
        }
    }

    void DrawHud(GameManager gm, float W)
    {
        // 경험치 바 (화면 맨 위)
        Bar(new Rect(0, 0, W, 14), gm.Xp / gm.XpToNext, new Color(0f, 0f, 0f, 0.6f), new Color(0.35f, 0.65f, 1f));
        GUI.Label(new Rect(10, 16, 200, 30), $"Lv {gm.Level}", labelStyle);

        // 남은 시간이 아니라 버틴 시간 표시
        int t = Mathf.FloorToInt(gm.ElapsedTime);
        GUI.Label(new Rect(W / 2 - 100, 16, 200, 40), $"{t / 60:00}:{t % 60:00}", bigStyle);

        GUI.Label(new Rect(W - 210, 16, 200, 30), $"처치 {gm.Kills}", labelRight);

        // 플레이어 발밑 체력바
        var cam = Camera.main;
        var p = gm.Player;
        if (cam != null && !p.IsDead)
        {
            Vector3 sp = cam.WorldToScreenPoint(p.transform.position + Vector3.down * 0.7f);
            float x = sp.x / scale;
            float y = (Screen.height - sp.y) / scale;
            Bar(new Rect(x - 25, y, 50, 6), p.hp / p.maxHp, new Color(0f, 0f, 0f, 0.7f), new Color(1f, 0.3f, 0.3f));
        }

        // 보유 무기 목록 (왼쪽 아래)
        float wy = ReferenceHeight - 24;
        foreach (var w in p.GetComponents<Weapon>())
        {
            GUI.Label(new Rect(10, wy, 300, 24), $"{w.DisplayName}  Lv {w.level}", smallStyle);
            wy -= 22;
        }
    }

    void DrawLevelUp(GameManager gm, float W, float H)
    {
        Dim(W, H);
        GUI.Label(new Rect(0, H * 0.18f, W, 60), "레벨 업!", titleStyle);
        GUI.Label(new Rect(0, H * 0.18f + 60, W, 30), "하나를 고르세요  (마우스 클릭 또는 숫자키 1 · 2 · 3)", labelCentered);

        var choices = gm.CurrentChoices;
        float cardW = 260f, cardH = 170f, gap = 24f;
        float totalW = choices.Count * cardW + (choices.Count - 1) * gap;
        float x0 = (W - totalW) / 2f;
        float y = H * 0.4f;

        for (int i = 0; i < choices.Count; i++)
        {
            var c = choices[i];
            var r = new Rect(x0 + i * (cardW + gap), y, cardW, cardH);
            string text = $"<size=13><color=#9aa4b2>[{i + 1}]</color></size>\n<b>{c.title}</b>\n\n<size=15>{c.description}</size>";
            if (GUI.Button(r, text, cardStyle)) gm.Choose(i);
        }
    }

    void DrawPause(GameManager gm, float W, float H)
    {
        Dim(W, H);
        GUI.Label(new Rect(0, H * 0.3f, W, 60), "일시정지", titleStyle);
        if (GUI.Button(new Rect(W / 2 - 110, H * 0.3f + 90, 220, 50), "계속하기 (Esc)", buttonStyle)) gm.TogglePause();
    }

    void DrawResult(GameManager gm, float W, float H, string title, Color color)
    {
        Dim(W, H);
        var ts = new GUIStyle(titleStyle);
        ts.normal.textColor = color;
        GUI.Label(new Rect(0, H * 0.25f, W, 60), title, ts);

        int t = Mathf.FloorToInt(gm.ElapsedTime);
        GUI.Label(new Rect(0, H * 0.25f + 80, W, 30), $"버틴 시간 {t / 60:00}:{t % 60:00}    레벨 {gm.Level}    처치 {gm.Kills}", labelCentered);

        if (GUI.Button(new Rect(W / 2 - 110, H * 0.25f + 140, 220, 50), "다시 하기 (R)", buttonStyle)) gm.Restart();
    }

    // ---- 그리기 도우미 ----

    GUIStyle labelCentered, labelRight;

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
    }

    static void Bar(Rect r, float t, Color background, Color fill)
    {
        var old = GUI.color;
        GUI.color = background;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = fill;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(t), r.height), Texture2D.whiteTexture);
        GUI.color = old;
    }

    static void Dim(float W, float H)
    {
        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.65f);
        GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
