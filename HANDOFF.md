# HANDOFF

- 날짜: 2026-11-28
- 작업한 도구: Claude
- 한 일: Codex가 분리한 왕 그림 `Art/kings/<동물>.png` 12장을 왕 등급에 연결했다. 영수도 전용 그림이 생기기 전까지 왕 그림을 쓴다. 왕 그림이 없으면 성체 그림으로 대신한다. 크기는 왕 68(성체 60), 영수 76. kings 폴더의 .meta도 커밋했다.
- 검증: Unity 6000.6.10f1 batchmode로 컴파일과 임포트를 했고 오류는 없었다. 화면은 직접 보지 않았다.
- 다음 할 일 (Codex): seasonal/deer, swallow, squirrel, fox.png, spirits/dokkaebi.png, enemies/bounty.png를 만든다. 영수 전용 그림이 필요하면 `Art/spirits-tier/` 같은 새 폴더 대신 Claude와 경로를 먼저 정한다.
- 다음 할 일 (Claude): Editor에서 왕 그림 윤곽(밝은 테두리 잔여)과 크기를 확인한다.
- 알려진 문제: 왕 그림 일부 윤곽에 원본 배경색 테두리가 남을 수 있다. `kings/`의 합본·왕관 그림은 쓰지 않는다. `adults/` .meta는 아직 커밋하지 않았다.
