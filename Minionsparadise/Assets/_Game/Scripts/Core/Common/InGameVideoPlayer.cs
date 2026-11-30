using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_2018_1_OR_NEWER
using UnityEngine.Networking;
#endif

namespace Kampai.Common
{
	public class InGameVideoPlayer : MonoBehaviour
	{
		private static InGameVideoPlayer s_instance;

		private GameObject m_canvasObj;
		private RawImage m_rawImage;
		private Button m_skipButton;
		private RenderTexture m_renderTexture;
		private Action m_onComplete;
		private bool m_isPlaying;

#if UNITY_5_6_OR_NEWER || UNITY_2017_1_OR_NEWER || UNITY_6000_0_OR_NEWER
		private UnityEngine.Video.VideoPlayer m_videoPlayer;
		private AudioSource m_audioSource;
#endif

		public static InGameVideoPlayer Instance
		{
			get
			{
				if (s_instance == null)
				{
					GameObject host = new GameObject("InGameVideoPlayer_Host");
					DontDestroyOnLoad(host);
					s_instance = host.AddComponent<InGameVideoPlayer>();
				}
				return s_instance;
			}
		}

		public void Play(string urlOrPath, bool showControls, bool closeOnTouch, Action onComplete = null)
		{
			m_onComplete = onComplete;
			m_isPlaying = true;

			Debug.Log(string.Format("[InGameVideoPlayer] Starting playback for: {0}", urlOrPath));

			CreateOverlay(showControls, closeOnTouch);

#if UNITY_5_6_OR_NEWER || UNITY_2017_1_OR_NEWER || UNITY_6000_0_OR_NEWER
			if (urlOrPath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || urlOrPath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
			{
				StartCoroutine(DownloadAndPlay(urlOrPath));
			}
			else
			{
				StartVideoPlayer(urlOrPath);
			}
#else
			// Unity 5.3 fallback
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
			FullScreenMovieControlMode controlMode = showControls ? FullScreenMovieControlMode.Minimal : (closeOnTouch ? FullScreenMovieControlMode.CancelOnInput : FullScreenMovieControlMode.Hidden);
			Handheld.PlayFullScreenMovie(urlOrPath, Color.black, controlMode, FullScreenMovieScalingMode.AspectFit);
			Stop();
#else
			// Unity 5.3 Standalone/Editor has no MP4 decoder; close cleanly instead of hanging on a black screen
			Debug.LogWarning("[InGameVideoPlayer] MP4 playback is not supported in Unity 5.3 Standalone/Editor: " + urlOrPath);
			Stop();
#endif
#endif
		}

		private void CreateOverlay(bool showControls, bool closeOnTouch)
		{
			if (m_canvasObj != null)
			{
				Destroy(m_canvasObj);
			}

			m_canvasObj = new GameObject("InGameVideoPlayer_Canvas");
			DontDestroyOnLoad(m_canvasObj);

			Canvas canvas = m_canvasObj.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 32767;

			CanvasScaler scaler = m_canvasObj.AddComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(1920, 1080);

			m_canvasObj.AddComponent<GraphicRaycaster>();

			// Black background behind video display
			GameObject bgObj = new GameObject("Background");
			bgObj.transform.SetParent(m_canvasObj.transform, false);
			Image bgImage = bgObj.AddComponent<Image>();
			bgImage.color = Color.black;
			RectTransform bgRect = bgObj.GetComponent<RectTransform>();
			bgRect.anchorMin = Vector2.zero;
			bgRect.anchorMax = Vector2.one;
			bgRect.offsetMin = Vector2.zero;
			bgRect.offsetMax = Vector2.zero;

			// Video display
			GameObject rawImageObj = new GameObject("VideoDisplay");
			rawImageObj.transform.SetParent(m_canvasObj.transform, false);
			m_rawImage = rawImageObj.AddComponent<RawImage>();
			m_rawImage.color = Color.clear;

			RectTransform rect = rawImageObj.GetComponent<RectTransform>();
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;

			if (closeOnTouch)
			{
				Button touchButton = rawImageObj.AddComponent<Button>();
				touchButton.onClick.AddListener(OnTouchSkip);
			}

			if (showControls)
			{
				GameObject skipBtnObj = new GameObject("SkipButton");
				skipBtnObj.transform.SetParent(m_canvasObj.transform, false);
				m_skipButton = skipBtnObj.AddComponent<Button>();

				Image btnImage = skipBtnObj.AddComponent<Image>();
				btnImage.color = new Color(0f, 0f, 0f, 0.6f);

				RectTransform btnRect = skipBtnObj.GetComponent<RectTransform>();
				btnRect.anchorMin = new Vector2(1f, 1f);
				btnRect.anchorMax = new Vector2(1f, 1f);
				btnRect.pivot = new Vector2(1f, 1f);
				btnRect.anchoredPosition = new Vector2(-30f, -30f);
				btnRect.sizeDelta = new Vector2(140f, 50f);

				GameObject textObj = new GameObject("SkipText");
				textObj.transform.SetParent(skipBtnObj.transform, false);
				Text text = textObj.AddComponent<Text>();
				text.text = "SKIP >>";
#if UNITY_2022_1_OR_NEWER
				text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
				text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
				text.fontSize = 24;
				text.alignment = TextAnchor.MiddleCenter;
				text.color = Color.white;

				RectTransform textRect = textObj.GetComponent<RectTransform>();
				textRect.anchorMin = Vector2.zero;
				textRect.anchorMax = Vector2.one;
				textRect.offsetMin = Vector2.zero;
				textRect.offsetMax = Vector2.zero;

				m_skipButton.onClick.AddListener(OnTouchSkip);
			}
		}

		private void OnTouchSkip()
		{
			Debug.Log("[InGameVideoPlayer] Video skipped by user touch");
			Stop();
		}

#if UNITY_5_6_OR_NEWER || UNITY_2017_1_OR_NEWER || UNITY_6000_0_OR_NEWER
		private IEnumerator DownloadAndPlay(string url)
		{
			string localPath = Path.Combine(Application.temporaryCachePath, "streamed_video.mp4");
#if UNITY_2018_1_OR_NEWER
			using (UnityWebRequest req = UnityWebRequest.Get(url))
			{
				req.downloadHandler = new DownloadHandlerFile(localPath);
				yield return req.SendWebRequest();
				if (!m_isPlaying) yield break;
#if UNITY_2020_1_OR_NEWER
				if (req.result != UnityWebRequest.Result.Success)
#else
				if (req.isNetworkError || req.isHttpError)
#endif
				{
					Debug.LogWarning("[InGameVideoPlayer] Failed to download video: " + req.error);
					Stop();
					yield break;
				}
			}
#else
			WWW www = new WWW(url);
			yield return www;
			if (!m_isPlaying) yield break;
			if (!string.IsNullOrEmpty(www.error))
			{
				Debug.LogWarning("[InGameVideoPlayer] Failed to download video: " + www.error);
				Stop();
				yield break;
			}
			File.WriteAllBytes(localPath, www.bytes);
#endif
			string fileUrl = "file:///" + Path.GetFullPath(localPath).Replace("\\", "/").TrimStart('/');
			StartVideoPlayer(fileUrl);
		}

		private void StartVideoPlayer(string urlOrPath)
		{
			if (!m_isPlaying || m_rawImage == null) return;
			if (m_videoPlayer == null)
			{
				m_videoPlayer = gameObject.AddComponent<UnityEngine.Video.VideoPlayer>();
			}
			if (m_audioSource == null)
			{
				m_audioSource = gameObject.AddComponent<AudioSource>();
			}

			int width = Screen.width > 0 ? Screen.width : 1280;
			int height = Screen.height > 0 ? Screen.height : 720;
			m_renderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
			m_renderTexture.Create();

			m_rawImage.texture = m_renderTexture;
			m_rawImage.color = Color.clear;
			m_videoPlayer.targetTexture = m_renderTexture;
			m_videoPlayer.playOnAwake = false;
			m_videoPlayer.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture;
			m_videoPlayer.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.AudioSource;
			m_videoPlayer.EnableAudioTrack(0, true);
			m_videoPlayer.SetTargetAudioSource(0, m_audioSource);
			m_videoPlayer.source = UnityEngine.Video.VideoSource.Url;
			m_videoPlayer.url = urlOrPath;

			m_videoPlayer.loopPointReached -= OnVideoFinished;
			m_videoPlayer.errorReceived -= OnVideoError;
			m_videoPlayer.prepareCompleted -= OnVideoPrepared;
			m_videoPlayer.loopPointReached += OnVideoFinished;
			m_videoPlayer.errorReceived += OnVideoError;
			m_videoPlayer.prepareCompleted += OnVideoPrepared;

			m_videoPlayer.Prepare();
		}

		private void OnVideoPrepared(UnityEngine.Video.VideoPlayer source)
		{
			if (m_rawImage != null)
			{
				m_rawImage.color = Color.white;
			}
			source.Play();
		}

		private void OnVideoFinished(UnityEngine.Video.VideoPlayer vp)
		{
			Debug.Log("[InGameVideoPlayer] Video playback completed");
			Stop();
		}

		private void OnVideoError(UnityEngine.Video.VideoPlayer vp, string message)
		{
			Debug.LogWarning(string.Format("[InGameVideoPlayer] Video playback error: {0}", message));
			Stop();
		}
#endif

		public void Stop()
		{
			if (!m_isPlaying) return;
			m_isPlaying = false;

#if UNITY_5_6_OR_NEWER || UNITY_2017_1_OR_NEWER || UNITY_6000_0_OR_NEWER
			if (m_videoPlayer != null)
			{
				m_videoPlayer.Stop();
				m_videoPlayer.targetTexture = null;
			}
#endif

			if (m_renderTexture != null)
			{
				m_renderTexture.Release();
				Destroy(m_renderTexture);
				m_renderTexture = null;
			}

			if (m_canvasObj != null)
			{
				Destroy(m_canvasObj);
				m_canvasObj = null;
			}

			Action callback = m_onComplete;
			m_onComplete = null;
			if (callback != null)
			{
				callback.Invoke();
			}
		}
	}
}
