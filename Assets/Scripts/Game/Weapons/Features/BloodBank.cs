using QFramework;
using UnityEngine;

namespace ProjectBlood
{
    public class BloodBank
    {
        private static BloodBank instance;
        public static BloodBank Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new BloodBank();
                }
                return instance;
            }
        }

        public const int BaseCapacity = 100;
        public const int OpeningReserve = 6; // 首匣已强化，另可支付两次 DE 换弹。

        public void StartRun(int capacityBonus)
        {
            MaxBloodAmount = Mathf.Max(1, BaseCapacity + capacityBonus);
            CurrentBloodAmount = Mathf.Min(OpeningReserve, MaxBloodAmount);
        }

        public int MaxBloodAmount = BaseCapacity;
        public int CurrentBloodAmount = 100;
        public void AddBlood(int amount)
        {
            int before = CurrentBloodAmount;
            CurrentBloodAmount += amount;
            CurrentBloodAmount = Mathf.Clamp(CurrentBloodAmount, 0, MaxBloodAmount);
            if (this == instance && CombatReport.Active is CombatReport report)
            {
                report.received += CurrentBloodAmount - before;
                report.overflow += amount - (CurrentBloodAmount - before);
            }
        }
        public void RemoveBlood(int amount)
        {
            CurrentBloodAmount -= amount;
            CurrentBloodAmount = Mathf.Clamp(CurrentBloodAmount, 0, MaxBloodAmount);
        }
    }
}