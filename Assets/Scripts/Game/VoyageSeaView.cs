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
    /// 《暗潮摸金船》v3.1 顶级玩家体验重构版局内实机视图：
    /// 1. 零死触双模操船：点任意海面/沉船/灯塔即生成金色航点虚线自动巡航抵达（到沉船自动开捞），按住拖拽瞬间无缝切虚拟舵轮手操；
    /// 2. 右上角实时声呐小雷达：扫频绿线 + 船位/灯塔/全沉船/海怪实时标点，0.5 秒看清全局空间与撤离路线；
    /// 3. 常驻单行目标指令条 + 危险撤离绿虚线 + 灯塔旋转探照光束 + 打捞牵引钢缆，彻底消灭“不知道在干什么”；
    /// 4. 《渔帆暗涌》节奏打捞盘：指针掠过金区瞬间中心大钮同步爆金闪提示（暴击！点我！）+ 脉冲缩放反馈；
    /// 5. 零重叠精准多联骨牌船舱：仅在实占格挂接热区（彻底消除 L/T 异形误触与贴图叠压）、+110px 避指拖拽、点空格直塞、点选浮条一键旋转/扔海里、满舱智能指点腾格。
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
        RectTransform _pathLayer;
        RectTransform _reefLayer;
        RectTransform _wreckLayer;
        RectTransform _wakeLayer;
        RectTransform _krakenLayer;
        RectTransform _boatPivot;
        RectTransform _boatVisual;
        RectTransform _searchlightCone;
        RectTransform _lighthouseBeamRt;
        RectTransform _sonarRingRt;
        Image _sonarRingImg;
        RectTransform _extractRingRt;
        Image _extractRingFill;
        Image _dreadVignette;

        // 航点与导引虚线池（点海面/沉船/逃生绿线）
        RectTransform _waypointMarkerRt;
        Image _waypointMarkerImg;
        readonly List<Image> _courseDots = new List<Image>();
        readonly List<Image> _escapeDots = new List<Image>();
        RectTransform _winchCableRt;
        Image _winchCableImg;

        // 自动巡航目标状态
        bool _hasNavWaypoint;
        Vector2 _navWaypointWorld;
        int _navTargetWreckId = -1;
        bool _navTargetLighthouse;

        // 实体视觉池
        RectTransform _lighthouseRt;
        RectTransform _lighthouseBeaconRt;
        GameObject _lighthouseLblObj;
        readonly Dictionary<int, WreckVisual> _wreckVisuals = new Dictionary<int, WreckVisual>();
        readonly List<KrakenVisual> _krakenVisuals = new List<KrakenVisual>();
        readonly List<WakeBubble> _wakePool = new List<WakeBubble>();
        int _wakeCursor;
        float _wakeSpawnAcc;

        // 实时圆形声呐小雷达
        GameObject _radarRoot;
        RectTransform _radarSweepRt;
        RectTransform _radarBoatDot;
        RectTransform _radarHomeDot;
        readonly Dictionary<int, Image> _radarWreckDots = new Dictionary<int, Image>();
        readonly List<Image> _radarKrakenDots = new List<Image>();
        const float RadarRadiusPx = 66f;

        // 顶部安全区 HUD + 清晰目标指令条
        RectTransform _safeTopHud;
        readonly List<Image> _hullPips = new List<Image>();
        Text _hullCountText;
        Text _dreadText;
        Image _dreadBarFill;
        Text _haulValText;
        Text _holdUsageText;
        GameObject _missionStripObj;
        Image _missionStripBg;
        Text _missionStripText;
        GameObject _bannerObj;
        Text _bannerText;

        // 摇杆与底部技能区
        RectTransform _joyBaseRt;
        RectTransform _joyKnobRt;
        bool _touchSteerActive;
        bool _dragExceededTap;
        Vector2 _touchOriginLocal;
        Vector2 _touchOriginScreen;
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
        RectTransform _dialCenterRt;
        Image _dialCritArc;
        Image _dialGood1Arc;
        Image _dialGood2Arc;
        Image _dialSnagArc;
        Image _dialProgressArc;
        Image _dialCoreDisc;
        RectTransform _dialNeedleRt;
        Text _dialTitleText;
        Text _dialPctText;
        Text _dialTapCueText;
        Text _dialSubText;
        float _dialPunchScale = 1f;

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
        GameObject _selectedBarObj;
        Text _selectedBarText;
        Text _cargoCoachText;
        Button _basketAdBtn;
        Button _autoFitBtn;
        Button _rotatePendingBtn;
        Button _discardPendingBtn;
        int _pendingRotation;
        int _selectedPlacedId = -1;

        // 船舱网格渲染与精准拖拽状态
        readonly List<Image> _cellImages = new List<Image>();
        readonly List<GameObject> _placedItemViews = new List<GameObject>();
        float _cellSize = 94f;
        float _cellGap = 7f;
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
        int _suggestGx = -1;
        int _suggestGy = -1;
        int _suggestRot = 0;
        bool _hasSuggestedFit;

        // 组件 #3：船毁护金生死抉择弹窗
        GameObject _rescueModal;
        Text _rescueDescText;
        Text _rescueBtnLabel;

        // 震屏、相机与程序化精灵缓存
        float _shakeTimer;
        float _shakeAmp;
        Vector2 _camWorldPos;
        VoyagePhase _lastSyncedPhase = VoyagePhase.Sailing;
        static Sprite _coneSprite;
        static Sprite _fogMaskSprite;
        static Sprite _chartTileSprite;
        static Sprite _thinRingSprite;
        static Sprite _reefIsletSprite;
        static Sprite _radarSweepSprite;

        sealed class WreckVisual
        {
            public RectTransform Root;
            public Image BeaconHalo;
            public Image ThinRing;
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

            // 1. 全屏海面视口（深邃雾海靛青，突出暖金探照灯与猩红大红反差）
            _seaViewport = UiKit.CreateRect("SeaViewport", transform);
            UiKit.Stretch(_seaViewport);
            var seaBg = _seaViewport.gameObject.AddComponent<Image>();
            seaBg.color = new Color(0.052f, 0.168f, 0.245f, 1f);
            seaBg.raycastTarget = false;
            _seaViewport.gameObject.AddComponent<RectMask2D>();

            _worldRoot = UiKit.CreateRect("WorldRoot", _seaViewport);
            _worldRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _worldRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _worldRoot.sizeDelta = Vector2.zero;

            // 海图经纬底纹 + 浪纹
            _chartGridLayer = UiKit.CreateRect("ChartGrid", _worldRoot);
            var chartImg = _chartGridLayer.gameObject.AddComponent<Image>();
            chartImg.sprite = _chartTileSprite;
            chartImg.type = Image.Type.Tiled;
            chartImg.pixelsPerUnitMultiplier = 1f;
            chartImg.color = new Color(0.18f, 0.48f, 0.60f, 0.24f);
            chartImg.raycastTarget = false;
            _chartGridLayer.sizeDelta = new Vector2(2400f, 2800f);
            _chartGridLayer.anchoredPosition = new Vector2(0f, 100f);

            _wakeLayer = UiKit.CreateRect("WakeLayer", _worldRoot);
            _pathLayer = UiKit.CreateRect("PathLayer", _worldRoot);
            _reefLayer = UiKit.CreateRect("ReefLayer", _worldRoot);
            _wreckLayer = UiKit.CreateRect("WreckLayer", _worldRoot);
            _krakenLayer = UiKit.CreateRect("KrakenLayer", _worldRoot);

            // 航行虚线与灯塔逃生绿线点池
            for (int i = 0; i < 10; i++)
            {
                var dot = UiKit.CreateImage("CourseDot_" + i, _pathLayer, UiKit.CircleSprite, new Color(1f, 0.88f, 0.42f, 0.82f));
                dot.raycastTarget = false;
                dot.rectTransform.sizeDelta = new Vector2(14f, 14f);
                dot.gameObject.SetActive(false);
                _courseDots.Add(dot);

                var edot = UiKit.CreateImage("EscDot_" + i, _pathLayer, UiKit.CircleSprite, new Color(0.32f, 1f, 0.64f, 0.72f));
                edot.raycastTarget = false;
                edot.rectTransform.sizeDelta = new Vector2(13f, 13f);
                edot.gameObject.SetActive(false);
                _escapeDots.Add(edot);
            }

            // 点选海面航点波纹标
            _waypointMarkerImg = UiKit.CreateImage("WaypointMarker", _pathLayer, _thinRingSprite, new Color(1f, 0.88f, 0.42f, 0.92f));
            _waypointMarkerImg.raycastTarget = false;
            _waypointMarkerRt = _waypointMarkerImg.rectTransform;
            _waypointMarkerRt.sizeDelta = new Vector2(72f, 72f);
            _waypointMarkerImg.gameObject.SetActive(false);

            // 打捞金色牵引钢缆
            _winchCableImg = UiKit.CreatePanel("WinchCable", _pathLayer, new Color(1f, 0.86f, 0.36f, 0.92f), true);
            _winchCableImg.raycastTarget = false;
            _winchCableRt = _winchCableImg.rectTransform;
            _winchCableRt.pivot = new Vector2(0.5f, 0f);
            _winchCableImg.gameObject.SetActive(false);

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

            var coneImg = UiKit.CreateImage("SearchlightCone", _boatPivot, _coneSprite, new Color(1f, 0.92f, 0.62f, 0.64f));
            coneImg.raycastTarget = false;
            coneImg.preserveAspect = false;
            _searchlightCone = coneImg.rectTransform;
            _searchlightCone.pivot = new Vector2(0.5f, 0.08f);
            _searchlightCone.sizeDelta = new Vector2(460f, 590f);
            _searchlightCone.anchoredPosition = Vector2.zero;

            var boatGlow = UiKit.CreateImage("BoatAmberAura", _boatPivot, UiKit.SoftAuraSprite, new Color(1f, 0.84f, 0.44f, 0.50f));
            boatGlow.raycastTarget = false;
            boatGlow.rectTransform.sizeDelta = new Vector2(210f, 250f);

            var boatImg = UiKit.CreateImage("BoatSprite", _boatPivot, UiKit.LoadArtSprite("Sprites/boat_trawler"));
            boatImg.raycastTarget = false;
            _boatVisual = boatImg.rectTransform;
            _boatVisual.sizeDelta = new Vector2(96f, 174f);

            // 灯塔撤离蓄力光圈
            _extractRingFill = UiKit.CreateImage("ExtractRing", _boatPivot, _thinRingSprite, new Color(0.28f, 1f, 0.62f, 0.96f));
            _extractRingFill.raycastTarget = false;
            _extractRingFill.type = Image.Type.Filled;
            _extractRingFill.fillMethod = Image.FillMethod.Radial360;
            _extractRingFill.fillOrigin = (int)Image.Origin360.Top;
            _extractRingFill.fillClockwise = true;
            _extractRingRt = _extractRingFill.rectTransform;
            _extractRingRt.sizeDelta = new Vector2(190f, 190f);
            _extractRingFill.gameObject.SetActive(false);

            // 全屏柔雾暗角 + 怨气飙红警报角
            var fog = UiKit.CreateImage("FogMask", _seaViewport, _fogMaskSprite, new Color(0.01f, 0.04f, 0.07f, 0.66f));
            fog.raycastTarget = false;
            fog.preserveAspect = false;
            UiKit.Stretch(fog.rectTransform);

            _dreadVignette = UiKit.CreateImage("DreadVignette", _seaViewport, _fogMaskSprite, new Color(0.88f, 0.08f, 0.10f, 0f));
            _dreadVignette.raycastTarget = false;
            _dreadVignette.preserveAspect = false;
            UiKit.Stretch(_dreadVignette.rectTransform);

            // 2. 全屏双模触控层（点击导航 + 拖拽摇杆；置于世界层之上、HUD按钮之下）
            var touchGo = UiKit.CreateRect("SeaTouchPad", transform);
            UiKit.Stretch(touchGo);
            var touchImg = touchGo.gameObject.AddComponent<Image>();
            touchImg.color = new Color(0f, 0f, 0f, 0f);
            var steerer = touchGo.gameObject.AddComponent<SeaSteerPad>();
            steerer.Init(this);

            // 虚拟航向罗盘摇杆
            var jb = UiKit.CreateImage("JoyBase", transform, _thinRingSprite, new Color(0.86f, 0.96f, 1f, 0.56f));
            jb.raycastTarget = false;
            _joyBaseRt = jb.rectTransform;
            _joyBaseRt.sizeDelta = new Vector2(168f, 168f);
            var jk = UiKit.CreateImage("JoyKnob", _joyBaseRt, UiKit.CircleSprite, new Color(1f, 0.88f, 0.44f, 0.90f));
            jk.raycastTarget = false;
            _joyKnobRt = jk.rectTransform;
            _joyKnobRt.sizeDelta = new Vector2(68f, 68f);
            _joyBaseRt.gameObject.SetActive(false);

            // 3. 顶部安全区 HUD + 清晰单行目标指令条
            BuildTopHud();

            // 4. 右上角实时声呐小雷达（一眼看清全海灯塔/沉船/海怪！）
            BuildMiniRadar();

            // 5. 底部操船与主动技能坞
            BuildBottomActionCluster();

            // 6. 环形指针打捞盘
            BuildSalvageDialOverlay();

            // 7. 真·零重叠俄罗斯方块船舱抽屉
            BuildCargoHoldDrawer();

            // 8. 船毁护金生死抉择弹窗
            BuildSinkingRescueModal();
        }

        void BuildTopHud()
        {
            _safeTopHud = UiKit.CreateRect("SafeTopHud", transform);
            ApplyTopSafeLayout();
            PortraitViewport.SafeAreaChanged += ApplyTopSafeLayout;

            // 左上：实体护甲格 + 深海怨气条
            var leftBox = UiKit.CreatePanel("LeftStatus", _safeTopHud, new Color(0.03f, 0.09f, 0.14f, 0.88f), true);
            leftBox.raycastTarget = false;
            leftBox.rectTransform.SetAnchors(0.03f, 0.04f, 0.53f, 0.96f);

            var hullRow = UiKit.CreateRect("HullPips", leftBox.transform);
            hullRow.SetAnchors(0.04f, 0.54f, 0.66f, 0.92f);
            _hullPips.Clear();
            for (int i = 0; i < 7; i++)
            {
                var pip = UiKit.CreatePanel("Pip_" + i, hullRow, new Color(0.32f, 0.96f, 0.68f, 1f), true);
                pip.raycastTarget = false;
                float x0 = i * 0.138f;
                pip.rectTransform.SetAnchors(x0, 0.16f, x0 + 0.115f, 0.84f);
                _hullPips.Add(pip);
            }

            _hullCountText = UiKit.CreateText("HullTxt", leftBox.transform, "耐久 3/3", 24, new Color(0.76f, 1f, 0.86f),
                TextAnchor.MiddleRight, true, true);
            _hullCountText.rectTransform.SetAnchors(0.64f, 0.52f, 0.96f, 0.94f);

            var track = UiKit.CreatePanel("DreadTrack", leftBox.transform, new Color(0.08f, 0.14f, 0.20f, 0.96f), true);
            track.raycastTarget = false;
            track.rectTransform.SetAnchors(0.04f, 0.10f, 0.96f, 0.48f);
            _dreadBarFill = UiKit.CreatePanel("Fill", track.transform, new Color(0.24f, 0.82f, 0.64f, 1f), true);
            _dreadBarFill.raycastTarget = false;
            _dreadBarFill.rectTransform.SetAnchors(0f, 0f, 0.08f, 1f);
            _dreadText = UiKit.CreateText("DreadTxt", track.transform, "海面平静 · 怨气 0%", 24, Color.white,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_dreadText.rectTransform);

            // 右上（位于胶囊安全区下方）：舱内估值 + 舱格占用
            var valBox = UiKit.CreatePanel("ValStatus", _safeTopHud, new Color(0.04f, 0.10f, 0.16f, 0.88f), true);
            valBox.raycastTarget = false;
            valBox.rectTransform.SetAnchors(0.55f, 0.04f, 0.97f, 0.96f);

            _haulValText = UiKit.CreateText("Val", valBox.transform, "舱内 ¥0", 30, new Color(1f, 0.90f, 0.42f),
                TextAnchor.MiddleCenter, true, true);
            _haulValText.rectTransform.SetAnchors(0.04f, 0.46f, 0.96f, 0.96f);

            _holdUsageText = UiKit.CreateText("Use", valBox.transform, "船舱 0/14 格", 24, new Color(0.78f, 0.95f, 1f),
                TextAnchor.MiddleCenter, false, true);
            _holdUsageText.rectTransform.SetAnchors(0.04f, 0.06f, 0.96f, 0.46f);

            // 常驻单行目标指令条（位于顶部 HUD 正下方左侧，0 遮挡小雷达！）
            _missionStripBg = UiKit.CreatePanel("MissionStrip", transform, new Color(0.05f, 0.16f, 0.24f, 0.92f), true);
            _missionStripBg.raycastTarget = false;
            _missionStripObj = _missionStripBg.gameObject;
            _missionStripText = UiKit.CreateText("Txt", _missionStripBg.transform, "点前方发光沉船（或拖动开船）立刻打捞！", 25,
                new Color(1f, 0.96f, 0.72f), TextAnchor.MiddleLeft, true, true);
            UiKit.Stretch(_missionStripText.rectTransform, 18f, 4f, 14f, 4f);

            // 动态突发事件横幅（紧贴顶栏下方居中，绝不遮挡海面海怪与船体！）
            var ban = UiKit.CreatePanel("EventBanner", transform, new Color(0.54f, 0.10f, 0.10f, 0.94f), true);
            ban.raycastTarget = false;
            ban.rectTransform.SetAnchors(0.04f, 0.805f, 0.96f, 0.855f);
            _bannerObj = ban.gameObject;
            _bannerText = UiKit.CreateText("Txt", ban.transform, "", 25, new Color(1f, 0.96f, 0.68f),
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_bannerText.rectTransform, 14f, 4f, 14f, 4f);
            _bannerObj.SetActive(false);
        }

        void BuildMiniRadar()
        {
            var root = UiKit.CreateRect("MiniRadar", transform);
            _radarRoot = root.gameObject;

            var bg = UiKit.CreateImage("RadarBg", root, UiKit.CircleSprite, new Color(0.03f, 0.11f, 0.15f, 0.90f));
            UiKit.Stretch(bg.rectTransform);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(OnClickAutoReturnHome);

            var ring = UiKit.CreateImage("RadarRing", root, _thinRingSprite, new Color(0.30f, 0.88f, 0.76f, 0.85f));
            ring.raycastTarget = false;
            UiKit.Stretch(ring.rectTransform);

            var sweep = UiKit.CreateImage("Sweep", root, _radarSweepSprite, new Color(0.26f, 0.96f, 0.76f, 0.36f));
            sweep.raycastTarget = false;
            _radarSweepRt = sweep.rectTransform;
            UiKit.Stretch(_radarSweepRt, 6f, 6f, 6f, 6f);

            var homeDot = UiKit.CreateImage("HomeDot", root, UiKit.CircleSprite, new Color(0.28f, 1f, 0.56f, 1f));
            homeDot.raycastTarget = false;
            _radarHomeDot = homeDot.rectTransform;
            _radarHomeDot.sizeDelta = new Vector2(16f, 16f);

            var boatDot = UiKit.CreateImage("BoatDot", root, UiKit.CircleSprite, Color.white);
            boatDot.raycastTarget = false;
            _radarBoatDot = boatDot.rectTransform;
            _radarBoatDot.sizeDelta = new Vector2(14f, 14f);

            var lbl = UiKit.CreateText("RadarLbl", root, "点雷达返航", 24, new Color(0.76f, 1f, 0.86f),
                TextAnchor.MiddleCenter, true, true);
            lbl.rectTransform.anchorMin = new Vector2(0f, -0.26f);
            lbl.rectTransform.anchorMax = new Vector2(1f, 0.02f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            ApplyTopSafeLayout();
        }

        void BuildBottomActionCluster()
        {
            // 左下：船舱按钮 + 大红雷达透视(IAA #3)
            _cargoToggleBtn = UiKit.CreateSkinButton("CargoBtn", transform, "UI/ui_btn_ocean", "船舱 0/14",
                Color.white, 28, OnClickOpenCargo);
            _cargoToggleBtn.GetComponent<RectTransform>().SetAnchors(0.04f, 0.045f, 0.35f, 0.122f);
            _cargoToggleText = _cargoToggleBtn.GetComponentInChildren<Text>();

            _radarAdBtn = UiKit.CreateAdButton("RadarAdBtn", transform, "大红雷达", true, 25, OnClickRadarAd);
            _radarAdBtn.GetComponent<RectTransform>().SetAnchors(0.04f, 0.135f, 0.35f, 0.205f);

            // 右下：主动反制双技【声呐震怪】+【涡轮疾驰】
            _sonarBtn = UiKit.CreateSkinButton("SonarBtn", transform, "UI/ui_btn_jade", "声呐震怪",
                Color.white, 28, OnClickSonarPulse);
            _sonarBtn.GetComponent<RectTransform>().SetAnchors(0.66f, 0.135f, 0.96f, 0.212f);
            _sonarBtnText = _sonarBtn.GetComponentInChildren<Text>();

            _turboBtn = UiKit.CreateSkinButton("TurboBtn", transform, "UI/ui_btn_amber", "涡轮疾驰",
                Color.white, 28, OnClickTurboDash);
            _turboBtn.GetComponent<RectTransform>().SetAnchors(0.66f, 0.045f, 0.96f, 0.122f);
            _turboBtnText = _turboBtn.GetComponentInChildren<Text>();

            // 正下方大号发光「立刻打捞」钮（靠近沉船时跃出）
            _salvagePopBtn = UiKit.CreateSkinButton("SalvagePopBtn", transform, "UI/ui_btn_amber", "立刻打捞沉船！",
                Color.white, 34, OnClickStartNearbySalvage);
            var srt = _salvagePopBtn.GetComponent<RectTransform>();
            srt.SetAnchors(0.22f, 0.232f, 0.78f, 0.318f);
            UiKit.AttachSheenSweep(srt);
            _salvagePopText = _salvagePopBtn.GetComponentInChildren<Text>();
            _salvagePopBtn.gameObject.SetActive(false);
        }

        void BuildSalvageDialOverlay()
        {
            var ov = UiKit.CreatePanel("SalvageDialOverlay", transform, new Color(0.02f, 0.06f, 0.10f, 0.20f), false);
            UiKit.Stretch(ov.rectTransform);
            var tapFull = ov.gameObject.AddComponent<Button>();
            tapFull.targetGraphic = ov;
            tapFull.onClick.AddListener(OnTapSalvageDial);
            _dialOverlay = ov.gameObject;

            var panel = UiKit.CreatePanel("DialCard", ov.transform, new Color(0.05f, 0.12f, 0.18f, 0.96f), true);
            panel.raycastTarget = false;
            panel.rectTransform.SetAnchors(0.08f, 0.07f, 0.92f, 0.565f);

            _dialTitleText = UiKit.CreateText("Title", panel.transform, "沉船打捞 · 指针进金区瞬间点击暴击！", 28,
                new Color(1f, 0.92f, 0.48f), TextAnchor.MiddleCenter, true, true);
            _dialTitleText.rectTransform.SetAnchors(0.04f, 0.86f, 0.96f, 0.96f);

            _dialCenterRt = UiKit.CreateRect("DialCenter", panel.transform);
            _dialCenterRt.anchorMin = new Vector2(0.5f, 0.505f);
            _dialCenterRt.anchorMax = new Vector2(0.5f, 0.505f);
            _dialCenterRt.sizeDelta = new Vector2(436f, 436f);

            var bgRing = UiKit.CreateImage("BgRing", _dialCenterRt, UiKit.RingSprite, new Color(0.14f, 0.22f, 0.28f, 0.96f));
            bgRing.raycastTarget = false;
            UiKit.Stretch(bgRing.rectTransform);

            _dialGood1Arc = CreateRadialArc("Good1", _dialCenterRt, new Color(0.20f, 0.86f, 0.54f, 0.96f));
            _dialGood2Arc = CreateRadialArc("Good2", _dialCenterRt, new Color(0.20f, 0.86f, 0.54f, 0.96f));
            _dialSnagArc = CreateRadialArc("Snag", _dialCenterRt, new Color(0.90f, 0.18f, 0.16f, 0.96f));
            _dialCritArc = CreateRadialArc("Crit", _dialCenterRt, new Color(1f, 0.86f, 0.18f, 1f));

            _dialProgressArc = CreateRadialArc("ProgressArc", _dialCenterRt, new Color(0.32f, 0.94f, 1f, 0.92f));
            _dialProgressArc.rectTransform.localScale = Vector3.one * 0.72f;

            _dialCoreDisc = UiKit.CreateImage("CoreDisc", _dialCenterRt, UiKit.CircleSprite, new Color(0.05f, 0.12f, 0.18f, 0.98f));
            _dialCoreDisc.raycastTarget = false;
            _dialCoreDisc.rectTransform.sizeDelta = new Vector2(238f, 238f);

            _dialPctText = UiKit.CreateText("Pct", _dialCenterRt, "0%", 54, Color.white, TextAnchor.MiddleCenter, true, true);
            _dialPctText.rectTransform.sizeDelta = new Vector2(220f, 88f);
            _dialPctText.rectTransform.anchoredPosition = new Vector2(0f, 22f);

            _dialTapCueText = UiKit.CreateText("TapLbl", _dialCenterRt, "点击全屏停针", 27, new Color(1f, 0.94f, 0.56f),
                TextAnchor.MiddleCenter, true, true);
            _dialTapCueText.rectTransform.sizeDelta = new Vector2(230f, 48f);
            _dialTapCueText.rectTransform.anchoredPosition = new Vector2(0f, -44f);

            _dialNeedleRt = UiKit.CreateRect("NeedlePivot", _dialCenterRt);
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

            _dialSubText = UiKit.CreateText("Sub", panel.transform, "绿区 +36%  ·  金区暴击 +56% 提档大红  ·  避开红礁", 24,
                new Color(0.82f, 0.95f, 1f), TextAnchor.MiddleCenter, false, true);
            _dialSubText.rectTransform.SetAnchors(0.04f, 0.105f, 0.96f, 0.18f);

            var cancelBtn = UiKit.CreateSkinButton("CancelSalvage", panel.transform, "UI/ui_btn_coral", "放弃打捞（躲怪）",
                Color.white, 26, () =>
                {
                    _sim?.CancelSalvage();
                    SyncOverlayVisibility();
                });
            cancelBtn.GetComponent<RectTransform>().SetAnchors(0.28f, 0.02f, 0.72f, 0.098f);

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
            var drawer = UiKit.CreatePanel("CargoHoldDrawer", transform, new Color(0.05f, 0.10f, 0.15f, 0.97f), true);
            drawer.rectTransform.SetAnchors(0.02f, 0.038f, 0.98f, 0.675f);
            _cargoDrawer = drawer.gameObject;

            _cargoTitleText = UiKit.CreateText("Title", drawer.transform, "摸金船舱 · 拖拽拼格 / 点空格直塞", 27,
                new Color(1f, 0.90f, 0.50f), TextAnchor.MiddleLeft, true, true);
            _cargoTitleText.rectTransform.SetAnchors(0.03f, 0.935f, 0.66f, 0.988f);

            _cargoValHeaderText = UiKit.CreateText("Val", drawer.transform, "估值 ¥0", 29,
                new Color(0.54f, 1f, 0.72f), TextAnchor.MiddleRight, true, true);
            _cargoValHeaderText.rectTransform.SetAnchors(0.66f, 0.935f, 0.97f, 0.988f);

            // 待入舱新宝物浮台
            var stg = UiKit.CreatePanel("StagingCard", drawer.transform, new Color(0.15f, 0.12f, 0.08f, 0.98f), true);
            stg.rectTransform.SetAnchors(0.03f, 0.785f, 0.97f, 0.928f);
            _stagingCardObj = stg.gameObject;

            var stgDrag = stg.gameObject.AddComponent<LootDragHandle>();
            stgDrag.InitPending(this);

            _stagingIcon = UiKit.CreateImage("Icon", stg.transform, null);
            _stagingIcon.raycastTarget = false;
            _stagingIcon.rectTransform.SetAnchors(0.02f, 0.08f, 0.16f, 0.92f);

            _stagingNameText = UiKit.CreateText("Name", stg.transform, "", 27, new Color(1f, 0.94f, 0.62f),
                TextAnchor.MiddleLeft, true, true);
            _stagingNameText.rectTransform.SetAnchors(0.17f, 0.50f, 0.54f, 0.94f);

            _stagingInfoText = UiKit.CreateText("Info", stg.transform, "", 24, new Color(0.86f, 0.96f, 1f),
                TextAnchor.MiddleLeft, false, true);
            _stagingInfoText.rectTransform.SetAnchors(0.17f, 0.08f, 0.54f, 0.50f);

            _stagingShapePreview = UiKit.CreateRect("ShapeMini", stg.transform);
            _stagingShapePreview.SetAnchors(0.54f, 0.12f, 0.66f, 0.88f);

            _rotatePendingBtn = UiKit.CreateSkinButton("RotBtn", stg.transform, "UI/ui_btn_ocean", "旋转",
                Color.white, 24, () =>
                {
                    _pendingRotation = (_pendingRotation + 1) % 4;
                    AudioManager.Instance?.PlaySfx("sfx_grid_rotate", 0.88f);
                    RefreshCargoDrawer();
                });
            _rotatePendingBtn.GetComponent<RectTransform>().SetAnchors(0.67f, 0.52f, 0.82f, 0.92f);

            _discardPendingBtn = UiKit.CreateSkinButton("DiscBtn", stg.transform, "UI/ui_btn_coral", "扔海里",
                Color.white, 24, () =>
                {
                    _sim?.DiscardPendingLoot();
                    AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.72f);
                    RefreshCargoDrawer();
                });
            _discardPendingBtn.GetComponent<RectTransform>().SetAnchors(0.83f, 0.52f, 0.98f, 0.92f);

            _autoFitBtn = UiKit.CreateSkinButton("AutoFitBtn", stg.transform, "UI/ui_btn_jade", "一键装入船舱",
                Color.white, 25, OnClickAutoFitPending);
            _autoFitBtn.GetComponent<RectTransform>().SetAnchors(0.67f, 0.08f, 0.98f, 0.48f);

            // 已选中舱内宝物的清晰操控条（点击舱内任意件立刻弹出：旋转 / 扔海里腾格！）
            var selBar = UiKit.CreatePanel("SelectedBar", drawer.transform, new Color(0.10f, 0.22f, 0.30f, 0.96f), true);
            selBar.rectTransform.SetAnchors(0.03f, 0.708f, 0.97f, 0.775f);
            _selectedBarObj = selBar.gameObject;

            _selectedBarText = UiKit.CreateText("Txt", selBar.transform, "", 24, new Color(1f, 0.96f, 0.72f),
                TextAnchor.MiddleLeft, true, true);
            _selectedBarText.rectTransform.SetAnchors(0.03f, 0.06f, 0.56f, 0.94f);

            var selRotBtn = UiKit.CreateSkinButton("SelRot", selBar.transform, "UI/ui_btn_ocean", "旋转 90°",
                Color.white, 24, OnClickRotateSelected);
            selRotBtn.GetComponent<RectTransform>().SetAnchors(0.57f, 0.10f, 0.77f, 0.90f);

            var selDropBtn = UiKit.CreateSkinButton("SelDrop", selBar.transform, "UI/ui_btn_coral", "扔海里腾格",
                Color.white, 24, OnClickJettisonSelected);
            selDropBtn.GetComponent<RectTransform>().SetAnchors(0.78f, 0.10f, 0.98f, 0.90f);
            _selectedBarObj.SetActive(false);

            // 舱内实时指点条（仅当未选中具体件时显示清晰下一步建议）
            _cargoCoachText = UiKit.CreateText("CoachTxt", drawer.transform, "", 24, new Color(0.76f, 0.96f, 1f),
                TextAnchor.MiddleCenter, true, true);
            _cargoCoachText.rectTransform.SetAnchors(0.04f, 0.708f, 0.96f, 0.775f);

            // 中央俄罗斯方块船舱格盘容器
            _gridBoardRt = UiKit.CreateRect("GridBoard", drawer.transform);
            _gridBoardRt.anchorMin = new Vector2(0.5f, 0.405f);
            _gridBoardRt.anchorMax = new Vector2(0.5f, 0.405f);
            _gridBoardRt.sizeDelta = new Vector2(620f, 500f);

            // 底部控制行：应急吊篮 +4 格 (IAA #1) + 确认收舱继续出海
            _basketAdBtn = UiKit.CreateAdButton("BasketAdBtn", drawer.transform, "应急吊篮(+4格)", true, 26, OnClickBasketAd);
            _basketAdBtn.GetComponent<RectTransform>().SetAnchors(0.03f, 0.018f, 0.49f, 0.102f);

            var doneBtn = UiKit.CreateSkinButton("DoneCargoBtn", drawer.transform, "UI/ui_btn_jade", "收舱 · 继续航行",
                Color.white, 28, OnClickCloseCargo);
            doneBtn.GetComponent<RectTransform>().SetAnchors(0.51f, 0.018f, 0.97f, 0.102f);

            // 悬浮拖拽幽灵件（+110px 位于手指上方，绝不遮挡目标格子！）
            _dragGhostRt = UiKit.CreateRect("DragGhost", drawer.transform);
            _dragGhostRt.sizeDelta = new Vector2(180f, 180f);
            var ghostBg = _dragGhostRt.gameObject.AddComponent<Image>();
            ghostBg.color = new Color(1f, 0.88f, 0.40f, 0.24f);
            ghostBg.raycastTarget = false;
            _dragGhostIcon = UiKit.CreateImage("GhostIc", _dragGhostRt, null);
            _dragGhostIcon.raycastTarget = false;
            UiKit.Stretch(_dragGhostIcon.rectTransform, 6f, 6f, 6f, 6f);
            _dragJettisonHint = UiKit.CreateText("Jettison", _dragGhostRt, "松手扔入大海腾格", 25,
                new Color(1f, 0.36f, 0.28f), TextAnchor.MiddleCenter, true, true);
            _dragJettisonHint.rectTransform.anchoredPosition = new Vector2(0f, -104f);
            _dragJettisonHint.rectTransform.sizeDelta = new Vector2(260f, 44f);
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
            float hudBottom = 1f - topFrac - 0.070f;
            _safeTopHud.SetAnchors(0f, hudBottom, 1f, 1f - topFrac);

            if (_missionStripBg != null)
                _missionStripBg.rectTransform.SetAnchors(0.03f, hudBottom - 0.050f, 0.77f, hudBottom - 0.008f);
            if (_bannerObj != null)
                _bannerObj.GetComponent<RectTransform>().SetAnchors(0.04f, hudBottom - 0.052f, 0.96f, hudBottom - 0.006f);

            if (_radarRoot != null)
            {
                var rrt = _radarRoot.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0.885f, hudBottom - 0.058f);
                rrt.anchorMax = new Vector2(0.885f, hudBottom - 0.058f);
                rrt.sizeDelta = new Vector2(154f, 154f);
                rrt.anchoredPosition = Vector2.zero;
            }
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
            if (!visible)
            {
                _touchSteerActive = false;
                _steerInput = Vector2.zero;
                ClearAutoNav();
                if (_joyBaseRt != null) _joyBaseRt.gameObject.SetActive(false);
            }
        }

        void ClearAutoNav()
        {
            _hasNavWaypoint = false;
            _navTargetWreckId = -1;
            _navTargetLighthouse = false;
            if (_waypointMarkerImg != null) _waypointMarkerImg.gameObject.SetActive(false);
        }

        public void BeginVoyage(PlayerProgress progress)
        {
            _sim = new VoyageSim(progress);
            _camWorldPos = new Vector2(_sim.BoatX, _sim.BoatY + 95f);
            _touchSteerActive = false;
            _steerInput = Vector2.zero;
            ClearAutoNav();
            _pendingRotation = 0;
            _selectedPlacedId = -1;
            _isDraggingLoot = false;
            if (_dragGhostRt != null) _dragGhostRt.gameObject.SetActive(false);
            if (_joyBaseRt != null) _joyBaseRt.gameObject.SetActive(false);

            RebuildWorldEntities();
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
            RefreshTopHud();
            _radarAdBtn.gameObject.SetActive(true);
        }

        void RebuildWorldEntities()
        {
            for (int i = _reefLayer.childCount - 1; i >= 0; i--) Destroy(_reefLayer.GetChild(i).gameObject);
            for (int i = _wreckLayer.childCount - 1; i >= 0; i--) Destroy(_wreckLayer.GetChild(i).gameObject);
            for (int i = _krakenLayer.childCount - 1; i >= 0; i--) Destroy(_krakenLayer.GetChild(i).gameObject);
            foreach (var kv in _radarWreckDots) if (kv.Value != null) Destroy(kv.Value.gameObject);
            foreach (var kd in _radarKrakenDots) if (kd != null) Destroy(kd.gameObject);
            _wreckVisuals.Clear();
            _krakenVisuals.Clear();
            _radarWreckDots.Clear();
            _radarKrakenDots.Clear();

            // 灯塔安全区（柔绿光晕 + 旋转探照灯束 + 点击灯塔一键自动返航！）
            var safeAura = UiKit.CreateImage("LighthouseSafeAura", _reefLayer, UiKit.SoftAuraSprite, new Color(0.24f, 0.96f, 0.64f, 0.30f));
            safeAura.raycastTarget = false;
            safeAura.rectTransform.sizeDelta = new Vector2(VoyageSim.LighthouseSafeRadius * 2.2f, VoyageSim.LighthouseSafeRadius * 2.2f);
            safeAura.rectTransform.anchoredPosition = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY);

            var lhBeam = UiKit.CreateImage("LighthouseSweep", _reefLayer, _coneSprite, new Color(0.82f, 1f, 0.78f, 0.28f));
            lhBeam.raycastTarget = false;
            lhBeam.preserveAspect = false;
            _lighthouseBeamRt = lhBeam.rectTransform;
            _lighthouseBeamRt.pivot = new Vector2(0.5f, 0.06f);
            _lighthouseBeamRt.sizeDelta = new Vector2(360f, 520f);
            _lighthouseBeamRt.anchoredPosition = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY + 46f);

            var safeZone = UiKit.CreateImage("LighthouseSafeRing", _reefLayer, _thinRingSprite, new Color(0.42f, 1f, 0.72f, 0.84f));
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

            // 暗礁岛屿
            for (int i = 0; i < _sim.Reefs.Count; i++)
            {
                var rf = _sim.Reefs[i];
                var foam = UiKit.CreateImage("ReefFoam_" + i, _reefLayer, _thinRingSprite, new Color(0.56f, 0.88f, 0.96f, 0.30f));
                foam.raycastTarget = false;
                foam.rectTransform.sizeDelta = new Vector2(rf.Radius * 2.45f, rf.Radius * 2.45f);
                foam.rectTransform.anchoredPosition = new Vector2(rf.X, rf.Y);

                var rock = UiKit.CreateImage("Reef_" + i, _reefLayer, _reefIsletSprite, Color.white);
                rock.raycastTarget = false;
                rock.rectTransform.sizeDelta = new Vector2(rf.Radius * 2.2f, rf.Radius * 2.2f);
                rock.rectTransform.anchoredPosition = new Vector2(rf.X, rf.Y);
                rock.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (i * 73) % 360);
            }

            SyncWreckNodes();

            // 克苏鲁海怪 + 小雷达猩红点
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

                var rdot = UiKit.CreateImage("RKraken_" + i, _radarRoot.transform, UiKit.CircleSprite, new Color(1f, 0.18f, 0.18f, 1f));
                rdot.raycastTarget = false;
                rdot.rectTransform.sizeDelta = new Vector2(14f, 14f);
                rdot.gameObject.SetActive(false);
                _radarKrakenDots.Add(rdot);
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
                    root.sizeDelta = new Vector2(188f, 188f);
                    root.anchoredPosition = new Vector2(w.X, w.Y);

                    Color haloCol = GetWreckBeaconColor(w);
                    var halo = UiKit.CreateImage("Halo", root, UiKit.SoftAuraSprite, new Color(haloCol.r, haloCol.g, haloCol.b, 0.64f));
                    halo.raycastTarget = false;
                    halo.rectTransform.sizeDelta = new Vector2(236f, 236f);

                    var ring = UiKit.CreateImage("Ring", root, _thinRingSprite, new Color(haloCol.r, haloCol.g, haloCol.b, 0.92f));
                    ring.raycastTarget = false;
                    ring.rectTransform.sizeDelta = new Vector2(178f, 178f);

                    var sp = UiKit.CreateImage("Ship", root, UiKit.LoadArtSprite("Sprites/sea_shipwreck"));
                    sp.raycastTarget = false;
                    sp.rectTransform.sizeDelta = new Vector2(154f, 146f);

                    string tagStr = w.IsLockedChestWreck ? "点我打捞·秘箱" :
                        (w.Tier == LootRarity.Mythic ? "传世大红沉船!" :
                        (w.Tier == LootRarity.Epic ? "珍奇沉船" : "古物沉船"));
                    var tag = UiKit.CreateText("Tag", root, tagStr, 25,
                        w.Tier == LootRarity.Mythic ? new Color(1f, 0.90f, 0.36f) : Color.white,
                        TextAnchor.MiddleCenter, true, true);
                    tag.rectTransform.anchoredPosition = new Vector2(0f, 94f);
                    tag.rectTransform.sizeDelta = new Vector2(226f, 42f);

                    vis = new WreckVisual { Root = root, BeaconHalo = halo, ThinRing = ring, ShipSprite = sp, TagText = tag };
                    _wreckVisuals[w.Id] = vis;

                    // 同步创建小雷达标点
                    var rdot = UiKit.CreateImage("RWreck_" + w.Id, _radarRoot.transform, UiKit.CircleSprite, haloCol);
                    rdot.raycastTarget = false;
                    rdot.rectTransform.sizeDelta = new Vector2(w.Tier == LootRarity.Mythic ? 13f : 10f, w.Tier == LootRarity.Mythic ? 13f : 10f);
                    _radarWreckDots[w.Id] = rdot;
                }

                bool visOn = w.Revealed && !w.Salvaged;
                vis.Root.gameObject.SetActive(visOn);
                if (visOn)
                {
                    bool targeted = _navTargetWreckId == w.Id;
                    float pulse = (targeted ? 1.06f : 0.90f) + 0.16f * Mathf.Sin(Time.unscaledTime * 4.2f + w.PulseSeed);
                    vis.BeaconHalo.rectTransform.localScale = Vector3.one * pulse;
                    vis.ThinRing.rectTransform.localScale = Vector3.one * (targeted ? 1.08f : 1.0f);
                    Vector2 rel = new Vector2(w.X, w.Y) - _camWorldPos;
                    bool tagSafe = Mathf.Abs(rel.x) < 330f && rel.y > -640f && rel.y < 540f && _sim.Phase == VoyagePhase.Sailing;
                    vis.TagText.gameObject.SetActive(tagSafe);
                }

                if (_radarWreckDots.TryGetValue(w.Id, out var rd) && rd != null)
                {
                    rd.gameObject.SetActive(!w.Salvaged);
                    if (!w.Salvaged)
                    {
                        rd.rectTransform.anchoredPosition = WorldToRadarPos(w.X, w.Y);
                        Color c = GetWreckBeaconColor(w);
                        c.a = w.Revealed ? 1f : (0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 3.5f + w.PulseSeed));
                        rd.color = c;
                    }
                }
            }
        }

        Color GetWreckBeaconColor(WreckNode w)
        {
            if (w.IsLockedChestWreck) return new Color(0.86f, 0.36f, 0.98f, 0.90f);
            return w.Tier switch
            {
                LootRarity.Mythic => new Color(1f, 0.24f, 0.18f, 0.96f),
                LootRarity.Epic => new Color(0.76f, 0.38f, 1f, 0.88f),
                LootRarity.Rare => new Color(0.28f, 0.82f, 1f, 0.85f),
                _ => new Color(0.32f, 0.94f, 0.58f, 0.82f),
            };
        }

        void Update()
        {
            if (_sim == null || !gameObject.activeInHierarchy) return;
            if (VfxOverlay.Instance != null && VfxOverlay.Instance.IsInHitStop) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            // 1. 合成输入：拖拽手操 > 键盘 > 点击海面/沉船自动导航（零死触！）
            Vector2 move = Vector2.zero;
            if (_touchSteerActive && _dragExceededTap)
            {
                move = _steerInput;
            }
            else
            {
                float kx = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float ky = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                if (kx != 0f || ky != 0f)
                {
                    ClearAutoNav();
                    move = new Vector2(kx, ky).normalized;
                }
                else if (_sim.Phase == VoyagePhase.Sailing)
                {
                    move = StepAutoNavigation();
                }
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
            UpdateMiniRadar();
            UpdateDialVisuals(dt);
            RefreshTopHud();
            RefreshBottomButtons();
        }

        Vector2 StepAutoNavigation()
        {
            if (_navTargetWreckId >= 0)
            {
                var w = _sim.FindWreck(_navTargetWreckId);
                if (w == null || w.Salvaged)
                {
                    ClearAutoNav();
                    return Vector2.zero;
                }
                _navWaypointWorld = new Vector2(w.X, w.Y);
                float d = VoyageSim.Dist(_sim.BoatX, _sim.BoatY, w.X, w.Y);
                if (d <= VoyageSim.WreckInteractRadius - 12f)
                {
                    int targetId = _navTargetWreckId;
                    ClearAutoNav();
                    if (_sim.TryStartSalvage(targetId))
                    {
                        AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.84f);
                        _lastSyncedPhase = _sim.Phase;
                        SyncOverlayVisibility();
                    }
                    return Vector2.zero;
                }
                return new Vector2(w.X - _sim.BoatX, w.Y - _sim.BoatY).normalized;
            }

            if (_navTargetLighthouse)
            {
                _navWaypointWorld = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY);
                float d = VoyageSim.Dist(_sim.BoatX, _sim.BoatY, VoyageSim.LighthouseX, VoyageSim.LighthouseY);
                if (d <= VoyageSim.LighthouseSafeRadius * 0.55f)
                {
                    ClearAutoNav();
                    return Vector2.zero;
                }
                return new Vector2(VoyageSim.LighthouseX - _sim.BoatX, VoyageSim.LighthouseY - _sim.BoatY).normalized;
            }

            if (_hasNavWaypoint)
            {
                float d = VoyageSim.Dist(_sim.BoatX, _sim.BoatY, _navWaypointWorld.x, _navWaypointWorld.y);
                if (d <= 26f)
                {
                    ClearAutoNav();
                    return Vector2.zero;
                }
                return new Vector2(_navWaypointWorld.x - _sim.BoatX, _navWaypointWorld.y - _sim.BoatY).normalized;
            }

            return Vector2.zero;
        }

        void UpdateWorldVisuals(float dt)
        {
            float camOffsetY = (_sim.Phase == VoyagePhase.CargoPacking || _sim.Phase == VoyagePhase.Salvaging) ? -255f : 55f;
            Vector2 targetCam = new Vector2(_sim.BoatX, _sim.BoatY + camOffsetY);
            _camWorldPos = Vector2.Lerp(_camWorldPos, targetCam, Mathf.Min(1f, dt * 6.5f));

            Vector2 shakeOff = Vector2.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                shakeOff = UnityEngine.Random.insideUnitCircle * (_shakeAmp * (_shakeTimer / 0.35f));
            }
            _worldRoot.anchoredPosition = -_camWorldPos + shakeOff;

            _boatPivot.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY);
            _boatPivot.localRotation = Quaternion.Euler(0f, 0f, _sim.BoatHeadingDeg - 90f);

            // 灯塔旋转灯束
            if (_lighthouseBeamRt != null)
                _lighthouseBeamRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 0.85f) * 58f);

            // 导引虚线：1) 玩家点选航点/沉船金色虚线；2) 无货首航指向首座近岸沉船；3) 怨气高/货满亮出撤离灯塔绿虚线！
            UpdateCourseAndEscapeDots();

            // 打捞期间绘制船头→沉船金色牵引钢缆
            if (_sim.Phase == VoyagePhase.Salvaging && _sim.Dial != null)
            {
                var w = _sim.FindWreck(_sim.Dial.WreckId);
                if (w != null)
                {
                    Vector2 from = new Vector2(_sim.BoatX, _sim.BoatY);
                    Vector2 to = new Vector2(w.X, w.Y);
                    Vector2 diff = to - from;
                    _winchCableImg.gameObject.SetActive(true);
                    _winchCableRt.anchoredPosition = from;
                    _winchCableRt.sizeDelta = new Vector2(7f, Mathf.Max(20f, diff.magnitude));
                    float ang = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg - 90f;
                    _winchCableRt.localRotation = Quaternion.Euler(0f, 0f, ang);
                }
            }
            else if (_winchCableImg.gameObject.activeSelf)
            {
                _winchCableImg.gameObject.SetActive(false);
            }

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

            SyncWreckNodes();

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

            float dread01 = Mathf.Clamp01(_sim.Dread / 100f);
            AudioManager.Instance?.SetAbyssAmbience(dread01);
            AudioManager.Instance?.SetBgmUrgency(dread01 >= 0.72f);
            float vigAlpha = dread01 > 0.45f
                ? ((dread01 - 0.45f) / 0.55f) * (0.28f + 0.16f * Mathf.Sin(Time.unscaledTime * 5.2f))
                : 0f;
            _dreadVignette.color = new Color(0.86f, 0.08f, 0.08f, vigAlpha);
        }

        void UpdateCourseAndEscapeDots()
        {
            bool sailing = _sim.Phase == VoyagePhase.Sailing;
            Vector2 boat = new Vector2(_sim.BoatX, _sim.BoatY);

            // 金色导航虚线（主动点选目标 OR 开局无货时自动指引最近未捞沉船！）
            bool showCourse = false;
            Vector2 courseTarget = Vector2.zero;
            if (sailing)
            {
                if (_hasNavWaypoint || _navTargetWreckId >= 0 || _navTargetLighthouse)
                {
                    showCourse = true;
                    courseTarget = _navWaypointWorld;
                }
                else if (_sim.Hold.Items.Count == 0 && _sim.Wrecks.Count > 0 && !_sim.Wrecks[0].Salvaged)
                {
                    showCourse = true;
                    courseTarget = new Vector2(_sim.Wrecks[0].X, _sim.Wrecks[0].Y);
                }
            }

            _waypointMarkerImg.gameObject.SetActive(sailing && (_hasNavWaypoint || _navTargetWreckId >= 0 || _navTargetLighthouse));
            if (_waypointMarkerImg.gameObject.activeSelf)
            {
                _waypointMarkerRt.anchoredPosition = _navWaypointWorld;
                float s = 0.85f + 0.25f * Mathf.Sin(Time.unscaledTime * 6.5f);
                _waypointMarkerRt.localScale = Vector3.one * s;
            }

            float distCourse = showCourse ? Vector2.Distance(boat, courseTarget) : 0f;
            float scroll = (Time.unscaledTime * 1.4f) % 1f;
            // 仅在距离 > 240 时绘制航线点并停在目标沉船外圈 125px 前，永不穿过沉船顶部的文字标签！
            Vector2 cDir = distCourse > 1f ? (courseTarget - boat) / distCourse : Vector2.up;
            float usableLen = Mathf.Max(0f, distCourse - 135f);
            for (int i = 0; i < _courseDots.Count; i++)
            {
                bool on = showCourse && usableLen > 90f;
                _courseDots[i].gameObject.SetActive(on);
                if (!on) continue;
                float u = (i + scroll) / _courseDots.Count;
                float dAlong = Mathf.Lerp(62f, usableLen, u);
                _courseDots[i].rectTransform.anchoredPosition = boat + cDir * dAlong;
                _courseDots[i].color = _navTargetLighthouse
                    ? new Color(0.32f, 1f, 0.64f, 0.85f)
                    : new Color(1f, 0.88f, 0.42f, 0.78f);
            }

            // 紧急绿灯塔逃生虚线（带货且怨气 >= 42% 或 舱快满）
            Vector2 home = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY);
            float distHome = Vector2.Distance(boat, home);
            bool showEscape = sailing && _sim.Hold.Items.Count > 0 && !_navTargetLighthouse && distHome > VoyageSim.LighthouseSafeRadius + 40f
                           && (_sim.Dread >= 42f || _sim.Hold.GetFreeCellCount() <= 4);
            for (int i = 0; i < _escapeDots.Count; i++)
            {
                _escapeDots[i].gameObject.SetActive(showEscape);
                if (!showEscape) continue;
                float u = (i + scroll) / _escapeDots.Count;
                Vector2 dir = (home - boat).normalized;
                float len = Mathf.Min(distHome - 80f, 440f);
                _escapeDots[i].rectTransform.anchoredPosition = boat + dir * Mathf.Lerp(65f, len, u);
            }
        }

        void UpdateMiniRadar()
        {
            if (_radarRoot == null) return;
            bool showRadar = _sim.Phase == VoyagePhase.Sailing;
            _radarRoot.SetActive(showRadar);
            if (!showRadar) return;

            _radarSweepRt.localRotation = Quaternion.Euler(0f, 0f, -(Time.unscaledTime * 115f) % 360f);
            _radarBoatDot.anchoredPosition = WorldToRadarPos(_sim.BoatX, _sim.BoatY);
            _radarHomeDot.anchoredPosition = WorldToRadarPos(VoyageSim.LighthouseX, VoyageSim.LighthouseY);

            for (int i = 0; i < _sim.Krakens.Count && i < _radarKrakenDots.Count; i++)
            {
                var k = _sim.Krakens[i];
                var rd = _radarKrakenDots[i];
                rd.gameObject.SetActive(k.Active);
                if (k.Active)
                {
                    rd.rectTransform.anchoredPosition = WorldToRadarPos(k.X, k.Y);
                    float p = 0.85f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f);
                    rd.rectTransform.localScale = Vector3.one * p;
                }
            }
        }

        Vector2 WorldToRadarPos(float wx, float wy)
        {
            float nx = Mathf.Clamp(wx / VoyageSim.SeaHalfW, -1f, 1f);
            float midY = (VoyageSim.SeaMinY + VoyageSim.SeaMaxY) * 0.5f;
            float halfY = (VoyageSim.SeaMaxY - VoyageSim.SeaMinY) * 0.5f;
            float ny = Mathf.Clamp((wy - midY) / halfY, -1f, 1f);
            Vector2 v = new Vector2(nx, ny);
            if (v.magnitude > 0.92f) v = v.normalized * 0.92f;
            return v * RadarRadiusPx;
        }

        void UpdateDialVisuals(float dt)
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

            // 指针进入金区/绿区瞬间，中心圆盘与文字实时高亮提示最佳打击时机！
            bool inCrit = VoyageSim.AngleDiffDeg(d.NeedleDeg, d.CritZoneDeg) <= critHalf;
            bool inGood = !inCrit && (VoyageSim.AngleDiffDeg(d.NeedleDeg, d.GoodZone1Deg) <= goodHalf
                                   || VoyageSim.AngleDiffDeg(d.NeedleDeg, d.GoodZone2Deg) <= goodHalf);
            bool inSnag = !inCrit && !inGood && d.HasSnagZone && VoyageSim.AngleDiffDeg(d.NeedleDeg, d.SnagZoneDeg) <= 22f;

            if (inCrit)
            {
                _dialCoreDisc.color = new Color(0.56f, 0.42f, 0.06f, 0.98f);
                _dialTapCueText.text = "暴击金区！点！";
                _dialTapCueText.color = new Color(1f, 0.96f, 0.42f);
            }
            else if (inGood)
            {
                _dialCoreDisc.color = new Color(0.06f, 0.30f, 0.20f, 0.98f);
                _dialTapCueText.text = "好时机！点我！";
                _dialTapCueText.color = new Color(0.68f, 1f, 0.80f);
            }
            else if (inSnag)
            {
                _dialCoreDisc.color = new Color(0.36f, 0.06f, 0.06f, 0.98f);
                _dialTapCueText.text = "避开红礁！";
                _dialTapCueText.color = new Color(1f, 0.56f, 0.52f);
            }
            else
            {
                _dialCoreDisc.color = new Color(0.05f, 0.12f, 0.18f, 0.98f);
                _dialTapCueText.text = "等待进区点击";
                _dialTapCueText.color = new Color(0.76f, 0.86f, 0.92f);
            }

            if (_dialPunchScale > 1.001f)
            {
                _dialPunchScale = Mathf.Lerp(_dialPunchScale, 1f, dt * 14f);
                _dialCenterRt.localScale = Vector3.one * _dialPunchScale;
            }
        }

        void SetArc(Image arc, float centerDeg, float halfDeg)
        {
            arc.fillAmount = Mathf.Clamp01((halfDeg * 2f) / 360f);
            arc.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(centerDeg - halfDeg));
        }

        void RefreshTopHud()
        {
            for (int i = 0; i < _hullPips.Count; i++)
            {
                bool exists = i < _sim.MaxHullHp;
                _hullPips[i].gameObject.SetActive(exists);
                if (!exists) continue;
                bool alive = i < _sim.HullHp;
                _hullPips[i].color = alive
                    ? (_sim.HullHp <= 1 ? new Color(1f, 0.32f, 0.26f, 1f) : new Color(0.32f, 0.96f, 0.68f, 1f))
                    : new Color(0.18f, 0.24f, 0.28f, 0.65f);
            }
            _hullCountText.text = $"耐久 {_sim.HullHp}/{_sim.MaxHullHp}";
            _hullCountText.color = _sim.HullHp <= 1 ? new Color(1f, 0.38f, 0.30f) : new Color(0.76f, 1f, 0.86f);

            float d01 = Mathf.Clamp01(_sim.Dread / 100f);
            _dreadBarFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.05f, d01), 1f);
            _dreadBarFill.color = d01 >= 0.75f
                ? new Color(0.94f, 0.16f, 0.16f)
                : (d01 >= 0.42f ? new Color(0.96f, 0.62f, 0.14f) : new Color(0.22f, 0.80f, 0.64f));
            string stateWord = d01 >= 0.78f ? "海怪猎杀" : (d01 >= 0.42f ? "暗潮涌动" : "海面平静");
            _dreadText.text = $"{stateWord} · 怨气 {Mathf.RoundToInt(_sim.Dread)}%";

            int val = _sim.Hold.ComputeTotalEstimatedValue();
            _haulValText.text = $"舱内 ¥{val:N0}";
            _holdUsageText.text = $"船舱 {_sim.Hold.GetOccupiedLootCells()}/{_sim.Hold.GetTotalUsableCells()} 格";

            // 常驻单行目标指令条（清晰告知每一步怎么玩！）
            bool showMission = _sim.Phase == VoyagePhase.Sailing;
            _missionStripObj.SetActive(showMission);
            if (showMission)
            {
                if (_sim.ExtractCharge > 0.02f)
                {
                    _missionStripBg.color = new Color(0.06f, 0.34f, 0.20f, 0.94f);
                    _missionStripText.text = $"灯塔撤离中 {Mathf.RoundToInt(_sim.ExtractCharge * 100)}% · 稳住船身立即回港卖钱！";
                }
                else if (_sim.Dread >= 42f)
                {
                    _missionStripBg.color = new Color(0.46f, 0.10f, 0.10f, 0.94f);
                    _missionStripText.text = "海怪苏醒追击！点【声呐震怪】+【点右上雷达】冲回灯塔！";
                }
                else if (_sim.NearbyWreckId >= 0)
                {
                    _missionStripBg.color = new Color(0.36f, 0.24f, 0.05f, 0.94f);
                    _missionStripText.text = "已抵沉船！点下方【立刻打捞】踩金区爆传世大红！";
                }
                else if (_sim.Hold.Items.Count == 0)
                {
                    _missionStripBg.color = new Color(0.05f, 0.18f, 0.26f, 0.92f);
                    _missionStripText.text = "点前方发光沉船（或拖动开船），靠近后立刻打捞！";
                }
                else if (_sim.Hold.GetFreeCellCount() <= 3)
                {
                    _missionStripBg.color = new Color(0.06f, 0.30f, 0.20f, 0.94f);
                    _missionStripText.text = $"满载 ¥{val:N0}！点右上绿雷达一键返航灯塔落袋为安！";
                }
                else
                {
                    _missionStripBg.color = new Color(0.05f, 0.18f, 0.26f, 0.92f);
                    _missionStripText.text = $"已装 ¥{val:N0} · 点北面沉船继续摸大红，或点雷达回灯塔！";
                }
            }

            bool showBan = _sim.EventBannerTimer > 0f && !string.IsNullOrEmpty(_sim.LastEventBanner) && _sim.Phase != VoyagePhase.Salvaging;
            _bannerObj.SetActive(showBan);
            if (showBan) _bannerText.text = _sim.LastEventBanner;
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
                ClearAutoNav();
                _joyBaseRt.gameObject.SetActive(false);
                _dialTitleText.text = _sim.Dial.WreckTier == LootRarity.Mythic
                    ? "传世大红沉船 · 进金区瞬间点击必爆重宝！"
                    : "沉船打捞 · 进绿/金区点击全屏起钩！";
            }
            else if (_sim.Phase == VoyagePhase.CargoPacking)
            {
                _touchSteerActive = false;
                _steerInput = Vector2.zero;
                ClearAutoNav();
                _joyBaseRt.gameObject.SetActive(false);
                _pendingRotation = 0;
                _selectedPlacedId = -1;
                RefreshCargoDrawer();
            }
            else if (_sim.Phase == VoyagePhase.SinkingRescue)
            {
                _touchSteerActive = false;
                _steerInput = Vector2.zero;
                ClearAutoNav();
                _joyBaseRt.gameObject.SetActive(false);
                int atRisk = _sim.Hold.ComputeTotalEstimatedValue();
                _rescueDescText.text = $"摸金船遭克苏鲁海怪重创即将沉没！\n舱内 ¥{atRisk:N0} 战利品即将全部沉海归零！";
                _rescueBtnLabel.text = $"救生涡轮护金撤离（保住 ¥{atRisk:N0}！）";
            }
        }

        // =================== 双模操船：拖拽摇杆 + 单点直航（零死触！） ===================
        public void OnSteerDown(PointerEventData e)
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                transform as RectTransform, e.position, e.pressEventCamera, out _touchOriginLocal);
            _touchOriginScreen = e.position;
            _touchSteerActive = true;
            _dragExceededTap = false;
            _steerInput = Vector2.zero;
        }

        public void OnSteerDrag(PointerEventData e)
        {
            if (!_touchSteerActive || _sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            if (!_dragExceededTap && Vector2.Distance(_touchOriginScreen, e.position) >= 16f)
            {
                _dragExceededTap = true;
                ClearAutoNav();
                _joyBaseRt.anchoredPosition = _touchOriginLocal;
                _joyBaseRt.gameObject.SetActive(true);
            }
            if (!_dragExceededTap) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                transform as RectTransform, e.position, e.pressEventCamera, out Vector2 cur);
            Vector2 delta = cur - _touchOriginLocal;
            float maxR = 76f;
            Vector2 clamped = Vector2.ClampMagnitude(delta, maxR);
            _joyKnobRt.anchoredPosition = clamped;
            _steerInput = clamped.magnitude > 8f ? clamped / maxR : Vector2.zero;
        }

        public void OnSteerUp(PointerEventData e)
        {
            bool wasTap = _touchSteerActive && !_dragExceededTap;
            _touchSteerActive = false;
            _dragExceededTap = false;
            _steerInput = Vector2.zero;
            if (_joyBaseRt != null) _joyBaseRt.gameObject.SetActive(false);

            if (!wasTap || _sim == null || _sim.Phase != VoyagePhase.Sailing) return;

            // 单点海面 → 精准换算世界坐标，智能吸附最近沉船或灯塔！
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _worldRoot, e.position, e.pressEventCamera, out Vector2 worldTap))
            {
                // 1) 点中任意已揭示沉船 → 自动巡航抵达并无缝开捞！
                WreckNode hitWreck = null;
                float bestWd = 128f;
                for (int i = 0; i < _sim.Wrecks.Count; i++)
                {
                    var w = _sim.Wrecks[i];
                    if (!w.Revealed || w.Salvaged) continue;
                    float d = Vector2.Distance(worldTap, new Vector2(w.X, w.Y));
                    if (d < bestWd) { bestWd = d; hitWreck = w; }
                }
                if (hitWreck != null)
                {
                    ClearAutoNav();
                    _navTargetWreckId = hitWreck.Id;
                    _navWaypointWorld = new Vector2(hitWreck.X, hitWreck.Y);
                    AudioManager.Instance?.PlayClick();
                    PlatformService.VibrateLight();
                    // 若已在范围内直接开捞！
                    if (VoyageSim.Dist(_sim.BoatX, _sim.BoatY, hitWreck.X, hitWreck.Y) <= VoyageSim.WreckInteractRadius)
                    {
                        ClearAutoNav();
                        if (_sim.TryStartSalvage(hitWreck.Id))
                        {
                            AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.84f);
                            _lastSyncedPhase = _sim.Phase;
                            SyncOverlayVisibility();
                        }
                    }
                    return;
                }

                // 2) 点中南方灯塔 → 自动全速返航灯塔撤离！
                if (Vector2.Distance(worldTap, new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY)) <= VoyageSim.LighthouseSafeRadius + 30f)
                {
                    OnClickAutoReturnHome();
                    return;
                }

                // 3) 点中任意海面 → 设定金色航点自动巡航！
                ClearAutoNav();
                _hasNavWaypoint = true;
                _navWaypointWorld = new Vector2(
                    Mathf.Clamp(worldTap.x, -VoyageSim.SeaHalfW + 50f, VoyageSim.SeaHalfW - 50f),
                    Mathf.Clamp(worldTap.y, VoyageSim.SeaMinY + 60f, VoyageSim.SeaMaxY - 60f));
                PlatformService.VibrateLight();
            }
        }

        void OnClickAutoReturnHome()
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            ClearAutoNav();
            _navTargetLighthouse = true;
            _navWaypointWorld = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY);
            AudioManager.Instance?.PlayClick();
            PlatformService.VibrateLight();
            UiKit.SpawnFloatingToast("已锁定南方灯塔航线，全速返航撤离！", new Vector2(0f, 180f), new Color(0.56f, 1f, 0.78f), 28);
        }

        // =================== 局内主动交互与打捞 ===================
        void OnClickStartNearbySalvage()
        {
            if (_sim == null || _sim.NearbyWreckId < 0) return;
            if (_sim.TryStartSalvage(_sim.NearbyWreckId))
            {
                AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.84f);
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
            }
        }

        void OnTapSalvageDial()
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Salvaging) return;
            _dialPunchScale = 1.08f;
            var hit = _sim.TapSalvageDial(out var hauled);
            if (hit == SalvageHitKind.Crit)
            {
                VfxOverlay.Instance?.TriggerHitStop(0.042f);
                TriggerShake(0.18f, 10f);
                AudioManager.Instance?.PlaySfx("sfx_winch_crit", 0.96f);
                PlatformService.VibrateMedium();
                VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(0f, -120f), 290f,
                    new Color(1f, 0.90f, 0.34f, 0.98f), 0.45f, 0.35f, 1.38f, 0f, 95f);
                UiKit.SpawnFloatingToast("暴击速捞 +56%！大红率飙升！", new Vector2(0f, 210f), new Color(1f, 0.92f, 0.36f), 34);
            }
            else if (hit == SalvageHitKind.Good)
            {
                AudioManager.Instance?.PlaySfx("sfx_fish_hit", 0.85f, 1.08f);
                PlatformService.VibrateLight();
                UiKit.SpawnFloatingToast("稳步起钩 +36%！", new Vector2(0f, 190f), new Color(0.56f, 1f, 0.72f), 30);
            }
            else if (hit == SalvageHitKind.Snag)
            {
                TriggerShake(0.22f, 14f);
                AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.78f, 1.15f);
                PlatformService.VibrateMedium();
                UiKit.SpawnFloatingToast("触礁惊怪！深海怨气飙升！", new Vector2(0f, 190f), new Color(1f, 0.32f, 0.26f), 30);
            }
            else
            {
                AudioManager.Instance?.PlaySfx("sfx_click", 0.7f, 0.8f);
                UiKit.SpawnFloatingToast("偏了一点，瞄准绿/金区再点！", new Vector2(0f, 180f), new Color(1f, 0.78f, 0.46f), 26);
            }

            if (hauled != null)
            {
                AudioManager.Instance?.PlayHighReward(hauled.Def.Rarity == LootRarity.Mythic ? "sfx_crit_burst" : "sfx_fish_catch", 0.95f);
                _lastSyncedPhase = _sim.Phase;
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
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
        }

        void OnClickCloseCargo()
        {
            if (_sim == null) return;
            if (_sim.PendingLoot != null && !_sim.PendingLoot.IsPlaced)
            {
                if (_sim.TryAutoFitPendingLoot())
                {
                    AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.92f);
                    UiKit.SpawnFloatingToast("已自动装入船舱！", new Vector2(0f, 160f), new Color(0.54f, 1f, 0.74f), 28);
                }
                else
                {
                    UiKit.SpawnFloatingToast("新宝物放不下！点选旧杂货扔海里腾格，或点左下【应急吊篮】！",
                        new Vector2(0f, 220f), new Color(1f, 0.74f, 0.36f), 26);
                    return;
                }
            }
            _selectedPlacedId = -1;
            _sim.CloseCargoDrawer(true);
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
        }

        // =================== 零重叠精准多联骨牌船舱渲染与交互 ===================
        void RefreshCargoDrawer()
        {
            if (_sim == null) return;
            var hold = _sim.Hold;

            _cargoValHeaderText.text = $"估值 ¥{hold.ComputeTotalEstimatedValue():N0}";
            _cargoTitleText.text = $"船舱 {hold.GetOccupiedLootCells()}/{hold.GetTotalUsableCells()} 格 · 拖放或点空格直塞";

            CargoLootItem selectedItem = FindPlacedItemById(_selectedPlacedId);
            if (selectedItem == null) _selectedPlacedId = -1;

            bool hasPending = _sim.PendingLoot != null;
            _stagingCardObj.SetActive(hasPending);
            _hasSuggestedFit = false;

            if (hasPending)
            {
                var p = _sim.PendingLoot;
                _stagingIcon.sprite = UiKit.LoadArtSprite("Sprites/" + p.Def.SpriteName);
                _stagingNameText.text = p.Def.Name;
                _stagingNameText.color = p.Def.Rarity == LootRarity.Mythic
                    ? new Color(1f, 0.42f, 0.34f)
                    : new Color(1f, 0.94f, 0.62f);
                string cleanShape = p.Def.ShapeLabel.Replace("·大红", "").Replace("·秘箱", "");
                _stagingInfoText.text = $"{GameDefs.GetRarityName(p.Def.Rarity)} · {cleanShape} · ¥{p.EstimatedValue:N0}";

                _hasSuggestedFit = hold.TryFindFit(p.Def, _pendingRotation, out _suggestGx, out _suggestGy, out _suggestRot);
                _autoFitBtn.interactable = _hasSuggestedFit;
                _autoFitBtn.GetComponentInChildren<Text>().text = _hasSuggestedFit ? "一键装入船舱" : "舱满 · 腾格或开吊篮";
                RebuildStagingPreview();
            }

            // 已选中舱内件的清晰操作条 vs 智能指导语
            _selectedBarObj.SetActive(selectedItem != null);
            _cargoCoachText.gameObject.SetActive(selectedItem == null);
            if (selectedItem != null)
            {
                _selectedBarText.text = $"已选：{selectedItem.Def.Name} (¥{selectedItem.EstimatedValue:N0})";
            }
            else if (hasPending)
            {
                if (_hasSuggestedFit)
                {
                    _cargoCoachText.text = "绿框为推荐空位：点【一键装入】、点任意空槽或直接拖拽入舱！";
                    _cargoCoachText.color = new Color(0.62f, 1f, 0.78f);
                }
                else
                {
                    var cheap = _sim.GetCheapestPlacedItem();
                    _cargoCoachText.text = cheap != null
                        ? $"放不下！点选【{cheap.Def.Name} ¥{cheap.EstimatedValue:N0}】扔海里腾格，或开【应急吊篮+4格】！"
                        : "空间不足！展开左下【应急吊篮 +4格】直接保住这件大红！";
                    _cargoCoachText.color = new Color(1f, 0.80f, 0.38f);
                }
            }
            else
            {
                _cargoCoachText.text = "点击舱内宝物可旋转或扔海里腾格，按住拖拽可自由重排！";
                _cargoCoachText.color = new Color(0.76f, 0.94f, 1f);
            }

            // IAA #1 应急吊篮按钮
            bool showBasket = !hold.EmergencyBasketActive && (!_hasSuggestedFit || hold.GetFreeCellCount() <= 4);
            _basketAdBtn.gameObject.SetActive(showBasket);

            // 重建动态网格
            for (int i = _gridBoardRt.childCount - 1; i >= 0; i--)
                Destroy(_gridBoardRt.GetChild(i).gameObject);
            _cellImages.Clear();
            _placedItemViews.Clear();

            float maxBoardW = 860f;
            float maxBoardH = hasPending ? 460f : 620f;
            _cellGap = 7f;
            float sizeW = (maxBoardW - _cellGap * (hold.Cols - 1)) / hold.Cols;
            float sizeH = (maxBoardH - _cellGap * (hold.Rows - 1)) / hold.Rows;
            _cellSize = Mathf.Clamp(Mathf.Min(sizeW, sizeH), 66f, 110f);

            float boardW = hold.Cols * _cellSize + (hold.Cols - 1) * _cellGap;
            float boardH = hold.Rows * _cellSize + (hold.Rows - 1) * _cellGap;
            _gridBoardRt.sizeDelta = new Vector2(boardW, boardH);
            _gridBoardRt.anchorMin = new Vector2(0.5f, hasPending ? 0.395f : 0.445f);
            _gridBoardRt.anchorMax = new Vector2(0.5f, hasPending ? 0.395f : 0.445f);
            _gridBoardRt.anchoredPosition = Vector2.zero;

            // 计算推荐落点格集合（用于柔和绿框提示）
            var suggestCells = new HashSet<GridCell>();
            if (hasPending && _hasSuggestedFit)
            {
                var sc = CargoHoldGrid.GetRotatedCells(_sim.PendingLoot.Def.BaseCells, _suggestRot);
                for (int i = 0; i < sc.Length; i++)
                    suggestCells.Add(new GridCell(_suggestGx + sc[i].X, _suggestGy + sc[i].Y));
            }

            // 绘制每个格子底槽（挂点击回调：点空槽直接放置待入舱件或移动已选件！）
            for (int y = 0; y < hold.Rows; y++)
            {
                for (int x = 0; x < hold.Cols; x++)
                {
                    bool validCell = hold.IsCellInBounds(x, y);
                    bool isEng = hold.IsEngineCell(x, y);
                    bool isBasket = hold.IsEmergencyRow(y);
                    bool isSuggest = suggestCells.Contains(new GridCell(x, y));

                    Color col = !validCell
                        ? new Color(0f, 0f, 0f, 0f)
                        : (isEng ? new Color(0.16f, 0.24f, 0.28f, 0.96f)
                        : (isSuggest ? new Color(0.14f, 0.42f, 0.30f, 0.96f)
                        : (isBasket ? new Color(0.32f, 0.24f, 0.08f, 0.94f)
                        : new Color(0.09f, 0.16f, 0.22f, 0.95f))));

                    var cell = UiKit.CreatePanel($"Cell_{x}_{y}", _gridBoardRt, col, true);
                    var rt = cell.rectTransform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.zero;
                    rt.pivot = Vector2.zero;
                    rt.sizeDelta = new Vector2(_cellSize, _cellSize);
                    rt.anchoredPosition = CellToBoardPos(x, y);

                    if (validCell && !isEng && hold.GetItemAt(x, y) == null)
                    {
                        int gx = x, gy = y;
                        var btn = cell.gameObject.AddComponent<Button>();
                        btn.targetGraphic = cell;
                        btn.onClick.AddListener(() => OnClickGridCell(gx, gy));
                    }
                    else
                    {
                        cell.raycastTarget = false;
                    }

                    _cellImages.Add(cell);
                }
            }

            // 绘制实体船载引擎模块
            int engX = hold.EngineCellCount <= 1 ? hold.BaseCols - 1 : hold.BaseCols - 2;
            var engBox = UiKit.CreatePanel("EngineBlock", _gridBoardRt, new Color(0.14f, 0.30f, 0.36f, 0.94f), true);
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

            // 绘制所有已入舱宝物：
            // 关键体验修复：热区仅挂在【每个实占格 T_k】上，绝不挂在包围盒上；图标精准居于实占格质心，彻底零重叠、零误触！
            for (int i = 0; i < hold.Items.Count; i++)
            {
                var item = hold.Items[i];
                bool isSel = item.InstanceId == _selectedPlacedId;
                var cells = CargoHoldGrid.GetRotatedCells(item.Def.BaseCells, item.Rotation);
                CargoHoldGrid.GetBounds(cells, out int bw, out int bh);

                var itemRoot = UiKit.CreateRect("Loot_" + item.InstanceId, _gridBoardRt);
                itemRoot.anchorMin = Vector2.zero;
                itemRoot.anchorMax = Vector2.zero;
                itemRoot.pivot = Vector2.zero;
                itemRoot.anchoredPosition = CellToBoardPos(item.GridX, item.GridY);
                itemRoot.sizeDelta = new Vector2(bw * _cellSize + (bw - 1) * _cellGap, bh * _cellSize + (bh - 1) * _cellGap);

                Color rCol = HarborHubView.GetRarityColor(item.Def.Rarity);
                float sumCx = 0f, sumCy = 0f;
                int anchorCellX = cells[0].X, anchorCellY = cells[0].Y;

                for (int k = 0; k < cells.Length; k++)
                {
                    float px = cells[k].X * (_cellSize + _cellGap);
                    float py = cells[k].Y * (_cellSize + _cellGap);
                    sumCx += px + _cellSize * 0.5f;
                    sumCy += py + _cellSize * 0.5f;
                    // 优先找最右下方的实占格放价值小签
                    if (cells[k].Y < anchorCellY || (cells[k].Y == anchorCellY && cells[k].X > anchorCellX))
                    {
                        anchorCellX = cells[k].X;
                        anchorCellY = cells[k].Y;
                    }

                    // 选中态亮金白描边，常规态深沉精致格块
                    if (isSel)
                    {
                        var rim = UiKit.CreatePanel("Rim_" + k, itemRoot, new Color(1f, 0.94f, 0.54f, 0.98f), true);
                        rim.raycastTarget = false;
                        var rrt = rim.rectTransform;
                        rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.zero; rrt.pivot = Vector2.zero;
                        rrt.sizeDelta = new Vector2(_cellSize + 6f, _cellSize + 6f);
                        rrt.anchoredPosition = new Vector2(px - 3f, py - 3f);
                    }

                    var tile = UiKit.CreatePanel("T_" + k, itemRoot, new Color(rCol.r, rCol.g, rCol.b, isSel ? 0.84f : 0.68f), true);
                    var trt = tile.rectTransform;
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.zero;
                    trt.pivot = Vector2.zero;
                    trt.sizeDelta = new Vector2(_cellSize, _cellSize);
                    trt.anchoredPosition = new Vector2(px, py);

                    // 精准像素级热区：只有真正属于此件的实占格才响应点击与拖拽！
                    var handle = tile.gameObject.AddComponent<LootDragHandle>();
                    handle.InitPlaced(this, item);
                }

                // 图标精准绘在实占格质心上，且对异形（L/T）约束尺寸不跨过空格覆盖邻居！
                bool isFullRect = cells.Length == bw * bh;
                float iconCenterX = sumCx / cells.Length;
                float iconCenterY = sumCy / cells.Length;
                float iconW = isFullRect ? (bw * _cellSize * 0.84f) : (_cellSize * 1.18f);
                float iconH = isFullRect ? (bh * _cellSize * 0.80f) : (_cellSize * 1.18f);

                var ic = UiKit.CreateImage("Art", itemRoot, UiKit.LoadArtSprite("Sprites/" + item.Def.SpriteName));
                ic.raycastTarget = false;
                var irt = ic.rectTransform;
                irt.anchorMin = Vector2.zero;
                irt.anchorMax = Vector2.zero;
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = new Vector2(iconW, iconH);
                irt.anchoredPosition = new Vector2(iconCenterX, iconCenterY);
                irt.localRotation = Quaternion.Euler(0f, 0f, -item.Rotation * 90f);

                // 价值签落在实占的最右下角格内（永不越界、永不压邻居）
                string valTag = item.EstimatedValue >= 10000
                    ? $"¥{item.EstimatedValue / 1000f:0.0}k"
                    : $"¥{item.EstimatedValue:N0}";
                var valLbl = UiKit.CreateText("Val", itemRoot, valTag, 24, new Color(1f, 0.96f, 0.72f),
                    TextAnchor.LowerRight, true, true);
                var vrt = valLbl.rectTransform;
                vrt.anchorMin = Vector2.zero;
                vrt.anchorMax = Vector2.zero;
                vrt.pivot = Vector2.zero;
                vrt.sizeDelta = new Vector2(_cellSize * 1.3f, 34f);
                vrt.anchoredPosition = new Vector2(anchorCellX * (_cellSize + _cellGap) - _cellSize * 0.34f,
                    anchorCellY * (_cellSize + _cellGap) + 2f);

                _placedItemViews.Add(itemRoot.gameObject);
            }
        }

        CargoLootItem FindPlacedItemById(int id)
        {
            if (_sim == null || id <= 0) return null;
            for (int i = 0; i < _sim.Hold.Items.Count; i++)
                if (_sim.Hold.Items[i].InstanceId == id) return _sim.Hold.Items[i];
            return null;
        }

        void OnClickGridCell(int gx, int gy)
        {
            if (_sim == null) return;
            // 优先放待入舱宝物；否则移动当前已选中的舱内宝物到点击的空槽！
            if (_sim.PendingLoot != null)
            {
                if (TrySnapItemNearCell(_sim.PendingLoot, true, _pendingRotation, gx, gy))
                {
                    AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.96f);
                    PlatformService.VibrateMedium();
                    RefreshCargoDrawer();
                    return;
                }
                UiKit.SpawnFloatingToast("此处格子不够，可先点【旋转】或拖到更大空位！", new Vector2(0f, 180f), new Color(1f, 0.78f, 0.42f), 26);
                return;
            }

            var sel = FindPlacedItemById(_selectedPlacedId);
            if (sel != null)
            {
                if (TrySnapItemNearCell(sel, false, sel.Rotation, gx, gy))
                {
                    AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.92f);
                    PlatformService.VibrateLight();
                    RefreshCargoDrawer();
                }
                else
                {
                    _selectedPlacedId = -1;
                    RefreshCargoDrawer();
                }
            }
        }

        bool TrySnapItemNearCell(CargoLootItem item, bool isPending, int baseRot, int gx, int gy)
        {
            int ignoreId = isPending ? -1 : item.InstanceId;
            int[] offsets = { 0, -1, 1, -2 };
            for (int r = 0; r < 4; r++)
            {
                int rot = (baseRot + r) % 4;
                for (int oy = 0; oy < offsets.Length; oy++)
                {
                    for (int ox = 0; ox < offsets.Length; ox++)
                    {
                        int tx = gx + offsets[ox];
                        int ty = gy + offsets[oy];
                        if (_sim.Hold.CanPlace(item.Def, rot, tx, ty, ignoreId))
                        {
                            return isPending
                                ? _sim.TryPlacePendingLoot(tx, ty, rot)
                                : _sim.Hold.TryPlace(item, tx, ty, rot);
                        }
                    }
                }
            }
            return false;
        }

        void OnClickRotateSelected()
        {
            var sel = FindPlacedItemById(_selectedPlacedId);
            if (sel == null) return;
            if (_sim.Hold.TryRotateInPlace(sel))
            {
                AudioManager.Instance?.PlaySfx("sfx_grid_rotate", 0.90f);
                PlatformService.VibrateLight();
                RefreshCargoDrawer();
            }
            else
            {
                UiKit.SpawnFloatingToast("周围空间受限，先拖到空处或点空槽移动！", new Vector2(0f, 180f), new Color(1f, 0.78f, 0.42f), 26);
            }
        }

        void OnClickJettisonSelected()
        {
            var sel = FindPlacedItemById(_selectedPlacedId);
            if (sel == null) return;
            string name = sel.Def.Name;
            _sim.Hold.RemoveItem(sel.InstanceId);
            _selectedPlacedId = -1;
            AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.80f);
            UiKit.SpawnFloatingToast($"已将【{name}】扔海里腾出船舱！", new Vector2(0f, 200f), new Color(1f, 0.70f, 0.42f), 28);
            RefreshCargoDrawer();
        }

        void RebuildStagingPreview()
        {
            for (int i = _stagingShapePreview.childCount - 1; i >= 0; i--)
                Destroy(_stagingShapePreview.GetChild(i).gameObject);
            if (_sim == null || _sim.PendingLoot == null) return;

            var cells = CargoHoldGrid.GetRotatedCells(_sim.PendingLoot.Def.BaseCells, _pendingRotation);
            CargoHoldGrid.GetBounds(cells, out int bw, out int bh);
            float sz = Mathf.Min(24f, 84f / Mathf.Max(bw, bh));
            float gap = 3f;
            float totW = bw * sz + (bw - 1) * gap;
            float totH = bh * sz + (bh - 1) * gap;
            Color c = HarborHubView.GetRarityColor(_sim.PendingLoot.Def.Rarity);

            for (int i = 0; i < cells.Length; i++)
            {
                var p = UiKit.CreatePanel("P_" + i, _stagingShapePreview, new Color(c.r, c.g, c.b, 0.96f), true);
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
            // +110px 避指上移：手机端大拇指绝不会挡住你正在对齐的格子！
            Vector2 liftedScreen = e.position + new Vector2(0f, 110f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _cargoDrawer.transform as RectTransform, liftedScreen, e.pressEventCamera, out Vector2 drawerPos);
            _dragGhostRt.anchoredPosition = drawerPos;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _gridBoardRt, liftedScreen, e.pressEventCamera, out Vector2 boardLocal);

            var cells = CargoHoldGrid.GetRotatedCells(_dragItem.Def.BaseCells, _dragRot);
            CargoHoldGrid.GetBounds(cells, out int bw, out int bh);

            float step = _cellSize + _cellGap;
            float originX = boardLocal.x - (bw * step - _cellGap) * 0.5f;
            float originY = boardLocal.y - (bh * step - _cellGap) * 0.5f;
            _hoverGx = Mathf.RoundToInt(originX / step);
            _hoverGy = Mathf.RoundToInt(originY / step);

            int ignoreId = _dragFromPending ? -1 : _dragItem.InstanceId;
            _hoverValid = _sim.Hold.CanPlace(_dragItem.Def, _dragRot, _hoverGx, _hoverGy, ignoreId);

            bool outOfGrid = boardLocal.x < -75f || boardLocal.x > _gridBoardRt.sizeDelta.x + 75f
                          || boardLocal.y < -75f || boardLocal.y > _gridBoardRt.sizeDelta.y + 75f;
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
                    if (!hold.IsCellInBounds(x, y)) continue;
                    bool isEng = hold.IsEngineCell(x, y);
                    bool isBasket = hold.IsEmergencyRow(y);
                    _cellImages[idx].color = isEng
                        ? new Color(0.16f, 0.24f, 0.28f, 0.96f)
                        : (isBasket ? new Color(0.32f, 0.24f, 0.08f, 0.94f) : new Color(0.09f, 0.16f, 0.22f, 0.95f));
                }
            }
            Color hl = valid ? new Color(0.22f, 0.94f, 0.54f, 0.90f) : new Color(0.92f, 0.20f, 0.18f, 0.86f);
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
                    // 单击舱内件：首次点击选中并弹出【旋转/扔海里】操控条；再次点已选中件直接原地旋转 90°！
                    if (_selectedPlacedId == _dragItem.InstanceId)
                    {
                        if (_sim.Hold.TryRotateInPlace(_dragItem))
                        {
                            AudioManager.Instance?.PlaySfx("sfx_grid_rotate", 0.90f);
                            PlatformService.VibrateLight();
                        }
                    }
                    else
                    {
                        _selectedPlacedId = _dragItem.InstanceId;
                        AudioManager.Instance?.PlayClick();
                        PlatformService.VibrateLight();
                    }
                }
                _dragItem = null;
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
                string name = _dragItem.Def.Name;
                _sim.Hold.RemoveItem(_dragItem.InstanceId);
                if (_selectedPlacedId == _dragItem.InstanceId) _selectedPlacedId = -1;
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
                UiKit.SpawnFloatingToast($"咔哒！{name} 已装入船舱！", new Vector2(0f, 200f), new Color(0.56f, 1f, 0.76f), 30);
                RefreshCargoDrawer();
            }
            else
            {
                UiKit.SpawnFloatingToast("舱满！点选廉价杂货点扔海里腾格，或点左下【应急吊篮+4格】！",
                    new Vector2(0f, 220f), new Color(1f, 0.74f, 0.36f), 26);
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
                    UiKit.SpawnFloatingToast("应急吊篮已展开（+4 宝物格）！快装入大红！",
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
                    _app.OnVoyageExtracted(_sim);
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

            if (_radarSweepSprite == null)
            {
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
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        if (r > 0.98f) { tex.SetPixel(x, y, Color.clear); continue; }
                        float ang = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg; // 0 = Top, clockwise positive
                        if (ang < 0f) ang += 360f;
                        // 65° 拖尾扇形扫描光束
                        float trail = ang >= 295f ? (ang - 295f) / 65f : 0f;
                        float a = Mathf.Pow(trail, 1.8f) * (1f - r * 0.25f);
                        tex.SetPixel(x, y, new Color(0.32f, 1f, 0.78f, a));
                    }
                }
                tex.Apply();
                _radarSweepSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            }
        }
    }

    sealed class SeaSteerPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        VoyageSeaView _owner;
        public void Init(VoyageSeaView owner) => _owner = owner;
        public void OnPointerDown(PointerEventData e) => _owner?.OnSteerDown(e);
        public void OnDrag(PointerEventData e) => _owner?.OnSteerDrag(e);
        public void OnPointerUp(PointerEventData e) => _owner?.OnSteerUp(e);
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
