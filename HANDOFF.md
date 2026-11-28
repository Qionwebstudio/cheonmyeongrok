# HANDOFF

- 날짜: 2026-11-28
- 작업한 도구: Claude
- 한 일
  - 등급별 크기 차이를 키웠다. 새끼 40, 성체 58, 왕 78, 영수 92. 삼합·방합 유닛은 56/74/90.
  - 사용자가 Editor에서 `천명록 > 그림 다시 가져오기`를 실행해 바뀐 Art .meta(nPOTScale: 0)를 커밋했다. 찌그러짐 수정이 반영됐다.
- 검증: Unity Editor가 열려 있어 batchmode 컴파일은 하지 못했다. 크기 숫자만 바꿨다.
- 다음 할 일 (Claude): 그림마다 여백이 달라 같은 등급 안에서도 보이는 크기가 다를 수 있다. 필요하면 동물별 보정값을 JSON에 추가한다.
- 다음 할 일 (Codex): seasonal 4종, spirits/dokkaebi, enemies/bounty 그림을 만든다.
- 알려진 문제: 잘라낸 그림 일부 윤곽에 배경색이 남을 수 있다. `adults/` .meta는 아직 git에 올리지 않았다.
