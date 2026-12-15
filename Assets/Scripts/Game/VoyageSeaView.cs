using System;
using System.Collections.Generic;
using BlueDiver.Platform;
using BlueDiver.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlueDiver.Game
{
    /// <summary>
    /// 《暗潮摸金船》核心实机出海界面（60fps 俯视角探照雾海 × 环形暴击打捞 × 真·单指拖拽旋转俄方块船舱 × 克苏鲁海怪极限撤离）：
    /// - 全屏 1 指任意拖拽操船（兼顾键鼠 WASD/Space 调试），探照灯随船首实时扫雾 + 尾迹浪花；
    /// - 精准 1:1 角度同步的《渔帆暗涌》环形指针打捞盘（暴击金区+顿帧+星芒+升档大红）；
    /// - 俄罗斯方块船舱格盘（上半屏保留 0.30x 实时海怪逼近压迫感，下半屏丝滑单指拖拽/点转/弃货/一键速塞/+4应急吊篮）；
    /// - 主动反制双技【声呐震怪】+【涡轮疾驰】+ 三大局内原生 IAA 钩子（大红透视、应急吊篮、船毁护金）。
    /// </summary>
    public sealed class VoyageSeaView : MonoBehaviour
    {
        BlueDiverApp _app;
        VoyageSim _sim;
        public VoyageSim ActiveSim => _sim;

        // 视口与世界相机层
        RectTransform _seaViewport;
        RectTransform _worldRoot;
        RectTransform _chartGridLayer;
        RectTransform _reefLayer;
        RectTransform _wreckLayer;
        RectTransform _wakeLayer;
        RectTransform _krakenLayer;
        RectTransform _boatPivot;
        RectTransform _boatVisual;
        RectTransform _searchlightCone;
        RectTransform _sonarRingRt;
        Image _sonarRingImg;
        RectTransform _extractRingRt;
        Image _extractRingFill;
        Image _dreadVignette;

        // 实体视觉池
        RectTransform _lighthouseRt;
        RectTransform _lighthouseBeaconRt;
        GameObject _lighthouseLblObj;
        readonly Dictionary<int, WreckVisual> _wreckVisuals = new Dictionary<int, WreckVisual>();
        readonly List<KrakenVisual> _krakenVisuals = new List<KrakenVisual>();
        readonly List<WakeBubble> _wakePool = new List<WakeBubble>();
        int _wakeCursor;
        float _wakeSpawnAcc;

        // 方向罗盘指示标（永远指向灯塔 / 最近沉船 / 逼近海怪）
        RectTransform _homeCompassRt;
        Text _homeCompassText;
        RectTransform _wreckCompassRt;
        Text _wreckCompassText;
        RectTransform _dangerCompassRt;

        // 顶部安全区 HUD
        RectTransform _safeTopHud;
        Text _hullText;
        Text _dreadText;
        Image _dreadBarFill;
        Text _haulValText;
        Text _holdUsageText;
        Text _bannerText;
        GameObject _bannerObj;
        GameObject _ftueHintObj;
        Text _ftueHintText;

        // 摇杆与底部技能区
        RectTransform _joyBaseRt;
        RectTransform _joyKnobRt;
        bool _touchSteerActive;
        Vector2 _touchOriginLocal;
        Vector2 _steerInput;

        Button _salvagePopBtn;
        Text _salvagePopText;
        Button _sonarBtn;
        Text _sonarBtnText;
        Button _turboBtn;
        Text _turboBtnText;
        Button _cargoToggleBtn;
        Text _cargoToggleText;
        Button _radarAdBtn;

        // 组件 #1：环形打捞指针盘
        GameObject _dialOverlay;
        Image _dialCritArc;
        Image _dialGood1Arc;
        Image _dialGood2Arc;
        Image _dialSnagArc;
        Image _dialProgressArc;
        RectTransform _dialNeedleRt;
        Text _dialTitleText;
        Text _dialPctText;
        Text _dialSubText;

        // 组件 #2：俄罗斯方块船舱抽屉
        GameObject _cargoDrawer;
        RectTransform _gridBoardRt;
        Text _cargoTitleText;
        Text _cargoValHeaderText;
        GameObject _stagingCardObj;
        Image _stagingIcon;
        Text _stagingNameText;
        Text _stagingInfoText;
        RectTransform _stagingShapePreview;
        Button _basketAdBtn;
        Button _autoFitBtn;
        Button _rotatePendingBtn;
        Button _discardPendingBtn;
        int _pendingRotation;

        // 船舱网格渲染与实时拖拽状态
        readonly List<Image> _cellImages = new List<Image>();
        readonly List<GameObject> _placedItemViews = new List<GameObject>();
        float _cellSize = 96f;
        float _cellGap = 6f;
        bool _isDraggingLoot;
        CargoLootItem _dragItem;
        bool _dragFromPending;
        int _dragRot;
        RectTransform _dragGhostRt;
        Image _dragGhostIcon;
        Text _dragJettisonHint;
        int _hoverGx = -99;
        int _hoverGy = -99;
        bool _hoverValid;

        // 组件 #3：船毁护金生死抉择弹窗
        GameObject _rescueModal;
        Text _rescueDescText;
        Text _rescueBtnLabel;

        // 震屏与程序化精灵缓存
        float _shakeTimer;
        float _shakeAmp;
        Vector2 _camWorldPos;
        VoyagePhase _lastSyncedPhase = VoyagePhase.Sailing;
        static Sprite _coneSprite;
        static Sprite _fogMaskSprite;
        static Sprite _chartTileSprite;
        static Sprite _thinRingSprite;
        static Sprite _reefIsletSprite;

        sealed class WreckVisual
        {
            public RectTransform Root;
            public Image BeaconHalo;
            public Image ShipSprite;
            public Text TagText;
        }

        sealed class KrakenVisual
        {
            public RectTransform Root;
            public Image Body;
            public Image WarningRing;
            public Text StunTag;
        }

        sealed class WakeBubble
        {
            public RectTransform Rt;
            public Image Img;
            public float Age;
            public float Life;
            public Vector2 WorldPos;
        }

        public static VoyageSeaView Create(Transform parent, BlueDiverApp app)
        {
            var rt = UiKit.CreateRect("VoyageSeaView", parent);
            UiKit.Stretch(rt);
            var view = rt.gameObject.AddComponent<VoyageSeaView>();
            view.Build(app);
            return view;
        }

        void Build(BlueDiverApp app)
        {
            _app = app;
            EnsureProceduralSeaSprites();

            // 1. 全屏海面视口（深青靛海面，拉开暗礁/船体/探照灯光明暗动态跨度）
            _seaViewport = UiKit.CreateRect("SeaViewport", transform);
            UiKit.Stretch(_seaViewport);
            var seaBg = _seaViewport.gameObject.AddComponent<Image>();
            seaBg.color = new Color(0.055f, 0.175f, 0.255f, 1f);
            seaBg.raycastTarget = false;
            _seaViewport.gameObject.AddComponent<RectMask2D>();

            _worldRoot = UiKit.CreateRect("WorldRoot", _seaViewport);
            _worldRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _worldRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _worldRoot.sizeDelta = Vector2.zero;

            // 海图经纬网格底纹（提供极强的航行速度感）
            _chartGridLayer = UiKit.CreateRect("ChartGrid", _worldRoot);
            var chartImg = _chartGridLayer.gameObject.AddComponent<Image>();
            chartImg.sprite = _chartTileSprite;
            chartImg.type = Image.Type.Tiled;
            chartImg.pixelsPerUnitMultiplier = 1f;
            chartImg.color = new Color(0.16f, 0.45f, 0.56f, 0.22f);
            chartImg.raycastTarget = false;
            _chartGridLayer.sizeDelta = new Vector2(2400f, 2800f);
            _chartGridLayer.anchoredPosition = new Vector2(0f, 100f);

            _wakeLayer = UiKit.CreateRect("WakeLayer", _worldRoot);
            _reefLayer = UiKit.CreateRect("ReefLayer", _worldRoot);
            _wreckLayer = UiKit.CreateRect("WreckLayer", _worldRoot);
            _krakenLayer = UiKit.CreateRect("KrakenLayer", _worldRoot);

            // 船尾浪花池
            for (int i = 0; i < 24; i++)
            {
                var img = UiKit.CreateImage("Wake_" + i, _wakeLayer, UiKit.CircleSprite, new Color(0.70f, 0.94f, 0.98f, 0f));
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = new Vector2(24f, 24f);
                img.gameObject.SetActive(false);
                _wakePool.Add(new WakeBubble { Rt = img.rectTransform, Img = img, Life = 0.7f });
            }

            // 声呐扩散波纹
            _sonarRingImg = UiKit.CreateImage("SonarRing", _worldRoot, _thinRingSprite, new Color(0.28f, 0.96f, 0.98f, 0.92f));
            _sonarRingImg.raycastTarget = false;
            _sonarRingRt = _sonarRingImg.rectTransform;
            _sonarRingRt.sizeDelta = new Vector2(80f, 80f);
            _sonarRingImg.gameObject.SetActive(false);

            // 玩家摸金船与探照灯锥光
            _boatPivot = UiKit.CreateRect("BoatPivot", _worldRoot);
            _boatPivot.sizeDelta = Vector2.zero;

            var coneImg = UiKit.CreateImage("SearchlightCone", _boatPivot, _coneSprite, new Color(1f, 0.92f, 0.62f, 0.68f));
            coneImg.raycastTarget = false;
            coneImg.preserveAspect = false;
            _searchlightCone = coneImg.rectTransform;
            _searchlightCone.pivot = new Vector2(0.5f, 0.08f);
            _searchlightCone.sizeDelta = new Vector2(460f, 590f);
            _searchlightCone.anchoredPosition = Vector2.zero;

            var boatGlow = UiKit.CreateImage("BoatAmberAura", _boatPivot, UiKit.SoftAuraSprite, new Color(1f, 0.84f, 0.44f, 0.54f));
            boatGlow.raycastTarget = false;
            boatGlow.rectTransform.sizeDelta = new Vector2(210f, 250f);

            var boatImg = UiKit.CreateImage("BoatSprite", _boatPivot, UiKit.LoadArtSprite("Sprites/boat_trawler"));
            boatImg.raycastTarget = false;
            _boatVisual = boatImg.rectTransform;
            _boatVisual.sizeDelta = new Vector2(96f, 174f);

            // 灯塔撤离蓄力光圈（贴在船身外）
            _extractRingFill = UiKit.CreateImage("ExtractRing", _boatPivot, _thinRingSprite, new Color(0.28f, 1f, 0.62f, 0.96f));
            _extractRingFill.raycastTarget = false;
            _extractRingFill.type = Image.Type.Filled;
            _extractRingFill.fillMethod = Image.FillMethod.Radial360;
            _extractRingFill.fillOrigin = (int)Image.Origin360.Top;
            _extractRingFill.fillClockwise = true;
            _extractRingRt = _extractRingFill.rectTransform;
            _extractRingRt.sizeDelta = new Vector2(180f, 180f);
            _extractRingFill.gameObject.SetActive(false);

            // 全屏暗雾遮罩（柔和暗角，营造深海探照灯氛围）
            var fog = UiKit.CreateImage("FogMask", _seaViewport, _fogMaskSprite, new Color(0.01f, 0.04f, 0.07f, 0.72f));
            fog.raycastTarget = false;
            fog.preserveAspect = false;
            UiKit.Stretch(fog.rectTransform);

            // 怨气飙红边缘警报暗角
            _dreadVignette = UiKit.CreateImage("DreadVignette", _seaViewport, _fogMaskSprite, new Color(0.88f, 0.08f, 0.10f, 0f));
            _dreadVignette.raycastTarget = false;
            _dreadVignette.preserveAspect = false;
            UiKit.Stretch(_dreadVignette.rectTransform);

            // 2. 全屏航行触控板（放在世界层之上、按钮之下）
            var touchGo = UiKit.CreateRect("SeaTouchPad", transform);
            UiKit.Stretch(touchGo);
            var touchImg = touchGo.gameObject.AddComponent<Image>();
            touchImg.color = new Color(0f, 0f, 0f, 0f);
            var steerer = touchGo.gameObject.AddComponent<SeaSteerPad>();
            steerer.Init(this);

            // 虚拟航向罗盘摇杆
            var jb = UiKit.CreateImage("JoyBase", transform, UiKit.RingSprite, new Color(0.86f, 0.96f, 1f, 0.36f));
            jb.raycastTarget = false;
            _joyBaseRt = jb.rectTransform;
            _joyBaseRt.sizeDelta = new Vector2(168f, 168f);
            var jk = UiKit.CreateImage("JoyKnob", _joyBaseRt, UiKit.CircleSprite, new Color(1f, 0.86f, 0.42f, 0.88f));
            jk.raycastTarget = false;
            _joyKnobRt = jk.rectTransform;
            _joyKnobRt.sizeDelta = new Vector2(68f, 68f);
            _joyBaseRt.gameObject.SetActive(false);

            // 3. 边缘方向指示标（灯塔安全撤离 / 最近沉船 / 海怪逼近）
            BuildCompassMarkers();

            // 4. 顶部安全区战术 HUD
            BuildTopHud();

            // 5. 底部操船与主动技能坞
            BuildBottomActionCluster();

            // 6. 环形指针打捞盘
            BuildSalvageDialOverlay();

            // 7. 真·俄罗斯方块船舱抽屉
            BuildCargoHoldDrawer();

            // 8. 船毁护金生死抉择弹窗
            BuildSinkingRescueModal();
        }

        void BuildCompassMarkers()
        {
            var homePanel = UiKit.CreatePanel("HomeCompass", transform, new Color(0.06f, 0.40f, 0.24f, 0.92f), true);
            homePanel.raycastTarget = false;
            _homeCompassRt = homePanel.rectTransform;
            _homeCompassRt.anchorMin = new Vector2(0.5f, 0.5f);
            _homeCompassRt.anchorMax = new Vector2(0.5f, 0.5f);
            _homeCompassRt.sizeDelta = new Vector2(210f, 54f);
            _homeCompassText = UiKit.CreateText("Txt", homePanel.transform, "灯塔撤离 120m", 24,
                new Color(0.84f, 1f, 0.88f), TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_homeCompassText.rectTransform, 6f, 2f, 6f, 2f);

            var wreckPanel = UiKit.CreatePanel("WreckCompass", transform, new Color(0.45f, 0.26f, 0.05f, 0.90f), true);
            wreckPanel.raycastTarget = false;
            _wreckCompassRt = wreckPanel.rectTransform;
            _wreckCompassRt.anchorMin = new Vector2(0.5f, 0.5f);
            _wreckCompassRt.anchorMax = new Vector2(0.5f, 0.5f);
            _wreckCompassRt.sizeDelta = new Vector2(204f, 52f);
            _wreckCompassText = UiKit.CreateText("Txt", wreckPanel.transform, "沉船 180m", 24,
                new Color(1f, 0.94f, 0.62f), TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_wreckCompassText.rectTransform, 6f, 2f, 6f, 2f);

            var dangerPanel = UiKit.CreatePanel("DangerCompass", transform, new Color(0.76f, 0.10f, 0.10f, 0.94f), true);
            dangerPanel.raycastTarget = false;
            _dangerCompassRt = dangerPanel.rectTransform;
            _dangerCompassRt.anchorMin = new Vector2(0.5f, 0.5f);
            _dangerCompassRt.anchorMax = new Vector2(0.5f, 0.5f);
            _dangerCompassRt.sizeDelta = new Vector2(180f, 52f);
            var dt = UiKit.CreateText("Txt", dangerPanel.transform, "海怪逼近!", 25, Color.white, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(dt.rectTransform, 6f, 2f, 6f, 2f);
            _dangerCompassRt.gameObject.SetActive(false);
        }

        void BuildTopHud()
        {
            _safeTopHud = UiKit.CreateRect("SafeTopHud", transform);
            ApplyTopSafeLayout();
            PortraitViewport.SafeAreaChanged += ApplyTopSafeLayout;

            // 左上：耐久 + 怨气警报条（避让微信胶囊）
            var leftBox = UiKit.CreatePanel("LeftStatus", _safeTopHud, new Color(0.03f, 0.09f, 0.14f, 0.84f), true);
            leftBox.raycastTarget = false;
            leftBox.rectTransform.SetAnchors(0.03f, 0.06f, 0.50f, 0.96f);

            _hullText = UiKit.CreateText("Hull", leftBox.transform, "船体耐久 3/3", 26, new Color(0.68f, 0.98f, 0.82f),
                TextAnchor.MiddleLeft, true, true);
            _hullText.rectTransform.SetAnchors(0.05f, 0.54f, 0.95f, 0.95f);

            var track = UiKit.CreatePanel("DreadTrack", leftBox.transform, new Color(0.08f, 0.14f, 0.20f, 0.95f), true);
            track.raycastTarget = false;
            track.rectTransform.SetAnchors(0.05f, 0.12f, 0.95f, 0.46f);
            _dreadBarFill = UiKit.CreatePanel("Fill", track.transform, new Color(0.24f, 0.82f, 0.64f, 1f), true);
            _dreadBarFill.raycastTarget = false;
            _dreadBarFill.rectTransform.SetAnchors(0f, 0f, 0.08f, 1f);
            _dreadText = UiKit.CreateText("DreadTxt", track.transform, "深海怨气 0%", 24, Color.white,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_dreadText.rectTransform);

            // 中右（避开最右上胶囊）：舱内估值 + 舱格占用
            var valBox = UiKit.CreatePanel("ValStatus", _safeTopHud, new Color(0.04f, 0.10f, 0.16f, 0.84f), true);
            valBox.raycastTarget = false;
            valBox.rectTransform.SetAnchors(0.52f, 0.06f, 0.97f, 0.96f);

            _haulValText = UiKit.CreateText("Val", valBox.transform, "舱内 ¥0", 30, new Color(1f, 0.90f, 0.42f),
                TextAnchor.MiddleCenter, true, true);
            _haulValText.rectTransform.SetAnchors(0.04f, 0.46f, 0.96f, 0.96f);

            _holdUsageText = UiKit.CreateText("Use", valBox.transform, "船舱 0/14 格", 24, new Color(0.76f, 0.94f, 1f),
                TextAnchor.MiddleCenter, false, true);
            _holdUsageText.rectTransform.SetAnchors(0.04f, 0.06f, 0.96f, 0.46f);

            // 动态事件横幅
            var ban = UiKit.CreatePanel("EventBanner", transform, new Color(0.05f, 0.13f, 0.20f, 0.88f), true);
            ban.raycastTarget = false;
            ban.rectTransform.SetAnchors(0.08f, 0.785f, 0.92f, 0.835f);
            _bannerObj = ban.gameObject;
            _bannerText = UiKit.CreateText("Txt", ban.transform, "", 26, new Color(1f, 0.94f, 0.60f),
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_bannerText.rectTransform, 14f, 4f, 14f, 4f);
            _bannerObj.SetActive(false);

            // 首航引导条
            var ftue = UiKit.CreatePanel("FtueHint", transform, new Color(0.06f, 0.22f, 0.30f, 0.88f), true);
            ftue.raycastTarget = false;
            ftue.rectTransform.SetAnchors(0.10f, 0.725f, 0.90f, 0.775f);
            _ftueHintObj = ftue.gameObject;
            _ftueHintText = UiKit.CreateText("Txt", ftue.transform, "单指拖动开船，靠近前方发光沉船立刻打捞！", 26,
                Color.white, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_ftueHintText.rectTransform, 12f, 4f, 12f, 4f);
        }

        void BuildBottomActionCluster()
        {
            // 左下：货舱按钮 + 大红雷达透视(IAA #3)
            _cargoToggleBtn = UiKit.CreateSkinButton("CargoBtn", transform, "UI/ui_btn_ocean", "船舱 0/14",
                Color.white, 28, OnClickOpenCargo);
            _cargoToggleBtn.GetComponent<RectTransform>().SetAnchors(0.04f, 0.055f, 0.35f, 0.132f);
            _cargoToggleText = _cargoToggleBtn.GetComponentInChildren<Text>();

            _radarAdBtn = UiKit.CreateAdButton("RadarAdBtn", transform, "大红雷达", true, 24, OnClickRadarAd);
            _radarAdBtn.GetComponent<RectTransform>().SetAnchors(0.04f, 0.145f, 0.35f, 0.212f);

            // 右下：主动反制双技【声呐震怪】+【涡轮疾驰】
            _sonarBtn = UiKit.CreateSkinButton("SonarBtn", transform, "UI/ui_btn_jade", "声呐震怪",
                Color.white, 28, OnClickSonarPulse);
            _sonarBtn.GetComponent<RectTransform>().SetAnchors(0.67f, 0.145f, 0.96f, 0.222f);
            _sonarBtnText = _sonarBtn.GetComponentInChildren<Text>();

            _turboBtn = UiKit.CreateSkinButton("TurboBtn", transform, "UI/ui_btn_amber", "涡轮疾驰",
                Color.white, 28, OnClickTurboDash);
            _turboBtn.GetComponent<RectTransform>().SetAnchors(0.67f, 0.055f, 0.96f, 0.132f);
            _turboBtnText = _turboBtn.GetComponentInChildren<Text>();

            // 正下方大号发光「立刻打捞」钮（靠近沉船时自动跃出）
            _salvagePopBtn = UiKit.CreateSkinButton("SalvagePopBtn", transform, "UI/ui_btn_amber", "立刻打捞沉船！",
                Color.white, 34, OnClickStartNearbySalvage);
            var srt = _salvagePopBtn.GetComponent<RectTransform>();
            srt.SetAnchors(0.24f, 0.240f, 0.76f, 0.325f);
            UiKit.AttachSheenSweep(srt);
            _salvagePopText = _salvagePopBtn.GetComponentInChildren<Text>();
            _salvagePopBtn.gameObject.SetActive(false);
        }

        void BuildSalvageDialOverlay()
        {
            var ov = UiKit.CreatePanel("SalvageDialOverlay", transform, new Color(0.02f, 0.06f, 0.10f, 0.22f), false);
            UiKit.Stretch(ov.rectTransform);
            var tapFull = ov.gameObject.AddComponent<Button>();
            tapFull.targetGraphic = ov;
            tapFull.onClick.AddListener(OnTapSalvageDial);
            _dialOverlay = ov.gameObject;

            // 居中偏下铜铁打捞盘卡片（让出上半屏 42% 视野，打捞时依然能紧盯海面与逼近海怪！）
            var panel = UiKit.CreatePanel("DialCard", ov.transform, new Color(0.05f, 0.12f, 0.18f, 0.96f), true);
            panel.raycastTarget = false;
            panel.rectTransform.SetAnchors(0.08f, 0.08f, 0.92f, 0.56f);

            _dialTitleText = UiKit.CreateText("Title", panel.transform, "沉船打捞 · 踩中金区暴击出大红！", 30,
                new Color(1f, 0.92f, 0.48f), TextAnchor.MiddleCenter, true, true);
            _dialTitleText.rectTransform.SetAnchors(0.04f, 0.86f, 0.96f, 0.96f);

            // 环形轨道（严格使用 Radial360 与仿真角度 1:1 对应）
            var dialCenter = UiKit.CreateRect("DialCenter", panel.transform);
            dialCenter.anchorMin = new Vector2(0.5f, 0.50f);
            dialCenter.anchorMax = new Vector2(0.5f, 0.50f);
            dialCenter.sizeDelta = new Vector2(430f, 430f);

            var bgRing = UiKit.CreateImage("BgRing", dialCenter, UiKit.RingSprite, new Color(0.14f, 0.22f, 0.28f, 0.96f));
            bgRing.raycastTarget = false;
            UiKit.Stretch(bgRing.rectTransform);

            _dialGood1Arc = CreateRadialArc("Good1", dialCenter, new Color(0.20f, 0.84f, 0.52f, 0.95f));
            _dialGood2Arc = CreateRadialArc("Good2", dialCenter, new Color(0.20f, 0.84f, 0.52f, 0.95f));
            _dialSnagArc = CreateRadialArc("Snag", dialCenter, new Color(0.88f, 0.18f, 0.16f, 0.96f));
            _dialCritArc = CreateRadialArc("Crit", dialCenter, new Color(1f, 0.84f, 0.18f, 1f));

            // 内圈打捞进度环
            _dialProgressArc = CreateRadialArc("ProgressArc", dialCenter, new Color(0.32f, 0.94f, 1f, 0.92f));
            _dialProgressArc.rectTransform.localScale = Vector3.one * 0.72f;

            // 中央实心深盘 + 百分比
            var coreDisc = UiKit.CreateImage("CoreDisc", dialCenter, UiKit.CircleSprite, new Color(0.04f, 0.10f, 0.15f, 0.96f));
            coreDisc.raycastTarget = false;
            coreDisc.rectTransform.sizeDelta = new Vector2(236f, 236f);

            _dialPctText = UiKit.CreateText("Pct", dialCenter, "0%", 54, Color.white, TextAnchor.MiddleCenter, true, true);
            _dialPctText.rectTransform.sizeDelta = new Vector2(220f, 90f);
            _dialPctText.rectTransform.anchoredPosition = new Vector2(0f, 16f);

            var tapLbl = UiKit.CreateText("TapLbl", dialCenter, "点击全屏停针", 26, new Color(1f, 0.92f, 0.54f),
                TextAnchor.MiddleCenter, true, true);
            tapLbl.rectTransform.sizeDelta = new Vector2(220f, 46f);
            tapLbl.rectTransform.anchoredPosition = new Vector2(0f, -44f);

            // 高对比金色旋转指针（精准落于外环轨道上，绝不压挡中央百分比大字！）
            _dialNeedleRt = UiKit.CreateRect("NeedlePivot", dialCenter);
            _dialNeedleRt.sizeDelta = Vector2.zero;
            var needleBar = UiKit.CreatePanel("Needle", _dialNeedleRt, new Color(1f, 0.98f, 0.88f, 1f), true);
            needleBar.raycastTarget = false;
            needleBar.rectTransform.pivot = new Vector2(0.5f, 0f);
            needleBar.rectTransform.sizeDelta = new Vector2(14f, 108f);
            needleBar.rectTransform.anchoredPosition = new Vector2(0f, 114f);

            var tip = UiKit.CreateImage("Tip", _dialNeedleRt, UiKit.CircleSprite, new Color(1f, 0.34f, 0.20f, 1f));
            tip.raycastTarget = false;
            tip.rectTransform.sizeDelta = new Vector2(30f, 30f);
            tip.rectTransform.anchoredPosition = new Vector2(0f, 214f);

            _dialSubText = UiKit.CreateText("Sub", panel.transform, "绿区 +36%  ·  金区暴击 +56%  ·  红礁惊怪", 25,
                new Color(0.80f, 0.94f, 0.98f), TextAnchor.MiddleCenter, false, true);
            _dialSubText.rectTransform.SetAnchors(0.05f, 0.10f, 0.95f, 0.18f);

            var cancelBtn = UiKit.CreateSkinButton("CancelSalvage", panel.transform, "UI/ui_btn_coral", "放弃打捞（躲怪）",
                Color.white, 26, () =>
                {
                    _sim?.CancelSalvage();
                    SyncOverlayVisibility();
                });
            cancelBtn.GetComponent<RectTransform>().SetAnchors(0.28f, 0.02f, 0.72f, 0.095f);

            _dialOverlay.SetActive(false);
        }

        Image CreateRadialArc(string name, Transform parent, Color col)
        {
            var img = UiKit.CreateImage(name, parent, UiKit.RingSprite, col);
            img.raycastTarget = false;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Top;
            img.fillClockwise = true;
            UiKit.Stretch(img.rectTransform);
            return img;
        }

        void BuildCargoHoldDrawer()
        {
            // 下半屏 58% 为俄罗斯方块船舱抽屉，上半屏 42% 依然裸露实时深海（可亲眼看见海怪逼近！）
            var drawer = UiKit.CreatePanel("CargoHoldDrawer", transform, new Color(0.05f, 0.10f, 0.15f, 0.96f), true);
            drawer.rectTransform.SetAnchors(0.02f, 0.015f, 0.98f, 0.625f);
            _cargoDrawer = drawer.gameObject;

            // 顶部标题条
            _cargoTitleText = UiKit.CreateText("Title", drawer.transform, "摸金船舱 · 拖拽拼格 / 点宝物旋转", 28,
                new Color(1f, 0.90f, 0.50f), TextAnchor.MiddleLeft, true, true);
            _cargoTitleText.rectTransform.SetAnchors(0.03f, 0.925f, 0.64f, 0.985f);

            _cargoValHeaderText = UiKit.CreateText("Val", drawer.transform, "估值 ¥0", 30,
                new Color(0.54f, 1f, 0.72f), TextAnchor.MiddleRight, true, true);
            _cargoValHeaderText.rectTransform.SetAnchors(0.64f, 0.925f, 0.97f, 0.985f);

            // 待入舱新宝物浮台（支持直接按住拖进下方网格！）
            var stg = UiKit.CreatePanel("StagingCard", drawer.transform, new Color(0.14f, 0.12f, 0.09f, 0.96f), true);
            stg.rectTransform.SetAnchors(0.03f, 0.765f, 0.97f, 0.918f);
            _stagingCardObj = stg.gameObject;

            var stgDrag = stg.gameObject.AddComponent<LootDragHandle>();
            stgDrag.InitPending(this);

            _stagingIcon = UiKit.CreateImage("Icon", stg.transform, null);
            _stagingIcon.raycastTarget = false;
            _stagingIcon.rectTransform.SetAnchors(0.02f, 0.08f, 0.17f, 0.92f);

            _stagingNameText = UiKit.CreateText("Name", stg.transform, "", 27, new Color(1f, 0.94f, 0.62f),
                TextAnchor.MiddleLeft, true, true);
            _stagingNameText.rectTransform.SetAnchors(0.18f, 0.52f, 0.54f, 0.94f);

            _stagingInfoText = UiKit.CreateText("Info", stg.transform, "", 25, new Color(0.84f, 0.95f, 1f),
                TextAnchor.MiddleLeft, false, true);
            _stagingInfoText.rectTransform.SetAnchors(0.18f, 0.08f, 0.54f, 0.52f);

            _stagingShapePreview = UiKit.CreateRect("ShapeMini", stg.transform);
            _stagingShapePreview.SetAnchors(0.54f, 0.12f, 0.67f, 0.88f);

            _rotatePendingBtn = UiKit.CreateSkinButton("RotBtn", stg.transform, "UI/ui_btn_ocean", "旋转",
                Color.white, 24, () =>
                {
                    _pendingRotation = (_pendingRotation + 1) % 4;
                    AudioManager.Instance?.PlaySfx("sfx_grid_rotate", 0.85f);
                    RebuildStagingPreview();
                });
            _rotatePendingBtn.GetComponent<RectTransform>().SetAnchors(0.68f, 0.52f, 0.83f, 0.92f);

            _discardPendingBtn = UiKit.CreateSkinButton("DiscBtn", stg.transform, "UI/ui_btn_coral", "扔海里",
                Color.white, 24, () =>
                {
                    _sim?.DiscardPendingLoot();
                    AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.72f);
                    RefreshCargoDrawer();
                });
            _discardPendingBtn.GetComponent<RectTransform>().SetAnchors(0.84f, 0.52f, 0.98f, 0.92f);

            _autoFitBtn = UiKit.CreateSkinButton("AutoFitBtn", stg.transform, "UI/ui_btn_jade", "一键速塞入舱",
                Color.white, 25, OnClickAutoFitPending);
            _autoFitBtn.GetComponent<RectTransform>().SetAnchors(0.68f, 0.08f, 0.98f, 0.48f);

            // 中央俄罗斯方块船舱格盘容器
            _gridBoardRt = UiKit.CreateRect("GridBoard", drawer.transform);
            _gridBoardRt.anchorMin = new Vector2(0.5f, 0.42f);
            _gridBoardRt.anchorMax = new Vector2(0.5f, 0.42f);
            _gridBoardRt.sizeDelta = new Vector2(620f, 520f);

            // 底部控制行：应急吊篮 +4 格 (IAA #1) + 确认收舱继续出海
            _basketAdBtn = UiKit.CreateAdButton("BasketAdBtn", drawer.transform, "应急吊篮(+4格)", true, 26, OnClickBasketAd);
            _basketAdBtn.GetComponent<RectTransform>().SetAnchors(0.03f, 0.022f, 0.49f, 0.105f);

            var doneBtn = UiKit.CreateSkinButton("DoneCargoBtn", drawer.transform, "UI/ui_btn_jade", "收舱 · 继续航行",
                Color.white, 28, OnClickCloseCargo);
            doneBtn.GetComponent<RectTransform>().SetAnchors(0.51f, 0.022f, 0.97f, 0.105f);

            // 悬浮拖拽幽灵件（挂在抽屉最顶层）
            _dragGhostRt = UiKit.CreateRect("DragGhost", drawer.transform);
            _dragGhostRt.sizeDelta = new Vector2(180f, 180f);
            var ghostBg = _dragGhostRt.gameObject.AddComponent<Image>();
            ghostBg.color = new Color(1f, 0.88f, 0.40f, 0.25f);
            ghostBg.raycastTarget = false;
            _dragGhostIcon = UiKit.CreateImage("GhostIc", _dragGhostRt, null);
            _dragGhostIcon.raycastTarget = false;
            UiKit.Stretch(_dragGhostIcon.rectTransform, 6f, 6f, 6f, 6f);
            _dragJettisonHint = UiKit.CreateText("Jettison", _dragGhostRt, "松手扔海里腾格", 24,
                new Color(1f, 0.34f, 0.28f), TextAnchor.MiddleCenter, true, true);
            _dragJettisonHint.rectTransform.anchoredPosition = new Vector2(0f, -95f);
            _dragJettisonHint.rectTransform.sizeDelta = new Vector2(240f, 44f);
            _dragGhostRt.gameObject.SetActive(false);

            _cargoDrawer.SetActive(false);
        }

        void BuildSinkingRescueModal()
        {
            var bg = UiKit.CreatePanel("SinkingRescueModal", transform, new Color(0.14f, 0.02f, 0.02f, 0.86f), false);
            UiKit.Stretch(bg.rectTransform);
            _rescueModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.06f, 0.27f, 0.94f, 0.74f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "船 体 破 裂 · 宝 物 危 急 ！", "UI/ui_banner_crimson");

            var krakenIc = UiKit.CreateImage("Kraken", card.transform, UiKit.LoadArtSprite("Sprites/sea_kraken"));
            krakenIc.raycastTarget = false;
            krakenIc.rectTransform.SetAnchors(0.32f, 0.56f, 0.68f, 0.86f);

            _rescueDescText = UiKit.CreateText("Desc", card.transform,
                "摸金船遭海怪重创即将沉没！\n舱内 ¥0 宝物即将全部沉入深渊！", 28,
                new Color(0.68f, 0.12f, 0.10f), TextAnchor.MiddleCenter, true, false);
            _rescueDescText.rectTransform.SetAnchors(0.06f, 0.36f, 0.94f, 0.56f);

            var rescueBtn = UiKit.CreateAdButton("RescueBtn", card.transform, "救生涡轮 · 护金安全撤离！", false, 30, OnClickRescueAd);
            rescueBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.18f, 0.94f, 0.33f);
            _rescueBtnLabel = rescueBtn.GetComponentInChildren<Text>();

            var abandonBtn = UiKit.CreateSkinButton("AbandonBtn", card.transform, "UI/Studio/Ad/ui_btn_soft_cream",
                "放弃货舱漂流返港（仅领 ¥300 救济）", UiKit.InkSub, 25, OnClickAbandonAtSea, null, true, false);
            abandonBtn.GetComponent<RectTransform>().SetAnchors(0.14f, 0.05f, 0.86f, 0.145f);

            _rescueModal.SetActive(false);
        }

        void OnDestroy()
        {
            PortraitViewport.SafeAreaChanged -= ApplyTopSafeLayout;
        }

        void ApplyTopSafeLayout()
        {
            if (_safeTopHud == null) return;
            float topFrac = Mathf.Clamp(PortraitViewport.TopSafeDesignPx / PortraitViewport.DesignH, 0.028f, 0.115f);
            _safeTopHud.SetAnchors(0f, 1f - topFrac - 0.072f, 1f, 1f - topFrac);
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
            if (!visible)
            {
                _touchSteerActive = false;
                _steerInput = Vector2.zero;
                if (_joyBaseRt != null) _joyBaseRt.gameObject.SetActive(false);
            }
        }

        public void BeginVoyage(PlayerProgress progress)
        {
            _sim = new VoyageSim(progress);
            _camWorldPos = new Vector2(_sim.BoatX, _sim.BoatY + 120f);
            _touchSteerActive = false;
            _steerInput = Vector2.zero;
            _pendingRotation = 0;
            _isDraggingLoot = false;
            if (_dragGhostRt != null) _dragGhostRt.gameObject.SetActive(false);
            if (_joyBaseRt != null) _joyBaseRt.gameObject.SetActive(false);

            RebuildWorldEntities();
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
            RefreshTopHud();
            _ftueHintObj.SetActive(progress.VoyageCount < 2);
            _ftueHintText.text = "按住拖动开船，靠近前方发光沉船立刻打捞！";
            _radarAdBtn.gameObject.SetActive(true);
        }

        void RebuildWorldEntities()
        {
            for (int i = _reefLayer.childCount - 1; i >= 0; i--) Destroy(_reefLayer.GetChild(i).gameObject);
            for (int i = _wreckLayer.childCount - 1; i >= 0; i--) Destroy(_wreckLayer.GetChild(i).gameObject);
            for (int i = _krakenLayer.childCount - 1; i >= 0; i--) Destroy(_krakenLayer.GetChild(i).gameObject);
            _wreckVisuals.Clear();
            _krakenVisuals.Clear();

            // 灯塔安全区（南方起点，精致薄环+暖绿柔光，绝不用粗塑料圈！）
            var safeAura = UiKit.CreateImage("LighthouseSafeAura", _reefLayer, UiKit.SoftAuraSprite, new Color(0.24f, 0.96f, 0.64f, 0.28f));
            safeAura.raycastTarget = false;
            safeAura.rectTransform.sizeDelta = new Vector2(VoyageSim.LighthouseSafeRadius * 2.15f, VoyageSim.LighthouseSafeRadius * 2.15f);
            safeAura.rectTransform.anchoredPosition = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY);

            var safeZone = UiKit.CreateImage("LighthouseSafeRing", _reefLayer, _thinRingSprite, new Color(0.42f, 1f, 0.72f, 0.78f));
            safeZone.raycastTarget = false;
            safeZone.rectTransform.sizeDelta = new Vector2(VoyageSim.LighthouseSafeRadius * 2f, VoyageSim.LighthouseSafeRadius * 2f);
            safeZone.rectTransform.anchoredPosition = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY);
            _lighthouseBeaconRt = safeZone.rectTransform;

            var lh = UiKit.CreateImage("Lighthouse", _reefLayer, UiKit.LoadArtSprite("Sprites/sea_lighthouse"));
            lh.raycastTarget = false;
            _lighthouseRt = lh.rectTransform;
            _lighthouseRt.sizeDelta = new Vector2(186f, 236f);
            _lighthouseRt.anchoredPosition = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY - 10f);

            var lhLbl = UiKit.CreateText("LhLbl", _lighthouseRt, "灯塔安全撤离区", 25, new Color(0.82f, 1f, 0.88f),
                TextAnchor.MiddleCenter, true, true);
            lhLbl.rectTransform.sizeDelta = new Vector2(240f, 40f);
            lhLbl.rectTransform.anchoredPosition = new Vector2(0f, -124f);
            _lighthouseLblObj = lhLbl.gameObject;

            // 锯齿状深海玄武岩礁石岛屿 + 白浪沫边（彻底消灭廉价灰圈！）
            for (int i = 0; i < _sim.Reefs.Count; i++)
            {
                var rf = _sim.Reefs[i];
                var foam = UiKit.CreateImage("ReefFoam_" + i, _reefLayer, _thinRingSprite, new Color(0.56f, 0.88f, 0.96f, 0.32f));
                foam.raycastTarget = false;
                foam.rectTransform.sizeDelta = new Vector2(rf.Radius * 2.45f, rf.Radius * 2.45f);
                foam.rectTransform.anchoredPosition = new Vector2(rf.X, rf.Y);

                var rock = UiKit.CreateImage("Reef_" + i, _reefLayer, _reefIsletSprite, Color.white);
                rock.raycastTarget = false;
                rock.rectTransform.sizeDelta = new Vector2(rf.Radius * 2.2f, rf.Radius * 2.2f);
                rock.rectTransform.anchoredPosition = new Vector2(rf.X, rf.Y);
                rock.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (i * 73) % 360);
            }

            // 沉船点
            SyncWreckNodes();

            // 克苏鲁海怪（猩红光晕+精致薄警报圈）
            for (int i = 0; i < _sim.Krakens.Count; i++)
            {
                var k = _sim.Krakens[i];
                var root = UiKit.CreateRect("Kraken_" + k.Id, _krakenLayer);
                root.sizeDelta = new Vector2(190f, 190f);

                var aura = UiKit.CreateImage("Aura", root, UiKit.SoftAuraSprite, new Color(0.95f, 0.14f, 0.14f, 0.48f));
                aura.raycastTarget = false;
                aura.rectTransform.sizeDelta = new Vector2(230f, 230f);

                var ring = UiKit.CreateImage("WarnRing", root, _thinRingSprite, new Color(1f, 0.28f, 0.22f, 0.85f));
                ring.raycastTarget = false;
                ring.rectTransform.sizeDelta = new Vector2(188f, 188f);

                var body = UiKit.CreateImage("Body", root, UiKit.LoadArtSprite("Sprites/sea_kraken"));
                body.raycastTarget = false;
                body.rectTransform.sizeDelta = new Vector2(168f, 162f);

                var stun = UiKit.CreateText("Stun", root, "声呐晕眩!", 25, new Color(0.45f, 0.98f, 1f),
                    TextAnchor.MiddleCenter, true, true);
                stun.rectTransform.anchoredPosition = new Vector2(0f, 98f);
                stun.rectTransform.sizeDelta = new Vector2(190f, 40f);
                stun.gameObject.SetActive(false);

                root.gameObject.SetActive(false);
                _krakenVisuals.Add(new KrakenVisual { Root = root, Body = body, WarningRing = ring, StunTag = stun });
            }
        }

        void SyncWreckNodes()
        {
            for (int i = 0; i < _sim.Wrecks.Count; i++)
            {
                var w = _sim.Wrecks[i];
                if (!_wreckVisuals.TryGetValue(w.Id, out var vis))
                {
                    var root = UiKit.CreateRect("Wreck_" + w.Id, _wreckLayer);
                    root.sizeDelta = new Vector2(184f, 184f);
                    root.anchoredPosition = new Vector2(w.X, w.Y);

                    Color haloCol = GetWreckBeaconColor(w);
                    var halo = UiKit.CreateImage("Halo", root, UiKit.SoftAuraSprite, new Color(haloCol.r, haloCol.g, haloCol.b, 0.62f));
                    halo.raycastTarget = false;
                    halo.rectTransform.sizeDelta = new Vector2(228f, 228f);

                    var ring = UiKit.CreateImage("Ring", root, _thinRingSprite, new Color(haloCol.r, haloCol.g, haloCol.b, 0.88f));
                    ring.raycastTarget = false;
                    ring.rectTransform.sizeDelta = new Vector2(174f, 174f);

                    var sp = UiKit.CreateImage("Ship", root, UiKit.LoadArtSprite("Sprites/sea_shipwreck"));
                    sp.raycastTarget = false;
                    sp.rectTransform.sizeDelta = new Vector2(152f, 144f);

                    string tagStr = w.IsLockedChestWreck ? "秘锁黑铁箱" :
                        (w.Tier == LootRarity.Mythic ? "传世大红沉船!" :
                        (w.Tier == LootRarity.Epic ? "珍奇沉船" : "古物沉船"));
                    var tag = UiKit.CreateText("Tag", root, tagStr, 25,
                        w.Tier == LootRarity.Mythic ? new Color(1f, 0.90f, 0.36f) : Color.white,
                        TextAnchor.MiddleCenter, true, true);
                    tag.rectTransform.anchoredPosition = new Vector2(0f, 92f);
                    tag.rectTransform.sizeDelta = new Vector2(220f, 42f);

                    vis = new WreckVisual { Root = root, BeaconHalo = halo, ShipSprite = sp, TagText = tag };
                    _wreckVisuals[w.Id] = vis;
                }

                bool visOn = w.Revealed && !w.Salvaged;
                vis.Root.gameObject.SetActive(visOn);
                if (visOn)
                {
                    float pulse = 0.88f + 0.16f * Mathf.Sin(Time.unscaledTime * 3.8f + w.PulseSeed);
                    vis.BeaconHalo.rectTransform.localScale = Vector3.one * pulse;
                    // 仅当沉船文字完全在视口安全区内才显示 Tag，彻底杜绝宽/窄屏右边缘裁切 P0！
                    Vector2 rel = new Vector2(w.X, w.Y) - _camWorldPos;
                    bool tagSafe = Mathf.Abs(rel.x) < 340f && rel.y > -640f && rel.y < 640f && _sim.Phase == VoyagePhase.Sailing;
                    vis.TagText.gameObject.SetActive(tagSafe);
                }
            }
        }

        Color GetWreckBeaconColor(WreckNode w)
        {
            if (w.IsLockedChestWreck) return new Color(0.86f, 0.32f, 0.96f, 0.82f);
            return w.Tier switch
            {
                LootRarity.Mythic => new Color(1f, 0.24f, 0.18f, 0.92f),
                LootRarity.Epic => new Color(0.76f, 0.34f, 1f, 0.82f),
                LootRarity.Rare => new Color(0.24f, 0.78f, 1f, 0.76f),
                _ => new Color(0.32f, 0.92f, 0.56f, 0.72f),
            };
        }

        void Update()
        {
            if (_sim == null || !gameObject.activeInHierarchy) return;
            if (VfxOverlay.Instance != null && VfxOverlay.Instance.IsInHitStop) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            // 键鼠兼容输入（方便 Mac/编辑器实测）
            Vector2 move = _steerInput;
            if (!_touchSteerActive)
            {
                float kx = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float ky = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                if (kx != 0f || ky != 0f) move = new Vector2(kx, ky).normalized;
            }
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (_sim.Phase == VoyagePhase.Salvaging) OnTapSalvageDial();
                else if (_sim.Phase == VoyagePhase.Sailing && _sim.NearbyWreckId >= 0) OnClickStartNearbySalvage();
            }
            if (Input.GetKeyDown(KeyCode.Q)) OnClickSonarPulse();
            if (Input.GetKeyDown(KeyCode.E)) OnClickTurboDash();

            _sim.Step(dt, move.x, move.y, out bool hitTaken, out bool monsterSpawned);

            if (hitTaken)
            {
                TriggerShake(0.35f, 22f);
                AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.95f);
                PlatformService.VibrateMedium();
                UiKit.SpawnFloatingToast($"海怪撞击！耐久 -1（剩 {_sim.HullHp}/{_sim.MaxHullHp}）",
                    new Vector2(0f, 160f), new Color(1f, 0.30f, 0.24f), 34);
            }
            if (monsterSpawned)
            {
                TriggerShake(0.28f, 14f);
                AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.88f);
                PlatformService.VibrateMedium();
            }

            if (_sim.Phase != _lastSyncedPhase)
            {
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
                if (_sim.Phase == VoyagePhase.Extracted)
                {
                    _app.OnVoyageExtracted(_sim);
                    return;
                }
                if (_sim.Phase == VoyagePhase.LostAtSea)
                {
                    _app.OnVoyageLostAtSea(_sim);
                    return;
                }
            }

            UpdateWorldVisuals(dt);
            UpdateCompassMarkers();
            UpdateDialVisuals();
            RefreshTopHud();
            RefreshBottomButtons();
        }

        void UpdateWorldVisuals(float dt)
        {
            // 相机平顺追踪（打捞/整理货舱时将船上移到上半屏视野中心，让你盯着海怪逼近！）
            float camOffsetY = (_sim.Phase == VoyagePhase.CargoPacking || _sim.Phase == VoyagePhase.Salvaging) ? -250f : 60f;
            Vector2 targetCam = new Vector2(_sim.BoatX, _sim.BoatY + camOffsetY);
            _camWorldPos = Vector2.Lerp(_camWorldPos, targetCam, Mathf.Min(1f, dt * 6.5f));

            Vector2 shakeOff = Vector2.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                shakeOff = UnityEngine.Random.insideUnitCircle * (_shakeAmp * (_shakeTimer / 0.35f));
            }
            _worldRoot.anchoredPosition = -_camWorldPos + shakeOff;

            // 船体位置与朝向（boat_trawler 贴图船头朝正北 +Y，对应 90°）
            _boatPivot.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY);
            _boatPivot.localRotation = Quaternion.Euler(0f, 0f, _sim.BoatHeadingDeg - 90f);

            // 船尾浪花发射
            if (_sim.BoatSpeed > 45f && _sim.Phase == VoyagePhase.Sailing)
            {
                _wakeSpawnAcc += dt * (_sim.TurboTimer > 0f ? 22f : 11f);
                while (_wakeSpawnAcc >= 1f)
                {
                    _wakeSpawnAcc -= 1f;
                    var wb = _wakePool[_wakeCursor];
                    _wakeCursor = (_wakeCursor + 1) % _wakePool.Count;
                    float rad = (_sim.BoatHeadingDeg + 180f) * Mathf.Deg2Rad;
                    wb.WorldPos = new Vector2(_sim.BoatX + Mathf.Cos(rad) * 58f + UnityEngine.Random.Range(-10f, 10f),
                        _sim.BoatY + Mathf.Sin(rad) * 58f + UnityEngine.Random.Range(-10f, 10f));
                    wb.Age = 0f;
                    wb.Life = _sim.TurboTimer > 0f ? 0.55f : 0.72f;
                    wb.Rt.anchoredPosition = wb.WorldPos;
                    wb.Img.gameObject.SetActive(true);
                }
            }
            for (int i = 0; i < _wakePool.Count; i++)
            {
                var wb = _wakePool[i];
                if (!wb.Img.gameObject.activeSelf) continue;
                wb.Age += dt;
                float u = wb.Age / wb.Life;
                if (u >= 1f) { wb.Img.gameObject.SetActive(false); continue; }
                wb.Rt.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.85f, u);
                wb.Img.color = _sim.TurboTimer > 0f
                    ? new Color(1f, 0.86f, 0.42f, (1f - u) * 0.65f)
                    : new Color(0.68f, 0.94f, 0.98f, (1f - u) * 0.45f);
            }

            // 声呐扩散波纹
            if (_sim.SonarWaveTimer > 0f)
            {
                _sonarRingImg.gameObject.SetActive(true);
                _sonarRingRt.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY);
                float u = 1f - (_sim.SonarWaveTimer / 1.15f);
                float dia = Mathf.Lerp(80f, 880f, u);
                _sonarRingRt.sizeDelta = new Vector2(dia, dia);
                _sonarRingImg.color = new Color(0.28f, 0.96f, 0.98f, (1f - u) * 0.85f);
            }
            else if (_sonarRingImg.gameObject.activeSelf)
            {
                _sonarRingImg.gameObject.SetActive(false);
            }

            // 灯塔安全区呼吸 + 撤离进度环
            if (_lighthouseBeaconRt != null)
            {
                float s = 0.97f + 0.05f * Mathf.Sin(Time.unscaledTime * 3.0f);
                _lighthouseBeaconRt.localScale = Vector3.one * s;
            }
            if (_sim.ExtractCharge > 0.02f)
            {
                _extractRingFill.gameObject.SetActive(true);
                _extractRingFill.fillAmount = _sim.ExtractCharge;
            }
            else if (_extractRingFill.gameObject.activeSelf)
            {
                _extractRingFill.gameObject.SetActive(false);
            }

            // 沉船同步
            SyncWreckNodes();

            // 克苏鲁海怪同步
            for (int i = 0; i < _sim.Krakens.Count && i < _krakenVisuals.Count; i++)
            {
                var k = _sim.Krakens[i];
                var vis = _krakenVisuals[i];
                vis.Root.gameObject.SetActive(k.Active);
                if (!k.Active) continue;
                vis.Root.anchoredPosition = new Vector2(k.X, k.Y);
                float pulse = 0.94f + 0.09f * Mathf.Sin(Time.unscaledTime * (k.IsAbyssalFrenzy ? 7.5f : 4.2f) + i);
                vis.Body.rectTransform.localScale = Vector3.one * pulse;
                vis.WarningRing.color = k.StunTimer > 0f
                    ? new Color(0.32f, 0.96f, 1f, 0.72f)
                    : new Color(1f, 0.14f, 0.14f, 0.45f + 0.35f * Mathf.Sin(Time.unscaledTime * 7f));
                vis.StunTag.gameObject.SetActive(k.StunTimer > 0f);
                if (k.StunTimer > 0f) vis.StunTag.text = $"晕眩 {k.StunTimer:0.0}s";
            }

            // 深海怨气暗红警报暗角 & 环境音压迫
            float dread01 = Mathf.Clamp01(_sim.Dread / 100f);
            AudioManager.Instance?.SetAbyssAmbience(dread01);
            AudioManager.Instance?.SetBgmUrgency(dread01 >= 0.72f);
            float vigAlpha = dread01 > 0.45f
                ? ((dread01 - 0.45f) / 0.55f) * (0.28f + 0.16f * Mathf.Sin(Time.unscaledTime * 5.2f))
                : 0f;
            _dreadVignette.color = new Color(0.86f, 0.08f, 0.08f, vigAlpha);
        }

        void UpdateCompassMarkers()
        {
            bool showSeaMarkers = _sim.Phase == VoyagePhase.Sailing;

            // 1. 灯塔安全撤离罗盘（仅当灯塔真正滚出视口外时显示，绝不叠在可见灯塔脸上！）
            Vector2 homeRel = new Vector2(VoyageSim.LighthouseX - _camWorldPos.x, VoyageSim.LighthouseY - _camWorldPos.y);
            Vector2 toHome = new Vector2(VoyageSim.LighthouseX - _sim.BoatX, VoyageSim.LighthouseY - _sim.BoatY);
            float homeDist = toHome.magnitude;
            bool homeOffscreen = Mathf.Abs(homeRel.x) > 430f || Mathf.Abs(homeRel.y) > 720f;
            _homeCompassRt.gameObject.SetActive(showSeaMarkers && homeOffscreen);
            if (_homeCompassRt.gameObject.activeSelf)
            {
                _homeCompassRt.anchoredPosition = ClampToEdge(toHome.normalized, 340f, 520f);
                string prefix = _sim.Hold.Items.Count > 0 ? "撤回灯塔 " : "港口灯塔 ";
                _homeCompassText.text = $"{prefix}{(int)homeDist}m";
            }

            // 2. 最近未打捞沉船罗盘（同样仅当在屏外时指示）
            WreckNode nearest = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < _sim.Wrecks.Count; i++)
            {
                var w = _sim.Wrecks[i];
                if (!w.Revealed || w.Salvaged) continue;
                float d = VoyageSim.Dist(_sim.BoatX, _sim.BoatY, w.X, w.Y);
                if (d < bestD) { bestD = d; nearest = w; }
            }
            bool wreckOffscreen = nearest != null && (Mathf.Abs(nearest.X - _camWorldPos.x) > 430f || Mathf.Abs(nearest.Y - _camWorldPos.y) > 720f);
            _wreckCompassRt.gameObject.SetActive(showSeaMarkers && wreckOffscreen);
            if (_wreckCompassRt.gameObject.activeSelf && nearest != null)
            {
                Vector2 dir = new Vector2(nearest.X - _sim.BoatX, nearest.Y - _sim.BoatY).normalized;
                _wreckCompassRt.anchoredPosition = ClampToEdge(dir, 340f, 500f);
                _wreckCompassText.text = (nearest.Tier == LootRarity.Mythic ? "大红沉船 " : "沉船 ") + $"{(int)bestD}m";
            }

            // 3. 海怪威胁方向提示
            KrakenHunter closestK = null;
            float bestKd = float.MaxValue;
            for (int i = 0; i < _sim.Krakens.Count; i++)
            {
                var k = _sim.Krakens[i];
                if (!k.Active) continue;
                float d = VoyageSim.Dist(_sim.BoatX, _sim.BoatY, k.X, k.Y);
                if (d < bestKd) { bestKd = d; closestK = k; }
            }
            bool krakenOffscreen = closestK != null && (Mathf.Abs(closestK.X - _camWorldPos.x) > 430f || Mathf.Abs(closestK.Y - _camWorldPos.y) > 700f);
            _dangerCompassRt.gameObject.SetActive(showSeaMarkers && krakenOffscreen);
            if (_dangerCompassRt.gameObject.activeSelf && closestK != null)
            {
                Vector2 dir = new Vector2(closestK.X - _sim.BoatX, closestK.Y - _sim.BoatY).normalized;
                _dangerCompassRt.anchoredPosition = ClampToEdge(dir, 340f, 470f);
            }
        }

        Vector2 ClampToEdge(Vector2 dir, float halfW, float halfH)
        {
            float sx = Mathf.Abs(dir.x) > 0.001f ? halfW / Mathf.Abs(dir.x) : 9999f;
            float sy = Mathf.Abs(dir.y) > 0.001f ? halfH / Mathf.Abs(dir.y) : 9999f;
            return dir * Mathf.Min(sx, sy);
        }

        void UpdateDialVisuals()
        {
            if (_sim.Phase != VoyagePhase.Salvaging || _sim.Dial == null) return;
            var d = _sim.Dial;
            float critHalf = GameDefs.GetWinchCritHalfAngle(_sim.Progress.WinchLevel);
            float goodHalf = GameDefs.GetWinchGoodHalfAngle(_sim.Progress.WinchLevel);

            SetArc(_dialGood1Arc, d.GoodZone1Deg, goodHalf);
            SetArc(_dialGood2Arc, d.GoodZone2Deg, goodHalf);
            SetArc(_dialCritArc, d.CritZoneDeg, critHalf);
            _dialSnagArc.gameObject.SetActive(d.HasSnagZone);
            if (d.HasSnagZone) SetArc(_dialSnagArc, d.SnagZoneDeg, 22f);

            _dialProgressArc.fillAmount = Mathf.Clamp01(d.Progress);
            _dialNeedleRt.localRotation = Quaternion.Euler(0f, 0f, -d.NeedleDeg);
            _dialPctText.text = $"{Mathf.RoundToInt(d.Progress * 100f)}%";
        }

        void SetArc(Image arc, float centerDeg, float halfDeg)
        {
            arc.fillAmount = Mathf.Clamp01((halfDeg * 2f) / 360f);
            arc.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(centerDeg - halfDeg));
        }

        void RefreshTopHud()
        {
            _hullText.text = $"船体耐久 {_sim.HullHp}/{_sim.MaxHullHp}";
            _hullText.color = _sim.HullHp <= 1 ? new Color(1f, 0.36f, 0.30f) : new Color(0.68f, 0.98f, 0.82f);

            float d01 = Mathf.Clamp01(_sim.Dread / 100f);
            _dreadBarFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.05f, d01), 1f);
            _dreadBarFill.color = d01 >= 0.75f
                ? new Color(0.94f, 0.16f, 0.16f)
                : (d01 >= 0.42f ? new Color(0.96f, 0.62f, 0.14f) : new Color(0.22f, 0.80f, 0.64f));
            _dreadText.text = d01 >= 0.78f ? $"海怪猎杀 {Mathf.RoundToInt(_sim.Dread)}%!" : $"深海怨气 {Mathf.RoundToInt(_sim.Dread)}%";

            int val = _sim.Hold.ComputeTotalEstimatedValue();
            _haulValText.text = $"舱内 ¥{val:N0}";
            _holdUsageText.text = $"船舱 {_sim.Hold.GetOccupiedLootCells()}/{_sim.Hold.GetTotalUsableCells()} 格";

            bool showBan = _sim.EventBannerTimer > 0f && !string.IsNullOrEmpty(_sim.LastEventBanner);
            _bannerObj.SetActive(showBan);
            if (showBan) _bannerText.text = _sim.LastEventBanner;

            if (_ftueHintObj.activeSelf)
            {
                if (_sim.Hold.Items.Count == 0 && _sim.NearbyWreckId >= 0)
                    _ftueHintText.text = "已靠近沉船！点击下方【立刻打捞】踩金色暴击区！";
                else if (_sim.Hold.Items.Count >= 1 && _sim.Dread < 42f)
                    _ftueHintText.text = "大货已入舱！可继续向北搜刮大红，或随绿标撤回灯塔卖钱！";
                else if (_sim.Dread >= 42f)
                    _ftueHintText.text = "海怪苏醒！按【声呐震怪】+【涡轮】冲回南方灯塔安全撤离！";
            }
        }

        void RefreshBottomButtons()
        {
            bool sailing = _sim.Phase == VoyagePhase.Sailing;
            _cargoToggleBtn.gameObject.SetActive(sailing);
            _sonarBtn.gameObject.SetActive(sailing);
            _turboBtn.gameObject.SetActive(sailing);
            _radarAdBtn.gameObject.SetActive(sailing && !_sim.RadarAdUsed);

            if (!sailing)
            {
                _salvagePopBtn.gameObject.SetActive(false);
                return;
            }

            _cargoToggleText.text = $"船舱 {_sim.Hold.GetOccupiedLootCells()}/{_sim.Hold.GetTotalUsableCells()}";
            _sonarBtn.interactable = _sim.SonarCooldown <= 0.01f;
            _sonarBtnText.text = _sim.SonarCooldown > 0.01f ? $"声呐 {_sim.SonarCooldown:0.0}s" : "声呐震怪";
            _turboBtn.interactable = _sim.TurboCooldown <= 0.01f;
            _turboBtnText.text = _sim.TurboTimer > 0.01f ? "疾驰中!" : (_sim.TurboCooldown > 0.01f ? $"涡轮 {_sim.TurboCooldown:0.0}s" : "涡轮疾驰");

            bool nearWreck = _sim.NearbyWreckId >= 0;
            _salvagePopBtn.gameObject.SetActive(nearWreck);
            if (nearWreck)
            {
                var w = _sim.FindWreck(_sim.NearbyWreckId);
                string lbl = w != null && w.Tier == LootRarity.Mythic
                    ? "打捞传世大红沉船！"
                    : (w != null && w.IsLockedChestWreck ? "打捞秘锁黑铁箱！" : "立刻打捞沉船！");
                _salvagePopText.text = lbl;
            }
        }

        void SyncOverlayVisibility()
        {
            _dialOverlay.SetActive(_sim.Phase == VoyagePhase.Salvaging);
            _cargoDrawer.SetActive(_sim.Phase == VoyagePhase.CargoPacking);
            _rescueModal.SetActive(_sim.Phase == VoyagePhase.SinkingRescue);
            if (_lighthouseLblObj != null) _lighthouseLblObj.SetActive(_sim.Phase == VoyagePhase.Sailing);

            if (_sim.Phase == VoyagePhase.Salvaging && _sim.Dial != null)
            {
                _touchSteerActive = false;
                _steerInput = Vector2.zero;
                _joyBaseRt.gameObject.SetActive(false);
                _dialTitleText.text = _sim.Dial.WreckTier == LootRarity.Mythic
                    ? "传世大红沉船 · 连踩金区必出重宝！"
                    : "沉船打捞 · 踩中金区暴击提速升档！";
            }
            else if (_sim.Phase == VoyagePhase.CargoPacking)
            {
                _touchSteerActive = false;
                _steerInput = Vector2.zero;
                _joyBaseRt.gameObject.SetActive(false);
                _pendingRotation = 0;
                RefreshCargoDrawer();
            }
            else if (_sim.Phase == VoyagePhase.SinkingRescue)
            {
                _touchSteerActive = false;
                _steerInput = Vector2.zero;
                _joyBaseRt.gameObject.SetActive(false);
                int atRisk = _sim.Hold.ComputeTotalEstimatedValue();
                _rescueDescText.text = $"摸金船遭克苏鲁海怪重创即将沉没！\n舱内 ¥{atRisk:N0} 战利品即将全部沉海归零！";
                _rescueBtnLabel.text = $"救生涡轮护金撤离（保住 ¥{atRisk:N0}！）";
            }
        }

        // =================== 触控操船回调 ===================
        public void OnSteerDown(PointerEventData e)
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                transform as RectTransform, e.position, e.pressEventCamera, out _touchOriginLocal);
            _touchSteerActive = true;
            _steerInput = Vector2.zero;
            _joyBaseRt.anchoredPosition = _touchOriginLocal;
            _joyKnobRt.anchoredPosition = Vector2.zero;
            _joyBaseRt.gameObject.SetActive(true);
        }

        public void OnSteerDrag(PointerEventData e)
        {
            if (!_touchSteerActive || _sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                transform as RectTransform, e.position, e.pressEventCamera, out Vector2 cur);
            Vector2 delta = cur - _touchOriginLocal;
            float maxR = 76f;
            Vector2 clamped = Vector2.ClampMagnitude(delta, maxR);
            _joyKnobRt.anchoredPosition = clamped;
            _steerInput = clamped.magnitude > 8f ? clamped / maxR : Vector2.zero;
        }

        public void OnSteerUp()
        {
            _touchSteerActive = false;
            _steerInput = Vector2.zero;
            if (_joyBaseRt != null) _joyBaseRt.gameObject.SetActive(false);
        }

        // =================== 局内主动交互与打捞 ===================
        void OnClickStartNearbySalvage()
        {
            if (_sim == null || _sim.NearbyWreckId < 0) return;
            if (_sim.TryStartSalvage(_sim.NearbyWreckId))
            {
                AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.82f);
                SyncOverlayVisibility();
            }
        }

        void OnTapSalvageDial()
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Salvaging) return;
            var hit = _sim.TapSalvageDial(out var hauled);
            if (hit == SalvageHitKind.Crit)
            {
                VfxOverlay.Instance?.TriggerHitStop(0.042f);
                TriggerShake(0.18f, 10f);
                AudioManager.Instance?.PlaySfx("sfx_winch_crit", 0.96f);
                PlatformService.VibrateMedium();
                VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(0f, 30f), 280f,
                    new Color(1f, 0.90f, 0.34f, 0.98f), 0.45f, 0.35f, 1.38f, 0f, 95f);
                UiKit.SpawnFloatingToast("暴击速捞！大红升档率 UP！", new Vector2(0f, 260f), new Color(1f, 0.92f, 0.36f), 34);
            }
            else if (hit == SalvageHitKind.Good)
            {
                AudioManager.Instance?.PlaySfx("sfx_fish_hit", 0.85f, 1.08f);
                PlatformService.VibrateLight();
                UiKit.SpawnFloatingToast("稳步起钩 +36%！", new Vector2(0f, 240f), new Color(0.56f, 1f, 0.72f), 30);
            }
            else if (hit == SalvageHitKind.Snag)
            {
                TriggerShake(0.22f, 14f);
                AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.78f, 1.15f);
                PlatformService.VibrateMedium();
                UiKit.SpawnFloatingToast("触礁惊怪！深海怨气飙升！", new Vector2(0f, 240f), new Color(1f, 0.32f, 0.26f), 30);
            }
            else
            {
                AudioManager.Instance?.PlaySfx("sfx_click", 0.7f, 0.8f);
                UiKit.SpawnFloatingToast("打空！怨气 +7%", new Vector2(0f, 230f), new Color(1f, 0.74f, 0.46f), 26);
            }

            if (hauled != null)
            {
                AudioManager.Instance?.PlayHighReward(hauled.Def.Rarity == LootRarity.Mythic ? "sfx_crit_burst" : "sfx_fish_catch", 0.95f);
                SyncOverlayVisibility();
            }
        }

        void OnClickSonarPulse()
        {
            if (_sim == null) return;
            if (_sim.TryTriggerSonarPulse(out int stunned, out int revealed))
            {
                AudioManager.Instance?.PlaySfx("sfx_sonar_ping", 0.96f);
                PlatformService.VibrateMedium();
                if (stunned > 0)
                    UiKit.SpawnFloatingToast($"声呐命中！震晕 {stunned} 只海怪！", new Vector2(0f, 200f), new Color(0.42f, 0.98f, 1f), 34);
                else if (revealed > 0)
                    UiKit.SpawnFloatingToast($"声呐探出 {revealed} 座隐藏沉船！", new Vector2(0f, 200f), new Color(0.62f, 0.98f, 1f), 30);
            }
        }

        void OnClickTurboDash()
        {
            if (_sim == null) return;
            if (_sim.TryTriggerTurboDash())
            {
                AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.85f, 1.25f);
                PlatformService.VibrateLight();
                UiKit.SpawnFloatingToast("涡轮全开！极限甩尾冲刺！", new Vector2(0f, 160f), new Color(1f, 0.88f, 0.42f), 30);
            }
        }

        void OnClickOpenCargo()
        {
            if (_sim == null) return;
            _sim.OpenCargoDrawer();
            SyncOverlayVisibility();
        }

        void OnClickCloseCargo()
        {
            if (_sim == null) return;
            if (_sim.PendingLoot != null && !_sim.PendingLoot.IsPlaced)
            {
                // 如果能自动塞进去则贴心先试一次自动塞，塞不下才提示
                if (_sim.TryAutoFitPendingLoot())
                {
                    AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.92f);
                    UiKit.SpawnFloatingToast("已自动塞入船舱！", new Vector2(0f, 160f), new Color(0.54f, 1f, 0.74f), 28);
                }
                else
                {
                    UiKit.SpawnFloatingToast("新宝物尚未入舱！请腾格拖入、开应急吊篮或点扔海里",
                        new Vector2(0f, 220f), new Color(1f, 0.72f, 0.36f), 26);
                    return;
                }
            }
            _sim.CloseCargoDrawer(true);
            SyncOverlayVisibility();
        }

        // =================== 俄罗斯方块船舱渲染与真·单指拖拽 ===================
        void RefreshCargoDrawer()
        {
            if (_sim == null) return;
            var hold = _sim.Hold;

            _cargoValHeaderText.text = $"估值 ¥{hold.ComputeTotalEstimatedValue():N0}";
            _cargoTitleText.text = $"船舱 {hold.GetOccupiedLootCells()}/{hold.GetTotalUsableCells()} 格 · 拖拽拼格 / 点件旋转";

            bool hasPending = _sim.PendingLoot != null;
            _stagingCardObj.SetActive(hasPending);
            bool canAutoFitPending = false;
            if (hasPending)
            {
                var p = _sim.PendingLoot;
                _stagingIcon.sprite = UiKit.LoadArtSprite("Sprites/" + p.Def.SpriteName);
                _stagingNameText.text = $"{p.Def.Name}";
                _stagingNameText.color = p.Def.Rarity == LootRarity.Mythic
                    ? new Color(1f, 0.42f, 0.34f)
                    : new Color(1f, 0.94f, 0.62f);
                string cleanShape = p.Def.ShapeLabel.Replace("·大红", "").Replace("·秘箱", "");
                _stagingInfoText.text = $"{GameDefs.GetRarityName(p.Def.Rarity)} · {cleanShape} · ¥{p.EstimatedValue:N0}";
                canAutoFitPending = hold.TryFindFit(p.Def, _pendingRotation, out _, out _, out _);
                _autoFitBtn.interactable = canAutoFitPending;
                _autoFitBtn.GetComponentInChildren<Text>().text = canAutoFitPending ? "一键速塞入舱" : "舱满 · 腾格或开吊篮";
                RebuildStagingPreview();
            }

            // IAA #1 应急吊篮按钮：舱满或剩余 ≤4 格且未开过吊篮时高亮凸显！
            bool showBasket = !hold.EmergencyBasketActive && (!canAutoFitPending || hold.GetFreeCellCount() <= 4);
            _basketAdBtn.gameObject.SetActive(showBasket);

            // 重建动态网格（适配 4x4 ~ 6x6 + 外挂应急吊篮行）
            for (int i = _gridBoardRt.childCount - 1; i >= 0; i--)
                Destroy(_gridBoardRt.GetChild(i).gameObject);
            _cellImages.Clear();
            _placedItemViews.Clear();

            float maxBoardW = 860f;
            float maxBoardH = hasPending ? 480f : 640f;
            _cellGap = 7f;
            float sizeW = (maxBoardW - _cellGap * (hold.Cols - 1)) / hold.Cols;
            float sizeH = (maxBoardH - _cellGap * (hold.Rows - 1)) / hold.Rows;
            _cellSize = Mathf.Clamp(Mathf.Min(sizeW, sizeH), 68f, 114f);

            float boardW = hold.Cols * _cellSize + (hold.Cols - 1) * _cellGap;
            float boardH = hold.Rows * _cellSize + (hold.Rows - 1) * _cellGap;
            _gridBoardRt.sizeDelta = new Vector2(boardW, boardH);
            _gridBoardRt.anchorMin = new Vector2(0.5f, hasPending ? 0.445f : 0.515f);
            _gridBoardRt.anchorMax = new Vector2(0.5f, hasPending ? 0.445f : 0.515f);
            _gridBoardRt.anchoredPosition = Vector2.zero;

            // 绘制每个格子底槽
            for (int y = 0; y < hold.Rows; y++)
            {
                for (int x = 0; x < hold.Cols; x++)
                {
                    bool validCell = hold.IsCellInBounds(x, y);
                    bool isEng = hold.IsEngineCell(x, y);
                    bool isBasket = hold.IsEmergencyRow(y);

                    Color col = !validCell
                        ? new Color(0f, 0f, 0f, 0f)
                        : (isEng ? new Color(0.16f, 0.24f, 0.28f, 0.96f)
                        : (isBasket ? new Color(0.32f, 0.24f, 0.08f, 0.92f)
                        : new Color(0.09f, 0.16f, 0.22f, 0.94f)));

                    var cell = UiKit.CreatePanel($"Cell_{x}_{y}", _gridBoardRt, col, true);
                    cell.raycastTarget = false;
                    var rt = cell.rectTransform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.zero;
                    rt.pivot = Vector2.zero;
                    rt.sizeDelta = new Vector2(_cellSize, _cellSize);
                    rt.anchoredPosition = CellToBoardPos(x, y);
                    _cellImages.Add(cell);
                }
            }

            // 绘制实体船载引擎模块
            int engX = hold.EngineCellCount <= 1 ? hold.BaseCols - 1 : hold.BaseCols - 2;
            var engBox = UiKit.CreatePanel("EngineBlock", _gridBoardRt, new Color(0.14f, 0.30f, 0.36f, 0.92f), true);
            engBox.raycastTarget = false;
            var engRt = engBox.rectTransform;
            engRt.anchorMin = Vector2.zero;
            engRt.anchorMax = Vector2.zero;
            engRt.pivot = Vector2.zero;
            engRt.anchoredPosition = CellToBoardPos(engX, 0);
            engRt.sizeDelta = new Vector2(hold.EngineCellCount * _cellSize + (hold.EngineCellCount - 1) * _cellGap, _cellSize);
            var engIc = UiKit.CreateImage("Ic", engBox.transform, UiKit.LoadArtSprite("Sprites/loot_engine"));
            engIc.raycastTarget = false;
            UiKit.Stretch(engIc.rectTransform, 6f, 6f, 6f, 6f);

            // 绘制所有已入舱宝物（每一个都支持直接拖拽腾挪 + 单击 90° 旋转！）
            for (int i = 0; i < hold.Items.Count; i++)
            {
                var item = hold.Items[i];
                var cells = CargoHoldGrid.GetRotatedCells(item.Def.BaseCells, item.Rotation);
                CargoHoldGrid.GetBounds(cells, out int bw, out int bh);

                var itemRoot = UiKit.CreateRect("Loot_" + item.InstanceId, _gridBoardRt);
                itemRoot.anchorMin = Vector2.zero;
                itemRoot.anchorMax = Vector2.zero;
                itemRoot.pivot = Vector2.zero;
                itemRoot.anchoredPosition = CellToBoardPos(item.GridX, item.GridY);
                itemRoot.sizeDelta = new Vector2(bw * _cellSize + (bw - 1) * _cellGap, bh * _cellSize + (bh - 1) * _cellGap);

                Color rCol = HarborHubView.GetRarityColor(item.Def.Rarity);
                // 精准描绘该不规则多联骨牌占据的每一格底色
                for (int k = 0; k < cells.Length; k++)
                {
                    var tile = UiKit.CreatePanel("T_" + k, itemRoot, new Color(rCol.r, rCol.g, rCol.b, 0.64f), true);
                    tile.raycastTarget = false;
                    var trt = tile.rectTransform;
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.zero;
                    trt.pivot = Vector2.zero;
                    trt.sizeDelta = new Vector2(_cellSize, _cellSize);
                    trt.anchoredPosition = new Vector2(cells[k].X * (_cellSize + _cellGap), cells[k].Y * (_cellSize + _cellGap));
                }

                // 居中实绘宝物图标（随旋转同步旋转）
                var ic = UiKit.CreateImage("Art", itemRoot, UiKit.LoadArtSprite("Sprites/" + item.Def.SpriteName));
                ic.raycastTarget = false;
                UiKit.Stretch(ic.rectTransform, 8f, 20f, 8f, 8f);
                ic.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -item.Rotation * 90f);

                // 右下角价值小签（字号 >= 24px 高清可读）
                string valTag = item.EstimatedValue >= 10000
                    ? $"¥{item.EstimatedValue / 1000f:0.0}k"
                    : $"¥{item.EstimatedValue:N0}";
                var valLbl = UiKit.CreateText("Val", itemRoot, valTag, 24, new Color(1f, 0.96f, 0.72f),
                    TextAnchor.LowerRight, true, true);
                UiKit.Stretch(valLbl.rectTransform, 4f, 3f, 6f, 4f);

                // 挂载透明点击/拖拽热区
                var hit = itemRoot.gameObject.AddComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0.001f);
                var handle = itemRoot.gameObject.AddComponent<LootDragHandle>();
                handle.InitPlaced(this, item);

                _placedItemViews.Add(itemRoot.gameObject);
            }
        }

        void RebuildStagingPreview()
        {
            for (int i = _stagingShapePreview.childCount - 1; i >= 0; i--)
                Destroy(_stagingShapePreview.GetChild(i).gameObject);
            if (_sim == null || _sim.PendingLoot == null) return;

            var cells = CargoHoldGrid.GetRotatedCells(_sim.PendingLoot.Def.BaseCells, _pendingRotation);
            CargoHoldGrid.GetBounds(cells, out int bw, out int bh);
            float sz = Mathf.Min(24f, 86f / Mathf.Max(bw, bh));
            float gap = 3f;
            float totW = bw * sz + (bw - 1) * gap;
            float totH = bh * sz + (bh - 1) * gap;
            Color c = HarborHubView.GetRarityColor(_sim.PendingLoot.Def.Rarity);

            for (int i = 0; i < cells.Length; i++)
            {
                var p = UiKit.CreatePanel("P_" + i, _stagingShapePreview, new Color(c.r, c.g, c.b, 0.95f), true);
                p.raycastTarget = false;
                var rt = p.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(sz, sz);
                rt.anchoredPosition = new Vector2(
                    -totW * 0.5f + sz * 0.5f + cells[i].X * (sz + gap),
                    -totH * 0.5f + sz * 0.5f + cells[i].Y * (sz + gap));
            }
        }

        Vector2 CellToBoardPos(int gx, int gy) => new Vector2(gx * (_cellSize + _cellGap), gy * (_cellSize + _cellGap));

        public void BeginLootDrag(CargoLootItem item, bool fromPending, PointerEventData e)
        {
            if (_sim == null) return;
            _dragItem = fromPending ? _sim.PendingLoot : item;
            if (_dragItem == null) return;
            _isDraggingLoot = true;
            _dragFromPending = fromPending;
            _dragRot = fromPending ? _pendingRotation : _dragItem.Rotation;

            _dragGhostIcon.sprite = UiKit.LoadArtSprite("Sprites/" + _dragItem.Def.SpriteName);
            _dragGhostIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -_dragRot * 90f);
            _dragGhostRt.gameObject.SetActive(true);
            UpdateLootDrag(e);
        }

        public void UpdateLootDrag(PointerEventData e)
        {
            if (!_isDraggingLoot || _dragItem == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _cargoDrawer.transform as RectTransform, e.position, e.pressEventCamera, out Vector2 drawerPos);
            _dragGhostRt.anchoredPosition = drawerPos + new Vector2(0f, 45f);

            // 投影到网格坐标并实时高亮绿/红落点轮廓
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _gridBoardRt, e.position, e.pressEventCamera, out Vector2 boardLocal);

            var cells = CargoHoldGrid.GetRotatedCells(_dragItem.Def.BaseCells, _dragRot);
            CargoHoldGrid.GetBounds(cells, out int bw, out int bh);

            // 以组件中心对齐手指
            float step = _cellSize + _cellGap;
            float originX = boardLocal.x - (bw * step - _cellGap) * 0.5f;
            float originY = boardLocal.y - (bh * step - _cellGap) * 0.5f;
            _hoverGx = Mathf.RoundToInt(originX / step);
            _hoverGy = Mathf.RoundToInt(originY / step);

            int ignoreId = _dragFromPending ? -1 : _dragItem.InstanceId;
            _hoverValid = _sim.Hold.CanPlace(_dragItem.Def, _dragRot, _hoverGx, _hoverGy, ignoreId);

            bool outOfGrid = boardLocal.x < -70f || boardLocal.x > _gridBoardRt.sizeDelta.x + 70f
                          || boardLocal.y < -70f || boardLocal.y > _gridBoardRt.sizeDelta.y + 70f;
            _dragJettisonHint.gameObject.SetActive(!_dragFromPending && outOfGrid);

            HighlightHoverCells(cells, _hoverGx, _hoverGy, _hoverValid);
        }

        void HighlightHoverCells(GridCell[] cells, int gx, int gy, bool valid)
        {
            var hold = _sim.Hold;
            for (int y = 0; y < hold.Rows; y++)
            {
                for (int x = 0; x < hold.Cols; x++)
                {
                    int idx = y * hold.Cols + x;
                    if (idx < 0 || idx >= _cellImages.Count) continue;
                    bool inBounds = hold.IsCellInBounds(x, y);
                    if (!inBounds) continue;
                    bool isEng = hold.IsEngineCell(x, y);
                    bool isBasket = hold.IsEmergencyRow(y);
                    _cellImages[idx].color = isEng
                        ? new Color(0.16f, 0.24f, 0.28f, 0.96f)
                        : (isBasket ? new Color(0.32f, 0.24f, 0.08f, 0.92f) : new Color(0.09f, 0.16f, 0.22f, 0.94f));
                }
            }
            Color hl = valid ? new Color(0.22f, 0.92f, 0.52f, 0.86f) : new Color(0.92f, 0.20f, 0.18f, 0.82f);
            for (int i = 0; i < cells.Length; i++)
            {
                int cx = gx + cells[i].X;
                int cy = gy + cells[i].Y;
                if (cx >= 0 && cy >= 0 && cx < hold.Cols && cy < hold.Rows && hold.IsCellInBounds(cx, cy))
                    _cellImages[cy * hold.Cols + cx].color = hl;
            }
        }

        public void EndLootDrag(PointerEventData e, bool wasQuickTap)
        {
            if (!_isDraggingLoot || _dragItem == null) return;
            _isDraggingLoot = false;
            _dragGhostRt.gameObject.SetActive(false);

            if (wasQuickTap)
            {
                if (_dragFromPending)
                {
                    _pendingRotation = (_pendingRotation + 1) % 4;
                    AudioManager.Instance?.PlaySfx("sfx_grid_rotate", 0.85f);
                }
                else
                {
                    if (_sim.Hold.TryRotateInPlace(_dragItem))
                    {
                        AudioManager.Instance?.PlaySfx("sfx_grid_rotate", 0.88f);
                        PlatformService.VibrateLight();
                    }
                    else
                    {
                        UiKit.SpawnFloatingToast("空间受限，拖到空处再旋转！", new Vector2(0f, 180f), new Color(1f, 0.78f, 0.42f), 26);
                    }
                }
                RefreshCargoDrawer();
                return;
            }

            if (_hoverValid)
            {
                bool ok = _dragFromPending
                    ? _sim.TryPlacePendingLoot(_hoverGx, _hoverGy, _dragRot)
                    : _sim.Hold.TryPlace(_dragItem, _hoverGx, _hoverGy, _dragRot);
                if (ok)
                {
                    AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.96f);
                    PlatformService.VibrateMedium();
                    if (_dragFromPending)
                    {
                        UiKit.SpawnFloatingToast($"咔哒！{_dragItem.Def.Name} 严丝合缝入舱！",
                            new Vector2(0f, 200f), new Color(0.56f, 1f, 0.76f), 30);
                    }
                }
            }
            else if (!_dragFromPending && _dragJettisonHint.gameObject.activeSelf)
            {
                // 拖出网格外 -> 扔海里腾出宝物格！
                string name = _dragItem.Def.Name;
                _sim.Hold.RemoveItem(_dragItem.InstanceId);
                AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.78f);
                UiKit.SpawnFloatingToast($"已将【{name}】扔入大海腾出船舱！",
                    new Vector2(0f, 200f), new Color(1f, 0.66f, 0.44f), 28);
            }

            _dragItem = null;
            RefreshCargoDrawer();
        }

        void OnClickAutoFitPending()
        {
            if (_sim == null || _sim.PendingLoot == null) return;
            string name = _sim.PendingLoot.Def.Name;
            if (_sim.TryAutoFitPendingLoot())
            {
                AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.96f);
                PlatformService.VibrateMedium();
                UiKit.SpawnFloatingToast($"咔哒！{name} 已入舱！", new Vector2(0f, 200f), new Color(0.56f, 1f, 0.76f), 30);
                RefreshCargoDrawer();
            }
            else
            {
                UiKit.SpawnFloatingToast("船舱放不下！拖出廉价杂货扔海里，或展开应急吊篮(+4格)！",
                    new Vector2(0f, 220f), new Color(1f, 0.72f, 0.36f), 26);
            }
        }

        // =================== 三大局内原生 IAA 钩子 ===================
        void OnClickBasketAd()
        {
            if (_sim == null || _sim.Hold.EmergencyBasketActive) return;
            _app.RequestRewardedAd("cargo_basket", "水手正在甲板加挂 4 格应急吊篮...", () =>
            {
                if (_sim.ApplyAdEmergencyBasket())
                {
                    AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.94f);
                    UiKit.SpawnFloatingToast("应急吊篮已展开（+4 宝物格）！快塞大红！",
                        new Vector2(0f, 220f), new Color(1f, 0.92f, 0.44f), 32);
                    RefreshCargoDrawer();
                }
            });
        }

        void OnClickRadarAd()
        {
            if (_sim == null || _sim.RadarAdUsed) return;
            _app.RequestRewardedAd("sonar_reveal", "高空侦察机正在穿透迷雾扫描传世大红...", () =>
            {
                if (_sim.ApplyAdRadarReveal())
                {
                    AudioManager.Instance?.PlaySfx("sfx_sonar_ping", 0.98f);
                    SyncWreckNodes();
                    UiKit.SpawnFloatingToast("全图沉船已显形 + 附近刷出传世大红沉船！",
                        new Vector2(0f, 220f), new Color(1f, 0.42f, 0.34f), 32);
                }
            });
        }

        void OnClickRescueAd()
        {
            if (_sim == null || _sim.Phase != VoyagePhase.SinkingRescue) return;
            _app.RequestRewardedAd("rescue_extract", "海上应急救生拖船全速驰援中...", () =>
            {
                if (_sim.ApplyAdRescueExtract())
                {
                    _app.OnVoyageExtracted(_sim);
                }
            });
        }

        void OnClickAbandonAtSea()
        {
            if (_sim == null) return;
            _sim.ConfirmAbandonAtSea();
            _app.OnVoyageLostAtSea(_sim);
        }

        void TriggerShake(float duration, float amp)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeAmp = Mathf.Max(_shakeAmp, amp);
        }

        static void EnsureProceduralSeaSprites()
        {
            if (_coneSprite == null)
            {
                const int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < s; y++)
                {
                    float ny = y / (float)(s - 1);
                    for (int x = 0; x < s; x++)
                    {
                        float nx = (x / (float)(s - 1)) * 2f - 1f;
                        float spread = Mathf.Lerp(0.08f, 0.98f, ny);
                        float edge = 1f - Mathf.Clamp01((Mathf.Abs(nx) - spread * 0.65f) / Mathf.Max(0.05f, spread * 0.35f));
                        float fadeY = Mathf.Pow(1f - ny, 1.35f) * Mathf.Clamp01(ny * 8f);
                        tex.SetPixel(x, y, new Color(1f, 0.96f, 0.80f, edge * fadeY));
                    }
                }
                tex.Apply();
                _coneSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.08f), 100f);
            }

            if (_fogMaskSprite == null)
            {
                const int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                float c = (s - 1) * 0.5f;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                        float a = Mathf.Pow(Mathf.Clamp01((d - 0.38f) / 0.68f), 1.55f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                _fogMaskSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            }

            if (_chartTileSprite == null)
            {
                const int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Repeat;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        bool line = x < 2 || y < 2;
                        bool wave = Mathf.Abs(Mathf.Sin((x * 0.14f) + y * 0.05f) * 8f - (y % 32) + 16f) < 1.3f && (x % 64 < 34);
                        if (line) tex.SetPixel(x, y, new Color(0.75f, 0.96f, 1f, 0.24f));
                        else if (wave) tex.SetPixel(x, y, new Color(0.55f, 0.92f, 0.98f, 0.22f));
                        else tex.SetPixel(x, y, Color.clear);
                    }
                }
                tex.Apply();
                _chartTileSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            }

            if (_thinRingSprite == null)
            {
                const int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                float c = (s - 1) * 0.5f;
                float rOut = c - 2f;
                float rIn = rOut - 5.2f;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                        float a = Mathf.Clamp01(rOut + 1.0f - d) * Mathf.Clamp01(d - rIn + 1.0f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                _thinRingSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            }

            if (_reefIsletSprite == null)
            {
                // 程序化绘出不规则冷峻玄武岩暗礁（多频岩石轮廓+斜向冷月石面+浪花白边）
                const int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                float c = (s - 1) * 0.5f;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float dx = (x - c) / c;
                        float dy = (y - c) / c;
                        float ang = Mathf.Atan2(dy, dx);
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float edge = 0.76f + 0.08f * Mathf.Sin(ang * 3f + 0.6f) + 0.07f * Mathf.Cos(ang * 4f - 1.1f) + 0.05f * Mathf.Sin(ang * 7f + 0.3f);
                        if (dist > edge + 0.04f)
                        {
                            tex.SetPixel(x, y, Color.clear);
                            continue;
                        }
                        float alpha = Mathf.Clamp01((edge + 0.03f - dist) * 26f);
                        float light = Mathf.Clamp01(0.58f - dx * 0.45f + dy * 0.48f);
                        float ridge = Mathf.Clamp01(1.12f - (dist / edge) * 0.88f);
                        float crag = 0.85f + 0.15f * Mathf.Sin(dx * 14f - dy * 11f);
                        float r = Mathf.Lerp(0.11f, 0.38f, light * ridge) * crag;
                        float g = Mathf.Lerp(0.18f, 0.48f, light * ridge) * crag;
                        float b = Mathf.Lerp(0.22f, 0.50f, light * ridge) * crag;
                        float surf = Mathf.Clamp01((dist - (edge - 0.08f)) * 13f);
                        r = Mathf.Lerp(r, 0.72f, surf * 0.65f);
                        g = Mathf.Lerp(g, 0.92f, surf * 0.65f);
                        b = Mathf.Lerp(b, 0.96f, surf * 0.65f);
                        tex.SetPixel(x, y, new Color(r, g, b, alpha));
                    }
                }
                tex.Apply();
                _reefIsletSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            }
        }
    }

    sealed class SeaSteerPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        VoyageSeaView _owner;
        public void Init(VoyageSeaView owner) => _owner = owner;
        public void OnPointerDown(PointerEventData e) => _owner?.OnSteerDown(e);
        public void OnDrag(PointerEventData e) => _owner?.OnSteerDrag(e);
        public void OnPointerUp(PointerEventData e) => _owner?.OnSteerUp();
    }

    sealed class LootDragHandle : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        VoyageSeaView _owner;
        CargoLootItem _item;
        bool _fromPending;
        Vector2 _downScreenPos;

        public void InitPending(VoyageSeaView owner)
        {
            _owner = owner;
            _fromPending = true;
        }

        public void InitPlaced(VoyageSeaView owner, CargoLootItem item)
        {
            _owner = owner;
            _item = item;
            _fromPending = false;
        }

        public void OnPointerDown(PointerEventData e)
        {
            _downScreenPos = e.position;
            _owner?.BeginLootDrag(_item, _fromPending, e);
        }

        public void OnDrag(PointerEventData e)
        {
            _owner?.UpdateLootDrag(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            bool quickTap = Vector2.Distance(_downScreenPos, e.position) < 20f;
            _owner?.EndLootDrag(e, quickTap);
        }
    }
}
