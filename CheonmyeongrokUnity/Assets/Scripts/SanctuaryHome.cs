using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Cheonmyeongrok.DefenseRun;

namespace Cheonmyeongrok
{
    // 시작 화면(생년월일 → 내 명식 풀이 → 홈), 일시정지 창, 오른쪽 조합 시너지 현황(2026-12-15 사용자 요청).
    // 모두 전장(수정 동굴)과 같은 캐주얼 판타지풍: 동굴 배경 + 짙은 남색 반투명 판 + 금테 + 둥근 모서리 + 크림색 글자.
    // 규칙(명식 계산·띠 선물)은 Saju·DefenseRun에 있고, 여기서는 그리고 호출만 한다.
    public sealed partial class Sanctuary
    {
        enum View { Birth, Reading, Home, Maps, Game }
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
        // map: 맵 선택 화면에서 고른 맵(0–4). -1이면 저장된 판의 맵 그대로(이어하기).
        void EnterGame(bool practice, bool fresh, int map = -1)
        {
            practicing = practice;
            if (fresh) PlayerPrefs.DeleteKey(practice ? PracticeKey : SaveKey);
            run = LoadRun(practice ? PracticeKey : SaveKey);
            if (map >= 0) run.map = map;
            ResetBeastFx(fresh && !practice);
            selected = dragging = pendingTarget = pendingFodder = -1;
            paused = confirmQuit = confirmReset = codex = sajuGuide = false;
            elapsed = 0; notice = ""; speed = 1;
            view = View.Game;
            Save();
        }

        // ── 소환 연출(2026-12-17 사용자 요청): 전장에 새로 생기는 모든 동물은 소환 연출로 나타난다(TrackNewBeasts가 처음 보는 id에 건다).
        //    새 원정 시작: 빈 전장 → IntroDelay초 뒤 띠 선물 1마리가 소환되고 머리 위에 짧은 설명 → IntroUiAfter초 뒤 명식판·버튼이 나타난다. ──
        const float IntroDelay = 2f, IntroUiAfter = 1.2f, IntroCaption = 3.2f;
        readonly HashSet<int> knownBeasts = new HashSet<int>();
        float introAt = -100;
        int introBeast = -1;

        float IntroAge => Time.unscaledTime - introAt;
        // 명식판·버튼을 숨기는 동안(빈 전장 → 선물 소환 → 잠시 뒤)
        bool IntroHiding => run != null && IntroAge < IntroDelay + IntroUiAfter;

        // 판을 새로 읽었을 때: 이미 있는 동물은 연출 없이 둔다. intro면 그 동물(띠 선물)을 IntroDelay초 뒤에 소환한다.
        void ResetBeastFx(bool intro)
        {
            summonFx.Clear();
            evolveFx.Clear();
            knownBeasts.Clear();
            introBeast = -1;
            introAt = -100;
            if (run == null) return;
            foreach (var b in run.beasts) knownBeasts.Add(b.id);
            if (!intro) return;
            introAt = Time.unscaledTime;
            foreach (var b in run.beasts)
            {
                summonFx[b.id] = introAt + IntroDelay;   // 시각이 오기 전에는 그리지 않는다(빈 전장)
                if (introBeast < 0) introBeast = b.id;
            }
        }

        // 처음 보는 동물(소환·소환권·귀순·연습 소환·조합 결과 등)에 소환 연출을 건다.
        void TrackNewBeasts()
        {
            foreach (var b in run.beasts)
                if (knownBeasts.Add(b.id) && !summonFx.ContainsKey(b.id)) summonFx[b.id] = Time.unscaledTime;
        }

        // 띠 선물 머리 위 설명(소환된 뒤 잠깐)
        void DrawIntroCaption(Rect area)
        {
            float t = IntroAge - IntroDelay - .35f;
            if (t < 0 || t > IntroCaption || Event.current.type != EventType.Repaint) return;
            var gift = run.beasts.Find(b => b.id == introBeast);
            if (gift == null) return;
            float alpha = Mathf.Clamp01(t / .25f) * Mathf.Clamp01((IntroCaption - t) / .4f);
            var point = At(gift, area);
            float rise = (1 - Mathf.Clamp01(t / .3f)) * 12;
            string caption = $"{AnimalNames[gift.species]}띠 선물";
            text.fontSize = 17; text.fontStyle = FontStyle.Normal;
            float w = text.CalcSize(new GUIContent(caption)).x + 34;
            var r = new Rect(point.x - w / 2, point.y - Size(gift.species, gift.tier) * 1.05f - 40 + rise, w, 32);
            var keep = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            Fill(r, new Color32(92, 34, 22, 240), 16);
            Outline(r, ToastRim, 2, 16);
            Label(r, "✦ " + caption, 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            // 말풍선 꼬리
            Fill(new Rect(r.center.x - 5, r.yMax - 2, 10, 8), ToastRim, 2);
            GUI.color = keep;
        }

        void DrawFront()
        {
            FrontBackground();
            if (view == View.Birth) DrawBirth();
            else if (view == View.Reading) DrawReading();
            else if (view == View.Maps) DrawMaps();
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

        // ── 생년월일 입력(2026-12-15 사용자 요청으로 −·+ 대신 돌림판, 다시 보기 좋게 정리): 위에 고른 날을 한 줄로 크게 보여 주고,
        //    왼쪽 칸에 연도·월·일·시간 돌림판 카드 네 장(머리에 이름, 값에 단위, 가운데 금빛 띠가 고른 값, 위아래 ▲▼ 끌기 안내).
        //    위아래로 끌거나(손을 떼면 관성으로 더 돌고 가장 가까운 칸에 붙는다) 휠·위아래 칸 누르기로 고른다.
        //    돌림판이 움직이는 동안 오른쪽 명식의 그 기둥(연도 → 연주 …)도 같은 방향으로 미끄러지며 다음 기둥으로 바뀐다.
        //    아래 단추: '시간 모름'(켜고 끄기) · '전체 리셋'(2000-01-01, 시 모름). ──
        const float WheelItem = 58, WheelHead = 40;
        static readonly string[] WheelNames = { "연", "월", "일", "시" };   // 돌림판 카드 머리(2026-12-15 사용자 요청)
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
            // 고른 날 한 줄(양력)
            string when = $"양력 {draft.year}년 {draft.month}월 {draft.day}일 · " + (draft.hour < 0 ? "시간 모름" : $"{Branches[draft.hour]}시");
            Label(new Rect(0, 108, Width, 34), when, 22, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);

            var left = new Rect(Width / 2 - 600, 160, 560, 460);
            FrontPanel(left);
            float[] widths = { 150, 104, 104, 150 };
            float gap = (left.width - 40 - (widths[0] + widths[1] + widths[2] + widths[3])) / 3, x = left.x + 20, top = left.y + 20;
            AnimateWheels();
            for (int i = 0; i < 4; i++)
            {
                DrawWheel(new Rect(x, top, widths[i], WheelHead + WheelItem * 5), i);
                x += widths[i] + gap;
            }
            // 아래 단추: 시간 모름(켜짐 = 금빛, 동그라미 체크) · 전체 리셋
            var unknown = new Rect(left.x + 20, left.yMax - 74, 250, 54);
            bool noHour = draft.hour < 0;
            if (ToggleButton(unknown, "시간 모름", noHour))
            {
                if (noHour) draft.hour = birthLastHour;
                else { birthLastHour = draft.hour; draft.hour = -1; }
                wheelOffset[3] = wheelVelocity[3] = 0;
            }
            if (DarkButton(new Rect(left.xMax - 270, left.yMax - 74, 250, 54), "↺  전체 리셋", 20))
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
                readingScroll = readingVelocity = 0;
                SaveProfile();
                view = View.Reading;
            }
        }

        // 켜고 끄는 단추: 왼쪽 동그라미(켜지면 금빛 채움 + 체크), 켜지면 금테
        bool ToggleButton(Rect r, string caption, bool on)
        {
            bool over = Hover(r);
            Fill(r, on ? new Color(.30f, .23f, .10f, .96f) : over ? new Color(.12f, .17f, .24f, .96f) : new Color(.06f, .09f, .14f, .94f), r.height / 2);
            Outline(r, new Color(Gold.r, Gold.g, Gold.b, on || over ? 1 : .55f), on ? 2 : 1.5f, r.height / 2);
            var dot = new Rect(r.x + 18, r.center.y - 12, 24, 24);
            Fill(dot, on ? Gold : new Color(0, 0, 0, .35f), 12);
            Outline(dot, Gold, 1.5f, 12);
            if (on) Label(dot, "✓", 16, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(dot.xMax + 10, r.y, r.width - 70, r.height), caption, 20, on ? Gold : Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
            return Hit(r);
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
                    return $"{Branches[h]}시";   // 지지는 한자, '시'는 붙여 쓴다(2026-12-15 사용자 요청)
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

        // 돌림판 카드 하나: 머리(이름) + 돌림판(가운데 금빛 띠가 고른 값, 단위는 작게, 위아래로 멀어질수록 작고 흐리게, 위아래 끝은 어둡게 사라짐).
        // 끌기·휠·위아래 칸 누르기. 시간을 모르면 돌림판을 흐리게 하고 띠에 '모름'.
        void DrawWheel(Rect card, int i)
        {
            bool noHour = i == 3 && draft.hour < 0, active = wheelDrag == i || Mathf.Abs(wheelOffset[i]) > .5f;
            var cardFill = new Color(.03f, .045f, .075f, .92f);
            Fill(card, cardFill, 14);
            Outline(card, new Color(Gold.r, Gold.g, Gold.b, active ? .8f : .3f), active ? 2 : 1.2f, 14);
            // 머리: 이름(금빛) + 아래 얇은 줄
            Label(new Rect(card.x, card.y + 4, card.width, WheelHead - 8), WheelNames[i], 18, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            Block(new Rect(card.x + 12, card.y + WheelHead - 2, card.width - 24, 1), new Color(Gold.r, Gold.g, Gold.b, .25f));
            var col = new Rect(card.x, card.y + WheelHead, card.width, card.height - WheelHead);
            var band = new Rect(col.x + 6, col.center.y - WheelItem / 2, col.width - 12, WheelItem);
            Fill(Grow(band, 3), new Color(Gold.r, Gold.g, Gold.b, active ? .14f : .07f), 13);
            Fill(band, new Color(Gold.r, Gold.g, Gold.b, .13f), 10);
            Outline(band, new Color(Gold.r, Gold.g, Gold.b, .85f), 1.8f, 10);

            // 값 글자는 클립 없이 화면 좌표에 바로 그린다(클립 안에서 배율을 바꿔 그리면 글자가 밀리거나 사라졌다, 2026-12-15).
            // 대신 칸 밖으로 나갈 값은 그리지 않고, 그 경계에 가까울수록 투명하게 사라지게 한다.
            float cy = col.center.y;
            for (int k = -3; k <= 3; k++)
            {
                float y = cy + k * WheelItem + wheelOffset[i];
                float dist = Mathf.Abs(y - cy) / WheelItem;
                string value = WheelText(i, k, out string sub);
                if (value == null) continue;
                float limit = sub == null ? 2.3f : 2.05f;   // 글자(시는 아래 시각까지)가 칸 안에 들어오는 거리
                if (dist >= limit) continue;
                float near = Mathf.Clamp01(1 - dist / 2.5f);
                float alpha = (.12f + .88f * near * near) * Mathf.Clamp01((limit - dist) / .35f) * (noHour ? .3f : 1);
                int size = Mathf.RoundToInt(Mathf.Lerp(16, 30, near));
                var c = dist < .5f ? Paper : Cream;
                var color = new Color(c.r, c.g, c.b, alpha);
                if (sub == null) Label(new Rect(col.x, y - WheelItem / 2, col.width, WheelItem), value, size, color, TextAnchor.MiddleCenter, FontStyle.Bold);
                else
                {
                    Label(new Rect(col.x, y - WheelItem / 2 + 3, col.width, WheelItem * .6f), value, size, color, TextAnchor.MiddleCenter, FontStyle.Bold);
                    Label(new Rect(col.x, y + WheelItem * .1f, col.width, WheelItem * .34f), sub, 11, new Color(Muted.r, Muted.g, Muted.b, alpha), TextAnchor.MiddleCenter);
                }
            }
            // 위아래 끝이 어둠 속으로 사라지게(여러 겹 띠) + 끌기 안내 ▲▼
            for (int s = 0; s < 6; s++)
            {
                float a = .9f * (1 - s / 6f);
                Block(new Rect(col.x, col.y + s * 7, col.width, 7), new Color(cardFill.r, cardFill.g, cardFill.b, a));
                Block(new Rect(col.x, col.yMax - (s + 1) * 7, col.width, 7), new Color(cardFill.r, cardFill.g, cardFill.b, a));
            }
            Label(new Rect(col.x, col.y + 2, col.width, 16), "▲", 10, new Color(Gold.r, Gold.g, Gold.b, .45f), TextAnchor.MiddleCenter);
            Label(new Rect(col.x, col.yMax - 18, col.width, 16), "▼", 10, new Color(Gold.r, Gold.g, Gold.b, .45f), TextAnchor.MiddleCenter);
            if (noHour)
            {
                Fill(Grow(band, -2), new Color(.05f, .07f, .11f, .96f), 9);
                Label(band, "모름", 24, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            // 입력: 누르면 잡고, 끌면 따라 돌고(속도 기억), 떼면 관성. 거의 안 움직이고 떼면 누른 칸(위·아래)으로 옮긴다.
            var e = Event.current;
            if (e.type == EventType.MouseDown && GUI.enabled && card.Contains(e.mousePosition))
            {
                wheelDrag = i; wheelDragY = e.mousePosition.y; wheelDragAt = Time.unscaledTime; wheelMoved = 0;
                wheelVelocity[i] = 0;
                if (noHour) draft.hour = birthLastHour;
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
                    if (k != 0 && !noHour && e.mousePosition.y > col.y) { WheelStep(i, k); wheelOffset[i] += k * WheelItem; }
                }
                else if (Time.unscaledTime - wheelDragAt > .12f) wheelVelocity[i] = 0;   // 멈췄다가 뗐으면 관성 없음
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel && card.Contains(e.mousePosition))
            {
                int k = e.delta.y > 0 ? 1 : -1;
                if (WheelStep(i, k) != 0) wheelOffset[i] += k * WheelItem;
                e.Use();
            }
        }

        // 명식 네 기둥(명식판과 같은 칸 모양). 시주를 모르면 빈 칸에 '?'. 명식 화면에서는 공명 테두리 등 게임 효과를 보이지 않는다.
        // slide[i](칸 단위)가 있으면 그 기둥을 그만큼 위아래로 밀고, 비는 쪽에서 neighbor[i] 기둥이 미끄러져 들어온다(생년월일 돌림판과 함께).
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
                BeginClipAt(new Rect(area.x - pad, area.y - pad, area.width + pad * 2, area.height + pad * 2));
                var local = new Rect(pad, pad, area.width, area.height);
                PillarTiles(new Rect(local.x, local.y + shift, local.width, local.height), pillars[i]);
                if (neighbor != null && neighbor[i] != int.MinValue)
                    PillarTiles(new Rect(local.x, local.y + shift - Mathf.Sign(f) * (area.height + spacing), local.width, local.height), neighbor[i]);
                EndClipAt();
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
        }

        // ── 내 명식 풀이(2026-12-15 사용자 요청으로 다시 정리, 위아래로 끌거나 휠로 넘김):
        //    1줄: [네 기둥] [오행 오각형(많음·부족)] [띠 · 어울리는 동물 + 설명]
        //    2줄: [나는 어떤 사람일까요 · 오행으로 본 나 · 띠 이야기(따뜻한 글)] [명식의 선물 3가지(새 원정 시작 때 받음)] ──
        float readingScroll, readingVelocity, readingDragY, readingDragAt, readingContent;
        bool readingDragging;
        static readonly Rect ReadingView = new Rect(0, 96, Width, 552);

        void DrawReading()
        {
            var pillars = profile.Pillars;
            var counts = Saju.Elements(pillars);
            int most = Saju.Most(counts), least = Saju.Least(counts), animal = profile.Animal;
            FrontTitle(22, "나의 명식");

            ReadingScrollInput();
            BeginClipAt(ReadingView);
            float y0 = 8 - readingScroll;

            // ── 1줄 ──
            const float rowH = 420;
            // 네 기둥 + 생년월일
            var pillarPanel = new Rect(50, y0, 430, rowH);
            FrontPanel(pillarPanel);
            SectionTitle(pillarPanel.x + 22, pillarPanel.y + 12, "네 기둥");
            DrawPillars(new Rect(pillarPanel.x + 20, pillarPanel.y + 46, pillarPanel.width - 40, 320), pillars);
            string born = $"양력 {profile.year}.{profile.month:00}.{profile.day:00}" + (profile.hour < 0 ? " · 시간 모름" : $" · {Branches[profile.hour]}시");
            Label(new Rect(pillarPanel.x, pillarPanel.yMax - 48, pillarPanel.width, 32), born, 16, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);

            // 오행 오각형
            var elementPanel = new Rect(496, y0, 420, rowH);
            FrontPanel(elementPanel);
            SectionTitle(elementPanel.x + 22, elementPanel.y + 12, "오행");
            DrawElementPentagon(new Vector2(elementPanel.center.x, elementPanel.y + 210), counts, most, least);
            var chips = new Rect(elementPanel.x, elementPanel.yMax - 52, elementPanel.width, 34);
            ElementChip(new Rect(chips.center.x - 156, chips.y, 148, 34), most, "많음", Gold);
            ElementChip(new Rect(chips.center.x + 8, chips.y, 148, 34), least, "부족", new Color32(150, 190, 235, 255));

            // 띠 · 어울리는 동물
            var animalPanel = new Rect(932, y0, Width - 932 - 50, rowH);
            FrontPanel(animalPanel);
            DrawAnimalPanel(animalPanel, animal);

            // ── 2줄 ──
            float y1 = y0 + rowH + 16;
            var storyPanel = new Rect(50, y1, 866, 10);
            var giftPanel = new Rect(932, y1, Width - 932 - 50, 10);
            float storyH = StoryHeight(storyPanel.width, pillars, most, least, animal), giftH = 70 + 3 * 118;
            storyPanel.height = giftPanel.height = Mathf.Max(storyH, giftH);
            FrontPanel(storyPanel);
            DrawStories(storyPanel, pillars, most, least, animal);
            FrontPanel(giftPanel);
            DrawBlessings(giftPanel, pillars, animal);
            readingContent = storyPanel.yMax + readingScroll + 16;
            EndClipAt();

            // 스크롤 막대 + 더 볼 것이 있으면 아래 ▼ 안내
            float max = Mathf.Max(0, readingContent - ReadingView.height);
            if (max > 0)
            {
                var track = new Rect(Width - 22, ReadingView.y + 10, 5, ReadingView.height - 20);
                Fill(track, new Color(1, 1, 1, .08f), 2.5f);
                float thumbH = Mathf.Max(40, track.height * ReadingView.height / readingContent);
                Fill(new Rect(track.x, track.y + (track.height - thumbH) * readingScroll / max, track.width, thumbH), new Color(Gold.r, Gold.g, Gold.b, .7f), 2.5f);
                if (readingScroll < max - 4)
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 3) * 3;
                    var hint = new Rect(Width / 2 - 22, ReadingView.yMax - 30 + bob, 44, 24);
                    Fill(hint, new Color(.04f, .06f, .09f, .85f), 12);
                    Label(hint, "▼", 12, Gold, TextAnchor.MiddleCenter);
                }
            }

            float by = 662;
            if (DarkButton(new Rect(Width / 2 - 250, by, 220, 64), "다시 입력")) { draft = null; birthBack = View.Reading; view = View.Birth; }
            if (GoldButton(new Rect(Width / 2 + 30, by, 220, 64), "홈으로")) EnterHome(false);
        }

        // 풀이 화면 끌기·관성·휠
        void ReadingScrollInput()
        {
            var e = Event.current;
            float max = Mathf.Max(0, readingContent - ReadingView.height);
            if (e.type == EventType.MouseDown && ReadingView.Contains(e.mousePosition))
            {
                readingDragging = true; readingDragY = e.mousePosition.y; readingDragAt = Time.unscaledTime; readingVelocity = 0;
                e.Use();
            }
            else if (readingDragging && e.type == EventType.MouseDrag)
            {
                float delta = e.mousePosition.y - readingDragY, dt = Mathf.Max(Time.unscaledTime - readingDragAt, .008f);
                readingDragY = e.mousePosition.y; readingDragAt = Time.unscaledTime;
                readingScroll -= delta;
                readingVelocity = Mathf.Lerp(readingVelocity, -delta / dt, .5f);
                e.Use();
            }
            else if (readingDragging && e.rawType == EventType.MouseUp)
            {
                readingDragging = false;
                if (Time.unscaledTime - readingDragAt > .12f) readingVelocity = 0;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel && ReadingView.Contains(e.mousePosition))
            {
                readingScroll += e.delta.y * 40;
                readingVelocity = 0;
                e.Use();
            }
            else if (e.type == EventType.Repaint && !readingDragging && Mathf.Abs(readingVelocity) > 20)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
                readingScroll += readingVelocity * dt;
                readingVelocity *= Mathf.Exp(-5 * dt);
            }
            if (readingScroll < 0 || readingScroll > max) readingVelocity = 0;
            readingScroll = Mathf.Clamp(readingScroll, 0, max);
        }

        // 칸 제목: 금빛 작은 네모 + 글자
        void SectionTitle(float x, float y, string title)
        {
            var c = new Vector2(x + 5, y + 13);
            Fill(new Rect(c.x - 4, c.y - 4, 8, 8), Gold, 2);
            Label(new Rect(x + 16, y, 300, 26), title, 18, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        // 오행 칩: 한자 색 네모 + "목 많음/부족"
        void ElementChip(Rect r, int element, string tag, Color tone)
        {
            Fill(r, new Color(tone.r, tone.g, tone.b, .14f), r.height / 2);
            Outline(r, tone, 1.3f, r.height / 2);
            var tile = new Rect(r.x + 5, r.y + 4, r.height - 8, r.height - 8);
            Fill(tile, Color.Lerp(TileTones[element], Color.black, .1f), 6);
            Label(tile, "木火土金水"[element].ToString(), 15, Color.white, TextAnchor.MiddleCenter);
            Label(new Rect(tile.xMax + 6, r.y, r.width - tile.width - 14, r.height), $"{"목화토금수"[element]} {tag}", 15, tone, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        // ── 오행 오각형: 위부터 시계 방향으로 목·화·토·금·수(상생 순서). 그림(격자·채움·테두리)은 한 번 만든 텍스처, 꼭짓점 이름표는 GUI로. ──
        Texture2D radarTexture;
        string radarKey;
        const float PentagonSize = 270, PentagonRadius = .40f;

        void DrawElementPentagon(Vector2 center, int[] counts, int most, int least)
        {
            int scale = Mathf.Max(3, Mathf.Max(counts[0], Mathf.Max(counts[1], Mathf.Max(counts[2], Mathf.Max(counts[3], counts[4])))));
            var tex = RadarTexture(counts, scale);
            GUI.DrawTexture(new Rect(center.x - PentagonSize / 2, center.y - PentagonSize / 2, PentagonSize, PentagonSize), tex);
            float radius = PentagonSize * PentagonRadius;
            var lack = (Color)new Color32(150, 190, 235, 255);
            for (int e = 0; e < 5; e++)
            {
                float angle = (-90 + 72 * e) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                // 꼭짓점의 값 점
                var dot = center + dir * radius * Mathf.Max(counts[e] / (float)scale, .06f);
                Fill(new Rect(dot.x - 5, dot.y - 5, 10, 10), Color.Lerp(Tones[e], Color.white, .2f), 5);
                Outline(new Rect(dot.x - 5, dot.y - 5, 10, 10), Ink, 1.2f, 5);
                // 이름표: 한자 색 칸 + 글자 수
                var p = center + dir * (radius + 34);
                var badge = new Rect(p.x - 22, p.y - 22, 44, 44);
                if (e == most) Fill(Grow(badge, 4), new Color(Gold.r, Gold.g, Gold.b, .25f), 12);
                Fill(badge, Color.Lerp(TileTones[e], Color.black, .1f), 10);
                Outline(badge, e == most ? Gold : e == least ? lack : new Color(1, 1, 1, .4f), e == most || e == least ? 2 : 1.2f, 10);
                Label(new Rect(badge.x, badge.y + 1, badge.width, 26), "木火土金水"[e].ToString(), 19, Color.white, TextAnchor.MiddleCenter);
                Label(new Rect(badge.x, badge.y + 24, badge.width, 18), counts[e].ToString(), 13, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        // 오각형 텍스처(명식이 바뀔 때만 다시 만든다): 바탕 · 격자(글자 수마다) · 바퀴살 · 채움(금빛 반투명) · 테두리
        Texture2D RadarTexture(int[] counts, int scale)
        {
            string key = $"{counts[0]},{counts[1]},{counts[2]},{counts[3]},{counts[4]}/{scale}";
            if (radarTexture != null && radarKey == key) return radarTexture;
            const int n = 400;
            if (radarTexture == null)
                radarTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            radarKey = key;
            float half = n / 2f, radius = n * PentagonRadius;
            // 텍스처는 아래가 0이라 화면 위쪽을 +y로 뒤집어 꼭짓점을 둔다.
            var outer = new Vector2[5];
            var shape = new Vector2[5];
            var center = new Vector2(half, half);
            for (int e = 0; e < 5; e++)
            {
                float angle = (-90 + 72 * e) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
                outer[e] = center + dir * radius;
                shape[e] = center + dir * radius * Mathf.Max(counts[e] / (float)scale, .06f);
            }
            var pixels = new Color32[n * n];
            Color gold = Gold;
            for (int py = 0; py < n; py++)
                for (int px = 0; px < n; px++)
                {
                    var p = new Vector2(px + .5f, py + .5f);
                    var col = new Color(0, 0, 0, 0);
                    if (InPolygon(p, outer)) Over(ref col, Color.white, .05f);
                    for (int level = 1; level <= scale; level++)
                    {
                        float t = level / (float)scale, d = float.MaxValue;
                        for (int e = 0; e < 5; e++)
                            d = Mathf.Min(d, SegmentDistance(p, center + (outer[e] - center) * t, center + (outer[(e + 1) % 5] - center) * t));
                        Over(ref col, Color.white, Mathf.Clamp01(1.6f - d) * (level == scale ? .32f : .13f));
                    }
                    float spoke = float.MaxValue;
                    for (int e = 0; e < 5; e++) spoke = Mathf.Min(spoke, SegmentDistance(p, center, outer[e]));
                    Over(ref col, Color.white, Mathf.Clamp01(1.4f - spoke) * .12f);
                    if (InPolygon(p, shape)) Over(ref col, gold, .38f);
                    float edge = float.MaxValue;
                    for (int e = 0; e < 5; e++) edge = Mathf.Min(edge, SegmentDistance(p, shape[e], shape[(e + 1) % 5]));
                    Over(ref col, gold, Mathf.Clamp01(3.2f - edge));
                    pixels[py * n + px] = col;
                }
            radarTexture.SetPixels32(pixels);
            radarTexture.Apply();
            return radarTexture;
        }

        static void Over(ref Color dst, Color src, float a)
        {
            if (a <= 0) return;
            float outA = a + dst.a * (1 - a);
            if (outA <= 0) return;
            dst = new Color((src.r * a + dst.r * dst.a * (1 - a)) / outA, (src.g * a + dst.g * dst.a * (1 - a)) / outA, (src.b * a + dst.b * dst.a * (1 - a)) / outA, outA);
        }

        static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            return (p - (a + ab * t)).magnitude;
        }

        static bool InPolygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }

        // 띠(작게, 위쪽) · 어울리는 동물 셋(삼합 둘 + 육합 하나) · 아래 설명
        void DrawAnimalPanel(Rect r, int animal)
        {
            float x = r.x + 22, w = r.width - 44;
            SectionTitle(x, r.y + 12, "띠");
            var cub = new Rect(x, r.y + 46, 72, 72);
            Fill(cub, new Color(Gold.r, Gold.g, Gold.b, .10f + .05f * Mathf.Sin(Time.unscaledTime * 2.4f)), 36);
            if (!DrawArt(Grow(cub, -6), ArtPath(animal, 0), Color.white)) Placeholder(cub, AnimalNames[animal].Substring(0, 1), Tones[BranchElements[animal]]);
            Label(new Rect(cub.xMax + 14, cub.y + 4, w - 90, 32), $"{AnimalNames[animal]}띠 <size=15><color=#9A9F9A>{Branches[animal]}</color></size>", 24, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(cub.xMax + 14, cub.y + 38, w - 90, 24), Saju.AnimalKeywords[animal], 15, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Block(new Rect(x, r.y + 132, w, 1), new Color(1, 1, 1, .1f));

            SectionTitle(x, r.y + 142, "어울리는 동물");
            var friends = Saju.Friends(animal);
            const float slot = 62;
            float sx = x + (w - (slot * 3 + 40)) / 2;
            for (int k = 0; k < friends.Length; k++)
            {
                int f = friends[k];
                var s = new Rect(sx + k * (slot + 20), r.y + 176, slot, slot);
                Color tone = Tones[BranchElements[f]];
                Fill(s, new Color(tone.r, tone.g, tone.b, .22f), 12);
                Outline(s, new Color(tone.r, tone.g, tone.b, .9f), 1.5f, 12);
                if (!DrawArt(Grow(s, -5), ArtPath(f, 0), Color.white)) Placeholder(s, AnimalNames[f].Substring(0, 1), tone);
                Label(new Rect(s.x - 10, s.yMax + 2, s.width + 20, 20), AnimalNames[f], 14, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                var tag = new Rect(s.center.x - 22, s.yMax + 23, 44, 18);
                Color tagTone = k < 2 ? TrioTone : SeasonTone;
                Fill(tag, new Color(tagTone.r, tagTone.g, tagTone.b, .18f), 9);
                Label(tag, k < 2 ? "삼합" : "육합", 11, tagTone, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            Label(new Rect(x, r.y + 292, w, r.height - 300), FriendText(animal), 14, Cream, TextAnchor.UpperLeft, FontStyle.Normal, true);
        }

        // 어울리는 동물 설명: 삼합(셋이 모여 한 오행) · 육합(짝꿍) · 게임에서 부를 수 있는 신수
        string FriendText(int animal)
        {
            var friends = Saju.Friends(animal);
            int g = 0;
            for (int k = 0; k < 4; k++) if (System.Array.IndexOf(Trios[k], animal) >= 0) g = k;
            string trioElement = new[] { "목(木)", "화(火)", "금(金)", "수(水)" }[g];
            int leader = Trios[g][1];
            // 2026-12-24: 삼합 = 계절 동물(가운데 왕 + 재료), 방합 = 사신(세 동물 왕)
            string a = AnimalNames[friends[0]], b = AnimalNames[friends[1]], c = AnimalNames[friends[2]], divine = Name(16 + g);
            int sg = 0;
            for (int k = 0; k < 4; k++) if (System.Array.IndexOf(Seasons[k], animal) >= 0) sg = k;
            string guardian = Name(12 + sg), kings = string.Join("·", Seasons[sg].Select(s => AnimalNames[s]));
            return $"{a}·{b}{Josa(b, "은", "는")} {AnimalNames[animal]}띠와 삼합을 이루는 친구예요. 셋이 모이면 {trioElement}의 큰 기운이 완성돼요. "
                 + $"{c}{Josa(c, "은", "는")} 육합으로 맺어진 짝꿍이라 서로의 빈자리를 채워 줘요.\n"
                 + $"<color=#E9C982>{AnimalNames[leader]} 왕에 재료를 모으면 {divine}, {kings} 왕을 모으면 {guardian}{Josa(guardian, "을", "를")} 부를 수 있어요.</color>";
        }

        // 받침이 있으면 first, 없으면 second(은/는, 을/를)
        static string Josa(string word, string first, string second)
        {
            if (string.IsNullOrEmpty(word)) return second;
            char ch = word[word.Length - 1];
            return ch >= 0xAC00 && ch <= 0xD7A3 && (ch - 0xAC00) % 28 != 0 ? first : second;
        }

        // 따뜻한 글 세 마디(2줄 왼쪽 칸)
        const int StoryFont = 16;
        float StoryHeight(float width, int[] pillars, int most, int least, int animal)
        {
            float w = width - 48, h = 18;
            h += 34 + 40 + TextHeight(Saju.DayStory(pillars), StoryFont, w) + 22;
            h += 34 + TextHeight(Saju.ElementMuch[most], StoryFont, w) + 10 + TextHeight(Saju.ElementLack[least], StoryFont, w) + 22;
            h += 34 + TextHeight(Saju.AnimalStories[animal], StoryFont, w) + 18;
            return h;
        }

        void DrawStories(Rect r, int[] pillars, int most, int least, int animal)
        {
            float x = r.x + 24, w = r.width - 48, y = r.y + 18;
            // 나는 어떤 사람일까요: 일간 칩 + 한 줄 + 이야기
            SectionTitle(x, y, "나는 어떤 사람일까요");
            y += 34;
            int dayStem = Stem(pillars[2]), dayElement = StemElement(pillars[2]);
            var chip = new Rect(x, y + 4, 104, 30);
            Fill(chip, TileTone(dayElement, dayStem % 2 == 0), 15);
            Outline(chip, new Color(1, 1, 1, .35f), 1.2f, 15);
            Label(chip, $"일간 {Stems[dayStem]}{"木火土金水"[dayElement]}", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            string define = Saju.Define(pillars);
            Label(new Rect(chip.xMax + 12, y, w - chip.width - 12, 38), define, FitSize(define, 22, w - chip.width - 12, FontStyle.Bold), Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 40;
            y = Paragraph(x, y, w, Saju.DayStory(pillars)) + 22;
            // 오행으로 본 나
            SectionTitle(x, y, "오행으로 본 나");
            y += 34;
            y = Paragraph(x, y, w, Saju.ElementMuch[most]) + 10;
            y = Paragraph(x, y, w, Saju.ElementLack[least]) + 22;
            // 띠 이야기
            SectionTitle(x, y, $"{AnimalNames[animal]}띠 이야기");
            y += 34;
            Paragraph(x, y, w, Saju.AnimalStories[animal]);
        }

        float Paragraph(float x, float y, float w, string body)
        {
            float h = TextHeight(body, StoryFont, w);
            Label(new Rect(x, y, w, h + 4), body, StoryFont, Paper, TextAnchor.UpperLeft, FontStyle.Normal, true);
            return y + h;
        }

        float TextHeight(string body, int size, float width)
        {
            text.fontSize = size;
            text.fontStyle = FontStyle.Normal;
            bool wrap = text.wordWrap;
            text.wordWrap = true;
            float h = text.CalcHeight(new GUIContent(body), width);
            text.wordWrap = wrap;
            return h;
        }

        // ── 명식의 선물(2026-12-15 사용자 요청): 새 원정을 시작할 때 받는 세 가지. 값은 DefenseRun이 계산한다. ──
        void DrawBlessings(Rect r, int[] pillars, int animal)
        {
            float x = r.x + 20, w = r.width - 40, y = r.y + 14;
            SectionTitle(x, y, "명식의 선물");
            Label(new Rect(x + 16, y + 26, w - 16, 20), "새 원정 시작 때", 13, Muted, TextAnchor.MiddleLeft);
            y += 56;
            int day = DayElement(pillars), lane = DayLane(pillars);
            string dayName = "목화토금수"[day].ToString();
            int percent = data.birthElementUpgrade * data.upgrade.attack;
            // ① 띠 동물
            var icon = BlessingCard(new Rect(x, y, w, 108), "띠 동물", $"{AnimalNames[animal]} 새끼 1마리",
                "태어난 해의 동물이 첫 동료가 되어 함께 떠나요.");
            if (!DrawArt(Grow(icon, -4), ArtPath(animal, 0), Color.white)) Placeholder(icon, AnimalNames[animal].Substring(0, 1), Tones[BranchElements[animal]]);
            y += 118;
            // ② 일간 오행 강화
            icon = BlessingCard(new Rect(x, y, w, 108), "일간 오행", $"{"木火土金水"[day]} {dayName} 오행 강화 +{data.birthElementUpgrade}",
                $"일간은 '나'를 뜻해요. 나와 같은 {dayName} 기운의 동물이 공격·체력 +{percent}%로 시작해요.");
            Fill(Grow(icon, -8), Color.Lerp(TileTones[day], Color.black, .1f), 10);
            Label(Grow(icon, -8), "木火土金水"[day].ToString(), 26, Color.white, TextAnchor.MiddleCenter);
            y += 118;
            // ③ 일간 음양 진영(2026-12-17 사용자 결정: 누구나 같은 크기로 받는 선물)
            string side = lane == 0 ? "양" : "음";
            icon = BlessingCard(new Rect(x, y, w, 108), "일간 음양", $"{side}진 강화 +{data.birthLaneBonus}%",
                $"나는 {side}의 기운을 타고났어요. {(lane == 0 ? "위쪽" : "아래쪽")} {side}진에 선 동물이 공격·체력 +{data.birthLaneBonus}%로 싸워요.");
            Fill(Grow(icon, -8), lane == 0 ? new Color32(236, 214, 160, 255) : new Color32(58, 48, 74, 255), 10);
            Label(Grow(icon, -8), lane == 0 ? "陽" : "陰", 26, lane == 0 ? new Color32(70, 44, 20, 255) : new Color32(240, 228, 255, 255), TextAnchor.MiddleCenter);
        }

        // 선물 카드 틀: 왼쪽 동그란 그림 자리(돌려줌) · 작은 이름 · 큰 효과 · 설명
        Rect BlessingCard(Rect r, string kind, string effect, string body)
        {
            Fill(r, new Color(.08f, .09f, .12f, .9f), 12);
            Outline(r, new Color(Gold.r, Gold.g, Gold.b, .4f), 1.3f, 12);
            var icon = new Rect(r.x + 12, r.center.y - 34, 68, 68);
            Fill(icon, new Color(Gold.r, Gold.g, Gold.b, .10f), 34);
            Outline(icon, new Color(Gold.r, Gold.g, Gold.b, .5f), 1.2f, 34);
            float tx = icon.xMax + 14, tw = r.xMax - 12 - tx;
            Label(new Rect(tx, r.y + 8, tw, 18), kind, 13, Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(tx, r.y + 26, tw, 26), effect, FitSize(effect, 18, tw, FontStyle.Bold), Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(tx, r.y + 54, tw, r.height - 58), body, 13, Cream, TextAnchor.UpperLeft, FontStyle.Normal, true);
            return icon;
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
                if (GoldButton(r, "이어하기", 26)) { FadeTo(() => EnterGame(false, false)); return; }
                Label(new Rect(r.xMax - 92, r.y, 76, bh), $"⚔ {continueWave}", 18, new Color32(90, 66, 34, 255), TextAnchor.MiddleRight, FontStyle.Bold);
                y += bh + 18;
                if (DarkButton(new Rect(cx - bw / 2, y, bw, bh), "새로 시작", 24)) confirmNewRun = true;   // 2026-12-18 사용자 요청: 이어하기가 있으면 "새로 시작"
            }
            else if (GoldButton(new Rect(cx - bw / 2, y, bw, bh), "게임 시작", 26)) { OpenMaps(false); return; }
            y += bh + 18;
            if (DarkButton(new Rect(cx - bw / 2, y, bw, bh), "연습", 24)) { OpenMaps(true); return; }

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
            Label(new Rect(r.x, r.y + 72, r.width, 28), $"진행 중 원정(⚔ {continueWave}) 삭제 · 맵 선택", 17, Cream, TextAnchor.MiddleCenter);
            if (DarkButton(new Rect(r.x + 30, r.yMax - 92, 170, 60), "취소")) confirmNewRun = false;
            if (GoldButton(new Rect(r.xMax - 200, r.yMax - 92, 170, 60), "시작")) { confirmNewRun = false; OpenMaps(false); }
        }

        // ── 맵 선택(2026-12-17 사용자 요청, 2026-12-21 맵 종류별 두 줄): 홈 '게임 시작'·'연습' → 페이드 → 맵 고르기 → 페이드 → 그 맵으로 판 시작.
        //    일시정지 '나가기'도 이 화면으로 온다. 판을 시작하면 끝까지 그 맵(DefenseRun.map). 맵은 DefenseData.maps에서 읽는다.
        //    위 줄 = 오행 맵(일단 40라운드, 나중에 20라운드 튜토리얼, 이름은 오행이 드러나지 않게 풍경에서), 아래 줄 = 동물 사냥 맵·끝없는 길.
        //    칸 오른쪽 위에 라운드 수(끝없는 길은 ∞), 준비 중인 맵은 어둡게 잠긴다. ──
        bool mapPractice;   // 맵을 고르면 연습 판으로 들어가는지

        void OpenMaps(bool practice) => FadeTo(() => OpenMapsNow(practice));

        void OpenMapsNow(bool practice)
        {
            mapPractice = practice;
            confirmNewRun = confirmQuit = false;
            view = View.Maps;
        }

        void DrawMaps()
        {
            float t = Time.unscaledTime;
            Label(new Rect(0, 34, Width, 50), "맵 선택", 34, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(0, 82, Width, 26), mapPractice ? "연습" : "원정", 16, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            // 뒤로(홈)
            if (DarkButton(new Rect(24, 24, 120, 52), "← 홈", 18)) { FadeTo(() => EnterHome(false)); return; }
            if (data.maps == null) return;

            // 두 줄: 오행 맵 / 그 밖(동물 사냥·끝없는 길). 칸은 전장 그림 16:9.
            const float w = 256, h = 144, gap = 18;
            float[] rowTop = { 150, 372 };
            string[] rowName = { "오행 · 튜토리얼", "사냥 · 끝없는 길" };
            for (int row = 0; row < 2; row++)
            {
                int count = 0;
                foreach (var m in data.maps) if ((m.kind == "element") == (row == 0)) count++;
                if (count == 0) continue;
                float left = (Width - (count * w + (count - 1) * gap)) / 2;
                Label(new Rect(left, rowTop[row] - 34, 400, 28), rowName[row], 18, Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
                int col = 0;
                for (int i = 0; i < data.maps.Length; i++)
                {
                    var m = data.maps[i];
                    if ((m.kind == "element") != (row == 0)) continue;
                    var r = new Rect(left + col++ * (w + gap), rowTop[row], w, h);
                    bool open = !m.soon, over = open && Hover(r) && !FadeBusy;
                    if (over) r = Grow(r, 5);
                    Fill(Grow(r, 3), new Color(0, 0, 0, .45f), 12);
                    if (string.IsNullOrEmpty(m.background) || !Paint(r, m.background, ScaleMode.ScaleAndCrop))
                        Fill(r, m.element >= 0 ? Tones[m.element] : new Color(.12f, .14f, .2f), 10);
                    if (!open) Fill(r, new Color(.02f, .03f, .05f, .72f), 10);
                    // 오른쪽 위: 라운드 수(끝없는 길 ∞)
                    var tag = new Rect(r.xMax - 64, r.y + 8, 56, 26);
                    Fill(tag, new Color(.03f, .04f, .07f, .82f), 13);
                    Label(tag, m.waves > 0 ? $"{m.waves}R" : "∞", 15, open ? Gold : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                    // 아래 이름 띠
                    var band = new Rect(r.x, r.yMax - 42, r.width, 42);
                    Block(band, new Color(.03f, .04f, .07f, over ? .78f : .66f));
                    string caption = open ? m.name : $"{m.name} · 준비 중";
                    Label(new Rect(band.x + 2, band.y + 2, band.width, band.height), caption, 21, new Color(0, 0, 0, .6f), TextAnchor.MiddleCenter, FontStyle.Bold);
                    Label(band, caption, 21, !open ? Muted : over ? new Color(1, .93f, .72f) : Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                    float glow = .5f + .5f * Mathf.Sin(t * 4);
                    Outline(r, over ? new Color(Gold.r, Gold.g, Gold.b, .75f + .25f * glow) : new Color(.92f, .79f, .51f, open ? .45f : .15f), over ? 3 : 1.5f, 10);
                    if (open && Hit(r))
                    {
                        int map = i;
                        bool practice = mapPractice;
                        // 원정은 새 판(띠 동물 선물부터), 연습은 연습 판을 이어 쓰며 맵만 바꾼다.
                        FadeTo(() => EnterGame(practice, !practice, map));
                    }
                }
            }
        }

        // ── 장면 전환: FadeTime 동안 검게 덮이고(페이드 아웃), 그 순간 장면을 바꾼 뒤 FadeTime 동안 걷힌다(페이드 인). ──
        const float FadeTime = .35f;
        float fadeAt = -10;
        System.Action fadeAction;

        bool FadeBusy => Time.unscaledTime - fadeAt < FadeTime * 2;

        void FadeTo(System.Action action)
        {
            if (FadeBusy) return;
            fadeAt = Time.unscaledTime;
            fadeAction = action;
        }

        void FadeInput()
        {
            // 다 어두워지면 장면을 바꾼다.
            if (fadeAction != null && Time.unscaledTime - fadeAt >= FadeTime)
            {
                var action = fadeAction;
                fadeAction = null;
                action();
            }
            // 전환 중 누르기는 먹는다(두 번 눌러 겹쳐 넘어가지 않게).
            var e = Event.current;
            if (FadeBusy && (e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.MouseDrag)) e.Use();
        }

        void DrawFade()
        {
            float t = Time.unscaledTime - fadeAt;
            if (t < 0 || t > FadeTime * 2 || Event.current.type != EventType.Repaint) return;
            float alpha = t < FadeTime ? t / FadeTime : 1 - (t - FadeTime) / FadeTime;
            alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01(alpha));
            Block(new Rect(-Width, -Height, Width * 3, Height * 3), new Color(0, 0, 0, alpha));
        }

        // ── 일시정지: 오른쪽 위 ㅣㅣ 버튼 → 가운데 창(계속하기 · 나가기). 원정에서 나가면 포기(기록 삭제), 연습은 저장하고 나간다. ──
        // 2026-12-18 사용자 요청: 일시정지는 한 칸 왼쪽으로, 그 자리(오른쪽 위)에는 업적 버튼
        // 2026-12-26 좌우 분리: 전장 좌표(FieldW) 기준, 오른쪽 끝부터 통계 · 시너지 · 업적 · 일시정지(간격은 예전 그대로).
        static readonly Rect PauseRect = new Rect(FieldW - 218, 8, 48, 40);
        static readonly Rect AchievementSlot = new Rect(FieldW - 162, 8, 48, 40);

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
            var r = new Rect(Width / 2 - 210, Height / 2 - 200, 420, 400);
            FrontPanel(r);
            // 위쪽 금빛 장식(둥근 메달 + ㅣㅣ)
            var medal = new Rect(r.center.x - 34, r.y - 34, 68, 68);
            Fill(Grow(medal, 4), new Color(.92f, .79f, .51f, .25f), 38);
            Fill(medal, new Color32(228, 199, 135, 255), 34, Vertical);
            Outline(medal, new Color32(176, 140, 80, 255), 2, 34);
            Fill(new Rect(medal.center.x - 11, medal.center.y - 12, 8, 24), new Color32(42, 33, 20, 255), 2);
            Fill(new Rect(medal.center.x + 3, medal.center.y - 12, 8, 24), new Color32(42, 33, 20, 255), 2);

            if (confirmRestart)
            {
                Label(new Rect(r.x, r.y + 50, r.width, 44), "새로 시작", 30, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(r.x, r.y + 96, r.width, 26), (practicing ? "연습" : "원정") + " 기록 삭제 · 같은 맵", 17, Cream, TextAnchor.MiddleCenter);
                if (DarkButton(new Rect(r.x + 30, r.y + 240, 170, 66), "시작", 22, Warn)) { RestartRun(); confirmRestart = false; }
                else if (GoldButton(new Rect(r.xMax - 200, r.y + 240, 170, 66), "취소", 22)) confirmRestart = false;
            }
            else if (!confirmQuit)
            {
                Label(new Rect(r.x, r.y + 44, r.width, 44), "일시정지", 30, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                string mapName = data.MapAt(run.map) != null ? " · " + data.MapAt(run.map).name : "";
                Label(new Rect(r.x, r.y + 86, r.width, 26), (practicing ? "연습" : $"원정 · ⚔ {run.wave}") + mapName, 16, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                if (GoldButton(new Rect(r.x + 50, r.y + 132, r.width - 100, 66), "▶ 계속하기", 24)) paused = false;
                // 2026-12-18 사용자 요청: 오른쪽 위 "새 원정" 버튼을 일시정지 안 "새로 시작하기"로
                if (DarkButton(new Rect(r.x + 50, r.y + 214, r.width - 100, 66), "새로 시작하기", 22)) confirmRestart = true;
                if (DarkButton(new Rect(r.x + 50, r.y + 296, r.width - 100, 66), "나가기", 22))
                {
                    // 2026-12-17 사용자 요청: 나가면 맵 선택 화면으로(연습은 저장하고 나감)
                    if (practicing) { Save(); FadeTo(() => { run = null; paused = false; OpenMapsNow(true); }); }
                    else confirmQuit = true;
                }
            }
            else
            {
                Label(new Rect(r.x, r.y + 50, r.width, 44), "원정 포기", 30, Warn, TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(r.x, r.y + 96, r.width, 26), "기록 삭제 · 맵 선택", 17, Cream, TextAnchor.MiddleCenter);
                if (DarkButton(new Rect(r.x + 30, r.y + 240, 170, 66), "포기", 22, Warn))
                {
                    PlayerPrefs.DeleteKey(SaveKey);
                    PlayerPrefs.Save();
                    FadeTo(() => { run = null; paused = confirmQuit = false; OpenMapsNow(false); });
                }
                else if (GoldButton(new Rect(r.xMax - 200, r.y + 240, 170, 66), "취소", 22)) confirmQuit = false;
            }
        }


        // ── 승리·패배 화면(2026-12-22 사용자 요청): 판이 끝나면 화면 정가운데에 커다란 "승리"/"패배"가 애니메이션으로 나타나고 아래에 '나가기'.
        //    승리: 금빛 글자가 한 자씩 위에서 떨어져 통통 튀며 커졌다 자리 잡고, 뒤로 빛살이 돌고 빛 띠가 글자를 훑는다.
        //    패배: 붉은 글자가 크게 쾅 내려앉으며 화면과 글자가 흔들리고, 금 간 듯 어두워진다.
        //    글자 크기를 바꾸면 글꼴 캐시가 넘치므로(2026-12-21 문제) 크기는 고정하고 행렬로만 키운다. ──
        float endAt = -1;
        const float EndButtonDelay = 1.3f;

        void DrawEndScreen()
        {
            bool won = run.phase == Phase.Won;
            if (endAt < 0) { endAt = Time.unscaledTime; if (!won) shakeAt = Time.unscaledTime; }
            float t = Time.unscaledTime - endAt;
            var center = new Vector2(Width / 2, Height / 2 - 40);
            // 1) 화면을 서서히 어둡게
            float dim = Mathf.Clamp01(t / .45f);
            Block(new Rect(0, 0, Width, Height), new Color(0, 0, 0, (won ? .55f : .68f) * dim));
            if (!won) Block(new Rect(0, 0, Width, Height), new Color(.35f, 0, 0, .22f * dim));

            Color main = won ? new Color32(255, 214, 102, 255) : new Color32(232, 70, 60, 255);
            Color deep = won ? new Color32(150, 90, 20, 255) : new Color32(70, 10, 10, 255);
            // 2) 글자 뒤 빛: 승리는 천천히 도는 빛살 + 퍼지는 고리, 패배는 어두운 붉은 번짐
            if (Event.current.type == EventType.Repaint)
            {
                float glow = Mathf.Clamp01((t - .2f) / .4f);
                if (won)
                {
                    var old = GUI.matrix;
                    for (int i = 0; i < 12; i++)
                    {
                        float angle = t * 18 + i * 30;
                        GUI.matrix = old * Matrix4x4.TRS(center, Quaternion.Euler(0, 0, angle), Vector3.one);
                        Block(new Rect(0, -7, 360, 14), new Color(1, .88f, .5f, .10f * glow));
                    }
                    GUI.matrix = old;
                    for (int k = 0; k < 2; k++)
                    {
                        float ring = Mathf.Repeat(t * .6f + k * .5f, 1);
                        float rr = 60 + ring * 260;
                        Outline(new Rect(center.x - rr, center.y - rr, rr * 2, rr * 2), new Color(1, .85f, .45f, .35f * (1 - ring) * glow), 3, rr);
                    }
                }
                Fill(new Rect(center.x - 260, center.y - 110, 520, 220), new Color(main.r, main.g, main.b, (won ? .10f : .14f) * glow), 110);
            }

            // 3) 큰 글자: 한 자씩
            string word = won ? "승리" : "패배";
            const int size = 150;
            const float gap = 170;
            for (int i = 0; i < word.Length; i++)
            {
                float start = (won ? .25f : .2f) + i * (won ? .18f : .12f);
                float p = (t - start) / (won ? .55f : .35f);
                if (p <= 0) continue;
                float scale, dy, alpha = Mathf.Clamp01(p * 3), angle = 0;
                if (won)
                {
                    // 위에서 떨어져 통통 튀며 1.25배 → 1배
                    float e = Mathf.Clamp01(p);
                    dy = -220 * (1 - e) * (1 - e) - Mathf.Abs(Mathf.Sin(Mathf.Clamp01(p - .55f) * Mathf.PI * 2.2f)) * 18 * Mathf.Clamp01(1.6f - p);
                    scale = p < 1 ? Mathf.Lerp(1.6f, 1, e) : 1 + .03f * Mathf.Sin((t - start) * 3 + i);
                }
                else
                {
                    // 2.4배에서 쾅 내려앉은 뒤 잠깐 흔들림, 살짝 기울어짐
                    float e = Mathf.Clamp01(p);
                    scale = Mathf.Lerp(2.4f, 1, e * e);
                    dy = 0;
                    float shake = Mathf.Clamp01(1.4f - p) * (p >= 1 ? 1 : 0);
                    dy += Mathf.Sin(t * 60 + i) * 5 * shake;
                    angle = (i == 0 ? -4 : 5) * Mathf.Clamp01(p);
                }
                var pos = new Vector2(center.x + (i - (word.Length - 1) / 2f) * gap, center.y + dy);
                var old = GUI.matrix;
                GUI.matrix = old * Matrix4x4.TRS(pos, Quaternion.Euler(0, 0, angle), new Vector3(scale, scale, 1));
                clipDepth++;   // 행렬로 키우는 동안 글자 크기는 고정(TextScale 1)
                var box = new Rect(-120, -100, 240, 200);
                // 두꺼운 테두리(짙은 색 8방향) → 본 글자 → 위쪽 밝은 띠
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4;
                    Label(new Rect(box.x + Mathf.Cos(a) * 6, box.y + Mathf.Sin(a) * 6 + 4, box.width, box.height), word[i].ToString(), size, new Color(deep.r, deep.g, deep.b, alpha), TextAnchor.MiddleCenter);
                }
                Label(new Rect(box.x, box.y + 10, box.width, box.height), word[i].ToString(), size, new Color(0, 0, 0, .45f * alpha), TextAnchor.MiddleCenter);
                Label(box, word[i].ToString(), size, new Color(main.r, main.g, main.b, alpha), TextAnchor.MiddleCenter);
                if (won && p > 1)
                {
                    // 빛 띠가 글자를 훑고 지나감(2.4초마다)
                    float sweep = Mathf.Repeat(t * .42f - i * .08f, 1);
                    if (sweep < .35f)
                    {
                        float sx = Mathf.Lerp(-90, 90, sweep / .35f);
                        GUI.BeginClip(new Rect(box.x + 120 + sx - 14, box.y, 28, box.height));
                        Label(new Rect(-(120 + sx - 14), 0, box.width, box.height), word[i].ToString(), size, new Color(1, 1, .9f, .65f * alpha), TextAnchor.MiddleCenter);
                        GUI.EndClip();
                    }
                }
                clipDepth--;
                GUI.matrix = old;
            }

            // 4) 부제: 몇 라운드까지
            float sub = Mathf.Clamp01((t - .9f) / .35f);
            if (sub > 0)
            {
                string caption = won ? $"원정 완수 · 총 {run.LastRound(data)}라운드" : $"⚔ {run.wave}라운드 · 라이프 소진";
                Label(new Rect(0, center.y + 108 + 12 * (1 - sub), Width, 34), caption, 22, new Color(Cream.r, Cream.g, Cream.b, sub), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            // 5) 나가기 버튼(조금 뒤에 아래에서 떠오름)
            float b = Mathf.Clamp01((t - EndButtonDelay) / .3f);
            if (b > 0)
            {
                var r = new Rect(Width / 2 - 130, center.y + 170 + 20 * (1 - b), 260, 66);
                bool on = GUI.enabled;
                GUI.enabled = b >= 1;
                Fade = b;
                bool exit = won ? GoldButton(r, "나가기", 24) : DarkButton(r, "나가기", 24, Warn);
                Fade = 1;
                GUI.enabled = on;
                if (exit)
                {
                    // 원정은 끝난 기록을 지우고, 연습은 저장한 채 맵 선택 화면으로
                    if (practicing) Save();
                    else { PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.Save(); }
                    bool practice = practicing;
                    FadeTo(() => { run = null; endAt = -1; OpenMapsNow(practice); });
                }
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
            // 마름모 보석(위쪽 밝은 면). 예전에는 GUI.matrix를 45도 돌려 그렸는데, 업적 목록 같은 클립 안에서는 회전 중심이
            // 어긋나 엉뚱한 자리에 그려졌다(2026-12-17 사용자 지적). 그래서 마름모 그림을 한 번 만들어 돌리지 않고 그린다.
            float h = s * 1.18f;
            GUI.DrawTexture(new Rect(c.x - h, c.y - h, h * 2, h * 2), GemTexture, ScaleMode.StretchToFill, true);
        }

        static Texture2D gemTexture;
        static Texture2D GemTexture
        {
            get
            {
                if (gemTexture != null) return gemTexture;
                const int size = 48;
                const float half = (size - 1) / 2f;
                gemTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                Color rim = new Color32(70, 30, 110, 255), light = new Color32(214, 170, 255, 255);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - half, dy = y - half, d = Mathf.Abs(dx) + Mathf.Abs(dy);
                        // 텍스처 y는 아래가 0: dy > 0이 그림의 위쪽
                        Color c = d > half ? Color.clear : d > half - 3 ? rim : dy > 0 && dx < 0 ? light : GemPurple;
                        // 가장자리 부드럽게
                        if (d > half - 1 && d <= half) c.a = half - d + .5f;
                        // 가운데 작은 반짝임
                        if (Mathf.Abs(dx + 3) + Mathf.Abs(dy - 3) < 4) c = Color.Lerp(c, Color.white, .45f);
                        pixels[y * size + x] = c;
                    }
                gemTexture.SetPixels(pixels);
                gemTexture.Apply();
                return gemTexture;
            }
        }

        // 정보줄 한 칸: 아이콘(0 금전·1 성문·2 소울·3 정수·4 처치) + 숫자를 칸 가운데에
        void HudCell(Rect r, int icon, string value)
        {
            text.fontSize = 18;
            text.fontStyle = FontStyle.Normal;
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

        // ── 금전 숫자 룰렛(2026-12-21 사용자 요청): 금전이 늘면 자리마다 숫자가 슬롯머신처럼 아래에서 위로 굴러 올라간다.
        //    아랫자리가 9 → 0으로 넘어갈 때 윗자리도 함께 굴러간다(주행 거리계식). 금전을 쓰면 바로 바뀐다. ──
        float goldShown;
        DefenseRun goldRun;
        float digitWidth;
        static readonly string[] Digits = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        // 처치 금전 "+n"(2026-12-21 사용자 요청): 무리를 잡은 자리 위에 엽전 아이콘 + 숫자가 톡 튀어 올라 약 0.9초 뒤 사라진다.
        struct GoldPop { public Vector2 point; public int amount; public float at; }
        readonly List<GoldPop> goldPops = new List<GoldPop>();
        const float GoldPopLife = .9f;
        float goldKickAt = -9;
        int goldLast = -1;

        void DrawGoldDrops(Rect area)
        {
            if (run.goldDrops != null && run.goldDrops.Count > 0)
            {
                foreach (var d in run.goldDrops)
                {
                    float x = (float)d.x * area.width, y = (float)(data.LaneCenter(d.lane) + d.dy) * area.height + Shift(d.lane);
                    goldPops.Add(new GoldPop { point = new Vector2(x, y - 62 * CharacterScale), amount = d.amount, at = Time.unscaledTime });
                }
                run.goldDrops.Clear();
            }
            for (int i = goldPops.Count - 1; i >= 0; i--)
            {
                var p = goldPops[i];
                float t = (Time.unscaledTime - p.at) / GoldPopLife;
                if (t >= 1) { goldPops.RemoveAt(i); continue; }
                // 처음 0.15초는 커지며 톡 튀고(1.35배 → 1), 그 뒤 천천히 떠오르며 마지막 35%에 흐려진다.
                float pop = t < .17f ? Mathf.Lerp(.6f, 1.35f, t / .17f) : Mathf.Lerp(1.35f, 1f, Mathf.Clamp01((t - .17f) / .15f));
                float rise = 34 * (1 - (1 - t) * (1 - t));
                float alpha = t > .65f ? 1 - (t - .65f) / .35f : 1;
                string label = "+" + p.amount;
                // 글자 크기는 세 단계만(크기마다 글꼴 캐시에 글자가 따로 쌓여 캐시가 넘치지 않게)
                int size = pop > 1.18f ? 21 : pop < .85f ? 14 : 17;
                var c = new Vector2(p.point.x, p.point.y - rise);
                float w = 12 * pop + 3 + label.Length * size * .55f;
                Fade = alpha;
                GoldIcon(new Vector2(c.x - w / 2 + 6 * pop, c.y), 7 * pop);
                Color shadow = new Color(.12f, .07f, .02f, .8f * alpha), gold = new Color(1f, .86f, .36f, alpha);
                var tr = new Rect(c.x - w / 2 + 12 * pop + 3, c.y - 14, w, 28);
                Label(new Rect(tr.x + 1.5f, tr.y + 1.5f, tr.width, tr.height), label, size, shadow);
                Label(tr, label, size, gold);
                Fade = 1;
            }
        }

        void HudGoldCell(Rect r)
        {
            int target = run.gold;
            if (goldRun != run || target < goldShown) { goldRun = run; goldShown = target; goldLast = target; }
            if (target > goldLast) goldKickAt = Time.unscaledTime;
            goldLast = target;
            if (Event.current.type == EventType.Repaint && goldShown < target)
            {
                // 2026-12-21 사용자 요청: 더 빠르고 경쾌하게. 차이가 클수록 빠르게(약 0.25초 안에), 작아도 초당 150 이상
                float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
                goldShown = Mathf.MoveTowards(goldShown, target, Mathf.Max((target - goldShown) * 14 * dt, 150 * dt));
            }
            // 오를 때 숫자 전체가 살짝 흔들린다(오르는 동안 + 멈춘 뒤 0.2초에 걸쳐 잦아듦).
            float shake = goldShown < target ? 1 : Mathf.Clamp01(1 - (Time.unscaledTime - goldKickAt - .05f) / .2f);
            if (shake > 0)
            {
                float now = Time.unscaledTime;
                r.x += Mathf.Sin(now * 71) * 1.6f * shake;
                r.y += Mathf.Cos(now * 53) * 1.4f * shake;
            }
            text.fontSize = 18;
            text.fontStyle = FontStyle.Normal;
            if (digitWidth <= 0)
                foreach (var d in Digits) digitWidth = Mathf.Max(digitWidth, text.CalcSize(new GUIContent(d)).x);
            int digits = 1;
            for (int t = target; t >= 10; t /= 10) digits++;
            float tw = digits * digitWidth;
            const float iw = 20, gap = 6, h = 24;
            float x0 = r.center.x - (iw + gap + tw) / 2;
            GoldIcon(new Vector2(x0 + iw / 2, r.center.y), 9);
            var strip = new Rect(x0 + iw + gap, r.center.y - h / 2, tw, h);
            GUI.BeginClip(strip);
            clipDepth++;
            double v = goldShown;
            for (int i = 0; i < digits; i++)
            {
                double p = System.Math.Pow(10, i), whole = System.Math.Floor(v / p);
                int digit = (int)(whole % 10);
                // 이 자리가 굴러가는 정도: 아랫자리가 모두 9를 넘어선 만큼(맨 아랫자리는 소수 부분)
                double rem = v % p;
                float f = (float)(rem > p - 1 ? rem - (p - 1) : 0);
                float cx = (digits - 1 - i) * digitWidth;
                // 앞자리 0은 그리지 않는다(굴러 들어오는 숫자만).
                if (i == 0 || whole > 0) Label(new Rect(cx, -f * h, digitWidth, h), Digits[digit], 18, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                if (f > 0) Label(new Rect(cx, (1 - f) * h, digitWidth, h), Digits[(digit + 1) % 10], 18, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            clipDepth--;
            GUI.EndClip();
        }

        // ── 오행 상성표(2026-12-21 사용자 요청): 어느 맵에서나 같은 그림을 전장 오른쪽 아래 끝에 띄운다(예전 소환 오행 룰렛 자리, 룰렛은 지움).
        //    오각형 안에 다섯 오행을 상생 순서로 둥글게 놓고 상극(목→토→수→화→금→목) 화살표를 별 모양으로 잇는다.
        //    아래에 짧게: 극하는 속성 · 주는 피해 +10% · 받는 피해 −10%(맵 설명 없음). ──
        const float MapChartWidth = 152, MapChartPentagon = 132, MapChartHeight = MapChartPentagon + 6 + 64;
        // 명식판 두루마리와 같은 색(2026-12-21 사용자 요청: 어둡지 않게): 종이 바탕 · 나무 갈색 테 · 짙은 갈색 글자
        static readonly Color ScrollPaper = new Color32(241, 214, 180, 245), ScrollWood = new Color32(150, 94, 62, 255),
            ScrollInk = new Color32(84, 50, 30, 255), ScrollGood = new Color32(46, 128, 58, 255);
        static readonly Color GoodTone = new Color32(126, 214, 126, 255);
        Texture2D pentagonTexture;

        Rect MapChartRect(Rect area)
        {
            return new Rect(area.xMax - 12 - MapChartWidth, area.yMax - 12 - MapChartHeight, MapChartWidth, MapChartHeight);
        }

        // 꼭짓점이 위인 정오각형(가장자리는 부드럽게). 색은 GUI.color로 입힌다.
        Texture2D Pentagon
        {
            get
            {
                if (pentagonTexture != null) return pentagonTexture;
                const int size = 128;
                pentagonTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                float apothem = .5f * Mathf.Cos(36 * Mathf.Deg2Rad);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        // 텍스처 y는 아래가 0이라 화면 기준(위가 0)으로 뒤집는다.
                        float px = (x + .5f) / size - .5f, py = .5f - (y + .5f) / size;
                        float far = -1;
                        for (int k = 0; k < 5; k++)
                        {
                            float angle = (-90 + 36 + 72 * k) * Mathf.Deg2Rad;
                            far = Mathf.Max(far, px * Mathf.Cos(angle) + py * Mathf.Sin(angle));
                        }
                        byte a = (byte)(Mathf.Clamp01((apothem - far) * size + .5f) * 255);
                        pixels[y * size + x] = new Color32(255, 255, 255, a);
                    }
                pentagonTexture.SetPixels32(pixels);
                pentagonTexture.Apply();
                return pentagonTexture;
            }
        }

        void DrawMapChart(Rect area)
        {
            if (run.FortunePending) return;
            var r = MapChartRect(area);
            var center = new Vector2(r.center.x, r.y + MapChartPentagon / 2 + 4);
            float outer = MapChartPentagon / 2;
            // 오각형 판: 나무 갈색 테두리(조금 큰 오각형) 위에 종이색 오각형
            var keep = GUI.color;
            GUI.color = new Color(ScrollWood.r, ScrollWood.g, ScrollWood.b, keep.a);
            GUI.DrawTexture(new Rect(center.x - outer, center.y - outer, outer * 2, outer * 2), Pentagon);
            GUI.color = new Color(ScrollPaper.r, ScrollPaper.g, ScrollPaper.b, ScrollPaper.a * keep.a);
            GUI.DrawTexture(new Rect(center.x - outer + 3, center.y - outer + 3, outer * 2 - 6, outer * 2 - 6), Pentagon);
            GUI.color = keep;

            const float radius = 38, node = 12;
            var at = new Vector2[5];
            for (int e = 0; e < 5; e++)
            {
                float angle = (-90 + 72 * e) * Mathf.Deg2Rad;
                at[e] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            var arrow = new Color(ScrollInk.r, ScrollInk.g, ScrollInk.b, .75f);
            for (int e = 0; e < 5; e++)
            {
                int to = (e + 2) % 5;
                Vector2 d = (at[to] - at[e]).normalized, perp = new Vector2(-d.y, d.x);
                Vector2 from = at[e] + d * (node + 1), tip = at[to] - d * (node + 2);
                Segment(from, tip, 1.8f, arrow);
                Segment(tip, tip - d * 6 + perp * 3.5f, 1.8f, arrow);
                Segment(tip, tip - d * 6 - perp * 3.5f, 1.8f, arrow);
            }
            for (int e = 0; e < 5; e++)
            {
                var c = new Rect(at[e].x - node, at[e].y - node, node * 2, node * 2);
                Fill(c, Tones[e], node);
                Outline(c, new Color(0, 0, 0, .55f), 1.5f, node);
                Label(c, "木火土金水".Substring(e, 1), 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            // 아래 설명(맵과 상관없이 같은 글)
            int percent = Mathf.RoundToInt((float)data.counterBonus * 100);
            // 세 줄: 제목 / 주는 피해 … +10% / 받는 피해 … −10%(좌우가 잘리지 않게 줄마다 이름은 왼쪽, 수치는 오른쪽)
            var text = new Rect(r.x, r.y + MapChartPentagon + 6, r.width, 64);
            Fill(text, ScrollWood, 9);
            Fill(Grow(text, -2.5f), ScrollPaper, 7);
            Label(new Rect(text.x, text.y + 4, text.width, 18), "극하는 속성", 13, ScrollInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            Block(new Rect(text.x + 14, text.y + 23, text.width - 28, 1), new Color(ScrollInk.r, ScrollInk.g, ScrollInk.b, .25f));
            float pad = 14, line = text.y + 26;
            Label(new Rect(text.x + pad, line, text.width - pad * 2, 17), "주는 피해", 12, ScrollInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(text.x + pad, line, text.width - pad * 2, 17), $"+{percent}%", 13, ScrollGood, TextAnchor.MiddleRight, FontStyle.Bold);
            Label(new Rect(text.x + pad, line + 17, text.width - pad * 2, 17), "받는 피해", 12, ScrollInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(text.x + pad, line + 17, text.width - pad * 2, 17), $"−{percent}%", 13, ScrollGood, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        // ── 적 정보창(2026-12-21 사용자 요청): 전투 중 적을 누르면 그 옆에 뜬다. 이름 · 체력 · 공격 · 오행(약점 오행). 빈 곳을 누르거나 적이 쓰러지면 닫힌다. ──
        Enemy foeUnder, pickedFoe;
        Vector2 pickedPoint;
        float pickedSize;

        void PickFoe(Rect area)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && GUI.enabled) pickedFoe = foeUnder;
            if (pickedFoe != null && (pickedFoe.hp <= 0 || !run.enemies.Contains(pickedFoe))) pickedFoe = null;
        }

        void DrawFoeCard(Rect area)
        {
            if (pickedFoe == null) return;
            var f = pickedFoe;
            const float h = 128;
            var r = CardRect(pickedPoint, pickedSize, h, area);
            bool boss = f.type == "warden" || f.type == "bounty";
            Color tone = f.element >= 0 && f.element < 5 ? Tones[f.element] : new Color(.6f, .6f, .62f);
            Fill(r, new Color(.06f, .07f, .10f, .95f), 10);
            Outline(r, new Color(tone.r, tone.g, tone.b, .9f), 2, 10);
            float x = r.x + 12, w = r.width - 24;
            // 초상화 · 이름 · 종류
            var face = new Rect(x, r.y + 8, 44, 44);
            Fill(face, new Color(1, 1, 1, .06f), 7);
            string art = "enemies/" + (string.IsNullOrEmpty(f.art) ? f.type : f.art);
            DrawArt(Grow(face, -2), art, Color.white);
            string name = f.type == "bounty" ? $"현상금 보스 {f.boss}" : f.type == "warden" ? "정규 보스" : $"{Name(run.HordeAnimal())} 무리";
            Label(new Rect(face.xMax + 8, r.y + 8, w - 52, 22), name, FitSize(name, 15, w - 52, FontStyle.Bold), boss ? Warn : Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(face.xMax + 8, r.y + 30, w - 52, 18), boss ? "보스" : "적", 11, Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            // 체력 막대
            var bar = new Rect(x, r.y + 58, w, 15);
            float ratio = (float)(f.hp / System.Math.Max(1, f.maxHp));
            Fill(bar, new Color(0, 0, 0, .45f), 4);
            if (ratio > 0) Fill(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * ratio, bar.height - 2), EnemyHealth, 3);
            string hp = $"♥ {Mathf.CeilToInt((float)f.hp)}/{f.maxHp:0}";
            Label(bar, hp, FitSize(hp, 11, bar.width - 8, FontStyle.Bold), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            // 공격 · 오행(약점)
            StatCell(new Rect(x, r.y + 80, w * .34f - 3, 38), "⚔", $"{f.attack}", "공격", new Color32(240, 128, 112, 255));
            var cell = new Rect(x + w * .34f, r.y + 80, w * .66f, 38);
            Fill(cell, new Color(1, 1, 1, .05f), 6);
            if (f.element >= 0 && f.element < 5)
            {
                int weak = (f.element + 3) % 5;   // 이 오행을 극하는 오행
                var chip = new Rect(cell.x + 6, cell.y + 6, 26, 26);
                Fill(chip, tone, 13);
                Label(chip, "木火土金水".Substring(f.element, 1), 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(chip.xMax + 5, cell.y + 2, cell.width - 40, 17), $"{"목화토금수"[f.element]} 속성", 12, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
                Label(new Rect(chip.xMax + 5, cell.y + 19, cell.width - 40, 16), $"약점 <color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(Tones[weak], Color.white, .35f))}>{"木火土金水"[weak]}</color>", 11, Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            else Label(cell, "속성 없음", 12, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // ── 조합 시너지 현황(롤토체스식, 2026-12-15 사용자 요청): 오행·삼합·방합 중 한 종이라도 모이면(효과가 켜지지 않았어도)
        //    오른쪽 위 통계 버튼 바로 아래에 '조합 시너지' 제목을 단 한 창으로 묶어 보인다. 효과가 켜진 줄은 밝게, 아직이면 어둡게. 켜진 줄부터, 많이 모은 순.
        //    줄 = 문양(오행 한자 / 신수 그림) | 위: 이름 · 효과(켜진 단계 금색) / 아래: 단계 묶음 막대 · 모은 수/전체. 창을 누르면 조합 시너지 표를 연다. ──
        // 폭: 일시정지 버튼 왼쪽 끝 ~ 통계 버튼 오른쪽 끝(2026-12-15 사용자 요청: 일시정지 칸 왼쪽을 넘지 않게)
        static float TrackerWidth => FieldW - 10 - AchievementSlot.x;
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
            if (showSynergy || showStats || showAchievements || run.FortunePending) return;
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
            text.fontSize = 11; text.fontStyle = FontStyle.Normal;
            float nameW = Mathf.Min(text.CalcSize(new GUIContent(name)).x + 3, 46);
            Label(new Rect(tx, r.y, nameW, 14), name, FitSize(name, 11, nameW, FontStyle.Bold), on ? Paper : Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            SynergyEffect(new Rect(tx + nameW + 3, r.y, rx - tx - nameW - 3, 14), effect, values, kinds, 10, TextAnchor.MiddleRight);
            // 아래: 켜지는 종 수마다 묶은 칸 막대 + 오른쪽 모은 수/전체
            const float countW = 24;
            SynergyBlocks(new Rect(tx + 1, r.y + 18, rx - tx - countW - 5, 6), kinds, total, values, tone, !on);
            Label(new Rect(rx - countW, r.y + 14, countW, 14), $"{kinds}/{total}", 10, full ? Gold : on ? Cream : Muted, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        // ── 업적(2026-12-15 사용자 요청): 왼쪽 위 트로피 버튼(도감 오른쪽) → 업적 칸.
        //    2026-12-17 사용자 요청: 1열 목록이 위아래로 너무 길어 격자(6열 카드)로. 카드마다 초상화·조건·색 보상이 잘 보이게.
        //    명성은 업적이 아니라 따로 있는 개념(데이터 fame)으로, 트로피 오른쪽 '명성' 버튼의 칸에 보여 준다. ──
        bool showAchievements, showFame;
        // 2026-12-18 사용자 요청: 업적 창은 오른쪽(왼쪽 동물을 보면서), 7열, 칸을 조금 크게. 창 왼쪽 끝은 라운드 띠의 가장 왼쪽 칸, 아래 끝은 명식판 바로 위.
        const int AchievementColumns = 5;   // 2026-12-21 사용자 요청: 7열은 눈에 안 들어와 5열(카드를 넓게)
        const float AchievementCardHeight = 136, AchievementGap = 6, AchievementHead = 32;
        static float AchievementLeft => HudCenter - 150;   // 2026-12-26 좌우 분리: 라운드 띠 왼쪽 끝
        static float AchievementPanelWidth => FieldW - 10 - AchievementLeft;
        static float AchievementCardWidth => Mathf.Floor((AchievementPanelWidth - AchievementGap - 14) / AchievementColumns - AchievementGap);   // 2026-12-17 사용자 요청: 150 → 132 → 106 → 98×94(8열, 조건 한 줄이라 낮게, 24개가 스크롤 없이 3줄)
        float achievementScroll, achievementDragY, achievementDragFrom;
        bool achievementDragging, achievementMoved;
        static readonly Color EssenceTone = new Color32(196, 150, 255, 255), DoneTone = new Color32(140, 224, 140, 255);

        // 업적(achievements)과 명성(fame) 목록을 기억한다.
        DefenseData.Achievement[] achievementSource, plainAchievements, fameAchievements;

        void SplitAchievements()
        {
            if (achievementSource == data.achievements && plainAchievements != null) return;
            achievementSource = data.achievements;
            var all = data.achievements ?? new DefenseData.Achievement[0];
            plainAchievements = all;
            fameAchievements = data.fame ?? new DefenseData.Achievement[0];
        }

        Rect AchievementsButton(Rect area) => new Rect(area.x + AchievementSlot.x, area.y + AchievementSlot.y, AchievementSlot.width, AchievementSlot.height);
        // 2026-12-21 사용자 요청: 명성 버튼은 맨 위 라이프 칸 바로 왼쪽, 두 줄로 지금 업적 수 · 임무 수만("업적 3" · "임무 2"), 폭은 글자에 맞게 좁게.
        const float FameButtonWidth = 72;
        Rect FameButton(Rect area) => new Rect(area.x + HudLeft - 8 - FameButtonWidth, area.y + 8, FameButtonWidth, 40);

        int AchievementRows => (plainAchievements.Length + AchievementColumns - 1) / AchievementColumns;
        float AchievementContent => AchievementRows * (AchievementCardHeight + AchievementGap) + AchievementGap;

        Rect AchievementsPanel(Rect area)
        {
            SplitAchievements();
            float top = area.y + 56, bottom = area.yMax - 8;
            return new Rect(area.x + AchievementLeft, top, AchievementPanelWidth, Mathf.Min(bottom - top, AchievementHead + AchievementContent + 4));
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
            if (data.achievements == null || data.achievements.Length == 0) return;
            SplitAchievements();
            var list = plainAchievements;
            var button = AchievementsButton(area);
            bool over = Hover(button);
            Fill(button, over || showAchievements ? new Color32(44, 58, 70, 240) : new Color32(16, 20, 28, 235), 8);
            Outline(button, showAchievements ? Gold : new Color(.92f, .79f, .51f, .35f), 1.5f, 8);
            Trophy(button.center, Gold);
            int done = 0;
            foreach (var a in list)
                if (run.achieved != null && run.achieved.Contains(a.id)) done++;
            if (Hit(button))
            {
                showAchievements = !showAchievements;
                // 2026-12-21 사용자 요청: 업적 창과 명성 창은 함께 띄울 수 있다(명성은 왼쪽, 업적은 오른쪽이라 겹치지 않음).
                if (showAchievements) showCombos = showStats = showSynergy = false;
                // '업적을 찾아서' 업적: 업적 창을 연 것 자체가 업적
                if (showAchievements && !run.peeked) { run.peeked = true; Save(); }
            }
            DrawFame(area);
            if (!showAchievements) return;

            var panel = AchievementsPanel(area);
            Fill(panel, new Color(.05f, .07f, .10f, .96f), 10);
            Outline(panel, new Color(.92f, .79f, .51f, .45f), 1.5f, 10);
            Trophy(new Vector2(panel.x + 22, panel.y + 17), Gold);
            Label(new Rect(panel.x + 40, panel.y + 3, 200, 26), $"업적  <color=#9AA0A6>{done}/{list.Length}</color>", 15, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            GoldIcon(new Vector2(panel.xMax - 84, panel.y + 17), 7);
            Label(new Rect(panel.xMax - 73, panel.y + 3, 60, 26), run.gold.ToString(), 14, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);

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
            for (int i = 0; i < list.Length; i++)
            {
                float y = AchievementGap - achievementScroll + (i / AchievementColumns) * (AchievementCardHeight + AchievementGap);
                if (y > view.height) break;
                if (y + AchievementCardHeight > 0)
                    AchievementCard(new Rect(AchievementGap + (i % AchievementColumns) * (AchievementCardWidth + AchievementGap), y, AchievementCardWidth, AchievementCardHeight), list[i]);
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

        // 카드(격자 한 칸): 초상화(동물 조건이면 종마다 + 모은 수, 아니면 문양) / 이름 / 조건 / 진행 막대 / 색 보상 줄
        void AchievementCard(Rect r, DefenseData.Achievement a)
        {
            // 보상은 달성하면 자동으로 들어온다(2026-12-17 사용자 결정, 받기 없음).
            bool done = run.achieved != null && run.achieved.Contains(a.id);
            // 이어지는 업적: 앞 단계를 아직 못 깬 업적
            bool waiting = !done && !run.AchievementOpen(a);
            run.AchievementProgress(a, data, out int now, out int goal);
            if (done) now = goal;
            Fill(r, done ? new Color(.07f, .12f, .09f, .95f) : new Color(.09f, .12f, .17f, .97f), 10);
            Outline(r, done ? new Color(DoneTone.r, DoneTone.g, DoneTone.b, .75f) : waiting ? new Color(1, 1, 1, .08f) : new Color(.92f, .79f, .51f, .35f), done ? 1.8f : 1.2f, 10);

            // 초상화 칸
            float inner = r.width - 12;
            bool members = (string.IsNullOrEmpty(a.kind) || a.kind == "own") && a.members != null && a.members.Length > 0;
            if (members)
            {
                int n = a.members.Length;
                bool twoRows = n > 4;
                int perRow = twoRows ? (n + 1) / 2 : n;
                float gap = twoRows ? 2 : 4;
                float slot = Mathf.Min(twoRows ? 20 : 38, (inner - (perRow - 1) * gap) / perRow);
                float rowWidth = perRow * slot + (perRow - 1) * gap;
                for (int k = 0; k < n; k++)
                {
                    int s = a.members[k], have = run.HaveAt(a, k);
                    int need = DefenseRun.CountAt(a, k);
                    bool enough = done || have >= need;
                    Color tone = Tones[s < 12 ? BranchElements[s] : data.ElementOf(s)];
                    int row = twoRows ? k / perRow : 0, col = twoRows ? k % perRow : k;
                    var box = new Rect(r.center.x - rowWidth / 2 + col * (slot + gap), r.y + 6 + row * (slot + 2), slot, slot);
                    Fill(box, enough ? new Color(tone.r, tone.g, tone.b, .38f) : new Color(0, 0, 0, .35f), 6);
                    int tier = Mathf.Clamp(a.tiers != null && k < a.tiers.Length ? a.tiers[k] : a.tier, 0, 3);
                    // 테두리는 조합표처럼 늘 필요한 등급 색(2026-12-21 사용자 요청), 모았으면 조금 굵게. 잠긴 업적만 흐리게.
                    Color edge = s >= 12 ? DivineTone : TierColor(s, tier);
                    Outline(box, waiting ? new Color(edge.r, edge.g, edge.b, .35f) : edge, enough ? 2 : 1.5f, 6);
                    if (!DrawArt(Grow(box, -2), ArtPath(s, tier), enough ? Color.white : new Color(.5f, .5f, .53f, .85f)))
                        Label(box, Name(s).Substring(0, 1), 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                    // 종마다 모은 수(한 줄일 때만, 두 줄이면 아래 진행 막대로)
                    // 2마리 이상 모아야 하는 칸을 모으기 시작했으면(다 못 모았어도) 숫자만 하얗게(2026-12-18 사용자 요청)
                    bool started = !enough && need >= 2 && have > 0;
                    // 달성한 업적은 모은 수 대신 등급 이름을 등급 색으로(2026-12-21 사용자 요청: 깬 뒤에도 새끼·성체·왕·영수 구분)
                    if (!twoRows && done) Label(new Rect(box.x - 6, box.yMax, slot + 12, 14), (s >= 12 ? "신수" : TierNames[tier]) + (need > 1 ? $"×{need}" : ""), 12, s >= 12 ? DivineTone : TierColor(s, tier), TextAnchor.MiddleCenter, FontStyle.Bold);
                    else if (!twoRows) Label(new Rect(box.x - 4, box.yMax, slot + 8, 14), $"{Mathf.Min(have, need)}/{need}", 12, enough ? Gold : started ? Color.white : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
            }
            else AchievementIcon(new Rect(r.center.x - 20, r.y + 8, 40, 40), a, done);
            // 진행 막대는 백귀 퇴치(처치 수)·만석꾼(금전)만, 처음 자리인 보상 줄 바로 위(2026-12-17 사용자 요청)
            bool bar = a.kind == "kills" || a.kind == "gold";
            if (bar)
            {
                var track = new Rect(r.x + 8, r.y + 104, r.width - 16 - 46, 5);
                Fill(track, new Color(1, 1, 1, .10f), 2);
                Fill(new Rect(track.x, track.y, track.width * Mathf.Clamp01(goal > 0 ? (float)now / goal : 0), track.height), done ? DoneTone : Gold, 2);
                Label(new Rect(track.xMax + 1, r.y + 99, 45, 14), $"{Mathf.Min(now, goal)}/{goal}", 11, done ? DoneTone : Cream, TextAnchor.MiddleRight, FontStyle.Bold);
            }

            // 완료 ✔ / 잠김
            if (done) Label(new Rect(r.xMax - 20, r.y + 2, 17, 16), "✔", 13, DoneTone, TextAnchor.MiddleCenter, FontStyle.Bold);
            else if (waiting) Label(new Rect(r.x + 4, r.y + 2, 34, 14), "잠김", 9, Muted, TextAnchor.MiddleLeft, FontStyle.Bold);

            // 5열의 넓어진 카드에 맞춰 이름 14·조건 12로 키우고, 종류별 글자 크기는 통일한다.
            Label(new Rect(r.x + 3, r.y + 60, r.width - 6, 20), a.name, 14, done ? DoneTone : Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            // 동물 조건은 이름을 등급 색으로("개 · 닭×2"), 두 줄까지. 두 줄을 넘으면 데이터의 짧은 요약(goal)을 쓴다(2026-12-17 사용자 요청).
            // 달성한 뒤에도 등급 색은 남긴다(2026-12-21 사용자 요청: 깬 뒤에도 새끼·성체·왕·영수 구분). 색을 빼는 것은 잠긴 업적만.
            string condition = members ? MemberCondition(a, waiting) : a.goal;
            if (members && !FitsTwoLines(condition, r.width - 6)) condition = a.goal;
            Label(new Rect(r.x + 3, r.y + 80, r.width - 6, bar ? 18 : 32), condition, 12, done || waiting ? Muted : Cream, TextAnchor.MiddleCenter, FontStyle.Bold, !bar);

            // 보상 줄: 금전(금색) · 정수(보라) · 부적(하늘색)
            var reward = new Rect(r.x + 3, r.y + 115, r.width - 6, 18);
            Fill(reward, new Color(.96f, .84f, .43f, done ? .05f : .10f), 6);
            RewardLine(reward, a.gold, a.essence, a.ticket, a.ticketCount, 12, done ? .55f : 1);
        }

        // 동물 조건 글(2026-12-17 사용자 요청): 이름을 등급 색으로 "개 · 닭", 두 마리 이상이면 ×n. 신수는 업적 이름(금색)과 다른 청록색.
        //   열두 동물을 다 모으는 업적만 "새끼 1마리씩"처럼 등급(색)과 마리 수로. dim이면 색 없이(완료·잠김). 한 번 만들어 기억한다.
        readonly Dictionary<string, string> memberConditions = new Dictionary<string, string>();
        readonly Dictionary<string, bool> conditionFits = new Dictionary<string, bool>();
        static readonly Color DivineTone = new Color32(120, 220, 200, 255);

        string MemberCondition(DefenseData.Achievement a, bool dim)
        {
            string key = a.id + (dim ? "~" : "");
            if (memberConditions.TryGetValue(key, out var cached)) return cached;
            string Paint(string s, Color c) => dim ? s : $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{s}</color>";
            int n = a.members.Length;
            string line;
            if (n >= 12)
            {
                int tier = Mathf.Clamp(DefenseRun.TierAt(a, 0), 0, 3);
                line = Paint($"{TierNames[tier]} 1마리씩", TierColor(a.members[0], tier));
            }
            else
            {
                var parts = new List<string>();
                for (int k = 0; k < n; k++)
                {
                    int s = a.members[k], need = DefenseRun.CountAt(a, k), tier = Mathf.Clamp(DefenseRun.TierAt(a, k), 0, 3);
                    string name = Name(s) + (need > 1 ? $"×{need}" : "");
                    parts.Add(Paint(name, s >= 12 ? DivineTone : TierColor(s, tier)));
                }
                line = string.Join(" · ", parts);
            }
            memberConditions[key] = line;
            return line;
        }

        // 조건 글이 폭 안에 두 줄 이하로 들어가는가(글자 크기 12, 굵게). 한 번 재고 기억한다.
        bool FitsTwoLines(string value, float width)
        {
            if (conditionFits.TryGetValue(value, out bool fits)) return fits;
            text.fontSize = 12; text.fontStyle = FontStyle.Normal;
            bool wrap = text.wordWrap;
            text.wordWrap = true;
            float two = text.CalcHeight(new GUIContent("가\n가"), width) + 1;
            fits = text.CalcHeight(new GUIContent(value), width) <= two;
            text.wordWrap = wrap;
            conditionFits[value] = fits;
            return fits;
        }

        // 보상을 색으로 한 줄에 가운데 정렬: 엽전 +금전 · 보석 +정수 · 등급 소환권
        static readonly Color TicketTone = new Color32(124, 214, 255, 255), ToastRim = new Color32(255, 214, 92, 255);

        void RewardLine(Rect r, int gold, int essence, int ticket, int ticketCount, int size, float alpha)
        {
            text.fontSize = size; text.fontStyle = FontStyle.Normal; text.wordWrap = false;
            string goldText = gold > 0 ? gold.ToString() : null;
            string essenceText = essence > 0 ? essence.ToString() : null;
            string ticketText = ticket > 0 ? $"{TierNames[ticket - 1]} 부적" + (ticketCount > 1 ? $"×{ticketCount}" : "") : null;
            float icon = size * .55f, space = size * .55f;
            float goldW = goldText == null ? 0 : icon * 2 + 3 + text.CalcSize(new GUIContent(goldText)).x;
            float essenceW = essenceText == null ? 0 : icon * 2 + 3 + text.CalcSize(new GUIContent(essenceText)).x;
            float ticketW = ticketText == null ? 0 : text.CalcSize(new GUIContent(ticketText)).x;
            int parts = (goldText != null ? 1 : 0) + (essenceText != null ? 1 : 0) + (ticketText != null ? 1 : 0);
            float total = goldW + essenceW + ticketW + Mathf.Max(0, parts - 1) * space;
            float x = r.center.x - total / 2, cy = r.center.y;
            var keep = GUI.color;
            GUI.color = new Color(keep.r, keep.g, keep.b, keep.a * alpha);
            if (goldText != null)
            {
                GoldIcon(new Vector2(x + icon, cy), icon);
                Label(new Rect(x + icon * 2 + 3, r.y, goldW, r.height), goldText, size, CoinGold, TextAnchor.MiddleLeft, FontStyle.Bold);
                x += goldW + space;
            }
            if (essenceText != null)
            {
                EssenceIcon(new Vector2(x + icon, cy), icon);
                Label(new Rect(x + icon * 2 + 3, r.y, essenceW, r.height), essenceText, size, EssenceTone, TextAnchor.MiddleLeft, FontStyle.Bold);
                x += essenceW + space;
            }
            if (ticketText != null) Label(new Rect(x, r.y, ticketW + 4, r.height), ticketText, size, TicketTone, TextAnchor.MiddleLeft, FontStyle.Bold);
            GUI.color = keep;
        }

        // ── 명성(2026-12-17 사용자 요청): 업적 칸이 아니라 트로피 오른쪽 '名' 버튼의 칸.
        //    위에 나의 현재 명성(이룬 가장 높은 단계, 없으면 무명), 아래에 단계 카드 한 장을 ◀ ▶로 넘겨 본다(열면 다음 목표 단계).
        //    단계마다 업적 수·임무(현상금 보스 처치) 수 두 막대와 색 보상. ──
        const float FameCardWidth = 236, FameCardHeight = 168, FameArrow = 44, FameNow = 46;
        int famePage;

        Rect FamePanel(Rect area)
        {
            SplitAchievements();
            float w = AchievementGap * 4 + FameArrow * 2 + FameCardWidth;
            return new Rect(area.x + 10, area.y + 56, w, AchievementHead + FameNow + AchievementGap + FameCardHeight + 26);
        }

        void DrawFame(Rect area)
        {
            if (fameAchievements == null || fameAchievements.Length == 0) return;
            int n = fameAchievements.Length;
            var button = FameButton(area);
            bool over = Hover(button);
            // 이룬 단계 수와 가장 높은 단계(현재 명성)
            int done = 0, highest = -1;
            for (int k = 0; k < n; k++)
                if (run.FameDone(fameAchievements[k])) { done++; highest = k; }
            Fill(button, over || showFame ? new Color32(44, 58, 70, 240) : new Color32(16, 20, 28, 235), 8);
            Outline(button, showFame ? Gold : new Color(.92f, .79f, .51f, .35f), 1.5f, 8);
            // 지금 이룬 업적 수 · 임무(현상금 보스 처치) 수
            Label(new Rect(button.x, button.y + 3, button.width, 17), $"업적 <color=#E9C982>{run.AchievedCount(data)}</color>", 12, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(button.x, button.y + 20, button.width, 17), $"임무 <color=#E9C982>{run.bountyTotal}</color>", 12, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (Hit(button))
            {
                showFame = !showFame;
                if (showFame) { showCombos = false; famePage = Mathf.Min(highest + 1, n - 1); }
            }
            if (!showFame) return;

            var panel = FamePanel(area);
            Fill(panel, new Color(.05f, .07f, .10f, .96f), 10);
            Outline(panel, new Color(.92f, .79f, .51f, .45f), 1.5f, 10);
            Label(new Rect(panel.x + 14, panel.y + 5, 160, 30), $"명성  <color=#9AA0A6>{done}/{n}</color>", 17, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(panel.xMax - 200, panel.y + 5, 186, 30), $"업적 <color=#F3E8CE>{run.AchievedCount(data)}</color> · 임무 <color=#F3E8CE>{run.bountyTotal}</color>", 13, Muted, TextAnchor.MiddleRight, FontStyle.Bold);

            // 나의 현재 명성: 단계 원 + 이름(없으면 무명)
            var now = new Rect(panel.x + AchievementGap, panel.y + AchievementHead, panel.width - AchievementGap * 2, FameNow);
            Fill(now, new Color(.96f, .84f, .43f, highest >= 0 ? .12f : .05f), 10);
            Outline(now, new Color(.92f, .79f, .51f, highest >= 0 ? .7f : .25f), 1.2f, 10);
            Label(new Rect(now.x + 12, now.y, 70, now.height), "현재 명성", 12, Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            var medal = new Rect(now.x + 84, now.center.y - 15, 30, 30);
            Fill(medal, highest >= 0 ? Gold : new Color(1, 1, 1, .08f), 15);
            Label(medal, highest >= 0 ? (highest + 1).ToString() : "–", 16, highest >= 0 ? Ink : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            string title = highest >= 0 ? fameAchievements[highest].name : "무명";
            float tw = now.xMax - 10 - (medal.xMax + 10);
            Label(new Rect(medal.xMax + 10, now.y, tw, now.height), title, FitSize(title, 19, tw, FontStyle.Bold), highest >= 0 ? Gold : Muted, TextAnchor.MiddleLeft, FontStyle.Bold);

            // 단계 카드 한 장 + 좌우 화살표
            famePage = Mathf.Clamp(famePage, 0, n - 1);
            float cardY = now.yMax + AchievementGap;
            var left = new Rect(panel.x + AchievementGap, cardY + (FameCardHeight - 60) / 2, FameArrow, 60);
            var right = new Rect(panel.xMax - AchievementGap - FameArrow, left.y, FameArrow, 60);
            if (FameArrowButton(left, "◀", famePage > 0)) famePage--;
            if (FameArrowButton(right, "▶", famePage < n - 1)) famePage++;
            FameCard(new Rect(left.xMax + AchievementGap, cardY, FameCardWidth, FameCardHeight), fameAchievements[famePage], famePage, famePage == highest + 1);
            // 쪽 표시: 아래 점(지금 보는 단계는 크게, 이룬 단계는 금색)
            for (int k = 0; k < n; k++)
            {
                float size = k == famePage ? 9 : 6;
                float cx = panel.center.x + (k - (n - 1) / 2f) * 16;
                Fill(new Rect(cx - size / 2, cardY + FameCardHeight + 9 - size / 2, size, size), k <= highest ? Gold : new Color(1, 1, 1, k == famePage ? .6f : .2f), size / 2);
            }
        }

        bool FameArrowButton(Rect r, string glyph, bool enabled)
        {
            bool on = GUI.enabled;
            GUI.enabled = on && enabled;
            bool over = Hover(r);
            Fill(r, over ? new Color(.12f, .17f, .24f, .96f) : new Color(1, 1, 1, enabled ? .06f : .02f), 10);
            Outline(r, new Color(.92f, .79f, .51f, enabled ? (over ? .9f : .45f) : .12f), 1.5f, 10);
            Label(r, glyph, 18, enabled ? Gold : new Color(1, 1, 1, .2f), TextAnchor.MiddleCenter, FontStyle.Bold);
            bool hit = Hit(r);
            GUI.enabled = on;
            return hit;
        }

        void FameCard(Rect r, DefenseData.Achievement a, int step, bool next)
        {
            bool done = run.FameDone(a);
            Fill(r, done ? new Color(.07f, .12f, .09f, .95f) : new Color(.09f, .12f, .17f, .97f), 10);
            Outline(r, done ? DoneTone : next ? Gold : new Color(1, 1, 1, .12f), done || next ? 2 : 1.2f, 10);
            // 단계 원 + 이름
            var badge = new Rect(r.center.x - 17, r.y + 8, 34, 34);
            Fill(badge, done ? new Color(DoneTone.r, DoneTone.g, DoneTone.b, .25f) : new Color(.92f, .79f, .51f, next ? .25f : .08f), 17);
            Outline(badge, done ? DoneTone : next ? Gold : new Color(1, 1, 1, .2f), 1.5f, 17);
            Label(badge, (step + 1).ToString(), 18, done ? DoneTone : next ? Gold : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (done) Label(new Rect(r.xMax - 24, r.y + 3, 20, 18), "✔", 14, DoneTone, TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(r.x + 6, r.y + 46, r.width - 12, 20), a.name, FitSize(a.name, 14, r.width - 12, FontStyle.Bold), done ? DoneTone : next ? Gold : Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            // 두 막대: 업적 수 · 임무 수
            FameBar(new Rect(r.x + 10, r.y + 74, r.width - 20, 18), "업적", done ? a.count : run.AchievedCount(data), a.count, done);
            FameBar(new Rect(r.x + 10, r.y + 100, r.width - 20, 18), "임무", done ? a.missions : run.bountyTotal, a.missions, done);
            var reward = new Rect(r.x + 4, r.yMax - 30, r.width - 8, 24);
            Fill(reward, new Color(.96f, .84f, .43f, done ? .05f : .10f), 7);
            RewardLine(reward, a.gold, a.essence, a.ticket, a.ticketCount, 12, done ? .55f : 1);
        }

        void FameBar(Rect r, string name, int now, int goal, bool done)
        {
            bool full = now >= goal;
            Label(new Rect(r.x, r.y, 30, r.height), name, 11, Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            var bar = new Rect(r.x + 32, r.center.y - 3, r.width - 32 - 40, 6);
            Fill(bar, new Color(1, 1, 1, .10f), 3);
            Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(goal > 0 ? (float)now / goal : 0), bar.height), done || full ? DoneTone : Gold, 3);
            Label(new Rect(bar.xMax + 2, r.y, 38, r.height), $"{Mathf.Min(now, goal)}/{goal}", 11, full ? DoneTone : Cream, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        // 업적 문양: 동물 조건은 그 동물 그림, 신수 조건은 신수 그림, 재화는 아이콘, 나머지는 기호
        void AchievementIcon(Rect r, DefenseData.Achievement a, bool done)
        {
            Color shade = done ? new Color(.6f, .6f, .62f, .8f) : Color.white;
            Fill(r, new Color(.92f, .79f, .51f, done ? .05f : .10f), r.width / 2);
            string glyph = null;
            switch (a.kind)
            {
                case "yinyang": glyph = "☯"; break;
                case "fame": SkullAndBones(r.center, done ? Muted : Gold); return;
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
                case "lanebuy": glyph = "陣"; break;
                case "level": glyph = "Lv"; break;
                case "start": glyph = "▶"; break;
                case "peek": glyph = "?"; break;
                case "blank": glyph = "꽝"; break;
                case "flip": glyph = "☯"; break;
                case "tier":
                    if (DrawArt(Grow(r, -3), ArtPath(4, Mathf.Clamp(a.tier, 0, 3)), shade)) return;
                    break;
                case "group":
                    if (DrawArt(Grow(r, -3), ArtPath(12, DivineTier), shade)) return;
                    glyph = "合"; break;
                case "pet":
                    if (run.birthAnimal >= 0 && DrawArt(Grow(r, -3), ArtPath(run.birthAnimal, 0), shade)) return;
                    glyph = "♥"; break;
                case "any":
                    if (DrawArt(Grow(r, -3), ArtPath(a.members != null && a.members.Length > 0 ? a.members[0] : 4, Mathf.Clamp(a.tier, 0, 3)), shade)) return;
                    break;
                default:
                    if (a.members != null && a.members.Length > 0) { glyph = a.members.Length >= 12 ? "十二" : null; if (glyph == null) { Trophy(r.center, done ? Muted : Gold); return; } }
                    break;
            }
            if (glyph != null) Label(r, glyph, 22, done ? Muted : Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        }
            // ── 업적 달성 알림(2026-12-17 사용자 요청): 작은 칸 '업적 달성 · 이름 · 보상'이 미끄러져 들어왔다 사라진다.
        //    2026-12-22 사용자 요청: 여럿을 함께 깨면 차례로가 아니라 위로 쌓아 한꺼번에 띄운다(먼저 깬 것이 아래).
        //    명성 알림은 업적과 다른 색(남빛 바탕·은청색 테·名 문양)으로 구분한다.
        //    보일 때 '띠링' 소리, 맨 위 금전·정수 칸에서 +n이 떠오르며 칸이 반짝인다. ──
        sealed class Toast { public DefenseData.Achievement a; public float at, slot = -1; public bool fame; }
        readonly List<Toast> toasts = new List<Toast>();
        float rewardFxAt = -10;
        int rewardFxGold, rewardFxEssence;
        Rect hudGoldCell, hudEssenceCell;
        const float ToastIn = .25f, ToastHold = 2.4f, ToastOut = .4f, RewardFxTime = 1.2f, ToastStagger = .12f;
        const int ToastMax = 6;
        static readonly Color FameRim = new Color32(150, 222, 255, 255);
        AudioSource chimeSource;
        AudioClip chimeClip;

        void DrawAchievementToast()
        {
            float now = Time.unscaledTime;
            if (run.freshAchievements != null && run.freshAchievements.Count > 0)
            {
                // 같은 순간에 깬 것들은 아주 조금씩 늦게 떠올라 쌓이는 것이 보이게 한다. 보상 연출은 합쳐서 한 번.
                int gold = 0, essence = 0, k = 0;
                foreach (var a in run.freshAchievements)
                {
                    toasts.Add(new Toast { a = a, at = now + k++ * ToastStagger, fame = data.fame != null && System.Array.IndexOf(data.fame, a) >= 0 });
                    gold += a.gold; essence += a.essence;
                }
                run.freshAchievements.Clear();
                while (toasts.Count > ToastMax) toasts.RemoveAt(0);
                rewardFxAt = now; rewardFxGold = gold; rewardFxEssence = essence;
                Chime();
            }
            toasts.RemoveAll(o => now - o.at > ToastIn + ToastHold + ToastOut);
            if (toasts.Count == 0 || Event.current.type != EventType.Repaint) return;
            // 자리(2026-12-17 사용자 요청): 정비 때는 소환 버튼 오른쪽(밑에는 소환 부적 버튼이 늘 있다), 전투 중에는 배속 버튼 오른쪽.
            //    맨 아래 칸이 그 자리이고 나머지는 위로 쌓인다. 아래 칸이 사라지면 위 칸들이 부드럽게 내려온다.
            const float w = 240, h = 64, gap = 6;
            // 2026-12-26 좌우 분리: 오른쪽 쪽, 리롤 비용표 바로 위에서 위로 쌓는다.
            float x = BoardRect.xMax - w;
            float baseY = SideCircle.y - 44 - h;
            var keep = GUI.color;
            for (int i = 0; i < toasts.Count; i++)
            {
                var o = toasts[i];
                float t = now - o.at;
                if (t < 0) continue;
                o.slot = o.slot < 0 ? i : Mathf.MoveTowards(o.slot, i, Time.unscaledDeltaTime * 6);
                float slide = 1 - Mathf.Clamp01(t / ToastIn), fade = Mathf.Clamp01((ToastIn + ToastHold + ToastOut - t) / ToastOut);
                var r = new Rect(x, baseY - o.slot * (h + gap) + slide * 24, w, h);
                GUI.color = new Color(1, 1, 1, fade * (1 - slide * .6f));
                DrawToastCard(r, o.a, o.fame);
            }
            GUI.color = keep;
        }

        void DrawToastCard(Rect r, DefenseData.Achievement a, bool fame)
        {
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 6);
            float tx = r.x + 50, tw = r.width - 58;
            if (fame)
            {
                // 명성: 남빛 바탕 + 은청색 테 + 둥근 名 문양, 제목 옆에 단계 번호
                Fill(Grow(r, 4), new Color(.55f, .85f, 1f, .16f + .16f * pulse), 14);
                Fill(r, new Color32(24, 40, 84, 245), 10, Vertical);
                Outline(r, FameRim, 2.5f, 10);
                Outline(Grow(r, -4), new Color(FameRim.r, FameRim.g, FameRim.b, .35f), 1, 7);
                var badge = new Rect(r.x + 9, r.center.y - 18, 36, 36);
                Fill(badge, new Color32(40, 70, 130, 255), 18);
                Outline(badge, FameRim, 2, 18);
                Label(badge, "名", 20, Color.white, TextAnchor.MiddleCenter);
                int stage = System.Array.IndexOf(data.fame, a) + 1;
                Label(new Rect(tx, r.y + 4, tw, 16), $"✦ 명성 상승 · {stage}단계", 12, FameRim, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            else
            {
                // 업적: 붉은 밤색 바탕 + 밝은 금테 + 트로피
                Fill(Grow(r, 4), new Color(1f, .85f, .35f, .18f + .17f * pulse), 14);
                Fill(r, new Color32(92, 34, 22, 245), 10, Vertical);
                Outline(r, ToastRim, 2.5f, 10);
                Trophy(new Vector2(r.x + 26, r.center.y - 2), ToastRim);
                Label(new Rect(tx, r.y + 4, tw, 16), "✦ 업적 달성", 12, ToastRim, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            Label(new Rect(tx, r.y + 20, tw, 22), a.name, FitSize(a.name, 16, tw, FontStyle.Bold), Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            // 보상: 금전(금색) · 정수(보라) · 소환권(하늘색)
            var reward = new Rect(tx - 4, r.y + 42, tw + 4, 18);
            Fill(reward, new Color(0, 0, 0, .28f), 6);
            RewardLine(reward, a.gold, a.essence, a.ticket, a.ticketCount, 13, 1);
        }

        // 맨 위 금전·정수 칸: 보상이 들어오면 칸이 반짝이고 아래에서 +n이 떠올라 칸으로 빨려 들어간다(띠링).
        void RewardFloat()
        {
            float t = Time.unscaledTime - rewardFxAt;
            if (t < 0 || t > RewardFxTime || Event.current.type != EventType.Repaint) return;
            float k = t / RewardFxTime, flash = 1 - k;
            RewardPop(hudGoldCell, rewardFxGold, k, flash, CoinGold);
            if (rewardFxEssence > 0) RewardPop(hudEssenceCell, rewardFxEssence, k, flash, new Color32(196, 150, 255, 255));
        }

        void RewardPop(Rect cell, int amount, float k, float flash, Color tone)
        {
            if (amount <= 0 || cell.width <= 0) return;
            Outline(Grow(cell, -3), new Color(tone.r, tone.g, tone.b, .9f * flash), 2, 8);
            Fill(Grow(cell, -4), new Color(tone.r, tone.g, tone.b, .18f * flash), 8);
            // 칸 아래 30px에서 칸 가운데로 올라오며(처음엔 살짝 튀어 오름) 사라진다.
            float rise = 1 - (1 - k) * (1 - k);
            var label = new Rect(cell.x, cell.yMax + 26 - rise * 34, cell.width, 22);
            var keep = GUI.color;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((1 - k) * 1.6f));
            Label(label, $"+{amount}", 17, tone, TextAnchor.MiddleCenter, FontStyle.Bold);
            GUI.color = keep;
        }

        // '띠링': 높은 두 음(E6 → A6)이 짧게 울리고 사라지는 소리를 코드로 만든다(소리 파일·라이선스 필요 없음).
        void Chime()
        {
            if (chimeClip == null)
            {
                const int rate = 44100;
                int length = (int)(rate * .45f);
                var samples = new float[length];
                for (int i = 0; i < length; i++)
                {
                    float time = (float)i / rate, value = 0;
                    value += Mathf.Sin(2 * Mathf.PI * 1318.5f * time) * Mathf.Exp(-time * 14);
                    if (time > .09f) value += Mathf.Sin(2 * Mathf.PI * 1760f * (time - .09f)) * Mathf.Exp(-(time - .09f) * 9);
                    samples[i] = value * .35f;
                }
                chimeClip = AudioClip.Create("chime", length, 1, rate, false);
                chimeClip.SetData(samples, 0);
            }
            if (chimeSource == null) chimeSource = gameObject.AddComponent<AudioSource>();
            chimeSource.PlayOneShot(chimeClip, .6f);
        }
        // ── 소환 부적(선택 소환권): 보스·명성으로 받는 부적(새끼·성체·왕). 2026-12-18 사용자 요청: 부적 버튼은 하나로 합쳐
        //    소환 버튼 바로 밑에 늘 두고(없어도), 버튼 오른쪽에 등급마다 가진 장 수를 등급 색으로 작게 보인다. 하나라도 있으면 금색 점.
        //    누르면 명식판 위에 부적 칸이 열리고, 위쪽 새끼·성체·왕 탭을 누르면 그 등급 화면으로 바뀐다. 열두 동물 중 하나를 누르면 소환. ──
        bool ticketOpen;
        int ticketTier;        // 열린 칸에서 고른 탭(등급)
        const float TicketButton = 54, TicketCounts = 48;
        bool TicketShown => run != null && run.Editable && !run.FortunePending;
        static Rect TicketPanel => new Rect(BoardRect.center.x - 206, PanelBottom - 214, 412, 214);
        static string TicketName(int tier) => $"{TierNames[tier]} 부적";

        // 탭으로 보이는 등급: 새끼·성체·왕은 늘, 영수 부적은 가졌을 때만
        bool TicketTab(int tier) => tier <= 2 || run.TicketCount(tier) > 0;

        // 부적 버튼 + 오른쪽 장 수 칸(한 덩어리, 소환 버튼 아래 가운데)
        static Rect TicketGroupRect
        {
            get
            {
                float w = TicketButton + 4 + TicketCounts;
                return new Rect(DockButton(Dock.Bounty).xMax + DockGap, ActionRowBottom - DockSize + (DockSize - TicketButton) / 2, w, TicketButton);   // 2026-12-26: 임무 버튼 오른쪽
            }
        }

        bool OverTickets(Vector2 screen)
        {
            if (!TicketShown) return false;
            return TicketGroupRect.Contains(screen) || ticketOpen && TicketPanel.Contains(screen);
        }

        void DrawTickets()
        {
            if (!TicketShown) { ticketOpen = false; return; }
            var group = TicketGroupRect;
            var r = new Rect(group.x, group.y, TicketButton, TicketButton);
            int total = 0;
            for (int t = 0; t < 4; t++) total += run.TicketCount(t);
            bool over = Hover(group), have = total > 0;
            Fill(group, ticketOpen || over ? new Color(.12f, .17f, .24f, .96f) : new Color(.05f, .07f, .11f, .92f), 10);
            Outline(group, ticketOpen ? Gold : new Color(Gold.r, Gold.g, Gold.b, have ? .7f : .25f), ticketOpen ? 2 : 1.5f, 10);
            TalismanGlyph(new Rect(r.center.x - 14, r.y + 7, 28, 40), Gold, have ? 1 : .4f);
            // 오른쪽: 새끼·성체·왕 장 수(등급 색, 0이면 흐리게)
            for (int t = 0; t < 3; t++)
            {
                int n = run.TicketCount(t);
                Color tone = BasicTierColors[t];
                Label(new Rect(r.xMax + 2, group.y + 3 + t * 16, TicketCounts - 6, 16), $"{TierNames[t]} {n}", 11,
                    n > 0 ? tone : new Color(tone.r, tone.g, tone.b, .35f), TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            if (have) Fill(new Rect(group.xMax - 11, group.y + 4, 8, 8), Gold, 4);
            if (Hit(group))
            {
                ticketOpen = !ticketOpen;
                dock = Dock.None;
                // 열 때: 가진 부적이 있는 가장 낮은 등급 탭부터
                if (ticketOpen) { ticketTier = 0; for (int t = 0; t < 4; t++) if (run.TicketCount(t) > 0) { ticketTier = t; break; } }
            }
            if (ticketOpen) DrawTicketPanel();
        }

        // 부적 모양: 세로로 긴 누런 종이 + 위쪽 등급 색 띠 + 가운데 붉은 '召' 글자
        void TalismanGlyph(Rect r, Color tone, float alpha)
        {
            Fill(Grow(r, 1.5f), new Color(.1f, .06f, .03f, alpha), 3);
            Fill(r, new Color(.96f, .86f, .55f, alpha), 2);
            Fill(new Rect(r.x, r.y, r.width, r.height * .24f), new Color(tone.r, tone.g, tone.b, alpha), 2);
            Label(new Rect(r.x, r.y + r.height * .2f, r.width, r.height * .8f), "召", Mathf.RoundToInt(r.width * .62f), new Color(.78f, .12f, .1f, alpha), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        void DrawTicketPanel()
        {
            if (!TicketTab(ticketTier)) ticketTier = 0;
            int tier = ticketTier, count = run.TicketCount(tier);
            Color tone = BasicTierColors[tier];
            var r = TicketPanel;
            Fill(r, new Color(.07f, .09f, .13f, .96f), 12);
            Outline(r, tone, 2, 12);
            // 위쪽 탭: 새끼 · 성체 · 왕(+영수 부적이 있으면 영수). 누르면 그 등급 화면으로 바뀐다. 탭마다 장 수.
            float tx = r.x + 10;
            for (int t = 0; t < 4; t++)
            {
                if (!TicketTab(t)) continue;
                var tab = new Rect(tx, r.y + 6, 86, 36);
                bool on = t == tier, tabOver = Hover(tab);
                Color tc = BasicTierColors[t];
                int n = run.TicketCount(t);
                Fill(tab, on ? new Color(tc.r * .35f, tc.g * .35f, tc.b * .35f, .95f) : CellFill(tabOver), 8);
                Outline(tab, on ? tc : new Color(tc.r, tc.g, tc.b, .3f), on ? 2 : 1, 8);
                TalismanGlyph(new Rect(tab.x + 8, tab.y + 6, 16, 24), tc, n > 0 ? 1 : .4f);
                Label(new Rect(tab.x + 28, tab.y, tab.width - 30, tab.height), $"{TierNames[t]} {n}", 14, n > 0 || on ? tc : new Color(tc.r, tc.g, tc.b, .45f), TextAnchor.MiddleLeft, FontStyle.Bold);
                if (Hit(tab)) ticketTier = t;
                tx += 92;
            }
            var close = new Rect(r.xMax - 52, r.y + 4, 44, 40);
            Fill(close, CellFill(Hover(close)), 8);
            Label(close, "✕", 16, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (Hit(close)) { ticketOpen = false; return; }
            bool have = count > 0;
            // 12마리를 6×2로: 그 등급 그림 + 이름(진영 마리 수를 넘으면 이름이 빨강)
            const float cell = 62, gap = 4;
            float x0 = r.x + (r.width - (6 * cell + 5 * gap)) / 2, y0 = r.y + 48;
            for (int s = 0; s < 12; s++)
            {
                var box = new Rect(x0 + s % 6 * (cell + gap), y0 + s / 6 * (cell + 18 + gap), cell, cell + 16);
                bool over = Hover(box), full = run.LaneCount(s % 2) >= run.LaneLimit(data);
                Color element = Tones[BranchElements[s]];
                Fill(box, over ? new Color(element.r, element.g, element.b, .35f) : new Color(1, 1, 1, .06f), 8);
                Outline(box, over ? element : new Color(1, 1, 1, .14f), over ? 1.5f : 1, 8);
                var art = new Rect(box.x + 4, box.y + 2, cell - 8, cell - 8);
                if (!DrawArt(art, ArtPath(s, tier), Color.white)) Label(art, Name(s).Substring(0, 1), 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(box.x, box.yMax - 18, box.width, 16), Name(s), 11, full ? Warn : Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                int firstId = run.nextId;
                if (Hit(box) && run.UseTicket(s, data, Draw, tier))
                {
                    // 소환 버튼과 같은 소환 연출
                    float now = Time.unscaledTime;
                    foreach (var b in run.beasts) if (b.id >= firstId) summonFx[b.id] = now;
                    Save();
                    Notify($"{Name(s)} {TierNames[tier]} 소환" + (full ? " · 진영 마리 수 초과" : ""), full);
                    return;
                }
            }
            // 부적이 없을 때: 설명 없이 격자만 어둡게 덮는다(2026-12-17 사용자 요청).
            if (!have) Fill(new Rect(x0 - 4, y0 - 4, 6 * cell + 5 * gap + 8, 2 * (cell + 16) + 18 + gap + 8), new Color(.04f, .05f, .08f, .62f), 8);
        }
    }
}
