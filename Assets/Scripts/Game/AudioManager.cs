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

        AudioSource _bgm;
        AudioSource _sfx;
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

            _bgm = gameObject.AddComponent<AudioSource>();
            _bgm.loop = true;
            _bgm.playOnAwake = false;

            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.loop = false;
            _sfx.playOnAwake = false;

            string[] names =
            {
                "bgm_ocean_day", "bgm_sushi_night",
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
            if (_bgm == null) return;
            if (_duckTimer > 0f)
            {
                _duckTimer -= Time.unscaledDeltaTime;
                _duckFactor = Mathf.Lerp(_duckFactor, 0.35f, Time.unscaledDeltaTime * 10f);
            }
            else
            {
                _duckFactor = Mathf.Lerp(_duckFactor, 1f, Time.unscaledDeltaTime * 3.5f);
            }
            _bgm.volume = _bgmMuted ? 0f : _bgmBaseVol * _bgmVolume * _duckFactor;
        }

        public void PlayBgm(string trackName)
        {
            if (_bgm == null || _currentBgm == trackName) return;
            if (!_clips.TryGetValue(trackName, out var clip) || clip == null) return;
            _currentBgm = trackName;
            _bgm.clip = clip;
            _bgm.volume = _bgmMuted ? 0f : _bgmBaseVol * _bgmVolume;
            _bgm.Play();
        }

        public void SetBgmMuted(bool muted)
        {
            _bgmMuted = muted;
            PlayerPrefs.SetInt(KeyBgmMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
            if (_bgm != null) _bgm.volume = muted ? 0f : _bgmBaseVol * _bgmVolume * _duckFactor;
        }

        public void SetSfxMuted(bool muted)
        {
            _sfxMuted = muted;
            PlayerPrefs.SetInt(KeySfxMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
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
            if (_sfxMuted || _sfx == null) return;
            if (!_clips.TryGetValue(name, out var clip) || clip == null) return;
            float now = Time.unscaledTime;
            if (minGap > 0f && _lastPlayTime.TryGetValue(name, out float last) && now - last < minGap)
                return;
            _lastPlayTime[name] = now;
            _sfx.pitch = Mathf.Clamp(pitch, 0.72f, 1.45f);
            _sfx.PlayOneShot(clip, vol * _sfxVolume);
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
            if (_bgm != null && _bgm.isPlaying) _bgm.Pause();
        }

        void OnResumeAudio()
        {
            if (_bgm != null && !_bgmMuted && _bgm.clip != null && !_bgm.isPlaying)
                _bgm.UnPause();
        }
    }
}
