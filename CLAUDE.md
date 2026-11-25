# 천명록 (天命錄) · Unity

## 작업 원칙: 토큰 최소화 (모든 요청에 적용)

- 필요한 파일, 필요한 범위만 읽는다. 이미 읽은 내용은 다시 읽지 않는다.
- 탐색은 Glob/Grep으로 좁혀서 한다. 서브에이전트는 쓰지 않는다.
- 명령은 출력이 짧게 나오도록 실행한다 (`-q`, `--short`, 필터).
- 독립적인 도구 호출은 한 번에 묶는다.
- 응답은 결과 위주로 짧게 쓴다. 요약표·장황한 설명·선택지 나열은 생략한다.

## 작업 원칙: 항상 커밋

- 모든 요청의 작업이 끝나면 묻지 않고 git 커밋까지 한다 (저장소 루트는 이 파일이 있는 폴더).

웹 버전(Sites v20)의 **산문 방어전**을 Unity C#으로 이식한 프로젝트. 실제 Unity 프로젝트 루트는 `CheonmyeongrokUnity/` 하위 폴더다 (이 파일 기준 한 단계 아래). git 저장소가 아니다.

- 에디터: `ProjectSettings/ProjectVersion.txt`는 `6000.6.10f1`, README는 `6000.0.62f1`이라고 적혀 있어 서로 다르다. 버전을 언급할 때 둘 다 확인할 것.
- 패키지: 내장 모듈만 사용 (IMGUI, JsonUtility 등). 외부 패키지, asmdef, 테스트 프로젝트는 없다.
- 이 환경에는 Unity Editor가 없을 수 있다. 컴파일, 화면, 빌드를 직접 검증하지 못했다면 그렇다고 밝힐 것.

## 파일 구조

| 경로 (`CheonmyeongrokUnity/` 기준) | 역할 |
|---|---|
| `Assets/Scripts/DefenseRun.cs` | **순수 게임 로직.** `DefenseData`(JSON 스키마)와 `DefenseRun`(런 상태와 규칙). `UnityEngine`을 참조하지 않는다. |
| `Assets/Scripts/Sanctuary.cs` | **MonoBehaviour 하나로 된 표현 계층.** IMGUI 그리기, 입력, 고정 틱 루프, 저장을 맡는다. |
| `Assets/Editor/OriginalGame.cs` | 메뉴 `Cheonmyeongrok → Open Original Practice / Reference`로 `OriginalWeb/*.html`을 브라우저에서 연다. |
| `Assets/Resources/DefenseData.json` | 모든 밸런스 수치. `OriginalWeb/defense-data.json`과 **바이트 단위로 같다** (둘 다 고칠 것). |
| `Assets/Resources/Art/` | `battlefield.png`, `units/{id}-cub|-adult`, `divine/{id}`, `enemies/{type}`, `animals/animal-{0..11}`(명식판 지지 카드용 금빛 동물, 원본 webp를 png로 변환). `Resources.Load("Art/...")`로 경로 문자열 로드. |
| `Assets/Resources/Cheonmyeongrok.otf` | UI 폰트 (Noto, `Noto-LICENSE.txt`). |
| `Assets/Scenes/Sanctuary.unity` | **빈 씬.** `Sanctuary.Bootstrap()`(`RuntimeInitializeOnLoadMethod`)이 런타임에 GameObject를 만든다. 씬에 오브젝트를 배치하지 말 것. |
| `OriginalWeb/` | 원본 웹 게임(참조용). `defense-engine.js`가 C# 로직의 기준 구현. 연습실·족보(`jokbo*`)는 이식하지 않았다. |

## 아키텍처 규칙

- **로직과 표현 분리.** 규칙 변경은 `DefenseRun.cs`에만 넣는다. `Sanctuary`는 `run`의 공개 메서드(`Roll`, `Flip`, `Swap`, `Start`, `Tick`, `Advance`)를 호출하고 상태를 그리기만 한다.
- **결정론.** 난수는 `Func<int,int> draw`(0..n-1)로 주입한다. `Tick`에는 난수가 없다. 반올림은 JS `Math.round`와 맞추려고 `Round(x) = floor(x + .5)`를 쓴다. `Math.Round`로 바꾸지 말 것.
- **JS와의 동치성.** 원본 JS와 697개 웨이브를 대조해 승패, 성문, 골드, 정수, 처치 수, 종료 틱이 일치했다(README). 공식을 바꾸면 이 동치성이 깨진다는 점을 사용자에게 알릴 것. 대조 하네스는 저장소에 없다.
- **고정 틱.** `data.tick = 0.1`초. `Update`가 `unscaledDeltaTime × 배속(1~3)`을 누적해 `Tick`을 반복 호출한다. 10틱마다, 그리고 페이즈가 바뀔 때 저장한다.
- **저장.** `PlayerPrefs["Cheonmyeongrok.Unity.Defense.v1"]`에 `JsonUtility.ToJson(run)`. `DefenseRun`의 public 필드가 곧 저장 포맷이다. 필드를 추가·변경하면 기존 저장과의 호환성을 고려하고, 필요하면 키 버전을 올릴 것. `Awake`는 `hand`/`formation`이 비정상이면 새 런을 만든다.
- **JsonUtility 제약.** 딕셔너리, 프로퍼티, 다형성을 쓸 수 없다. JSON의 미사용 필드(`trait`, `mark`, `double`, `chapters`, `goal`, `legacyBounty`, 적 `name` 등)는 무시된다.
- **UI.** 1360×800 가상 캔버스를 `GUI.matrix`로 레터박스 스케일링한다. 좌표는 모두 하드코딩되어 있다. 텍스처는 `textures` 딕셔너리에 캐시한다.

## 게임 규칙 요약

### 명식 (4기둥 카드)
- 카드 = 60갑자 인덱스 `0..59`. 천간 `card % 10`(甲..癸), 지지 `card % 12`(子..亥 = 쥐..돼지).
- 천간 오행 = `stem / 2` (0목 1화 2토 3금 4수). 지지 오행 = `BranchElements[branch]`. 짝수 인덱스가 양(陽).
- **공명**: 천간 오행과 지지 오행이 같으면 그 동물은 **성체**, 아니면 **새끼**로 소환된다.
- 손패 4장(연·월·일·시주). 웨이브마다 새로 뽑는다.
- **리롤**: 한 장 또는 4장 전체에 대해 천간만, 지지만, 기둥 전체를 다시 뽑는다. 천간만 바꿀 때는 지지를 유지하고(`branch + draw(5)*12`), 지지만 바꿀 때는 천간을 유지한다. 웨이브마다 무료 2회, 그 뒤 100원부터 50원씩 오른다.
- **음양 전환(Flip)**: 무료. 천간의 음양을 뒤집고 지지를 같은 오행의 반대 음양으로 바꾼다(子↔亥, 丑↔辰, 寅↔卯, 巳↔午, 未↔戌, 申↔酉).

### 소환 보너스 (`Start`)
오행 집계는 카드당 천간 1, 지지 1로 총 8글자다.
- 천간 오행 4장 동일 +14% 공격, 동일 천간 4장 +32% 공격·정수 +1
- 동일 동물 4마리 +38% 공격, +16% 체력
- 한 오행 6/7/8글자 +10/36/80% 공격, 7글자는 정수 +2, 8글자는 정수 +3
- 삼합(申子辰·亥卯未·寅午戌·巳酉丑) +12% 공격, 공명한 구성원 하나당 +3% 추가
- 방합(寅卯辰·巳午未·申酉戌·亥子丑) +28% 체력
- **잭팟**: 4장이 모두 같은 카드이고 8글자가 한 오행이면 신수(청룡·주작·황룡·백호·현무)를 얻는다. `divines[(card%2)*5 + 오행]`로 기록하며 음양별로 따로 센다.
- **수집 의뢰**(`quests`): 오행별 동물 수집, 다섯 속성, 12지 완성. 달성하면 영구 공격 버프(`buff`)와 성문 수리를 준다. 의뢰마다 한 번만 받는다.
- 공격 배율 = `1 + (buff + attackBonus)/100`, 체력 배율 = `1 + healthBonus/100`.

### 진영과 전투 (`Tick`)
- 레인 2개: 양문(0)과 음문(1). 성문 내구는 `gateHp/2 = 50`씩이다. **어느 한쪽이 0이 되면 패배**한다.
- `positions[0..11]`은 동물 슬롯이다(0–5 양진, 6–11 음진). `formation[slot]`은 그 자리의 동물이다. 교환은 같은 진영 안에서만 된다(`slot/6`이 같아야 함).
- `positions[12..21]`은 신수 슬롯(`12 + divines 인덱스`)이다. 신수의 능력치는 웨이브마다 +17% 커진다.
- 동물 유닛 하나 = 그 종의 새끼·성체 누적 합이다. 새끼는 기본 능력치, 성체는 공격 ×1.95, 체력 ×1.8.
- 적: wisp/imp/boar(3웨이브부터)/warden(5의 배수 웨이브의 마지막 적이자 보스). 체력과 공격은 웨이브에 따라 커진다. 오른쪽(x≈1.035)에서 왼쪽으로 전진한다.
- 적은 자기 레인에서 가장 앞에 선 살아 있는 아군 앞에서 멈춰 공격한다. 막는 아군이 없으면 성문에 `breach`만큼 피해를 준다.
- 아군 스킬: `slow`, `push`, `burn`, `splash`, `pierce`, `crit`(4번째 공격마다), `guard`(받는 피해 감소). 신수는 퍼지는 피해를 2명에게, 동물은 1명에게 준다.
- 처치 보상 = `bounty + floor((wave-1)/4)*2` 골드.
- 20웨이브를 마치면 승리. 웨이브 5개가 한 챕터다(청솔 고개 → 붉은 안개길 → 달그늘 협곡 → 천명 산문).

### 페이즈
`Prepare →(명식 확정·소환) Fight → Clear →(다음 웨이브) Prepare … → Won / Lost`

## 작업 시 주의

- 밸런스 수치는 JSON에서 바꾸는 것이 원칙이다. 다만 웨이브 스케일링 계수, 스폰 간격, 보너스 퍼센트는 `DefenseRun.cs`에 하드코딩되어 있다.
- `Sanctuary.cs`에는 JSON과 중복된 하드코딩이 있다: 성문 표시 `"/ 50"`, 챕터 이름 배열. 데이터를 바꾸면 같이 맞출 것.
- 사용자에게 보이는 문자열은 한국어다. 새 UI 텍스트도 한국어로 쓴다.
- `.meta` 파일을 지우거나 새로 만들지 말 것. 에셋을 추가하면 Unity가 생성한다.
