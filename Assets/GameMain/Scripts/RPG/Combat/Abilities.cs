//------------------------------------------------------------
// RPG 技能 - 最小演示技能实现
//------------------------------------------------------------

using System;
using UnityEngine;

namespace StarForce.RPG.Combat
{
    /// <summary>
    /// 最小的瞬发单体伤害技能，带内部冷却。
    /// </summary>
    public sealed class SimpleDamageAbility : IAbility
    {
        public string Id { get; private set; }
        public AbilityCastType CastType { get { return AbilityCastType.Instant; } }

        private readonly float _damage;
        private readonly float _cooldown;
        private float _cdUntil;

        public SimpleDamageAbility(string id, float damage, float cooldownSeconds)
        {
            Id = id;
            _damage = Mathf.Max(0f, damage);
            _cooldown = Mathf.Max(0f, cooldownSeconds);
            _cdUntil = 0f;
        }

        public bool CanActivate(AbilityContext ctx)
        {
            if (ctx == null || ctx.Caster == null) return false;
            if (ctx.TimeNow < _cdUntil) return false;
            if (ctx.Targets == null || ctx.Targets.Count == 0) return false;
            var target = ctx.Targets[0];
            if (target == null || !target.IsAlive) return false;
            if (target.Team == ctx.Caster.Team) return false;
            return true;
        }

        public ICastHandle Activate(AbilityContext ctx)
        {
            // Timeline: instant impact
            var handle = CastTimeline.StartInstant(() =>
            {
                var target = ctx.Targets[0];
                var dmg = new DamageContext { Source = ctx.Caster, DamageType = "Physical", IsCritical = false };
                target.ApplyDamage(_damage, dmg);
                _cdUntil = ctx.TimeNow + _cooldown;
            }, ctx.TimeNow);
            return handle;
        }

        public float GetCooldownRemaining()
        {
            var remain = _cdUntil - Time.time;
            return remain > 0f ? remain : 0f;
        }
    }
}


