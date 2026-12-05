using UnityEngine;

// 그림 파일 없이 코드로 동그라미/네모 스프라이트를 만들어 주는 도우미.
// 나중에 진짜 그림이 생기면 SpriteRenderer.sprite 만 바꿔 끼우면 됩니다.
public static class SpriteFactory
{
    static Sprite circle;
    static Sprite square;
    static Sprite gridTile;

    // 지름 1칸(1 유닛)짜리 흰 동그라미
    public static Sprite Circle
    {
        get
        {
            if (circle == null) circle = MakeCircle(64);
            return circle;
        }
    }

    // 한 변 1칸짜리 흰 네모
    public static Sprite Square
    {
        get
        {
            if (square == null) square = MakeSquare(16);
            return square;
        }
    }

    // 배경 바닥 무늬 (2칸 x 2칸 타일)
    public static Sprite GridTile
    {
        get
        {
            if (gridTile == null) gridTile = MakeGrid(64);
            return gridTile;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        circle = null;
        square = null;
        gridTile = null;
    }

    // 스프라이트를 가진 게임 오브젝트를 하나 만듭니다.
    public static SpriteRenderer CreateSpriteObject(string name, Sprite sprite, Color color, float size, int sortingOrder, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(size, size, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    static Sprite MakeCircle(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r;
                float dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d); // 가장자리를 부드럽게
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    static Sprite MakeSquare(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    static Sprite MakeGrid(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Repeat;
        var px = new Color32[size * size];
        var bg = new Color32(38, 44, 52, 255);
        var line = new Color32(48, 56, 66, 255);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isLine = x == 0 || y == 0;
                px[y * size + x] = isLine ? line : bg;
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        // 32 픽셀 = 1칸 → 타일 하나가 2칸 x 2칸
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
    }
}
