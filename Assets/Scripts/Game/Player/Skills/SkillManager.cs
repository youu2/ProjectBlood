using System;
using System.Collections.Generic;
using ProjectBlood;
using UnityEngine;

/// <summary>
/// 技能管理器：挂载在角色身上,负责装载、触发、更新技能
/// </summary>
public class SkillManager : MonoBehaviour
{
    // 技能施放成功事件（供血印系统等外部模块订阅），参数为 SkillData.skillName
    public static event Action<string> OnSkillCasted;

    [Header("技能配置")]
    [Tooltip("技能数据资源列表，运行时自动生成对应技能实例")]
    [SerializeField] private List<SkillData> skillDataList = new List<SkillData>();

    [Header("输入设置(临时)")]
    [SerializeField] private KeyCode rollKey = KeyCode.Space;      // 翻滚快捷键,后续可换成 Input System
    [SerializeField] private KeyCode hiddenBladeKey = KeyCode.F;   // 袖剑快捷键

    // 技能名常量：Update 按键分发与 GetKeyHint 键位提示共用同一份映射
    private const string RollSkillName = "翻滚";
    private const string HiddenBladeSkillName = "袖剑";

    // 运行时技能实例列表
    private List<SkillBase> skills = new List<SkillBase>();

    // 通过技能名称快速查找
    private Dictionary<string, SkillBase> skillDict = new Dictionary<string, SkillBase>();

    // 角色状态引用
    private PlayerState playerState;

    // 记录角色面向方向(由移动输入或最后方向决定)
    private Vector2 facingDirection = Vector2.right;

    private void Awake()
    {
        playerState = GetComponent<PlayerState>();

        // 根据数据列表创建技能实例
        InitializeSkills();
    }

    // 销毁兜底：袖剑处决进行中若施法者被销毁（异常路径/场景卸载），
    // 确保 timeScale 不残留在 0.2。正常路径由 TimeScaleEffect.OnEnd 单一出口恢复。
    private void OnDestroy()
    {
        if (HiddenBladeSettings.IsExecuting)
        {
            Time.timeScale = 1f;
            HiddenBladeSettings.IsExecuting = false;
        }
    }

    private void Update()
    {
        // 1. 充能累计：每帧为所有未满层的技能推进充能计时(持续进行,不受使用影响)
        foreach (var skill in skills)
        {
            skill.TickCharge(Time.deltaTime);
        }

        // 2. 更新所有正在运行的技能
        foreach (var skill in skills)
        {
            if (skill.IsRunning)
            {
                skill.OnSkillUpdate();
            }
        }

        // 3. 更新角色朝向(临时：根据水平输入判断)
        UpdateFacingDirection();

        // 4. 处理输入
        // 主菜单展示模式下禁用技能输入，避免翻滚/技能破坏菜单定位；
        // 暂停页/场景加载期间(IsGamePaused)同样禁用：加载页 timeScale=0 只能冻住翻滚位移，
        // 无法阻止 GetKeyDown 触发技能（无敌层级、动画 trigger 会立即生效），必须在输入层拦截
        bool inMainMenu = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "GameStart";
        if (!inMainMenu && !Global.IsGamePaused)
        {
            if (Input.GetKeyDown(rollKey))
            {
                TryUseSkillByName(RollSkillName);
            }
            if (Input.GetKeyDown(hiddenBladeKey))
            {
                TryUseSkillByName(HiddenBladeSkillName);
            }
        }
    }

    /// <summary>
    /// 根据技能数据列表创建技能实例
    /// </summary>
    private void InitializeSkills()
    {
        skills.Clear();
        skillDict.Clear();

        foreach (var data in skillDataList)
        {
            if (data == null) continue;

            // 统一使用 GenericSkill 作为所有数据驱动技能的运行时类
            GenericSkill skill = new GenericSkill();
            skill.Init(data, this);   // this 是 MonoBehaviour,用于启动协程

            skills.Add(skill);
            skillDict[data.skillName] = skill;
        }
    }

    /// <summary>
    /// 根据名称获取运行时技能实例(强化系统等外部模块使用),不存在返回 null
    /// </summary>
    public SkillBase GetSkillByName(string skillName)
    {
        return skillDict.TryGetValue(skillName, out var skill) ? skill : null;
    }

    /// <summary>
    /// 根据名称尝试使用技能
    /// </summary>
    public bool TryUseSkillByName(string skillName)
    {
        if (!skillDict.ContainsKey(skillName))
        {
            Debug.LogWarning($"未找到技能：{skillName}");
            return false;
        }

        return TryUseSkill(skillDict[skillName]);
    }

    /// <summary>
    /// 尝试使用指定技能实例(内部方法)
    /// </summary>
    private bool TryUseSkill(SkillBase skill)
    {
        // 检查充能：至少 1 层充能才能释放
        if (!skill.IsCooldownReady)
        {
            return false;
        }

        // 检查是否已在运行
        if (skill.IsRunning)
        {
            return false;
        }

        // 检查角色状态
        if (playerState != null && !playerState.CanUseSkill(skill.Data.skillType))
        {
            return false;
        }

        // 释放前置条件检查（在消耗充能之前）：
        // 任一效果返回 false 即中止释放（不耗 CD、不启动技能）。
        // 例如袖剑在范围内无敌人时，由目标搜索效果拦截并给出"无目标"提示。
        if (skill.Data.effects != null)
        {
            foreach (var effect in skill.Data.effects)
            {
                if (effect != null && !effect.CheckCanCast(gameObject))
                {
                    return false;
                }
            }
        }

        // 如果是 GenericSkill,设置方向
        if (skill is GenericSkill genericSkill)
        {
            genericSkill.SetDirection(facingDirection);
        }

        // 开始技能
        skill.OnSkillStart();

        // 消耗 1 层充能(充能过程持续进行,不重置计时器)
        skill.ConsumeCharge();
        if (skill.Data.skillName == HiddenBladeSkillName && CombatReport.Active is CombatReport report) report.casts++;

        // 通知血印系统等外部模块：技能已成功施放
        if (skill.Data != null) OnSkillCasted?.Invoke(skill.Data.skillName);

        return true;
    }

    /// <summary>
    /// 更新角色朝向(临时实现：根据水平轴输入判断)
    /// </summary>
    private void UpdateFacingDirection()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        // 如果有任意输入,直接组合成方向向量,不做归一化到四方向
        Vector2 inputDirection = new Vector2(horizontal, vertical);

        if (inputDirection.magnitude > 0.01f)
        {
            // 归一化,确保斜向移动速度不会比正向快
            facingDirection = inputDirection.normalized;
        }
    }

    /// <summary>
    /// 获取下一次充能进度(0~1),供 UI 冷却遮罩使用。
    /// 满充能时返回 1,充能中时返回计时器进度。
    /// </summary>
    public float GetCooldownPercent(string skillName)
    {
        if (skillDict.TryGetValue(skillName, out var skill))
        {
            return skill.NextChargeProgress;
        }
        return 1f;
    }

    /// <summary>
    /// 获取距离下一次充能的剩余秒数(UI 数字显示用)
    /// </summary>
    public float GetRemainingCooldown(string skillName)
    {
        if (skillDict.TryGetValue(skillName, out var skill))
        {
            return skill.RemainingTimeToNextCharge;
        }
        return 0f;
    }

    /// <summary>
    /// 获取当前充能层数
    /// </summary>
    public int GetCurrentCharges(string skillName)
    {
        if (skillDict.TryGetValue(skillName, out var skill))
        {
            return skill.CurrentCharges;
        }
        return 0;
    }

    /// <summary>
    /// 获取最大充能层数
    /// </summary>
    public int GetMaxCharges(string skillName)
    {
        if (skillDict.TryGetValue(skillName, out var skill))
        {
            return skill.MaxCharges;
        }
        return 1;
    }

    /// <summary>
    /// 重置所有技能的充能状态(用于进入下一关、角色死亡/复活、技能参数变更等场景)。
    /// 充能层数恢复为 SkillData.initialCharges,计时器归零。
    /// </summary>
    public void ResetAllCharges()
    {
        foreach (var skill in skills)
        {
            skill.ResetCharges();
        }
    }

    /// <summary>
    /// 立即为指定技能补充一层充能(上限受 maxCharges 限制)。
    /// 可用于技能升级、奖励道具等场景。
    /// </summary>
    public void AddCharge(string skillName)
    {
        if (skillDict.TryGetValue(skillName, out var skill))
        {
            if (skill.CurrentCharges < skill.MaxCharges)
            {
                // 直接调用 TickCharge 消耗一个有效充能间隔秒数(与强化减免后的计时口径一致),
                // 让下一帧 tick 时立即获得一层充能；若已满则忽略
                skill.TickCharge(skill.EffectiveChargeInterval);
            }
        }
    }

    /// <summary>
    /// 手动设置技能方向(供外部调用,比如来自输入系统的方向)
    /// </summary>
    public void SetFacingDirection(Vector2 direction)
    {
        if (direction.magnitude > 0.01f)
        {
            facingDirection = direction.normalized;
        }
    }

    /// <summary>
    /// 获取当前技能列表(供 UI 或调试使用)
    /// </summary>
    public List<SkillBase> GetAllSkills()
    {
        return skills;
    }

    /// <summary>
    /// 获取技能的键位提示文本（如 "[F]"），未映射键位的技能返回空字符串。
    /// 与 Update 按键分发共用同一份键位配置：Inspector 改键后提示自动跟随。
    /// </summary>
    public string GetKeyHint(string skillName)
    {
        if (skillName == RollSkillName) return $"[{rollKey}]";
        if (skillName == HiddenBladeSkillName) return $"[{hiddenBladeKey}]";
        return "";
    }

    public Vector2 GetFacingDirection()
    {
        return facingDirection;
    }
}