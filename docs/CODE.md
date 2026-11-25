# 코드 구조

경로는 `CheonmyeongrokUnity/` 기준이다. 에디터 버전은 `ProjectSettings/ProjectVersion.txt` 기준 `6000.6.10f1`이다(README에는 `6000.0.62f1`로 적혀 있다). 패키지는 내장 모듈만 쓴다.

## `Assets/Scripts/DefenseRun.cs` (namespace `Cheonmyeongrok`)
`UnityEngine`을 참조하지 않는 순수 로직이다.
- `DefenseData`: `DefenseData.json`의 스키마. `UnitAt(species)`는 0–11이면 동물, 12–16이면 신수를 반환한다. `EnemyAt(type)`은 적 정의를 반환한다.
- `DefenseRun`: 런 전체 상태. public 필드가 곧 저장 포맷이다.
  - 상태: `phase`, `wave`, `gold`, `essence`, `rolls`, `buff`, `gates[2]`, `hand[4]`, `formation[12]`, `cubs[12]`, `adults[12]`, `divines[10]`, `claimed`, `allies`, `enemies`, `bonuses`
  - 동작: `New`, `Price`, `Roll`, `Flip`, `Swap`, `Start`(보너스 계산 후 아군 생성), `Tick`(0.1초 전투), `Advance`
  - 상수: 천간·지지 문자, 지지 오행, 삼합·방합 묶음, 음양 짝

## `Assets/Scripts/Sanctuary.cs` (MonoBehaviour)
- `Bootstrap()`(`RuntimeInitializeOnLoadMethod`)가 씬 로드 후 GameObject를 만든다. 씬에 오브젝트를 배치하지 않는다.
- `Awake`: JSON을 로드하고 `PlayerPrefs`에서 런을 복원한다. 복원값이 비정상이면 새 런을 만든다.
- `Update`: `unscaledDeltaTime × 배속(1~3)`을 누적해 `data.tick`마다 `run.Tick`을 호출한다. 10틱마다, 그리고 페이즈가 바뀔 때 저장한다.
- `OnGUI`: 1360×800 가상 캔버스를 레터박스로 스케일한다.
  - `DrawField` (25,78,650×550): 전장, 성문, 아군·적, 준비 단계의 배치 교환
  - `DrawBoard` (695,78,640×690): 명식판. 805×556 디자인 좌표로 그리고 `GUI.matrix`로 축소한다. 그 아래에 보유금·정수 줄을 그린다.
  - `DrawStatus`: 발동한 보너스, 동물별 새끼/성체 수
  - `DrawCodex`, `DrawReset`: 도감, 새 원정 확인창
- 그리기 도우미: `Fill`/`Outline`(둥근 사각형), `Shade`(2×2 그라데이션 텍스처), `Tile`/`Glyph`(카드), `Icon`/`Wide`/`Hit`(투명 버튼), `Paint`(`Resources/Art` 텍스처 캐시)

## 설계 원칙 상세
- **JS와의 동치성**: 원본 `OriginalWeb/defense-engine.js`와 697개 웨이브를 대조해 결과가 일치했다. 대조 하네스는 저장소에 없다. 공식을 바꾸면 이 동치성이 깨진다는 점을 알린다.
- **저장**: `PlayerPrefs["Cheonmyeongrok.Unity.Defense.v1"]`에 `JsonUtility.ToJson(run)`을 저장한다. 호환되지 않게 바꾸면 키 버전을 올린다.
- **JsonUtility 제약**: 딕셔너리, 프로퍼티, 다형성을 쓸 수 없다. JSON의 미사용 필드(`trait`, `mark`, `double`, `chapters`, `goal`, `legacyBounty` 등)는 무시된다.
- **하드코딩 중복**: 웨이브 스케일링·스폰·보너스 수치는 `DefenseRun.cs`에, 성문 최대치 표시 `"/ 50"`과 챕터 이름은 `Sanctuary.cs`에 직접 적혀 있다. 데이터를 바꾸면 같이 맞춘다.
