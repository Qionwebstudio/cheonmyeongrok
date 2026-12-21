# 게임 글꼴 만들기: 주아(Jua, 둥근 글꼴, 한글 2,367자) + Noto Sans KR Bold(나머지 한글·한자 KS X 1001 4,888자·기호)
# + Noto Sans Symbols 2 / Noto Sans Symbols / Noto Sans Math(나머지 기호)를 한 TTF로 합친다. 모두 SIL OFL 1.1.
# 사용: python build_font.py <원본 글꼴 폴더> <출력 파일>
#   원본 폴더에 Jua-Regular.ttf, NotoSansKR-Bold.otf, NotoSansSymbols2-Regular.ttf,
#   NotoSansSymbols[wght].ttf(→ NotoSansSymbols.ttf로 저장), NotoSansMath-Regular.ttf를 둔다(받는 곳은 README).
# 필요: pip install fonttools
import sys, os
from fontTools.ttLib import TTFont
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.cu2quPen import Cu2QuPen
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools import subset

src, out = sys.argv[1], sys.argv[2]
base = TTFont(os.path.join(src, 'Jua-Regular.ttf'))
donors = [
    (TTFont(os.path.join(src, 'NotoSansKR-Bold.otf')), None),
    (TTFont(os.path.join(src, 'NotoSansSymbols2-Regular.ttf')), None),
    (TTFont(os.path.join(src, 'NotoSansSymbols.ttf')), {'wght': 700}),
    (TTFont(os.path.join(src, 'NotoSansMath-Regular.ttf')), None),
]

# 넣을 글자: 한글 11,172자 전체(주아에 없는 글자는 Noto Sans KR) + 한자(KS X 1001, EUC-KR로 쓸 수 있는 한자) + 기호 구역들
wanted = set(range(0xAC00, 0xD7A4))
for cp in range(0x4E00, 0xA000):
    try:
        chr(cp).encode('euc-kr'); wanted.add(cp)
    except UnicodeEncodeError:
        pass
for a, b in [(0x2000, 0x206F), (0x2190, 0x21FF), (0x2200, 0x22FF), (0x2460, 0x24FF), (0x2500, 0x257F),
             (0x25A0, 0x25FF), (0x2600, 0x26FF), (0x2700, 0x27BF), (0x3000, 0x303F), (0xFF01, 0xFF5E)]:
    wanted.update(range(a, b + 1))
# 게임 코드·데이터에 실제로 쓰인 글자는 위 범위 밖이어도 넣는다(예: 魁罡의 罡).
import glob
game = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'CheonmyeongrokUnity', 'Assets')
for path in glob.glob(os.path.join(game, 'Scripts', '*.cs')) + glob.glob(os.path.join(game, 'Resources', '*.json')):
    wanted.update(ord(c) for c in open(path, encoding='utf-8-sig').read() if ord(c) > 127)

bcmap = base.getBestCmap()
order = list(base.getGlyphOrder())
glyf, hmtx = base['glyf'], base['hmtx']
added = {}
for cp in sorted(wanted):
    if cp in bcmap:
        continue
    for font, loc in donors:
        cm = font.getBestCmap()
        if cp not in cm:
            continue
        gs = font.getGlyphSet(location=loc) if loc else font.getGlyphSet()
        name = cm[cp]
        pen = TTGlyphPen(None)
        rec = DecomposingRecordingPen(gs)   # 합성 글리프(부품)는 풀어서 윤곽으로 옮긴다
        gs[name].draw(rec)
        # CFF(3차 곡선)는 2차 곡선으로 바꾸고 방향을 뒤집는다. TrueType 원본은 그대로 옮긴다.
        rec.replay(Cu2QuPen(pen, max_err=1.0, reverse_direction=True) if 'CFF ' in font else pen)
        new = 'uni%04X' % cp if cp <= 0xFFFF else 'u%05X' % cp
        glyf[new] = pen.glyph()
        hmtx[new] = (gs[name].width, 0)
        order.append(new)
        added[cp] = new
        break

base.setGlyphOrder(order); glyf.glyphOrder = order
for t in base['cmap'].tables:
    if t.isUnicode():
        for cp, g in added.items():
            if cp <= 0xFFFF or t.format in (12, 13):
                t.cmap[cp] = g
for tag in ('vhea', 'vmtx', 'DSIG'):
    if tag in base:
        del base[tag]
for g in added.values():
    glyf[g].recalcBounds(glyf)
base['maxp'].numGlyphs = len(order)
base['post'].formatType = 2.0
base['post'].extraNames = []
base['post'].mapping = {}

# 이름: OFL은 고친 글꼴에 원래 이름을 쓰지 말라고 권하므로 새 이름을 붙인다.
family = 'Palja Defense Round'   # 2026-12-21: 예전 합본(고운바탕)과 이름이 같으면 Unity가 예전 글꼴 캐시를 써서 글자가 뒤바뀜
name = base['name']
for rec in list(name.names):
    if rec.nameID in (1, 3, 4, 6, 16, 17):
        name.removeNames(nameID=rec.nameID)
name.setName(family, 1, 3, 1, 0x409); name.setName('Regular', 2, 3, 1, 0x409)
name.setName(family + ' Regular', 4, 3, 1, 0x409); name.setName('PaljaDefenseRound-Regular', 6, 3, 1, 0x409)
name.setName(family + ';2026-12-21', 3, 3, 1, 0x409)
name.setName('Copyright 2018 The Jua Project Authors. '
             'Copyright 2014-2021 Adobe (http://www.adobe.com/), with Reserved Font Name \'Source\'. '
             'Copyright 2022 The Noto Project Authors (https://github.com/notofonts).', 0, 3, 1, 0x409)
name.setName('Jua + Noto Sans KR Bold + Noto Sans Symbols 2 / Symbols / Math 합본, 8자 디펜스용', 10, 3, 1, 0x409)
base.save(out + '.tmp')

# 힌팅을 빼서 용량을 줄인다(IMGUI는 힌팅 없이 그려도 된다).
opts = subset.Options(); opts.hinting = False; opts.glyph_names = False; opts.name_IDs = ['*']
opts.name_languages = ['*']; opts.layout_features = ['*']; opts.notdef_outline = True
f = TTFont(out + '.tmp')
s = subset.Subsetter(opts); s.populate(unicodes=f.getBestCmap().keys()); s.subset(f)
f.save(out)
os.remove(out + '.tmp')
print('추가한 글자', len(added), '전체 글리프', len(f.getGlyphOrder()), '크기', os.path.getsize(out))
