using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Cheonmyeongrok.DefenseRun;

namespace Cheonmyeongrok
{
    // 화면 코드는 두 파일로 나눈다: 전장·명식판(이 파일), 시작 화면·일시정지·시너지 현황(SanctuaryHome.cs).
    public sealed partial class Sanctuary : MonoBehaviour
    {
        const string SaveKey = "Cheonmyeongrok.Unity.Defense.v2";
        // 오른쪽 열 디자인: 동굴 테마(전장과 맞춤) / 기본 테마(예전). 화면 위 버튼으로 바꾸며 선택은 저장된다.
        const string ThemeKey = "Cheonmyeongrok.Unity.Theme";
        bool caveTheme = true;
        Color BoardFill => caveTheme ? new Color(.05f, .07f, .11f, .86f) : (Color)Navy;
        Color PanelFill => caveTheme ? new Color(.05f, .07f, .11f, .86f) : Panel;
        Color PanelEdge => caveTheme ? new Color(.92f, .79f, .51f, .38f) : Color.clear;
        Color CellFill(bool hover) => caveTheme
            ? (hover ? new Color(.20f, .30f, .42f, .92f) : new Color(.08f, .12f, .18f, .9f))
            : (hover ? (Color)new Color32(44, 64, 62, 255) : new Color32(20, 32, 34, 255));

        bool TopButton(Rect r, string caption)
        {
            if (!caveTheme) return Click(r, caption);
            Fill(r, Hover(r) ? new Color(.12f, .17f, .24f, .95f) : new Color(.05f, .07f, .11f, .9f), 8);
            Outline(r, new Color(.92f, .79f, .51f, Hover(r) ? .8f : .45f), 1.5f, 8);
            Label(r, caption, 12, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            return Hit(r);
        }
        // 설계 좌표: 16:9(1422.2×800). 1920×1080 화면이면 1.35배로 꽉 찬다(2026-12-14, 예전 1360×800).
        const float Height = 800, Width = Height * 16 / 9;
        // 동물 크기: 새끼는 그대로, 성체부터 크게. 삼합·방합 유닛은 3단계.
        static readonly float[] BasicSizes = { 68, 98, 124, 190 };   // 영수는 2026-12-23 사용자 요청으로 훨씬 키움(138 → 190)
        static readonly float[] SpecialSizes = { 74, 96, 174 };   // 신수(2단계)는 2026-12-15 1.5배로 키움
        // 모든 캐릭터(아군·적·보스) 크기 배율(2026-12-14 사용자 요청으로 80%). 그림·누르는 칸·체력 막대가 함께 줄어든다.
        const float CharacterScale = .8f;
        // rok 그림(2026-12-14): 동물은 512 캔버스 안에 단계별 크기가 그대로 들어 있고, 신수는 440 캔버스다.
        // 전장에서는 rok 게임의 배율대로 그린다(동물 0.54 × 단계 1/0.83/0.79/0.81).
        // 신수는 캔버스 높이 275: 그림 평균 키 약 233으로 영수(약 164)보다 훨씬 크게(2026-12-15 사용자 요청, 183에서 1.5배. rok은 140).
        // RokToScreen: rok 전장 1px → 이 화면 px. 전장 전체 크기는 이 값 하나로 맞춘다(전투 화면 비율에 맞춰 0.8 → 0.72).
        const float RokToScreen = .72f, RokGuardianHeight = 275;
        static readonly float[] RokStageScale = { .54f, .54f * .83f, .54f * .79f, .54f * .81f * 1.5f };   // 영수 그림 1.5배(2026-12-23 사용자 요청)
        static readonly string[] Pillars = { "연주", "월주", "일주", "시주" };
        static readonly string[] PhaseNames = { "명식", "정비", "전투 중", "방어 성공", "원정 승리", "산문 함락" };
        static readonly string[] LaneNames = { "양진", "음진" };
        static readonly Color Gold = new Color32(234, 201, 130, 255);
        static readonly Color Ink = new Color32(14, 24, 27, 255);
        static readonly Color Paper = new Color32(243, 232, 206, 255);
        static readonly Color Warn = new Color32(232, 110, 92, 255);
        static readonly Color Panel = new Color32(27, 44, 44, 255);
        static readonly Color TrioTone = new Color32(190, 150, 255, 255);
        static readonly Color SeasonTone = new Color32(110, 220, 196, 255);
        // 목 초록, 화 빨강, 토 은색, 금 금색, 수 파랑
        static readonly Color[] Tones = { new Color32(70,140,95,255), new Color32(176,84,68,255), new Color32(160,166,174,255), new Color32(196,160,72,255), new Color32(66,111,160,255) };

        readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        DefenseData data;
        DefenseRun run;
        GUIStyle text, button;
        double elapsed;
        // 배속: 버튼을 누를 때마다 1 → 2 → … → MaxSpeed → 1
        const int MaxSpeed = 5;
        int speed = 1;
        int selected = -1, dragging = -1, pendingTarget = -1, pendingFodder = -1;
        Vector2 dragFrom;
        bool paused, codex, confirmReset, noticeWarn;
        string notice = "";
        Vector2 scroll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindAnyObjectByType<Sanctuary>() == null) new GameObject("Cheonmyeongrok").AddComponent<Sanctuary>();
        }

        void Awake()
        {
            data = JsonUtility.FromJson<DefenseData>(Resources.Load<TextAsset>("DefenseData").text);
            caveTheme = PlayerPrefs.GetInt(ThemeKey, 1) == 1;
            Application.targetFrameRate = 60;
            // 처음이면 생년월일 입력부터, 아니면 홈 화면(판은 홈에서 고를 때 읽는다)
            profile = LoadProfile();
            if (profile == null) view = View.Birth;
            else EnterHome(false);
        }

        // 저장 칸(원정 SaveKey / 연습 PracticeKey)에서 판을 읽는다. 없거나 깨졌으면 새 판.
        DefenseRun LoadRun(string key)
        {
            DefenseRun loaded = null;
            if (PlayerPrefs.HasKey(key))
            {
                try { loaded = JsonUtility.FromJson<DefenseRun>(PlayerPrefs.GetString(key)); }
                catch (System.ArgumentException) { loaded = null; }
            }
            bool fresh = false;
            if (loaded?.hand == null || loaded.hand.Length != 4 || loaded.beasts == null || loaded.wards == null || loaded.wards.Length != 2)
            { loaded = New(data, Draw); fresh = true; }
            loaded.EnsurePlaced(data, Draw);
            // 예전 저장의 사신·계절 동물 등급(0–3)을 3단계 범위로 맞춘다.
            loaded.Migrate(data);
            loaded.practice = key == PracticeKey;
            // 새 원정은 명식의 선물(띠 동물 새끼·일간 오행 강화·재성 금전)과 시작한다(연습 판은 빈손).
            if (fresh && key == SaveKey && profile != null) loaded.Blessing(profile.Pillars, data, Draw);
            return loaded;
        }

        // ── 연습 모드: 위쪽 "연습" 버튼으로 원정 판과 연습 판을 오간다(각자 따로 저장). ──
        const string PracticeKey = "Cheonmyeongrok.Unity.Practice.v1";
        bool practicing;
        int practiceTier = 2;   // 연습 칸에서 고른 등급(기본 왕)

        void TogglePractice()
        {
            Save();
            practicing = !practicing;
            int keepMap = run.map;
            run = LoadRun(practicing ? PracticeKey : SaveKey);
            if (run.map < 0) run.map = keepMap;   // 맵이 없던 판이면 지금 맵을 이어 쓴다
            ResetBeastFx(false);
            selected = dragging = pendingTarget = pendingFodder = -1;
            paused = false; elapsed = 0; notice = ""; confirmReset = false; codex = false; sajuGuide = false;
            Save();
        }

        static int Draw(int count) => Random.Range(0, count);

        // 라운드를 막으면(방어 성공) 잠깐 결과를 보여 준 뒤 자동으로 다음 라운드 명식으로 넘어간다.
        const float ClearPause = 1.5f;
        float clearedAt = -1;

        void Update()
        {
            if (run == null || view != View.Game) return;
            if (run.phase == Phase.Clear && !codex && !sajuGuide && !confirmReset && !paused)
            {
                if (clearedAt < 0) clearedAt = Time.unscaledTime;
                else if (Time.unscaledTime - clearedAt >= ClearPause) { run.Advance(data, Draw); Save(); clearedAt = -1; }
                return;
            }
            clearedAt = -1;
            if (paused || codex || sajuGuide || confirmReset || run.phase != Phase.Fight) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, .25f) * speed;
            while (elapsed >= data.tick && run.phase == Phase.Fight)
            {
                elapsed -= data.tick;
                run.Tick(data);
                // 실제 시간 약 1초마다 저장(배속이 빨라도 저장 횟수는 늘지 않게)
                if (run.tickCount % (10 * speed) == 0 || run.phase != Phase.Fight) Save();
            }
        }

        void OnApplicationPause(bool suspending) { if (suspending) Save(); }
        void OnApplicationQuit() => Save();

        void Save()
        {
            if (run == null || view != View.Game) return;
            // 저장할 때마다 업적 달성을 확인한다(동물·재화·기록이 바뀐 뒤에 저장하므로). 보상은 자동, 알림은 오른쪽 아래(DrawAchievementToast).
            run.CheckAchievements(data);
            PlayerPrefs.SetString(practicing ? PracticeKey : SaveKey, JsonUtility.ToJson(run));
            PlayerPrefs.Save();
        }

        void Notify(string message, bool warn) { notice = message; noticeWarn = warn; }

        void OnGUI()
        {
            if (text == null)
            {
                var font = Resources.Load<Font>("Cheonmyeongrok");
                text = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleLeft, richText = true };
                button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 15, richText = true };
            }
            clipStack.Clear(); ClipShift = Vector2.zero;   // 지난 프레임에 닫히지 않은 클립 기록이 남지 않게
            float scale = Mathf.Min(Screen.width / Width, Screen.height / Height);
            WarmFont(scale);
            var shake = ShakeOffset() * scale;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - Width * scale) / 2 + shake.x, (Screen.height - Height * scale) / 2 + shake.y),
                Quaternion.identity, new Vector3(scale, scale, 1));
            // 시작 화면(생년월일·내 명식·홈)
            // 장면 전환(페이드) 중에는 누르기를 막고, 화면이 다 어두워진 순간에 다음 장면으로 바꾼다.
            FadeInput();
            if (view != View.Game || run == null) DrawFront();
            else { DrawGame(); DrawHurt(); }
            DrawFade();
        }

        // 글꼴 캐시 미리 채우기(2026-12-21: 명식판 한자·숫자가 다른 글자(金 → 주)로 찍히던 문제).
        //   Unity 동적 글꼴은 처음 쓰는 글자·크기를 그때그때 캐시(글자 그림판)에 넣다가 넘치면 판을 다시 만드는데,
        //   그 순간 이미 그려 둔 글자가 엉뚱한 칸을 가리켜 다른 글자로 보일 수 있다. 화면 배율이 바뀔 때 명식판·정보줄 글자를
        //   실제 그릴 크기로 한꺼번에 넣어, 판을 다시 만드는 일이 화면을 그리는 도중에 일어나지 않게 한다.
        float warmedScale;
        const string WarmBoardGlyphs = "木火土金水甲乙丙丁戊己庚辛壬癸子丑寅卯辰巳午未申酉戌亥갑을병정무기경신임계자축인묘진사오미유술해쥐소호랑이토끼용뱀말양원숭닭개돼지음공명성체왕영수×234✦ ·";
        const string WarmDigits = "0123456789+-/×◆↻ 무료회부터";
        void WarmFont(float scale)
        {
            var font = text != null ? text.font : null;
            if (font == null || Event.current.type != EventType.Layout || Mathf.Abs(scale - warmedScale) < .001f) return;
            warmedScale = scale;
            float board = scale * BoardScreenWidth / Mathf.Max(1, BoardWidth) * BoardReferenceScale;
            foreach (int size in new[] { 94, 40, 38, 34, 32, 30 })
                font.RequestCharactersInTexture(WarmBoardGlyphs, Mathf.Max(1, Mathf.RoundToInt(size * board)), FontStyle.Normal);
            for (int size = 10; size <= 22; size++)
            {
                font.RequestCharactersInTexture(WarmDigits, Mathf.Max(1, Mathf.RoundToInt(size * scale)), FontStyle.Normal);
                // 전장(정보줄 포함)은 FieldScale배로 줄여 그린다(2026-12-26 좌우 분리)
                font.RequestCharactersInTexture(WarmDigits, Mathf.Max(1, Mathf.RoundToInt(size * scale * FieldScale)), FontStyle.Normal);
            }
        }

        void DrawGame()
        {
            // 대운을 고르는 동안에는 대운 화면만 입력을 받는다(다른 버튼보다 먼저 이벤트를 가져간다).
            if (run.FortunePending) FortuneInput();
            else fortuneAt = -1;
            Block(new Rect(0, 0, Width, Height), Ink);
            TrackNewBeasts();
            TrackHurt();
            // 새 원정 시작 연출 중에는 누르기를 막고 전장(과 띠 선물)만 그린다. 명식판·버튼은 그 뒤에 나타난다.
            bool intro = IntroHiding;
            if (intro && Event.current.isMouse) Event.current.Use();
            bool enabled = GUI.enabled;
            bool ended = run.phase == Phase.Won || run.phase == Phase.Lost;
            GUI.enabled = enabled && !codex && !sajuGuide && !confirmReset && !paused && !ended;
            // 2026-12-26 좌우 분리: 왼쪽 동화책 한 권에 전장 삽화, 오른쪽 책상 위 가죽 판에 맨 위 명식판, 그 밑 명령 줄(리롤 비용·소환), 그 밑 장부(강화·임무·부적·뽑기).
            DrawBook();
            BeginField();
            DrawField(FieldArea);
            DrawIntroCaption(FieldArea);
            EndField();
            DrawFieldFrame();
            if (intro) { GUI.enabled = enabled; return; }
            DrawNotice();
            // 전장을 가리지 않으므로 전투 중에도 명식판을 그대로 보이되 누를 수 없고, 아래 버튼(업그레이드·임무·부적)은 숨긴다.
            bool fight = run.phase == Phase.Fight, live = GUI.enabled;
            if (fight) GUI.enabled = false;
            DrawBoard(new Rect(BoardRect.x, BoardRect.y, BoardRect.width, 0));
            GUI.enabled = live;
            DrawBoardSide();
            DrawLedger(live, fight);
            DrawAchievementToast();
            GUI.enabled = enabled && !paused && !ended;
            BeginField();
            if (TopButton(TopRect, practicing ? "원정으로" : "연습")) TogglePractice();
            // 일시정지(ㅣㅣ): 누르면 가운데 창(계속하기·나가기). 대운을 고르는 동안에는 숨긴다.
            if (!run.FortunePending && PauseButton(PauseRect)) { paused = true; confirmQuit = confirmRestart = false; codex = sajuGuide = false; confirmReset = false; }
            // 연습 칸은 정비 때만(전투 중에는 몬스터가 오는 오른쪽을 가리지 않게 숨긴다)
            if (practicing && run.Editable && !run.FortunePending && !showAchievements) DrawPractice();
            EndField();
            GUI.enabled = enabled;
            if (codex) DrawCodex();
            if (sajuGuide) DrawSajuGuide();
            if (confirmReset) DrawReset();
            if (run.FortunePending) DrawFortune();
            // 맨 마지막: 나가기를 고르면 run이 바뀌거나 비므로 뒤에 그리는 것이 없어야 한다.
            if (paused) DrawPauseMenu();
            else if (ended) DrawEndScreen(); else endAt = -1;
        }


        // ── 연습 칸(연습 모드에서만): 등급을 고르고 동물 그림을 누르면 바로 필드에 놓인다. 신수·재화·라운드·필드 비우기. ──
        // 시너지 현황(통계 버튼 아래)이 보이면 그 왼쪽으로 비켜 선다.
        Rect PracticeRect => new Rect(FieldW - 10 - 368 - (trackerShown ? TrackerWidth + 8 : 0), 56, 368, 312);

        void DrawPractice()
        {
            var r = PracticeRect;
            Fill(r, new Color(.05f, .07f, .10f, .95f), 10);
            Outline(r, new Color(.55f, .85f, 1f, .6f), 2, 10);
            bool on = GUI.enabled;
            GUI.enabled = on && run.Editable && !run.FortunePending;
            float x = r.x + 10, y = r.y + 8, w = r.width - 20;
            Label(new Rect(x, y, 200, 30), "연습 · 바로 소환", 15, new Color32(140, 215, 250, 255), TextAnchor.MiddleLeft, FontStyle.Bold);
            // 라운드 − / +
            if (PracticeButton(new Rect(r.xMax - 10 - 40 - 64 - 40, y, 40, 30), "−")) { run.PracticeWave(-1, data); Save(); }
            Label(new Rect(r.xMax - 10 - 40 - 64, y, 64, 30), $"{run.wave}R", 14, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (PracticeButton(new Rect(r.xMax - 10 - 40, y, 40, 30), "+")) { run.PracticeWave(1, data); Save(); }
            y += 36;
            // 등급 탭
            float tw = (w - 3 * 4) / 4;
            for (int t = 0; t < 4; t++)
            {
                var tab = new Rect(x + t * (tw + 4), y, tw, 34);
                bool chosen = practiceTier == t;
                Color tone = BasicTierColors[t];
                Fill(tab, chosen ? new Color(tone.r * .35f, tone.g * .35f, tone.b * .35f, 1) : CellFill(Hover(tab)), 6);
                Outline(tab, chosen ? tone : new Color(tone.r, tone.g, tone.b, .35f), chosen ? 2 : 1, 6);
                Label(tab, TierNames[t], 13, chosen ? tone : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                if (Hit(tab)) practiceTier = t;
            }
            y += 40;
            // 십이지 12마리(누르면 고른 등급으로 소환)
            const float icon = 52, gap = 6;
            for (int s = 0; s < 12; s++)
            {
                var cell = new Rect(x + (s % 6) * (icon + gap), y + (s / 6) * (icon + gap), icon, icon);
                if (PracticeIcon(cell, ArtPath(s, practiceTier), AnimalNames[s], TierColor(s, practiceTier)) && run.PracticeAdd(s, practiceTier, data, Draw))
                {
                    summonFx[run.nextId - 1] = Time.unscaledTime;
                    Save();
                }
            }
            y += icon * 2 + gap + 8;
            // 신수 8종
            float dv = (w - 7 * 4) / 8;
            for (int k = 0; k < 8; k++)
            {
                int species = 12 + k;
                var cell = new Rect(x + k * (dv + 4), y, dv, dv);
                if (PracticeIcon(cell, ArtPath(species, DivineTier), "", TierColor(species, DivineTier)) && run.PracticeAdd(species, DivineTier, data, Draw))
                {
                    summonFx[run.nextId - 1] = Time.unscaledTime;
                    Save();
                }
            }
            y += dv + 10;
            // 재화·비우기
            float bw = (w - 3 * 6) / 4;
            if (PracticeButton(new Rect(x, y, bw, 36), "◆ +10")) { run.PracticeGive(10, 0); Save(); }
            if (PracticeButton(new Rect(x + bw + 6, y, bw, 36), "◆ +50")) { run.PracticeGive(50, 0); Save(); }   // 소울은 없앰(2026-12-21)
            if (PracticeButton(new Rect(x + (bw + 6) * 2, y, bw, 36), "◎ +500")) { run.PracticeGold(500); Save(); }
            if (PracticeButton(new Rect(x + (bw + 6) * 3, y, bw, 36), "비우기")) { run.PracticeClear(); selected = -1; Save(); }
            GUI.enabled = on;
        }

        bool PracticeButton(Rect r, string caption)
        {
            Fill(r, GUI.enabled && Hover(r) ? new Color32(44, 64, 80, 255) : new Color32(22, 30, 40, 255), 6);
            Outline(r, new Color(.55f, .85f, 1f, GUI.enabled ? .55f : .2f), 1.5f, 6);
            Label(r, caption, 12, GUI.enabled ? Paper : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            return Hit(r);
        }

        bool PracticeIcon(Rect r, string path, string caption, Color tone)
        {
            bool over = GUI.enabled && Hover(r);
            Fill(r, over ? new Color(1, 1, 1, .14f) : new Color(1, 1, 1, .06f), 7);
            Outline(r, over ? tone : new Color(tone.r, tone.g, tone.b, .35f), over ? 2 : 1, 7);
            DrawArt(new Rect(r.x + 3, r.y + 2, r.width - 6, r.height - (caption.Length > 0 ? 12 : 4)), path, GUI.enabled ? Color.white : new Color(1, 1, 1, .4f));
            if (caption.Length > 0) Label(new Rect(r.x, r.yMax - 13, r.width, 12), caption, 9, Paper, TextAnchor.MiddleCenter);
            return Hit(r);
        }
        // ── 스킬 연출: 규칙이 남긴 Burst(kind = 연출 이름)를 가져와 시트 그림을 한 번 재생한다.
        //    설정은 Resources/Effects.json에서 읽는다(코드 없이 크기·속도·색·투명도·위치·재생 구간·좌우 뒤집기를 바꾼다).
        //    에디터에서는 1초마다 다시 읽어, 게임을 켠 채로 json을 고치고 저장하면 바로 반영된다. ──
        [System.Serializable] public sealed class EffectSetting
        {
            public string id, sheet;                       // id: 연출 이름(Burst.kind), sheet: Art/ 아래 그림 경로
            public int columns, frames, fps, startFrame, endFrame;
            public float frameWidth, frameHeight, sheetWidth, sheetHeight, pivotX, pivotY;
            public float scale = 1, speed = 1, alpha = 1, offsetX, offsetY;
            public float[] tint;                           // [빨강, 초록, 파랑] 0–1. 비우면 원래 색
            public bool flipX;
        }
        [System.Serializable] sealed class EffectBook { public EffectSetting[] effects; }
        Dictionary<string, EffectSetting> effectBook;
        float effectBookAt = -9;

        EffectSetting EffectOf(string id)
        {
            if (effectBook == null || Application.isEditor && Time.unscaledTime - effectBookAt > 1)
            {
                effectBook = new Dictionary<string, EffectSetting>();
                effectBookAt = Time.unscaledTime;
                var text = Resources.Load<TextAsset>("Effects");
                var book = text != null ? JsonUtility.FromJson<EffectBook>(text.text) : null;
                if (book?.effects != null) foreach (var e in book.effects) if (!string.IsNullOrEmpty(e.id)) effectBook[e.id] = e;
            }
            return effectBook.TryGetValue(id, out var setting) ? setting : null;
        }

        readonly List<(float at, float x, int lane, string id)> skillFx = new List<(float, float, int, string)>();

        // ── 떠오르는 글자: "+1exp"(하늘색)는 적을 잡은 아군 머리 위에서 떠오르며 사라진다(누가 경험치를 먹는지 보이게).
        //    "레벨 업!"(금색)은 아군 머리 위로 떠오르며 사라진다. ──
        readonly List<(float at, Vector2 from, Vector2 to, string text, bool big)> floatText = new List<(float, Vector2, Vector2, string, bool)>();
        static readonly Color ExpTone = new Color32(140, 215, 250, 255);

        void DrawFloatText()
        {
            float now = Time.unscaledTime;
            for (int i = floatText.Count - 1; i >= 0; i--)
            {
                var (at, from, to, text, big) = floatText[i];
                float life = big ? 1.2f : .95f, t = (now - at) / life;
                if (t >= 1) { floatText.RemoveAt(i); continue; }
                Vector2 p;
                if (big) p = from + new Vector2(0, -70 - t * 30);
                else p = from + new Vector2(0, -6 - t * 26);   // "+1exp": 잡은 아군 머리 위에서 톡 떠오른다
                float alpha = t < .75f ? 1 : 1 - (t - .75f) / .25f;
                var rect = new Rect(p.x - 50, p.y - 11, 100, 22);
                Color tone = big ? Gold : ExpTone;
                int size = big ? 16 : 13;
                Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, size, new Color(0, 0, 0, .65f * alpha), TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(rect, text, size, new Color(tone.r, tone.g, tone.b, alpha), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        void DrawSkillFx(Rect area)
        {
            float now = Time.unscaledTime;
            var bursts = run.Bursts;
            for (int i = 0; i < bursts.Count; i++)
            {
                var burst = bursts[i];
                if (burst.kind == "exp")
                {
                    // 잡은 아군 머리 위에서 떠오른다(누가 경험치를 먹는지 보이게).
                    var head = new Vector2((float)burst.tx * area.width, (float)burst.ty * area.height - 40);
                    floatText.Add((now, head, head, $"+{burst.amount}exp", false));
                }
                else if (burst.kind == "levelup")
                {
                    var head = new Vector2((float)burst.x * area.width, (float)burst.y * area.height);
                    floatText.Add((now, head, head, "레벨 업!", true));
                }
                else skillFx.Add((now, (float)burst.x, burst.lane, burst.kind));
            }
            bursts.Clear();
            DrawFloatText();
            if (skillFx.Count == 0) return;
            for (int i = skillFx.Count - 1; i >= 0; i--)
            {
                var (at, x, lane, id) = skillFx[i];
                var fx = EffectOf(id);
                if (fx == null || fx.frames <= 0 || fx.columns <= 0) { skillFx.RemoveAt(i); continue; }
                int last = fx.endFrame > 0 ? Mathf.Min(fx.endFrame, fx.frames - 1) : fx.frames - 1;
                int frame = fx.startFrame + (int)((now - at) * fx.fps * Mathf.Max(.05f, fx.speed));
                if (frame > last) { skillFx.RemoveAt(i); continue; }
                var sheet = Load(fx.sheet);
                if (sheet == null || Event.current.type != EventType.Repaint) continue;
                // 시트 좌표(왼쪽 위 기준) → UV(왼쪽 아래 기준). 시트 원래 크기로 잡아 Unity가 크기를 바꿔 가져와도 맞는다.
                float sw = fx.sheetWidth > 0 ? fx.sheetWidth : sheet.width, sh = fx.sheetHeight > 0 ? fx.sheetHeight : sheet.height;
                int col = frame % fx.columns, row = frame / fx.columns;
                var uv = new Rect(col * fx.frameWidth / sw, 1 - (row + 1) * fx.frameHeight / sh, fx.frameWidth / sw, fx.frameHeight / sh);
                float pivotX = fx.flipX ? fx.frameWidth - fx.pivotX : fx.pivotX;
                if (fx.flipX) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
                // 기준점을 대상 앞 땅(적 발밑 높이)에 두고 offset만큼 옮긴다.
                float groundX = x * area.width + fx.offsetX, groundY = (float)data.LaneCenter(lane) * area.height + Shift(lane) + fx.offsetY;
                var rect = new Rect(groundX - pivotX * fx.scale, groundY - fx.pivotY * fx.scale, fx.frameWidth * fx.scale, fx.frameHeight * fx.scale);
                Color old = GUI.color;
                GUI.color = fx.tint != null && fx.tint.Length >= 3 ? new Color(fx.tint[0], fx.tint[1], fx.tint[2], fx.alpha) : new Color(1, 1, 1, fx.alpha);
                GUI.DrawTextureWithTexCoords(rect, sheet, uv, true);
                GUI.color = old;
            }
        }

        // ── 대운: 10라운드마다 화면 가득 '대운' 글자가 뜨고, 잠시 뒤 화면을 다 덮는 카드 3장 중 하나를 고른다. ──
        const float BossSize = 340;
        const float FortuneSplash = 1.8f, FortuneReadyAt = 2.3f;
        float fortuneAt = -1;
        bool FortuneReady => fortuneAt >= 0 && Time.unscaledTime - fortuneAt >= FortuneReadyAt;

        static Rect FortuneCard(int k)
        {
            const float margin = 26, gap = 22;
            float w = (Width - margin * 2 - gap * 2) / 3;
            return new Rect(margin + k * (w + gap), margin, w, Height - margin * 2);
        }

        void FortuneInput()
        {
            if (fortuneAt < 0) fortuneAt = Time.unscaledTime;
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && FortuneReady)
                for (int k = 0; k < run.fortuneOffer.Length; k++)
                {
                    if (!FortuneCard(k).Contains(e.mousePosition)) continue;
                    if (run.ChooseFortune(k, data))
                    {
                        Notify(run.log.Count > 0 ? run.log[0] : "대운", false);
                        Save();
                    }
                    break;
                }
            if (e.isMouse || e.isKey || e.type == EventType.ScrollWheel) e.Use();
        }

        void DrawFortune()
        {
            if (fortuneAt < 0) fortuneAt = Time.unscaledTime;
            float t = Time.unscaledTime - fortuneAt;
            Block(new Rect(0, 0, Width, Height), new Color(.02f, .02f, .04f, Mathf.Clamp01(t * 3) * .93f));
            if (t < FortuneSplash)
            {
                // '대운' 글자: 서서히 나타나 조금씩 커지다가 사라진다.
                float a = Mathf.Clamp01(t * 2.5f) * Mathf.Clamp01((FortuneSplash - t) * 3);
                int size = Mathf.RoundToInt(260 * (1 + t * .06f));
                Label(new Rect(0, 0, Width, Height - 40), "대운", size, new Color(Gold.r, Gold.g, Gold.b, a), TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(0, Height / 2 + 150, Width, 50), "大運", 40, new Color(Paper.r, Paper.g, Paper.b, a * .8f), TextAnchor.MiddleCenter, FontStyle.Bold);
                return;
            }
            var mouse = Event.current.mousePosition;
            for (int k = 0; k < run.fortuneOffer.Length; k++)
            {
                int id = run.fortuneOffer[k];
                float appear = Mathf.Clamp01((t - FortuneSplash - k * .12f) * 4);
                var r = FortuneCard(k);
                r.y += (1 - appear) * 80;
                bool over = FortuneReady && r.Contains(mouse);
                Color tone = Tones[id % Tones.Length];
                Fill(r, new Color(.07f, .08f, .11f, appear), 20);
                Fill(new Rect(r.x, r.y, r.width, 250), new Color(tone.r, tone.g, tone.b, .28f * appear), 20);
                Outline(r, new Color(Gold.r, Gold.g, Gold.b, (over ? 1 : .45f) * appear), over ? 5 : 2, 20);
                Color ink = new Color(Paper.r, Paper.g, Paper.b, appear);
                Label(new Rect(r.x, r.y + 30, r.width, 170), DefenseRun.FortuneHanja[id], 120, new Color(Gold.r, Gold.g, Gold.b, appear), TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(r.x, r.y + 270, r.width, 70), DefenseRun.FortuneNames[id], 54, ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(r.x + 20, r.y + 345, r.width - 40, 40), DefenseRun.FortuneLines[id], 22, new Color(Muted.r, Muted.g, Muted.b, appear), TextAnchor.MiddleCenter);
                Block(new Rect(r.x + 60, r.y + 410, r.width - 120, 2), new Color(Gold.r, Gold.g, Gold.b, .35f * appear));
                Label(new Rect(r.x + 24, r.y + 430, r.width - 48, 180), DefenseRun.FortuneEffects[id], 30, ink, TextAnchor.MiddleCenter, FontStyle.Bold, true);
                if (FortuneReady)
                    Label(new Rect(r.x, r.yMax - 80, r.width, 50), over ? "▶ 선택" : "선택", 26, over ? Gold : new Color(Muted.r, Muted.g, Muted.b, appear), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        // ── 화면 배치: 좌우 분리(2026-12-26 사용자 요청) ──
        // 왼쪽 = 동화책 한 권(전장만 담는다, 책 종이 구멍 속 삽화), 오른쪽 = 책 밖 책상 위 가죽 판(Tray): 맨 위 명식판, 그 밑 버튼 줄, 그 밑 열리는 칸.
        // 전장은 예전처럼 설계 좌표(FieldW×FieldH)로 그린 뒤 FieldScale배로 줄여 책 안 그림 칸(FieldScreen)에 넣는다(전장 안 배치·규칙은 그대로).
        // FieldW는 맨 위 버튼 줄(조합표·도감·사주 | 명성·라이프·정보줄 | 연습·일시정지·업적·통계)이 한 줄에 들어가는 폭.
        const float FieldW = 1060;
        static readonly Rect BookCoverRect = new Rect(6, 6, 874, Height - 12);
        static readonly Rect BookSheet = new Rect(16, 14, 854, Height - 28);
        static readonly Rect FieldScreen = new Rect(40, 36, 806, Height - 72);   // 종이 여백 약 24(질감이 보이게)
        static float FieldScale => FieldScreen.width / FieldW;
        static float FieldH => FieldScreen.height / FieldScale;
        static Rect FieldArea => new Rect(0, 0, FieldW, FieldH);
        // 오른쪽 가죽 판과 그 안쪽(버튼·칸이 놓이는 곳)
        static Rect Tray => new Rect(BookCoverRect.xMax + 10, 8, Width - 8 - BookCoverRect.xMax - 10, Height - 16);
        static Rect RightPage => Grow(Tray, -12);
        Matrix4x4 fieldOuter;
        int fieldDepth;
        // 전장 좌표로 그리기 시작·끝(드래그·누르기 좌표도 GUI.matrix를 따라 전장 좌표가 된다)
        void BeginField()
        {
            if (fieldDepth++ > 0) return;
            fieldOuter = GUI.matrix;
            GUI.matrix = fieldOuter * Matrix4x4.TRS(FieldScreen.position, Quaternion.identity, new Vector3(FieldScale, FieldScale, 1));
        }
        void EndField()
        {
            if (--fieldDepth > 0) return;
            GUI.matrix = fieldOuter;
        }

        // ── 책상 · 동화책 · 가죽 판(2026-12-26): 그림(Art/ui/storybook/desk, 1422×800 비율)이 있으면 그것을 깔고,
        //    없으면 코드로 책상 나뭇결 · 왼쪽 동화책(가죽 표지 · 손 종이 질감 · 출렁이는 먹선 테두리) · 오른쪽 가죽 판(금실 바느질 · 놋쇠 귀)을 그린다. ──
        static readonly Color BookDesk = new Color32(36, 23, 15, 255), BookCover = new Color32(116, 56, 34, 255), BookCoverEdge = new Color32(58, 26, 14, 255);
        static readonly Color PagePaper = new Color32(247, 235, 207, 255), PageStack = new Color32(222, 200, 158, 255), PageInk = new Color32(92, 60, 34, 255);
        static readonly Color TrayLeather = new Color32(78, 40, 26, 255), Brass = new Color32(201, 158, 82, 255);

        bool deskArt;   // 책상 그림(Art/ui/storybook/desk)이 있으면 코드 그림(종이 질감·테두리)은 그리지 않는다

        void DrawBook()
        {
            var full = new Rect(0, 0, Width, Height);
            deskArt = Paint(full, "ui/storybook/desk", ScaleMode.StretchToFill);
            if (deskArt || Event.current.type != EventType.Repaint) return;
            // 책상: 짙은 나무 + 옅은 가로 나뭇결
            Block(full, BookDesk);
            for (int i = 0; i < 26; i++)
            {
                float y = i * 31 + (i * 7 % 11);
                Block(new Rect(0, y, Width, 1.5f), new Color(0, 0, 0, .10f + .05f * (i % 3)));
                Block(new Rect(0, y + 9, Width, 1), new Color(1, .8f, .55f, .025f));
            }
            // 동화책: 바닥 그림자 → 가죽 표지 → 아래·양옆으로 비죽비죽 겹친 종이(맨 위 종이는 전장 위에 DrawFieldFrame이 덮는다)
            Fill(new Rect(BookCoverRect.x + 4, BookCoverRect.y + 6, BookCoverRect.width, BookCoverRect.height), new Color(0, 0, 0, .35f), 24);
            Fill(BookCoverRect, BookCoverEdge, 24);
            Fill(Grow(BookCoverRect, -3), BookCover, 22);
            var sheet = PaperSheet();
            var keep = GUI.color;
            for (int k = 3; k >= 1; k--)
            {
                GUI.color = Color.Lerp(new Color(.80f, .70f, .55f), new Color(.92f, .85f, .72f), (3 - k) / 3f);
                GUI.DrawTexture(new Rect(BookSheet.x + (k % 2 == 0 ? -1 : 1) * k * 1.3f, BookSheet.y + k * 2.2f, BookSheet.width, BookSheet.height), sheet);
            }
            GUI.color = keep;
            // 책갈피 끈: 책 아래로 붉은 끈이 살짝 삐져나온다
            float rx = BookSheet.x + BookSheet.width * .72f;
            Block(new Rect(rx, BookSheet.yMax - 2, 9, 10), new Color32(160, 38, 34, 255));
            Fill(new Rect(rx - 2, BookSheet.yMax + 5, 13, 4), new Color32(120, 26, 24, 255), 2);

            DrawTray();
        }

        // ── 책 종이(2026-12-26 사용자 요청: 일부러 고르지 않은 손 종이 질감 + 직선이 아닌 삐뚤빼뚤한 곡선 테두리) ──
        //   처음 한 번 코드로 텍스처를 만든다(BookSheet 크기 1px = 설계 좌표 1). 바깥 가장자리는 들쭉날쭉한 종이 끝,
        //   가운데는 전장이 보이는 구멍(FieldScreen보다 0~8 안쪽, 가장자리가 출렁임)이고 그 둘레에 굵기가 들쑥날쑥한 먹선 두 줄,
        //   구멍 안쪽 가장자리에 옅은 그늘. 종이 결: 얼룩진 바탕색 · 누런 반점 · 가로 섬유결 · 잔 입자 · 가장자리로 갈수록 누렇게.
        static Texture2D paperSheet;

        static float RoundBox(float px, float py, Rect r, float radius)
        {
            float qx = Mathf.Abs(px - r.center.x) - (r.width / 2 - radius), qy = Mathf.Abs(py - r.center.y) - (r.height / 2 - radius);
            float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
        }

        static Texture2D PaperSheet()
        {
            if (paperSheet != null) return paperSheet;
            int w = Mathf.RoundToInt(BookSheet.width), h = Mathf.RoundToInt(BookSheet.height);
            var pixels = new Color32[w * h];
            var outer = new Rect(5, 5, w - 10, h - 10);
            var hole = new Rect(FieldScreen.x - BookSheet.x + 4, FieldScreen.y - BookSheet.y + 4, FieldScreen.width - 8, FieldScreen.height - 8);
            Color paper = PagePaper, dim = new Color32(226, 206, 166, 255), fox = new Color32(186, 142, 92, 255), aged = new Color32(205, 172, 120, 255), ink = PageInk;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float px = x + .5f, py = y + .5f;
                    // 바깥 종이 끝: 큰 물결 + 잔 톱니
                    float edge = RoundBox(px, py, outer, 16) + (Mathf.PerlinNoise(px * .012f, py * .012f) - .5f) * 9 + (Mathf.PerlinNoise(px * .09f + 30, py * .09f + 30) - .5f) * 3;
                    float paperAlpha = Mathf.Clamp01(.5f - edge);
                    // 전장 구멍: 느린 물결(±3.5) + 아주 잔 떨림
                    float rim = RoundBox(px, py, hole, 12) + (Mathf.PerlinNoise(px * .009f + 50, py * .009f + 50) - .5f) * 8 + (Mathf.PerlinNoise(px * .05f + 90, py * .05f + 90) - .5f) * 1.4f;
                    Color c;
                    float a;
                    if (rim < -.5f)
                    {
                        // 구멍 안: 투명, 가장자리 8px만 옅은 그늘
                        float s = Mathf.Clamp01(1 + rim / 8);
                        c = new Color(.2f, .12f, .05f);
                        a = .2f * s * s;
                    }
                    else
                    {
                        // 종이 결
                        float tone = Mathf.PerlinNoise(px * .008f, py * .008f) * .65f + Mathf.PerlinNoise(px * .03f + 11, py * .03f + 11) * .35f;
                        c = Color.Lerp(paper, dim, Mathf.Clamp01((tone - .3f) * 1.4f));
                        float spot = Mathf.PerlinNoise(px * .045f + 200, py * .045f + 200);
                        if (spot > .66f) c = Color.Lerp(c, fox, Mathf.Clamp01((spot - .66f) * 1.5f));
                        float fiber = Mathf.PerlinNoise(px * .35f + 7, py * .025f + 3);
                        c = Color.Lerp(c, dim, Mathf.Clamp01((fiber - .58f) * 1.6f));
                        uint hsh = (uint)(x * 73856093) ^ (uint)(y * 19349663);
                        hsh ^= hsh >> 13; hsh *= 0x5bd1e995; hsh ^= hsh >> 15;
                        if ((hsh >> 8 & 1023) < 6) c = Color.Lerp(c, fox, .5f);   // 잔 티끌
                        float grain = ((hsh & 255) / 255f - .5f) * .05f;
                        c = new Color(c.r + grain, c.g + grain, c.b + grain);
                        // 가장자리로 갈수록 누렇게
                        float near = Mathf.Clamp01(1 + edge / 28);
                        c = Color.Lerp(c, aged, near * near * .55f);
                        // 구멍 둘레 먹선: 굵기 2.5~5로 들쑥날쑥, 붓이 마른 듯 군데군데 옅게
                        float width = 2.5f + 2.5f * Mathf.PerlinNoise(px * .02f + 400, py * .02f + 400);
                        float dry = .7f + .3f * Mathf.PerlinNoise(px * .12f + 500, py * .12f + 500);
                        float line = Mathf.Clamp01(width + .5f - rim);
                        // 바깥 가는 선(구멍에서 9~10.5px, 따로 출렁임)
                        float rim2 = RoundBox(px, py, hole, 12) - 9.5f + (Mathf.PerlinNoise(px * .011f + 700, py * .011f + 700) - .5f) * 6;
                        float line2 = Mathf.Clamp01(1.1f - Mathf.Abs(rim2)) * .45f;
                        c = Color.Lerp(c, ink, Mathf.Max(line * dry, line2));
                        a = paperAlpha * Mathf.Clamp01(rim + 1);   // 구멍 가장자리 매끈하게
                    }
                    pixels[(h - 1 - y) * w + x] = new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), (byte)(Mathf.Clamp01(a) * 255));
                }
            paperSheet = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            paperSheet.SetPixels32(pixels);
            paperSheet.Apply(false, true);
            return paperSheet;
        }

        // 오른쪽 가죽 판: 그림자 → 짙은 테 → 가죽 → 금실 바느질(점선) → 네 귀 놋쇠 장식.
        void DrawTray()
        {
            var t = Tray;
            Fill(new Rect(t.x + 4, t.y + 6, t.width, t.height), new Color(0, 0, 0, .35f), 22);
            Fill(t, BookCoverEdge, 22);
            Fill(Grow(t, -3), TrayLeather, 20);
            // 가죽 결: 가장자리 쪽이 조금 더 짙게
            for (int i = 0; i < 6; i++) Outline(Grow(t, -4 - i * 2), new Color(0, 0, 0, .06f * (1 - i / 6f)), 2, 19 - i);
            // 금실 바느질
            var stitch = Grow(t, -9);
            Color thread = new Color(Brass.r, Brass.g, Brass.b, .55f);
            for (float x = stitch.x + 18; x < stitch.xMax - 18; x += 14)
            {
                Block(new Rect(x, stitch.y, 8, 1.5f), thread);
                Block(new Rect(x, stitch.yMax - 1.5f, 8, 1.5f), thread);
            }
            for (float y = stitch.y + 18; y < stitch.yMax - 18; y += 14)
            {
                Block(new Rect(stitch.x, y, 1.5f, 8), thread);
                Block(new Rect(stitch.xMax - 1.5f, y, 1.5f, 8), thread);
            }
            foreach (var p in new[] { new Vector2(t.x, t.y), new Vector2(t.xMax, t.y), new Vector2(t.x, t.yMax), new Vector2(t.xMax, t.yMax) })
            {
                var c = new Vector2(Mathf.Lerp(p.x, t.center.x, 16 / (t.width / 2)), Mathf.Lerp(p.y, t.center.y, 16 / (t.height / 2)));
                Fill(new Rect(c.x - 10, c.y - 10, 20, 20), BookCoverEdge, 10);
                Fill(new Rect(c.x - 8, c.y - 8, 16, 16), Brass, 8);
                Fill(new Rect(c.x - 4, c.y - 5, 6, 5), new Color(1, .95f, .8f, .45f), 3);
            }
        }

        // 전장 위에 맨 위 책 종이를 덮는다: 종이 구멍의 출렁이는 가장자리와 먹선이 전장의 곧은 끝을 가려 손으로 그린 삽화 칸처럼 보인다.
        // (2026-12-26 사용자 요청: 전장 가운데 책등 세로줄은 없앰)
        void DrawFieldFrame()
        {
            if (deskArt || Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(BookSheet, PaperSheet());
        }
        // 명식판: 폭 500(디자인 1130×508을 축소) → 가죽 판 맨 위 가운데(2026-12-26 사용자 요청: 명식판은 위에).
        const float BoardScreenWidth = 500,   // 2026-12-21 사용자 요청: 460은 너무 작아 조금 키움
            BoardScreenHeight = BoardScreenWidth * 508 / 1130;
        static Rect BoardRect => new Rect(Tray.center.x - BoardScreenWidth / 2, Tray.y + 18, BoardScreenWidth, BoardScreenHeight);

        // ── 오른쪽 가죽 판(2026-12-26 사용자 요청: 예전 UI를 따르지 말고 아예 다르게) ──
        //   명식판 밑 = 명령 줄: 왼쪽 리롤 비용 칸, 오른쪽 넓은 붉은 옻칠 '소환' 버튼(전투 중에는 배속 ×1~×5 다섯 칸).
        //   그 밑 = 장부: 위에 책갈피 탭 넷(강화·임무·부적·뽑기), 탭을 누르면 그 쪽이 펼쳐진다. 늘 한 쪽이 펼쳐져 있어 여닫는 칸이 없다.
        static Rect CommandRow => new Rect(BoardRect.x, BoardRect.yMax + 12, BoardRect.width, 64);
        const float SummonWidth = 300;
        static Rect SummonRect => new Rect(CommandRow.xMax - SummonWidth, CommandRow.y, SummonWidth, CommandRow.height);
        static Rect RerollTagRect => new Rect(CommandRow.x, CommandRow.y + 6, CommandRow.width - SummonWidth - 12, CommandRow.height - 12);
        enum Ledger { Upgrade, Bounty, Ticket, Gamble }
        Ledger ledger = Ledger.Upgrade;
        static readonly string[] LedgerNames = { "강화", "임무", "부적", "뽑기" };
        const float LedgerTab = 44, LedgerTabGap = 6;
        static Rect LedgerTabs => new Rect(BoardRect.x, CommandRow.yMax + 14, BoardRect.width, LedgerTab);
        static Rect LedgerPage => new Rect(BoardRect.x, LedgerTabs.yMax - 2, BoardRect.width, Tray.yMax - 14 - (LedgerTabs.yMax - 2));
        static readonly Color LedgerInk = new Color32(38, 24, 16, 250), Lacquer = new Color32(168, 44, 32, 255);

        // 아이콘을 c 둘레로 s배 키워(줄여) 그린다.
        static void ScaledIcon(Vector2 c, float s, System.Action draw)
        {
            var keep = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(s, s), c);
            draw();
            GUI.matrix = keep;
        }

        // 붉은 옻칠 버튼 바탕(소환·뽑기): 짙은 테 → 옻칠(위쪽 밝은 띠) → 금테. 쓸 수 없으면 바랜 갈색. pulse면 바깥 고리가 숨 쉰다.
        void LacquerFace(Rect r, bool can, bool pulse)
        {
            bool over = can && Hover(r);
            if (pulse)
            {
                float p = .5f + .5f * Mathf.Sin(Time.unscaledTime * 4);
                Outline(Grow(r, 5), new Color(1, .85f, .5f, .25f + .45f * p), 2.5f, 18);
            }
            Fill(new Rect(r.x + 2, r.y + 4, r.width, r.height), new Color(0, 0, 0, .35f), 14);
            Fill(r, BookCoverEdge, 14);
            Color face = can ? (over ? Color.Lerp(Lacquer, Color.white, .12f) : Lacquer) : new Color32(92, 72, 58, 255);
            Fill(Grow(r, -3), face, 12);
            Fill(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height * .32f), new Color(1, 1, 1, can ? .12f : .05f), 8);
            Outline(Grow(r, -3), new Color(Gold.r, Gold.g, Gold.b, can ? (over ? 1 : .8f) : .25f), 1.5f, 12);
        }

        // 장부 쪽 안 작은 제목 + 옅은 금줄
        void LedgerHeading(Rect r, string title)
        {
            Label(new Rect(r.x + 2, r.y, 60, r.height), title, 13, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Block(new Rect(r.x + 42, r.center.y, r.width - 42, 1), new Color(Gold.r, Gold.g, Gold.b, .25f));
        }

        // 장부: 펼친 쪽 아래에 깔고, 안 고른 탭은 쪽 뒤에(아래가 가려짐), 고른 탭은 쪽과 한 몸으로 이어 그린다.
        // 탭은 전투 중에도 넘겨 볼 수 있고, 쪽 안 버튼은 정비 때만 눌린다.
        void DrawLedger(bool live, bool fight)
        {
            var tabs = LedgerTabs;
            var page = LedgerPage;
            float w = (tabs.width - LedgerTabGap * 3) / 4;
            bool editable = run.Editable && !run.FortunePending;
            bool[] alert =
            {
                editable && (run.essence >= Enumerable.Range(0, 4).Min(i => run.UpgradeCost(i, false, data)) || run.essence >= Enumerable.Range(0, 5).Min(i => run.ElementUpgradeCost(i, data))),
                editable && run.BountyAvailable(data),
                editable && Enumerable.Range(0, 4).Any(t => run.TicketCount(t) > 0),
                false,
            };
            GUI.enabled = live;
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1)
                {
                    Fill(new Rect(page.x + 3, page.y + 5, page.width, page.height), new Color(0, 0, 0, .3f), 12);
                    Fill(page, BookCoverEdge, 12);
                    Fill(Grow(page, -2), LedgerInk, 11);
                    Outline(Grow(page, -7), new Color(Brass.r, Brass.g, Brass.b, .3f), 1, 8);
                }
                for (int i = 0; i < 4; i++)
                {
                    bool on = ledger == (Ledger)i;
                    if (on != (pass == 1)) continue;
                    var tab = new Rect(tabs.x + i * (w + LedgerTabGap), tabs.y, w, tabs.height);
                    bool over = !on && Hover(tab);
                    if (on)
                    {
                        Fill(new Rect(tab.x, tab.y, tab.width, tab.height + 10), BookCoverEdge, 10);
                        Fill(new Rect(tab.x + 2, tab.y + 2, tab.width - 4, tab.height + 10), LedgerInk, 9);
                        Block(new Rect(tab.x + 10, tab.y + 3, tab.width - 20, 2), new Color(Gold.r, Gold.g, Gold.b, .8f));
                    }
                    else
                    {
                        var back = new Rect(tab.x, tab.y + 5, tab.width, tab.height);
                        Fill(back, BookCoverEdge, 10);
                        Fill(Grow(back, -2), over ? Color.Lerp(TrayLeather, Color.white, .1f) : Color.Lerp(TrayLeather, Color.black, .25f), 9);
                    }
                    float cy = tab.y + (on ? 0 : 5) + tab.height / 2 - 1;
                    var icon = new Vector2(tab.x + 26, cy);
                    Color tone = on ? Gold : new Color(Cream.r, Cream.g, Cream.b, over ? .9f : .6f);
                    if (i == 0) ScaledIcon(icon, .55f, () => UpArrow(icon, tone));
                    else if (i == 1) ScaledIcon(icon, .55f, () => SkullAndBones(icon, tone));
                    else if (i == 2) TalismanGlyph(new Rect(icon.x - 9, icon.y - 13, 18, 26), Gold, on ? 1 : .6f);
                    else ScaledIcon(icon, .6f, () => DiceIcon(icon, tone));
                    Label(new Rect(tab.x + 44, cy - 14, tab.width - 48, 28), LedgerNames[i], 17, tone, TextAnchor.MiddleLeft, FontStyle.Bold);
                    if (alert[i]) Fill(new Rect(tab.xMax - 14, tab.y + (on ? 6 : 11), 8, 8), Gold, 4);
                    if (Hit(tab) && !on)
                    {
                        ledger = (Ledger)i;
                        // 부적 쪽을 펼치면 가진 부적이 있는 가장 낮은 등급부터
                        if (ledger == Ledger.Ticket) { ticketTier = 0; for (int t = 0; t < 4; t++) if (run.TicketCount(t) > 0) { ticketTier = t; break; } }
                    }
                }
            }
            GUI.enabled = live && !fight && editable;
            var inner = Grow(page, -14);
            if (ledger == Ledger.Upgrade) DrawUpgrades(inner);
            else if (ledger == Ledger.Bounty) DrawBountyPage(inner);
            else if (ledger == Ledger.Ticket) DrawTicketPage(inner);
            else DrawGamblePage(inner);
            GUI.enabled = live;
        }

        // 아이콘(0 금전·2 소울·3 정수) + 숫자를 칸 가운데에
        void IconAmount(Rect r, int icon, string value, int size, Color color)
        {
            text.fontSize = size;
            text.fontStyle = FontStyle.Normal;
            float tw = text.CalcSize(new GUIContent(value)).x, s = size * .42f, iw = s * 2, gap = 4;
            float x0 = r.center.x - (iw + gap + tw) / 2;
            var c = new Vector2(x0 + s, r.center.y);
            if (icon == 0) GoldIcon(c, s);
            else if (icon == 2) SoulIcon(c, s * .9f);
            else EssenceIcon(c, s);
            Label(new Rect(x0 + iw + gap, r.y, tw + 6, r.height), value, size, color, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        // 주사위(정수 뽑기): 진한 테두리의 둥근 네모, 네 귀퉁이 눈, 가운데 눈은 보라 보석
        static void DiceIcon(Vector2 c, Color face)
        {
            var body = new Rect(c.x - 18, c.y - 18, 36, 36);
            Fill(Grow(body, 3), Ink, 10);
            Fill(body, face, 8);
            foreach (var d in new[] { new Vector2(-9, -9), new Vector2(9, -9), new Vector2(-9, 9), new Vector2(9, 9) })
                Fill(new Rect(c.x + d.x - 3.5f, c.y + d.y - 3.5f, 7, 7), Ink, 3.5f);
            EssenceIcon(c, 6.5f);
        }

        // ── 정수 뽑기 쪽(2026-12-23 사용자 요청, 2026-12-26 장부 쪽으로): 금전 100을 내고 정수 1~5개(같은 확률)를 뽑는다.
        //   쪽에 설명(엽전 → 보석, 다섯 칸과 확률)이 늘 보이므로 '뽑기' 버튼은 한 번 누르면 바로 뽑는다(예전 두 번 누르기 대신).
        //   뽑으면 버튼 위로 +n이 떠오르고 맨 위 정수 칸이 반짝인다. ──
        float gambleAt = -9;
        int gambleWon;

        void DrawGamblePage(Rect r)
        {
            var g = data.gamble;
            if (g == null || g.prizes == null || g.prizes.Length == 0) return;
            bool can = run.CanGamble(data) && GUI.enabled;
            // 큰 주사위 메달
            var c = new Vector2(r.center.x, r.y + 62);
            Fill(new Rect(c.x - 54, c.y - 54, 108, 108), BookCoverEdge, 54);
            Fill(new Rect(c.x - 50, c.y - 50, 100, 100), new Color32(66, 40, 27, 255), 50);
            Outline(new Rect(c.x - 50, c.y - 50, 100, 100), new Color(Brass.r, Brass.g, Brass.b, .7f), 2, 50);
            ScaledIcon(c, 1.6f, () => DiceIcon(c, Cream));
            // 엽전 100 → 보석 1~5
            float ly = r.y + 136;
            text.fontSize = 18; text.fontStyle = FontStyle.Bold;
            string cost = g.cost.ToString(), range = $"{g.prizes[0]}~{g.prizes[g.prizes.Length - 1]}";
            float cw = text.CalcSize(new GUIContent(cost)).x, rw = text.CalcSize(new GUIContent(range)).x;
            float total = 22 + cw + 36 + 22 + rw, x = r.center.x - total / 2;
            GoldIcon(new Vector2(x + 9, ly + 13), 9);
            Label(new Rect(x + 22, ly, cw + 6, 26), cost, 18, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(x + 22 + cw, ly, 36, 26), "→", 18, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            EssenceIcon(new Vector2(x + 22 + cw + 36 + 9, ly + 13), 8);
            Label(new Rect(x + 22 + cw + 36 + 22, ly, rw + 6, 26), range, 18, new Color32(196, 150, 255, 255), TextAnchor.MiddleLeft, FontStyle.Bold);
            // 다섯 칸: 정수 n · 확률
            int n = g.prizes.Length, sum = 0;
            for (int i = 0; i < n; i++) sum += g.weights != null && i < g.weights.Length ? g.weights[i] : 1;
            const float gap = 8;
            float bw = (r.width - gap * (n - 1)) / n, by = r.y + 174;
            for (int i = 0; i < n; i++)
            {
                var box = new Rect(r.x + i * (bw + gap), by, bw, 58);
                bool last = Time.unscaledTime - gambleAt < 1.2f && g.prizes[i] == gambleWon;
                Fill(box, last ? new Color(.45f, .3f, .62f, .55f) : new Color(1, 1, 1, .05f), 8);
                Outline(box, last ? new Color32(196, 150, 255, 255) : new Color(1, 1, 1, .12f), last ? 2 : 1, 8);
                IconAmount(new Rect(box.x, box.y + 4, box.width, 28), 3, g.prizes[i].ToString(), 20, Paper);
                int weight = g.weights != null && i < g.weights.Length ? g.weights[i] : 1;
                Label(new Rect(box.x, box.y + 33, box.width, 20), $"{Mathf.FloorToInt(weight * 100f / sum + .5f)}%", 13, Muted, TextAnchor.MiddleCenter);
            }
            // 뽑기 버튼
            var button = new Rect(r.center.x - 130, r.y + 256, 260, 60);
            LacquerFace(button, can, false);
            text.fontSize = 22; text.fontStyle = FontStyle.Bold;
            float tw = text.CalcSize(new GUIContent("뽑기")).x, pw = text.CalcSize(new GUIContent(cost)).x;
            float bx = button.center.x - (tw + 18 + 20 + pw) / 2;
            Label(new Rect(bx, button.y, tw + 6, button.height), "뽑기", 22, can ? Paper : Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            GoldIcon(new Vector2(bx + tw + 18 + 8, button.center.y), 8);
            Label(new Rect(bx + tw + 18 + 20, button.y, pw + 6, button.height), cost, 20, can ? Gold : Warn, TextAnchor.MiddleLeft, FontStyle.Bold);
            bool on = GUI.enabled;
            GUI.enabled = on && can;
            if (Hit(button))
            {
                int pick = run.Gamble(data, Draw);
                if (pick >= 0)
                {
                    gambleWon = g.prizes[pick];
                    gambleAt = rewardFxAt = Time.unscaledTime;
                    rewardFxGold = 0; rewardFxEssence = gambleWon;
                    Save();
                }
            }
            GUI.enabled = on;
            Label(new Rect(r.x, r.yMax - 22, r.width, 20), $"뽑은 횟수 {run.gambles}", 12, Muted, TextAnchor.MiddleCenter);
            float t = Time.unscaledTime - gambleAt;
            if (t < 1f)
            {
                var keep = GUI.color;
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01((1 - t) * 2));
                float rise = 1 - (1 - t) * (1 - t);
                var label = new Rect(button.center.x - 40, button.y - 30 - rise * 36, 80, 30);
                EssenceIcon(new Vector2(label.center.x - 16, label.center.y), 10);
                Label(new Rect(label.center.x - 4, label.y, 60, label.height), $"+{gambleWon}", 24, new Color32(196, 150, 255, 255), TextAnchor.MiddleLeft, FontStyle.Bold);
                GUI.color = keep;
            }
        }

        // 오른쪽 위: 새 원정(도감은 왼쪽 위 아이콘, 디자인 전환 버튼은 없앴다)
        // 2026-12-17 사용자 요청: 가운데 정보줄(라이프·재화·총 라운드)과 겹치지 않게 작게 줄여, 정보줄 오른쪽 끝 ~ 일시정지 버튼 사이 가운데에 둔다.
        //   [0] 새 원정(오른쪽) · [1] 연습(왼쪽)
        // 2026-12-26 좌우 분리: 처치 칸(이번 라운드 적 수)을 지워 정보줄 폭 544 → 350(금전·정수·총 라운드).
        const float HudGateWidth = 128, HudGateGap = 10, HudBarWidth = 350, TopButtonWidth = 84, TopButtonGap = 8;
        // 맨 위 줄은 왼쪽부터 조합표·도감·사주 이야기(44씩) → 명성 → 라이프·정보줄, 오른쪽 끝부터 통계·시너지·업적·일시정지·연습.
        const float HudLeft = 10 + 3 * 44 + 2 * 8 + 8 + 72 + 8;   // 라이프 칸 왼쪽 끝(72 = 명성 버튼 폭)
        const float HudCenter = HudLeft + (HudGateWidth + HudGateGap + HudBarWidth) / 2;
        // 2026-12-18 사용자 요청: "새 원정"은 일시정지 안 "새로 시작하기"로 옮겨 버튼은 "연습" 하나(일시정지 바로 왼쪽).
        static Rect TopRect => new Rect(FieldW - 218 - TopButtonGap - TopButtonWidth, 11, TopButtonWidth, 34);

        // 굵은 위 화살표: 진한 외곽선 위에 밝은 선을 겹쳐 선명하게
        static void UpArrow(Vector2 c, Color color)
        {
            Vector2 tip = c + new Vector2(0, -17), bottom = c + new Vector2(0, 17);
            Vector2 left = c + new Vector2(-14, -2), right = c + new Vector2(14, -2);
            Color ink = Ink;
            foreach (var (w, tone) in new[] { (14f, ink), (8f, color) })
            {
                Segment(bottom, tip + new Vector2(0, 4), w, tone);
                Segment(tip, left, w, tone);
                Segment(tip, right, w, tone);
                Fill(new Rect(tip.x - w / 2, tip.y - w / 2, w, w), tone, w / 2);
                Fill(new Rect(left.x - w / 2, left.y - w / 2, w, w), tone, w / 2);
                Fill(new Rect(right.x - w / 2, right.y - w / 2, w, w), tone, w / 2);
                Fill(new Rect(bottom.x - w / 2, bottom.y - w / 2, w, w), tone, w / 2);
            }
        }

        // 해골과 엇갈린 뼈(현상금 보스)
        static void SkullAndBones(Vector2 c, Color bone)
        {
            Color ink = Ink;
            var cross = c + new Vector2(0, 6);
            // 대각선으로 엇갈린 두 뼈(양 끝에 둥근 마디)
            foreach (var d in new[] { new Vector2(1, 1), new Vector2(1, -1) })
            {
                Vector2 a = cross - d * 15, b = cross + d * 15, n = new Vector2(-d.y, d.x) * .5f;
                Segment(a, b, 9, ink);
                foreach (var end in new[] { a, b })
                    foreach (var side in new[] { n * 3.5f, -n * 3.5f })
                        Fill(new Rect(end.x + side.x - 5.5f, end.y + side.y - 5.5f, 11, 11), ink, 5.5f);
                Segment(a, b, 5, bone);
                foreach (var end in new[] { a, b })
                    foreach (var side in new[] { n * 3.5f, -n * 3.5f })
                        Fill(new Rect(end.x + side.x - 3.5f, end.y + side.y - 3.5f, 7, 7), bone, 3.5f);
            }
            // 해골: 둥근 머리 + 턱
            var head = new Rect(c.x - 13, c.y - 20, 26, 24);
            Fill(new Rect(head.x - 2.5f, head.y - 2.5f, head.width + 5, head.height + 5), ink, 14);
            Fill(new Rect(c.x - 9.5f, c.y - 1, 19, 12), ink, 4);
            Fill(head, bone, 12);
            Fill(new Rect(c.x - 7, c.y + 1, 14, 8), bone, 3);
            // 눈·코·이
            Fill(new Rect(c.x - 9, c.y - 12, 7, 7), ink, 3.5f);
            Fill(new Rect(c.x + 2, c.y - 12, 7, 7), ink, 3.5f);
            Fill(new Rect(c.x - 1.5f, c.y - 4, 3, 4), ink, 1.5f);
            Block(new Rect(c.x - 3, c.y + 3, 1.5f, 5), ink);
            Block(new Rect(c.x + 1.5f, c.y + 3, 1.5f, 5), ink);
        }

        // 명식판·버튼·열린 칸·위쪽 버튼 위에서는 전장의 동물을 집지 않는다.
        // 2026-12-26 좌우 분리: 좌표는 전장 좌표. 명식판·버튼·열린 칸은 모두 오른쪽 쪽(전장 밖)이라 전장 밖이면 위로 친다.
        bool OverInterface(Vector2 screen)
        {
            if (!FieldArea.Contains(screen) || PauseRect.Contains(screen)) return true;
            if (practicing && run.Editable && !showAchievements && PracticeRect.Contains(screen)) return true;
            return TopRect.Contains(screen);
        }

        // 안내·기록 한 줄: 명식판 바로 위
        void DrawNotice()
        {
            string message;
            bool warn = false;
            if (notice != "") { message = notice; warn = noticeWarn; }
            else if (run.Editable && run.Find(selected) is Beast b)
            {
                int need = run.XpNeed(b, data);
                var unit = data.UnitAt(b.species);
                message = $"{Name(b.species)} · {TierName(b.species, b.tier)} Lv {b.level} · {unit.role}" + (need > 0 ? "" : " · 최대 레벨") + $" · {LaneNames[b.lane]}";
            }
            else if (run.phase == Phase.Arrange) message = "동물을 끌어 옮기거나 합치세요. 준비되면 오른쪽 해골을 눌러 라운드를 시작합니다.";
            else if (run.phase == Phase.Prepare) message = "";
            else
            {
                message = string.Join("  ·  ", run.log);
            }
            if (string.IsNullOrEmpty(message)) { noticeShown = ""; return; }
            // 새 메시지가 나오면 2초 동안 보여 주고(마지막 0.25초는 흐려지며) 사라진다.
            if (message != noticeShown) { noticeShown = message; noticeAt = Time.unscaledTime; }
            float age = Time.unscaledTime - noticeAt;
            if (age >= NoticeTime) return;
            float alpha = Mathf.Clamp01((NoticeTime - age) / .25f);
            // 바탕은 글자 길이에 딱 맞게(좌우 여백 14)
            text.fontSize = 13;
            text.fontStyle = FontStyle.Normal;
            float width = Mathf.Min(FieldScreen.width - 40, text.CalcSize(new GUIContent(message)).x + 28);
            // 2026-12-26: 전장 아래 끝은 음진 동물 자리가 되어 라운드 띠 바로 밑(전장 위쪽 가운데)에 띄운다.
            var bar = new Rect(FieldScreen.x + HudCenter * FieldScale - width / 2, FieldScreen.y + 120 * FieldScale, width, 28);
            Fill(bar, new Color(.02f, .03f, .05f, .82f * alpha), 14);
            Color tone = warn ? Warn : Gold;
            Label(bar, message, 13, new Color(tone.r, tone.g, tone.b, alpha), TextAnchor.MiddleCenter);
        }

        const float NoticeTime = 2f;
        string noticeShown = "";
        float noticeAt;

        // ── 임무 쪽(현상금 보스 1–6, 2026-12-26 장부 쪽으로 다시 짬): 3×2 카드. 카드 = 보스 번호 · 상태 / 가운데 해골(높은 보스일수록 크게)
        //    / 보상: 금전(엽전) 또는 부적 · 정수(보라 보석) / 놓치면 잃는 라이프. 준비된 보스는 눌러서 도전(다시 누르면 취소).
        //    아래 한 줄: 고른 보스들의 보상 합·잃는 라이프 합(없으면 안내). 경험치는 주지 않는다. ──
        void DrawBountyPage(Rect r)
        {
            int count = run.bountyReady.Length;
            const float gap = 8, infoH = 24;
            int cols = 3, rows = (count + cols - 1) / cols;
            float w = (r.width - gap * (cols - 1)) / cols, h = (r.height - infoH - 6 - gap * (rows - 1)) / rows;
            bool on = GUI.enabled;
            for (int boss = 1; boss <= count; boss++)
            {
                var cell = new Rect(r.x + (boss - 1) % cols * (w + gap), r.y + (boss - 1) / cols * (h + gap), w, h);
                bool ready = run.Editable && run.BountyAvailable(boss, data);
                bool chosen = run.Challenged(boss);
                bool locked = !run.BountyUnlocked(boss, data);
                bool lit = ready || chosen;
                GUI.enabled = on && lit;
                Fill(cell, chosen ? new Color(.35f, .26f, .10f, .96f) : CellFill(Hover(cell)), 9);
                Outline(cell, chosen ? Gold : ready ? new Color(.92f, .79f, .51f, .6f) : new Color(1, 1, 1, .12f), chosen ? 2 : 1, 9);
                // 상태: 아직 열리지 않은 보스 = "n라운드부터 가능", 잡았거나 도전한 뒤 쿨타임 = "n라운드 남음"(빨강, 2026-12-21 사용자 요청).
                int opens = BountyOpen(boss, data), readyAt = run.BountyReady(boss, data);
                bool unopened = !lit && !locked && run.wave < opens && readyAt <= opens;
                bool cooling = !lit && !locked && !unopened && readyAt > run.wave;
                string state = chosen ? "도전" : ready ? "가능"
                    : locked ? $"업적 {run.AchievedCount(data)}/{run.BountyUnlockNeed(boss, data)}"
                    : unopened ? $"{opens}라운드부터"
                    : cooling ? $"{readyAt - run.wave}라운드 남음"
                    : "정비 때 도전";
                GUI.enabled = on;
                Label(new Rect(cell.x, cell.y + 6, cell.width, 20), $"보스 {boss}", 15, lit ? Cream : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(cell.x, cell.y + 26, cell.width, 16), state, FitSize(state, 12, cell.width - 6, FontStyle.Bold),
                    chosen ? Gold : ready ? new Color32(142, 224, 122, 255) : cooling ? new Color32(240, 92, 84, 255) : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                GUI.enabled = on && lit;
                // 가운데 해골: 보스 번호가 클수록 크게
                float skullY = cell.y + 44 + (cell.height - 44 - 56) / 2;
                MiniSkull(new Vector2(cell.center.x, skullY), 18 + boss * 3, lit ? new Color(.95f, .9f, .82f, .9f) : new Color(.8f, .76f, .7f, .3f));
                Block(new Rect(cell.x + 8, cell.yMax - 56, cell.width - 16, 1), new Color(1, 1, 1, .12f));
                // 보상: 왼쪽 금전(없으면 부적 등급×장 수) · 오른쪽 정수
                Color amount = chosen ? Gold : lit ? Paper : Muted;
                var left = new Rect(cell.x, cell.yMax - 52, cell.width / 2, 22);
                var right = new Rect(cell.center.x, cell.yMax - 52, cell.width / 2, 22);
                int coins = BountyGold(boss, data), gems = BountyEssence(boss, data);
                if (coins > 0) IconAmount(left, 0, coins.ToString(), 14, amount);
                else if (BountyTicketCount(boss, data) > 0)
                    Label(left, $"{TierNames[BountyTicket(boss, data) - 1]}×{BountyTicketCount(boss, data)}", 13, amount, TextAnchor.MiddleCenter, FontStyle.Bold);
                else Label(left, "–", 13, new Color(1, 1, 1, .25f), TextAnchor.MiddleCenter);
                if (gems > 0) IconAmount(right, 3, gems.ToString(), 14, amount);
                else Label(right, "–", 13, new Color(1, 1, 1, .25f), TextAnchor.MiddleCenter);
                Label(new Rect(cell.x, cell.yMax - 28, cell.width, 22), $"놓치면 ♥−{data.bounty.penalty[boss - 1]}", 12, lit ? Warn : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                if (unopened)
                {
                    // 아직 열리지 않은 보스: 보상은 그대로 보이고 그 위에 옅은 덮개와 칸 전체 X(2026-12-21 사용자 요청)
                    Fill(cell, new Color(0, 0, 0, .22f), 9);
                    Color red = new Color(.85f, .30f, .27f, .32f);
                    Segment(new Vector2(cell.x + 10, cell.y + 10), new Vector2(cell.xMax - 10, cell.yMax - 10), 2, red);
                    Segment(new Vector2(cell.x + 10, cell.yMax - 10), new Vector2(cell.xMax - 10, cell.y + 10), 2, red);
                    GUI.enabled = on;
                    Label(new Rect(cell.x, cell.y + 26, cell.width, 16), state, FitSize(state, 12, cell.width - 6, FontStyle.Bold), Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                    GUI.enabled = on && lit;
                }
                if (Hit(cell)) { run.SetChallenge(!chosen, boss, data); Save(); }
            }
            GUI.enabled = on;
            var picks = run.Challenges();
            string info = picks.Count > 0
                ? $"보스 {string.Join("·", picks)}" + (picks.Sum(p => BountyGold(p, data)) > 0 ? $" · 금전 +{picks.Sum(p => BountyGold(p, data))}" : "") + (picks.Sum(p => BountyEssence(p, data)) > 0 ? $" · 정수 +{picks.Sum(p => BountyEssence(p, data))}" : "") + (picks.Any(p => BountyTicketCount(p, data) > 0) ? " · " + string.Join("·", picks.Where(p => BountyTicketCount(p, data) > 0).Select(p => $"{TierNames[BountyTicket(p, data) - 1]} 부적 {BountyTicketCount(p, data)}")) : "") + $" · 놓치면 ♥−{picks.Sum(p => data.bounty.penalty[p - 1])}" + (picks.Count > 1 ? " · 동시 출현" : "")
                : run.bounty == Bounty.Active ? "임무 보스 출현"
                : run.bounty == Bounty.Waiting ? "라운드 적 정리 뒤 출현"
                : !run.Editable ? "명식·정비 때 도전"
                : "도전할 보스 선택 · 놓치면 ♥ 감소";
            Label(new Rect(r.x, r.yMax - infoH, r.width, infoH), info, FitSize(info, 12, r.width, FontStyle.Normal), picks.Count > 0 ? Gold : Muted, TextAnchor.MiddleCenter);
        }

        // ── 조합 시너지(2026-12-15 사용자 결정): 전투 통계 버튼 바로 왼쪽 아이콘(오행 다섯 점)으로 여닫는다. 전투 통계 창과는 한 번에 하나만 열린다.
        //    한 줄에 [이름 | 효과 | 칸 막대 모은/전체]. 효과가 켜진 줄은 바탕이 금빛(2026-12-15 사용자 요청으로 두 줄 → 한 줄, 창 높이 약 2/3).
        //    오행(왕부터 셈): 다섯 줄 모두, 칸 = 그 오행 종 수, 모은 종 수만큼 채움.
        //    삼합·방합(영수부터 셈): 네 조합 모두, 칸 = 구성 동물 초상화(영수가 있으면 밝게, 없으면 어둡게). ──
        readonly int[] synergyKinds = new int[5], trioKinds = new int[4], seasonKinds = new int[4];
       bool showSynergy;
        const float SynergyWidth = 310, SynergyRow = 26, SynergyHeader = 26, SynergyTop = 30;
        // 줄 안 칸 위치: 이름 0~SynergyName, 효과 ~SynergyBarX, 칸 막대 SynergyBarX~끝
        const float SynergyName = 40, SynergyBarX = 162;

        Rect SynergyButton(Rect area) => new Rect(area.xMax - 54 - 8 - 44, area.y + 8, 44, 40);

        Rect SynergyRect(Rect area)
        {
            SynergyCounts();
            var button = SynergyButton(area);
            float h = SynergyTop + (SynergyHeader + 5 * SynergyRow)
                      + 2 * (4 + SynergyHeader + 4 * SynergyRow) + 8;
            return new Rect(button.xMax - SynergyWidth, area.y + 56, SynergyWidth, h);
        }

        // 오행·삼합·방합 종 수를 센다(시너지 표와 오른쪽 현황이 함께 쓴다).
        void SynergyCounts()
        {
            for (int e = 0; e < 5; e++) synergyKinds[e] = run.Kinds(e, data);
            for (int g = 0; g < 4; g++)
            {
                trioKinds[g] = run.GroupKinds(DefenseRun.Trios[g]);
                seasonKinds[g] = run.GroupKinds(DefenseRun.Seasons[g]);
            }
        }

        static string SynergyKindName(string kind) => kind switch
        {
            "attack" => "공격", "health" => "체력", "guard" => "방어", "speed" => "공격 속도", "boss" => "보스 피해", _ => ""
        };

        // 효과 글자(글자 바로 옆, 2026-12-15 사용자 요청): 채우면 받는 효과를 단계마다 "체력 +12%", 토처럼 여러 단계면 "방어 +6/10/15%".
        // 지금 켜진 단계 숫자만 금색, 나머지는 회색.
        void SynergyEffect(Rect r, string kind, int[] values, int kinds) => SynergyEffect(r, kind, values, kinds, 12, TextAnchor.MiddleLeft);

        void SynergyEffect(Rect r, string kind, int[] values, int kinds, int size, TextAnchor anchor)
        {
            if (values == null || values.Length == 0) return;
            int now = values[Mathf.Min(kinds, values.Length - 1)];
            string steps = "";
            for (int k = 0, before = 0; k < values.Length; before = values[k], k++)
            {
                if (values[k] <= before) continue;
                bool on = now > 0 && values[k] == now;
                steps += (steps == "" ? "" : "/") + (on ? $"<color=#E9C982>{values[k]}</color>" : $"<color=#8A8F98>{values[k]}</color>");
            }
            string text = $"{kind} +{steps}%";
            Label(r, text, FitSize(text, size, r.width, FontStyle.Bold), now > 0 ? Paper : Muted, anchor, FontStyle.Bold);
        }

        // 단계 묶음 막대(2026-12-15 사용자 요청: 몇 종을 모아야 켜지는지 한눈에): 칸을 효과가 켜지는 종 수(2·4, 삼합·방합은 2·3)마다 묶어
        // 묶음 사이를 넓게 띄운다. 묶음을 다 채우면 그 단계가 켜진 것이라 금테를 두른다.
        void SynergyBlocks(Rect bar, int filled, int total, int[] values, Color tone, bool dim)
        {
            const float gap = 2, blockGap = 7;
            int stops = 0;
            for (int k = 1; k < total; k++) if (SynergyStep(values, k)) stops++;
            float seg = (bar.width - gap * (total - 1 - stops) - blockGap * stops) / total, sx = bar.x, blockX = bar.x;
            for (int k = 0; k < total; k++)
            {
                var s = new Rect(sx, bar.y, seg, bar.height);
                Fill(s, new Color(1, 1, 1, .12f), 2);
                if (k < filled) Fill(s, dim ? new Color(tone.r, tone.g, tone.b, .6f) : tone, 2);
                sx += seg;
                // 이 칸까지 모으면 효과가 켜지거나 오르는 자리: 묶음을 닫는다.
                if (SynergyStep(values, k + 1) || k == total - 1)
                {
                    var block = new Rect(blockX - 1.5f, bar.y - 1.5f, sx - blockX + 3, bar.height + 3);
                    if (SynergyStep(values, k + 1))
                        Outline(block, filled >= k + 1 ? Gold : new Color(1, 1, 1, .22f), filled >= k + 1 ? 1.5f : 1, 3);
                    sx += blockGap; blockX = sx;
                }
                else sx += gap;
            }
        }

        // kinds종을 모았을 때 효과가 새로 켜지거나 오르는지
        static bool SynergyStep(int[] values, int kinds) => kinds >= 1 && SynergyNow(values, kinds) > SynergyNow(values, kinds - 1);

        static int SynergyNow(int[] values, int kinds) => values == null || values.Length == 0 ? 0 : values[Mathf.Min(kinds, values.Length - 1)];

        // 한 줄 바탕: 효과가 켜졌으면 금빛
        void SynergyRowBase(float x, float y, float w, bool on)
        {
            if (on) Fill(new Rect(x - 6, y + 1, w + 12, SynergyRow - 2), new Color(Gold.r, Gold.g, Gold.b, .13f), 5);
        }

        // 분류 제목(오행 0·삼합 1·방합 2): 왼쪽 아이콘 + 줄 글자(13)보다 큰 금색 글자(16)
        void SynergyTitle(float x, float y, float w, int kind)
        {
            var c = new Vector2(x + 9, y + 11);
            if (kind == 0)
            {
                // 오행: 다섯 색 점 오각형(시너지 버튼과 같은 모양)
                for (int e = 0; e < 5; e++)
                {
                    float angle = e / 5f * Mathf.PI * 2;
                    var p = c + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * 6.5f;
                    Fill(new Rect(p.x - 3.5f, p.y - 3.5f, 7, 7), Ink, 3.5f);
                    Fill(new Rect(p.x - 2.5f, p.y - 2.5f, 5, 5), Color.Lerp(Tones[e], Color.white, .2f), 2.5f);
                }
            }
            else
            {
                // 삼합: 세 점을 이은 삼각형 / 방합: 세 점을 한 줄로 이은 모양(이웃한 세 지지)
                Color tone = kind == 1 ? TrioTone : SeasonTone;
                Vector2 a, b, d;
                if (kind == 1) { a = c + new Vector2(0, -7); b = c + new Vector2(-7.5f, 6); d = c + new Vector2(7.5f, 6); Segment(d, a, 2, tone); }
                else { a = c + new Vector2(-8, 0); b = c; d = c + new Vector2(8, 0); }
                Segment(a, b, 2, tone); Segment(b, d, 2, tone);
                foreach (var p in new[] { a, b, d }) Fill(new Rect(p.x - 3.5f, p.y - 3.5f, 7, 7), tone, 3.5f);
            }
            Label(new Rect(x + 24, y, w - 24, 22), kind == 0 ? "오행" : kind == 1 ? "삼합" : "방합", 15, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        // 칸 막대(줄 오른쪽): total칸 중 filled칸을 tone으로 채운다(경험치 막대처럼, 켜지는 종 수마다 묶음). 오른쪽 끝에 "filled/total".
        void SynergyBar(float x, float y, float w, int filled, int total, int[] values, Color tone)
        {
            const float h = 10, countW = 30;
            SynergyBlocks(new Rect(x + 2, y + (SynergyRow - h) / 2, w - countW - 6, h), filled, total, values, tone, false);
            Label(new Rect(x + w - countW, y, countW, SynergyRow), $"{filled}/{total}", 12, filled >= total ? Gold : Paper, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        // 삼합·방합 한 줄(2026-12-15 사용자 요청으로 한자 대신 그림): 그 조합의 신수 그림 | 효과 | 구성 동물 그림 3칸(영수가 있으면 밝게) 모은/3
        void GroupRow(float x, float y, float w, int[] group, int result, int kinds, bool season)
        {
            int[] values = season ? data.seasonSynergy : data.trioSynergy;
            SynergyRowBase(x, y, w, SynergyNow(values, kinds) > 0);
            float icon = SynergyRow - 2;
            var head = new Rect(x + 2, y + 1, icon, icon);
            if (!DrawArt(head, ArtPath(result, DivineTier), kinds >= 3 ? Color.white : new Color(.75f, .75f, .75f, .85f)))
                Placeholder(head, Name(result).Substring(0, 1), Tones[data.ElementOf(result)]);
            SynergyEffect(new Rect(x + SynergyName, y, SynergyBarX - SynergyName - 6, SynergyRow), season ? "체력" : "공격", values, kinds);
            const float gap = 5, countW = 30;
            float bx = x + SynergyBarX;
            for (int k = 0; k < 3; k++)
            {
                int s = group[k];
                bool have = run.GroupHas(group, s);
                Color tone = Tones[DefenseRun.BranchElements[s]];
                var slot = new Rect(bx + k * (icon + gap), y + 1, icon, icon);
                Fill(slot, have ? new Color(tone.r, tone.g, tone.b, .35f) : new Color(0, 0, 0, .35f), 5);
                Outline(slot, have ? tone : new Color(1, 1, 1, .12f), have ? 1.5f : 1, 5);
                var art = new Rect(slot.x + 2, slot.y + 2, slot.width - 4, slot.height - 4);
                if (!DrawArt(art, ArtPath(s, GroupSynergyTier), have ? Color.white : new Color(.3f, .3f, .32f, .7f)))
                    Label(slot, Name(s).Substring(0, 1), 11, have ? Color.white : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            Label(new Rect(x + w - countW, y, countW, SynergyRow), $"{kinds}/3", 12, kinds >= 3 ? Gold : Paper, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        void DrawSynergy(Rect area)
        {
            var button = SynergyButton(area);
            bool over = Hover(button);
            Fill(button, over || showSynergy ? new Color32(44, 58, 70, 240) : new Color32(16, 20, 28, 235), 8);
            Outline(button, showSynergy ? Gold : new Color(.92f, .79f, .51f, .35f), 1.5f, 8);
            // 오행 다섯 점을 오각형으로(위부터 목화토금수, 상생 순서)
            var c = button.center;
            for (int e = 0; e < 5; e++)
            {
                float angle = e / 5f * Mathf.PI * 2;
                var p = c + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * 11;
                Fill(new Rect(p.x - 5, p.y - 5, 10, 10), Ink, 5);
                Fill(new Rect(p.x - 4, p.y - 4, 8, 8), Color.Lerp(Tones[e], Color.white, .2f), 4);
            }
            if (Hit(button)) { showSynergy = !showSynergy; if (showSynergy) showStats = showAchievements = false; }
            if (!showSynergy) return;

            var r = SynergyRect(area);
            Fill(r, new Color(.05f, .07f, .10f, .88f), 10);
            Outline(r, new Color(.92f, .79f, .51f, .35f), 1.5f, 10);
            Label(new Rect(r.x + 14, r.y + 4, r.width - 28, 24), "조합 시너지", 15, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            float x = r.x + 14, w = r.width - 28, y = r.y + SynergyTop;

            // 오행(왕부터 셈): 같은 오행 서로 다른 종
            SynergyTitle(x, y, w, 0);
            y += SynergyHeader;
            for (int e = 0; e < 5; e++)
            {
                var rule = data.elementSynergy != null && e < data.elementSynergy.Length ? data.elementSynergy[e] : null;
                SynergyRowBase(x, y, w, rule != null && SynergyNow(rule.values, synergyKinds[e]) > 0);
                Fill(new Rect(x + 1, y + (SynergyRow - 11) / 2, 11, 11), Tones[e], 2);
                Label(new Rect(x + 17, y, SynergyName - 17, SynergyRow), "목화토금수"[e].ToString(), 13, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (rule != null) SynergyEffect(new Rect(x + SynergyName, y, SynergyBarX - SynergyName - 6, SynergyRow), SynergyKindName(rule.kind), rule.values, synergyKinds[e]);
                SynergyBar(x + SynergyBarX, y, w - SynergyBarX, synergyKinds[e], DefenseRun.KindsTotal(e, data), rule?.values, Tones[e]);
                y += SynergyRow;
            }

            // 삼합(영수부터 셈, 공격)·방합(영수부터 셈, 체력): 네 조합 모두 늘 보여 준다(2026-12-15 사용자 요청, 없는 동물은 어두운 초상화)
            for (int pass = 0; pass < 2; pass++)
            {
                bool season = pass == 1;
                y += 4;
                Block(new Rect(x, y - 2, w, 1), new Color(1, 1, 1, .12f));
                SynergyTitle(x, y + 2, w, season ? 2 : 1);
                y += SynergyHeader;
                int[][] groups = season ? DefenseRun.Seasons : DefenseRun.Trios;
                int[] kinds = season ? seasonKinds : trioKinds;
                for (int g = 0; g < 4; g++)
                {
                    GroupRow(x, y, w, groups[g], (season ? 12 : 16) + g, kinds[g], season);   // 2026-12-24: 방합 = 사신, 삼합 = 계절 동물
                    y += SynergyRow;
                }
            }
        }

        // ── 전장 ──
        // 오행(목화토금수) 순서의 전장 배경. 위는 양, 아래는 음 진영 바닥이다.
        static readonly string[] FieldBackgrounds =
            { "backgrounds/field-wood", "backgrounds/field-fire", "backgrounds/field-earth", "backgrounds/field-metal", "backgrounds/field-water" };

        static readonly Color EnemyHealth = new Color32(226, 38, 38, 255);

        void DrawField(Rect area)
        {
            // 전장은 항상 화면 전체(0,0 기준)라 그룹을 쓰지 않는다. 그룹 안에서는 글씨 선명화가 꺼져 흐려지기 때문이다.
            var r = new Rect(0, 0, area.width, area.height);
            CloseOnGround(area);
            float divider = (float)data.LaneCenter(Center) * area.height;
            // 보스(구분선 위의 적)가 새로 나타나면 등장 연출을 시작한다.
            var boss = run.phase == Phase.Fight ? run.enemies.FirstOrDefault(e => e.lane == Center) : null;
            if (boss != null && boss != lastBoss) bossFxStart = Time.unscaledTime;
            lastBoss = boss;
            float fx = bossFxStart < 0 ? -1 : Time.unscaledTime - bossFxStart;
            split = SplitAmount(fx);
            // 전장 배경: 판을 시작할 때 고른 맵(맵 이전 저장이면 라운드 동물의 오행 전장). 없으면 수정 동굴 → 예전 배경. 등장 연출 중에는 위아래 반쪽이 벌어진다.
            var fieldMap = data.MapAt(run.map);
            string background = fieldMap != null && !string.IsNullOrEmpty(fieldMap.background) ? fieldMap.background
                : run.map >= 0 && run.map < FieldBackgrounds.Length ? FieldBackgrounds[run.map]
                : run.wave >= 1 ? FieldBackgrounds[DefenseRun.BranchElements[run.HordeAnimal()]] : null;
            if (background == null || Load(background) == null)
                background = Load("backgrounds/crystal-cave") != null ? "backgrounds/crystal-cave" : "battlefield";
            if (split <= 0) Paint(r, background, ScaleMode.ScaleAndCrop);
            else
            {
                GUI.BeginClip(new Rect(0, 0, r.width, divider));
                Paint(new Rect(0, -split, r.width, r.height), background, ScaleMode.ScaleAndCrop);
                GUI.EndClip();
                GUI.BeginClip(new Rect(0, divider, r.width, r.height - divider));
                Paint(new Rect(0, -divider + split, r.width, r.height), background, ScaleMode.ScaleAndCrop);
                GUI.EndClip();
            }
            Block(r, new Color(0, .04f, .06f, .12f));
            // 보스가 전장에 있는 동안은 음양 구분선을 숨긴다.
            if (boss == null) Block(new Rect(1, divider - 1, area.width - 2, 2), new Color(.92f, .79f, .51f, .45f));
            for (int lane = 0; lane < 2 && !IntroHiding; lane++)
            {
                int count = run.LaneCount(lane);
                // 2026-12-17 사용자 요청: 양진은 구분선 바로 위, 음진은 바로 아래(선 기준 위아래 대칭, 선에서 LaneTagGap)
                var tag = new Rect(10, (lane == 0 ? divider - LaneTagGap - 24 : divider + LaneTagGap) + Shift(lane), 92, 24);
                Fill(tag, new Color(.04f, .06f, .09f, .7f), 12);
                Label(tag, $"{LaneNames[lane]} {count}/{run.LaneLimit(data)}", 14, count > run.LaneLimit(data) ? Warn : Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            if (!IntroHiding) LaneBuyButton(divider, area);

            bool live = run.phase == Phase.Fight || run.phase == Phase.Won || run.phase == Phase.Lost;
            if (live)
            {
                dragging = -1;
                allyBars.Clear();
                deferBars = true;
                foreach (var ally in run.allies.OrderBy(a => a.y)) DrawAlly(ally, area);
                deferBars = false;
                // 아래쪽(앞)에 있는 적을 나중에 그려 앞에 보이게 한다.
                foeUnder = null;
                foreach (var enemy in run.enemies.OrderBy(e => data.LaneCenter(e.lane) + e.dy))
                {
                    float x = (float)enemy.x * area.width;
                    float y = (float)(data.LaneCenter(enemy.lane) + enemy.dy) * area.height + Shift(enemy.lane);
                    // 정규 보스·현상금 보스는 십이지 무리 그림을 아주 크게(구분선 위로 솟게) 그린다. 무리는 마리마다 크기가 조금씩 다르다.
                    bool giant = enemy.type == "warden" || enemy.type == "bounty";
                    float size = (giant ? BossSize : (enemy.lane == Center ? 132 : 92) * (float)enemy.Scale) * CharacterScale;
                    var box = new Rect(x - size / 2, y - size * (giant ? .78f : .55f), size, size);
                    string enemyArt = "enemies/" + (string.IsNullOrEmpty(enemy.art) ? enemy.type : enemy.art);
                    if (!Paint(box, enemyArt)) Placeholder(box, enemy.type == "bounty" ? "賞" : "鬼", new Color32(120, 60, 60, 255));
                    // 체력 막대: 보스·무리 모두 머리 위, 빨간색(2026-12-17 사용자 요청. 아군은 초록)
                    var enemyTexture = Load(enemyArt);
                    float head = enemyTexture != null ? Fit(box, enemyTexture).y : box.y;
                    float bar = size * (giant ? .45f : .6f), barHeight = giant ? 7 : 5;
                    var meter = new Rect(x - bar / 2, Mathf.Max(4, head - barHeight - 3), bar, barHeight);
                    Meter(meter, (float)(enemy.hp / enemy.maxHp), EnemyHealth);
                    // 누르면 정보창(2026-12-21 사용자 요청: 오행은 체력 막대 옆이 아니라 정보창으로). 나중에 그린(앞의) 적이 먼저.
                    if (box.Contains(Event.current.mousePosition)) foeUnder = enemy;
                    if (enemy == pickedFoe) { pickedPoint = new Vector2(x, y); pickedSize = size; }
                }
                FlushAllyBars();
                PickFoe(area);
                DrawSkillFx(area);
                DrawGoldDrops(area);
                DrawFoeCard(area);
                // 전투 중에도 마우스를 올린 아군의 능력치를 보여준다(체력은 현재값).
                var mouse = Event.current.mousePosition;
                var aimed = run.allies.OrderByDescending(a => a.y).FirstOrDefault(a =>
                    UnitBox(new Vector2((float)a.x * area.width, (float)a.y * area.height), Size(a.species, a.tier)).Contains(mouse));
                if (aimed != null && GUI.enabled) AllyCard(aimed, area);
            }
            else DrawRoster(area);
            BossSparks(fx, divider, area);
            if (IntroHiding) return;   // 시작 연출 중에는 전장 위 버튼·창을 그리지 않는다
            DrawHud(area);

            DrawMapChart(area);
            DrawSynergyTracker(area);
            DrawSkull(area);
            DrawSynergy(area);
            DrawStats(area);
            DrawCombos(area);
        }

        // ── 조합표(히랜디식): 전장 왼쪽 위 버튼으로 열고 닫는다. 탭(삼합·방합)마다 [결과] = [베이스] + [재료]… 줄, 보유한 칸은 밝게 ──
        // 지지 조합(삼합·방합)은 전통에서 가져오고, 소환 결과는 게임이 정한 것이다.
        bool showCombos;

        Rect CombosButton(Rect area) => new Rect(area.x + 10, area.y + 8, 44, 40);
        // 줄 수만큼 길어지되, 아래 끝은 왼쪽 아래 임무·업그레이드 아이콘 위까지(넘치면 줄 목록을 끌어 넘긴다).
        Rect CombosPanel(Rect area)
        {
            float want = ComboHead + ComboTabRecipes(comboTab).Count() * (RecipeHeight + ComboRowGap) + 4 + ComboFoot;
            float max = (area.yMax - 8 - (area.y + 56)) / ComboScale;
            return new Rect(area.x + 10, area.y + 56, 392, Mathf.Min(want, max));
        }
        // 조합표는 ComboScale배로 줄여 그린다(2026-12-24 사용자 요청: 조금 작게). 배치는 원래 크기로 계산하고 왼쪽 위를 기준으로 줄인다.
        const float ComboScale = .86f;
        Rect CombosPanelShown(Rect area)
        {
            var p = CombosPanel(area);
            return new Rect(p.x, p.y, p.width * ComboScale, p.height * ComboScale);
        }
        const float ComboHead = 6 + 32 + 38, ComboFoot = 56, ComboRowGap = 4;
        // 도감: 조합표 버튼 바로 오른쪽, 같은 크기의 아이콘(펼친 책)
        Rect CodexButton(Rect area) => new Rect(area.x + 10 + 44 + 8, area.y + 8, 44, 40);

        void DrawCodexButton(Rect area)
        {
            var button = CodexButton(area);
            bool over = Hover(button);
            Fill(button, over || codex ? new Color32(44, 58, 70, 240) : new Color32(16, 20, 28, 235), 8);
            Outline(button, codex ? Gold : new Color(.92f, .79f, .51f, .35f), 1.5f, 8);
            // 펼친 책: 왼쪽·오른쪽 쪽과 가운데 책등, 쪽마다 글줄 두 개
            var c = button.center;
            var left = new Rect(c.x - 14, c.y - 10, 13, 20);
            var right = new Rect(c.x + 1, c.y - 10, 13, 20);
            Fill(new Rect(left.x - 1.5f, left.y - 1.5f, 31, 23), Ink, 3);
            Fill(left, Cream, 2);
            Fill(right, Cream, 2);
            Block(new Rect(c.x - .75f, c.y - 10, 1.5f, 20), Gold);
            for (int k = 0; k < 2; k++)
            {
                Block(new Rect(left.x + 3, left.y + 6 + k * 5, 7, 1.5f), Muted);
                Block(new Rect(right.x + 3, right.y + 6 + k * 5, 7, 1.5f), Muted);
            }
            // 도감이 열려 있으면 전장이 눌리지 않게(GUI.enabled false) 되어 있어도, 이 버튼은 눌러 도감을 닫을 수 있게 한다(2026-12-21 사용자 요청).
            bool enabled = GUI.enabled;
            if (codex && !paused && !confirmReset) GUI.enabled = true;
            if (Hit(button)) { codex = !codex; sajuGuide = false; confirmReset = false; }
            GUI.enabled = enabled;
        }

        void DrawCombos(Rect area)
        {
            var button = CombosButton(area);
            bool over = Hover(button);
            Fill(button, over || showCombos ? new Color32(44, 58, 70, 240) : new Color32(16, 20, 28, 235), 8);
            Outline(button, showCombos ? Gold : new Color(.92f, .79f, .51f, .35f), 1.5f, 8);
            // 세 점을 잇는 삼각형 아이콘(세 지지가 모여 합을 이룬다)
            Vector2 a = new Vector2(button.center.x, button.y + 9), b = new Vector2(button.x + 10, button.yMax - 10), c = new Vector2(button.xMax - 10, button.yMax - 10);
            Segment(a, b, 2, Gold); Segment(b, c, 2, Gold); Segment(c, a, 2, Gold);
            Fill(new Rect(a.x - 4, a.y - 4, 8, 8), TrioTone, 4);
            Fill(new Rect(b.x - 4, b.y - 4, 8, 8), SeasonTone, 4);
            Fill(new Rect(c.x - 4, c.y - 4, 8, 8), Tones[1], 4);
            if (Hit(button)) { showCombos = !showCombos; if (showCombos) showAchievements = showFame = false; }
            DrawCodexButton(area);
            DrawGuideButton(area);
            DrawAchievements(area);
            if (!showCombos) return;

            var panel = CombosPanel(area);
            var keepMatrix = GUI.matrix;
            GUIUtility.ScaleAroundPivot(Vector2.one * ComboScale, panel.position);
            Fill(panel, new Color(.05f, .07f, .10f, .95f), 10);
            Outline(panel, new Color(.92f, .79f, .51f, .45f), 1.5f, 10);
            float x = panel.x + 14, w = panel.width - 28, y = panel.y + 6;
            Label(new Rect(x, y, w, 28), "조합표", 17, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(x, y, w, 28), "필드 · 밝은 칸 = 보유", 12, Muted, TextAnchor.MiddleRight);
            y += 32;

            // 탭: 삼합 · 방합(신수 8종) · 영수(12종)
            float tw = (w - 4) / ComboTabs.Length;
            for (int k = 0; k < ComboTabs.Length; k++)
            {
                var tab = new Rect(x + k * (tw + 4), y, tw, 32);
                bool on = comboTab == k, overTab = Hover(tab);
                bool anyReady = ComboTabRecipes(k).Any(rc => run.CanMake(rc, null, data));
                Fill(tab, on ? new Color32(70, 56, 30, 255) : overTab ? new Color32(40, 46, 56, 255) : new Color32(22, 26, 34, 255), 7);
                Outline(tab, on ? Gold : new Color(.92f, .79f, .51f, .3f), on ? 2 : 1, 7);
                Label(tab, ComboTabs[k], 15, on ? Gold : Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                // 그 탭에 지금 조합할 수 있는 것이 있으면 금색 점
                if (anyReady) Fill(new Rect(tab.xMax - 12, tab.y + 4, 8, 8), new Color(Gold.r, Gold.g, Gold.b, .6f + .4f * Mathf.Sin(Time.unscaledTime * 5)), 4);
                if (Hit(tab) && comboTab != k) { comboTab = k; comboScroll = 0; }
            }
            y += 38;

            // 열 제목(결과·베이스·재료)은 2026-12-22 사용자 요청으로 지우고 줄 목록을 위로 올림

            // 줄 목록: 창보다 길면 휠이나 위아래로 끌어 넘긴다. 줄을 누르면 조합되므로 8px 넘게 끌었을 때만 넘김으로 본다.
            float footTop = panel.yMax - ComboFoot;
            var list = new Rect(panel.x + 2, y - 8, panel.width - 4, footTop - (y - 8));
            var recipes = ComboTabRecipes(comboTab);
            float content = 8 + recipes.Count() * (RecipeHeight + ComboRowGap), maxScroll = Mathf.Max(0, content - list.height);
            var e = Event.current;
            if (maxScroll > 0)
            {
                if (e.type == EventType.ScrollWheel && list.Contains(e.mousePosition)) { comboScroll += e.delta.y * 24; e.Use(); }
                else if (e.type == EventType.MouseDown && e.button == 0 && list.Contains(e.mousePosition))
                { comboPressed = true; comboDragged = false; comboDragY = e.mousePosition.y; comboDragFrom = comboScroll; }
            }
            if (comboPressed)
            {
                if (e.type == EventType.MouseDrag)
                {
                    float d = e.mousePosition.y - comboDragY;
                    if (Mathf.Abs(d) > 8) comboDragged = true;
                    if (comboDragged) comboScroll = comboDragFrom - d;
                }
                else if (e.type == EventType.MouseUp)
                {
                    comboPressed = false;
                    // 끌어서 넘겼으면 손을 뗄 때 아래 줄이 조합되지 않게 한다.
                    if (comboDragged) { GUIUtility.hotControl = 0; e.Use(); }
                }
            }
            comboScroll = Mathf.Clamp(comboScroll, 0, maxScroll);

            GUI.BeginClip(list);
            clipDepth++;
            float ry = 8 - comboScroll, rx = x - list.x;
            foreach (var recipe in recipes)
            {
                var row = new Rect(rx, ry, RecipeWidth(recipe), RecipeHeight);
                if (ry < list.height && ry + RecipeHeight > -8 && RecipeRow(row, recipe, null, true))
                {
                    Save();
                    selected = -1;
                    Notify(recipe.spirit ? $"{Name(recipe.result)} 영수 조합" : $"{Name(recipe.result)} 조합", false);
                }
                ry += RecipeHeight + ComboRowGap;
            }
            clipDepth--;
            GUI.EndClip();
            if (maxScroll > 0)
            {
                float thumb = Mathf.Max(24, list.height * list.height / content);
                float top = list.y + (list.height - thumb) * (comboScroll / maxScroll);
                Fill(new Rect(list.xMax - 5, list.y, 3, list.height), new Color(1, 1, 1, .06f), 1.5f);
                Fill(new Rect(list.xMax - 5, top, 3, thumb), new Color(.92f, .79f, .51f, .6f), 1.5f);
            }

            // 아래: 소환 규칙·오행 시너지 한 줄씩
            y = footTop + 2;
            Block(new Rect(x, y, w, 1), new Color(1, 1, 1, .12f));
            string summon = "소환 · 같은 동물 공명 1 새끼 · 2 성체 · 3 왕 · 4 영수", synergy = "시너지 · 오행 왕부터 · 삼합 공격 · 방합 체력 영수부터";
            Label(new Rect(x, y + 5, w, 22), summon, FitSize(summon, 13, w, FontStyle.Normal), Paper);
            Label(new Rect(x, y + 28, w, 22), synergy, FitSize(synergy, 13, w, FontStyle.Normal), Paper);
            GUI.matrix = keepMatrix;
        }

        // 2026-12-21 사용자 요청: 삼합·방합은 한 탭(신수 8종), 영수는 음양 구분 없이 子丑寅卯辰巳午未申酉戌亥 순서로 한 탭
        static readonly string[] ComboTabs = { "삼합 · 방합", "영수" };
        const int SpiritTab = 1;
        int comboTab;
        float comboScroll, comboDragY, comboDragFrom;
        bool comboPressed, comboDragged;

        // 탭별 조합식: 0 신수 8종(삼합 4 · 방합 4), 1 영수 12종(Recipes에 쥐부터 돼지 순서로 들어 있음)
        static IEnumerable<Recipe> ComboTabRecipes(int tab) =>
            tab == SpiritTab ? Recipes.Where(rc => rc.spirit)
            : Recipes.Where(rc => !rc.spirit && rc.result >= 12 && rc.result < 20);

        // ── 보스 등장 연출: 위(양진)·아래(음진)가 벌어졌다가(0~0.3초) 잠시 멈춘 뒤 다시 붙고(0.45~0.6초),
        //    붙는 순간부터 경계를 따라 번개가 찌릿거리며 사라진다(0.55~1.4초). 화면 시간 기준이라 배속과 무관하다. ──
        Enemy lastBoss;
        float bossFxStart = -1, split;
        const float SplitMax = 24;

        static float SplitAmount(float t)
        {
            if (t < 0 || t > .6f) return 0;
            if (t < .3f) return SplitMax * Mathf.SmoothStep(0, 1, t / .3f);
            if (t < .45f) return SplitMax;
            return SplitMax * (1 - Mathf.SmoothStep(0, 1, (t - .45f) / .15f));
        }

        // 진영별 세로 이동량: 양진은 위로, 음진은 아래로, 구분선 위의 보스는 그대로
        float Shift(int lane) => lane == 0 ? -split : lane == 1 ? split : 0;

        // 위아래가 붙는 순간(0.55초) 전장 정가운데에서 노란 전기 스파크가 사방으로 찌릿 튀었다 사라진다(약 0.45초).
        void BossSparks(float t, float y, Rect area)
        {
            const float start = .55f, length = .45f;
            if (t < start || t > start + length || Event.current.type != EventType.Repaint) return;
            float p = (t - start) / length, fade = 1 - p;
            var center = new Vector2(area.width / 2, y);
            // 가운데 빛 번짐
            float glowRadius = Mathf.Lerp(14, 46, Mathf.Sqrt(p));
            Fill(new Rect(center.x - glowRadius, center.y - glowRadius, glowRadius * 2, glowRadius * 2), new Color(1, .86f, .25f, .45f * fade), glowRadius);
            Fill(new Rect(center.x - 9, center.y - 9, 18, 18), new Color(1, 1, .85f, fade), 9);
            // 지그재그 스파크 줄기: 매 프레임 모양이 바뀌어 찌릿거린다
            Color glow = new Color(1, .82f, .2f, .45f * fade), core = new Color(1, .98f, .72f, fade);
            for (int ray = 0; ray < 9; ray++)
            {
                float angle = ray / 9f * Mathf.PI * 2 + Random.Range(-.25f, .25f);
                float reach = Mathf.Lerp(18, Random.Range(46f, 82f), Mathf.SmoothStep(0, 1, Mathf.Min(1, p * 2.2f)));
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .7f);
                var normal = new Vector2(-dir.y, dir.x);
                var from = center + dir * 6;
                for (int k = 1; k <= 3; k++)
                {
                    var to = center + dir * (6 + reach * k / 3f) + normal * (k < 3 ? Random.Range(-7f, 7f) : 0);
                    Segment(from, to, 6, glow);
                    Segment(from, to, 2, core);
                    from = to;
                }
            }
            // 튀어 나가는 작은 불꽃
            for (int i = 0; i < 10; i++)
            {
                float angle = Random.value * Mathf.PI * 2, distance = Mathf.Lerp(10, 95, p) * Random.Range(.6f, 1f);
                var spot = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .7f) * distance;
                Fill(new Rect(spot.x - 1.5f, spot.y - 1.5f, 3, 3), new Color(1, .9f, .4f, fade), 1.5f);
            }
        }

        // a에서 b까지 두께 width의 선(회전한 얇은 사각형)
        // GUIUtility.RotateAroundPivot는 화면 배율(GUI.matrix의 scale)이 있으면 회전축이 어긋나 선이 엉뚱한 곳에 그려진다.
        // 그래서 기존 행렬 '안쪽'에서 직접 회전한다. 그룹·클립 오프셋이 0인 곳(화면 최상위, 전장 그룹)에서만 쓴다.
        static void Segment(Vector2 a, Vector2 b, float width, Color color)
        {
            var d = b - a;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one);
            Block(new Rect(0, -width / 2, d.magnitude, width), color);
            GUI.matrix = old;
        }

        // ── 전장 위 정보줄: 성문·소울·정수·처치·총 라운드 + 라운드 띠(지난·이번·다음 라운드, 보스 라운드는 숫자 밑 해골) ──
        void DrawHud(Rect area)
        {
            float cx = area.x + HudCenter;
            // 라이프는 재화와 헷갈리지 않게 맨 왼쪽 따로 붉은 칸(2026-12-15 사용자 요청): ♥ + 남은 개수, 아래 라이프 칸(남은 만큼 빨강, 잃은 칸은 어둡게)
            const float gateWidth = HudGateWidth, gateGap = HudGateGap, barWidth = HudBarWidth;
            float left = cx - (gateWidth + gateGap + barWidth) / 2;
            var gateBox = new Rect(left, area.y + 8, gateWidth, 40);
            Fill(gateBox, new Color(.16f, .06f, .07f, .92f), 10);
            Outline(gateBox, new Color(.91f, .42f, .38f, .6f), 1.5f, 10);
            HudCell(new Rect(gateBox.x, gateBox.y - 2, gateBox.width, gateBox.height), 1, run.gate.ToString());
            int pips = Mathf.Max(1, data.gateHp);
            float pipGap = 2, pipWidth = (gateBox.width - 24 - pipGap * (pips - 1)) / pips;
            for (int k = 0; k < pips; k++)
                Fill(new Rect(gateBox.x + 12 + k * (pipWidth + pipGap), gateBox.yMax - 9, pipWidth, 5), k < run.gate ? (Color)new Color32(232, 110, 92, 255) : new Color(0, 0, 0, .45f), 2);

            var bar = new Rect(gateBox.xMax + gateGap, area.y + 8, barWidth, 40);
            Fill(bar, new Color(.06f, .08f, .12f, .92f), 10);
            Outline(bar, new Color(.92f, .79f, .51f, .35f), 1.5f, 10);
            // 칸 순서(2026-12-15 사용자 요청): 금전(엽전) 맨 왼쪽 · 정수(보라 보석) · 총 라운드(2026-12-17 사용자 요청: "보스까지" 대신)
            // 소울 칸은 없앰(2026-12-21), 처치(이번 라운드 적 수) 칸은 2026-12-26 사용자 요청으로 없앰.
            float[] widths = { 120, 95, 135 };
            float x = bar.x;
            for (int i = 0; i < widths.Length; i++)
            {
                if (i > 0) Block(new Rect(x, bar.y + 9, 1, bar.height - 18), new Color(1, 1, 1, .15f));
                var cell = new Rect(x, bar.y, widths[i], bar.height);
                if (i == 0) hudGoldCell = cell;
                if (i == 1) hudEssenceCell = cell;
                switch (i)
                {
                    case 0: HudGoldCell(cell); break;   // 숫자가 굴러 올라가는 금전 칸
                    case 1: HudCell(cell, 3, run.essence.ToString()); break;
                    default:
                        Label(cell, run.Endless(data) ? "끝없는 길" : $"총 <color=#E9C982>{run.Waves(data)}</color>라운드", 18, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                        break;
                }
                x += widths[i];
            }

            RewardFloat();

            // 라운드 띠(2026-12-15 사용자 요청으로 다시 정리): 가운데 금빛 원 = 이번 라운드(2026-12-17 /전체·단계·누수 글자는 뺌),
            // 양옆에 지난 두 라운드(흐리게)와 다음 두 라운드(작은 원)를 한 줄 길로 잇는다. 보스 라운드는 붉은 원.
            var ribbon = new Rect(cx - 150, bar.yMax + 8, 300, 44);
            Fill(ribbon, new Color(.06f, .08f, .12f, .88f), 22);
            Outline(ribbon, new Color(.92f, .79f, .51f, .3f), 1.5f, 22);
            float cy = ribbon.center.y;
            float[] slots = { -112, -64, 64, 112 };
            int[] around = { run.wave - 2, run.wave - 1, run.wave + 1, run.wave + 2 };
            float lineFrom = 0, lineTo = 0;
            for (int i = 0; i < around.Length; i++)
                if (around[i] >= 1 && (run.Endless(data) || around[i] <= run.Waves(data))) { lineFrom = Mathf.Min(lineFrom, slots[i]); lineTo = Mathf.Max(lineTo, slots[i]); }
            if (lineTo > lineFrom) Block(new Rect(cx + lineFrom, cy - 1, lineTo - lineFrom, 2), new Color(.92f, .79f, .51f, .25f));
            for (int i = 0; i < around.Length; i++)
            {
                int round = around[i];
                if (round < 1 || (!run.Endless(data) && round > run.Waves(data))) continue;
                bool boss = round % data.bossEvery == 0, past = round < run.wave;
                var dot = new Rect(cx + slots[i] - 14, cy - 14, 28, 28);
                Color edge = boss ? new Color(.91f, .42f, .38f, past ? .4f : .95f) : new Color(1, 1, 1, past ? .12f : .35f);
                Fill(dot, boss && !past ? new Color(.30f, .09f, .09f, 1) : new Color(.09f, .11f, .15f, 1), 14);
                Outline(dot, edge, boss ? 1.8f : 1.2f, 14);
                Label(dot, round.ToString(), 13, boss ? new Color(.95f, .55f, .5f, past ? .45f : 1) : new Color(1, 1, 1, past ? .3f : .75f), TextAnchor.MiddleCenter, FontStyle.Bold);
                // 보스 라운드는 숫자 밑에 작은 해골로 미리 알린다(2026-12-17 사용자 요청)
                if (boss) MiniSkull(new Vector2(dot.center.x, dot.yMax + 9), 14, new Color(.95f, .5f, .45f, past ? .4f : 1));
            }
            // 이번 라운드: 띠 위아래로 조금 솟는 금빛 원
            bool bossNow = run.wave % data.bossEvery == 0;
            var medal = new Rect(cx - 27, cy - 27, 54, 54);
            Fill(Grow(medal, 3), new Color(.92f, .79f, .51f, .12f), 30);
            Fill(medal, bossNow ? new Color(.32f, .09f, .09f, 1) : new Color(.12f, .10f, .07f, 1), 27);
            Outline(medal, bossNow ? new Color(.95f, .45f, .4f, 1) : Gold, 2, 27);
            Label(medal, run.wave.ToString(), 24, bossNow ? new Color(1, .7f, .65f) : Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (bossNow) MiniSkull(new Vector2(medal.center.x, medal.yMax + 10), 16, new Color(1, .55f, .5f));
        }

        // 작은 해골(라운드 띠의 보스 라운드 표시): 둥근 머리 + 턱 + 두 눈, 짙은 테두리
        static void MiniSkull(Vector2 c, float s, Color bone)
        {
            if (Event.current.type != EventType.Repaint) return;
            var ink = new Color(.05f, .04f, .05f, bone.a);
            var head = new Rect(c.x - s * .5f, c.y - s * .5f, s, s * .82f);
            var jaw = new Rect(c.x - s * .3f, c.y + s * .12f, s * .6f, s * .38f);
            Fill(Grow(head, 1.5f), ink, s * .5f);
            Fill(Grow(jaw, 1.5f), ink, 2);
            Fill(head, bone, s * .45f);
            Fill(jaw, bone, 2);
            float e = s * .26f;
            Fill(new Rect(c.x - s * .3f, c.y - s * .14f, e, e), ink, e / 2);
            Fill(new Rect(c.x + s * .04f, c.y - s * .14f, e, e), ink, e / 2);
            Block(new Rect(c.x - .5f, c.y + s * .2f, 1, s * .26f), ink);
        }

        // ── 전투 통계: 전장 오른쪽 위 버튼으로 열고 닫는다. 동물마다 준 피해(위)와 받은 피해(아래) 막대 ──
        bool showStats;

        Rect StatsButton(Rect area) => new Rect(area.xMax - 54, area.y + 8, 44, 40);

        Rect StatsPanel(Rect area)
        {
            int rows = Mathf.Max(1, run.allies.Count);
            // 전장 높이의 절반 정도까지만, 나머지는 목록을 끌어서 본다.
            float height = Mathf.Min((area.height - 70) * .5f, 76 + rows * 34);
            // 조합 시너지 칸 바로 아래에 연다.
            return new Rect(area.xMax - 318, area.y + 56, 308, height);
        }

        void DrawStats(Rect area)
        {
            var button = StatsButton(area);
            bool over = Hover(button);
            Fill(button, over || showStats ? new Color32(44, 58, 70, 240) : new Color32(16, 20, 28, 235), 8);
            Outline(button, showStats ? Gold : new Color(.92f, .79f, .51f, .35f), 1.5f, 8);
            // 막대그래프 아이콘
            float[] heights = { 12, 22, 16 };
            Color[] colors = { new Color32(232, 118, 106, 255), new Color32(233, 201, 130, 255), new Color32(110, 160, 230, 255) };
            for (int i = 0; i < 3; i++)
                Fill(new Rect(button.x + 11 + i * 8, button.yMax - 9 - heights[i], 6, heights[i]), colors[i], 1.5f);
            if (Hit(button)) { showStats = !showStats; if (showStats) showSynergy = showAchievements = false; }
            if (!showStats) return;

            var panel = StatsPanel(area);
            Fill(panel, new Color(.05f, .07f, .10f, .95f), 10);
            Outline(panel, new Color(.92f, .79f, .51f, .45f), 1.5f, 10);
            bool live = run.phase == Phase.Fight;
            Label(new Rect(panel.x + 14, panel.y + 6, 200, 26), live ? $"전투 통계 · 라운드 {run.wave}" : "지난 전투 통계", 15, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            // 보기 칸: 전체(두 막대) / 준 피해 / 받은 피해
            string[] tabs = { "전체", "준 피해", "받은 피해" };
            float tabW = (panel.width - 28 - 8) / 3;
            for (int i = 0; i < 3; i++)
            {
                var tab = new Rect(panel.x + 14 + i * (tabW + 4), panel.y + 34, tabW, 26);
                bool on = statsView == i;
                Color accent = i == 1 ? DealtColor : i == 2 ? TakenColor : Gold;
                Fill(tab, on ? new Color(accent.r * .35f, accent.g * .35f, accent.b * .35f, .95f) : new Color(1, 1, 1, Hover(tab) ? .10f : .05f), 6);
                Outline(tab, on ? accent : new Color(1, 1, 1, .15f), on ? 1.5f : 1, 6);
                Label(tab, tabs[i], 12, on ? Color.white : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                if (Hit(tab)) statsView = i;
            }
            if (run.allies.Count == 0)
            {
                Label(new Rect(panel.x + 14, panel.y + 68, panel.width - 28, 24), "전투를 하면 기록이 쌓입니다.", 12, Muted);
                return;
            }
            double top = System.Math.Max(1, run.allies.Max(a => statsView == 1 ? a.dealt : statsView == 2 ? a.taken : System.Math.Max(a.dealt, a.taken)));
            var order = statsView == 2 ? run.allies.OrderByDescending(a => a.taken) : run.allies.OrderByDescending(a => a.dealt);

            // 목록 영역: 마우스 휠이나 위아래로 끌어서(터치 포함) 넘긴다.
            var list = new Rect(panel.x + 4, panel.y + 66, panel.width - 8, panel.height - 70);
            const float rowHeight = 34;
            float content = run.allies.Count * rowHeight + 4, maxScroll = Mathf.Max(0, content - list.height);
            var e = Event.current;
            if (list.Contains(e.mousePosition))
            {
                if (e.type == EventType.ScrollWheel) { statsScroll += e.delta.y * 24; e.Use(); }
                else if (e.type == EventType.MouseDown && e.button == 0) { statsDragging = true; statsDragY = e.mousePosition.y; e.Use(); }
            }
            if (statsDragging)
            {
                if (e.type == EventType.MouseDrag) { statsScroll -= e.mousePosition.y - statsDragY; statsDragY = e.mousePosition.y; e.Use(); }
                else if (e.type == EventType.MouseUp) { statsDragging = false; e.Use(); }
            }
            statsScroll = Mathf.Clamp(statsScroll, 0, maxScroll);

            GUI.BeginClip(list);
            clipDepth++;
            float y = 4 - statsScroll, barX = 40, barW = list.width - 40 - 64;
            foreach (var ally in order)
            {
                if (y > list.height) break;
                if (y + rowHeight > 0)
                {
                    var icon = new Rect(6, y, 30, 30);
                    string path = ArtPath(ally.species, ally.tier);
                    if (!DrawArt(icon, path, ally.hp > 0 ? Color.white : new Color(1, 1, 1, .4f))) Placeholder(icon, Name(ally.species).Substring(0, 1), Tones[data.ElementOf(ally.species)]);
                    Label(new Rect(barX, y - 2, 120, 16), $"{Name(ally.species)} <color=#{ColorUtility.ToHtmlStringRGB(TierColor(ally.species, ally.tier))}>Lv{ally.level}</color>", 11, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
                    if (statsView == 0)
                    {
                        StatBar(new Rect(barX, y + 15, barW, 6), (float)(ally.dealt / top), DealtColor);
                        StatBar(new Rect(barX, y + 23, barW, 6), (float)(ally.taken / top), TakenColor);
                        Label(new Rect(list.width - 62, y + 9, 52, 13), $"{ally.dealt:N0}", 10, new Color32(240, 160, 130, 255), TextAnchor.MiddleRight);
                        Label(new Rect(list.width - 62, y + 19, 52, 13), $"{ally.taken:N0}", 10, new Color32(150, 190, 240, 255), TextAnchor.MiddleRight);
                    }
                    else
                    {
                        double value = statsView == 1 ? ally.dealt : ally.taken;
                        StatBar(new Rect(barX, y + 15, barW, 12), (float)(value / top), statsView == 1 ? DealtColor : TakenColor);
                        Label(new Rect(list.width - 62, y + 13, 52, 16), $"{value:N0}", 11,
                            statsView == 1 ? (Color)new Color32(240, 160, 130, 255) : new Color32(150, 190, 240, 255), TextAnchor.MiddleRight, FontStyle.Bold);
                    }
                }
                y += rowHeight;
            }
            clipDepth--;
            GUI.EndClip();
            // 넘길 내용이 있으면 오른쪽에 얇은 위치 표시
            if (maxScroll > 0)
            {
                float thumb = Mathf.Max(24, list.height * list.height / content);
                float top2 = list.y + (list.height - thumb) * (statsScroll / maxScroll);
                Fill(new Rect(list.xMax - 4, list.y, 3, list.height), new Color(1, 1, 1, .06f), 1.5f);
                Fill(new Rect(list.xMax - 4, top2, 3, thumb), new Color(.92f, .79f, .51f, .6f), 1.5f);
            }
        }

        float statsScroll, statsDragY;
        bool statsDragging;

        int statsView;   // 0 전체, 1 준 피해, 2 받은 피해
        static readonly Color DealtColor = new Color32(240, 128, 96, 255);
        static readonly Color TakenColor = new Color32(110, 160, 230, 255);

        // ── 진영 늘리기 버튼(2026-12-17 사용자 결정): 전장 왼쪽 음진 표시 바로 아래(양진 표시는 구분선 바로 위, 음진은 바로 아래). 금전으로 양진·음진 마리 수 제한 +1.
        //    잘못 눌러 금전을 쓰지 않게 두 번 눌러 산다(처음 누르면 금테 · "한 번 더", LaneBuyArm초 안에 다시 누르면 구매). ──
        Rect laneBuyRect;
        float laneBuyArmed = -10;
        const float LaneBuyArm = 2;

        const float LaneTagGap = 6;   // 음양 구분선과 양진·음진 표시 사이

        void LaneBuyButton(float divider, Rect area)
        {
            laneBuyRect = default;
            if (!run.Editable || run.FortunePending || !run.LaneBuyLeft(data)) return;
            // 음진 표시 바로 아래, 살짝 띄워서(2026-12-17 사용자 요청)
            var r = new Rect(10, divider + LaneTagGap + 24 + 10, 92, 40);
            laneBuyRect = r;
            int cost = run.LaneBuyCost(data);
            bool afford = run.gold >= cost, armed = Time.unscaledTime - laneBuyArmed < LaneBuyArm;
            Fill(r, armed ? new Color(.35f, .26f, .10f, .94f) : new Color(.04f, .06f, .09f, .82f), 10);
            Outline(r, armed ? Gold : new Color(.92f, .79f, .51f, afford ? .55f : .2f), armed ? 2 : 1, 10);
            Label(new Rect(r.x, r.y + 2, r.width, 18), armed ? "한 번 더" : $"진영 +1", 12, afford ? Cream : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            IconAmount(new Rect(r.x, r.y + 20, r.width, 18), 0, cost.ToString(), 12, afford ? Gold : Warn);
            // 버튼 위에 동물이 서 있으면 동물을 먼저 집고 끌 수 있게 버튼은 누르지 않는다(2026-12-22 사용자 요청).
            if (UnderMouse(Event.current.mousePosition, area, -1) >= 0 || dragging >= 0) return;
            if (!Hit(r)) return;
            if (!afford) { Notify($"금전 부족 · 진영 +1 ◎{cost}", true); return; }
            if (!armed) { laneBuyArmed = Time.unscaledTime; return; }
            laneBuyArmed = -10;
            if (run.BuyLane(data))
            {
                Save();
                Notify($"진영 {run.LaneLimit(data)}마리", false);
            }
        }

        // 전장 안 좌표(mouse)가 통계 창·버튼 위인지(그 아래 동물은 집지 않는다)
        bool OverStats(Vector2 mouse, Rect area)
        {
            var screen = mouse + area.position;
            return recipeStrip.Contains(mouse) || ascendButton.Contains(mouse) || laneBuyRect.Contains(mouse) && UnderMouse(mouse, area, -1) < 0 || beastCardRect.Contains(mouse) || StatsButton(area).Contains(screen) || showStats && StatsPanel(area).Contains(screen)
                || CombosButton(area).Contains(screen) || showCombos && CombosPanelShown(area).Contains(screen)
                || CodexButton(area).Contains(screen) || GuideButton(area).Contains(screen) || SynergyButton(area).Contains(screen) || showSynergy && SynergyRect(area).Contains(screen) || trackerShown && trackerRect.Contains(screen)
                || AchievementsButton(area).Contains(screen) || showAchievements && AchievementsPanel(area).Contains(screen)
                || FameButton(area).Contains(screen) || showFame && FamePanel(area).Contains(screen)
                || OverInterface(screen);
        }

        static void StatBar(Rect r, float ratio, Color color)
        {
            Fill(r, new Color(1, 1, 1, .08f), 3);
            if (ratio > 0) Fill(new Rect(r.x, r.y, Mathf.Max(3, r.width * Mathf.Clamp01(ratio)), r.height), color, 3);
        }

        // 전투 중 아군: 근거리는 앞으로 찌르듯 움직이고, 원거리는 투사체를 날린다.
        void DrawAlly(Ally ally, Rect area)
        {
            var point = new Vector2((float)ally.x * area.width, (float)ally.y * area.height + Shift(ally.lane));
            float t = (float)(ally.strike / .25);
            bool melee = IsMelee(ally.range);
            if (melee && t > 0) point.x += 7 * t * (ally.tx >= ally.x ? 1 : -1);
            DrawUnit(point, ally.species, ally.tier, ally.level, (float)(ally.hp / ally.maxHp), Color.clear, true, 1, t > 0 ? 1 - t : -1, SwayPhase(ally.hy, ally.species));
            if (!melee && t > 0 && ally.hp > 0)
            {
                var to = new Vector2((float)ally.tx * area.width, (float)ally.ty * area.height);
                var p = Vector2.Lerp(point, to, 1 - t);
                var tone = Color.Lerp(Tones[data.ElementOf(ally.species)], Color.white, .35f);
                Fill(new Rect(p.x - 5, p.y - 5, 10, 10), tone, 5);
                Outline(new Rect(p.x - 5, p.y - 5, 10, 10), Ink, 1.5f, 5);
            }
        }

        // ── 2026-12-21 사용자 요청: 창(조합표·업적·명성·통계·시너지·오행 룰렛 설명·업그레이드·임무·부적)이 열려 있을 때 전장의 빈 곳을 누르면 모두 닫는다.
        //    창·버튼 위(OverStats)는 그대로 두고, 정비 때 동물을 누르면 닫지 않는다(조합표를 보면서 동물을 고르고 합칠 수 있게). 누르기는 그대로 아래로 흘려 보낸다. ──
        void CloseOnGround(Rect area)
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !GUI.enabled || paused) return;
            if (OverStats(e.mousePosition, area)) return;
            // 2026-12-22 사용자 요청: 합성 확인 창(합성·취소)을 누를 때는 창을 닫지 않는다(업적을 보면서 합칠 수 있게).
            if (pendingTarget >= 0) return;
            if (run.phase != Phase.Fight && UnderMouse(e.mousePosition, area, -1) >= 0) return;
            CloseAllPanels();
        }

        void CloseAllPanels()
        {
            showCombos = showAchievements = showFame = showStats = showSynergy = false;
        }

        // 명식·정비 단계: 동물을 끌어 진영 안 빈 곳에 놓으면 옮기고, 합칠 수 있는 동물 위에 놓으면 끈 쪽이 제물이 된다.
        void DrawRoster(Rect area)
        {
            var e = Event.current;
            bool editable = run.Editable && GUI.enabled;
            // 합성 확인 창이 떠 있으면 다른 조작은 막고, 창 밖을 누르면 취소한다.
            var pendingOn = run.Find(pendingTarget);
            if (pendingOn == null || run.Find(pendingFodder) == null || !run.Editable) pendingTarget = pendingFodder = -1;
            bool confirming = pendingTarget >= 0;
            var confirmRect = confirming ? ConfirmRect(pendingOn, area) : new Rect();
            if (!editable) dragging = -1;
            else if (confirming)
            {
                dragging = -1;
                // 전장 안에서 창 밖을 누를 때만 취소한다(오른쪽 패널 버튼 클릭은 그대로 통과).
                if (e.type == EventType.MouseDown && !confirmRect.Contains(e.mousePosition)
                    && new Rect(0, 0, area.width, area.height).Contains(e.mousePosition))
                { pendingTarget = pendingFodder = -1; confirming = false; e.Use(); }
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && !OverStats(e.mousePosition, area))
            {
                int id = UnderMouse(e.mousePosition, area, -1);
                if (id >= 0) { dragging = id; dragFrom = e.mousePosition; e.Use(); }
                // 빈 땅을 누르면 선택을 풀어 정보창을 닫는다(정보창·조합식 줄 위는 OverStats에서 걸러진다).
                else selected = -1;
            }
            else if (e.type == EventType.MouseDrag && dragging >= 0) e.Use();
            else if (e.type == EventType.MouseUp && dragging >= 0)
            {
                if ((e.mousePosition - dragFrom).magnitude < 6)
                {
                    selected = selected == dragging ? -1 : dragging; notice = "";
                    // 쓰다듬기 업적: 띠 동물을 누른 횟수를 센다(업적 달성 전까지만 저장).
                    if (run.pets < 3 && run.Pet(dragging)) Save();
                }
                else Drop(dragging, e.mousePosition, area);
                dragging = -1;
                e.Use();
            }

            if (editable)
            {
                // 옮길 수 있는 범위 표시
                for (int lane = 0; lane < 2; lane++)
                    Block(new Rect((float)data.moveLeft * area.width, (float)data.laneTop[lane] * area.height,
                        (float)(data.moveRight - data.moveLeft) * area.width, (float)(data.laneBottom[lane] - data.laneTop[lane]) * area.height),
                        new Color(1, 1, 1, .035f));
            }
            var held = run.Find(dragging);
            int hover = held != null ? UnderMouse(e.mousePosition, area, dragging) : -1;
            bool hoverOk = hover >= 0 && run.CanFeed(run.Find(hover), held, data);
            // 끌고 있지 않을 때 마우스를 올린 동물 (터치 화면에는 없는 보조 표시)
            int pointed = held == null && !confirming && GUI.enabled ? UnderMouse(e.mousePosition, area, -1) : -1;
            foreach (var b in run.beasts.OrderBy(b => b.y))
            {
                var point = At(b, area);
                if (b.id == dragging)
                {
                    Color old = GUI.color;
                    GUI.color = new Color(1, 1, 1, .3f);
                    DrawUnit(point, b.species, b.tier, b.level, 1, Color.clear, false);
                    GUI.color = old;
                    continue;
                }
                // 테두리 우선순위: 합성 대기(받는 쪽 금색, 제물 등급 색) > 합칠 대상(금색) > 마우스 올림(등급 색) > 선택됨(금색)
                Color frame = b.id == pendingTarget ? Gold : b.id == pendingFodder ? TierColor(b.species, b.tier)
                    : b.id == hover && hoverOk ? Gold : b.id == pointed ? TierColor(b.species, b.tier) : b.id == selected ? Gold : Color.clear;
                // 소환 연출 중이면 빛기둥·고리를 그리고 동물은 '뿅' 커지며 나타난다.
                float age = summonFx.TryGetValue(b.id, out float born) ? Time.unscaledTime - born : 9;
                if (age < 0) continue;
                if (age < 1.1f) SummonFx(point, b, age);
                DrawUnit(point, b.species, b.tier, b.level, 1, frame, false, PopScale(age), -1, SwayPhase(b.y, b.species));
                int need = run.XpNeed(b, data);
                if (editable && need > 0)
                    // 다음 진화(새끼면 성체, 최종 단계면 최대 레벨)까지의 진행 막대
                    Meter(new Rect(point.x - 18, point.y + Size(b.species, b.tier) * .42f + 2, 36, 4), StageProgress(b, b.level, b.xp), new Color(.55f, .75f, .95f));
            }
            if (held != null)
            {
                // 끌고 있는 동물은 등급 색 테두리로 표시한다.
                DrawUnit(e.mousePosition, held.species, held.tier, held.level, 1, TierColor(held.species, held.tier), false);
            }
            // 능력치 창: 끌어서 합칠 대상 위에 있거나 합성 대기 중이면 받는 동물 + 합성 미리보기,
            //           아니면 마우스를 올린 동물(없으면 눌러서 선택한 동물, 터치 화면용)
            Beast card = null, feeder = null;
            if (confirming) { card = pendingOn; feeder = run.Find(pendingFodder); }
            else if (held != null) { if (hover >= 0 && hoverOk) { card = run.Find(hover); feeder = held; } }
            else card = run.Find(pointed >= 0 ? pointed : selected);
            recipeStrip = beastCardRect = ascendButton = new Rect();
            if (card != null) BeastCard(card, feeder, area);
            // 합성 확인 창: 위 '합성', 아래 '취소'
            if (confirming)
            {
                Fill(confirmRect, new Color(.05f, .08f, .09f, .96f), 7);
                Outline(confirmRect, Gold, 1.5f, 7);
                int target = pendingTarget, fodder = pendingFodder;
                if (Click(new Rect(confirmRect.x + 5, confirmRect.y + 5, confirmRect.width - 10, 40), "합성"))
                {
                    pendingTarget = pendingFodder = -1;
                    Merge(target, fodder);
                }
                else if (Click(new Rect(confirmRect.x + 5, confirmRect.y + 50, confirmRect.width - 10, 40), "취소"))
                    pendingTarget = pendingFodder = -1;
                return;
            }
        }

        void Drop(int id, Vector2 mouse, Rect area)
        {
            int targetId = UnderMouse(mouse, area, id);
            if (targetId >= 0)
            {
                var target = run.Find(targetId);
                var fodder = run.Find(id);
                // 합칠 수 없는 조합(기본 동물 ↔ 삼합·방합 유닛 등)은 아무 일도 일어나지 않는다.
                // 합칠 수 있으면 '합성 / 취소' 창을 띄운다. 새끼(Lv1) 제물도 늘 묻는다(2026-12-22 사용자 요청).
                if (!run.CanFeed(target, fodder, data)) return;
                pendingTarget = targetId; pendingFodder = id;
                return;
            }
            if (run.Move(id, mouse.x / area.width, mouse.y / area.height, data)) Save();
        }

        void Merge(int targetId, int fodderId)
        {
            var target = run.Find(targetId);
            var fodder = run.Find(fodderId);
            if (target == null || fodder == null) return;
            int beforeTier = target.tier, beforeLevel = target.level;
            if (!run.Feed(targetId, fodderId, data)) return;
            Save();
            // 진화하면 새 등급 색 빛기둥으로 다시 등장한다(성체 초록, 왕 파랑, 영수 보라).
            if (target.tier > beforeTier)
            {
                summonFx[targetId] = Time.unscaledTime;
                evolveFx.Add(targetId);
            }
            if (selected == fodderId) selected = -1;
            Notify($"{Name(fodder.species)}을(를) {Name(target.species)}에게 합쳤습니다."
                + (target.level > beforeLevel ? $"  Lv {beforeLevel} → {target.level}" : "")
                + (target.tier > beforeTier ? $"  {TierName(target.species, target.tier)}(으)로 진화!" : ""), false);
        }

        // 합성 확인 창 위치: 합쳐질 동물 옆, 능력치 창의 반대쪽
        Rect ConfirmRect(Beast target, Rect area)
        {
            const float w = 84, h = 95;
            var point = At(target, area);
            float size = Size(target.species, target.tier);
            float x = CardOnRight(point, size, area) ? point.x - size / 2 - 8 - w : point.x + size / 2 + 8;
            x = Mathf.Clamp(x, 4, area.width - w - 4);
            return new Rect(x, Mathf.Clamp(point.y - h / 2, 130, area.height - h - 4), w, h);
        }

        // ── 능력치 창 ──
        // 정보창 폭(2026-12-15 사용자 요청으로 200 → 250: 공격 숫자가 잘리고 답답해서)
        const float CardWidth = 250;

        static bool CardOnRight(Vector2 point, float size, Rect area) => point.x + size / 2 + 6 + CardWidth <= area.width - 4;

        static Rect CardRect(Vector2 point, float size, float height, Rect area)
        {
            float x = CardOnRight(point, size, area) ? point.x + size / 2 + 6 : point.x - size / 2 - 6 - CardWidth;
            return new Rect(x, Mathf.Clamp(point.y - height / 2, 130, area.height - height - 4), CardWidth, height);
        }

        // 창 바탕
        void CardBase(Rect r, int species, int tier)
        {
            Color tone = TierColor(species, tier);
            Fill(r, new Color(.05f, .08f, .09f, .95f), 6);
            Outline(r, new Color(tone.r, tone.g, tone.b, .8f), 1.5f, 6);
            Fill(new Rect(r.x + 1, r.y + 6, 3, r.height - 12), tone, 1.5f);
        }

        // 제목 줄: "말 · 성체" 바로 오른쪽에 작은 음양·오행 네모(양 흰 바탕, 음 검은 바탕, 오행은 오행 색)
        void CardTitle(float x, float y, int species, int tier, int lane)
        {
            // 등급 이름은 쓰지 않고 동물 이름을 등급 색으로(2026-12-22 사용자 요청)
            string title = Name(species);
            Label(new Rect(x, y, 140, 20), title, 14, TierColor(species, tier), TextAnchor.MiddleLeft, FontStyle.Bold);
            text.fontSize = 14;
            text.fontStyle = FontStyle.Normal;
            // 음양·오행 네모(2026-12-15 사용자 요청으로 크게, 12 → 22px): 두 네모가 같은 크기로 보이도록 정수 좌표에 놓는다.
            float cx = Mathf.Round(x + text.CalcSize(new GUIContent(title)).x + 6), cy = Mathf.Round(y - 1);
            const float size = 22, gap = 4;
            bool yang = lane == 0;
            Chip(new Rect(cx, cy, size, size), yang ? "양" : "음", yang ? Color.white : Color.black, yang ? Color.black : Color.white);
            int element = data.ElementOf(species);
            Chip(new Rect(cx + size + gap, cy, size, size), "목화토금수"[element].ToString(), TileTones[element], Color.white);
            TraitChip(new Rect(cx + (size + gap) * 2, cy, 0, size), species);
        }

        // 기본 특징 칩(2026-12-22 사용자 요청): 아이콘 + 두 글자. 광역(스플래시)은 데이터에 trait가 없어도 스킬에 splash가 있으면 붙인다.
        void TraitChip(Rect r, int species)
        {
            var unit = data.UnitAt(species);
            if (unit == null) return;
            string trait = unit.trait;
            if (string.IsNullOrEmpty(trait) && unit.skill != null && unit.skill.splash > 0) trait = "splash";
            string word; Color tone;
            switch (trait)
            {
                case "splash": word = "광역"; tone = new Color32(236, 150, 70, 255); break;
                case "rapid": word = "속사"; tone = new Color32(120, 200, 240, 255); break;
                case "heavy": word = "강타"; tone = new Color32(236, 96, 88, 255); break;
                case "tank": word = "탱커"; tone = new Color32(130, 200, 120, 255); break;
                case "strong": word = "강함"; tone = new Color32(233, 201, 130, 255); break;
                case "weak": word = "약함"; tone = new Color32(160, 160, 168, 255); break;
                default: return;
            }
            const float icon = 16;
            text.fontSize = 12;
            float w = icon + 4 + text.CalcSize(new GUIContent(word)).x + 8;
            r.width = w;
            Fill(r, new Color(tone.r * .25f, tone.g * .25f, tone.b * .25f, .95f), 4);
            Outline(r, tone, 1, 4);
            var c = new Vector2(r.x + 4 + icon / 2, r.center.y);
            switch (trait)
            {
                case "splash":
                    // 가운데 점 + 퍼지는 고리 두 개
                    Fill(new Rect(c.x - 2.5f, c.y - 2.5f, 5, 5), tone, 2.5f);
                    Outline(new Rect(c.x - 5.5f, c.y - 5.5f, 11, 11), tone, 1.2f, 5.5f);
                    Outline(new Rect(c.x - 8, c.y - 8, 16, 16), new Color(tone.r, tone.g, tone.b, .5f), 1, 8);
                    break;
                case "rapid":
                    for (int i = 0; i < 2; i++)
                    {
                        float ox = c.x - 5 + i * 5;
                        Segment(new Vector2(ox - 2, c.y - 5), new Vector2(ox + 3, c.y), 2, tone);
                        Segment(new Vector2(ox + 3, c.y), new Vector2(ox - 2, c.y + 5), 2, tone);
                    }
                    break;
                case "heavy":
                    Segment(new Vector2(c.x - 6, c.y - 6), new Vector2(c.x + 6, c.y + 6), 2.5f, tone);
                    Segment(new Vector2(c.x - 6, c.y + 6), new Vector2(c.x + 6, c.y - 6), 2.5f, tone);
                    Fill(new Rect(c.x - 3, c.y - 3, 6, 6), tone, 3);
                    break;
                case "tank":
                    Fill(new Rect(c.x - 6, c.y - 7, 12, 9), tone, 2);
                    Fill(new Rect(c.x - 4, c.y + 1, 8, 5), tone, 3);
                    break;
                case "strong":
                    Fill(new Rect(c.x - 1.5f, c.y - 7, 3, 14), tone, 1);
                    Fill(new Rect(c.x - 7, c.y - 1.5f, 14, 3), tone, 1);
                    break;
                default:
                    Fill(new Rect(c.x - 6, c.y - 1.5f, 12, 3), tone, 1);
                    break;
            }
            Label(new Rect(r.x + 4 + icon + 3, r.y, w - icon - 7, r.height), word, 12, tone, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        // 음양·오행 네모: 여백 없는 전용 글씨 설정으로 글자를 칸 정가운데에 둔다.
        GUIStyle chipStyle;

        void Chip(Rect r, string glyph, Color fill, Color ink)
        {
            Fill(r, fill, 4);
            Outline(r, new Color(.5f, .5f, .5f, .6f), 1, 4);
            if (chipStyle == null)
                chipStyle = new GUIStyle(text)
                {
                    padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0), contentOffset = Vector2.zero,
                    alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow, wordWrap = false,
                    fontSize = 14, fontStyle = FontStyle.Normal, richText = false
                };
            chipStyle.normal.textColor = ink;
            SharpLabel(r, glyph, chipStyle, 14);
        }

        static string Delta(int amount) => amount > 0 ? $"  <color=#8EE07A>+{amount}</color>" : "";
        // 업그레이드로 오른 값. 능력치 바로 옆에 금색 [+n]으로 붙인다.
        static string Boost(int amount) => amount > 0 ? $" <color=#E9C982>[+{amount}]</color>" : "";

        // 보유 동물의 능력치 창. fodder가 있으면 합쳤을 때 오르는 값(경험치·레벨·체력·공격·진화)을 초록색으로 미리 보여준다.
        void BeastCard(Beast b, Beast fodder, Rect area)
        {
            run.StatsOf(b, data, out int health, out int attack, out double guard);
            Beast after = null;
            int gain = 0, toHealth = health, toAttack = attack;
            if (fodder != null) after = run.FeedPreview(b, fodder, data, out gain, out toHealth, out toAttack);

            // 조합 특성(자형 등): 해당 동물만 정보창 맨 아래에 칸을 만든다.
            bool punishable = HasSelfPunish(b.species, data), punished = punishable && run.SelfPunished(b, data);
            const float body = 146;
            float h = body + TraitHeight(b.species);

            // 누른 동물이 조합식의 베이스와 종·등급이 정확히 같을 때만 정보창 바로 아래에 조합식 줄을 붙인다(사용자 규칙: 여름제비는 뱀 왕만,
            // 뱀 성체·뱀 영수·재료 동물을 누르면 나오지 않는다). 모두 모이면 줄이 빛나며 눌러서 조합한다.
            // 가운데 동물(子·午·卯·酉) 왕은 사신(방합)·계절 동물(삼합) 두 줄이 뜬다(2026-12-24).
            var recipes = fodder == null && run.Editable ? RecipesOf(b.species).Where(rc => rc.tiers[0] == b.tier).ToList() : new List<Recipe>();
            // 십이지 왕이면 그 아래에 영수 조합식 줄(2026-12-21 사용자 결정: 예전 '영수 ◆5' 승급 버튼 대신). 베이스 칸은 최대 레벨(Lv30)이 되어야 밝아진다.
            var spirit = fodder == null && run.Editable && b.species < 12 && b.tier == LeaderTier ? SpiritRecipeOf(b.species) : null;
            // Lv13에서 기다리는 성체면 정보창 바로 아래에 왕 진화 버튼(정수 kingEssence개, 2026-12-18 사용자 결정). 조합식 줄은 그 아래.
            bool crown = fodder == null && run.Editable && CrownReady(b, data);
            float extra = (crown ? AscendHeight + 4 : 0) + recipes.Count * (RecipeHeight + 4) + (spirit != null ? RecipeHeight + 4 : 0);
            var r = CardRect(At(b, area), Size(b.species, b.tier), h + extra, area);
            float below = r.y + h + 4;
            if (crown)
            {
                ascendButton = new Rect(r.x, below, r.width, AscendHeight);
                below += AscendHeight + 4;
                if (AscendButton(ascendButton, run.CanCrown(b, data), "왕", data.kingEssence) && run.Crown(b.id, data))
                {
                    Save();
                    summonFx[b.id] = Time.unscaledTime;
                    Notify($"{Name(b.species)} 왕 진화", false);
                }
            }
            if (spirit != null) recipes.Add(spirit);
            foreach (var row in recipes)
            {
                if (row == null) continue;
                float rw = RecipeWidth(row);
                // 정보창 왼쪽 끝에 맞춘다(2026-12-24 사용자 요청: 좌측 정렬)
                var strip = new Rect(Mathf.Clamp(r.x, 4, area.width - rw - 4), below, rw, RecipeHeight);
                below += RecipeHeight + 4;
                recipeStrip = recipeStrip.width > 0 ? Rect.MinMaxRect(Mathf.Min(recipeStrip.xMin, strip.xMin), recipeStrip.yMin, Mathf.Max(recipeStrip.xMax, strip.xMax), strip.yMax) : strip;
                if (RecipeRow(strip, row, b, true))
                {
                    Save();
                    selected = -1;
                    summonFx[b.id] = Time.unscaledTime;
                    Notify(row.spirit ? $"{Name(b.species)} 영수 조합" : $"{Name(b.species)} 조합", false);
                    break;
                }
            }
            r.height = h;
            beastCardRect = r;
            CardBase(r, b.species, b.tier);
            Color tone = TierColor(b.species, b.tier);
            float x = r.x + 12, w = r.width - 24, y = r.y;
            // 1) 이름·레벨
            CardTitle(x, y + 6, b.species, b.tier, b.lane);
            string level = after != null && after.level > b.level ? $"Lv {b.level} <color=#8EE07A>→ {after.level}</color>" : $"Lv {b.level}";
            Label(new Rect(r.xMax - 108, y + 6, 96, 20), level, 13, tone, TextAnchor.MiddleRight, FontStyle.Bold);

            // 2) 체력 막대(정비 중이라 가득). 합치면 늘어나는 체력은 초록으로 막대 위에 덧붙인다.
            run.UpgradeGain(b.species, b.tier, b.level, data, out int upHealth, out int upAttack);
            var hpBar = new Rect(x, y + 31, w, 15);
            Fill(hpBar, new Color(0, 0, 0, .45f), 4);
            Fill(new Rect(hpBar.x + 1, hpBar.y + 1, hpBar.width - 2, hpBar.height - 2), punished ? new Color(.85f, .45f, .30f) : new Color(.35f, .78f, .42f), 3);
            string hpText = $"♥ {health}" + Boost(upHealth) + Delta(toHealth - health);
            Label(hpBar, hpText, FitSize(hpText, 11, hpBar.width - 8, FontStyle.Bold), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

            // 3) 경험치 줄·진화 막대·남은 경험치
            int need = run.XpNeed(b, data);
            // 흡수 레벨: 합치면 오르는 레벨 수(+n)와 합친 뒤 레벨
            string xpLine = need > 0 ? $"흡수 레벨 {b.level}" + Delta(gain) : "최대 레벨" + Delta(gain);
            if (after != null && after.level > b.level)
            {
                int afterNeed = run.XpNeed(after, data);
                xpLine += afterNeed > 0 ? $" <color=#8EE07A>→ Lv{after.level}</color>" : $" <color=#8EE07A>→ Lv{after.level} 최대</color>";
            }
            Label(new Rect(x, y + 51, w, 18), xpLine, FitSize(xpLine, 11, w, FontStyle.Normal), Paper);
            StageBar(new Rect(x, y + 71, w, 9), b, after);
            StageRange(b, data, out _, out int end, out bool final);
            int left = XpToNextStage(b, data);
            string remain;
            if (after != null && after.tier > b.tier) remain = $"<color=#E9C982>✦ 진화! → {TierName(after.species, after.tier)}</color>";
            else if (left == 0) remain = "최대 레벨 도달";
            else
            {
                string goal = final ? $"최대 Lv{end}" : $"{TierName(b.species, b.tier + 1)} 진화(Lv{end})";
                int afterLeft = after != null ? XpToNextStage(after, data) : left;
                remain = $"{goal}까지 {left}레벨" + (afterLeft != left ? $" <color=#8EE07A>→ {afterLeft}</color>" : "");
            }
            Label(new Rect(x, y + 82, w, 16), remain, FitSize(remain, 10, w, FontStyle.Normal), Muted);

            // 4) 능력치 칸: 공격 · 공격 속도 · 방어(공격은 숫자가 길어지므로 가장 넓게)
            var unit = data.UnitAt(b.species);
            StatCell(new Rect(x, y + 104, w * .32f - 3, 36), "⚔", $"{attack}" + Boost(upAttack) + Delta(toAttack - attack), "공격", new Color32(240, 128, 112, 255));
            run.Synergy(b.species, b.tier, data, out _, out _, out _, out int synergySpeed, out _);
            StatCell(new Rect(x + w * .32f, y + 104, w * .24f - 3, 36), "⚡", $"{(1 + synergySpeed / 100f) / data.PeriodOf(b.species, b.tier):0.0}/초", "공격 속도", new Color32(240, 210, 110, 255));
            RangeCell(new Rect(x + w * .56f, y + 104, w * .24f - 3, 36), unit.range, b.species);
            StatCell(new Rect(x + w * .80f, y + 104, w * .20f, 36), "◈", $"{guard * 100:0}%", "방어", new Color32(143, 184, 240, 255));

            // 5) 조합 특성(맨 아래)
            TraitSection(x, y + body, w, b.species, punished);
        }

        // ── 조합 특성 칸(정보창 맨 아래): 자형 동물(용·말·닭·돼지)만. 같은 종·같은 등급이 필드에 둘 이상일 때만 적용(진한 빨강), 아니면 회색. ──
        float TraitHeight(int species) => HasSelfPunish(species, data) ? 52 : 0;

        void TraitSection(float x, float y, float w, int species, bool punished)
        {
            if (!HasSelfPunish(species, data)) return;
            Block(new Rect(x, y, w, 1), new Color(1, 1, 1, .12f));
            Label(new Rect(x, y + 4, w, 16), "조합 특성", 11, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            // 자형이 켜지면 진한 빨강(체력 막대와 함께 적용 중임을 알림), 꺼지면 회색으로 되돌린다.
            Color c = punished ? (Color)new Color32(215, 30, 30, 255) : Muted;
            Label(new Rect(x, y + 20, w, 15), "자형(自刑)" + (punished ? " · 적용 중" : ""), 11, c, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(x, y + 34, w, 15), $"같은 등급 {Name(species)} 2+ → 체력·공격 ×{data.selfPunishRate:0.##}", 10, c);
        }

        // 글자가 width 안에 들어가도록 글씨 크기를 줄인다(최소 8). 정보창 숫자가 길어져도 잘리지 않게.
        int FitSize(string value, int size, float width, FontStyle style)
        {
            text.fontStyle = FontStyle.Normal;
            text.wordWrap = false;
            // 2026-12-21: 크기를 1씩 줄이며 재면 글자마다 여러 크기가 글꼴 캐시에 쌓여(큰 한자와 함께) 캐시가 넘쳐 다시 만들어지고,
            //   그 순간 다른 글자가 찍히는(金이 주로 보이는) 일이 생긴다. 한 번 재고 비율로 줄인 뒤, 넘치면 그 아래 짝수 크기만 다시 잰다.
            text.fontSize = size;
            float w = text.CalcSize(new GUIContent(value)).x;
            if (w <= width) return size;
            int fit = Mathf.Max(8, Mathf.FloorToInt(size * width / Mathf.Max(1, w)));
            fit -= fit % 2;
            text.fontSize = fit;
            if (fit > 8 && text.CalcSize(new GUIContent(value)).x > width) fit = Mathf.Max(8, fit - 2);
            return fit;
        }

        // 승급 버튼: 금빛 띠에 "영수 ◆5"(최대 레벨 왕) 또는 "왕 ◆3"(Lv13 성체). 정수가 모자라면 어둡게(누를 수 없음).
        const float AscendHeight = 40;
        Rect ascendButton;

        bool AscendButton(Rect r, bool ok, string tierName, int cost)
        {
            bool over = ok && Hover(r);
            float pulse = ok ? .5f + .5f * Mathf.Sin(Time.unscaledTime * 4) : 0;
            Fill(r, ok ? new Color(.55f, .40f, .12f, .92f) : new Color(.12f, .11f, .10f, .9f), 8);
            Outline(r, ok ? new Color(Gold.r, Gold.g, Gold.b, .55f + .45f * (over ? 1 : pulse)) : new Color(1, 1, 1, .12f), over ? 2.5f : 1.5f, 8);
            Color text = ok ? Gold : Muted;
            Label(r, cost <= 0 ? $"✦ {tierName}" : $"✦ {tierName}   <color=#{ColorUtility.ToHtmlStringRGB(ok ? (Color)Paper : Muted)}>◆ {cost}</color>", 15, text, TextAnchor.MiddleCenter, FontStyle.Bold);
            return ok && Hit(r);
        }

        // 능력치 칸: 위에 아이콘+값, 아래에 이름
        // 근접·원거리 칸(2026-12-22 사용자 요청: 둘을 분명히 구분하고 사거리도 보이게). 근접은 주황 칼, 원거리는 하늘색 과녁,
        //    아래에 사거리(전장 폭의 100분의 1 단위, 근접 7 · 원거리 30). 판정 기준은 DefenseRun과 같은 사거리 0.15.
        void RangeCell(Rect r, double range, int species)
        {
            var unit = data.UnitAt(species);
            if (unit != null && unit.attack == 0)
            {
                // 계절 동물: 직접 공격하지 않으므로 사거리 대신 역할(지원·제어)
                Fill(r, new Color(1, 1, 1, .05f), 5);
                Label(new Rect(r.x + 2, r.y + 2, r.width - 4, 20), $"✦ {unit.role}", 12, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                Label(new Rect(r.x, r.y + 21, r.width, 13), "공격 없음", 9, Muted, TextAnchor.MiddleCenter);
                return;
            }
            bool melee = IsMelee(range);
            Color tone = melee ? new Color32(240, 150, 90, 255) : new Color32(120, 200, 245, 255);
            Fill(r, new Color(tone.r * .3f, tone.g * .3f, tone.b * .3f, .55f), 5);
            Outline(r, new Color(tone.r, tone.g, tone.b, .7f), 1, 5);
            string line = melee ? "⚔ 근접" : "◎ 원거리";
            Label(new Rect(r.x + 2, r.y + 2, r.width - 4, 20), line, FitSize(line, 12, r.width - 6, FontStyle.Bold), tone, TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(r.x, r.y + 21, r.width, 13), $"사거리 {System.Math.Floor(range * 100 + .5):0}", 9, Paper, TextAnchor.MiddleCenter);
        }

        void StatCell(Rect r, string icon, string value, string caption, Color tone)
        {
            Fill(r, new Color(1, 1, 1, .05f), 5);
            string line = $"<color=#{ColorUtility.ToHtmlStringRGB(tone)}>{icon}</color> {value}";
            Label(new Rect(r.x + 2, r.y + 2, r.width - 4, 20), line, FitSize(line, 12, r.width - 6, FontStyle.Bold), Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(r.x, r.y + 21, r.width, 13), caption, 9, Muted, TextAnchor.MiddleCenter);
        }

        // ── 조합식 줄(히랜디식): [결과] = [베이스] + [재료] + [재료] (+ [정수]). 유닛 그림을 네모 칸에 넣고,
        //    모은 칸은 밝게, 아직 없는 칸은 어둡게 그린다(칸 아래 글자는 필요한 등급).
        //    모두 모이면 줄 바깥 금테가 숨 쉬고 빛 띠가 훑고 지나가며, 결과 칸이 커졌다 작아지고 '合' 딱지가 통통 튄다.
        //    그때 줄 어디를 눌러도 조합된다. 정보창 아래(베이스 = 누른 동물)와 왼쪽 위 조합표(베이스 = 가장 높은 등급)가 함께 쓴다. ──
        // 2026-12-21 사용자 요청: 글씨가 작아 칸(44 → 48)과 글자를 키움
        const float SlotSize = 48, SlotSymbol = 18, RecipePad = 6;
        const float RecipeHeight = SlotSize + RecipePad * 2;
        static float RecipeWidth(Recipe recipe)
        {
            if (Grouped(recipe))
            {
                // 같은 동물 짝은 한 칸(×2)으로 그린다. '+'는 왕 뒤에만, 나머지 칸 사이는 틈만(영수 조합, 2026-12-22부터 새끼가 붙은 신수 조합도).
                int groups = 0;
                for (int k = 0; k < recipe.species.Length; k++) if (!SameAsBefore(recipe, k)) groups++;
                int gem = recipe.spirit || recipe.essence ? 1 : 0;   // 정수(영수 조합): 맨 뒤에 "+ ◆n"
                return RecipePad * 2 + (groups + 1) * SlotSize + SlotSymbol * 2 + SpiritGap * (groups - 2) + gem * (SlotSymbol + GemWidth);
            }
            int slots = recipe.species.Length + 1 + (recipe.essence ? 1 : 0);
            return RecipePad * 2 + slots * SlotSize + (slots - 1) * SlotSymbol;
        }
        // 영수 조합식(2026-12-21 사용자 요청): [영수] = [왕] + [성체×2] [새끼×2] [정수]. 같은 동물 짝은 업적 창처럼 한 칸에 ×2와 모은 수(1/2)로.
        const float SpiritGap = 8;
        // 정수: 네모 칸 없이 보석 아이콘 + 필요한 수만(2026-12-22 사용자 요청)
        const float GemWidth = 26;
        // 재료가 많은 조합식(영수, 새끼 2마리가 붙은 신수)은 왕 뒤에만 '+'를 쓰고 나머지는 틈으로 잇는다(조합표 폭 안에 들게).
        static bool Grouped(Recipe recipe) => recipe.spirit || recipe.species.Length > 3;
        static bool SameAsBefore(Recipe recipe, int k) => k > 0 && recipe.species[k] == recipe.species[k - 1] && recipe.tiers[k] == recipe.tiers[k - 1];
        // 정보창 아래 조합식 줄 자리(전장 좌표, 줄이 둘이면 둘을 합친 칸). 이 위를 누르면 아래 동물을 집지 않는다(OverStats).
        Rect recipeStrip;
        // 보유 동물 정보창 자리(전장 좌표). 정보창 위를 눌러도 선택이 풀리지 않게 OverStats에서 막는다.
        Rect beastCardRect;

        static Rect Grow(Rect r, float d) => new Rect(r.x - d, r.y - d, r.width + d * 2, r.height + d * 2);

        // 조합하면 true. baseBeast가 null이면 그 종의 가장 높은 등급을 베이스로 본다.
        bool RecipeRow(Rect r, Recipe recipe, Beast baseBeast, bool background)
        {
            float slotSize = SlotSize, symbol = SlotSymbol;
            var got = run.Gather(recipe, baseBeast, data);
            int cost = EssenceOf(recipe, data);
            bool essenceOk = run.essence >= cost;
            bool ready = run.Editable && GUI.enabled && essenceOk && got.All(g => g != null);
            float t = Time.unscaledTime, pulse = .5f + .5f * Mathf.Sin(t * 5);
            // 바탕·테두리는 동물 칸만 감싸고, 정수는 테두리 바깥 오른쪽에 '+'로 따로 붙인다(2026-12-22 사용자 요청).
            var box = cost > 0 ? new Rect(r.x, r.y, r.width - symbol - GemWidth, r.height) : r;
            if (background) Fill(box, new Color(.05f, .07f, .10f, .94f), 8);
            if (ready)
            {
                // 지금 누르면 된다: 금테가 숨 쉬고, 빛 띠가 왼쪽에서 오른쪽으로 훑는다.
                Outline(Grow(box, 2 + 3 * pulse), new Color(Gold.r, Gold.g, Gold.b, .2f + .4f * pulse), 2 + 2 * pulse, 10 + 3 * pulse);
                Outline(box, Gold, 2, 8);
                float sweep = Mathf.Repeat(t * .9f, 1.5f) - .25f;
                if (sweep > 0 && sweep < 1) Fill(new Rect(box.x + sweep * (box.width - 28), box.y + 3, 28, box.height - 6), new Color(1, .95f, .7f, .18f), 8);
            }
            else if (background) Outline(box, new Color(.92f, .79f, .51f, .4f), 1.5f, 8);

            float x = r.x + RecipePad, y = r.y + (r.height - slotSize) / 2, cy = y + slotSize / 2;
            // 결과: 준비되면 밝게(커졌다 작아짐), 아니면 반쯤 어둡게. 영수 조합은 그 동물의 영수 그림.
            var result = new Rect(x, y, slotSize, slotSize);
            string resultArt = recipe.spirit ? ArtPath(recipe.result, SpiritTier) : ArtPath(recipe.result, DivineTier);
            RecipeSlot(ready ? Grow(result, 2.5f * pulse) : result, resultArt, Name(recipe.result), ready ? 1 : .5f,
                recipe.spirit ? TierColor(recipe.result, SpiritTier) : Gold);
            if (ready)
            {
                // '合' 딱지가 결과 칸 오른쪽 위에서 통통 튄다.
                float hop = Mathf.Abs(Mathf.Sin(t * 6)) * 4;
                var badge = new Rect(result.xMax - 13, result.y - 9 - hop, 20, 20);
                Fill(badge, Gold, 10);
                Outline(badge, Ink, 1.5f, 10);
                Label(badge, "合", 13, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            x += slotSize;
            RecipeSymbol(x, cy, "=", symbol);
            x += symbol;
            for (int k = 0; k < recipe.species.Length; k++)
            {
                if (Grouped(recipe) && SameAsBefore(recipe, k)) continue;
                // 영수 조합은 왕 뒤에만 '+', 그다음 칸 사이는 틈만
                if (Grouped(recipe) && k > 1) x += SpiritGap;
                else if (k > 0) { RecipeSymbol(x, cy, "+", symbol); x += symbol; }
                // 같은 동물·같은 등급이 이어지면 한 칸으로 묶어 센다(영수 조합의 성체 짝·새끼 짝).
                int need = 1, owned = got[k] != null ? 1 : 0;
                while (Grouped(recipe) && k + need < recipe.species.Length && SameAsBefore(recipe, k + need)) { if (got[k + need] != null) owned++; need++; }
                var have = got[k];
                // 모았으면 실제 동물 그림(그 등급), 아니면 필요한 등급 그림을 어둡게
                string path = have != null ? ArtPath(have.species, have.tier) : ArtPath(recipe.species[k], recipe.tiers[k]);
                Color tone = TierColor(recipe.species[k], recipe.tiers[k]);
                // 칸 아래는 등급 이름 대신 모은 수/필요한 수(2026-12-21 사용자 요청: 등급은 테두리 색으로).
                //   다 모으면 금색, 모으는 중이면 흰색, 아직이면 흐리게.
                var cell = new Rect(x, y, slotSize, slotSize);
                RecipeSlot(cell, path, $"{owned}/{need}", owned >= need ? 1 : owned > 0 ? .6f : .2f, tone,
                    owned >= need ? Gold : owned > 0 ? Color.white : Muted);
                // 영수 조합의 베이스는 만렙 왕이어야 해서 초상화 오른쪽 아래에 "Lv.30"(2026-12-22 사용자 요청)
                if (recipe.spirit && k == 0)
                {
                    string lv = $"Lv.{GrowthOf(recipe.species[k], data).maxLevel}";
                    var tag = new Rect(cell.xMax - 31, cell.yMax - 29, 30, 13);
                    Fill(tag, new Color(0, 0, 0, .7f), 3);
                    Label(tag, lv, 10, owned >= need ? Gold : Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                // 베이스(신수의 대장, 영수가 될 왕)는 ★
                if (k == 0) Label(new Rect(x - 5, y - 7, 18, 18), "★", 14, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                x += slotSize;
            }
            if (cost > 0)
            {
                // 정수(2026-12-22 사용자 요청): 테두리 바깥에 '+' + 작은 보라 보석, 그 밑에 필요한 수. 모자라면 흐리게.
                x = box.xMax;
                RecipeSymbol(x, cy, "+", symbol); x += symbol;
                var color = GUI.color;
                if (!essenceOk) GUI.color = new Color(color.r * .55f, color.g * .55f, color.b * .55f, color.a);
                EssenceIcon(new Vector2(x + GemWidth / 2, cy - 8), 7);
                GUI.color = color;
                Label(new Rect(x, cy + 2, GemWidth, 18), cost.ToString(), 15, essenceOk ? EssenceTone : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            return ready && Hit(r) && run.Make(recipe, baseBeast != null ? baseBeast.id : -1, data);
        }

        // 조합식 칸: bright 1이면 선명하게, 낮을수록 어둡게. 칸 아래에 짧은 글자(등급·이름).
        // 테두리는 모으지 않았어도 등급 색 그대로(2026-12-21 사용자 요청: 어두워도 등급을 알게). captionColor를 주면 글자는 그 색.
        void RecipeSlot(Rect r, string path, string caption, float bright, Color tone, Color? captionColor = null)
        {
            bool lit = bright >= .99f;
            Fill(r, lit ? new Color(1, 1, 1, .10f) : new Color(0, 0, 0, .45f), 7);
            Outline(r, tone, lit ? 2 : 1.5f, 7);
            float v = Mathf.Lerp(.22f, 1, bright);
            DrawArt(new Rect(r.x + 3, r.y + 2, r.width - 6, r.height - 15), path, new Color(v, v, v * 1.05f, Mathf.Lerp(.85f, 1, bright)));
            Fill(new Rect(r.x + 2, r.yMax - 15, r.width - 4, 13), new Color(0, 0, 0, .55f), 3);
            Label(new Rect(r.x, r.yMax - 16, r.width, 15), caption, FitSize(caption, 11, r.width - 2, FontStyle.Bold), captionColor ?? (lit ? tone : Muted), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // '=' '+' 동그라미
        void RecipeSymbol(float x, float cy, string glyph, float width = SlotSymbol)
        {
            var c = new Rect(x + width / 2 - 9, cy - 9, 18, 18);
            Fill(c, new Color32(30, 26, 20, 255), 9);
            Outline(c, new Color(Gold.r, Gold.g, Gold.b, .7f), 1, 9);
            Label(c, glyph, 14, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // 진화까지의 레벨 칸 막대(칸 하나 = 레벨 하나): 파랑은 지금, 초록은 합치면 늘어나는 부분(반복해서 차오른다).
        // 합쳐서 진화하면: 1) 지금 단계 막대가 끝까지 차오르고 2) 진화 뒤 단계의 막대로 바뀌어 넘친 경험치만큼 다시 차오른다.
        void StageBar(Rect r, Beast b, Beast after)
        {
            float now = StageProgress(b, b.level, b.xp);
            bool evolves = after != null && after.tier > b.tier;
            if (!evolves)
            {
                float then = after == null ? now : StageProgress(b, after.level, after.xp);
                float t = Mathf.Repeat(Time.realtimeSinceStartup, 1.4f) / 1.1f;
                StageSegments(r, b.species, b.tier, now, now + (then - now) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(t)));
                return;
            }
            const float fill = 1.0f, hold = .25f, cycle = 2.8f;
            float time = Mathf.Repeat(Time.realtimeSinceStartup, cycle);
            if (time < fill + hold)
            {
                // 1) 지금 단계를 끝까지
                StageSegments(r, b.species, b.tier, now, now + (1 - now) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(time / fill)));
                return;
            }
            // 2) 진화 뒤 단계: 빈 칸에서 넘친 경험치만큼 차오른다(진화 순간 칸이 잠깐 번쩍인다)
            float then2 = StageProgress(after, after.level, after.xp);
            float t2 = Mathf.Clamp01((time - fill - hold) / fill);
            StageSegments(r, after.species, after.tier, 0, then2 * Mathf.SmoothStep(0, 1, t2));
            float flash = 1 - Mathf.Clamp01((time - fill - hold) / .3f);
            if (flash > 0) Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(1, 1, 1, .45f * flash), 3);
        }

        // 그 단계 안 진행도(0~1): (레벨, 경험치)를 단계 시작부터 다음 진화(최종 단계면 최대 레벨)까지의 비율로
        float StageProgress(Beast stageOf, int level, int xp)
        {
            StageRange(stageOf, data, out int start, out int end, out _);
            int per = GrowthOf(stageOf.species, data).xpPerLevel[stageOf.tier];
            if (end <= start) return 1;   // 신수처럼 레벨 구간이 없으면 가득 찬 막대
            float total = (end - start) * per;
            return Mathf.Clamp01(((level - start) * per + xp) / total);
        }

        // 레벨 칸들을 그린다: 파랑(current까지), 초록(shown까지)
        void StageSegments(Rect r, int species, int tier, float current, float shown)
        {
            var probe = new Beast { species = species, tier = tier };
            StageRange(probe, data, out int start, out int end, out _);
            int segments = Mathf.Max(1, end - start);
            float gap = 2, width = (r.width - gap * (segments - 1)) / segments;
            for (int k = 0; k < segments; k++)
            {
                var segment = new Rect(r.x + k * (width + gap), r.y, width, r.height);
                Fill(segment, new Color(1, 1, 1, .10f), 2);
                float added = Mathf.Clamp01(shown * segments - k);
                if (added > 0) Fill(new Rect(segment.x, segment.y, segment.width * added, segment.height), new Color(.56f, .88f, .48f), 2);
                float filled = Mathf.Clamp01(current * segments - k);
                if (filled > 0) Fill(new Rect(segment.x, segment.y, segment.width * filled, segment.height), new Color(.55f, .75f, .95f), 2);
            }
        }

        // 전투 중 아군의 능력치 창(체력은 현재값)
        void AllyCard(Ally a, Rect area)
        {
            const float body = 116;
            var owner = run.Find(a.owner);
            float h = body + TraitHeight(a.species);
            var point = new Vector2((float)a.x * area.width, (float)a.y * area.height);
            var r = CardRect(point, Size(a.species, a.tier), h, area);
            CardBase(r, a.species, a.tier);
            float x = r.x + 12, w = r.width - 24;
            CardTitle(x, r.y + 6, a.species, a.tier, a.lane);
            Label(new Rect(r.xMax - 68, r.y + 6, 56, 20), $"Lv {a.level}", 13, TierColor(a.species, a.tier), TextAnchor.MiddleRight, FontStyle.Bold);
            run.UpgradeGain(a.species, a.tier, a.level, data, out int upHealth, out int upAttack);
            // 체력 막대(지금 체력 / 최대)
            var hpBar = new Rect(x, r.y + 31, w, 15);
            float hpRatio = (float)(a.hp / System.Math.Max(1, a.maxHp));
            Fill(hpBar, new Color(0, 0, 0, .45f), 4);
            if (hpRatio > 0) Fill(new Rect(hpBar.x + 1, hpBar.y + 1, (hpBar.width - 2) * hpRatio, hpBar.height - 2), Color.Lerp(new Color(.85f, .30f, .25f), new Color(.35f, .78f, .42f), hpRatio), 3);
            string hpText = $"♥ {Mathf.CeilToInt((float)a.hp)}/{a.maxHp:0}" + Boost(upHealth);
            Label(hpBar, hpText, FitSize(hpText, 11, hpBar.width - 8, FontStyle.Bold), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            // 공격 · 공격 속도(초당 공격 횟수, 봄사슴 등 가속 포함) · 방어: 정비 때 정보창과 같은 칸
            StatCell(new Rect(x, r.y + 52, w * .32f - 3, 36), "⚔", $"{a.attack:0}" + Boost(upAttack), "공격", new Color32(240, 128, 112, 255));
            StatCell(new Rect(x + w * .32f, r.y + 52, w * .24f - 3, 36), "⚡", $"{1 / a.period:0.0}/초", "공격 속도", new Color32(240, 210, 110, 255));
            RangeCell(new Rect(x + w * .56f, r.y + 52, w * .24f - 3, 36), a.range, a.species);
            StatCell(new Rect(x + w * .80f, r.y + 52, w * .20f, 36), "◈", $"{System.Math.Min(.8, data.UnitAt(a.species).skill.guard + a.guardBonus) * 100:0}%", "방어", new Color32(143, 184, 240, 255));
            // 전투 중에도 보유 동물의 경험치를 보여 준다(막타 처치 경험치로 바로 오른다).
            if (owner != null)
            {
                int need = run.XpNeed(owner, data);
                string line = need > 0 ? $"Lv {owner.level}" : IsSpecial(owner.species) ? "신수" : "최대 레벨";
                Label(new Rect(x, r.y + 92, w, 18), line, FitSize(line, 11, w, FontStyle.Normal), Paper);
            }
            // 조합 특성(맨 아래): 전투 능력치는 시작 때 정해지므로 보유 동물 기준으로 적용 여부를 본다.
            TraitSection(x, r.y + body, w, a.species, owner != null && run.SelfPunished(owner, data));
        }

        static Vector2 At(Beast b, Rect area) => new Vector2((float)b.x * area.width, (float)b.y * area.height);
        static float Size(int species, int tier) => (IsSpecial(species) ? SpecialSizes[Mathf.Min(tier, 2)] : BasicSizes[tier]) * CharacterScale;
        static Rect UnitBox(Vector2 p, float size) => new Rect(p.x - size / 2, p.y - size * .58f, size, size);

        // 등급 색: 새끼 흰색, 성체 연두, 왕 파랑, 영수 보라 / 삼합·방합 1단계 연노랑(노랑+흰색), 2단계 노랑, 3단계 노랑+보라
        static readonly Color[] BasicTierColors =
            { Color.white, new Color(.60f, .95f, .30f), new Color(.25f, .55f, 1f), new Color(.70f, .35f, 1f) };
        static readonly Color[] SpecialTierColors =
            { new Color(1f, .97f, .60f), new Color(1f, .85f, .10f), new Color(.85f, .60f, .55f) };
        static Color TierColor(int species, int tier) =>
            IsSpecial(species) ? SpecialTierColors[Mathf.Min(tier, 2)] : BasicTierColors[tier];

        // ── 윤곽 테두리: 그림의 알파를 작게 줄여 부풀린 흰 실루엣을 한 번 만들어 둔다. 등급 색으로 칠해 그림 뒤에 깐다. ──
        const int OutlineRes = 128, OutlinePad = 6;
        readonly Dictionary<string, Texture2D> silhouettes = new Dictionary<string, Texture2D>();

        Texture2D Silhouette(string resource)
        {
            if (silhouettes.TryGetValue(resource, out var cached)) return cached;
            // 렌더 타깃을 바꾸므로 그리기(Repaint) 도중에는 만들지 않고 다음 Layout 이벤트에서 만든다.
            if (Event.current.type == EventType.Repaint) return null;
            var source = Load(resource);
            if (source == null) return silhouettes[resource] = null;

            // 캔버스 그림은 실제 그림이 있는 부분(Crop)만으로 실루엣을 만든다(테두리 두께가 캔버스 여백에 따라 달라지지 않게).
            var uv = Crop(resource);
            float cw = source.width * uv.width, ch = source.height * uv.height;
            float scale = OutlineRes / Mathf.Max(cw, ch);
            int w = Mathf.Max(1, Mathf.RoundToInt(cw * scale)), h = Mathf.Max(1, Mathf.RoundToInt(ch * scale));
            var target = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            Graphics.Blit(source, target, uv.size, uv.position);
            RenderTexture.active = target;
            var small = new Texture2D(w, h, TextureFormat.RGBA32, false);
            small.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            var pixels = small.GetPixels32();
            Destroy(small);

            // 원 모양으로 OutlinePad만큼 부풀리고 가장자리는 부드럽게 한다.
            int width = w + OutlinePad * 2, height = h + OutlinePad * 2;
            var solid = new bool[width * height];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    solid[(y + OutlinePad) * width + x + OutlinePad] = pixels[y * w + x].a > 100;
            var result = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float nearest = OutlinePad + 1;
                    for (int dy = -OutlinePad; dy <= OutlinePad && nearest > 0; dy++)
                    {
                        int yy = y + dy;
                        if (yy < 0 || yy >= height) continue;
                        for (int dx = -OutlinePad; dx <= OutlinePad; dx++)
                        {
                            int xx = x + dx;
                            if (xx < 0 || xx >= width || !solid[yy * width + xx]) continue;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d < nearest) nearest = d;
                        }
                    }
                    byte alpha = (byte)(Mathf.Clamp01(OutlinePad + .5f - nearest) * 255);
                    result[y * width + x] = new Color32(255, 255, 255, alpha);
                }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(result);
            texture.Apply(false, true);
            return silhouettes[resource] = texture;
        }

        // 비율을 유지해 칸 안에 맞춘 사각형
        static Rect Fit(Rect rect, Texture texture)
        {
            float aspect = (float)texture.width / texture.height;
            return aspect > rect.width / rect.height
                ? new Rect(rect.x, rect.y + (rect.height - rect.width / aspect) / 2, rect.width, rect.width / aspect)
                : new Rect(rect.x + (rect.width - rect.height * aspect) / 2, rect.y, rect.height * aspect, rect.height);
        }

        static readonly Rect FullUv = new Rect(0, 0, 1, 1);

        static void DrawTexture(Rect rect, Texture texture, bool flip, Color color) => DrawTexture(rect, texture, flip, color, FullUv);

        // uv: 그릴 부분(텍스처 좌표, 아래가 0). 뒤집으면 그 부분 안에서 좌우를 바꾼다.
        static void DrawTexture(Rect rect, Texture texture, bool flip, Color color, Rect uv)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * Fade);
            GUI.DrawTextureWithTexCoords(rect, texture, flip ? new Rect(uv.xMax, uv.y, -uv.width, uv.height) : uv, true);
            GUI.color = old;
        }

        // ── 캔버스 그림(rok 동물·신수): 넓은 투명 여백 안에 그림이 있다. 아이콘·칸에는 그림이 있는 부분만 잘라 맞춘다. ──
        static bool CanvasArt(string resource) =>
            resource.StartsWith("cubs/") || resource.StartsWith("adults/") || resource.StartsWith("kings/") || resource.StartsWith("spirits/") || resource.StartsWith("divine/");
        readonly Dictionary<string, Rect> crops = new Dictionary<string, Rect>();

        // 그림이 있는 부분(텍스처 좌표). 작게 줄여 알파를 읽어 한 번 재고 기억한다.
        // 렌더 타깃을 바꾸므로 Repaint 도중에는 재지 않는다(그 사이에는 전체를 돌려준다. Layout 이벤트가 먼저 와서 보통 바로 잰다).
        Rect Crop(string resource)
        {
            if (!CanvasArt(resource)) return FullUv;
            if (crops.TryGetValue(resource, out var cached)) return cached;
            if (Event.current != null && Event.current.type == EventType.Repaint) return FullUv;
            var source = Load(resource);
            if (source == null) return FullUv;
            const int res = 128;
            var target = RenderTexture.GetTemporary(res, res, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            var small = new Texture2D(res, res, TextureFormat.RGBA32, false);
            small.ReadPixels(new Rect(0, 0, res, res), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            var pixels = small.GetPixels32();
            Destroy(small);
            int x0 = res, y0 = res, x1 = -1, y1 = -1;
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                    if (pixels[y * res + x].a > 8) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            if (x1 < 0) return crops[resource] = FullUv;
            // 줄인 한 칸만큼 넉넉히 잡는다.
            x0 = Mathf.Max(0, x0 - 1); y0 = Mathf.Max(0, y0 - 1); x1 = Mathf.Min(res - 1, x1 + 1); y1 = Mathf.Min(res - 1, y1 + 1);
            return crops[resource] = new Rect((float)x0 / res, (float)y0 / res, (float)(x1 - x0 + 1) / res, (float)(y1 - y0 + 1) / res);
        }

        // 칸 안에 그림이 있는 부분만 비율을 유지해 맞춘다. 왼쪽을 보는 그림은 뒤집는다. 그림이 없으면 false.
        bool DrawArt(Rect box, string path, Color color)
        {
            var texture = Load(path);
            if (texture == null) return false;
            var uv = Crop(path);
            float aspect = texture.width * uv.width / (texture.height * uv.height);
            var fit = aspect > box.width / box.height
                ? new Rect(box.x, box.y + (box.height - box.width / aspect) / 2, box.width, box.width / aspect)
                : new Rect(box.x + (box.width - box.height * aspect) / 2, box.y, box.height * aspect, box.height);
            DrawTexture(fit, texture, FacesLeft(path), color, uv);
            return true;
        }

        // 전장에 그릴 그림 사각형(그림이 있는 부분만). 캔버스 그림은 rok 배율 그대로, 발끝(그림 아래)을 칸 아래에 둔다.
        Rect FieldRect(Rect box, string path, Texture texture, int tier, float scale)
        {
            if (!CanvasArt(path)) return Fit(box, texture);
            var uv = Crop(path);
            float k = (path.StartsWith("divine/") ? RokGuardianHeight / texture.height : RokStageScale[Mathf.Clamp(tier, 0, 3)]) * RokToScreen * CharacterScale * scale;
            float w = texture.width * uv.width * k, h = texture.height * uv.height * k;
            return new Rect(box.center.x - w / 2, box.yMax - h, w, h);
        }

        int UnderMouse(Vector2 mouse, Rect area, int except)
        {
            foreach (var b in run.beasts.OrderByDescending(b => b.y))
                if (b.id != except && UnitBox(At(b, area), Size(b.species, b.tier)).Contains(mouse)) return b.id;
            return -1;
        }

        string ArtPath(int species, int tier)
        {
            string id = data.UnitAt(species).id;
            if (species < 12)
            {
                // 새끼는 새 그림(cubs/), 없으면 예전 그림(units/<id>-cub)
                if (tier == 0) return Load("cubs/" + id) != null ? "cubs/" + id : "units/" + id + "-cub";
                // 왕은 왕 그림(kings/), 없으면 성체 그림. 영수 그림이 없는 동물은 영수도 왕 그림을 쓴다.
                // 영수는 영수 그림(spirits/<id>)이 있으면 그것을 쓴다.
                if (tier >= 3 && Load("spirits/" + id) != null) return "spirits/" + id;
                if (tier >= 2 && Load("kings/" + id) != null) return "kings/" + id;
                return "adults/" + id;
            }
            return (species < 16 ? "divine/" : species < 20 ? "seasonal/" : "spirits/") + id;
        }

        string Name(int species) => species < 12 ? AnimalNames[species] : data.UnitAt(species).name;

        // frame이 투명이 아니면 그림 윤곽을 따라 그 색으로 테두리를 그린다.
        // ── 소환 연출: 빛기둥이 내리꽂히고(0~0.25초) 땅에 빛 고리가 퍼지며 반짝이가 오른다(~1.1초). 신수는 금빛으로 더 크게. ──
        readonly Dictionary<int, float> summonFx = new Dictionary<int, float>();
        // 합성으로 진화해 다시 등장하는 동물. 빛기둥을 오행 색 대신 등급 색으로 그린다.
        readonly HashSet<int> evolveFx = new HashSet<int>();

        static float PopScale(float age)
        {
            if (age < .2f) return 0;
            if (age < .38f) return 1.18f * Mathf.SmoothStep(0, 1, (age - .2f) / .18f);
            if (age < .52f) return Mathf.Lerp(1.18f, 1, (age - .38f) / .14f);
            return 1;
        }

        void SummonFx(Vector2 point, Beast b, float age)
        {
            if (Event.current.type != EventType.Repaint) return;
            // 빛기둥 색: 진화했거나 성체 이상으로 소환되면(명식 공명 등) 등급 색(성체 초록·왕 파랑·영수 보라),
            // 삼합·방합 유닛은 금색, 새끼는 오행 색.
            bool special = IsSpecial(b.species), evolved = evolveFx.Contains(b.id), ranked = !special && b.tier >= 1;
            Color tone = evolved || ranked ? TierColor(b.species, b.tier) : special ? Gold : Color.Lerp(Tones[data.ElementOf(b.species)], Color.white, .35f);
            float size = Size(b.species, b.tier), grand = special || evolved ? 1.6f : ranked ? 1.3f : 1;
            float ground = point.y + size * .38f;
            // 빛기둥: 위에서 내려와 땅에 닿은 뒤 가늘어지며 사라진다
            float drop = Mathf.Clamp01(age / .2f), fade = age < .2f ? 1 : Mathf.Clamp01(1 - (age - .2f) / .55f);
            if (fade > 0)
            {
                float width = size * .55f * grand * (age < .2f ? 1 : Mathf.Lerp(1, .25f, (age - .2f) / .55f));
                float bottom = Mathf.Lerp(0, ground, drop);
                Fill(new Rect(point.x - width, 0, width * 2, bottom), new Color(tone.r, tone.g, tone.b, .18f * fade), width);
                Fill(new Rect(point.x - width * .35f, 0, width * .7f, bottom), new Color(1, 1, 1, .55f * fade), width * .35f);
            }
            // 땅에 닿는 순간 번쩍 + 퍼지는 빛 고리 두 겹
            if (age >= .2f)
            {
                float ring = (age - .2f) / .9f;
                for (int k = 0; k < 2; k++)
                {
                    float r = Mathf.Clamp01(ring - k * .15f);
                    if (r <= 0) continue;
                    float rx = Mathf.Lerp(size * .2f, size * .95f * grand, r), ry = rx * .32f;
                    Outline(new Rect(point.x - rx, ground - ry, rx * 2, ry * 2), new Color(tone.r, tone.g, tone.b, (1 - r) * .9f), 2.5f, ry);
                }
                if (age < .35f)
                {
                    float flash = 1 - (age - .2f) / .15f, fr = size * .55f * grand;
                    Fill(new Rect(point.x - fr, point.y - fr * .8f, fr * 2, fr * 1.6f), new Color(1, 1, 1, .5f * flash), fr);
                }
                // 위로 떠오르는 반짝이(동물마다 정해진 자리)
                for (int i = 0; i < 7; i++)
                {
                    float seed = (b.id * 7 + i) * 12.9898f;
                    float sx = (Mathf.Sin(seed) * .5f) * size * grand, rise = ring * (40 + 30 * Mathf.Abs(Mathf.Sin(seed * 1.7f)));
                    float alpha = Mathf.Clamp01(1 - ring) * .9f;
                    Fill(new Rect(point.x + sx - 2, ground - rise - 2, 4, 4), new Color(tone.r, tone.g, tone.b, alpha), 2);
                }
            }
        }

        // attack: 공격 연출 진행도(0~1). 0 이상이고 그 동물의 공격 모션 그림이 있으면 정지 그림 대신 모션 프레임을 그린다.
        // 숨쉬기: 발밑을 축으로 몸이 아주 살짝 위아래로 늘었다 줄어든다(세로 ±1.2%, 가로는 반대로 ±0.6%, 2026-12-15 사용자 요청으로 ±2%·±1%에서 줄임).
        // 동물마다 박자를 달리해 한꺼번에 숨쉬지 않게 한다. 전투 중 아군(hy)과 정비 중 동물(y)이 같은 값을 써서 박자가 끊기지 않는다.
        static float SwayPhase(double y, int species) => (float)(y * 53 + species * 1.7);

        static Vector2 Breath(float phase)
        {
            // 약 3초에 한 번 들숨·날숨
            float s = Mathf.Sin(Time.unscaledTime * 2.1f + phase);
            return new Vector2(1 - .006f * s, 1 + .012f * s);
        }

        // attack: 공격 연출 진행도(0~1). sway: 숨쉬기 박자(음수면 숨쉬지 않음). 공격 중이거나 쓰러지면 숨쉬지 않는다.
        void DrawUnit(Vector2 point, int species, int tier, int level, float hp, Color frame, bool live, float scale = 1, float attack = -1, float sway = -1)
        {
            if (scale <= .01f) return;
            Color color = GUI.color;
            if (hp <= 0) GUI.color = new Color(color.r, color.g, color.b, color.a * .35f);
            float size = Size(species, tier) * scale;
            var box = UnitBox(point, size);
            string path = ArtPath(species, tier);
            var texture = Load(path);
            float head = box.y; // 머리 위 끝(체력 막대·레벨 위치). 그림이 있으면 실제 그림 위 끝을 쓴다.
            if (texture == null)
            {
                if (frame.a > 0) Outline(new Rect(box.x - 3, box.y - 3, box.width + 6, box.height + 6), frame, 3, 8);
                Placeholder(box, Name(species).Substring(0, 1), Tones[data.ElementOf(species)]);
            }
            else
            {
                var fit = FieldRect(box, path, texture, tier, scale);
                head = fit.y; // 숨쉬기 전 높이라 막대가 들썩이지 않는다
                var uv = Crop(path);
                bool flip = FacesLeft(path);
                Matrix4x4 matrix = GUI.matrix;
                if (sway >= 0 && attack < 0 && hp > 0)
                {
                    // 숨쉬기: 발밑(아래 가운데)은 그대로 두고 그림 사각형만 늘였다 줄인다(행렬을 쓰지 않아 배율과 무관).
                    var breath = Breath(sway);
                    float w = fit.width * breath.x, h = fit.height * breath.y;
                    fit = new Rect(fit.center.x - w / 2, fit.yMax - h, w, h);
                }
                var silhouette = frame.a > 0 ? Silhouette(path) : null;
                if (silhouette != null)
                {
                    float k = fit.width / (silhouette.width - OutlinePad * 2);
                    var ring = new Rect(fit.x - OutlinePad * k, fit.y - OutlinePad * k, fit.width + OutlinePad * 2 * k, fit.height + OutlinePad * 2 * k);
                    DrawTexture(ring, silhouette, flip, new Color(frame.r, frame.g, frame.b, frame.a * GUI.color.a));
                }
                if (attack < 0 || !DrawMotion(path, fit, texture, attack)) DrawTexture(fit, texture, flip, GUI.color, uv);
                GUI.matrix = matrix;
            }
            GUI.color = color;
            // 체력 막대는 머리 바로 위, 레벨은 막대 오른쪽에 붙인다(2026-12-15 사용자 요청).
            float barY = head - 8;
            // 전투 중 아군 체력 막대·레벨은 적 그림 위에 보이도록 모아 두었다가 적을 다 그린 뒤 그린다(2026-12-22 사용자 요청: 적과 겹쳐 안 보임).
            if (live && deferBars) { allyBars.Add(new AllyBar { point = point, barY = barY, hp = hp, level = level, tone = TierColor(species, tier) }); return; }
            Label(new Rect(point.x + 18, barY - 5, 44, 14), "Lv" + level, 10, TierColor(species, tier), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (live) Meter(new Rect(point.x - 16, barY, 32, 4), hp, new Color(.40f, .82f, .48f));
        }

        struct AllyBar { public Vector2 point; public float barY, hp; public int level; public Color tone; }
        readonly List<AllyBar> allyBars = new List<AllyBar>();
        bool deferBars;

        void FlushAllyBars()
        {
            foreach (var bar in allyBars)
            {
                Label(new Rect(bar.point.x + 18, bar.barY - 5, 44, 14), "Lv" + bar.level, 10, bar.tone, TextAnchor.MiddleLeft, FontStyle.Bold);
                Fill(new Rect(bar.point.x - 17, bar.barY - 1, 34, 6), new Color(0, 0, 0, .55f), 2);
                Meter(new Rect(bar.point.x - 16, bar.barY, 32, 4), bar.hp, new Color(.40f, .82f, .48f));
            }
            allyBars.Clear();
        }

        // ── 공격 모션: Art/motions/<동물id>-<단계>-attack-<번호>.png ──
        // 모션 그림은 정지 그림과 같은 배율(픽셀 크기)로 그려져 있고, 오른쪽(적 방향)을 본다.
        // 정지 그림과 모션 그림의 발 중앙·발바닥 위치(그림 픽셀 좌표, 정지 그림은 좌우 반전 후)를 맞춰 그린다.
        sealed class Motion
        {
            public string[] frames;     // 순서대로 재생할 프레임 그림
            public Vector2 baseFoot;    // 정지 그림(반전 후)의 발 위치
            public Vector2 frameFoot;   // 모션 프레임의 발 위치
        }

        // 키는 정지 그림 경로. 새 모션을 추가하면 여기에 한 줄 넣는다.
        // 호랑이왕 모션(motions/tiger-king-attack-2·4)은 예전 왕 그림에 맞춘 것이라 rok 그림으로 바꾸며 뺐다(2026-12-14).
        static readonly Dictionary<string, Motion> Motions = new Dictionary<string, Motion>();

        // 프레임 비율: 앞 40%는 들어올림처럼 준비 동작, 나머지는 타격 동작에 쓴다(프레임이 2장일 때).
        bool DrawMotion(string path, Rect fit, Texture still, float progress)
        {
            if (!Motions.TryGetValue(path, out var motion)) return false;
            int count = motion.frames.Length;
            int index = count == 2 ? (progress < .4f ? 0 : 1) : Mathf.Min(count - 1, (int)(progress * count));
            var texture = Load(motion.frames[index]);
            if (texture == null) return false;
            float k = fit.width / still.width;
            float footX = fit.x + motion.baseFoot.x * k, footY = fit.y + motion.baseFoot.y * k;
            var rect = new Rect(footX - motion.frameFoot.x * k, footY - motion.frameFoot.y * k, texture.width * k, texture.height * k);
            DrawTexture(rect, texture, false, GUI.color);
            return true;
        }

        void Placeholder(Rect box, string glyph, Color tone)
        {
            float pad = box.width * .15f;
            var inner = new Rect(box.x + pad, box.y + pad, box.width - pad * 2, box.height - pad * 2);
            Fill(inner, tone, inner.width / 2);
            Outline(inner, Ink, 2, inner.width / 2);
            Label(inner, glyph, Mathf.RoundToInt(inner.width * .5f), Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // ── 명식판: 1130×712 디자인 좌표로 그린 뒤 영역 폭에 맞춰 스케일한다(글자는 Label이 실제 크기로 다시 그려 선명하다).
        //    반환값은 정수 줄까지 포함한 아래쪽 y. ──
        // 명식판 높이: 기둥 이름·음양·천간·지지·기둥 리롤까지(공명 줄·소환 예정·큰 버튼·정보 줄은 없앴다)
        static float BoardWidth => Layout.board.w;
        static float BoardHeight => Layout.board.h;
        static readonly Color Navy = new Color32(19, 25, 35, 255);
        static readonly Color Line = new Color(.92f, .79f, .51f, .2f);
        static readonly Color Cream = new Color32(236, 228, 210, 255);
        static readonly Color Muted = new Color32(150, 156, 152, 255);
        static readonly Color IconGold = new Color32(222, 186, 120, 255);
        // 명식 칸 바탕색(양). 음은 남색 쪽으로 어둡게 섞는다. 목 초록, 화 빨강, 토 은색, 금 금색, 수 파랑
        static readonly Color[] TileTones = { new Color32(58,120,86,255), new Color32(140,66,62,255), new Color32(100,108,120,255), new Color32(136,108,56,255), new Color32(54,92,138,255) };
        static Texture2D vertical;

        // 위치와 그림 이름은 보관된 조립표 v2를 읽고, 이전 명식판의 가로·세로 크기에 맞춰 바꾼다.
        [System.Serializable] sealed class BoardSize { public float w, h; public string file; }
        [System.Serializable] sealed class BoardPillar
        {
            public float[] label, pill, top, bottom, resonance, tier, button;
            public float[] stemText, stemNameText, branchText, nameText, animal;
            public float[] elementTopText, elementBottomText, columnIcon, taegeukIcon;
        }
        [System.Serializable] sealed class BoardRight { public float[] label, all, stems, branches; }
        [System.Serializable] sealed class BoardSummon { public float[] free, button; }
        [System.Serializable] sealed class BoardFiles
        {
            public string label, pillYang, pillYin, resonance, tier, button, rightLabel, rightButton;
            public string free, summon, summonOff, glow;
        }
        [System.Serializable] sealed class BoardPolarity { public string yangText, yinText; }
        [System.Serializable] sealed class BoardIcons { public float[] reroll, swapTop, swapBottom, star, freeReroll; }
        [System.Serializable] sealed class BoardLayout
        {
            public int version;
            public BoardSize board;
            public BoardPillar[] pillars;
            public BoardRight right;
            public BoardSummon summon;
            public BoardFiles files;
            public BoardPolarity polarityStyle;
            public BoardIcons iconSlots;
            public float glowPad;
        }
        static BoardLayout boardLayout;
        static BoardLayout Layout => boardLayout ?? (boardLayout = JsonUtility.FromJson<BoardLayout>(
            Resources.Load<TextAsset>("Art/ui/myeongsik/layout").text));
        static readonly string[] BoardElements = { "wood", "fire", "earth", "metal", "water" };
        static readonly string[] BoardAnimals = { "rat", "ox", "tiger", "rabbit", "dragon", "snake", "horse", "goat", "monkey", "rooster", "dog", "pig" };
        static Rect BoardSlot(float[] slot) => new Rect(slot[0], slot[1], slot[2], slot[3]);
        // 명식판 그림은 화면에서 가로로 약 1.12배 늘어난다(BoardReferenceScale = 세로 배율 / 가로 배율).
        // 2026-12-26 사용자 요청: 칸은 시안 사진과 같은 자리·크기로 명식판을 채운다(예전에는 칸 가로를 줄여 칸 사이가 비고 칸이 작아 보였다).
        // 알약·딱지는 시안과 같은 비율이 되게 제 가운데를 기준으로 가로만 줄인다.
        static float BoardReferenceScale => (BoardScreenHeight / BoardHeight) / (BoardScreenWidth / BoardWidth);
        static Rect BoardAspectRect(float[] slot)
        {
            Rect r = BoardSlot(slot);
            float w = r.width * BoardReferenceScale;
            return new Rect(r.center.x - w / 2, r.y, w, r.height);
        }
        // 2026-12-26 사용자 요청: 기둥 이름표를 지워 빈 위쪽으로 알약을 올리고(BoardPillTop), 칸은 알약 바로 밑부터
        // 등급 딱지·기둥 리롤 바로 위까지 위아래로 늘린다(가로 자리·폭은 시안 그대로, 천간:지지 높이 비율도 시안 178:188).
        // 공명 딱지는 두 칸 사이 가운데, 등급 딱지는 지지 칸 아래 끝에 TierOverlap만 걸치고, 기둥 리롤은 ButtonTop.
        // 2026-12-26 사용자 요청: 위가 빡빡해 알약·칸을 조금 내리고, 지지 칸 ~ 기둥 리롤 사이를 줄임(등급 딱지를 칸 아래 끝에 더 걸침).
        const float BoardPillTop = 104, PillToTile = 6, TileGap = 20, TierOverlap = 14, BadgeToButton = 2, ButtonTop = 670;
        static Rect BoardPillRect(BoardPillar p)
        {
            Rect r = BoardAspectRect(p.pill);
            r.y = BoardPillTop;
            return r;
        }
        static Rect BoardTileRect(BoardPillar p, bool stem)
        {
            Rect top = BoardSlot(p.top), bottom = BoardSlot(p.bottom);
            float start = BoardPillTop + BoardSlot(p.pill).height + PillToTile;
            float end = ButtonTop - BadgeToButton - BoardSlot(p.tier).height + TierOverlap;
            float total = end - start - TileGap, h = Mathf.Round(total * top.height / (top.height + bottom.height));
            return stem ? new Rect(top.x, start, top.width, h) : new Rect(bottom.x, start + h + TileGap, bottom.width, total - h);
        }
        bool ReferenceArt(Rect r, string file) => Paint(r, "ui/myeongsik-reference/" + System.IO.Path.GetFileNameWithoutExtension(file), ScaleMode.StretchToFill);
        static Rect BoardScreenSlot(float[] slot)
        {
            Rect r = BoardSlot(slot);
            float sx = BoardRect.width / BoardWidth, sy = BoardRect.height / BoardHeight;
            return new Rect(BoardRect.x + r.x * sx, BoardRect.y + r.y * sy, r.width * sx, r.height * sy);
        }
        bool BoardArt(Rect r, string file, bool keepAspect = false)
        {
            string resource = "ui/myeongsik/" + System.IO.Path.GetFileNameWithoutExtension(file);
            if (keepAspect)
            {
                var texture = Load(resource);
                if (texture == null) return false;
                // 명식판의 가로·세로 배율이 달라도 버튼과 아이콘 자체는 찌그러지지 않게 한다.
                Vector3 scale = GUI.matrix.lossyScale;
                float fit = Mathf.Min(r.width * scale.x / texture.width, r.height * scale.y / texture.height);
                Vector2 size = new Vector2(texture.width * fit / scale.x, texture.height * fit / scale.y);
                r = new Rect(r.center - size / 2, size);
            }
            return Paint(r, resource, ScaleMode.StretchToFill);
        }
        static readonly Color BoardLetter = new Color32(255, 242, 214, 255);
        static readonly Color BoardLetterEdge = new Color32(34, 25, 24, 255);
        static readonly Vector2[] BoardEdgeDirs = {
            new Vector2(1, 0), new Vector2(.71f, .71f), new Vector2(0, 1), new Vector2(-.71f, .71f),
            new Vector2(-1, 0), new Vector2(-.71f, -.71f), new Vector2(0, -1), new Vector2(.71f, -.71f)
        };
        // 2026-12-26 사용자 요청: 시안 사진의 글씨처럼 굵은 획(가로로 두 번 겹쳐 그림) + 두꺼운 짙은 테(8방향) + 아래로 살짝 진 그림자.
        // 판의 비균등 배율을 보정해 글자도 찌그러지지 않는다.
        void BoardLabel(Rect rect, string value, int size, Color? ink = null)
        {
            float edge = Mathf.Max(2.2f, size * .05f), bold = size * .022f;
            Matrix4x4 matrix = GUI.matrix;
            float scale = BoardReferenceScale;
            GUI.matrix = matrix * Matrix4x4.Scale(new Vector3(scale, 1, 1));
            rect.x /= scale; rect.width /= scale;
            var shadow = new Color(BoardLetterEdge.r, BoardLetterEdge.g, BoardLetterEdge.b, .5f);
            Label(new Rect(rect.x, rect.y + edge * 1.9f, rect.width, rect.height), value, size, shadow, TextAnchor.MiddleCenter);
            foreach (var d in BoardEdgeDirs)
                Label(new Rect(rect.x + d.x * (edge + bold), rect.y + d.y * edge, rect.width, rect.height), value, size, BoardLetterEdge, TextAnchor.MiddleCenter);
            Color fill = ink ?? BoardLetter;
            Label(new Rect(rect.x - bold, rect.y, rect.width, rect.height), value, size, fill, TextAnchor.MiddleCenter);
            Label(new Rect(rect.x + bold, rect.y, rect.width, rect.height), value, size, fill, TextAnchor.MiddleCenter);
            GUI.matrix = matrix;
        }
        bool BoardControl(Rect r, string file, string icon, float[] iconSlot)
        {
            BoardArt(r, file, true);
            Rect glyph = BoardSlot(iconSlot);
            glyph.center = r.center;
            BoardArt(glyph, icon, true);
            // 작은 판에서 이웃 리롤 버튼을 덮지 않도록 위치표의 영역만 입력을 받는다.
            return Hit(r);
        }

        float DrawBoard(Rect area)
        {
            float sx = area.width / BoardWidth, sy = BoardScreenHeight / BoardHeight;
            Matrix4x4 screen = GUI.matrix;
            GUI.matrix = screen * Matrix4x4.TRS(area.position, Quaternion.identity, new Vector3(sx, sy, 1));
            bool prepare = run.Editable && !run.FortunePending && run.spun;
            bool afford = run.CanRoll(data), on = GUI.enabled;
            var frame = new Rect(0, 0, BoardWidth, BoardHeight);
            var layout = Layout;
            var files = layout.files;
            UpdateSpentBoard();
            Color boardColor = GUI.color;
            float shade = 1 - .68f * boardDim * boardDim * (3 - 2 * boardDim);
            GUI.color = new Color(boardColor.r * shade, boardColor.g * shade, boardColor.b * shade, boardColor.a);
            BoardArt(frame, layout.board.file);
            var counts = run.ResonanceCounts();
            for (int i = 0; i < run.hand.Length; i++)
            {
                int card = run.hand[i], stem = Stem(card), branch = Branch(card);
                bool lit = Resonates(card), yang = stem % 2 == 0;
                int same = lit ? counts[branch] : 0;
                var p = layout.pillars[i];
                Rect top = BoardTileRect(p, true), bottom = BoardTileRect(p, false), pill = BoardPillRect(p);
                GUI.enabled = on && prepare;
                // 원본의 갈색·남색 알약 질감을 그대로 사용하고 실제 음양에 따라 글자와 태극을 배치한다.
                ReferenceArt(pill, yang ? files.pillYang : files.pillYin);
                if (GUI.enabled && Hover(pill)) Outline(pill, Gold, 4, pill.height / 2);
                // 시안처럼 글자와 태극을 알약 가운데 쪽에 붙여 한 묶음("양 ☯" · "☯ 음")으로 둔다.
                float half = pill.width / 2, word = pill.width * .36f;
                Rect wordRect = new Rect(pill.center.x + (yang ? -.32f : .32f) * half - word / 2, pill.y - 1, word, pill.height);
                BoardLabel(wordRect, yang ? "양" : "음", 40);
                float mark = pill.height * .74f;
                Vector2 markCenter = new Vector2(pill.center.x + (yang ? .36f : -.36f) * half, pill.center.y);
                BoardArt(new Rect(markCenter.x - mark / 2, markCenter.y - mark / 2, mark, mark), "icon-taegeuk.png", true);
                if (Hit(pill))
                {
                    var before = (int[])run.hand.Clone();
                    if (run.Flip(i)) { StartTileFx(before, TileFx.Flip, i, 0, 0); StartTileFx(before, TileFx.Flip, i, 1, .05f); Save(); }
                }
                GUI.enabled = on && afford;
                bool moving = AnimatedTile(top, i, 0, card) | AnimatedTile(bottom, i, 1, card);
                // 한 칸 리롤은 칸을 눌러 실행한다. 이웃 칸과 겹치는 테두리 6px는 입력에서 뺀다.
                if (Hit(Grow(top, -6))) Reroll(i, Part.Stem);
                if (Hit(Grow(bottom, -6))) Reroll(i, Part.Branch);
                if (moving) { lit = false; same = 0; }
                // 공명한 기둥은 두 칸 모두, 마우스를 올린 칸은 그 칸만 테두리가 빛난다(2026-12-21 사용자 요청: 기둥 전체 말고 그 칸만).
                if (!moving)
                {
                    float pad = layout.glowPad, padX = pad * BoardReferenceScale;
                    bool hoverTop = GUI.enabled && Hover(Grow(top, -6)), hoverBottom = GUI.enabled && Hover(Grow(bottom, -6));
                    if (lit || hoverTop) ReferenceArt(new Rect(top.x - padX, top.y - pad, top.width + 2 * padX, top.height + 2 * pad), files.glow);
                    if (lit || hoverBottom) ReferenceArt(new Rect(bottom.x - padX, bottom.y - pad, bottom.width + 2 * padX, bottom.height + 2 * pad), files.glow);
                }
                // 원본처럼 공명은 두 칸 사이, 등급은 지지 칸 아래에 동시에 표시한다.
                if (lit)
                {
                    Rect tag = BoardAspectRect(p.resonance);
                    tag.y = (top.yMax + bottom.y) / 2 - tag.height / 2;
                    ReferenceArt(tag, files.resonance);
                    BoardLabel(tag, "✦ 공명", 32, new Color32(255, 215, 119, 255));
                }
                if (same >= 2)
                {
                    int tier = Mathf.Min(3, same - 1);
                    Rect tag = BoardAspectRect(p.tier);
                    tag.y = bottom.yMax - TierOverlap;
                    Color tone = tier == 1 ? (Color)new Color32(180, 235, 83, 255) : TierColor(branch, tier);
                    Color tint = GUI.color;
                    GUI.color = tint * tone;
                    ReferenceArt(tag, files.tier);
                    GUI.color = tint;
                    BoardLabel(tag, $"×{same} {TierNames[tier]}", 32, tone);
                }
                // 기둥 리롤 버튼은 시안 자리(지지 칸 아래), 기둥 가운데에 맞춘다.
                Rect columnButton = BoardSlot(p.button);
                columnButton.x = bottom.center.x - columnButton.width / 2;
                columnButton.y = ButtonTop;
                if (BoardControl(columnButton, files.button, "icon-column.png", p.columnIcon)) Reroll(i, Part.All);
                GUI.enabled = on;
            }
            var first = layout.pillars[0];
            Rect allButton = BoardSlot(layout.right.all);
            // 오른쪽 위 이름표("전체")는 없애고 전체 리롤 버튼만 음양 알약 줄 높이에 둔다(2026-12-21 사용자 요청).
            // 천간·지지 행 리롤은 각 행 칸의 가운데 높이.
            allButton.center = new Vector2(allButton.center.x, BoardPillRect(first).center.y);
            Rect stemButton = BoardSlot(layout.right.stems), branchButton = BoardSlot(layout.right.branches);
            stemButton.center = new Vector2(allButton.center.x, BoardTileRect(first, true).center.y);
            branchButton.center = new Vector2(allButton.center.x, BoardTileRect(first, false).center.y);
            GUI.enabled = on && afford;
            if (BoardControl(allButton, files.rightButton, "icon-reroll.png", layout.iconSlots.reroll)) Reroll(-1, Part.All);
            if (BoardControl(stemButton, files.rightButton, "icon-swap.png", layout.iconSlots.swapTop)) Reroll(-1, Part.Stem);
            if (BoardControl(branchButton, files.rightButton, "icon-swap.png", layout.iconSlots.swapBottom)) Reroll(-1, Part.Branch);
            GUI.enabled = on;
            GUI.color = boardColor;
            DrawSpentBoard(frame);
            GUI.matrix = screen;
            return area.y + BoardScreenHeight;
        }
        // ── 이미 소환한 명식(2026-12-21 사용자 요청): 소환한 뒤 다시 돌리기 전까지(돌리지 않은 채 라운드를 넘긴 명식도) 명식판 불이 꺼지듯
        //    전체가 어두워지고 가운데 '소환 완료' 딱지가 뜬다. 돌리면 다시 밝아진다. 어두워지고 밝아지는 데 약 0.3초. ──
        //    전투 뒤 명식판이 다시 올라올 때는 어두워지는 연출 없이 '소환 완료' 상태 그대로 올라온다(2026-12-21 사용자 요청).
        float boardDim;
        int boardDrawnFrame = -10;

        void UpdateSpentBoard()
        {
            bool spent = !run.spun;
            if (Event.current.type != EventType.Repaint) return;
            // 전투 중이거나 명식판을 한동안 그리지 않았다가 다시 그리면 바로 그 상태로
            if (!run.Editable || Time.frameCount - boardDrawnFrame > 2) boardDim = spent ? 1 : 0;
            else boardDim = Mathf.MoveTowards(boardDim, spent ? 1 : 0, Mathf.Min(Time.unscaledDeltaTime, .05f) / .3f);
            boardDrawnFrame = Time.frameCount;
        }

        void DrawSpentBoard(Rect frame)
        {
            if (boardDim <= 0) return;
            float k = boardDim * boardDim * (3 - 2 * boardDim);   // 부드럽게
            // 어둡기는 각 그림에 곱한다. 두루마리의 투명한 가장자리에 사각형을 덮지 않는다.
            var seal = new Rect(frame.center.x - 170, frame.center.y - 44, 340, 88);
            Fill(seal, new Color(.05f, .06f, .09f, .94f * k), 44);
            Outline(seal, new Color(Gold.r, Gold.g, Gold.b, .85f * k), 3, 44);
            Label(seal, "✓ 소환 완료", 40, new Color(Gold.r, Gold.g, Gold.b, k), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // ── 명령 줄(명식판 바로 밑, 2026-12-26 다시 짬): 정비 때 = 왼쪽 리롤 비용 칸 + 오른쪽 넓은 옻칠 버튼(처음 '돌리기 ◎n' → 누르면 '소환'),
        //    전투 중 = '배속' + ×1~×5 다섯 칸(누른 배속으로 바로). 일시정지는 전장 오른쪽 위 ㅣㅣ 버튼. ──
        void DrawBoardSide()
        {
            var row = CommandRow;
            if (run.Editable)
            {
                // 리롤 비용 칸: 돌리기 뒤에만 값(그때부터 무료 리롤이 주어진다). 무료가 남으면 "무료 n", 다 쓰면 다음 리롤 정수(모자라면 빨강).
                var tag = RerollTagRect;
                Fill(tag, new Color(0, 0, 0, .28f), 12);
                Outline(tag, new Color(Brass.r, Brass.g, Brass.b, .35f), 1, 12);
                Label(new Rect(tag.x, tag.y + 5, tag.width, 16), "리롤 비용", 12, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                var value = new Rect(tag.x, tag.y + 21, tag.width, tag.height - 24);
                if (run.spun)
                {
                    int freeLeft = run.FreeRollsLeft(data), cost = run.RollCost(data);
                    bool paid = freeLeft == 0, poor = paid && run.essence < cost;
                    Color tone = !paid ? new Color32(142, 224, 122, 255) : poor ? Warn : new Color32(206, 160, 255, 255);
                    if (paid) IconAmount(value, 3, cost.ToString(), 20, tone);
                    else Label(value, $"무료 {freeLeft}", 20, tone, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                else Label(value, "–", 20, new Color(1, 1, 1, .3f), TextAnchor.MiddleCenter, FontStyle.Bold);

                // 옻칠 버튼(2026-12-18 사용자 결정): 처음에는 '돌리기' + 금전 비용 → 누르면 명식판 전체가 새로 나오고 '소환'으로 바뀐다.
                // 소환하면 명식은 그대로 두고 다시 '돌리기'(오른 비용)로 돌아간다. 금전이 모자라면 바랜 색, 비용은 빨강. 빈손 소환 직후에는 덜덜 떨린다.
                var r = SummonRect;
                r.position += BombJitter();
                bool spin = !run.spun;
                bool can = spin ? run.CanSpin(data) : run.CanSummon(data), on = GUI.enabled;
                int price = run.SummonCost(data);
                LacquerFace(r, can && on, !spin && can);
                if (spin)
                {
                    text.fontSize = 24; text.fontStyle = FontStyle.Bold;
                    float tw = text.CalcSize(new GUIContent("돌리기")).x, pw = text.CalcSize(new GUIContent(price.ToString())).x;
                    float x = r.center.x - (tw + 18 + 20 + pw) / 2;
                    Label(new Rect(x, r.y, tw + 6, r.height), "돌리기", 24, can ? Paper : Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
                    GoldIcon(new Vector2(x + tw + 18 + 8, r.center.y), 9);
                    Label(new Rect(x + tw + 18 + 20, r.y, pw + 6, r.height), price.ToString(), 21, can ? Gold : Warn, TextAnchor.MiddleLeft, FontStyle.Bold);
                }
                else Label(r, "소환", 30, can ? Paper : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                GUI.enabled = on && can;
                bool pressed = Hit(r);
                GUI.enabled = on;
                if (pressed && spin)
                {
                    var before = (int[])run.hand.Clone();
                    if (run.Spin(data, Draw)) { SwapAll(before); Save(); }
                }
                else if (pressed)
                {
                    selected = -1; notice = "";
                    int firstId = run.nextId;
                    run.Summon(data, Draw);
                    // 새로 소환된 동물 모두에게 동시에 소환 연출을 건다.
                    float now = Time.unscaledTime;
                    foreach (var b in run.beasts.Where(b => b.id >= firstId)) summonFx[b.id] = now;
                    // 아무것도 소환하지 못하면(공명 없음) 소환 버튼에서 펑(2026-12-17 사용자 요청)
                    if (run.nextId == firstId) bombAt = now;
                    Save();
                }
                DrawSummonBomb(SummonRect);
            }
            else if (run.phase == Phase.Fight)
            {
                Label(new Rect(row.x, row.y, 64, row.height), "배속", 16, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                const float gap = 6;
                float x0 = row.x + 68, w = (row.xMax - x0 - gap * (MaxSpeed - 1)) / MaxSpeed;
                for (int s = 1; s <= MaxSpeed; s++)
                {
                    var b = new Rect(x0 + (s - 1) * (w + gap), row.y + 4, w, row.height - 8);
                    bool on = speed == s, over = !on && Hover(b);
                    Fill(b, BookCoverEdge, 12);
                    Fill(Grow(b, -2), on ? Lacquer : over ? Color.Lerp(TrayLeather, Color.white, .1f) : Color.Lerp(TrayLeather, Color.black, .2f), 10);
                    Outline(Grow(b, -2), on ? Gold : new Color(Brass.r, Brass.g, Brass.b, .3f), on ? 1.5f : 1, 10);
                    Label(b, $"×{s}", 20, on ? Paper : new Color(Cream.r, Cream.g, Cream.b, .7f), TextAnchor.MiddleCenter, FontStyle.Bold);
                    if (Hit(b)) speed = s;
                }
            }
        }

        // ── 라운드 시작: 몬스터가 들어오는 길 앞(전장 오른쪽, 음양 구분선 높이)에 원 안의 해골.
        //    소환을 마친 정비 단계에만 나온다. 진영 마리 수 제한을 넘으면 시작하지 않고 화면이 흔들리며 알림이 뜬다. ──
        Rect SkullRect(Rect area)
        {
            const float d = 68;
            float y = (float)data.LaneCenter(Center) * area.height;
            return new Rect(area.xMax - 30 - d, y - d / 2, d, d);
        }

        void DrawSkull(Rect area)
        {
            // 명식·정비 단계 모두(소환하지 않고도) 동물이 있으면 시작할 수 있다.
            if (!run.Editable || run.FortunePending || run.beasts.Count == 0) return;
            var r = SkullRect(area);
            // 업적 창이 덮으면 숨긴다(창 아래로 눌리지 않게).
            if (showAchievements && AchievementsPanel(area).Overlaps(r)) return;
            bool over = Hover(r);
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3);
            Fill(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), new Color(.91f, .34f, .28f, .15f + .2f * pulse), r.width / 2 + 6);
            Fill(r, over ? new Color(.22f, .08f, .08f, .96f) : new Color(.12f, .05f, .06f, .94f), r.width / 2);
            Outline(r, new Color(.91f, .40f, .32f, over ? 1 : .8f), 2.5f, r.width / 2);
            Label(r, "☠", 36, over ? Color.white : new Color(.96f, .88f, .84f), TextAnchor.MiddleCenter, FontStyle.Bold);
            // 전투 통계 창이 위에 열려 있으면 그 창을 누른 것으로 본다.
            if (showStats && StatsPanel(area).Overlaps(r)) return;
            if (!Hit(r)) return;
            if (run.CanFight(data) && run.Start(data))
            {
                selected = -1; dragging = -1; notice = ""; paused = false; elapsed = 0; Save();
            }
            else if (run.Editable && run.Unsummoned)
            {
                // 돌리고 소환하지 않음(2026-12-21 사용자 요청): 마리 수 초과처럼 화면이 흔들리고 짧은 알림
                Notify("⚠ 돌린 명식 · 소환 먼저", true);
                noticeShown = "";
                shakeAt = Time.unscaledTime;
            }
            else if (run.LaneCrowded(data))
            {
                // 진영 마리 수 초과(2026-12-15 사용자 요청): 화면 전체가 흔들리고 명식판 위에 2초 알림
                string crowded = "";
                for (int lane = 0; lane < 2; lane++)
                    if (run.LaneCount(lane) > run.LaneLimit(data)) crowded += (crowded == "" ? "" : " · ") + $"{LaneNames[lane]} {run.LaneCount(lane)}/{run.LaneLimit(data)}";
                Notify($"⚠ 마리 수 초과 · {crowded}", true);
                noticeShown = "";   // 같은 알림을 다시 눌러도 2초를 처음부터
                shakeAt = Time.unscaledTime;
            }
        }

        // ── 라이프를 잃은 순간(2026-12-17 사용자 요청): 적·보스를 흘려 라이프가 줄면 화면이 흔들리고 아주 살짝 붉게 번쩍인다. ──
        const float HurtTime = .6f;
        float hurtAt = -1;
        DefenseRun hurtRun;
        int hurtGate;

        void TrackHurt()
        {
            if (Event.current.type != EventType.Layout) return;
            // 다른 판을 불러왔으면 비교하지 않고 기준만 새로 잡는다.
            if (hurtRun != run) { hurtRun = run; hurtGate = run.gate; return; }
            if (run.gate < hurtGate) shakeAt = hurtAt = Time.unscaledTime;
            hurtGate = run.gate;
        }

        void DrawHurt()
        {
            if (hurtAt < 0 || Event.current.type != EventType.Repaint) return;
            float t = (Time.unscaledTime - hurtAt) / HurtTime;
            if (t >= 1) { hurtAt = -1; return; }
            float a = 1 - t * t;
            // 화면 전체는 아주 옅게, 가장자리는 조금 더 진하게(안쪽으로 갈수록 옅어지는 띠 여러 겹)
            Fill(new Rect(0, 0, Width, Height), new Color(.85f, .05f, .05f, .07f * a), 0);
            for (int k = 0; k < 5; k++)
            {
                float d = 14 + k * 14;
                var c = new Color(.85f, .05f, .05f, .05f * a);
                Fill(new Rect(0, 0, Width, d), c, 0);
                Fill(new Rect(0, Height - d, Width, d), c, 0);
                Fill(new Rect(0, d, d, Height - d * 2), c, 0);
                Fill(new Rect(Width - d, d, d, Height - d * 2), c, 0);
            }
        }

        // ── 빈손 소환 폭발(2026-12-17 사용자 요청): 소환 버튼 자리에서 섬광 → 충격파 고리 → 파편 → 연기가 피어오르며 사라진다. ──
        const float BombTime = 1.1f;
        float bombAt = -9;

        Vector2 BombJitter()
        {
            float t = Time.unscaledTime - bombAt;
            if (t < 0 || t > .35f) return Vector2.zero;
            float p = 5 * (1 - t / .35f);
            return new Vector2(Mathf.Sin(t * 90) * p, Mathf.Cos(t * 70) * p * .6f);
        }

        void DrawSummonBomb(Rect button)
        {
            float t = Time.unscaledTime - bombAt;
            if (t < 0 || t > BombTime || Event.current.type != EventType.Repaint) return;
            var c = button.center;
            // 1) 섬광: 흰 노랑 → 주황으로 부풀다 꺼진다
            if (t < .28f)
            {
                float k = t / .28f, rad = Mathf.Lerp(30, 78, k);
                Fill(new Rect(c.x - rad, c.y - rad, rad * 2, rad * 2), new Color(1, .62f, .18f, .55f * (1 - k)), rad);
                float core = Mathf.Lerp(26, 46, k);
                Fill(new Rect(c.x - core, c.y - core, core * 2, core * 2), new Color(1, .95f, .7f, .9f * (1 - k)), core);
            }
            // 2) 충격파 고리
            if (t < .5f)
            {
                float k = t / .5f, rad = Mathf.Lerp(40, 120, 1 - (1 - k) * (1 - k));
                Outline(new Rect(c.x - rad, c.y - rad, rad * 2, rad * 2), new Color(1, .8f, .45f, .7f * (1 - k)), 3 * (1 - k) + 1, rad);
            }
            // 3) 파편: 사방으로 튀고 아래로 떨어진다(불씨 주황 + 검댕 회색)
            for (int i = 0; i < 12; i++)
            {
                float ang = i * 30 * Mathf.Deg2Rad + (i % 3) * .21f, speed = 150 + (i * 37 % 5) * 28;
                float k = Mathf.Clamp01(t / .9f);
                if (k >= 1) continue;
                var p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * speed * t + new Vector2(0, 260 * t * t);
                float s = (i % 2 == 0 ? 6 : 4) * (1 - k * .6f);
                Color ember = i % 2 == 0 ? new Color(1, .55f + .1f * (i % 4), .15f, 1 - k) : new Color(.25f, .22f, .2f, 1 - k);
                Fill(new Rect(p.x - s / 2, p.y - s / 2, s, s), ember, i % 2 == 0 ? s / 2 : 1);
            }
            // 4) 연기: 회색 뭉게구름이 커지며 위로 피어오르다 흐려진다
            for (int i = 0; i < 7; i++)
            {
                float start = .08f + i * .03f;
                if (t < start) continue;
                float k = Mathf.Clamp01((t - start) / (BombTime - start));
                float ang = (i * 51 + 20) * Mathf.Deg2Rad;
                var p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * .6f) * (18 + 30 * k) + new Vector2(0, -40 * k);
                float rad = Mathf.Lerp(14, 34, k) * (i % 2 == 0 ? 1 : .8f);
                float g = .32f + .06f * (i % 3);
                Fill(new Rect(p.x - rad, p.y - rad, rad * 2, rad * 2), new Color(g, g * .95f, g * .9f, .55f * (1 - k)), rad);
            }
        }

        // ── 화면 흔들림: shakeAt부터 ShakeTime초 동안 전체 화면을 좌우로 떨다가 잦아든다. ──
        const float ShakeTime = .45f, ShakePower = 12;
        float shakeAt = -1;

        Vector2 ShakeOffset()
        {
            if (shakeAt < 0) return Vector2.zero;
            float t = Time.unscaledTime - shakeAt;
            if (t >= ShakeTime) { shakeAt = -1; return Vector2.zero; }
            float power = ShakePower * (1 - t / ShakeTime);
            return new Vector2(Mathf.Sin(t * 75) * power, Mathf.Cos(t * 55) * power * .4f);
        }

        // ── 강화 쪽(2026-12-26 장부 쪽으로 다시 짬): 위에 가진 정수 · 1회 효과, 그 밑 [등급] 카드 5장(새끼·성체·왕·영수·신수), [오행] 카드 5장(木火土金水).
        //    카드 = 이름 / 등급색 줄 / 가운데 옅은 큰 글자(등급 Ⅰ~Ⅳ·神, 오행 한자) 위에 강화 단계 +n과 지금 효과 / 아래 비용 알약(모자라면 빨강). ──
        void DrawUpgrades(Rect r)
        {
            EssenceIcon(new Vector2(r.x + 10, r.y + 13), 8);
            Label(new Rect(r.x + 24, r.y, 120, 26), run.essence.ToString(), 18, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(r.x + 140, r.y, r.width - 140, 26), $"1회 공격·체력 +{data.upgrade.attack}%", 12, Muted, TextAnchor.MiddleRight);
            const float gap = 8, head = 22;
            float w = (r.width - gap * 4) / 5, y = r.y + 36;
            float h = Mathf.Min(134, (r.yMax - y - 2 * head - 18) / 2);
            LedgerHeading(new Rect(r.x, y, r.width, head), "등급");
            y += head + 2;
            for (int stage = 0; stage < 4; stage++) UpgradeCell(new Rect(r.x + stage * (w + gap), y, w, h), stage, false);
            UpgradeCell(new Rect(r.x + 4 * (w + gap), y, w, h), 0, true);
            y += h + 12;
            LedgerHeading(new Rect(r.x, y, r.width, head), "오행");
            y += head + 2;
            for (int element = 0; element < 5; element++) ElementCell(new Rect(r.x + element * (w + gap), y, w, h), element);
        }

        // 카드 공통 틀. 누르면 true.
        bool UpgradeCardBox(Rect cell, Color tone, string name, string glyph, int done, int percent, int icon, int cost, bool afford)
        {
            bool on = GUI.enabled, ready = on && run.Editable && afford, lit = ready || done > 0;
            GUI.enabled = ready;
            bool over = ready && Hover(cell);
            Fill(cell, over ? new Color(tone.r * .25f + .06f, tone.g * .25f + .07f, tone.b * .25f + .09f, .97f) : CellFill(false), 9);
            Outline(cell, ready ? new Color(tone.r, tone.g, tone.b, over ? 1 : .75f) : new Color(1, 1, 1, .12f), ready ? 1.5f : 1, 9);
            Label(new Rect(cell.x + 4, cell.y + 6, cell.width - 8, 20), name, FitSize(name, 15, cell.width - 8, FontStyle.Bold), lit ? tone : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            Block(new Rect(cell.x + 10, cell.y + 28, cell.width - 20, 2), new Color(tone.r, tone.g, tone.b, lit ? .55f : .15f));
            var mid = new Rect(cell.x, cell.y + 32, cell.width, cell.height - 32 - 30);
            Label(mid, glyph, Mathf.RoundToInt(Mathf.Min(mid.height, cell.width) * .7f), new Color(tone.r, tone.g, tone.b, lit ? .22f : .1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(mid.x, mid.center.y - 22, mid.width, 28), done > 0 ? $"+{done}" : "–", 24, done > 0 ? Paper : new Color(1, 1, 1, .3f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(mid.x, mid.center.y + 6, mid.width, 18), $"공·체 +{percent}%", 12, done > 0 ? Cream : Muted, TextAnchor.MiddleCenter);
            var pill = new Rect(cell.x + 6, cell.yMax - 26, cell.width - 12, 20);
            Fill(pill, ready ? new Color(tone.r * .45f, tone.g * .45f, tone.b * .45f, .9f) : new Color(0, 0, 0, .35f), 10);
            IconAmount(pill, icon, cost.ToString(), 13, ready ? Color.white : run.Editable && on ? Warn : Muted);
            bool hit = Hit(cell);
            GUI.enabled = on;
            return hit;
        }

        // 정수 오행 업그레이드 카드
        void ElementCell(Rect cell, int element)
        {
            int cost = run.ElementUpgradeCost(element, data), done = run.elementUpgrades[element];
            Color tone = Color.Lerp(Tones[element], Color.white, .25f);
            string name = "목화토금수"[element].ToString();
            if (UpgradeCardBox(cell, tone, name, "木火土金水"[element].ToString(), done, done * data.upgrade.attack, 3, cost, run.essence >= cost)
                && run.UpgradeElement(element, data))
            {
                Save();
                done++;
                Notify($"{name} 오행 업그레이드 +{done}: {name} 동물 공격·체력 +{done * data.upgrade.attack}%", false);
            }
        }

        // 등급 업그레이드 카드(새끼·성체·왕·영수, special이면 신수 한 칸). 2026-12-21부터 정수로 산다.
        void UpgradeCell(Rect cell, int stage, bool special)
        {
            int cost = run.UpgradeCost(stage, special, data);
            int done = (special ? run.specialUpgrades : run.upgrades)[stage];
            string name = special ? "신수" : TierNames[stage];
            Color tone = special ? SpecialTierColors[DivineTier] : BasicTierColors[stage];
            if (UpgradeCardBox(cell, tone, name, special ? "神" : "ⅠⅡⅢⅣ"[stage].ToString(), done, done * data.upgrade.attack, 3, cost, run.essence >= cost) && run.Upgrade(stage, special, data))
            {
                Save();
                done++;
                Notify($"{name} 업그레이드 +{done}: 공격·체력 +{done * data.upgrade.attack}%", false);
            }
        }

        // 굵은 테두리와 바깥 번짐으로 칸을 강조한다.
        static void Glow(Rect r, Color c)
        {
            Outline(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(c.r, c.g, c.b, .35f), 3, 9);
            Outline(r, c, 3, 6);
        }

        void Reroll(int column, Part part)
        {
            var before = (int[])run.hand.Clone();
            if (!run.Roll(column, part, data, Draw)) return;
            if (column >= 0 && part != Part.All) StartTileFx(before, TileFx.Swap, column, part == Part.Stem ? 0 : 1, 0);
            else if (column >= 0) { StartTileFx(before, TileFx.Rise, column, 1, 0); StartTileFx(before, TileFx.Rise, column, 0, 0); }
            else if (part != Part.All) for (int i = 0; i < before.Length; i++) StartTileFx(before, TileFx.Swipe, i, part == Part.Stem ? 0 : 1, 0);
            else SwapAll(before);
            Save();
        }

        // 전체가 바뀔 때(전체 리롤·돌리기): 여덟 칸이 오른쪽 기둥부터 차례로 굴러 들어온다.
        void SwapAll(int[] before)
        {
            for (int i = 0; i < before.Length; i++)
                for (int row = 0; row < 2; row++) StartTileFx(before, TileFx.Swap, i, row, (before.Length - 1 - i) * .06f + row * .03f);
        }

        // ── 명식 칸 연출(2026-12-18 사용자 요청) ──
        //   Swipe(천간·지지 행 리롤): 새 줄이 명식판 오른쪽 바깥에서 '촥' 밀고 들어오고 예전 줄은 왼쪽 바깥으로 밀려난다(명식판 안에서만 보임).
        //   Rise(기둥 리롤): 세로 방향, 새 기둥이 명식판 아래 바깥에서 올라오고 예전 기둥은 위로 밀려난다.
        //   Swap(한 칸·전체 리롤, 돌리기): 굴러온 돌이 박힌 돌을 빼내듯 새 칸은 오른쪽 위에서, 예전 칸은 왼쪽 위로.
        //     곧은 대각선이 아니라 칸 양옆에 사분원이 하나씩 있다고 보고 그 호를 따라 휘어 들어오고 나가며, 호의 각도만큼 칸도 기울어진다.
        //   Flip(음양 전환): 칸이 세로축으로 뒤집히며(빛이 왼쪽 → 오른쪽으로 지나감) 반쯤에서 새 칸으로 바뀐다.
        enum TileFx { None, Swipe, Swap, Flip, Rise }
        const float SwipeTime = .26f, SwapTime = .46f, FlipTime = .38f;
        // Swap 사분원 반지름과 칸이 가장 많이 기우는 각도
        const float SwapRadius = 130, SwapTilt = 34;
        readonly TileFx[] tileFx = new TileFx[8];
        readonly float[] tileFxAt = new float[8];
        readonly int[] tileFxOld = new int[8];
        // 칸 연출에서 Fill·Outline·Block·DrawTexture에 곱하는 투명도(GUI.color가 닿지 않는 그리기용)
        static float Fade = 1;
        // 칸을 돌려 그리는 동안에는 BoardTile의 줄무늬(클립을 씀)를 건너뛴다(돌린 행렬에서는 클립이 어긋난다).
        static bool PlainTile;

        void StartTileFx(int[] before, TileFx fx, int column, int row, float delay)
        {
            int k = column * 2 + row;
            if (k < 0 || k >= tileFx.Length) return;
            tileFx[k] = fx;
            tileFxAt[k] = Time.unscaledTime + delay;
            tileFxOld[k] = before[column];
        }

        // 연출 중 이동한 칸에도 조립표의 글자·동물 위치를 같은 비율로 옮긴다.
        static Rect TileSlot(Rect tile, Rect original, float[] slot)
        {
            float sx = tile.width / original.width, sy = tile.height / original.height;
            return new Rect(tile.x + (slot[0] - original.x) * sx, tile.y + (slot[1] - original.y) * sy, slot[2] * sx, slot[3] * sy);
        }
        static readonly Color[] ReferenceInk = {
            new Color32(194, 237, 192, 255), new Color32(246, 185, 182, 255),
            new Color32(237, 236, 232, 255), new Color32(255, 222, 123, 255), new Color32(178, 222, 250, 255)
        };
        // 글자·동물은 원본에서 잰 사각형을 사용한다. 리롤·뒤집기 중에도 같은 비율로 함께 움직인다.
        void TileFace(Rect r, int row, int card, int column)
        {
            bool stemRow = row == 0;
            int index = stemRow ? Stem(card) : Branch(card);
            int element = stemRow ? StemElement(card) : BranchElements[index];
            bool yang = index % 2 == 0;
            ReferenceArt(r, "tile-" + BoardElements[element] + (yang ? "-yang.png" : "-yin.png"));
            var p = Layout.pillars[column];
            Rect original = BoardSlot(stemRow ? p.top : p.bottom);
            Color ink = ReferenceInk[element];
            BoardLabel(TileSlot(r, original, stemRow ? p.elementTopText : p.elementBottomText), "木火土金水"[element].ToString(), 30, ink);
            if (stemRow)
            {
                BoardLabel(TileSlot(r, original, p.stemText), Stems[index].ToString(), 94, ink);
                BoardLabel(TileSlot(r, original, p.stemNameText), StemNames[index].ToString(), 40, ink);
                return;
            }
            BoardLabel(TileSlot(r, original, p.branchText), Branches[index].ToString(), 94, ink);
            BoardLabel(TileSlot(r, original, p.nameText), $"{BranchNames[index]} · {AnimalNames[index]}", 34, ink);
            // 칸 글자는 테두리에 닿지 않게 한자 94·이름 40/34·오행 30(2026-12-26 사용자 요청: 112는 답답함), 동물 그림은 약 12% 키운다.
            Rect animal = TileSlot(r, original, p.animal);
            BoardArt(new Rect(animal.center.x - animal.width * .56f, animal.y, animal.width * 1.12f, animal.height), "animal-" + BoardAnimals[index] + ".png", true);
        }
        // 투명도 alpha로 칸 내용을 그린다(글자·그림은 GUI.color, 바탕은 Fade).
        void FadedFace(Rect r, int row, int card, float alpha, int column)
        {
            if (alpha <= .01f) return;
            Color color = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * alpha);
            Fade = alpha;
            TileFace(r, row, card, column);
            Fade = 1;
            GUI.color = color;
        }

        // 칸을 offset만큼 옮기고 가운데를 축으로 angle도 기울여 투명도 alpha로 그린다.
        void TiltedFace(Rect r, int row, int card, float alpha, Vector2 offset, float angle, int column)
        {
            if (alpha <= .01f) return;
            var moved = new Rect(r.x + offset.x, r.y + offset.y, r.width, r.height);
            Matrix4x4 matrix = GUI.matrix;
            var axis = moved.center;
            GUI.matrix = matrix * Matrix4x4.TRS(axis, Quaternion.Euler(0, 0, angle), Vector3.one) * Matrix4x4.TRS(-axis, Quaternion.identity, Vector3.one);
            clipDepth++;
            PlainTile = Mathf.Abs(angle) > .5f;
            FadedFace(moved, row, card, alpha, column);
            PlainTile = false;
            clipDepth--;
            GUI.matrix = matrix;
        }

        // 칸을 그린다. 연출 중이면 true.
        bool AnimatedTile(Rect r, int column, int row, int card)
        {
            int k = column * 2 + row;
            var fx = tileFx[k];
            if (fx == TileFx.None) { TileFace(r, row, card, column); return false; }
            float time = fx == TileFx.Swipe || fx == TileFx.Rise ? SwipeTime : fx == TileFx.Swap ? SwapTime : FlipTime;
            float p = (Time.unscaledTime - tileFxAt[k]) / time;
            int old = tileFxOld[k];
            if (p >= 1) { tileFx[k] = TileFx.None; TileFace(r, row, card, column); return false; }
            if (p < 0) { TileFace(r, row, old, column); return true; }
            if (Event.current.type != EventType.Repaint) return true;
            float e = 1 - (1 - p) * (1 - p) * (1 - p);   // 처음 빠르고 끝에 느리게
            if (fx == TileFx.Swipe || fx == TileFx.Rise)
            {
                // 명식판 안에서만 보이게 자른다. 새 칸은 명식판 바로 바깥(행: 오른쪽, 기둥: 아래)에서 출발해 한 줄이 통째로 밀려 들어온다.
                bool across = fx == TileFx.Swipe;
                BeginClipAt(new Rect(0, 0, BoardWidth, BoardHeight));
                clipDepth++;
                float travel = across ? BoardWidth : BoardHeight;
                var dir = across ? new Vector2(1, 0) : new Vector2(0, 1);
                Vector2 oldAt = r.position - dir * travel * e, newAt = r.position + dir * travel * (1 - e);
                TileFace(new Rect(oldAt, r.size), row, old, column);
                TileFace(new Rect(newAt, r.size), row, card, column);
                // 새 칸 앞머리를 따라가는 빛줄기
                if (across)
                {
                    Fill(new Rect(newAt.x - 6, newAt.y, 12, r.height), new Color(1, .95f, .8f, .55f * (1 - p)), 0);
                    Fill(new Rect(newAt.x, newAt.y, 40, r.height), new Color(1, .9f, .6f, .18f * (1 - p)), 0);
                }
                else
                {
                    Fill(new Rect(newAt.x, newAt.y - 5, r.width, 10), new Color(1, .95f, .8f, .55f * (1 - p)), 0);
                    Fill(new Rect(newAt.x, newAt.y, r.width, 34), new Color(1, .9f, .6f, .18f * (1 - p)), 0);
                }
                clipDepth--;
                EndClipAt();
            }
            else if (fx == TileFx.Swap)
            {
                const float R = SwapRadius;
                // 예전 칸: 칸 왼쪽 사분원(중심 = 칸 왼쪽 R)을 따라 위로 떠올랐다가 왼쪽으로 휘어 나가며, 진행 방향으로 기울고 흐려진다.
                float a = Mathf.Clamp01(p / .7f), go = a * a;
                float phi = go * Mathf.PI / 2;
                TiltedFace(r, row, old, 1 - go, new Vector2(-R + R * Mathf.Cos(phi), -R * Mathf.Sin(phi)), -SwapTilt * go, column);
                // 새 칸: 칸 오른쪽 사분원(중심 = 칸 오른쪽 R)을 따라 오른쪽 위에서 왼쪽으로 휘어 내려와 박히며, 기울기가 0으로 돌아온다.
                float b = Mathf.Clamp01((p - .12f) / .88f);
                if (p >= .12f)
                {
                    float s = 1 - (1 - b) * (1 - b) * (1 - b);
                    float theta = (Mathf.PI / 2) * (1 + s);
                    TiltedFace(r, row, card, Mathf.Clamp01(b * 3), new Vector2(R + R * Mathf.Cos(theta), -R * Mathf.Sin(theta)), SwapTilt * (1 - s), column);
                    // 자리에 들어오는 순간 테두리 번쩍
                    if (b > .8f) Outline(r, new Color(1, .92f, .7f, (1 - b) * 5), 3, 9);
                }
            }
            else
            {
                // 세로축으로 뒤집기: 앞 절반은 예전 칸이 좁아지고, 뒤 절반은 새 칸이 넓어진다.
                bool first = p < .5f;
                float sx = Mathf.Abs(Mathf.Cos(p * Mathf.PI));
                Matrix4x4 matrix = GUI.matrix;
                var axis = r.center;
                GUI.matrix = matrix * Matrix4x4.TRS(axis, Quaternion.identity, new Vector3(Mathf.Max(.02f, sx), 1, 1)) * Matrix4x4.TRS(-axis, Quaternion.identity, Vector3.one);
                clipDepth++;
                TileFace(r, row, first ? old : card, column);
                // 기울어진 면의 그늘과 왼쪽 → 오른쪽으로 지나가는 빛
                Fill(r, new Color(0, 0, 0, .45f * (1 - sx)), 9);
                float sweep = Mathf.Lerp(-30, r.width + 30, p);
                Fill(new Rect(r.x + sweep - 15, r.y, 30, r.height), new Color(1, 1, 1, .22f * Mathf.Sin(p * Mathf.PI)), 0);
                clipDepth--;
                GUI.matrix = matrix;
            }
            return true;
        }

        // 명식 칸 바탕색: 양은 오행 색, 음은 남색 쪽으로 어둡게
        static Color TileTone(int element, bool yang) =>
            yang ? TileTones[element] : Color.Lerp(TileTones[element], new Color32(16, 22, 30, 255), .58f);

        static Color HanjaTone(int element, bool yang) =>
            Color.Lerp(TileTones[element], Color.white, yang ? .52f : .36f);

        // 우리 코드가 연 클립(BeginClipAt)의 누적 위치. 행렬로 돌리는 그림(BoardTile 줄무늬)은 회전축에 이 값을 더해야 클립 안에서도 제자리에 그려진다.
        static Vector2 ClipShift;
        static readonly Stack<Vector2> clipStack = new Stack<Vector2>();
        static void BeginClipAt(Rect r) { GUI.BeginClip(r); clipStack.Push(ClipShift); ClipShift += r.position; }
        static void EndClipAt() { GUI.EndClip(); ClipShift = clipStack.Count > 0 ? clipStack.Pop() : Vector2.zero; }

        // 명식 칸: 세로 그라데이션 + 바깥·안쪽 얇은 테두리 + 오른쪽 위 사선 줄무늬 (+천간 칸은 오른쪽 아래 물결무늬)
        static void BoardTile(Rect r, int element, bool yang, bool waves)
        {
            Color c = TileTone(element, yang);
            Fill(r, c, 9, Vertical);
            if (Event.current.type == EventType.Repaint && !PlainTile)
            {
                GUI.BeginClip(r);
                // 사선 줄무늬(가운데 어두운 띠와 양옆 밝은 선)
                Matrix4x4 old = GUI.matrix;
                var pivot = new Vector2(r.width - 34, 34);
                // 클립 안 좌표에 클립 위치(r)를 더한 점을 축으로 기존 행렬 안쪽에서 돌린다(RotateAroundPivot은 배율이 있으면 어긋남).
                var axis = ClipShift + r.position + pivot;
                GUI.matrix = old * Matrix4x4.TRS(axis, Quaternion.Euler(0, 0, 45), Vector3.one) * Matrix4x4.TRS(-axis, Quaternion.identity, Vector3.one);
                Block(new Rect(pivot.x - 80, pivot.y - 7, 160, 14), new Color(0, 0, 0, .22f));
                Block(new Rect(pivot.x - 80, pivot.y - 13, 160, 2), new Color(1, 1, 1, .10f));
                Block(new Rect(pivot.x - 80, pivot.y + 11, 160, 2), new Color(1, 1, 1, .10f));
                GUI.matrix = old;
                if (waves)
                    for (int k = 0; k < 3; k++)
                    {
                        float radius = 26 + k * 16;
                        var center = new Vector2(r.width - 62, r.height + 4);
                        Outline(new Rect(center.x - radius, center.y - radius, radius * 2, radius * 2), new Color(1, 1, 1, .07f), 2, radius);
                    }
                GUI.EndClip();
            }
            Outline(new Rect(r.x + 9, r.y + 9, r.width - 18, r.height - 18), new Color(1, 1, 1, .13f), 1.2f, 5);
            Outline(r, new Color(1, 1, 1, .14f), 1.5f, 9);
        }

        // 오른쪽 위 오행 배지(오행 색 바탕 + 흰 한자)
        void Badge(Rect tile, int element)
        {
            var badge = new Rect(tile.xMax - 44, tile.y + 13, 30, 30);
            Fill(badge, Color.Lerp(TileTones[element], Color.black, .15f), 4);
            Outline(badge, new Color(1, 1, 1, .55f), 1.5f, 4);
            Label(badge, "木火土金水"[element].ToString(), 21, Color.white, TextAnchor.MiddleCenter);
        }

        bool Icon(Rect r, string glyph, int size) => Icon(r, glyph, size, Muted);

        bool Icon(Rect r, string glyph, int size, Color normal)
        {
            Label(r, glyph, size, !GUI.enabled ? new Color(1, 1, 1, .18f) : Hover(r) ? Gold : normal, TextAnchor.MiddleCenter);
            return Hit(r);
        }

        bool Wide(Rect r, string caption, bool primary)
        {
            bool over = Hover(r);
            Color fill = primary ? (over ? new Color32(245, 219, 160, 255) : new Color32(228, 199, 135, 255)) : new Color32(30, 44, 46, 255);
            if (!GUI.enabled) fill = new Color32(70, 72, 66, 255);
            Fill(r, fill, 9, Vertical);
            Outline(r, primary ? (Color)new Color32(176, 140, 80, 255) : over ? Gold : Line, 1.5f, 9);
            Label(r, caption, 36, primary ? (Color)new Color32(42, 33, 20, 255) : Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            return Hit(r);
        }

        // 위(밝음) → 아래(어두움) 세로 그라데이션
        static Texture2D Vertical
        {
            get
            {
                if (vertical != null) return vertical;
                vertical = new Texture2D(1, 2, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                vertical.SetPixels(new[] { new Color(.74f, .74f, .74f), Color.white });
                vertical.Apply();
                return vertical;
            }
        }

        static void Fill(Rect r, Color c, float radius, Texture texture = null)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(r, texture ? texture : Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(c.r, c.g, c.b, c.a * Fade), 0, radius);
        }

        static void Outline(Rect r, Color c, float width, float radius)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(c.r, c.g, c.b, c.a * Fade), width, radius);
        }

        static bool Hover(Rect r) => GUI.enabled && r.Contains(Event.current.mousePosition);
        static bool Hit(Rect r) => GUI.Button(r, GUIContent.none, GUIStyle.none);

        void DrawCodex()
        {
            int total = 12 + data.divine.Length + data.seasonal.Length + data.spirits.Length;
            var r = new Rect((Width - 910) / 2, 100, 910, 590);   // 화면 가운데
            Block(r, Ink);
            Label(new Rect(r.x + 24, 110, 500, 45), "수호수 도감", 29, Gold);
            if (Click(new Rect(r.x + 794, 119, 98, 32), "닫기")) codex = false;
            // 도감 창 밖을 누르면 닫는다(2026-12-21 사용자 요청: 아무 곳이나 누르면 창이 닫히게).
            if (Event.current.type == EventType.MouseDown && !r.Contains(Event.current.mousePosition)) { codex = false; Event.current.Use(); }
            scroll = GUI.BeginScrollView(new Rect(r.x + 24, 164, 865, 502), scroll, new Rect(0, 0, 836, total * 78));
            clipDepth++;
            for (int i = 0; i < total; i++)
            {
                int species = i < 12 + data.divine.Length + data.seasonal.Length ? i : 20 + i - (12 + data.divine.Length + data.seasonal.Length);
                var unit = data.UnitAt(species);
                int y = i * 78;
                var box = new Rect(9, y + 4, 64, 64);
                if (!Paint(box, ArtPath(species, 1))) Placeholder(box, unit.name.Substring(0, 1), Tones[data.ElementOf(species)]);
                string head = (species < 12 ? AnimalNames[species] + " · " + unit.name : unit.name) + " · " + unit.role;
                Label(new Rect(84, y + 5, 730, 28), $"{head}   /   {"목화토금수"[data.ElementOf(species)]}   /   {unit.skill.name}", 18, Gold);
                Label(new Rect(84, y + 34, 730, 26), unit.skill.desc, 15, Paper);
            }
            clipDepth--;
            GUI.EndScrollView();
        }

        void DrawReset()
        {
            float left = (Width - 420) / 2;   // 화면 가운데
            Block(new Rect(left, 281, 420, 185), Ink);
            Label(new Rect(left + 20, 295, 380, 58), "현재 원정 기록을 지우고 새로 시작할까요?", 19, Paper, TextAnchor.MiddleCenter);
            if (Click(new Rect(left + 30, 376, 170, 44), "취소")) confirmReset = false;
            if (Click(new Rect(left + 220, 376, 170, 44), "새 원정 시작"))
            {
                RestartRun();
            }
        }

        bool confirmRestart;

        // 같은 맵으로 새로 시작: 저장을 지우고 다시 읽으면 새 판(원정이면 띠 동물 새끼 선물까지)
        void RestartRun()
        {
            PlayerPrefs.DeleteKey(practicing ? PracticeKey : SaveKey);
            int keepMap = run.map;
            run = LoadRun(practicing ? PracticeKey : SaveKey); run.map = keepMap; ResetBeastFx(!practicing); paused = false; selected = dragging = -1; elapsed = 0; confirmReset = false; notice = ""; Save();
        }

        // Resources/Art 텍스처 캐시. 없는 그림은 null로 기억한다.
        Texture2D Load(string resource)
        {
            if (!textures.TryGetValue(resource, out var texture))
                textures[resource] = texture = Resources.Load<Texture2D>("Art/" + resource);
            return texture;
        }

        // 그림이 없으면 false를 돌려준다(자리표시 그림을 그리도록).
        // 십이지 그림(새끼·성체·왕·영수)과 신수 그림(rok, 2026-12-14)은 왼쪽을 보고 그려져 있다.
        static bool FacesLeft(string resource) => CanvasArt(resource);

        bool Paint(Rect rect, string resource, ScaleMode mode = ScaleMode.ScaleToFit)
        {
            // 왼쪽을 보는 캔버스 그림은 그림이 있는 부분만 비율을 유지해 맞추고 좌우를 뒤집어 오른쪽(적 방향)을 보게 한다.
            if (CanvasArt(resource)) return DrawArt(rect, resource, GUI.color);
            var texture = Load(resource);
            if (texture == null) return false;
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(rect, texture, mode);
            return true;
        }

        // ── 선명한 글씨: GUI.matrix로 축소·확대하면 글자 그림이 같이 늘어나 흐려진다.
        //    그래서 행렬의 배율만큼 글자 크기를 바꿔 실제 화면 픽셀 크기로 그린다. 그룹(BeginGroup/ScrollView) 안에서는 쓰지 않는다. ──
        int clipDepth;

        // 클립(BeginClipAt) 안에서도 행렬을 바꾸지 않는다: 클립 안에서 배율을 바꿔 그리면 글자가 밀리거나 사라진다(2026-12-15 생년월일 돌림판).
        float TextScale() => clipDepth == 0 && clipStack.Count == 0 ? GUI.matrix.lossyScale.x : 1;

        static Rect Unscaled(Rect rect, float s) => new Rect(rect.x * s, rect.y * s, rect.width * s, rect.height * s);

        bool Click(Rect rect, string value)
        {
            float s = TextScale();
            if (Mathf.Abs(s - 1) < .01f) return GUI.Button(rect, value, button);
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.Scale(new Vector3(1 / s, 1 / s, 1));
            button.fontSize = Mathf.Max(1, Mathf.RoundToInt(15 * s));
            bool hit = GUI.Button(Unscaled(rect, s), value, button);
            button.fontSize = 15;
            GUI.matrix = old;
            return hit;
        }

        // 글꼴 굵기: 주아는 굵은 글꼴이라 Unity가 덧그리는 Bold를 쓰지 않는다(2026-12-21 사용자 요청: 작은 글씨가 뭉개짐). style 인자는 남겨 두되 무시한다.
        void Label(Rect rect, string value, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal, bool wrap = false)
        {
            text.fontStyle = FontStyle.Normal;
            text.normal.textColor = color;
            text.alignment = anchor;
            text.wordWrap = wrap;
            SharpLabel(rect, value, text, size);
        }

        // 글자 크기를 화면 배율만큼 바꿔 실제 화면 픽셀 크기로 그린다.
        void SharpLabel(Rect rect, string value, GUIStyle style, int size)
        {
            float s = TextScale();
            if (Mathf.Abs(s - 1) < .01f)
            {
                style.fontSize = size;
                GUI.Label(rect, value, style);
                return;
            }
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.Scale(new Vector3(1 / s, 1 / s, 1));
            style.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * s));
            GUI.Label(Unscaled(rect, s), value, style);
            style.fontSize = size;
            GUI.matrix = old;
        }

        static void Block(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * Fade);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Meter(Rect rect, float ratio, Color color)
        {
            Block(rect, Ink);
            rect.width *= Mathf.Clamp01(ratio);
            Block(rect, color);
        }
    }
}
