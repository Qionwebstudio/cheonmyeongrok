# HANDOFF

- 날짜: 2026-11-28
- 작업한 도구: Claude
- 한 일: 새 디자인 연결. 새끼는 `Art/cubs/<동물>.png`로 연결했다(없으면 예전 `units/<동물>-cub`). 성체는 Codex가 `Art/adults/`를 직접 교체해 코드 변경 없이 반영된다. 왕·영수는 `Art/kings/`. cubs 폴더의 .meta도 커밋했다.
- 검증: Unity 6000.6.10f1 batchmode로 컴파일과 임포트를 했고 오류는 없었다. 화면은 직접 보지 않았다.
- 다음 할 일 (Codex): seasonal/deer, swallow, squirrel, fox.png, spirits/dokkaebi.png, enemies/bounty.png를 만든다.
- 다음 할 일 (Claude): Editor에서 새끼·성체·왕 그림의 윤곽(밝은 테두리 잔여)과 크기 균형을 확인한다.
- 알려진 문제: 잘라낸 그림이라 일부 윤곽에 원본 배경색이 남을 수 있다. 예전 `units/*-cub`, `units/*-adult`는 대체용으로만 남아 있다. `adults/` .meta는 아직 커밋하지 않았다.
