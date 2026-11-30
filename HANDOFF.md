# HANDOFF

- 날짜: 2026-12-01 (노트북 작업 마무리)
- 작업한 도구: Claude (중간에 Codex)
- 한 일(Codex): 몬스터 도감 12장에서 216마리 분리 → `Resources/Art/enemies/<동물id>-01~18.png`. 원본 도감 12장은 `ArtConcepts/2026-11-30_상대몬스터분리/원본도감/`으로 옮겨 보관.
- 한 일(Claude): 라운드 적을 십이지 무리로(한 라운드 한 동물 30마리, 12라운드마다 12동물 한 번씩, 그림 18종 고르게, 체력·초당 공격력·소울·성문 피해 합을 예전과 같게).
- 한 일(Claude): "대운" 추가(DefenseRun.cs `Fortune`·`OfferFortune`·`ChooseFortune`, Sanctuary.cs `DrawFortune`·`FortuneInput`). 10·20·30·40라운드 시작 때 '대운' 큰 글자 → 화면을 덮는 카드 3장 중 선택, 10종(AGENTS.md 참고). 저장 필드 fortunes·fortuneOffer·revived 추가.
- 한 일(Claude): 정규·현상금 보스를 십이지 무리 그림으로 크게(340, Enemy.art) 그리고 속도 0.04로 느리게. 전장 글씨 선명화. AGENTS.md에 "UI 문구"(개조식) 규칙.
- 되돌린 것: 명식판 새 스타일 시험, 명식판 Codex 그림(Art/ui/four-pillars/) 연결 — 둘 다 사용자가 마음에 안 들어 되돌림. 명식판 UI 방향은 미정.
- 다음 할 일: 데스크톱에서 `git pull` 후 Unity로 확인 — 30마리 무리 화면(겹침·크기·성능), 대운 화면(글자·카드·누르기), 거대 보스 모습. 대운 효과 밸런스.
- 알려진 문제: Unity 내장 컴파일러로 컴파일·시험 프로그램만 통과, 화면 미확인. 보스가 느려져 예전보다 잡기 쉬울 수 있음. 천을귀인은 성문 100을 넘길 수 있음. 무리 한 마리 공격력이 초반 1–2라 방어 스킬 반올림 영향이 큼.
