//------------------------------------------------------------
// RPG 单位、AI 与网络钩子 - 基础适配器
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace StarForce.RPG.Combat
{
    /// <summary>
    /// 基础单位实现，不绑定具体 Entity 逻辑。
    /// 用 UnitEntityAdapter 将 GF 的 Entity 与此单位模型桥接。
    /// </summary>
    public class UnitBase : IUnit
    {
        public string UnitId { get; private set; }
        public TeamAlignment Team { get; private set; }
        public Transform Transform { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public IAttributeSystem Attributes { get; private set; }
        public IAbilityBook AbilityBook { get; private set; }
        public IModifierSystem Modifiers { get; private set; }
        public IEventBus Events { get; private set; }
        public ITagSet Tags { get; private set; }

        public UnitBase(string unitId, TeamAlignment team, Transform transform,
            IAttributeSystem attributes = null,
            IAbilityBook abilityBook = null,
            IModifierSystem modifiers = null,
            IEventBus eventsBus = null,
            ITagSet tags = null)
        {
            UnitId = unitId;
            Team = team;
            Transform = transform;
            Attributes = attributes ?? new AttributeSystem();
            AbilityBook = abilityBook ?? new AbilityBook();
            Modifiers = modifiers ?? new ModifierSystem();
            Events = eventsBus ?? new SimpleEventBus();
            Tags = tags ?? new TagSet();
        }

        public void ApplyDamage(float amount, DamageContext ctx)
        {
            var hp = Attributes.GetValue("HP");
            hp -= Mathf.Max(0f, amount);
            Attributes.SetBaseValue("HP", hp);
            Log.Info("{0} 受到 {1} 伤害，来源：{2}，剩余HP：{3}", UnitId, amount, ctx != null && ctx.Source != null ? ctx.Source.UnitId : "未知", hp);
            if (hp <= 0f) IsAlive = false;
        }

        public void Heal(float amount, DamageContext ctx)
        {
            var hp = Attributes.GetValue("HP");
            hp += Mathf.Max(0f, amount);
            Attributes.SetBaseValue("HP", hp);
        }
    }

    

    /// <summary>
    /// 简单的 AI 控制器接口与一个极简实现。
    /// </summary>
    public interface IAIController
    {
        void Tick(IUnit self, float deltaTime);
    }

    public sealed class SimpleAIController : IAIController
    {
        private readonly Func<IUnit, IAbility> _decideAbility;
        private readonly Func<IUnit, List<IUnit>> _decideTargets;
        private float _gcdTimer;

        public SimpleAIController(Func<IUnit, IAbility> decideAbility, Func<IUnit, List<IUnit>> decideTargets)
        {
            _decideAbility = decideAbility;
            _decideTargets = decideTargets;
        }

        public void Tick(IUnit self, float deltaTime)
        {
            _gcdTimer -= deltaTime;
            if (_gcdTimer > 0f) return;

            var ability = _decideAbility?.Invoke(self);
            if (ability == null) return;

            var targets = _decideTargets?.Invoke(self) ?? new List<IUnit>();
            var ctx = new AbilityContext
            {
                Caster = self,
                Targets = targets,
                AimPoint = self.Transform.position,
                TimeNow = Time.time
            };
            if (ability.CanActivate(ctx))
            {
                var handle = ability.Activate(ctx);
                handle.OnCompleted += _ => { _gcdTimer = 0.5f; };
            }
        }
    }

    /// <summary>
    /// 网络快照钩子（仅接口）。
    /// 实际传输/权威由具体联机框架实现。
    /// </summary>
    public interface INetworkSnapshotProvider
    {
        UnitSnapshot CaptureUnitSnapshot(IUnit unit, float timeNow);
        void ApplyUnitSnapshot(IUnit unit, UnitSnapshot snapshot);
        AbilityCastSnapshot CaptureCastSnapshot(string unitId, string abilityId, AbilityContext ctx);
    }

    [Serializable]
    public struct UnitSnapshot
    {
        public string UnitId;
        public TeamAlignment Team;
        public Vector3 Position;
        public float HP;
        public List<string> Tags;
    }

    [Serializable]
    public struct AbilityCastSnapshot
    {
        public string UnitId;
        public string AbilityId;
        public Vector3 AimPoint;
        public float TimeStamp;
    }

    /// <summary>
    /// 基础快照提供器；可扩展速度、 Buff 等字段。
    /// </summary>
    public sealed class BasicSnapshotProvider : INetworkSnapshotProvider
    {
        public UnitSnapshot CaptureUnitSnapshot(IUnit unit, float timeNow)
        {
            return new UnitSnapshot
            {
                UnitId = unit.UnitId,
                Team = unit.Team,
                Position = unit.Transform != null ? unit.Transform.position : Vector3.zero,
                HP = unit.Attributes.GetValue("HP"),
                Tags = new List<string>(unit.Tags.GetAll())
            };
        }

        public void ApplyUnitSnapshot(IUnit unit, UnitSnapshot snapshot)
        {
            if (unit.Transform != null) unit.Transform.position = snapshot.Position;
            unit.Attributes.SetBaseValue("HP", snapshot.HP);
            // Tags reconciliation kept simple; real impl should diff & event
        }

        public AbilityCastSnapshot CaptureCastSnapshot(string unitId, string abilityId, AbilityContext ctx)
        {
            return new AbilityCastSnapshot
            {
                UnitId = unitId,
                AbilityId = abilityId,
                AimPoint = ctx.AimPoint,
                TimeStamp = ctx.TimeNow
            };
        }
    }
}


