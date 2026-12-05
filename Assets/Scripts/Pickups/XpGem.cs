using UnityEngine;

// 적이 죽으면 떨어지는 경험치 보석.
// 플레이어의 줍기 범위에 들어오면 플레이어에게 날아갑니다.
public class XpGem : MonoBehaviour
{
    public float value = 1f;
    bool magnetized;
    float flySpeed;

    public static void Spawn(Vector3 position, float value)
    {
        Color color;
        float size;
        if (value >= 20f) { color = new Color(1f, 0.35f, 0.35f); size = 0.5f; }
        else if (value >= 4f) { color = new Color(0.4f, 1f, 0.5f); size = 0.38f; }
        else { color = new Color(0.4f, 0.7f, 1f); size = 0.28f; }

        var sr = SpriteFactory.CreateSpriteObject("XP", SpriteFactory.Square, color, size, 2);
        sr.transform.position = position;
        sr.transform.rotation = Quaternion.Euler(0f, 0f, 45f); // 마름모 모양
        var gem = sr.gameObject.AddComponent<XpGem>();
        gem.value = value;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.Player == null || gm.Player.IsDead) return;

        Vector2 toPlayer = gm.Player.transform.position - transform.position;
        float dist = toPlayer.magnitude;

        if (!magnetized && dist < gm.Player.pickupRadius) magnetized = true;
        if (!magnetized) return;

        flySpeed += 40f * Time.deltaTime;
        transform.position += (Vector3)(toPlayer.normalized * Mathf.Min(flySpeed * Time.deltaTime, dist));

        if (dist < 0.35f)
        {
            gm.AddXp(value);
            Destroy(gameObject);
        }
    }
}
