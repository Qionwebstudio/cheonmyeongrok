# HANDOFF

- 날짜: 2026-11-28
- 작업한 도구: Claude
- 한 일: 사용자가 전장 배경으로 '새 세계 5번 수정 동굴'을 골랐다. `ArtConcepts/Battle/new-worlds-05-08.png` 왼쪽 위 칸을 잘라(812×444, 테두리 제외) `Art/backgrounds/crystal-cave.png`로 연결했다. 직전 작업: 정수 오행 업그레이드, 능력치 창 음양·오행.
- 검증: Unity 내장 dotnet으로 컴파일 검사를 했다. Unity 화면은 확인하지 못했다.
- 다음 할 일 (Codex): 수정 동굴을 단독 고해상도 배경으로 다시 그린다. 저장 경로는 `Art/backgrounds/crystal-cave.png`(덮어쓰기)이고, 1600×1270 정도(전장 비율 약 1.26:1)로 만든다. 지금 그림은 가로로 긴 시안이라 전장에서 양옆이 잘리고 확대돼 조금 흐릴 수 있다. 가운데 바닥은 비워 두고 위쪽은 양진, 아래쪽은 음진으로 쓰인다. 남은 그림: seasonal 4종, spirits/dokkaebi, enemies/bounty.
- 다음 할 일 (Claude): 화면 가로 고정, 미사용 그림(battlefield.png, kings 시트 3장) Resources 밖 이동, 밸런스 조정.
- 알려진 문제: 예전 `Art/battlefield.png`는 대체용으로 남아 빌드에 포함된다. Android 빌드 모듈 미설치.
