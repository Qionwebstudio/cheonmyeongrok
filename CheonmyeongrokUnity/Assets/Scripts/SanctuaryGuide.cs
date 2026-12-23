using UnityEngine;
using static Cheonmyeongrok.DefenseRun;

namespace Cheonmyeongrok
{
    // 사주 안내(2026-12-24 사용자 요청): 왼쪽 위 도감 버튼 오른쪽의 '십이지 원판' 버튼으로 여는 가운데 창.
    // 왼쪽 = 열두 지지를 원에 놓은 원판(子가 맨 위, 시계 방향), 오른쪽 = 탭마다 설명(전통 / 게임에서)과 묶음 줄.
    // 묶음 줄을 누르면 원판에서 그 묶음만 밝게 보인다. 전통 풀이와 게임 효과는 칸을 나눠 구분한다(게임 효과는 게임이 만든 것).
    public sealed partial class Sanctuary
    {
        bool sajuGuide;
        int guideTab, guideSel = -1;

        // 묶음 선 모양: 닫힌 다각형 · 열린 사슬 · 자기 자신(자형 고리)
        enum GuideShape { Loop, Chain, Self, Ring }

        sealed class GuideGroup
        {
            public string note; public int[] members; public Color tone;
            public GuideGroup(string note, Color tone, params int[] members) { this.note = note; this.tone = tone; this.members = members; }
        }

        sealed class GuideTab
        {
            public string name, mark, title, lore, game; public GuideShape shape; public GuideGroup[] groups;
        }

        static readonly Color GuideYang = new Color32(255, 196, 110, 255), GuideYin = new Color32(140, 170, 255, 255);
        static readonly Color GuidePink = new Color32(255, 150, 196, 255), GuideRed = new Color32(240, 96, 84, 255);

        static GuideTab[] guideTabs;
        static GuideTab[] GuideTabs => guideTabs ??= new[]
        {
            new GuideTab { name = "십이지", mark = "十二支", title = "열두 지지", shape = GuideShape.Ring,
                lore = "子丑寅卯辰巳午未申酉戌亥. 하루의 열두 시진, 한 해의 열두 달, 열두 방위를 나타내는 글자예요. 글자마다 동물이 하나씩 짝지어져 띠가 되었고, 양과 음이 번갈아 놓여요.",
                game = "명식의 지지 칸이 곧 소환할 동물이에요. 양 동물은 위 진영, 음 동물은 아래 진영에 서요.",
                groups = new[] { new GuideGroup("양 · 위 진영", GuideYang, 0, 2, 4, 6, 8, 10), new GuideGroup("음 · 아래 진영", GuideYin, 1, 3, 5, 7, 9, 11) } },
            new GuideTab { name = "오행", mark = "五行", title = "다섯 기운", shape = GuideShape.Loop,
                lore = "목·화·토·금·수 다섯 기운이에요. 서로 낳는 상생(목→화→토→금→수→목)과 서로 누르는 상극(목→토→수→화→금→목)으로 돌고 돌아요. 토는 계절 사이마다 있어 지지가 넷이에요.",
                game = "천간과 지지의 오행이 같으면 공명해 소환돼요. 극하는 쪽은 주는 피해 +10%, 받는 피해 −10%예요.",
                groups = new[] { new GuideGroup("목", Tones[0], 2, 3), new GuideGroup("화", Tones[1], 5, 6), new GuideGroup("토", Tones[2], 1, 4, 7, 10),
                                 new GuideGroup("금", Tones[3], 8, 9), new GuideGroup("수", Tones[4], 11, 0) } },
            new GuideTab { name = "삼합", mark = "三合", title = "세 글자의 큰 합", shape = GuideShape.Loop,
                lore = "원 위에서 네 칸씩 떨어진 세 지지가 삼각형을 이루면 한 오행으로 크게 뭉친다고 봐요. 가운데 글자(子·午·卯·酉)가 그 기운의 중심이에요.",
                game = "가운데 동물 왕에 성체·새끼 재료를 모으면 계절 동물을 조합해요. 같은 삼합의 영수가 모이면 공격 +10/25%.",
                groups = new[] { new GuideGroup("수 · 겨울여우", Tones[4], 8, 0, 4), new GuideGroup("목 · 봄사슴", Tones[0], 11, 3, 7),
                                 new GuideGroup("화 · 여름제비", Tones[1], 2, 6, 10), new GuideGroup("금 · 가을다람쥐", Tones[3], 5, 9, 1) } },
            new GuideTab { name = "방합", mark = "方合", title = "계절과 방위의 합", shape = GuideShape.Chain,
                lore = "나란히 붙은 세 지지가 한 계절과 방위를 이뤄요. 寅卯辰은 봄·동쪽, 巳午未는 여름·남쪽, 申酉戌은 가을·서쪽, 亥子丑은 겨울·북쪽이에요.",
                game = "세 동물의 왕을 한 마리씩 모으면 그 방위를 지키는 사신을 조합해요(가운데 동물 자리). 같은 방합의 영수가 모이면 체력 +10/25%.",
                groups = new[] { new GuideGroup("봄·동 · 청룡", Tones[0], 2, 3, 4), new GuideGroup("여름·남 · 주작", Tones[1], 5, 6, 7),
                                 new GuideGroup("가을·서 · 백호", Tones[3], 8, 9, 10), new GuideGroup("겨울·북 · 현무", Tones[4], 11, 0, 1) } },
            new GuideTab { name = "육합", mark = "六合", title = "서로 끌리는 짝", shape = GuideShape.Loop,
                lore = "원을 가로질러 마주 보는 두 지지가 서로 끌어당겨 합을 이뤄요. 子丑, 寅亥, 卯戌, 辰酉, 巳申, 午未 여섯 짝이에요.",
                game = "영수 조합의 성체 재료에 육합 짝이 들어가요. 내 명식 풀이의 '어울리는 동물'에도 쓰여요.",
                groups = new[] { new GuideGroup("쥐 · 소", GuidePink, 0, 1), new GuideGroup("호랑이 · 돼지", GuidePink, 2, 11), new GuideGroup("토끼 · 개", GuidePink, 3, 10),
                                 new GuideGroup("용 · 닭", GuidePink, 4, 9), new GuideGroup("뱀 · 원숭이", GuidePink, 5, 8), new GuideGroup("말 · 양", GuidePink, 6, 7) } },
            new GuideTab { name = "충", mark = "沖", title = "마주 보고 부딪침", shape = GuideShape.Loop,
                lore = "원에서 정반대에 있는 두 지지는 서로 부딪쳐요. 子午, 丑未, 寅申, 卯酉, 辰戌, 巳亥 여섯 짝이에요. 변화와 충돌, 움직임을 뜻해요.",
                game = "아직 전투 효과는 없어요(준비 중).",
                groups = new[] { new GuideGroup("쥐 · 말", GuideRed, 0, 6), new GuideGroup("소 · 양", GuideRed, 1, 7), new GuideGroup("호랑이 · 원숭이", GuideRed, 2, 8),
                                 new GuideGroup("토끼 · 닭", GuideRed, 3, 9), new GuideGroup("용 · 개", GuideRed, 4, 10), new GuideGroup("뱀 · 돼지", GuideRed, 5, 11) } },
            new GuideTab { name = "자형", mark = "自刑", title = "스스로 해침", shape = GuideShape.Self,
                lore = "같은 지지 둘이 만나면 서로를 해친다고 봐요. 辰辰, 午午, 酉酉, 亥亥 네 가지예요. 같은 기운이 지나치게 겹친 탓이에요.",
                game = "용·말·닭·돼지가 같은 등급으로 둘 이상 서 있으면 모두 체력·공격이 절반이 돼요.",
                groups = new[] { new GuideGroup("용 × 용", GuideRed, 4), new GuideGroup("말 × 말", GuideRed, 6), new GuideGroup("닭 × 닭", GuideRed, 9), new GuideGroup("돼지 × 돼지", GuideRed, 11) } },
            new GuideTab { name = "음양 짝", mark = "陰陽", title = "같은 기운의 음과 양", shape = GuideShape.Loop,
                lore = "같은 오행 안에서 양과 음으로 짝을 이루는 지지예요. 子·亥는 수, 寅·卯는 목, 巳·午는 화, 申·酉는 금, 丑·辰과 未·戌은 토예요.",
                game = "명식판의 음양 전환으로 짝 동물로 바꿔, 같은 동물 공명을 맞출 수 있어요.",
                groups = new[] { new GuideGroup("쥐 · 돼지", Tones[4], 0, 11), new GuideGroup("소 · 용", Tones[2], 1, 4), new GuideGroup("호랑이 · 토끼", Tones[0], 2, 3),
                                 new GuideGroup("뱀 · 말", Tones[1], 5, 6), new GuideGroup("양 · 개", Tones[2], 7, 10), new GuideGroup("원숭이 · 닭", Tones[3], 8, 9) } },
        };

        // 버튼: 도감 바로 오른쪽, 같은 크기. 아이콘 = 열두 점이 둘러선 원(십이지 원판)
        Rect GuideButton(Rect area) => new Rect(area.x + 10 + (44 + 8) * 2, area.y + 8, 44, 40);

        void DrawGuideButton(Rect area)
        {
            var button = GuideButton(area);
            bool over = Hover(button);
            Fill(button, over || sajuGuide ? new Color32(44, 58, 70, 240) : new Color32(16, 20, 28, 235), 8);
            Outline(button, sajuGuide ? Gold : new Color(.92f, .79f, .51f, .35f), 1.5f, 8);
            var c = button.center;
            Outline(new Rect(c.x - 12, c.y - 12, 24, 24), new Color(Gold.r, Gold.g, Gold.b, .6f), 1.5f, 12);
            for (int i = 0; i < 12; i++)
            {
                float a = (-90 + i * 30) * Mathf.Deg2Rad;
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 12;
                float s = i % 3 == 0 ? 6 : 4;
                Fill(new Rect(p.x - s / 2, p.y - s / 2, s, s), i % 2 == 0 ? GuideYang : Cream, s / 2);
            }
            Fill(new Rect(c.x - 3, c.y - 3, 6, 6), Gold, 3);
            bool enabled = GUI.enabled;
            if (sajuGuide && !paused && !confirmReset) GUI.enabled = true;
            if (Hit(button)) { sajuGuide = !sajuGuide; codex = false; confirmReset = false; }
            GUI.enabled = enabled;
        }

        void DrawSajuGuide()
        {
            var r = new Rect((Width - 1000) / 2, (Height - 620) / 2, 1000, 620);
            // 창 밖을 누르면 닫는다(도감과 같게)
            if (Event.current.type == EventType.MouseDown && !r.Contains(Event.current.mousePosition)) { sajuGuide = false; Event.current.Use(); return; }
            Fill(Grow(r, 4), new Color(0, 0, 0, .35f), 18);
            Fill(r, new Color(.05f, .07f, .11f, .97f), 16);
            Outline(r, Gold, 2, 16);
            Outline(Grow(r, -6), new Color(Gold.r, Gold.g, Gold.b, .25f), 1, 12);
            Label(new Rect(r.x + 26, r.y + 12, 400, 40), "사주 이야기", 26, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(r.x + 190, r.y + 12, 400, 40), "열두 지지가 만나는 법", 14, Muted, TextAnchor.MiddleLeft);
            var close = new Rect(r.xMax - 56, r.y + 12, 40, 40);
            Fill(close, Hover(close) ? new Color(1, 1, 1, .12f) : new Color(1, 1, 1, .05f), 20);
            Label(close, "✕", 20, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (Hit(close)) { sajuGuide = false; return; }

            // 탭
            var tabs = GuideTabs;
            float tw = (r.width - 40 - 6 * (tabs.Length - 1)) / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                var t = new Rect(r.x + 20 + i * (tw + 6), r.y + 60, tw, 40);
                bool on = guideTab == i;
                Fill(t, on ? new Color(Gold.r, Gold.g, Gold.b, .9f) : Hover(t) ? new Color(1, 1, 1, .10f) : new Color(1, 1, 1, .04f), 10);
                if (!on) Outline(t, new Color(Gold.r, Gold.g, Gold.b, .3f), 1, 10);
                Label(t, tabs[i].name, 16, on ? Ink : Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                if (Hit(t)) { guideTab = i; guideSel = -1; }
            }
            var tab = tabs[guideTab];
            DrawGuideWheel(new Vector2(r.x + 262, r.y + 358), 178, tab);

            // 오른쪽 설명
            float x = r.x + 520, w = r.xMax - 24 - x, y = r.y + 116;
            Label(new Rect(x, y, w, 32), tab.title, 22, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            GuideChip(new Rect(x, y + 38, 52, 20), "전통", new Color32(196, 170, 120, 255));
            Label(new Rect(x, y + 60, w, 106), tab.lore, 15, Paper, TextAnchor.UpperLeft, FontStyle.Normal, true);
            GuideChip(new Rect(x, y + 170, 72, 20), "게임에서", TrioTone);
            Label(new Rect(x, y + 192, w, 48), tab.game, 15, Cream, TextAnchor.UpperLeft, FontStyle.Normal, true);
            // 묶음 줄: 지지 한자(오행 색) + 이름. 누르면 원판에서 그 묶음만 밝게.
            float ry = y + 248;
            for (int g = 0; g < tab.groups.Length; g++)
            {
                var grp = tab.groups[g];
                var row = new Rect(x, ry + g * 40, w, 36);
                bool sel = guideSel == g;
                Fill(row, sel ? new Color(grp.tone.r, grp.tone.g, grp.tone.b, .22f) : Hover(row) ? new Color(1, 1, 1, .07f) : new Color(1, 1, 1, .03f), 9);
                Outline(row, new Color(grp.tone.r, grp.tone.g, grp.tone.b, sel ? .95f : .35f), sel ? 2 : 1, 9);
                Fill(new Rect(row.x + 8, row.y + 8, 6, row.height - 16), grp.tone, 3);
                // 동물 초상화(2026-12-24 사용자 요청: 한자 대신). 여섯 마리 묶음은 겹쳐 놓는다.
                float hx = row.x + 22;
                int shown = tab.shape == GuideShape.Self ? 2 : grp.members.Length;
                float step = shown > 4 ? 22 : 31;
                for (int k = 0; k < shown; k++)
                {
                    int s = grp.members[Mathf.Min(k, grp.members.Length - 1)];
                    GuidePortrait(new Rect(hx, row.y + 3, 30, 30), s, grp.tone);
                    hx += step;
                }
                hx += 30 - step;
                Label(new Rect(hx + 10, row.y, row.xMax - hx - 18, row.height), grp.note, 15, Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (Hit(row)) guideSel = sel ? -1 : g;
            }
        }

        void GuideChip(Rect r, string value, Color tone)
        {
            Fill(r, new Color(tone.r, tone.g, tone.b, .2f), 10);
            Outline(r, new Color(tone.r, tone.g, tone.b, .7f), 1, 10);
            Label(r, value, 12, tone, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // 연결 띠: 넓은 번짐 + 짙은 테 + 색 심 + 가운데 밝은 줄(고른 묶음은 숨 쉬듯 밝아짐)
        static void GuideLink(Vector2 from, Vector2 to, Color tone, float alpha, float pulse)
        {
            Segment(from, to, 22, new Color(tone.r, tone.g, tone.b, (.16f + .14f * pulse) * alpha));
            Segment(from, to, 13, new Color(Ink.r, Ink.g, Ink.b, .9f * alpha));
            Segment(from, to, 8, new Color(tone.r, tone.g, tone.b, alpha));
            Segment(from, to, 2.5f, new Color(1, 1, 1, (.35f + .3f * pulse) * alpha));
        }

        // 작은 둥근 초상화(묶음 줄)
        void GuidePortrait(Rect r, int species, Color tone)
        {
            Fill(Grow(r, 2), Ink, r.width / 2 + 2);
            Fill(r, new Color(.10f, .13f, .18f, 1), r.width / 2);
            Outline(r, tone, 2, r.width / 2);
            if (!Paint(Grow(r, -4), ArtPath(species, 0))) Placeholder(Grow(r, -4), AnimalNames[species].Substring(0, 1), tone);
        }

        static Vector2 GuideNode(Vector2 c, float radius, int species)
        {
            float a = (-90 + species * 30) * Mathf.Deg2Rad;
            return c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }

        // 원판: 바깥 고리 · 가운데 큰 한자(탭 이름) · 묶음 선 · 열두 동물(오행 색 테두리, 한자·이름 딱지)
        void DrawGuideWheel(Vector2 c, float radius, GuideTab tab)
        {
            Fill(new Rect(c.x - radius - 44, c.y - radius - 44, (radius + 44) * 2, (radius + 44) * 2), new Color(1, 1, 1, .025f), radius + 44);
            Outline(new Rect(c.x - radius, c.y - radius, radius * 2, radius * 2), new Color(Gold.r, Gold.g, Gold.b, .28f), 2, radius);
            Outline(new Rect(c.x - radius * .52f, c.y - radius * .52f, radius * 1.04f, radius * 1.04f), new Color(Gold.r, Gold.g, Gold.b, .12f), 1, radius * .52f);
            Label(new Rect(c.x - 120, c.y - 50, 240, 100), tab.mark, tab.mark.Length > 2 ? 46 : 58, new Color(Gold.r, Gold.g, Gold.b, .35f), TextAnchor.MiddleCenter, FontStyle.Bold);

            // 묶음 선(고른 묶음이 있으면 그것만 진하게)
            var focus = new bool[12];
            var halo = new Color[12];
            var doubleHalo = new bool[12];
            bool any = guideSel >= 0 && guideSel < tab.groups.Length;
            for (int g = 0; g < tab.groups.Length; g++)
            {
                var grp = tab.groups[g];
                bool lit = !any || g == guideSel;
                if (lit) foreach (int s in grp.members) focus[s] = true;
                // 모든 탭의 연결을 같은 꼴로(2026-12-24 사용자 요청): 굵은 띠(번짐 + 짙은 테 + 색 심) + 묶인 동물마다 같은 색 고리.
                //   바로 옆 동물끼리 짧게 이어져도 띠와 고리 색으로 한눈에 보이게 한다. 십이지 탭은 선 없이 고리만, 자형은 고리를 두 겹.
                float a = lit ? 1 : .15f, pulse = lit && any ? Mathf.Sin(Time.unscaledTime * 4) * .5f + .5f : 0;
                int n = grp.members.Length;
                if (tab.shape == GuideShape.Loop || tab.shape == GuideShape.Chain)
                {
                    int edges = tab.shape == GuideShape.Chain || n == 2 ? n - 1 : n;
                    for (int k = 0; k < edges; k++)
                        GuideLink(GuideNode(c, radius, grp.members[k]), GuideNode(c, radius, grp.members[(k + 1) % n]), grp.tone, a, pulse);
                }
                foreach (int s in grp.members) halo[s] = new Color(grp.tone.r, grp.tone.g, grp.tone.b, a);
                if (tab.shape == GuideShape.Self) foreach (int s in grp.members) doubleHalo[s] = true;
            }

            // 열두 동물
            for (int s = 0; s < 12; s++)
            {
                var p = GuideNode(c, radius, s);
                bool lit = !any || focus[s];
                var keep = GUI.color;
                GUI.color = new Color(1, 1, 1, lit ? 1 : .35f);
                var node = new Rect(p.x - 30, p.y - 30, 60, 60);
                Color tone = Tones[data.ElementOf(s)];
                GUI.color = keep;
                if (halo[s].a > 0)
                {
                    // 묶음 고리: 번짐 + 색 고리(자형은 두 겹)
                    Fill(Grow(node, 12), new Color(halo[s].r, halo[s].g, halo[s].b, .22f * halo[s].a), 42);
                    Outline(Grow(node, 8), halo[s], 4, 38);
                    if (doubleHalo[s]) Outline(Grow(node, 15), new Color(halo[s].r, halo[s].g, halo[s].b, .7f * halo[s].a), 3, 45);
                }
                GUI.color = new Color(1, 1, 1, lit ? 1 : .35f);
                Fill(Grow(node, 3), Ink, 33);
                Fill(node, new Color(.10f, .13f, .18f, 1), 30);
                Outline(node, tone, 3, 30);
                if (!Paint(Grow(node, -8), ArtPath(s, 0))) Placeholder(Grow(node, -8), AnimalNames[s].Substring(0, 1), tone);
                var tag = new Rect(p.x - 30, node.yMax - 10, 60, 20);
                Fill(tag, new Color(.04f, .05f, .08f, .95f), 10);
                Outline(tag, new Color(tone.r, tone.g, tone.b, .8f), 1, 10);
                Label(new Rect(tag.x + 4, tag.y, 20, tag.height), Branches[s].ToString(), 14, tone, TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(tag.x + 22, tag.y, tag.width - 24, tag.height), AnimalNames[s], AnimalNames[s].Length > 2 ? 10 : 12, Cream, TextAnchor.MiddleCenter);
                GUI.color = keep;
            }
        }
    }
}
