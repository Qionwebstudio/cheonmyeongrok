# HANDOFF
- 날짜: 2026-12-18 / 도구: Claude
- 한 일: 명식판 버튼 '돌리기'(금전) → 명식 전체 새로 받음 + 무료 리롤 2회 → '소환'(명식 그대로) → 다시 '돌리기'(`DefenseRun.Spin`·`spun`). 돌리기 전에는 리롤·음양 전환 잠금. 돌리고 소환 없이 라운드 시작하면 돌린 것 사라짐.
- 한 일: 전투 중에는 배속 버튼만 남기고 명식판·업그레이드·임무·부적 버튼 숨김.
- 한 일: 명식 칸 연출(`Sanctuary.AnimatedTile`): 행 리롤 = 판 오른쪽 바깥→왼쪽, 기둥 리롤 = 판 아래 바깥→위(0.26초), 한 칸·전체 리롤·돌리기 = 양옆 사분원 호를 따라 휘어 들어오고 나가며 기울기(`TiltedFace`, `SwapRadius`·`SwapTilt`), 음양 = 세로축 뒤집기. Fill·Outline·Block·DrawTexture에 투명도 `Fade` 곱함.
- 한 일: 새끼 업적 칸은 정확히 새끼만(사족 뱀 3, 삼삼오오 양·원숭이 2씩).
- 다음 할 일: Unity에서 돌리기·소환 흐름과 세 연출 눈으로 확인(속도·거리 값 `SwipeTime`·`SwapTime`·`FlipTime`, Swap 거리 110).
- 다음 할 일: 성체 업적의 정수 보상을 뺄지(첫 왕을 늦출지) 사용자 답 기다림.
- 다음 할 일: Codex의 `Resources/Art/ui/myeongsik/` 부품·layout.json v2로 DrawBoard 다시 그리기.
- 알려진 문제: Unity 화면은 확인 못 함(컴파일만 통과). `.vscode/`·`.slnx`는 일부러 커밋 안 함.