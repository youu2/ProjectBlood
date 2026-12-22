using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectBlood
{
    public sealed class AchievementCatalog : ScriptableObject
    {
        public enum Metric { GunKills, BladeKills, BloodSpent, Rooms, FlawlessRooms }

        [Serializable]
        public class Goal
        {
            [Tooltip("存档标识，发布后不可更改")] public string id;
            public string title;
            public string description;
            public Metric metric;
            [Min(1)] public int target;
            [Min(1)] public int reward;
        }

        public Goal[] goals;
    }

    [Serializable]
    public sealed class AchievementRecord
    {
        public string id;
        public int best;
        public bool claimed;
    }

    public static class AchievementState
    {
        private static AchievementCatalog catalog;
        private static AchievementRecord[] records;
        public static IReadOnlyList<AchievementCatalog.Goal> Goals { get; private set; } = Array.Empty<AchievementCatalog.Goal>();

        internal static void Initialize(LegacySaveData data)
        {
            catalog = Resources.Load<AchievementCatalog>("AchievementCatalog");
            data.achievements ??= new List<AchievementRecord>();
            Goals = Array.Empty<AchievementCatalog.Goal>();
            records = Array.Empty<AchievementRecord>();
            if (!catalog || catalog.goals == null || catalog.goals.Length == 0)
            {
                Debug.LogError("未找到成就配置，已停用成就");
                return;
            }
            var ids = new HashSet<string>();
            foreach (var item in catalog.goals)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.id) || !ids.Add(item.id) ||
                    item.target < 1 || item.reward < 1 || !Enum.IsDefined(typeof(AchievementCatalog.Metric), item.metric))
                {
                    Debug.LogError($"成就配置无效 {item?.id}，已停用成就");
                    return;
                }
            }
            Goals = catalog.goals;
            records = new AchievementRecord[Goals.Count];
            for (int i = 0; i < Goals.Count; i++)
            {
                var goal = Goals[i];
                var record = data.achievements.Find(item => item != null && item.id == goal.id);
                if (record == null)
                {
                    record = new AchievementRecord { id = goal.id };
                    data.achievements.Add(record);
                }
                records[i] = record;
            }
        }

        public static int Progress(int index) => records[index].best;
        public static bool IsClaimed(int index) => records[index].claimed;
        public static bool CanClaim(int index) => index >= 0 && index < records.Length &&
            !IsClaimed(index) && Progress(index) >= Goals[index].target;

        public static bool TryClaim(int index)
        {
            if (!CanClaim(index)) return false;
            int reward = Goals[index].reward;
            var points = LegacyUpgradeState.LegacyPoint;
            if (points.Value > int.MaxValue - reward) return false;
            // 点数的同步订阅会将领取标记与新余额一起写入同一个 JSON。
            records[index].claimed = true;
            points.Value += reward;
            return true;
        }

        // 只在清房、读档或离局时取单局最佳值，重复读取同一检查点不叠加。
        public static void Observe(CombatReport report)
        {
            int kills = 0, rooms = 0, flawless = 0;
            foreach (var gun in report.guns) kills += gun.kills;
            foreach (var room in report.rooms)
            {
                if (!room.cleared) continue;
                rooms++;
                if (room.damageTaken <= 0) flawless++;
            }
            bool changed = false;
            for (int i = 0; i < records.Length; i++)
            {
                var goal = Goals[i];
                int value = goal.metric switch
                {
                    AchievementCatalog.Metric.GunKills => kills,
                    AchievementCatalog.Metric.BladeKills => report.executions,
                    AchievementCatalog.Metric.BloodSpent => report.spent,
                    AchievementCatalog.Metric.Rooms => rooms,
                    AchievementCatalog.Metric.FlawlessRooms => flawless,
                    _ => 0
                };
                var entry = records[i];
                if (entry.claimed || entry.best >= goal.target || value <= entry.best) continue;
                entry.best = Mathf.Min(value, goal.target);
                changed = true;
            }
            if (changed) LegacyUpgradeState.SaveProgress();
        }
    }
}
