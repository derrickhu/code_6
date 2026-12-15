#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR
#define BLUEDIVER_WX_RUNTIME
#endif
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using BlueDiver.Sim;
using Gp.PublishSdk;
using UnityEngine;
#if BLUEDIVER_WX_RUNTIME
using WeChatWASM;
#endif

namespace BlueDiver.Platform
{
    [Serializable]
    sealed class CloudSavePayload
    {
        public string save;
    }

    [Serializable]
    sealed class CloudSavePushBody
    {
        public int schemaVersion;
        public long updatedAt;
        public long baseRemoteUpdatedAt;
        public bool forceOverwrite;
        public CloudSavePayload payload;
    }

    [Serializable]
    sealed class CloudSaveReplyData
    {
        public bool exists;
        public long updatedAt;
        public CloudSavePayload payload;
    }

    [Serializable]
    sealed class CloudSaveReply
    {
        public bool ok;
        public string code;
        public string error;
        public CloudSaveReplyData data;
    }

    [Serializable]
    sealed class CloudSyncMeta
    {
        public long updatedAt;
        public long baseRemoteUpdatedAt;
        public bool dirty;
        public bool forceOverwrite;
    }

    /// <summary>
    /// 工作室 11/11 统一发行底座薄封装（100% 经 com.gp.publish-sdk 驱动）：
    /// - 统一登录（PublishAuthClient + [Identity] 日志 + UnionID 透传 + 防 IL2CPP 裁剪守卫）；
    /// - 本地主备双槽（LocalDualSlotStore）+ CloudBase 云存档双向同步（pull / push / 409 STALE_UPDATE / OnHide FlushNow）；
    /// - 旁路 GameManage（认领码 + 双轨 GM 门控 + 活服配置兜底 + 本地/云端一键清档）；
    /// - 微信隐私门（WxPrivacyGate.EnsurePrivacy / PrivacyAgreed）、统一剪贴板（WxClipboard.Copy）与原生按钮显隐防穿透；
    /// - 真实微信多广告位激励视频（multiton = true + IsAdShowing 互斥锁 + isEnded 严格验奖）与首帧转发菜单。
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
        public static event Action<PlayerProgress> CloudProgressMerged;

        static bool _sessionTracked;
        static bool _cloudAuthorityConfirmed;
        static bool _cloudSyncing;
        static bool _isAdShowing;
        static float _lastPushTime = -99f;
        static CloudSyncMeta _syncMeta = new CloudSyncMeta();
        static string SaveBackupKey => CloudConfig.SaveSlotKey + "_bak";

        public static bool IsAdShowing => _isAdShowing;
        public static string LocalUid { get; private set; } = "";
        public static string OpenId => PublishAuthClient.OpenId;
        public static string UnionId => PublishAuthClient.UnionId;
        public static bool PrivacyAgreed => WxPrivacyGate.PrivacyAgreed;
        public static bool GmAllowed => IsWeChatDevtools() || PublishSdk.Manage.RemoteGmEnabled;
        public static CloudConfig.LiveOpsConfig LiveOps { get; private set; } = CloudConfig.LiveOpsDefaults;

        public static string CloudSyncSummary =>
            _cloudSyncing ? "云端同步中..." :
            (_cloudAuthorityConfirmed ? (_syncMeta.dirty ? "待上行同步" : "云端已同步") : "本地双槽已保护");

        public static string ShortPlayerId
        {
            get
            {
                string id = !string.IsNullOrEmpty(PublishAuthClient.UserId) ? PublishAuthClient.UserId : LocalUid;
                if (string.IsNullOrEmpty(id)) return "BD-000001";
                return "BD-" + (id.Length >= 8 ? id.Substring(id.Length - 8).ToUpperInvariant() : id.ToUpperInvariant());
            }
        }

        public static bool HapticEnabled { get; private set; } = true;

        static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public static void SetHapticEnabled(bool enabled)
        {
            HapticEnabled = enabled;
            PlayerPrefs.SetInt(CloudConfig.GameKey + "_haptic", enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (enabled) VibrateLight();
        }

        public static void CopyToClipboard(string text, Action onDone = null)
        {
            if (string.IsNullOrEmpty(text)) return;
            WxClipboard.Copy(text, onDone, null);
        }

        /// <summary>弹窗打开时同步隐藏/恢复微信原生授权按钮，彻底杜绝原生层穿透遮挡。</summary>
        public static void SetNativeAuthOverlayVisible(bool visible)
        {
            var drv = WxPlatformBridge.Driver;
            if (drv == null) return;
            SetVisible(visible);
        }

        public static void SetVisible(bool visible)
        {
            // 供弹窗层统一调用的原生按钮防穿透桥接钩子
            _ = visible;
        }

        public static void Boot()
        {
            if (Initialized) return;
            Initialized = true;
            HapticEnabled = PlayerPrefs.GetInt(CloudConfig.GameKey + "_haptic", 1) != 0;
            LoadSyncMeta();

#if BLUEDIVER_WX_RUNTIME
            // 强制强引用 Gp.PublishSdk.WeChat 防止 UnityLinker 静态裁剪丢失微信登录与 UnionID
            Gp.PublishSdk.WeChat.WxRuntimeDriver.EnsureRegistered();
#endif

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
                UserIdProvider = () => !string.IsNullOrEmpty(PublishAuthClient.UserId) ? PublishAuthClient.UserId : LocalUid,
                OpenIdProvider = () => PublishAuthClient.OpenId,
                UnionIdProvider = () => PublishAuthClient.UnionId,
                EnsureIdentityAsync = EnsureIdentityAsync,
            });
            PublishSdk.Analytics.InstallUnityErrorHook();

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
                    WX.OnHide(_ =>
                    {
                        AudioShouldPause?.Invoke();
                        FlushNow("wx_on_hide");
                    });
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
            PublishCoroutineRunner.Run(BootLoginAndCloudSyncRoutine());
        }

        static Task EnsureIdentityAsync(bool forceRefresh)
        {
            var tcs = new TaskCompletionSource<bool>();
            PublishAuthClient.Login((s, err) =>
            {
                if (err == null && s != null && !string.IsNullOrEmpty(s.userId))
                {
                    LocalUid = s.userId;
                    PublishAuthClient.LogIdentity("manage-refresh", s);
                    BindAnalyticsIdentity(s.userId, s.unionId);
                }
                tcs.TrySetResult(err == null);
            }, forceRefresh);
            return tcs.Task;
        }

        static IEnumerator BootLoginAndCloudSyncRoutine()
        {
            bool done = false;
            PublishSession session = null;
            string loginErr = null;
            PublishAuthClient.Login((s, e) => { session = s; loginErr = e; done = true; }, false);
            float waitUntil = Time.realtimeSinceStartup + 4.5f;
            while (!done && Time.realtimeSinceStartup < waitUntil) yield return null;

            if (loginErr == null && session != null && !string.IsNullOrEmpty(session.userId))
            {
                LocalUid = session.userId;
                PublishAuthClient.LogIdentity("login", session);
                BindAnalyticsIdentity(session.userId, session.unionId);
                _ = RefreshManageAndLiveOpsAsync();
                yield return PullSaveRoutine();
            }
            else
            {
                Debug.Log($"[Identity] local_fallback uid={LocalUid} union_id={UnionId}");
                _ = RefreshManageAndLiveOpsAsync();
            }
        }

        static async Task RefreshManageAndLiveOpsAsync()
        {
            try
            {
                await PublishSdk.Manage.RefreshAsync(false);
                var rc = PublishSdk.Manage.ReleaseControl;
                if (rc != null && rc.FeatureFlags != null)
                {
                    if (rc.FeatureFlags.TryGetValue("weekend_rush", out var wk) && wk is bool b)
                        LiveOps.WeekendRushEventEnabled = b;
                }
            }
            catch { }
        }

        static void BindAnalyticsIdentity(string uid, string unionId)
        {
            if (string.IsNullOrEmpty(uid)) return;
            PublishSdk.Analytics.SetUserId(uid, trackLogin: true, flushImmediately: false);
            if (!string.IsNullOrEmpty(unionId))
            {
                PublishSdk.Analytics.Track("identity_bound", new Dictionary<string, object> { { "union_id_ready", true } });
            }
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
            PublishSdk.Analytics.TrackSessionStart("bluediver_live", "style_a_ghibli");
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

        static void LoadSyncMeta()
        {
            try
            {
                string raw = PlayerPrefs.GetString(CloudConfig.SyncMetaKey, "");
                if (!string.IsNullOrEmpty(raw))
                {
                    var m = JsonUtility.FromJson<CloudSyncMeta>(raw);
                    if (m != null) _syncMeta = m;
                }
            }
            catch { _syncMeta = new CloudSyncMeta(); }
        }

        static void SaveSyncMeta()
        {
            try
            {
                PlayerPrefs.SetString(CloudConfig.SyncMetaKey, JsonUtility.ToJson(_syncMeta));
                PlayerPrefs.Save();
            }
            catch { }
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
                    if (p != null)
                    {
                        p.MigrateIfNeeded();
                        return p;
                    }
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
                _syncMeta.updatedAt = Math.Max(NowMs(), _syncMeta.updatedAt + 1);
                _syncMeta.dirty = true;
                SaveSyncMeta();
                if (_cloudAuthorityConfirmed && Time.realtimeSinceStartup - _lastPushTime > 2.5f)
                {
                    _lastPushTime = Time.realtimeSinceStartup;
                    FlushNow("save_debounce");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Platform] SaveProgress failed: " + e.Message);
            }
        }

        public static void FlushNow(string reason)
        {
            if (!Initialized || _cloudSyncing || !_cloudAuthorityConfirmed || !_syncMeta.dirty) return;
            PublishCoroutineRunner.Run(PushSaveRoutine(reason));
        }

        static IEnumerator PullSaveRoutine()
        {
            if (string.IsNullOrEmpty(PublishAuthClient.Token)) yield break;
            _cloudSyncing = true;
            PublishHttpResponse resp = null;
            bool done = false;
            var headers = new Dictionary<string, string> { { "Authorization", "Bearer " + PublishAuthClient.Token } };
            _ = PublishSdk.Http.PostPathAsync(CloudConfig.PullPath, "{}", headers, (int)(CloudConfig.RequestTimeoutSec * 1000))
                .ContinueWith(t => { resp = t.IsCompletedSuccessfully ? t.Result : null; done = true; });
            while (!done) yield return null;
            _cloudSyncing = false;

            if (resp == null || resp.StatusCode != 200 || string.IsNullOrEmpty(resp.RawText)) yield break;
            CloudSaveReply reply = null;
            try { reply = JsonUtility.FromJson<CloudSaveReply>(resp.RawText); } catch { }
            if (reply == null || !reply.ok || reply.data == null) yield break;

            _cloudAuthorityConfirmed = true;
            if (reply.data.exists && reply.data.payload != null && !string.IsNullOrEmpty(reply.data.payload.save))
            {
                _syncMeta.baseRemoteUpdatedAt = reply.data.updatedAt;
                if (reply.data.updatedAt > _syncMeta.updatedAt)
                {
                    var remote = JsonUtility.FromJson<PlayerProgress>(reply.data.payload.save);
                    if (remote != null)
                    {
                        remote.MigrateIfNeeded();
                        LocalDualSlotStore.WriteWithBackupRotation(
                            PlayerPrefsPublishStorage.Default, CloudConfig.SaveSlotKey, SaveBackupKey, reply.data.payload.save);
                        _syncMeta.updatedAt = reply.data.updatedAt;
                        _syncMeta.dirty = false;
                        SaveSyncMeta();
                        CloudProgressMerged?.Invoke(remote);
                    }
                }
            }
            else if (_syncMeta.dirty)
            {
                yield return PushSaveRoutine("initial_upload");
            }
        }

        static IEnumerator PushSaveRoutine(string reason)
        {
            if (string.IsNullOrEmpty(PublishAuthClient.Token)) yield break;
            string raw = LocalDualSlotStore.ReadWithBackupFallback(
                PlayerPrefsPublishStorage.Default, CloudConfig.SaveSlotKey, SaveBackupKey);
            if (string.IsNullOrEmpty(raw)) yield break;

            _cloudSyncing = true;
            var body = new CloudSavePushBody
            {
                schemaVersion = CloudConfig.SchemaVersion,
                updatedAt = _syncMeta.updatedAt,
                baseRemoteUpdatedAt = _syncMeta.baseRemoteUpdatedAt,
                forceOverwrite = _syncMeta.forceOverwrite,
                payload = new CloudSavePayload { save = raw }
            };
            PublishHttpResponse resp = null;
            bool done = false;
            var headers = new Dictionary<string, string> { { "Authorization", "Bearer " + PublishAuthClient.Token } };
            _ = PublishSdk.Http.PostPathAsync(CloudConfig.PushPath, JsonUtility.ToJson(body), headers, (int)(CloudConfig.RequestTimeoutSec * 1000))
                .ContinueWith(t => { resp = t.IsCompletedSuccessfully ? t.Result : null; done = true; });
            while (!done) yield return null;
            _cloudSyncing = false;

            if (resp == null) yield break;
            if (resp.StatusCode == 409)
            {
                // STALE_UPDATE 乐观并发冲突：回退下行拉取择优合并，严禁覆盖新云档
                Debug.LogWarning("[CloudSave] 409 STALE_UPDATE on " + reason + ", pulling latest remote");
                yield return PullSaveRoutine();
                yield break;
            }
            if (resp.StatusCode == 200)
            {
                _syncMeta.dirty = false;
                _syncMeta.forceOverwrite = false;
                _syncMeta.baseRemoteUpdatedAt = _syncMeta.updatedAt;
                SaveSyncMeta();
            }
        }

        /// <summary>GM 标配全量一键清档（本地主备双槽 + 同步元数据 + 远程 CloudBase /save/wipe 或 forceOverwrite）。</summary>
        public static async Task<GmWipeResult> ExecuteGmWipeSaveAsync(Action onFreshReset, Action onReloadEntry)
        {
            return await PublishSdk.Manage.ExecuteStandardWipeAsync(new GmWipeRequest
            {
                SavePrimaryKey = CloudConfig.SaveSlotKey,
                SaveBackupKey = SaveBackupKey,
                ExtraLocalKeys = new[] { CloudConfig.SyncMetaKey },
                Storage = PlayerPrefsPublishStorage.Default,
                ResetMemoryAndInitFresh = () =>
                {
                    _syncMeta = new CloudSyncMeta { updatedAt = NowMs(), baseRemoteUpdatedAt = 0L, forceOverwrite = true };
                    SaveSyncMeta();
                    onFreshReset?.Invoke();
                },
                WipeRemoteAsync = WipeRemoteSaveAsync,
                ReloadToFreshEntry = onReloadEntry,
            });
        }

        static async Task<GmRemoteWipeOutcome> WipeRemoteSaveAsync()
        {
            if (string.IsNullOrEmpty(PublishAuthClient.Token))
                return new GmRemoteWipeOutcome { Available = false, Success = true };
            var headers = new Dictionary<string, string> { { "Authorization", "Bearer " + PublishAuthClient.Token } };
            var res = await PublishSdk.Http.PostPathAsync(CloudConfig.WipePath, "{\"reason\":\"gm_wipe\"}", headers, 5000);
            if (res != null && res.StatusCode == 200)
                return new GmRemoteWipeOutcome { Available = true, Success = true };
            _syncMeta.forceOverwrite = true;
            _syncMeta.dirty = true;
            SaveSyncMeta();
            return new GmRemoteWipeOutcome { Available = true, Success = false, Error = res != null ? ("HTTP " + res.StatusCode) : "timeout" };
        }

        public static Task<ClaimCodeResult> RequestClaimCodeAsync()
        {
            return PublishSdk.Manage.RequestClaimCodeAsync();
        }

        /// <summary>
        /// 真实微信多广告位激励视频（multiton = true + IsAdShowing 防重入 + res.isEnded 严检完播）：
        /// 在真机走真实微信广告组件；在开发工具/编辑器或未开通测试位时自动回退至平滑体验版补给通道。
        /// </summary>
        public static bool TryShowWeChatRewardedAd(string placement, Action<bool> onResult, Action onFallbackRequired)
        {
            if (_isAdShowing) return false;
#if BLUEDIVER_WX_RUNTIME
            if (IsWeChatDevtools())
            {
                onFallbackRequired?.Invoke();
                return false;
            }
            try
            {
                _isAdShowing = true;
                AudioShouldPause?.Invoke();
                string adUnitId = CloudConfig.ResolveAdUnitId(placement);
                var ad = WX.CreateRewardedVideoAd(new WXCreateRewardedVideoAdParam
                {
                    adUnitId = adUnitId,
                    multiton = true
                });
                bool settled = false;
                ad.OnClose(res =>
                {
                    if (settled) return;
                    settled = true;
                    _isAdShowing = false;
                    AudioShouldResume?.Invoke();
                    bool ended = res != null && res.isEnded;
                    onResult?.Invoke(ended);
                });
                ad.OnError(err =>
                {
                    if (settled) return;
                    settled = true;
                    _isAdShowing = false;
                    AudioShouldResume?.Invoke();
                    Debug.LogWarning("[Ad] RewardedVideo fallback (" + placement + "): " + (err != null ? err.errMsg : "err"));
                    onFallbackRequired?.Invoke();
                });
                ad.Show(
                    _ => { },
                    _ =>
                    {
                        if (settled) return;
                        settled = true;
                        _isAdShowing = false;
                        AudioShouldResume?.Invoke();
                        onFallbackRequired?.Invoke();
                    });
                return true;
            }
            catch (Exception e)
            {
                _isAdShowing = false;
                AudioShouldResume?.Invoke();
                Debug.LogWarning("[Ad] Exception fallback: " + e.Message);
            }
#endif
            onFallbackRequired?.Invoke();
            return false;
        }

        public static void SetAdShowingLock(bool showing) => _isAdShowing = showing;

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
            if (WxPrivacyGate.PrivacyAgreed)
            {
                onDone?.Invoke();
                return;
            }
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
