# HANDOFF

- 날짜: 2026-11-29
- 작업한 도구: Claude
- 한 일
  - 전투 중 동물이 적을 향해 세로로도 움직인다(`DefenseRun.AimY`·`Drift`). 근거리는 적 줄로, 원거리는 절반만 다가간다. 구분선(가운데)의 적에게는 양·음 진영이 모두 가운데로 모인다. 적이 없거나 시야 밖이면 시작 자리(`Ally.hy`, 새 필드)로 돌아간다.
  - 능력치 창(보유·전투 중)에서 업그레이드(소울 단계별·정수 오행)로 오른 체력·공격을 금색 `[+n]`으로 표시한다(`DefenseRun.UpgradeGain`).
  - 그림 보관함 정리: 기준 그림을 `ArtConcepts/references/`로 옮기고, 작업별 `ArtConcepts/<날짜>_<작업명>/` + `INDEX.md` 기록 규칙을 AGENTS.md에 추가. 탐색기에서 `.meta` 숨김(`.vscode/settings.json`).
  - 이전 작업: 전장 위 정보줄·라운드 띠, 전투 통계 창, 동굴 테마(디자인 전환 버튼), 보스 등장 스파크, 소환 연출, 진영 세로 범위 축소(양 0.33–0.50, 음 0.58–0.75).
- 검증: Unity 내장 dotnet으로 컴파일했고 오류는 0개였다. Unity 화면은 확인하지 못했다.
- 다음 할 일 (Claude): 화면 확인 뒤 세로 이동 속도·모이는 간격 조정, 크기·배치 미세 조정, 가로 고정, 미사용 그림 정리.
- 다음 할 일 (Codex): 수정 동굴 고해상도 단독 배경(`Art/backgrounds/crystal-cave.png`, 전장 비율 약 1.16:1). 남은 그림: seasonal 4종, spirits/dokkaebi, enemies/bounty.
- 알려진 문제: 가운데로 모이면 동물이 겹칠 수 있다. Android 빌드 모듈 미설치.
