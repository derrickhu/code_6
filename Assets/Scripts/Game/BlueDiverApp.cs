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

    /// <summary>
    /// 《蓝洞食堂》（code_6）顶级纯 IAA 可玩 Demo 总控：
    /// 自动引导 → 合规加载封面 → 渔船甲板 Hub ⇄ 白天蓝洞深海潜猎 ⇄ 夜晚海鲜寿司屋冲刺经营。
    /// </summary>
    public sealed class BlueDiverApp : MonoBehaviour
    {
        public static BlueDiverApp Instance { get; private set; }

        public PlayerProgress Progress { get; private set; }
        public AppScreen CurrentScreen { get; private set; } = AppScreen.Loading;

        GameObject _loadingRoot;
        Image _loadingFill;
        Text _loadingTip;
        BoatHubView _boatHub;
        DivingView _divingView;
        SushiBarView _sushiView;

        // 模拟激励视频倒计时蒙层（Demo 期让老板流畅体验全部 6 大纯 IAA 转化痛点）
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

            // 保持 FloatLayer 位于最顶层
            PortraitViewport.FloatLayer.SetAsLastSibling();
            if (_adOverlay != null) _adOverlay.transform.SetAsLastSibling();

            StartCoroutine(RunLoadingFlow());
        }

        static string GetCliArg(string key)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == key) return args[i + 1];
            return null;
        }

        IEnumerator RunVisualQaCapture(string outDir)
        {
            System.IO.Directory.CreateDirectory(outDir);
            // 1. Loading Screen
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "01_loading.png"));
            yield return new WaitForSecondsRealtime(0.25f);

            // 2. Boat Hub
            if (_loadingRoot != null) _loadingRoot.SetActive(false);
            ShowBoatHub();
            yield return new WaitForSecondsRealtime(0.25f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "02_boat_hub.png"));
            yield return new WaitForSecondsRealtime(0.25f);

            // 3. Daytime Diving Ocean
            StartDiveSession();
            yield return new WaitForSecondsRealtime(0.45f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "03_diving_ocean.png"));
            yield return new WaitForSecondsRealtime(0.25f);

            // 4. Nighttime Sushi Bar (populate sample fish and start live rush!)
            foreach (var fid in new[] { "tuna", "snapper", "clownfish", "lionfish" })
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
            yield return new WaitForSecondsRealtime(2.2f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "05_sushi_rush.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit(0);
        }

        void Update()
        {
            PortraitViewport.Tick();
        }

        void BuildLoadingScreen()
        {
            var root = UiKit.CreateRect("LoadingScreen", PortraitViewport.PhoneRoot);
            UiKit.Stretch(root);
            _loadingRoot = root.gameObject;

            var bg = UiKit.CreateImage("BgSplash", root, UiKit.LoadArtSprite("Bg/bg_loading"));
            UiKit.Stretch(bg.rectTransform);
            bg.preserveAspect = false;

            // 上下深海渐变遮罩保证标题与健康忠告高对比度
            var topGrad = UiKit.CreatePanel("TopShade", root, new Color(0.03f, 0.11f, 0.20f, 0.24f), false);
            topGrad.rectTransform.anchorMin = new Vector2(0f, 0.75f);
            topGrad.rectTransform.anchorMax = Vector2.one;
            topGrad.rectTransform.offsetMin = Vector2.zero;
            topGrad.rectTransform.offsetMax = Vector2.zero;

            var botGrad = UiKit.CreatePanel("BotShade", root, new Color(0.03f, 0.08f, 0.16f, 0.66f), false);
            botGrad.rectTransform.anchorMin = Vector2.zero;
            botGrad.rectTransform.anchorMax = new Vector2(1f, 0.25f);
            botGrad.rectTransform.offsetMin = Vector2.zero;
            botGrad.rectTransform.offsetMax = Vector2.zero;

            // CADPA 12+ 适龄提示标
            var cadpa = UiKit.CreatePanel("Cadpa", root, new Color(0.11f, 0.56f, 0.88f, 0.94f), true);
            cadpa.rectTransform.anchorMin = new Vector2(0f, 1f);
            cadpa.rectTransform.anchorMax = new Vector2(0f, 1f);
            cadpa.rectTransform.pivot = new Vector2(0f, 1f);
            cadpa.rectTransform.anchoredPosition = new Vector2(34f, -110f);
            cadpa.rectTransform.sizeDelta = new Vector2(92f, 108f);
            var cadpaNum = UiKit.CreateText("Num", cadpa.transform, "12+", 34, Color.white, TextAnchor.UpperCenter, true, true);
            cadpaNum.rectTransform.anchorMin = new Vector2(0, 0.35f);
            cadpaNum.rectTransform.anchorMax = Vector2.one;
            cadpaNum.rectTransform.offsetMin = Vector2.zero;
            cadpaNum.rectTransform.offsetMax = new Vector2(0, -8f);
            var cadpaSub = UiKit.CreateText("Sub", cadpa.transform, "适龄提示", 18, new Color(0.95f, 0.98f, 1f), TextAnchor.LowerCenter, false, false);
            cadpaSub.rectTransform.anchorMin = Vector2.zero;
            cadpaSub.rectTransform.anchorMax = new Vector2(1, 0.42f);
            cadpaSub.rectTransform.offsetMin = new Vector2(0, 8f);
            cadpaSub.rectTransform.offsetMax = Vector2.zero;

            // 游戏主标题与副标题（避让主角面罩与红鲷鱼，稳居顶部阳光区）
            var title = UiKit.CreateText("Title", root, "蓝 洞 食 堂", 94, new Color(1f, 0.94f, 0.72f), TextAnchor.MiddleCenter, true, true);
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.825f);
            title.rectTransform.anchorMax = new Vector2(0.95f, 0.925f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            var sub = UiKit.CreateText("SubTitle", root, "白天潜海叉大鲨 · 夜里开海鲜寿司铺", 30, new Color(0.88f, 0.98f, 1f), TextAnchor.MiddleCenter, false, true);
            sub.rectTransform.anchorMin = new Vector2(0.06f, 0.768f);
            sub.rectTransform.anchorMax = new Vector2(0.94f, 0.822f);
            sub.rectTransform.offsetMin = Vector2.zero;
            sub.rectTransform.offsetMax = Vector2.zero;

            // 进度条
            var track = UiKit.CreatePanel("BarTrack", root, new Color(0.08f, 0.16f, 0.25f, 0.92f), true);
            track.rectTransform.anchorMin = new Vector2(0.12f, 0.18f);
            track.rectTransform.anchorMax = new Vector2(0.88f, 0.205f);
            track.rectTransform.offsetMin = Vector2.zero;
            track.rectTransform.offsetMax = Vector2.zero;

            _loadingFill = UiKit.CreatePanel("BarFill", track.transform, new Color(0.98f, 0.76f, 0.24f, 1f), true);
            _loadingFill.rectTransform.anchorMin = Vector2.zero;
            _loadingFill.rectTransform.anchorMax = new Vector2(0.05f, 1f);
            _loadingFill.rectTransform.offsetMin = new Vector2(4f, 4f);
            _loadingFill.rectTransform.offsetMax = new Vector2(-4f, -4f);

            _loadingTip = UiKit.CreateText("Tip", root, "正在检查蓝洞洋流与新鲜渔获... 0%", 26, new Color(0.95f, 0.97f, 1f), TextAnchor.MiddleCenter, false, true);
            _loadingTip.rectTransform.anchorMin = new Vector2(0.1f, 0.13f);
            _loadingTip.rectTransform.anchorMax = new Vector2(0.9f, 0.175f);
            _loadingTip.rectTransform.offsetMin = Vector2.zero;
            _loadingTip.rectTransform.offsetMax = Vector2.zero;

            // 48 字《健康游戏忠告》+ 著作权人 & 版本号
            string health = ComplianceConstants.HealthGameNotice;
            var healthTxt = UiKit.CreateText("Health", root, health, 21, new Color(0.82f, 0.88f, 0.94f, 0.92f), TextAnchor.MiddleCenter, false, false);
            healthTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.055f);
            healthTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.12f);
            healthTxt.rectTransform.offsetMin = Vector2.zero;
            healthTxt.rectTransform.offsetMax = Vector2.zero;

            var verTxt = UiKit.CreateText("Ver", root, $"{CloudConfig.CopyrightHolder}  ·  {AppVersionInfo.Display}", 20,
                new Color(0.70f, 0.80f, 0.90f, 0.85f), TextAnchor.MiddleCenter, false, false);
            verTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.02f);
            verTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.055f);
            verTxt.rectTransform.offsetMin = Vector2.zero;
            verTxt.rectTransform.offsetMax = Vector2.zero;
        }

        void BuildAdOverlay()
        {
            var bg = UiKit.CreatePanel("AdOverlay", PortraitViewport.PhoneRoot, new Color(0.02f, 0.05f, 0.10f, 0.86f), false);
            UiKit.Stretch(bg.rectTransform);
            _adOverlay = bg.gameObject;

            var card = UiKit.CreatePanel("Card", bg.transform, new Color(0.11f, 0.18f, 0.28f, 0.98f), true);
            card.rectTransform.anchorMin = new Vector2(0.10f, 0.36f);
            card.rectTransform.anchorMax = new Vector2(0.90f, 0.64f);
            card.rectTransform.offsetMin = Vector2.zero;
            card.rectTransform.offsetMax = Vector2.zero;

            UiKit.CreateText("Badge", card.transform, "[激励视频] 体验通道（Demo 模拟）", 30, new Color(1f, 0.82f, 0.30f), TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.06f, 0.72f, 0.94f, 0.92f);
            _adPlacementText = UiKit.CreateText("Desc", card.transform, "奖励即将发放...", 28, Color.white, TextAnchor.MiddleCenter, false, true);
            _adPlacementText.rectTransform.SetAnchors(0.06f, 0.44f, 0.94f, 0.70f);

            var track = UiKit.CreatePanel("Track", card.transform, new Color(0.06f, 0.10f, 0.16f, 1f), true);
            track.rectTransform.SetAnchors(0.12f, 0.26f, 0.88f, 0.36f);
            _adFill = UiKit.CreatePanel("Fill", track.transform, new Color(0.24f, 0.85f, 0.56f, 1f), true);
            _adFill.rectTransform.SetAnchors(0f, 0f, 0.1f, 1f);

            _adCountdownText = UiKit.CreateText("Cnt", card.transform, "1.2s 后发放奖励...", 24, new Color(0.75f, 0.92f, 1f), TextAnchor.MiddleCenter, false, false);
            _adCountdownText.rectTransform.SetAnchors(0.1f, 0.08f, 0.9f, 0.24f);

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
            const float dur = 1.05f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / dur);
                if (_loadingFill != null) _loadingFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.05f, p), 1f);
                if (_loadingTip != null) _loadingTip.text = $"正在潜入阳光蓝洞... {(int)(p * 100)}%";
                yield return null;
            }
            if (_loadingRoot != null) _loadingRoot.SetActive(false);
            ShowBoatHub();
        }

        public void ShowBoatHub()
        {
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
            for (int i = 0; i < caught.Count; i++)
            {
                var item = caught[i];
                var st = Progress.GetOrCreateStock(item.FishId);
                st.Count++;
                st.TotalCaught++;
                if (item.Stars > st.BestStars) st.BestStars = item.Stars;
            }
            Progress.Gold += sim.BonusPearlGold;

            // 推进时间段：上午潜 → 下午潜 → 夜晚开店！
            if (Progress.Phase == DayPhase.Morning) Progress.Phase = DayPhase.Afternoon;
            else Progress.Phase = DayPhase.Evening;

            Save();
            ShowBoatHub();
            UiKit.SpawnFloatingToast($"安全返航！入库 {caught.Count} 条鲜鱼！", new Vector2(0f, 180f), new Color(1f, 0.92f, 0.45f), 36);
        }

        public void StartSushiNight()
        {
            CurrentScreen = AppScreen.SushiBar;
            _boatHub.SetVisible(false);
            _divingView.SetVisible(false);
            _sushiView.SetVisible(true);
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
            Progress.TutorialCompleted = true;
            Save();
            ShowBoatHub();
            UiKit.SpawnFloatingToast($"第 {Progress.Day} 天开启！蓝洞鱼群已刷新", new Vector2(0f, 180f), new Color(0.68f, 0.96f, 1f), 36);
        }

        public void RequestRewardedAd(string placement, string rewardDesc, Action onRewarded)
        {
            StartCoroutine(RunSimulatedRewardedAd(placement, rewardDesc, onRewarded));
        }

        IEnumerator RunSimulatedRewardedAd(string placement, string rewardDesc, Action onRewarded)
        {
            if (_adOverlay != null)
            {
                _adOverlay.SetActive(true);
                _adOverlay.transform.SetAsLastSibling();
                _adPlacementText.text = rewardDesc;
            }
            float t = 0f;
            const float dur = 1.15f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                if (_adFill != null) _adFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.05f, u), 1f);
                if (_adCountdownText != null) _adCountdownText.text = $"{Mathf.Max(0.1f, dur - t):F1}s 后领取奖励...";
                yield return null;
            }
            if (_adOverlay != null) _adOverlay.SetActive(false);

            Progress.AdsWatchedToday++;
            Progress.TotalAdsWatched++;
            PlatformService.RecordRewardedAdSuccess(placement);
            AudioManager.Instance?.Play("sfx_chest_open", 0.9f);
            Save();
            onRewarded?.Invoke();
        }

        public void Save() => PlatformService.SaveProgress(Progress);
    }

    public static class RectTransformExt
    {
        public static RectTransform SetAnchors(this RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }
    }
}
