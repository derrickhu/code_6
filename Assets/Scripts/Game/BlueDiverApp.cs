using System;
using System.Collections;
using BlueDiver.Platform;
using BlueDiver.Sim;
using Gp.PublishSdk;
using UnityEngine;
using UnityEngine.UI;

namespace BlueDiver.Game
{
    public enum AppScreen
    {
        Loading = 0,
        HarborHub = 1,
        VoyageSea = 2,
        Appraisal = 3,
    }

    /// <summary>
    /// 《暗潮摸金船》（code_6）纯 IAA 核心闭环总控：
    /// 工作室 v2.0 统一合规启动封面 → 迷雾码头主城 ⇄ 暗潮摸金出海（探照寻船+环形打捞+俄方块拼舱+海怪追撤）→ 码头黑市大红鉴宝台。
    /// </summary>
    public sealed class BlueDiverApp : MonoBehaviour
    {
        public static BlueDiverApp Instance { get; private set; }

        public PlayerProgress Progress { get; private set; }
        public AppScreen CurrentScreen { get; private set; } = AppScreen.Loading;
        public HarborHubView HarborHub => _harborHub;
        public VoyageSeaView VoyageView => _voyageView;
        public AppraisalModalView AppraisalView => _appraisalView;

        PublishLoadingView _loadingView;
        bool _loadingAuditOverride;

        HarborHubView _harborHub;
        VoyageSeaView _voyageView;
        AppraisalModalView _appraisalView;

        GameObject _adOverlay;
        Text _adCountdownText;
        Text _adPlacementText;
        Image _adFill;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (Instance != null) return;
            var go = new GameObject("BlueDiverApp");
            DontDestroyOnLoad(go);
            go.AddComponent<BlueDiverApp>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;

            PublishLoadingView.SuppressAutoHide();
            PlatformService.Boot();
            PlatformService.CloudProgressMerged += OnCloudProgressMerged;
            Progress = PlatformService.LoadProgress();
            PortraitViewport.Init(transform);
            AudioManager.Create(transform, Progress.BgmMuted, Progress.SfxMuted);

            BuildAdOverlay();

            _harborHub = HarborHubView.Create(PortraitViewport.PhoneRoot, this);
            _voyageView = VoyageSeaView.Create(PortraitViewport.PhoneRoot, this);
            _appraisalView = AppraisalModalView.Create(PortraitViewport.PhoneRoot, this);
            _harborHub.SetVisible(false);
            _voyageView.SetVisible(false);
            _appraisalView.SetVisible(false);

            VfxOverlay.Create(PortraitViewport.PhoneRoot);
            PortraitViewport.FloatLayer.SetAsLastSibling();
            if (_adOverlay != null) _adOverlay.transform.SetAsLastSibling();

            OpenStudioLoadingView();
            StartCoroutine(RunLoadingFlow());
        }

        PublishLoadingOptions CreateLoadingOptions() => new PublishLoadingOptions
        {
            ParentRoot = PortraitViewport.PhoneRoot,
            UseFullCanvas = true,
            Boot = true,
            AutoHideWeChatCover = true,
            CoverResourcePath = "Art/UI/loading_cover",
            BarFillResourcePath = "Art/UI/loading_bar_fill",
            BarHeadResourcePath = "Art/UI/loading_bar_head",
            CopyrightOwner = CloudConfig.CopyrightOwner,
            AgeRatingLabel = ComplianceConstants.CadpaAge12,
            CompleteText = "启航摸金",
            DefaultPhaseText = "正在驶入迷雾沉船海区...",
            WeChatHandoffPhaseText = "正在同步云端存档...",
            StatusFont = UiKit.FontBold,
            VersionFont = UiKit.FontBold,
            BarW = PublishLoadingView.DefaultBarW,
            BarH = PublishLoadingView.DefaultBarH,
            BarBottom = PublishLoadingView.DefaultBarBottom,
            TextBottom = PublishLoadingView.DefaultTextBottom,
            TextHeight = PublishLoadingView.DefaultTextHeight,
            VersionCenterBottom = PublishLoadingView.DefaultVersionCenterBottom,
            MinSeconds = 0.90f,
            WeChatHandoffMinSeconds = 0.36f,
            WeChatStartFill = 0.86f,
            FadeDuration = 0.26f,
        };

        void OpenStudioLoadingView()
        {
            if (_loadingView != null) return;
            _loadingView = PublishLoadingView.Open(CreateLoadingOptions(), transform);
            _loadingView.BringToFront();
            _ = ComplianceConstants.CadpaAge12;
            _ = ComplianceConstants.HealthGameNotice;
            _ = CloudConfig.CopyrightOwner;
            _ = AppVersionInfo.Display;
        }

        void OnDestroy()
        {
            PlatformService.CloudProgressMerged -= OnCloudProgressMerged;
        }

        void OnCloudProgressMerged(PlayerProgress remote)
        {
            if (remote == null) return;
            Progress = MergeCloudSave(Progress, remote);
            if (CurrentScreen == AppScreen.HarborHub && _harborHub != null) _harborHub.Refresh();
        }

        /// <summary>单调进度防回退合并：严禁低进度云端快照覆写本地已解锁海域、改装等级、航次或图鉴！</summary>
        public static PlayerProgress MergeCloudSave(PlayerProgress local, PlayerProgress cloud)
        {
            if (local == null) return cloud ?? new PlayerProgress();
            if (cloud == null) return local;

            int localScore = ComputeProgressScore(local);
            int cloudScore = ComputeProgressScore(cloud);
            var primary = cloudScore > localScore ? cloud : local;
            var secondary = cloudScore > localScore ? local : cloud;

            primary.CargoLevel = Math.Max(local.CargoLevel, cloud.CargoLevel);
            primary.EngineLevel = Math.Max(local.EngineLevel, cloud.EngineLevel);
            primary.WinchLevel = Math.Max(local.WinchLevel, cloud.WinchLevel);
            primary.HullLevel = Math.Max(local.HullLevel, cloud.HullLevel);
            primary.SonarLevel = Math.Max(local.SonarLevel, cloud.SonarLevel);
            primary.UnlockedZoneMax = Math.Max(local.UnlockedZoneMax, cloud.UnlockedZoneMax);
            primary.SelectedZoneIndex = Math.Min(primary.UnlockedZoneMax, Math.Max(0, primary.SelectedZoneIndex));
            primary.VoyageCount = Math.Max(local.VoyageCount, cloud.VoyageCount);
            primary.BestSingleHaul = Math.Max(local.BestSingleHaul, cloud.BestSingleHaul);
            primary.Gold = Math.Max(primary.Gold, secondary.Gold);
            primary.TutorialCompleted = local.TutorialCompleted || cloud.TutorialCompleted;

            if (secondary.Codex != null)
            {
                for (int i = 0; i < secondary.Codex.Count; i++)
                {
                    var s = secondary.Codex[i];
                    if (s == null || string.IsNullOrEmpty(s.LootId)) continue;
                    var dst = primary.GetOrCreateCodex(s.LootId);
                    dst.Discovered = dst.Discovered || s.Discovered;
                    dst.BestValue = Math.Max(dst.BestValue, s.BestValue);
                    dst.TotalExtracted = Math.Max(dst.TotalExtracted, s.TotalExtracted);
                }
            }
            return primary;
        }

        static int ComputeProgressScore(PlayerProgress p)
        {
            if (p == null) return 0;
            return p.UnlockedZoneMax * 10000
                + (p.CargoLevel + p.EngineLevel + p.WinchLevel + p.HullLevel + p.SonarLevel) * 1000
                + p.CountDiscoveredCodex() * 500
                + p.VoyageCount * 100
                + Math.Min(999, p.Gold / 100);
        }

        static string GetCliArg(string key)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == key) return args[i + 1];
            return null;
        }

        public void SetLoadingProgressForInspect(float progress, string phaseLabel)
        {
            _loadingAuditOverride = true;
            if (_loadingView == null) OpenStudioLoadingView();
            _loadingView.BringToFront();
            _loadingView.SetProgressForInspect(progress, phaseLabel);
        }

        public void HideLoadingForAudit()
        {
            _loadingAuditOverride = true;
            if (_loadingView != null)
            {
                _loadingView.HideImmediate();
                _loadingView = null;
            }
        }

        public void ResetFreshProgress()
        {
            Progress = new PlayerProgress();
            Save();
            ShowHarborHub();
            UiKit.SpawnFloatingToast("存档已重置为纯净首航新档！", new Vector2(0f, 160f), new Color(0.72f, 0.98f, 1f), 32);
        }

        void Update()
        {
            PortraitViewport.Tick();
        }

        void BuildAdOverlay()
        {
            var bg = UiKit.CreatePanel("AdOverlay", PortraitViewport.PhoneRoot, new Color(0.02f, 0.06f, 0.11f, 0.84f), false);
            UiKit.Stretch(bg.rectTransform);
            _adOverlay = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.07f, 0.35f, 0.93f, 0.65f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "海 上 紧 急 援 助 通 道", "UI/ui_banner_warm");

            _adPlacementText = UiKit.CreateText("Desc", card.transform, "正在调度救援船与黑市特权...", 28, UiKit.InkDark,
                TextAnchor.MiddleCenter, true, false);
            _adPlacementText.rectTransform.SetAnchors(0.08f, 0.48f, 0.92f, 0.78f);

            var track = UiKit.CreateSkinPanel("Track", card.transform, "UI/ui_bar_track", Color.white, true);
            track.rectTransform.SetAnchors(0.12f, 0.30f, 0.88f, 0.40f);
            _adFill = UiKit.CreateSkinPanel("Fill", track.transform, "UI/ui_bar_fill_green", Color.white, true);
            _adFill.rectTransform.SetAnchors(0.01f, 0.10f, 0.12f, 0.90f);

            _adCountdownText = UiKit.CreateText("Cnt", card.transform, "抵达中...", 26, UiKit.InkSub, TextAnchor.MiddleCenter, false, false);
            _adCountdownText.rectTransform.SetAnchors(0.10f, 0.10f, 0.90f, 0.25f);

            _adOverlay.SetActive(false);
        }

        IEnumerator RunLoadingFlow()
        {
            if (_loadingView != null)
                yield return _loadingView.WaitMin();
            if (_loadingAuditOverride) yield break;

            ShowHarborHub();
            if (_loadingView != null)
            {
                _loadingView.SetFill(1f, "启航摸金");
                var closing = _loadingView;
                _loadingView = null;
                yield return closing.FadeOut();
            }
            else
            {
                PublishLoadingView.HideWeChatCover();
            }
        }

        public void ClearTransientFx()
        {
            AudioManager.Instance?.SetBgmUrgency(false);
            AudioManager.Instance?.SetAbyssAmbience(0f);
            VfxOverlay.Instance?.ClearAll();
            if (PortraitViewport.FloatLayer != null)
            {
                for (int i = PortraitViewport.FloatLayer.childCount - 1; i >= 0; i--)
                    Destroy(PortraitViewport.FloatLayer.GetChild(i).gameObject);
            }
        }

        public void ShowHarborHub()
        {
            ClearTransientFx();
            CurrentScreen = AppScreen.HarborHub;
            _voyageView.SetVisible(false);
            _appraisalView.SetVisible(false);
            _harborHub.SetVisible(true);
            _harborHub.Refresh();
            AudioManager.Instance?.PlayBgm("bgm_ocean_day", 0.38f);
            Save();
        }

        public void StartVoyage()
        {
            ClearTransientFx();
            CurrentScreen = AppScreen.VoyageSea;
            _harborHub.SetVisible(false);
            _appraisalView.SetVisible(false);
            _voyageView.SetVisible(true);
            _voyageView.BeginVoyage(Progress);
            AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.92f);
            AudioManager.Instance?.PlayBgm("bgm_ocean_day", 0.42f);
            PlatformService.TrackEvent("voyage_start", new System.Collections.Generic.Dictionary<string, object>
            {
                { "voyage", Progress.VoyageCount + 1 },
                { "zone", Progress.SelectedZoneIndex },
                { "cargo_lv", Progress.CargoLevel }
            });
        }

        public void OnVoyageExtracted(VoyageSim sim)
        {
            ClearTransientFx();
            CurrentScreen = AppScreen.Appraisal;
            _voyageView.SetVisible(false);
            _appraisalView.OpenForVoyage(sim);
            AudioManager.Instance?.PlayHighReward("sfx_foghorn_extract", 0.95f);
            PlatformService.TrackEvent("voyage_extracted", new System.Collections.Generic.Dictionary<string, object>
            {
                { "items", sim.CarriedTreasures.Count },
                { "est_value", sim.ComputeProjectedCashOutGold() },
                { "kills", sim.MonstersKilled },
                { "boss_kills", sim.BossesKilled },
                { "rescued", sim.WasRescueExtracted }
            });
        }

        public void OnVoyageLostAtSea(VoyageSim sim)
        {
            ClearTransientFx();
            CurrentScreen = AppScreen.Appraisal;
            _voyageView.SetVisible(false);
            _appraisalView.OpenLostAtSea(sim);
            PlatformService.TrackEvent("voyage_lost", new System.Collections.Generic.Dictionary<string, object>
            {
                { "zone", sim.Zone.Index }
            });
        }

        public void RequestRewardedAd(string placement, string rewardDesc, Action onRewarded)
        {
            if (PlatformService.IsAdShowing) return;
            PlatformService.TryShowWeChatRewardedAd(
                placement,
                ended =>
                {
                    if (!ended)
                    {
                        UiKit.SpawnFloatingToast("需完整看完视频才可生效！", Vector2.zero, new Color(1f, 0.80f, 0.44f), 28);
                        return;
                    }
                    GrantAdReward(placement, onRewarded);
                },
                () => StartCoroutine(RunRewardedSupplyFallback(placement, rewardDesc, onRewarded)));
        }

        IEnumerator RunRewardedSupplyFallback(string placement, string rewardDesc, Action onRewarded)
        {
            PlatformService.SetAdShowingLock(true);
            if (_adOverlay != null)
            {
                _adOverlay.SetActive(true);
                _adPlacementText.text = rewardDesc;
            }
            AudioManager.Instance?.DuckBgm(1.4f);
            const float dur = 0.95f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / dur);
                if (_adFill != null) _adFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.08f, p), 0.90f);
                if (_adCountdownText != null) _adCountdownText.text = $"紧急支援抵达中... {Mathf.Max(0.1f, dur - t):F1}s";
                yield return null;
            }
            if (_adOverlay != null) _adOverlay.SetActive(false);
            PlatformService.SetAdShowingLock(false);
            GrantAdReward(placement, onRewarded);
        }

        void GrantAdReward(string placement, Action onRewarded)
        {
            Progress.TotalAdsWatched++;
            PlatformService.RecordRewardedAdSuccess(placement);
            AudioManager.Instance?.PlaySfx("sfx_fanfare", 0.88f);
            onRewarded?.Invoke();
            Save();
        }

        public void Save()
        {
            PlatformService.SaveProgress(Progress);
        }
    }

    public static class RectExt
    {
        public static void SetAnchors(this RectTransform rt, float minX, float minY, float maxX, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
