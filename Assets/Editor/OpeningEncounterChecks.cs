using System;

namespace ProjectBlood
{
    /// <summary>不依赖 Unity 场景的第一关遭遇表断言，由编辑器验证入口调用。</summary>
    public static class OpeningEncounterChecks
    {
        public static void Run()
        {
            Require(OpeningEncounter.Plan(1, 0) == null, "later difficulty falls back");
            Require(OpeningEncounter.Plan(0, -1) == null, "negative room falls back");
            Require(OpeningEncounter.Plan(0, 3) == null, "rooms after opening segment fall back");

            var first = OpeningEncounter.Plan(0, 0);
            Require(first != null && first.Length == 1, "first room has one wave");
            Require(first[0].Length == 3 && first[0][0] == 1 && first[0][1] == 1 && first[0][2] == 1,
                "first room starts with three basic enemies");

            var second = OpeningEncounter.Plan(0, 1);
            Require(second.Length == 2 && second[0].Length == 2 && second[1].Length == 2,
                "second room splits pressure across two waves");
            Require(CountScore(second, 2) == 1, "second room introduces one ranged enemy");

            var third = OpeningEncounter.Plan(0, 2);
            Require(third.Length == 2 && CountScore(third, 2) == 2,
                "third room increases mixed enemy presence");
            Require(CountScore(third, 1) + CountScore(third, 2) == 5,
                "third room total count stays bounded");

            first[0][0] = 4;
            Require(OpeningEncounter.Plan(0, 0)[0][0] == 1, "plan results cannot mutate templates");
        }

        private static int CountScore(int[][] waves, int score)
        {
            int count = 0;
            foreach (var wave in waves)
                foreach (var value in wave)
                    if (value == score) count++;
            return count;
        }

        private static void Require(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("[PB] OpeningEncounter failed: " + name);
        }
    }
}
