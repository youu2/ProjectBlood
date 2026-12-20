using UnityEngine;
using QFramework;

namespace ProjectBlood
{
	public partial class InGameUIControler : ViewController
	{
		void Start()
		{
			UIKit.OpenPanel<UIGamePanel>();
		}

		private bool quitting;

		private void OnApplicationQuit() => quitting = true;

		private void OnDestroy()
		{
			// 退出 Play 时 UIKit 可能已销毁，调用单例会重新生成 UIRoot。
			if (!quitting) UIKit.ClosePanel<UIGamePanel>();
		}
	}
}
