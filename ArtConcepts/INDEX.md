# 그림 보관함 목록

새 작업 폴더를 만들면 맨 아래에 한 줄씩 적는다. 형식: `폴더` · 만든 도구 · 내용 · 게임에 넣은 최종본 경로(있으면)

- `references/` · 사용자 제공 · 화풍·캐릭터 기준 그림(새끼·성체·왕 각 12마리 합본)
- `Battle/` · Codex · 전투 배경·전투 화면·새 세계 시안 합본
- `Motions/` · Codex · 호랑이왕 몽둥이 공격 모션 시안·정렬 전 원본 · 최종본 `Resources/Art/motions/tiger-king-attack-2.png`, `-4.png`
- `2026-11-29_십이지속성디자인/` · Codex · 십이지 속성 디자인 4×3 합본(검토용)
- `2026-11-29_명식판시안/` · Codex · 명식판 단독 디자인 시안 12종 3×4 합본, 오행 색·조작 버튼 포함 시안 12종 합본, 실제 화면 배치 반영 12종 합본. 사용자 선택: 05번(`four-pillars-selected-05.png`, 아이보리·금테·초록 보석·금빛 보석형 소환 버튼)
- `references/영수12마리/*-spirit.png`, `references/영수12마리.png`(합본) · Codex · 십이지 영수 12종 원본 · 최종본 `Resources/Art/spirits/<동물id>.png`
- `2026-11-30_상대몬스터분리/` · Codex · 12종 동물 도감 원본 12장(`원본도감/`)과 몬스터 216마리 투명 배경 시트·개별 PNG, 동물별 폴더 · 최종본 `Resources/Art/enemies/<동물id>-01~18.png`
- `2026-12-01_상대몬스터재분리/` · Claude(코드로 자르기, 새로 그리지 않음) · 11-30 투명 합본에서 동물 덩어리를 찾아 216마리 다시 분리(예전 칸 자르기는 이웃 발이 섞이고 얼굴이 잘림). 합본마다 같은 캔버스·발끝 맞춤, `확인용-전체216.png` · 최종본 `Resources/Art/enemies/<동물id>-01~18.png`
- `2026-12-01_쥐왕얼음가시/` · 사용자 제공(pixelfx.io) + Codex 시안 · 쥐왕 얼음 가시 스킬 연출. pixelfx 원본 ice-spikes.png(1848×1456, 91칸)·json, Codex 시안들, 채택본 ice-spikes-84-frames-v2.png(1848×1344, 7열·264×112·84칸, 단 줄 간격이 약 103px로 어긋나 있어 Claude가 112px 칸·바닥 y=100·시작 x=21로 다시 맞춘 ice-spikes-84-frames-v2-칸맞춤.png와 도구 칸맞춤도구-Sheet.cs) · 최종본 `Resources/Art/effects/ice-spikes-v2.png`(지금 사용), 예전 `ice-spikes.png`(되돌리기용)
- `2026-12-01_쥐그림교체/` · Claude(자르기·크기 조정만) · `references/rat/`의 Codex 쥐 4단계 그림을 게임용으로 교체, `이전/`에 예전 게임 그림 4장 보관 · 최종본 `Resources/Art/cubs·adults·kings·spirits/rat.png`(긴 변 400, 왼쪽 보기 → 게임이 오른쪽으로 뒤집음). 확인용 미리보기 2장(원본 방향·게임 화면 방향)도 함께 보관
- `references/외부게임참고/` · 사용자 첨부(채팅) · 다른 게임 화면 참고 그림(빌드·출시 그림에 쓰지 않음). 히랜디 조합표 창(결과=베이스+재료)·유닛 선택 시 정보창 아래 조합 줄 → 천명록 조합식 줄 UI의 참고 · 최종본 없음
- `2026-12-14_rok동물신수교체/` · rok 프로젝트(바탕화면 rok\rok\rok)에서 가져옴(손대지 않음) · 십이지 새끼·성체·왕·영수 48장(512 캔버스, 단계별 크기가 그림 안에 들어 있음)과 신수 5장(440 캔버스, yellow_dragon → earth-dragon)을 크기 그대로 교체. `이전그림/`에 예전 게임 그림 53장 보관, 확인용 전장 크기 그림 3장(처음·조정후: 전체 0.72, 신수 높이 275로 크게) · 최종본 `Resources/Art/cubs·adults·kings·spirits/<동물>.png`, `Resources/Art/divine/*.png`
