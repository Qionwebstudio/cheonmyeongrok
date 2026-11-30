# HANDOFF

- 날짜: 2026-11-30
- 작업한 도구: Codex → Claude
- 한 일(Claude): 명식판을 Codex 그림 13종으로 다시 만든 작업(1d703a9)을 사용자 결정으로 되돌림. 명식판은 예전 코드 그리기 상태. Art/ui/four-pillars/ 그림은 남아 있으나 쓰지 않음.
- 한 일: 루트의 동물 도감 12장에서 각 18마리, 총 216마리를 투명 배경 PNG로 분리. 종별 투명 시트와 개별본은 `ArtConcepts/2026-11-30_상대몬스터분리/<동물id>/`에 보관.
- 한 일: 게임용 최종본 `CheonmyeongrokUnity/Assets/Resources/Art/enemies/<동물id>-01~18.png` 216개 추가. 동물id는 rabbit, rat, pig, monkey, ox, tiger, dragon, snake, horse, goat, dog, rooster.
- 다음 할 일: Claude가 상대 몬스터 선택·배치 규칙과 각 PNG의 코드 연결을 담당. 원본 순서는 각 도감의 왼쪽 위부터 행 우선으로 01~18.
- 알려진 문제: Unity Editor에서 실제 화면과 컴파일은 확인하지 못함. AI 배경 제거 과정에서 일부 가장자리의 원본 선이 달라질 수 있음.
