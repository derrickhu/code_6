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
        RectTransform _salvageAuraRt;
        Button _sonarBtn;
        Image _sonarIconImg;
        Image _sonarCdRing;
        Text _sonarBtnText;
        Button _turboBtn;
        Image _turboIconImg;
        Image _turboCdRing;
        Image _turboActiveGlow;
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

        // 震屏与相机状态（100% 实绘手绘资产，零程序画图）
        float _shakeTimer;
        float _shakeAmp;
        Vector2 _camWorldPos;
        VoyagePhase _lastSyncedPhase = VoyagePhase.Sailing;

        sealed class WreckVisual
        {
            public RectTransform Root;
            public Image BeaconHalo;
            public Image TargetGlint;
            public Image ShipSprite;
            public GameObject TagBadge;
            public Text TagText;
        }

        sealed class KrakenVisual
        {
            public RectTransform Root;
            public Image Body;
            public Image MiasmaSwirl;
            public Image StunWave;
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

            // 1. 全屏手绘油彩暗潮雾海视口（100% 实绘无接缝海面贴图，零程序网格线！）
            _seaViewport = UiKit.CreateRect("SeaViewport", transform);
            UiKit.Stretch(_seaViewport);
            var seaBg = _seaViewport.gameObject.AddComponent<Image>();
            seaBg.color = new Color(0.043f, 0.141f, 0.200f, 1f);
            seaBg.raycastTarget = false;
            _seaViewport.gameObject.AddComponent<RectMask2D>();

            _worldRoot = UiKit.CreateRect("WorldRoot", _seaViewport);
            _worldRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _worldRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _worldRoot.sizeDelta = Vector2.zero;

            // 手绘无缝深海油彩水纹平铺底面（Bg/bg_ocean_tile）
            _chartGridLayer = UiKit.CreateRect("OceanSurface", _worldRoot);
            var oceanImg = _chartGridLayer.gameObject.AddComponent<Image>();
            oceanImg.sprite = UiKit.LoadArtSprite("Bg/bg_ocean_tile");
            oceanImg.type = Image.Type.Tiled;
            oceanImg.pixelsPerUnitMultiplier = 0.72f;
            oceanImg.color = Color.white;
            oceanImg.raycastTarget = false;
            _chartGridLayer.sizeDelta = new Vector2(2800f, 3200f);
            _chartGridLayer.anchoredPosition = new Vector2(0f, 120f);

            _wakeLayer = UiKit.CreateRect("WakeLayer", _worldRoot);
            _pathLayer = UiKit.CreateRect("PathLayer", _worldRoot);
            _reefLayer = UiKit.CreateRect("ReefLayer", _worldRoot);
            _wreckLayer = UiKit.CreateRect("WreckLayer", _worldRoot);
            _krakenLayer = UiKit.CreateRect("KrakenLayer", _worldRoot);

            var glintDotSp = UiKit.LoadArtSprite("Vfx/fx_bubble_glow");
            var wreckGlintSp = UiKit.LoadArtSprite("Vfx/fx_wreck_glint");
            var splashSp = UiKit.LoadArtSprite("Vfx/fx_splash");
            var beamSp = UiKit.LoadArtSprite("Vfx/fx_searchlight_beam");
            var sonarSp = UiKit.LoadArtSprite("Vfx/fx_sonar_wave");
            var arcTrackSp = UiKit.LoadArtSprite("UI/ui_dial_arc_track");
            var vignetteSp = UiKit.LoadArtSprite("UI/ui_sea_vignette");

            // 航行辉光航标点与灯塔逃生绿光导引池（真实光学辉光贴图，零程序圆点）
            for (int i = 0; i < 10; i++)
            {
                var dot = UiKit.CreateImage("CourseDot_" + i, _pathLayer, glintDotSp, new Color(1f, 0.88f, 0.44f, 0.88f));
                dot.raycastTarget = false;
                dot.rectTransform.sizeDelta = new Vector2(24f, 24f);
                dot.gameObject.SetActive(false);
                _courseDots.Add(dot);

                var edot = UiKit.CreateImage("EscDot_" + i, _pathLayer, glintDotSp, new Color(0.32f, 1f, 0.66f, 0.82f));
                edot.raycastTarget = false;
                edot.rectTransform.sizeDelta = new Vector2(22f, 22f);
                edot.gameObject.SetActive(false);
                _escapeDots.Add(edot);
            }

            // 点选海面航点流光水花标（无圈光学辉光，零硬描边圆圈）
            _waypointMarkerImg = UiKit.CreateImage("WaypointMarker", _pathLayer, wreckGlintSp, new Color(1f, 0.90f, 0.48f, 0.92f));
            _waypointMarkerImg.raycastTarget = false;
            _waypointMarkerRt = _waypointMarkerImg.rectTransform;
            _waypointMarkerRt.sizeDelta = new Vector2(96f, 96f);
            _waypointMarkerImg.gameObject.SetActive(false);

            // 打捞重型锻铁黄铜锚链（UI/ui_winch_chain 真实平铺铁链，零纯色黄矩形）
            _winchCableImg = UiKit.CreateImage("WinchCable", _pathLayer, UiKit.LoadArtSprite("UI/ui_winch_chain"), Color.white);
            _winchCableImg.type = Image.Type.Tiled;
            _winchCableImg.pixelsPerUnitMultiplier = 1.65f;
            _winchCableImg.preserveAspect = false;
            _winchCableImg.raycastTarget = false;
            _winchCableRt = _winchCableImg.rectTransform;
            _winchCableRt.pivot = new Vector2(0.5f, 0f);
            _winchCableImg.gameObject.SetActive(false);

            // 船尾实绘浪花池
            for (int i = 0; i < 24; i++)
            {
                var img = UiKit.CreateImage("Wake_" + i, _wakeLayer, splashSp, new Color(0.74f, 0.94f, 0.98f, 0f));
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = new Vector2(36f, 36f);
                img.gameObject.SetActive(false);
                _wakePool.Add(new WakeBubble { Rt = img.rectTransform, Img = img, Life = 0.7f });
            }

            // 声呐实绘流体冲击波（Vfx/fx_sonar_wave）
            _sonarRingImg = UiKit.CreateImage("SonarRing", _worldRoot, sonarSp, new Color(0.55f, 1f, 1f, 0.95f));
            _sonarRingImg.raycastTarget = false;
            _sonarRingRt = _sonarRingImg.rectTransform;
            _sonarRingRt.sizeDelta = new Vector2(96f, 96f);
            _sonarRingImg.gameObject.SetActive(false);

            // 玩家摸金船与纯黑底提取体积探照灯束（Vfx/fx_searchlight_beam）
            _boatPivot = UiKit.CreateRect("BoatPivot", _worldRoot);
            _boatPivot.sizeDelta = Vector2.zero;

            var coneImg = UiKit.CreateImage("SearchlightCone", _boatPivot, beamSp, new Color(1f, 0.95f, 0.76f, 0.80f));
            coneImg.raycastTarget = false;
            coneImg.preserveAspect = false;
            _searchlightCone = coneImg.rectTransform;
            _searchlightCone.pivot = new Vector2(0.5f, 0.08f);
            _searchlightCone.sizeDelta = new Vector2(440f, 540f);
            _searchlightCone.anchoredPosition = new Vector2(0f, 24f);

            var boatGlow = UiKit.CreateImage("BoatAmberAura", _boatPivot, wreckGlintSp, new Color(1f, 0.84f, 0.44f, 0.34f));
            boatGlow.raycastTarget = false;
            boatGlow.rectTransform.sizeDelta = new Vector2(180f, 180f);

            var boatImg = UiKit.CreateImage("BoatSprite", _boatPivot, UiKit.LoadArtSprite("Sprites/boat_trawler"));
            boatImg.raycastTarget = false;
            _boatVisual = boatImg.rectTransform;
            _boatVisual.sizeDelta = new Vector2(98f, 178f);

            // 灯塔撤离蓄力珐琅进度弧（仅撤离蓄力瞬间亮起）
            _extractRingFill = UiKit.CreateImage("ExtractRing", _boatPivot, arcTrackSp, new Color(0.28f, 1f, 0.64f, 0.94f));
            _extractRingFill.raycastTarget = false;
            _extractRingFill.type = Image.Type.Filled;
            _extractRingFill.fillMethod = Image.FillMethod.Radial360;
            _extractRingFill.fillOrigin = (int)Image.Origin360.Top;
            _extractRingFill.fillClockwise = true;
            _extractRingRt = _extractRingFill.rectTransform;
            _extractRingRt.sizeDelta = new Vector2(188f, 188f);
            _extractRingFill.gameObject.SetActive(false);

            // 全屏大气暗角 + 怨气飙红深海压迫感（静态烘培 PNG，零程序贴图）
            var fog = UiKit.CreateImage("FogMask", _seaViewport, vignetteSp, new Color(0.01f, 0.04f, 0.08f, 0.56f));
            fog.raycastTarget = false;
            fog.preserveAspect = false;
            UiKit.Stretch(fog.rectTransform);

            _dreadVignette = UiKit.CreateImage("DreadVignette", _seaViewport, vignetteSp, new Color(0.88f, 0.08f, 0.10f, 0f));
            _dreadVignette.raycastTarget = false;
            _dreadVignette.preserveAspect = false;
            UiKit.Stretch(_dreadVignette.rectTransform);

            // 2. 全屏双模触控层（点击导航 + 拖拽木舵轮摇杆）
            var touchGo = UiKit.CreateRect("SeaTouchPad", transform);
            UiKit.Stretch(touchGo);
            var touchImg = touchGo.gameObject.AddComponent<Image>();
            touchImg.color = new Color(0f, 0f, 0f, 0f);
            var steerer = touchGo.gameObject.AddComponent<SeaSteerPad>();
            steerer.Init(this);

            // 实体雕刻橡木黄铜 8 辐海船舵轮摇杆（UI/ui_joy_wheel，拖拽时同步旋转！）
            var jb = UiKit.CreateImage("JoyBase", transform, UiKit.LoadArtSprite("UI/ui_joy_wheel"), new Color(1f, 1f, 1f, 0.86f));
            jb.raycastTarget = false;
            _joyBaseRt = jb.rectTransform;
            _joyBaseRt.sizeDelta = new Vector2(176f, 176f);
            var jk = UiKit.CreateImage("JoyKnob", _joyBaseRt, glintDotSp, new Color(1f, 0.88f, 0.44f, 0.94f));
            jk.raycastTarget = false;
            _joyKnobRt = jk.rectTransform;
            _joyKnobRt.sizeDelta = new Vector2(56f, 56f);
            _joyBaseRt.gameObject.SetActive(false);

            // 3. 顶部安全区 HUD + 铆钉航海指令条
            BuildTopHud();

            // 4. 右上角实体黄铜潜艇声呐雷达
            BuildMiniRadar();

            // 5. 底部 5 枚功能专属雕刻圆形黄铜技能徽章钮
            BuildBottomActionCluster();

            // 6. 实体黄铜罗盘绞盘打捞表盘
            BuildSalvageDialOverlay();

            // 7. 实木船舱俄罗斯方块拼格柜
            BuildCargoHoldDrawer();

            // 8. 船毁护金生死抉择弹窗
            BuildSinkingRescueModal();
        }

        void BuildTopHud()
        {
            _safeTopHud = UiKit.CreateRect("SafeTopHud", transform);
            ApplyTopSafeLayout();
            PortraitViewport.SafeAreaChanged += ApplyTopSafeLayout;

            // 左上：铆钉暗铁黄铜舰况牌 + 雕金绿盾耐久标 + 9-Slice 深海怨气条
            var leftBox = UiKit.CreateSkinPanel("LeftStatus", _safeTopHud, "UI/ui_hud_dark_plate", Color.white, true);
            leftBox.raycastTarget = false;
            leftBox.rectTransform.SetAnchors(0.025f, 0.00f, 0.538f, 1.00f);

            var hullRow = UiKit.CreateRect("HullPips", leftBox.transform);
            hullRow.SetAnchors(0.085f, 0.50f, 0.62f, 0.85f);
            _hullPips.Clear();
            var shieldSp = UiKit.LoadArtSprite("UI/icon_hull_pip");
            for (int i = 0; i < 7; i++)
            {
                var pip = UiKit.CreateImage("Pip_" + i, hullRow, shieldSp, Color.white);
                pip.raycastTarget = false;
                pip.preserveAspect = true;
                float x0 = i * 0.140f;
                pip.rectTransform.SetAnchors(x0, 0.04f, x0 + 0.132f, 0.96f);
                _hullPips.Add(pip);
            }

            _hullCountText = UiKit.CreateText("HullTxt", leftBox.transform, "耐久 3/3", 24, new Color(0.78f, 1f, 0.86f),
                TextAnchor.MiddleRight, true, true);
            _hullCountText.rectTransform.SetAnchors(0.60f, 0.50f, 0.915f, 0.86f);

            var track = UiKit.CreateSkinPanel("DreadTrack", leftBox.transform, "UI/ui_bar_track", Color.white, true);
            track.raycastTarget = false;
            track.rectTransform.SetAnchors(0.085f, 0.15f, 0.915f, 0.47f);
            _dreadBarFill = UiKit.CreateSkinPanel("Fill", track.transform, "UI/ui_bar_fill_green", new Color(0.24f, 0.88f, 0.68f, 1f), true);
            _dreadBarFill.raycastTarget = false;
            _dreadBarFill.rectTransform.SetAnchors(0.01f, 0.08f, 0.10f, 0.92f);
            _dreadText = UiKit.CreateText("DreadTxt", track.transform, "海面平静 · 怨气 0%", 24, Color.white,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_dreadText.rectTransform);

            // 右上（位于微信胶囊安全区下方）：铆钉航海估值牌
            var valBox = UiKit.CreateSkinPanel("ValStatus", _safeTopHud, "UI/ui_hud_dark_plate", Color.white, true);
            valBox.raycastTarget = false;
            valBox.rectTransform.SetAnchors(0.548f, 0.00f, 0.975f, 1.00f);

            _haulValText = UiKit.CreateText("Val", valBox.transform, "舱内 ¥0", 29, new Color(1f, 0.90f, 0.42f),
                TextAnchor.MiddleCenter, true, true);
            _haulValText.rectTransform.SetAnchors(0.08f, 0.49f, 0.92f, 0.87f);

            _holdUsageText = UiKit.CreateText("Use", valBox.transform, "船舱 0/14 格", 24, new Color(0.78f, 0.95f, 1f),
                TextAnchor.MiddleCenter, false, true);
            _holdUsageText.rectTransform.SetAnchors(0.08f, 0.14f, 0.92f, 0.48f);

            // 常驻单行目标指令条（9-Slice 铆钉黄铜航海牌，内缩留白避开铆钉角，0 遮挡小雷达！）
            _missionStripBg = UiKit.CreateSkinPanel("MissionStrip", transform, "UI/ui_hud_dark_plate", Color.white, true);
            _missionStripBg.raycastTarget = false;
            _missionStripObj = _missionStripBg.gameObject;
            _missionStripText = UiKit.CreateText("Txt", _missionStripBg.transform, "点前方发光沉船（或拖动开船）立刻打捞！", 24,
                new Color(1f, 0.96f, 0.72f), TextAnchor.MiddleLeft, true, true);
            UiKit.Stretch(_missionStripText.rectTransform, 44f, 10f, 36f, 10f);

            // 动态突发事件横幅（9-Slice 猩红警报缎带）
            var ban = UiKit.CreateSkinPanel("EventBanner", transform, "UI/ui_banner_crimson", Color.white, true);
            ban.raycastTarget = false;
            ban.rectTransform.SetAnchors(0.04f, 0.805f, 0.96f, 0.855f);
            _bannerObj = ban.gameObject;
            _bannerText = UiKit.CreateText("Txt", ban.transform, "", 25, new Color(1f, 0.96f, 0.68f),
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_bannerText.rectTransform, 32f, 4f, 32f, 4f);
            _bannerObj.SetActive(false);
        }

        void BuildMiniRadar()
        {
            var root = UiKit.CreateRect("MiniRadar", transform);
            _radarRoot = root.gameObject;

            // 实体铆钉黄铜潜艇声呐仪表壳 + 暗翡翠蚀刻玻璃表盘（UI/ui_radar_bezel，零程序画圆！）
            var bg = UiKit.CreateImage("RadarBezel", root, UiKit.LoadArtSprite("UI/ui_radar_bezel"), Color.white);
            bg.preserveAspect = true;
            UiKit.Stretch(bg.rectTransform);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(OnClickAutoReturnHome);
            bg.gameObject.AddComponent<PressBounceFx>();

            // 表盘内旋转光学扫频光束（复用纯黑底提取体积光束，严控尺寸在玻璃面内）
            var sweep = UiKit.CreateImage("Sweep", root, UiKit.LoadArtSprite("Vfx/fx_searchlight_beam"), new Color(0.28f, 1f, 0.78f, 0.42f));
            sweep.raycastTarget = false;
            sweep.preserveAspect = false;
            _radarSweepRt = sweep.rectTransform;
            _radarSweepRt.anchorMin = new Vector2(0.5f, 0.5f);
            _radarSweepRt.anchorMax = new Vector2(0.5f, 0.5f);
            _radarSweepRt.pivot = new Vector2(0.5f, 0.08f);
            _radarSweepRt.sizeDelta = new Vector2(54f, 58f);
            _radarSweepRt.anchoredPosition = Vector2.zero;

            var blipSp = UiKit.LoadArtSprite("Vfx/fx_bubble_glow");
            var homeDot = UiKit.CreateImage("HomeDot", root, blipSp, new Color(0.32f, 1f, 0.60f, 1f));
            homeDot.raycastTarget = false;
            _radarHomeDot = homeDot.rectTransform;
            _radarHomeDot.sizeDelta = new Vector2(20f, 20f);

            var boatDot = UiKit.CreateImage("BoatDot", root, blipSp, new Color(1f, 0.98f, 0.88f, 1f));
            boatDot.raycastTarget = false;
            _radarBoatDot = boatDot.rectTransform;
            _radarBoatDot.sizeDelta = new Vector2(18f, 18f);

            var lblPill = UiKit.CreateSkinPanel("RadarLblPill", root, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            lblPill.raycastTarget = false;
            lblPill.rectTransform.anchorMin = new Vector2(-0.08f, -0.27f);
            lblPill.rectTransform.anchorMax = new Vector2(1.08f, 0.02f);
            lblPill.rectTransform.offsetMin = Vector2.zero;
            lblPill.rectTransform.offsetMax = Vector2.zero;

            var lbl = UiKit.CreateText("RadarLbl", lblPill.transform, "点雷达返航", 24, new Color(0.76f, 1f, 0.86f),
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(lbl.rectTransform, 6f, 2f, 6f, 2f);

            ApplyTopSafeLayout();
        }

        Button CreateSkillMedallion(string name, Vector2 anchorPos, float diaPx, string iconArtPath, string labelPillPath,
            string labelText, Color labelColor, Action onClick, out Image iconImg, out Image cdRing, out Text labelOut,
            bool showAdBadge = false, bool withPulseAura = false)
        {
            var rt = UiKit.CreateRect(name, transform);
            rt.anchorMin = anchorPos;
            rt.anchorMax = anchorPos;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(diaPx, diaPx);
            rt.anchoredPosition = Vector2.zero;

            if (withPulseAura)
            {
                var aura = UiKit.CreateImage("Aura", rt, UiKit.LoadArtSprite("Vfx/fx_wreck_glint"), new Color(1f, 0.84f, 0.34f, 0.72f));
                aura.raycastTarget = false;
                aura.rectTransform.sizeDelta = new Vector2(diaPx * 1.48f, diaPx * 1.48f);
                if (name == "SalvagePopBtn") _salvageAuraRt = aura.rectTransform;
                else if (name == "TurboBtn") _turboActiveGlow = aura;
            }

            iconImg = UiKit.CreateImage("Medallion", rt, UiKit.LoadArtSprite(iconArtPath), Color.white);
            iconImg.preserveAspect = true;
            UiKit.Stretch(iconImg.rectTransform);

            // 冷却环形进度弧（贴合圆章外缘，0 程序画圆！）
            cdRing = UiKit.CreateImage("CdRing", rt, UiKit.LoadArtSprite("UI/ui_dial_arc_track"), new Color(0.32f, 0.96f, 1f, 0.92f));
            cdRing.raycastTarget = false;
            cdRing.type = Image.Type.Filled;
            cdRing.fillMethod = Image.FillMethod.Radial360;
            cdRing.fillOrigin = (int)Image.Origin360.Top;
            cdRing.fillClockwise = false;
            cdRing.fillAmount = 0f;
            cdRing.rectTransform.sizeDelta = new Vector2(diaPx * 1.24f, diaPx * 1.24f);
            cdRing.gameObject.SetActive(false);

            if (showAdBadge)
            {
                var adIc = UiKit.CreateImage("AdIcon", rt, UiKit.LoadArtSprite("UI/Studio/Ad/icon_ad_video_gold"), Color.white);
                adIc.raycastTarget = false;
                adIc.preserveAspect = true;
                adIc.rectTransform.anchorMin = new Vector2(0.68f, 0.68f);
                adIc.rectTransform.anchorMax = new Vector2(1.04f, 1.04f);
                adIc.rectTransform.offsetMin = Vector2.zero;
                adIc.rectTransform.offsetMax = Vector2.zero;
            }

            // 底座珐琅铭牌胶囊（清晰标出技能功能与实时冷却）
            var pill = UiKit.CreateSkinPanel("LblPill", rt, labelPillPath, Color.white, true);
            pill.raycastTarget = false;
            pill.rectTransform.anchorMin = new Vector2(-0.10f, -0.18f);
            pill.rectTransform.anchorMax = new Vector2(1.10f, 0.14f);
            pill.rectTransform.offsetMin = Vector2.zero;
            pill.rectTransform.offsetMax = Vector2.zero;

            labelOut = UiKit.CreateText("Txt", pill.transform, labelText, 24, labelColor, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(labelOut.rectTransform, 8f, 2f, 8f, 2f);

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = iconImg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                PlatformService.VibrateLight();
                onClick?.Invoke();
            });
            rt.gameObject.AddComponent<PressBounceFx>();
            return btn;
        }

        void BuildBottomActionCluster()
        {
            // 左下：实体宝箱黄铜船舱圆章 + 上方皇紫望远镜大红雷达(IAA #3)
            _cargoToggleBtn = CreateSkillMedallion("CargoBtn", new Vector2(0.138f, 0.098f), 146f,
                "UI/skill_cargo", "UI/Studio/Pills/pill_obsidian", "船舱 0/14", new Color(0.92f, 0.98f, 1f),
                OnClickOpenCargo, out _, out _, out _cargoToggleText);

            _radarAdBtn = CreateSkillMedallion("RadarAdBtn", new Vector2(0.138f, 0.212f), 124f,
                "UI/ui_radar_ad_medal", "UI/Studio/Pills/pill_gold", "大红雷达", new Color(1f, 0.98f, 0.88f),
                OnClickRadarAd, out _, out _, out _, showAdBadge: true);

            // 右下：人体工学拇指扇形双主动技 ——【涡轮加速】(烈焰螺旋桨大章) +【声呐震怪】(翡翠声呐仪)
            _turboBtn = CreateSkillMedallion("TurboBtn", new Vector2(0.858f, 0.100f), 156f,
                "UI/skill_turbo", "UI/Studio/Pills/pill_crimson", "涡轮加速", new Color(1f, 0.96f, 0.84f),
                OnClickTurboDash, out _turboIconImg, out _turboCdRing, out _turboBtnText, withPulseAura: true);
            if (_turboActiveGlow != null) _turboActiveGlow.gameObject.SetActive(false);

            _sonarBtn = CreateSkillMedallion("SonarBtn", new Vector2(0.858f, 0.218f), 142f,
                "UI/skill_sonar", "UI/Studio/Pills/pill_jade", "声呐震怪", new Color(0.92f, 1f, 0.94f),
                OnClickSonarPulse, out _sonarIconImg, out _sonarCdRing, out _sonarBtnText);

            // 正下方大号镀金锚钩圆章「立刻打捞」（靠近沉船时伴随金芒耀出！）
            _salvagePopBtn = CreateSkillMedallion("SalvagePopBtn", new Vector2(0.500f, 0.142f), 170f,
                "UI/skill_salvage", "UI/Studio/Pills/pill_gold", "立刻打捞", new Color(1f, 0.98f, 0.84f),
                OnClickStartNearbySalvage, out _, out _, out _salvagePopText, withPulseAura: true);
            _salvagePopBtn.gameObject.SetActive(false);
        }

        void BuildSalvageDialOverlay()
        {
            var ov = UiKit.CreatePanel("SalvageDialOverlay", transform, new Color(0.02f, 0.06f, 0.10f, 0.28f), false);
            UiKit.Stretch(ov.rectTransform);
            var tapFull = ov.gameObject.AddComponent<Button>();
            tapFull.targetGraphic = ov;
            tapFull.onClick.AddListener(OnTapSalvageDial);
            _dialOverlay = ov.gameObject;

            // 9-Slice 铆钉暗铁镶金铜打捞仪底盒（紧凑黄金比例，突出大尺寸黄铜表盘！）
            var panel = UiKit.CreateSkinPanel("DialCard", ov.transform, "UI/ui_hud_dark_plate", Color.white, true);
            panel.raycastTarget = false;
            panel.rectTransform.SetAnchors(0.06f, 0.068f, 0.94f, 0.548f);

            _dialTitleText = UiKit.CreateText("Title", panel.transform, "沉船打捞 · 指针进金区瞬间点击暴击！", 28,
                new Color(1f, 0.92f, 0.48f), TextAnchor.MiddleCenter, true, true);
            _dialTitleText.rectTransform.SetAnchors(0.06f, 0.855f, 0.94f, 0.945f);

            _dialCenterRt = UiKit.CreateRect("DialCenter", panel.transform);
            _dialCenterRt.anchorMin = new Vector2(0.5f, 0.515f);
            _dialCenterRt.anchorMax = new Vector2(0.5f, 0.515f);
            _dialCenterRt.sizeDelta = new Vector2(490f, 490f);

            // 深海暗翡翠蚀刻底玻璃盘
            var glassBg = UiKit.CreateImage("DialGlassFace", _dialCenterRt, UiKit.LoadArtSprite("UI/ui_radar_bezel"), new Color(0.62f, 0.72f, 0.78f, 0.98f));
            glassBg.raycastTarget = false;
            glassBg.preserveAspect = true;
            glassBg.rectTransform.sizeDelta = new Vector2(452f, 452f);

            // 凹槽暗珐琅轨道底环
            var trackBg = UiKit.CreateImage("TrackGroove", _dialCenterRt, UiKit.LoadArtSprite("UI/ui_dial_arc_track"), new Color(0.05f, 0.10f, 0.15f, 0.92f));
            trackBg.raycastTarget = false;
            trackBg.rectTransform.sizeDelta = new Vector2(476f, 476f);

            // 实体烘焙高光珐琅区间弧（绿/金暴击/红礁）
            _dialGood1Arc = CreateRadialArc("Good1", _dialCenterRt, new Color(0.20f, 0.94f, 0.58f, 1f), 476f);
            _dialGood2Arc = CreateRadialArc("Good2", _dialCenterRt, new Color(0.20f, 0.94f, 0.58f, 1f), 476f);
            _dialSnagArc = CreateRadialArc("Snag", _dialCenterRt, new Color(0.96f, 0.22f, 0.18f, 1f), 476f);
            _dialCritArc = CreateRadialArc("Crit", _dialCenterRt, new Color(1f, 0.90f, 0.22f, 1f), 476f);

            // 内圈青光起钩进度弧
            _dialProgressArc = CreateRadialArc("ProgressArc", _dialCenterRt, new Color(0.36f, 0.98f, 1f, 0.94f), 342f);

            // 外层实体做旧黄铜绞索刻度表圈（UI/ui_salvage_dial_frame 罩在轨道正上方！）
            var outerBezel = UiKit.CreateImage("OuterBrassBezel", _dialCenterRt, UiKit.LoadArtSprite("UI/ui_salvage_dial_frame"), Color.white);
            outerBezel.raycastTarget = false;
            outerBezel.preserveAspect = true;
            outerBezel.rectTransform.sizeDelta = new Vector2(510f, 510f);

            // 实体镶红宝石黄铜罗盘指针置于内盖之下、轨道之上：指针由中央黄铜盖向外扫过珐琅弧，100% 零遮挡“0%”数字！
            _dialNeedleRt = UiKit.CreateRect("NeedlePivot", _dialCenterRt);
            _dialNeedleRt.sizeDelta = Vector2.zero;
            var needleImg = UiKit.CreateImage("NeedleArt", _dialNeedleRt, UiKit.LoadArtSprite("UI/ui_dial_needle"), Color.white);
            needleImg.raycastTarget = false;
            needleImg.preserveAspect = true;
            needleImg.rectTransform.pivot = new Vector2(0.5f, 0.08f);
            needleImg.rectTransform.sizeDelta = new Vector2(52f, 224f);
            needleImg.rectTransform.anchoredPosition = Vector2.zero;

            // 中心黄铜铭牌圆盘盖（进金区瞬间同步爆金！稳盖指针底座）
            _dialCoreDisc = UiKit.CreateImage("CoreDisc", _dialCenterRt, UiKit.LoadArtSprite("UI/ui_radar_bezel"), new Color(0.55f, 0.64f, 0.72f, 0.98f));
            _dialCoreDisc.raycastTarget = false;
            _dialCoreDisc.preserveAspect = true;
            _dialCoreDisc.rectTransform.sizeDelta = new Vector2(228f, 228f);

            var innerBrassRing = UiKit.CreateImage("InnerBrassRing", _dialCenterRt, UiKit.LoadArtSprite("UI/ui_salvage_dial_frame"), new Color(1f, 0.94f, 0.84f, 0.98f));
            innerBrassRing.raycastTarget = false;
            innerBrassRing.preserveAspect = true;
            innerBrassRing.rectTransform.sizeDelta = new Vector2(246f, 246f);

            _dialPctText = UiKit.CreateText("Pct", _dialCenterRt, "0%", 54, Color.white, TextAnchor.MiddleCenter, true, true);
            _dialPctText.rectTransform.sizeDelta = new Vector2(210f, 84f);
            _dialPctText.rectTransform.anchoredPosition = new Vector2(0f, 18f);

            _dialTapCueText = UiKit.CreateText("TapLbl", _dialCenterRt, "点击全屏停针", 25, new Color(1f, 0.94f, 0.56f),
                TextAnchor.MiddleCenter, true, true);
            _dialTapCueText.rectTransform.sizeDelta = new Vector2(210f, 44f);
            _dialTapCueText.rectTransform.anchoredPosition = new Vector2(0f, -44f);

            _dialSubText = UiKit.CreateText("Sub", panel.transform, "绿区 +36%  ·  金区暴击 +56% 提档大红  ·  避开红礁", 24,
                new Color(0.84f, 0.95f, 1f), TextAnchor.MiddleCenter, false, true);
            _dialSubText.rectTransform.SetAnchors(0.06f, 0.125f, 0.94f, 0.190f);

            var cancelBtn = UiKit.CreateSkinButton("CancelSalvage", panel.transform, "UI/ui_btn_coral", "放弃打捞（躲怪）",
                Color.white, 26, () =>
                {
                    _sim?.CancelSalvage();
                    SyncOverlayVisibility();
                });
            cancelBtn.GetComponent<RectTransform>().SetAnchors(0.27f, 0.042f, 0.73f, 0.118f);

            _dialOverlay.SetActive(false);
        }

        Image CreateRadialArc(string name, Transform parent, Color col, float sizePx)
        {
            var img = UiKit.CreateImage(name, parent, UiKit.LoadArtSprite("UI/ui_dial_arc_track"), col);
            img.raycastTarget = false;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Top;
            img.fillClockwise = true;
            img.rectTransform.sizeDelta = new Vector2(sizePx, sizePx);
            return img;
        }

        void BuildCargoHoldDrawer()
        {
            var drawer = UiKit.CreateSkinPanel("CargoHoldDrawer", transform, "UI/ui_hud_dark_plate", Color.white, true);
            drawer.rectTransform.SetAnchors(0.015f, 0.032f, 0.985f, 0.682f);
            _cargoDrawer = drawer.gameObject;

            _cargoTitleText = UiKit.CreateText("Title", drawer.transform, "摸金船舱 · 拖拽拼格 / 点空格直塞", 26,
                new Color(1f, 0.90f, 0.50f), TextAnchor.MiddleLeft, true, true);
            _cargoTitleText.rectTransform.SetAnchors(0.055f, 0.905f, 0.68f, 0.958f);

            _cargoValHeaderText = UiKit.CreateText("Val", drawer.transform, "估值 ¥0", 28,
                new Color(0.54f, 1f, 0.72f), TextAnchor.MiddleRight, true, true);
            _cargoValHeaderText.rectTransform.SetAnchors(0.68f, 0.905f, 0.945f, 0.958f);

            // 待入舱新宝物浮台（9-Slice 暖古铜铆钉展示台）
            var stg = UiKit.CreateSkinPanel("StagingCard", drawer.transform, "UI/ui_hud_dark_plate", new Color(1f, 0.93f, 0.82f, 1f), true);
            stg.rectTransform.SetAnchors(0.050f, 0.758f, 0.950f, 0.902f);
            _stagingCardObj = stg.gameObject;

            var stgDrag = stg.gameObject.AddComponent<LootDragHandle>();
            stgDrag.InitPending(this);

            _stagingIcon = UiKit.CreateImage("Icon", stg.transform, null);
            _stagingIcon.raycastTarget = false;
            _stagingIcon.rectTransform.SetAnchors(0.03f, 0.10f, 0.165f, 0.90f);

            _stagingNameText = UiKit.CreateText("Name", stg.transform, "", 27, new Color(1f, 0.94f, 0.62f),
                TextAnchor.MiddleLeft, true, true);
            _stagingNameText.rectTransform.SetAnchors(0.175f, 0.50f, 0.54f, 0.92f);

            _stagingInfoText = UiKit.CreateText("Info", stg.transform, "", 24, new Color(0.86f, 0.96f, 1f),
                TextAnchor.MiddleLeft, false, true);
            _stagingInfoText.rectTransform.SetAnchors(0.175f, 0.10f, 0.54f, 0.50f);

            _stagingShapePreview = UiKit.CreateRect("ShapeMini", stg.transform);
            _stagingShapePreview.SetAnchors(0.54f, 0.14f, 0.655f, 0.86f);

            _rotatePendingBtn = UiKit.CreateSkinButton("RotBtn", stg.transform, "UI/ui_btn_ocean", "旋转",
                Color.white, 24, () =>
                {
                    _pendingRotation = (_pendingRotation + 1) % 4;
                    AudioManager.Instance?.PlaySfx("sfx_grid_rotate", 0.88f);
                    RefreshCargoDrawer();
                });
            _rotatePendingBtn.GetComponent<RectTransform>().SetAnchors(0.665f, 0.51f, 0.815f, 0.90f);

            _discardPendingBtn = UiKit.CreateSkinButton("DiscBtn", stg.transform, "UI/ui_btn_coral", "扔海里",
                Color.white, 24, () =>
                {
                    _sim?.DiscardPendingLoot();
                    AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.72f);
                    RefreshCargoDrawer();
                });
            _discardPendingBtn.GetComponent<RectTransform>().SetAnchors(0.825f, 0.51f, 0.97f, 0.90f);

            _autoFitBtn = UiKit.CreateSkinButton("AutoFitBtn", stg.transform, "UI/ui_btn_jade", "一键装入船舱",
                Color.white, 25, OnClickAutoFitPending);
            _autoFitBtn.GetComponent<RectTransform>().SetAnchors(0.665f, 0.09f, 0.97f, 0.48f);

            // 已选中舱内宝物的清晰操控条（9-Slice 钢青铆钉牌）
            var selBar = UiKit.CreateSkinPanel("SelectedBar", drawer.transform, "UI/ui_hud_dark_plate", new Color(0.84f, 0.96f, 1f, 1f), true);
            selBar.rectTransform.SetAnchors(0.050f, 0.684f, 0.950f, 0.752f);
            _selectedBarObj = selBar.gameObject;

            _selectedBarText = UiKit.CreateText("Txt", selBar.transform, "", 24, new Color(1f, 0.96f, 0.72f),
                TextAnchor.MiddleLeft, true, true);
            _selectedBarText.rectTransform.SetAnchors(0.06f, 0.12f, 0.56f, 0.88f);

            var selRotBtn = UiKit.CreateSkinButton("SelRot", selBar.transform, "UI/ui_btn_ocean", "旋转 90°",
                Color.white, 24, OnClickRotateSelected);
            selRotBtn.GetComponent<RectTransform>().SetAnchors(0.57f, 0.14f, 0.755f, 0.86f);

            var selDropBtn = UiKit.CreateSkinButton("SelDrop", selBar.transform, "UI/ui_btn_coral", "扔海里腾格",
                Color.white, 24, OnClickJettisonSelected);
            selDropBtn.GetComponent<RectTransform>().SetAnchors(0.765f, 0.14f, 0.945f, 0.86f);
            _selectedBarObj.SetActive(false);

            // 舱内实时指点条
            _cargoCoachText = UiKit.CreateText("CoachTxt", drawer.transform, "", 24, new Color(0.76f, 0.96f, 1f),
                TextAnchor.MiddleCenter, true, true);
            _cargoCoachText.rectTransform.SetAnchors(0.055f, 0.684f, 0.945f, 0.752f);

            // 中央实木橡木船舱格盘容器
            _gridBoardRt = UiKit.CreateRect("GridBoard", drawer.transform);
            _gridBoardRt.anchorMin = new Vector2(0.5f, 0.402f);
            _gridBoardRt.anchorMax = new Vector2(0.5f, 0.402f);
            _gridBoardRt.sizeDelta = new Vector2(620f, 500f);

            // 底部控制行：应急吊篮 +4 格 (IAA #1) + 确认收舱继续出海
            _basketAdBtn = UiKit.CreateAdButton("BasketAdBtn", drawer.transform, "应急吊篮(+4格)", true, 26, OnClickBasketAd);
            _basketAdBtn.GetComponent<RectTransform>().SetAnchors(0.055f, 0.042f, 0.49f, 0.120f);

            var doneBtn = UiKit.CreateSkinButton("DoneCargoBtn", drawer.transform, "UI/ui_btn_jade", "收舱 · 继续航行",
                Color.white, 28, OnClickCloseCargo);
            doneBtn.GetComponent<RectTransform>().SetAnchors(0.51f, 0.042f, 0.945f, 0.120f);

            // 悬浮拖拽幽灵件（+110px 位于手指上方 + 光学辉光衬底，绝不遮挡目标格子！）
            _dragGhostRt = UiKit.CreateRect("DragGhost", drawer.transform);
            _dragGhostRt.sizeDelta = new Vector2(180f, 180f);
            var ghostBg = UiKit.CreateImage("GhostAura", _dragGhostRt, UiKit.LoadArtSprite("Vfx/fx_wreck_glint"), new Color(1f, 0.90f, 0.46f, 0.55f));
            ghostBg.raycastTarget = false;
            UiKit.Stretch(ghostBg.rectTransform);
            _dragGhostIcon = UiKit.CreateImage("GhostIc", _dragGhostRt, null);
            _dragGhostIcon.raycastTarget = false;
            UiKit.Stretch(_dragGhostIcon.rectTransform, 10f, 10f, 10f, 10f);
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
            float hudBottom = 1f - topFrac - 0.078f;
            _safeTopHud.SetAnchors(0f, hudBottom, 1f, 1f - topFrac);

            if (_missionStripBg != null)
                _missionStripBg.rectTransform.SetAnchors(0.025f, hudBottom - 0.054f, 0.775f, hudBottom - 0.006f);
            if (_bannerObj != null)
                _bannerObj.GetComponent<RectTransform>().SetAnchors(0.04f, hudBottom - 0.056f, 0.96f, hudBottom - 0.004f);

            if (_radarRoot != null)
            {
                var rrt = _radarRoot.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0.880f, hudBottom - 0.062f);
                rrt.anchorMax = new Vector2(0.880f, hudBottom - 0.062f);
                rrt.sizeDelta = new Vector2(162f, 162f);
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

            var beamSp = UiKit.LoadArtSprite("Vfx/fx_searchlight_beam");
            var glintSp = UiKit.LoadArtSprite("Vfx/fx_wreck_glint");
            var miasmaSp = UiKit.LoadArtSprite("Vfx/fx_kraken_miasma");
            var sonarSp = UiKit.LoadArtSprite("Vfx/fx_sonar_wave");
            var blipSp = UiKit.LoadArtSprite("Vfx/fx_bubble_glow");
            var reefASp = UiKit.LoadArtSprite("Sprites/sea_reef_a");
            var reefBSp = UiKit.LoadArtSprite("Sprites/sea_reef_b");

            // 灯塔安全区（无圈光学绿金灯晕 + 实体旋转体积探照灯束 + 翡翠铭牌，0 绿圈程序画图！）
            var safeAura = UiKit.CreateImage("LighthouseSafeAura", _reefLayer, glintSp, new Color(0.36f, 1f, 0.72f, 0.42f));
            safeAura.raycastTarget = false;
            safeAura.rectTransform.sizeDelta = new Vector2(VoyageSim.LighthouseSafeRadius * 2.15f, VoyageSim.LighthouseSafeRadius * 2.15f);
            safeAura.rectTransform.anchoredPosition = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY);
            _lighthouseBeaconRt = safeAura.rectTransform;

            var lhBeam = UiKit.CreateImage("LighthouseSweep", _reefLayer, beamSp, new Color(0.82f, 1f, 0.80f, 0.56f));
            lhBeam.raycastTarget = false;
            lhBeam.preserveAspect = false;
            _lighthouseBeamRt = lhBeam.rectTransform;
            _lighthouseBeamRt.pivot = new Vector2(0.5f, 0.08f);
            _lighthouseBeamRt.sizeDelta = new Vector2(380f, 520f);
            _lighthouseBeamRt.anchoredPosition = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY + 52f);

            var lh = UiKit.CreateImage("Lighthouse", _reefLayer, UiKit.LoadArtSprite("Sprites/sea_lighthouse"));
            lh.raycastTarget = false;
            _lighthouseRt = lh.rectTransform;
            _lighthouseRt.sizeDelta = new Vector2(192f, 242f);
            _lighthouseRt.anchoredPosition = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY - 6f);

            var lhPill = UiKit.CreateSkinPanel("LhLblPill", _lighthouseRt, "UI/Studio/Pills/pill_jade", Color.white, true);
            lhPill.raycastTarget = false;
            lhPill.rectTransform.sizeDelta = new Vector2(228f, 44f);
            lhPill.rectTransform.anchoredPosition = new Vector2(0f, -124f);
            var lhLbl = UiKit.CreateText("LhLbl", lhPill.transform, "安全撤离灯塔", 24, new Color(0.94f, 1f, 0.94f),
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(lhLbl.rectTransform, 8f, 2f, 8f, 2f);
            _lighthouseLblObj = lhPill.gameObject;

            // 手绘实景暗黑玄武岩礁石（sea_reef_a / sea_reef_b 自带浪花白沫，0 灰块程序画图！）
            for (int i = 0; i < _sim.Reefs.Count; i++)
            {
                var rf = _sim.Reefs[i];
                var rock = UiKit.CreateImage("Reef_" + i, _reefLayer, (i % 2 == 0) ? reefASp : reefBSp, Color.white);
                rock.raycastTarget = false;
                rock.preserveAspect = true;
                rock.rectTransform.sizeDelta = new Vector2(rf.Radius * 2.55f, rf.Radius * 2.35f);
                rock.rectTransform.anchoredPosition = new Vector2(rf.X, rf.Y);
                rock.rectTransform.localScale = new Vector3((i % 3 == 0) ? -1f : 1f, 1f, 1f);
            }

            SyncWreckNodes();

            // 克苏鲁海怪（无圈猩红深渊暗潮漩涡 + 声呐晕眩光波，0 程序红圈！）
            for (int i = 0; i < _sim.Krakens.Count; i++)
            {
                var k = _sim.Krakens[i];
                var root = UiKit.CreateRect("Kraken_" + k.Id, _krakenLayer);
                root.sizeDelta = new Vector2(196f, 196f);

                var miasma = UiKit.CreateImage("Miasma", root, miasmaSp, new Color(1f, 0.24f, 0.24f, 0.78f));
                miasma.raycastTarget = false;
                miasma.rectTransform.sizeDelta = new Vector2(252f, 252f);

                var stunWave = UiKit.CreateImage("StunWave", root, sonarSp, new Color(0.36f, 0.98f, 1f, 0.85f));
                stunWave.raycastTarget = false;
                stunWave.rectTransform.sizeDelta = new Vector2(204f, 204f);
                stunWave.gameObject.SetActive(false);

                var body = UiKit.CreateImage("Body", root, UiKit.LoadArtSprite("Sprites/sea_kraken"));
                body.raycastTarget = false;
                body.rectTransform.sizeDelta = new Vector2(174f, 168f);

                var stun = UiKit.CreateText("Stun", root, "声呐晕眩!", 25, new Color(0.45f, 0.98f, 1f),
                    TextAnchor.MiddleCenter, true, true);
                stun.rectTransform.anchoredPosition = new Vector2(0f, 100f);
                stun.rectTransform.sizeDelta = new Vector2(190f, 40f);
                stun.gameObject.SetActive(false);

                root.gameObject.SetActive(false);
                _krakenVisuals.Add(new KrakenVisual { Root = root, Body = body, MiasmaSwirl = miasma, StunWave = stunWave, StunTag = stun });

                var rdot = UiKit.CreateImage("RKraken_" + i, _radarRoot.transform, blipSp, new Color(1f, 0.22f, 0.20f, 1f));
                rdot.raycastTarget = false;
                rdot.rectTransform.sizeDelta = new Vector2(18f, 18f);
                rdot.gameObject.SetActive(false);
                _radarKrakenDots.Add(rdot);
            }
        }

        void SyncWreckNodes()
        {
            var glintSp = UiKit.LoadArtSprite("Vfx/fx_wreck_glint");
            var starSp = UiKit.LoadArtSprite("Vfx/fx_starburst");
            var blipSp = UiKit.LoadArtSprite("Vfx/fx_bubble_glow");

            for (int i = 0; i < _sim.Wrecks.Count; i++)
            {
                var w = _sim.Wrecks[i];
                if (!_wreckVisuals.TryGetValue(w.Id, out var vis))
                {
                    var root = UiKit.CreateRect("Wreck_" + w.Id, _wreckLayer);
                    root.sizeDelta = new Vector2(190f, 190f);
                    root.anchoredPosition = new Vector2(w.X, w.Y);

                    Color haloCol = GetWreckBeaconColor(w);
                    // 无圈光学旋转水底藏宝辉光（Vfx/fx_wreck_glint，彻底消灭硬描边彩圈！）
                    var halo = UiKit.CreateImage("Halo", root, glintSp, new Color(haloCol.r, haloCol.g, haloCol.b, 0.78f));
                    halo.raycastTarget = false;
                    halo.rectTransform.sizeDelta = new Vector2(226f, 226f);

                    // 选中航点时闪烁星芒（仅锁定该沉船时亮起）
                    var targetGlint = UiKit.CreateImage("TargetGlint", root, starSp, new Color(1f, 0.92f, 0.46f, 0.90f));
                    targetGlint.raycastTarget = false;
                    targetGlint.rectTransform.sizeDelta = new Vector2(198f, 198f);
                    targetGlint.gameObject.SetActive(false);

                    var sp = UiKit.CreateImage("Ship", root, UiKit.LoadArtSprite("Sprites/sea_shipwreck"));
                    sp.raycastTarget = false;
                    sp.rectTransform.sizeDelta = new Vector2(158f, 150f);

                    string tagStr = w.IsLockedChestWreck ? "点我打捞·秘箱" :
                        (w.Tier == LootRarity.Mythic ? "传世大红沉船!" :
                        (w.Tier == LootRarity.Epic ? "珍奇沉船" : "古物沉船"));
                    string pillArt = w.Tier == LootRarity.Mythic ? "UI/Studio/Pills/pill_crimson"
                        : ((w.Tier == LootRarity.Epic || w.IsLockedChestWreck) ? "UI/Studio/Pills/pill_gold" : "UI/Studio/Pills/pill_obsidian");

                    var tagPill = UiKit.CreateSkinPanel("TagPill", root, pillArt, Color.white, true);
                    tagPill.raycastTarget = false;
                    tagPill.rectTransform.anchoredPosition = new Vector2(0f, 94f);
                    tagPill.rectTransform.sizeDelta = new Vector2(210f, 42f);

                    var tag = UiKit.CreateText("Tag", tagPill.transform, tagStr, 24,
                        w.Tier == LootRarity.Mythic ? new Color(1f, 0.96f, 0.68f) : Color.white,
                        TextAnchor.MiddleCenter, true, true);
                    UiKit.Stretch(tag.rectTransform, 10f, 2f, 10f, 2f);

                    vis = new WreckVisual { Root = root, BeaconHalo = halo, TargetGlint = targetGlint, ShipSprite = sp, TagBadge = tagPill.gameObject, TagText = tag };
                    _wreckVisuals[w.Id] = vis;

                    // 同步创建小雷达发光标点
                    var rdot = UiKit.CreateImage("RWreck_" + w.Id, _radarRoot.transform, blipSp, haloCol);
                    rdot.raycastTarget = false;
                    rdot.rectTransform.sizeDelta = new Vector2(w.Tier == LootRarity.Mythic ? 17f : 13f, w.Tier == LootRarity.Mythic ? 17f : 13f);
                    _radarWreckDots[w.Id] = rdot;
                }

                bool visOn = w.Revealed && !w.Salvaged;
                vis.Root.gameObject.SetActive(visOn);
                if (visOn)
                {
                    bool targeted = _navTargetWreckId == w.Id;
                    float pulse = (targeted ? 1.08f : 0.92f) + 0.14f * Mathf.Sin(Time.unscaledTime * 3.6f + w.PulseSeed);
                    vis.BeaconHalo.rectTransform.localScale = Vector3.one * pulse;
                    vis.BeaconHalo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 24f + w.PulseSeed * 40f) % 360f);
                    vis.TargetGlint.gameObject.SetActive(targeted);
                    if (targeted) vis.TargetGlint.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(Time.unscaledTime * 48f) % 360f);

                    Vector2 rel = new Vector2(w.X, w.Y) - _camWorldPos;
                    bool tagSafe = Mathf.Abs(rel.x) < 330f && rel.y > -640f && rel.y < 540f && _sim.Phase == VoyagePhase.Sailing;
                    vis.TagBadge.SetActive(tagSafe);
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
                    _winchCableRt.sizeDelta = new Vector2(22f, Mathf.Max(36f, diff.magnitude));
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
                float s = 0.96f + 0.06f * Mathf.Sin(Time.unscaledTime * 2.8f);
                _lighthouseBeaconRt.localScale = Vector3.one * s;
                _lighthouseBeaconRt.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 14f) % 360f);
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
                vis.MiasmaSwirl.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(Time.unscaledTime * (k.IsAbyssalFrenzy ? 62f : 32f)) % 360f);
                vis.MiasmaSwirl.color = k.StunTimer > 0f
                    ? new Color(0.32f, 0.94f, 1f, 0.56f)
                    : new Color(1f, 0.24f, 0.22f, 0.62f + 0.26f * Mathf.Sin(Time.unscaledTime * 6.5f));
                vis.StunWave.gameObject.SetActive(k.StunTimer > 0f);
                if (k.StunTimer > 0f)
                    vis.StunWave.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 95f) % 360f);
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
                float s = 0.88f + 0.18f * Mathf.Sin(Time.unscaledTime * 5.2f);
                _waypointMarkerRt.localScale = Vector3.one * s;
                _waypointMarkerRt.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 52f) % 360f);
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
                _dialCoreDisc.color = new Color(1f, 0.84f, 0.34f, 0.98f);
                _dialTapCueText.text = "暴击金区！点！";
                _dialTapCueText.color = new Color(1f, 0.96f, 0.42f);
            }
            else if (inGood)
            {
                _dialCoreDisc.color = new Color(0.42f, 0.92f, 0.68f, 0.98f);
                _dialTapCueText.text = "好时机！点我！";
                _dialTapCueText.color = new Color(0.68f, 1f, 0.80f);
            }
            else if (inSnag)
            {
                _dialCoreDisc.color = new Color(0.92f, 0.34f, 0.30f, 0.98f);
                _dialTapCueText.text = "避开红礁！";
                _dialTapCueText.color = new Color(1f, 0.56f, 0.52f);
            }
            else
            {
                _dialCoreDisc.color = new Color(0.55f, 0.64f, 0.72f, 0.98f);
                _dialTapCueText.text = "等待进区点击";
                _dialTapCueText.color = new Color(0.84f, 0.92f, 0.96f);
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
                    ? (_sim.HullHp <= 1 ? new Color(1f, 0.44f, 0.36f, 1f) : Color.white)
                    : new Color(0.28f, 0.32f, 0.36f, 0.48f);
            }
            _hullCountText.text = $"耐久 {_sim.HullHp}/{_sim.MaxHullHp}";
            _hullCountText.color = _sim.HullHp <= 1 ? new Color(1f, 0.38f, 0.30f) : new Color(0.76f, 1f, 0.86f);

            float d01 = Mathf.Clamp01(_sim.Dread / 100f);
            _dreadBarFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.06f, d01 * 0.99f), 0.92f);
            _dreadBarFill.color = d01 >= 0.75f
                ? new Color(1f, 0.24f, 0.22f)
                : (d01 >= 0.42f ? new Color(1f, 0.70f, 0.22f) : new Color(0.28f, 0.92f, 0.72f));
            string stateWord = d01 >= 0.78f ? "海怪猎杀" : (d01 >= 0.42f ? "暗潮涌动" : "海面平静");
            _dreadText.text = $"{stateWord} · 怨气 {Mathf.RoundToInt(_sim.Dread)}%";

            int val = _sim.Hold.ComputeTotalEstimatedValue();
            _haulValText.text = $"舱内 ¥{val:N0}";
            _holdUsageText.text = $"船舱 {_sim.Hold.GetOccupiedLootCells()}/{_sim.Hold.GetTotalUsableCells()} 格";

            // 常驻单行目标指令条（保留铆钉黄铜底纹质感，轻微染色区分紧急程度）
            bool showMission = _sim.Phase == VoyagePhase.Sailing;
            _missionStripObj.SetActive(showMission);
            if (showMission)
            {
                if (_sim.ExtractCharge > 0.02f)
                {
                    _missionStripBg.color = new Color(0.76f, 1f, 0.86f, 1f);
                    _missionStripText.text = $"灯塔撤离中 {Mathf.RoundToInt(_sim.ExtractCharge * 100)}% · 稳住船身立即回港卖钱！";
                }
                else if (_sim.Dread >= 42f)
                {
                    _missionStripBg.color = new Color(1f, 0.66f, 0.64f, 1f);
                    _missionStripText.text = "海怪苏醒追击！点【声呐震怪】+【点右上雷达】冲回灯塔！";
                }
                else if (_sim.NearbyWreckId >= 0)
                {
                    _missionStripBg.color = new Color(1f, 0.92f, 0.72f, 1f);
                    _missionStripText.text = "已抵沉船！点下方金锚【立刻打捞】踩金区爆大红！";
                }
                else if (_sim.Hold.Items.Count == 0)
                {
                    _missionStripBg.color = Color.white;
                    _missionStripText.text = "点前方发光沉船（或拖动开船），靠近后立刻打捞！";
                }
                else if (_sim.Hold.GetFreeCellCount() <= 3)
                {
                    _missionStripBg.color = new Color(0.78f, 1f, 0.88f, 1f);
                    _missionStripText.text = $"满载 ¥{val:N0}！点右上绿雷达一键返航灯塔落袋为安！";
                }
                else
                {
                    _missionStripBg.color = Color.white;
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

            bool sonarReady = _sim.SonarCooldown <= 0.01f;
            _sonarBtn.interactable = sonarReady;
            _sonarBtnText.text = sonarReady ? "声呐震怪" : $"冷却 {_sim.SonarCooldown:0.0}s";
            if (_sonarIconImg != null) _sonarIconImg.color = sonarReady ? Color.white : new Color(0.50f, 0.56f, 0.60f, 0.92f);
            if (_sonarCdRing != null)
            {
                _sonarCdRing.gameObject.SetActive(!sonarReady);
                if (!sonarReady) _sonarCdRing.fillAmount = Mathf.Clamp01(_sim.SonarCooldown / 9.5f);
            }

            bool turboActive = _sim.TurboTimer > 0.01f;
            bool turboReady = _sim.TurboCooldown <= 0.01f;
            _turboBtn.interactable = turboReady;
            _turboBtnText.text = turboActive ? "疾驰中!" : (turboReady ? "涡轮加速" : $"冷却 {_sim.TurboCooldown:0.0}s");
            if (_turboIconImg != null)
                _turboIconImg.color = (turboReady || turboActive) ? Color.white : new Color(0.50f, 0.54f, 0.58f, 0.92f);
            if (_turboCdRing != null)
            {
                _turboCdRing.gameObject.SetActive(!turboReady && !turboActive);
                if (!turboReady && !turboActive) _turboCdRing.fillAmount = Mathf.Clamp01(_sim.TurboCooldown / 7.5f);
            }
            if (_turboActiveGlow != null)
            {
                _turboActiveGlow.gameObject.SetActive(turboActive);
                if (turboActive)
                {
                    _turboActiveGlow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 110f) % 360f);
                    float ts = 1.0f + 0.14f * Mathf.Sin(Time.unscaledTime * 10f);
                    _turboActiveGlow.rectTransform.localScale = Vector3.one * ts;
                }
            }

            bool nearWreck = _sim.NearbyWreckId >= 0;
            _salvagePopBtn.gameObject.SetActive(nearWreck);
            if (nearWreck)
            {
                var w = _sim.FindWreck(_sim.NearbyWreckId);
                string lbl = w != null && w.Tier == LootRarity.Mythic
                    ? "打捞大红!"
                    : (w != null && w.IsLockedChestWreck ? "打捞秘箱!" : "立刻打捞");
                _salvagePopText.text = lbl;
                if (_salvageAuraRt != null)
                {
                    _salvageAuraRt.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 48f) % 360f);
                    float s = 0.94f + 0.12f * Mathf.Sin(Time.unscaledTime * 6.0f);
                    _salvageAuraRt.localScale = Vector3.one * s;
                }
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
            if (_steerInput.sqrMagnitude > 0.01f)
            {
                float wheelAng = Mathf.Atan2(_steerInput.y, _steerInput.x) * Mathf.Rad2Deg - 90f;
                _joyBaseRt.localRotation = Quaternion.Euler(0f, 0f, wheelAng);
            }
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

            // 绘制每个实木包铜船舱格槽（UI/ui_cargo_slot & UI/ui_cargo_slot_gold，零单色方块！）
            for (int y = 0; y < hold.Rows; y++)
            {
                for (int x = 0; x < hold.Cols; x++)
                {
                    bool validCell = hold.IsCellInBounds(x, y);
                    bool isEng = hold.IsEngineCell(x, y);
                    bool isBasket = hold.IsEmergencyRow(y);
                    bool isSuggest = suggestCells.Contains(new GridCell(x, y));

                    string slotArt = (isBasket || isSuggest) ? "UI/ui_cargo_slot_gold" : "UI/ui_cargo_slot";
                    Color col = !validCell
                        ? new Color(0f, 0f, 0f, 0f)
                        : (isEng ? new Color(0.66f, 0.78f, 0.86f, 1f)
                        : (isSuggest ? new Color(0.66f, 1f, 0.80f, 1f)
                        : Color.white));

                    var cell = UiKit.CreateSkinPanel($"Cell_{x}_{y}", _gridBoardRt, slotArt, col, false);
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

            // 绘制实体船载引擎模块（铆钉暗钢槽体）
            int engX = hold.EngineCellCount <= 1 ? hold.BaseCols - 1 : hold.BaseCols - 2;
            var engBox = UiKit.CreateSkinPanel("EngineBlock", _gridBoardRt, "UI/ui_cargo_slot", new Color(0.68f, 0.84f, 0.94f, 1f), true);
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
                Color tileTint = Color.Lerp(Color.white, rCol, isSel ? 0.62f : 0.46f);
                tileTint.a = isSel ? 0.96f : 0.90f;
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

                    // 选中态耀金绞索包边，常规态实木包铜宝物底槽（原生 1:1 比例呈现精致铜角铆钉）
                    if (isSel)
                    {
                        var rim = UiKit.CreateSkinPanel("Rim_" + k, itemRoot, "UI/ui_cargo_slot_gold", new Color(1f, 0.96f, 0.68f, 1f), false);
                        rim.raycastTarget = false;
                        var rrt = rim.rectTransform;
                        rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.zero; rrt.pivot = Vector2.zero;
                        rrt.sizeDelta = new Vector2(_cellSize + 8f, _cellSize + 8f);
                        rrt.anchoredPosition = new Vector2(px - 4f, py - 4f);
                    }

                    string tileArt = (isSel || item.Def.Rarity == LootRarity.Mythic) ? "UI/ui_cargo_slot_gold" : "UI/ui_cargo_slot";
                    var tile = UiKit.CreateSkinPanel("T_" + k, itemRoot, tileArt, tileTint, false);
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
                var p = UiKit.CreateSkinPanel("P_" + i, _stagingShapePreview, "UI/ui_cargo_slot_gold",
                    Color.Lerp(Color.white, c, 0.55f), false);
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
                    _cellImages[idx].color = isEng
                        ? new Color(0.66f, 0.78f, 0.86f, 1f)
                        : Color.white;
                }
            }
            Color hl = valid ? new Color(0.54f, 1f, 0.72f, 1f) : new Color(1f, 0.42f, 0.38f, 1f);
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
