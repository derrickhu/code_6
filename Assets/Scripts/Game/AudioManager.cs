using System.Collections.Generic;
using BlueDiver.Platform;
using UnityEngine;

namespace BlueDiver.Game
{
    /// <summary>
    /// 《暗潮摸金船》双轨声学音频管理器：
    /// - 海洋深渊循环 BGM + 怨气升高动态压迫环境音（amb_abyss_deep）；
    /// - 14 条定制短 SFX（声呐脉冲、船舱木格咔哒、齿轮旋转、暴击绞盘、灯塔号角、海怪低吼、大红爆金、升级反馈）；
    /// - 6 通道独立 SFX 池（连击升调零互踩）+ 高光 BGM 闪避 + 微信切后台/来电中断自动恢复。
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
        AudioSource _ambLoopSrc;
        float _abyssIntensity;
        float _abyssTarget;

        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> _lastPlayTime = new Dictionary<string, float>();
        string _currentBgm = "";
        float _bgmBaseVol = 0.40f;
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
            _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVol, 0.94f));

            _bgmA = gameObject.AddComponent<AudioSource>();
            _bgmA.loop = true;
            _bgmA.playOnAwake = false;

            _bgmB = gameObject.AddComponent<AudioSource>();
            _bgmB.loop = true;
            _bgmB.playOnAwake = false;

            for (int i = 0; i < SfxPoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.loop = false;
                src.playOnAwake = false;
                _sfxPool[i] = src;
            }

            _ambLoopSrc = gameObject.AddComponent<AudioSource>();
            _ambLoopSrc.loop = true;
            _ambLoopSrc.playOnAwake = false;

            string[] names =
            {
                "bgm_ocean_day", "amb_abyss_deep",
                "sfx_click", "sfx_dive_splash", "sfx_fish_hit", "sfx_fish_catch",
                "sfx_shark_roar", "sfx_chest_open", "sfx_coin", "sfx_fanfare",
                "sfx_crit_burst", "sfx_upgrade_levelup",
                "sfx_sonar_ping", "sfx_grid_snap", "sfx_grid_rotate",
                "sfx_foghorn_extract", "sfx_winch_crit"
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
                _duckFactor = Mathf.Lerp(_duckFactor, 0.34f, dt * 10f);
            }
            else
            {
                _duckFactor = Mathf.Lerp(_duckFactor, 1f, dt * 3.5f);
            }

            if (_bgmCrossfade < 1f)
                _bgmCrossfade = Mathf.Min(1f, _bgmCrossfade + dt / 0.45f);

            _abyssIntensity = Mathf.Lerp(_abyssIntensity, _abyssTarget, dt * 2.2f);
            float abyssBgmDip = Mathf.Lerp(1.0f, 0.65f, _abyssIntensity);
            float master = _bgmMuted ? 0f : _bgmBaseVol * _bgmVolume * _duckFactor * abyssBgmDip;
            AudioSource active = _useBgmA ? _bgmA : _bgmB;
            AudioSource prev = _useBgmA ? _bgmB : _bgmA;
            active.volume = master * _bgmCrossfade;
            active.pitch = Mathf.Lerp(active.pitch, _bgmTargetPitch, dt * 5f);
            prev.volume = master * (1f - _bgmCrossfade);
            if (_bgmCrossfade >= 1f && prev.isPlaying) prev.Stop();

            if (_ambLoopSrc != null)
            {
                float ambVol = (_bgmMuted || _abyssIntensity < 0.02f) ? 0f : 0.42f * _bgmVolume * _abyssIntensity * _duckFactor;
                _ambLoopSrc.volume = ambVol;
                if (ambVol > 0.005f)
                {
                    if (_ambLoopSrc.clip == null && _clips.TryGetValue("amb_abyss_deep", out var amb))
                        _ambLoopSrc.clip = amb;
                    if (_ambLoopSrc.clip != null && !_ambLoopSrc.isPlaying)
                        _ambLoopSrc.Play();
                }
                else if (_ambLoopSrc.isPlaying)
                {
                    _ambLoopSrc.Pause();
                }
            }
        }

        public void SetAbyssAmbience(float intensity01)
        {
            _abyssTarget = Mathf.Clamp01(intensity01);
        }

        public void PlayBgm(string name, float vol = 0.40f)
        {
            _bgmBaseVol = vol;
            _bgmTargetPitch = 1f;
            if (_currentBgm == name && ActiveBgmSource != null && ActiveBgmSource.isPlaying) return;
            _currentBgm = name;
            if (_clips.TryGetValue(name, out var clip) && _bgmA != null && _bgmB != null)
            {
                _useBgmA = !_useBgmA;
                AudioSource next = _useBgmA ? _bgmA : _bgmB;
                next.clip = clip;
                next.pitch = 1f;
                next.volume = 0f;
                _bgmCrossfade = 0f;
                if (!_bgmMuted) next.Play();
            }
        }

        AudioSource ActiveBgmSource => _useBgmA ? _bgmA : _bgmB;

        public void SetBgmUrgency(bool urgent)
        {
            _bgmTargetPitch = urgent ? 1.07f : 1.0f;
        }

        public void DuckBgm(float seconds = 0.9f)
        {
            _duckTimer = Mathf.Max(_duckTimer, seconds);
        }

        public void PlayClick() => PlaySfx("sfx_click", 0.72f, 1f, 0.04f);

        public void PlaySfx(string name, float vol = 0.85f, float pitch = 1f, float minGap = 0.045f)
        {
            if (_sfxMuted) return;
            if (!_clips.TryGetValue(name, out var clip)) return;
            float now = Time.unscaledTime;
            if (minGap > 0f && _lastPlayTime.TryGetValue(name, out float last) && now - last < minGap)
                return;
            _lastPlayTime[name] = now;

            AudioSource src = _sfxPool[_sfxCursor];
            _sfxCursor = (_sfxCursor + 1) % SfxPoolSize;
            if (src == null) return;
            src.pitch = Mathf.Clamp(pitch, 0.72f, 1.48f);
            src.PlayOneShot(clip, Mathf.Clamp01(vol * _sfxVolume));
        }

        public void PlayCoinCombo(float vol = 0.84f)
        {
            float now = Time.unscaledTime;
            if (now - _lastCoinTime < 1.35f) _coinCombo = Mathf.Min(8, _coinCombo + 1);
            else _coinCombo = 0;
            _lastCoinTime = now;
            PlaySfx("sfx_coin", vol, 0.96f + _coinCombo * 0.055f, 0.04f);
        }

        public void PlayHighReward(string name = "sfx_fanfare", float vol = 0.92f)
        {
            DuckBgm(1.3f);
            PlaySfx(name, vol, 1f, 0.1f);
        }

        public void SetBgmMuted(bool muted)
        {
            _bgmMuted = muted;
            PlayerPrefs.SetInt(KeyBgmMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
            var active = ActiveBgmSource;
            if (active != null)
            {
                if (muted) active.Pause();
                else if (active.clip != null && !active.isPlaying) active.Play();
            }
        }

        public void SetSfxMuted(bool muted)
        {
            _sfxMuted = muted;
            PlayerPrefs.SetInt(KeySfxMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        void OnPauseAudio()
        {
            if (_bgmA != null && _bgmA.isPlaying) _bgmA.Pause();
            if (_bgmB != null && _bgmB.isPlaying) _bgmB.Pause();
            if (_ambLoopSrc != null && _ambLoopSrc.isPlaying) _ambLoopSrc.Pause();
        }

        void OnResumeAudio()
        {
            if (!_bgmMuted)
            {
                var active = ActiveBgmSource;
                if (active != null && active.clip != null && !active.isPlaying)
                    active.Play();
            }
        }
    }
}
