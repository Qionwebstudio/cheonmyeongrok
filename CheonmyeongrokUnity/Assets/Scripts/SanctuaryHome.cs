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
        // 생년월일 입력에서 '취소'로 돌아갈 화면(홈의 '명식 바꾸기'로 왔으면 홈, 풀이의 '다시 입력'이면 풀이)
        View birthBack = View.Reading;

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

        // ── 생년월일 입력(2026-12-15 사용자 요청으로 −·+ 대신 돌림판): 년·월·일·시 네 돌림판을 위아래로 끌거나(손을 떼면 관성으로 더 돌고
        //    가장 가까운 칸에 붙는다) 휠·위아래 칸 누르기로 고른다. 돌림판이 움직이는 동안 오른쪽 명식의 그 기둥(년 → 연주 …)도
        //    같은 방향으로 미끄러지며 다음 기둥으로 바뀐다. '시간 모름'은 켜고 끄는 단추, '전체 리셋'은 처음 값(2000-01-01, 시 모름)으로. ──
        const float WheelItem = 58;
        int wheelDrag = -1, birthLastHour = 6;
        float wheelDragY, wheelDragAt, wheelMoved;
        readonly float[] wheelOffset = new float[4], wheelVelocity = new float[4];
        readonly float[] pillarSlide = new float[4];
        readonly int[] pillarNeighbor = new int[4];

        void DrawBirth()
        {
            if (draft == null)
            {
                draft = profile != null
                    ? new Profile { year = profile.year, month = profile.month, day = profile.day, hour = profile.hour }
                    : new Profile { year = 2000, month = 1, day = 1, hour = -1 };
                if (draft.hour >= 0) birthLastHour = draft.hour;
                ResetWheels();
            }
            FrontTitle(34, "나의 명식");
            Label(new Rect(0, 112, Width, 26), "생년월일 · 태어난 시", 17, Cream, TextAnchor.MiddleCenter);

            var left = new Rect(Width / 2 - 600, 160, 560, 460);
            FrontPanel(left);
            // 돌림판 네 개: 년(넓게) · 월 · 일 · 시(넓게)
            float[] widths = { 140, 100, 100, 140 };
            float x = left.x + 30, top = left.y + 52, drumHeight = WheelItem * 5;
            AnimateWheels();
            for (int i = 0; i < 4; i++)
            {
                var col = new Rect(x, top, widths[i], drumHeight);
                Label(new Rect(col.x, left.y + 14, col.width, 32), "년월일시"[i].ToString(), 22, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                DrawWheel(col, i);
                x += widths[i] + 6;
            }
            // 아래 단추: 시간 모름(켜짐 = 금빛) · 전체 리셋
            var unknown = new Rect(left.x + 30, left.yMax - 72, 240, 50);
            bool noHour = draft.hour < 0;
            if (noHour ? GoldButton(unknown, "시간 모름", 20) : DarkButton(unknown, "시간 모름", 20))
            {
                if (noHour) draft.hour = birthLastHour;
                else { birthLastHour = draft.hour; draft.hour = -1; }
                wheelOffset[3] = wheelVelocity[3] = 0;
            }
            if (DarkButton(new Rect(left.xMax - 270, left.yMax - 72, 240, 50), "전체 리셋", 20))
            {
                draft = new Profile { year = 2000, month = 1, day = 1, hour = -1 };
                birthLastHour = 6;
                ResetWheels();
            }

            // 오른쪽: 지금 고른 날로 세운 명식(돌림판과 함께 미끄러지며 바뀐다)
            var right = new Rect(Width / 2 + 40, 160, 560, 460);
            FrontPanel(right);
            var pillars = draft.Pillars;
            for (int i = 0; i < 4; i++)
            {
                float f = wheelOffset[i] / WheelItem;
                pillarSlide[i] = f;
                pillarNeighbor[i] = Mathf.Abs(f) > .002f ? NeighborPillar(i, f > 0 ? -1 : 1) : int.MinValue;
            }
            DrawPillars(new Rect(right.x + 26, right.y + 22, right.width - 52, 330), pillars, pillarSlide, pillarNeighbor);
            int animal = Branch(pillars[0]);
            var art = new Rect(right.x + 150, right.yMax - 96, 76, 76);
            if (!DrawArt(art, ArtPath(animal, 0), Color.white)) Placeholder(art, AnimalNames[animal].Substring(0, 1), Tones[BranchElements[animal]]);
            Label(new Rect(art.xMax + 12, art.y, 240, art.height), $"{AnimalNames[animal]}띠", 26, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);

            float by = 652;
            if (profile != null && DarkButton(new Rect(Width / 2 - 250, by, 220, 64), "취소"))
            {
                draft = null;
                if (birthBack == View.Home) EnterHome(false); else view = View.Reading;
                return;
            }
            var ok = profile != null ? new Rect(Width / 2 + 30, by, 220, 64) : new Rect(Width / 2 - 140, by, 280, 64);
            if (GoldButton(ok, "✦ 명식 세우기"))
            {
                profile = draft;
                draft = null;
                SaveProfile();
                view = View.Reading;
            }
        }

        void ResetWheels()
        {
            wheelDrag = -1;
            for (int i = 0; i < 4; i++) wheelOffset[i] = wheelVelocity[i] = 0;
        }

        // 돌림판 값 한 칸 옮기기(0 년·1 월·2 일·3 시). 년은 끝에서 멈추고(0 반환), 월·일·시는 돌아 넘어간다.
        int WheelStep(int i, int d)
        {
            switch (i)
            {
                case 0:
                    int year = Mathf.Clamp(draft.year + d, Saju.MinYear, Saju.MaxYear);
                    if (year == draft.year) return 0;
                    draft.year = year;
                    break;
                case 1: draft.month = (draft.month - 1 + d + 120) % 12 + 1; break;
                case 2:
                    int days = Saju.DaysIn(draft.year, draft.month);
                    draft.day = (draft.day - 1 + d + days * 10) % days + 1;
                    break;
                default:
                    if (draft.hour < 0) draft.hour = birthLastHour;
                    draft.hour = (draft.hour + d + 120) % 12;
                    birthLastHour = draft.hour;
                    break;
            }
            draft.day = Mathf.Min(draft.day, Saju.DaysIn(draft.year, draft.month));
            return d;
        }

        // 돌림판 i에서 지금 값보다 k칸 떨어진 값의 글자(범위 밖이면 null). 시는 아래 작은 글자로 시각.
        string WheelText(int i, int k, out string sub)
        {
            sub = null;
            switch (i)
            {
                case 0:
                    int year = draft.year + k;
                    return year < Saju.MinYear || year > Saju.MaxYear ? null : year.ToString();
                case 1: return ((draft.month - 1 + k + 120) % 12 + 1).ToString();
                case 2:
                    int days = Saju.DaysIn(draft.year, draft.month);
                    return ((draft.day - 1 + k + days * 10) % days + 1).ToString();
                default:
                    int h = ((draft.hour < 0 ? birthLastHour : draft.hour) + k + 120) % 12;
                    sub = $"{(h * 2 + 23) % 24:00}:30~{(h * 2 + 1) % 24:00}:30";   // 한국식 시진(子시 23:30~01:30)
                    return $"{BranchNames[h]}시";
            }
        }

        // 돌림판 i를 dir칸 옮겼을 때의 그 기둥(없으면 int.MinValue). 오른쪽 기둥이 미끄러질 때 들어오는 기둥.
        int NeighborPillar(int i, int dir)
        {
            if (i == 3 && draft.hour < 0) return int.MinValue;
            int year = draft.year, month = draft.month, day = draft.day, hour = draft.hour, lastHour = birthLastHour;
            int moved = WheelStep(i, dir);
            int card = moved == 0 ? int.MinValue : draft.Pillars[i];
            draft.year = year; draft.month = month; draft.day = day; draft.hour = hour; birthLastHour = lastHour;
            return card;
        }

        // 끌던 손을 뗀 돌림판: 관성으로 돌다가(점점 느려짐) 가장 가까운 칸으로 부드럽게 붙는다. 그리는 프레임에만 진행.
        void AnimateWheels()
        {
            if (Event.current.type != EventType.Repaint) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            for (int i = 0; i < 4; i++)
            {
                if (i == wheelDrag) continue;
                if (Mathf.Abs(wheelVelocity[i]) > 60)
                {
                    wheelOffset[i] += wheelVelocity[i] * dt;
                    wheelVelocity[i] *= Mathf.Exp(-4.5f * dt);
                    NormalizeWheel(i);
                }
                else
                {
                    wheelVelocity[i] = 0;
                    wheelOffset[i] = Mathf.Lerp(wheelOffset[i], 0, 1 - Mathf.Exp(-14 * dt));
                    if (Mathf.Abs(wheelOffset[i]) < .3f) wheelOffset[i] = 0;
                }
            }
        }

        // 밀린 거리가 반 칸을 넘으면 값을 한 칸 옮기고 그만큼 되돌린다. 년의 끝에서는 더 밀리지 않게(고무줄처럼 조금만).
        void NormalizeWheel(int i)
        {
            while (wheelOffset[i] > WheelItem / 2)
            {
                if (WheelStep(i, -1) == 0) { wheelOffset[i] = Mathf.Min(wheelOffset[i], WheelItem * .35f); wheelVelocity[i] = 0; break; }
                wheelOffset[i] -= WheelItem;
            }
            while (wheelOffset[i] < -WheelItem / 2)
            {
                if (WheelStep(i, 1) == 0) { wheelOffset[i] = Mathf.Max(wheelOffset[i], -WheelItem * .35f); wheelVelocity[i] = 0; break; }
                wheelOffset[i] += WheelItem;
            }
        }

        // 돌림판 하나: 가운데 금테 띠가 고른 값, 위아래로 멀어질수록 작고 흐리게. 끌기·휠·위아래 칸 누르기.
        void DrawWheel(Rect col, int i)
        {
            Fill(col, new Color(0, 0, 0, .35f), 14);
            Outline(col, new Color(1, 1, 1, .14f), 1, 14);
            var band = new Rect(col.x + 4, col.center.y - WheelItem / 2, col.width - 8, WheelItem);
            Fill(band, new Color(Gold.r, Gold.g, Gold.b, .12f), 10);
            Outline(band, new Color(Gold.r, Gold.g, Gold.b, .6f), 1.5f, 10);
            bool noHour = i == 3 && draft.hour < 0;

            GUI.BeginClip(col);
            float cy = col.height / 2;
            for (int k = -3; k <= 3; k++)
            {
                float y = cy + k * WheelItem + wheelOffset[i];
                float dist = Mathf.Abs(y - cy) / WheelItem;
                if (dist > 2.7f) continue;
                string value = WheelText(i, k, out string sub);
                if (value == null) continue;
                float near = Mathf.Clamp01(1 - dist / 2.5f);
                float alpha = (.15f + .85f * near * near) * (noHour ? .3f : 1);
                int size = Mathf.RoundToInt(Mathf.Lerp(16, 30, near));
                var c = dist < .5f ? Paper : Cream;
                if (sub == null) Label(new Rect(0, y - WheelItem / 2, col.width, WheelItem), value, size, new Color(c.r, c.g, c.b, alpha), TextAnchor.MiddleCenter, FontStyle.Bold);
                else
                {
                    Label(new Rect(0, y - WheelItem / 2 + 2, col.width, WheelItem * .62f), value, size, new Color(c.r, c.g, c.b, alpha), TextAnchor.MiddleCenter, FontStyle.Bold);
                    Label(new Rect(0, y + WheelItem * .1f, col.width, WheelItem * .34f), sub, 11, new Color(Muted.r, Muted.g, Muted.b, alpha), TextAnchor.MiddleCenter);
                }
            }
            GUI.EndClip();
            if (noHour)
            {
                Fill(Grow(band, -2), new Color(.05f, .07f, .11f, .95f), 9);
                Label(band, "모름", 24, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            // 입력: 누르면 잡고, 끌면 따라 돌고(속도 기억), 떼면 관성. 거의 안 움직이고 떼면 누른 칸(위·아래)으로 옮긴다.
            var e = Event.current;
            if (e.type == EventType.MouseDown && GUI.enabled && col.Contains(e.mousePosition))
            {
                wheelDrag = i; wheelDragY = e.mousePosition.y; wheelDragAt = Time.unscaledTime; wheelMoved = 0;
                wheelVelocity[i] = 0;
                if (noHour) { draft.hour = birthLastHour; }
                e.Use();
            }
            else if (wheelDrag == i && e.type == EventType.MouseDrag)
            {
                float delta = e.mousePosition.y - wheelDragY, dt = Mathf.Max(Time.unscaledTime - wheelDragAt, .008f);
                wheelDragY = e.mousePosition.y; wheelDragAt = Time.unscaledTime;
                wheelMoved += Mathf.Abs(delta);
                wheelOffset[i] += delta;
                wheelVelocity[i] = Mathf.Lerp(wheelVelocity[i], delta / dt, .5f);
                NormalizeWheel(i);
                e.Use();
            }
            else if (wheelDrag == i && e.rawType == EventType.MouseUp)
            {
                wheelDrag = -1;
                if (wheelMoved < 6)
                {
                    wheelVelocity[i] = 0;
                    int k = Mathf.RoundToInt((e.mousePosition.y - col.center.y) / WheelItem);
                    if (k != 0 && !noHour) { WheelStep(i, k); wheelOffset[i] += k * WheelItem; }
                }
                else if (Time.unscaledTime - wheelDragAt > .12f) wheelVelocity[i] = 0;   // 멈췄다가 뗐으면 관성 없음
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel && col.Contains(e.mousePosition))
            {
                int k = e.delta.y > 0 ? 1 : -1;
                if (WheelStep(i, k) != 0) wheelOffset[i] += k * WheelItem;
                e.Use();
            }
        }

        // 명식 네 기둥(명식판과 같은 칸 모양). 시주를 모르면 빈 칸에 '?'.
        // slide[i](−0.5~0.5칸)가 있으면 그 기둥을 그만큼 위아래로 밀고, 비는 쪽에서 neighbor[i] 기둥이 미끄러져 들어온다(생년월일 돌림판과 함께).
        void DrawPillars(Rect r, int[] pillars, float[] slide = null, int[] neighbor = null)
        {
            const float gap = 12, head = 34;
            float cw = (r.width - gap * 3) / 4;
            for (int i = 0; i < 4; i++)
            {
                float x = r.x + i * (cw + gap);
                Label(new Rect(x, r.y, cw, head - 4), Pillars[i], 18, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                var area = new Rect(x, r.y + head, cw, r.height - head);
                float f = slide != null ? slide[i] : 0;
                if (Mathf.Abs(f) < .002f) { PillarTiles(area, pillars[i]); continue; }
                const float pad = 4, spacing = 16;
                float shift = f * (area.height + spacing);
                GUI.BeginClip(new Rect(area.x - pad, area.y - pad, area.width + pad * 2, area.height + pad * 2));
                var local = new Rect(pad, pad, area.width, area.height);
                PillarTiles(new Rect(local.x, local.y + shift, local.width, local.height), pillars[i]);
                if (neighbor != null && neighbor[i] != int.MinValue)
                    PillarTiles(new Rect(local.x, local.y + shift - Mathf.Sign(f) * (area.height + spacing), local.width, local.height), neighbor[i]);
                GUI.EndClip();
            }
        }

        // 한 기둥의 천간(위)·지지(아래) 두 칸. area = 두 칸을 합친 자리.
        void PillarTiles(Rect area, int card)
        {
            const float gap = 12;
            float cw = area.width, th = (area.height - gap) / 2;
            var top = new Rect(area.x, area.y, cw, th);
            var bottom = new Rect(area.x, top.yMax + gap, cw, th);
            if (card < 0)
            {
                foreach (var tile in new[] { top, bottom })
                {
                    Fill(tile, new Color(0, 0, 0, .3f), 9);
                    Outline(tile, new Color(1, 1, 1, .16f), 1.5f, 9);
                    Label(tile, "?", 40, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                return;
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
            if (DarkButton(new Rect(Width / 2 - 250, by, 220, 64), "다시 입력")) { draft = null; birthBack = View.Reading; view = View.Birth; }
            if (GoldButton(new Rect(Width / 2 + 30, by, 220, 64), "홈으로")) EnterHome(false);
        }

        // ── 홈 화면: 제목 + 메뉴 + 내 명식 카드 + 아래쪽 십이지 새끼 행렬 ──
        void DrawHome()
        {
            bool on = GUI.enabled;
            GUI.enabled = on && !confirmNewRun;
            float t = Time.unscaledTime, cx = Width / 2;

            // 제목(2026-12-15 사용자 결정으로 게임 이름 8자 디펜스): 八字(금빛, 살짝 숨 쉼) + 8자 디펜스
            float glow = .5f + .5f * Mathf.Sin(t * 1.6f);
            Fill(new Rect(cx - 260, 52, 520, 150), new Color(Gold.r, Gold.g, Gold.b, .05f + .05f * glow), 75);
            Label(new Rect(4, 58, Width, 120), "八字", 100, new Color(0, 0, 0, .6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(0, 52, Width, 120), "八字", 100, Color.Lerp(Gold, new Color(1, .95f, .8f), .25f * glow), TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(0, 172, Width, 36), "8자 디펜스", 24, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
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
                // 명식 바꾸기(2026-12-15 사용자 요청): 카드 바로 아래. 생년월일 입력으로 가고, 취소하면 홈으로 돌아온다.
                // 진행 중인 원정에는 영향이 없고, 띠 새끼 선물은 다음 새 원정부터 바뀐 띠로 받는다.
                if (DarkButton(new Rect(card.x, card.yMax + 10, card.width, 48), "명식 바꾸기", 18)) { draft = null; birthBack = View.Home; view = View.Birth; }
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


        // ── 재화 아이콘(2026-12-15 사용자 요청): 금전 = 엽전, 소울 = 혼불(작은 넋), 정수 = 보라 보석. c는 가운데, s는 반지름 정도 ──
        static readonly Color CoinGold = new Color32(245, 208, 96, 255), CoinRim = new Color32(168, 118, 36, 255);
        static readonly Color SoulBlue = new Color32(140, 214, 255, 255), GemPurple = new Color32(168, 96, 236, 255);

        static void GoldIcon(Vector2 c, float s)
        {
            Fill(new Rect(c.x - s, c.y - s, s * 2, s * 2), CoinRim, s);
            Fill(new Rect(c.x - s + 1.5f, c.y - s + 1.5f, s * 2 - 3, s * 2 - 3), CoinGold, s - 1.5f);
            Outline(new Rect(c.x - s * .62f, c.y - s * .62f, s * 1.24f, s * 1.24f), new Color(CoinRim.r, CoinRim.g, CoinRim.b, .7f), 1, s * .62f);
            float h = s * .34f;
            Fill(new Rect(c.x - h, c.y - h, h * 2, h * 2), new Color32(60, 40, 16, 255), 1);   // 엽전 네모 구멍
        }

        static void SoulIcon(Vector2 c, float s)
        {
            // 위로 꼬리가 휘어 오르는 혼불 + 두 눈
            Fill(new Rect(c.x - s * 1.4f, c.y - s * 1.4f, s * 2.8f, s * 2.8f), new Color(SoulBlue.r, SoulBlue.g, SoulBlue.b, .18f), s * 1.4f);
            Fill(new Rect(c.x + s * .15f, c.y - s * 1.25f, s * .5f, s * .5f), SoulBlue, s * .25f);
            Fill(new Rect(c.x - s * .1f, c.y - s * .95f, s * .8f, s * .8f), SoulBlue, s * .4f);
            Fill(new Rect(c.x - s * .55f, c.y - s * .55f, s * 1.2f, s * 1.2f), SoulBlue, s * .6f);
            Fill(new Rect(c.x - s * .85f, c.y - s * .2f, s * 1.7f, s * 1.2f), SoulBlue, s * .6f);
            Fill(new Rect(c.x - s * .45f, c.y + s * .05f, s * .28f, s * .36f), new Color32(30, 50, 80, 255), s * .14f);
            Fill(new Rect(c.x + s * .17f, c.y + s * .05f, s * .28f, s * .36f), new Color32(30, 50, 80, 255), s * .14f);
        }

        static void EssenceIcon(Vector2 c, float s)
        {
            if (Event.current.type != EventType.Repaint) return;
            // 45도 돌린 네모(마름모) 보석 + 왼쪽 위 밝은 면
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, 45), Vector3.one) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);
            float h = s * .82f;
            Fill(new Rect(c.x - h - 1, c.y - h - 1, h * 2 + 2, h * 2 + 2), new Color32(70, 30, 110, 255), 2);
            Fill(new Rect(c.x - h, c.y - h, h * 2, h * 2), GemPurple, 2);
            Fill(new Rect(c.x - h, c.y - h, h, h), new Color32(214, 170, 255, 255), 1.5f);
            Fill(new Rect(c.x - h * .3f, c.y - h * .3f, h * .6f, h * .6f), new Color(1, 1, 1, .35f), 1);
            GUI.matrix = old;
        }

        // 정보줄 한 칸: 아이콘(0 금전·1 성문·2 소울·3 정수·4 처치) + 숫자를 칸 가운데에
        void HudCell(Rect r, int icon, string value)
        {
            text.fontSize = 18;
            text.fontStyle = FontStyle.Bold;
            float tw = text.CalcSize(new GUIContent(value)).x;
            const float iw = 20, gap = 6;
            float x0 = r.center.x - (iw + gap + tw) / 2;
            var c = new Vector2(x0 + iw / 2, r.center.y);
            switch (icon)
            {
                case 0: GoldIcon(c, 9); break;
                case 1: Label(new Rect(x0 - 2, r.y, iw + 4, r.height), "♥", 18, new Color32(232, 118, 106, 255), TextAnchor.MiddleCenter, FontStyle.Bold); break;
                case 2: SoulIcon(c, 8); break;
                case 3: EssenceIcon(c, 8); break;
                default: Label(new Rect(x0 - 2, r.y, iw + 4, r.height), "☠", 18, new Color32(184, 192, 200, 255), TextAnchor.MiddleCenter, FontStyle.Bold); break;
            }
            Label(new Rect(x0 + iw + gap, r.y, tw + 6, r.height), value, 18, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        // ── 조합 시너지 현황(롤토체스식, 2026-12-15 사용자 요청): 오행·삼합·방합 중 한 종이라도 모이면(효과가 켜지지 않았어도)
        //    오른쪽 위 통계 버튼 바로 아래에 '조합 시너지' 제목을 단 한 창으로 묶어 보인다. 효과가 켜진 줄은 밝게, 아직이면 어둡게. 켜진 줄부터, 많이 모은 순.
        //    줄 = 문양(오행 한자 / 신수 그림) | 위: 이름 · 효과(켜진 단계 금색) / 아래: 단계 묶음 막대 · 모은 수/전체. 창을 누르면 조합 시너지 표를 연다. ──
        // 폭: 일시정지 버튼 왼쪽 끝 ~ 통계 버튼 오른쪽 끝(2026-12-15 사용자 요청: 일시정지 칸 왼쪽을 넘지 않게)
        static float TrackerWidth => Width - 10 - PauseRect.x;
        const float TrackerHead = 20, TrackerHeight = 30;
        // 줄 정보: x = 0 오행·1 삼합·2 방합, y = 오행 번호나 조합 번호
        readonly List<Vector2Int> tracked = new List<Vector2Int>();
        // 이번 프레임에 현황이 보였는지(연습 칸이 그 왼쪽으로 비켜 선다)
        bool trackerShown;
        Rect trackerRect;

        int TrackedKinds(Vector2Int t) => t.x == 0 ? synergyKinds[t.y] : t.x == 1 ? trioKinds[t.y] : seasonKinds[t.y];
        bool TrackedOn(Vector2Int t) => t.x == 0
            ? data.elementSynergy != null && t.y < data.elementSynergy.Length && SynergyNow(data.elementSynergy[t.y].values, synergyKinds[t.y]) > 0
            : SynergyNow(t.x == 1 ? data.trioSynergy : data.seasonSynergy, TrackedKinds(t)) > 0;

        void DrawSynergyTracker(Rect area)
        {
            trackerShown = false;
            if (showSynergy || showStats || run.FortunePending) return;
            SynergyCounts();
            tracked.Clear();
            for (int e = 0; e < 5; e++) if (synergyKinds[e] > 0) tracked.Add(new Vector2Int(0, e));
            for (int g = 0; g < 4; g++) if (trioKinds[g] > 0) tracked.Add(new Vector2Int(1, g));
            for (int g = 0; g < 4; g++) if (seasonKinds[g] > 0) tracked.Add(new Vector2Int(2, g));
            if (tracked.Count == 0) return;
            trackerShown = true;
            // 켜진 줄 먼저, 그다음 많이 모은 순(같으면 원래 순서)
            for (int i = 1; i < tracked.Count; i++)
                for (int j = i; j > 0 && TrackerRank(tracked[j]) > TrackerRank(tracked[j - 1]); j--)
                    (tracked[j], tracked[j - 1]) = (tracked[j - 1], tracked[j]);

            // 통계 버튼 오른쪽 끝에 맞춰 바로 아래. 라운드 시작 해골과 겹치면 그 아래로 내린다. 화면 아래쪽을 넘는 줄은 뺀다.
            var stats = StatsButton(area);
            var skull = run.Editable && run.beasts.Count > 0 ? Grow(SkullRect(area), 4) : new Rect();
            var panel = new Rect(stats.xMax - TrackerWidth, stats.yMax + 8, TrackerWidth, 0);
            int rows = tracked.Count;
            panel.height = TrackerHead + rows * TrackerHeight + 4;
            if (skull.Overlaps(panel)) panel.y = skull.yMax + 4;
            while (rows > 1 && panel.y + TrackerHead + rows * TrackerHeight + 4 > area.yMax - 120) rows--;
            panel.height = TrackerHead + rows * TrackerHeight + 4;
            trackerRect = panel;

            bool over = Hover(panel);
            Fill(panel, over ? new Color(.08f, .11f, .16f, .94f) : new Color(.04f, .06f, .09f, .88f), 8);
            Outline(panel, new Color(.92f, .79f, .51f, over ? .7f : .4f), 1.5f, 8);
            Label(new Rect(panel.x + 8, panel.y + 2, panel.width - 16, 17), "조합 시너지", 11, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < rows; i++)
            {
                var t = tracked[i];
                TrackerRow(new Rect(panel.x + 4, panel.y + TrackerHead + i * TrackerHeight, panel.width - 8, TrackerHeight - 2), t.x, t.y, TrackedOn(t));
            }
            if (Hit(panel)) { showSynergy = true; showStats = false; }
        }

        int TrackerRank(Vector2Int t) => (TrackedOn(t) ? 100 : 0) + TrackedKinds(t);

        void TrackerRow(Rect r, int kind, int index, bool on)
        {
            int kinds, total;
            int[] values;
            string name, effect;
            Color tone;
            if (kind == 0)
            {
                kinds = synergyKinds[index]; total = KindsTotal(index, data); values = data.elementSynergy[index].values;
                name = "목화토금수"[index].ToString(); tone = Tones[index]; effect = SynergyKindName(data.elementSynergy[index].kind);
            }
            else
            {
                bool season = kind == 2;
                kinds = season ? seasonKinds[index] : trioKinds[index]; total = 3;
                values = season ? data.seasonSynergy : data.trioSynergy;
                name = Name((season ? 16 : 12) + index); tone = season ? SeasonTone : TrioTone; effect = season ? "체력" : "공격";
            }
            // 마지막 단계까지 켜지면 금빛으로 숨 쉰다.
            bool full = on && SynergyNow(values, kinds) >= values[values.Length - 1];
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3 + r.y * .05f);
            if (full) Fill(r, new Color(Gold.r, Gold.g, Gold.b, .08f + .10f * pulse), 6);
            else if (on) Fill(r, new Color(tone.r, tone.g, tone.b, .10f), 6);
            float dim = on ? 1 : .55f;

            // 문양: 오행은 색 바탕 한자, 삼합·방합은 신수 그림
            var emblem = new Rect(r.x + 2, r.y + (r.height - 20) / 2, 20, 20);
            if (kind == 0)
            {
                Fill(emblem, Color.Lerp(Color.Lerp(TileTones[index], Color.black, .1f), new Color(.15f, .16f, .18f), 1 - dim), 5);
                Outline(emblem, new Color(1, 1, 1, .5f * dim), 1.2f, 5);
                Label(emblem, "木火土金水"[index].ToString(), 11, new Color(1, 1, 1, .4f + .6f * dim), TextAnchor.MiddleCenter);
            }
            else
            {
                Fill(emblem, new Color(tone.r, tone.g, tone.b, .25f * dim), 5);
                Outline(emblem, new Color(tone.r, tone.g, tone.b, dim), 1.2f, 5);
                int result = (kind == 2 ? 16 : 12) + index;
                if (!DrawArt(Grow(emblem, -1), ArtPath(result, DivineTier), on ? Color.white : new Color(.6f, .6f, .62f, .8f)))
                    Label(emblem, Name(result).Substring(0, 1), 10, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            // 위: 이름(왼쪽) · 효과(오른쪽, 단계마다 숫자, 켜진 단계 금색)
            float tx = emblem.xMax + 5, rx = r.xMax - 2;
            text.fontSize = 11; text.fontStyle = FontStyle.Bold;
            float nameW = Mathf.Min(text.CalcSize(new GUIContent(name)).x + 3, 46);
            Label(new Rect(tx, r.y, nameW, 14), name, FitSize(name, 11, nameW, FontStyle.Bold), on ? Paper : Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            SynergyEffect(new Rect(tx + nameW + 3, r.y, rx - tx - nameW - 3, 14), effect, values, kinds, 10, TextAnchor.MiddleRight);
            // 아래: 켜지는 종 수마다 묶은 칸 막대 + 오른쪽 모은 수/전체
            const float countW = 24;
            SynergyBlocks(new Rect(tx + 1, r.y + 18, rx - tx - countW - 5, 6), kinds, total, values, tone, !on);
            Label(new Rect(rx - countW, r.y + 14, countW, 14), $"{kinds}/{total}", 10, full ? Gold : on ? Cream : Muted, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        // ── 업적(2026-12-15 사용자 요청): 왼쪽 위 트로피 버튼(도감 오른쪽) → 업적 칸(1열, 위아래로 끌거나 휠로 넘김).
        //    받을 보상이 있으면 버튼에 금색 점, '받기'를 누르면 금전. ──
        bool showAchievements;
        const float AchievementRowHeight = 100, AchievementGap = 8, AchievementHead = 40, AchievementWidth = 400, AchievementMaxHeight = 600;
        float achievementScroll, achievementDragY, achievementDragFrom;
        bool achievementDragging, achievementMoved;

        Rect AchievementsButton(Rect area) => new Rect(area.x + 10 + (44 + 8) * 2, area.y + 8, 44, 40);

        float AchievementContent => (data.achievements?.Length ?? 0) * (AchievementRowHeight + AchievementGap) + AchievementGap;

        Rect AchievementsPanel(Rect area) =>
            new Rect(area.x + 10, area.y + 56, AchievementWidth, Mathf.Min(AchievementMaxHeight, AchievementHead + AchievementContent));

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
            Fill(panel, new Color(.05f, .07f, .10f, .96f), 10);
            Outline(panel, new Color(.92f, .79f, .51f, .45f), 1.5f, 10);
            Trophy(new Vector2(panel.x + 24, panel.y + 21), Gold);
            Label(new Rect(panel.x + 42, panel.y + 5, 200, 30), $"업적  <color=#9AA0A6>{done}/{list.Length}</color>", 17, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            GoldIcon(new Vector2(panel.xMax - 90, panel.y + 20), 8);
            Label(new Rect(panel.xMax - 78, panel.y + 5, 64, 30), run.gold.ToString(), 16, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);

            // 목록: 휠이나 위아래 끌기(터치 포함)로 넘긴다. 짧게 누르면 '받기' 버튼이 눌린다(끌면 버튼은 눌리지 않음).
            var view = new Rect(panel.x + 4, panel.y + AchievementHead, panel.width - 8, panel.height - AchievementHead - 4);
            float content = AchievementContent, maxScroll = Mathf.Max(0, content - view.height);
            var e = Event.current;
            if (view.Contains(e.mousePosition))
            {
                if (e.type == EventType.ScrollWheel) { achievementScroll += e.delta.y * 30; e.Use(); }
                else if (e.type == EventType.MouseDown && e.button == 0)
                { achievementDragging = true; achievementMoved = false; achievementDragY = achievementDragFrom = e.mousePosition.y; }
            }
            if (achievementDragging)
            {
                if (e.type == EventType.MouseDrag)
                {
                    if (Mathf.Abs(e.mousePosition.y - achievementDragFrom) > 6) achievementMoved = true;
                    if (achievementMoved) { achievementScroll -= e.mousePosition.y - achievementDragY; e.Use(); }
                    achievementDragY = e.mousePosition.y;
                }
                else if (e.type == EventType.MouseUp)
                {
                    achievementDragging = false;
                    // 끌었으면 버튼이 눌리지 않게 이 손뗌을 먹는다.
                    if (achievementMoved) { GUIUtility.hotControl = 0; e.Use(); }
                }
            }
            achievementScroll = Mathf.Clamp(achievementScroll, 0, maxScroll);

            GUI.BeginClip(view);
            clipDepth++;
            float y = AchievementGap - achievementScroll;
            foreach (var a in list)
            {
                if (y > view.height) break;
                if (y + AchievementRowHeight > 0) AchievementRow(new Rect(6, y, view.width - 16, AchievementRowHeight), a, view.height);
                y += AchievementRowHeight + AchievementGap;
            }
            clipDepth--;
            GUI.EndClip();
            if (maxScroll > 0)
            {
                float thumb = Mathf.Max(28, view.height * view.height / content);
                float top = view.y + (view.height - thumb) * (achievementScroll / maxScroll);
                Fill(new Rect(view.xMax - 5, view.y, 3, view.height), new Color(1, 1, 1, .06f), 1.5f);
                Fill(new Rect(view.xMax - 5, top, 3, thumb), new Color(.92f, .79f, .51f, .6f), 1.5f);
            }
        }

        // 한 줄(1열): 문양 | 이름 · 목표 · 진행 / (동물 조건이면 종마다 초상화 + 모은 수, 아니면 진행 막대) | 보상 · 받기(또는 완료)
        void AchievementRow(Rect r, DefenseData.Achievement a, float viewHeight)
        {
            bool claim = run.CanClaim(a), done = run.rewarded != null && run.rewarded.Contains(a.id);
            run.AchievementProgress(a, data, out int now, out int goal);
            if (claim || done) now = goal;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3 + r.y * .03f);
            if (claim) Fill(Grow(r, 2), new Color(Gold.r, Gold.g, Gold.b, .12f + .14f * pulse), 12);
            Fill(r, done ? new Color(.06f, .09f, .10f, .92f) : new Color(.08f, .11f, .16f, .96f), 10);
            Outline(r, claim ? Gold : done ? new Color(.55f, .85f, .55f, .55f) : new Color(1, 1, 1, .12f), claim ? 2 : 1.2f, 10);

            var icon = new Rect(r.x + 8, r.y + 10, 46, 46);
            AchievementIcon(icon, a, done);
            float tx = icon.xMax + 10, right = r.xMax - 92, tw = right - tx;
            Label(new Rect(tx, r.y + 6, tw, 22), a.name, 16, done ? Muted : Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(tx, r.y + 28, tw, 18), $"{a.goal} · {Mathf.Min(now, goal)}/{goal}", 13, done ? Muted : Cream);

            bool members = (string.IsNullOrEmpty(a.kind) || a.kind == "own") && a.members != null && a.members.Length > 0;
            if (members)
            {
                // 종마다 초상화 + 모은 수(많으면 작게)
                float slot = a.members.Length > 6 ? 22 : 30, gap = a.members.Length > 6 ? 2 : 6;
                for (int k = 0; k < a.members.Length; k++)
                {
                    int s = a.members[k], have = run.AchievementHave(a, s);
                    bool enough = done || claim || have >= a.count;
                    Color tone = Tones[s < 12 ? BranchElements[s] : data.ElementOf(s)];
                    var box = new Rect(tx + k * (slot + gap), r.y + 50, slot, slot);
                    Fill(box, enough ? new Color(tone.r, tone.g, tone.b, .35f) : new Color(0, 0, 0, .35f), 6);
                    Outline(box, enough ? tone : new Color(1, 1, 1, .14f), enough ? 1.5f : 1, 6);
                    if (!DrawArt(Grow(box, -2), ArtPath(s, Mathf.Clamp(a.tier, 0, 3)), enough ? Color.white : new Color(.5f, .5f, .53f, .85f)))
                        Label(box, Name(s).Substring(0, 1), 12, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                    Label(new Rect(box.x - 4, box.yMax, slot + 8, 15), $"{Mathf.Min(have, a.count)}/{a.count}", 10, enough ? Gold : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
            }
            else
            {
                var bar = new Rect(tx, r.y + 62, tw, 10);
                Fill(bar, new Color(1, 1, 1, .10f), 4);
                Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(goal > 0 ? (float)now / goal : 0), bar.height), done ? new Color(.55f, .85f, .55f, .8f) : Gold, 4);
            }

            // 보상 칩 + 받기/완료
            var chip = new Rect(r.xMax - 84, r.y + 10, 76, 26);
            Fill(chip, new Color(.96f, .84f, .43f, .14f), 13);
            Outline(chip, new Color(.96f, .84f, .43f, .7f), 1, 13);
            GoldIcon(new Vector2(chip.x + 15, chip.center.y), 7);
            Label(new Rect(chip.x + 26, chip.y, chip.width - 30, chip.height), a.gold.ToString(), 14, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            var take = new Rect(r.xMax - 84, r.y + 46, 76, 42);
            if (done) Label(take, "✔ 완료", 14, new Color(.6f, .88f, .6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            else if (claim)
            {
                // 목록 창 밖으로 잘린 버튼은 누르지 않는다.
                bool visible = take.y >= 0 && take.yMax <= viewHeight;
                bool on = GUI.enabled;
                GUI.enabled = on && visible;
                if (GoldButton(take, "받기", 17) && run.Claim(a))
                {
                    Notify($"업적 · {a.name} · ◎ +{a.gold}", false);
                    Save();
                }
                GUI.enabled = on;
            }
            else Label(take, "진행 중", 12, Muted, TextAnchor.MiddleCenter);
        }

        // 업적 문양: 동물 조건은 그 동물 그림, 신수 조건은 신수 그림, 재화는 아이콘, 나머지는 기호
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
                        var p = r.center + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * 13;
                        Fill(new Rect(p.x - 5.5f, p.y - 5.5f, 11, 11), Color.Lerp(Tones[e], Color.white, done ? .5f : .2f), 5.5f);
                    }
                    return;
                case "trio": case "season": case "divine":
                    if (DrawArt(Grow(r, -3), ArtPath(a.kind == "season" ? 16 : 12, DivineTier), shade)) return;
                    glyph = "神"; break;
                case "gold": GoldIcon(r.center, 14); return;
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
                    if (a.members != null && a.members.Length > 0) { glyph = a.members.Length >= 12 ? "十二" : null; if (glyph == null) { Trophy(r.center, done ? Muted : Gold); return; } }
                    break;
            }
            if (glyph != null) Label(r, glyph, 22, done ? Muted : Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        }
    }
}
