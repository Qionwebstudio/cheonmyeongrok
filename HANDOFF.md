# HANDOFF

- 날짜: 2026-11-29
- 작업한 도구: Codex · System.Drawing (기존 PNG의 크기·위치 조정과 좌우 반전만 수행)
- 한 일: preview 우측 위 자세인 2번과 금빛 궤적이 있는 4번을 오른쪽 공격 방향으로 좌우 반전했다.
- 최종본: CheonmyeongrokUnity/Assets/Resources/Art/motions/tiger-king-attack-2.png, tiger-king-attack-4.png
- 규격: 두 장 모두 512×512 투명 PNG. 기존 kings/tiger.png의 발 너비에 맞춰 각각 1.42배·1.31배 확대했다.
- 정렬: 양발 중앙 x=200, 발바닥 기준선 y=405(이미지 위에서 측정). 공통 Unity 피벗은 약 (0.390625, 0.208984), 기존 정지 스프라이트와 동일 PPU 사용.
- 정지 그림 참고: 오른쪽으로 반전한 원본의 발 중앙 약 x=205, 발바닥 y=320. 정지 그림·meta·코드는 수정하지 않았다.
- 보관: ArtConcepts/Motions/tiger-king-attack-2-before-alignment.png, tiger-king-attack-4-before-alignment.png
- 비교: ArtConcepts/Motions/tiger-king-attack-alignment-preview.png (정지·들어올림·내려치기, 청록색 발 기준선)
- 다음 할 일: Claude가 2번과 4번만 연결하고 같은 PPU와 발 기준 피벗을 적용한다. 1·3번은 미사용이다.
- 알려진 문제: 원본 자세별 신체 비율 차이는 남아 있다. Unity 화면은 확인하지 못했다. 화면에서 동일 사각형 크기로 강제 표시하면 크기 보정이 달라지므로 위 기준을 사용한다.