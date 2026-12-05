using UnityEngine;

// 애니메이션 곡선 모음. 0~1 사이 값을 넣으면 0~1 사이 값이 나옵니다.
// OutBack 은 1을 살짝 넘었다가 돌아와서 '통통 튀는' 느낌을 줍니다.
public static class Ease
{
    public static float OutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        float u = 1f - t;
        return 1f - u * u * u;
    }

    public static float OutBack(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
