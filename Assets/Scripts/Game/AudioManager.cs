using System.Collections.Generic;
using BlueDiver.Platform;
using UnityEngine;

namespace BlueDiver.Game
{
    /// <summary>
    /// 《蓝洞食堂》音频管理器：
    /// - 自动管理白天海洋 BGM 与夜晚寿司屋 BGM 无缝切换；
    /// - 加载 12 轨经 master_audio.py 压限对齐的零迟滞 Foley SFX；
    /// - 支持连捕/收金币递增升调、Boss/打烊 BGM 闪避与微信来电中断恢复。
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        AudioSource _bgm;
        AudioSource _sfx;
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        string _currentBgm = "";
        float _bgmBaseVol = 0.42f;
        float _duckTimer;
        float _duckFactor = 1f;
        float _lastCoinTime;
        int _coinCombo;
        bool _bgmMuted;
        bool _sfxMuted;

        public bool BgmMuted => _bgmMuted;
        public bool SfxMuted => _sfxMuted;

        public static AudioManager Create(Transform parent, bool bgmMuted, bool sfxMuted)
        {
            var go = new GameObject("AudioManager");
            go.transform.SetParent(parent, false);
            var mgr = go.AddComponent<AudioManager>();
            mgr.Init(bgmMuted, sfxMuted);
            return mgr;
        }

        void Init(bool bgmMuted, bool sfxMuted)
        {
            Instance = this;
            _bgmMuted = bgmMuted;
            _sfxMuted = sfxMuted;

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
                "sfx_wasabi_grind", "sfx_coin", "sfx_fanfare"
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
            _bgm.volume = _bgmMuted ? 0f : _bgmBaseVol * _duckFactor;
        }

        public void PlayBgm(string trackName)
        {
            if (_bgm == null || _currentBgm == trackName) return;
            if (!_clips.TryGetValue(trackName, out var clip) || clip == null) return;
            _currentBgm = trackName;
            _bgm.clip = clip;
            _bgm.volume = _bgmMuted ? 0f : _bgmBaseVol;
            _bgm.Play();
        }

        public void SetBgmMuted(bool muted)
        {
            _bgmMuted = muted;
            if (_bgm != null) _bgm.volume = muted ? 0f : _bgmBaseVol * _duckFactor;
        }

        public void SetSfxMuted(bool muted) => _sfxMuted = muted;

        public void DuckBgm(float seconds = 1.4f) => _duckTimer = Mathf.Max(_duckTimer, seconds);

        public void Play(string name, float vol = 0.85f, float pitch = 1f)
        {
            if (_sfxMuted || _sfx == null) return;
            if (!_clips.TryGetValue(name, out var clip) || clip == null) return;
            _sfx.pitch = Mathf.Clamp(pitch, 0.72f, 1.45f);
            _sfx.PlayOneShot(clip, vol);
        }

        public void PlayClick() => Play("sfx_click", 0.78f, Random.Range(0.97f, 1.04f));

        public void PlayCoinCombo()
        {
            if (Time.unscaledTime - _lastCoinTime < 1.3f) _coinCombo = Mathf.Min(8, _coinCombo + 1);
            else _coinCombo = 0;
            _lastCoinTime = Time.unscaledTime;
            Play("sfx_coin", 0.86f, 1.0f + _coinCombo * 0.045f);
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
