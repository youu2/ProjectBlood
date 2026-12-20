using System.Collections.Generic;
using UnityEngine;

namespace ProjectBlood
{
    /// <summary>1-1 按已清普通房数调整整房预算。每波返回 EnemyFactory 使用的敌人分值。</summary>
    public static class OpeningEncounter
    {
        // 射手权重用于每次可支付的抽取，不代表最终怪物占比。
        private static readonly (int minScore, int maxScore, int minWaves, int maxWaves, int shooterWeight)[] Stages =
        {
            (3, 4, 1, 1, 10),
            (5, 6, 1, 2, 35),
            (7, 8, 2, 3, 65)
        };

        private const int MinWaveScore = 2;
        private const int MaxWaveScore = 5;

        public static int[][] Plan(int difficulty, int clearedNormalRooms)
        {
            if (difficulty != 0 || clearedNormalRooms < 0 || clearedNormalRooms >= Stages.Length)
                return null;

            var stage = Stages[clearedNormalRooms];
            int remaining = Random.Range(stage.minScore, stage.maxScore + 1);
            int min = Mathf.Max(stage.minWaves, (remaining + MaxWaveScore - 1) / MaxWaveScore);
            int max = Mathf.Min(stage.maxWaves, remaining / MinWaveScore);
            var waves = new int[Random.Range(min, max + 1)][];

            for (int i = 0; i < waves.Length; i++)
            {
                // 为后续每波留足最低分，同时确保最后一波能花完剩余预算。
                int later = waves.Length - i - 1;
                int low = Mathf.Max(MinWaveScore, remaining - later * MaxWaveScore);
                int high = Mathf.Min(MaxWaveScore, remaining - later * MinWaveScore);
                int score = Random.Range(low, high + 1);
                remaining -= score;
                waves[i] = Spend(score, stage.shooterWeight);
            }
            return waves;
        }

        private static int[] Spend(int score, int shooterWeight)
        {
            var enemies = new List<int>(score);
            while (score > 0)
            {
                int cost = score >= 2 && shooterWeight > 0 && Random.Range(0, 100) < shooterWeight ? 2 : 1;
                enemies.Add(cost);
                score -= cost;
                if (cost == 2) shooterWeight = 0; // 每波最多一名射手，余分给近战
            }
            return enemies.ToArray();
        }
    }
}
