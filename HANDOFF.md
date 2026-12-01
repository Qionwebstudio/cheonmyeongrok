# HANDOFF

- 날짜: 2026-12-01
- 작업한 도구: Claude (앞서 Codex)
- 한 일(Claude): 기획 회의(2026-12-01) 확정 반영. 소환 = 공명한 기둥만, 같은 동물 공명 수 1/2/3/4 → 새끼/성체/왕/영수(`ResonanceCounts`). 명식 삼합·방합 소환·하이라이트 제거, 명식판 지지 칸에 "×2 성체" 등급 표시.
- 한 일(Claude): 신수 = 필드 조합(대장 왕 + 성체 2). 신수는 단계 없음(내부 tier 2·Lv9 고정, 공격 14.75·체력 8.5), 제물 불가, 업그레이드 한 칸(첫 비용 40). 예전 저장 신수·업그레이드 Migrate.
- 한 일(Claude, 최근): 조합 UI를 조합식 줄로 통일(`DefenseRun.Recipes`·`Gather`·`CanMake`·`Make`, Sanctuary `RecipeRow`·`RecipeSlot`). `[결과] = [★베이스] + [재료]…`, 모은 칸 밝게·없는 칸 어둡게. 베이스 조건(종·등급, 예: 뱀 왕)을 채운 동물을 누를 때만 정보창 아래 자동 표시(사용자 규칙), 다 모이면 금테 숨쉬기·빛 띠·'合' 딱지 이펙트 후 줄 눌러 조합. 왼쪽 위 조합표는 탭(삼합/방합) + 같은 줄(그 자리에서 조합 가능). 토 도깨비 조합식은 사용자 결정으로 지움(예전 저장의 도깨비는 남음).
- 한 일(Claude, 최근): 쥐왕 스킬 "얼음 가시". 쥐 왕 이상이 4번째 공격마다 대상 앞 땅에 가시 → 같은 줄 대상~+0.14 적 모두 공격력×1.5 피해·감속 60% 2초(DefenseData 쥐 skill.spikes 등, `DefenseRun.Cast`·`Bursts`). 연출은 사용자 제공 pixelfx 시트 `Resources/Art/effects/ice-spikes.png`(91칸 30fps, Sanctuary `DrawSkillFx`). 원본·json은 `ArtConcepts/2026-12-01_쥐왕얼음가시/`.
- 한 일(Claude, 최근): 수련 — 적 처치 때 피해 비율로 수련치 분배(일반 1·보스 25, 5 = 경험치 1), 정보창에 수련 표시(`Train`·`Credit`).
- 한 일(Claude, 최근): 단련 — 제물 먹을 때마다 체력·공격 +5% 영구(`fodderBonus`·`Beast.bonus`, StatsOf·FeedPreview 반영). 성체 정체기 완화.
- 한 일(Claude, 최근): 현상금 보스 중복 도전 — 준비된 보스 여럿 선택 가능, 라운드 적을 다 잡으면 한꺼번에 출현, 보상·성문 피해는 보스별(`challenges`·`bountyBosses`·`bountyKills`·`Enemy.boss`, 예전 저장 Migrate).
- 한 일(Claude, 최근): 제물 강화(사용자 요청) — 제물 XP 성체 2→3·왕 8→12(새끼 1 유지), 단계 안 레벨당 능력치 +4%→+6%(DefenseData `fodderXp`·`basicGrowth.perLevel`).
- 한 일(Claude): AGENTS.md(확정·테스트값·미결정·폐기한 안·목표·밸런스 참고치), docs/RULES.md를 코드와 맞춤.
- 한 일(Claude, 최근): Codex 쥐 4단계 그림(`ArtConcepts/references/rat/`)을 게임 그림으로 교체 — 여백 자르고 긴 변 400px로 `Resources/Art/cubs·adults·kings·spirits/rat.png` 덮어씀. 예전 그림은 `ArtConcepts/2026-12-01_쥐그림교체/이전/`. 그림은 왼쪽을 보고 게임이 오른쪽으로 뒤집어 그린다.
- 다음 할 일: Unity 화면 확인(명식판 "×2 성체" 표시, 조합식 줄·이펙트·조합표 탭, 업그레이드 신수 칸). 미결정 항목(빈손 보완, 경험치 재조정 등) 결정. 현상금 보스 체력·영수 목표를 새 소환 규칙에 맞게 다시 계산.
- 알려진 문제: pixelfx 그림의 상업 출시 라이선스 확인 필요. Unity 배치 모드 컴파일 통과·시험 프로그램(소환·조합·Migrate·얼음 가시)만 확인, 화면 미확인. 현상금 보스 체력과 영수 목표는 예전 소환 규칙 기준. 작업 트리에 `ArtConcepts/2026-11-30_상대몬스터분리/` 파일 삭제가 커밋 안 된 채 남아 있음(누가 지웠는지 확인 필요, 이번 커밋에서 제외).
