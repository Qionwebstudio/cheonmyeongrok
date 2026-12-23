# HANDOFF
- 날짜: 2026-12-23 / 작업한 도구: Codex
- 한 일: 확정 금장 명식판을 글자 없는 투명 PNG 17개(판1·오행칸5·음양버튼2·리롤버튼3·리롤아이콘3·태극1·공명1·소환1)로 분리. 태극은 승인한 정밀 도형 그대로. 기존 동물 재사용.
- 게임용 파일: CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik-gold/ (layout.json·README 포함). 기존 myeongsik 그림 미교체.
- 보관: ArtConcepts/2026-12-23_명식판부품분리/에 복원 원본·부품 확인·재조립 검토·17종 ZIP. 분리 도구 tools/art/GoldBoardParts.cs.
- 검증: 17 PNG RGBA, 배경 투명 확인, 텍스트/동물 제거와 재조립 배치 육안 확인. 캔버스 1670×942, 일반 부품 사방 여백 6px.
- 다음 할 일: 새 layout 좌표로 DrawBoard 연결, 한자/한글/동물을 코드로 표시. 오행 5색을 현행 10개 음양 파일 선택과 연결 필요.
- 알려진 문제: 가려진 배경은 생성 복원이므로 질감에 미세 차이. 아직 게임 미연결·Unity 화면 미확인. .meta는 생성하지 않음.
