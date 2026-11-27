using System.Collections.Generic;
using UnityEngine;
using static Cheonmyeongrok.DefenseRun;

namespace Cheonmyeongrok
{
    public sealed class Sanctuary : MonoBehaviour
    {
        const string SaveKey = "Cheonmyeongrok.Unity.Defense.v1";
        const float Width = 1360, Height = 800;
        static readonly string[] Pillars = { "연주", "월주", "일주", "시주" };
        static readonly string[] Chapters = { "청솔 고개", "붉은 안개길", "달그늘 협곡", "천명 산문" };
        static readonly string[] PhaseNames = { "준비", "전투 중", "방어 성공", "원정 승리", "산문 함락" };
        static readonly Color Gold = new Color32(234, 201, 130, 255);
        static readonly Color Ink = new Color32(14, 24, 27, 255);
        static readonly Color Paper = new Color32(243, 232, 206, 255);
        static readonly Color[] Tones = { new Color32(70,140,95,255), new Color32(176,84,68,255), new Color32(156,131,88,255), new Color32(124,138,154,255), new Color32(66,111,160,255) };

        readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        DefenseData data;
        DefenseRun run;
        GUIStyle text, button;
        double elapsed;
        int speed = 1;
        int selected = -1;
        bool paused, codex, confirmReset;
        Vector2 scroll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindAnyObjectByType<Sanctuary>() == null) new GameObject("Cheonmyeongrok").AddComponent<Sanctuary>();
        }

        void Awake()
        {
            data = JsonUtility.FromJson<DefenseData>(Resources.Load<TextAsset>("DefenseData").text);
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try { run = JsonUtility.FromJson<DefenseRun>(PlayerPrefs.GetString(SaveKey)); }
                catch (System.ArgumentException) { run = null; }
            }
            if (run?.hand == null || run.hand.Length != 4 || run.formation == null)
                run = New(data, Draw);
            Application.targetFrameRate = 60;
        }

        static int Draw(int count) => Random.Range(0, count);

        void Update()
        {
            if (paused || codex || confirmReset || run.phase != Phase.Fight) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, .25f) * speed;
            while (elapsed >= data.tick && run.phase == Phase.Fight)
            {
                elapsed -= data.tick;
                run.Tick(data);
                if (run.tickCount % 10 == 0 || run.phase != Phase.Fight) Save();
            }
        }

        void OnApplicationPause(bool suspending) { if (suspending) Save(); }
        void OnApplicationQuit() => Save();

        void Save()
        {
            if (run == null) return;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(run));
            PlayerPrefs.Save();
        }

        void OnGUI()
        {
            if (run == null) return;
            if (text == null)
            {
                var font = Resources.Load<Font>("Cheonmyeongrok");
                text = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleLeft, richText = true };
                button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 16 };
            }
            float scale = Mathf.Min(Screen.width / Width, Screen.height / Height);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - Width * scale) / 2, (Screen.height - Height * scale) / 2),
                Quaternion.identity, new Vector3(scale, scale, 1));
            Block(new Rect(0, 0, Width, Height), Ink);
            Label(new Rect(25, 13, 380, 54), "천명록  天命錄", 34, Gold);
            Label(new Rect(377, 20, 425, 40), "산문 방어전  /  " + Chapters[(run.wave - 1) / 5], 23, Paper);
            if (Click(new Rect(1030, 24, 148, 35), "수호수 도감")) { codex = !codex; confirmReset = false; }
            if (Click(new Rect(1188, 24, 145, 35), "새 원정")) { confirmReset = !confirmReset; codex = false; }
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !codex && !confirmReset;
            DrawField(new Rect(25, 78, 650, 550));
            DrawBoard(new Rect(695, 78, 640, 690));
            DrawStatus();
            GUI.enabled = enabled;
            if (codex) DrawCodex();
            if (confirmReset) DrawReset();
        }

        void DrawField(Rect area)
        {
            GUI.BeginGroup(area);
            var r = new Rect(0, 0, area.width, area.height);
            Paint(r, "battlefield", ScaleMode.ScaleAndCrop);
            Block(r, new Color(0, .04f, .06f, .12f));
            Block(new Rect(0, 0, area.width, 92), new Color(.03f, .07f, .08f, .92f));
            Label(new Rect(17, 10, 395, 42), $"웨이브 {run.wave} / {data.waves}   ·   {PhaseNames[(int)run.phase]}", 25, Gold);
            Label(new Rect(17, 53, area.width - 34, 30), $"양문 {run.gates[0]} / 50      음문 {run.gates[1]} / 50      이번 웨이브 처치 {run.defeated} / {run.EncounterCount}", 17, Paper);
            if (run.wave % 5 == 0) Label(new Rect(area.width - 185, 51, 170, 33), "수문장 출현", 18, Gold);
            Block(new Rect(1, 344, area.width - 2, 2), new Color(.92f, .79f, .51f, .45f));
            Label(new Rect(12, 99, 60, 28), "양진", 16, Gold);
            Label(new Rect(12, 346, 60, 28), "음진", 16, Gold);

            for (int slot = 0; slot < run.formation.Length; slot++)
            {
                int species = run.formation[slot];
                int count = run.cubs[species] + run.adults[species];
                if (run.phase == Phase.Prepare)
                {
                    var point = PointAt(slot, area);
                    if (count > 0) DrawAlly(point, species, count, 1);
                    if (Click(new Rect(point.x - 28, point.y + 23, 56, 23), slot == selected ? "선택" : AnimalNames[species]))
                    {
                        if (selected < 0) selected = slot;
                        else { if (run.Swap(selected, slot)) Save(); selected = -1; }
                    }
                }
            }
            if (run.phase != Phase.Prepare)
            {
                foreach (var ally in run.allies)
                    DrawAlly(PointAt(ally.slot, area), ally.species, ally.count, (float)(ally.hp / ally.maxHp));
                foreach (var enemy in run.enemies)
                {
                    float x = (float)enemy.x * area.width;
                    float y = area.height * (enemy.lane == 0 ? .42f : .82f);
                    Paint(new Rect(x - 36, y - 39, 72, 72), "enemies/" + enemy.type);
                    Meter(new Rect(x - 21, y + 29, 42, 5), (float)(enemy.hp / enemy.maxHp), new Color(.91f, .34f, .28f));
                }
            }
            GUI.EndGroup();
        }

        Vector2 PointAt(int slot, Rect field)
        {
            var p = data.positions[slot];
            return new Vector2((float)p.x * field.width, (float)p.y * field.height);
        }

        void DrawAlly(Vector2 point, int species, int count, float hp)
        {
            var unit = data.UnitAt(species);
            string path = species < 12 ? (run.adults[species] > 0 ? "adults/" + unit.id : "units/" + unit.id + "-cub") : "divine/" + unit.id;
            Color color = GUI.color;
            if (hp <= 0) GUI.color = new Color(1, 1, 1, .35f);
            Paint(new Rect(point.x - 38, point.y - 47, 76, 76), path);
            GUI.color = color;
            Label(new Rect(point.x + 15, point.y - 32, 48, 22), "×" + count, 15, Gold);
            if (run.phase != Phase.Prepare) Meter(new Rect(point.x - 23, point.y + 27, 46, 5), hp, new Color(.40f, .82f, .48f));
        }

        // 명식판: 805×556 디자인 좌표로 그린 뒤 영역 폭에 맞춰 스케일한다.
        const float BoardWidth = 805, BoardHeight = 556;
        static readonly Color Navy = new Color32(17, 24, 32, 255);
        static readonly Color Header = new Color32(30, 46, 41, 255);
        static readonly Color Line = new Color(.92f, .79f, .51f, .2f);
        static readonly Color Cream = new Color32(236, 224, 196, 255);
        static readonly Color Muted = new Color32(150, 156, 152, 255);
        static Texture2D shade;

        void DrawBoard(Rect area)
        {
            float s = area.width / BoardWidth;
            Matrix4x4 screen = GUI.matrix;
            GUI.matrix = screen * Matrix4x4.TRS(area.position, Quaternion.identity, new Vector3(s, s, 1));
            bool prepare = run.phase == Phase.Prepare;
            int price = run.Price(data);
            bool afford = prepare && run.gold >= price;
            bool on = GUI.enabled;

            var frame = new Rect(0, 0, BoardWidth, BoardHeight);
            Fill(frame, Navy, 8);
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(new Rect(0, 0, BoardWidth, 62), Shade, ScaleMode.StretchToFill, true, 0, Header, Vector4.zero, new Vector4(8, 8, 0, 0));
            Outline(frame, Line, 1, 8);
            Block(new Rect(0, 62, BoardWidth, 1), Line);
            Outline(new Rect(22, 19, 20, 25), Gold, 1.5f, 3);
            Label(new Rect(22, 19, 20, 25), "命", 11, Gold, TextAnchor.MiddleCenter);
            Label(new Rect(54, 12, 220, 38), "사주 명식", 23, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(480, 12, 305, 38), price == 0 ? $"↻  무료 리롤 {data.rerolls - run.rolls} / {data.rerolls}" : $"↻  다음 리롤 {price:N0}원",
                14, Paper, TextAnchor.MiddleRight, FontStyle.Bold);

            int resonance = 0, yang = 0;
            var marks = new System.Text.StringBuilder();
            for (int i = 0; i < run.hand.Length; i++)
            {
                int card = run.hand[i], stem = Stem(card), branch = Branch(card);
                bool lit = Resonates(card);
                if (lit) resonance++;
                if (branch % 2 == 0) yang++;
                marks.Append(lit ? '◆' : '◇');
                float x = 20 + i * 181, cx = x + 85.5f;
                bool focus = new Rect(x, 140, 171, 210).Contains(Event.current.mousePosition);

                Label(new Rect(cx - 50, 70, 100, 32), Pillars[i], 21, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                GUI.enabled = on && prepare;
                var pill = new Rect(cx - 23, 104, 46, 23);
                bool yin = stem % 2 == 1;
                Fill(pill, yin ? new Color32(36, 50, 56, 255) : new Color32(122, 101, 62, 255), 11.5f);
                Outline(pill, Hover(pill) ? Gold : new Color(1, 1, 1, .22f), Hover(pill) ? 2 : 1, 11.5f);
                Label(pill, yin ? "☯ 음" : "☯ 양", 12, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                if (Hit(pill)) { run.Flip(i); Save(); }

                GUI.enabled = on && afford;
                var top = new Rect(x, 140, 171, 98);
                Tile(top, StemElement(card), stem % 2 == 0, focus);
                Glyph(top, Stems[stem], StemNames[stem].ToString(), StemElement(card), stem % 2 == 0);
                if (Icon(new Rect(top.xMax - 28, top.yMax - 28, 24, 24), "↻", 14)) Reroll(i, Part.Stem);

                var bottom = new Rect(x, 246, 171, 104);
                Tile(bottom, BranchElements[branch], branch % 2 == 0, focus);
                Paint(new Rect(bottom.x + 80, bottom.y + 5, 88, 94), "animals/animal-" + branch);
                Glyph(bottom, Branches[branch], BranchNames[branch] + " · " + AnimalNames[branch], BranchElements[branch], branch % 2 == 0);
                if (Icon(new Rect(bottom.xMax - 28, bottom.yMax - 28, 24, 24), "↻", 14)) Reroll(i, Part.Branch);
                if (lit)
                {
                    var tag = new Rect(cx - 28, bottom.y - 9, 56, 18);
                    Fill(tag, Ink, 9);
                    Outline(tag, Gold, 1, 9);
                    Label(tag, "✦ 공명", 10, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                if (Icon(new Rect(cx - 20, 358, 40, 26), "↓↑", 16)) Reroll(i, Part.Pillar);
                GUI.enabled = on;
            }

            GUI.enabled = on && afford;
            var all = new Rect(745, 80, 40, 42);
            Fill(all, new Color32(48, 54, 38, 255), 5);
            Outline(all, Hover(all) ? Gold : new Color(.92f, .79f, .51f, .45f), 1, 5);
            Label(new Rect(all.x, all.y + 3, all.width, 20), "↻", 15, Gold, TextAnchor.MiddleCenter);
            Label(new Rect(all.x, all.y + 21, all.width, 17), "전체", 10, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (Hit(all)) Reroll(-1, Part.Pillar);
            if (Icon(new Rect(750, 171, 36, 36), "⇄", 20)) Reroll(-1, Part.Stem);
            if (Icon(new Rect(750, 280, 36, 36), "⇄", 20)) Reroll(-1, Part.Branch);
            GUI.enabled = on;

            Block(new Rect(18, 390, 769, 1), Line);
            Label(new Rect(22, 393, 300, 30), "◈  공명 기둥", 13, Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(485, 393, 300, 30), $"<color=#E9C982>{marks}</color>  {resonance} / {run.hand.Length}", 14, Cream, TextAnchor.MiddleRight, FontStyle.Bold);
            Block(new Rect(18, 425, 769, 1), Line);
            Label(new Rect(0, 429, BoardWidth, 26),
                $"소환 예정   <color=#F3E8CE><b>양 {yang}마리</b></color>   <color=#F3E8CE><b>음 {run.hand.Length - yang}마리</b></color>", 13, Muted, TextAnchor.MiddleCenter);
            Label(new Rect(22, 456, 600, 24), "음양 전환은 무료 · 모든 리롤은 한 번씩 차감", 12, Muted);

            var go = new Rect(20, 488, 765, 52);
            if (prepare && Wide(go, $"✧ 명식 확정 · 소환   <size=12><color=#6B5A3A>|  {run.hand.Length}마리</color></size>", true))
            {
                selected = -1; paused = false; elapsed = 0; run.Start(data); Save();
            }
            if (run.phase == Phase.Clear && Wide(go, "다음 웨이브 시작", true))
            {
                run.Advance(Draw); Save();
            }
            if (run.phase == Phase.Fight)
            {
                if (Wide(new Rect(20, 488, 377, 52), paused ? "재개" : "일시정지", false)) paused = !paused;
                if (Wide(new Rect(408, 488, 377, 52), $"{speed}배속", false)) speed = speed % 3 + 1;
            }
            if (run.phase == Phase.Won || run.phase == Phase.Lost)
                Label(go, PhaseNames[(int)run.phase], 26, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            GUI.matrix = screen;

            var info = new Rect(area.x, area.y + BoardHeight * s + 14, area.width, 46);
            Fill(info, new Color32(27, 44, 44, 255), 6);
            Label(new Rect(info.x + 16, info.y, info.width - 32, info.height), $"보유금 {run.gold:N0}원   ·   정수 {run.essence}   ·   리롤 {run.rolls}회", 17, Paper);
        }

        void Reroll(int column, Part part) { if (run.Roll(column, part, data, Draw)) Save(); }

        static Color Tone(int element, bool yang)
        {
            Color c = Tones[element];
            return yang ? c : new Color(c.r * .4f, c.g * .4f, c.b * .4f);
        }

        void Tile(Rect r, int element, bool yang, bool focus)
        {
            Color c = Tone(element, yang);
            Fill(r, c, 6, Shade);
            Outline(r, focus ? Gold : Color.Lerp(c, Color.white, .2f), focus ? 2 : 1, 6);
        }

        void Glyph(Rect r, char symbol, string caption, int element, bool yang)
        {
            Label(new Rect(r.x + 10, r.y + 6, 72, 64), symbol.ToString(), 48, Color.Lerp(Tones[element], Color.white, yang ? .72f : .38f), TextAnchor.MiddleCenter);
            Label(new Rect(r.x + 4, r.yMax - 32, 84, 24), caption, 12, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            var badge = new Rect(r.xMax - 30, r.y + 8, 19, 19);
            Fill(badge, new Color(0, 0, 0, .35f), 3);
            Outline(badge, new Color(1, 1, 1, .35f), 1, 3);
            Label(badge, "木火土金水"[element].ToString(), 11, Paper, TextAnchor.MiddleCenter);
        }

        bool Icon(Rect r, string glyph, int size)
        {
            Label(r, glyph, size, !GUI.enabled ? new Color(1, 1, 1, .2f) : Hover(r) ? Gold : Muted, TextAnchor.MiddleCenter);
            return Hit(r);
        }

        bool Wide(Rect r, string caption, bool primary)
        {
            bool over = Hover(r);
            Fill(r, primary ? (over ? new Color32(245, 219, 160, 255) : new Color32(228, 199, 135, 255)) : new Color32(30, 44, 46, 255), 6, Shade);
            Outline(r, primary ? (Color)new Color32(176, 140, 80, 255) : over ? Gold : Line, 1, 6);
            Label(r, caption, 20, primary ? (Color)new Color32(42, 33, 20, 255) : Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            return Hit(r);
        }

        static Texture2D Shade
        {
            get
            {
                if (shade != null) return shade;
                shade = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var mid = new Color(.84f, .84f, .84f);
                shade.SetPixels(new[] { mid, new Color(.7f, .7f, .7f), Color.white, mid });
                shade.Apply();
                return shade;
            }
        }

        static void Fill(Rect r, Color c, float radius, Texture texture = null)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(r, texture ? texture : Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radius);
        }

        static void Outline(Rect r, Color c, float width, float radius)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, width, radius);
        }

        static bool Hover(Rect r) => GUI.enabled && r.Contains(Event.current.mousePosition);
        static bool Hit(Rect r) => GUI.Button(r, GUIContent.none, GUIStyle.none);

        void DrawStatus()
        {
            Block(new Rect(25, 642, 650, 126), new Color32(27, 44, 44, 255));
            Label(new Rect(41, 650, 620, 33), run.phase == Phase.Prepare ? "같은 진영의 자리 두 곳을 눌러 배치를 교환하세요." : string.Join("  ·  ", run.bonuses), 17, Gold);
            for (int i = 0; i < 12; i++)
            {
                float x = 41 + i * 52;
                Label(new Rect(x, 691, 52, 25), AnimalNames[i], 15, Paper);
                Label(new Rect(x, 720, 52, 23), $"{run.cubs[i]} / {run.adults[i]}", 15, Gold);
            }
        }

        void DrawCodex()
        {
            var r = new Rect(224, 100, 910, 590);
            Block(r, Ink);
            Label(new Rect(248, 110, 500, 45), "수호수 도감", 29, Gold);
            if (Click(new Rect(1018, 119, 98, 32), "닫기")) codex = false;
            scroll = GUI.BeginScrollView(new Rect(248, 164, 865, 502), scroll, new Rect(0, 0, 836, 17 * 78));
            for (int species = 0; species < 17; species++)
            {
                var unit = data.UnitAt(species);
                int y = species * 78;
                Paint(new Rect(9, y + 4, 64, 64), species < 12 ? "adults/" + unit.id : "divine/" + unit.id);
                Label(new Rect(84, y + 5, 730, 28), (species < 12 ? AnimalNames[species] + " · " : "") + unit.name + "   /   " + unit.skill.name, 18, Gold);
                Label(new Rect(84, y + 34, 730, 26), unit.skill.desc, 15, Paper);
            }
            GUI.EndScrollView();
        }

        void DrawReset()
        {
            Block(new Rect(470, 281, 420, 185), Ink);
            Label(new Rect(490, 295, 380, 58), "현재 원정 기록을 지우고 새로 시작할까요?", 19, Paper, TextAnchor.MiddleCenter);
            if (Click(new Rect(500, 376, 170, 44), "취소")) confirmReset = false;
            if (Click(new Rect(690, 376, 170, 44), "새 원정 시작"))
            {
                run = New(data, Draw); paused = false; selected = -1; elapsed = 0; confirmReset = false; Save();
            }
        }

        void Paint(Rect rect, string resource, ScaleMode mode = ScaleMode.ScaleToFit)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!textures.TryGetValue(resource, out var texture))
                textures[resource] = texture = Resources.Load<Texture2D>("Art/" + resource);
            if (texture != null) GUI.DrawTexture(rect, texture, mode);
        }

        bool Click(Rect rect, string value) => GUI.Button(rect, value, button);

        void Label(Rect rect, string value, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            text.fontSize = size;
            text.fontStyle = style;
            text.normal.textColor = color;
            text.alignment = anchor;
            GUI.Label(rect, value, text);
        }

        static void Block(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = color;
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
