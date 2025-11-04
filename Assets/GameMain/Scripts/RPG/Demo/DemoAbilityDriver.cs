//------------------------------------------------------------
// 演示 - 周期性地从一个单位对目标单位施放示例技能
//------------------------------------------------------------

using UnityEngine;
using StarForce.RPG.Combat;
using UnityGameFramework.Runtime; // Log
using GameFramework; // ReferencePool

namespace StarForce.RPG.Demo
{
    /// <summary>
    /// 将本脚本挂到同时拥有 UnitEntityAdapter 的物体上。
    /// 在 Inspector 指定 targetAdapter，运行后可看到周期施放效果。
    /// </summary>
    public sealed class DemoAbilityDriver : MonoBehaviour
    {
        public UnitEntityAdapter selfAdapter;
        public UnitEntityAdapter targetAdapter;
        public string abilityId = "demo.damage";
        public float damage = 10f;
        public float cooldown = 1.0f;
        public float castInterval = 1.0f;

        private float _timer;
        private IAbility _ability;

        private void Awake()
        {
            if (selfAdapter == null) selfAdapter = GetComponent<UnitEntityAdapter>();
        }

        private void Start()
        {
            if (selfAdapter == null)
            {
                selfAdapter = gameObject.AddComponent<UnitEntityAdapter>();
            }
            if (selfAdapter.Unit == null)
            {
                var attributes = new AttributeSystem();
                attributes.SetBaseValue("HP", 100f);
                var unit = new UnitBase($"unit_{name}", TeamAlignment.TeamA, transform, attributes);
                selfAdapter.Initialize(unit);
            }

            if (targetAdapter != null && targetAdapter.Unit == null)
            {
                var attributes = new AttributeSystem();
                attributes.SetBaseValue("HP", 100f);
                var unit = new UnitBase($"unit_{targetAdapter.name}", TeamAlignment.TeamB, targetAdapter.transform, attributes);
                targetAdapter.Initialize(unit);
            }
            _ability = new SimpleDamageAbility(abilityId, damage, cooldown);
            selfAdapter.Unit.AbilityBook.Learn(_ability);
        }

        private void Update()
        {
            if (selfAdapter == null || targetAdapter == null || selfAdapter.Unit == null || targetAdapter.Unit == null) return;
            _timer += Time.deltaTime;
            if (_timer < castInterval) return;
            _timer = 0f;

            var ctx = ReferencePool.Acquire<AbilityContext>();
            ctx.Caster = selfAdapter.Unit;
            ctx.TimeNow = Time.time;
            ctx.AimPoint = targetAdapter.transform.position;
            ctx.Targets.Add(targetAdapter.Unit);

            Log.Info("{0} 发动攻击 -> {1}", selfAdapter.Unit.UnitId, targetAdapter.Unit.UnitId);

            if (_ability != null && _ability.CanActivate(ctx))
            {
                _ability.Activate(ctx);
            }

            ReferencePool.Release(ctx);
        }
    }
}


