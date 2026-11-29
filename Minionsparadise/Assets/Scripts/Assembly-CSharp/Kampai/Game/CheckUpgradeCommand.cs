namespace Kampai.Game
{
	public class CheckUpgradeCommand : global::strange.extensions.command.impl.Command
	{
		public global::Kampai.Util.IKampaiLogger logger = global::Elevation.Logging.LogManager.GetClassLogger("CheckUpgradeCommand") as global::Kampai.Util.IKampaiLogger;

		[Inject]
		public global::Kampai.Game.IConfigurationsService configService { get; set; }

		[Inject]
		public global::Kampai.Game.IUserSessionService userSessionService { get; set; }

		[Inject]
		public global::Kampai.UI.View.ShowClientUpgradeDialogSignal showClientUpgradeDialogSignal { get; set; }

		[Inject]
		public global::Kampai.UI.View.ShowForcedClientUpgradeScreenSignal showForcedClientUpgradeScreenSignal { get; set; }

		[Inject]
		public global::Kampai.Util.IClientVersion clientVersionService { get; set; }

		public override void Execute()
		{
			global::Kampai.Game.ConfigurationDefinition configurations = configService.GetConfigurations();
			string clientVersion = clientVersionService.GetClientVersion();
			logger.Info("CheckUpgradeCommand for '{0}'", clientVersion);
			if (configurations == null)
			{
				logger.Warning("CheckUpgradeCommand: ConfigurationDefinition is null");
				return;
			}
			string serverUrl = global::Kampai.Util.GameConstants.StaticConfig.SERVER_URL ?? string.Empty;
			string envType = serverUrl.Contains("localhost") ? "LOCAL" : "PROD";
			string serverVersion = !string.IsNullOrEmpty(configurations.latestVersion) ? configurations.latestVersion : configurations.minimumVersion.ToString();

			global::UnityEngine.Debug.LogError(string.Format("<color=yellow>[VERSION CHECK]</color> Server Version: <b>{0}</b> | Environment: <b>{1}</b> | Client Version: <b>{2}</b> | Server URL: <b>{3}</b>",
				serverVersion, envType, clientVersion ?? "UNKNOWN", serverUrl));
			logger.Error("[VERSION CHECK] Server Version: '{0}', Environment: '{1}', Client Version: '{2}', Server URL: '{3}'",
				serverVersion, envType, clientVersion ?? "UNKNOWN", serverUrl);

			if (clientVersion == null)
			{
				logger.Info("CheckUpgradeCommand: Client version is null");
			}
			if (configurations.isAllowed)
			{
				logger.Log(global::Kampai.Util.KampaiLogLevel.Info, "CheckUpgradeCommand: This client version is allowed... carry on");
			}
			else if (configurations.isNudgeAllowed)
			{
				logger.Info("CheckUpgradeCommand: Client version is a nudge upgrade version...");
				int num = configurations.nudgeUpgradePercentage;
				if (num == 0)
				{
					num = 100;
				}
				global::Kampai.Game.UserSession userSession = userSessionService.UserSession;
				if (userSession != null)
				{
					string s = userSession.UserID.Substring(userSession.UserID.Length - 2, 2);
					int result = 0;
					if (!int.TryParse(s, out result))
					{
						result = 0;
					}
					if (result <= num)
					{
						logger.Log(global::Kampai.Util.KampaiLogLevel.Info, "CheckUpgradeCommand: Going to Nudge player to update");
						showClientUpgradeDialogSignal.Dispatch();
					}
				}
			}
			else
			{
				logger.Log(global::Kampai.Util.KampaiLogLevel.Info, "CheckUpgradeCommand: Going to force client to upgrade");
				global::Kampai.ForcedUpgrade.View.ForcedUpgradeMediator.LatestVersion = serverVersion;
				global::UnityEngine.PlayerPrefs.SetString("LatestConfigVersion", serverVersion);
				global::UnityEngine.PlayerPrefs.Save();
				showForcedClientUpgradeScreenSignal.Dispatch();
			}
		}
	}
}
