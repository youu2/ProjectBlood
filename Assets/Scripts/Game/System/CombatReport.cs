using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ProjectBlood
{
    // 只记录实际发生的战斗事件。随检查点恢复，放弃未完成房间时统计也一起回退。
    [Serializable]
    public sealed class CombatReport
    {
        [Serializable]
        public sealed class Gun
        {
            public string name;
            public int shots, enhanced, kills;
            public float damage;
        }

        [Serializable]
        public sealed class Encounter
        {
            public int floor, x, y;
            public float seconds, damageTaken;
            public bool cleared;
        }

        public static CombatReport Current { get; private set; } = new CombatReport();
        public static CombatReport Active => MapController.instance && Current.result == null ? Current : null;

        public int openingBlood, balance, received, overflow, spent, specialSpent;
        public int reloads, dryReloads, switches, casts, executions;
        public float damageTaken, healingGenerated, healingReceived, emptySeconds, combatSeconds;
        public string result, lastHit;
        public List<Gun> guns = new List<Gun>();
        public List<Encounter> rooms = new List<Encounter>();
        [NonSerialized] private Encounter battle;

        public static void Begin(CombatReport saved = null)
        {
            Current = saved ?? new CombatReport { openingBlood = BloodBank.Instance.CurrentBloodAmount };
            Current.result = null;
            Current.battle = null;
            Current.guns ??= new List<Gun>();
            Current.rooms ??= new List<Encounter>();
            if (saved != null) AchievementState.Observe(Current);
        }

        private static readonly string[] WeaponNames = Enum.GetNames(typeof(WeaponType));

        public Gun For(WeaponType type)
        {
            string id = WeaponNames[(int)type];
            foreach (var item in guns)
                if (item.name == id) return item;
            var gun = new Gun { name = id };
            guns.Add(gun);
            return gun;
        }

        public void Shot(WeaponBase weapon)
        {
            var gun = For(weapon.WeaponType);
            gun.shots++;
            if (weapon.IsBulletEnhanced) gun.enhanced++;
        }

        public void Hit(WeaponType type, float damage, bool killed)
        {
            var gun = For(type);
            gun.damage += Mathf.Max(0, damage);
            if (killed) gun.kills++;
        }

        public void Hurt(float loss, string source)
        {
            lastHit = source;
            damageTaken += loss;
            if (battle != null) battle.damageTaken += loss;
        }

        public void Enter(Room room)
        {
            if (battle != null) return;
            var cfg = room.roomGenerateConfig;
            battle = new Encounter { floor = Global.currentDifficulty + 1, x = cfg.roomPosX, y = cfg.roomPosY };
            rooms.Add(battle);
        }

        public void Tick(float dt)
        {
            if (battle == null) return;
            battle.seconds += dt;
            combatSeconds += dt;
            if (BloodBank.Instance.CurrentBloodAmount == 0) emptySeconds += dt;
        }

        public void ClearRoom()
        {
            if (battle == null) return;
            battle.cleared = true;
            AchievementState.Observe(this);
            battle = null;
        }

        public void Reload(int cost, bool enhanced, bool special = false)
        {
            if (special) specialSpent += enhanced ? cost : 0;
            else
            {
                reloads++;
                if (!enhanced) dryReloads++;
            }
            if (enhanced) spent += cost;
        }

        // 仅在结束或主动退回菜单时覆盖本机最近一局，不向外发送数据。
        public void Finish(string reason)
        {
            if (result != null) return;
            result = reason;
            AchievementState.Observe(this);
            balance = BloodBank.Instance.CurrentBloodAmount;
            try
            {
                string file = Path.Combine(RunSaveManager.SaveDirectory, "last-combat.json");
                File.WriteAllText(file, JsonUtility.ToJson(this, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[战报] 无法写入本地战报：{e.Message}");
            }
        }
    }
}
