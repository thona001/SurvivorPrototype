using UnityEditor;
using UnityEngine;

// 테스트용 메뉴: 위쪽 메뉴 Survivor → 저장 데이터 ...
public static class MetaProgressMenu
{
    [MenuItem("Survivor/저장 데이터/골드 +1000 (테스트)")]
    static void AddGold()
    {
        MetaProgress.AddGold(1000);
        Debug.Log($"[저장 데이터] 보유 골드 {MetaProgress.Gold}");
    }

    [MenuItem("Survivor/저장 데이터/전부 초기화")]
    static void ResetAll()
    {
        if (!EditorUtility.DisplayDialog("저장 데이터 초기화", "골드, 무기, 아이템, 사진, 최고 기록을 모두 지울까요?", "지우기", "취소")) return;
        MetaProgress.ResetAll();
        Debug.Log("[저장 데이터] 모두 지웠어요");
    }
}
