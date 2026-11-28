using System;
using System.Collections.Generic;
using System.Linq;

namespace Cheonmyeongrok
{
    [Serializable] public sealed class DefenseData
    {
        public int waves, gateHp, rerolls, rerollEssence, laneLimit, fuseEssence;
        public double tick, zoneLeft, zoneRight;
        public double[] tierAttack, tierHealth, laneTop, laneBottom;
        public int[] xpNeed, fodderXp, synergy;
        public Unit[] animals, divine, seasonal, spirits;
        public EnemyTypes enemies;
        public Quest[] quests;
        public BountyRule bounty;

        public double LaneCenter(int lane) => (laneTop[lane] + laneBottom[lane]) / 2;
        [Serializable] public sealed class Unit { public string id, name, role; public int hp, attack, element; public double period; public Skill skill; }
        [Serializable] public sealed class Skill
        {
            public string name, desc;
            public double slow, push, burn, splash, pierce, crit, guard, haste, gather, chill;
            public int quicken, ward;
        }
        [Serializable] public sealed class EnemyType { public string name; public int hp, attack, breach; public double period, speed; }
        [Serializable] public sealed class EnemyTypes { public EnemyType wisp, imp, boar, warden, bounty; }
        [Serializable] public sealed class Quest { public string id, name; public int[] members; public bool elements; public int bonus, repair; }
        [Serializable] public sealed class BountyRule { public int interval, hp; public double clearTime, limit; public double[] scale; public int[] reward; }

        // 종 번호: 0–11 십이지, 12–15 사신, 16–19 계절 동물, 20– 영물
        public Unit UnitAt(int species) => species < 12 ? animals[species] : species < 16 ? divine[species - 12]
            : species < 20 ? seasonal[species - 16] : spirits[species - 20];
        public int ElementOf(int species) => species < 12 ? DefenseRun.BranchElements[species] : UnitAt(species).element;
        public EnemyType EnemyAt(string type) => type switch
        {
            "bounty" => enemies.bounty, "warden" => enemies.warden, "boar" => enemies.boar, "imp" => enemies.imp, _ => enemies.wisp
        };
    }

    [Serializable] public sealed class DefenseRun
    {
        public static readonly string[] AnimalNames = { "쥐", "소", "호랑이", "토끼", "용", "뱀", "말", "양", "원숭이", "닭", "개", "돼지" };
        public static readonly string[] TierNames = { "새끼", "성체", "왕", "영수" };
        public const string Stems = "甲乙丙丁戊己庚辛壬癸", Branches = "子丑寅卯辰巳午未申酉戌亥";
        public const string StemNames = "갑을병정무기경신임계", BranchNames = "자축인묘진사오미신유술해";
        public static readonly int[] BranchElements = { 4, 2, 0, 0, 2, 1, 1, 2, 3, 3, 2, 4 };
        // 삼합(전통 조합) → 게임에서는 사신 소환: 亥卯未 청룡, 寅午戌 주작, 巳酉丑 백호, 申子辰 현무 (종 12–15)
        public static readonly int[][] Trios = { new[] { 11, 3, 7 }, new[] { 2, 6, 10 }, new[] { 5, 9, 1 }, new[] { 8, 0, 4 } };
        // 방합(전통 조합) → 게임에서는 계절 동물 소환: 寅卯辰 봄, 巳午未 여름, 申酉戌 가을, 亥子丑 겨울 (종 16–19)
        public static readonly int[][] Seasons = { new[] { 2, 3, 4 }, new[] { 5, 6, 7 }, new[] { 8, 9, 10 }, new[] { 11, 0, 1 } };
        // 토 영물 도깨비 = 왕 개 + 성체 소 + 성체 원숭이 + 정수
        public const int Dokkaebi = 20, Dog = 10, Ox = 1, Monkey = 8;
        static readonly int[] LanePattern = { 0, 1, 1, 0, 0 };
        // 같은 오행의 반대 음양 지지: 子↔亥, 丑↔辰, 寅↔卯, 巳↔午, 未↔戌, 申↔酉
        static readonly int[] OppositeBranch = { 11, 4, 3, 2, 1, 6, 5, 10, 9, 8, 7, 0 };

        public enum Phase { Prepare, Arrange, Fight, Clear, Won, Lost }
        public enum Part { Stem, Branch, All }
        public enum Bounty { None, Waiting, Active, Killed, Escaped, Missed }

        public Phase phase;
        public Bounty bounty;
        public int wave = 1, gate, essence, rolls, buff, tickCount, spawned, defeated, leaks, nextId, bossLane, bossTicks, difficulty = 1;
        public bool challenge;
        public int[] hand;
        public int[] seen = new int[12], wards = new int[2];
        public double[] chill = new double[2];
        public List<string> claimed = new List<string>();
        public List<string> log = new List<string>();
        public List<Beast> beasts = new List<Beast>();
        public List<Ally> allies = new List<Ally>();
        public List<Enemy> enemies = new List<Enemy>();

        // 보유 동물. x, y는 전장 비율 좌표이며 소환할 때 진영의 소환 구간 안에서 무작위로 정한다.
        [Serializable] public sealed class Beast { public int id, species, tier, xp, lane; public double x, y; }

        // 전투 중 개체. 전투를 시작할 때 보유 동물로부터 만든다.
        [Serializable] public sealed class Ally
        {
            public int lane, species, tier, casts, cycle;
            public double x, y, hp, maxHp, attack, period, cooldown;
        }

        [Serializable] public sealed class Enemy
        {
            public string type;
            public int lane, attack;
            public double hp, maxHp, x, cooldown, slow, slowLeft, burn, burnLeft;
        }

        public static int Stem(int card) => card % 10;
        public static int Branch(int card) => card % 12;
        public static int StemElement(int card) => Stem(card) / 2;
        public static bool Resonates(int card) => StemElement(card) == BranchElements[Branch(card)];
        static int Round(double value) => (int)Math.Floor(value + .5);
        static double Effect(double value, int tier) => value * (1 + .5 * tier);
        static int[] Deal(Func<int, int> draw) => Enumerable.Range(0, 4).Select(_ => draw(60)).ToArray();

        public static DefenseRun New(DefenseData data, Func<int, int> draw) => new DefenseRun { gate = data.gateHp, hand = Deal(draw) };

        public double Level(DefenseData data) => 1 + (wave - 1) * 19.0 / Math.Max(1, data.waves - 1);
        public int EncounterCount(DefenseData data) => 3 + (int)Math.Ceiling(Level(data) * .43) + (wave % 5 == 0 ? 1 : 0);
        public bool BountyRound(DefenseData data) => wave % data.bounty.interval == 0;
        public int LaneCount(int lane) => beasts.Count(b => b.lane == lane);
        public Beast Find(int id) => beasts.FirstOrDefault(b => b.id == id);

        // ── 명식과 리롤 ──
        public bool FreeRoll(DefenseData data) => rolls < data.rerolls;
        public bool CanRoll(DefenseData data) => phase == Phase.Prepare && (FreeRoll(data) || essence >= data.rerollEssence);

        // column -1이면 행 전체, Part.All은 기둥(또는 네 기둥) 전체. 천간·지지 리롤은 상대 글자의 음양에 맞는 후보에서 균등 추첨한다.
        public bool Roll(int column, Part part, DefenseData data, Func<int, int> draw)
        {
            if (!CanRoll(data) || column < -1 || column >= hand.Length) return false;
            if (!FreeRoll(data)) essence -= data.rerollEssence;
            for (int i = 0; i < hand.Length; i++)
            {
                if (column >= 0 && i != column) continue;
                int card = hand[i];
                hand[i] = part switch
                {
                    Part.Stem => Branch(card) + draw(5) * 12,
                    Part.Branch => Stem(card) + draw(6) * 10,
                    _ => draw(60)
                };
            }
            rolls++;
            return true;
        }

        // 음양 전환(무료, 리롤 횟수에 세지 않음): 천간의 음양을 뒤집고 지지를 같은 오행의 반대 음양으로 바꾼다.
        public bool Flip(int column)
        {
            if (phase != Phase.Prepare || column < 0 || column >= hand.Length) return false;
            int stem = Stem(hand[column]) ^ 1, branch = OppositeBranch[Branch(hand[column])];
            for (int candidate = stem; candidate < 60; candidate += 10)
                if (Branch(candidate) == branch) { hand[column] = candidate; return true; }
            return false;
        }

        // 삼합·방합이 있으면 특수 종 번호와 참여 기둥을 돌려준다. 4기둥으로는 둘이 동시에 성립하지 않는다.
        public int Combo(out int[] pillars)
        {
            var branches = hand.Select(Branch).ToArray();
            for (int i = 0; i < 8; i++)
            {
                var group = i < 4 ? Trios[i] : Seasons[i - 4];
                if (!group.All(branches.Contains)) continue;
                pillars = group.Select(b => Array.IndexOf(branches, b)).ToArray();
                return 12 + i;
            }
            pillars = new int[0];
            return -1;
        }

        public static string ComboName(int special)
        {
            var group = special < 16 ? Trios[special - 12] : Seasons[special - 16];
            return string.Concat(group.Select(b => Branches[b])) + (special < 16 ? " 삼합" : " 방합");
        }

        // ── 소환 ──
        public void Summon(DefenseData data, Func<int, int> draw)
        {
            if (phase != Phase.Prepare) return;
            log.Clear();
            void Add(int species, int tier, int lane)
            {
                var beast = new Beast { id = nextId++, species = species, tier = tier, lane = lane };
                Place(beast, data, draw);
                beasts.Add(beast);
            }
            int special = Combo(out var pillars);
            if (special >= 0)
            {
                // 합 소환: 참여한 세 기둥이 특수 유닛 1마리가 된다. 등급은 공명 수, 진영은 다수 음양(임시).
                int tier = pillars.Count(p => Resonates(hand[p]));
                int yang = pillars.Count(p => Branch(hand[p]) % 2 == 0);
                Add(special, tier, yang >= 2 ? 0 : 1);
                log.Add($"{ComboName(special)} → {data.UnitAt(special).name} {TierNames[tier]}");
            }
            for (int i = 0; i < hand.Length; i++)
            {
                if (pillars.Contains(i)) continue;
                int animal = Branch(hand[i]);
                seen[animal] = 1;
                Add(animal, Resonates(hand[i]) ? 1 : 0, animal % 2);
            }
            int resonance = hand.Count(Resonates);
            if (resonance > 0) log.Add(resonance + "중 공명");

            // 별도 판정 대상. 보상은 미결정이라 표시만 한다.
            var elements = new int[5];
            foreach (int card in hand) { elements[StemElement(card)]++; elements[BranchElements[Branch(card)]]++; }
            if (hand.All(card => card == hand[0])) log.Add("네 기둥 같은 간지 (보상 미정)");
            if (elements.Max() == 8) log.Add("8글자 한 오행 (보상 미정)");

            foreach (var quest in data.quests)
            {
                if (claimed.Contains(quest.id)) continue;
                bool done = quest.elements
                    ? Enumerable.Range(0, 12).Where(i => seen[i] > 0).Select(i => BranchElements[i]).Distinct().Count() == 5
                    : quest.members.All(i => seen[i] > 0);
                if (!done) continue;
                claimed.Add(quest.id);
                log.Add(quest.name);
                buff += quest.bonus;
                gate = Math.Min(data.gateHp, gate + quest.repair);
            }
            phase = Phase.Arrange;
        }

        // 진영의 소환 구간(왼쪽 약 1/3) 안에서 무작위 위치를 정한다.
        static void Place(Beast beast, DefenseData data, Func<int, int> draw)
        {
            beast.x = data.zoneLeft + draw(1001) / 1000.0 * (data.zoneRight - data.zoneLeft);
            beast.y = data.laneTop[beast.lane] + draw(1001) / 1000.0 * (data.laneBottom[beast.lane] - data.laneTop[beast.lane]);
        }

        // 위치가 없는 예전 저장의 동물에게 위치를 준다.
        public void EnsurePlaced(DefenseData data, Func<int, int> draw)
        {
            foreach (var beast in beasts.Where(b => b.x <= 0)) Place(beast, data, draw);
        }

        // ── 정비: 육성, 합성, 현상금 도전 ──
        // 제물은 기본 동물(0–11)만, 영수는 제물로 쓸 수 없다. 같은 종 제물은 성체 이상 구간에서 +1 XP.
        public bool Feed(int targetId, int fodderId, DefenseData data)
        {
            var target = Find(targetId);
            var fodder = Find(fodderId);
            if (phase != Phase.Arrange || target == null || fodder == null || target == fodder) return false;
            if (fodder.species >= 12 || fodder.tier >= 3 || target.tier >= 3) return false;
            int gain = data.fodderXp[fodder.tier] + (fodder.species == target.species && target.tier >= 1 ? 1 : 0);
            beasts.Remove(fodder);
            target.xp += gain;
            while (target.tier < 3 && target.xp >= data.xpNeed[target.tier])
            {
                target.xp -= data.xpNeed[target.tier];
                target.tier++;
            }
            if (target.tier >= 3) target.xp = 0;
            return true;
        }

        public bool CanFuse(DefenseData data) => phase == Phase.Arrange && essence >= data.fuseEssence &&
            beasts.Any(b => b.species == Dog && b.tier >= 2) && beasts.Any(b => b.species == Ox && b.tier >= 1) &&
            beasts.Any(b => b.species == Monkey && b.tier >= 1);

        // 가장 낮은 등급의 재료를 쓴다. 왕 개가 도깨비로 바뀌고 등급과 진영을 물려받는다.
        public bool Fuse(DefenseData data)
        {
            if (!CanFuse(data)) return false;
            Beast Pick(int species, int tier) => beasts.Where(b => b.species == species && b.tier >= tier).OrderBy(b => b.tier).First();
            var dog = Pick(Dog, 2);
            beasts.Remove(Pick(Ox, 1));
            beasts.Remove(Pick(Monkey, 1));
            dog.species = Dokkaebi;
            dog.xp = 0;
            essence -= data.fuseEssence;
            return true;
        }

        public void SetChallenge(bool on, int level, DefenseData data)
        {
            if (phase != Phase.Arrange || !BountyRound(data)) return;
            challenge = on;
            difficulty = Math.Max(1, Math.Min(data.bounty.scale.Length, level));
        }

        // 같은 오행의 서로 다른 기본 동물 종 수
        public int Kinds(int element) => beasts.Where(b => b.species < 12 && BranchElements[b.species] == element)
            .Select(b => b.species).Distinct().Count();

        public int SynergyBonus(int element, DefenseData data) => data.synergy[Math.Min(Kinds(element), data.synergy.Length - 1)];

        public bool CanFight(DefenseData data) => phase == Phase.Arrange && beasts.Count > 0 &&
            LaneCount(0) <= data.laneLimit && LaneCount(1) <= data.laneLimit;

        // ── 전투 ──
        public bool Start(DefenseData data)
        {
            if (!CanFight(data)) return false;
            var haste = new double[2];
            var quicken = new int[2];
            chill = new double[2];
            wards = new int[2];
            foreach (var b in beasts)
            {
                var skill = data.UnitAt(b.species).skill;
                if (skill.haste > 0) haste[b.lane] += Effect(skill.haste, b.tier);
                if (skill.quicken > 0) quicken[b.lane] += skill.quicken + b.tier / 2;
                if (skill.chill > 0) chill[b.lane] = Math.Min(.5, chill[b.lane] + Effect(skill.chill, b.tier));
                if (skill.ward > 0) wards[b.lane] += skill.ward + b.tier;
            }
            allies.Clear();
            var rank = new int[2];
            foreach (var b in beasts)
            {
                var unit = data.UnitAt(b.species);
                int hp = Round(unit.hp * data.tierHealth[b.tier]);
                int synergy = b.species < 12 ? SynergyBonus(BranchElements[b.species], data) : 0;
                int r = rank[b.lane]++;
                allies.Add(new Ally
                {
                    x = b.x, y = b.y, lane = b.lane, species = b.species, tier = b.tier, hp = hp, maxHp = hp,
                    attack = Round(unit.attack * data.tierAttack[b.tier] * (1 + (buff + synergy) / 100d)),
                    period = unit.period / (1 + haste[b.lane]), cycle = Math.Max(2, 4 - quicken[b.lane]),
                    cooldown = .12 + r % 4 * .05
                });
            }
            enemies.Clear();
            log.Clear();
            tickCount = spawned = defeated = leaks = bossTicks = 0;
            bounty = challenge && BountyRound(data) ? Bounty.Waiting : Bounty.None;
            phase = Phase.Fight;
            return true;
        }

        public void Tick(DefenseData data)
        {
            if (phase != Phase.Fight) return;
            tickCount++;
            double dt = data.tick, level = Level(data);
            int total = EncounterCount(data);
            while (spawned < total && Round(spawned * Math.Max(.65, 1.12 - level * .016) * 10) <= tickCount)
            {
                int i = spawned++;
                bool boss = wave % 5 == 0 && i == total - 1;
                string type = boss ? "warden" : wave >= 3 && (i + wave) % 4 == 0 ? "boar" : (i + wave) % 3 == 0 ? "imp" : "wisp";
                var card = data.EnemyAt(type);
                int hp = Round(card.hp * (1 + (level - 1) * .258) * (boss ? 1 + level * .037 : 1) * (1 + (level - 1) * .22));
                enemies.Add(new Enemy { type = type, hp = hp, maxHp = hp, x = 1.035, cooldown = .35,
                    lane = boss ? (wave / 5 - 1) % 2 : LanePattern[i % 5] ^ ((wave - 1) / 2 % 2),
                    attack = Round(card.attack * (1 + (level - 1) * .215) * (boss ? 1.24 : 1) * (1 + (level - 1) * .19)) });
            }
            foreach (var ally in allies)
            {
                if (ally.hp <= 0) continue;
                ally.cooldown -= dt;
                if (ally.cooldown <= 0) Cast(ally, data);
            }
            for (int i = 0; i < enemies.Count;)
            {
                var enemy = enemies[i];
                var card = data.EnemyAt(enemy.type);
                if (enemy.burnLeft > 0) { enemy.hp -= enemy.burn * dt; enemy.burnLeft -= dt; if (enemy.burnLeft <= 0) enemy.burn = 0; }
                if (enemy.hp <= 0)
                {
                    if (enemy.type == "bounty")
                    {
                        int reward = data.bounty.reward[difficulty - 1];
                        essence += reward;
                        bounty = Bounty.Killed;
                        log.Add($"현상금 보스 처치 · 정수 +{reward}");
                    }
                    else defeated++;
                    enemies.RemoveAt(i);
                    continue;
                }
                if (enemy.type == "bounty")
                {
                    // 현상금 보스는 공격하지 않고 전장 가운데에 멈춘다.
                    enemy.x = Math.Max(.62, enemy.x - card.speed * dt);
                    i++;
                    continue;
                }
                var defender = allies.Where(a => a.hp > 0 && a.lane == enemy.lane && a.x <= enemy.x + .01)
                    .OrderByDescending(a => a.x).FirstOrDefault();
                double stop = defender == null ? .02 : defender.x + .05;
                double speed = card.speed * (1 + Math.Min(level, 18) * .010) * (enemy.slowLeft > 0 ? 1 - enemy.slow : 1) * (1 - chill[enemy.lane]);
                if (enemy.slowLeft > 0) { enemy.slowLeft -= dt; if (enemy.slowLeft <= 0) enemy.slow = 0; }
                if (enemy.x > stop + .004) enemy.x = Math.Max(stop, enemy.x - speed * dt);
                else if (defender == null)
                {
                    if (wards[enemy.lane] > 0)
                    {
                        wards[enemy.lane]--;
                        enemy.x = .6;
                        log.Add("겨울여우가 누수를 막았다");
                        i++;
                        continue;
                    }
                    gate = Math.Max(0, gate - card.breach);
                    leaks++;
                    enemies.RemoveAt(i);
                    continue;
                }
                else
                {
                    enemy.cooldown -= dt;
                    if (enemy.cooldown <= 0)
                    {
                        enemy.cooldown = card.period;
                        defender.hp = Math.Max(0, defender.hp - Round(enemy.attack * (1 - data.UnitAt(defender.species).skill.guard)));
                    }
                }
                i++;
            }
            if (gate <= 0) { phase = Phase.Lost; return; }

            if (bounty == Bounty.Active && ++bossTicks * dt >= data.bounty.limit - 1e-9)
            {
                enemies.RemoveAll(e => e.type == "bounty");
                bounty = Bounty.Escaped;
                log.Add("현상금 보스가 달아났다");
            }
            bool cleared = spawned == total && enemies.Count == 0;
            if (cleared && bounty == Bounty.Waiting)
            {
                if (tickCount * dt <= data.bounty.clearTime + 1e-9 && leaks == 0)
                {
                    int hp = Round(data.bounty.hp * (1 + (level - 1) * .258) * (1 + (level - 1) * .22) * data.bounty.scale[difficulty - 1]);
                    enemies.Add(new Enemy { type = "bounty", lane = bossLane, hp = hp, maxHp = hp, x = .9 });
                    bounty = Bounty.Active;
                    bossTicks = 0;
                    log.Add($"현상금 보스 출현 · {data.bounty.limit:0}초 안에 처치");
                    return;
                }
                bounty = Bounty.Missed;
                log.Add("현상금 보스 미출현 (시간 초과 또는 누수)");
            }
            if (cleared && bounty != Bounty.Active) phase = wave == data.waves ? Phase.Won : Phase.Clear;
        }

        void Cast(Ally ally, DefenseData data)
        {
            var targets = enemies.Where(e => e.lane == ally.lane && e.hp > 0 && e.x < .95).OrderBy(e => e.x).ToArray();
            if (targets.Length == 0) return;
            var unit = data.UnitAt(ally.species);
            var skill = unit.skill;
            ally.cooldown = ally.period;
            if (unit.attack == 0)
            {
                // 계절 동물은 직접 피해를 주지 않는다. 제비는 일반 적을 앞쪽 적 뒤로 모은다.
                if (skill.gather <= 0) return;
                var group = targets.Where(e => e.type != "bounty" && e.type != "warden").ToArray();
                if (group.Length < 2) return;
                double lead = group[0].x + .05, pull = Math.Min(.9, Effect(skill.gather, ally.tier));
                foreach (var foe in group.Where(e => e.x > lead)) foe.x -= (foe.x - lead) * pull;
                return;
            }
            var target = targets[0];
            ally.casts++;
            int damage = Round(ally.attack * (ally.casts % ally.cycle == 0 ? 1 + skill.crit : 1));
            target.hp = Math.Max(0, target.hp - damage);
            if (skill.slow > 0) { target.slow = Math.Max(target.slow, skill.slow); target.slowLeft = 1.5; }
            if (skill.push > 0 && target.type != "bounty") target.x = Math.Min(.96, target.x + skill.push);
            if (skill.burn > 0) { target.burn = Math.Max(target.burn, damage * skill.burn); target.burnLeft = 1.6; }
            double spread = skill.pierce > 0 ? skill.pierce : skill.splash;
            if (spread <= 0) return;
            foreach (var foe in targets.Skip(1).Where(e => skill.pierce > 0 ? e.x >= target.x - .01 : Math.Abs(e.x - target.x) < .24)
                         .OrderBy(e => Math.Abs(e.x - target.x)).Take(ally.species >= 12 ? 2 : 1))
                foe.hp = Math.Max(0, foe.hp - Math.Max(1, Round(damage * spread)));
        }

        public void Advance(DefenseData data, Func<int, int> draw)
        {
            if (phase != Phase.Clear) return;
            wave++;
            phase = Phase.Prepare;
            hand = Deal(draw);
            rolls = 0;
            log.Clear();
            challenge = false;
            bounty = Bounty.None;
            if (BountyRound(data)) bossLane = draw(2);
        }
    }
}
