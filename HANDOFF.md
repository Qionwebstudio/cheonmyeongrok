# HANDOFF

- 날짜: 2026-11-28
- 작업한 도구: Claude
- 작업한 도구: Codex
- 한 일: 사용자가 프로젝트 루트에 넣은 `십이지 왕 시트, 호랑이·토끼·용 리디자인 (1).png`를 원본으로 12칸을 분리하고 카드 배경을 투명하게 제거했다. 캐릭터의 원본 RGB 픽셀은 다시 그리지 않았다.
  - `CheonmyeongrokUnity/Assets/Resources/Art/kings/rat.png`, `ox.png`, `tiger.png`, `rabbit.png`
  - `CheonmyeongrokUnity/Assets/Resources/Art/kings/dragon.png`, `snake.png`, `horse.png`, `goat.png`
  - `CheonmyeongrokUnity/Assets/Resources/Art/kings/monkey.png`, `rooster.png`, `dog.png`, `pig.png`
- 검증: 12장 모두 PNG이며 모서리 알파가 0이다. 어두운 배경에 올려 분리 상태를 확인했다.
- 다음 할 일 (Claude): 왕 등급에 새 `Art/kings/<동물>` PNG를 연결한다. 기존 합본과 왕관 오버레이는 사용하지 않는다.
- 다음 할 일 (Codex): 기존 요청의 seasonal/deer, swallow, squirrel, fox.png, spirits/dokkaebi.png, enemies/bounty.png를 만든다.
- 알려진 문제: 원본의 안티앨리어싱 때문에 일부 윤곽에 밝은 배경색 테두리가 남을 수 있다. Unity Editor에서 화면은 확인하지 못했다.
