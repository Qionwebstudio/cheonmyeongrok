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
- `references/외부게임참고/` · 사용자 첨부(채팅) · 다른 게임 화면 참고 그림(빌드·출시 그림에 쓰지 않음). 히랜디 조합표 창(결과=베이스+재료)·유닛 선택 시 정보창 아래 조합 줄 → 8자 디펜스 조합식 줄 UI의 참고 · 최종본 없음
- `2026-12-14_rok동물신수교체/` · rok 프로젝트(바탕화면 rok\rok\rok)에서 가져옴(손대지 않음) · 십이지 새끼·성체·왕·영수 48장(512 캔버스, 단계별 크기가 그림 안에 들어 있음)과 신수 5장(440 캔버스, yellow_dragon → earth-dragon)을 크기 그대로 교체. `이전그림/`에 예전 게임 그림 53장 보관, 확인용 전장 크기 그림 3장(처음·조정후: 전체 0.72, 신수 높이 275로 크게) · 최종본 `Resources/Art/cubs·adults·kings·spirits/<동물>.png`, `Resources/Art/divine/*.png`
- `2026-12-15_명식판내용음양/` · Codex(imagegen) · 사용자 선택 수첩형·비취 두루마리형 원본과 명식 내용·음양 명도 비교 시안 2장(甲寅↔乙卯, 丙午↔丁巳) · 게임 적용 없음
- `2026-12-15_명식판내용음양/시안-두루마리명식판-기존색상과가로음양버튼.png` · Codex(imagegen) · 선택된 두루마리형에 현재 코드 오행색·음양 명암 참고, 기둥명 위·작은 가로 음양 버튼 아래로 변경 · 게임 적용 없음
- `2026-12-15_명식판중성색5종/` · Codex(imagegen) · 두루마리 외장 중성색 시안 5종: 01 아이보리, 02 양피지 베이지, 03 월넛 갈색, 04 청회색, 05 회백색. 오행 칸·음양 명암·배치 유지 요청 · 게임 적용 없음
- `2026-12-15_명식판오행표기/` · Codex(imagegen) · 선택된 양피지 베이지 명식판의 타일 귀퉁이 색장식 제거, 한글 오행명을 작은 우상단 木火土金水로 변경. 전체 명식판 시안과 오행 5종×양음 비교표 · 게임 적용 없음
- `2026-12-15_명식판조립시안/` · Codex(imagegen) · 사용자 게임 화면 배치 참고: 공명·×2 성체 배지, 기둥/행/전체 리롤, 판 외부 소환·무료횟수. 조립 초안과 요소 간격 정리본(1920×819 RGBA 투명) · 아직 분리·게임 적용 없음 · 참고-명식판-칸위치·글씨체기준(사용자첨부-2026-12-26).png = 칸 위치·글씨체 기준 사진
- `2026-12-17_기본전장3종/` · Codex(imagegen) · 양피지 명식판에 맞춘 기본 전장 시안 3종(십이지 산문 앞뜰·운명의 옛길·명식의 수련뜰), 프롬프트·오행 및 십이지 전용 맵 확장 계획 · 게임 적용 없음
- `2026-12-17_음양전장4종/` · Codex(imagegen) · 이전 3종 유사성 피드백 반영: 해그늘 협곡·명식 속 세계·일월 관측대·이승저승 돌다리. 상양·하음과 방어 이유를 함께 설계한 PNG 4장·프롬프트·적용 전 과제 · 게임 적용 없음
- `2026-12-17_오행전장5종/` · Codex(imagegen) · 오른쪽 진입로 개방·왼쪽 구조물 제거·상양하음 유지한 목화토금수 주변 환경 전장 PNG 5장과 제작기록·프롬프트 · 게임 적용 없음
- `2026-12-17_오행전장속성강화5종/` · Codex(imagegen) · 흙바닥 유사성 피드백 반영: 목질·용암판·퇴적층·금은 결정면·얕은 수면으로 바닥과 주변 속성 강화 PNG 5장·프롬프트 · 게임 적용 없음
- `2026-12-17_오행전장음양정돈5종/` · Codex(imagegen 편집) · 바닥 무늬·반사 감소, 풀 정글·거석 고원·금빛 강화, 화·수 배경 유지, 상양하음 명암 강화 PNG 5장·제작기록 · 게임 적용 없음
- `2026-12-17_오행전장곡선윤기5종/` · Codex(imagegen 편집) · 직선 경계 완화, 목 늪정글·금 반짝임·수 윤슬 및 바닥 소규모 포인트 반영 PNG 5장·프롬프트 · 게임 적용 없음
- `2026-12-17_오행전장지형수정4종/` · Codex(imagegen 편집) · 목 늪지풀밭·화 불씨분기공·토 고인돌평원·금 황금능선 PNG와 프롬프트 · 게임 적용 없음
- `2026-12-17_오행전장지형수정4종/` · Codex 내장 imagegen · 목·토 화풍맞춤 PNG와 원본·겹침 비교, 화·금 수정 시안 · 게임 적용 없음
- `2026-12-17_글꼴교체/` · Claude · 글꼴 후보 5종 비교, 합본 글꼴(고운바탕 Bold + Noto) 한자·기호 확인 그림 · 최종본 `CheonmyeongrokUnity/Assets/Resources/Cheonmyeongrok.otf`
- `ArtConcepts/2026-12-17_오행성체화풍비교/` · Codex(imagegen 및 PNG 합성) · 성체 12마리 동일 배치의 좌진하게 우부드럽게 2열5행 비교 한 장, 배경·프롬프트 보관 · 게임 미적용
- `ArtConcepts/2026-12-17_오행평지음양성체5종/` · Codex 내장 imagegen·PNG 합성 · 진한 화풍 유지, 평지 정돈·음양 명암 강화·성체 12종 좌측 배치 5장과 배경 원본, Claude 확인용 합본(`확인-게임용전장5종-1600x900-가운데선.png`) · 최종본 `Resources/Art/backgrounds/field-wood·fire·earth·metal·water.png`(배경 원본을 1600×900으로, 라운드 동물 오행별 전장)
- `ArtConcepts/2026-12-17_명식판분리/` · Codex 내장 imagegen·System.Drawing · 명식판 투명 조각 28장, 위치표·재조립·원본겹침·외곽좌표 검사 · 최종본 `CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik/`
- `ArtConcepts/2026-12-17_명식판동물아이콘과음양대비/` · Codex 내장 imagegen·System.Drawing · 명식판 시안 화풍의 동물 12종(그림 면적·발끝 통일), 오행10칸·알약2종 음양 대비 강화, 합본·흑백비교·검사 · 최종본 `Resources/Art/ui/myeongsik/animal-*.png`, `tile-*.png`, `pill-*.png`, `layout.json`

- `2026-12-21_명식칸색상조정/` · Codex imagegen·System.Drawing · 명식칸 첫 색상 조정, 원본·시안·10종 확인본 보관 · 최종본 `CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik/tile-*.png`

- `2026-12-21_명식칸색상재조정/` · Codex imagegen·System.Drawing · 금색 복원, 음 오행 대비 강화, 수 양 파란색 조정. 이전안·시안·확인 합본 보관 · 최종본 `CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik/tile-*.png`

- `2026-12-21_명식칸음양대비/` · Codex imagegen·System.Drawing · 오행별 같은 색상 계열에서 음양 밝기 대비 강화, 양 목·화·금 색 보정. 이전안·시안·10종 확인본 보관 · 최종본 `CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik/tile-*.png`

- `2026-12-21_이전명식칸색복원/` · Codex imagegen·System.Drawing · 이전 `four-pillars/명식칸-목화토금수.png` 다섯 배경색을 현재 칸에 복원, 음은 같은 색의 어두운 버전. 이전안·시안·10종 확인본 보관 · 최종본 `CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik/tile-*.png`

- `2026-12-21_교체직전명식판색복원/` · Codex imagegen·System.Drawing · 새 두루마리 디자인으로 교체하기 직전 `Sanctuary.BoardTile`의 `TileTones`·음양 계산 색을 현재 칸 10종에 적용. 이전안·시안·확인 합본 보관 · 최종본 `CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik/tile-*.png`

- `2026-12-21_명식칸채도상향/` · Codex imagegen·System.Drawing · 교체 직전 코드 색상 기준 명식칸 오행×음양 10종 내부 배경 채도 35% 상향. 원본·시안·확인 합본 보관 · 최종본 `CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik/tile-*.png`

- `2026-12-21_명식칸채도10명도25/` · Codex imagegen·System.Drawing · 교체 직전 코드 색상 기준에서 명식칸 오행×음양 10종 내부 배경 HSV 채도 +10%·명도 +25%. 이전안·시안·확인 합본 보관 · 최종본 `CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik/tile-*.png`

- `2026-12-22_명식칸색상소폭조정/` · Codex imagegen·System.Drawing · 현재 명식칸 오행×음양 10종 내부 배경 HSV 채도·명도 각 +5%. 원본·시안·확인 합본 보관 · 최종본 `CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik/tile-*.png`

- `2026-12-22_명식판6시안/` · Codex imagegen·System.Drawing · 한지·옻칠·청자·성좌·석판·비단 6종 전장+명식판 시안, 명식판·버튼·동물 좌표 고정, 바탕 원본·10색 비교·합성 스크립트 보관 · 게임 미적용
- `2026-12-22_명식판장식6시안/` · Codex imagegen · 현재 두루마리 기준 장식·입체 프레임 포함 6종 재디자인과 비교표 · 게임 미적용
- `2026-12-22_절제두루마리6시안/` · Codex imagegen · 선택한 금장 두루마리의 절제된 변형 6종, 전장 포함 원본과 명식판 확대 비교 · 게임 미적용
- `2026-12-22_슈퍼판타지명식판5시안/` · Codex imagegen · 기존 칸 색상 유지, 토만 구릿빛 갈색으로 금과 구분. 숲 유물·마법 공방·수정 성소·보물상자·마도서 5종 전장 원본과 확대 비교 · 게임 미적용
- `2026-12-22_천명석명식판5시안/` · Codex imagegen · 청록 석판 기반 음양·오행·천문·옥인·나침판 5종, 토 칸 중성 회색. 전장 원본과 확대 비교 · 게임 미적용
- `2026-12-22_명식판다양화5시안/` · Codex imagegen · 에메랄드 제외 색상·재질 5종, 선택 전 시안 보관 · 게임 미적용
- `2026-12-23_선택명식판확대/` · Codex imagegen · 사용자가 선택한 금장 두루마리 확대, 회색 토·음양 버튼·행열 리롤 테두리 정리. 선택 원본·첫확대·수정본 보관 · 게임 미적용
- `2026-12-23_선택명식판확대/` 추가 · Codex imagegen · 태극 두 점 수평 정렬과 선명도 개선, 기둥 리롤 가로 폭 축소 · 게임 미적용
- `2026-12-23_선택명식판확대/` 추가 · Codex imagegen · 태극기 중앙 태극 형태로 네 문양 곡선 정리, 내부 점 제거, 검정·크림색 유지 · 게임 미적용
- `2026-12-23_선택명식판확대/` 추가 · Codex imagegen · 사용자 정정에 따라 태극 곡선 안 반대색 점 2개씩 복원 · 게임 미적용
- `2026-12-23_선택명식판확대/` 추가 · Codex imagegen·System.Drawing · 태극 반원 중심과 점 중심 일치, 두 점 y=218로 정밀 합성. 확대 검토와 좌표 기록 보관 · 게임 미적용

- `2026-12-26_선택명식칸게임적용/` · Codex · 선택 원본·이전 배치·기존 검증 자료 보관, 명식 칸·알약·배지 연결 · 최종본 `CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik-reference/`
- `2026-12-26_동화책종이테두리/` · Claude · 전장 둘레 책 종이(손 종이 질감·찢긴 끝·출렁이는 먹선) 코드 텍스처를 파이썬으로 재현한 확인용 미리보기(전장 자리는 초록) · 게임은 코드로 그림(`Sanctuary.PaperSheet`)
