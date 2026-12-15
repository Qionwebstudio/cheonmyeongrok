using System.Collections.Generic;
using UnityEngine;
using static Cheonmyeongrok.DefenseRun;

namespace Cheonmyeongrok
{
    // 시작 화면(생년월일 → 내 명식 풀이 → 홈), 일시정지 창, 오른쪽 조합 시너지 현황(2026-12-15 사용자 요청).
    // 모두 전장(수정 동굴)과 같은 캐주얼 판타지풍: 동굴 배경 + 짙은 남색 반투명 판 + 금테 + 둥근 모서리 + 크림색 글자.
    // 규칙(명식 계산·띠 선물)은 Saju·DefenseRun에 있고, 여기서는 그리고 호출만 한다.
    public sealed partial class Sanctuary
    {
        enum View { Birth, Reading, Home, Game }
        View view;

        // 내 고유 명식(생년월일). 판 저장과 따로 둔다.
        const string ProfileKey = "Cheonmyeongrok.Unity.Profile.v1";
        Profile profile, draft;
        // 홈: 이어할 원정의 라운드(없으면 -1), 새 원정 확인 창. 일시정지: 원정 포기 확인.
        int continueWave = -1;
        bool confirmNewRun, confirmQuit;

        Profile LoadProfile()
        {
            if (!PlayerPrefs.HasKey(ProfileKey)) return null;
            try
            {
                var p = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(ProfileKey));
                return p != null && p.year >= Saju.MinYear && p.month >= 1 && p.month <= 12 && p.day >= 1 ? p : null;
            }
            catch (System.ArgumentException) { return null; }
        }

        void SaveProfile()
        {
            PlayerPrefs.SetString(ProfileKey, JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
        }

        // 홈으로: save면 지금 판을 저장하고 나간다(원정 포기는 저장을 지운 뒤 false로 부른다).
        void EnterHome(bool save)
        {
            if (save) Save();
            run = null;
            view = View.Home;
            paused = confirmQuit = confirmNewRun = false;
            continueWave = -1;
            if (!PlayerPrefs.HasKey(SaveKey)) return;
            try
            {
                var saved = JsonUtility.FromJson<DefenseRun>(PlayerPrefs.GetString(SaveKey));
                if (saved?.hand != null && saved.phase != Phase.Won && saved.phase != Phase.Lost) continueWave = saved.wave;
            }
            catch (System.ArgumentException) { }
        }

        // 판에 들어간다. fresh면 그 저장을 지우고 새 판(원정이면 띠 동물 새끼 선물, LoadRun 참고).
        void EnterGame(bool practice, bool fresh)
        {
            practicing = practice;
            if (fresh) PlayerPrefs.DeleteKey(practice ? PracticeKey : SaveKey);
            run = LoadRun(practice ? PracticeKey : SaveKey);
            selected = dragging = pendingTarget = pendingFodder = -1;
            paused = confirmQuit = confirmReset = codex = false;
            elapsed = 0; notice = ""; speed = 1;
            view = View.Game;
            Save();
        }

        void DrawFront()
        {
            FrontBackground();
            if (view == View.Birth) DrawBirth();
            else if (view == View.Reading) DrawReading();
            else DrawHome();
        }

        // ── 공통 꾸밈: 동굴 배경 + 어둡게 + 떠오르는 금빛 반딧불 ──
        void FrontBackground()
        {
            var full = new Rect(0, 0, Width, Height);
            Block(full, Ink);
            Paint(full, "backgrounds/crystal-cave", ScaleMode.ScaleAndCrop);
            Block(full, new Color(.02f, .03f, .06f, .5f));
            Fill(new Rect(-200, Height - 260, Width + 400, 520), new Color(0, 0, 0, .35f), 260);
            float t = Time.unscaledTime;
            for (int i = 0; i < 30; i++)
            {
                float seed = i * 12.9898f;
                float rise = 12 + Mathf.Repeat(seed * .37f, 1) * 20;
                float x = Mathf.Repeat(Mathf.Sin(seed) * 43758.5f, 1) * Width + Mathf.Sin(t * .6f + i) * 18;
                float y = Height + 20 - Mathf.Repeat(t * rise + i * 97, Height + 60);
                float a = .3f + .35f * (.5f + .5f * Mathf.Sin(t * 2 + i));
                float d = 2.5f + i % 3 * 1.5f;
                Fill(new Rect(x - d * 2, y - d * 2, d * 4, d * 4), new Color(Gold.r, Gold.g, Gold.b, a * .25f), d * 2);
                Fill(new Rect(x - d / 2, y - d / 2, d, d), new Color(1, .95f, .8f, a), d / 2);
            }
        }

        void FrontPanel(Rect r)
        {
            Fill(new Rect(r.x + 4, r.y + 8, r.width, r.height), new Color(0, 0, 0, .35f), 18);
            Fill(r, new Color(.05f, .07f, .11f, .9f), 18);
            Outline(r, new Color(.92f, .79f, .51f, .5f), 2, 18);
            Outline(Grow(r, -6), new Color(.92f, .79f, .51f, .12f), 1, 13);
        }

        // 금빛 큰 버튼(소환 버튼과 같은 결)
        bool GoldButton(Rect r, string caption, int size = 24)
        {
            bool over = Hover(r);
            Fill(Grow(r, 4), new Color(.92f, .79f, .51f, over ? .35f : .18f), r.height / 2 + 4);
            Fill(r, over ? new Color32(245, 219, 160, 255) : new Color32(228, 199, 135, 255), r.height / 2, Vertical);
            Outline(r, new Color32(176, 140, 80, 255), 2, r.height / 2);
            Label(r, caption, size, new Color32(42, 33, 20, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
            return Hit(r);
        }

        // 남색 버튼(금테). edge를 주면 그 색 테두리(예: 포기 = 붉은색)
        bool DarkButton(Rect r, string caption, int size = 22, Color edge = default)
        {
            bool over = Hover(r);
            Color line = edge == default ? Gold : edge;
            Fill(r, over ? new Color(.12f, .17f, .24f, .96f) : new Color(.06f, .09f, .14f, .94f), r.height / 2);
            Outline(r, new Color(line.r, line.g, line.b, over ? 1 : .55f), over ? 2 : 1.5f, r.height / 2);
            Label(r, caption, size, over ? line : Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            return Hit(r);
        }

        // 작은 둥근 버튼(생년월일 −·+)
        bool RoundStep(Rect r, string glyph)
        {
            bool over = Hover(r);
            Fill(r, over ? new Color(.20f, .30f, .42f, .96f) : new Color(.10f, .14f, .20f, .96f), r.width / 2);
            Outline(r, new Color(.92f, .79f, .51f, over ? .9f : .45f), 1.5f, r.width / 2);
            Label(r, glyph, 26, over ? Gold : Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            return Hit(r);
        }

        // 제목 + 금빛 장식선
        void FrontTitle(float y, string title)
        {
            Label(new Rect(3, y + 3, Width, 56), title, 40, new Color(0, 0, 0, .6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(0, y, Width, 56), title, 40, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            float cx = Width / 2;
            Block(new Rect(cx - 200, y + 62, 150, 1.5f), new Color(.92f, .79f, .51f, .5f));
            Block(new Rect(cx + 50, y + 62, 150, 1.5f), new Color(.92f, .79f, .51f, .5f));
            Label(new Rect(cx - 30, y + 50, 60, 26), "✦", 18, Gold, TextAnchor.MiddleCenter);
        }

        // ── 생년월일 입력: 손가락으로 −·+ 를 눌러 고른다(키보드 없이). 오른쪽에 고유 명식이 바로 세워진다. ──
        void DrawBirth()
        {
            if (draft == null) draft = profile != null
                ? new Profile { year = profile.year, month = profile.month, day = profile.day, hour = profile.hour }
                : new Profile { year = 2000, month = 1, day = 1, hour = -1 };
            FrontTitle(34, "나의 명식");
            Label(new Rect(0, 112, Width, 26), "생년월일 · 태어난 시", 17, Cream, TextAnchor.MiddleCenter);

            var left = new Rect(Width / 2 - 600, 160, 560, 460);
            FrontPanel(left);
            float x = left.x + 30, w = left.width - 60, y = left.y + 34;
            int d = Stepper(x, y, w, "년", $"{draft.year}", true);
            if (d != 0) draft.year = Mathf.Clamp(draft.year + d, Saju.MinYear, Saju.MaxYear);
            y += 100;
            d = Stepper(x, y, w, "월", $"{draft.month}", false);
            if (d != 0) draft.month = (draft.month - 1 + d + 12) % 12 + 1;
            y += 100;
            int days = Saju.DaysIn(draft.year, draft.month);
            draft.day = Mathf.Min(draft.day, days);
            d = Stepper(x, y, w, "일", $"{draft.day}", false);
            if (d != 0) draft.day = (draft.day - 1 + d + days) % days + 1;
            y += 100;
            string hour = draft.hour < 0 ? "모름" : $"{Branches[draft.hour]}시 {(draft.hour * 2 + 23) % 24:00}~{(draft.hour * 2 + 1) % 24:00}";
            d = Stepper(x, y, w, "시", hour, false);
            if (d != 0) draft.hour = (draft.hour + 1 + d + 13) % 13 - 1;

            // 오른쪽: 지금 고른 날로 세운 명식(바로 바뀐다)
            var right = new Rect(Width / 2 + 40, 160, 560, 460);
            FrontPanel(right);
            var pillars = draft.Pillars;
            DrawPillars(new Rect(right.x + 26, right.y + 22, right.width - 52, 330), pillars);
            int animal = Branch(pillars[0]);
            var art = new Rect(right.x + 150, right.yMax - 96, 76, 76);
            if (!DrawArt(art, ArtPath(animal, 0), Color.white)) Placeholder(art, AnimalNames[animal].Substring(0, 1), Tones[BranchElements[animal]]);
            Label(new Rect(art.xMax + 12, art.y, 240, art.height), $"{AnimalNames[animal]}띠", 26, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);

            float by = 652;
            if (profile != null && DarkButton(new Rect(Width / 2 - 250, by, 220, 64), "취소")) { draft = null; view = View.Reading; return; }
            var ok = profile != null ? new Rect(Width / 2 + 30, by, 220, 64) : new Rect(Width / 2 - 140, by, 280, 64);
            if (GoldButton(ok, "✦ 명식 세우기"))
            {
                profile = draft;
                draft = null;
                SaveProfile();
                view = View.Reading;
            }
        }

        // 한 줄 입력: 이름 | (−10) − 값 + (+10). 누른 만큼 돌려준다.
        int Stepper(float x, float y, float w, string caption, string value, bool tens)
        {
            const float b = 56;
            Label(new Rect(x, y, 54, b), caption, 24, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            float left = x + 54, right = x + w;
            int delta = 0;
            if (tens)
            {
                if (RoundStep(new Rect(left, y, b, b), "«")) delta = -10;
                left += b + 8;
                right -= b;
                if (RoundStep(new Rect(right, y, b, b), "»")) delta = 10;
                right -= 8;
            }
            if (RoundStep(new Rect(left, y, b, b), "−")) delta = -1;
            left += b;
            right -= b;
            if (RoundStep(new Rect(right, y, b, b), "+")) delta = 1;
            var box = new Rect(left + 8, y, right - left - 16, b);
            Fill(box, new Color(0, 0, 0, .35f), 14);
            Outline(box, new Color(1, 1, 1, .14f), 1, 14);
            Label(box, value, FitSize(value, 28, box.width - 12, FontStyle.Bold), Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            return delta;
        }

        // 명식 네 기둥(명식판과 같은 칸 모양). 시주를 모르면 빈 칸에 '?'.
        void DrawPillars(Rect r, int[] pillars)
        {
            const float gap = 12, head = 34;
            float cw = (r.width - gap * 3) / 4, th = (r.height - head - gap) / 2;
            for (int i = 0; i < 4; i++)
            {
                float x = r.x + i * (cw + gap);
                Label(new Rect(x, r.y, cw, head - 4), Pillars[i], 18, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                var top = new Rect(x, r.y + head, cw, th);
                var bottom = new Rect(x, top.yMax + gap, cw, th);
                int card = pillars[i];
                if (card < 0)
                {
                    foreach (var tile in new[] { top, bottom })
                    {
                        Fill(tile, new Color(0, 0, 0, .3f), 9);
                        Outline(tile, new Color(1, 1, 1, .16f), 1.5f, 9);
                        Label(tile, "?", 40, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                    }
                    continue;
                }
                int stem = Stem(card), branch = Branch(card), se = StemElement(card), be = BranchElements[branch];
                BoardTile(top, se, stem % 2 == 0, true);
                Label(new Rect(top.x, top.y + th * .06f, cw, th * .6f), Stems[stem].ToString(), Mathf.RoundToInt(th * .46f), HanjaTone(se, stem % 2 == 0), TextAnchor.MiddleCenter);
                Label(new Rect(top.x, top.y + th * .64f, cw, th * .3f), StemNames[stem].ToString(), Mathf.RoundToInt(th * .17f), Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                BoardTile(bottom, be, branch % 2 == 0, false);
                Paint(new Rect(bottom.x + cw * .42f, bottom.y + th * .08f, cw * .56f, th * .5f), "animals/animal-" + branch);
                Label(new Rect(bottom.x + cw * .04f, bottom.y + th * .04f, cw * .56f, th * .6f), Branches[branch].ToString(), Mathf.RoundToInt(th * .42f), HanjaTone(be, branch % 2 == 0), TextAnchor.MiddleCenter);
                Label(new Rect(bottom.x, bottom.y + th * .64f, cw, th * .3f), $"{BranchNames[branch]} · {AnimalNames[branch]}", Mathf.RoundToInt(th * .15f), Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                if (Resonates(card)) { Outline(top, Gold, 2.5f, 9); Outline(bottom, Gold, 2.5f, 9); }
            }
        }

        // ── 내 명식 풀이: 한 줄 정의 · 오행 많고 적음 · 띠 · 어울리는 동물 ──
        void DrawReading()
        {
            var pillars = profile.Pillars;
            var counts = Saju.Elements(pillars);
            int most = Saju.Most(counts), least = Saju.Least(counts), animal = profile.Animal;
            FrontTitle(26, "나의 명식");

            // 왼쪽: 네 기둥 + 생년월일
            var left = new Rect(50, 112, 520, 520);
            FrontPanel(left);
            DrawPillars(new Rect(left.x + 24, left.y + 20, left.width - 48, 430), pillars);
            string born = $"{profile.year}.{profile.month:00}.{profile.day:00}" + (profile.hour < 0 ? " · 시 모름" : $" · {Branches[profile.hour]}시");
            Label(new Rect(left.x, left.yMax - 60, left.width, 40), born, 18, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);

            // 오른쪽: 풀이
            var right = new Rect(594, 112, Width - 594 - 50, 520);
            FrontPanel(right);
            float x = right.x + 28, w = right.width - 56, y = right.y + 22;
            int dayStem = Stem(pillars[2]), dayElement = StemElement(pillars[2]);
            var chip = new Rect(x, y, 112, 30);
            Fill(chip, TileTone(dayElement, dayStem % 2 == 0), 15);
            Outline(chip, new Color(1, 1, 1, .35f), 1.2f, 15);
            Label(chip, $"일간 {Stems[dayStem]}{"木火土金水"[dayElement]}", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(x, y + 36, w, 46), Saju.Define(pillars), FitSize(Saju.Define(pillars), 28, w, FontStyle.Bold), Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 96;
            Block(new Rect(x, y, w, 1), new Color(1, 1, 1, .12f));

            // 오행 막대(최대 8칸): 많음·부족 표시
            float col = w * .54f;
            y += 14;
            Label(new Rect(x, y, col, 26), "오행", 18, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 34;
            int total = pillars[3] < 0 ? 6 : 8;
            for (int e = 0; e < 5; e++)
            {
                var badge = new Rect(x, y, 34, 34);
                Fill(badge, Color.Lerp(TileTones[e], Color.black, .1f), 8);
                Outline(badge, new Color(1, 1, 1, .45f), 1.2f, 8);
                Label(badge, "木火土金水"[e].ToString(), 20, Color.white, TextAnchor.MiddleCenter);
                const float seg = 22, segGap = 4;
                for (int k = 0; k < total; k++)
                {
                    var s = new Rect(x + 46 + k * (seg + segGap), y + 10, seg, 14);
                    Fill(s, new Color(1, 1, 1, .08f), 4);
                    if (k < counts[e]) Fill(s, Color.Lerp(Tones[e], Color.white, .15f), 4);
                }
                string tag = e == most ? "많음" : e == least ? "부족" : "";
                if (tag != "")
                {
                    var t = new Rect(x + col - 58, y + 4, 56, 26);
                    Color tone = e == most ? Gold : new Color32(150, 190, 235, 255);
                    Fill(t, new Color(tone.r, tone.g, tone.b, .18f), 13);
                    Outline(t, tone, 1.2f, 13);
                    Label(t, tag, 14, tone, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                y += 42;
            }
            y += 6;
            Label(new Rect(x, y, col, 26), $"<color=#E9C982>{"木火土金水"[most]} 많음</color> · {Saju.ElementTraits[most]}", 16, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(x, y + 28, col, 26), $"<color=#96BEEB>{"木火土金水"[least]} 부족</color> · {Saju.ElementTraits[least]}", 16, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);

            // 띠 + 선물, 어울리는 동물(삼합·육합)
            float rx = x + col + 24, rw = w - col - 24, ry = right.y + 132;
            Label(new Rect(rx, ry, rw, 26), "띠", 18, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            var cub = new Rect(rx, ry + 30, 104, 104);
            Fill(Grow(cub, -6), new Color(Gold.r, Gold.g, Gold.b, .12f + .06f * Mathf.Sin(Time.unscaledTime * 2.4f)), 46);
            if (!DrawArt(Grow(cub, -8), ArtPath(animal, 0), Color.white)) Placeholder(cub, AnimalNames[animal].Substring(0, 1), Tones[BranchElements[animal]]);
            Label(new Rect(cub.xMax + 10, cub.y + 14, rw - 114, 36), $"{AnimalNames[animal]}띠", 26, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(cub.xMax + 10, cub.y + 54, rw - 114, 28), "✦ 새끼 1마리 선물", 15, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);

            ry += 150;
            Label(new Rect(rx, ry, rw, 26), "어울리는 동물", 18, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            var friends = Saju.Friends(animal);
            float fw = Mathf.Min(96, (rw - 16) / 3);
            for (int k = 0; k < friends.Length; k++)
            {
                int f = friends[k];
                var slot = new Rect(rx + k * (fw + 8), ry + 32, fw, fw);
                Color tone = Tones[BranchElements[f]];
                Fill(slot, new Color(tone.r, tone.g, tone.b, .25f), 14);
                Outline(slot, new Color(tone.r, tone.g, tone.b, .9f), 1.5f, 14);
                if (!DrawArt(Grow(slot, -6), ArtPath(f, 0), Color.white)) Placeholder(slot, AnimalNames[f].Substring(0, 1), tone);
                Label(new Rect(slot.x - 4, slot.yMax + 4, slot.width + 8, 24), AnimalNames[f], 15, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            float by = 662;
            if (DarkButton(new Rect(Width / 2 - 250, by, 220, 64), "다시 입력")) { draft = null; view = View.Birth; }
            if (GoldButton(new Rect(Width / 2 + 30, by, 220, 64), "홈으로")) EnterHome(false);
        }

        // ── 홈 화면: 제목 + 메뉴 + 내 명식 카드 + 아래쪽 십이지 새끼 행렬 ──
        void DrawHome()
        {
            bool on = GUI.enabled;
            GUI.enabled = on && !confirmNewRun;
            float t = Time.unscaledTime, cx = Width / 2;

            // 제목: 天命錄(금빛, 살짝 숨 쉼) + 천명록
            float glow = .5f + .5f * Mathf.Sin(t * 1.6f);
            Fill(new Rect(cx - 260, 52, 520, 150), new Color(Gold.r, Gold.g, Gold.b, .05f + .05f * glow), 75);
            Label(new Rect(4, 58, Width, 120), "天命錄", 100, new Color(0, 0, 0, .6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(0, 52, Width, 120), "天命錄", 100, Color.Lerp(Gold, new Color(1, .95f, .8f), .25f * glow), TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(0, 172, Width, 36), "천 명 록", 24, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            Block(new Rect(cx - 170, 214, 110, 1.5f), new Color(.92f, .79f, .51f, .5f));
            Block(new Rect(cx + 60, 214, 110, 1.5f), new Color(.92f, .79f, .51f, .5f));
            Label(new Rect(cx - 30, 202, 60, 26), "✦", 18, Gold, TextAnchor.MiddleCenter);

            // 메뉴: 이어하기(있으면) · 새 원정 · 연습
            float bw = 320, bh = 66, y = 262;
            if (continueWave > 0)
            {
                var r = new Rect(cx - bw / 2, y, bw, bh);
                if (GoldButton(r, "이어하기", 26)) { EnterGame(false, false); return; }
                Label(new Rect(r.xMax - 92, r.y, 76, bh), $"⚔ {continueWave}", 18, new Color32(90, 66, 34, 255), TextAnchor.MiddleRight, FontStyle.Bold);
                y += bh + 18;
                if (DarkButton(new Rect(cx - bw / 2, y, bw, bh), "새 원정", 24)) confirmNewRun = true;
            }
            else if (GoldButton(new Rect(cx - bw / 2, y, bw, bh), "새 원정", 26)) { EnterGame(false, true); return; }
            y += bh + 18;
            if (DarkButton(new Rect(cx - bw / 2, y, bw, bh), "연습", 24)) { EnterGame(true, false); return; }

            // 내 명식 카드(왼쪽 위): 띠 새끼 + 한 줄 정의. 누르면 풀이 화면.
            if (profile != null)
            {
                var card = new Rect(24, 24, 360, 104);
                bool over = Hover(card);
                Fill(card, over ? new Color(.10f, .14f, .20f, .94f) : new Color(.05f, .07f, .11f, .88f), 16);
                Outline(card, new Color(.92f, .79f, .51f, over ? .9f : .45f), over ? 2 : 1.5f, 16);
                int animal = profile.Animal;
                var art = new Rect(card.x + 10, card.y + 10, 84, 84);
                Fill(art, new Color(Gold.r, Gold.g, Gold.b, .10f), 42);
                if (!DrawArt(Grow(art, -4), ArtPath(animal, 0), Color.white)) Placeholder(art, AnimalNames[animal].Substring(0, 1), Tones[BranchElements[animal]]);
                Label(new Rect(art.xMax + 10, card.y + 12, 250, 28), $"나의 명식 · {AnimalNames[animal]}띠", 18, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
                string line = Saju.Define(profile.Pillars);
                Label(new Rect(art.xMax + 10, card.y + 44, 250, 48), line, 14, Paper, TextAnchor.UpperLeft, FontStyle.Normal, true);
                if (Hit(card)) view = View.Reading;
            }

            // 아래: 십이지 새끼 행렬(통통 튀는 걸음). 내 띠는 금빛 고리.
            float ground = Height - 44, step = (Width - 140) / 11f;
            for (int i = 0; i < 12; i++)
            {
                float x = 70 + i * step, hop = Mathf.Abs(Mathf.Sin(t * 3.2f + i * .7f)) * 10;
                bool mine = profile != null && profile.Animal == i;
                float size = mine ? 96 : 80;
                Fill(new Rect(x - size * .34f, ground - 6, size * .68f, 12), new Color(0, 0, 0, .35f - hop * .015f), 6);
                if (mine) Outline(new Rect(x - size * .42f, ground - 12, size * .84f, 22), new Color(Gold.r, Gold.g, Gold.b, .55f + .35f * glow), 2, 11);
                var box = new Rect(x - size / 2, ground - size - hop, size, size);
                if (!DrawArt(box, ArtPath(i, 0), Color.white)) Placeholder(box, AnimalNames[i].Substring(0, 1), Tones[BranchElements[i]]);
            }

            GUI.enabled = on;
            if (confirmNewRun) DrawNewRunConfirm();
        }

        void DrawNewRunConfirm()
        {
            Block(new Rect(0, 0, Width, Height), new Color(0, 0, 0, .55f));
            var r = new Rect(Width / 2 - 210, Height / 2 - 120, 420, 240);
            FrontPanel(r);
            Label(new Rect(r.x, r.y + 26, r.width, 40), "새 원정", 28, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(r.x, r.y + 72, r.width, 28), $"진행 중 원정(⚔ {continueWave}) 삭제", 17, Cream, TextAnchor.MiddleCenter);
            if (DarkButton(new Rect(r.x + 30, r.yMax - 92, 170, 60), "취소")) confirmNewRun = false;
            if (GoldButton(new Rect(r.xMax - 200, r.yMax - 92, 170, 60), "시작")) { confirmNewRun = false; EnterGame(false, true); }
        }

        // ── 일시정지: 오른쪽 위 ㅣㅣ 버튼 → 가운데 창(계속하기 · 나가기). 원정에서 나가면 포기(기록 삭제), 연습은 저장하고 나간다. ──
        static readonly Rect PauseRect = new Rect(Width - 162, 8, 48, 40);

        bool PauseButton(Rect r)
        {
            bool over = Hover(r);
            Fill(r, over || paused ? new Color(.12f, .17f, .24f, .95f) : new Color(.05f, .07f, .11f, .9f), 8);
            Outline(r, new Color(.92f, .79f, .51f, over ? .8f : .45f), 1.5f, 8);
            var c = r.center;
            Fill(new Rect(c.x - 9, c.y - 9, 6, 18), over ? Gold : Cream, 2);
            Fill(new Rect(c.x + 3, c.y - 9, 6, 18), over ? Gold : Cream, 2);
            return Hit(r);
        }

        void DrawPauseMenu()
        {
            Block(new Rect(0, 0, Width, Height), new Color(0, 0, 0, .55f));
            var r = new Rect(Width / 2 - 210, Height / 2 - 160, 420, 320);
            FrontPanel(r);
            // 위쪽 금빛 장식(둥근 메달 + ㅣㅣ)
            var medal = new Rect(r.center.x - 34, r.y - 34, 68, 68);
            Fill(Grow(medal, 4), new Color(.92f, .79f, .51f, .25f), 38);
            Fill(medal, new Color32(228, 199, 135, 255), 34, Vertical);
            Outline(medal, new Color32(176, 140, 80, 255), 2, 34);
            Fill(new Rect(medal.center.x - 11, medal.center.y - 12, 8, 24), new Color32(42, 33, 20, 255), 2);
            Fill(new Rect(medal.center.x + 3, medal.center.y - 12, 8, 24), new Color32(42, 33, 20, 255), 2);

            if (!confirmQuit)
            {
                Label(new Rect(r.x, r.y + 44, r.width, 44), "일시정지", 30, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(r.x, r.y + 86, r.width, 26), practicing ? "연습" : $"원정 · ⚔ {run.wave}", 16, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                if (GoldButton(new Rect(r.x + 50, r.y + 132, r.width - 100, 66), "▶ 계속하기", 24)) paused = false;
                if (DarkButton(new Rect(r.x + 50, r.y + 218, r.width - 100, 66), "나가기", 22))
                {
                    if (practicing) EnterHome(true);
                    else confirmQuit = true;
                }
            }
            else
            {
                Label(new Rect(r.x, r.y + 50, r.width, 44), "원정 포기", 30, Warn, TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(r.x, r.y + 96, r.width, 26), "기록 삭제 · 홈으로", 17, Cream, TextAnchor.MiddleCenter);
                if (DarkButton(new Rect(r.x + 30, r.y + 200, 170, 66), "포기", 22, Warn))
                {
                    PlayerPrefs.DeleteKey(SaveKey);
                    PlayerPrefs.Save();
                    EnterHome(false);
                }
                else if (GoldButton(new Rect(r.xMax - 200, r.y + 200, 170, 66), "취소", 22)) confirmQuit = false;
            }
        }


        // ── 조합 시너지 현황(롤토체스식, 2026-12-15 사용자 요청): 효과가 하나라도 켜지면 오른쪽 위 통계 버튼 바로 아래에
        //    켜진 조합만 좁은 줄로 쌓는다. 줄 = 문양(오행 한자 / 신수 그림) · 이름 · 칸 막대 · 모은 수/전체. 누르면 조합 시너지 표를 연다. ──
        const float TrackerWidth = 148, TrackerHeight = 40, TrackerGap = 5;
        const int TrackerMax = 9;
        // 켜진 조합: x = 0 오행·1 삼합·2 방합, y = 오행 번호나 조합 번호
        readonly List<Vector2Int> tracked = new List<Vector2Int>();
        // 이번 프레임에 현황이 보였는지(연습 칸이 그 왼쪽으로 비켜 선다)
        bool trackerShown;

        void DrawSynergyTracker(Rect area)
        {
            trackerShown = false;
            if (showSynergy || showStats || run.FortunePending) return;
            SynergyCounts();
            tracked.Clear();
            for (int e = 0; e < 5; e++)
            {
                var rule = data.elementSynergy != null && e < data.elementSynergy.Length ? data.elementSynergy[e] : null;
                if (rule != null && SynergyNow(rule.values, synergyKinds[e]) > 0) tracked.Add(new Vector2Int(0, e));
            }
            for (int g = 0; g < 4; g++) if (SynergyNow(data.trioSynergy, trioKinds[g]) > 0) tracked.Add(new Vector2Int(1, g));
            for (int g = 0; g < 4; g++) if (SynergyNow(data.seasonSynergy, seasonKinds[g]) > 0) tracked.Add(new Vector2Int(2, g));
            if (tracked.Count == 0) return;
            trackerShown = true;

            // 통계 버튼 오른쪽 끝에 맞춰 바로 아래
            var stats = StatsButton(area);
            float x = stats.xMax - TrackerWidth, y = stats.yMax + 8;
            var skull = run.Editable ? SkullRect(area) : new Rect();
            for (int i = 0; i < tracked.Count && i < TrackerMax; i++)
            {
                var r = new Rect(x, y, TrackerWidth, TrackerHeight);
                TrackerRow(r, tracked[i].x, tracked[i].y);
                // 라운드 시작 해골과 겹치면 해골을 먼저 누르게 한다.
                if (!skull.Overlaps(r) && Hit(r)) { showSynergy = true; showStats = false; }
                y += TrackerHeight + TrackerGap;
            }
        }

        void TrackerRow(Rect r, int kind, int index)
        {
            int kinds, total;
            int[] values;
            string name;
            Color tone;
            if (kind == 0)
            {
                kinds = synergyKinds[index]; total = KindsTotal(index, data); values = data.elementSynergy[index].values;
                name = "목화토금수"[index].ToString(); tone = Tones[index];
            }
            else
            {
                bool season = kind == 2;
                kinds = season ? seasonKinds[index] : trioKinds[index]; total = 3;
                values = season ? data.seasonSynergy : data.trioSynergy;
                name = Name((season ? 16 : 12) + index); tone = season ? SeasonTone : TrioTone;
            }
            bool full = kinds >= total || SynergyNow(values, kinds) >= values[values.Length - 1];
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3 + r.y * .05f);
            if (full) Fill(Grow(r, 3), new Color(Gold.r, Gold.g, Gold.b, .10f + .12f * pulse), 12);
            Fill(r, Hover(r) ? new Color(.10f, .14f, .20f, .94f) : new Color(.05f, .07f, .11f, .88f), 10);
            Outline(r, full ? Gold : new Color(tone.r, tone.g, tone.b, .75f), full ? 2 : 1.5f, 10);

            // 문양: 오행은 색 바탕 한자, 삼합·방합은 신수 그림
            var emblem = new Rect(r.x + 4, r.y + 4, r.height - 8, r.height - 8);
            if (kind == 0)
            {
                Fill(emblem, Color.Lerp(TileTones[index], Color.black, .1f), 8);
                Outline(emblem, new Color(1, 1, 1, .5f), 1.2f, 8);
                Label(emblem, "木火土金水"[index].ToString(), 19, Color.white, TextAnchor.MiddleCenter);
            }
            else
            {
                Fill(emblem, new Color(tone.r, tone.g, tone.b, .25f), 8);
                Outline(emblem, tone, 1.2f, 8);
                int result = (kind == 2 ? 16 : 12) + index;
                if (!DrawArt(Grow(emblem, -2), ArtPath(result, DivineTier), Color.white)) Label(emblem, Name(result).Substring(0, 1), 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            // 이름(위) + 칸 막대(아래), 오른쪽에 크게 모은 수/전체
            float tx = emblem.xMax + 7, countW = 40, tw = r.xMax - 6 - countW - tx;
            Label(new Rect(tx, r.y + 3, tw, 18), name, FitSize(name, 13, tw, FontStyle.Bold), Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            const float segGap = 2;
            float seg = (tw - segGap * (total - 1)) / total;
            for (int k = 0; k < total; k++)
            {
                var s = new Rect(tx + k * (seg + segGap), r.y + 25, seg, 7);
                Fill(s, new Color(1, 1, 1, .12f), 2);
                if (k < kinds) Fill(s, Color.Lerp(tone, Color.white, .15f), 2);
            }
            Label(new Rect(r.xMax - 6 - countW, r.y, countW, r.height), $"{kinds}/{total}", 16, full ? Gold : Cream, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        // ── 업적(2026-12-15 사용자 요청): 왼쪽 위 트로피 버튼(도감 오른쪽) → 업적 칸(2열 작은 카드).
        //    받을 보상이 있으면 버튼에 금색 점, 카드를 누르면 금전을 받는다. ──
        bool showAchievements;
        const float AchievementCardWidth = 178, AchievementCardHeight = 60, AchievementGap = 6, AchievementHead = 38;

        Rect AchievementsButton(Rect area) => new Rect(area.x + 10 + (44 + 8) * 2, area.y + 8, 44, 40);

        Rect AchievementsPanel(Rect area)
        {
            int rows = ((data.achievements?.Length ?? 0) + 1) / 2;
            return new Rect(area.x + 10, area.y + 56, AchievementCardWidth * 2 + AchievementGap + 20,
                AchievementHead + rows * (AchievementCardHeight + AchievementGap) + 6);
        }

        static void Trophy(Vector2 c, Color color)
        {
            Fill(new Rect(c.x - 8, c.y - 11, 16, 13), color, 5);
            Outline(new Rect(c.x - 13, c.y - 9, 8, 8), color, 2, 4);
            Outline(new Rect(c.x + 5, c.y - 9, 8, 8), color, 2, 4);
            Block(new Rect(c.x - 1.5f, c.y + 1, 3, 6), color);
            Fill(new Rect(c.x - 7, c.y + 6, 14, 5), color, 2);
        }

        void DrawAchievements(Rect area)
        {
            var list = data.achievements;
            if (list == null || list.Length == 0) return;
            var button = AchievementsButton(area);
            bool over = Hover(button);
            Fill(button, over || showAchievements ? new Color32(44, 58, 70, 240) : new Color32(16, 20, 28, 235), 8);
            Outline(button, showAchievements ? Gold : new Color(.92f, .79f, .51f, .35f), 1.5f, 8);
            Trophy(button.center, Gold);
            int ready = 0, done = 0;
            foreach (var a in list)
            {
                if (run.CanClaim(a)) ready++;
                if (run.rewarded != null && run.rewarded.Contains(a.id)) done++;
            }
            if (ready > 0)
            {
                float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 4);
                Fill(new Rect(button.xMax - 12, button.y - 3, 14, 14), new Color(Gold.r, Gold.g, Gold.b, .3f + .4f * pulse), 7);
                Fill(new Rect(button.xMax - 9, button.y, 8, 8), Gold, 4);
            }
            if (Hit(button)) { showAchievements = !showAchievements; if (showAchievements) showCombos = false; }
            if (!showAchievements) return;

            var panel = AchievementsPanel(area);
            Fill(panel, new Color(.05f, .07f, .10f, .95f), 10);
            Outline(panel, new Color(.92f, .79f, .51f, .45f), 1.5f, 10);
            Trophy(new Vector2(panel.x + 24, panel.y + 20), Gold);
            Label(new Rect(panel.x + 42, panel.y + 4, 160, 30), $"업적  <color=#9AA0A6>{done}/{list.Length}</color>", 16, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(panel.xMax - 150, panel.y + 4, 136, 30), $"◎ {run.gold}", 15, new Color32(245, 215, 110, 255), TextAnchor.MiddleRight, FontStyle.Bold);
            for (int i = 0; i < list.Length; i++)
            {
                float x = panel.x + 10 + i % 2 * (AchievementCardWidth + AchievementGap);
                float y = panel.y + AchievementHead + i / 2 * (AchievementCardHeight + AchievementGap);
                AchievementCard(new Rect(x, y, AchievementCardWidth, AchievementCardHeight), list[i]);
            }
        }

        // 작은 카드: 문양 | 이름 / 목표 · 진행 / 막대 + 보상(받을 수 있으면 '받기', 받았으면 ✔). 받을 수 있으면 카드 전체를 누른다.
        void AchievementCard(Rect r, DefenseData.Achievement a)
        {
            bool claim = run.CanClaim(a), done = run.rewarded != null && run.rewarded.Contains(a.id);
            run.AchievementProgress(a, data, out int now, out int goal);
            if (claim || done) now = goal;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3 + r.y * .03f);
            if (claim) Fill(Grow(r, 3), new Color(Gold.r, Gold.g, Gold.b, .12f + .14f * pulse), 11);
            Fill(r, claim && Hover(r) ? new Color(.14f, .17f, .22f, .97f) : done ? new Color(.06f, .09f, .10f, .9f) : new Color(.08f, .11f, .16f, .95f), 9);
            Outline(r, claim ? Gold : done ? new Color(.55f, .85f, .55f, .55f) : new Color(1, 1, 1, .12f), claim ? 2 : 1.2f, 9);

            var icon = new Rect(r.x + 6, r.y + 8, 42, 42);
            AchievementIcon(icon, a, done);
            float tx = icon.xMax + 7, tw = r.xMax - 6 - tx;
            Label(new Rect(tx, r.y + 3, tw, 18), a.name, FitSize(a.name, 13, tw, FontStyle.Bold), done ? Muted : Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            string goalText = $"{a.goal} {Mathf.Min(now, goal)}/{goal}";
            Label(new Rect(tx, r.y + 21, tw, 15), goalText, FitSize(goalText, 11, tw, FontStyle.Normal), done ? Muted : Cream);
            // 진행 막대 + 보상
            var pill = new Rect(r.xMax - 56, r.y + 37, 50, 19);
            var bar = new Rect(tx, r.y + 43, pill.x - 6 - tx, 7);
            Fill(bar, new Color(1, 1, 1, .10f), 3);
            Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(goal > 0 ? (float)now / goal : 0), bar.height), done ? new Color(.55f, .85f, .55f, .8f) : Gold, 3);
            if (done) Label(pill, "✔", 15, new Color(.6f, .88f, .6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            else if (claim)
            {
                Fill(pill, new Color32(228, 199, 135, 255), 9, Vertical);
                Outline(pill, new Color32(176, 140, 80, 255), 1.2f, 9);
                Label(pill, "받기", 12, new Color32(42, 33, 20, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            else
            {
                Fill(pill, new Color(.96f, .84f, .43f, .14f), 9);
                Outline(pill, new Color(.96f, .84f, .43f, .7f), 1, 9);
                Label(pill, $"◎{a.gold}", 11, new Color32(245, 215, 110, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            if (claim && Hit(r) && run.Claim(a))
            {
                Notify($"업적 · {a.name} · ◎ +{a.gold}", false);
                Save();
            }
        }

        // 업적 문양: 동물 조건은 그 동물 그림, 신수 조건은 신수 그림, 나머지는 기호
        void AchievementIcon(Rect r, DefenseData.Achievement a, bool done)
        {
            Color shade = done ? new Color(.6f, .6f, .62f, .8f) : Color.white;
            Fill(r, new Color(.92f, .79f, .51f, done ? .05f : .10f), r.width / 2);
            string glyph = null;
            switch (a.kind)
            {
                case "elements":
                    for (int e = 0; e < 5; e++)
                    {
                        float angle = e / 5f * Mathf.PI * 2;
                        var p = r.center + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * 12;
                        Fill(new Rect(p.x - 5, p.y - 5, 10, 10), Color.Lerp(Tones[e], Color.white, done ? .5f : .2f), 5);
                    }
                    return;
                case "trio": case "season": case "divine":
                    if (DrawArt(Grow(r, -3), ArtPath(a.kind == "season" ? 16 : 12, DivineTier), shade)) return;
                    glyph = "神"; break;
                case "gold": glyph = "◎"; break;
                case "wave": glyph = "⚔"; break;
                case "kills": glyph = "☠"; break;
                case "bounty": SkullAndBones(r.center, done ? Muted : Gold); return;
                case "summon": glyph = "✦"; break;
                case "lanes": glyph = "☯"; break;
                case "level": glyph = "Lv"; break;
                case "any":
                    if (DrawArt(Grow(r, -3), ArtPath(a.members != null && a.members.Length > 0 ? a.members[0] : 4, Mathf.Clamp(a.tier, 0, 3)), shade)) return;
                    break;
                default:
                    if (a.members != null && a.members.Length > 0)
                    {
                        // 두 동물이면 둘을 겹쳐, 셋 이상이면 첫 동물 + 남은 수
                        int tier = Mathf.Clamp(a.tier, 0, 3);
                        if (a.members.Length == 2)
                        {
                            DrawArt(new Rect(r.x - 2, r.y + 6, r.width * .62f, r.height * .62f), ArtPath(a.members[0], tier), shade);
                            DrawArt(new Rect(r.xMax - r.width * .62f + 2, r.y + 2, r.width * .62f, r.height * .62f), ArtPath(a.members[1], tier), shade);
                            return;
                        }
                        DrawArt(Grow(r, -3), ArtPath(a.members[0], tier), shade);
                        if (a.members.Length > 2)
                            Label(new Rect(r.xMax - 22, r.yMax - 15, 26, 15), $"+{a.members.Length - 1}", 10, Gold, TextAnchor.MiddleRight, FontStyle.Bold);
                        return;
                    }
                    break;
            }
            if (glyph != null) Label(r, glyph, 22, done ? Muted : Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        }
    }
}
