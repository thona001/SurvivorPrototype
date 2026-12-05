using UnityEngine;

// 손맛(게임 필) 담당: 파티클, 화면 흔들림, 히트스톱(잠깐 멈칫), 데미지 숫자, 연출 타이머.
// 게임 코드는 Juice.OnEnemyHit(...) 처럼 "무슨 일이 일어났는지"만 알려 주면 됩니다.
// 세기와 시간은 플레이 중에 GameManager 오브젝트의 Juice 컴포넌트에서 바로 바꿔 볼 수 있어요.
public class Juice : MonoBehaviour
{
    public static Juice Instance { get; private set; }

    [Header("화면 흔들림")]
    public float shakeMaxOffset = 0.45f;  // 가장 세게 흔들릴 때 카메라가 움직이는 거리(칸)
    public float shakeDecay = 1.8f;       // 1초에 줄어드는 양
    public float shakeFrequency = 25f;

    [Header("히트스톱 (잠깐 멈칫)")]
    public float hitStopTimeScale = 0.05f;
    public float bigHitStop = 0.06f;      // 크게 맞았을 때
    public float bossKillHitStop = 0.15f; // 보스를 잡았을 때

    [Header("데미지 숫자")]
    public bool showDamageNumbers = true;
    public float popupLifetime = 0.6f;
    public float popupRise = 0.8f;        // 위로 떠오르는 높이(칸)
    public float bigHitDamage = 20f;      // 이 이상이면 크고 노란 숫자

    [Header("보석 줍기")]
    public float pickupPopScale = 0.12f;  // 플레이어가 커지는 비율
    public float pickupPopTime = 0.15f;

    // ---- GameUI 와 CameraFollow 가 읽어 가는 값 ----
    public static Vector2 ShakeOffset { get; private set; }
    public static float HurtFlash { get; private set; }  // 0~1, 화면 가장자리 빨간 효과
    public static float LevelFlash { get; private set; } // 0~1, 레벨업 순간 번쩍
    public static float BossBanner { get; private set; } // "보스 등장!" 남은 시간(초)
    public const float BossBannerDuration = 2.5f;

    public struct Popup
    {
        public Vector3 worldPos;
        public string text;
        public Color color;
        public float age;
        public float life;
        public bool big;
    }

    public const int MaxPopups = 80;
    public static readonly Popup[] Popups = new Popup[MaxPopups];
    public static int PopupCount { get; private set; }

    static readonly Color WaterColor = new Color(0.6f, 0.85f, 1f);

    static readonly Color[] ConfettiColors =
    {
        new Color(1f, 0.9f, 0.4f),
        new Color(0.35f, 0.85f, 1f),
        new Color(1f, 0.55f, 0.75f),
        new Color(0.55f, 1f, 0.55f),
    };

    ParticleSystem worldFx; // 게임 시간에 맞춰 움직임 (일시정지하면 멈춤)
    ParticleSystem uiFx;    // 일시정지 중에도 움직임 (레벨업 축하, 결과 화면)
    Material fxMaterial;

    float trauma;
    float shakeSeed;
    float hitStopUntil = -1f;
    float lastHurtFx = -10f;

    Transform popTarget;
    Vector3 popBaseScale;
    float popTime = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        ShakeOffset = Vector2.zero;
        HurtFlash = 0f;
        LevelFlash = 0f;
        BossBanner = 0f;
        PopupCount = 0;
    }

    void Awake()
    {
        Instance = this;
        ResetStatics();
        shakeSeed = Random.value * 100f;

        var shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogWarning("[Juice] Sprites/Default 셰이더를 찾지 못해 파티클을 끕니다.");
            return;
        }
        fxMaterial = new Material(shader) { mainTexture = SpriteFactory.Circle.texture };
        worldFx = CreateSystem("FX (게임)", false, 0f, 8);
        uiFx = CreateSystem("FX (연출)", true, 1.2f, 9);
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            ResetStatics();
        }
        if (fxMaterial != null) Destroy(fxMaterial);
    }

    void Update()
    {
        float udt = Time.unscaledDeltaTime;

        // 히트스톱이 끝나면 원래 속도로 (레벨업/일시정지 중이면 건드리지 않음)
        if (hitStopUntil >= 0f && Time.unscaledTime >= hitStopUntil)
        {
            hitStopUntil = -1f;
            var gm = GameManager.Instance;
            if (gm != null && gm.IsPlaying) Time.timeScale = 1f;
        }

        // 화면 흔들림: 충격량(trauma)의 제곱만큼 흔들고 점점 줄임
        trauma = Mathf.Max(0f, trauma - shakeDecay * udt);
        float strength = trauma * trauma * shakeMaxOffset;
        if (strength > 0f)
        {
            float t = Time.unscaledTime * shakeFrequency;
            ShakeOffset = new Vector2(
                Mathf.PerlinNoise(shakeSeed, t) * 2f - 1f,
                Mathf.PerlinNoise(shakeSeed + 37.1f, t) * 2f - 1f) * strength;
        }
        else
        {
            ShakeOffset = Vector2.zero;
        }

        HurtFlash = Mathf.Max(0f, HurtFlash - udt * 3f);
        LevelFlash = Mathf.Max(0f, LevelFlash - udt / 0.18f);
        if (BossBanner > 0f) BossBanner = Mathf.Max(0f, BossBanner - Time.deltaTime);

        // 데미지 숫자 수명
        float dt = Time.deltaTime;
        for (int i = PopupCount - 1; i >= 0; i--)
        {
            Popups[i].age += dt;
            if (Popups[i].age >= Popups[i].life)
            {
                Popups[i] = Popups[PopupCount - 1];
                PopupCount--;
            }
        }
    }

    void LateUpdate()
    {
        // 보석을 주웠을 때 플레이어가 살짝 커졌다 돌아옴
        if (popTarget == null || popTime < 0f) return;
        popTime += Time.unscaledDeltaTime; // 레벨업 창이 떠도 커진 채로 멈추지 않게
        float k = popTime / pickupPopTime;
        if (k >= 1f)
        {
            popTarget.localScale = popBaseScale;
            popTime = -1f;
        }
        else
        {
            popTarget.localScale = popBaseScale * (1f + pickupPopScale * Mathf.Sin(k * Mathf.PI));
        }
    }

    // ================= 게임에서 부르는 이벤트 =================

    public static void OnEnemyHit(Enemy enemy, float damage, Vector2 hitDirection)
    {
        var j = Instance;
        if (j == null || enemy == null) return;

        Vector3 pos = enemy.transform.position;
        Vector2 dir = hitDirection.sqrMagnitude > 0.0001f ? hitDirection.normalized : Vector2.up;
        Vector3 surface = pos - (Vector3)(dir * enemy.Radius * 0.6f);
        Burst(j.worldFx, surface, WaterColor, 3, 2f, 4f, 0.08f, 0.14f, 0.25f); // 물방울

        bool big = damage >= j.bigHitDamage;
        Vector3 popupPos = pos + new Vector3(Random.Range(-0.25f, 0.25f), enemy.Radius + 0.1f, 0f);
        AddPopup(popupPos, Mathf.RoundToInt(damage).ToString(), big ? new Color(1f, 0.85f, 0.3f) : Color.white, big);
    }

    public static void OnEnemyKilled(Enemy enemy)
    {
        var j = Instance;
        if (j == null || enemy == null) return;

        Vector3 pos = enemy.transform.position;
        float r = enemy.Radius;
        if (enemy.isBoss)
        {
            Burst(j.worldFx, pos, enemy.BaseColor, 60, 3f, 9f, 0.2f, 0.45f, 0.8f);
            Burst(j.worldFx, pos, Color.white, 20, 2f, 6f, 0.15f, 0.3f, 0.5f);
            j.AddTrauma(0.8f);
            j.HitStop(j.bossKillHitStop);
        }
        else
        {
            // 물이 튀고, 깨끗해진 색의 반짝이가 퍼짐
            int count = Mathf.Clamp(Mathf.RoundToInt(6 + r * 12f), 6, 18);
            Burst(j.worldFx, pos, WaterColor, count, 1.5f, 4.5f, r * 0.2f, r * 0.4f, 0.4f);
            Burst(j.worldFx, pos, enemy.BaseColor, count / 2, 1f, 3f, r * 0.15f, r * 0.3f, 0.5f);
            if (r > 0.5f) j.AddTrauma(0.15f); // 골렘처럼 큰 적
        }
    }

    // 물풍선이 터질 때
    public static void OnSplash(Vector3 position, float radius)
    {
        var j = Instance;
        if (j == null) return;
        Burst(j.worldFx, position, WaterColor, 22, radius * 2f, radius * 5f, 0.12f, 0.26f, 0.45f);
        Burst(j.worldFx, position, Color.white, 8, radius, radius * 3f, 0.1f, 0.2f, 0.35f);
        j.AddTrauma(0.08f);
    }

    // 상점에서 전설 사진을 뽑았을 때 등 (상점 화면이 게임을 가리므로 화면 번쩍임만)
    public static void OnShopCelebrate(bool big)
    {
        LevelFlash = Mathf.Max(LevelFlash, big ? 1f : 0.35f);
    }

    public static void OnPlayerHurt(Player player, float damage)
    {
        var j = Instance;
        if (j == null || player == null) return;

        // 여러 마리에게 동시에 맞아도 효과가 너무 자주 터지지 않게
        if (Time.unscaledTime - j.lastHurtFx < 0.35f) return;
        j.lastHurtFx = Time.unscaledTime;

        // 최대 체력에 비해 많이 아플수록 더 세게
        float severity = Mathf.Clamp01(damage / Mathf.Max(1f, player.maxHp * 0.15f));
        j.AddTrauma(0.2f + 0.3f * severity);
        HurtFlash = Mathf.Max(HurtFlash, 0.35f + 0.65f * severity);
        Burst(j.worldFx, player.transform.position, new Color(1f, 0.35f, 0.35f), 6, 2f, 4f, 0.1f, 0.18f, 0.3f);
        if (damage >= 10f) j.HitStop(j.bigHitStop);
    }

    public static void OnGemCollected(Vector3 position, Color color, float value)
    {
        var j = Instance;
        if (j == null) return;

        Burst(j.worldFx, position, color, 5, 1.5f, 3f, 0.08f, 0.14f, 0.3f);
        if (value >= 4f) AddPopup(position + Vector3.up * 0.4f, $"+{Mathf.RoundToInt(value)} XP", color, false);

        var gm = GameManager.Instance;
        if (gm != null && gm.Player != null) j.Pop(gm.Player.transform);
    }

    public static void OnLevelUp(Vector3 playerPosition)
    {
        var j = Instance;
        if (j == null) return;
        LevelFlash = 1f;
        Confetti(j.uiFx, playerPosition, 45);
    }

    public static void OnBossSpawned()
    {
        var j = Instance;
        if (j == null) return;
        BossBanner = BossBannerDuration;
        j.AddTrauma(0.35f);
    }

    public static void OnGameOver(Vector3 playerPosition)
    {
        var j = Instance;
        if (j == null) return;
        j.AddTrauma(0.7f);
        HurtFlash = 1f;
        Burst(j.uiFx, playerPosition, new Color(0.35f, 0.85f, 1f), 30, 2f, 6f, 0.12f, 0.25f, 0.9f);
    }

    public static void OnVictory(Vector3 playerPosition)
    {
        var j = Instance;
        if (j == null) return;
        LevelFlash = 1f;
        Confetti(j.uiFx, playerPosition, 90);
    }

    public static void OnPlayerRevived(Player player)
    {
        var j = Instance;
        if (j == null || player == null) return;
        Vector3 pos = player.transform.position;
        LevelFlash = 1f;
        HurtFlash = 0f;
        j.AddTrauma(0.6f);
        Burst(j.worldFx, pos, Color.white, 40, 4f, 10f, 0.15f, 0.3f, 0.6f);
        Burst(j.worldFx, pos, new Color(1f, 0.9f, 0.4f), 30, 2f, 7f, 0.12f, 0.25f, 0.8f);
        AddPopup(pos + Vector3.up * 0.9f, "부활!", new Color(1f, 0.9f, 0.4f), true);
    }

    // ================= 내부 도우미 =================

    void AddTrauma(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    void HitStop(float seconds)
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return;
        hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + seconds);
        Time.timeScale = hitStopTimeScale;
    }

    void Pop(Transform target)
    {
        if (popTarget != target)
        {
            if (popTarget != null && popTime >= 0f) popTarget.localScale = popBaseScale;
            popTarget = target;
            popBaseScale = target.localScale;
        }
        popTime = 0f;
    }

    static void AddPopup(Vector3 worldPos, string text, Color color, bool big)
    {
        var j = Instance;
        if (j == null || !j.showDamageNumbers) return;

        int index;
        if (PopupCount < MaxPopups)
        {
            index = PopupCount++;
        }
        else
        {
            // 꽉 차면 가장 오래된 숫자를 덮어씀
            index = 0;
            for (int i = 1; i < MaxPopups; i++)
                if (Popups[i].age > Popups[index].age) index = i;
        }

        Popups[index] = new Popup
        {
            worldPos = worldPos,
            text = text,
            color = color,
            age = 0f,
            life = j.popupLifetime * (big ? 1.3f : 1f),
            big = big,
        };
    }

    static void Burst(ParticleSystem ps, Vector3 pos, Color color, int count,
        float speedMin, float speedMax, float sizeMin, float sizeMax, float life)
    {
        if (ps == null) return;
        var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < count; i++)
        {
            float a = Random.value * Mathf.PI * 2f;
            p.position = pos;
            p.velocity = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Random.Range(speedMin, speedMax);
            p.startColor = color;
            p.startSize = Random.Range(sizeMin, sizeMax);
            p.startLifetime = life * Random.Range(0.7f, 1.1f);
            ps.Emit(p, 1);
        }
    }

    static void Confetti(ParticleSystem ps, Vector3 pos, int count)
    {
        if (ps == null) return;
        var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < count; i++)
        {
            float a = Random.Range(55f, 125f) * Mathf.Deg2Rad; // 위쪽 부채꼴
            p.position = pos;
            p.velocity = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Random.Range(5f, 10f);
            p.startColor = ConfettiColors[Random.Range(0, ConfettiColors.Length)];
            p.startSize = Random.Range(0.12f, 0.22f);
            p.startLifetime = Random.Range(0.9f, 1.3f);
            ps.Emit(p, 1);
        }
    }

    ParticleSystem CreateSystem(string name, bool unscaledTime, float gravity, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = unscaledTime;
        main.gravityModifier = gravity;
        main.maxParticles = 1500;

        var emission = ps.emission;
        emission.enabled = false; // 직접 Emit 할 때만 나옴
        var shape = ps.shape;
        shape.enabled = false;

        // 점점 작아지며 사라짐
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

        var color = ps.colorOverLifetime;
        color.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        color.color = new ParticleSystem.MinMaxGradient(g);

        // 처음엔 빠르게 튀어나갔다가 점점 느려짐
        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 100f;
        limit.drag = 3f;
        limit.multiplyDragByParticleSize = false;
        limit.multiplyDragByParticleVelocity = false;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = fxMaterial;
        r.sortingOrder = sortingOrder;

        ps.Play();
        return ps;
    }
}
