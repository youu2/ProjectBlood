using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectBlood
{
    public class Global : Architecture<Global>
    {
        // 局外养成运行时属性：由 LegacyUpgradeState.ApplyEffect 按养成等级写入，勿在此直接持久化
        public static BindableProperty<float> INIT_MAX_HP = new BindableProperty<float>(30.0f);
        public static BindableProperty<float> INGAME_MAX_HP = new BindableProperty<float>(INIT_MAX_HP.Value);
        public static BindableProperty<float> currentHP = new BindableProperty<float>(INGAME_MAX_HP.Value);
        public static BindableProperty<int> Exp = new BindableProperty<int>(0);
        public static BindableProperty<int> Coin = new BindableProperty<int>(0);
        public static BindableProperty<int> Level = new BindableProperty<int>(1);
        // 累计可选择升级次数：每次升级 +1，每选择一次强化 -1。大于 0 时显示升级提示图标，可按 Alt 打开升级面板
        public static BindableProperty<int> PendingUpgradeCount = new BindableProperty<int>(0);

        public static BindableProperty<float> RemainingTime = new BindableProperty<float>(180);
        public static BindableProperty<int> currentNum = new BindableProperty<int>(0);    // current number of active enemies
        public static BindableProperty<int> cumulativeNum = new BindableProperty<int>(0);   // cumulative number of generated enemies so far
        public static BindableProperty<int> CurrentWaves = new BindableProperty<int>(1);
        //[SerializeField] private int maxWavesNum = 3;   // The total number of enemy waves generated
        public static BindableProperty<int> maxWavesNum = new BindableProperty<int>(5);  // The total number of enemy waves generated
        public static BindableProperty<int> MAX_EXP = new BindableProperty<int>(5);
        public static BindableProperty<float> CoinDropRate = new BindableProperty<float>(0.30f); // 30% chance to drop coins（由 LegacyUpgradeState.ApplyEffect 写入）
        public static Room currentRoom;
        public static BindableProperty<bool> FireEnabled = new BindableProperty<bool>(true);
        public static int currentDifficulty;    // 0 - 9 共10个难度等级
        public static List<LevelsConfig> LevelConfigs = new List<LevelsConfig>();
        // 暂停状态：字段改属性包装，赋值处派发变更事件。
        // 字段→属性对全部读写调用点（Global.IsGamePaused = x / if (Global.IsGamePaused)）语法兼容，零改动
        private static bool _isGamePaused = false;

        // 暂停状态变更事件（true=进入暂停，false=恢复），供 CursorManager 等纯表现层订阅
        public static event System.Action<bool> OnGamePausedChanged;

        public static bool IsGamePaused
        {
            get => _isGamePaused;
            set
            {
                if (_isGamePaused == value) return;
                _isGamePaused = value;
                OnGamePausedChanged?.Invoke(value);
            }
        }
        public static float WeaponAdditionalCameraSize = 0.5f;

        // ===== Boss 战相关状态（供 UI 血条 / 阶段演出订阅）=====
        // 当前是否有 Boss 在场（Boss 生成时置 true，死亡时置 false）
        public static BindableProperty<bool> BossActive = new BindableProperty<bool>(false);
        // Boss 最大生命值
        public static BindableProperty<float> BossMaxHp = new BindableProperty<float>(0f);
        // Boss 当前生命值
        public static BindableProperty<float> BossCurrentHp = new BindableProperty<float>(0f);
        // Boss 是否进入二阶段（供 UI 变色 / 演出订阅）
        public static BindableProperty<bool> BossPhaseTwo = new BindableProperty<bool>(false);

        // 通关耗时（秒）：仅游戏未暂停时累加，重开新局时在 ResetLevel 清零
        public static float RunElapsedSeconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Initialize()
        {
            // Initialize AudioKit, ResKit, UIKit
            // Set AudioKit to ignore same sound played in the same frame
            AudioKit.PlaySoundMode = AudioKit.PlaySoundModes.IgnoreSameSoundInGlobalFrames;
            ResKit.Init();
            // 注意：AudioKitManager 的音量初始化不能放在这里。
            // AudioKit.Settings 的 SoundVolume/MusicVolume 只有在 AudioKit 自己的
            // [RuntimeInitializeOnLoadMethod(BeforeSceneLoad)] AutoInit 执行后才非 null；
            // 同为 BeforeSceneLoad 的本方法与它跨程序集（AudioKit.asmdef vs Assembly-CSharp），
            // 调用顺序无保证。若本方法先跑，AudioKit.Settings.SoundVolume 会抛 NullReferenceException，
            // 异常会中断本方法剩余部分（相机重绑注册/UI 分辨率/各 State 初始化），导致 UI 全部消失。
            // 因此改由下方 AfterSceneLoad 引导完成，那时所有 BeforeSceneLoad 必然已结束。
            UIKit.Root.SetResolution(1920, 1080, 1.0f);
            // 相机为各场景内自带对象（非 DDOL、非预制体），场景切换时由 sceneLoaded 统一重绑
            // UIRoot / GameUI 的 Canvas 渲染相机，避免引用失效
            SceneManager.sceneLoaded += RebindCameraOnSceneLoad;
            // 初始化强化系统（订阅武器开火事件，用于单武器持续输出叠加被动）
            PlayerUpgradeState.Initialize();
            // 初始化血印系统（订阅武器开火事件等游戏事件）
            BloodSigilState.Initialize();
            // 初始化局外养成系统（加载配置与存档，并按等级写入养成属性）
            LegacyUpgradeState.Initialize();

            currentDifficulty = 0;

            LevelConfigs.Clear();
            LevelConfigs.Add(Level1_1.Config);
            LevelConfigs.Add(Level1_2.Config);
            LevelConfigs.Add(Level1_3.Config);
            LevelConfigs.Add(Level2_1.Config);
            LevelConfigs.Add(Level2_2.Config);
            LevelConfigs.Add(Level2_3.Config);
            LevelConfigs.Add(Level3_1.Config);
            LevelConfigs.Add(Level3_2.Config);
            LevelConfigs.Add(Level3_3.Config);
        }

        // 音频存档音量初始化：必须晚于 AudioKit 自身的 BeforeSceneLoad AutoInit，
        // 否则 AudioKit.Settings.SoundVolume/MusicVolume 尚未构造，访问会抛空引用。
        // AfterSceneLoad 时首个场景已加载（场景对象 Awake 已结束），但尚未开始游戏交互，
        // 仍然早于任何 UI 面板（如主菜单 UIGameStartPanel 中启动 FMOD BGM）播放声音。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitAudioSettings()
        {
            // 打包后 ResKit 依赖预构建的 AssetBundle，而 UI 面板未打进任何 bundle。
            // 这里覆盖 UIKit 的默认 ResKit 加载器，统一从 Resources 读取面板 prefab，
            // 保证编辑器与播放器的 UI 初始化路径一致。必须在任何 Start 打开面板之前执行。
            UIKit.Config.PanelLoaderPool = new ResourcesPanelLoaderPool();
            AudioKitManager.Instance.Init();
        }

        // 场景加载后将 UIRoot / GameUI 的 Canvas 渲染相机绑定到当前场景的主相机。
        // 相机为场景内对象，场景切换时旧相机销毁、新相机创建，DDOL 的 Canvas 引用需重绑。
        private static void RebindCameraOnSceneLoad(Scene scene, LoadSceneMode mode)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError($"场景 {scene.name} 缺少 MainCamera，Canvas 渲染相机绑定失败");
                return;
            }
            // UIRoot (QFramework 运行时创建，DDOL)
            var uiRoot = UIKit.Root;
            uiRoot.UICamera = cam;
            uiRoot.Canvas.renderMode = RenderMode.ScreenSpaceCamera;
            uiRoot.Canvas.worldCamera = cam;
            // GameUI (场景内创建后 DDOL，Awake 首次绑定后由这里维持后续场景的引用)
            if (GameUI.GUIInstance != null)
            {
                var canvas = GameUI.GUIInstance.GetComponent<Canvas>();
                if (canvas != null)
                {
                    canvas.worldCamera = cam;
                }
            }
        }

        // level up after getting 5 exp, then increase the required exp by 10%
        public static void AddExp(int amount)
        {
            Exp.Value += amount;

            if (Exp.Value >= MAX_EXP.Value)
            {
                AudioKitManager.Instance.PlayOneShot("LevelUp", volume: 0.5f);
                Level.Value++;
                Exp.Value -= MAX_EXP.Value;
                MAX_EXP.Value = 5 + (Level.Value - 1) / 3;
                // 累计一次可选择升级次数，不再自动打开升级面板（由玩家按 Alt 主动打开）
                PendingUpgradeCount.Value++;
            }
        }

        // add coins
        public static void AddCoin(int amount)
        {
            Coin.Value += amount;
        }

        public static void SpendCoin(int amount)
        {
            Coin.Value -= amount;
        }

        // restart game
        public static void ResetLevel()
        {
            PlayerUpgradeState.Reset();
            BloodSigilState.Reset();
            ResetHealth(INIT_MAX_HP.Value);
            Level.Value = 1;
            Exp.Value = 0;
            PendingUpgradeCount.Value = 0;
            Time.timeScale = 1;
            RemainingTime.Value = 180;
            CurrentWaves.Value = 1;
            cumulativeNum.Value = 0;
            currentNum.Value = 0;
            MAX_EXP.Value = 5;
            Coin.Value = 0;
            currentDifficulty = RunSaveManager.ArachneRun ? 6 : RunSaveManager.TraxusRun ? 3 : 0;
            RunElapsedSeconds = 0f;
            BloodBank.Instance.StartRun(PlayerUpgradeState.GlobalBloodBankCapacityBonus);
            CombatReport.Begin();
            // 重置 Boss 战状态，避免上一关的 Boss 血条残留到下一关
            ResetBossState();
            WeaponDataSystem.weaponDataList.Clear();
            WeaponDataSystem.weaponDataList.Add(WeaponConfig.DE.NewWeapon()); // 默认武器只有DE
            PlayerUpgradeState.ApplyGlobalWeaponUnlocks(); // 局外养成额外解锁武器（按宝箱掉落顺序）
            if (Player.player1 != null)
            {
                Player.player1.UpdateSpecialReloadCost();   // 更新玩家的特殊装弹成本
            }
        }

        // 仅重置 Boss 战状态：BossActive=false 会驱动 BossHealthBar 节点自行隐藏。
        // 玩家死亡 / 暂停后直接返回主菜单时，Boss 仍存活、不会走死亡逻辑把 BossActive 置 false，
        // 而 GameUI 画布是 DontDestroyOnLoad，血条会跨场景残留在主菜单；
        // 这类退出路径在加载主菜单前必须调用本方法。
        public static void ResetBossState()
        {
            BossActive.Value = false;
            BossMaxHp.Value = 0f;
            BossCurrentHp.Value = 0f;
            BossPhaseTwo.Value = false;
        }

        public static void ResetWave()
        {
            Time.timeScale = 1;
            // RemainingTime.Value = 180;
            cumulativeNum.Value = 0;
        }

        // ============================== 存档导入导出（玩家状态部分） ==============================
        // 地图/房间部分由 MapController 自行填充，本方法只负责 Global 持有的数值

        public static void ExportTo(RunSaveData data)
        {
            data.difficultyIndex = currentDifficulty;
            data.currentHP = currentHP.Value;
            data.hasHealthPools = true;
            data.realHP = RealHP;
            data.bloodArmor = BloodArmor;
            data.maxHP = INGAME_MAX_HP.Value;
            data.coin = Coin.Value;
            data.level = Level.Value;
            data.exp = Exp.Value;
            data.maxExp = MAX_EXP.Value;
            data.pendingUpgradeCount = PendingUpgradeCount.Value;
            data.runElapsedSeconds = RunElapsedSeconds;
            data.remainingTime = RemainingTime.Value;
        }

        // 从存档恢复数值。不涉及地图重建，仅赋值 BindableProperty（UI 自动同步）
        public static void ImportFrom(RunSaveData data)
        {
            currentDifficulty = data.difficultyIndex;
            RestoreHealth(data);
            Coin.Value = data.coin;
            Level.Value = data.level;
            Exp.Value = data.exp;
            MAX_EXP.Value = data.maxExp;
            PendingUpgradeCount.Value = data.pendingUpgradeCount;
            RunElapsedSeconds = data.runElapsedSeconds;
            RemainingTime.Value = data.remainingTime;
        }

        // Generate drops when enemy dies
        public static void GenerateExp(GameObject enemy)
        {
            GenerateExp(enemy, null);
        }

        private static void GenerateExp(GameObject enemy, AGShooterPresentation agPresentation)
        {
            var drop = DropManager.Instance.Exp.Instantiate();
            drop.Position(enemy.Position()).Show();
            agPresentation?.ApplyDropAppearance(drop);
        }

        public static void GenerateCoin(GameObject enemy)
        {
            GenerateCoin(enemy, null);
        }

        private static void GenerateCoin(GameObject enemy, AGShooterPresentation agPresentation)
        {
            var drop = DropManager.Instance.Coin.Instantiate();
            drop.Position(enemy.Position() + new Vector3(0.5f, 0.5f, 0)).Show(); // slight offset for better visibility
            agPresentation?.ApplyDropAppearance(drop);
        }

        public static void GenerateDirtyBlood(GameObject enemy)
        {
            DropManager.Instance.DirtyBlood.Instantiate()
                .Position(enemy.Position() + new Vector3(-0.5f, -0.5f, 0))  // slight offset for better visibility
                .Show();
        }

        // 武器吸血击杀时，从敌人死亡位置生成多个 PB 道具
        // 总治疗量 = 敌人总生命值 × 武器吸血百分比
        // 数量 = 1 + floor(总治疗量 / 5)
        // 单个 PB 治疗量 = 总治疗量 / 数量（保证 PB 治疗总和等于原吸血治疗量）
        public static void GeneratePureBlood(GameObject enemy, float totalLifestealAmount)
        {
            if (enemy == null) return;
            if (totalLifestealAmount <= 0f) return;

            int count = 1 + Mathf.FloorToInt(totalLifestealAmount / 5f);
            if (count <= 0) return;
            float healPerPB = totalLifestealAmount / count;

            GeneratePureBlood(enemy.Position(), count, healPerPB, enemy.GetComponentInParent<AGShooterPresentation>());
        }

        // 在指定位置生成指定数量的 PB 道具（Boss 转阶段等自定义场景复用，
        // 与武器吸血击杀走完全相同的生成路径，飞射/追踪/吸收表现一致）
        public static void GeneratePureBlood(Vector3 origin, int count, float healPerPB = 1f)
            => GeneratePureBlood(origin, count, healPerPB, null);

        private static void GeneratePureBlood(Vector3 origin, int count, float healPerPB, AGShooterPresentation source)
        {
            if (DropManager.Instance == null || DropManager.Instance.PureBlood == null) return;
            if (count <= 0) return;

            for (int i = 0; i < count; i++)
            {
                var pb = DropManager.Instance.PureBlood.Instantiate()
                    .Position(origin);

                pb.Initialize(healPerPB);
                if (CombatReport.Active is CombatReport report) report.healingGenerated += healPerPB;

                pb.Show();
                source?.ApplyDropAppearance(pb);
            }
        }

        public static void GenerateShield(GameObject enemy)
        {
            GenerateShield(enemy, null);
        }

        private static void GenerateShield(GameObject enemy, AGShooterPresentation agPresentation)
        {
            var drop = DropManager.Instance.Shield.Instantiate();
            drop.Position(enemy.Position() + new Vector3(0, 0.5f, 0)).Show(); // slight offset for better visibility
            agPresentation?.ApplyDropAppearance(drop);
        }

        public static void GenerateDrops(GameObject enemy)
        {
            var agPresentation = enemy != null ? enemy.GetComponent<AGShooterPresentation>() : null;
            GenerateExp(enemy, agPresentation);
            var rand = Random.Range(0f, 100f);
            if (rand < CoinDropRate.Value * 100)
            {
                GenerateCoin(enemy, agPresentation);
                return;
            }
            // 掉落Shield, 5%概率
            rand = Random.Range(0f, 100f);
            if (rand < 5f) // 测试 ///////////////////////////////////////
            {
                GenerateShield(enemy, agPresentation);
                return;
            }
            // 普通敌人不再掉落 DirtyBlood（袖剑版本：受伤/处决回血清血库，
            // DirtyBlood 仅保留在宝箱/商店与 Boss 专属掉落中）
        }

        protected override void Init()
        {
            throw new System.NotImplementedException();
        }

        // currentHP 是战斗、致死判定和血印共用的有效生命总量。
        private static PlayerHealthRules healthRules;
        private static PlayerHealthRules Rules => healthRules ? healthRules :
            healthRules = Resources.Load<PlayerHealthRules>("PlayerHealthRules");
        public static float MaxArmor => INGAME_MAX_HP.Value * Mathf.Clamp01(Rules.armorFraction);
        public static float MaxRealHP => INGAME_MAX_HP.Value - MaxArmor;
        public static float RealHP { get; private set; }
        public static float BloodArmor { get; private set; }
        public static event System.Action HealthPoolsChanged;

        private static void SetHealth(float life, float armor)
        {
            RealHP = Mathf.Clamp(life, 0, MaxRealHP);
            BloodArmor = Mathf.Clamp(armor, 0, MaxArmor);
            currentHP.Value = RealHP + BloodArmor;
            // 读档前后总量可能相等，但两部分的分配不同。
            HealthPoolsChanged?.Invoke();
        }

        public static void ResetHealth(float maximum)
        {
            INGAME_MAX_HP.Value = maximum;
            SetHealth(MaxRealHP, MaxArmor);
        }

        private static void RestoreHealth(RunSaveData data)
        {
            INGAME_MAX_HP.Value = data.maxHP;
            // 旧档按先扣甲还原。若配置比例改变，把超出新上限的部分转入另一池。
            float total = Mathf.Clamp(data.currentHP, 0, data.maxHP);
            if (!data.hasHealthPools)
            {
                SetHealth(total, Mathf.Max(0, total - MaxRealHP));
                return;
            }
            SetHealth(data.realHP + Mathf.Max(0, data.bloodArmor - MaxArmor),
                data.bloodArmor + Mathf.Max(0, data.realHP - MaxRealHP));
        }

        public static void ApplyHealthLoss(float loss)
        {
            if (loss <= 0) return;
            if (loss >= currentHP.Value) SetHealth(0, 0);
            else SetHealth(RealHP - Mathf.Max(0, loss - BloodArmor), BloodArmor - loss);
        }

        public static void ChangeMaxHealth(float maximum)
        {
            float oldMaxLife = MaxRealHP;
            float oldMaxArmor = MaxArmor;
            INGAME_MAX_HP.Value = maximum;
            // 两池独立增减，已耗尽的血甲不会把负强化的代价转给真实生命。
            float life = Mathf.Max(Mathf.Min(1, MaxRealHP), RealHP + (MaxRealHP - oldMaxLife));
            float armor = Mathf.Max(0, BloodArmor + (MaxArmor - oldMaxArmor));
            SetHealth(life, Mathf.Max(armor, 1 - life));
        }

        public static float PureBloodCapacity => Rules.pureBloodMultiplier <= 0 ? 0 : MaxArmor - BloodArmor +
            (Rules.overflowToLife ? MaxRealHP - RealHP : 0);

        public static float AbsorbPureBlood(float amount)
        {
            if (currentHP.Value <= 0 || amount <= 0) return 0;
            float gain = Mathf.Min(PureBloodCapacity, amount * Rules.pureBloodMultiplier);
            if (gain <= 0) return 0;
            float before = currentHP.Value;
            float armorGain = Mathf.Min(MaxArmor - BloodArmor, gain);
            SetHealth(RealHP + (gain - armorGain), BloodArmor + armorGain);
            float actual = currentHP.Value - before;
            if (actual <= 0) return 0;
            VignetteManager.GetOrCreateInstance().NotifyHeal();
            BloodSigilState.NotifyHealthChanged();
            return actual;
        }

        public static void UpdateCameraSize(float size)
        {
            Camera.main.orthographicSize = size;
        }
    }
}
