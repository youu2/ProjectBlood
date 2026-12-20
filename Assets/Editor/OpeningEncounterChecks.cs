using System;
using UnityEngine;

namespace ProjectBlood
{
    /// <summary>固定种子抽样检查第一关随机遭遇的预算与敌人组成。</summary>
    public static class OpeningEncounterChecks
    {
        private const int SeedCount = 512;

        public static void Run()
        {
            var originalState = UnityEngine.Random.state;
            try
            {
                Require(OpeningEncounter.Plan(1, 0) == null, "later difficulty falls back");
                Require(OpeningEncounter.Plan(0, -1) == null, "negative room falls back");
                Require(OpeningEncounter.Plan(0, 3) == null, "room index above range falls back");

                var variants = new int[3];
                var totalScores = new int[3];
                var waveCounts = new int[3];
                var score2Count = new int[3];
                var eligibleCount = new int[3];

                for (int seed = 0; seed < SeedCount; seed++)
                {
                    UnityEngine.Random.InitState(seed * 7919 + 104729);
                    for (int room = 0; room < 3; room++)
                    {
                        var plan = OpeningEncounter.Plan(0, room);
                        Require(plan != null && plan.Length > 0, "room plan exists " + room);
                        int sum = 0;
                        int twos = 0;
                        foreach (var wave in plan)
                        {
                            Require(wave != null && wave.Length > 0, "wave is nonempty " + room);
                            int waveScore = 0;
                            int waveTwos = 0;
                            foreach (int score in wave)
                            {
                                Require(score == 1 || score == 2, "enemy score is 1 or 2");
                                if (score == 2) waveTwos++;
                                waveScore += score;
                            }
                            Require(waveScore >= 2 && waveScore <= 5, "wave score budget 2..5");
                            Require(waveTwos <= 1, "at most one shooter per wave");
                            // 第一名射手出现后不再抽取，纯近战波的最后 1 分也不能抽射手。
                            int firstShooter = Array.IndexOf(wave, 2);
                            eligibleCount[room] += firstShooter < 0 ? wave.Length - 1 : firstShooter + 1;
                            sum += waveScore;
                            twos += waveTwos;
                        }

                        int min = 3 + room * 2;
                        int max = min + 1;
                        int waveMin = Math.Max(1, room);
                        int waveMax = room + 1;
                        Require(sum >= min && sum <= max, "room score budget " + room);
                        Require(plan.Length >= waveMin && plan.Length <= waveMax, "room wave count " + room);
                        if (room == 1 && sum == 6)
                            Require(plan.Length == 2, "second room max budget uses two waves");

                        variants[room] |= 1 << (sum - min);
                        variants[room] |= 4 << (plan.Length - waveMin);
                        totalScores[room] += sum;
                        waveCounts[room] += plan.Length;
                        score2Count[room] += twos;
                    }
                }

                double[] expected = { .10, .35, .65 };
                for (int room = 0; room < 3; room++)
                {
                    Require(variants[room] == (room == 0 ? 7 : 15), "all score and wave options sampled");
                    double rate = (double)score2Count[room] / eligibleCount[room];
                    Require(Math.Abs(rate - expected[room]) < .06, "conditional shooter weight " + room);
                    Debug.Log($"[PB] OpeningEncounter room={room + 1} seeds={SeedCount} " +
                        $"avgWaves={(double)waveCounts[room] / SeedCount:F2} " +
                        $"avgScore={(double)totalScores[room] / SeedCount:F2} " +
                        $"shooterRoll={rate:P1}");
                }
            }
            finally
            {
                UnityEngine.Random.state = originalState;
            }
        }

        private static void Require(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("[PB] OpeningEncounter failed: " + name);
        }
    }
}
