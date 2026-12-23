using System.Collections;
using System.Collections.Generic;
using QFramework;
using UnityEngine;

namespace ProjectBlood
{
    public abstract class WeaponBase : MonoBehaviour
    {
        public static event System.Action<WeaponBase> OnWeaponFired;
        // 换弹实际开始（CanReload 通过、协程启动）时触发，供血印系统作为结束条件事件
        public static event System.Action<WeaponBase> OnWeaponReloadStarted;
        // 普通换弹正常结束（FinishReload 后）触发，供准心遮罩切换到特殊换弹阶段
        public static event System.Action<WeaponBase> OnWeaponReloadFinished;
        // 普通换弹被中断（StopReload/FillClipDirectly）触发，供准心遮罩立即填满 NormalFiller
        public static event System.Action<WeaponBase> OnWeaponReloadAborted;
        private Coroutine _reloadCoroutine;   // 原先的设计放在GunClip,这会依赖MonoBehaviour,违反单一职责原则
        [SerializeField] protected int MaxAmmo = 10;
        protected GunClip gunClip;
        public GameObject BulletPrefab;
        public Transform BulletSpawnPoint;
        protected AttackIntervalFeature attackInterval;
        [SerializeField] protected float AttackInterval = 1.0f;
        private AudioPlayer _shootClipPlayer;
        [SerializeField] protected float ReloadTime = 1.5f;
        // 普通换弹时长只读访问，供 CursorReloadVisualizer 推进 NormalFiller
        public float ReloadDuration => ReloadTime;
        public int ReloadCost => BloodRequired;
        [SerializeField] protected float DryFireClickVolume = 0.7f;
        [SerializeField] protected float FireVolume = 0.3f;
        [SerializeField] protected float ReloadVolume = 0.7f;
        [SerializeField] protected float ShellVolume = 0.5f;
        protected FireFlash fireFlash = new(); // 枪口火焰特效组件
        [SerializeField] protected float fireFlashDuration = 0.15f; // 枪口火焰特效持续时间
        [SerializeField] protected float CameraShakeIntensity = 0.15f; // 开火镜头震动强度
        [SerializeField] protected float CameraShakeDuration = 3f; // 开火镜头震动持续时间(帧)
        [SerializeField] public Animator WeaponAnimator;
        [SerializeField] protected string ShootAnimatioTrigger = "SingleShoot";
        [Range(0, 360)][SerializeField] protected float spreadAngle = 2f; // 随机散布角度
        [SerializeField] protected List<AudioClip> ShootSounds = new List<AudioClip>();
        public AudioClip reloadSound;
        [SerializeField] protected int BloodRequired = 5; // 每次换弹需要的血量
        protected bool reloadTextShown = false; // 标记是否已经显示过 reload 提示文本
        protected bool newClip = true;  // 标记是否是新换弹,用于处理按住开火键时的换弹逻辑
        public LifestealFeature Lifesteal { get; set; } = new LifestealFeature(); // 吸血功能
        public bool IsBulletEnhanced { get; protected set; } = true; // 当前弹夹是否被血库强化
        public float AdditionalCameraSize = 0.5f;
        // 弹壳模板（可选）：仅在无 ShellPool 的场景（如主菜单）中抛壳时使用，
        // 直接实例化并在动画结束后自毁；游戏内场景仍走对象池
        [SerializeField] protected Rigidbody2D ShellPrefab;
        public virtual void StartAttacking() { }
        public abstract void StopAttacking();
        public virtual void InitGunClip()
        {
            if (gunClip == null)
            {
                gunClip = new GunClip(MaxAmmo);
            }
            gunClip.UpdateClipUI();
        }
        public virtual void Awake()
        {
            InitGunClip();
            attackInterval = new AttackIntervalFeature();
        }

        public virtual void Attack(Vector2 shootDir)
        {
            Vector2 finalDirection = ApplySpread(shootDir);
            // 计算旋转:根据 shootDir 向量创建对应的 Quaternion 朝向
            Quaternion bulletRotation = Quaternion.FromToRotation(Vector2.right, finalDirection.normalized);
            // var bullet = Instantiate(BulletPrefab, BulletPrefab.transform.position, bulletRotation);  // 挂在枪口位置
            GameObject bullet;
            if (PlayerBulletPool.Instance != null)
            {
                bullet = PlayerBulletPool.Instance.Get(BulletPrefab);
            }
            else
            {
                // 无对象池场景（主菜单）：直接实例化，寿命到期由 PlayerBullet.Recycle 兜底销毁
                bullet = Instantiate(BulletPrefab);
                var pb = bullet.GetComponent<PlayerBullet>();
                if (pb != null) pb.BulletPrefab = BulletPrefab;
            }
            bullet.transform.SetPositionAndRotation(BulletSpawnPoint.position, bulletRotation);
            bullet.GetComponent<PlayerBullet>().direction = finalDirection;
            bullet.GetComponent<PlayerBullet>().weaponType = WeaponType; // 标记子弹来源武器,供强化伤害计算
            bullet.SetActive(true);

            // 子弹已成功生成并激活，后续均为非关键衍生功能。
            // 用 try-catch 包裹：若任一副作用抛异常（如主菜单缺失某些引用、事件订阅者异常），
            // 也不能让异常向上传播到 KeepAttacking，否则 RecordAttackTime / gunClip.Shoot
            // 会被跳过，导致冷却与弹药扣减失效 → 每帧连发且弹药不消耗。
            try
            {
                ApplyLifestealToBullet(bullet.GetComponent<PlayerBullet>()); // 应用吸血功能

                fireFlash.Flash(BulletSpawnPoint.position, finalDirection, fireFlashDuration); // 与实际散布方向一致

                //镜头震动
                CameraUtils.ShakeMainCamera(CameraShakeIntensity, CameraShakeDuration);
                WeaponAnimator.SetTrigger(ShootAnimatioTrigger);

                // 播放抛壳动画
                CreateShell(finalDirection);

                TriggerWeaponFired();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[WeaponBase.Attack] 开火衍生功能异常，已忽略（子弹已发射）: {e.Message}");
            }
        }

        public virtual void KeepAttacking(Vector2 shootDir)
        {
            if (attackInterval.CanAttack(EffectiveAttackInterval) && gunClip.CanShoot()) // 只有在满足攻击间隔且有弹药时才允许攻击
            {
                // 先结算弹药与冷却，再 Attack 生成子弹并广播 OnWeaponFired：
                // 保证事件回调（血印切枪等）中 SaveWeaponData 读到的是扣减后的弹药，
                // 且回调抛异常也不再影响弹药/冷却结算
                gunClip.Shoot(); // 射击时减少弹药量
                attackInterval.RecordAttackTime();
                Attack(shootDir);
                reloadTextShown = false; // 有弹药时重置 reload 文本显示标记
            }
            else if (!gunClip.CanShoot() && !reloadTextShown)
            {
                StopAttacking();
                newClip = true;
                if (!gunClip.isReloading)
                {
                    StartCoroutine(PlayFirstDryFireClick());
                    reloadTextShown = true; // 标记已经显示过 reload 文本
                }
            }
        }

        // protected：即时命中类武器（霰弹/狙击）的 Attack 重写也需要抛壳，复用同一实现
        protected void CreateShell(Vector2 finalDirection)
        {
            // 弹壳池为跨场景常驻对象，战斗结束进入主菜单后仍然存在，
            // 但 DropManager（弹壳模板持有者）是局内场景对象，主菜单中不存在。
            // 二者必须同时就绪才能走池路径，否则池内工厂会取空模板抛 NullReferenceException。
            if (ShellPool.instance != null && DropManager.Instance != null && DropManager.Instance.Shell != null)
            {
                GameObject shellObj = ShellPool.instance.shellPool.Get();
                shellObj.transform.SetPositionAndRotation(transform.position, transform.rotation);
                shellObj.GetComponent<ShellManager>().PlayShellAnimation(finalDirection, transform);
                return;
            }
            // 无弹壳池场景（主菜单）：实例化弹壳模板，动画结束后自毁
            var shellSource = ShellPrefab != null ? ShellPrefab
                : (DropManager.Instance != null ? DropManager.Instance.Shell : null);
            if (shellSource == null) return;
            var shell = Instantiate(shellSource.gameObject, transform.position, transform.rotation);
            var sm = shell.GetComponent<ShellManager>();
            if (sm == null) return;
            sm.freePlay = true;
            sm.PlayShellAnimation(finalDirection, transform);
        }

        // 全自动武器支持随机散布（数学统一收敛到 SpreadMath）
        protected Vector2 ApplySpread(Vector2 baseDirection)
        {
            return SpreadMath.GetRandomDirection(baseDirection, spreadAngle);
        }

        public virtual void Reload()
        {
            if (gunClip != null && gunClip.CanReload())
            {
                if (_reloadCoroutine != null)
                {
                    StopCoroutine(_reloadCoroutine);
                }

                OnWeaponReloadStarted?.Invoke(this);
                _reloadCoroutine = StartCoroutine(ReloadCoroutine());
            }
        }

        private IEnumerator ReloadCoroutine()
        {
            gunClip.StartReload();

            // 播放换弹音效
            if (reloadSound != null || ReloadTime > 0f)
            {
                _shootClipPlayer = AudioKitManager.Instance.PlayOneShot(reloadSound, volume: ReloadVolume);
                yield return new WaitForSeconds(ReloadTime);
            }
            else
            {
                // 默认换弹时间
                yield return new WaitForSeconds(1.5f);
            }

            gunClip.FinishReload();

            // 血库存量足以支付当前武器换弹强化所需血量(BloodRequired)时才进行强化;
            // 血量不足时仍正常换弹补满弹夹,但不消耗血液、子弹也不会被强化
            IsBulletEnhanced = BloodBank.Instance != null && BloodBank.Instance.CurrentBloodAmount >= BloodRequired;

            if (IsBulletEnhanced)
            {
                BloodBank.Instance.RemoveBlood(BloodRequired);
            }
            CombatReport.Active?.Reload(BloodRequired, IsBulletEnhanced);
            GameUI.Hud?.Message(IsBulletEnhanced ? $"强化装填    脏血 -{BloodRequired}" : "普通装填    未扣脏血",
                IsBulletEnhanced ? HudTone.Reward : HudTone.Neutral);
            SaveWeaponData();
            _reloadCoroutine = null;
            OnWeaponReloadFinished?.Invoke(this);
        }
        protected void ApplyLifestealToBullet(PlayerBullet bullet)
        {
            if (bullet != null)
            {
                bullet.lifestealPercent = Lifesteal.LifestealPercent;
                bullet.isEnhanced = IsBulletEnhanced;
            }
        }

        protected IEnumerator PlayFirstDryFireClick()
        {
            if (gunClip != null)
            {
                Player.DisplayText("[R] to Reload!");
                yield return new WaitForSeconds(0.2f);
                AudioKitManager.Instance?.PlayOneShot("DryFireClick", volume: DryFireClickVolume);
            }
        }

        // 使用QF ActionKit 的方案:
        private void ShellAnimation2(Vector2 finalDirection)
        {
            DropManager.Instance.Shell.Instantiate()
            .Position((Vector2)transform.position)
            .Show()
            .Self(self =>
            {
                var velocity = -finalDirection * Random.Range(1.6f, 3f) + Vector2.up * Random.Range(3f, 6f);  // 弹壳抛出速度(射击反方向+向上抛出)
                var spriteRander = self.GetComponent<SpriteRenderer>();
                self.velocity = velocity;
                self.angularVelocity = Random.Range(-720, 720);
                ActionKit.Sequence()
                .Delay(Random.Range(0.5f, 1f), () =>
                {
                    self.velocity = -finalDirection * Random.Range(0.6f, 2f) + Vector2.up * Random.Range(0.35f, 0.6f);
                    self.gravityScale = 0.1f;
                    self.angularVelocity = Random.Range(-720, 720);
                })
                .Parallel(s =>
                {
                    s.Delay(Random.Range(0.15f, 0.3f), () =>
                    {
                        self.angularVelocity = 0;
                        self.gravityScale = 0;
                        self.velocity = Vector2.zero;
                    });
                }).Start(this);
            });
        }

        public void StopReload()
        {
            InitGunClip();
            bool wasReloading = _reloadCoroutine != null;
            if (_reloadCoroutine != null)
            {
                StopCoroutine(_reloadCoroutine);
                _reloadCoroutine = null;
            }
            gunClip.CancelReload();
            AudioKitManager.Instance?.Stop(_shootClipPlayer);
            // 仅在实际中断了一次进行中的换弹时广播，避免无协程时的噪声事件
            if (wasReloading)
            {
                OnWeaponReloadAborted?.Invoke(this);
            }
        }

        // 特殊换弹调用:直接补满弹夹;isEnhanced 表示这次装填的子弹是否被血库强化
        public void FillClipDirectly(bool isEnhanced = false)
        {
            StopReload();
            if (gunClip != null)
            {
                gunClip.currentAmmo = gunClip.maxAmmo;
                gunClip.isReloading = false;
                IsBulletEnhanced = isEnhanced;
                gunClip.UpdateClipUI();
            }
        }


        public void SwitchFromSet()
        {
            attackInterval?.Reset();
            newClip = true;
            reloadTextShown = false;
            StopAttacking();
            StopReload();
            Player.HideText();

            // 共享 Animator 防线（所有武器引用同一个持枪手臂 Animator）：
            // 清掉尚未消费的射击触发器与可能残留的激光 bool，防止孤儿触发器/卡死状态
            // 在切枪后于共享手臂上重放后坐或持续振动。
            // 不强制回 Idle：FastShooting/OneShot 靠退出时间自动返回，LaserShooting
            // 由条件转换(bool=false)自动归位，正在播放的动画不会被截断。
            if (WeaponAnimator != null)
            {
                WeaponAnimator.ResetTrigger(ShootAnimatioTrigger);
                WeaponAnimator.ResetTrigger("FastShot");
                WeaponAnimator.ResetTrigger("SingleShoot");
                WeaponAnimator.SetBool("isLaserShooting", false);
            }
        }

        public void SwitchToSet()
        {
            InitGunClip();
            gunClip.UpdateClipUI();
            newClip = true;
        }
        public GunClip GetGunClip() => gunClip;
        public WeaponData Data { get; private set; }

        // 强化系统使用的武器类型枚举；Data 加载前(如 Awake 阶段)回退到物体名
        public WeaponType WeaponType => WeaponTypeExtensions.FromName(Data != null ? Data.weaponName : gameObject.name);

        // 强化调整后的有效攻击间隔(唯一读取点):序列化基础间隔 ÷ (1 + 累计攻速加成),下限保护在 PlayerUpgradeState 内。
        // 开火判定统一传入此值,强化应用/存档恢复无需回写武器实例
        public float EffectiveAttackInterval => PlayerUpgradeState.GetAdjustedAttackInterval(WeaponType, AttackInterval);

        // updateUI=false 用于场景加载时为未激活的隐藏武器静默灌数据,避免反复刷新共享弹药 HUD
        public void LoadWeaponData(WeaponData weaponData, bool updateUI = true)
        {
            if (weaponData == null)
            {
                Debug.LogWarning($"{name}: LoadWeaponData 收到空的 WeaponData,已忽略");
                return;
            }
            Data = weaponData;
            IsBulletEnhanced = !weaponData.unenhanced;
            // 武器物体可能尚未激活(Awake 未执行),直接创建弹夹；不走 InitGunClip,因其会无条件刷新 UI
            if (gunClip == null)
            {
                gunClip = new GunClip(MaxAmmo);
            }
            gunClip.currentAmmo = weaponData.weaponCurrentAmmo;
            gunClip.maxAmmo = weaponData.weaponMaxAmmo;
            if (updateUI)
            {
                gunClip.UpdateClipUI();
            }
        }

        public void SaveWeaponData()
        {
            // Data 仅在 UseWeapon→LoadWeaponData(或特殊换弹补加载)后存在；
            // 场景重载后未切换过的武器 Data 为空,此时没有可持久化的数据,直接跳过
            if (Data == null)
            {
                Debug.LogWarning($"{name}: 尚未加载 WeaponData,跳过 SaveWeaponData");
                return;
            }
            if (gunClip == null)
            {
                Debug.LogWarning($"{name}: gunClip 未初始化,跳过 SaveWeaponData");
                return;
            }
            Data.unenhanced = !IsBulletEnhanced;
            Data.weaponCurrentAmmo = gunClip.currentAmmo;
            Data.weaponMaxAmmo = gunClip.maxAmmo;
            gunClip.UpdateClipUI();
        }
        protected void TriggerWeaponFired()
        {
            CombatReport.Active?.Shot(this);
            OnWeaponFired?.Invoke(this);
        }

        /// <summary>
        /// 即时命中类武器（霰弹枪/狙击枪）共用的开火反馈：
        /// 音效、枪口火焰、镜头震动、动画触发器、抛壳、OnWeaponFired 事件。
        /// 与原 ShotGun.Attack 的反馈块逐项一致（震屏/动画参数取武器自身序列化配置）。
        /// 不包裹 try-catch：调用方在弹药与冷却结算后调用，与基类 Attack 的衍生功能同语义。
        /// </summary>
        protected void PlayHitscanFireFeedback(Vector2 shootDir)
        {
            int randomIndex = Random.Range(0, ShootSounds.Count);
            AudioKitManager.Instance.PlayOneShot(ShootSounds[randomIndex], volume: FireVolume);
            fireFlash.Flash(BulletSpawnPoint.position, shootDir); // 显示枪口火焰特效
            CameraUtils.ShakeMainCamera(CameraShakeIntensity, CameraShakeDuration);
            WeaponAnimator.SetTrigger(ShootAnimatioTrigger);
            CreateShell(shootDir);
            TriggerWeaponFired();
        }
    }
}
