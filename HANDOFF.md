# HANDOFF

- 날짜: 2026-11-28
- 작업한 도구: Claude
- 한 일
  - 그림 찌그러짐: 원인은 Unity 기본 가져오기 설정(NPOT To Nearest)이 384×340을 512×256으로 늘린 것이다. `Assets/Editor/ArtImport.cs`를 추가해 `Resources/Art` 그림을 원래 크기로 가져오게 했다.
  - 방향: 새끼·성체·왕 그림(cubs/adults/kings)이 왼쪽을 보고 있어서 화면에서 좌우를 뒤집어 그린다. 사신 그림은 원래 오른쪽을 보므로 그대로 둔다.
- 검증: 사용자가 Unity Editor를 열어 둔 상태라 batchmode 컴파일과 다시 가져오기를 하지 못했다.
- 다음 할 일 (사용자/Claude): Editor에서 메뉴 `천명록 > 그림 다시 가져오기`를 실행한다. 그 뒤 바뀐 .meta 파일(nPOTScale: 0)을 커밋한다.
- 다음 할 일 (Codex): 새 그림은 지금처럼 왼쪽을 보게 그려도 된다. 오른쪽을 보는 그림을 새 폴더에 넣을 때는 HANDOFF에 방향을 적는다. 남은 그림: seasonal 4종, spirits/dokkaebi, enemies/bounty.
- 알려진 문제: 잘라낸 그림 일부 윤곽에 배경색이 남을 수 있다.
