# HANDOFF

- 날짜: 2026-12-17
- 작업한 도구: Codex(전장 시안) → Claude(게임 연결)
- 한 일(Codex): `ArtConcepts/2026-12-17_오행평지음양성체5종/` 오행 평지 전장 5장(사용자가 좌측 진한 화풍 선택).
- 한 일(Claude): 그 배경 5장을 1600×900으로 줄여 `Resources/Art/backgrounds/field-wood·fire·earth·metal·water.png`에 넣고, 전장 배경을 라운드 동물 오행에 따라 바꾸게 함(`Sanctuary.FieldBackgrounds`, 없으면 crystal-cave). 홈 화면은 그대로 crystal-cave. 확인용 합본 `확인-게임용전장5종-1600x900-가운데선.png`(음양 경계 약 50%, 게임 구분선 51%).
- 한 일(Claude): Codex 명식판 조립 시안 커밋, 명식판 요소 분리 요청서 `ArtConcepts/2026-12-15_명식판조립시안/Codex요청-요소분리.md` 작성.
- 다음 할 일(Codex): 위 요청서대로 명식판 조각 PNG + `Resources/Art/ui/myeongsik/layout.json` 제작.
- 다음 할 일(Claude): 조각이 오면 `DrawBoard`를 layout.json 기준으로 다시 그리기(명식판이 지금보다 세로로 길어짐 → 전장 아래 여백 확인). Unity에서 오행 전장·시너지 창 확인.
- 알려진 문제: 전장 배경 연결은 Unity 동봉 컴파일러로 컴파일만 확인, 게임 화면은 못 봄. 전장 시안의 동물이 늪·돌 일부를 가림(시안 배치일 뿐 게임과 무관). 호랑이왕 공격 모션 재제작 필요. pixelfx 그림 상업 라이선스 확인 필요.
