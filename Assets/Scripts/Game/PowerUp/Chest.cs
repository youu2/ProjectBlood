using System.Collections.Generic;
using QFramework;
using UnityEngine;

namespace ProjectBlood
{
    public partial class Chest : InteractableBase
    {
        [SerializeField] private List<InteractableBase> weaponUnlockList;

        // 扫描掉落池：返回第一个玩家未持有的武器掉落物，全已持有或池空返回 null
        private InteractableBase FindNextUnownedWeapon()
        {
            foreach (var item in weaponUnlockList)
            {
                if (item == null) continue;
                var unlock = item.GetComponent<WeaponUnlockBase>();
                if (unlock == null) continue;
                if (!WeaponDataSystem.HasWeapon(unlock.Config.weaponName)) return item;
            }
            return null;
        }

        TraxusCaseView cargo;

        internal static string ChapterArtPath => MapController.IsTraxusChapter ? "Traxus02/" :
            Global.currentDifficulty >= 6 && Global.currentDifficulty < 9 ? "Arachne03/" : null;
        internal static bool ChapterCaseArt => ChapterArtPath != null;

        void Start()
        {
            if (!ChapterCaseArt) return;
            cargo = Instantiate(Resources.Load<TraxusCaseView>(ChapterArtPath + "CargoCase"), transform, false);
            SelfSpriteRenderer.enabled = false;
            if (isCollected) cargo.ShowEmpty();
        }

        internal void RestoreOpened()
        {
            isCollected = true;
            Tips.Hide();
            if (cargo) cargo.ShowEmpty();
        }

        protected override void DoInteract()
        {
            AudioKitManager.Instance.PlayOneShot("RareLootSFX", volume: 1.0f);
            isCollected = true;
            Tips.Hide();
            if (cargo) cargo.Open();
            else
            {
                SelfSpriteRenderer.enabled = false;
                ChestOpenSprite.Show();
            }

            var weaponToGenerate = FindNextUnownedWeapon();
            // 章节箱等盖板让开、强光开始衰减后出货。原版箱子沿用 45 帧。
            if (cargo) ActionKit.Delay(cargo.RevealDelay, DropReward).Start(this);
            else ActionKit.DelayFrame(45, DropReward).Start(this);

            void DropReward()
            {
                var spawnPos = transform.position + Vector3.up * (cargo ? cargo.RewardHeight : 1.3f);
                if (weaponToGenerate != null)
                {
                    weaponToGenerate.Instantiate().Position(spawnPos).Show();
                    return;
                }

                var sigil = BloodSigilManager.Instance != null
                    ? BloodSigilManager.Instance.GetRandomSigil()
                    : null;
                if (sigil != null && DropManager.Instance.BloodSigilDrop != null)
                {
                    var drop = DropManager.Instance.BloodSigilDrop.Instantiate().Position(spawnPos);
                    drop.Initialize(sigil);
                    drop.Show();
                }
                else DropManager.Instance.DirtyBlood.Instantiate().Position(spawnPos).Show();
            }
        }

        // private readonly List<DropItem> weaponUnlockList = new()
        // {
        //     DropManager.Instance.MP5Unlock,
        // };
    }
}
