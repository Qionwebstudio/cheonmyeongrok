# AGENTS.md · 천명록 (天命錄) Unity

웹 게임 천명록(Sites v20)의 **산문 방어전**을 Unity C#으로 이식한 프로젝트다. 사주 명식(4기둥 카드)으로 십이지 수호수를 소환해 20웨이브 동안 두 성문을 지킨다.

## 작업 규칙

- **토큰 최소화**: 필요한 파일, 필요한 범위만 읽는다. Glob/Grep으로 좁혀 찾고, 명령 출력은 짧게 받는다. 응답은 결과 위주로 쓴다.
- **항상 커밋**: 요청 작업이 끝나면 묻지 않고 git 커밋까지 한다. 저장소 루트는 이 파일이 있는 폴더다.
- 사용자에게 보이는 문자열은 한국어로 쓴다.
- 이 환경에는 Unity Editor가 없을 수 있다. 컴파일, 화면, 빌드를 직접 확인하지 못했으면 그렇다고 밝힌다.

## 폴더 구조

```
/                              git 저장소 루트
├─ AGENTS.md, CLAUDE.md        에이전트용 문서
├─ .gitignore                  OS 파일, Claude 개인 설정 제외
└─ CheonmyeongrokUnity/        Unity 프로젝트 루트 (Unity Hub에서 이 폴더를 연다)
   ├─ .gitignore               Unity 표준 규칙 + OriginalWeb/*.zip 제외
   ├─ README.md                실행 방법, 구현 범위
   ├─ Assets/
   │  ├─ Scripts/
   │  │  ├─ DefenseRun.cs      게임 규칙 (순수 C#)
   │  │  └─ Sanctuary.cs       화면, 입력, 틱 루프, 저장 (MonoBehaviour)
   │  ├─ Editor/OriginalGame.cs  메뉴: 원본 웹 연습실/레퍼런스 열기
   │  ├─ Resources/
   │  │  ├─ DefenseData.json   밸런스 데이터 (OriginalWeb/defense-data.json과 동일해야 함)
   │  │  ├─ Cheonmyeongrok.otf UI 폰트 (Noto, Noto-LICENSE.txt)
   │  │  └─ Art/
   │  │     ├─ battlefield.png
   │  │     ├─ units/{id}-cub.png, {id}-adult.png   십이지 새끼/성체
   │  │     ├─ divine/{id}.png                      신수 5종
   │  │     ├─ enemies/{type}.png                   적 4종
   │  │     └─ animals/animal-{0..11}.png           명식판 지지 카드용 금빛 동물
   │  └─ Scenes/Sanctuary.unity  빈 씬 (오브젝트는 런타임에 생성)
   ├─ OriginalWeb/             원본 웹 게임 (참조용, 이식 대상 아님)
   │  ├─ defense-engine.js     C# 로직의 기준 구현
   │  ├─ defense-view.js, defense.css, index.html, practice.html
   │  ├─ jokbo*, rules.js, script.js 등   명식 연습실·족보 (미이식)
   │  └─ assets/               원본 webp 원화
   ├─ Packages/manifest.json   내장 모듈만 사용 (IMGUI, JsonUtility 등)
   └─ ProjectSettings/         ProjectVersion.txt = 6000.6.10f1 (README에는 6000.0.62f1로 적혀 있음)
```

`Library/`, `Temp/`, `Logs/`, `UserSettings/`는 Unity가 생성하며 git에서 제외된다. `.meta` 파일은 지우거나 손으로 만들지 않는다.

## 코드 구조

### `DefenseRun.cs` (namespace `Cheonmyeongrok`)
`UnityEngine`을 참조하지 않는 순수 로직이다.

- `DefenseData`: `DefenseData.json`의 스키마. `UnitAt(species)`는 0–11이면 동물, 12–16이면 신수를 반환한다. `EnemyAt(type)`은 적 정의를 반환한다.
- `DefenseRun`: 런 전체 상태. public 필드가 곧 저장 포맷이다.
  - 상태: `phase`, `wave`, `gold`, `essence`, `rolls`, `buff`, `gates[2]`, `hand[4]`, `formation[12]`, `cubs[12]`, `adults[12]`, `divines[10]`, `claimed`, `allies`, `enemies`, `bonuses`
  - 동작: `New`, `Price`, `Roll`, `Flip`, `Swap`, `Start`, `Tick`, `Advance`
  - 상수: 천간·지지 문자, 지지 오행, 삼합·방합 묶음, 음양 짝

### `Sanctuary.cs` (MonoBehaviour)
- `Bootstrap()`(`RuntimeInitializeOnLoadMethod`)가 씬 로드 후 GameObject를 만든다.
- `Awake`: JSON 로드, `PlayerPrefs`에서 런 복원. 복원값이 비정상이면 새 런을 만든다.
- `Update`: `unscaledDeltaTime × 배속(1~3)`을 누적해 `data.tick`(0.1초)마다 `run.Tick`을 호출한다. 10틱마다, 그리고 페이즈가 바뀔 때 저장한다.
- `OnGUI`: 1360×800 가상 캔버스를 레터박스로 스케일한다.
  - `DrawField` (25,78,650×550): 전장, 성문 내구, 아군·적, 준비 단계의 배치 교환
  - `DrawBoard` (695,78,640×690): 명식판. 805×556 디자인 좌표로 그리고 `GUI.matrix`로 축소한다. 음양 알약, 천간·지지 카드, 카드·행·기둥·전체 리롤, 공명 표시, 소환 예정 수, 확정/일시정지/배속/다음 웨이브 버튼, 그 아래 보유금·정수 줄을 그린다.
  - `DrawStatus`: 발동한 보너스, 동물별 새끼/성체 수
  - `DrawCodex`, `DrawReset`: 수호수 도감, 새 원정 확인창
- 그리기 도우미: `Fill`/`Outline`(둥근 사각형), `Shade`(2×2 그라데이션 텍스처), `Tile`/`Glyph`(카드), `Icon`/`Wide`/`Hit`(투명 버튼), `Paint`(`Resources/Art` 텍스처 캐시)

### 설계 원칙
- **로직과 표현 분리**: 규칙은 `DefenseRun`에만 넣는다. `Sanctuary`는 공개 메서드를 호출하고 상태를 그리기만 한다.
- **결정론**: 난수는 `Func<int,int> draw`로 주입하며 `Tick`에는 난수가 없다. 반올림은 JS `Math.round`와 같은 `floor(x + .5)`를 쓴다.
- **JS와의 동치성**: 원본 `defense-engine.js`와 697개 웨이브를 대조해 결과가 일치했다(README). 대조 하네스는 저장소에 없다. 공식을 바꾸면 이 동치성이 깨진다.
- **저장**: `PlayerPrefs["Cheonmyeongrok.Unity.Defense.v1"]`에 `JsonUtility.ToJson(run)`을 저장한다. 필드를 바꾸면 호환성을 고려하고, 필요하면 키 버전을 올린다.
- **JsonUtility 제약**: 딕셔너리, 프로퍼티, 다형성을 쓸 수 없다. JSON의 미사용 필드(`trait`, `mark`, `double`, `chapters`, `goal`, `legacyBounty` 등)는 무시된다.
- **하드코딩 중복**: 웨이브 스케일링·스폰·보너스 수치는 `DefenseRun.cs`에, 성문 최대치 표시 `"/ 50"`과 챕터 이름은 `Sanctuary.cs`에 직접 적혀 있다. 데이터를 바꾸면 같이 맞춘다.

## 게임 규칙

### 명식 카드
- 카드는 60갑자 인덱스 `0..59`다. 천간은 `card % 10`(甲..癸), 지지는 `card % 12`(子..亥 = 쥐..돼지).
- 오행: 천간은 `stem / 2`(0목 1화 2토 3금 4수), 지지는 `BranchElements` 표를 따른다. 인덱스가 짝수면 양, 홀수면 음이다.
- **공명**: 천간과 지지의 오행이 같은 기둥의 동물은 **성체**(공격 ×1.95, 체력 ×1.8)로, 아니면 **새끼**로 소환된다. 같은 종은 계속 누적된다.
- 손패는 4기둥(연·월·일·시주)이며 웨이브마다 새로 뽑는다.

### 리롤과 전환
- 리롤 범위는 세 가지다: 카드 하나의 천간 또는 지지, 기둥 하나 전체, 천간 행·지지 행·전체 4기둥. 천간만 바꾸면 지지는 유지되고, 지지만 바꾸면 천간은 유지된다.
- 웨이브마다 무료 리롤이 2회다. 그 뒤로는 100원부터 시작해 한 번마다 50원씩 오른다. 범위와 상관없이 1회로 센다.
- **음양 전환**은 무료다. 천간의 음양을 뒤집고, 지지를 같은 오행의 반대 음양으로 바꾼다(子↔亥, 丑↔辰, 寅↔卯, 巳↔午, 未↔戌, 申↔酉).

### 소환 보너스
천간 4글자와 지지 4글자, 총 8글자의 오행을 센다.

| 조건 | 효과 |
|---|---|
| 천간 오행 4개 동일 | 공격 +14% |
| 같은 천간 4개 | 공격 +32%, 정수 +1 |
| 같은 동물 4마리 | 공격 +38%, 체력 +16% |
| 한 오행 6 / 7 / 8글자 | 공격 +10 / +36 / +80%, 7글자는 정수 +2, 8글자는 정수 +3 |
| 삼합 (申子辰, 亥卯未, 寅午戌, 巳酉丑) | 공격 +12%, 공명한 구성원 하나당 +3% |
| 방합 (寅卯辰, 巳午未, 申酉戌, 亥子丑) | 체력 +28% |
| 잭팟: 4장이 모두 같은 카드이고 8글자가 한 오행 | 신수 획득 (청룡·주작·황룡·백호·현무, 음양별로 따로 센다) |

- **수집 의뢰**: 오행별 동물 수집, 다섯 속성 소환, 12지 완성. 달성하면 영구 공격 버프와 성문 수리를 한 번씩 받는다.
- 최종 공격 배율은 `1 + (의뢰 버프 + 이번 보너스)/100`, 체력 배율은 `1 + 체력 보너스/100`이다.

### 전투
- 레인은 양문(0)과 음문(1) 두 개다. 성문 내구는 각 50이며, **한쪽이라도 0이 되면 패배**한다.
- 배치 슬롯 0–5는 양진, 6–11은 음진이다. 준비 단계에서 같은 진영 안에서만 자리를 교환할 수 있다. 신수는 슬롯 12–21에 놓이고 웨이브마다 능력치가 17%씩 강해진다.
- 적은 먹불이(wisp), 탈깨비(imp), 돌엄니(boar, 3웨이브부터), 산문귀(warden, 5의 배수 웨이브의 보스)다. 웨이브가 오를수록 체력과 공격이 커진다.
- 적은 오른쪽에서 전진하다가 같은 레인의 가장 앞에 선 아군 앞에서 멈춰 공격한다. 막는 아군이 없으면 성문에 피해를 준다.
- 아군 스킬 효과: 둔화(slow), 밀치기(push), 화상(burn), 주변 피해(splash), 관통(pierce), 4번째 공격 치명타(crit), 받는 피해 감소(guard). 주변·관통 피해는 동물이 1명, 신수가 2명까지 준다.
- 처치하면 `bounty + floor((wave-1)/4)*2` 골드를 얻는다.
- 20웨이브를 마치면 승리한다. 5웨이브마다 챕터가 바뀐다: 청솔 고개 → 붉은 안개길 → 달그늘 협곡 → 천명 산문.

### 페이즈
`Prepare` → (명식 확정·소환) → `Fight` → `Clear` → (다음 웨이브) → `Prepare` … → `Won` / `Lost`
