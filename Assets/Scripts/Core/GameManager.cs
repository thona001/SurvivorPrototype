using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 스테이지 하나를 관리합니다: 월드 만들기, 제한 시간, 씻긴 수/골드, 경험치/레벨업, 스테이지 끝.
// 스테이지는 제한 시간(기본 30초) 동안 더러운 적을 최대한 많이 씻기는 것이 목표예요.
// 시간이 끝나거나 쓰러지면 골드를 받고, 상점에서 강해진 뒤 다음 스테이지를 시작합니다.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum State { Playing, LevelUp, Paused, GameOver, TimeUp }

    [Header("규칙")]
    public float stageSeconds = 30f;     // 스테이지 제한 시간 (사진 '고무 오리'로 늘어남)
    public int choicesPerLevel = 3;

    [Header("화면")]
    public float cameraSize = 7f; // 클수록 더 넓게 보임

    public State state { get; private set; } = State.Playing;
    public bool IsPlaying => state == State.Playing;
    public bool IsEnded => state == State.GameOver || state == State.TimeUp;
    public float ElapsedTime { get; private set; }
    public float StageLength { get; private set; }
    public float TimeLeft => Mathf.Max(0f, StageLength - ElapsedTime);
    public int Level { get; private set; } = 1;
    public float Xp { get; private set; }
    public float XpToNext { get; private set; }
    public int Washed { get; private set; }       // 이번 스테이지에서 씻긴 적 수
    public int StageGold { get; private set; }    // 이번 스테이지에서 모은 골드 (배율 적용 전)
    public MetaProgress.StageReward LastReward { get; private set; }
    public Player Player { get; private set; }
    public List<UpgradeOption> CurrentChoices { get; private set; } = new List<UpgradeOption>();

    int pendingLevelUps;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        Application.targetFrameRate = 60;
        UpgradeSystem.ResetRun();
        XpToNext = XpRequiredFor(Level);
        StageLength = MetaProgress.StageSeconds(stageSeconds);
        BuildWorld();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // 장면에 필요한 것들을 코드로 생성합니다.
    void BuildWorld()
    {
        // 손맛 효과 (파티클, 흔들림, 데미지 숫자)
        gameObject.AddComponent<Juice>();

        // 카메라
        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = cameraSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.17f, 0.2f);
        cam.transform.position = new Vector3(0f, 0f, -10f);

        // 바닥
        var bg = SpriteFactory.CreateSpriteObject("Background", SpriteFactory.GridTile, Color.white, 1f, -100);
        bg.drawMode = SpriteDrawMode.Tiled;
        bg.size = new Vector2(80f, 60f);

        // 플레이어
        var playerSr = SpriteFactory.CreateSpriteObject("Player", SpriteFactory.Circle, new Color(0.35f, 0.85f, 1f), 0.9f, 10);
        var rb = playerSr.gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.mass = 5f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        playerSr.gameObject.AddComponent<CircleCollider2D>().radius = 0.45f;
        Player = playerSr.gameObject.AddComponent<Player>();

        // 상점에서 산 것: 사진 효과, 아이템, 장착한 무기(강화 단계까지)
        MetaProgress.ApplyTo(Player);

        // 카메라 따라가기
        var follow = cam.GetComponent<CameraFollow>();
        if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.target = Player.transform;
        follow.background = bg.transform;

        // 적 생성기, 화면 UI
        gameObject.AddComponent<EnemySpawner>();
        gameObject.AddComponent<GameUI>();
    }

    void Update()
    {
        if (state != State.Playing) return;

        ElapsedTime += Time.deltaTime;

        if (Player.IsDead) EndStage(State.GameOver);
        else if (ElapsedTime >= StageLength) EndStage(State.TimeUp);
    }

    // 레벨 n → n+1 에 필요한 경험치
    static float XpRequiredFor(int level)
    {
        return Mathf.Round(5f + (level - 1) * 6f + Mathf.Pow(level - 1, 1.5f));
    }

    public void AddXp(float amount)
    {
        if (IsEnded) return;

        Xp += amount * Player.xpMultiplier;
        while (Xp >= XpToNext)
        {
            Xp -= XpToNext;
            Level++;
            XpToNext = XpRequiredFor(Level);
            pendingLevelUps++;
        }
        if (pendingLevelUps > 0 && state == State.Playing) OpenLevelUp();
    }

    public void OnEnemyWashed(Enemy enemy)
    {
        if (IsEnded) return;
        Washed++;
        StageGold += enemy.goldValue;
    }

    void OpenLevelUp()
    {
        state = State.LevelUp;
        Time.timeScale = 0f;
        CurrentChoices = UpgradeSystem.Roll(Player, choicesPerLevel + Player.extraChoices);
        Juice.OnLevelUp(Player.transform.position);
    }

    public void Choose(int index)
    {
        if (state != State.LevelUp || index < 0 || index >= CurrentChoices.Count) return;

        CurrentChoices[index].apply();
        pendingLevelUps--;

        if (pendingLevelUps > 0)
        {
            CurrentChoices = UpgradeSystem.Roll(Player, choicesPerLevel + Player.extraChoices);
        }
        else
        {
            state = State.Playing;
            Time.timeScale = 1f;
        }
    }

    public void TogglePause()
    {
        if (state == State.Playing)
        {
            state = State.Paused;
            Time.timeScale = 0f;
        }
        else if (state == State.Paused)
        {
            state = State.Playing;
            Time.timeScale = 1f;
        }
    }

    void EndStage(State result)
    {
        state = result;
        Time.timeScale = 0f;
        LastReward = MetaProgress.AwardStage(Washed, StageGold);
        if (result == State.TimeUp) Juice.OnVictory(Player.transform.position);
        else Juice.OnGameOver(Player.transform.position);
    }

    // 다음 스테이지 (장면을 다시 불러서 새로 시작)
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
