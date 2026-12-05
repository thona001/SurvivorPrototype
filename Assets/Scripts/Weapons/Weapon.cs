using UnityEngine;

// 모든 무기의 공통 부모. 새 무기를 만들 때는 이 클래스를 상속하고
// Catalog.Weapons 목록(상점에 보이는 이름, 가격, 단계별 설명)에 한 줄 추가하면 됩니다.
// 무기 단계는 상점에서 강화한 만큼 스테이지 시작 때 정해집니다.
public abstract class Weapon : MonoBehaviour
{
    public const int MaxLevel = 5;

    public int level = 1;
    protected Player player;

    public abstract string DisplayName { get; }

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

    // 상점에서 강화한 단계까지 한 번에 올림
    public void SetLevel(int target)
    {
        while (level < Mathf.Min(target, MaxLevel)) LevelUp();
    }

    protected virtual void OnLevelUp() { }

    protected bool CanAct =>
        player != null && !player.IsDead && GameManager.Instance != null && GameManager.Instance.IsPlaying;
}
