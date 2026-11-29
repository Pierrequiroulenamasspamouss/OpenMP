using UnityEngine;

namespace Kampai.Game
{
	/// <summary>
	/// Monitors app focus/pause events and resumes Discord login polling if the game
	/// missed the OAuth callback while backgrounded.
	/// Attach this to a persistent GameObject (e.g. the same one that hosts AppStartCompleteCommand context).
	/// Wire facebookService via the injection context or by assigning it after Init().
	/// </summary>
	public class DiscordLoginResumeMonitor : MonoBehaviour
	{
		public FacebookService facebookService;

		private void OnApplicationFocus(bool hasFocus)
		{
			if (hasFocus && facebookService != null)
			{
				facebookService.ResumePollingIfNeeded();
			}
		}

		private void OnApplicationPause(bool isPaused)
		{
			if (!isPaused && facebookService != null)
			{
				facebookService.ResumePollingIfNeeded();
			}
		}
	}
}
