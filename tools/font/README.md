# 게임 글꼴

`CheonmyeongrokUnity/Assets/Resources/Cheonmyeongrok.otf` = **Palja Defense** 합본 글꼴(속은 TrueType, 파일 이름과 .meta는 예전 그대로 유지), 글꼴 안 이름은 2026-12-21부터 **Palja Defense Round**(예전 합본과 이름이 같으면 Unity가 예전 글꼴 캐시를 써서 글자가 뒤바뀜)이다. 2026-12-17 Claude가 만들고, 2026-12-21 사용자 결정으로 둥근 글꼴(주아)로 바꿨다(쿠키런 폰트는 게임 사용이 금지된 라이선스라 쓰지 않음).

- 한글·라틴: 주아(Jua, 한글 2,367자·라틴). 주아에 없는 한글(나머지 8,805자)은 Noto Sans KR Bold
- 한자(KS X 1001 4,888자 + 게임에 쓰인 한자)·전각 기호: Noto Sans KR Bold
- 그 밖 기호(☠ ✦ ✔ ⚡ ⚠ / ⚔ / ↺ ↻): Noto Sans Symbols 2 / Noto Sans Symbols(굵기 700) / Noto Sans Math
- 모두 SIL Open Font License 1.1이라 상업 출시에 쓸 수 있다. 원문은 `licenses/`. 출시할 때 앱의 크레딧·오픈소스 고지에 이 라이선스를 넣는다. 고친 글꼴이라 원래 이름 대신 새 이름(Palja Defense)을 붙였다.

## 다시 만들기
새 글자(특히 KS X 1001 밖 한자)를 쓰면 다시 만든다. 스크립트가 게임 코드·데이터에 쓰인 글자를 스스로 찾아 넣는다.

```
pip install fonttools
python tools/font/build_font.py <원본 폴더> CheonmyeongrokUnity/Assets/Resources/Cheonmyeongrok.otf
```

원본 폴더에 받을 파일:
- https://github.com/google/fonts/raw/main/ofl/jua/Jua-Regular.ttf
- https://github.com/notofonts/noto-cjk/raw/main/Sans/SubsetOTF/KR/NotoSansKR-Bold.otf
- https://github.com/google/fonts/raw/main/ofl/notosanssymbols2/NotoSansSymbols2-Regular.ttf
- https://github.com/google/fonts/raw/main/ofl/notosanssymbols/NotoSansSymbols%5Bwght%5D.ttf → `NotoSansSymbols.ttf`로 저장
- https://github.com/google/fonts/raw/main/ofl/notosansmath/NotoSansMath-Regular.ttf
