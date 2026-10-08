#if UNITY_ANDROID && !UNITY_EDITOR
using Kampai.Util;
using UnityEngine;

namespace Kampai.Util
{
	public class NativeAndroid : INativePlatform
	{
		private static readonly long APP_START_TIME = 0L;

		public string StaticConfig
		{
			get { return GetStreamingTextAsset("config"); }
		}

		public string BundleVersion
		{
			get { return global::UnityEngine.Application.version; }
		}

		public string BundleIdentifier
		{
			get { return global::UnityEngine.Application.identifier; }
		}

		public bool IsUserMusicPlaying()
		{
			return false;
		}

		public void LogError(string text)
		{
			global::UnityEngine.Debug.LogError(text);
		}

		public void LogWarning(string text)
		{
			global::UnityEngine.Debug.LogWarning(text);
		}

		public void LogInfo(string text)
		{
			global::UnityEngine.Debug.Log(text);
		}

		public void LogDebug(string text)
		{
			global::UnityEngine.Debug.Log(text);
		}

		public void LogVerbose(string text)
		{
			global::UnityEngine.Debug.Log(text);
		}

		public string GetFilePath()
		{
			return global::UnityEngine.Application.persistentDataPath + "/log-android.txt";
		}

		public string GetLastFilePath()
		{
			return global::UnityEngine.Application.persistentDataPath + "/log-android-last.txt";
		}

		public string GetLogFilesContent(int maxsize)
		{
			return string.Empty;
		}

		public uint GetMemoryUsage()
		{
			return 0u;
		}

		public void Crash()
		{
		}

		private static bool s_channelCreated = false;

		private static void EnsureNotificationChannel(global::UnityEngine.AndroidJavaObject context)
		{
			if (s_channelCreated || context == null) return;
			try
			{
				using (global::UnityEngine.AndroidJavaClass versionClass = new global::UnityEngine.AndroidJavaClass("android.os.Build$VERSION"))
				{
					int sdkInt = versionClass.GetStatic<int>("SDK_INT");
					if (sdkInt >= 26) // Android 8.0+ (Oreo, 10, 11, 12, 13, 14, 15, 16)
					{
						using (global::UnityEngine.AndroidJavaObject channel = new global::UnityEngine.AndroidJavaObject(
							"android.app.NotificationChannel",
							"game_notifications",
							"Minions Paradise Notifications",
							3)) // IMPORTANCE_DEFAULT
						{
							channel.Call("setDescription", "Minions Paradise Game Reminders & Updates");
							using (global::UnityEngine.AndroidJavaObject notifManager = context.Call<global::UnityEngine.AndroidJavaObject>("getSystemService", "notification"))
							{
								notifManager.Call("createNotificationChannel", channel);
							}
						}
					}
					if (sdkInt >= 33) // Android 13+ (Tiramisu, 14, 15, 16)
					{
						#if UNITY_2021_3_OR_NEWER || UNITY_6000_0_OR_NEWER
						if (!global::UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
						{
							global::UnityEngine.Android.Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
						}
						#else
						int check = context.Call<int>("checkSelfPermission", "android.permission.POST_NOTIFICATIONS");
						if (check != 0)
						{
							context.Call("requestPermissions", new string[] { "android.permission.POST_NOTIFICATIONS" }, 101);
						}
						#endif
					}
				}
				s_channelCreated = true;
			}
			catch (global::System.Exception ex)
			{
				global::UnityEngine.Debug.LogWarning("[NativeAndroid-U6] Notification channel init: " + ex.Message);
			}
		}

		public void ScheduleLocalNotification(string type, int secondsFromNow, string title, string text, string stackedTitle, string stackedText, string action, string sound, string launchImage, int badgeNumber)
		{
			try
			{
				using (global::UnityEngine.AndroidJavaClass unityPlayer = new global::UnityEngine.AndroidJavaClass("com.unity3d.player.UnityPlayer"))
				{
					using (global::UnityEngine.AndroidJavaObject currentActivity = unityPlayer.GetStatic<global::UnityEngine.AndroidJavaObject>("currentActivity"))
					{
						if (currentActivity == null) return;
						EnsureNotificationChannel(currentActivity);
						if (type == "__init_channel__") return;

						int notifId = string.IsNullOrEmpty(type) ? 1001 : global::System.Math.Abs(type.GetHashCode());
						using (global::UnityEngine.AndroidJavaObject notifManager = currentActivity.Call<global::UnityEngine.AndroidJavaObject>("getSystemService", "notification"))
						{
							using (global::UnityEngine.AndroidJavaObject builder = new global::UnityEngine.AndroidJavaObject("android.app.Notification$Builder", currentActivity, "game_notifications"))
							{
								builder.Call<global::UnityEngine.AndroidJavaObject>("setContentTitle", title ?? "Minions Paradise");
								builder.Call<global::UnityEngine.AndroidJavaObject>("setContentText", text ?? "");
								builder.Call<global::UnityEngine.AndroidJavaObject>("setAutoCancel", true);

								using (global::UnityEngine.AndroidJavaObject appInfo = currentActivity.Call<global::UnityEngine.AndroidJavaObject>("getApplicationInfo"))
								{
									int iconResId = appInfo.Get<int>("icon");
									if (iconResId <= 0) { iconResId = 17301651; } // android.R.drawable.sym_def_app_icon
									builder.Call<global::UnityEngine.AndroidJavaObject>("setSmallIcon", iconResId);
								}

								using (global::UnityEngine.AndroidJavaObject notification = builder.Call<global::UnityEngine.AndroidJavaObject>("build"))
								{
									notifManager.Call("notify", notifId, notification);
									global::UnityEngine.Debug.Log(string.Format("[NativeAndroid-U6] Local notification posted: {0} ({1})", title, type));
								}
							}
						}
					}
				}
			}
			catch (global::System.Exception ex)
			{
				global::UnityEngine.Debug.LogWarning("[NativeAndroid-U6] ScheduleLocalNotification failed: " + ex.Message);
			}
		}

		public void CancelLocalNotification(string type)
		{
			try
			{
				int notifId = string.IsNullOrEmpty(type) ? 1001 : global::System.Math.Abs(type.GetHashCode());
				using (global::UnityEngine.AndroidJavaClass unityPlayer = new global::UnityEngine.AndroidJavaClass("com.unity3d.player.UnityPlayer"))
				{
					using (global::UnityEngine.AndroidJavaObject currentActivity = unityPlayer.GetStatic<global::UnityEngine.AndroidJavaObject>("currentActivity"))
					{
						if (currentActivity == null) return;
						using (global::UnityEngine.AndroidJavaObject notifManager = currentActivity.Call<global::UnityEngine.AndroidJavaObject>("getSystemService", "notification"))
						{
							notifManager.Call("cancel", notifId);
							global::UnityEngine.Debug.Log(string.Format("[NativeAndroid-U6] Local notification cancelled: {0}", type));
						}
					}
				}
			}
			catch (global::System.Exception ex)
			{
				global::UnityEngine.Debug.LogWarning("[NativeAndroid-U6] CancelLocalNotification failed: " + ex.Message);
			}
		}

		public void CancelAllLocalNotifications()
		{
			try
			{
				using (global::UnityEngine.AndroidJavaClass unityPlayer = new global::UnityEngine.AndroidJavaClass("com.unity3d.player.UnityPlayer"))
				{
					using (global::UnityEngine.AndroidJavaObject currentActivity = unityPlayer.GetStatic<global::UnityEngine.AndroidJavaObject>("currentActivity"))
					{
						if (currentActivity == null) return;
						using (global::UnityEngine.AndroidJavaObject notifManager = currentActivity.Call<global::UnityEngine.AndroidJavaObject>("getSystemService", "notification"))
						{
							notifManager.Call("cancelAll");
							global::UnityEngine.Debug.Log("[NativeAndroid-U6] All local notifications cancelled");
						}
					}
				}
			}
			catch (global::System.Exception ex)
			{
				global::UnityEngine.Debug.LogWarning("[NativeAndroid-U6] CancelAllLocalNotifications failed: " + ex.Message);
			}
		}

		public string GetDeviceLanguage()
		{
			return global::UnityEngine.Application.systemLanguage.ToString();
		}

		public bool AutorotationIsOSAllowed()
		{
			return true;
		}

		public bool GetBackupFlag(string path)
		{
			return false;
		}

		public void SetBackupFlag(string path, bool shouldBackup)
		{
		}

		public void AndroidFileLog(string text)
		{
		}

		public void CloseFileLog()
		{
		}

		public int GetAndroidOSVersion()
		{
			return 29;
		}

		public string GetPersistentDataPath()
		{
			return global::UnityEngine.Application.persistentDataPath;
		}

		public ulong GetAvailableStorage(string path)
		{
			return 1024uL * 1024uL * 1024uL;
		}

		public bool CanShowNetworkSettings()
		{
			return false;
		}

		public void OpenNetworkSettings()
		{
		}

		public byte[] GetStreamingAsset(string path)
		{
			return null;
		}

		public string GetStreamingTextAsset(string path)
		{
			if (path.EndsWith(".json"))
			{
				path = path.Substring(0, path.Length - 5);
			}
			global::UnityEngine.TextAsset textAsset = global::UnityEngine.Resources.Load<global::UnityEngine.TextAsset>(path);
			if (textAsset != null)
			{
				return textAsset.text.Trim();
			}
			global::UnityEngine.Debug.LogError("NativeAndroid: Failed to load streaming asset " + path + " from Resources");
			return string.Empty;
		}

		public void Exit()
		{
			global::UnityEngine.Application.Quit();
		}

		public bool AreNotificationsEnabled()
		{
			return true;
		}

		public string GetDeviceHardwareModel()
		{
			return global::UnityEngine.SystemInfo.deviceModel;
		}

		public long GetAppStartupTime()
		{
			return APP_START_TIME;
		}

		public void OpenAppStoreLink(string appId)
		{
		}

		public bool IsAppInstalled(string appIdURL)
		{
			return false;
		}

		public void LaunchApp(string appId)
		{
		}

		public bool CanOpenURL(string URL)
		{
			return true;
		}

		public void OpenURL(string URL)
		{
			global::UnityEngine.Application.OpenURL(URL);
		}
	}
}
#endif
