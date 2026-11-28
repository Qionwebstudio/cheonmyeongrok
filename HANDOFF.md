# HANDOFF

- 날짜: 2026-11-28
- 작업한 도구: Claude
- 한 일: 동물을 끌거나 마우스를 올리면 그림 윤곽을 따라 등급 색 테두리를 표시한다(사각형 → 실루엣 윤곽). 새끼 흰색, 성체 연두, 왕 파랑, 영수 보라. 삼합·방합 유닛은 1단계 연노랑, 2단계 노랑, 3단계 노랑+보라 섞은 색. 직전 작업: Google Play 출시 기준을 AGENTS.md에 추가했다.
- 검증: Unity Editor가 열려 있어 batchmode 컴파일을 하지 못했다. 화면은 확인하지 못했다.
- 다음 할 일 (Codex): 새 그림은 긴 변 512px 이하 투명 PNG로 만든다. 시안·원본 시트는 `Resources/` 밖에 둔다. 남은 그림: seasonal 4종, spirits/dokkaebi, enemies/bounty.
- 다음 할 일 (Claude): 화면 가로 고정, 미사용 시트(kings/zodiac-kings-sheet, crown-concepts-sheet, five-point-crown)를 Resources 밖으로 옮기기, 화면 문자열 모으기.
- 알려진 문제: 마우스 올림 테두리는 터치 화면에는 없다(끌 때는 보임). Unity Android 빌드 모듈 미설치, 패키지 이름 미정.
