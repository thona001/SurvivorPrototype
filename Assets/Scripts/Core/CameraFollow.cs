using UnityEngine;

// 카메라가 플레이어를 부드럽게 따라가고, 바닥 무늬가 끝없이 이어지게 합니다.
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Transform background;
    public float smooth = 10f;
    public float backgroundTileSize = 2f;

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 goal = new Vector3(target.position.x, target.position.y, transform.position.z);
            transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime));
        }

        if (background != null)
        {
            // 타일 크기 단위로 맞춰서 움직이면 바닥이 멈춰 있는 것처럼 보입니다
            float s = backgroundTileSize;
            background.position = new Vector3(
                Mathf.Round(transform.position.x / s) * s,
                Mathf.Round(transform.position.y / s) * s,
                0f);
        }
    }
}
