using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// 플레이어: 이동, 체력, 각종 능력치를 담당합니다.
// 공격은 플레이어에 붙은 무기(Weapon) 컴포넌트들이 자동으로 합니다.
[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    [Header("기본 능력치")]
    public float moveSpeed = 5f;
    public float maxHp = 100f;
    public float hp;
    public float pickupRadius = 2f;   // 경험치 보석을 끌어당기는 거리
    public float armor = 0f;          // 받는 피해 감소 (고정값)
    public float regen = 0f;          // 초당 체력 회복

    [Header("무기 배율 (업그레이드로 올라감)")]
    public float damageMultiplier = 1f;
    public float cooldownMultiplier = 1f; // 낮을수록 빨리 쏨
    public float areaMultiplier = 1f;
    public int extraProjectiles = 0;

    [Header("영구 강화로 올라감 (MetaProgress)")]
    public float xpMultiplier = 1f;   // 얻는 경험치 배율
    public int revives = 0;           // 남은 부활 횟수
    public int extraChoices = 0;      // 레벨업 선택지 추가 개수

    public Vector2 FacingDir { get; private set; } = Vector2.right;
    public bool IsDead => hp <= 0f;

    Rigidbody2D rb;
    SpriteRenderer sr;
    Vector2 moveInput;
    float hurtFlash;
    readonly Color baseColor = new Color(0.35f, 0.85f, 1f);

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        hp = maxHp;
    }

    void Update()
    {
        if (IsDead)
        {
            moveInput = Vector2.zero;
            return;
        }

        moveInput = ReadMoveInput();
        if (moveInput.sqrMagnitude > 0.01f) FacingDir = moveInput.normalized;

        if (regen > 0f) hp = Mathf.Min(maxHp, hp + regen * Time.deltaTime);

        // 맞았을 때 잠깐 빨갛게
        hurtFlash -= Time.deltaTime;
        if (sr != null) sr.color = hurtFlash > 0f ? new Color(1f, 0.35f, 0.35f) : baseColor;
    }

    void FixedUpdate()
    {
        rb.linearVelocity = moveInput * moveSpeed;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        amount = Mathf.Max(1f, amount - armor);
        hp -= amount;
        hurtFlash = 0.12f;
        Juice.OnPlayerHurt(this, amount);
        if (hp <= 0f)
        {
            if (revives > 0)
            {
                Revive();
                return;
            }
            hp = 0f;
            rb.linearVelocity = Vector2.zero;
        }
    }

    // 부활: 체력 절반으로 일어나면서 주변 적을 밀어내고 피해를 줌
    void Revive()
    {
        revives--;
        hp = maxHp * 0.5f;
        const float radius = 6f;
        for (int i = Enemy.All.Count - 1; i >= 0; i--)
        {
            var e = Enemy.All[i];
            if (e == null || e.IsDead) continue;
            Vector2 away = e.transform.position - transform.position;
            if (away.sqrMagnitude > radius * radius) continue;
            e.Push(away.normalized * 14f);
            e.TakeDamage(40f, away);
        }
        Juice.OnPlayerRevived(this);
    }

    public void Heal(float amount)
    {
        hp = Mathf.Min(maxHp, hp + amount);
    }

    // WASD / 방향키 / 게임패드 왼쪽 스틱
    static Vector2 ReadMoveInput()
    {
        Vector2 v = Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
        v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#elif ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1f;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1f;
        }
        var gp = Gamepad.current;
        if (gp != null)
        {
            Vector2 stick = gp.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.04f) v = stick;
        }
#endif
        return v.sqrMagnitude > 1f ? v.normalized : v;
    }
}
