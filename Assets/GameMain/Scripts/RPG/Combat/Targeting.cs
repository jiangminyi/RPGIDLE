//------------------------------------------------------------
// RPG 目标选择 - 基础的单体与圆形范围选取
//------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace StarForce.RPG.Combat
{
    /// <summary>
    /// 非常简单的目标解析器，支持 Single 与 Circle。
    /// 需要时可替换为空间查询或 ECS 实现。
    /// </summary>
    public sealed class BasicTargetingResolver : ITargetingResolver
    {
        private readonly System.Func<Vector3, float, int, List<IUnit>> _sphereQuery;

        public BasicTargetingResolver(System.Func<Vector3, float, int, List<IUnit>> sphereQuery)
        {
            _sphereQuery = sphereQuery;
        }

        public IReadOnlyList<IUnit> ResolveTargets(AbilityContext ctx, TargetingSpec spec)
        {
            var list = ListPool<IUnit>.Get();

            if (spec.Shape == "Single")
            {
                if (ctx.Targets != null && ctx.Targets.Count > 0)
                {
                    list.Add(ctx.Targets[0]);
                }
                return list;
            }

            if (spec.Shape == "Circle")
            {
                var units = _sphereQuery(ctx.AimPoint, spec.Range, spec.MaxTargets);
                if (units != null)
                {
                    foreach (var u in units)
                    {
                        if (spec.Filter == null || spec.Filter(u)) list.Add(u);
                        if (list.Count >= spec.MaxTargets) break;
                    }
                }
                return list;
            }

            // Default fallback: no targets
            return list;
        }
    }
}


