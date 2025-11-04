//------------------------------------------------------------
// RPG 战斗核心 - Unit / Ability 框架骨架
// 本文件声明核心接口、枚举与上下文模型。
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
using GameFramework; // IReference

namespace StarForce.RPG.Combat
{
    /// <summary>
    /// 技能施放类型。
    /// </summary>
    public enum AbilityCastType
    {
        Instant,
        Channel,
        Passive,
        Dash,
        Summon,
        Projectile
    }

    /// <summary>
    /// 施法被打断的类型。
    /// </summary>
    public enum InterruptType
    {
        None,
        Stun,
        Knockback,
        Silence,
        Manual
    }

    /// <summary>
    /// 基本阵营类型。
    /// </summary>
    public enum TeamAlignment
    {
        Neutral = 0,
        TeamA = 1,
        TeamB = 2
    }

    /// <summary>
    /// 通用标签集合。
    /// </summary>
    public interface ITagSet
    {
        bool HasTag(string tag);
        void AddTag(string tag);
        void RemoveTag(string tag);
        IReadOnlyCollection<string> GetAll();
    }

    /// <summary>
    /// 战斗领域的事件接口。
    /// </summary>
    public interface IEvent { }

    public interface IEventBus
    {
        void Subscribe<T>(Action<T> handler) where T : class, IEvent;
        void Unsubscribe<T>(Action<T> handler) where T : class, IEvent;
        void Publish<T>(T e) where T : class, IEvent;
    }

    /// <summary>
    /// 属性系统：支持加法/乘法修饰器。
    /// </summary>
    public interface IAttributeSystem
    {
        float GetValue(string key);
        void SetBaseValue(string key, float value);
        void AddModifier(string key, string sourceId, float additive, float multiplicative);
        void RemoveModifierBySource(string key, string sourceId);
    }

    public interface IModifier
    {
        string Id { get; }
        void OnApplied(ModifierContext ctx);
        void OnRemoved(ModifierContext ctx);
        void OnEvent(IEvent e, ModifierContext ctx);
        float GetRemainingDuration();
        bool IsExpired(float timeNow);
    }

    public interface IModifierSystem
    {
        void Apply(IModifier modifier, ModifierContext ctx);
        void Remove(string modifierId);
        bool Has(string modifierId);
        IReadOnlyList<IModifier> GetAll();
        void Tick(float deltaTime, float timeNow, ModifierContext sharedCtx);
    }

    public interface IAbility
    {
        string Id { get; }
        AbilityCastType CastType { get; }
        bool CanActivate(AbilityContext ctx);
        ICastHandle Activate(AbilityContext ctx);
        float GetCooldownRemaining();
    }

    public interface IAbilityBook
    {
        void Learn(IAbility ability);
        void Forget(string abilityId);
        bool Has(string abilityId);
        IAbility Get(string abilityId);
        IReadOnlyList<IAbility> GetAll();
    }

    public interface ITargetingResolver
    {
        IReadOnlyList<IUnit> ResolveTargets(AbilityContext ctx, TargetingSpec spec);
    }

    public interface ICastHandle
    {
        bool IsActive { get; }
        event Action<ICastHandle> OnCompleted;
        event Action<ICastHandle, InterruptType> OnInterrupted;
        void Interrupt(InterruptType type);
    }

    public interface IUnit
    {
        string UnitId { get; }
        TeamAlignment Team { get; }
        Transform Transform { get; }
        bool IsAlive { get; }
        IAttributeSystem Attributes { get; }
        IAbilityBook AbilityBook { get; }
        IModifierSystem Modifiers { get; }
        IEventBus Events { get; }
        ITagSet Tags { get; }
        void ApplyDamage(float amount, DamageContext ctx);
        void Heal(float amount, DamageContext ctx);
    }

    /// <summary>
    /// 技能目标选择规格。
    /// </summary>
    public sealed class TargetingSpec
    {
        public float Range = 3f;
        public int MaxTargets = 1;
        public string Shape = "Single"; // Single, Circle, Cone, Chain
        public LayerMask HitMask = ~0;
        public Func<IUnit, bool> Filter; // Optional extra filter
    }

    /// <summary>
    /// 技能施放上下文。
    /// </summary>
    public sealed class AbilityContext : IReference
    {
        public IUnit Caster;
        public List<IUnit> Targets = new List<IUnit>();
        public Vector3 AimPoint;
        public float TimeNow;
        public object UserData;

        public void Clear()
        {
            Caster = null;
            Targets.Clear();
            AimPoint = Vector3.zero;
            TimeNow = 0f;
            UserData = null;
        }
    }

    public sealed class EffectContext
    {
        public IUnit Caster;
        public IUnit Target;
        public Vector3 HitPoint;
        public float TimeNow;
        public object UserData;
    }

    public sealed class ModifierContext
    {
        public IUnit Owner;
        public float TimeNow;
        public IEventBus Events;
        public IAttributeSystem Attributes;
        public ITagSet Tags;
    }

    public sealed class DamageContext
    {
        public IUnit Source; // 伤害来源
        public string DamageType; // 物理/火焰/冰霜等
        public bool IsCritical; // 是否暴击
    }
}


