#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR
#define BLUEDIVER_WX_RUNTIME
#endif
using System;
using System.Collections.Generic;
using BlueDiver.Sim;
using Gp.PublishSdk;
using UnityEngine;
#if BLUEDIVER_WX_RUNTIME
using WeChatWASM;
#endif

namespace BlueDiver.Platform
{
    /// <summary>
    /// 工作室统一发行底座薄封装（com.gp.publish-sdk）：
    /// 负责微信初始化、双槽防坏档存档、经分埋点、隐私合规门、分享菜单、触觉反馈与微信音频生命周期。
    /// </summary>
    public static class PlatformService
    {
        public static bool Initialized { get; private set; }
        public static bool IsWeChatRuntime
        {
            get
            {
#if BLUEDIVER_WX_RUNTIME
                return true;
#else
                return false;
#endif
            }
        }

        public static event Action AudioShouldPause;
        public static event Action AudioShouldResume;

        static bool _sessionTracked;
        static string SaveBackupKey => CloudConfig.SaveSlotKey + "_bak";
        public static string LocalUid { get; private set; } = "";
        public static string ShortPlayerId => string.IsNullOrEmpty(LocalUid) ? "BD-000001" : ("BD-" + (LocalUid.Length >= 8 ? LocalUid.Substring(LocalUid.Length - 8).ToUpperInvariant() : LocalUid.ToUpperInvariant()));
        public static bool HapticEnabled { get; private set; } = true;

        public static void SetHapticEnabled(bool enabled)
        {
            HapticEnabled = enabled;
            PlayerPrefs.SetInt(CloudConfig.GameKey + "_haptic", enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (enabled) VibrateLight();
        }

        public static void CopyToClipboard(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
#if BLUEDIVER_WX_RUNTIME
            try { WX.SetClipboardData(new SetClipboardDataOption { data = text }); return; } catch { }
#endif
            GUIUtility.systemCopyBuffer = text;
        }

        public static void Boot()
        {
            if (Initialized) return;
            Initialized = true;
            HapticEnabled = PlayerPrefs.GetInt(CloudConfig.GameKey + "_haptic", 1) != 0;

            PublishSdk.Init(new PublishSdkInitOptions
            {
                GameKey = CloudConfig.GameKey,
                AppVersion = AppVersionInfo.RawVersion,
                PrimaryOrigin = CloudConfig.BaseUrl,
                FallbackOrigin = CloudConfig.AltUrl,
                ManageIdentityCacheKey = CloudConfig.ManageIdentityKey,
                IsWeChatProvider = () => IsWeChatRuntime,
                IsDevtoolsProvider = IsWeChatDevtools,
                PlatformNameProvider = () => IsWeChatRuntime ? "wechat" : Application.platform.ToString().ToLowerInvariant(),
            });

#if BLUEDIVER_WX_RUNTIME
            try
            {
                WX.InitSDK(_ =>
                {
                    WxLoadingPage.Hide();
                    WX.ShowShareMenu(new ShowShareMenuOption
                    {
                        withShareTicket = true,
                        menus = new[] { "shareAppMessage", "shareTimeline" }
                    });
                    WX.OnShareAppMessage(new WXShareAppMessageParam
                    {
                        title = CloudConfig.ShareTitle,
                        imageUrl = CloudConfig.ShareImageUrl,
                        query = "from=share_card"
                    });
                    WX.OnShareTimeline(resolve =>
                    {
                        resolve?.Invoke(new OnShareTimelineListenerResult
                        {
                            title = CloudConfig.ShareTitle,
                            imageUrl = CloudConfig.ShareImageUrl,
                            query = "from=share_timeline"
                        });
                    });
                    WX.OnShow(_ => AudioShouldResume?.Invoke());
                    WX.OnHide(_ => AudioShouldPause?.Invoke());
                    WX.OnAudioInterruptionBegin(_ => AudioShouldPause?.Invoke());
                    WX.OnAudioInterruptionEnd(_ => AudioShouldResume?.Invoke());
                    WxPrivacyGate.EnsurePrivacy(null, true, null);
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Platform] WX.InitSDK warning: " + e.Message);
            }
#endif
            PublishSdk.Analytics.TrackBootMilestone("bluediver_boot", 0L, null);
            EnsureLocalSession();
        }

        static void EnsureLocalSession()
        {
            if (_sessionTracked) return;
            _sessionTracked = true;
            string uid = PlayerPrefs.GetString(CloudConfig.GameKey + "_local_uid", "");
            if (string.IsNullOrEmpty(uid))
            {
                uid = "bd_" + Guid.NewGuid().ToString("N").Substring(0, 12);
                PlayerPrefs.SetString(CloudConfig.GameKey + "_local_uid", uid);
                PlayerPrefs.Save();
            }
            LocalUid = uid;
            PublishSdk.Analytics.SetUserId(uid, trackLogin: true, flushImmediately: false);
            PublishSdk.Analytics.TrackSessionStart("bluediver_demo", "style_a_ghibli");
        }

        public static bool IsWeChatDevtools()
        {
#if BLUEDIVER_WX_RUNTIME
            try
            {
                var info = WX.GetSystemInfoSync();
                return info != null && string.Equals(info.platform, "devtools", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
#elif UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }

        public static PlayerProgress LoadProgress()
        {
            try
            {
                string raw = LocalDualSlotStore.ReadWithBackupFallback(
                    PlayerPrefsPublishStorage.Default, CloudConfig.SaveSlotKey, SaveBackupKey);
                if (!string.IsNullOrEmpty(raw))
                {
                    var p = JsonUtility.FromJson<PlayerProgress>(raw);
                    if (p != null) return p;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Platform] LoadProgress fallback: " + e.Message);
            }
            return new PlayerProgress();
        }

        public static void SaveProgress(PlayerProgress p)
        {
            if (p == null) return;
            try
            {
                LocalDualSlotStore.WriteWithBackupRotation(
                    PlayerPrefsPublishStorage.Default, CloudConfig.SaveSlotKey, SaveBackupKey, JsonUtility.ToJson(p));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Platform] SaveProgress failed: " + e.Message);
            }
        }

        public static void TrackEvent(string eventName, Dictionary<string, object> extra = null)
        {
            if (!Initialized) return;
            PublishSdk.Analytics.Track(eventName, extra);
        }

        public static void VibrateLight()
        {
            if (!HapticEnabled) return;
#if BLUEDIVER_WX_RUNTIME
            try { WX.VibrateShort(new VibrateShortOption { type = "light" }); } catch { }
#endif
        }

        public static void VibrateMedium()
        {
            if (!HapticEnabled) return;
#if BLUEDIVER_WX_RUNTIME
            try { WX.VibrateShort(new VibrateShortOption { type = "medium" }); } catch { }
#endif
        }

        public static void ShareToFriend(string customTitle = null)
        {
#if BLUEDIVER_WX_RUNTIME
            try
            {
                WX.ShareAppMessage(new ShareAppMessageOption
                {
                    title = string.IsNullOrEmpty(customTitle) ? CloudConfig.ShareTitle : customTitle,
                    imageUrl = CloudConfig.ShareImageUrl,
                    query = "from=share_btn"
                });
            }
            catch (Exception e) { Debug.LogWarning("[Platform] Share warning: " + e.Message); }
#endif
        }

        public static void OpenPrivacyContract(Action onDone = null)
        {
#if BLUEDIVER_WX_RUNTIME
            try { WxPrivacyGate.EnsurePrivacy(null, true, _ => onDone?.Invoke()); return; } catch { }
#endif
            onDone?.Invoke();
        }

        public static void RecordRewardedAdSuccess(string placement)
        {
            if (!Initialized) return;
            PublishSdk.Analytics.Track("ad_entry_show", new Dictionary<string, object> { { "placement", placement } });
            PublishSdk.Analytics.Track("ad_reward_granted", new Dictionary<string, object> { { "placement", placement } });
        }
    }
}
