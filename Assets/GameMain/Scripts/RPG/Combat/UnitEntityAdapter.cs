//------------------------------------------------------------
// RPG 单位、AI 与网络钩子 - UnitEntityAdapter 独立脚本
//------------------------------------------------------------

using UnityEngine;
using UnityGameFramework.Runtime;

namespace StarForce.RPG.Combat
{
	/// <summary>
	/// 适配器：将 GF 的 Entity 绑定到 Unit。
	/// 挂到 Entity 上，并传入一个 UnitBase 初始化。
	/// </summary>
	public class UnitEntityAdapter : EntityLogic
	{
		public IUnit Unit { get; private set; }

		public void Initialize(IUnit unit)
		{
			Unit = unit;
		}

		protected override void OnShow(object userData)
		{
			base.OnShow(userData);
			// 这里可对接动画、移动等
		}

		protected override void OnUpdate(float elapseSeconds, float realElapseSeconds)
		{
			base.OnUpdate(elapseSeconds, realElapseSeconds);
		}
	}
}
