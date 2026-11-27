# AGENTS.md · 천명록 (天命錄) Unity

웹 게임 천명록(Sites v20)의 **산문 방어전**을 Unity C#으로 옮긴 프로젝트. 사주 명식(4기둥 카드)으로 십이지 수호수를 소환해 20웨이브 동안 두 성문을 지킨다.

## 필요할 때만 읽는 문서
- `docs/RULES.md`: 게임 규칙 전체. 게임 로직이나 밸런스를 고칠 때 읽는다.
- `docs/CODE.md`: 클래스와 함수 설명, 설계 원칙의 상세. 코드 구조를 바꿀 때 읽는다.

## 작업 규칙
- **토큰 최소화**: 필요한 파일, 필요한 범위만 읽는다. Glob/Grep으로 좁혀 찾고, 명령 출력은 짧게 받는다. 응답은 결과 위주로 쓴다.
- **OriginalWeb 제한**: `OriginalWeb/`에서는 `defense-engine.js`만, 필요한 부분을 Grep으로 찾아 본다. `jokbo-data.js`, `*.zip`, `*.xlsx`, `assets/`는 열지 않는다.
- **항상 커밋**: 작업이 끝나면 묻지 않고 git 커밋한다. 저장소 루트는 이 파일이 있는 폴더다.
- 요청받은 범위만 고친다. 다른 파일을 크게 바꿔야 하면 먼저 묻는다.
- 사용자에게 보이는 문자열, 코드 주석, 설명은 한국어로 쓴다.
- Unity Editor가 없어 컴파일이나 화면을 확인하지 못했으면 그렇다고 밝힌다.

## 역할 분담
- **Claude**: 이미지 생성을 뺀 모든 작업. 코드, 데이터, 문서, Unity 설정, 새 그림을 코드에 연결하는 일을 맡는다.
- **GPT (Codex)**: 이미지 생성만 맡는다.
  - 코드, 데이터, 문서는 고치지 않는다. 단 `HANDOFF.md`는 갱신한다.
  - 그림은 PNG로 만들어 `Assets/Resources/Art/<종류>/`에 저장한다(아래 "그림 파일" 참고).
  - `HANDOFF.md`의 "한 일"에 추가한 파일 경로와 용도를 적는다. Claude가 그것을 보고 코드에 연결한다.
  - `docs/` 문서는 읽지 않아도 된다.

## 협업 규칙 (Codex와 Claude가 번갈아 작업)
- 시작할 때: 이 파일과 `HANDOFF.md`를 읽는다. 이력이 필요하면 `git log --oneline -5`를 본다.
- 끝날 때: `HANDOFF.md`를 **최신 상태로 덮어쓰고**(15줄 이내, 지난 기록은 지움) 커밋한다.
  - 형식: 날짜 / 작업한 도구 / 한 일 / 다음 할 일 / 알려진 문제
- 둘이 동시에 작업하지 않는다.
- 규칙은 이 파일만 고친다. `CLAUDE.md`는 `@AGENTS.md` 한 줄만 둔다.

## 폴더 지도
```
/                          git 루트 (AGENTS.md, CLAUDE.md, HANDOFF.md, docs/)
└─ CheonmyeongrokUnity/    Unity 프로젝트 루트
   ├─ Assets/Scripts/DefenseRun.cs   게임 규칙 (순수 C#, UnityEngine 미참조)
   ├─ Assets/Scripts/Sanctuary.cs    IMGUI 화면, 입력, 고정 틱, 저장
   ├─ Assets/Editor/OriginalGame.cs  메뉴: 원본 웹 열기
   ├─ Assets/Resources/DefenseData.json  밸런스 데이터 (OriginalWeb/defense-data.json과 동일하게 유지)
   ├─ Assets/Resources/Art/  그림 (battlefield.png, units/, divine/, enemies/, animals/)
   ├─ Assets/Scenes/Sanctuary.unity  빈 씬 (오브젝트는 런타임에 생성)
   └─ OriginalWeb/           원본 웹 게임 (참조용)
```

## 그림 파일
- 앞으로 만드는 모든 캐릭터 그림은 사용자가 2026-11-28에 제시한 동물 그림을 화풍 기준으로 삼는다. 둥글고 짧은 비율, 굵고 선명한 짙은 윤곽선, 부드러운 갈색·회색·분홍색 계열의 채색, 작은 명암과 반점, 크고 익살스러운 눈과 표정을 살린 2D 손그림풍으로 통일한다.
- `Assets/Resources/Art/<종류>/`에 저장한다. 코드는 `Resources.Load("Art/...")`로 불러오므로 이 위치가 아니면 게임에서 보이지 않는다.
- 파일 이름은 영어 소문자로 쓴다. 기존 폴더(`units`, `divine`, `enemies`, `animals`)는 그대로 쓰고, 새 종류는 폴더를 새로 만든다(예: `ui/`, `effects/`).
- `.meta` 파일은 지우거나 손으로 만들지 않는다.

## 핵심 원칙
- 규칙은 `DefenseRun`에만 넣는다. `Sanctuary`는 그 메서드를 호출하고 상태를 그리기만 한다.
- 난수는 `Func<int,int> draw`로 주입한다. 반올림은 `floor(x + .5)`를 쓴다. 원본 JS와 결과가 같아야 한다.
- `DefenseRun`의 public 필드가 저장 포맷이다. 필드를 바꾸면 기존 저장과의 호환성을 확인한다.
