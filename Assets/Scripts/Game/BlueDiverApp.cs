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

        GameObject _loadingRoot;
        RectTransform _loadingFillMask;
        RectTransform _loadingHeadGlow;
        Text _loadingTip;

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

            PlatformService.Boot();
            PlatformService.CloudProgressMerged += OnCloudProgressMerged;
            Progress = PlatformService.LoadProgress();
            PortraitViewport.Init(transform);
            AudioManager.Create(transform, Progress.BgmMuted, Progress.SfxMuted);

            BuildLoadingScreen();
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

            StartCoroutine(RunLoadingFlow());
        }

        void OnDestroy()
        {
            PlatformService.CloudProgressMerged -= OnCloudProgressMerged;
        }

        void OnCloudProgressMerged(PlayerProgress remote)
        {
            if (remote == null) return;
            Progress = remote;
            if (CurrentScreen == AppScreen.HarborHub && _harborHub != null) _harborHub.Refresh();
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
            float p = Mathf.Clamp01(progress);
            if (_loadingRoot != null) _loadingRoot.SetActive(true);
            if (_loadingFillMask != null) _loadingFillMask.anchorMax = new Vector2(Mathf.Max(0.04f, p), 1f);
            if (_loadingHeadGlow != null)
            {
                _loadingHeadGlow.anchorMin = new Vector2(p, 0.5f);
                _loadingHeadGlow.anchorMax = new Vector2(p, 0.5f);
            }
            if (_loadingTip != null) _loadingTip.text = phaseLabel;
        }

        public void HideLoadingForAudit()
        {
            if (_loadingRoot != null) _loadingRoot.SetActive(false);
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
            if (_loadingHeadGlow != null && _loadingRoot != null && _loadingRoot.activeSelf)
            {
                float s = 0.88f + 0.22f * Mathf.Sin(Time.unscaledTime * 5.2f);
                _loadingHeadGlow.localScale = new Vector3(s, s, 1f);
            }
        }

        void BuildLoadingScreen()
        {
            var root = UiKit.CreateRect("LoadingScreen", PortraitViewport.PhoneRoot);
            UiKit.Stretch(root);
            _loadingRoot = root.gameObject;

            var coverSp = UiKit.LoadArtSprite("UI/loading_cover") ?? UiKit.LoadArtSprite("Bg/bg_loading");
            var bg = UiKit.CreateImage("BgSplash", root, coverSp);
            UiKit.Stretch(bg.rectTransform);
            bg.preserveAspect = false;

            var innerWindow = UiKit.CreateRect("BarWindow", root);
            innerWindow.SetAnchors(0.222f, 0.192f, 0.778f, 0.204f);

            _loadingFillMask = UiKit.CreateRect("FillMask", innerWindow);
            _loadingFillMask.SetAnchors(0f, 0f, 0.08f, 1f);
            _loadingFillMask.gameObject.AddComponent<RectMask2D>();

            var fillSp = UiKit.LoadArtSprite("UI/loading_bar_fill") ?? UiKit.LoadArtSprite("UI/Studio/Loading/bar_fill_gold");
            var fillImg = UiKit.CreateImage("BarFill", _loadingFillMask, fillSp);
            fillImg.preserveAspect = false;
            fillImg.raycastTarget = false;
            UiKit.Stretch(fillImg.rectTransform);

            var glowSp = UiKit.LoadArtSprite("UI/loading_bar_head") ?? UiKit.LoadArtSprite("UI/Studio/Loading/bar_head_glow");
            var glowImg = UiKit.CreateImage("HeadGlow", innerWindow, glowSp);
            glowImg.raycastTarget = false;
            _loadingHeadGlow = glowImg.rectTransform;
            _loadingHeadGlow.anchorMin = new Vector2(0.08f, 0.5f);
            _loadingHeadGlow.anchorMax = new Vector2(0.08f, 0.5f);
            _loadingHeadGlow.sizeDelta = new Vector2(68f, 68f);
            _loadingHeadGlow.anchoredPosition = Vector2.zero;

            _loadingTip = UiKit.CreateText("Tip", root, "正在校准探照灯与深海声呐... 0%", 26, new Color(0.96f, 0.96f, 0.90f),
                TextAnchor.MiddleCenter, false, true);
            _loadingTip.rectTransform.SetAnchors(0.12f, 0.212f, 0.88f, 0.252f);

            _ = ComplianceConstants.CadpaAge12;
            _ = ComplianceConstants.HealthGameNotice;
            _ = CloudConfig.CopyrightOwner;
            _ = AppVersionInfo.Display;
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
            float t = 0f;
            const float dur = 0.85f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / dur);
                SetLoadingProgressForInspect(p, $"正在驶入迷雾沉船海区... {(int)(p * 100)}%");
                yield return null;
            }
            WxLoadingPage.Hide();
            if (_loadingRoot != null) _loadingRoot.SetActive(false);
            ShowHarborHub();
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
                { "items", sim.Hold.Items.Count },
                { "est_value", sim.Hold.ComputeTotalEstimatedValue() },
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
