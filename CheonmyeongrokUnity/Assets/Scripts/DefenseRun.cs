using System;
using System.Collections.Generic;
using System.Linq;

namespace Cheonmyeongrok
{
    [Serializable] public sealed class DefenseData
    {
        public int waves, gateHp, rerolls, rerollEssence, laneLimit, fuseEssence, bossEvery;
        // 난도 기준 라운드(2026-12-21 사용자 결정): 맵 길이(20·30·40·끝없음)와 상관없이 라운드 w의 난도·마리 수·처치 금전은
        //   늘 curveRounds(40)라운드 판의 w라운드와 같다. 20라운드 맵은 그 앞 20라운드, 끝없는 모드는 40 뒤로도 이어진다.
        //   waves는 맵이 없던 예전 저장의 판 길이로만 쓴다.
        public int curveRounds = 40;
        // 맵(2026-12-21 사용자 결정): kind "element" = 목화토금수 맵(나중에 20라운드 튜토리얼, 2026-12-21 사용자 요청으로 일단 40라운드), "hunt" = 동물 사냥 맵(30~40라운드),
        //   "endless" = 끝없는 모드(waves 0, 라이프가 다할 때까지). soon이면 맵 선택에 '준비 중'으로 잠겨 보인다.
        //   element: 그 맵의 오행(-1 없음, 지금은 배경·분류용). DefenseRun.map은 이 배열의 번호다(0–4는 예전 저장과 같은 목화토금수).
        [Serializable] public sealed class MapRule { public string name, kind, background; public int waves, element = -1; public bool soon; }
        public MapRule[] maps;
        public MapRule MapAt(int index) => maps != null && index >= 0 && index < maps.Length ? maps[index] : null;
        // 진영 마리 수 늘리기(2026-12-17 사용자 결정): 기본 laneLimit(6)에서 금전으로 한 번에 양진·음진 모두 +1, 최대 laneBuyMax번.
        // 비용은 laneBuyGold부터 한 번마다 laneBuyStep씩 오른다(300 → 450 → 600 …).
        public int laneBuyGold = 300, laneBuyStep = 150, laneBuyMax = 6;
        // 라이프(2026-12-17 사용자 결정, 성문 체력 대신): gateHp(10)개로 시작, 적 무리 1마리를 흘릴 때마다 −1, 정규 보스는 −bossLeak.
        // 마지막 라운드 정규 보스를 놓치면 바로 실패. 현상금 보스는 모두 bounty.penalty만큼 닳는다(2026-12-21 마지막 현상금 보스도).
        public int bossLeak = 3;
        // 오행 상극(2026-12-17, 2026-12-21 사용자 결정): 극하는 쪽(목→토, 화→금, 토→수, 금→목, 수→화)은 주는 피해 +counterBonus, 받는 피해 −counterBonus.
        //   아군과 적 모두에 똑같이 적용한다. 적 오행: 오행 맵에서는 모든 적(무리·정규 보스·현상금 보스)이 그 맵 오행(예: 이끼마루 = 목),
        //   그 밖의 맵은 hordeElement가 true면 그 라운드 동물의 오행, 아니면 없음(상극 없음).
        public double counterBonus = .1;
        // 선택 소환권(2026-12-17 사용자 제안): 정규 보스를 잡으면 bossTicket, 현상금 보스 k는 bounty.ticket[k-1], 업적은 Achievement.ticket만큼
        // 동물 하나를 골라 소환하는 권을 받는다. 값 = 등급 + 1(0 없음 · 1 새끼 · 2 성체 · 3 왕). 현상금 보스를 일찍 잡을수록 업적에 쓸 동물을 빨리 모은다.
        public int bossTicket = 2;
        public bool hordeElement;
        public double tick, zoneLeft, zoneRight, moveLeft, moveRight, sight, walkSpeed;
        // 2026-12-22 사용자 요청: 전투 중 어그로가 끌리면 오른쪽 전장(chaseRight까지)으로 쫓아가 싸운다.
        //    진화할수록 빨라진다: 등급(새끼·성체·왕·영수)별 이동 속도 배율 tierMove, 공격 속도 배율 tierHaste. 동물마다 이동 속도는 Unit.move(없으면 1).
        public double chaseRight = .9;
        public double[] tierMove = { 1, 1.1, 1.2, 1.3 }, tierHaste = { 1, 1.08, 1.16, 1.25 };
        public double TierMove(int tier) => tierMove == null || tierMove.Length == 0 ? 1 : tierMove[Math.Min(Math.Max(tier, 0), tierMove.Length - 1)];
        public double TierHaste(int tier) => tierHaste == null || tierHaste.Length == 0 ? 1 : tierHaste[Math.Min(Math.Max(tier, 0), tierHaste.Length - 1)];
        // 그 동물·등급의 기본 공격 주기(초)와 걷는 속도(전장 폭/초). 시너지·대운은 전투 때 따로 곱한다.
        public double PeriodOf(int species, int tier) => UnitAt(species).period / TierHaste(tier);
        public double MoveOf(int species, int tier) => walkSpeed * (UnitAt(species).move > 0 ? UnitAt(species).move : 1) * TierMove(tier);
        public double[] tierAttack, tierHealth, specialAttack, specialHealth, laneTop, laneBottom;
        public int[] specialFodderXp;
        // 흡수 레벨(2026-12-17 사용자 결정, 슬롯바운드식): 합칠 때마다 받는 쪽 레벨 + absorbBase + absorbGrade[제물 등급] + 제물 레벨 ÷ absorbLevelDiv(내림)
        public int absorbBase = 1, absorbLevelDiv = 3;
        public int[] absorbGrade = { 1, 2, 3 };
        // 다른 종 제물이면 오르는 레벨에 곱하는 값(2026-12-18 사용자 결정: 같은 종 보너스, 0.5 = 절반, 반올림·최소 1)
        public double otherSpeciesLevel = 1;
        // ── 조합 시너지(2026-12-15 사용자 결정) ──
        // 오행 시너지: 같은 오행의 서로 다른 종 수(십이지 왕부터·사신·계절 동물)로 elementSynergy[오행].values[종 수]%. 그 오행 동물에게만.
        //   kind: health 체력·attack 공격·guard 방어(%p)·boss 보스 피해·speed 공격 속도. 목 체력, 화 공격, 토 방어, 금 보스 피해, 수 공격 속도.
        // 삼합·방합 시너지: 그 조합 동물 중 영수인 종 수로 trioSynergy[종 수]% 공격 / seasonSynergy[종 수]% 체력. 영수 구성원에게만.
        public SynergyRule[] elementSynergy;
        public int[] trioSynergy, seasonSynergy;
        [Serializable] public sealed class SynergyRule { public string kind; public int[] values; }
        // fodderBonus: 제물 한 마리를 먹을 때마다 받는 쪽 체력·공격에 영구로 더하는 %(단련, 등급과 상관없이 같은 값)
        public int fodderBonus;
        // fodderAbsorb: 제물의 기본 체력·공격(+제물이 흡수해 둔 값) 중 받는 쪽에 영구로 더하는 비율(흡수)
        public double fodderAbsorb;
        // sameSpeciesAbsorb: 같은 종 제물일 때 흡수 비율 배수(2 = 두 배)
        public double sameSpeciesAbsorb = 1;
        // evolveBoost: 진화로 오르는 체력·공격은 그 단계에서 합성으로 오른 양의 이 배수 이상(2 = 두 배)
        public double evolveBoost;
        // 조합 특성 자형: selfPunish 종들(용·말·닭·돼지)은 같은 등급이 필드에 둘 이상이면 체력·공격 × selfPunishRate
        public int[] selfPunish;
        public double selfPunishRate = 1;
        // 처치 경험치(killXp·bossXp)·같은 종 제물 보너스(sameSpeciesXp)·짝 진화(pairEvolve)는 2026-12-17 사용자 결정으로 폐기: 레벨은 흡수로만 오른다.
        // 라운드 적 난도 배율(2026-12-01, 공명 기둥만 소환으로 아군이 약해져 낮춤): 십이지 무리·정규 보스의 체력 × enemyHealth, 공격 × enemyAttack
        public double enemyHealth = 1, enemyAttack = 1;
        // 적 등장 다양화(2026-12-14 사용자 요청): 이동 속도 × enemySpeed, 위아래로 퍼지는 정도 enemySpread
        // (전장 높이 비율: 1이면 전장(양 진영 위 끝 ~ 음 진영 아래 끝) 어디서나, 0이면 구분선 한 줄. 나온 높이로 진영을 정한다),
        // 마리마다 속도 ±enemyPace·크기 ±enemySize, 1~enemyGroup마리씩 무리 지어 나오고, enemyStraggler 확률로 한 마리가 늦게 온다.
        public double enemySpeed = 1, enemySpread, enemyPace, enemySize, enemyStraggler;
        // 십이지 무리 기본 속도(0이면 예전 적 구성 평균). 2026-12-15 보스 걸음과 같게(0.04 → 0.2, 사용자 요청으로 빠르게).
        public double hordeSpeed;
        public int enemyGroup = 1;
        // 영수 조합 정수(2026-12-21 사용자 결정): 베이스 동물 번호(0 쥐 … 11 돼지)마다 다르다. 기본 3, 자형 동물 성체 짝 +2 · 새끼 짝 +1(테스트값).
        public int[] spiritEssence = { 4, 4, 5, 3, 5, 4, 3, 5, 3, 6, 3, 3 };
        // 왕 진화(2026-12-18 사용자 결정): 성체가 Lv13(왕 진화 레벨)에 닿으면 자동으로 진화하지 않고 멈춰 기다리다가, 정수 kingEssence개를 내면 왕이 된다.
        //   초반 정수는 거의 업적에서만 나오므로, 새끼 업적을 먼저 깨야 왕을 만들 수 있다(흡수 레벨로 왕이 너무 빨리 나오던 문제).
        public int kingEssence = 3;
        // 유료 리롤 비용 증가분: 정수 rerollEssence, +step, +2step …
        public int rerollEssenceStep = 1;
        // 라운드 무리 마리 수: 첫 라운드 hordeFirst(+0~1)에서 마지막 라운드 hordeLast까지 고르게 늘어난다(2026-12-15 사용자 요청).
        // 2026-12-17 사용자 요청: 금전을 처치로 받게 되어 첫 라운드부터 금전 100쯤 나오게 1 → 10마리(마지막 30마리 = 금전 300이 상한).
        // 2026-12-21 사용자 요청: 마리 수를 줄여 1·2라운드 1~2마리 → 마지막 라운드 15마리. 라운드 체력·공격 합은 그대로라 한 마리가 그만큼 세다.
        public int hordeFirst = 1, hordeLast = 15;
        // 초반 라운드 무리 난도 배율(2026-12-15 사용자 요청: 1라운드 적 1마리는 새끼 1마리보다 약하게).
        // hordeEarly[k]는 k+1라운드 무리의 체력·공격 합에 곱한다. 배열 밖 라운드는 1.
        public double[] hordeEarly;
        // 금전(2026-12-15 사용자 결정): 명식판 소환 비용은 summonGold부터 한 번마다 summonGoldStep씩 오른다(100 → 150 → 200…, 2026-12-22 사용자 결정: 라운드마다 처음으로 돌아가지 않고 판 내내 오름).
        // 판 시작 goldStart(2026-12-17 사용자 결정: 명식마다 다르던 재성 금전을 없애고 누구나 250으로 시작). 다음 라운드마다 goldPerRound(2026-12-17부터 0) + 이자(남은 금전 interestStep마다 interestGold, 최대 interestMax).
        // 2026-12-17 사용자 요청: 업적 보상을 빼면 한 라운드에 1~2번만 소환하게 시작 금전 250 → 100, 선물 50+50×재성(최대 250) → 50+25×재성(최대 150),
        // 이자 최대 50 → 20, 현상금 보스 금전 200~650 → 100~300으로 줄였다(라운드 수입 100 ≈ 소환 1번, 한 라운드 모으면 2번).
        // 라운드 수입·이자는 테스트값(금전을 모으는 의미). 업적 보상도 금전이다.
        // 처치 금전(2026-12-17 사용자 요청): 라운드 수입 대신 십이지 무리 한 마리를 잡을 때마다 killGold.
        //   흘린 적은 금전을 주지 않는다. 보스는 따로(부적·현상금 보상). killGold는 예전 저장의 적(Enemy.gold 0)에만 쓴다.
        public int killGold = 10;
        // 한 마리 처치 금전(2026-12-21 사용자 결정): 후반일수록 한 마리가 금전을 많이 준다. 첫 라운드 killGoldFirst → 마지막 라운드 killGoldLast(1의 자리까지).
        //   마지막 라운드 15마리 × 26 = 390으로 몬스터 금전이 400을 넘지 않게.
        public int killGoldFirst = 13, killGoldLast = 26;
        // 정규 보스 처치 정수(2026-12-21 사용자 결정): 낮은 라운드는 1개쯤, 높을수록 많이. bossEssence[k]는 k+1번째 정규 보스(10·20·30·40라운드).
        public int[] bossEssence;
        // 적 강화 곡선(2026-12-21 사용자 결정: 정수 업그레이드 없이는 깰 수 없게): 라운드 w의 적 체력·공격 × (1 + enemyUpgrade × enemyUpgradeLevel × (w − 1)).
        //   "라운드마다 enemyUpgradeLevel단계씩 오행 강화(한 단계 enemyUpgrade)를 했다"는 기준. 현상금 보스는 bounty.rounds(목표 라운드)로 센다.
        public double enemyUpgrade = .06, enemyUpgradeLevel = .5;
        public int summonGold = 100, summonGoldStep = 50, goldStart = 250, goldPerRound = 0, interestStep = 100, interestGold = 10, interestMax = 20;
        // 명식의 선물(2026-12-15 사용자 요청, 테스트값): 새 원정 시작 때 ① 띠 동물 새끼 1마리 ② 일간(나) 오행 강화 birthElementUpgrade단계
        //   ③ 일간 음양 진영 강화: 일간이 양이면 양진(위), 음이면 음진(아래) 동물 공격·체력 +birthLaneBonus%.
        //   (2026-12-17 사용자 결정: 명식마다 금액이 달라 좋은 명식을 고르게 되던 재성 금전을 없애고, 누구나 같은 크기로 받는 선물로 바꿈)
        public int birthElementUpgrade = 1, birthLaneBonus = 10;
        public Achievement[] achievements;
        // 명성(2026-12-17 사용자 결정: 업적과 다른 독립 개념): 단계마다 업적 count개 + 임무(현상금 보스 처치) missions회. 보상 칸은 업적과 같은 꼴.
        public Achievement[] fame;
        public Growth basicGrowth, specialGrowth;
        public UpgradeRule upgrade;
        public GambleRule gamble;
        public Unit[] animals, divine, seasonal, spirits;
        public EnemyTypes enemies;
        public Quest[] quests;
        public BountyRule bounty;

        // 레벨 성장: stageStart[i] 레벨에 i단계로 진화, xpPerLevel[i]는 그 단계에서 한 레벨에 필요한 경험치, perLevel은 단계 안 레벨당 능력치 증가율
        [Serializable] public sealed class Growth { public int[] stageStart, xpPerLevel; public int maxLevel; public double perLevel; }
        // 정수 업그레이드(등급 새끼·성체·왕·영수·신수, 오행 목화토금수 모두 같은 규칙, 2026-12-21 사용자 결정: 형평성):
        //   첫 비용 cost, every번 할 때마다 +step(every 0·1이면 매번) = 1·1·2·2·3·3…, 한 번당 공격·체력 +attack%·+health%(작게 여러 번 올리게)
        [Serializable] public sealed class UpgradeRule { public int cost, step, every, attack, health; }
        // 정수 뽑기(2026-12-23 사용자 요청): 금전 cost를 내고 prizes[i] 정수를 weights[i] 비율로 뽑는다(0 = 꽝, 테스트값).
        [Serializable] public sealed class GambleRule { public int cost; public int[] prizes, weights; }

        // 진영 0(양)·1(음)의 가운데, 2는 음양 구분선(보스 길)
        public double LaneCenter(int lane) => lane >= 2 ? (laneBottom[0] + laneTop[1]) / 2 : (laneTop[lane] + laneBottom[lane]) / 2;
        // trait: 기본 특징(2026-12-22 사용자 요청) splash 광역(느리지만 주변 피해) · rapid 속사 · heavy 강타(한 방) · tank 탱커(체력) · strong 강함 · weak 약함. 정보창에 아이콘 칩.
        [Serializable] public sealed class Unit { public string id, name, role, trait; public int hp, attack, element; public double period, range, move; public Skill skill; }
        [Serializable] public sealed class Skill
        {
            public string name, desc;
            public double slow, push, burn, splash, pierce, crit, guard, haste, gather, chill;
            public int quicken, ward;
            // 얼음 가시(등급 스킬): spikesTier 등급 이상이면 강화 공격 차례마다 대상 앞 땅에서 가시가 솟아
            // 같은 줄에서 대상부터 앞쪽 spikesReach까지의 적 모두에게 공격력 × spikes 피해, spikesSlow 감속(spikesFreeze초)
            public double spikes, spikesReach, spikesSlow, spikesFreeze;
            public int spikesTier;
        }
        [Serializable] public sealed class EnemyType { public string name; public int hp, attack, breach, soul; public double period, speed; }
        [Serializable] public sealed class EnemyTypes { public EnemyType wisp, imp, boar, warden, bounty; }
        [Serializable] public sealed class Quest { public string id, name; public int[] members; public bool elements; public int bonus, repair; }
        // 업적(2026-12-15 사용자 요청): members 동물을 종마다 tier 등급으로 count마리씩 동시에 가지면 달성, 업적 칸에서 받으면 금전 gold.
        // 이어지는 업적(2026-12-17 사용자 결정): path는 묶음 이름(spirit 영수 · divine 신수, 업적 창에서 함께 보임), after는 바로 앞 단계 id
        // (앞 단계를 달성해야 이어서 달성). 길을 나눠 막지는 않는다: 둘 다 해내면 둘 다 깬다.
        // kind는 DefenseRun.AchievementProgress 참고(비어 있으면 own). exact면 그 등급만 센다. tiers·counts가 있으면 members마다 등급·마리 수를 따로 둔다(예: 용두사미 = 용 왕 1 · 뱀 새끼 2).
        [Serializable] public sealed class Achievement { public string id, name, goal, kind, path, after; public int[] members, tiers, counts; public int tier, count, gold, essence, missions, ticket, ticketCount; public bool exact; }
        // 현상금 보스 1–5: 보스별 체력 hp·공격력 attack·보상 reward(정수), 다시 도전할 수 있기까지 라운드 cooldowns,
        // 놓쳤을 때 잃는 라이프 penalty(2026-12-21부터 마지막 보스도 penalty만큼). 일반 적처럼 걸어와 앞쪽 아군을 공격하고, 시간 제한은 없다. start 라운드부터 도전 가능.
        // unlock[k-1]: 보스 k를 열려면 달성해야 하는 업적 수(2026-12-17 사용자 결정, 어떤 업적이든 개수로 센다).
        [Serializable] public sealed class BountyRule { public int start, cooldown; public double limit, x, stop; public int[] hp, attack, reward, gold, cooldowns, penalty, unlock, ticket, ticketCount, rounds, opens; }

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
        // 토 영물 도깨비(종 20): 조합식은 지웠다. 예전 저장에 남은 도깨비는 그대로 싸운다.
        public const int Dokkaebi = 20, Dog = 10, Ox = 1, Monkey = 8;
        public const int Center = 2;
        // 같은 오행의 반대 음양 지지: 子↔亥, 丑↔辰, 寅↔卯, 巳↔午, 未↔戌, 申↔酉
        static readonly int[] OppositeBranch = { 11, 4, 3, 2, 1, 6, 5, 10, 9, 8, 7, 0 };

        public enum Phase { Prepare, Arrange, Fight, Clear, Won, Lost }
        public enum Part { Stem, Branch, All }
        public enum Bounty { None, Waiting, Active, Killed, Escaped }

        public Phase phase;
        public Bounty bounty;
        public int wave = 1, gate, essence, soul, rolls, buff, tickCount, spawned, defeated, leaks, nextId, bossTicks, difficulty = 1, nextBounty;
        // 현상금 보스 1–6에 각각 다시 도전할 수 있는 라운드(nextBounty는 예전 저장 호환용)
        public int[] bountyReady;
        // 현상금 보스 중복 도전(2026-12-01 사용자 결정): challenges[k-1] = 1이면 이번 라운드에 보스 k에 도전한다(여럿 가능).
        // bountyBosses는 이번 전투에 나올 보스 번호들, bountyKills는 이번 전투에서 잡은 수. challenge·difficulty는 예전 저장 호환용.
        public int[] challenges = new int[5];
        public List<int> bountyBosses = new List<int>();
        public int bountyKills;
        // 예전 처치 경험치 합(2026-12-17 처치 경험치 폐기, 저장 호환용으로만 남김)
        public int trainedXp;
        // 경험치 배율 버전(2026-12-01 처치 경험치 1 기준으로 모든 경험치 ×5). 0이면 예전 저장 → Migrate에서 ×5로 옮긴다.
        public const int XpScale = 5;
        public int xpScale;
        // 흡수 레벨 버전(2026-12-17). 0이면 경험치 막대 시절 저장 → Migrate에서 기본 동물의 남은 경험치를 비운다(레벨은 그대로).
        public int absorbVersion;
        public bool challenge;
        // 대운: fortunes는 지금까지 고른 대운 번호, fortuneOffer는 지금 고를 후보 3개(없으면 null이나 빈 배열)
        public List<int> fortunes = new List<int>();
        public int[] fortuneOffer;
        // 회두 대운: 이번 라운드에 진영별(양·음) 부활을 이미 썼으면 1
        public int[] revived = new int[2];
        public int[] hand;
        // summoned: 이번 원정에서 지금까지 소환한 동물 수(목화토금수별). 오행 비율 표시용.
        public int[] summoned;
        public int[] seen = new int[12], wards = new int[2], upgrades = new int[4], specialUpgrades = new int[1], elementUpgrades = new int[5];
        public double[] chill = new double[2];
        public List<string> claimed = new List<string>();
        // 금전과 업적: achieved는 달성한 업적 id, rewarded는 보상을 받은 업적 id. goldVersion 0은 금전 이전 저장(Migrate에서 goldStart를 준다).
        // summons: 이 판에서 금전으로 돌린 횟수(다음 소환 비용 계산, 2026-12-22부터 라운드가 바뀌어도 이어짐)
        public int gold, goldVersion, summons;
        // laneBought: 금전으로 늘린 진영 마리 수(양진·음진 공통). laneVersion 0은 진영 8마리 시절 저장(Migrate에서 +2를 줘 8마리를 지킨다).
        public int laneBought, laneVersion;
        // gate는 라이프 개수다. lifeVersion 0은 성문 체력(100) 시절 저장(Migrate에서 10분의 1로 바꾼다).
        public int lifeVersion;
        // 병맛 업적 기록: peeked = 업적 창을 열어 봤다, pets = 띠 동물을 쓰다듬은(누른) 횟수, birthAnimal = 선물로 받은 띠 동물(-1이면 모든 동물)
        public bool peeked;
        // 꽝 업적: 공명 없이 소환해 빈손이었다(한 판에 한 번만 달성)
        public bool blanked;
        // 이번에 새로 달성한 업적(화면이 '업적 달성' 알림을 띄우고 비운다, 저장하지 않음)
        [NonSerialized] public List<DefenseData.Achievement> freshAchievements = new List<DefenseData.Achievement>();
        // 이번에 무리를 잡아 얻은 금전(화면이 적 자리에 "+n"을 띄우고 비운다, 저장하지 않음, 2026-12-21 사용자 요청)
        public struct GoldDrop { public int lane, amount; public double x, dy; }
        [NonSerialized] public List<GoldDrop> goldDrops;
        public int pets, birthAnimal = -1;
        // 오락가락 업적(2026-12-21): 한 판에 음양 전환한 횟수
        public int flips;
        // 이번 판 정수 뽑기 횟수(기록용)
        public int gambles;
        // 명식의 선물 ③: 강해지는 진영(0 양 · 1 음, -1 없음 = 예전 저장·연습 판)
        public int birthLane = -1;
        // 선택 소환권: 받은 권마다 소환할 등급(1 성체 · 2 왕). 정비 때 십이지 중 하나를 골라 쓴다.
        public List<int> tickets = new List<int>();
        public List<string> achieved = new List<string>(), rewarded = new List<string>();
        // 이룬 명성 단계 id(업적과 따로 센다). 예전 저장은 achieved에 섞여 있던 명성 id를 Migrate에서 이리로 옮긴다.
        public List<string> fameReached = new List<string>();
        // 맵(2026-12-17 사용자 요청): 판을 시작할 때 고른 전장(0–4, 목화토금수 순 배경). 그 판은 끝까지 그 맵. -1은 맵 이전 저장(라운드 동물 오행 배경).
        public int map = -1;
        public List<string> log = new List<string>();
        public List<Beast> beasts = new List<Beast>();
        public List<Ally> allies = new List<Ally>();
        public List<Enemy> enemies = new List<Enemy>();

        // 보유 동물. tier는 진화 단계(레벨로 정해짐), xp는 현재 레벨 안의 경험치, x·y는 전장 비율 좌표다.
        // bonus: 단련(제물을 먹을 때마다 쌓이는 체력·공격 % 보너스, 진화해도 유지). 예전 저장은 0.
        // train: 예전 수련치(지금은 쓰지 않음, 예전 저장을 옮길 때만 경험치로 바꾼다).
        // bonusAttack·bonusHealth: 흡수(제물 기본 능력치의 fodderAbsorb만큼 영구로 더한 공격·체력). 예전 저장은 0.
        // stageHealth·stageAttack: 지금 진화 단계에서 합성으로 오른 체력·공격 합(진화 보너스 계산용, 진화하면 0).
        [Serializable] public sealed class Beast { public int id, species, tier, level, xp, lane, bonus, bonusAttack, bonusHealth, stageHealth, stageAttack; public double x, y, train; }

        // 전투 중 개체. 전투를 시작할 때 보유 동물로부터 만든다. strike·tx·ty는 공격 연출용, dealt·taken은 이번 라운드 통계(준·받은 피해).
        [Serializable] public sealed class Ally
        {
            // owner: 이 전투 개체를 만든 보유 동물 id(수련치를 돌려줄 곳, 예전 저장은 -1)
            public int lane, species, tier, level, casts, cycle, owner = -1;
            // hy: 전투 시작 때 세로 자리. 적이 없으면 이 자리로 돌아간다(옛 저장은 0이라 y로 대신한다).
            public double x, y, hy, hp, maxHp, attack, period, cooldown, range, strike, tx, ty, dealt, taken;
            // 조합 시너지로 더한 방어(0~1에 더하는 값)·보스 피해 %(예전 저장은 0)
            public double guardBonus, bossDamage;
            // 걷는 속도(전장 폭/초, 예전 저장은 0 → walkSpeed)
            public double speed;
            // 오행과 상극 피해 배율(counter = DefenseData.counterBonus, 예전 저장은 0이라 상극 피해 없음)
            public int element;
            public double counter;
        }

        [Serializable] public sealed class Enemy
        {
            public string type;
            // art: 그림 이름(Art/enemies/ 아래). 비어 있으면 type을 그림 이름으로 쓴다. 보스는 십이지 무리 그림을 크게 그린다.
            public string art;
            // soul·breach: 십이지 무리 적만 쓴다(라운드 합을 그 라운드 마리 수에 나눈 몫). 예전 적은 0이고 EnemyType 값을 쓴다.
            // boss: 현상금 보스 번호(1–5, 아니면 0). 예전 저장의 현상금 보스는 0이라 difficulty로 대신한다.
            public int lane, attack, burnOwner = -1, soul, breach, boss;
            // gold: 십이지 무리 한 마리 처치 금전(라운드 합을 마리 수에 나눈 몫, 2026-12-21). 예전 저장은 0이라 killGold를 쓴다.
            public int gold;
            // killer: 막타를 친 아군 번호(처치 경험치를 받을 곳, 없으면 -1)
            public int killer = -1;
            // 오행(0 목 · 1 화 · 2 토 · 3 금 · 4 수, -1 없음). 아직 적 오행을 정하지 않아 기본은 없음(DefenseData.hordeElement).
            public int element = -1;
            public double hp, maxHp, x, cooldown, slow, slowLeft, burn, burnLeft;
            // dy: 진영 가운데에서 벗어난 세로 위치(전장 높이 비율), pace: 속도 배율, scale: 크기 배율.
            // 예전 저장은 0이라 가운데·배율 1로 친다(Pace·Scale).
            public double dy, pace, scale;
            public double Pace => pace > 0 ? pace : 1;
            public double Scale => scale > 0 ? scale : 1;
        }

        public int RoundsToBoss(DefenseData data) => (data.bossEvery - wave % data.bossEvery) % data.bossEvery;

        public static int Stem(int card) => card % 10;
        public static int Branch(int card) => card % 12;
        public static int StemElement(int card) => Stem(card) / 2;
        public static bool Resonates(int card) => StemElement(card) == BranchElements[Branch(card)];
        // 신수(사신·계절 동물, 종 12–19)는 단계 없는 독립 개체다(2026-12-01 확정). 능력치·전투 효과는 예전 3단계 값을 쓰므로
        // 내부 tier는 항상 DivineTier(2)로 둔다. 기본 동물은 4등급(새끼·성체·왕·영수).
        public const int DivineTier = 2;
        public static bool IsSpecial(int species) => species >= 12 && species < 20;
        public static int MaxTier(int species) => IsSpecial(species) ? DivineTier : 3;
        public static string TierName(int species, int tier) => IsSpecial(species) ? "신수" : TierNames[tier];
        static int Round(double value) => (int)Math.Floor(value + .5);
        static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;
        static double Effect(double value, int tier) => value * (1 + .5 * tier);
        static int[] Deal(Func<int, int> draw) => Enumerable.Range(0, 4).Select(_ => draw(60)).ToArray();

        // 판을 처음 시작할 때는 첫 명식이 이미 나와 있어 '돌리기' 없이 바로 '소환'(무료 리롤 2회부터, 2026-12-18 사용자 요청)
        public static DefenseRun New(DefenseData data, Func<int, int> draw) =>
            new DefenseRun { gate = data.gateHp, hand = Deal(draw), spun = true, nextBounty = data.bounty.start, summoned = new int[5], gold = data.goldStart, goldVersion = 1, laneVersion = 1, lifeVersion = 1,
                bountyReady = Enumerable.Repeat(data.bounty.start, data.bounty.hp.Length).ToArray(), challenges = new int[data.bounty.hp.Length], hordeSeed = draw(1000000), xpScale = XpScale, absorbVersion = 1 };

        // 난도 레벨: 맵 길이가 아니라 난도 기준 라운드(curveRounds)로 센다(끝없는 모드는 40 뒤로도 계속 오른다).
        public double Level(DefenseData data) => 1 + (wave - 1) * 19.0 / Math.Max(1, CurveRounds(data) - 1);
        static int CurveRounds(DefenseData data) => data.curveRounds > 1 ? data.curveRounds : Math.Max(2, data.waves);
        // 이 판의 맵 길이(라운드 수). 0이면 끝없는 모드. 맵이 없던 예전 저장은 data.waves.
        public int Waves(DefenseData data) { var m = data.MapAt(map); return m != null ? m.waves : data.waves; }
        // 이 판 맵의 오행(오행 맵만, 사냥·끝없는 길·맵 이전 저장은 -1)
        public int MapElement(DefenseData data) { var m = data.MapAt(map); return m != null && m.kind == "element" ? m.element : -1; }
        public bool Endless(DefenseData data) => Waves(data) <= 0;
        public bool LastRound(DefenseData data) => !Endless(data) && wave >= Waves(data);
        public bool BossRound(DefenseData data) => wave % data.bossEvery == 0;
        // 라운드 적 수: 십이지 무리 HordeCount마리 + 정규 보스 라운드면 산문귀 1
        public int EncounterCount(DefenseData data) => HordeCount(data) + (BossRound(data) ? 1 : 0);

        // 이번 라운드 무리 마리 수(2026-12-15 사용자 요청): 첫 라운드 hordeFirst(1)마리에서 마지막 라운드 hordeLast(15)마리까지
        // 라운드마다 고르게 늘어나고, 라운드마다 0~1마리를 더 얹는다(판 씨앗으로 정해져 이어 해도 같다). 라운드 난도 합은 마리 수와 상관없이 같다.
        // 2026-12-21: 마리 수가 라운드마다 줄지 않게, 0~1마리 덤은 다음 라운드 기본 마리 수를 넘지 않을 때만 얹는다.
        public int HordeCount(DefenseData data)
        {
            int last = Math.Max(Math.Max(1, data.hordeFirst), data.hordeLast);
            int n = HordeBase(data, wave), bonus = Mix(hordeSeed ^ 0x165667B1, wave) % 2;
            if (bonus > 0 && n + 1 <= HordeBase(data, wave + 1)) n++;
            return Math.Min(last, n);
        }

        // 라운드 w의 기본 마리 수(첫 라운드 hordeFirst → 마지막 라운드 hordeLast로 고르게, 마지막 뒤로는 hordeLast)
        static int HordeBase(DefenseData data, int w)
        {
            int first = Math.Max(1, data.hordeFirst), last = Math.Max(first, data.hordeLast);
            double t = Math.Min(1, (w - 1) / (double)(CurveRounds(data) - 1));   // 기준 라운드 뒤(끝없는 모드)는 마지막 값 그대로
            return (int)Math.Floor(first + (last - first) * t);
        }

        // 이번 라운드 무리 한 마리 처치 금전(첫 라운드 killGoldFirst → 마지막 라운드 killGoldLast). 설정이 없으면 killGold.
        public int KillGold(DefenseData data)
        {
            if (data.killGoldFirst <= 0) return data.killGold;
            double t = Math.Min(1, (wave - 1) / (double)(CurveRounds(data) - 1));
            return Round(data.killGoldFirst + (data.killGoldLast - data.killGoldFirst) * t);
        }

        // 적 강화 배율(2026-12-21): 라운드 w까지 오행 강화를 꾸준히 했다는 기준으로 적 체력·공격을 올린다.
        public static double EnemyUpgradeScale(int w, DefenseData data) => 1 + data.enemyUpgrade * data.enemyUpgradeLevel * Math.Max(0, w - 1);
        // 현상금 보스는 도전한 라운드가 아니라 그 보스의 목표 라운드(bounty.rounds)로 센다(늦게 도전해도 더 세지지 않게).
        static double BountyScale(int boss, DefenseData data) =>
            data.bounty.rounds != null && boss >= 1 && boss <= data.bounty.rounds.Length ? EnemyUpgradeScale(data.bounty.rounds[boss - 1], data) : 1;

        // 정규 보스가 나오는 순번(무리가 적으면 무리 뒤)
        int BossSlotOf(DefenseData data) => Math.Min(BossSlot, HordeCount(data));
        // 예전 구성(먹불이·탈깨비·돌엄니 몇 마리 + 보스)의 적 수. 난도 환산에만 쓴다.
        int LegacyCount(DefenseData data) => 3 + (int)Math.Ceiling(Level(data) * .43) + (BossRound(data) ? 1 : 0);
        static string LegacyType(int i, int wave) => wave >= 3 && (i + wave) % 4 == 0 ? "boar" : (i + wave) % 3 == 0 ? "imp" : "wisp";

        // ── 십이지 무리(2026-12-01 사용자 결정): 한 라운드에는 한 동물만 나온다(마리 수는 HordeCount, 라운드마다 늘어난다).
        //    라운드 1–12, 13–24, 25–36, 37–40마다 12동물이 빠짐없이 한 번씩(순서는 판마다 섞음) 나오고,
        //    그 동물의 그림 18종은 섞은 순서로 고르게 나온다(마리 수가 18을 넘으면 나머지는 나올 때마다 시작점을 옮긴다).
        //    능력치는 그 라운드 예전 구성의 체력 합·초당 공격력 합·소울 합·성문 피해 합·평균 속도를 그 마리 수에 나눠 난도를 예전과 같게 맞춘다. ──
        public static readonly string[] HordeAnimals = { "rat", "ox", "tiger", "rabbit", "dragon", "snake", "horse", "goat", "monkey", "rooster", "dog", "pig" };
        public const int HordeSize = 30, HordeVariants = 18;
        // 정규 보스(산문귀)가 나오는 순번(예전 3번째/약 12마리 ≈ 31마리 중 6번째)
        const int BossSlot = 5;
        // 판마다 동물 순서를 섞는 씨앗(저장된다. 예전 저장은 0)
        public int hordeSeed;
        [NonSerialized] DefenseData.EnemyType hordeCard;
        [NonSerialized] int hordeWave;

        public static bool IsHorde(string type) => type != null && type.Length > 3 && type[type.Length - 3] == '-';

        static int Mix(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u;
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        static int[] Shuffled(int n, int seed)
        {
            var list = new int[n];
            for (int i = 0; i < n; i++) list[i] = i;
            for (int i = n - 1; i > 0; i--) { int j = Mix(seed, i) % (i + 1); (list[i], list[j]) = (list[j], list[i]); }
            return list;
        }

        // 이번 라운드 동물(HordeAnimals 번호)
        public int HordeAnimal() => Shuffled(12, Mix(hordeSeed, (wave - 1) / 12))[(wave - 1) % 12];

        // 이번 라운드 h번째 무리 적의 그림 번호(0–17)
        int HordeVariant(int h)
        {
            int appearance = (wave - 1) / 12, k = Shuffled(Math.Max(HordeSize, h + 1), Mix(hordeSeed ^ 0x5BD1E995, wave))[h];
            return k < HordeVariants ? k : (appearance * 12 + k - HordeVariants) % HordeVariants;
        }

        // 이번 라운드 무리 능력치. hp·soul·breach는 라운드 합(한 마리 몫은 Share), attack·period·speed는 한 마리 값.
        // 공격력이 정수라 반올림 오차가 생기므로 공격 주기를 조정해 초당 공격력 합을 예전과 똑같이 맞춘다.
        DefenseData.EnemyType Horde(DefenseData data)
        {
            if (hordeCard != null && hordeWave == wave) return hordeCard;
            double level = Level(data), hp = 0, dps = 0, period = 0, speed = 0;
            int soulSum = 0, breachSum = 0, n = 0, count = LegacyCount(data);
            for (int i = 0; i < count; i++)
            {
                if (BossRound(data) && i == 2) continue;
                var card = data.EnemyAt(LegacyType(i, wave));
                hp += card.hp * (1 + (level - 1) * .258) * (1 + (level - 1) * .22);
                dps += card.attack * (1 + (level - 1) * .215) * (1 + (level - 1) * .19) / card.period;
                period += card.period; speed += card.speed; soulSum += card.soul; breachSum += card.breach; n++;
            }
            period /= n;
            double early = data.hordeEarly != null && wave - 1 < data.hordeEarly.Length ? data.hordeEarly[wave - 1] : 1;
            double upgraded = EnemyUpgradeScale(wave, data);
            hp *= early * upgraded;
            dps *= data.enemyAttack * early * upgraded;
            int size = HordeCount(data);
            int attack = Math.Max(1, Round(dps * period / size));
            hordeCard = new DefenseData.EnemyType
            {
                name = HordeAnimals[HordeAnimal()], hp = Math.Max(size, Round(hp * data.enemyHealth)),
                attack = attack, period = attack * size / dps, speed = speed / n, soul = soulSum, breach = breachSum
            };
            hordeWave = wave;
            return hordeCard;
        }

        // 합 total을 size마리에 나눴을 때 h번째 몫(몫의 합 = total)
        static int Share(int total, int h, int size) => total * (h + 1) / size - total * h / size;

        DefenseData.EnemyType CardOf(Enemy enemy, DefenseData data) => IsHorde(enemy.type) ? Horde(data) : data.EnemyAt(enemy.type);

        // 보스 그림: 정규 보스는 그 라운드 동물, 현상금 보스는 판·라운드·난도로 정한 동물. 그림 18종 중 하나를 고른다.
        string BossArt(int animal, int salt) => $"{HordeAnimals[animal]}-{Mix(hordeSeed, wave * 97 + salt) % HordeVariants + 1:D2}";

        // ── 대운(大運, 2026-12-01 사용자 결정): 10·20·30·40라운드가 시작할 때 셋 중 하나를 골라 판이 끝날 때까지 갖는다.
        //    이름은 사주의 신살·운에서 빌렸고, 효과는 게임이 만든 것이다. 같은 대운은 다시 나오지 않는다. ──
        public enum Fortune { LeapMonth, Surrender, Mirror, Courier, Blossom, Patron, Fee, Tyrant, Void, Return }
        public const int FortuneEvery = 10, FortuneChoices = 3;
        public static readonly string[] FortuneNames = { "윤달", "귀순", "반조살", "역마살", "도화살", "천을귀인", "복채", "괴강살", "공망", "회두" };
        public static readonly string[] FortuneHanja = { "閏月", "歸順", "反照", "驛馬", "桃花", "天乙", "卜債", "魁罡", "空亡", "回頭" };
        public static readonly string[] FortuneLines =
        {
            "달력에 없는 달이 끼어든다", "무리의 막내가 고개를 숙인다", "아픔이 거울처럼 되돌아간다", "발밑에 바람이 분다",
            "적이 넋을 놓고 걷는다", "하늘의 귀인이 목숨을 보탠다", "운명값을 곱절로 받는다", "가장 센 자가 더 세진다",
            "다섯 중 하나는 빈 껍데기", "쓰러진 자가 고개를 돌려 일어선다"
        };
        public static readonly string[] FortuneEffects =
        {
            "매 라운드 무료 리롤 +1", "라운드를 막을 때마다\n그 라운드 동물 새끼 1마리 합류", "아군이 받은 피해의 40%를\n때린 적에게 되돌림",
            "아군 공격 속도 +25%", "적 이동 속도 −25%", "라이프 +3\n5라운드를 막을 때마다 +1", "적 처치 금전 2배",
            "진영마다 레벨이 가장 높은 1마리\n공격·체력 2배", "적 무리 5마리 중 1마리는\n체력 1", "라운드마다 진영별로\n처음 쓰러진 1마리가 체력 50%로 부활"
        };

        public bool Has(Fortune f) => fortunes != null && fortunes.Contains((int)f);
        public bool FortunePending => fortuneOffer != null && fortuneOffer.Length > 0;

        // 아직 고르지 않은 대운 중 3개를 균등 추첨해 후보로 낸다.
        void OfferFortune(Func<int, int> draw)
        {
            fortunes ??= new List<int>();
            var pool = Enumerable.Range(0, FortuneNames.Length).Where(f => !fortunes.Contains(f)).ToList();
            var offer = new List<int>();
            while (offer.Count < FortuneChoices && pool.Count > 0)
            {
                int k = draw(pool.Count);
                offer.Add(pool[k]);
                pool.RemoveAt(k);
            }
            fortuneOffer = offer.Count > 0 ? offer.ToArray() : null;
        }

        public bool ChooseFortune(int slot, DefenseData data)
        {
            if (!FortunePending || slot < 0 || slot >= fortuneOffer.Length) return false;
            int f = fortuneOffer[slot];
            fortunes ??= new List<int>();
            fortunes.Add(f);
            fortuneOffer = null;
            if (f == (int)Fortune.Patron) gate += 3;
            log.Clear();
            log.Add($"대운 · {FortuneNames[f]}");
            return true;
        }
        public int LaneCount(int lane) => beasts.Count(b => b.lane == lane);
        // 쓰다듬기(병맛 업적): 띠 동물을 누르면 1번 센다. 셌으면 true.
        public bool Pet(int id)
        {
            var b = Find(id);
            if (b == null || (birthAnimal >= 0 && b.species != birthAnimal)) return false;
            pets++;
            return true;
        }
        // 진영마다 둘 수 있는 마리 수 = 기본 laneLimit + 금전으로 늘린 수
        public int LaneLimit(DefenseData data) => data.laneLimit + laneBought;
        public bool LaneCrowded(DefenseData data) => LaneCount(0) > LaneLimit(data) || LaneCount(1) > LaneLimit(data);
        public bool LaneBuyLeft(DefenseData data) => laneBought < data.laneBuyMax;
        public int LaneBuyCost(DefenseData data) => data.laneBuyGold + laneBought * data.laneBuyStep;
        public bool CanBuyLane(DefenseData data) => Editable && LaneBuyLeft(data) && gold >= LaneBuyCost(data);

        // 금전으로 양진·음진 마리 수 제한을 함께 +1 한다.
        public bool BuyLane(DefenseData data)
        {
            if (!CanBuyLane(data)) return false;
            gold -= LaneBuyCost(data);
            laneBought++;
            return true;
        }
        public Beast Find(int id) => beasts.FirstOrDefault(b => b.id == id);
        public bool Editable => phase == Phase.Prepare || phase == Phase.Arrange;

        // ── 명식과 리롤 ──
        public int FreeRolls(DefenseData data) => data.rerolls + (Has(Fortune.LeapMonth) ? 1 : 0);
        public bool FreeRoll(DefenseData data) => rolls < FreeRolls(data);
        public int FreeRollsLeft(DefenseData data) => Math.Max(0, FreeRolls(data) - rolls);
        // 다음 리롤 정수 비용(2026-12-15 사용자 요청): 무료를 다 쓴 뒤 rerollEssence부터 한 번마다 rerollEssenceStep씩 늘어난다(라운드 시작·돌리기하면 처음부터).
        public int RollCost(DefenseData data) => FreeRoll(data) ? 0 : data.rerollEssence + (rolls - FreeRolls(data)) * data.rerollEssenceStep;
        // 명식 단계와 정비 단계는 하나처럼 쓴다(2026-12-15). 리롤·전환은 돌리기 뒤에만(2026-12-18).
        // 돌리기(spun) 뒤에만 리롤·음양 전환을 할 수 있다(2026-12-18 사용자 결정).
        public bool CanRoll(DefenseData data) => Editable && !FortunePending && spun && essence >= RollCost(data);

        // column -1이면 행 전체, Part.All은 기둥(또는 네 기둥) 전체. 천간·지지 리롤은 상대 글자의 음양에 맞는 후보에서 균등 추첨한다.
        public bool Roll(int column, Part part, DefenseData data, Func<int, int> draw)
        {
            if (!CanRoll(data) || column < -1 || column >= hand.Length) return false;
            essence -= RollCost(data);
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
            if (!Editable || !spun || FortunePending || column < 0 || column >= hand.Length) return false;
            int stem = Stem(hand[column]) ^ 1, branch = OppositeBranch[Branch(hand[column])];
            for (int candidate = stem; candidate < 60; candidate += 10)
                if (Branch(candidate) == branch) { hand[column] = candidate; flips++; return true; }
            return false;
        }

        // ── 소환 규칙(2026-12-01 확정): 공명한 기둥(천간·지지 오행이 같은 기둥)만 소환한다.
        //    같은 동물(같은 지지) 공명 수 1·2·3·4개 → 그 동물 1마리를 새끼(Lv1)·성체(Lv5)·왕(Lv13)·영수(Lv20)로.
        //    공명하지 않은 기둥은 아무것도 소환하지 않는다. 판정은 음양 전환 뒤의 실제 지지 기준이다. ──
        // 지지별 공명 기둥 수(길이 12)
        public int[] ResonanceCounts()
        {
            var counts = new int[12];
            foreach (int card in hand) if (Resonates(card)) counts[Branch(card)]++;
            return counts;
        }

        // ── 신수 = 필드 조합(2026-12-24 사용자 결정: 사신은 방합, 계절 동물은 삼합). 대장은 신수와 오행·음양이 같은 가운데 동물(子·午·卯·酉).
        //    사신 = 방합 세 동물 왕 1마리씩(寅★卯辰 청룡·巳★午未 주작·申★酉戌 백호·亥★子丑 현무).
        //    계절 동물 = 삼합 가운데 동물 왕 + 성체 + 새끼(亥★卯未 봄사슴·寅★午戌 여름제비·巳★酉丑 가을다람쥐·申★子辰 겨울여우).
        //    같은 왕이 사신과 계절 동물 두 조합식의 베이스가 된다(RecipesOf). 신수는 대장 자리에 생기고 진영도 대장을 따른다.
        //    지지 조합(삼합·방합)은 전통에서 가져왔고, 신수 조합과 효과는 게임이 만든 것이다. ──
        public const int LeaderTier = 2, MemberTier = 1;

        // ── 조합식: 결과 = 베이스 + 재료(+ 정수). 신수 8종(대장 왕 + 성체 2)과 영수 12종(spirit, 아래 SpiritRecipes)이 있다(토 도깨비 조합식은 2026-12-01 사용자 결정으로 지움).
        //    species[0]·tiers[0]이 베이스, 나머지가 재료다. 화면의 조합표와 정보창 아래 재료 줄이 이 표를 그린다. ──
        public sealed class Recipe { public int result; public int[] species, tiers; public bool essence, spirit; }

        // ── 조합 재료(2026-12-22 사용자 결정: 모두 똑같으면 외우기 어려워 다양하게):
        //    새끼는 늘 한 종류만 2마리(가끔 3마리), 성체는 한 종류 2마리(가끔 3마리)이거나 두 종류 1마리씩.
        //    { 결과, 베이스(왕), 성체…, -1, 새끼 종, 새끼 마리 수 } ──
        // 사신(방합): { 결과, 베이스 왕, 재료 왕, 재료 왕 }
        static readonly int[][] GuardianTable =
        {
            new[] { 12, 3, 2, 4 },     // 청룡: 토끼 왕 + 호랑이 왕 + 용 왕(寅卯辰)
            new[] { 13, 6, 5, 7 },     // 주작: 말 왕 + 뱀 왕 + 양 왕(巳午未)
            new[] { 14, 9, 8, 10 },    // 백호: 닭 왕 + 원숭이 왕 + 개 왕(申酉戌)
            new[] { 15, 0, 11, 1 },    // 현무: 쥐 왕 + 돼지 왕 + 소 왕(亥子丑)
        };
        // 계절 동물(삼합): { 결과, 베이스(왕), 성체…, -1, 새끼 종, 새끼 마리 수 }
        static readonly int[][] DivineTable =
        {
            new[] { 16, 3, 11, 7, -1, 7, 2 },     // 봄사슴: 토끼 왕 + 돼지·양 성체 + 양 새끼 2(亥卯未)
            new[] { 17, 6, 2, 2, -1, 10, 3 },     // 여름제비: 말 왕 + 호랑이 성체 2 + 개 새끼 3(寅午戌)
            new[] { 18, 9, 5, 1, -1, 1, 3 },      // 가을다람쥐: 닭 왕 + 뱀·소 성체 + 소 새끼 3(巳酉丑)
            new[] { 19, 0, 4, 8, -1, 8, 2 },      // 겨울여우: 쥐 왕 + 용·원숭이 성체 + 원숭이 새끼 2(申子辰)
        };
        // 영수 조합: 그 동물 왕 Lv30(만렙) + 성체 + 새끼 + 정수(spiritEssence). 성체에는 육합 짝 동물이 들어가고, 새끼는 열두 동물이 한 번씩 쓰인다.
        static readonly int[][] SpiritTable =
        {
            new[] { 0, 0, 1, 1, -1, 11, 2 },      // 쥐: 소 성체 2 + 돼지 새끼 2
            new[] { 1, 1, 0, 5, -1, 9, 2 },       // 소: 쥐·뱀 성체 + 닭 새끼 2
            new[] { 2, 2, 11, 6, -1, 3, 3 },      // 호랑이: 돼지·말 성체 + 토끼 새끼 3
            new[] { 3, 3, 10, 10, 10, -1, 0, 2 }, // 토끼: 개 성체 3 + 쥐 새끼 2
            new[] { 4, 4, 9, 8, -1, 5, 2 },       // 용: 닭·원숭이 성체 + 뱀 새끼 2
            new[] { 5, 5, 8, 8, -1, 4, 2 },       // 뱀: 원숭이 성체 2 + 용 새끼 2
            new[] { 6, 6, 7, 10, -1, 2, 3 },      // 말: 양·개 성체 + 호랑이 새끼 3
            new[] { 7, 7, 6, 6, -1, 1, 3 },       // 양: 말 성체 2 + 소 새끼 3
            new[] { 8, 8, 5, 0, -1, 10, 2 },      // 원숭이: 뱀·쥐 성체 + 개 새끼 2
            new[] { 9, 9, 4, 1, -1, 6, 2 },       // 닭: 용·소 성체 + 말 새끼 2
            new[] { 10, 10, 3, 3, -1, 8, 3 },     // 개: 토끼 성체 2 + 원숭이 새끼 3
            new[] { 11, 11, 2, 2, 2, -1, 7, 2 },  // 돼지: 호랑이 성체 3 + 양 새끼 2
        };

        public static readonly Recipe[] Recipes = BuildRecipes();

        static Recipe[] BuildRecipes()
        {
            var list = new List<Recipe>();
            foreach (var row in GuardianTable)
                list.Add(new Recipe { result = row[0], species = new[] { row[1], row[2], row[3] }, tiers = new[] { LeaderTier, LeaderTier, LeaderTier } });
            foreach (var row in DivineTable) list.Add(FromRow(row, false));
            foreach (var row in SpiritTable) list.Add(FromRow(row, true));
            return list.ToArray();
        }

        static Recipe FromRow(int[] row, bool spirit)
        {
            int cut = Array.IndexOf(row, -1, 2), cub = row[cut + 1], cubs = row[cut + 2];
            var species = new List<int> { row[1] };
            var tiers = new List<int> { LeaderTier };
            for (int k = 2; k < cut; k++) { species.Add(row[k]); tiers.Add(MemberTier); }
            for (int k = 0; k < cubs; k++) { species.Add(cub); tiers.Add(0); }
            return new Recipe { result = row[0], species = species.ToArray(), tiers = tiers.ToArray(), spirit = spirit };
        }

        // 그 종이 베이스인 신수 조합식(없으면 null). 영수 조합식은 SpiritRecipeOf.
        public static Recipe RecipeOf(int species) => Recipes.FirstOrDefault(r => !r.spirit && r.species[0] == species);
        // 그 종이 베이스인 신수 조합식 모두(가운데 동물 왕은 사신·계절 동물 둘)
        public static IEnumerable<Recipe> RecipesOf(int species) => Recipes.Where(r => !r.spirit && r.species[0] == species);
        public static Recipe SpiritRecipeOf(int species) => Recipes.FirstOrDefault(r => r.spirit && r.species[0] == species);
        public static bool IsLeader(int species) => RecipeOf(species) != null && IsSpecial(RecipeOf(species).result);
        public static int EssenceOf(Recipe recipe, DefenseData data) =>
            recipe.spirit ? (data.spiritEssence != null && recipe.result < data.spiritEssence.Length ? data.spiritEssence[recipe.result] : 5)
            : recipe.essence ? data.fuseEssence : 0;

        // 칸마다 쓸 동물(없으면 null). 베이스는 정확히 그 종·그 등급만(사용자 규칙: 여름제비는 뱀 왕만, 뱀 영수는 안 됨). baseBeast가 null이면 그 등급 중 레벨이 가장 높은 것.
        // 재료도 정확히 그 등급만 쓴다(2026-12-15 사용자 결정: 성체 칸에 왕을 넣어 전력을 크게 잃지 않게). 그 등급 중 레벨이 가장 낮은 것부터.
        // 영수 조합의 베이스는 최대 레벨 왕만(AscendReady).
        public Beast[] Gather(Recipe recipe, Beast baseBeast, DefenseData data)
        {
            var got = new Beast[recipe.species.Length];
            Func<Beast, bool> fit = b => b.species == recipe.species[0] && b.tier == recipe.tiers[0] && (!recipe.spirit || AscendReady(b, data));
            got[0] = baseBeast != null
                ? (fit(baseBeast) ? baseBeast : null)
                : beasts.Where(fit).OrderByDescending(b => b.level).FirstOrDefault();
            for (int k = 1; k < got.Length; k++)
                got[k] = beasts.Where(b => b != got[0] && Array.IndexOf(got, b) < 0 && b.species == recipe.species[k] && b.tier == recipe.tiers[k])
                    .OrderBy(b => b.level).FirstOrDefault();
            return got;
        }

        // ── 영수: 영수 조합(위 SpiritRecipes)이나 같은 동물 공명 4개 소환으로 얻는다. 조합으로 된 영수는 소환 시작 레벨(stageStart[3], Lv20)에서 시작하고
        //    단련·흡수 보너스는 그대로 가져간다(영수 Lv20이 왕 Lv30보다 강하다). ──
        public const int SpiritTier = 3;

        // 영수 조합의 베이스가 될 수 있는 십이지 왕(최대 레벨, 경험치까지 가득)
        public static bool AscendReady(Beast beast, DefenseData data) =>
            beast != null && beast.species < 12 && beast.tier == XpTierCap && beast.level >= GrowthOf(beast.species, data).maxLevel;

        public bool CanMake(Recipe recipe, Beast baseBeast, DefenseData data) =>
            recipe != null && Editable && essence >= EssenceOf(recipe, data) && Gather(recipe, baseBeast, data).All(b => b != null);

        // 베이스가 결과로 바뀌고(자리·진영 유지) 재료는 사라진다. 신수는 단계 없는 개체(tier 2·Lv9),
        // 영수 조합은 같은 종 영수(소환 시작 레벨 Lv20)가 된다.
        public bool Make(Recipe recipe, int baseId, DefenseData data)
        {
            var baseBeast = baseId >= 0 ? Find(baseId) : null;
            if (!CanMake(recipe, baseBeast, data)) return false;
            var got = Gather(recipe, baseBeast, data);
            for (int k = 1; k < got.Length; k++) beasts.Remove(got[k]);
            var made = got[0];
            essence -= EssenceOf(recipe, data);
            made.species = recipe.result;
            made.stageHealth = made.stageAttack = 0;
            made.xp = 0;
            if (recipe.spirit)
            {
                made.tier = SpiritTier;
                made.level = GrowthOf(made.species, data).stageStart[SpiritTier];
            }
            else if (IsSpecial(recipe.result))
            {
                made.tier = DivineTier;
                made.level = data.specialGrowth.stageStart[DivineTier];
            }
            return true;
        }

        // ── 돌리기 → 소환(2026-12-18 사용자 결정): 돌리기에 금전 SummonCost(라운드 안에서 한 번마다 오름)를 내면 명식판 전체가 새로 나오고
        //    무료 리롤이 처음부터 주어진다. 원하는 명식이 되면 소환(추가 비용 없음)하고, 소환은 명식을 바꾸지 않는다.
        //    금전을 내고 돌렸으면 소환해야 라운드를 시작할 수 있다(2026-12-21 사용자 요청). 판 처음의 무료 첫 명식은 소환하지 않아도 된다. ──
        public bool spun;
        // 돌리기(금전)를 하고 아직 소환하지 않음: 전투 시작을 막는다. summons는 이 판에서 돌린 횟수(판 처음 무료 명식이면 0).
        public bool Unsummoned => spun && summons > 0;
        public int SummonCost(DefenseData data) => data.summonGold + summons * data.summonGoldStep;
        public bool CanSpin(DefenseData data) => Editable && !FortunePending && !spun && gold >= SummonCost(data);
        public bool CanSummon(DefenseData data) => Editable && !FortunePending && spun;

        public bool Spin(DefenseData data, Func<int, int> draw)
        {
            if (!CanSpin(data)) return false;
            gold -= SummonCost(data);
            summons++;
            hand = Deal(draw);
            rolls = 0;
            spun = true;
            return true;
        }

        // 다음 라운드에 받을 이자(남은 금전 기준)
        public int Interest(DefenseData data) => data.interestStep <= 0 ? 0 : Math.Min(data.interestMax, gold / data.interestStep * data.interestGold);

        public void Summon(DefenseData data, Func<int, int> draw)
        {
            if (!CanSummon(data)) return;
            spun = false;
            log.Clear();
            void Add(int species, int tier, int lane)
            {
                var beast = new Beast { id = nextId++, species = species, tier = tier, lane = lane,
                    level = GrowthOf(species, data).stageStart[tier] };
                Place(beast, data, draw);
                beasts.Add(beast);
                summoned[data.ElementOf(species)]++;
            }
            // 같은 동물 공명 수 → 등급(1 새끼, 2 성체, 3 왕, 4 영수). 진영은 동물 음양(양 = 위, 음 = 아래).
            var counts = ResonanceCounts();
            for (int animal = 0; animal < 12; animal++)
            {
                if (counts[animal] == 0) continue;
                int tier = Math.Min(3, counts[animal] - 1);
                bestSummon = Math.Max(bestSummon, tier + 1);
                seen[animal] = 1;
                Add(animal, tier, animal % 2);
                log.Add($"{AnimalNames[animal]} {TierNames[tier]}" + (counts[animal] >= 2 ? $" (공명 ×{counts[animal]})" : ""));
            }
            if (counts.Sum() == 0) { log.Add("공명 없음 · 빈손"); blanked = true; }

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
                gate = Math.Max(gate, Math.Min(data.gateHp, gate + quest.repair));   // repair는 라이프 개수(천을귀인으로 넘친 라이프는 깎지 않음)
            }
            CheckAchievements(data);
            // 소환은 명식을 바꾸지 않는다(2026-12-18). 새 명식·무료 리롤은 다음 돌리기에서.
            phase = Phase.Arrange;
        }

        // ── 업적(2026-12-15): kind마다 지금 값(now)과 목표(goal)를 센다. 한 번 달성하면 조건이 깨져도 달성으로 남는다. ──
        //   own: members 종마다 tier 등급(exact면 그 등급만, 아니면 그 이상) count마리씩 동시에 / any: 한 종이 tier 이상으로 count마리
        //   elements: tier 이상 동물의 서로 다른 오행 count개 / trio·season: 삼합·방합 하나의 세 동물이 모두 tier 이상
        //   divine: 신수(members가 있으면 그 종만) count마리 / gold: 금전 count / wave: 막은 라운드 count
        //   kills: 이번 원정 처치 count / bounty: 현상금 보스 처치 count / summon: 한 번에 tier 등급 이상 소환
        //   lanes: 양진·음진 모두 count마리 / level: 한 동물이 Lv count
        //   yinyang: 양진 동물로 다섯 오행 + 음진 동물로 다섯 오행, 10칸 모두(tier 이상)
        //   tier: 십이지 중 tier 등급 이상 count마리(종 상관없이) / group: 삼합·방합 하나의 세 동물을 모두(등급 상관없이) 보유
        //   start: 원정을 시작하면 바로 달성 / peek: 업적 창을 열어 본다 / pet: 띠 동물을 count번 누른다(쓰다듬기)
        //   blank(꽝): 공명 없는 명식으로 소환해 아무것도 얻지 못한다
        // 원정 누적 기록(업적용): 처치 수, 현상금 보스 처치 수, 소환한 가장 높은 등급 + 1(0이면 아직 없음)
        public int totalKills, bountyTotal, bestSummon;
        // 명성은 업적이 아니다: 업적 수(AchievedCount) + 임무(현상금 보스 처치 bountyTotal)를 함께 본다.
        public void FameProgress(DefenseData.Achievement f, DefenseData data, out int now, out int goal)
        {
            int count = Math.Max(0, f.count), missions = Math.Max(0, f.missions);
            goal = count + missions;
            now = Math.Min(count, AchievedCount(data)) + Math.Min(missions, bountyTotal);
        }

        public bool FameDone(DefenseData.Achievement f) => fameReached != null && fameReached.Contains(f.id);

        // own 업적은 members의 칸(k)마다 센다: 칸마다 종(members[k]) · 등급(tiers[k], 없으면 tier) · 마리 수(counts[k], 없으면 count).
        // 같은 종이 여러 칸에 다른 등급으로 들어갈 수 있다(예: 아기 돼지 삼 형제 = 돼지 새끼·성체·왕, exact로 칸마다 그 등급만).
        public static int CountAt(DefenseData.Achievement a, int k) =>
            Math.Max(1, a.counts != null && k < a.counts.Length ? a.counts[k] : a.count);

        public static int TierAt(DefenseData.Achievement a, int k) =>
            a.tiers != null && k < a.tiers.Length ? a.tiers[k] : a.tier;

        public int HaveAt(DefenseData.Achievement a, int k)
        {
            int species = a.members[k], tier = TierAt(a, k), n = 0;
            foreach (var b in beasts)
                if (b.species == species && (a.exact ? b.tier == tier : b.tier >= tier)) n++;
            return n;
        }

        // "any" 업적용: 종 하나가 조건 등급(tier) 이상(exact면 그 등급만)으로 몇 마리인지
        int AnyHave(DefenseData.Achievement a, int species) => beasts.Count(b => b.species == species && (a.exact ? b.tier == a.tier : b.tier >= a.tier));

        public void AchievementProgress(DefenseData.Achievement a, DefenseData data, out int now, out int goal)
        {
            int count = Math.Max(1, a.count);
            goal = count;
            switch (a.kind)
            {
                case "any":
                    var pool = a.members != null && a.members.Length > 0 ? a.members : Enumerable.Range(0, 12).ToArray();
                    now = pool.Max(s => AnyHave(a, s));
                    break;
                case "elements":
                    now = beasts.Where(b => b.species < SynergySpecies && b.tier >= a.tier).Select(b => data.ElementOf(b.species)).Distinct().Count();
                    break;
                case "trio":
                case "season":
                    goal = 3;
                    now = (a.kind == "trio" ? Trios : Seasons).Max(g => g.Count(s => beasts.Any(b => b.species == s && b.tier >= a.tier)));
                    break;
                case "divine":
                    now = beasts.Count(b => IsSpecial(b.species) && (a.members == null || a.members.Length == 0 || a.members.Contains(b.species)));
                    break;
                case "gold": now = gold; break;
                case "wave": now = wave - 1 + (phase == Phase.Clear || phase == Phase.Won ? 1 : 0); break;
                case "kills": now = totalKills; break;
                case "bounty": now = bountyTotal; break;
                case "summon": goal = a.tier + 1; now = bestSummon; break;
                case "lanes": now = Math.Min(LaneCount(0), LaneCount(1)); break;
                case "lanebuy": now = laneBought; break;   // 금전으로 진영을 늘린 횟수(집들이)
                case "level": now = beasts.Where(b => b.species < 12).Select(b => b.level).DefaultIfEmpty(0).Max(); break;
                case "start": goal = 1; now = 1; break;
                case "yinyang":
                    goal = 10;
                    now = beasts.Where(b => b.species < 12 && b.tier >= a.tier).Select(b => b.species % 2 * 5 + BranchElements[b.species]).Distinct().Count();
                    break;
                case "tier": now = beasts.Count(b => b.species < 12 && b.tier >= a.tier); break;
                case "group":
                    goal = 3;
                    now = Trios.Concat(Seasons).Max(g => g.Count(s => beasts.Any(b => b.species == s)));
                    break;
                case "peek": goal = 1; now = peeked ? 1 : 0; break;
                case "pet": now = Math.Min(pets, count); break;
                case "flip": now = Math.Min(flips, count); break;   // 음양 전환 횟수(오락가락)
                case "blank": goal = 1; now = blanked ? 1 : 0; break;
                default:   // own
                    goal = 0; now = 0;
                    for (int k = 0; k < a.members.Length; k++) { int need = CountAt(a, k); goal += need; now += Math.Min(need, HaveAt(a, k)); }
                    break;
            }
        }

        // 새로 달성한 업적 수를 돌려준다. 동물·재화·기록이 바뀔 때마다 불러도 가볍다(달성한 것은 건너뜀).
        public int CheckAchievements(DefenseData data)
        {
            if (data.achievements == null) return 0;
            achieved ??= new List<string>();
            int fresh = 0;
            foreach (var a in data.achievements)
            {
                if (achieved.Contains(a.id) || !AchievementOpen(a)) continue;
                AchievementProgress(a, data, out int now, out int goal);
                if (now < goal) continue;
                achieved.Add(a.id);
                Reward(a);
                fresh++;
            }
            // 명성은 업적을 다 센 뒤에 따로 확인한다.
            if (data.fame != null)
            {
                fameReached ??= new List<string>();
                foreach (var f in data.fame)
                {
                    if (fameReached.Contains(f.id)) continue;
                    FameProgress(f, data, out int now, out int goal);
                    if (now < goal) continue;
                    fameReached.Add(f.id);
                    Reward(f);
                    fresh++;
                }
            }
            return fresh;
        }

        // 지금 달성할 수 있는 업적인가: 앞 단계가 있으면 앞 단계를 먼저 달성해야 한다.
        public bool AchievementOpen(DefenseData.Achievement a) => string.IsNullOrEmpty(a.after) || achieved != null && achieved.Contains(a.after);

        // 보상은 달성하는 순간 자동으로 들어온다(2026-12-17 사용자 결정, '받기' 버튼 없음).
        void Reward(DefenseData.Achievement a)
        {
            rewarded ??= new List<string>();
            if (rewarded.Contains(a.id)) return;
            rewarded.Add(a.id);
            gold += a.gold;
            essence += a.essence;
            // 선택 소환권 ticketCount장(없으면 1장)
            if (a.ticket > 0) for (int k = 0; k < Math.Max(1, a.ticketCount); k++) (tickets ??= new List<int>()).Add(a.ticket - 1);
            freshAchievements ??= new List<DefenseData.Achievement>();
            freshAchievements.Add(a);
        }

        // 예전 저장('받기' 시절): 달성했지만 안 받은 보상을 넣어 준다(알림은 띄우지 않음).
        void RewardPending(DefenseData data)
        {
            if (data.achievements == null || achieved == null) return;
            foreach (var a in data.achievements)
                if (achieved.Contains(a.id) && (rewarded == null || !rewarded.Contains(a.id))) Reward(a);
            if (data.fame != null && fameReached != null)
                foreach (var f in data.fame)
                    if (fameReached.Contains(f.id) && (rewarded == null || !rewarded.Contains(f.id))) Reward(f);
            freshAchievements?.Clear();
        }

        // 진영의 소환 구간(왼쪽 약 1/3) 안에서 무작위 위치를 정한다.
        static void Place(Beast beast, DefenseData data, Func<int, int> draw)
        {
            beast.x = data.zoneLeft + draw(1001) / 1000.0 * (data.zoneRight - data.zoneLeft);
            beast.y = data.laneTop[beast.lane] + draw(1001) / 1000.0 * (data.laneBottom[beast.lane] - data.laneTop[beast.lane]);
        }

        // 위치가 없는 예전 저장의 동물에게 위치를 준다.
        // 진영 범위(세로 범위, 가로 moveLeft–moveRight)가 바뀌었을 때는 범위 안으로 옮긴다.
        public void EnsurePlaced(DefenseData data, Func<int, int> draw)
        {
            foreach (var beast in beasts)
            {
                if (beast.x <= 0) Place(beast, data, draw);
                else
                {
                    beast.x = Clamp(beast.x, data.moveLeft, data.moveRight);
                    beast.y = Clamp(beast.y, data.laneTop[beast.lane], data.laneBottom[beast.lane]);
                }
            }
        }

        // ── 정비: 이동, 육성, 합성, 현상금 도전 ──
        // 진영 안 원하는 자리로 옮긴다. 가로는 moveLeft–moveRight, 세로는 자기 진영 범위로 제한한다.
        public bool Move(int id, double x, double y, DefenseData data)
        {
            var beast = Find(id);
            if (!Editable || beast == null) return false;
            beast.x = Clamp(x, data.moveLeft, data.moveRight);
            beast.y = Clamp(y, data.laneTop[beast.lane], data.laneBottom[beast.lane]);
            return true;
        }

        // ── 레벨 ──
        public static DefenseData.Growth GrowthOf(int species, DefenseData data) => IsSpecial(species) ? data.specialGrowth : data.basicGrowth;

        // 영수는 경험치로 될 수 없다(2026-12-02 사용자 결정): 기본 동물은 경험치로 왕(XpTierCap)까지만 진화하고, 왕은 레벨만 계속 오른다.
        // 영수는 소환(같은 동물 공명 4개)이나 조합으로만 얻는다. 이미 영수인 동물은 영수로 남아 레벨이 오른다.
        public const int XpTierCap = 2;

        // 경험치로 레벨이 오른 뒤의 등급: 레벨이 진화 레벨(stageStart)에 닿으면 진화하되, 기본 동물은 왕까지만.
        static int GrowTier(Beast beast, DefenseData data) =>
            IsSpecial(beast.species) ? StageOf(beast.species, beast.level, data) : Math.Max(beast.tier, Math.Min(StageOf(beast.species, beast.level, data), AutoTierCap));

        // 경험치(합성)로 저절로 오르는 마지막 등급: 성체. 왕은 정수를 내야(Crown) 된다.
        public const int AutoTierCap = 1;

        // 이 동물이 지금 오를 수 있는 최고 레벨: 성체 이하 기본 동물은 왕 진화 레벨(Lv13)에서 멈춘다.
        public static int LevelCap(Beast beast, DefenseData data)
        {
            var growth = GrowthOf(beast.species, data);
            return !IsSpecial(beast.species) && beast.species < 12 && beast.tier < XpTierCap ? growth.stageStart[XpTierCap] : growth.maxLevel;
        }

        // 왕 진화를 기다리는 성체(Lv13에 닿음)
        public static bool CrownReady(Beast beast, DefenseData data) =>
            beast != null && beast.species < 12 && !IsSpecial(beast.species) && beast.tier == XpTierCap - 1 && beast.level >= LevelCap(beast, data);

        public bool CanCrown(Beast beast, DefenseData data) => Editable && CrownReady(beast, data) && essence >= data.kingEssence;

        // 정수를 내고 왕으로 진화한다(진화 보너스도 합성 진화와 같이 채운다).
        public bool Crown(int id, DefenseData data)
        {
            var beast = Find(id);
            if (!CanCrown(beast, data)) return false;
            essence -= data.kingEssence;
            StatsOf(beast, data, out int health0, out int attack0, out _);
            beast.tier = XpTierCap;
            beast.xp = 0;
            StatsOf(beast, data, out int health1, out int attack1, out _);
            EvolveBoost(beast, health1 - health0, attack1 - attack0, 0, 0, data);
            CheckAchievements(data);
            return true;
        }

        // 레벨이 진화 레벨(stageStart)에 닿으면 그 단계가 된다.
        public static int StageOf(int species, int level, DefenseData data)
        {
            var starts = GrowthOf(species, data).stageStart;
            int stage = 0;
            while (stage + 1 < starts.Length && level >= starts[stage + 1]) stage++;
            return stage;
        }

        // 다음 레벨까지 필요한 경험치. 최대 레벨이면 0.
        public int XpNeed(Beast beast, DefenseData data)
        {
            var growth = GrowthOf(beast.species, data);
            // 신수는 단계 없는 독립 개체라 레벨이 오르지 않는다(판 중 성장 방법은 미결정).
            return beast.level >= LevelCap(beast, data) || IsSpecial(beast.species) ? 0 : growth.xpPerLevel[beast.tier];
        }

        // 기본 동물 계열(십이지·영물)은 십이지 제물만 받는다. 신수는 제물을 받지도, 제물이 되지도 않는다.
        public bool CanFeed(Beast target, Beast fodder, DefenseData data)
        {
            if (target == null || fodder == null || target == fodder) return false;
            if (IsSpecial(target.species) || IsSpecial(fodder.species)) return false;
            if (fodder.species >= 12 || fodder.tier >= 3) return false;
            // 왕 진화를 기다리는 성체(Lv13)는 더 먹지 않는다(레벨이 버려지지 않게).
            return target.level < LevelCap(target, data);
        }

        // 제물 경험치는 제물의 진화 단계로 정한다. 경험치가 차면 레벨이 오르고, 진화 레벨에 닿으면 진화한다.
        public bool Feed(int targetId, int fodderId, DefenseData data)
        {
            var target = Find(targetId);
            var fodder = Find(fodderId);
            if (!Editable || !CanFeed(target, fodder, data)) return false;
            FeedInto(target, fodder, data);
            return true;
        }

        // 합성 한 번: 경험치·단련·흡수를 주고, 진화하면 진화 보너스를 채운다. target은 실제 동물이거나 미리보기용 복사본이다.
        // 제물은 이 안에서 목록에서 빠진다(오행 시너지를 제물이 빠진 뒤로 계산).
        void FeedInto(Beast target, Beast fodder, DefenseData data)
        {
            int gain = FeedGain(target, fodder, data);
            Absorbed(target, fodder, data, out int absorbHealth, out int absorbAttack);
            beasts.Remove(fodder);
            StatsOf(target, data, out int health0, out int attack0, out _);
            int tier0 = target.tier;
            GainXp(target, gain, data);
            // 왕 진화에 정수가 들지 않으면(kingEssence 0, 2026-12-22 사용자 결정) Lv13에 닿는 순간 바로 왕이 된다.
            if (data.kingEssence <= 0 && CrownReady(target, data)) { target.tier = XpTierCap; target.xp = 0; }
            target.bonus += data.fodderBonus;
            target.bonusHealth += absorbHealth;
            target.bonusAttack += absorbAttack;
            StatsOf(target, data, out int health1, out int attack1, out _);
            if (target.tier > tier0) EvolveBoost(target, health1 - health0, attack1 - attack0, absorbHealth, absorbAttack, data);
            else { target.stageHealth += health1 - health0; target.stageAttack += attack1 - attack0; }
        }

        // ── 진화 보너스(2026-12-01 사용자 결정): 진화할 때 오르는 체력·공격은 그 단계에서 합성으로 오른 양(stageHealth·stageAttack)의
        //    evolveBoost배(2배) 이상이어야 한다. 진화로 오른 양(jump)이 모자라면 그만큼 흡수 값에 더 얹고, 단계 기록을 비운다.
        //    extra: 진화를 일으킨 이번 합성의 흡수분(이것은 그대로 더해 준다). ──
        void EvolveBoost(Beast beast, int jumpHealth, int jumpAttack, int extraHealth, int extraAttack, DefenseData data)
        {
            int needHealth = Round(beast.stageHealth * data.evolveBoost) + extraHealth;
            int needAttack = Round(beast.stageAttack * data.evolveBoost) + extraAttack;
            if (jumpHealth < needHealth) beast.bonusHealth += needHealth - jumpHealth;
            if (jumpAttack < needAttack) beast.bonusAttack += needAttack - jumpAttack;
            beast.stageHealth = beast.stageAttack = 0;
        }

        // 흡수(사용자 규칙): 제물의 지금 체력·공격(정보창 값 그대로) × 비율을 받는 쪽에 영구로 더한다.
        // 비율은 다른 종이면 fodderAbsorb(1/3), 같은 종이면 그 sameSpeciesAbsorb배(2배 = 2/3). 경험치처럼 같은 종은 두 배로 오른다.
        // 예: 닭새끼(체력 60·공격 20)를 닭새끼에게 → 체력 +40·공격 +13, 다른 종 새끼에게 → +20·+7.
        void Absorbed(Beast target, Beast fodder, DefenseData data, out int health, out int attack)
        {
            double ratio = data.fodderAbsorb * (target.species == fodder.species ? data.sameSpeciesAbsorb : 1);
            StatsOf(fodder, data, out int nowHealth, out int nowAttack, out _);
            health = Round(nowHealth * ratio);
            attack = Round(nowAttack * ratio);
        }

        // 흡수 레벨(2026-12-17 사용자 결정, 슬롯바운드식): 합칠 때마다 받는 쪽이 오르는 레벨 수
        //   = absorbBase(1) + absorbGrade[제물 등급](새끼 1 · 성체 2 · 왕 3) + 제물 레벨 ÷ absorbLevelDiv(3, 내림).
        //   기본 동물은 레벨당 경험치가 1이라 이 값이 곧 오르는 레벨이다(경험치 막대는 레벨 칸으로 그대로 보인다).
        //   예: 새끼 Lv1 → +2, 성체 Lv5 → +4, 왕 Lv13 → +8(같은 종). 다른 종이면 otherSpeciesLevel(0.5)배: +1·+2·+4.
        //   그래서 같은 동물 새끼는 3마리(키울 1 + 제물 2)면 성체, 다른 동물을 섞으면 새끼 5마리.
        public int FeedGain(Beast target, Beast fodder, DefenseData data)
        {
            if (IsSpecial(target.species)) return data.specialFodderXp[Math.Min(fodder.tier, data.specialFodderXp.Length - 1)];
            int grade = data.absorbGrade != null && data.absorbGrade.Length > 0 ? data.absorbGrade[Math.Min(fodder.tier, data.absorbGrade.Length - 1)] : fodder.tier + 1;
            int gain = Math.Max(1, data.absorbBase + grade + fodder.level / Math.Max(1, data.absorbLevelDiv));
            if (target.species != fodder.species) gain = Math.Max(1, (int)Math.Floor(gain * data.otherSpeciesLevel + .5));
            return gain;
        }

        static void GainXp(Beast beast, int gain, DefenseData data)
        {
            var growth = GrowthOf(beast.species, data);
            beast.xp += gain;
            while (beast.level < LevelCap(beast, data) && beast.xp >= growth.xpPerLevel[beast.tier])
            {
                beast.xp -= growth.xpPerLevel[beast.tier];
                beast.level++;
                beast.tier = GrowTier(beast, data);
            }
            if (beast.level >= LevelCap(beast, data)) beast.xp = 0;
        }

        // 합성 미리보기: 실제로 바꾸지 않고, 합친 뒤의 모습(복사본)과 얻는 경험치·체력·공격을 돌려준다.
        public Beast FeedPreview(Beast target, Beast fodder, DefenseData data, out int gain, out int health, out int attack)
        {
            gain = FeedGain(target, fodder, data);
            var after = new Beast { id = target.id, species = target.species, tier = target.tier, level = target.level,
                xp = target.xp, lane = target.lane, x = target.x, y = target.y, bonus = target.bonus,
                bonusHealth = target.bonusHealth, bonusAttack = target.bonusAttack, stageHealth = target.stageHealth, stageAttack = target.stageAttack };
            // 실제 합성과 같은 계산을 복사본에 하고, 빠졌던 제물을 제자리에 돌려놓는다.
            int index = beasts.IndexOf(fodder);
            FeedInto(after, fodder, data);
            StatsOf(after, data, out health, out attack, out _);
            if (index >= 0) beasts.Insert(index, fodder);
            return after;
        }

        // 지금 진화 단계의 레벨 구간: start부터 end(다음 진화 레벨, 최종 단계면 최대 레벨)까지
        public static void StageRange(Beast beast, DefenseData data, out int start, out int end, out bool final)
        {
            var growth = GrowthOf(beast.species, data);
            start = growth.stageStart[beast.tier];
            // 기본 동물의 왕은 경험치로 더 진화하지 않으므로 마지막 단계로 본다(최대 레벨까지 레벨만 오른다).
            final = beast.tier + 1 >= growth.stageStart.Length || !IsSpecial(beast.species) && beast.tier >= XpTierCap;
            end = final ? growth.maxLevel : growth.stageStart[beast.tier + 1];
        }

        // 다음 진화(최종 단계면 최대 레벨)까지 남은 경험치
        public static int XpToNextStage(Beast beast, DefenseData data)
        {
            StageRange(beast, data, out _, out int end, out _);
            int per = GrowthOf(beast.species, data).xpPerLevel[beast.tier];
            return Math.Max(0, (end - beast.level) * per - beast.xp);
        }

        // 예전 저장(단계와 단계 안 경험치만 있던 형식)을 레벨로 바꾼다.
        public void Migrate(DefenseData data)
        {
            // 경험치 ×5 이전 저장: 보유 동물의 경험치를 ×5로, 예전 수련치(5 = 예전 경험치 1 = 지금 경험치 5)를 그대로 경험치로 옮긴다.
            if (xpScale < XpScale)
            {
                foreach (var b in beasts.Where(b => b.level > 0))
                {
                    b.xp = b.xp * XpScale + (int)Math.Floor(b.train);
                    b.train = 0;
                }
                xpScale = XpScale;
            }
            // 금전 이전 저장: 시작 금전을 준다. 업적 목록이 없으면 만든다.
            if (goldVersion == 0) { gold = Math.Max(gold, data.goldStart); goldVersion = 1; }
            // 진영 8마리 시절 저장: 진영 제한이 6으로 줄어 전투를 못 하게 되지 않도록 8마리까지 늘린 것으로 친다.
            // 성문 체력 시절 저장: 남은 체력 100 → 라이프 10으로 줄인다(살아 있으면 최소 1).
            if (lifeVersion == 0) { if (gate > 0) gate = Math.Max(1, Math.Min(data.gateHp, (int)Math.Ceiling(gate / 10.0))); lifeVersion = 1; }
            if (laneVersion == 0) { laneBought = Math.Max(laneBought, Math.Max(0, 8 - data.laneLimit)); laneVersion = 1; }
            // 진영 범위가 바뀌어도(2026-12-26 전장 아래 빈 곳까지 넓힘) 저장된 동물이 진영 밖에 서지 않게 맞춘다.
            if (beasts != null) foreach (var b in beasts) if (b.lane == 0 || b.lane == 1) b.y = Clamp(b.y, data.laneTop[b.lane], data.laneBottom[b.lane]);
            achieved ??= new List<string>();
            rewarded ??= new List<string>();
            // 예전 저장: achieved에 섞여 있던 명성 단계를 fameReached로 옮긴다(업적 수에서 빠진다).
            fameReached ??= new List<string>();
            if (achieved != null && data.fame != null)
                foreach (var f in data.fame)
                    if (achieved.Remove(f.id) && !fameReached.Contains(f.id)) fameReached.Add(f.id);
            RewardPending(data);
            tickets ??= new List<int>();
            if (upgrades == null || upgrades.Length != 4) upgrades = new int[4];
            // 신수 업그레이드는 한 칸으로 합쳤다. 예전 1–3단계 칸 중 가장 많이 한 횟수를 이어 받는다.
            if (specialUpgrades == null || specialUpgrades.Length != 1)
                specialUpgrades = new[] { specialUpgrades == null || specialUpgrades.Length == 0 ? 0 : specialUpgrades.Max() };
            if (elementUpgrades == null || elementUpgrades.Length != 5) elementUpgrades = new int[5];
            // 레벨당 경험치가 줄었을 때 남는 경험치를 레벨로 바꾼다(진화 레벨에 닿으면 진화).
            foreach (var b in beasts) GainXp(b, 0, data);
            // 보스별 쿨타임이 없던 예전 저장은 예전 공통 대기 라운드로 채운다.
            // 보스 수가 늘면(5 → 7, 2026-12-15) 있던 보스의 쿨타임·도전은 그대로 두고 새 보스만 채운다.
            int bossCount = data.bounty.hp.Length;
            if (bountyReady == null)
                bountyReady = Enumerable.Repeat(Math.Max(data.bounty.start, nextBounty), bossCount).ToArray();
            else if (bountyReady.Length != bossCount)
                bountyReady = Enumerable.Range(0, bossCount).Select(k => k < bountyReady.Length ? bountyReady[k] : data.bounty.start).ToArray();
            difficulty = Math.Max(1, Math.Min(bossCount, difficulty));
            // 중복 도전 이전 저장: 고른 보스 하나(challenge·difficulty)를 새 목록으로 옮긴다.
            if (challenges == null || challenges.Length != bossCount)
                challenges = Enumerable.Range(0, bossCount).Select(k => challenges != null && k < challenges.Length ? challenges[k] : 0).ToArray();
            if (challenge && !challenges.Contains(1)) challenges[difficulty - 1] = 1;
            bountyBosses ??= new List<int>();
            // 보스 수가 줄면(7 → 6, 2026-12-17) 없어진 보스 도전은 지운다.
            bountyBosses.RemoveAll(b => b > bossCount);
            if ((bounty == Bounty.Waiting || bounty == Bounty.Active) && bountyBosses.Count == 0) bountyBosses.Add(difficulty);
            // 소환 오행 기록이 없던 예전 저장은 지금 보유한 동물로 대신 채운다.
            if (summoned == null || summoned.Length != 5)
            {
                summoned = new int[5];
                foreach (var b in beasts) summoned[data.ElementOf(b.species)]++;
            }
            foreach (var beast in beasts.Where(b => b.level <= 0))
            {
                var growth = GrowthOf(beast.species, data);
                beast.tier = Math.Min(beast.tier, growth.stageStart.Length - 1);
                int xp = beast.xp * (IsSpecial(beast.species) ? data.specialFodderXp[0] : 1);
                beast.level = growth.stageStart[beast.tier];
                beast.xp = 0;
                while (beast.level < growth.maxLevel && xp >= growth.xpPerLevel[beast.tier])
                {
                    xp -= growth.xpPerLevel[beast.tier];
                    beast.level++;
                    beast.tier = GrowTier(beast, data);
                }
                beast.xp = beast.level >= growth.maxLevel ? 0 : xp;
            }
            if (absorbVersion == 0)
            {
                foreach (var beast in beasts.Where(b => !IsSpecial(b.species))) beast.xp = 0;
                absorbVersion = 1;
            }
            // 예전 1–3단계 신수는 단계 없는 신수로 바꾼다.
            foreach (var beast in beasts.Where(b => IsSpecial(b.species)))
            {
                beast.tier = DivineTier;
                beast.level = data.specialGrowth.stageStart[DivineTier];
                beast.xp = 0;
            }
        }

        // ── 능력치: 단계 배율 × (1 + 단계 안 레벨 × 레벨당 증가율) × (1 + (수집 버프 + 오행 시너지 + 업그레이드)/100) × (1 + 단련/100) ──
        public void StatsOf(Beast beast, DefenseData data, out int health, out int attack, out double guard)
        {
            Stats(beast.species, beast.tier, beast.level, true, data, out health, out attack);
            // 단련: 제물을 먹을 때마다 쌓인 영구 보너스
            health = Round(health * (1 + beast.bonus / 100d));
            attack = Round(attack * (1 + beast.bonus / 100d));
            // 흡수: 제물에게서 받은 체력·공격을 그대로 더한다.
            health += beast.bonusHealth;
            attack += beast.bonusAttack;
            // 자형: 같은 종·같은 등급이 필드에 둘 이상이면 체력·공격이 selfPunishRate배(절반)가 된다.
            if (SelfPunished(beast, data))
            {
                health = Round(health * data.selfPunishRate);
                attack = Round(attack * data.selfPunishRate);
            }
            guard = GuardOf(beast.species, beast.tier, data);
        }

        // 방어: 동물 기본 방어 + 토 오행 시너지(최대 80%)
        public double GuardOf(int species, int tier, DefenseData data)
        {
            Synergy(species, tier, data, out _, out _, out int guard, out _, out _);
            return Math.Min(.8, data.UnitAt(species).skill.guard + guard / 100d);
        }

        // ── 조합 특성 · 자형(自刑, 2026-12-02 사용자 결정): 전통에서 같은 지지끼리 스스로 해치는 辰辰·午午·酉酉·亥亥(용·말·닭·돼지).
        //    게임 효과: 그 동물이 같은 등급으로 필드(양·음 진영 합쳐)에 둘 이상 있으면 모두 체력·공격 절반. 지지 관계는 전통, 효과는 게임이 만든 것이다. ──
        public static bool HasSelfPunish(int species, DefenseData data) => data.selfPunish != null && Array.IndexOf(data.selfPunish, species) >= 0;

        // 같은 종·같은 등급 짝이 필드에 있는지(미리보기 복사본도 id로 자기 자신을 뺀다)
        public bool SelfPunished(Beast beast, DefenseData data)
        {
            if (!HasSelfPunish(beast.species, data)) return false;
            foreach (var other in beasts) if (other.id != beast.id && other.species == beast.species && other.tier == beast.tier) return true;
            return false;
        }

        // 업그레이드(소울 단계별·정수 오행)로 오른 체력·공격. 능력치 창의 [+n] 표시용.
        public void UpgradeGain(int species, int tier, int level, DefenseData data, out int health, out int attack)
        {
            Stats(species, tier, level, true, data, out health, out attack);
            Stats(species, tier, level, false, data, out int baseHealth, out int baseAttack);
            health -= baseHealth;
            attack -= baseAttack;
        }

        void Stats(int species, int tier, int lv, bool withUpgrades, DefenseData data, out int health, out int attack)
        {
            var unit = data.UnitAt(species);
            var growth = GrowthOf(species, data);
            bool special = IsSpecial(species);
            double level = 1 + growth.perLevel * (lv - growth.stageStart[tier]);
            int upgraded = withUpgrades ? (special ? specialUpgrades[0] : upgrades[tier]) : 0;
            int element = withUpgrades ? elementUpgrades[data.ElementOf(species)] : 0;
            int lane = withUpgrades && birthLane >= 0 && SpeciesLane(species) == birthLane ? data.birthLaneBonus : 0;
            Synergy(species, tier, data, out int synergyAttack, out int synergyHealth, out _, out _, out _);
            health = Round(unit.hp * (special ? data.specialHealth : data.tierHealth)[tier] * level
                           * (1 + (synergyHealth + lane + upgraded * data.upgrade.health + element * data.upgrade.health) / 100d));
            attack = Round(unit.attack * (special ? data.specialAttack : data.tierAttack)[tier] * level
                           * (1 + (buff + synergyAttack + lane + upgraded * data.upgrade.attack + element * data.upgrade.attack) / 100d));
        }

        // ── 소울 업그레이드: 기본 동물은 새끼·성체·왕·영수 단계별, 신수(삼합·방합)는 한 칸(stage 0)으로 공격·체력을 올린다. 할 때마다 비용이 늘어난다. ──
        // 비용은 오행 업그레이드와 같은 규칙(1·1·2·2·3·3…), 곱으로 불어나지 않게 해 수입이 일정하면 구매 간격도 일정하다.
        public int UpgradeCost(int stage, bool special, DefenseData data) =>
            EssenceUpgradeCost((special ? specialUpgrades : upgrades)[stage], data);
        // 등급·오행 업그레이드 공통 비용: 이미 level번 했을 때 다음 비용
        public static int EssenceUpgradeCost(int level, DefenseData data) =>
            data.upgrade.cost + data.upgrade.step * (level / Math.Max(1, data.upgrade.every));

        // 정수 뽑기를 할 수 있나: 정비 단계이고 금전이 cost 이상
        public bool CanGamble(DefenseData data) => Editable && data.gamble != null && data.gamble.cost > 0 && gold >= data.gamble.cost;

        // 정수 뽑기: 금전을 내고 뽑은 정수를 바로 더한다. 뽑은 칸 번호를 돌려준다(못 하면 -1, 0번 칸 = 꽝).
        public int Gamble(DefenseData data, Func<int, int> draw)
        {
            if (!CanGamble(data)) return -1;
            var g = data.gamble;
            int total = 0;
            foreach (int w in g.weights) total += Math.Max(0, w);
            int roll = draw(Math.Max(1, total)), pick = 0;
            for (int i = 0; i < g.weights.Length; i++)
            {
                roll -= Math.Max(0, g.weights[i]);
                if (roll < 0) { pick = i; break; }
            }
            gold -= g.cost;
            essence += g.prizes[pick];
            gambles++;
            return pick;
        }

        public bool Upgrade(int stage, bool special, DefenseData data)
        {
            var levels = special ? specialUpgrades : upgrades;
            if (!Editable || stage < 0 || stage >= levels.Length) return false;
            int cost = UpgradeCost(stage, special, data);
            if (essence < cost) return false;   // 2026-12-21부터 소울 대신 정수
            essence -= cost;
            levels[stage]++;
            return true;
        }

        // ── 정수 오행 업그레이드: 목화토금수 속성별로 그 오행 동물 전부(십이지·신수·영물)의 공격·체력을 올린다. ──
        public int ElementUpgradeCost(int element, DefenseData data) =>
            EssenceUpgradeCost(elementUpgrades[element], data);

        public bool UpgradeElement(int element, DefenseData data)
        {
            if (!Editable || element < 0 || element >= elementUpgrades.Length) return false;
            int cost = ElementUpgradeCost(element, data);
            if (essence < cost) return false;
            essence -= cost;
            elementUpgrades[element]++;
            return true;
        }


        // 현상금 보스: 보스마다 따로 쿨타임을 센다. 보스 k에 도전한 라운드 + cooldowns[k]부터 그 보스에 다시 도전할 수 있다.
        // 준비된 보스는 같은 라운드에 여럿을 함께 도전할 수 있다(중복 도전, 라운드 적을 다 잡은 뒤 한꺼번에 나온다).
        // 보스 k는 opens[k] 라운드부터 처음 도전할 수 있다(2026-12-21 사용자 결정: 4·8·12·16·20·24).
        public int BountyReady(int boss, DefenseData data) => Math.Max(Math.Max(data.bounty.start, BountyOpen(boss, data)), bountyReady[boss - 1]);
        public static int BountyOpen(int boss, DefenseData data) => data.bounty.opens != null && boss >= 1 && boss <= data.bounty.opens.Length ? data.bounty.opens[boss - 1] : 0;
        public bool BountyAvailable(int boss, DefenseData data) => boss >= 1 && boss <= bountyReady.Length && BountyUnlocked(boss, data) && wave >= BountyReady(boss, data);
        // 업적으로 현상금 보스 열기(unlock): 2026-12-17 사용자 결정으로 쓰지 않는다(업적을 포기하고 보스를 잡는 길도 남긴다). 데이터에 unlock이 없으면 늘 열림.
        public int BountyUnlockNeed(int boss, DefenseData data) => data.bounty.unlock != null && boss >= 1 && boss <= data.bounty.unlock.Length ? data.bounty.unlock[boss - 1] : 0;
        public bool BountyUnlocked(int boss, DefenseData data) => practice || AchievedCount(data) >= BountyUnlockNeed(boss, data);
        // 지금 목록에 있는 업적 중 달성한 수(예전 저장에 남은 지운 업적 id는 세지 않는다)
        public int AchievedCount(DefenseData data) => achieved == null || data.achievements == null ? 0 : data.achievements.Count(a => achieved.Contains(a.id));
        // 현상금 보스 보상(2026-12-15 사용자 결정): 금전(bounty.gold)은 모든 보스, 정수(bounty.reward)는 0이면 주지 않는다(보스 1–3).
        public static int BountyGold(int boss, DefenseData data) => data.bounty.gold != null && boss >= 1 && boss <= data.bounty.gold.Length ? data.bounty.gold[boss - 1] : 0;
        public static int BountyTicket(int boss, DefenseData data) => data.bounty.ticket != null && boss >= 1 && boss <= data.bounty.ticket.Length ? data.bounty.ticket[boss - 1] : 0;
        public static int BountyTicketCount(int boss, DefenseData data) => BountyTicket(boss, data) <= 0 ? 0
            : data.bounty.ticketCount != null && boss <= data.bounty.ticketCount.Length ? data.bounty.ticketCount[boss - 1] : 1;
        public static int BountyEssence(int boss, DefenseData data) => data.bounty.reward != null && boss >= 1 && boss <= data.bounty.reward.Length ? data.bounty.reward[boss - 1] : 0;
        public bool BountyAvailable(DefenseData data)
        {
            for (int boss = 1; boss <= bountyReady.Length; boss++) if (BountyAvailable(boss, data)) return true;
            return false;
        }

        // 보스를 고르면 그 보스 도전이 켜지고, 다시 고르면 꺼진다. 준비된 보스는 여럿을 함께 고를 수 있다(중복 도전).
        public void SetChallenge(bool on, int boss, DefenseData data)
        {
            if (!Editable || boss < 1 || boss > bountyReady.Length) return;
            if (challenges == null || challenges.Length != bountyReady.Length) challenges = new int[bountyReady.Length];
            if (on && !BountyAvailable(boss, data)) return;
            challenges[boss - 1] = on ? 1 : 0;
            challenge = Challenges().Count > 0;
            if (on) difficulty = boss;
        }

        public bool Challenged(int boss) => challenges != null && boss >= 1 && boss <= challenges.Length && challenges[boss - 1] == 1;

        // 지금 고른 보스 번호들(작은 번호부터)
        public List<int> Challenges()
        {
            var list = new List<int>();
            for (int boss = 1; challenges != null && boss <= challenges.Length; boss++) if (challenges[boss - 1] == 1) list.Add(boss);
            return list;
        }

        void ClearChallenges()
        {
            if (challenges != null) Array.Clear(challenges, 0, challenges.Length);
            challenge = false;
        }

        // ── 조합 시너지(2026-12-15 사용자 결정) ──
        // 오행 시너지에 드는 종: 십이지(0–11)·사신(12–15)·계절 동물(16–19). 영물(20–)은 빠진다.
        public const int SynergySpecies = 20;

        // 시너지에 드는 최소 등급(2026-12-15 사용자 결정): 오행은 왕부터(사신·계절 동물은 내부 등급 2라 포함), 삼합·방합은 영수부터.
        public const int ElementSynergyTier = 2, GroupSynergyTier = 3;

        // 같은 오행의 서로 다른 종 수(왕부터 셈, 사신·계절 동물 포함)
        public int Kinds(int element, DefenseData data) => beasts.Where(b => b.species < SynergySpecies && b.tier >= ElementSynergyTier && data.ElementOf(b.species) == element)
            .Select(b => b.species).Distinct().Count();

        // 그 오행의 종 수(모을 수 있는 최대): 목·화·금·수는 십이지 2 + 사신 1 + 계절 1 = 4, 토는 십이지 4
        public static int KindsTotal(int element, DefenseData data) => Enumerable.Range(0, SynergySpecies).Count(s => data.ElementOf(s) == element);

        // 삼합·방합 한 조합에서 영수로 필드에 있는 종 수(0~3)
        public int GroupKinds(int[] group) => beasts.Where(b => b.tier >= GroupSynergyTier && Array.IndexOf(group, b.species) >= 0)
            .Select(b => b.species).Distinct().Count();

        public bool GroupHas(int[] group, int species) => Array.IndexOf(group, species) >= 0 && beasts.Any(b => b.tier >= GroupSynergyTier && b.species == species);

        static int Step(int[] values, int kinds) => values == null || values.Length == 0 ? 0 : values[Math.Min(kinds, values.Length - 1)];

        public static int ElementSynergyValue(int element, int kinds, DefenseData data) =>
            data.elementSynergy != null && element < data.elementSynergy.Length ? Step(data.elementSynergy[element].values, kinds) : 0;

        public static string ElementSynergyKind(int element, DefenseData data) =>
            data.elementSynergy != null && element < data.elementSynergy.Length ? data.elementSynergy[element].kind : "";

        public static int GroupSynergyValue(bool season, int kinds, DefenseData data) => Step(season ? data.seasonSynergy : data.trioSynergy, kinds);

        public static int[] TrioOf(int species) => species < 12 ? Trios.First(t => Array.IndexOf(t, species) >= 0) : null;
        public static int[] SeasonOf(int species) => species < 12 ? Seasons.First(t => Array.IndexOf(t, species) >= 0) : null;

        // 한 동물이 받는 조합 시너지 합(%): 공격·체력·방어(%p)·공격 속도·보스 피해.
        // 오행 시너지는 왕 이상 십이지·사신·계절 동물이 받고, 삼합·방합 시너지는 영수만 받는다.
        public void Synergy(int species, int tier, DefenseData data, out int attack, out int health, out int guard, out int speed, out int boss)
        {
            attack = health = guard = speed = boss = 0;
            if (species >= SynergySpecies || tier < ElementSynergyTier) return;
            int element = data.ElementOf(species);
            int value = ElementSynergyValue(element, Kinds(element, data), data);
            switch (ElementSynergyKind(element, data))
            {
                case "attack": attack += value; break;
                case "health": health += value; break;
                case "guard": guard += value; break;
                case "speed": speed += value; break;
                case "boss": boss += value; break;
            }
            if (species >= 12 || tier < GroupSynergyTier) return;   // 삼합·방합은 십이지 영수부터
            attack += GroupSynergyValue(false, GroupKinds(TrioOf(species)), data);
            health += GroupSynergyValue(true, GroupKinds(SeasonOf(species)), data);
        }

        // 소환하지 않고(금전이 모자라도) 가진 동물로 바로 싸울 수 있다. 단 돌려 놓고 소환하지 않았으면 싸울 수 없다.
        public bool CanFight(DefenseData data) => Editable && !FortunePending && beasts.Count > 0 &&
            !LaneCrowded(data) && !Unsummoned;

        // ── 전투 ──
        public bool Start(DefenseData data)
        {
            if (FortunePending || !CanFight(data)) return false;
            spun = false;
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
            int order = 0;
            foreach (var b in beasts)
            {
                var unit = data.UnitAt(b.species);
                StatsOf(b, data, out int hp, out int attack, out double guard);
                // 조합 시너지: 토 방어(StatsOf의 guard에 포함), 수 공격 속도, 금 보스 피해
                Synergy(b.species, b.tier, data, out _, out _, out _, out int speed, out int boss);
                allies.Add(new Ally
                {
                    x = b.x, y = b.y, hy = b.y, lane = b.lane, species = b.species, tier = b.tier, level = b.level,
                    hp = hp, maxHp = hp, range = unit.range, attack = attack,
                    period = data.PeriodOf(b.species, b.tier) / (1 + haste[b.lane]) / (1 + speed / 100d), speed = data.MoveOf(b.species, b.tier), cycle = Math.Max(2, 4 - quicken[b.lane]),
                    cooldown = .12 + order++ % 4 * .05, owner = b.id,
                    guardBonus = guard - unit.skill.guard, bossDamage = boss, element = data.ElementOf(b.species), counter = data.counterBonus
                });
            }
            // 대운: 역마살(공격 속도 +25%), 괴강살(진영마다 레벨이 가장 높은 1마리 공격·체력 2배)
            if (Has(Fortune.Courier))
                foreach (var a in allies) a.period /= 1.25;
            if (Has(Fortune.Tyrant))
                for (int lane = 0; lane < 2; lane++)
                {
                    var top = allies.Where(a => a.lane == lane).OrderByDescending(a => a.level).FirstOrDefault();
                    if (top == null) continue;
                    top.attack *= 2;
                    top.hp = top.maxHp = top.hp * 2;
                }
            revived = new int[2];
            enemies.Clear();
            log.Clear();
            tickCount = spawned = defeated = leaks = bossTicks = trainedXp = 0;
            // 고른 현상금 보스(여럿 가능)마다 쿨타임을 걸고, 라운드 적을 다 잡으면 한꺼번에 나온다.
            bounty = Bounty.None;
            bountyBosses ??= new List<int>();
            bountyBosses.Clear();
            bountyKills = 0;
            for (int boss = 1; boss <= bountyReady.Length; boss++)
            {
                if (!Challenged(boss) || !BountyAvailable(boss, data)) continue;
                bountyBosses.Add(boss);
                bountyReady[boss - 1] = wave + data.bounty.cooldowns[boss - 1];
            }
            if (bountyBosses.Count > 0) bounty = Bounty.Waiting;
            ClearChallenges();
            phase = Phase.Fight;
            return true;
        }

        // 이번 라운드 i번째 적의 0~1 난수(판 씨앗·라운드로 정해져 저장 뒤 이어 해도 같다). salt로 용도를 나눈다.
        double Chance(int salt, int i) => Mix(hordeSeed ^ (0x3C6EF372 + salt * 0x1B873593), wave * 1009 + i) % 10000 / 10000.0;

        // i번째 적이 나오는 틱. 평균 간격 gap(초)은 그대로 두고, 1~enemyGroup마리씩 무리로 묶어 같은 때에 함께 내보낸다
        // (무리 사이 간격은 무리 크기 × gap이라 라운드 전체 길이는 예전과 같다).
        int SpawnTick(int i, double gap, DefenseData data)
        {
            int start = 0, most = Math.Max(1, data.enemyGroup);
            for (int g = 0; ; g++)
            {
                int size = 1 + Mix(hordeSeed ^ 0x27D4EB2F, wave * 64 + g) % most;
                if (i < start + size) return Round(start * gap * 10);
                start += size;
            }
        }

        public void Tick(DefenseData data)
        {
            if (phase != Phase.Fight) return;
            tickCount++;
            double dt = data.tick, level = Level(data);
            int total = EncounterCount(data), size = HordeCount(data), bossSlot = BossSlotOf(data);
            // 예전 구성이 다 나오는 데 걸리던 시간 안에 무리(+보스)를 고르게 나눠 내보낸다.
            double gap = LegacyCount(data) * Math.Max(.65, 1.12 - level * .016) / total;
            while (spawned < total && SpawnTick(spawned, gap, data) <= tickCount)
            {
                int i = spawned++;
                // 정규 보스(산문귀)는 여섯 번째(무리가 적으면 무리 뒤)로 나와 음양 구분선을 따라 온다.
                if (BossRound(data) && i == bossSlot)
                {
                    var card = data.EnemyAt("warden");
                    double upgraded = EnemyUpgradeScale(wave, data);
                    int bossHp = Round(card.hp * (1 + (level - 1) * .258) * (1 + level * .037) * (1 + (level - 1) * .22) * data.enemyHealth * upgraded);
                    enemies.Add(new Enemy { type = "warden", art = BossArt(HordeAnimal(), 1), hp = bossHp, maxHp = bossHp, x = 1.035, cooldown = .35, lane = Center, element = HordeElement(data),
                        attack = Round(card.attack * (1 + (level - 1) * .215) * 1.24 * (1 + (level - 1) * .19) * data.enemyAttack * upgraded) });
                    continue;
                }
                int h = BossRound(data) && i > bossSlot ? i - 1 : i;
                var horde = Horde(data);
                // 공망 대운: 5마리 중 1마리는 체력 1인 빈 껍데기
                int hordeHp = Has(Fortune.Void) && h % 5 == 4 ? 1 : Share(horde.hp, h, size);
                // 한 줄로 오지 않게: 전장 위 끝부터 아래 끝까지 어디서나 나오고, 나온 높이로 진영을 정한다(구분선 위 = 양, 아래 = 음).
                // 속도·크기도 마리마다 조금씩 다르고, 가끔 한 마리는 뒤처져(더 오른쪽에서) 온다.
                double top = data.laneTop[0], bottom = data.laneBottom[1], middle = (top + bottom) / 2;
                double y = middle + (Chance(0, i) * 2 - 1) * data.enemySpread * (bottom - top) / 2;
                int lane = y < data.LaneCenter(Center) ? 0 : 1;
                double late = Chance(3, i) < data.enemyStraggler ? .10 + Chance(4, i) * .15 : 0;
                enemies.Add(new Enemy { type = $"{horde.name}-{HordeVariant(h) + 1:D2}", hp = hordeHp, maxHp = hordeHp, cooldown = .35,
                    x = 1.035 + Chance(5, i) * .05 + late, dy = y - data.LaneCenter(lane),
                    pace = 1 + (Chance(1, i) * 2 - 1) * data.enemyPace, scale = 1 + (Chance(2, i) * 2 - 1) * data.enemySize,
                    lane = lane, attack = horde.attack, soul = Share(horde.soul, h, size), breach = Share(horde.breach, h, size), element = HordeElement(data),
                    gold = KillGold(data) });
            }
            foreach (var ally in allies)
                if (ally.hp > 0) Act(ally, data, dt);
            for (int i = 0; i < enemies.Count;)
            {
                var enemy = enemies[i];
                var card = CardOf(enemy, data);
                if (enemy.burnLeft > 0)
                {
                    double before = enemy.hp;
                    enemy.hp -= enemy.burn * dt;
                    if (enemy.burnOwner >= 0 && enemy.burnOwner < allies.Count)
                    {
                        allies[enemy.burnOwner].dealt += before - Math.Max(0, enemy.hp);
                        if (before > 0 && enemy.hp <= 0) enemy.killer = enemy.burnOwner;   // 화상으로 쓰러뜨려도 막타
                    }
                    enemy.burnLeft -= dt;
                    if (enemy.burnLeft <= 0) enemy.burn = 0;
                }
                if (enemy.hp <= 0)
                {
                    // 처치 경험치는 없다(2026-12-17 폐기). 현상금 보스는 금전(+정수·소환권)을 준다.
                    if (enemy.type == "bounty")
                    {
                        int boss = enemy.boss > 0 ? enemy.boss : difficulty;
                        int reward = BountyEssence(boss, data), coins = BountyGold(boss, data);
                        essence += reward;
                        gold += coins;
                        bountyKills++;
                        bountyTotal++;
                        // 선택 소환권: 보스 4 성체 1 · 5 왕 1 · 6 왕 2(bounty.ticket 등급 + 1, ticketCount 장 수)
                        int ticket = BountyTicket(boss, data), many = BountyTicketCount(boss, data);
                        for (int t = 0; t < many; t++) (tickets ??= new List<int>()).Add(ticket - 1);
                        log.Add($"임무 완수 · 현상금 보스 {boss}" + (coins > 0 ? $" · 금전 +{coins}" : "") + (reward > 0 ? $" · 정수 +{reward}" : "") + (many > 0 ? $" · {TierNames[ticket - 1]} 부적 {many}" : ""));
                    }
                    else
                    {
                        if (enemy.type == "warden")
                        {
                            // 정규 보스: 부적 + 정수(2026-12-21, 낮은 라운드 1개 → 높을수록 많이)
                            int bossIndex = data.bossEvery > 0 ? wave / data.bossEvery - 1 : 0;
                            int gems = data.bossEssence != null && data.bossEssence.Length > 0 ? data.bossEssence[Math.Max(0, Math.Min(bossIndex, data.bossEssence.Length - 1))] : 0;
                            essence += gems;
                            if (data.bossTicket > 0) (tickets ??= new List<int>()).Add(data.bossTicket - 1);
                            log.Add("보스 처치" + (data.bossTicket > 0 ? $" · {TierNames[data.bossTicket - 1]} 부적" : "") + (gems > 0 ? $" · 정수 +{gems}" : ""));
                        }
                        defeated++;
                        totalKills++;
                        // 소울은 없앴다(2026-12-21 사용자 결정). 무리 처치는 금전만, 복채 대운이면 2배.
                        if (IsHorde(enemy.type))
                        {
                            int coins = (enemy.gold > 0 ? enemy.gold : data.killGold) * (Has(Fortune.Fee) ? 2 : 1);
                            gold += coins;
                            (goldDrops ??= new List<GoldDrop>()).Add(new GoldDrop { lane = enemy.lane, x = enemy.x, dy = enemy.dy, amount = coins });
                        }
                    }
                    enemies.RemoveAt(i);
                    continue;
                }
                // 현상금 보스도 일반 적처럼 구분선을 따라 걸어와 가장 앞의 아군(양·음 모두)을 공격한다.
                bool center = enemy.lane == Center;
                var defender = allies.Where(a => a.hp > 0 && (center || a.lane == enemy.lane) && a.x <= enemy.x + .01)
                    .OrderByDescending(a => a.x).FirstOrDefault();
                double stop = defender == null ? .02 : defender.x + .05;
                double cold = center ? 0 : chill[enemy.lane];
                // 보스가 아닌 모든 적(오른쪽에서 몰려오는 무리)은 보스와 같은 걸음 hordeSpeed(2026-12-15 사용자 요청, 0.2)로 걷는다.
                // 그 위에 enemySpeed 배율·마리마다 pace(enemyPace)를 곱한다(지금은 1·0이라 보스와 똑같다). 감속·대운은 보스와 같게 적용.
                bool isBoss = enemy.type == "warden" || enemy.type == "bounty";
                double walk = !isBoss && data.hordeSpeed > 0 ? data.hordeSpeed : card.speed;
                // 라운드가 올라도 빨라지지 않는다(2026-12-15 사용자 결정, 예전에는 라운드 레벨당 +1%).
                double speed = walk * (enemy.slowLeft > 0 ? 1 - enemy.slow : 1) * (1 - cold)
                    * (Has(Fortune.Blossom) ? .75 : 1)
                    * (isBoss ? 1 : data.enemySpeed * enemy.Pace);
                if (enemy.slowLeft > 0) { enemy.slowLeft -= dt; if (enemy.slowLeft <= 0) enemy.slow = 0; }
                if (enemy.x > stop + .004) enemy.x = Math.Max(stop, enemy.x - speed * dt);
                else if (defender == null)
                {
                    if (enemy.type == "bounty")
                    {
                        // 막아 줄 아군이 없어 성문까지 오면 현상금 보스는 라이프를 빼앗고 달아난다(높은 보스일수록 많이, 보상 없음).
                        // 마지막 현상금 보스도 바로 실패가 아니라 penalty만큼만 잃는다(2026-12-21 사용자 결정, 보스 6 = −10).
                        int boss = enemy.boss > 0 ? enemy.boss : difficulty;
                        int penalty = data.bounty.penalty[Math.Min(boss, data.bounty.penalty.Length) - 1];
                        gate = Math.Max(0, gate - penalty);
                        enemies.RemoveAt(i);
                        log.Add($"현상금 보스 {boss}가 달아났다 · 라이프 -{penalty}");
                        continue;
                    }
                    if (!center && wards[enemy.lane] > 0)
                    {
                        wards[enemy.lane]--;
                        enemy.x = .6;
                        log.Add("겨울여우가 누수를 막았다");
                        i++;
                        continue;
                    }
                    // 적 무리 1마리 = 라이프 −1, 정규 보스 = −bossLeak, 마지막 라운드 정규 보스 = 바로 실패
                    bool warden = enemy.type == "warden";
                    int lost = !warden ? 1 : LastRound(data) ? gate : data.bossLeak;
                    gate = Math.Max(0, gate - lost);
                    if (warden) log.Add(LastRound(data) ? "마지막 보스를 놓쳤다 · 실패" : $"보스를 놓쳤다 · 라이프 -{lost}");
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
                        double hit = Round(enemy.attack * CounterRate(enemy.element, defender.element, defender.counter) * (1 - Math.Min(.8, data.UnitAt(defender.species).skill.guard + defender.guardBonus)));
                        defender.taken += Math.Min(hit, defender.hp);
                        defender.hp = Math.Max(0, defender.hp - hit);
                        // 반조살 대운: 받은 피해의 40%를 때린 적에게 되돌린다(쓰러뜨리면 다음 틱에 처치된다).
                        if (Has(Fortune.Mirror)) Hurt(defender, enemy, hit * .4);
                        // 회두 대운: 라운드마다 진영별로 처음 쓰러진 1마리가 체력 50%로 일어선다.
                        if (defender.hp <= 0 && Has(Fortune.Return) && revived != null && revived[defender.lane] == 0)
                        {
                            revived[defender.lane] = 1;
                            defender.hp = Math.Max(1, Round(defender.maxHp * .5));
                            log.Add("회두 · 쓰러진 아군이 일어섰다");
                        }
                    }
                }
                i++;
            }
            if (gate <= 0) { phase = Phase.Lost; return; }

            // 현상금 보스는 시간 제한 없이 싸운다. 아군을 모두 쓰러뜨리면 성문 쪽으로 가서 달아난다. bossTicks는 걸린 시간 기록용.
            // 나온 보스가 모두 잡히거나 달아나면 끝난다(하나라도 잡았으면 Killed).
            if (bounty == Bounty.Active)
            {
                bossTicks++;
                if (!enemies.Any(e => e.type == "bounty")) bounty = bountyKills > 0 ? Bounty.Killed : Bounty.Escaped;
            }
            bool cleared = spawned == total && enemies.Count == 0;
            if (cleared && bounty == Bounty.Waiting)
            {
                // 라운드 적을 모두 잡으면 고른 현상금 보스들이 한꺼번에 구분선으로 나온다(조금씩 뒤에 줄지어). 체력·공격력은 보스별 고정값이다.
                if (bountyBosses == null || bountyBosses.Count == 0) bountyBosses = new List<int> { difficulty };
                for (int k = 0; k < bountyBosses.Count; k++)
                {
                    double upgraded = BountyScale(bountyBosses[k], data);
                    int boss = bountyBosses[k], hp = Round(data.bounty.hp[boss - 1] * upgraded);
                    enemies.Add(new Enemy { type = "bounty", boss = boss, element = HordeElement(data), art = BossArt(Mix(hordeSeed, wave * 13 + boss) % 12, boss + 7), lane = Center,
                        hp = hp, maxHp = hp, x = data.bounty.x + k * .08, cooldown = .35 + k * .2, attack = Round(data.bounty.attack[boss - 1] * upgraded) });
                }
                bounty = Bounty.Active;
                bossTicks = 0;
                log.Add(bountyBosses.Count > 1 ? $"현상금 보스 {bountyBosses.Count}마리 출현" : "현상금 보스 출현");
                return;
            }
            if (cleared && bounty != Bounty.Active)
            {
                phase = LastRound(data) ? Phase.Won : Phase.Clear;
            }
        }

        // 아군 행동: 시야 안에 적이 들어오면 사거리까지 걸어가 공격한다. 구분선의 적은 양 진영 모두 노린다.
        void Act(Ally ally, DefenseData data, double dt)
        {
            var unit = data.UnitAt(ally.species);
            ally.strike = Math.Max(0, ally.strike - dt);
            ally.cooldown -= dt;
            var foes = enemies.Where(e => e.hp > 0 && e.x < .95 && (e.lane == ally.lane || e.lane == Center)).ToArray();
            if (ally.hy <= 0) ally.hy = ally.y;
            if (foes.Length == 0) { Drift(ally, ally.hy, data, dt); return; }
            if (unit.attack == 0)
            {
                // 계절 동물은 자리를 지키며 직접 피해를 주지 않는다. 제비는 일반 적을 앞쪽 적 뒤로 모은다.
                if (ally.cooldown > 0 || unit.skill.gather <= 0) return;
                var group = foes.Where(e => e.lane == ally.lane && e.type != "bounty" && e.type != "warden").OrderBy(e => e.x).ToArray();
                if (group.Length < 2) return;
                ally.cooldown = ally.period;
                double lead = group[0].x + .05, pull = Math.Min(.9, Effect(unit.skill.gather, ally.tier));
                foreach (var foe in group.Where(e => e.x > lead)) foe.x -= (foe.x - lead) * pull;
                return;
            }
            // 사거리는 동물을 중심으로 한 원(2026-12-22 사용자 요청, 예전에는 가로 거리만 봄). 원 밖이면 가까이 걸어간다.
            var near = foes.OrderBy(e => Reach(ally, e, data)).First();
            if (Math.Abs(near.x - ally.x) > data.sight) { Drift(ally, ally.hy, data, dt); return; }
            if (Reach(ally, near, data) > ally.range)
            {
                double step = (ally.speed > 0 ? ally.speed : data.walkSpeed) * dt, hold = Math.Min(.05, ally.range * .8);
                ally.x = near.x > ally.x ? Math.Min(near.x - hold, ally.x + step) : Math.Max(near.x + hold, ally.x - step);
                // 2026-12-22 사용자 요청: 배치는 진영 왼쪽이지만, 적을 보면(어그로) 오른쪽 전장(chaseRight)까지 쫓아가 싸운다.
                ally.x = Clamp(ally.x, .02, data.chaseRight > 0 ? data.chaseRight : data.moveRight);
            }
            Drift(ally, AimY(ally, near, data), data, dt);
            if (ally.cooldown > 0) return;
            var target = foes.Where(e => Reach(ally, e, data) <= ally.range + .01).OrderBy(e => Reach(ally, e, data)).FirstOrDefault();
            if (target == null) return;
            Cast(ally, target, foes, data);
        }

        // ── 사거리 원(2026-12-22 사용자 요청): 사거리는 전장 폭 기준 반지름이다. 세로 거리는 설계 화면 비율(800/1422)로 가로 단위로 바꿔 잰다.
        //    근접은 사거리 MeleeRange 미만(근접 약 0.05, 원거리 0.1~0.2). ──
        //    쿼터뷰라 사거리 원은 45도 위에서 본 타원(세로 = 가로 × ViewTilt)이다. 판정도 같은 타원으로 한다.
        // 전장 세로/가로(2026-12-26 좌우 분리: 전장 설계 좌표 1060 × 약 950)
        public const double FieldAspect = .9, MeleeRange = .09, ViewTilt = .45;
        public static bool IsMelee(double range) => range < MeleeRange;
        static double Reach(Ally ally, Enemy foe, DefenseData data)
        {
            double dx = foe.x - ally.x, dy = (data.LaneCenter(foe.lane) + foe.dy - ally.y) * FieldAspect / ViewTilt;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        // 적을 향해 갈 세로 위치. 원래 자리와의 차이를 조금 남겨 한 점에 겹치지 않게 한다.
        // 구분선(가운데)의 적에게는 양·음 진영이 모두 가운데로 모인다. 근거리는 구분선에 바짝, 원거리는 조금 뒤에 선다.
        static double AimY(Ally ally, Enemy foe, DefenseData data)
        {
            bool melee = IsMelee(ally.range);
            double home = data.LaneCenter(ally.lane), spread = (ally.hy - home) * .35;
            double aim = data.LaneCenter(foe.lane) + foe.dy, want;
            if (foe.lane == Center)
            {
                double divider = data.LaneCenter(Center), side = ally.lane == 0 ? -1 : 1;
                want = melee ? divider + side * .025 + spread * .2 : ally.hy + (divider + side * .06 - ally.hy) * .7;
            }
            else
            {
                // 2026-12-22 사용자 요청: 적과 겹쳐 체력이 안 보이지 않게 위아래로 퍼져 싸운다.
                //    근접은 적보다 조금 위나 아래(동물마다 번갈아)에 서고, 원거리는 제 높이를 더 지키며 적 쪽으로 절반만 다가간다.
                double offset = (ally.owner & 1) == 0 ? -.028 : .028;
                want = melee ? aim + offset + spread * .2 : ally.hy + (aim - ally.hy) * .5;
            }
            // 2026-12-26 고침: 서는 높이와 적의 높이 차이는 사거리 타원 안(사거리의 60%)으로 줄인다.
            //    전장이 세로로 길어져(FieldAspect 0.56 → 0.9) 위아래로 벌어진 채 적 바로 옆에 멈춰 공격하지 못하던 문제(특히 음진 아래쪽).
            double gap = ally.range * .6 * ViewTilt / FieldAspect;
            return Clamp(want, aim - gap, aim + gap);
        }

        // 세로로 목표 위치까지 걷는다. 가로보다 조금 느리게 움직여 비스듬히 다가간다.
        static void Drift(Ally ally, double aimY, DefenseData data, double dt)
        {
            double step = (ally.speed > 0 ? ally.speed : data.walkSpeed) * .8 * dt;
            ally.y = Clamp(ally.y + Clamp(aimY - ally.y, -step, step), data.laneTop[0], data.laneBottom[1]);
        }

        void Cast(Ally ally, Enemy target, Enemy[] foes, DefenseData data)
        {
            var skill = data.UnitAt(ally.species).skill;
            ally.cooldown = ally.period;
            ally.casts++;
            ally.strike = .25;
            ally.tx = target.x;
            ally.ty = data.LaneCenter(target.lane) + target.dy;
            int damage = Round(ally.attack * (ally.casts % ally.cycle == 0 ? 1 + skill.crit : 1));
            Hurt(ally, target, damage);
            if (skill.slow > 0) { target.slow = Math.Max(target.slow, skill.slow); target.slowLeft = 1.5; }
            if (skill.push > 0 && target.type != "bounty") target.x = Math.Min(.96, target.x + skill.push);
            if (skill.burn > 0) { target.burn = Math.Max(target.burn, damage * skill.burn); target.burnLeft = 1.6; target.burnOwner = allies.IndexOf(ally); }
            // 얼음 가시(쥐왕부터): 강화 공격 차례에 대상 바로 앞 땅에서 가시가 줄지어 솟아 그 줄의 적을 꿰뚫고 얼린다.
            if (skill.spikes > 0 && ally.tier >= skill.spikesTier && ally.casts % ally.cycle == 0)
            {
                double from = target.x - .02, to = target.x + skill.spikesReach;
                int spike = Math.Max(1, Round(ally.attack * skill.spikes));
                foreach (var foe in foes.Where(e => e.lane == target.lane && e.x >= from && e.x <= to))
                {
                    Hurt(ally, foe, spike);
                    foe.slow = Math.Max(foe.slow, skill.spikesSlow);
                    foe.slowLeft = Math.Max(foe.slowLeft, skill.spikesFreeze);
                }
                Bursts.Add(new Burst { kind = "ice-spikes", x = from, lane = target.lane });
            }
            double spread = skill.pierce > 0 ? skill.pierce : skill.splash;
            if (spread <= 0) return;
            foreach (var foe in foes.Where(e => e != target && (skill.pierce > 0 ? e.x >= target.x - .01 : Math.Abs(e.x - target.x) < .24))
                         .OrderBy(e => Math.Abs(e.x - target.x)).Take(ally.species >= 12 ? 2 : 1))
                Hurt(ally, foe, Math.Max(1, Round(damage * spread)));
        }

        // 화면 연출용 스킬 발동 기록(저장하지 않음). 화면이 그릴 때 가져가고 비운다. x·lane은 얼음 가시 기준점(가시가 시작하는 땅)·줄, "exp"는 처치 경험치(x·lane 쓰러진 적, tx·ty 잡은 아군, amount), "levelup"은 레벨 업(x·y 아군).
        public sealed class Burst { public string kind; public double x, y, tx, ty; public int lane, amount; }
        [NonSerialized] List<Burst> bursts;
        public List<Burst> Bursts => bursts ??= new List<Burst>();

        // 피해를 주고 실제로 깎인 만큼(남은 체력을 넘지 않게) 통계에 더한다. 이 공격으로 쓰러뜨렸으면 막타로 적어 둔다.
        // 이번 판 적 오행: 오행 맵이면 그 맵 오행, 아니면 hordeElement가 켜져 있을 때 그 라운드 동물의 오행, 아니면 -1(없음)
        int HordeElement(DefenseData data) { int m = MapElement(data); return m >= 0 ? m : data.hordeElement ? BranchElements[HordeAnimal()] : -1; }
        // 상극: attacker 오행이 target 오행을 이긴다(목→토, 화→금, 토→수, 금→목, 수→화)
        public static bool Overcomes(int attacker, int target) => attacker >= 0 && target >= 0 && (attacker + 2) % 5 == target;
        // attacker가 target을 때릴 때 상극 배율: 극하면 1 + c, 극 당하면 1 − c, 아니면 1
        public static double CounterRate(int attacker, int target, double c) => Overcomes(attacker, target) ? 1 + c : Overcomes(target, attacker) ? 1 - c : 1;

        void Hurt(Ally ally, Enemy foe, double damage)
        {
            double before = foe.hp;
            // 오행 상극: 아군이 적을 극하면 피해 +counter, 적에게 극 당하면 −counter
            damage *= CounterRate(ally.element, foe.element, ally.counter);
            // 금 오행 시너지: 정규·현상금 보스에게 주는 피해 +bossDamage%
            if (ally.bossDamage > 0 && (foe.type == "bounty" || foe.type == "warden")) damage *= 1 + ally.bossDamage / 100;
            foe.hp = Math.Max(0, foe.hp - damage);
            ally.dealt += before - foe.hp;
            if (before > 0 && foe.hp <= 0) foe.killer = allies.IndexOf(ally);
        }

        // ── 연습 모드(2026-12-02 사용자 요청): 원정과 따로 저장되는 연습 판에서, 아무 동물·등급이나 바로 소환하고
        //    재화·라운드를 바꿔 스킬과 조합을 바로 시험한다(예: 쥐왕 얼음 가시). 원정 판에는 영향이 없다. ──
        public bool practice;

        // 그 동물을 그 등급으로 바로 필드에 놓는다(신수는 단계 없음, 진영은 대장 음양). 명식 단계였으면 정비 단계로 넘긴다.
        public bool PracticeAdd(int species, int tier, DefenseData data, Func<int, int> draw)
        {
            if (!practice || !Editable || FortunePending) return false;
            bool divine = IsSpecial(species);
            tier = divine ? DivineTier : Math.Max(0, Math.Min(3, tier));
            var leader = divine ? Recipes.FirstOrDefault(r => r.result == species) : null;
            int lane = leader != null ? leader.species[0] % 2 : species % 2;
            var beast = new Beast { id = nextId++, species = species, tier = tier, lane = lane, level = GrowthOf(species, data).stageStart[tier] };
            Place(beast, data, draw);
            beasts.Add(beast);
            if (species < 12) seen[species] = 1;
            if (phase == Phase.Prepare) phase = Phase.Arrange;
            CheckAchievements(data);
            return true;
        }

        // 선택 소환권을 쓴다: 그 등급(tier, -1이면 첫 권) 권 한 장으로 고른 십이지 한 마리를 소환한다(진영 마리 수를 넘으면 합성으로 줄여야 싸울 수 있다).
        public int TicketCount(int tier)
        {
            int count = 0;
            if (tickets != null) foreach (int t in tickets) if (t == tier) count++;
            return count;
        }

        public bool UseTicket(int species, DefenseData data, Func<int, int> draw, int tier = -1)
        {
            if (!Editable || FortunePending || tickets == null || tickets.Count == 0 || species < 0 || species >= 12) return false;
            int index = tier < 0 ? 0 : tickets.IndexOf(tier);
            if (index < 0) return false;
            tier = Math.Max(0, Math.Min(3, tickets[index]));
            tickets.RemoveAt(index);
            var beast = new Beast { id = nextId++, species = species, tier = tier, lane = species % 2, level = GrowthOf(species, data).stageStart[tier] };
            Place(beast, data, draw);
            beasts.Add(beast);
            seen[species] = 1;
            summoned[data.ElementOf(species)]++;
            if (phase == Phase.Prepare) phase = Phase.Arrange;
            CheckAchievements(data);
            return true;
        }

        public void PracticeClear() { if (practice && Editable) beasts.Clear(); }

        // 띠 동물 선물(2026-12-15 사용자 요청): 새 원정을 시작할 때 내 고유 명식의 띠(연주 지지) 동물 새끼 1마리를 받는다.
        public void Gift(int species, DefenseData data, Func<int, int> draw)
        {
            if (species < 0 || species >= 12) return;
            var cub = new Beast { id = nextId++, species = species, tier = 0, lane = species % 2, level = GrowthOf(species, data).stageStart[0] };
            Place(cub, data, draw);
            beasts.Add(cub);
            seen[species] = 1;
            summoned[data.ElementOf(species)]++;
            CheckAchievements(data);
        }

        // 명식의 선물(2026-12-15 사용자 요청): 새 원정 시작 때 내 명식(연·월·일·시주, 시를 모르면 시주 -1)으로 세 가지를 받는다.
        //   ① 띠(연주 지지) 동물 새끼 1마리 ② 일간(일주 천간 = 나) 오행 강화 +birthElementUpgrade(정수 오행 업그레이드와 같은 효과)
        //   ③ 일간 음양 진영 강화(양 일간 → 양진, 음 일간 → 음진). 사주 용어는 전통에서, 게임 효과는 게임이 정한 것.
        public void Blessing(int[] pillars, DefenseData data, Func<int, int> draw)
        {
            if (pillars == null || pillars.Length < 4) return;
            birthAnimal = Branch(pillars[0]);
            Gift(birthAnimal, data, draw);
            elementUpgrades[DayElement(pillars)] += data.birthElementUpgrade;
            birthLane = DayLane(pillars);
        }

        // 일간 오행(나)
        public static int DayElement(int[] pillars) => StemElement(pillars[2]);
        // 일간 음양 진영: 양간(甲丙戊庚壬) 0 = 양진, 음간(乙丁己辛癸) 1 = 음진
        public static int DayLane(int[] pillars) => Stem(pillars[2]) % 2;
        // 동물이 서는 진영: 십이지는 지지 음양, 신수는 대장 동물을 따른다. 그 밖(영물 등)은 -1.
        public static int SpeciesLane(int species) =>
            species < 12 ? species % 2 : species < 16 ? Trios[species - 12][1] % 2 : species < 20 ? Seasons[species - 16][0] % 2 : -1;

        public void PracticeGive(int essenceGain, int soulGain)
        {
            if (!practice) return;
            essence += essenceGain;
            soul += soulGain;
        }

        public void PracticeGold(int amount) { if (practice) gold += amount; }

        // 라운드 바꾸기(적 무리 동물·난도가 그 라운드 것으로 바뀐다)
        public void PracticeWave(int delta, DefenseData data)
        {
            if (!practice || !Editable) return;
            wave = Math.Max(1, Math.Min(Endless(data) ? 999 : Waves(data), wave + delta));
        }

        public void Advance(DefenseData data, Func<int, int> draw)
        {
            if (phase != Phase.Clear) return;
            log.Clear();
            // 대운: 귀순(막은 라운드 동물 새끼 1마리 합류), 천을귀인(5라운드마다 라이프 +1)
            if (Has(Fortune.Surrender))
            {
                int animal = HordeAnimal();
                var cub = new Beast { id = nextId++, species = animal, tier = 0, lane = animal % 2, level = GrowthOf(animal, data).stageStart[0] };
                Place(cub, data, draw);
                beasts.Add(cub);
                summoned[data.ElementOf(animal)]++;
                log.Add("귀순 · 새끼 1마리 합류");
            }
            if (Has(Fortune.Patron) && wave % 5 == 0) gate += 1;
            // 금전: 라운드 수입 + 이자(남은 금전 기준), 소환 비용은 그대로
            int interest = Interest(data);
            gold += data.goldPerRound + interest;
            if (data.goldPerRound + interest > 0) log.Add((data.goldPerRound > 0 ? $"금전 +{data.goldPerRound}" : "") + (interest > 0 ? (data.goldPerRound > 0 ? " · " : "") + $"이자 +{interest}" : ""));
            // 소환 비용은 라운드가 바뀌어도 처음으로 돌아가지 않는다(2026-12-22 사용자 결정: 판 내내 한 번마다 +50).
            CheckAchievements(data);
            wave++;
            phase = Phase.Prepare;
            // 라운드가 넘어가도 명식판은 그대로 둔다(2026-12-15 사용자 결정). 새 명식은 소환하거나 리롤할 때만 나온다.
            rolls = 0;
            ClearChallenges();
            bounty = Bounty.None;
            bountyBosses?.Clear();
            if (wave % FortuneEvery == 0) OfferFortune(draw);
        }
    }
}
