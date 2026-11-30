namespace Kampai.Game
{
	public class DevicePrefs
	{
		[global::Newtonsoft.Json.JsonProperty("ConstructionNotif")]
		public bool ConstructionNotif = true;

		[global::Newtonsoft.Json.JsonProperty("BlackMarketNotif")]
		public bool BlackMarketNotif = true;

		[global::Newtonsoft.Json.JsonProperty("MinionsNotif")]
		public bool MinionsParadiseNotif = true;

		[global::Newtonsoft.Json.JsonProperty("BaseResourceNotif")]
		public bool BaseResourceNotif = true;

		[global::Newtonsoft.Json.JsonProperty("CraftingNotif")]
		public bool CraftingNotif = true;

		[global::Newtonsoft.Json.JsonProperty("EventNotif")]
		public bool EventNotif = true;

		[global::Newtonsoft.Json.JsonProperty("MarketPlaceNotif")]
		public bool MarketPlaceNotif = true;

		[global::Newtonsoft.Json.JsonProperty("SocialEventNotif")]
		public bool SocialEventNotif = true;

		[global::Newtonsoft.Json.JsonProperty("MusicVolume")]
		public float MusicVolume = 1f;

		[global::Newtonsoft.Json.JsonProperty("SFXVolume")]
		public float SFXVolume = 1f;

		[global::Newtonsoft.Json.JsonProperty("Language")]
		public string Language = string.Empty;

		[global::Newtonsoft.Json.JsonProperty("OfflineMode_Pref")]
		public bool OfflineMode_Pref = false;
		
		[global::Newtonsoft.Json.JsonProperty("NightMode_Pref")]
		public int NightMode_Pref = 1; // Default to Day (1)

		[global::Newtonsoft.Json.JsonProperty("TargetFPS_Pref")]
		public int TargetFPS_Pref = 120; // Default to 120 FPS

		[global::Newtonsoft.Json.JsonProperty("DisableShopPopups_Pref")]
		public bool DisableShopPopups_Pref = true;

		[global::Newtonsoft.Json.JsonProperty("CustomNightMusic_Pref")]
		public bool CustomNightMusic_Pref = true;
	}
}
