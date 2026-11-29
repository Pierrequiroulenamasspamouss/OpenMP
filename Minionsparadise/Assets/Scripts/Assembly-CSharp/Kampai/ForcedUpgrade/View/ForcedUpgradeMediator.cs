namespace Kampai.ForcedUpgrade.View
{
	public class ForcedUpgradeMediator : global::strange.extensions.mediation.impl.Mediator
	{
		public static string LatestVersion = string.Empty;

		public global::Kampai.Util.IKampaiLogger logger = global::Elevation.Logging.LogManager.GetClassLogger("ForcedUpgradeMediator") as global::Kampai.Util.IKampaiLogger;

		[Inject]
		public global::Kampai.ForcedUpgrade.View.ForcedUpgradeView view { get; set; }

		[Inject]
		public global::Kampai.Main.InitLocalizationServiceSignal initLocalizationServiceSignal { get; set; }

		[Inject]
		public global::Kampai.Main.ILocalizationService localizationService { get; set; }

		public override void OnRegister()
		{
			try
			{
				initLocalizationServiceSignal.Dispatch();
			}
			catch (global::System.Exception e)
			{
				logger.Warning("Localization init in ForcedUpgrade: " + e.Message);
			}

			string version = GetLatestConfigVersion();

			if (view.titleText != null)
			{
				view.titleText.text = "UPDATE AVAILABLE";
			}
			if (view.messageText != null)
			{
				view.messageText.text = string.Format("A new version of Minion Paradise is available. Please Update to version {0}", version);
			}
			if (view.buttonText != null)
			{
				view.buttonText.text = "UPDATE";
			}
			if (view.storeButton != null)
			{
				view.storeButton.ClickedSignal.AddListener(OnStoreClick);
			}
		}

		private string GetLatestConfigVersion()
		{
			if (!string.IsNullOrEmpty(LatestVersion))
			{
				return LatestVersion;
			}
			string savedVersion = global::UnityEngine.PlayerPrefs.GetString("LatestConfigVersion", string.Empty);
			if (!string.IsNullOrEmpty(savedVersion))
			{
				return savedVersion;
			}
			try
			{
				string configJson = global::Kampai.Util.OfflineModeUtility.LoadLocal(global::Kampai.Util.OfflineModeUtility.ConfigCachePath);
				if (!string.IsNullOrEmpty(configJson))
				{
					int idx = configJson.IndexOf("\"latestVersion\":");
					if (idx != -1)
					{
						int start = configJson.IndexOf('"', idx + 16);
						if (start != -1)
						{
							int end = configJson.IndexOf('"', start + 1);
							if (end != -1)
							{
								return configJson.Substring(start + 1, end - start - 1);
							}
						}
					}
				}
			}
			catch (global::System.Exception)
			{
			}
			return "2.0";
		}

		public override void OnRemove()
		{
			if (view.storeButton != null)
			{
				view.storeButton.ClickedSignal.RemoveListener(OnStoreClick);
			}
		}

		private void OnStoreClick()
		{
			logger.Debug("Redirecting to GitHub releases!");
			global::UnityEngine.Application.OpenURL("https://github.com/Pierrequiroulenamasspamouss/5-3-5p4-UP/releases");
		}
	}
}
