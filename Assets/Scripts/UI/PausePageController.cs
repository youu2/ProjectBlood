using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectBlood
{
    /// <summary>
    /// 暂停页(PausePage)专用逻辑：
    /// 1. Esc 键切换暂停/继续，继续按钮(BtnContinue)恢复游戏；
    /// 2. 打开暂停页时刷新一次：玩家信息、武器信息、血印信息、技能槽位、通关耗时；
    /// 3. 鼠标悬停血印/技能图标时在详情文本框显示名称与描述（见 PauseSigilSlot / PauseSkillSlot）。
    /// 页面物体始终保持激活（脚本需要 Update 响应 Esc），可见性通过 CanvasGroup 控制。
    /// </summary>
    public class PausePageController : MonoBehaviour
    {
        // 武器行：武器图标物体 + 行信息文本 + 武器类型
        [System.Serializable]
        public class WeaponRow
        {
            public GameObject rowObject;              // 武器行物体，未拥有该武器时隐藏
            public TextMeshProUGUI dmgText;          // 行文本：最终伤害(增伤%)[ 攻速(攻速%)]
            public TextMeshProUGUI ammoText;         // 行文本：当前弹药/弹夹容量
            public WeaponType weaponType;             // 本行对应的武器类型
        }

        [Header("玩家信息文本")]
        [SerializeField] private TextMeshProUGUI timerText;               // 通关耗时
        [SerializeField] private TextMeshProUGUI levelText;               // 等级（当前经验/升级所需经验）
        [SerializeField] private TextMeshProUGUI hpText;                  // 生命值：当前/上限
        [SerializeField] private TextMeshProUGUI speedText;               // 移动速度
        [SerializeField] private TextMeshProUGUI bloodBankText;           // 血库容量：当前/上限
        [SerializeField] private TextMeshProUGUI skillCDText;             // 各技能标准CD
        [SerializeField] private TextMeshProUGUI globalDamageRateText;    // 全局增伤百分比

        [Header("武器")]
        [SerializeField] private Button continueButton;  // 继续游戏按钮
        [SerializeField] private Button quitButton;      // 退出游戏按钮
        [SerializeField] private WeaponRow[] weaponRows; // 全部武器行（未拥有的自动隐藏）

        [Header("音频设置")]
        [SerializeField] private Button audioSettingButton;           // 右上角打开音频设置页的按钮
        [SerializeField] private AudioSettingPageController audioSettingPage; // 覆盖在暂停页上的音频设置页

        [Header("血印")]
        [SerializeField] private GameObject[] sigilSlots;        // 血印槽位（共 10 个）
        [SerializeField] private TextMeshProUGUI sigilDetailText; // 血印详情文本（悬停时显示）

        [Header("技能")]
        [SerializeField] private GameObject[] skillSlots;         // 技能槽位（共 5 个，无技能的隐藏）
        [SerializeField] private TextMeshProUGUI skillDetailText; // 技能详情文本（悬停时显示）

        private CanvasGroup canvasGroup;
        [SerializeField] private CombatSheet sheet;
        private bool openedFromPlay;
        [SerializeField] private Button guideButton;
        [SerializeField] private ControlGuide guide;

        public void ToggleReport()
        {
            if (guide.Visible || !sheet || HiddenBladeSettings.IsExecuting || (audioSettingPage && audioSettingPage.IsOpen)) return;
            if (sheet.Visible)
            {
                sheet.Hide();
                if (openedFromPlay) Resume();
                return;
            }
            openedFromPlay = !isPaused;
            if (!isPaused) TryPause();
            if (!isPaused) return;
            sheet.Show();
        }
        private bool isPaused;   // 当前是否处于本暂停页打开的状态

        private void Awake()
        {
            // CanvasGroup 未在预制体中预置时运行时补一个，用于整体隐藏页面但保持物体激活
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
            HidePage();

            guideButton.onClick.AddListener(guide.Open);
            continueButton.onClick.AddListener(Resume);
            quitButton.onClick.AddListener(QuitToMainMenu);
            audioSettingButton.onClick.AddListener(OpenAudioSettingPage);
            sigilDetailText.gameObject.SetActive(false);
            if (skillDetailText != null) skillDetailText.gameObject.SetActive(false);
        }

        // 退出到主菜单：不触发存档，立即返回（进度只由房间检查点负责保存）
        private void QuitToMainMenu()
        {
            isPaused = false;
            Time.timeScale = 1f;
            Global.IsGamePaused = false;
            HidePage();
            CombatReport.Active?.Finish("返回菜单");
            GameUI.ShowLoadingPage("GameStart");
        }

        private void Update()
        {
            // 袖剑处决慢动作期间屏蔽 Esc：处决仅约 0.5 真实秒，
            // 暂停恢复会把 timeScale 硬编码回 1，会破坏处决节奏
            if (ProjectBlood.HiddenBladeSettings.IsExecuting) return;

            if (guide.Visible)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) guide.Close();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                ToggleReport();
                return;
            }
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            // 音频设置页打开时，ESC 只关闭它（露出下面的暂停页），不恢复游戏
            if (audioSettingPage != null && audioSettingPage.IsOpen)
            {
                audioSettingPage.Close();
                return;
            }

            if (isPaused)
            {
                Resume();
            }
            else
            {
                TryPause();
            }
        }

        // 仅当玩家存活、且游戏未被其他系统（加载场景/升级选择/结算面板）占用时允许暂停
        private bool CanPause()
        {
            return !Global.IsGamePaused && Player.player1 != null;
        }

        // 进入暂停：冻结时间与玩家操作，刷新页面信息并显示
        private void TryPause()
        {
            if (!CanPause()) return;

            isPaused = true;
            Time.timeScale = 0f;
            Global.IsGamePaused = true;

            RefreshAll();
            ShowPage();
        }

        // 恢复游戏：还原时间流逝与玩家操作并隐藏页面
        private void Resume()
        {
            if (!isPaused) return;

            isPaused = false;
            Time.timeScale = 1f;
            Global.IsGamePaused = false;

            audioSettingPage?.Close();
            sigilDetailText.gameObject.SetActive(false);
            if (skillDetailText != null) skillDetailText.gameObject.SetActive(false);
            HidePage();
        }

        // 打开音频设置页：仅暂停状态下可用，页面激活后覆盖在暂停页之上
        private void OpenAudioSettingPage()
        {
            if (!isPaused) return;
            audioSettingPage?.Open();
        }

        // ============================== 信息刷新 ==============================

        private void RefreshAll()
        {
            RefreshPlayerInfo();
            RefreshWeaponRows();
            RefreshSigils();
            RefreshSkills();
        }

        // 玩家相关信息（数据源：Global 静态状态 / Player 实例 / BloodBank 单例）
        private void RefreshPlayerInfo()
        {
            timerText.text = "行动时长：" + FormatDuration(Global.RunElapsedSeconds);

            levelText.text = $"等级：{Global.Level.Value}（{Global.Exp.Value}/{Global.MAX_EXP.Value}）";

            hpText.text = $"生命 {Global.RealHP:0.##}/{Global.MaxRealHP:0.##}  血甲 {Global.BloodArmor:0.##}/{Global.MaxArmor:0.##}";

            speedText.text = $"移动速度：{Player.player1.moveSpeed:0.0}";

            bloodBankText.text = $"血库容量：{BloodBank.Instance.CurrentBloodAmount}/{BloodBank.Instance.MaxBloodAmount}";

            globalDamageRateText.text =
                $"全局增伤：{Mathf.RoundToInt((PlayerUpgradeState.GlobalDamageRatio - 1f) * 100f)}%";

            RefreshSkillCD();
        }

        // 技能CD减免：局外养成的全局减免（跨局保留）+ 局内升级系统的全技能共享减免（SkillCDUpgrade，单局有效）。
        // 两类减免对充能间隔相加生效（见 PlayerUpgradeState.GetAdjustedSkillChargeInterval），此处按同一口径显示合计百分比。
        private void RefreshSkillCD()
        {
            float inGameReduction = UpgradeManager.Instance != null
                ? UpgradeManager.Instance.GetSharedSkillCooldownReduction()
                : 0f;
            float totalReduction = PlayerUpgradeState.GlobalSkillCooldownReduction + inGameReduction;
            int percent = Mathf.RoundToInt(totalReduction * 100f);
            skillCDText.text = $"技能CD：- {percent}%";
        }

        // 技能槽位：打开暂停页时查询玩家当前所有技能，图标填入槽位（对标血印板块：图标 Image 在槽位根物体上），
        // 超出槽位数量的技能不展示，无技能的槽位隐藏
        private void RefreshSkills()
        {
            if (skillSlots == null || skillSlots.Length == 0 || Player.player1 == null) return;

            var skillManager = Player.player1.SelfSkillManager;
            var skills = skillManager.GetAllSkills();
            for (int i = 0; i < skillSlots.Length; i++)
            {
                var slot = skillSlots[i];
                if (slot == null) continue;

                if (i >= skills.Count)
                {
                    slot.SetActive(false);
                    continue;
                }

                var skill = skills[i];
                slot.SetActive(true);

                var image = slot.GetComponent<Image>();
                if (image != null)
                {
                    image.sprite = skill.Data.icon;
                    image.enabled = skill.Data.icon != null; // 无图标时隐藏 Image，避免显示白块
                    image.raycastTarget = true;              // 保证悬停射线能命中槽位
                }

                // 悬停交互组件只挂载一次（与血印的 PauseSigilSlot 同一模式）
                var hover = slot.GetComponent<PauseSkillSlot>();
                if (hover == null) hover = slot.AddComponent<PauseSkillSlot>();
                hover.Initialize(skill.Data, skill.EffectiveChargeInterval,
                    skillManager.GetKeyHint(skill.Data.skillName), skillDetailText);
            }
        }

        // 武器行：已拥有的武器显示"最终伤害(增伤%)[ 攻速(攻速%)]   当前弹药/弹夹容量"，未拥有的隐藏。
        // 增伤与攻速均可作用于任意武器(配置层面无武器类别限制)，故统一按实际生效数值展示,
        // 对应比例为 0 时省略该后缀。最终伤害与战斗结算口径一致(基础 × GetFinalDamageRatio)。
        private void RefreshWeaponRows()
        {
            if (weaponRows == null || Player.player1 == null) return;

            foreach (var row in weaponRows)
            {
                // 引用缺失（预制体未绑上等）时跳过该行，避免空引用中断整页刷新
                if (row == null || row.rowObject == null || row.dmgText == null || row.ammoText == null)
                {
                    Debug.LogWarning("[PausePage] 存在未绑定的武器行引用，已跳过。请检查预制体 weaponRows 配置。");
                    continue;
                }

                bool owned = PlayerUpgradeState.IsWeaponOwned(row.weaponType);
                row.rowObject.SetActive(owned);
                if (!owned) continue;

                var weapon = Player.player1.GetWeapon(row.weaponType);
                if (weapon == null)
                {
                    Debug.LogWarning($"[PausePage] 玩家未持有武器 {row.weaponType} 的实例，跳过该行。");
                    row.rowObject.SetActive(false);
                    continue;
                }

                var clip = weapon.GetGunClip();

                // 基础攻击力：子弹系武器读子弹预制体上的 PlayerBullet.damage；
                // 直伤武器（Laser/ShotGun/AWP，无飞行子弹）读 IDirectDamageWeapon.BaseDamage
                float baseDamage = 0f;
                if (weapon.BulletPrefab != null && weapon.BulletPrefab.TryGetComponent<PlayerBullet>(out var bullet))
                {
                    baseDamage = bullet.damage;
                }
                else if (weapon is IDirectDamageWeapon directDamageWeapon)
                {
                    baseDamage = directDamageWeapon.BaseDamage;
                }
                // 最终伤害与战斗结算口径一致(含武器独立增伤/全局增伤/血印乘区)
                float ratio = PlayerUpgradeState.GetFinalDamageRatio(row.weaponType);
                string damageLine = "";

                int bonusPercent = Mathf.RoundToInt((ratio - 1f) * 100f);

                damageLine += bonusPercent + "%";

                // 攻速加成为 0 时省略后缀;非0(含代价型负值)时展示
                int speedPercent = Mathf.RoundToInt(
                    PlayerUpgradeState.GetWeaponAttackSpeedBonus(row.weaponType) * 100f);

                damageLine += "+" + speedPercent + "%";

                // 刚获得枪时 clip 可能为 null，弹药部分显示为 "-"
                string ammoText = clip != null
                    ? $"{clip.currentAmmo}/{clip.maxAmmo}"
                    : "-/-";

                row.dmgText.text = damageLine;
                row.ammoText.text = ammoText;
            }
        }

        // 血印槽位：按"稀有度→名字"排序后依次填入，多余槽位隐藏
        private void RefreshSigils()
        {
            var unlocked = new List<BloodSigilSO>(BloodSigilState.UnlockedSigils);
            unlocked.Sort((a, b) =>
            {
                int byRarity = a.rarity.CompareTo(b.rarity);
                return byRarity != 0 ? byRarity : string.CompareOrdinal(a.sigilName, b.sigilName);
            });

            for (int i = 0; i < sigilSlots.Length; i++)
            {
                var slot = sigilSlots[i];

                if (i >= unlocked.Count)
                {
                    slot.SetActive(false);
                    continue;
                }

                var sigil = unlocked[i];
                slot.SetActive(true);

                var image = slot.GetComponent<Image>();
                image.sprite = sigil.icon;
                image.enabled = sigil.icon != null; // 无图标时隐藏 Image，避免显示白块

                // 悬停交互组件只挂载一次
                var hover = slot.GetComponent<PauseSigilSlot>();
                if (hover == null) hover = slot.AddComponent<PauseSigilSlot>();
                hover.Initialize(sigil, sigilDetailText);
            }
        }

        // 秒数格式化为 "分:秒"
        private static string FormatDuration(float seconds)
        {
            int totalSeconds = Mathf.FloorToInt(seconds);
            int minutes = totalSeconds / 60;
            int remainSeconds = totalSeconds % 60;
            return $"{minutes:00}:{remainSeconds:00}";
        }

        // ============================== 页面显隐 ==============================

        private void ShowPage()
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        private void HidePage()
        {
            sheet?.Hide();
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }
}