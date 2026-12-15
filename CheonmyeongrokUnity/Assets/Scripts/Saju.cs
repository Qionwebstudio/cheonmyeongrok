using System;
using System.Linq;

namespace Cheonmyeongrok
{
    // 내 고유 명식(2026-12-15 사용자 요청): 생년월일(양력)·태어난 시로 연·월·일·시주를 세우고 간단한 풀이를 만든다.
    // 순수 C#(UnityEngine 미참조). 간지 계산은 전통 방식이고, 풀이 문구·동물 선물은 게임이 정한 것이다.
    // 절기(입춘 등)는 해마다 하루쯤 다르지만 평균 날짜로 근사한다(게임용 풀이).
    [Serializable]
    public sealed class Profile
    {
        // hour: 태어난 시의 지지(0 子시 … 11 亥시), 모르면 -1
        public int year, month, day, hour = -1;

        public int[] Pillars => Saju.Pillars(year, month, day, hour);
        // 띠 = 연주 지지 동물(DefenseRun 종 번호와 같다)
        public int Animal => DefenseRun.Branch(Pillars[0]);
    }

    public static class Saju
    {
        public const int MinYear = 1930, MaxYear = 2026;

        // 천간·지지 번호 → 60갑자 번호(甲子 = 0)
        public static int Index(int stem, int branch) => ((6 * stem - 5 * branch) % 60 + 60) % 60;

        // 1~12월의 절입일(소한·입춘·경칩·청명·입하·망종·소서·입추·백로·한로·입동·대설) 평균 날짜
        static readonly int[] TermDay = { 6, 4, 6, 5, 6, 6, 7, 8, 8, 8, 7, 7 };

        public static int DaysIn(int year, int month) => DateTime.DaysInMonth(year, month);

        // 연·월·일·시주(60갑자 번호). 시를 모르면 시주는 -1.
        public static int[] Pillars(int year, int month, int day, int hour)
        {
            // 연주: 입춘 전이면 지난해
            int sajuYear = month < 2 || (month == 2 && day < TermDay[1]) ? year - 1 : year;
            int yearCard = ((sajuYear - 4) % 60 + 60) % 60;
            // 월주: 그달 절입일 뒤면 그달 지지(1월 丑 … 12월 子), 전이면 앞달 지지. 천간은 연간에서(갑기년 丙寅월부터)
            int monthBranch = day >= TermDay[month - 1] ? month % 12 : (month + 11) % 12;
            int monthStem = (DefenseRun.Stem(yearCard) * 2 + 2 + (monthBranch + 10) % 12) % 10;
            // 일주: 1900-01-01이 甲戌일(10)
            int days = (int)(new DateTime(year, month, day) - new DateTime(1900, 1, 1)).TotalDays;
            int dayCard = ((10 + days) % 60 + 60) % 60;
            // 시주: 지지는 고른 시, 천간은 일간에서(갑기일 甲子시부터)
            int hourCard = hour < 0 ? -1 : Index((DefenseRun.Stem(dayCard) * 2 + hour) % 10, hour);
            return new[] { yearCard, Index(monthStem, monthBranch), dayCard, hourCard };
        }

        // 명식 글자(천간·지지)의 오행 수. 시주를 모르면 6글자.
        public static int[] Elements(int[] pillars)
        {
            var counts = new int[5];
            foreach (int card in pillars)
            {
                if (card < 0) continue;
                counts[DefenseRun.StemElement(card)]++;
                counts[DefenseRun.BranchElements[DefenseRun.Branch(card)]]++;
            }
            return counts;
        }

        public static int Most(int[] counts) => Enumerable.Range(0, 5).OrderByDescending(e => counts[e]).First();
        public static int Least(int[] counts) => Enumerable.Range(0, 5).OrderBy(e => counts[e]).First();

        // 한 줄 풀이: 일간(일주 천간)으로 나를 정의한다.
        static readonly string[] DayMaster =
        {
            "곧게 뻗는 큰 나무 · 앞장서 길을 여는 개척자",
            "꺾이지 않는 꽃덩굴 · 어디서든 피어나는 생존가",
            "세상을 비추는 한낮의 해 · 뜨거운 낙천가",
            "어둠을 밝히는 등불 · 섬세한 마음의 길잡이",
            "듬직한 큰 산 · 모두가 기대는 버팀목",
            "만물을 기르는 너른 들 · 다정한 살림꾼",
            "갓 벼린 무쇠 칼 · 의리 있는 승부사",
            "반짝이는 보석 · 빈틈없는 완벽주의자",
            "끝없는 큰 바다 · 자유로운 모험가",
            "만물을 적시는 단비 · 조용한 지혜자"
        };

        public static string Define(int[] pillars) => DayMaster[DefenseRun.Stem(pillars[2])];

        // 오행이 뜻하는 기운(풀이 칸에 짧게)
        public static readonly string[] ElementTraits = { "성장·도전", "열정·표현", "안정·믿음", "결단·의리", "지혜·유연" };

        // 띠와 잘 어울리는 동물(전통 지지 조합): 삼합 두 동물 + 육합 한 동물
        public static int[] Friends(int animal)
        {
            var trio = DefenseRun.Trios.First(t => t.Contains(animal));
            return trio.Where(s => s != animal).Append((13 - animal) % 12).ToArray();
        }
    }
}
