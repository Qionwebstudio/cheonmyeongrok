# HANDOFF

- 날짜: 2026-12-14
- 작업한 도구: Claude
- 한 일: rok 프로젝트(바탕화면 `rok\rok\rok`)의 십이지 그림 48장(새끼·성체·왕·영수)과 신수 5장을 `Resources/Art/cubs·adults·kings·spirits·divine/`에 크기 그대로 복사했다. 예전 그림은 `ArtConcepts/2026-12-14_rok동물신수교체/이전그림/`에 보관. 적 그림 4장은 rok과 같은 파일이라 바꾸지 않았다.
- 한 일(코드): `Sanctuary`가 캔버스 그림을 rok 배율 그대로 그린다(동물 0.54 × 단계 1/0.83/0.79/0.81, 화면 환산 `RokToScreen` 0.72로 전체를 조금 줄임). 신수 캔버스 높이를 183으로 올려 평균 키가 왕과 영수 사이가 되게 했다(rok은 140). 아이콘·조합 칸은 그림이 있는 부분만 잘라(`Crop`) 맞추고, 신수도 오른쪽을 보게 뒤집는다. 호랑이왕 공격 모션은 예전 그림용이라 뺐다.
- 한 일(적): 십이지 무리 속도 ×0.2, 전장 위~아래 어디서나 등장(나온 높이로 양·음 진영 결정, enemySpread 1 = 전장 전체)·속도·크기를 마리마다 다르게, 1~4마리 무리 등장, 가끔 뒤처지는 한 마리(`DefenseData.json`의 enemySpeed·Spread·Pace·Size·Group·Straggler). 적 저장에 dy·pace·scale 추가(예전 저장은 0 → 가운데·배율 1). 배속 최대 5배(버튼 1→5), 저장은 실제 시간 약 1초마다. 모든 캐릭터 크기 80%(Sanctuary `CharacterScale`).
- 다음 할 일: Unity에서 전장 크기·아이콘·윤곽 테두리 확인, 적 무리 등장 느낌 확인. 크기 조정은 `RokToScreen`·`RokStageScale`·`RokGuardianHeight` 값으로.
- 알려진 문제: Unity 화면·컴파일 미확인. 호랑이왕 모션 시트를 새 그림에 맞춰 다시 만들어야 한다. pixelfx 그림 상업 라이선스 확인 필요.
