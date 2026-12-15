using System.Collections.Generic;
using BlueDiver.Platform;
using UnityEngine;

namespace BlueDiver.Game
{
    /// <summary>
    /// 《蓝洞食堂》全双轨音频管理器（2 首循环 BGM + 15 条全 5 大动词族零迟滞 SFX）：
    /// - 独立持久化 BGM/SFX 静音与音量（PlayerPrefs），重进自动还原；
    /// - 单轨高频防炸音节流（minGap）+ 高光/Boss/广告 BGM 闪避（DuckBgm）+ 连击升调（PlayCombo）；
    /// - 完整接管微信切后台/来电中断与 Unity OnApplicationPause/Focus 自动恢复，永不哑音。
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        const string KeyBgmMuted = "bluediver_bgm_muted";
        const string KeySfxMuted = "bluediver_sfx_muted";
        const string KeyBgmVol = "bluediver_bgm_vol";
        const string KeySfxVol = "bluediver_sfx_vol";

        AudioSource _bgmA;
        AudioSource _bgmB;
        bool _useBgmA = true;
        float _bgmCrossfade = 1f;
        float _bgmTargetPitch = 1f;
        const int SfxPoolSize = 6;
        readonly AudioSource[] _sfxPool = new AudioSource[SfxPoolSize];
        int _sfxCursor;
        AudioSource _teaLoopSrc;
        bool _teaLoopActive;
        AudioSource _ambLoopSrc;
        float _abyssIntensity;
        float _abyssTarget;

        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> _lastPlayTime = new Dictionary<string, float>();
        string _currentBgm = "";
        float _bgmBaseVol = 0.42f;
        float _bgmVolume = 1.0f;
        float _sfxVolume = 1.0f;
        float _duckTimer;
        float _duckFactor = 1f;
        float _lastCoinTime;
        int _coinCombo;
        bool _bgmMuted;
        bool _sfxMuted;

        public bool BgmMuted => _bgmMuted;
        public bool SfxMuted => _sfxMuted;
        public float BgmVolume => _bgmVolume;
        public float SfxVolume => _sfxVolume;

        public static AudioManager Create(Transform parent, bool bgmMuted, bool sfxMuted)
        {
            var go = new GameObject("AudioManager");
            go.transform.SetParent(parent, false);
            var mgr = go.AddComponent<AudioManager>();
            mgr.Init(bgmMuted, sfxMuted);
            return mgr;
        }

        void Init(bool fallbackBgmMuted, bool fallbackSfxMuted)
        {
            Instance = this;
            _bgmMuted = PlayerPrefs.GetInt(KeyBgmMuted, fallbackBgmMuted ? 1 : 0) != 0;
            _sfxMuted = PlayerPrefs.GetInt(KeySfxMuted, fallbackSfxMuted ? 1 : 0) != 0;
            _bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyBgmVol, 0.88f));
            _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVol, 0.92f));

            _bgmA = gameObject.AddComponent<AudioSource>();
            _bgmA.loop = true;
            _bgmA.playOnAwake = false;

            _bgmB = gameObject.AddComponent<AudioSource>();
            _bgmB.loop = true;
            _bgmB.playOnAwake = false;

            // 6 通道独立 SFX 池：连击金币升调、主厨切鱼、鱼叉与水花彻底零音高互踩！
            for (int i = 0; i < SfxPoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.loop = false;
                src.playOnAwake = false;
                _sfxPool[i] = src;
            }

            // 独立连续倒绿茶循环声道（按住倒茶期间随液位升高平滑升调 0.88 → 1.32！）
            _teaLoopSrc = gameObject.AddComponent<AudioSource>();
            _teaLoopSrc.loop = true;
            _teaLoopSrc.playOnAwake = false;

            // 独立深海暗流/白鲨领地环境声道（下潜 62m+ 或遭遇 Boss 平滑淡入，营造潜艇深渊压迫感！）
            _ambLoopSrc = gameObject.AddComponent<AudioSource>();
            _ambLoopSrc.loop = true;
            _ambLoopSrc.playOnAwake = false;

            string[] names =
            {
                "bgm_ocean_day", "bgm_sushi_night", "amb_abyss_deep",
                "sfx_click", "sfx_dive_splash", "sfx_harpoon_fire",
                "sfx_fish_hit", "sfx_fish_catch", "sfx_shark_roar",
                "sfx_chest_open", "sfx_sushi_chop", "sfx_tea_pour",
                "sfx_wasabi_grind", "sfx_coin", "sfx_fanfare",
                "sfx_knife_slash", "sfx_crit_burst", "sfx_upgrade_levelup"
            };
            for (int i = 0; i < names.Length; i++)
            {
                var c = Resources.Load<AudioClip>("Audio/" + names[i]);
                if (c != null) _clips[names[i]] = c;
            }

            PlatformService.AudioShouldPause += OnPauseAudio;
            PlatformService.AudioShouldResume += OnResumeAudio;
            PlayBgm("bgm_ocean_day");
        }

        void OnDestroy()
        {
            PlatformService.AudioShouldPause -= OnPauseAudio;
            PlatformService.AudioShouldResume -= OnResumeAudio;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) OnPauseAudio();
            else OnResumeAudio();
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) OnPauseAudio();
            else OnResumeAudio();
        }

        void Update()
        {
            if (_bgmA == null || _bgmB == null) return;
            float dt = Time.unscaledDeltaTime;
            if (_duckTimer > 0f)
            {
                _duckTimer -= dt;
                _duckFactor = Mathf.Lerp(_duckFactor, 0.35f, dt * 10f);
            }
            else
            {
                _duckFactor = Mathf.Lerp(_duckFactor, 1f, dt * 3.5f);
            }

            if (_bgmCrossfade < 1f)
                _bgmCrossfade = Mathf.Min(1f, _bgmCrossfade + dt / 0.45f);

            _abyssIntensity = Mathf.Lerp(_abyssIntensity, _abyssTarget, dt * 2.2f);
            float abyssBgmDip = Mathf.Lerp(1.0f, 0.72f, _abyssIntensity);
            float master = _bgmMuted ? 0f : _bgmBaseVol * _bgmVolume * _duckFactor * abyssBgmDip;
            AudioSource active = _useBgmA ? _bgmA : _bgmB;
            AudioSource prev = _useBgmA ? _bgmB : _bgmA;
            active.volume = master * _bgmCrossfade;
            active.pitch = Mathf.Lerp(active.pitch, _bgmTargetPitch, dt * 5f);
            prev.volume = master * (1f - _bgmCrossfade);
            if (_bgmCrossfade >= 1f && prev.isPlaying) prev.Stop();

            if (_ambLoopSrc != null)
            {
                float ambVol = (_bgmMuted || _abyssIntensity <= 0.01f) ? 0f : _abyssIntensity * 0.56f * _bgmVolume * _duckFactor;
                if (ambVol > 0.005f)
                {
                    if (!_ambLoopSrc.isPlaying && _clips.TryGetValue("amb_abyss_deep", out var ambClip) && ambClip != null)
                    {
                        _ambLoopSrc.clip = ambClip;
                        _ambLoopSrc.Play();
                    }
                    _ambLoopSrc.volume = ambVol;
                }
                else
                {
                    _ambLoopSrc.volume = 0f;
                    if (_ambLoopSrc.isPlaying && _abyssTarget <= 0.01f) _ambLoopSrc.Stop();
                }
            }
        }

        public void SetAbyssAmbience(float intensity01)
        {
            _abyssTarget = Mathf.Clamp01(intensity01);
        }

        public void SetBgmTempoPitch(float targetPitch)
        {
            _bgmTargetPitch = Mathf.Clamp(targetPitch, 0.78f, 1.18f);
        }

        public void UpdateTeaPourLoop(bool pouring, float fill01)
        {
            if (_teaLoopSrc == null) return;
            bool shouldPlay = pouring && !_sfxMuted;
            if (shouldPlay)
            {
                if (!_teaLoopActive)
                {
                    if (_clips.TryGetValue("sfx_tea_pour", out var clip) && clip != null)
                    {
                        _teaLoopSrc.clip = clip;
                        _teaLoopSrc.volume = 0.76f * _sfxVolume;
                        _teaLoopSrc.pitch = 0.88f;
                        _teaLoopSrc.Play();
                        _teaLoopActive = true;
                    }
                }
                else
                {
                    _teaLoopSrc.volume = 0.76f * _sfxVolume;
                    _teaLoopSrc.pitch = Mathf.Lerp(0.88f, 1.32f, Mathf.Clamp01(fill01));
                }
            }
            else if (_teaLoopActive)
            {
                _teaLoopSrc.Stop();
                _teaLoopActive = false;
            }
        }

        public void PlayBgm(string trackName)
        {
            if (_bgmA == null || _currentBgm == trackName) return;
            if (!_clips.TryGetValue(trackName, out var clip) || clip == null) return;
            _currentBgm = trackName;
            _bgmTargetPitch = 1f;
            _useBgmA = !_useBgmA;
            var next = _useBgmA ? _bgmA : _bgmB;
            var prev = _useBgmA ? _bgmB : _bgmA;
            next.clip = clip;
            next.pitch = 1f;
            next.volume = 0f;
            next.Play();
            _bgmCrossfade = prev.isPlaying ? 0f : 1f;
            if (_bgmCrossfade >= 1f)
                next.volume = _bgmMuted ? 0f : _bgmBaseVol * _bgmVolume * _duckFactor;
        }

        public void SetBgmMuted(bool muted)
        {
            _bgmMuted = muted;
            PlayerPrefs.SetInt(KeyBgmMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
            if (_bgmA != null && muted) { _bgmA.volume = 0f; _bgmB.volume = 0f; }
            if (_ambLoopSrc != null && muted) _ambLoopSrc.volume = 0f;
        }

        public void SetSfxMuted(bool muted)
        {
            _sfxMuted = muted;
            PlayerPrefs.SetInt(KeySfxMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
            if (muted) UpdateTeaPourLoop(false, 0f);
        }

        public void SetBgmVolume(float vol)
        {
            _bgmVolume = Mathf.Clamp01(vol);
            PlayerPrefs.SetFloat(KeyBgmVol, _bgmVolume);
            PlayerPrefs.Save();
        }

        public void SetSfxVolume(float vol)
        {
            _sfxVolume = Mathf.Clamp01(vol);
            PlayerPrefs.SetFloat(KeySfxVol, _sfxVolume);
            PlayerPrefs.Save();
        }

        public void DuckBgm(float seconds = 1.4f) => _duckTimer = Mathf.Max(_duckTimer, seconds);

        public void Play(string name, float vol = 0.85f, float pitch = 1f, float minGap = 0.045f)
        {
            if (_sfxMuted) return;
            if (!_clips.TryGetValue(name, out var clip) || clip == null) return;
            float now = Time.unscaledTime;
            if (minGap > 0f && _lastPlayTime.TryGetValue(name, out float last) && now - last < minGap)
                return;
            _lastPlayTime[name] = now;
            var src = _sfxPool[_sfxCursor];
            _sfxCursor = (_sfxCursor + 1) % SfxPoolSize;
            if (src == null) return;
            src.Stop();
            src.clip = clip;
            src.pitch = Mathf.Clamp(pitch, 0.72f, 1.45f);
            src.volume = Mathf.Clamp01(vol * _sfxVolume);
            src.Play();
        }

        public void PlayClick() => Play("sfx_click", 0.78f, Random.Range(0.97f, 1.04f), 0.03f);

        public void PlayCombo(string name, int comboStep, float vol = 0.88f)
        {
            float pitch = 1.0f + Mathf.Min(8, Mathf.Max(0, comboStep)) * 0.048f;
            Play(name, vol, pitch, 0.04f);
        }

        public void PlayCoinCombo()
        {
            if (Time.unscaledTime - _lastCoinTime < 1.3f) _coinCombo = Mathf.Min(8, _coinCombo + 1);
            else _coinCombo = 0;
            _lastCoinTime = Time.unscaledTime;
            PlayCombo("sfx_coin", _coinCombo, 0.86f);
        }

        void OnPauseAudio()
        {
            if (_bgmA != null && _bgmA.isPlaying) _bgmA.Pause();
            if (_bgmB != null && _bgmB.isPlaying) _bgmB.Pause();
            if (_ambLoopSrc != null && _ambLoopSrc.isPlaying) _ambLoopSrc.Pause();
            UpdateTeaPourLoop(false, 0f);
        }

        void OnResumeAudio()
        {
            var active = _useBgmA ? _bgmA : _bgmB;
            if (active != null && !_bgmMuted && active.clip != null && !active.isPlaying)
                active.UnPause();
            if (_ambLoopSrc != null && !_bgmMuted && _ambLoopSrc.clip != null && _abyssTarget > 0.02f && !_ambLoopSrc.isPlaying)
                _ambLoopSrc.UnPause();
        }
    }
}
