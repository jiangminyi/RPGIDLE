//------------------------------------------------------------
// RPG 战斗系统 - 属性/状态/事件/标签/技能书
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarForce.RPG.Combat
{
    /// <summary>
    /// 简单内存事件总线。
    /// </summary>
    public sealed class SimpleEventBus : IEventBus
    {
        private readonly Dictionary<Type, Delegate> _handlers = new Dictionary<Type, Delegate>();

        public void Subscribe<T>(Action<T> handler) where T : class, IEvent
        {
            var key = typeof(T);
            if (_handlers.TryGetValue(key, out var existing))
            {
                _handlers[key] = Delegate.Combine(existing, handler);
            }
            else
            {
                _handlers[key] = handler;
            }
        }

        public void Unsubscribe<T>(Action<T> handler) where T : class, IEvent
        {
            var key = typeof(T);
            if (_handlers.TryGetValue(key, out var existing))
            {
                var newDel = Delegate.Remove(existing, handler);
                if (newDel == null) _handlers.Remove(key);
                else _handlers[key] = newDel;
            }
        }

        public void Publish<T>(T e) where T : class, IEvent
        {
            var key = typeof(T);
            if (_handlers.TryGetValue(key, out var del))
            {
                var cb = del as Action<T>;
                cb?.Invoke(e);
            }
        }
    }

    /// <summary>
    /// 标签集合实现（基于 HashSet）。
    /// </summary>
    public sealed class TagSet : ITagSet
    {
        private readonly HashSet<string> _tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public bool HasTag(string tag) { return _tags.Contains(tag); }
        public void AddTag(string tag) { if (!string.IsNullOrEmpty(tag)) _tags.Add(tag); }
        public void RemoveTag(string tag) { if (!string.IsNullOrEmpty(tag)) _tags.Remove(tag); }
        public IReadOnlyCollection<string> GetAll() { return _tags; }
    }

    /// <summary>
    /// 属性系统：基础值 + 简单修饰器。
    /// </summary>
    public sealed class AttributeSystem : IAttributeSystem
    {
        private sealed class Entry
        {
            public float BaseValue;
            public readonly Dictionary<string, (float add, float mul)> Modifiers = new Dictionary<string, (float, float)>();
        }

        private readonly Dictionary<string, Entry> _map = new Dictionary<string, Entry>(StringComparer.Ordinal);

        public float GetValue(string key)
        {
            if (!_map.TryGetValue(key, out var e)) return 0f;
            var add = 0f; var mul = 1f;
            foreach (var kv in e.Modifiers.Values)
            {
                add += kv.add;
                mul *= (1f + kv.mul);
            }
            return (e.BaseValue + add) * mul;
        }

        public void SetBaseValue(string key, float value)
        {
            if (!_map.TryGetValue(key, out var e)) { e = new Entry(); _map[key] = e; }
            e.BaseValue = value;
        }

        public void AddModifier(string key, string sourceId, float additive, float multiplicative)
        {
            if (string.IsNullOrEmpty(sourceId)) sourceId = Guid.NewGuid().ToString();
            if (!_map.TryGetValue(key, out var e)) { e = new Entry(); _map[key] = e; }
            e.Modifiers[sourceId] = (additive, multiplicative);
        }

        public void RemoveModifierBySource(string key, string sourceId)
        {
            if (string.IsNullOrEmpty(sourceId)) return;
            if (_map.TryGetValue(key, out var e)) e.Modifiers.Remove(sourceId);
        }
    }

    /// <summary>
    /// 带持续时间的状态（可监听事件）。
    /// </summary>
    public abstract class TimedModifierBase : IModifier
    {
        public string Id { get; private set; }
        private readonly float _duration;
        private float _start;

        protected TimedModifierBase(string id, float duration)
        {
            Id = id;
            _duration = duration;
        }

        public void OnApplied(ModifierContext ctx)
        {
            _start = ctx.TimeNow;
            OnAppliedInternal(ctx);
        }

        public void OnRemoved(ModifierContext ctx)
        {
            OnRemovedInternal(ctx);
        }

        public void OnEvent(IEvent e, ModifierContext ctx)
        {
            OnEventInternal(e, ctx);
        }

        public float GetRemainingDuration()
        {
            if (_duration < 0f) return float.PositiveInfinity;
            var t = Mathf.Max(0f, _duration - (Time.time - _start));
            return t;
        }

        public bool IsExpired(float timeNow)
        {
            if (_duration < 0f) return false;
            return (timeNow - _start) >= _duration;
        }

        protected virtual void OnAppliedInternal(ModifierContext ctx) { }
        protected virtual void OnRemovedInternal(ModifierContext ctx) { }
        protected virtual void OnEventInternal(IEvent e, ModifierContext ctx) { }
    }

    /// <summary>
    /// 状态系统：维护激活状态并处理过期。
    /// </summary>
    public sealed class ModifierSystem : IModifierSystem
    {
        private readonly Dictionary<string, IModifier> _mods = new Dictionary<string, IModifier>();

        public void Apply(IModifier modifier, ModifierContext ctx)
        {
            if (modifier == null) return;
            _mods[modifier.Id] = modifier;
            modifier.OnApplied(ctx);
        }

        public void Remove(string modifierId)
        {
            if (string.IsNullOrEmpty(modifierId)) return;
            _mods.Remove(modifierId);
        }

        public bool Has(string modifierId)
        {
            return _mods.ContainsKey(modifierId);
        }

        public IReadOnlyList<IModifier> GetAll()
        {
            return new List<IModifier>(_mods.Values);
        }

        public void Tick(float deltaTime, float timeNow, ModifierContext sharedCtx)
        {
            // Remove expired modifiers
            var toRemove = ListPool<string>.Get();
            foreach (var kv in _mods)
            {
                if (kv.Value.IsExpired(timeNow)) toRemove.Add(kv.Key);
            }
            foreach (var id in toRemove) _mods.Remove(id);
            ListPool<string>.Release(toRemove);
        }
    }

    /// <summary>
    /// 单位的技能书。
    /// </summary>
    public sealed class AbilityBook : IAbilityBook
    {
        private readonly Dictionary<string, IAbility> _map = new Dictionary<string, IAbility>(StringComparer.Ordinal);

        public void Learn(IAbility ability)
        {
            if (ability == null || string.IsNullOrEmpty(ability.Id)) return;
            _map[ability.Id] = ability;
        }

        public void Forget(string abilityId)
        {
            if (string.IsNullOrEmpty(abilityId)) return;
            _map.Remove(abilityId);
        }

        public bool Has(string abilityId)
        {
            return _map.ContainsKey(abilityId);
        }

        public IAbility Get(string abilityId)
        {
            _map.TryGetValue(abilityId, out var a);
            return a;
        }

        public IReadOnlyList<IAbility> GetAll()
        {
            return new List<IAbility>(_map.Values);
        }
    }

    /// <summary>
    /// 简单 List 对象池以减少 GC。
    /// </summary>
    internal static class ListPool<T>
    {
        private static readonly Stack<List<T>> _pool = new Stack<List<T>>();

        public static List<T> Get()
        {
            return _pool.Count > 0 ? _pool.Pop() : new List<T>();
        }

        public static void Release(List<T> list)
        {
            list.Clear();
            _pool.Push(list);
        }
    }
}


