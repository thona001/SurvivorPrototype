using UnityEngine;

// 카메라가 플레이어를 부드럽게 따라가고, 바닥 무늬가 끝없이 이어지게 합니다.
// 화면 흔들림(Juice.ShakeOffset)은 따라가는 위치 위에 더해집니다.
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Transform background;
    public float smooth = 10f;
    public float backgroundTileSize = 2f;

    Vector3 followPos; // 흔들림을 뺀 원래 카메라 위치
    bool initialized;

    void LateUpdate()
    {
        if (!initialized)
        {
            followPos = transform.position;
            initialized = true;
        }

        if (target != null)
        {
            Vector3 goal = new Vector3(target.position.x, target.position.y, followPos.z);
            followPos = Vector3.Lerp(followPos, goal, 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime));
        }

        transform.position = followPos + (Vector3)Juice.ShakeOffset;

        if (background != null)
        {
            // 타일 크기 단위로 맞춰서 움직이면 바닥이 멈춰 있는 것처럼 보입니다
            float s = backgroundTileSize;
            background.position = new Vector3(
                Mathf.Round(followPos.x / s) * s,
                Mathf.Round(followPos.y / s) * s,
                0f);
        }
    }
}
