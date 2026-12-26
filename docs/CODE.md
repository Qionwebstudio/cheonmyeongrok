# 코드 구조

경로는 `CheonmyeongrokUnity/` 기준이다. 에디터 버전은 `ProjectSettings/ProjectVersion.txt` 기준 `6000.6.10f1`이다. 패키지는 내장 모듈만 쓴다.

## `Assets/Scripts/DefenseRun.cs` (namespace `Cheonmyeongrok`)
`UnityEngine`을 참조하지 않는 순수 로직이다.
- `DefenseData`: `DefenseData.json`의 스키마. `UnitAt(species)`는 0–11 십이지, 12–15 사신, 16–19 계절 동물, 20 이상 영물을 반환한다. `ElementOf`, `EnemyAt`도 있다.
- `DefenseRun`: 런 전체 상태. public 필드가 곧 저장 포맷이다.
  - 상태: `phase`, `wave`, `gate`, `essence`, `rolls`, `buff`, `hand[4]`, `beasts`(보유 동물, 순서가 자리), `allies`(전투 개체), `enemies`, `seen[12]`, `claimed`, `log`, 현상금(`challenge`, `difficulty`, `bossLane`, `bounty`, `bossTicks`), 진영 효과(`chill[2]`, `wards[2]`)
  - 명식: `Roll`(Part.All + 기둥 번호면 기둥 리롤), `Flip`(음양 전환), `CanRoll`, `FreeRoll`, `Combo`(삼합·방합 판정), `ComboName`
  - 소환·정비(`Editable` = 명식·정비 단계): `Summon`(소환 구간 무작위 배치), `ComboTier`, `EnsurePlaced`, `Move`, `CanFeed`/`Feed`(제물), `XpNeed`, `Fuse`/`CanFuse`(도깨비), `BountyAvailable`/`SetChallenge`, `Kinds`/`SynergyBonus`, `CanFight`
  - 전투: `Start`(진영 지원 효과와 시너지 계산 후 `allies` 생성), `Tick`(0.1초), `Act`(아군 접근·공격), `Cast`, `Advance`
  - 레벨: `GrowthOf`, `StageOf`(레벨 → 진화 단계), `XpNeed`(다음 레벨까지), `FeedGain`/`FeedPreview`(합성 미리보기, 실제로 바꾸지 않음), `StageRange`/`XpToNextStage`(진화까지), `Migrate`(예전 저장의 단계·경험치를 레벨로 변환), `StatsOf`(체력·공격·방어 계산, `Start`와 능력치 창이 같이 씀)
  - 소울: `soul`, `upgrades[4]`(십이지 단계별), `specialUpgrades[3]`(신수 단계별), `UpgradeCost`, `Upgrade`, 공통 비용 `EssenceUpgradeCost`(등급·오행 같은 규칙 `upgrade`) / 정수: `elementUpgrades[5]`(목화토금수), `ElementUpgradeCost`, `UpgradeElement`
  - `IsSpecial`/`MaxTier`/`TierName`: 삼합·방합 유닛(종 12–19)은 3단계, 나머지는 4등급
- `Beast`와 `Ally`는 전장 비율 좌표 `x, y`를 가진다. 소환 구간은 JSON의 `zoneLeft/zoneRight`, 이동 범위는 `moveLeft/moveRight`, 진영 세로 범위는 `laneTop/laneBottom`이다. 적·보스의 `lane` 2(`Center`)는 음양 구분선이다.
- `Ally.strike·tx·ty`는 공격 연출(근거리 찌르기, 원거리 투사체)에만 쓴다.

## `Assets/Scripts/Saju.cs` (순수 C#)
- `Profile`(생년월일·태어난 시 지지, PlayerPrefs `Cheonmyeongrok.Unity.Profile.v1`)과 `Saju`: 연·월·일·시주 계산(절입은 태양 황경으로 시각까지 계산, 시진은 한국식 30분 기준(子시 23:30~01:30)이고 절입일이면 시진 가운데로 가름. 2026-12-15 평균 날짜 근사에서 바꿈, 1900-01-01 = 甲戌일), 오행 수, 일간 한 줄 정의, 띠와 어울리는 동물(삼합 둘 + 육합 하나).

## `Assets/Scripts/SanctuaryHome.cs` (`Sanctuary`의 partial)
- 화면 흐름(`View`): 처음이면 `Birth`(생년월일 돌림판 입력(`DrawWheel`, 기둥 미끄러짐 `DrawPillars` slide), 오른쪽에 명식 바로 세움) → `Reading`(내 명식 풀이, `ReadingScrollInput` 스크롤, 오각형 `DrawElementPentagon`/`RadarTexture`, 글 `DrawStories`, 선물 `DrawBlessings`) → `Home`(이어하기·새 원정·연습, 내 명식 카드, 십이지 새끼 행렬) → `Game`. `EnterGame`/`EnterHome`이 판을 읽고 비운다(홈에서는 `run == null`).
- 새 원정은 저장을 지우고 `LoadRun`으로 새 판을 만들며, 새 판이면 명식의 선물을 준다(`DefenseRun.Blessing` = 띠 새끼 `Gift` + 일간 오행 강화 + 일간 음양 진영 강화 `birthLane`, 능력치는 `Stats`에서 `SpeciesLane`으로 판정).
- 일시정지: 오른쪽 위 ㅣㅣ(`PauseRect`) → `DrawPauseMenu`(계속하기·나가기). 원정에서 나가기 = 포기(확인 뒤 저장 삭제), 연습은 저장하고 홈으로.
- 업적(`DrawAchievements`·`AchievementCard`, 5열 격자·카드 155×136·초상화 최대 38·일반 아이콘 40·이름 14·조건/보상 12, 정수 아이콘은 돌리지 않는 마름모 그림 `GemTexture`)·명성(`DrawFame`·`FameCard`, 라이프 칸 왼쪽 버튼, 지금 업적 수·임무 수 두 줄)·달성 알림(`DrawAchievementToast`, 소환 버튼 밑)·보상 색 줄(`RewardLine`): 왼쪽 위 트로피 버튼(도감 오른쪽)과 업적 칸. 규칙은 `DefenseRun.CheckAchievements`(동물이 늘 때)·`Claim`(금전), 데이터는 `achievements`. 명성은 업적과 따로: 데이터 `fame`, 저장 `fameReached`, 판정 `FameProgress`(업적 수 + `bountyTotal`), `CheckAchievements`가 업적 다음에 함께 확인.
- 화면 흐름(`SanctuaryHome`): `View` Birth → Reading → Home → Maps(`DrawMaps`, 맵 5개 격자) → Game. 장면 전환은 `FadeTo(action)`(검게 덮인 순간 action 실행, `FadeInput`·`DrawFade`는 `OnGUI` 처음·끝). 맵 이름 `MapNames`, 배경 `FieldBackgrounds`(같은 순서), 판의 맵은 `DefenseRun.map`.
- 소환 연출: `summonFx`(id → 시작 시각, 미래 시각이면 그때까지 그리지 않음), 새 동물은 `TrackNewBeasts`가 자동으로 건다. 판을 읽으면 `ResetBeastFx(intro)`(새 원정 시작 연출: `IntroHiding` 동안 명식판·버튼 숨김, `DrawIntroCaption`).
- 돌리기 → 소환: `DefenseRun.Spin`(금전 `SummonCost`를 내고 `hand`를 새로 받음, `spun` = true, 리롤 횟수 처음부터)·`CanSpin`, `Summon`은 `spun`일 때만 하고 명식은 그대로 둔다. 명식 칸 연출은 `Sanctuary.AnimatedTile`(`TileFx` Swipe·Swap·Flip, `StartTileFx`, 투명도 `Fade`). `Advance`에서 라운드 수입·이자(`Interest`).
- 조합 시너지 현황(`DrawSynergyTracker`): 효과가 켜진 오행·삼합·방합만 오른쪽 위에 세로로(최대 7줄). 누르면 시너지 표를 연다.

## `Assets/Scripts/Sanctuary.cs` (MonoBehaviour, partial)
- `Bootstrap()`(`RuntimeInitializeOnLoadMethod`)가 씬 로드 후 GameObject를 만든다. 씬에 오브젝트를 배치하지 않는다.
- `Awake`: JSON을 로드하고 내 명식을 읽어 생년월일 화면이나 홈 화면으로 간다. 판은 홈에서 고를 때 `LoadRun`으로 복원한다(비정상이면 새 판).
- `Update`: `unscaledDeltaTime × 배속(1~3)`을 누적해 `data.tick`마다 `run.Tick`을 호출한다.
- `OnGUI`: 16:9 가상 캔버스(`Width`×`Height` = 1422×800, 2026-12-14에 1360×800에서 바꿈). 2026-12-26 좌우 분리: 책상 위 왼쪽에 펼친 동화책(`BookCoverRect`·`BookSheet`, 전장만 담음), 오른쪽에 가죽 판(`Tray`, `DrawTray`)을 그린다(`DrawBook`, 그림 `Art/ui/storybook/desk`가 있으면 그것 한 장). 책 안 그림 칸(`FieldScreen`)에 전장을 설계 좌표 `FieldW`(1060)×`FieldH`로 그려 `FieldScale`배로 줄여 넣는다(`BeginField`/`EndField`가 GUI.matrix를 바꿔 누르기·끌기 좌표도 전장 좌표, 테두리 `DrawFieldFrame`). 맨 위 버튼 줄·업적·명성·통계·시너지·연습·일시정지는 전장 좌표(`PauseRect`·`AchievementSlot`·`TopRect`·`HudLeft`·`HudCenter`). 가죽 판(`Tray`, 안쪽 `RightPage`)에는 맨 위에 명식판(`BoardRect`), 그 밑 명령 줄(`CommandRow`: 리롤 비용 `RerollTagRect` + 옻칠 소환 버튼 `SummonRect`·`LacquerFace`, 전투 중 배속 다섯 칸, `DrawBoardSide`), 그 밑 장부(`DrawLedger`: 탭 `LedgerTabs`·쪽 `LedgerPage`, 고른 쪽 `ledger` = 강화 `DrawUpgrades`·임무 `DrawBountyPage`·부적 `DrawTicketPage`·뽑기 `DrawGamblePage`), 판 아래 끝에서 위로 업적 알림. 맨 위 책 종이(`PaperSheet`: 처음 한 번 코드로 만드는 텍스처, 손 종이 질감 · 찢긴 종이 끝 · 전장 구멍과 출렁이는 먹선)는 `DrawFieldFrame`이 전장 위에 덮어 전장의 곧은 끝을 가리고, 아래 겹친 종이는 `DrawBook`이 같은 텍스처를 어둡게 물들여 깐다. `DefenseRun.FieldAspect`(0.9)는 전장 세로/가로라 전장 크기를 바꾸면 함께 맞춘다. 전투 중에도 명식판은 보이되 누를 수 없다. `OverInterface`는 전장 밖이면 참. 화면 제목 글씨는 없다.
  - 명식판(폭 460) 왼쪽 아이콘 버튼(`DrawDock`/`DockIcon`, `Dock`, 좌우로 나란히): 업그레이드(굵은 위 화살표 `UpArrow`), 현상금 보스(해골과 엇갈린 뼈 `SkullAndBones`). 누르면 아이콘 바로 위(명식판 왼쪽)에 칸이 열린다(`DockPanel`). 회전은 `GUIUtility.RotateAroundPivot` 대신 기존 행렬 안쪽에서 직접 한다(`Segment`, 배율이 있으면 RotateAroundPivot의 축이 어긋남). 현상금 보스를 지금 도전할 수 없으면 칸 대신 아이콘 위에 이유를 1초 보여 준다(`dockToast`).
  - 영물 합성(`FuseStrip`): 왕 개(영수 포함) 정보창 아래에 [왕 개]+[성체 소]+[성체 원숭이]+[정수] 그림 줄과 '合' 버튼. 갖춘 재료는 선명, 모자란 재료는 어둡게. 정보창은 마우스를 올리거나 눌러 선택하면 나온다(버튼을 누르려면 선택).
  - 위쪽 아이콘 버튼(44×40): 왼쪽 위 조합표(삼각형)·도감(펼친 책, `DrawCodexButton`), 오른쪽 위 조합 시너지(오행 다섯 점, `DrawSynergy`)·전투 통계(막대). 시너지 창과 통계 창은 한 번에 하나만 열린다. 오른쪽 위 글자 버튼은 '새 원정'뿐(디자인 전환 버튼은 없앰, `caveTheme`은 저장값 유지).
  - `DrawNotice`: 명식판 바로 위 안내·기록 한 줄. 위쪽 오른쪽 버튼(`TopRects`): 새 원정·도감·디자인 전환.
  - `OverInterface`: 명식판·버튼·열린 칸 위에서는 전장 동물을 집지 않는다.
  - 명식판은 `Art/ui/myeongsik/layout.json` v2의 1584×801 조립 좌표를 화면 폭 500(2026-12-21, 예전 460×206.8)에 맞춘다(가로·세로 별도 배율, 아래 여백 8). 천간·지지 칸의 가로 자리·폭은 시안 좌표 그대로(판과 함께 가로로 늘어남), 세로는 알약(`BoardPillTop` 104) 바로 밑부터 등급 딱지·기둥 리롤(`ButtonTop` 670) 바로 위까지 늘림(`BoardTileRect`, 천간:지지 = 178:188, 2026-12-26). 공명 딱지는 두 칸 사이 가운데, 등급 딱지는 지지 칸 아래 끝에 14 걸침(`TierOverlap`), 칸 글자 한자 94·이름 40/34·오행 30, 행 리롤은 각 행 가운데 높이, 알약·공명/등급 딱지는 `BoardAspectRect`로 제 가운데에서 가로만 줄여 시안 비율. 칸 글자(`BoardLabel`)는 가로 배율을 되돌려 찌그러지지 않고, 굵은 획(두 번 겹침)·8방향 짙은 테·아래 그림자로 시안 글씨를 흉내 낸다. 오른쪽 동그란 버튼(`DrawBoardSide`): 명식 단계 '소환', 전투 중 배속(`RoundButton`). 일시정지는 오른쪽 위 ㅣㅣ.
  - 라운드 시작(`DrawSkull`): 정비 단계에 전장 오른쪽 구분선 높이에 원 안의 해골. 진영 마리 수 제한을 넘으면 눌러도 아무 일 없음. 방어 성공 뒤 1.5초면 `Update`가 자동으로 `Advance`.
  - 전장 왼쪽 위 조합표(`DrawCombos`), 오른쪽 아래 오행 상성표(`DrawMapChart`, 2026-12-21 소환 오행 룰렛 `DrawElementWheel` 대신).
  - `DrawHud`: 전장 위 정보줄(성문·소울·정수·처치·보스까지)과 라운드 띠(지난·이번·다음 라운드, 보스 라운드는 붉게), 단계·현상금 표시. 그룹 밖에서 그려 글씨가 선명하다.
  - `DrawStats`: 전장 오른쪽 위 막대그래프 버튼으로 여닫는 전투 통계. 위쪽 칸(`statsView`)으로 전체·준 피해·받은 피해를 고른다. 창 높이는 전장의 절반까지이고, 목록은 휠·위아래 끌기로 넘긴다(`statsScroll`). 동물마다 준 피해(주황)·받은 피해(파랑) 막대(`Ally.dealt/taken`, 라운드마다 새로 셈).
  - 보스 등장 연출: 구분선 위 적(10라운드 보스·현상금 보스)이 새로 나타나면 `SplitAmount`로 양진·음진(배경·동물·적)이 위아래로 벌어졌다 붙고, 붙는 순간 `BossSparks`가 전장 정가운데에서 노란 전기 스파크(`Segment`)를 튀긴다. 보스가 있는 동안 구분선은 숨긴다. `Time.unscaledTime` 기준.
  - 소환 연출: 명식 확정 때 새 동물 id마다 시작 시각을 `summonFx`에 같은 시각으로 넣고(한꺼번에 등장), `SummonFx`(빛기둥·빛 고리·반짝이, 신수는 금빛으로 크게)와 `PopScale`(뿅 커지며 등장)로 그린다. 합성으로 진화하면(`Merge`) 같은 연출을 등급 색(성체 초록·왕 파랑·영수 보라, `evolveFx`)으로 다시 건다.
  - 숨쉬기(`Breath`): 정비·전투 중 동물이 발밑을 축으로 세로 ±1.2%·가로 ∓0.6%로 약 3초마다 늘었다 줄어든다. 공격 중·쓰러짐·끌기 중에는 멈춘다.
  - 합성: 제물이 새끼여도 늘 '합성/취소' 창(2026-12-22).
  - 디자인 테마(`caveTheme`, PlayerPrefs `Cheonmyeongrok.Unity.Theme`): 동굴 테마는 패널을 반투명 남색+금테로 그린다(`BoardFill`·`PanelFill`·`PanelEdge`·`CellFill`·`TopButton`). 기본 테마는 예전 모습. 화면 위 "디자인" 버튼으로 바꾼다.
  - `DrawField`: 전장 배경(`backgrounds/crystal-cave`, 없으면 `battlefield`), 성문, 진영별 마리 수, 전투 중 아군(`DrawAlly`)·적. 명식·정비 단계는 `DrawRoster`가 그리며, 드래그 앤 드롭을 `Drop`이 처리한다(빈 곳이면 `Move`, 합칠 수 있으면 `Feed`, 아니면 무시).
  - 윤곽 테두리(`Silhouette`, `TierColor`): 그림 알파를 128px로 줄여 6px 부풀린 흰 실루엣을 처음 쓸 때 한 번 만들어 캐시하고, 테두리 색으로 칠해 그림 뒤에 깐다. 렌더 타깃을 쓰므로 Repaint 중에는 만들지 않는다. 끌고 있거나 마우스를 올린 동물은 등급 색, 합칠 대상·선택은 금색. 새끼 흰색, 성체 연두, 왕 파랑, 영수 보라 / 삼합·방합 1단계 연노랑, 2단계 노랑, 3단계 노랑+보라
  - 동물 크기: `BasicSizes`(새끼 68, 성체 98, 왕 124, 영수 138), `SpecialSizes`(74/96/116), 적 92·구분선 보스 132
  - 그림 경로(`ArtPath`): 새끼 `cubs/<id>`(없으면 `units/<id>-cub`), 성체 `adults/<id>`, 왕 `kings/<id>`(없으면 성체 그림), 영수 `spirits/<id>`(없으면 왕 그림). `Load`가 텍스처를 캐시한다. `cubs/`·`adults/`·`kings/`·`spirits/` 그림은 왼쪽을 보고 그려져 있어 `Paint`가 비율을 유지한 채 좌우를 뒤집어 그린다(`FacesLeft`).

## `Assets/Editor/ArtImport.cs`
- `AssetPostprocessor`: `Resources/Art/` 그림을 원래 크기로 가져온다(`npotScale = None`, `alphaIsTransparency`). 설정을 바꾸면 `GetVersion()` 값을 올린다.
- 메뉴 `8자 디펜스 > 그림 다시 가져오기`: Art 폴더 전체를 강제로 다시 가져온다.
  - `DrawBoard`: `Art/ui/myeongsik/layout.json`으로 조립한다. 2026-12-26 선택 원본(exec-9c8c2c7b)의 음양 알약·가로형 칸(281×178/188)·한자/독음/동물/오행 위치·공명/등급 배지를 복원했다. 해당 그림만 `Art/ui/myeongsik-reference/`의 기존 분리 자산을 사용하며, 배경판·전체/행/기둥 리롤·소환의 자산과 위치는 유지한다(`BoardControlPillRect`, `BoardControlTileRect`). `BoardReferenceRect`는 판의 기존 가로세로 배율 차이를 보정해 선택 요소를 같은 비율로 축소한다. `TileFace`는 위치표의 글자·동물 슬롯을 사용하고 지지는 독음과 동물명을 함께 표시한다. 글자색은 `ReferenceInk`의 밝은 오행색. 음양 알약의 질감을 덮는 단색 채움을 제거했다. 공명은 두 칸 사이, ×2 이상 등급은 지지 칸 하단에 동시에 표시한다(성체 연녹색, 이후 등급색). `AnimatedTile`·`DrawSpentBoard`·돌리기/소환/리롤 판정은 유지한다. 글자는 실제 게임 글꼴로 그리므로 생성 원본의 손그림 획과 완전히 같지는 않다.
  - 선명한 글씨: `Label`·`Click`은 `GUI.matrix` 배율만큼 글자 크기를 바꿔 실제 화면 픽셀 크기로 그린다(`TextScale`). 그룹 안(`clipDepth > 0`, 전장·도감)에서는 예전 방식.
  - `DrawUpgrades`/`UpgradeCell`/`ElementCell`: '업그레이드' 버튼으로 여는 칸(1줄 십이지 4칸·소울, 2줄 신수 3칸·소울, 3줄 오행 5칸·정수)
  - `GambleButton`/`DiceIcon`: 업그레이드 왼쪽 주사위 버튼(`Dock.Gamble` 자리), 처음 누르면 설명 말풍선(`GambleTip`), 한 번 더 누르면 정수 뽑기. 규칙은 `DefenseRun.Gamble`(금전 `gamble.cost` → `prizes`를 `weights` 비율로).
  - `SanctuaryGuide.cs`(partial): 사주 이야기 창. `GuideTabs`(탭 데이터: 전통 설명·게임 효과·묶음), `DrawGuideButton`, `DrawSajuGuide`, `DrawGuideWheel`(원판·묶음 선).
  - 합성 확인: `Drop`이 `pendingTarget/pendingFodder`를 정하면 `DrawRoster`가 `ConfirmRect` 위치에 '합성/취소' 창을 그리고, '합성'이면 `Merge`(→ `Feed`)
  - 능력치 창 `BeastCard`/`AllyCard`(전투 중): 레벨, 경험치, 진화까지 레벨 칸 막대(`StageBar`), 진화까지 남은 경험치, 체력·공격·방어. 제목("말 · 성체") 바로 오른쪽에 작은 음양·오행 네모(`CardTitle`/`Chip`, 양 흰 바탕·음 검은 바탕). 끌어서 합칠 대상 위에 있거나 합성 대기 중이면 `FeedPreview` 값으로 늘어나는 양을 초록색으로 보여준다. 합성 확인 창은 능력치 창 반대쪽에 뜬다.
- 검증: Unity Editor가 열려 있어도 `Editor/Data/DotNetSdk`의 dotnet으로 규칙 코드 시뮬레이션과, `Managed/UnityEngine/*.dll`을 참조한 컴파일 검사를 할 수 있다(프로젝트 파일은 저장소 밖에 둔다).
  - `DrawCodex`, `DrawReset`
- `Paint`는 그림이 없으면 false를 돌려주고, 호출부는 `Placeholder`(오행색 원 + 글자)를 그린다. 계절 동물(`seasonal/`), 영물(`spirits/`), 현상금 보스(`enemies/bounty`)는 아직 그림이 없다.

## 설계 원칙 상세
- **원본과의 관계**: 기획 리셋 이후 규칙은 원본 `OriginalWeb/defense-engine.js`와 다르다. 적 스폰·스케일 공식만 원본을 따르되 라운드를 단계로 환산한다.
- **저장**: `PlayerPrefs["Cheonmyeongrok.Unity.Defense.v2"]`. v1 저장은 읽지 않는다. 호환되지 않게 바꾸면 키 버전을 올린다.
- **JsonUtility 제약**: 딕셔너리, 프로퍼티, 다형성을 쓸 수 없다. JSON의 미사용 필드(`goal`, `version` 등)는 무시된다.
- **하드코딩**: 적 스케일링·스폰, 계절 동물 효과 공식(등급당 +50%), 도깨비 재료 종은 `DefenseRun.cs`에, 챕터 이름은 `Sanctuary.cs`에 있다.
