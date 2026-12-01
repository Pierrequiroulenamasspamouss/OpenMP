using System.Collections.Generic;
using Kampai.Game;
using Kampai.Main;
using Kampai.Util;
using strange.extensions.mediation.impl;
using UnityEngine;
using UnityEngine.UI;

namespace Kampai.UI.View
{
	public class ModsPanelMediator : Mediator
	{
		[Inject]
		public ModsPanelView view { get; set; }

		[Inject]
		public ILocalizationService localService { get; set; }

		[Inject]
		public IDevicePrefsService prefs { get; set; }

		[Inject]
		public SaveDevicePrefsSignal saveDevicePrefsSignal { get; set; }

		[Inject]
		public LanguageChangedSignal languageChangedSignal { get; set; }

		[Inject]
		public IConfigurationsService configurationsService { get; set; }

		[Inject]
		public PlayGlobalSoundFXSignal soundFXSignal { get; set; }

		[Inject]
		public IGlobalChatService chatService { get; set; }

		[Inject]
		public GlobalChatUpdateSignal chatUpdateSignal { get; set; }

		[Inject]
		public GlobalChatErrorSignal chatErrorSignal { get; set; }

		[Inject]
		public PopupMessageSignal popupMessageSignal { get; set; }
		
		[Inject]
		public LoadDefinitionForUISignal loadDefSignal { get; set; }
		
		[Inject]
		public ClearStoreTabsSignal clearTabsSignal { get; set; }

		[Inject]
		public IRoutineRunner routineRunner { get; set; }

		[Inject]
		public IUserSessionService userSessionService { get; set; }

		[Inject(global::Kampai.Game.GameElement.CONTEXT)]
		public global::strange.extensions.context.api.ICrossContextCapable gameContext { get; set; }

		[Inject]
		public global::Kampai.Game.IPlayerService playerService { get; set; }

		[Inject]
		public global::Kampai.Game.IDefinitionService definitionService { get; set; }

		[Inject]
		public global::Kampai.Game.ScheduleNotificationSignal notificationSignal { get; set; }

		private class ModActionItem
		{
			public string id;
			public System.Func<string> getLabel;
			public System.Action onClick;
			public Text textComponent;
		}

		private List<ModActionItem> m_modActionItems = new List<ModActionItem>();
		private Text m_statusText;

		private static readonly string[] ALL_LANGUAGES = new string[] { "en", "fr", "de", "es", "it", "pt", "nl", "ko", "ru", "ja", "zh-cn", "zh-tw", "tr", "id", "lolcat", "minion" };

		private List<string> m_availableLanguages;
		private HashSet<string> m_renderedTimestamps = new HashSet<string>();
		private Dictionary<string, GameObject> m_pendingMessages = new Dictionary<string, GameObject>();
		
		private float m_lastClickTime = 0f;
		private const float CLICK_DEBOUNCE = 0.2f;

		public override void OnRegister()
		{
			Debug.Log("[ModsMediator] Registering Mods Panel Logic...");

			m_availableLanguages = new List<string>(ALL_LANGUAGES);
			if (configurationsService.GetConfigurations() == null || !configurationsService.GetConfigurations().AprilsFool)
			{
				m_availableLanguages.Remove("lolcat");
				m_availableLanguages.Remove("minion");
			}

			BindButton(view.languageButton);
			BindButton(view.nightToggleButton);
			BindButton(view.offlineToggleButton);

			if (view.languageButton != null)
			{
				view.languageButton.ClickedSignal.AddListener(OnLanguageButtonClicked);
			}

			if (view.nightToggleButton != null)
			{
				view.nightToggleButton.ClickedSignal.AddListener(OnNightToggleClicked);
			}
			
			if (view.offlineToggleButton != null)
			{
				view.offlineToggleButton.ClickedSignal.AddListener(OnOfflineToggleClicked);
			}

			BuildProceduralButtons();
			UpdateModButtonLabels();
			languageChangedSignal.AddListener(UpdateModButtonLabels);
			if (routineRunner != null)
			{
				routineRunner.StartCoroutine(DelayUpdateLabels());
			}

			EnsureChatLayout();

			if (view.sendButton != null)
			{
				view.sendButton.ClickedSignal.AddListener(OnSendClicked);
			}

			chatUpdateSignal.AddListener(OnChatUpdated);
			chatErrorSignal.AddListener(OnChatError);

			chatService.StartPolling();
			OnChatUpdated(chatService.GetCachedMessages());
		}

		private void BindButton(ButtonView bv)
		{
			if (bv == null) return;
			Button btn = bv.GetComponent<Button>();
			if (btn != null)
			{
				Debug.Log(string.Format("[ModsMediator] Programmatically binding onClick for {0}", bv.name));
				btn.onClick.RemoveAllListeners();
				btn.onClick.AddListener(bv.OnClickEvent);
			}
			else
			{
				Debug.LogWarning(string.Format("[ModsMediator] {0} is missing a native Button component!", bv.name));
			}
		}

		public override void OnRemove()
		{
			if (view.languageButton != null)
			{
				view.languageButton.ClickedSignal.RemoveListener(OnLanguageButtonClicked);
			}

			if (view.nightToggleButton != null)
			{
				view.nightToggleButton.ClickedSignal.RemoveListener(OnNightToggleClicked);
			}
			
			if (view.offlineToggleButton != null)
			{
				view.offlineToggleButton.ClickedSignal.RemoveListener(OnOfflineToggleClicked);
			}

			if (view.sendButton != null)
			{
				view.sendButton.ClickedSignal.RemoveListener(OnSendClicked);
			}

			languageChangedSignal.RemoveListener(UpdateModButtonLabels);
			chatUpdateSignal.RemoveListener(OnChatUpdated);
			chatErrorSignal.RemoveListener(OnChatError);
			
			chatService.StopPolling();
		}

		private global::System.Collections.IEnumerator DelayUpdateLabels()
		{
			yield return null;
			UpdateModButtonLabels();
			yield return new global::UnityEngine.WaitForSeconds(0.1f);
			UpdateModButtonLabels();
		}

		private void UpdateLanguageText()
		{
			if (view.languageText != null)
			{
				view.languageText.text = localService.GetLanguage().ToUpper();
			}
		}

		private void OnLanguageButtonClicked()
		{
			if (Time.time - m_lastClickTime < CLICK_DEBOUNCE) return;
			m_lastClickTime = Time.time;

			Debug.Log("[ModsMediator] Language Button Clicked!");
			string language = prefs.GetDevicePrefs().Language;
			if (string.IsNullOrEmpty(language))
			{
				language = Native.GetDeviceLanguage();
			}
			language = language.ToLower();
			int num = m_availableLanguages.IndexOf(language);
			if (num == -1)
			{
				num = 0;
			}
			num = (num + 1) % m_availableLanguages.Count;
			string nextLang = m_availableLanguages[num];
			
			Debug.Log(string.Format("[ModsMediator] Switching language from {0} to {1}", language, nextLang));
			
			prefs.GetDevicePrefs().Language = nextLang;
			saveDevicePrefsSignal.Dispatch();
			localService.Initialize(nextLang);
			localService.Update();
			UpdateLanguageText();
			UpdateModButtonLabels();
			
			// Refresh Build Shop Tabs
			clearTabsSignal.Dispatch();
			loadDefSignal.Dispatch();
			
			languageChangedSignal.Dispatch();
			soundFXSignal.Dispatch("Play_minion_confirm_select_01");
		}

		private void OnNightToggleClicked()
		{
			if (Time.time - m_lastClickTime < CLICK_DEBOUNCE) return;
			m_lastClickTime = Time.time;

			Debug.Log("[ModsMediator] Night Toggle Clicked!");
			DayNightCycleManager manager = Object.FindObjectOfType<DayNightCycleManager>();
			if (manager != null)
			{
				manager.CycleNightMode();
				UpdateNightToggleText();
				UpdateModButtonLabels();
				Debug.Log(string.Format("[ModsMediator] Night mode now: {0}", manager.GetCurrentMode()));
				soundFXSignal.Dispatch("Play_minion_confirm_select_02");
			}
			else
			{
				Debug.LogError("[ModsMediator] Could not find DayNightCycleManager in scene!");
			}
		}

		private void UpdateNightToggleText()
		{
			if (view.nightToggleText != null)
			{
				DayNightCycleManager manager = Object.FindObjectOfType<DayNightCycleManager>();
				if (manager != null)
				{
					view.nightToggleText.text = "MODE: " + manager.GetCurrentMode().ToString();
				}
				else
				{
					view.nightToggleText.text = "NIGHT: NO MGR";
				}
			}
		}

		private void OnOfflineToggleClicked()
		{
			if (Time.time - m_lastClickTime < CLICK_DEBOUNCE) return;
			m_lastClickTime = Time.time;

			DevicePrefs devicePrefs = prefs.GetDevicePrefs();
			devicePrefs.OfflineMode_Pref = !devicePrefs.OfflineMode_Pref;
			saveDevicePrefsSignal.Dispatch();
			UpdateOfflineToggleText();
			UpdateModButtonLabels();
			soundFXSignal.Dispatch("Play_minion_confirm_select_01");
			Debug.Log(string.Format("[ModsMediator] Offline Preference toggled to: {0}", devicePrefs.OfflineMode_Pref));
		}

		private void UpdateOfflineToggleText()
		{
			bool offlinePref = prefs.GetDevicePrefs().OfflineMode_Pref;
			string newText = "DEFAULT: " + (offlinePref ? "OFFLINE" : "ONLINE");
			
			if (view.offlineToggleText != null)
			{
				view.offlineToggleText.text = newText;
			}
		}

		private void BuildProceduralButtons()
		{
			Transform container = view.buttonsContainer;
			if (container == null && view.modsScrollRect != null)
			{
				container = view.modsScrollRect.content;
			}
			if (container == null && view.languageButton != null)
			{
				container = view.languageButton.transform.parent;
			}
			if (container == null) return;

			GameObject template = view.buttonPrefab;
			if (template == null && view.languageButton != null)
			{
				template = view.languageButton.gameObject;
			}

			if (template != null)
			{
				RectTransform templateRect = template.GetComponent<RectTransform>();

				// Clean up any previously instantiated procedural buttons or status banner
				for (int c = container.childCount - 1; c >= 0; c--)
				{
					Transform child = container.GetChild(c);
					if (child != null && (child.name.StartsWith("ProcBtn_") || child.name == "ProcStatus_OnlineInfo"))
					{
						Object.Destroy(child.gameObject);
					}
				}

				m_modActionItems.Clear();
				m_modActionItems.Add(new ModActionItem { id = "lang", getLabel = GetLanguageButtonLabel, onClick = OnLanguageButtonClicked });
				m_modActionItems.Add(new ModActionItem { id = "night", getLabel = GetNightModeButtonLabel, onClick = OnNightToggleClicked });
				m_modActionItems.Add(new ModActionItem { id = "night_music", getLabel = GetNightMusicButtonLabel, onClick = OnNightMusicClicked });
				m_modActionItems.Add(new ModActionItem { id = "offline", getLabel = GetOfflineModeButtonLabel, onClick = OnOfflineToggleClicked });
				m_modActionItems.Add(new ModActionItem { id = "shop_popups", getLabel = GetShopPopupsButtonLabel, onClick = OnShopPopupsClicked });
				m_modActionItems.Add(new ModActionItem { id = "fps", getLabel = GetFPSButtonLabel, onClick = OnFPSToggleClicked });
				m_modActionItems.Add(new ModActionItem { id = "xmas", getLabel = GetChristmasEventButtonLabel, onClick = OnChristmasEventClicked });
				m_modActionItems.Add(new ModActionItem { id = "buildings", getLabel = GetLimitedBuildingsButtonLabel, onClick = OnLimitedBuildingsClicked });
				m_modActionItems.Add(new ModActionItem { id = "minion", getLabel = delegate { return "CLAIM XMAS MINION"; }, onClick = OnChristmasMinionClicked });
				m_modActionItems.Add(new ModActionItem { id = "notif", getLabel = delegate { return "TEST NOTIF (5s)"; }, onClick = OnTestNotificationClicked });
				m_modActionItems.Add(new ModActionItem { id = "reload", getLabel = delegate { return "RELOAD GAME"; }, onClick = OnReloadGameClicked });

				float btnWidth = 244f;
				float btnHeight = 52f;
				if (templateRect != null)
				{
					if (templateRect.rect.width > 20f) btnWidth = templateRect.rect.width;
					if (templateRect.rect.height > 10f) btnHeight = templateRect.rect.height;
				}

				Vector3 localScale = template.transform.localScale;
				float scaleY = (localScale.y > 0.01f) ? localScale.y : 0.5f;
				float visualHeight = btnHeight * scaleY;
				float spacing = 8f;
				float step = visualHeight + spacing;
				float statusHeight = CreateStatusBanner(container, template, btnWidth * (localScale.x > 0.01f ? localScale.x : 1f));
				float topMargin = 10f + statusHeight;

				for (int i = 0; i < m_modActionItems.Count; i++)
				{
					ModActionItem item = m_modActionItems[i];
					GameObject btnObj = Object.Instantiate(template) as GameObject;
					if (btnObj != null && container != null)
					{
						btnObj.transform.SetParent(container, false);
					}
					btnObj.name = "ProcBtn_" + item.id;
					btnObj.SetActive(true);

					RectTransform rt = btnObj.GetComponent<RectTransform>();
					if (rt != null)
					{
						rt.anchorMin = new Vector2(0.5f, 1f);
						rt.anchorMax = new Vector2(0.5f, 1f);
						rt.pivot = new Vector2(0.5f, 0.5f);
						rt.localScale = localScale;
						rt.sizeDelta = new Vector2(btnWidth, btnHeight);

						float yPos = -(topMargin + (i * step) + (visualHeight * 0.5f));
						rt.anchoredPosition = new Vector2(0f, yPos);
					}

					LocalizeView[] locViews = btnObj.GetComponentsInChildren<LocalizeView>(true);
					for (int lv = 0; lv < locViews.Length; lv++)
					{
						locViews[lv].enabled = false;
						Object.Destroy(locViews[lv]);
					}

					Text txt = btnObj.GetComponentInChildren<Text>();
					if (txt != null)
					{
						txt.text = item.getLabel();
						item.textComponent = txt;
					}

					Button btn = btnObj.GetComponent<Button>();
					if (btn == null)
					{
						btn = btnObj.AddComponent<Button>();
					}
					btn.onClick.RemoveAllListeners();
					ModActionItem captured = item;
					btn.onClick.AddListener(delegate { captured.onClick(); });

					ButtonView bv = btnObj.GetComponent<ButtonView>();
					if (bv != null)
					{
						bv.ClickedSignal = new global::strange.extensions.signal.impl.Signal();
						bv.ClickedSignal.AddListener(delegate { captured.onClick(); });
					}
				}

				// Hide static buttons now that clones are instantiated
				if (view.languageButton != null)
				{
					view.languageButton.gameObject.SetActive(false);
				}
				if (view.nightToggleButton != null)
				{
					view.nightToggleButton.gameObject.SetActive(false);
				}
				if (view.offlineToggleButton != null)
				{
					view.offlineToggleButton.gameObject.SetActive(false);
				}

				float totalHeight = topMargin + (m_modActionItems.Count * step) + 20f;
				RectTransform containerRect = container.GetComponent<RectTransform>();
				if (containerRect != null)
				{
					containerRect.sizeDelta = new Vector2(containerRect.sizeDelta.x, Mathf.Max(300f, totalHeight));
				}
			}
		}

		private void UpdateModButtonLabels()
		{
			foreach (ModActionItem item in m_modActionItems)
			{
				if (item.textComponent != null && item.getLabel != null)
				{
					item.textComponent.text = item.getLabel();
				}
			}
			UpdateLanguageText();
			UpdateNightToggleText();
			UpdateOfflineToggleText();
			UpdateStatusText();
		}

		private float CreateStatusBanner(Transform container, GameObject template, float width)
		{
			float height = 24f;
			GameObject statusObj = new GameObject("ProcStatus_OnlineInfo");
			statusObj.transform.SetParent(container, false);
			RectTransform rt = statusObj.AddComponent<RectTransform>();
			rt.anchorMin = new Vector2(0.5f, 1f);
			rt.anchorMax = new Vector2(0.5f, 1f);
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.sizeDelta = new Vector2(Mathf.Max(200f, width), height);
			rt.anchoredPosition = new Vector2(0f, -6f - (height * 0.5f));

			m_statusText = statusObj.AddComponent<Text>();
			Text templateText = (template != null) ? template.GetComponentInChildren<Text>() : null;
#if UNITY_2022_1_OR_NEWER
			Font fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
			Font fallbackFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
			m_statusText.font = (templateText != null && templateText.font != null) ? templateText.font : fallbackFont;
			m_statusText.fontSize = 14;
			m_statusText.fontStyle = FontStyle.Bold;
			m_statusText.alignment = TextAnchor.MiddleCenter;
			m_statusText.horizontalOverflow = HorizontalWrapMode.Overflow;
			m_statusText.verticalOverflow = VerticalWrapMode.Overflow;
			UpdateStatusText();
			return height + 8f;
		}

		private void UpdateStatusText()
		{
			if (m_statusText == null) return;
			bool isOffline = userSessionService != null && userSessionService.IsOffline;
			if (isOffline)
			{
				m_statusText.text = "OFFLINE";
				m_statusText.color = new Color(0.95f, 0.3f, 0.3f, 1f);
			}
			else
			{
				m_statusText.text = "ONLINE";
				m_statusText.color = new Color(0.2f, 0.85f, 0.35f, 1f);
			}
		}

		private string GetLanguageButtonLabel()
		{
			return "LANG: " + localService.GetLanguage().ToUpper();
		}

		private string GetNightModeButtonLabel()
		{
			DayNightCycleManager manager = Object.FindObjectOfType<DayNightCycleManager>();
			return "MODE: " + ((manager != null) ? manager.GetCurrentMode().ToString() : "DAY");
		}

		private string GetOfflineModeButtonLabel()
		{
			bool offline = prefs.GetDevicePrefs().OfflineMode_Pref;
			return "DEFAULT: " + (offline ? "OFFLINE" : "ONLINE");
		}

		private string GetShopPopupsButtonLabel()
		{
			bool disabled = prefs != null && prefs.GetDevicePrefs() != null && prefs.GetDevicePrefs().DisableShopPopups_Pref;
			return "SHOP POPUPS: " + (disabled ? "OFF" : "ON");
		}

		private void OnShopPopupsClicked()
		{
			if (Time.time - m_lastClickTime < CLICK_DEBOUNCE) return;
			m_lastClickTime = Time.time;

			DevicePrefs devicePrefs = prefs.GetDevicePrefs();
			devicePrefs.DisableShopPopups_Pref = !devicePrefs.DisableShopPopups_Pref;
			saveDevicePrefsSignal.Dispatch();
			UpdateModButtonLabels();
			soundFXSignal.Dispatch("Play_minion_confirm_select_01");
		}

		private string GetNightMusicButtonLabel()
		{
			bool custom = prefs != null && prefs.GetDevicePrefs() != null && prefs.GetDevicePrefs().CustomNightMusic_Pref;
			return "NIGHT MUSIC: " + (custom ? "CUSTOM" : "DEFAULT");
		}

		private void OnNightMusicClicked()
		{
			if (Time.time - m_lastClickTime < CLICK_DEBOUNCE) return;
			m_lastClickTime = Time.time;

			DevicePrefs devicePrefs = prefs.GetDevicePrefs();
			devicePrefs.CustomNightMusic_Pref = !devicePrefs.CustomNightMusic_Pref;
			saveDevicePrefsSignal.Dispatch();
			UpdateModButtonLabels();
			soundFXSignal.Dispatch("Play_minion_confirm_select_01");
		}

		private string GetFPSButtonLabel()
		{
			int fps = 120;
			if (prefs != null && prefs.GetDevicePrefs() != null)
			{
				int saved = prefs.GetDevicePrefs().TargetFPS_Pref;
				if (saved != 0)
				{
					fps = saved;
				}
			}
			return "MAX FPS: " + ((fps == -1) ? "UNCAPPED" : fps.ToString());
		}

		private void OnFPSToggleClicked()
		{
			if (Time.time - m_lastClickTime < CLICK_DEBOUNCE) return;
			m_lastClickTime = Time.time;

			int currentFps = 120;
			if (prefs != null && prefs.GetDevicePrefs() != null)
			{
				int saved = prefs.GetDevicePrefs().TargetFPS_Pref;
				if (saved != 0)
				{
					currentFps = saved;
				}
			}

			int nextFps = 120;
			if (currentFps == 120)
			{
				nextFps = 60;
			}
			else if (currentFps == 60)
			{
				nextFps = 30;
			}
			else
			{
				nextFps = 120;
			}

			if (prefs != null && prefs.GetDevicePrefs() != null)
			{
				prefs.GetDevicePrefs().TargetFPS_Pref = nextFps;
				saveDevicePrefsSignal.Dispatch();
			}

			QualitySettings.vSyncCount = 0;
			Application.targetFrameRate = nextFps;

			UpdateModButtonLabels();
			soundFXSignal.Dispatch("Play_minion_confirm_select_01");
			Debug.Log(string.Format("[ModsMediator] Target FPS set to: {0}", nextFps));
		}

		private bool IsChristmasEventActive()
		{
			bool isOffline = userSessionService != null && userSessionService.IsOffline;
			if (!isOffline && playerService != null)
			{
				global::Kampai.Game.SpecialEventItem ev = playerService.GetFirstInstanceByDefinitionId<global::Kampai.Game.SpecialEventItem>(110000);
				if (ev != null)
				{
					return !ev.HasEnded;
				}
			}
			return PlayerPrefs.GetInt("xmas_event_override", 0) == 1;
		}

		private string GetChristmasEventButtonLabel()
		{
			return "XMAS EVENT: " + (IsChristmasEventActive() ? "ON" : "OFF");
		}

		private string GetLimitedBuildingsButtonLabel()
		{
			bool active = PlayerPrefs.GetInt("limited_buildings_override", 0) == 1;
			return "EVENT BUILDINGS: " + (active ? "ON" : "OFF");
		}

		private void OnChristmasEventClicked()
		{
			if (Time.time - m_lastClickTime < CLICK_DEBOUNCE) return;
			m_lastClickTime = Time.time;

			bool current = IsChristmasEventActive();
			bool newVal = !current;
			PlayerPrefs.SetInt("xmas_event_override", newVal ? 1 : 0);
			PlayerPrefs.Save();

			if (playerService != null)
			{
				global::Kampai.Game.SpecialEventItem ev = playerService.GetFirstInstanceByDefinitionId<global::Kampai.Game.SpecialEventItem>(110000);
				if (ev != null)
				{
					ev.HasEnded = !newVal;
				}
			}

			soundFXSignal.Dispatch("Play_minion_confirm_select_01");
			UpdateModButtonLabels();

			string uid = (userSessionService != null && userSessionService.UserSession != null) ? userSessionService.UserSession.UserID : "1000000000";
			CallDashboardApi("/api/dashboard/set_christmas_event", string.Format("{{\"uid\":\"{0}\",\"enabled\":{1}}}", uid, newVal ? 1 : 0));

			if (gameContext != null && definitionService != null)
			{
				global::Kampai.Game.SpecialEventItemDefinition def = definitionService.Get<global::Kampai.Game.SpecialEventItemDefinition>(110000);
				if (def != null)
				{
					if (newVal)
					{
						global::Kampai.Game.RestoreSpecialEventSignal restoreSignal = gameContext.injectionBinder.GetInstance<global::Kampai.Game.RestoreSpecialEventSignal>();
						if (restoreSignal != null)
						{
							restoreSignal.Dispatch(def);
						}
					}
					else
					{
						global::Kampai.Game.EndSpecialEventSignal endSignal = gameContext.injectionBinder.GetInstance<global::Kampai.Game.EndSpecialEventSignal>();
						if (endSignal != null)
						{
							endSignal.Dispatch(def);
						}
					}
				}
			}

			popupMessageSignal.Dispatch("Christmas event " + (newVal ? "activated!" : "deactivated!"), PopupMessageType.NORMAL);
		}

		private void OnLimitedBuildingsClicked()
		{
			if (Time.time - m_lastClickTime < CLICK_DEBOUNCE) return;
			m_lastClickTime = Time.time;

			bool current = PlayerPrefs.GetInt("limited_buildings_override", 0) == 1;
			bool newVal = !current;
			PlayerPrefs.SetInt("limited_buildings_override", newVal ? 1 : 0);
			PlayerPrefs.Save();

			soundFXSignal.Dispatch("Play_minion_confirm_select_01");
			UpdateModButtonLabels();

			string uid = (userSessionService != null && userSessionService.UserSession != null) ? userSessionService.UserSession.UserID : "1000000000";
			CallDashboardApi("/api/dashboard/toggle_limited_buildings", string.Format("{{\"uid\":\"{0}\"}}", uid));

			clearTabsSignal.Dispatch();
			loadDefSignal.Dispatch();

			popupMessageSignal.Dispatch("Event buildings " + (newVal ? "activated!" : "deactivated!"), PopupMessageType.NORMAL);
		}

		private void OnChristmasMinionClicked()
		{
			if (Time.time - m_lastClickTime < CLICK_DEBOUNCE) return;
			m_lastClickTime = Time.time;

			soundFXSignal.Dispatch("Play_minion_confirm_select_02");

			string uid = (userSessionService != null && userSessionService.UserSession != null) ? userSessionService.UserSession.UserID : "1000000000";
			CallDashboardApi("/api/dashboard/trigger_christmas_minion", string.Format("{{\"uid\":\"{0}\"}}", uid));

			bool granted = false;
			if (playerService != null && definitionService != null)
			{
				int prestigeDefinitionID = 40018;
				global::Kampai.Game.Prestige existingPrestige = playerService.GetFirstInstanceByDefinitionId<global::Kampai.Game.Prestige>(prestigeDefinitionID);
				if (existingPrestige != null && existingPrestige.trackedInstanceId > 0)
				{
					popupMessageSignal.Dispatch("You already own the Christmas Minion!", PopupMessageType.NORMAL);
					return;
				}

				global::Kampai.Game.Minion targetMinion = null;
				foreach (global::Kampai.Game.Minion m in playerService.GetInstancesByType<global::Kampai.Game.Minion>())
				{
					if (!m.HasPrestige)
					{
						targetMinion = m;
						break;
					}
				}

				if (targetMinion == null && gameContext != null)
				{
					int randDefId = Random.Range(601, 607);
					global::Kampai.Game.MinionDefinition mDef = definitionService.Get<global::Kampai.Game.MinionDefinition>(randDefId);
					if (mDef != null)
					{
						targetMinion = new global::Kampai.Game.Minion(mDef);
						playerService.Add(targetMinion);
						global::Kampai.Game.CreateMinionSignal createSignal = gameContext.injectionBinder.GetInstance<global::Kampai.Game.CreateMinionSignal>();
						if (createSignal != null)
						{
							createSignal.Dispatch(targetMinion);
						}
					}
				}

				if (targetMinion != null)
				{
					global::Kampai.Game.Prestige prestige = existingPrestige;
					if (prestige == null)
					{
						global::Kampai.Game.PrestigeDefinition pDef = definitionService.Get<global::Kampai.Game.PrestigeDefinition>(prestigeDefinitionID);
						if (pDef != null)
						{
							prestige = new global::Kampai.Game.Prestige(pDef);
							playerService.Add(prestige);
						}
					}
					if (prestige != null)
					{
						targetMinion.PrestigeId = prestige.ID;
						prestige.trackedInstanceId = targetMinion.ID;
						prestige.state = global::Kampai.Game.PrestigeState.Taskable;
						granted = true;
					}
				}
			}

			if (granted)
			{
				popupMessageSignal.Dispatch("Christmas Minion claimed successfully! Check your minions on the island.", PopupMessageType.NORMAL);
			}
			else
			{
				popupMessageSignal.Dispatch("Christmas Minion offer activated!", PopupMessageType.NORMAL);
			}
		}

		private void OnTestNotificationClicked()
		{
			if (Time.time - m_lastClickTime < CLICK_DEBOUNCE) return;
			m_lastClickTime = Time.time;

			soundFXSignal.Dispatch("Play_minion_confirm_select_01");
			if (notificationSignal != null)
			{
				global::Kampai.Game.NotificationDefinition note = new global::Kampai.Game.NotificationDefinition();
				note.ID = 11;
				note.Seconds = 5;
				note.Title = "Minions Paradise";
				note.Text = "Test notification successful!";
				note.Type = global::Kampai.Game.NotificationType.DebugConsole.ToString();
				notificationSignal.Dispatch(note);
				popupMessageSignal.Dispatch("Test notification scheduled in 5 seconds!\nPut the game in background to see it.", PopupMessageType.NORMAL);
			}
			else
			{
				popupMessageSignal.Dispatch("Notification system unavailable.", PopupMessageType.NORMAL);
			}
		}

		private void OnReloadGameClicked()
		{
			Debug.Log("[ModsMediator] Reloading active scene...");
			soundFXSignal.Dispatch("Play_minion_confirm_select_01");
			global::UnityEngine.SceneManagement.SceneManager.LoadScene(global::UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
		}

		private void CallDashboardApi(string endpoint, string payloadJson)
		{
			if (routineRunner != null)
			{
				routineRunner.StartCoroutine(PostApiCoroutine(endpoint, payloadJson));
			}
		}

		private global::System.Collections.IEnumerator PostApiCoroutine(string endpoint, string payloadJson)
		{
			string baseUrl = GameConstants.Server.SERVER_URL;
			if (string.IsNullOrEmpty(baseUrl)) yield break;
			if (!baseUrl.StartsWith("http")) baseUrl = "http://" + baseUrl;
			string url = baseUrl.TrimEnd('/') + endpoint;

			Dictionary<string, string> headers = new Dictionary<string, string>();
			headers["Content-Type"] = "application/json";
			byte[] postData = global::System.Text.Encoding.UTF8.GetBytes(payloadJson);

			WWW www = new WWW(url, postData, headers);
			yield return www;

			if (!string.IsNullOrEmpty(www.error))
			{
				Debug.LogWarning(string.Format("[ModsMediator] Dashboard API call failed ({0}): {1}", endpoint, www.error));
			}
			else
			{
				Debug.Log(string.Format("[ModsMediator] Dashboard API success ({0}): {1}", endpoint, www.text));
			}
		}


		private void OnSendClicked()
		{
			if (view.chatInput != null && !string.IsNullOrEmpty(view.chatInput.text))
			{
				string text = view.chatInput.text;
				
				// Optimistic Update: Show message immediately in UI
				Debug.Log("[ModsMediator] Optimistically adding message to UI.");
				ChatMessage localMsg = new ChatMessage();
				localMsg.user = "You";
				localMsg.text = text;
				localMsg.timestamp = System.DateTime.Now.ToString("HH:mm:ss");
				
				GameObject go = CreateChatItem(localMsg, true);
				if (go != null)
				{
					// Track this pending message by its text so we can replace it later
					m_pendingMessages[text] = go;
				}

				chatService.SendMessage(text);
				view.chatInput.text = string.Empty;
				soundFXSignal.Dispatch("Play_button_click_01");
			}
		}

		private void OnChatUpdated(List<ChatMessage> messages)
		{
			if (messages == null) return;
			
			// Legacy text fallback
			if (view.chatDisplayText != null)
			{
				System.Text.StringBuilder sb = new System.Text.StringBuilder();
				for (int i = 0; i < messages.Count; i++)
				{
					ChatMessage msg = messages[i];
					sb.AppendFormat("<b>{0}:</b> {1}\n", msg.user, msg.text);
				}
				view.chatDisplayText.text = sb.ToString();
			}

			// New Dynamic Item Spawner
			if (view.chatItemPrefab != null && view.chatItemsContainer != null)
			{
				foreach (var msg in messages)
				{
					// Use a key combination to avoid duplicates (timestamp + user + first 20 chars of text)
					string key = msg.timestamp + msg.user + (msg.text.Length > 20 ? msg.text.Substring(0, 20) : msg.text);
					if (!m_renderedTimestamps.Contains(key))
					{
						// Check if this confirms a pending message
						if (m_pendingMessages.ContainsKey(msg.text))
						{
							Debug.Log("[ModsMediator] Server confirmed message. Removing optimistic item.");
							Object.Destroy(m_pendingMessages[msg.text]);
							m_pendingMessages.Remove(msg.text);
						}

						CreateChatItem(msg, false);
						m_renderedTimestamps.Add(key);
					}
				}
			}
		}

		private void EnsureChatLayout()
		{
			if (view.chatItemsContainer == null) return;

			Debug.Log("[ModsMediator] Auto-configuring Chat Container Layout...");
			
			// 1. Ensure Pivot is at the Top so it grows downwards
			RectTransform containerRect = view.chatItemsContainer.GetComponent<RectTransform>();
			if (containerRect != null)
			{
				containerRect.pivot = new Vector2(0.5f, 1f);
				containerRect.anchorMin = new Vector2(0f, 1f);
				containerRect.anchorMax = new Vector2(1f, 1f);
			}

			// 2. Add/Configure Vertical Layout Group
			VerticalLayoutGroup layout = view.chatItemsContainer.GetComponent<VerticalLayoutGroup>();
			if (layout == null)
			{
				layout = view.chatItemsContainer.gameObject.AddComponent<VerticalLayoutGroup>();
			}
			layout.padding = new RectOffset(0, 0, 0, 0);
			layout.spacing = 0f;
			layout.childAlignment = TextAnchor.UpperCenter;
			layout.childForceExpandHeight = false;
			layout.childForceExpandWidth = true;

			// 3. Add/Configure Content Size Fitter
			ContentSizeFitter fitter = view.chatItemsContainer.GetComponent<ContentSizeFitter>();
			if (fitter == null)
			{
				fitter = view.chatItemsContainer.gameObject.AddComponent<ContentSizeFitter>();
			}
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		}

		private GameObject CreateChatItem(ChatMessage msg, bool isOptimistic)
		{
			if (view.chatItemPrefab == null || view.chatItemsContainer == null) return null;

			// Get the prefab's default dimensions to calculate aspect ratio
			RectTransform prefabRect = view.chatItemPrefab.GetComponent<RectTransform>();
			float prefabWidth = (prefabRect != null) ? prefabRect.rect.width : 100f;
			float prefabHeight = (prefabRect != null) ? prefabRect.rect.height : 50f;

			// Instantiate
			GameObject go = Object.Instantiate(view.chatItemPrefab) as GameObject;
			go.transform.SetParent(view.chatItemsContainer, false);
			
			RectTransform rt = go.GetComponent<RectTransform>();
			if (rt != null)
			{
				
				// 1. Force Pivots and Anchors
				rt.anchorMin = new Vector2(0f, 1f);
				rt.anchorMax = new Vector2(1f, 1f);
				rt.pivot = new Vector2(0.5f, 1f);
				
				// 2. Scaling
				RectTransform containerRect = view.chatItemsContainer.GetComponent<RectTransform>();
				float containerWidth = (containerRect != null) ? containerRect.rect.width : prefabWidth;
				float scaleFactor = containerWidth / prefabWidth;
				rt.localScale = new Vector3(scaleFactor, scaleFactor, 1f);
				
				// 3. Layout
				float scaledHeight = prefabHeight * scaleFactor;
				LayoutElement le = go.GetComponent<LayoutElement>();
				if (le == null) le = go.AddComponent<LayoutElement>();
				le.preferredHeight = scaledHeight;
				le.minHeight = scaledHeight;
				
				rt.sizeDelta = new Vector2(prefabWidth, prefabHeight);
				rt.localPosition = Vector3.zero;
			}
			
			go.SetActive(true);
			
			ChatItemView item = go.GetComponent<ChatItemView>();
			if (item != null)
			{
				string userLabel = isOptimistic ? "<b>" + msg.user + " (Sending...)</b>" : "<b>" + msg.user + ":</b>";
				item.Setup(userLabel, msg.text, msg.timestamp);
			}

			if (view.chatItemsContainer.childCount > 50)
			{
				Object.Destroy(view.chatItemsContainer.GetChild(0).gameObject);
			}
			
			if (view.chatScrollView != null)
			{
				AutoScrollToBottom autoScroll = view.chatScrollView.GetComponent<AutoScrollToBottom>();
				if (autoScroll != null)
				{
					autoScroll.ScrollToBottom();
				}
			}

			return go;
		}

		private void OnChatError(string error)
		{
			Debug.LogError("[ModsMediator] Chat Error: " + error);
			// popupMessageSignal.Dispatch("Chat Error: " + error, PopupMessageType.NORMAL);
		}
	}
}
