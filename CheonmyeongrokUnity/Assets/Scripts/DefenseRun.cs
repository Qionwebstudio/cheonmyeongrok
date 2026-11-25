using System;
using System.Collections.Generic;
using System.Linq;

namespace Cheonmyeongrok
{
    [Serializable] public sealed class DefenseData
    {
        public int waves, gateHp, rerolls;
        public double tick, adultAttack, adultHealth;
        public Position[] positions;
        public Unit[] animals, divine;
        public EnemyTypes enemies;
        public Quest[] quests;
        public int[] formation;
        public Economy economy;

        [Serializable] public sealed class Position { public double x, y; public int lane; }
        [Serializable] public sealed class Unit { public string id, name, role; public int hp, attack; public double period; public Skill skill; }
        [Serializable] public sealed class Skill { public string name, desc; public double slow, push, burn, splash, pierce, crit, guard; }
        [Serializable] public sealed class EnemyType { public int hp, attack, breach, bounty; public double period, speed; }
        [Serializable] public sealed class EnemyTypes { public EnemyType wisp, imp, boar, warden; }
        [Serializable] public sealed class Quest { public string id, name; public int[] members; public bool elements; public int bonus, repair; }
        [Serializable] public sealed class Economy { public int startingGold, firstPaid, step; }
        public Unit UnitAt(int species) => species < 12 ? animals[species] : divine[species - 12];
        public EnemyType EnemyAt(string type) => type switch { "warden" => enemies.warden, "boar" => enemies.boar, "imp" => enemies.imp, _ => enemies.wisp };
    }

    [Serializable] public sealed class DefenseRun
    {
        public static readonly string[] AnimalNames = { "쥐", "소", "호랑이", "토끼", "용", "뱀", "말", "양", "원숭이", "닭", "개", "돼지" };
        public const string Stems = "甲乙丙丁戊己庚辛壬癸", Branches = "子丑寅卯辰巳午未申酉戌亥";
        public const string StemNames = "갑을병정무기경신임계", BranchNames = "자축인묘진사오미신유술해";
        public static readonly int[] BranchElements = { 4, 2, 0, 0, 2, 1, 1, 2, 3, 3, 2, 4 };
        static readonly int[] OppositeBranch = { 11, 4, 3, 2, 1, 6, 5, 10, 9, 8, 7, 0 };
        static readonly int[][] Trios = { new[] { 8, 0, 4 }, new[] { 11, 3, 7 }, new[] { 2, 6, 10 }, new[] { 5, 9, 1 } };
        static readonly int[][] Seasons = { new[] { 2, 3, 4 }, new[] { 5, 6, 7 }, new[] { 8, 9, 10 }, new[] { 11, 0, 1 } };
        static readonly int[] LanePattern = { 0, 1, 1, 0, 0 };

        public enum Phase { Prepare, Fight, Clear, Won, Lost }
        public enum Part { Pillar, Stem, Branch }
        public Phase phase;
        public int wave = 1, gold, essence, rolls, buff, tickCount, spawned, defeated;
        public int[] gates, hand, formation;
        public int[] cubs = new int[12], adults = new int[12], divines = new int[10];
        public List<string> claimed = new List<string>();
        public List<Ally> allies = new List<Ally>();
        public List<Enemy> enemies = new List<Enemy>();
        public List<string> bonuses = new List<string>();

        [Serializable] public sealed class Ally
        {
            public int slot, species, count, casts;
            public double hp, maxHp, attack, cooldown;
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
        static int[] Deal(Func<int, int> draw) => Enumerable.Range(0, 4).Select(_ => draw(60)).ToArray();

        public static DefenseRun New(DefenseData data, Func<int, int> draw) => new DefenseRun
        {
            gold = data.economy.startingGold,
            gates = new[] { data.gateHp / 2, data.gateHp / 2 },
            hand = Deal(draw),
            formation = (int[])data.formation.Clone()
        };

        public int Price(DefenseData data) => rolls < data.rerolls ? 0 :
            data.economy.firstPaid + (rolls - data.rerolls) * data.economy.step;

        public bool Roll(int column, Part part, DefenseData data, Func<int, int> draw)
        {
            int cost = Price(data);
            if (phase != Phase.Prepare || gold < cost || column < -1 || column >= hand.Length) return false;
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
            gold -= cost;
            rolls++;
            return true;
        }

        public void Flip(int column)
        {
            int card = hand[column];
            int stem = Stem(card) ^ 1;
            int branch = OppositeBranch[Branch(card)];
            for (int candidate = stem; candidate < 60; candidate += 10)
                if (Branch(candidate) == branch)
                {
                    hand[column] = candidate;
                    return;
                }
        }

        public bool Swap(int first, int second)
        {
            if (phase != Phase.Prepare || first / 6 != second / 6) return false;
            (formation[first], formation[second]) = (formation[second], formation[first]);
            return true;
        }

        public void Start(DefenseData data)
        {
            if (phase != Phase.Prepare) return;
            bonuses.Clear();
            int[] elements = new int[5];
            int resonance = 0;
            foreach (int card in hand)
            {
                int animal = Branch(card);
                elements[StemElement(card)]++;
                elements[BranchElements[animal]]++;
                if (Resonates(card))
                {
                    adults[animal]++;
                    resonance++;
                }
                else cubs[animal]++;
            }

            if (resonance > 0) bonuses.Add(resonance == 1 ? "천지 공명" : resonance + "중 공명");
            int peak = elements.Max();
            bool oneStem = hand.All(card => Stem(card) == Stem(hand[0]));
            int attackBonus = 0;
            int healthBonus = 0;
            if (oneStem) essence++;
            essence += peak == 8 ? 3 : peak == 7 ? 2 : 0;
            if (peak == 8 && hand.All(card => card == hand[0]))
            {
                divines[(hand[0] % 2) * 5 + Array.IndexOf(elements, 8)]++;
                bonuses.Add("JACKPOT");
            }
            if (hand.All(card => StemElement(card) == StemElement(hand[0]))) { attackBonus += 14; bonuses.Add("천간 한 오행"); }
            if (oneStem) { attackBonus += 32; bonuses.Add("동일 천간 4개"); }
            if (hand.All(card => Branch(card) == Branch(hand[0]))) { attackBonus += 38; healthBonus += 16; bonuses.Add("동일 동물 4마리"); }
            if (peak >= 6)
            {
                attackBonus += peak == 8 ? 80 : peak == 7 ? 36 : 10;
                bonuses.Add("목화토금수"[Array.IndexOf(elements, peak)] + " " + peak + "글자");
            }
            var branches = hand.Select(Branch).ToArray();
            var trio = Trios.FirstOrDefault(group => group.All(branches.Contains));
            if (trio != null)
            {
                attackBonus += 12 + trio.Count(animal => hand.Any(card => Branch(card) == animal && Resonates(card))) * 3;
                bonuses.Add(string.Concat(trio.Select(animal => Branches[animal])) + " 삼합");
            }
            var season = Seasons.FirstOrDefault(group => group.All(branches.Contains));
            if (season != null)
            {
                healthBonus += 28;
                bonuses.Add(string.Concat(season.Select(animal => Branches[animal])) + " 방합");
            }
            foreach (var quest in data.quests)
            {
                if (claimed.Contains(quest.id)) continue;
                bool collected = quest.elements
                    ? Enumerable.Range(0, 12).Where(Collected).Select(i => BranchElements[i]).Distinct().Count() == 5
                    : quest.members.All(Collected);
                if (!collected) continue;
                claimed.Add(quest.id);
                bonuses.Add(quest.name);
                buff += quest.bonus;
                for (int i = 0; i < quest.repair && gates.Sum() < data.gateHp; i++)
                    gates[gates[0] <= gates[1] ? 0 : 1]++;
            }
            allies.Clear();
            for (int slot = 0; slot < formation.Length; slot++)
            {
                int species = formation[slot];
                if (!Collected(species)) continue;
                var unit = data.UnitAt(species);
                int hp = cubs[species] * unit.hp + adults[species] * Round(unit.hp * data.adultHealth);
                int attack = cubs[species] * unit.attack + adults[species] * Round(unit.attack * data.adultAttack);
                AddAlly(slot, species, cubs[species] + adults[species], hp, attack);
            }
            for (int i = 0; i < divines.Length; i++)
            {
                if (divines[i] == 0) continue;
                var unit = data.divine[i % 5];
                double scale = divines[i] * (1 + .17 * (wave - 1));
                AddAlly(12 + i, 12 + i % 5, divines[i], unit.hp * scale, unit.attack * scale);
            }
            enemies.Clear();
            tickCount = spawned = defeated = 0;
            phase = Phase.Fight;

            void AddAlly(int slot, int species, int count, double hp, double attack)
            {
                int totalHp = Round(hp * (1 + healthBonus / 100d));
                allies.Add(new Ally
                {
                    slot = slot, species = species, count = count, hp = totalHp, maxHp = totalHp,
                    attack = Round(attack * (1 + (buff + attackBonus) / 100d)),
                    cooldown = .12 + slot % 5 * .05
                });
            }
        }

        public bool Collected(int animal) => cubs[animal] + adults[animal] > 0;
        public int EncounterCount => 3 + (int)Math.Ceiling(wave * .43) + (wave % 5 == 0 ? 1 : 0);

        public void Tick(DefenseData data)
        {
            if (phase != Phase.Fight) return;
            tickCount++;
            double dt = data.tick;
            while (spawned < EncounterCount && Round(spawned * Math.Max(.65, 1.12 - wave * .016) * 10) <= tickCount)
            {
                int i = spawned++;
                bool boss = wave % 5 == 0 && i == EncounterCount - 1;
                string type = boss ? "warden" : wave >= 3 && (i + wave) % 4 == 0 ? "boar" : (i + wave) % 3 == 0 ? "imp" : "wisp";
                var card = data.EnemyAt(type);
                int hp = Round(card.hp * (1 + (wave - 1) * .258) * (boss ? 1 + wave * .037 : 1) * (1 + (wave - 1) * .22));
                enemies.Add(new Enemy { type = type, hp = hp, maxHp = hp, x = 1.035, cooldown = .35,
                    lane = boss ? (wave / 5 - 1) % 2 : LanePattern[i % 5] ^ ((wave - 1) / 2 % 2),
                    attack = Round(card.attack * (1 + (wave - 1) * .215) * (boss ? 1.24 : 1) * (1 + (wave - 1) * .19)) });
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
                    gold += card.bounty + (wave - 1) / 4 * 2;
                    defeated++;
                    enemies.RemoveAt(i);
                    continue;
                }
                var defender = allies.Where(a => a.hp > 0 && data.positions[a.slot].lane == enemy.lane && data.positions[a.slot].x <= enemy.x + .01)
                    .OrderByDescending(a => data.positions[a.slot].x).FirstOrDefault();
                double stop = defender == null ? .035 : data.positions[defender.slot].x + .067;
                double speed = card.speed * (1 + Math.Min(wave, 18) * .010) * (enemy.slowLeft > 0 ? 1 - enemy.slow : 1);
                if (enemy.slowLeft > 0) { enemy.slowLeft -= dt; if (enemy.slowLeft <= 0) enemy.slow = 0; }
                if (enemy.x > stop + .004) enemy.x = Math.Max(stop, enemy.x - speed * dt);
                else if (defender == null)
                {
                    gates[enemy.lane] = Math.Max(0, gates[enemy.lane] - card.breach);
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
            if (gates.Contains(0)) phase = Phase.Lost;
            else if (spawned == EncounterCount && enemies.Count == 0) phase = wave == data.waves ? Phase.Won : Phase.Clear;
        }

        void Cast(Ally ally, DefenseData data)
        {
            int lane = data.positions[ally.slot].lane;
            var targets = enemies.Where(e => e.lane == lane && e.hp > 0 && e.x < .95).OrderBy(e => e.x).ToArray();
            if (targets.Length == 0) return;
            var unit = data.UnitAt(ally.species);
            var skill = unit.skill;
            var target = targets[0];
            ally.cooldown = unit.period;
            ally.casts++;
            int damage = Round(ally.attack * (ally.casts % 4 == 0 ? 1 + skill.crit : 1));
            target.hp = Math.Max(0, target.hp - damage);
            if (skill.slow > 0) { target.slow = Math.Max(target.slow, skill.slow); target.slowLeft = 1.5; }
            if (skill.push > 0) target.x = Math.Min(.96, target.x + skill.push);
            if (skill.burn > 0) { target.burn = Math.Max(target.burn, damage * skill.burn); target.burnLeft = 1.6; }
            double spread = skill.pierce > 0 ? skill.pierce : skill.splash;
            if (spread <= 0) return;
            foreach (var foe in targets.Skip(1).Where(e => skill.pierce > 0 ? e.x >= target.x - .01 : Math.Abs(e.x - target.x) < .24)
                         .OrderBy(e => Math.Abs(e.x - target.x)).Take(ally.species >= 12 ? 2 : 1))
                foe.hp = Math.Max(0, foe.hp - Math.Max(1, Round(damage * spread)));
        }

        public void Advance(Func<int, int> draw)
        {
            if (phase != Phase.Clear) return;
            wave++;
            phase = Phase.Prepare;
            hand = Deal(draw);
            rolls = 0;
            bonuses.Clear();
        }
    }
}
