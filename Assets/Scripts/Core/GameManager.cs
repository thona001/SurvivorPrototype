using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 게임 전체를 관리합니다: 월드 만들기, 시간, 경험치/레벨, 레벨업 선택, 승리/패배.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum State { Playing, LevelUp, Paused, GameOver, Victory }

    [Header("규칙")]
    public float surviveSeconds = 600f; // 10분 버티면 승리
    public int choicesPerLevel = 3;

    [Header("화면")]
    public float cameraSize = 7f; // 클수록 더 넓게 보임

    public State state { get; private set; } = State.Playing;
    public bool IsPlaying => state == State.Playing;
    public float ElapsedTime { get; private set; }
    public int Level { get; private set; } = 1;
    public float Xp { get; private set; }
    public float XpToNext { get; private set; }
    public int Kills { get; private set; }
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
        BuildWorld();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // 장면에 필요한 것들을 코드로 생성합니다.
    void BuildWorld()
    {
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

        // 시작 무기
        Player.gameObject.AddComponent<MagicBolt>();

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

        if (Player.IsDead)
        {
            EndGame(State.GameOver);
        }
        else if (ElapsedTime >= surviveSeconds)
        {
            EndGame(State.Victory);
        }
    }

    // 레벨 n → n+1 에 필요한 경험치
    static float XpRequiredFor(int level)
    {
        return Mathf.Round(5f + (level - 1) * 6f + Mathf.Pow(level - 1, 1.5f));
    }

    public void AddXp(float amount)
    {
        if (state == State.GameOver || state == State.Victory) return;

        Xp += amount;
        while (Xp >= XpToNext)
        {
            Xp -= XpToNext;
            Level++;
            XpToNext = XpRequiredFor(Level);
            pendingLevelUps++;
        }
        if (pendingLevelUps > 0 && state == State.Playing) OpenLevelUp();
    }

    public void OnEnemyKilled(Enemy enemy)
    {
        Kills++;
    }

    void OpenLevelUp()
    {
        state = State.LevelUp;
        Time.timeScale = 0f;
        CurrentChoices = UpgradeSystem.Roll(Player, choicesPerLevel);
    }

    public void Choose(int index)
    {
        if (state != State.LevelUp || index < 0 || index >= CurrentChoices.Count) return;

        CurrentChoices[index].apply();
        pendingLevelUps--;

        if (pendingLevelUps > 0)
        {
            CurrentChoices = UpgradeSystem.Roll(Player, choicesPerLevel);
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

    void EndGame(State result)
    {
        state = result;
        Time.timeScale = 0f;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
