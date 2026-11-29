namespace Kampai.Util
{
	public class DeviceCapabilities
	{
		private static bool isTablet;

		public global::Kampai.Util.TargetPerformance GetTargetPerformance(global::Kampai.Util.IKampaiLogger logger, global::UnityEngine.RuntimePlatform platform, global::Kampai.Util.DeviceInformation info)
		{
			if (platform == global::UnityEngine.RuntimePlatform.WindowsPlayer || platform == global::UnityEngine.RuntimePlatform.WindowsEditor || platform == global::UnityEngine.RuntimePlatform.OSXPlayer || platform == global::UnityEngine.RuntimePlatform.OSXEditor)
			{
				return global::Kampai.Util.TargetPerformance.HIGH;
			}
			global::System.Collections.Generic.List<global::Kampai.Util.IDeviceInspector> list = new global::System.Collections.Generic.List<global::Kampai.Util.IDeviceInspector>();
			list.Add(new global::Kampai.Util.AndroidDeviceInspector());
			list.Add(new global::Kampai.Util.IOSDeviceInspector(logger));
			list.Add(new global::Kampai.Util.EditorDeviceInspector());
			global::System.Collections.Generic.List<global::Kampai.Util.IDeviceInspector> list2 = list;
			foreach (global::Kampai.Util.IDeviceInspector item in list2)
			{
				if (item.IsSupported(platform))
				{
					return item.CaluclateTargetPerformance(info);
				}
			}
			logger.Log(global::Kampai.Util.KampaiLogLevel.Info, "Unknown platform {0}; defaulting to low LOD", platform.ToString());
			return global::Kampai.Util.TargetPerformance.LOW;
		}

		public int GetTargetFrameRate(global::Kampai.Util.IKampaiLogger logger, global::UnityEngine.RuntimePlatform platform, global::Kampai.Util.DeviceInformation info)
		{
			if (platform == global::UnityEngine.RuntimePlatform.WindowsPlayer || platform == global::UnityEngine.RuntimePlatform.WindowsEditor || platform == global::UnityEngine.RuntimePlatform.OSXPlayer || platform == global::UnityEngine.RuntimePlatform.OSXEditor)
			{
				return 120;
			}
			global::System.Collections.Generic.List<global::Kampai.Util.IDeviceInspector> list = new global::System.Collections.Generic.List<global::Kampai.Util.IDeviceInspector>();
			list.Add(new global::Kampai.Util.AndroidDeviceInspector());
			list.Add(new global::Kampai.Util.IOSDeviceInspector(logger));
			list.Add(new global::Kampai.Util.EditorDeviceInspector());
			global::System.Collections.Generic.List<global::Kampai.Util.IDeviceInspector> list2 = list;
			foreach (global::Kampai.Util.IDeviceInspector item in list2)
			{
				if (item.IsSupported(platform))
				{
					return item.GetTargetFrameRate(info);
				}
			}
			logger.Log(global::Kampai.Util.KampaiLogLevel.Info, "Unknown platform {0}; defaulting to 120 FPS", platform.ToString());
			return 120;
		}

		public static bool IsTablet()
		{
			return isTablet;
		}

		public static void Initialize()
		{
			float num = 6f;
			float num2 = global::UnityEngine.Mathf.Sqrt(global::UnityEngine.Screen.width * global::UnityEngine.Screen.width + global::UnityEngine.Screen.height * global::UnityEngine.Screen.height);
			float num3 = num2 / global::UnityEngine.Screen.dpi;
			if (num3 > num)
			{
				isTablet = true;
			}
			else
			{
				isTablet = false;
			}
		}
	}
}
