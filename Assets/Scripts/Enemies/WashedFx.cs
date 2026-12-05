using UnityEngine;

// 다 씻긴 적: 깨끗한 색으로 통 커지면서 웃고, 위로 떠오르며 사라집니다.
// 나중에 그림(에셋)이 생기면 sprite 와 Smile 만 바꿔 끼우면 됩니다.
public class WashedFx : MonoBehaviour
{
    const float Life = 0.7f;

    SpriteRenderer body, face;
    Vector3 startPos;
    float baseScale;
    float age;
    Color color;

    public static void Spawn(Vector3 position, Sprite sprite, Color cleanColor, float scale)
    {
        var sr = SpriteFactory.CreateSpriteObject("Washed", sprite, cleanColor, scale, 6);
        sr.transform.position = position;
        var fx = sr.gameObject.AddComponent<WashedFx>();
        fx.body = sr;
        fx.color = cleanColor;
        fx.startPos = position;
        fx.baseScale = scale;
        fx.face = SpriteFactory.CreateSpriteObject("Smile", SpriteFactory.Smile, Color.white, 1f, 7, sr.transform);
    }

    void Update()
    {
        age += Time.deltaTime;
        float k = age / Life;
        if (k >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        // 처음엔 통! 커졌다가, 위로 떠오르며 흐려짐
        float pop = Ease.OutBack(Mathf.Clamp01(k / 0.25f));
        float s = baseScale * Mathf.Lerp(0.85f, 1.2f, pop);
        transform.localScale = new Vector3(s, s, 1f);
        transform.position = startPos + Vector3.up * (0.7f * Ease.OutCubic(Mathf.Clamp01((k - 0.2f) / 0.8f)));
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * 18f) * 6f * (1f - k)); // 살랑살랑

        float alpha = k < 0.45f ? 1f : 1f - (k - 0.45f) / 0.55f;
        body.color = new Color(color.r, color.g, color.b, alpha);
        face.color = new Color(1f, 1f, 1f, alpha);
    }
}
