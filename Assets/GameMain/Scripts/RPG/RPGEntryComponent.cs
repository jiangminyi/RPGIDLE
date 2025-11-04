//------------------------------------------------------------
// RPG 入口组件 - 挂在一个 GameObject（如启动场景）
// 如有需要可作为全局服务的注册中心。
//------------------------------------------------------------

using UnityEngine;
using StarForce.RPG.Combat;

namespace StarForce.RPG
{
    /// <summary>
    /// 可选的入口组件，用于承载 RPG 全局服务。
    /// 即使场景中没有引用也可安全存在。
    /// </summary>
    public sealed class RPGEntryComponent : MonoBehaviour
    {
        public static RPGEntryComponent Instance { get; private set; }

        public INetworkSnapshotProvider SnapshotProvider { get; private set; }
        [Tooltip("仅在特定场景启用多人子系统。")]
        public bool MultiplayerEnabled = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            SnapshotProvider = new BasicSnapshotProvider();
        }

        /// <summary>
        /// 运行时切换多人模式，可在特定场景调用。
        /// </summary>
        public void SetMultiplayerEnabled(bool enabled)
        {
            MultiplayerEnabled = enabled;
            // 在此挂接或拆除与网络相关的子系统。
        }
    }
}


