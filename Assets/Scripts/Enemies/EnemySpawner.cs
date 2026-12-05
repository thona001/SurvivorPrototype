using UnityEngine;

// 적의 종류(데이터). 숫자를 바꾸면 바로 게임 밸런스가 바뀝니다.
[System.Serializable]
public class EnemyType
{
    public string name;
    public Color color = Color.red;
    public float size = 0.8f;
    public float hp = 10f;
    public float speed = 2f;
    public float damage = 5f;
    public float xp = 1f;
    public bool square;
    public bool isBoss;
    public float appearAfterMinutes; // 몇 분부터 나오는지
    public float weight = 1f;        // 나올 확률 비중
}

// 시간이 지날수록 적을 점점 더 많이, 더 세게 만들어 냅니다.
public class EnemySpawner : MonoBehaviour
{
    [Header("생성 속도")]
    public float startInterval = 0.9f;   // 처음엔 0.9초마다
    public float minInterval = 0.1f;     // 가장 빠를 때
    public int maxEnemies = 350;

    [Header("강해지는 정도")]
    public float hpGrowthPerMinute = 0.35f; // 1분마다 체력 +35%

    [Header("보스")]
    public float bossEveryMinutes = 3f;

    public EnemyType[] enemyTypes =
    {
        new EnemyType { name = "슬라임", color = new Color(0.45f, 0.85f, 0.35f), size = 0.75f, hp = 10f, speed = 1.9f, damage = 5f, xp = 1f, appearAfterMinutes = 0f, weight = 10f },
        new EnemyType { name = "박쥐", color = new Color(0.7f, 0.45f, 0.95f), size = 0.55f, hp = 6f, speed = 3.4f, damage = 4f, xp = 1f, appearAfterMinutes = 1f, weight = 6f },
        new EnemyType { name = "골렘", color = new Color(0.65f, 0.5f, 0.35f), size = 1.3f, hp = 45f, speed = 1.3f, damage = 12f, xp = 4f, square = true, appearAfterMinutes = 2.5f, weight = 3f },
    };

    public EnemyType bossType = new EnemyType
    {
        name = "보스", color = new Color(0.95f, 0.25f, 0.25f), size = 2.6f, hp = 400f, speed = 1.6f, damage = 25f, xp = 40f, square = true, isBoss = true
    };

    float spawnTimer;
    int bossesSpawned;

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying || gm.Player == null) return;

        float minutes = gm.ElapsedTime / 60f;

        // 보스
        if (bossEveryMinutes > 0f && minutes >= bossEveryMinutes * (bossesSpawned + 1))
        {
            bossesSpawned++;
            Spawn(bossType, minutes);
        }

        if (Enemy.All.Count >= maxEnemies) return;

        float interval = Mathf.Max(minInterval, startInterval / (1f + minutes * 0.9f));
        spawnTimer -= Time.deltaTime;
        while (spawnTimer <= 0f)
        {
            spawnTimer += interval;
            int count = 1 + Mathf.FloorToInt(minutes / 2f); // 2분마다 한 번에 1마리씩 더
            for (int i = 0; i < count; i++) Spawn(PickType(minutes), minutes);
        }
    }

    EnemyType PickType(float minutes)
    {
        float total = 0f;
        foreach (var t in enemyTypes) if (minutes >= t.appearAfterMinutes) total += t.weight;
        float r = Random.value * total;
        foreach (var t in enemyTypes)
        {
            if (minutes < t.appearAfterMinutes) continue;
            r -= t.weight;
            if (r <= 0f) return t;
        }
        return enemyTypes[0];
    }

    void Spawn(EnemyType type, float minutes)
    {
        var player = GameManager.Instance.Player;
        Vector2 pos = (Vector2)player.transform.position + RandomOffscreenOffset();

        var sr = SpriteFactory.CreateSpriteObject(type.name, type.square ? SpriteFactory.Square : SpriteFactory.Circle, type.color, type.size, type.isBoss ? 6 : 5);
        sr.transform.position = pos;

        var rb = sr.gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.mass = type.isBoss ? 20f : 1f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        if (type.square) sr.gameObject.AddComponent<BoxCollider2D>().size = Vector2.one * 0.9f;
        else sr.gameObject.AddComponent<CircleCollider2D>().radius = 0.45f;

        var enemy = sr.gameObject.AddComponent<Enemy>();
        enemy.Init(type, 1f + minutes * hpGrowthPerMinute);
    }

    // 화면 바로 바깥의 무작위 위치 (플레이어 기준)
    public static Vector2 RandomOffscreenOffset()
    {
        var cam = Camera.main;
        float h = cam != null ? cam.orthographicSize : 7f;
        float w = h * (cam != null ? cam.aspect : 16f / 9f);
        float radius = Mathf.Sqrt(w * w + h * h) + 1f;
        float angle = Random.value * Mathf.PI * 2f;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
    }
}
