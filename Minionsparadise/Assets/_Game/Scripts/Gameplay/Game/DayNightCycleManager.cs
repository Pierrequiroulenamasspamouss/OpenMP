using System;
using UnityEngine;
using strange.extensions.injector.api;

namespace Kampai.Game {
    public class DayNightCycleManager : MonoBehaviour {
        public enum NightCycleMode {
            AUTO,
            DAY,
            NIGHT
        }

        [Inject]
        public global::Kampai.Game.IConfigurationsService configurationsService { get; set; }

        [Inject]
        public global::Kampai.Game.IDevicePrefsService prefsService { get; set; }

        [Inject]
        public global::Kampai.Game.SaveDevicePrefsSignal savePrefsSignal { get; set; }

        private Light _directionalLight;
        private Color _dayAmbient = new Color(0.5f, 0.5f, 0.5f);
        private Color _nightAmbient = new Color(0.15f, 0.15f, 0.35f);
        private Color _nightTint = new Color(0.3f, 0.35f, 0.7f);
        
        private NightCycleMode _currentMode = NightCycleMode.DAY;
        private AudioSource _nightAudioSource;
        private AudioClip _nightClip;
        private bool _isPlayingCustomNightMusic;
        private bool _targetNightMusicState;
        private bool _musicStateInitialized;
        private Coroutine _musicTransitionCoroutine;

        private const float FADE_OUT_DURATION = 2.0f;
        private const float FADE_IN_DURATION = 1.0f;

        public bool IsPlayingCustomNightMusic {
            get { return _isPlayingCustomNightMusic; }
        }

        public void RefreshNightMusicVolume() {
            if (_musicTransitionCoroutine == null && _isPlayingCustomNightMusic && _nightAudioSource != null) {
                _nightAudioSource.volume = GetTargetMusicVolume();
            }
        }

        void Awake() {
            global::UnityEngine.GameObject lightGo = global::UnityEngine.GameObject.Find("Directional Light");
            if (lightGo != null) {
                _directionalLight = lightGo.GetComponent<global::UnityEngine.Light>();
            }
        }

        void Start() {
            // Load saved preference
            if (prefsService != null) {
                _currentMode = (NightCycleMode)prefsService.GetDevicePrefs().NightMode_Pref;
            }

            // Initial update
            ApplyNightEffect(CalculateNightFactor());
        }

        void Update() {
            float factor = CalculateNightFactor();
            ApplyNightEffect(factor);
            UpdateNightMusic(factor > 0.5f);
        }

        void OnDestroy() {
            if (_musicTransitionCoroutine != null) {
                StopCoroutine(_musicTransitionCoroutine);
                _musicTransitionCoroutine = null;
            }
            if (_isPlayingCustomNightMusic || _targetNightMusicState) {
                SetFmodMusicFaderLevel(GetTargetMusicVolume());
                SetFmodMusicBusMuted(global::Kampai.Audio.AudioSettingsModel.MusicMuted);
                _isPlayingCustomNightMusic = false;
            }
        }

        private void EnsureNightAudioSource() {
            if (_nightClip == null) {
                _nightClip = Resources.Load<AudioClip>("NightTheme");
            }
            if (_nightClip != null && _nightAudioSource == null) {
                _nightAudioSource = gameObject.AddComponent<AudioSource>();
                _nightAudioSource.loop = true;
                _nightAudioSource.playOnAwake = false;
                _nightAudioSource.spatialBlend = 0f;
                _nightAudioSource.clip = _nightClip;
            }
        }

        private void UpdateNightMusic(bool isNight) {
            bool customEnabled = prefsService != null && prefsService.GetDevicePrefs() != null && prefsService.GetDevicePrefs().CustomNightMusic_Pref;
            bool shouldPlay = isNight && customEnabled;

            if (!_musicStateInitialized) {
                _musicStateInitialized = true;
                _targetNightMusicState = shouldPlay;
                if (shouldPlay) {
                    EnsureNightAudioSource();
                    if (_nightAudioSource != null) {
                        _nightAudioSource.volume = GetTargetMusicVolume();
                        _nightAudioSource.Play();
                        SetFmodMusicBusMuted(true);
                        _isPlayingCustomNightMusic = true;
                    }
                }
                return;
            }

            if (shouldPlay != _targetNightMusicState) {
                _targetNightMusicState = shouldPlay;
                if (_musicTransitionCoroutine != null) {
                    StopCoroutine(_musicTransitionCoroutine);
                }
                _musicTransitionCoroutine = StartCoroutine(TransitionMusicCoroutine(shouldPlay));
            } else if (_musicTransitionCoroutine == null && _isPlayingCustomNightMusic && _nightAudioSource != null) {
                _nightAudioSource.volume = GetTargetMusicVolume();
                SetFmodMusicBusMuted(true);
            }
        }

        private System.Collections.IEnumerator TransitionMusicCoroutine(bool toNight) {
            if (toNight) {
                EnsureNightAudioSource();
                if (_nightAudioSource == null) {
                    _musicTransitionCoroutine = null;
                    yield break;
                }

                // 2s fade-out of day FMOD music
                float startVol = GetTargetMusicVolume();
                float elapsed = 0f;
                while (elapsed < FADE_OUT_DURATION) {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / FADE_OUT_DURATION);
                    SetFmodMusicFaderLevel(Mathf.Lerp(startVol, 0f, t));
                    yield return null;
                }
                SetFmodMusicFaderLevel(0f);
                SetFmodMusicBusMuted(true);
                SetFmodMusicFaderLevel(GetTargetMusicVolume());

                // 1s fade-in of night AudioSource
                _nightAudioSource.volume = 0f;
                if (!_nightAudioSource.isPlaying) {
                    _nightAudioSource.Play();
                }
                _isPlayingCustomNightMusic = true;

                elapsed = 0f;
                while (elapsed < FADE_IN_DURATION) {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / FADE_IN_DURATION);
                    _nightAudioSource.volume = Mathf.Lerp(0f, GetTargetMusicVolume(), t);
                    yield return null;
                }
                _nightAudioSource.volume = GetTargetMusicVolume();
            } else {
                // 2s fade-out of night AudioSource
                if (_nightAudioSource != null && _nightAudioSource.isPlaying) {
                    float startVol = _nightAudioSource.volume;
                    float elapsed = 0f;
                    while (elapsed < FADE_OUT_DURATION) {
                        elapsed += Time.unscaledDeltaTime;
                        float t = Mathf.Clamp01(elapsed / FADE_OUT_DURATION);
                        _nightAudioSource.volume = Mathf.Lerp(startVol, 0f, t);
                        yield return null;
                    }
                    _nightAudioSource.volume = 0f;
                    _nightAudioSource.Stop();
                }
                _isPlayingCustomNightMusic = false;

                // 1s fade-in of day FMOD music
                SetFmodMusicFaderLevel(0f);
                SetFmodMusicBusMuted(global::Kampai.Audio.AudioSettingsModel.MusicMuted);

                float elapsedIn = 0f;
                while (elapsedIn < FADE_IN_DURATION) {
                    elapsedIn += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsedIn / FADE_IN_DURATION);
                    SetFmodMusicFaderLevel(Mathf.Lerp(0f, GetTargetMusicVolume(), t));
                    yield return null;
                }
                SetFmodMusicFaderLevel(GetTargetMusicVolume());
            }

            _musicTransitionCoroutine = null;
        }

        private float GetTargetMusicVolume() {
            if (global::Kampai.Audio.AudioSettingsModel.MusicMuted) return 0f;
            if (prefsService != null && prefsService.GetDevicePrefs() != null) {
                return Mathf.Clamp01(prefsService.GetDevicePrefs().MusicVolume);
            }
            return 1f;
        }

        private void SetFmodMusicFaderLevel(float level) {
            if (FMOD_StudioSystem.instance == null) return;
            global::FMOD.Studio.System system = FMOD_StudioSystem.instance.System;
            if (!global::Kampai.Util.FMODCompat.IsValid(system)) return;
            global::FMOD.Studio.Bus bus;
            system.getBus("bus:/Non-Diegetic/u_Music", out bus);
            if (global::Kampai.Util.FMODCompat.IsValid(bus)) {
                global::Kampai.Util.FMODCompat.SetBusVolume(bus, level);
            }
        }

        private void SetFmodMusicBusMuted(bool mute) {
            if (FMOD_StudioSystem.instance == null) return;
            global::FMOD.Studio.System system = FMOD_StudioSystem.instance.System;
            if (!global::Kampai.Util.FMODCompat.IsValid(system)) return;
            global::FMOD.Studio.Bus bus;
            system.getBus("bus:/Non-Diegetic/u_Music", out bus);
            if (global::Kampai.Util.FMODCompat.IsValid(bus)) {
                bus.setMute(mute);
            }
        }

        public float CalculateNightFactor() {
            // Priority 1: Manual Mode (UI Toggle)
            if (_currentMode == NightCycleMode.DAY) return 0.0f;
            if (_currentMode == NightCycleMode.NIGHT) return 1.0f;

            // Priority 2: Config Override (Only if AUTO)
            if (configurationsService != null) {
                global::Kampai.Game.ConfigurationDefinition config = configurationsService.GetConfigurations();
                if (config != null && config.night.HasValue) {
                    return config.night.Value ? 1.0f : 0.0f;
                }
            }

            // Priority 3: Real Time (AUTO)
            int hour = DateTime.Now.Hour;
            
            // Night: 21:00 to 05:00
            if (hour >= 21 || hour < 5) return 1.0f;
            // Day: 07:00 to 19:00
            if (hour >= 7 && hour < 19) return 0.0f;

            float minuteFactor = DateTime.Now.Minute / 60.0f;
            float timeAsFloat = hour + minuteFactor;

            // Transitions: 05:00-07:00 (Sunrise)
            if (timeAsFloat >= 5.0f && timeAsFloat < 7.0f) {
                return 1.0f - (timeAsFloat - 5.0f) / 2.0f;
            }
            // Transitions: 19:00-21:00 (Sunset)
            if (timeAsFloat >= 19.0f && timeAsFloat < 21.0f) {
                return (timeAsFloat - 19.0f) / 2.0f;
            }

            return 0.0f;
        }

        private void ApplyNightEffect(float factor) {
            Shader.SetGlobalColor("_GlobalNightTint", _nightTint);
            Shader.SetGlobalFloat("_GlobalNightFactor", factor);
            
            RenderSettings.ambientLight = Color.Lerp(_dayAmbient, _nightAmbient, factor);
            
            if (_directionalLight != null) {
                _directionalLight.intensity = Mathf.Lerp(1.2f, 0.15f, factor);
                _directionalLight.color = Color.Lerp(Color.white, new Color(0.2f, 0.2f, 0.5f), factor);
            }
        }

        public void CycleNightMode() {
            if (_currentMode == NightCycleMode.AUTO) _currentMode = NightCycleMode.DAY;
            else if (_currentMode == NightCycleMode.DAY) _currentMode = NightCycleMode.NIGHT;
            else _currentMode = NightCycleMode.AUTO;

            // Save preference
            if (prefsService != null && savePrefsSignal != null) {
                prefsService.GetDevicePrefs().NightMode_Pref = (int)_currentMode;
                savePrefsSignal.Dispatch();
            }
        }

        public NightCycleMode GetCurrentMode() {
            return _currentMode;
        }

        public bool IsNight() {
            return CalculateNightFactor() > 0.5f;
        }
    }
}
