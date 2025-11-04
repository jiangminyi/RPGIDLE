//------------------------------------------------------------
// RPG 施法时间线 - 统一的施法句柄与基础时间线
//------------------------------------------------------------

using System;
using UnityEngine;

namespace StarForce.RPG.Combat
{
    /// <summary>
    /// 最小实现的施法句柄。
    /// </summary>
    public sealed class CastHandle : ICastHandle
    {
        public bool IsActive { get; private set; }
        public event Action<ICastHandle> OnCompleted;
        public event Action<ICastHandle, InterruptType> OnInterrupted;

        private readonly Action _onTick;
        private readonly float _duration;
        private float _startTime;
        private bool _completed;

        public CastHandle(float duration, Action onTick)
        {
            _duration = Mathf.Max(0f, duration);
            _onTick = onTick;
        }

        public void Begin(float timeNow)
        {
            IsActive = true;
            _completed = false;
            _startTime = timeNow;
        }

        public void Update(float timeNow)
        {
            if (!IsActive || _completed) return;
            _onTick?.Invoke();
            if (timeNow - _startTime >= _duration)
            {
                _completed = true;
                IsActive = false;
                OnCompleted?.Invoke(this);
            }
        }

        public void Interrupt(InterruptType type)
        {
            if (!IsActive) return;
            IsActive = false;
            OnInterrupted?.Invoke(this, type);
        }
    }

        /// <summary>
        /// 简单的时间线驱动，支持瞬发与引导技能。
        /// 在真实项目中可对接动画事件与网络校验。
        /// </summary>
    public static class CastTimeline
    {
        public static ICastHandle StartInstant(Action impact, float timeNow)
        {
            var handle = new CastHandle(0f, impact);
            handle.Begin(timeNow);
            handle.Update(timeNow);
            return handle;
        }

        public static ICastHandle StartChannel(Action tick, float duration, float timeNow)
        {
            var handle = new CastHandle(duration, tick);
            handle.Begin(timeNow);
            return handle;
        }
    }
}


