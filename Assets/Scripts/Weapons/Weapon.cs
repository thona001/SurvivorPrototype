using UnityEngine;

// 모든 무기의 공통 부모. 새 무기를 만들 때는 이 클래스를 상속하고
// UpgradeSystem.Weapons 목록에 한 줄 추가하면 됩니다.
public abstract class Weapon : MonoBehaviour
{
    public const int MaxLevel = 5;

    public int level = 1;
    protected Player player;

    public abstract string DisplayName { get; }

    // 다음 레벨로 올렸을 때 무엇이 좋아지는지 (레벨업 화면에 표시)
    public abstract string NextLevelDescription { get; }

    public bool IsMaxLevel => level >= MaxLevel;

    protected virtual void Awake()
    {
        player = GetComponent<Player>();
    }

    public void LevelUp()
    {
        if (IsMaxLevel) return;
        level++;
        OnLevelUp();
    }

    protected virtual void OnLevelUp() { }

    protected bool CanAct =>
        player != null && !player.IsDead && GameManager.Instance != null && GameManager.Instance.IsPlaying;
}
