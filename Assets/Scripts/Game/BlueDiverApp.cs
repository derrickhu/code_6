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
        BoatHub = 1,
        Diving = 2,
        SushiBar = 3,
    }

    public sealed class DiveHaulSummary
    {
        public int CaughtCount;
        public int TotalPortions;
        public int EstimatedGold;
        public int Seasonings;
        public int PearlGold;
        public string HighlightFishId;
        public string HighlightFishName;
        public int HighlightStars;
        public bool WasEmergencyRetreat;
        public bool PendingDisplay;
    }

    /// <summary>
    /// 《深蓝寿司屋》（code_6）顶级深海潜猎×海鲜寿司屋纯 IAA 总控：
    /// 工作室 v2.0 统一合规启动封面 → 渔船甲板旗舰主城 ⇄ 白天蓝洞深海潜猎 ⇄ 夜晚海鲜寿司屋冲刺经营。
    /// </summary>
    public sealed class BlueDiverApp : MonoBehaviour
    {
        public static BlueDiverApp Instance { get; private set; }

        public PlayerProgress Progress { get; private set; }
        public AppScreen CurrentScreen { get; private set; } = AppScreen.Loading;
        public DiveHaulSummary LastDiveHaul { get; private set; }
        public BoatHubView BoatHub => _boatHub;
        public DivingView DivingView => _divingView;
        public SushiBarView SushiView => _sushiView;

        GameObject _loadingRoot;
        RectTransform _loadingFillMask;
        RectTransform _loadingHeadGlow;
        Text _loadingTip;
        BoatHubView _boatHub;
        DivingView _divingView;
        SushiBarView _sushiView;

        // 体验版 / 开发工具激励补给通道蒙层（真机优先走真实微信 multiton 激励视频）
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

            _boatHub = BoatHubView.Create(PortraitViewport.PhoneRoot, this);
            _divingView = DivingView.Create(PortraitViewport.PhoneRoot, this);
            _sushiView = SushiBarView.Create(PortraitViewport.PhoneRoot, this);
            _boatHub.SetVisible(false);
            _divingView.SetVisible(false);
            _sushiView.SetVisible(false);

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
            if (CurrentScreen == AppScreen.BoatHub && _boatHub != null) _boatHub.Refresh();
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
            ShowBoatHub();
            UiKit.SpawnFloatingToast("存档已重置为第 1 天纯净新档！", new Vector2(0f, 160f), new Color(0.72f, 0.98f, 1f), 32);
        }

        IEnumerator RunVisualQaCapture(string outDir)
        {
            System.IO.Directory.CreateDirectory(outDir);

            SetLoadingProgressForInspect(0.76f, "正在探测阳光深海洋流... 76%");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "01_loading.png"));
            yield return new WaitForSecondsRealtime(0.22f);

            if (_loadingRoot != null) _loadingRoot.SetActive(false);
            ShowBoatHub();
            yield return new WaitForSecondsRealtime(0.22f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "02_boat_hub.png"));
            yield return new WaitForSecondsRealtime(0.20f);

            _boatHub.OpenGearForQa();
            yield return new WaitForSecondsRealtime(0.18f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "02b_gear_modal.png"));
            yield return new WaitForSecondsRealtime(0.18f);

            _boatHub.OpenProfileForQa();
            yield return new WaitForSecondsRealtime(0.18f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "02c_profile_modal.png"));
            yield return new WaitForSecondsRealtime(0.18f);
            _boatHub.CloseModalForQa();

            StartDiveSession();
            yield return new WaitForSecondsRealtime(0.45f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "03_diving_ocean.png"));
            yield return new WaitForSecondsRealtime(0.22f);

            foreach (var fid in new[] { "tuna", "snapper", "clownfish", "lionfish", "eel" })
            {
                var st = Progress.GetOrCreateStock(fid);
                st.Count = 5;
                st.TotalCaught = 5;
                st.BestStars = 3;
            }
            StartSushiNight();
            yield return new WaitForSecondsRealtime(0.20f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "04_sushi_prep.png"));
            yield return new WaitForSecondsRealtime(0.20f);

            _sushiView.ForceStartRushForQa();
            yield return new WaitForSecondsRealtime(2.4f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "05_sushi_rush.png"));
            yield return new WaitForSecondsRealtime(0.25f);
            Application.Quit(0);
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

            // 工作室 v2.0 统一合成封面底图（内置官方 CADPA 12+ 适龄标、书法主标、健康游戏忠告与动态版本号）
            var coverSp = UiKit.LoadArtSprite("UI/loading_cover") ?? UiKit.LoadArtSprite("Bg/bg_loading");
            var bg = UiKit.CreateImage("BgSplash", root, coverSp);
            UiKit.Stretch(bg.rectTransform);
            bg.preserveAspect = false;

            // 精确叠合工作室 v2.0 进度槽填充条 + 前端星芒（与 loading-cover.json barBottom=246 像素级对齐）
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

            _loadingTip = UiKit.CreateText("Tip", root, "正在探测阳光深海洋流... 0%", 26, new Color(0.96f, 0.98f, 1f), TextAnchor.MiddleCenter, false, true);
            _loadingTip.rectTransform.SetAnchors(0.12f, 0.212f, 0.88f, 0.252f);

            // 保留合规常量强引用确保 Unity 端与微信封面完全同源（CADPA 12+ / 48字忠告 / 动态版本）
            _ = ComplianceConstants.CadpaAge12;
            _ = ComplianceConstants.HealthGameNotice;
            _ = CloudConfig.CopyrightOwner;
            _ = AppVersionInfo.Display;
        }

        void BuildAdOverlay()
        {
            var bg = UiKit.CreatePanel("AdOverlay", PortraitViewport.PhoneRoot, new Color(0.03f, 0.08f, 0.14f, 0.80f), false);
            UiKit.Stretch(bg.rectTransform);
            _adOverlay = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.07f, 0.34f, 0.93f, 0.66f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "海 上 补 给 通 道", "UI/ui_banner_warm");

            var ic = UiKit.CreateImage("DroneIcon", card.transform, UiKit.LoadArtSprite("UI/Icons/icon_airlift"));
            ic.raycastTarget = false;
            ic.rectTransform.SetAnchors(0.38f, 0.58f, 0.62f, 0.86f);

            _adPlacementText = UiKit.CreateText("Desc", card.transform, "补给即将送达...", 28, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            _adPlacementText.rectTransform.SetAnchors(0.08f, 0.36f, 0.92f, 0.58f);

            var track = UiKit.CreateSkinPanel("Track", card.transform, "UI/ui_bar_track", Color.white, true);
            track.rectTransform.SetAnchors(0.12f, 0.24f, 0.88f, 0.33f);
            _adFill = UiKit.CreateSkinPanel("Fill", track.transform, "UI/ui_bar_fill_green", Color.white, true);
            _adFill.rectTransform.SetAnchors(0.01f, 0.10f, 0.12f, 0.90f);

            _adCountdownText = UiKit.CreateText("Cnt", card.transform, "补给抵达中...", 26, UiKit.InkSub, TextAnchor.MiddleCenter, false, false);
            _adCountdownText.rectTransform.SetAnchors(0.10f, 0.08f, 0.90f, 0.22f);

            _adOverlay.SetActive(false);
        }

        IEnumerator RunLoadingFlow()
        {
            string qaDir = GetCliArg("-capture-shots");
            if (!string.IsNullOrEmpty(qaDir))
            {
                yield return RunVisualQaCapture(qaDir);
                yield break;
            }
            float t = 0f;
            const float dur = 0.95f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / dur);
                SetLoadingProgressForInspect(p, $"正在潜入深蓝海域... {(int)(p * 100)}%");
                yield return null;
            }
            WxLoadingPage.Hide();
            if (_loadingRoot != null) _loadingRoot.SetActive(false);
            ShowBoatHub();
        }

        public void ClearTransientFx()
        {
            AudioManager.Instance?.SetBgmTempoPitch(1.0f);
            AudioManager.Instance?.SetAbyssAmbience(0f);
            AudioManager.Instance?.UpdateTeaPourLoop(false, 0f);
            VfxOverlay.Instance?.ClearAll();
            if (PortraitViewport.FloatLayer != null)
            {
                for (int i = PortraitViewport.FloatLayer.childCount - 1; i >= 0; i--)
                    Destroy(PortraitViewport.FloatLayer.GetChild(i).gameObject);
            }
        }

        public void ShowBoatHub()
        {
            ClearTransientFx();
            CurrentScreen = AppScreen.BoatHub;
            _divingView.SetVisible(false);
            _sushiView.SetVisible(false);
            _boatHub.SetVisible(true);
            _boatHub.Refresh();
            AudioManager.Instance?.PlayBgm(Progress.Phase == DayPhase.Evening ? "bgm_sushi_night" : "bgm_ocean_day");
            Save();
        }

        public void StartDiveSession()
        {
            ClearTransientFx();
            if (Progress.TutorialStep == 0) Progress.TutorialStep = 1;
            CurrentScreen = AppScreen.Diving;
            _boatHub.SetVisible(false);
            _sushiView.SetVisible(false);
            _divingView.SetVisible(true);
            _divingView.BeginDive(Progress);
            AudioManager.Instance?.Play("sfx_dive_splash", 0.95f);
            AudioManager.Instance?.PlayBgm("bgm_ocean_day");
            PlatformService.TrackEvent("dive_start", new System.Collections.Generic.Dictionary<string, object>
            {
                { "day", Progress.Day },
                { "phase", Progress.Phase.ToString() }
            });
        }

        public void OnDiveComplete(DiveSim sim)
        {
            var caught = sim.CollectAllSafeFish();
            int totalPortions = 0;
            int estGold = 0;
            bool caughtTuna = false;
            bool caughtBoss = false;
            CaughtItem highlight = null;
            for (int i = 0; i < caught.Count; i++)
            {
                var item = caught[i];
                var st = Progress.GetOrCreateStock(item.FishId);
                int portions = Math.Max(1, item.MeatPortions);
                st.Count += portions;
                st.TotalCaught++;
                totalPortions += portions;
                estGold += item.EstPrice * portions;
                if (item.Stars > st.BestStars) st.BestStars = item.Stars;
                if (highlight == null || item.EstPrice > highlight.EstPrice) highlight = item;
                if (item.FishId == "tuna") caughtTuna = true;
                if (item.FishId == "boss_shark") caughtBoss = true;
            }
            Progress.Gold += sim.BonusPearlGold;
            if (sim.SeasoningsCollected > 0)
                Progress.SeasoningStock += sim.SeasoningsCollected;

            // 推进船长与赤木 5 环剧情委托链
            if (caught.Count > 0) Progress.AdvanceCommission(0, caught.Count);
            if (sim.SeasoningsCollected > 0) Progress.AdvanceCommission(1, sim.SeasoningsCollected);
            if (caughtTuna) Progress.AdvanceCommission(3, 1);
            if (caughtBoss) Progress.AdvanceCommission(4, 1);

            bool firstDayFastTrackToNight = Progress.Day == 1 && !Progress.TutorialCompleted && Progress.TutorialStep <= 1 && caught.Count >= 1;
            if (firstDayFastTrackToNight)
            {
                Progress.TutorialStep = 2;
                Progress.Phase = DayPhase.Evening;
            }
            else
            {
                if (Progress.Phase == DayPhase.Morning) Progress.Phase = DayPhase.Afternoon;
                else Progress.Phase = DayPhase.Evening;
            }

            var hiDef = highlight != null ? GameDefs.FindFish(highlight.FishId) : GameDefs.FishCatalog[0];
            LastDiveHaul = new DiveHaulSummary
            {
                CaughtCount = caught.Count,
                TotalPortions = totalPortions,
                EstimatedGold = estGold,
                Seasonings = sim.SeasoningsCollected,
                PearlGold = sim.BonusPearlGold,
                HighlightFishId = hiDef.Id,
                HighlightFishName = hiDef.Name,
                HighlightStars = highlight != null ? highlight.Stars : 0,
                WasEmergencyRetreat = sim.Outcome == DiveOutcome.RescuedKeepOne,
                PendingDisplay = caught.Count > 0 || sim.BonusPearlGold > 0 || sim.SeasoningsCollected > 0,
            };

            Save();
            ShowBoatHub();
            string spiceTxt = sim.SeasoningsCollected > 0 ? $" + {sim.SeasoningsCollected}箱调味料" : "";
            UiKit.SpawnFloatingToast($"返航入库！{caught.Count} 条鲜鱼（{totalPortions}份刺身{spiceTxt}）！", new Vector2(0f, 180f), new Color(1f, 0.94f, 0.48f), 34);
        }

        public void ClearPendingHaulSummary()
        {
            if (LastDiveHaul != null) LastDiveHaul.PendingDisplay = false;
        }

        public void StartSushiNight()
        {
            ClearTransientFx();
            ClearPendingHaulSummary();
            CurrentScreen = AppScreen.SushiBar;
            _boatHub.SetVisible(false);
            _divingView.SetVisible(false);
            _sushiView.SetVisible(true);
            if (Progress.TutorialStep == 2) Progress.TutorialStep = 3;
            _sushiView.BeginNight(Progress);
            AudioManager.Instance?.PlayBgm("bgm_sushi_night");
            PlatformService.TrackEvent("sushi_night_start", new System.Collections.Generic.Dictionary<string, object>
            {
                { "day", Progress.Day },
                { "fridge_fish", Progress.TotalFishInFridge() }
            });
        }

        public void OnSushiNightFinished()
        {
            Progress.Day++;
            Progress.Phase = DayPhase.Morning;
            if (!Progress.TutorialCompleted && Progress.TutorialStep <= 3) Progress.TutorialStep = 4;
            Save();
            ShowBoatHub();
            UiKit.SpawnFloatingToast($"第 {Progress.Day} 天开启！深海鱼群与武器箱已刷新", new Vector2(0f, 180f), new Color(0.72f, 0.98f, 1f), 34);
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
                        UiKit.SpawnFloatingToast("需完整看完视频才可领取补给奖励哦", Vector2.zero, new Color(1f, 0.80f, 0.44f), 28);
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
            AudioManager.Instance?.DuckBgm(1.5f);
            const float dur = 1.05f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / dur);
                if (_adFill != null) _adFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.08f, p), 0.90f);
                if (_adCountdownText != null) _adCountdownText.text = $"补给无人机抵达中... {Mathf.Max(0.1f, dur - t):F1}s";
                yield return null;
            }
            if (_adOverlay != null) _adOverlay.SetActive(false);
            PlatformService.SetAdShowingLock(false);
            GrantAdReward(placement, onRewarded);
        }

        void GrantAdReward(string placement, Action onRewarded)
        {
            Progress.AdsWatchedToday++;
            Progress.TotalAdsWatched++;
            PlatformService.RecordRewardedAdSuccess(placement);
            AudioManager.Instance?.Play("sfx_fanfare", 0.85f);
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
