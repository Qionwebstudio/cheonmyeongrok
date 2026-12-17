# HANDOFF

- 날짜: 2026-12-17
- 작업한 도구: Codex(내장 imagegen·System.Drawing)
- 한 일: 명식판 요소 분리 완료. 게임용 `CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik/`에 RGBA PNG 28장과 `layout.json` 추가. 게임 코드는 수정하지 않음.
- 파일: `board`, `pillar-label`, `pill-yang/yin`, `tile-{wood,fire,earth,metal,water}-{yang,yin}`, `tile-glow`, `badge-resonance/tier`, `button-wood`, `button-wood-square`, `label-myeongsik`, `summon`, `summon-off`, `tag-free`, `icon-{reroll,swap,column,star,taegeuk}` 각 `.png`.
- 좌표: board 1584×801, 원본에서 원점 (37,7). 칸 281×151 공용, glowPad 2. 아이콘만 128×128에서 표시 슬롯 크기로 축소. 오행 글자 바탕은 원본에 없어 생략.
- 확인: `ArtConcepts/2026-12-17_명식판분리/`에 원본·복원 중간본·전체조각·조각재조립·원본50%겹침·검사 기록 보관. 34개 배치의 외곽 범위 차이 최대 3px, PNG 형식·위치표 크기 일치.
- 다음 할 일(Claude): `layout.json`으로 DrawBoard 연결, 글자·동물·아이콘 얹기, 전장 아래 여백·터치 크기 확인. 상세는 작업 폴더 `작업기록.md`.
- 알려진 문제: 원본에 가려진 내부 질감은 복원본. 외곽 범위 검사는 곡선 전체의 픽셀 동일성 검사가 아님. Unity 화면·컴파일 확인 안 함.
- 알려진 문제(기존): 호랑이왕 공격 모션 재제작, pixelfx 상업 라이선스 확인 필요.
