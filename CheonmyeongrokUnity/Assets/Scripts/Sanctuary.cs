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
        static readonly Color[] Elements = { new Color32(39,131,78,255), new Color32(179,63,53,255), new Color32(101,113,128,255), new Color32(164,122,50,255), new Color32(40,99,166,255) };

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
                text = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleLeft };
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
            DrawField(new Rect(25, 78, 869, 550));
            DrawBoard(new Rect(914, 78, 420, 690));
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
            Label(new Rect(17, 53, 650, 30), $"양문 {run.gates[0]} / 50      음문 {run.gates[1]} / 50      이번 웨이브 처치 {run.defeated} / {run.EncounterCount}", 17, Paper);
            if (run.wave % 5 == 0) Label(new Rect(680, 51, 170, 33), "수문장 출현", 18, Gold);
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
            string path = species < 12 ? "units/" + unit.id + (run.adults[species] > 0 ? "-adult" : "-cub") : "divine/" + unit.id;
            Color color = GUI.color;
            if (hp <= 0) GUI.color = new Color(1, 1, 1, .35f);
            Paint(new Rect(point.x - 38, point.y - 47, 76, 76), path);
            GUI.color = color;
            Label(new Rect(point.x + 15, point.y - 32, 48, 22), "×" + count, 15, Gold);
            if (run.phase != Phase.Prepare) Meter(new Rect(point.x - 23, point.y + 27, 46, 5), hp, new Color(.40f, .82f, .48f));
        }

        void DrawBoard(Rect area)
        {
            GUI.BeginGroup(area);
            Block(new Rect(0, 0, area.width, area.height), new Color32(27, 44, 44, 255));
            Label(new Rect(19, 12, 300, 41), "명식", 26, Gold);
            Label(new Rect(19, 55, 382, 34), $"보유금 {run.gold:N0}원   ·   정수 {run.essence}   ·   리롤 {run.rolls}회", 17, Paper);
            for (int i = 0; i < run.hand.Length; i++)
            {
                int card = run.hand[i];
                int stem = Stem(card);
                int branch = Branch(card);
                float x = 17 + i * 98;
                Label(new Rect(x, 102, 87, 24), Pillars[i], 17, Gold, TextAnchor.MiddleCenter);
                if (Click(new Rect(x, 129, 87, 27), stem % 2 == 0 ? "양 ⇄" : "음 ⇄"))
                {
                    run.Flip(i);
                    Save();
                }
                Card(new Rect(x, 163, 87, 100), Stems[stem], StemNames[stem].ToString(), StemElement(card), stem % 2 == 0);
                Card(new Rect(x, 270, 87, 111), Branches[branch], BranchNames[branch] + " · " + AnimalNames[branch], BranchElements[branch], branch % 2 == 0);
                if (Resonates(card)) Label(new Rect(x, 380, 87, 23), "✦ 공명", 14, Gold, TextAnchor.MiddleCenter);
                bool old = GUI.enabled;
                GUI.enabled = old && run.phase == Phase.Prepare && run.gold >= run.Price(data);
                if (Click(new Rect(x, 411, 42, 26), "천간")) Reroll(i, Part.Stem);
                if (Click(new Rect(x + 45, 411, 42, 26), "지지")) Reroll(i, Part.Branch);
                if (Click(new Rect(x, 441, 87, 28), "기둥 리롤")) Reroll(i, Part.Pillar);
                GUI.enabled = old;
            }
            int price = run.Price(data);
            Label(new Rect(18, 475, 393, 27), price == 0 ? $"무료 리롤 {data.rerolls - run.rolls}회 남음" : $"다음 리롤 {price:N0}원", 17, Gold);
            bool active = GUI.enabled;
            GUI.enabled = active && run.phase == Phase.Prepare && run.gold >= price;
            if (Click(new Rect(17, 510, 119, 32), "천간 행")) Reroll(-1, Part.Stem);
            if (Click(new Rect(145, 510, 119, 32), "지지 행")) Reroll(-1, Part.Branch);
            if (Click(new Rect(273, 510, 130, 32), "전체 리롤")) Reroll(-1, Part.Pillar);
            GUI.enabled = active;
            if (run.phase == Phase.Prepare && Click(new Rect(17, 566, 386, 56), "명식 확정 · 소환"))
            {
                selected = -1; paused = false; elapsed = 0; run.Start(data); Save();
            }
            if (run.phase == Phase.Clear && Click(new Rect(17, 566, 386, 56), "다음 웨이브 시작"))
            {
                run.Advance(Draw); Save();
            }
            if (run.phase == Phase.Fight)
            {
                if (Click(new Rect(17, 566, 186, 48), paused ? "재개" : "일시정지")) paused = !paused;
                if (Click(new Rect(216, 566, 186, 48), $"{speed}배속")) speed = speed % 3 + 1;
            }
            if (run.phase == Phase.Won || run.phase == Phase.Lost)
                Label(new Rect(17, 566, 386, 55), PhaseNames[(int)run.phase], 28, Gold, TextAnchor.MiddleCenter);
            GUI.EndGroup();
        }

        void Reroll(int column, Part part) { if (run.Roll(column, part, data, Draw)) Save(); }

        void Card(Rect rect, char symbol, string caption, int element, bool yang)
        {
            Color color = Elements[element];
            Block(rect, yang ? color : Color.Lerp(color, Ink, .36f));
            Label(new Rect(rect.x + 4, rect.y + 2, rect.width - 9, 21), "木火土金水"[element].ToString(), 14, Paper, TextAnchor.MiddleRight);
            Label(new Rect(rect.x, rect.y + 10, rect.width, 62), symbol.ToString(), 40, Paper, TextAnchor.MiddleCenter);
            Label(new Rect(rect.x, rect.yMax - 29, rect.width, 24), caption, 13, Paper, TextAnchor.MiddleCenter);
        }

        void DrawStatus()
        {
            Block(new Rect(25, 642, 869, 126), new Color32(27, 44, 44, 255));
            Label(new Rect(41, 650, 810, 33), run.phase == Phase.Prepare ? "같은 진영의 자리 두 곳을 눌러 배치를 교환하세요." : string.Join("  ·  ", run.bonuses), 17, Gold);
            for (int i = 0; i < 12; i++)
            {
                float x = 43 + i * 70;
                Label(new Rect(x, 691, 70, 25), AnimalNames[i], 15, Paper);
                Label(new Rect(x, 720, 70, 23), $"{run.cubs[i]} / {run.adults[i]}", 15, Gold);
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
                Paint(new Rect(9, y + 4, 64, 64), species < 12 ? "units/" + unit.id + "-adult" : "divine/" + unit.id);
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

        void Label(Rect rect, string value, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            text.fontSize = size;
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
