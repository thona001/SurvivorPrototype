# Survivor Prototype (1단계)

그림 없이 도형으로 만든 뱀서류 프로토타입입니다.

## 여는 방법
1. Unity Hub에 로그인합니다. 라이선스가 없다면 Hub의 **Manage licenses**에서 Personal(무료) 라이선스를 받습니다.
2. Unity Hub → **Projects → Add → Add project from disk** → 이 `SurvivorPrototype` 폴더를 선택합니다.
3. 프로젝트를 엽니다. 처음 열 때는 몇 분 걸려요.
   - "Input System" 관련 창이 뜨면 **Yes**를 누릅니다(에디터가 재시작돼요).
4. `Main` 장면이 자동으로 만들어지고 열립니다. 위쪽 가운데 **▶ 버튼**을 누르면 플레이가 시작됩니다.
   - 장면이 안 보이면 위쪽 메뉴 **Survivor → Rebuild Main Scene**을 누르세요.

## 조작
| 키 | 기능 |
|---|---|
| WASD / 방향키 / 게임패드 | 이동 (공격은 자동) |
| 1 · 2 · 3 또는 마우스 클릭 | 레벨업 선택 |
| Esc / P | 일시정지 |
| R | 게임 끝난 뒤 다시 하기 |

## 들어 있는 것
- **무기 3종:** 마법 화살(시작 무기), 회전 칼날, 성스러운 오라. 각각 Lv5까지 올릴 수 있어요.
- **능력치 9종:** 힘, 속사, 신발, 심장, 자석, 확장, 분신술, 갑옷, 재생
- **적:** 슬라임(처음부터), 박쥐(1분부터), 골렘(2분 30초부터), 보스(3분마다)
- 10분을 버티면 승리

## 숫자 바꿔보기 (밸런스 조절)
| 바꾸고 싶은 것 | 파일 |
|---|---|
| 게임 시간, 화면 넓이 | `Assets/Scripts/Core/GameManager.cs` 의 `surviveSeconds`, `cameraSize` |
| 레벨업에 필요한 경험치 | `GameManager.cs` 의 `XpRequiredFor` |
| 적 체력/속도/등장 시간, 생성 속도 | `Assets/Scripts/Enemies/EnemySpawner.cs` |
| 플레이어 기본 능력치 | `Assets/Scripts/Player/Player.cs` |
| 무기별 피해/레벨업 효과 | `Assets/Scripts/Weapons/` 안의 각 파일 |
| 레벨업 선택지 목록 | `Assets/Scripts/Upgrades/UpgradeSystem.cs` |
