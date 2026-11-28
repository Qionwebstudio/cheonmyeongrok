# 코드 구조

경로는 `CheonmyeongrokUnity/` 기준이다. 에디터 버전은 `ProjectSettings/ProjectVersion.txt` 기준 `6000.6.10f1`이다. 패키지는 내장 모듈만 쓴다.

## `Assets/Scripts/DefenseRun.cs` (namespace `Cheonmyeongrok`)
`UnityEngine`을 참조하지 않는 순수 로직이다.
- `DefenseData`: `DefenseData.json`의 스키마. `UnitAt(species)`는 0–11 십이지, 12–15 사신, 16–19 계절 동물, 20 이상 영물을 반환한다. `ElementOf`, `EnemyAt`도 있다.
- `DefenseRun`: 런 전체 상태. public 필드가 곧 저장 포맷이다.
  - 상태: `phase`, `wave`, `gate`, `essence`, `rolls`, `buff`, `hand[4]`, `beasts`(보유 동물, 순서가 자리), `allies`(전투 개체), `enemies`, `seen[12]`, `claimed`, `log`, 현상금(`challenge`, `difficulty`, `bossLane`, `bounty`, `bossTicks`), 진영 효과(`chill[2]`, `wards[2]`)
  - 명식: `Roll`(Part.All + 기둥 번호면 기둥 리롤), `Flip`(음양 전환), `CanRoll`, `FreeRoll`, `Combo`(삼합·방합 판정), `ComboName`
  - 소환·정비: `Summon`(소환 구간 무작위 배치), `EnsurePlaced`, `Feed`(제물), `Fuse`/`CanFuse`(도깨비), `SetChallenge`, `Kinds`/`SynergyBonus`, `CanFight`
  - 전투: `Start`(진영 지원 효과와 시너지 계산 후 `allies` 생성), `Tick`(0.1초), `Advance`
- `Beast`와 `Ally`는 전장 비율 좌표 `x, y`를 가진다. 소환 구간은 JSON의 `zoneLeft/zoneRight`, 진영 세로 범위는 `laneTop/laneBottom`이다.

## `Assets/Scripts/Sanctuary.cs` (MonoBehaviour)
- `Bootstrap()`(`RuntimeInitializeOnLoadMethod`)가 씬 로드 후 GameObject를 만든다. 씬에 오브젝트를 배치하지 않는다.
- `Awake`: JSON을 로드하고 `PlayerPrefs`에서 런을 복원한다. 복원값이 비정상이면 새 런을 만든다.
- `Update`: `unscaledDeltaTime × 배속(1~3)`을 누적해 `data.tick`마다 `run.Tick`을 호출한다.
- `OnGUI`: 1360×800 가상 캔버스. 왼쪽 전장 840×706, 오른쪽 열(폭 460)에 명식판·정수 줄·상태판.
  - `DrawField`: 전장, 성문, 진영별 마리 수, 전투 중 아군·적. 정비 단계는 `DrawRoster`가 그리며, 드래그 앤 드롭으로 `Merge`(→ `Feed`)를 부른다. 동물 크기는 `UnitSize`(44)다.
  - `DrawBoard`: 명식판(805×556 디자인 좌표를 0.57배로 축소), 음양 전환·기둥/행/전체 리롤, 소환 예정, 단계별 큰 버튼, 정수 줄. 아래쪽 y를 돌려준다.
  - `DrawStatus`: 안내·기록, 도깨비 합성, 현상금 도전·난도, 오행 편성
  - `DrawCodex`, `DrawReset`
- `Paint`는 그림이 없으면 false를 돌려주고, 호출부는 `Placeholder`(오행색 원 + 글자)를 그린다. 계절 동물(`seasonal/`), 영물(`spirits/`), 현상금 보스(`enemies/bounty`)는 아직 그림이 없다.

## 설계 원칙 상세
- **원본과의 관계**: 기획 리셋 이후 규칙은 원본 `OriginalWeb/defense-engine.js`와 다르다. 적 스폰·스케일 공식만 원본을 따르되 라운드를 단계로 환산한다.
- **저장**: `PlayerPrefs["Cheonmyeongrok.Unity.Defense.v2"]`. v1 저장은 읽지 않는다. 호환되지 않게 바꾸면 키 버전을 올린다.
- **JsonUtility 제약**: 딕셔너리, 프로퍼티, 다형성을 쓸 수 없다. JSON의 미사용 필드(`goal`, `version` 등)는 무시된다.
- **하드코딩**: 적 스케일링·스폰, 계절 동물 효과 공식(등급당 +50%), 도깨비 재료 종은 `DefenseRun.cs`에, 챕터 이름은 `Sanctuary.cs`에 있다.
