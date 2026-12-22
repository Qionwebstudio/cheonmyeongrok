using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Cheonmyeongrok;

// 현상금 보스 난도 시뮬레이터: 실제 DefenseRun 규칙으로 판을 돌리고, 라운드마다 상태를 복사해 보스 k에 도전했을 때 잡는지 잰다.
static class Sim
{
    static DefenseData data;
    static Random rng;
    static int Draw(int n) => rng.Next(Math.Max(1, n));
    static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true };
    static DefenseRun Clone(DefenseRun r) => JsonSerializer.Deserialize<DefenseRun>(JsonSerializer.Serialize(r, Opt), Opt);

    // 정책: spins = 라운드당 최대 소환 수, upgrades = 정수 업그레이드 여부, bounties = 잡을 수 있으면 현상금 보스 도전
    sealed class Policy { public int spins = 2; public bool upgrades = true, bounties = true, crown = true; public string name = "avg"; }

    static int Score(DefenseRun r)
    {
        int s = 0;
        foreach (int c in r.ResonanceCounts()) s += c == 1 ? 10 : c == 2 ? 30 : c == 3 ? 70 : c >= 4 ? 200 : 0;
        return s;
    }

    static void Reroll(DefenseRun r)
    {
        // 음양 전환은 무료: 점수가 오르면 유지
        for (int col = 0; col < 4; col++)
        {
            int before = Score(r);
            if (r.Flip(col) && Score(r) <= before) r.Flip(col);
        }
        while (r.FreeRoll(data) && r.CanRoll(data))
        {
            var counts = r.ResonanceCounts();
            if (counts.Max() == 0) r.Roll(-1, DefenseRun.Part.All, data, Draw);
            else
            {
                // 공명하지 않는 기둥 하나를 다시
                int col = Enumerable.Range(0, 4).FirstOrDefault(c => !DefenseRun.Resonates(r.hand[c]));
                if (DefenseRun.Resonates(r.hand[col])) break;
                r.Roll(col, DefenseRun.Part.All, data, Draw);
            }
            for (int col = 0; col < 4; col++)
            {
                int before = Score(r);
                if (r.Flip(col) && Score(r) <= before) r.Flip(col);
            }
        }
    }

    static void Manage(DefenseRun r, Policy p)
    {
        r.CheckAchievements(data);
        // 부적: 가장 강한 동물의 종으로
        int guard = 0;
        while (r.tickets != null && r.tickets.Count > 0 && guard++ < 20)
        {
            var best = r.beasts.Where(b => b.species < 12).OrderByDescending(b => b.tier * 100 + b.level).FirstOrDefault();
            int species = best != null ? best.species : Draw(12);
            if (!r.UseTicket(species, data, Draw)) break;
        }
        // 신수 조합
        foreach (var recipe in DefenseRun.Recipes.Where(x => !x.spirit))
            if (r.CanMake(recipe, null, data)) r.Make(recipe, -1, data);
        // 같은 종 합치기(가장 높은 레벨에 가장 낮은 것을)
        bool changed = true;
        guard = 0;
        while (changed && guard++ < 200)
        {
            changed = false;
            foreach (var g in r.beasts.Where(b => b.species < 12).GroupBy(b => b.species).Where(g => g.Count() >= 2).ToList())
            {
                var list = g.OrderByDescending(b => b.tier * 100 + b.level).ToList();
                var target = list.FirstOrDefault(t => list.Any(f => f != t && r.CanFeed(t, f, data)));
                if (target == null) continue;
                var fodder = list.Where(f => f != target && r.CanFeed(target, f, data)).OrderBy(b => b.tier * 100 + b.level).First();
                if (r.Feed(target.id, fodder.id, data)) { changed = true; break; }
            }
        }
        // 왕 만들기
        if (p.crown) foreach (var b in r.beasts.ToList()) if (r.CanCrown(b, data)) r.Crown(b.id, data);
        // 진영 넘치면 가장 약한 것을 가장 강한(먹을 수 있는) 것에
        guard = 0;
        while (r.LaneCrowded(data) && guard++ < 50)
        {
            int lane = r.LaneCount(0) > r.LaneLimit(data) ? 0 : 1;
            var weak = r.beasts.Where(b => b.lane == lane).OrderBy(b => b.tier * 100 + b.level).First();
            var strong = r.beasts.Where(b => b != weak && r.CanFeed(b, weak, data)).OrderByDescending(b => b.tier * 100 + b.level).FirstOrDefault();
            if (strong == null) { r.beasts.Remove(weak); continue; }   // 먹을 곳이 없으면 버린다(실제로는 드묾)
            r.Feed(strong.id, weak.id, data);
        }
        // 진영 사기: 두 진영이 다 찼고 금전이 넉넉하면
        if (r.CanBuyLane(data) && r.LaneCount(0) + r.LaneCount(1) >= 2 * r.LaneLimit(data) - 1 && r.gold >= r.LaneBuyCost(data) + 100) r.BuyLane(data);
        // 정수: 왕 진화 대기(성체 Lv10 이상)가 있으면 3을 남기고, 나머지로 업그레이드(가장 많은 등급·가장 많은 오행 중 싼 것)
        if (p.upgrades)
        {
            guard = 0;
            while (guard++ < 50)
            {
                int keep = r.beasts.Any(b => b.species < 12 && b.tier == 1 && b.level >= 10) ? data.kingEssence : 0;
                var basic = r.beasts.Where(b => b.species < 12).ToList();
                if (basic.Count == 0) break;
                int stage = basic.GroupBy(b => b.tier).OrderByDescending(g => g.Sum(b => b.level)).First().Key;
                int element = basic.GroupBy(b => data.ElementOf(b.species)).OrderByDescending(g => g.Sum(b => b.level)).First().Key;
                int c1 = r.UpgradeCost(stage, false, data), c2 = r.ElementUpgradeCost(element, data);
                if (Math.Min(c1, c2) > r.essence - keep) break;
                if (c1 <= c2) r.Upgrade(stage, false, data); else r.UpgradeElement(element, data);
            }
        }
        r.EnsurePlaced(data, Draw);
    }

    static void Prepare(DefenseRun r, Policy p)
    {
        guardFortune(r);
        int done = 0;
        while (done < p.spins)
        {
            if (!r.spun)
            {
                if (!r.CanSpin(data)) break;
                r.Spin(data, Draw);
            }
            Reroll(r);
            r.Summon(data, Draw);
            done++;
            Manage(r, p);
        }
        Manage(r, p);
    }

    static void guardFortune(DefenseRun r) { int g = 0; while (r.FortunePending && g++ < 5) r.ChooseFortune(0, data); }

    // 한 라운드 싸움. 반환: 현상금 보스를 다 잡았는지(도전했으면)
    static void Fight(DefenseRun r)
    {
        if (!r.Start(data)) { r.phase = DefenseRun.Phase.Lost; return; }
        int guard = 0;
        while (r.phase == DefenseRun.Phase.Fight && guard++ < 200000) r.Tick(data);
    }

    // 복사본에서 보스 k에 도전해 잡는지
    static bool TryBounty(DefenseRun r, int k)
    {
        var c = Clone(r);
        for (int i = 0; i < c.bountyReady.Length; i++) c.bountyReady[i] = 0;
        c.challenges = new int[c.bountyReady.Length];
        int before = c.bountyTotal;
        c.SetChallenge(true, k, data);
        if (!c.Challenged(k)) return false;
        Fight(c);
        return c.bountyTotal > before;
    }

    static void Main(string[] args)
    {
        string json = File.ReadAllText(args[0]);
        data = JsonSerializer.Deserialize<DefenseData>(json, Opt);
        int seeds = args.Length > 1 ? int.Parse(args[1]) : 60;
        string mode = args.Length > 2 ? args[2] : "avg";
        // 보스 체력·공격 배율 덮어쓰기: hp=..;atk=..(쉼표)
        if (args.Length > 3)
            foreach (var part in args[3].Split(';'))
            {
                var kv = part.Split('=');
                var vals = kv[1].Split(',').Select(int.Parse).ToArray();
                if (kv[0] == "hp") data.bounty.hp = vals;
                else if (kv[0] == "atk") data.bounty.attack = vals;
                else if (kv[0] == "rounds") data.bounty.rounds = vals;
            }
        var p = new Policy { name = mode };
        if (mode == "weak") { p.spins = 1; p.upgrades = false; }
        if (mode == "nobounty") p.bounties = false;
        int bosses = data.bounty.hp.Length;
        int maxW = 30;
        var tries = new int[bosses + 1, maxW + 1];
        var wins = new int[bosses + 1, maxW + 1];
        var firstKill = new List<int>[bosses + 1];
        for (int k = 0; k <= bosses; k++) firstKill[k] = new List<int>();
        int lost = 0;
        var reach = new int[maxW + 1];
        var power = new double[maxW + 1];
        // 보스별 도전 때 전력 구성(새끼·성체·왕·영수·신수) 합: 잡았을 때 / 못 잡았을 때 (열리는 라운드 ~ +3)
        var compWin = new double[bosses + 1, 5]; var compLose = new double[bosses + 1, 5];
        var nWin = new int[bosses + 1]; var nLose = new int[bosses + 1];
        var roundComp = new double[maxW + 1, 5]; var hasKing = new int[maxW + 1];
        for (int s = 0; s < seeds; s++)
        {
            rng = new Random(1000 + s);
            var r = DefenseRun.New(data, Draw);
            r.map = 5;   // 사냥 맵(적 오행 없음)
            var killed = new int[bosses + 1];
            while (r.wave <= maxW)
            {
                int w = r.wave;
                Prepare(r, p);
                reach[w]++;
                double pw = 0;
                foreach (var b in r.beasts) { r.StatsOf(b, data, out int hp, out int atk, out _); pw += Math.Sqrt((double)hp * atk); }
                power[w] += pw;
                foreach (var b in r.beasts) { int t = DefenseRun.IsSpecial(b.species) ? 4 : Math.Min(b.tier, 3); roundComp[w, t]++; if (t == 2) { } }
                if (r.beasts.Any(b => !DefenseRun.IsSpecial(b.species) && b.tier >= 2)) hasKing[w]++;
                // 측정: 열린 보스마다 따로 도전해 본다(쿨타임 무시)
                for (int k = 1; k <= bosses; k++)
                {
                    int open = DefenseRun.BountyOpen(k, data);
                    if (w < open || w > open + 8) continue;
                    tries[k, w]++;
                    bool won = TryBounty(r, k);
                    if (won) wins[k, w]++;
                    if (w <= open + 3)
                    {
                        foreach (var b in r.beasts) { int t = DefenseRun.IsSpecial(b.species) ? 4 : Math.Min(b.tier, 3); if (won) compWin[k, t]++; else compLose[k, t]++; }
                        if (won) nWin[k]++; else nLose[k]++;
                    }
                }
                // 실제 판: 가능한 가장 높은 보스 하나에, 복사본으로 잡힐 때만 도전(감으로 아는 플레이어)
                if (p.bounties)
                    for (int k = bosses; k >= 1; k--)
                        if (r.BountyAvailable(k, data) && TryBounty(r, k))
                        {
                            r.SetChallenge(true, k, data);
                            if (killed[k] == 0) { killed[k] = w; firstKill[k].Add(w); }
                            break;
                        }
                Fight(r);
                if (r.phase == DefenseRun.Phase.Lost) { lost++; break; }
                if (r.phase == DefenseRun.Phase.Clear) r.Advance(data, Draw);
                else break;
            }
        }
        Console.WriteLine($"mode={mode} seeds={seeds} lost={lost}");
        Console.Write("왕 보유율·평균 왕:");
        for (int w = 2; w <= maxW; w += 2) if (reach[w] > 0) Console.Write($" {w}:{100 * hasKing[w] / reach[w]}%/{roundComp[w, 2] / reach[w]:F1}");
        Console.WriteLine();
        Console.Write("power:");
        for (int w = 1; w <= maxW; w += 1) if (reach[w] > 0) Console.Write($" {w}:{power[w] / reach[w]:F0}");
        Console.WriteLine();
        for (int k = 1; k <= bosses; k++)
        {
            Console.Write($"boss{k} ");
            for (int w = 1; w <= maxW; w++) if (tries[k, w] > 0) Console.Write($" r{w}={100 * wins[k, w] / tries[k, w]}%");
            var fk = firstKill[k];
            string Comp(double[,] c, int n) => n == 0 ? "-" : $"새끼 {c[k,0]/n:F1} 성체 {c[k,1]/n:F1} 왕 {c[k,2]/n:F1} 영수 {c[k,3]/n:F1} 신수 {c[k,4]/n:F1} ({n})";
            Console.Write($"\n   잡음: {Comp(compWin, nWin[k])}\n   놓침: {Comp(compLose, nLose[k])}\n  ");
            Console.WriteLine(fk.Count > 0 ? $"  | killed {fk.Count}/{seeds} avgRound {fk.Average():F1}" : "  | never");
        }
    }
}
