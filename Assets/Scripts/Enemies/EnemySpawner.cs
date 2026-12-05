using UnityEngine;

// 적의 종류(데이터). 숫자를 바꾸면 바로 게임 밸런스가 바뀝니다.
[System.Serializable]
public class EnemyType
{
    public string name;
    public Color color = Color.white;       // 씻긴 뒤 깨끗한 색
    public Color dirtyColor = Color.gray;   // 처음 더러운 색
    public float size = 0.8f;
    public float hp = 10f;
    public float speed = 2f;
    public float damage = 5f;
    public float xp = 1f;
    public int gold = 1;                    // 씻기면 주는 골드
    public bool square;
    public bool isBoss;
    public float appearAfterSeconds;        // 스테이지 시작 후 몇 초부터 나오는지
    public float weight = 1f;               // 나올 확률 비중
}

// 스테이지 동안 더러운 적을 점점 더 많이 만들어 냅니다.
// 상점 아이템 '더러운 손님 증가'(양), '찌든 때'(체력↑ 경험치↑)가 여기 반영돼요.
public class EnemySpawner : MonoBehaviour
{
    [Header("생성 속도")]
    public float startInterval = 0.45f;  // 처음엔 0.45초마다
    public float minInterval = 0.08f;    // 가장 빠를 때
    public float rampSeconds = 10f;      // 이 시간마다 생성 속도가 2배 가까이 빨라짐
    public int maxEnemies = 350;

    [Header("강해지는 정도")]
    public float hpGrowthPerSecond = 0.015f; // 1초마다 체력 +1.5%

    public EnemyType[] enemyTypes =
    {
        new EnemyType { name = "진흙 슬라임", color = new Color(0.6f, 0.95f, 0.6f), dirtyColor = new Color(0.42f, 0.36f, 0.24f), size = 0.75f, hp = 10f, speed = 1.9f, damage = 5f, xp = 1f, gold = 1, appearAfterSeconds = 0f, weight = 10f },
        new EnemyType { name = "먼지 박쥐", color = new Color(0.8f, 0.7f, 1f), dirtyColor = new Color(0.4f, 0.38f, 0.42f), size = 0.55f, hp = 6f, speed = 3.4f, damage = 4f, xp = 1f, gold = 1, appearAfterSeconds = 6f, weight = 6f },
        new EnemyType { name = "기름때 골렘", color = new Color(1f, 0.85f, 0.6f), dirtyColor = new Color(0.3f, 0.26f, 0.22f), size = 1.3f, hp = 45f, speed = 1.3f, damage = 12f, xp = 4f, gold = 4, square = true, appearAfterSeconds = 15f, weight = 3f },
    };

    [Header("시작하자마자 나오는 적")]
    public int openingWave = 10;

    float spawnTimer;

    void Start()
    {
        // 30초밖에 없으니 시작하자마자 씻길 적이 있게
        var gm = GameManager.Instance;
        if (gm == null || gm.Player == null) return;
        int n = Mathf.RoundToInt(openingWave * MetaProgress.CrowdMultiplier);
        for (int i = 0; i < n; i++) Spawn(enemyTypes[0], 0f);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying || gm.Player == null) return;
        if (Enemy.All.Count >= maxEnemies) return;

        float t = gm.ElapsedTime;
        float crowd = MetaProgress.CrowdMultiplier;
        float interval = Mathf.Max(minInterval, startInterval / (1f + t / rampSeconds)) / crowd;
        spawnTimer -= Time.deltaTime;
        while (spawnTimer <= 0f)
        {
            spawnTimer += interval;
            int count = 1 + Mathf.FloorToInt(t / 12f); // 12초마다 한 번에 1마리씩 더
            for (int i = 0; i < count; i++) Spawn(PickType(t), t);
        }
    }

    EnemyType PickType(float t)
    {
        float total = 0f;
        foreach (var e in enemyTypes) if (t >= e.appearAfterSeconds) total += e.weight;
        float r = Random.value * total;
        foreach (var e in enemyTypes)
        {
            if (t < e.appearAfterSeconds) continue;
            r -= e.weight;
            if (r <= 0f) return e;
        }
        return enemyTypes[0];
    }

    void Spawn(EnemyType type, float t)
    {
        var player = GameManager.Instance.Player;
        Vector2 pos = (Vector2)player.transform.position + RandomOffscreenOffset();

        var sr = SpriteFactory.CreateSpriteObject(type.name, type.square ? SpriteFactory.Square : SpriteFactory.Circle, type.dirtyColor, type.size, 5);
        sr.transform.position = pos;

        var rb = sr.gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.mass = 1f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        if (type.square) sr.gameObject.AddComponent<BoxCollider2D>().size = Vector2.one * 0.9f;
        else sr.gameObject.AddComponent<CircleCollider2D>().radius = 0.45f;

        var enemy = sr.gameObject.AddComponent<Enemy>();
        float hpMul = (1f + t * hpGrowthPerSecond) * MetaProgress.GrimeHpMultiplier;
        enemy.Init(type, hpMul, MetaProgress.GrimeXpMultiplier);
    }

    // 화면 테두리 바로 바깥의 무작위 위치 (플레이어 기준). 짧은 스테이지라 금방 닿게 가까이에서 나옴
    public static Vector2 RandomOffscreenOffset()
    {
        var cam = Camera.main;
        float h = (cam != null ? cam.orthographicSize : 7f) + 1f;
        float w = h - 1f;
        w = w * (cam != null ? cam.aspect : 16f / 9f) + 1f;
        // 네 변의 길이에 비례해서 위아래 변 또는 좌우 변을 고르고, 그 변 위의 한 점
        bool topOrBottom = Random.value * (w + h) < w;
        float sign = Random.value < 0.5f ? -1f : 1f;
        return topOrBottom
            ? new Vector2(Random.Range(-w, w), sign * h)
            : new Vector2(sign * w, Random.Range(-h, h));
    }
}
