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
    /// 工作室 v2.0 标准启动封面 → 渔船甲板旗舰主城 ⇄ 白天蓝洞深海潜猎 ⇄ 夜晚海鲜寿司屋冲刺经营。
    /// </summary>
    public sealed class BlueDiverApp : MonoBehaviour
    {
        public static BlueDiverApp Instance { get; private set; }

        public PlayerProgress Progress { get; private set; }
        public AppScreen CurrentScreen { get; private set; } = AppScreen.Loading;

        GameObject _loadingRoot;
        RectTransform _loadingFillMask;
        RectTransform _loadingHeadGlow;
        Text _loadingTip;
        BoatHubView _boatHub;
        DivingView _divingView;
        SushiBarView _sushiView;

        // 体验版激励补给通道蒙层（无研发术语、高质感航海羊皮纸窗）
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

        public void SetLoadingProgressForInspect(float progress, string phaseLabel)
        {
            float p = Mathf.Clamp01(progress);
            if (_loadingFillMask != null) _loadingFillMask.anchorMax = new Vector2(Mathf.Max(0.04f, p), 1f);
            if (_loadingHeadGlow != null)
            {
                _loadingHeadGlow.anchorMin = new Vector2(p, 0.5f);
                _loadingHeadGlow.anchorMax = new Vector2(p, 0.5f);
            }
            if (_loadingTip != null) _loadingTip.text = phaseLabel;
        }

        IEnumerator RunVisualQaCapture(string outDir)
        {
            System.IO.Directory.CreateDirectory(outDir);

            // 1. Loading Screen（定帧 76% 展示雕塑金槽与前端流光星芒）
            SetLoadingProgressForInspect(0.76f, "正在探测阳光蓝洞洋流... 76%");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "01_loading.png"));
            yield return new WaitForSecondsRealtime(0.22f);

            // 2. Boat Hub（旗舰主城）
            if (_loadingRoot != null) _loadingRoot.SetActive(false);
            ShowBoatHub();
            yield return new WaitForSecondsRealtime(0.22f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "02_boat_hub.png"));
            yield return new WaitForSecondsRealtime(0.20f);

            // 2b. 装备工坊弹窗（航海石青奶油羊皮纸 + 暖瓷待赚钮）
            _boatHub.OpenGearForQa();
            yield return new WaitForSecondsRealtime(0.18f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "02b_gear_modal.png"));
            yield return new WaitForSecondsRealtime(0.18f);

            // 2c. 头像个人中心弹窗（纯净四区，零设置底栏、零 Debug 外露）
            _boatHub.OpenProfileForQa();
            yield return new WaitForSecondsRealtime(0.18f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "02c_profile_modal.png"));
            yield return new WaitForSecondsRealtime(0.18f);
            _boatHub.CloseModalForQa();

            // 3. Daytime Diving Ocean（珊瑚峡谷视差 + 斜角潜水仪 + 黄金鱼叉钮）
            StartDiveSession();
            yield return new WaitForSecondsRealtime(0.45f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "03_diving_ocean.png"));
            yield return new WaitForSecondsRealtime(0.22f);

            // 4. Nighttime Sushi Bar Prep & Live Rush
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

            var bg = UiKit.CreateImage("BgSplash", root, UiKit.LoadArtSprite("Bg/bg_loading"));
            UiKit.Stretch(bg.rectTransform);
            bg.preserveAspect = false;

            // 工作室 v2.0 标准无缝大气暗场底板（顶部透明自然过渡，零生硬黑盒子！）
            var botPlate = UiKit.CreateImage("PlateBottom", root, UiKit.LoadArtSprite("UI/Studio/Loading/plate_bottom_obsidian"));
            botPlate.preserveAspect = false;
            botPlate.raycastTarget = false;
            botPlate.rectTransform.SetAnchors(0f, 0f, 1f, 0.365f);

            // 官方 T/CADPA 1—2021 蓝色 12+ 适龄提示徽章（严守 21:9 左安全区 left>=144px）
            var cadpa = UiKit.CreateImage("Cadpa12", root, UiKit.LoadArtSprite("UI/Studio/Loading/cadpa_12"));
            cadpa.raycastTarget = false;
            cadpa.rectTransform.SetAnchors(0.055f, 0.880f, 0.160f, 0.942f);

            // 游戏主标题与副标题（稳居顶部阳光区，避让主角面罩与红鲷鱼）
            var title = UiKit.CreateText("Title", root, "蓝 洞 食 堂", 96, new Color(1f, 0.95f, 0.76f),
                TextAnchor.MiddleCenter, true, true, new Color(0.06f, 0.16f, 0.28f, 0.94f));
            title.rectTransform.SetAnchors(0.14f, 0.835f, 0.88f, 0.935f);
            var titleShadow = title.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.04f, 0.11f, 0.20f, 0.72f);
            titleShadow.effectDistance = new Vector2(0f, -6f);

            var subPill = UiKit.CreateSkinPanel("SubRibbon", root, "UI/Studio/Pills/pill_obsidian", new Color(1f, 1f, 1f, 0.86f), true);
            subPill.raycastTarget = false;
            subPill.rectTransform.SetAnchors(0.19f, 0.778f, 0.81f, 0.822f);
            var sub = UiKit.CreateText("SubTitle", subPill.transform, "白天潜海叉大鲨 · 夜里开海鲜寿司铺", 27,
                new Color(0.96f, 0.98f, 1f), TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(sub.rectTransform, 14f, 4f, 14f, 4f);

            // 工作室 v2.0 雕塑金进度槽 + RectMask2D 无变形光泽填充 + 前端流光星芒
            var slot = UiKit.CreateImage("BarSlot", root, UiKit.LoadArtSprite("UI/Studio/Loading/bar_slot_gold"));
            slot.preserveAspect = false;
            slot.raycastTarget = false;
            slot.rectTransform.SetAnchors(0.11f, 0.174f, 0.89f, 0.222f);

            var innerWindow = UiKit.CreateRect("BarWindow", slot.transform);
            innerWindow.SetAnchors(0.112f, 0.38f, 0.888f, 0.62f);

            _loadingFillMask = UiKit.CreateRect("FillMask", innerWindow);
            _loadingFillMask.SetAnchors(0f, 0f, 0.08f, 1f);
            _loadingFillMask.gameObject.AddComponent<RectMask2D>();

            var fillImg = UiKit.CreateImage("BarFill", _loadingFillMask, UiKit.LoadArtSprite("UI/Studio/Loading/bar_fill_gold"));
            fillImg.preserveAspect = false;
            fillImg.raycastTarget = false;
            fillImg.rectTransform.anchorMin = Vector2.zero;
            fillImg.rectTransform.anchorMax = Vector2.one;
            fillImg.rectTransform.offsetMin = Vector2.zero;
            fillImg.rectTransform.offsetMax = Vector2.zero;

            var glowImg = UiKit.CreateImage("HeadGlow", innerWindow, UiKit.LoadArtSprite("UI/Studio/Loading/bar_head_glow"));
            glowImg.raycastTarget = false;
            _loadingHeadGlow = glowImg.rectTransform;
            _loadingHeadGlow.anchorMin = new Vector2(0.08f, 0.5f);
            _loadingHeadGlow.anchorMax = new Vector2(0.08f, 0.5f);
            _loadingHeadGlow.sizeDelta = new Vector2(74f, 74f);
            _loadingHeadGlow.anchoredPosition = Vector2.zero;

            _loadingTip = UiKit.CreateText("Tip", root, "正在探测阳光蓝洞洋流... 0%", 26, new Color(0.96f, 0.98f, 1f), TextAnchor.MiddleCenter, false, true);
            _loadingTip.rectTransform.SetAnchors(0.12f, 0.222f, 0.88f, 0.262f);

            // 《健康游戏忠告》双菱纹饰线 + 48 字国家标准忠告（合规脚标豁免 20-21px）
            var div = UiKit.CreateImage("HealthDivider", root, UiKit.LoadArtSprite("UI/Studio/Loading/divider_gold"));
            div.preserveAspect = true;
            div.raycastTarget = false;
            div.rectTransform.SetAnchors(0.14f, 0.130f, 0.86f, 0.158f);
            var divTitle = UiKit.CreateText("DivTitle", div.transform, "健康游戏忠告", 22, new Color(0.98f, 0.86f, 0.54f), TextAnchor.MiddleCenter, true, false);
            UiKit.Stretch(divTitle.rectTransform);

            var healthTxt = UiKit.CreateText("Health", root, ComplianceConstants.HealthGameNotice, 21,
                new Color(0.88f, 0.91f, 0.94f, 0.94f), TextAnchor.MiddleCenter, false, false);
            healthTxt.rectTransform.SetAnchors(0.09f, 0.062f, 0.91f, 0.128f);

            var verTxt = UiKit.CreateText("Ver", root, $"著作权人：{CloudConfig.CopyrightHolder}  ·  {AppVersionInfo.Display}", 20,
                new Color(0.76f, 0.83f, 0.90f, 0.90f), TextAnchor.MiddleCenter, false, false);
            verTxt.rectTransform.SetAnchors(0.09f, 0.022f, 0.91f, 0.058f);
        }

        void BuildAdOverlay()
        {
            var bg = UiKit.CreatePanel("AdOverlay", PortraitViewport.PhoneRoot, new Color(0.03f, 0.08f, 0.14f, 0.80f), false);
            UiKit.Stretch(bg.rectTransform);
            _adOverlay = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.07f, 0.34f, 0.93f, 0.66f);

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
            const float dur = 1.05f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / dur);
                SetLoadingProgressForInspect(p, $"正在潜入阳光蓝洞... {(int)(p * 100)}%");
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

            if (Progress.Phase == DayPhase.Morning) Progress.Phase = DayPhase.Afternoon;
            else Progress.Phase = DayPhase.Evening;

            Save();
            ShowBoatHub();
            UiKit.SpawnFloatingToast($"安全返航！入库 {caught.Count} 条鲜鱼！", new Vector2(0f, 180f), new Color(1f, 0.94f, 0.48f), 36);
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
            UiKit.SpawnFloatingToast($"第 {Progress.Day} 天开启！蓝洞鱼群已刷新", new Vector2(0f, 180f), new Color(0.72f, 0.98f, 1f), 36);
        }

        public void RequestRewardedAd(string placement, string rewardDesc, Action onRewarded)
        {
            StartCoroutine(RunRewardedSupply(placement, rewardDesc, onRewarded));
        }

        IEnumerator RunRewardedSupply(string placement, string rewardDesc, Action onRewarded)
        {
            if (_adOverlay != null)
            {
                _adOverlay.SetActive(true);
                _adPlacementText.text = rewardDesc;
            }
            AudioManager.Instance?.DuckBgm(1.5f);
            const float dur = 1.15f;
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

            Progress.AdsWatchedToday++;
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
