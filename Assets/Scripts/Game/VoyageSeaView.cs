using System;
using System.Collections;
using System.Collections.Generic;
using BlueDiver.Platform;
using BlueDiver.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlueDiver.Game
{
    /// <summary>
    /// 《暗潮摸金船》v3.2 【武装摸金 · 实时搜打撤】顶级局内实机视图（100% 手绘实景零程序画图）：
    /// 1. 彻底砍掉切屏点运气转盘 QTE！靠近沉船自动抛下锻铁黄铜锚链 2~3 秒实时海面起吊，边拉链边开炮清怪；
    /// 2. 自动甲板鱼叉炮实景弹道（1~5 联发）+ 枪口火焰 + 命中水花爆破 + 飘字伤害 + 怪物血条 + 击杀爆磁吸金币飞船；
    /// 3. 三阶海怪生态（巡逻暗潮鱼怪 / 守船锯齿巨鲨 / 可集火屠杀必爆大红的深渊巨妖 BOSS）+ 2.5s 沸腾红涡双眼破水预警；
    /// 4. 四边可见手绘火山玄武岩海界峭壁墙 + 撞礁白浪，彻底根除隐形空气墙；
    /// 5. 彻底移除莫名其妙的常驻左下角广告钮，海面仅保留 3 枚雕刻黄铜圆章（船舱 / 涡轮加速 / 重击声呐）与右上黄铜雷达；
    /// 6. 零打断装舱：普通宝物自动装入船舱继续爽战；摸出传世大红、秘箱或满舱时弹出子弹时间实木船舱。
    /// </summary>
    public sealed class VoyageSeaView : MonoBehaviour
    {
        BlueDiverApp _app;
        VoyageSim _sim;
        public VoyageSim ActiveSim => _sim;

        // 视口与世界相机层
        RectTransform _seaViewport;
        RectTransform _worldRoot;
        RectTransform _oceanLayer;
        Image _oceanImg;
        Material _livingOceanMat;
        Material _dynamicLightingMat;
        RawImage _dynamicLightingImg;
        Image _fallbackFogImg;
        RectTransform _stormWaveLayer;
        RawImage _stormRainImg;
        Image _lightningBoltImg;
        RectTransform _lightningBoltRt;
        Image _maelstromImg;
        RectTransform _maelstromRt;
        float _rainScrollX;
        float _rainScrollY;
        float _lightningFlashTimer;
        float _lightningPeakDuration = 0.28f;
        float _stormWaveSpawnAcc;
        float _bowSprayAcc;
        float _smoothedDanger;
        readonly List<StormWaveNode> _stormWavePool = new List<StormWaveNode>();
        RectTransform _cliffLayer;
        RectTransform _perimeterMistLayer;
        RectTransform _wakeLayer;
        readonly List<MistDriftNode> _mistDriftNodes = new List<MistDriftNode>();
        readonly List<SurfAnimNode> _surfAnimNodes = new List<SurfAnimNode>();
        RectTransform _pathLayer;
        RectTransform _reefLayer;
        RectTransform _wreckLayer;
        RectTransform _monsterLayer;
        RectTransform _projectileLayer;
        RectTransform _worldFxLayer;
        RectTransform _boatPivot;
        RectTransform _boatVisual;
        Image _boatSpriteImg;
        RectTransform _boatHudRoot;
        Image _boatHpFill;
        Text _boatHpText;
        float _boatHpFlashTimer;
        RectTransform _searchlightCone;
        Image _searchlightConeImg;
        RectTransform _lighthouseBeamRt;
        RectTransform _sonarRingRt;
        Image _sonarRingImg;
        RectTransform _extractRingRt;
        Image _extractRingFill;
        Image _dreadVignette;

        static readonly int PropStormIntensity = Shader.PropertyToID("_StormIntensity");
        static readonly int PropLightningFlash = Shader.PropertyToID("_LightningFlash");
        static readonly int PropWorldOrigin = Shader.PropertyToID("_WorldOrigin");
        static readonly int PropDarknessAlpha = Shader.PropertyToID("_DarknessAlpha");
        static readonly int PropBoatScreenUV = Shader.PropertyToID("_BoatScreenUV");
        static readonly int PropBoatDirAndRange = Shader.PropertyToID("_BoatDirAndRange");
        static readonly int PropLighthouseUV = Shader.PropertyToID("_LighthouseUV");
        static readonly int PropMythicBeaconUV = Shader.PropertyToID("_MythicBeaconUV");
        static readonly int PropBossBeaconUV = Shader.PropertyToID("_BossBeaconUV");

        // 航点、逃生绿线与实时拉链锚链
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
        readonly Dictionary<int, MonsterVisual> _monsterVisuals = new Dictionary<int, MonsterVisual>();
        readonly Dictionary<int, RectTransform> _projVisuals = new Dictionary<int, RectTransform>();
        readonly Dictionary<int, RectTransform> _orbVisuals = new Dictionary<int, RectTransform>();
        readonly Dictionary<int, OverboardVisual> _overboardVisuals = new Dictionary<int, OverboardVisual>();
        readonly Dictionary<int, RectTransform> _modCrateVisuals = new Dictionary<int, RectTransform>();
        readonly List<Image> _orbitMineImgs = new List<Image>();
        readonly List<ChainArcFx> _chainArcPool = new List<ChainArcFx>();
        readonly List<WakeBubble> _wakePool = new List<WakeBubble>();
        readonly List<WorldBurstFx> _burstPool = new List<WorldBurstFx>();
        readonly List<WorldFloatLabel> _floatLabelPool = new List<WorldFloatLabel>();
        int _wakeCursor;
        float _wakeSpawnAcc;

        // 右上角实体黄铜潜艇声呐雷达
        GameObject _radarRoot;
        RectTransform _radarSweepRt;
        RectTransform _radarBoatDot;
        RectTransform _radarHomeDot;
        readonly Dictionary<int, Image> _radarWreckDots = new Dictionary<int, Image>();
        readonly Dictionary<int, Image> _radarMonsterDots = new Dictionary<int, Image>();
        const float RadarRadiusPx = 62f;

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
        Sprite _missionPlateSp;
        Sprite _missionCrimsonSp;

        // 橡木船舵摇杆与底部 3 枚雕刻功能圆章（0 莫名常驻广告钮！）
        RectTransform _joyBaseRt;
        RectTransform _joyKnobRt;
        bool _touchSteerActive;
        bool _dragExceededTap;
        Vector2 _touchOriginLocal;
        Vector2 _touchOriginScreen;
        Vector2 _steerInput;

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

        // 极简丝滑实木船舱抽屉（活体战船羁绊：贴炮/灯/引擎即刻强化战船，零按钮堆砌！）
        GameObject _cargoDrawer;
        RectTransform _gridBoardRt;
        Text _cargoTitleText;
        Text _cargoValHeaderText;
        Text _cargoSynergyText;
        GameObject _stagingCardObj;
        Image _stagingIcon;
        Text _stagingNameText;
        Text _stagingInfoText;
        RectTransform _stagingShapePreview;
        Button _jettisonChipBtn;
        Text _jettisonChipLabel;
        Button _packHeroBtn;
        Text _packHeroLabel;
        Button _basketAdBtn;
        Button _abandonPendingBtn;
        Button _rotatePendingBtn;
        Button _discardPendingBtn;
        Coroutine _autoCloseCo;
        int _pendingRotation;
        int _selectedPlacedId = -1;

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

        // 船毁生死复活抉择弹窗（痛点瞬时 IAA #2）
        GameObject _rescueModal;
        Text _rescueDescText;
        Text _rescueBtnLabel;

        // 局内深海改造 3 选 1 构筑弹窗（v4.0 核心肉鸽爽感！）
        GameObject _modDraftModal;
        readonly GameObject[] _modCardObjs = new GameObject[3];
        readonly Image[] _modCardIcons = new Image[3];
        readonly Text[] _modCardTitles = new Text[3];
        readonly Text[] _modCardDescs = new Text[3];

        // 震屏与相机状态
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
            public Image HoistArc;
            public GameObject HoistBadge;
            public Text HoistPctText;
            public GameObject TagBadge;
            public Text TagText;
        }

        sealed class MonsterVisual
        {
            public RectTransform Root;
            public Image TelegraphVortex;
            public GameObject TelegraphBadge;
            public Text TelegraphText;
            public Image MiasmaSwirl;
            public Image StunWave;
            public Image Body;
            public GameObject HpBarRoot;
            public Image HpFill;
            public Text HpText;
            public GameObject BossTagObj;
            public Text BossTagText;
            public Text StunTag;
            public bool LastMimicDisguised;
        }

        sealed class OverboardVisual
        {
            public RectTransform Root;
            public Image LootIcon;
            public Text TimerTxt;
        }

        sealed class ChainArcFx
        {
            public RectTransform Rt;
            public Image Img;
            public float Age;
            public float Life;
        }

        sealed class WakeBubble
        {
            public RectTransform Rt;
            public Image Img;
            public float Age;
            public float Life;
            public Vector2 WorldPos;
        }

        sealed class WorldBurstFx
        {
            public RectTransform Rt;
            public Image Img;
            public float Age;
            public float Life;
            public float StartScale;
            public float EndScale;
            public float RotSpeed;
        }

        sealed class WorldFloatLabel
        {
            public RectTransform Rt;
            public Text Txt;
            public float Age;
            public float Life;
            public Vector2 StartWorldPos;
            public Color BaseColor;
        }

        sealed class MistDriftNode
        {
            public RectTransform Rt;
            public Image Img;
            public Vector2 BasePos;
            public float Phase;
            public float AmpX;
            public float BaseAlpha;
            public float RotSpeed;
        }

        sealed class SurfAnimNode
        {
            public RectTransform Rt;
            public Image Img;
            public float Phase;
            public float BaseScale;
            public float RotSpeed;
        }

        sealed class StormWaveNode
        {
            public RectTransform Rt;
            public Image Img;
            public Vector2 WorldPos;
            public Vector2 Vel;
            public float Age;
            public float Life;
            public float BaseSize;
            public float PeakAlpha;
        }

        static Material CreateRuntimeShaderMaterial(string resourcesMatPath, string shaderName)
        {
            var tpl = Resources.Load<Material>(resourcesMatPath);
            if (tpl != null && tpl.shader != null && tpl.shader.isSupported)
                return new Material(tpl);
            var sh = Shader.Find(shaderName);
            if (sh != null && sh.isSupported)
                return new Material(sh);
            return null;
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

            // 1. 全屏手绘油彩暗潮雾海视口
            _seaViewport = UiKit.CreateRect("SeaViewport", transform);
            UiKit.Stretch(_seaViewport);
            var seaBg = _seaViewport.gameObject.AddComponent<Image>();
            seaBg.color = new Color(0.024f, 0.068f, 0.105f, 1f);
            seaBg.raycastTarget = false;
            _seaViewport.gameObject.AddComponent<RectMask2D>();

            _worldRoot = UiKit.CreateRect("WorldRoot", _seaViewport);
            _worldRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _worldRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _worldRoot.sizeDelta = Vector2.zero;

            // 无缝延展至天际的 GPU 动态波涛大洋底面（BlueDiver/LivingOcean：三阶海域色深梯度 + 双涌浪扭曲 + 动态白浪冠 + 闪电高光！）
            _oceanLayer = UiKit.CreateRect("OceanSurface", _worldRoot);
            _oceanImg = _oceanLayer.gameObject.AddComponent<Image>();
            _oceanImg.sprite = UiKit.LoadArtSprite("Bg/bg_ocean_tile");
            _oceanImg.raycastTarget = false;
            float arenaW = VoyageSim.SeaHalfW * 2f + 3200f;
            float arenaH = (VoyageSim.SeaMaxY - VoyageSim.SeaMinY) + 3200f;
            float oceanCenterY = (VoyageSim.SeaMinY + VoyageSim.SeaMaxY) * 0.5f;
            _oceanLayer.sizeDelta = new Vector2(arenaW, arenaH);
            _oceanLayer.anchoredPosition = new Vector2(0f, oceanCenterY);

            _livingOceanMat = CreateRuntimeShaderMaterial("Materials/Mat_LivingOcean", "BlueDiver/LivingOcean");
            if (_livingOceanMat != null)
            {
                _oceanImg.type = Image.Type.Simple;
                _oceanImg.color = Color.white;
                _oceanImg.material = _livingOceanMat;
                _livingOceanMat.SetVector(PropWorldOrigin, new Vector4(0f, oceanCenterY, arenaW, arenaH));
                _livingOceanMat.SetFloat(PropStormIntensity, 0f);
                _livingOceanMat.SetFloat(PropLightningFlash, 0f);
            }
            else
            {
                _oceanImg.type = Image.Type.Tiled;
                _oceanImg.pixelsPerUnitMultiplier = 0.72f;
                _oceanImg.color = new Color(0.72f, 0.80f, 0.88f, 1f);
            }

            // 北方深渊红雾危险海域氛围带（三朵等比 1:1 血雾云拼合，零拉伸变形！）
            var miasmaSpBg = UiKit.LoadArtSprite("Vfx/fx_kraken_miasma");
            float[] miasmaXs = { -470f, 0f, 470f };
            for (int i = 0; i < miasmaXs.Length; i++)
            {
                var mz = UiKit.CreateImage("NorthMiasma_" + i, _worldRoot, miasmaSpBg,
                    new Color(0.78f, 0.08f, 0.12f, 0.34f));
                mz.raycastTarget = false;
                mz.preserveAspect = true;
                mz.rectTransform.sizeDelta = new Vector2(560f, 560f);
                mz.rectTransform.anchoredPosition = new Vector2(miasmaXs[i], VoyageSim.SeaMaxY - 230f);
            }

            _stormWaveLayer = UiKit.CreateRect("StormWaveLayer", _worldRoot);
            var waveCrestSp = UiKit.LoadArtSprite("Vfx/fx_storm_wave_crest");
            for (int i = 0; i < 8; i++)
            {
                var wImg = UiKit.CreateImage("StormWave_" + i, _stormWaveLayer, waveCrestSp, new Color(0.84f, 0.96f, 1f, 0f));
                wImg.raycastTarget = false;
                wImg.preserveAspect = true;
                wImg.gameObject.SetActive(false);
                _stormWavePool.Add(new StormWaveNode { Rt = wImg.rectTransform, Img = wImg, Life = 2.0f });
            }

            _wakeLayer = UiKit.CreateRect("WakeLayer", _worldRoot);
            _pathLayer = UiKit.CreateRect("PathLayer", _worldRoot);
            _reefLayer = UiKit.CreateRect("ReefLayer", _worldRoot);
            _cliffLayer = UiKit.CreateRect("ArchipelagoPerimeter", _worldRoot);
            _wreckLayer = UiKit.CreateRect("WreckLayer", _worldRoot);
            _monsterLayer = UiKit.CreateRect("MonsterLayer", _worldRoot);
            _projectileLayer = UiKit.CreateRect("ProjectileLayer", _worldRoot);
            _worldFxLayer = UiKit.CreateRect("WorldFxLayer", _worldRoot);
            _perimeterMistLayer = UiKit.CreateRect("PerimeterMistLayer", _worldRoot);

            // 传世大红深渊漩涡（起吊大红沉船时在沉船正下方剧烈翻涌旋转，牵引战船绕涡激战！）
            _maelstromImg = UiKit.CreateImage("AbyssalMaelstrom", _pathLayer, UiKit.LoadArtSprite("Vfx/fx_maelstrom_pull"), new Color(1f, 1f, 1f, 0.92f));
            _maelstromImg.raycastTarget = false;
            _maelstromImg.preserveAspect = true;
            _maelstromRt = _maelstromImg.rectTransform;
            _maelstromRt.sizeDelta = new Vector2(360f, 360f);
            _maelstromImg.gameObject.SetActive(false);

            BuildNaturalArchipelagoBoundary();

            var glintDotSp = UiKit.LoadArtSprite("Vfx/fx_bubble_glow");
            var wreckGlintSp = UiKit.LoadArtSprite("Vfx/fx_wreck_glint");
            var splashSp = UiKit.LoadArtSprite("Vfx/fx_splash");
            var beamSp = UiKit.LoadArtSprite("Vfx/fx_searchlight_beam");
            var sonarSp = UiKit.LoadArtSprite("Vfx/fx_sonar_wave");
            var arcTrackSp = UiKit.LoadArtSprite("UI/ui_dial_arc_track");
            var vignetteSp = UiKit.LoadArtSprite("UI/ui_sea_vignette");

            // 航行辉光航标点与逃生绿光导引池
            for (int i = 0; i < 10; i++)
            {
                var dot = UiKit.CreateImage("CourseDot_" + i, _pathLayer, glintDotSp, new Color(1f, 0.88f, 0.44f, 0.88f));
                dot.raycastTarget = false;
                dot.rectTransform.sizeDelta = new Vector2(22f, 22f);
                dot.gameObject.SetActive(false);
                _courseDots.Add(dot);

                var edot = UiKit.CreateImage("EscDot_" + i, _pathLayer, glintDotSp, new Color(0.32f, 1f, 0.66f, 0.82f));
                edot.raycastTarget = false;
                edot.rectTransform.sizeDelta = new Vector2(20f, 20f);
                edot.gameObject.SetActive(false);
                _escapeDots.Add(edot);
            }

            // 点选海面航点流光水花标
            _waypointMarkerImg = UiKit.CreateImage("WaypointMarker", _pathLayer, wreckGlintSp, new Color(1f, 0.90f, 0.48f, 0.92f));
            _waypointMarkerImg.raycastTarget = false;
            _waypointMarkerRt = _waypointMarkerImg.rectTransform;
            _waypointMarkerRt.sizeDelta = new Vector2(92f, 92f);
            _waypointMarkerImg.gameObject.SetActive(false);

            // 实时拉链打捞重型锻铁黄铜锚链（UI/ui_winch_chain）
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
                _wakePool.Add(new WakeBubble { Rt = img.rectTransform, Img = img, Life = 0.68f });
            }

            // 环绕浮雷对象池（挂载于 _worldFxLayer 防被 RebuildWorldEntities 清理 _projectileLayer 误销毁！）
            var mineSp = UiKit.LoadArtSprite("Sprites/prop_naval_mine");
            for (int i = 0; i < 4; i++)
            {
                var mImg = UiKit.CreateImage("OrbitMine_" + i, _worldFxLayer, mineSp, Color.white);
                mImg.raycastTarget = false;
                mImg.preserveAspect = true;
                mImg.rectTransform.sizeDelta = new Vector2(58f, 58f);
                mImg.gameObject.SetActive(false);
                _orbitMineImgs.Add(mImg);
            }

            // 连锁雷叉电弧池（命中目标瞬间劈出电青闪链！）
            var chainSp = UiKit.LoadArtSprite("Vfx/fx_chain_lightning");
            for (int i = 0; i < 6; i++)
            {
                var cImg = UiKit.CreateImage("ChainArc_" + i, _worldFxLayer, chainSp, new Color(0.68f, 0.96f, 1f, 0.98f));
                cImg.raycastTarget = false;
                cImg.preserveAspect = false;
                cImg.rectTransform.pivot = new Vector2(0f, 0.5f);
                cImg.gameObject.SetActive(false);
                _chainArcPool.Add(new ChainArcFx { Rt = cImg.rectTransform, Img = cImg });
            }

            // 战斗光效爆破对象池（炮口火焰 / 命中水花 / 水雷爆破 / 金币闪光）
            for (int i = 0; i < 18; i++)
            {
                var img = UiKit.CreateImage("Burst_" + i, _worldFxLayer, splashSp, Color.white);
                img.raycastTarget = false;
                img.gameObject.SetActive(false);
                _burstPool.Add(new WorldBurstFx { Rt = img.rectTransform, Img = img });
            }

            // 世界空间战斗飘字对象池（-28 伤害 / 暴击金字 / +¥140 吸金）
            for (int i = 0; i < 16; i++)
            {
                var txt = UiKit.CreateText("Dmg_" + i, _worldFxLayer, "", 28, Color.white, TextAnchor.MiddleCenter, true, true);
                txt.rectTransform.sizeDelta = new Vector2(180f, 44f);
                txt.gameObject.SetActive(false);
                _floatLabelPool.Add(new WorldFloatLabel { Rt = txt.rectTransform, Txt = txt });
            }

            // 声呐实绘流体冲击波
            _sonarRingImg = UiKit.CreateImage("SonarRing", _worldRoot, sonarSp, new Color(0.55f, 1f, 1f, 0.95f));
            _sonarRingImg.raycastTarget = false;
            _sonarRingRt = _sonarRingImg.rectTransform;
            _sonarRingRt.sizeDelta = new Vector2(96f, 96f);
            _sonarRingImg.gameObject.SetActive(false);

            // 玩家武装摸金船与探照灯锥光
            _boatPivot = UiKit.CreateRect("BoatPivot", _worldRoot);
            _boatPivot.sizeDelta = Vector2.zero;

            var coneImg = UiKit.CreateImage("SearchlightCone", _boatPivot, beamSp, new Color(1f, 0.94f, 0.72f, 0.84f));
            coneImg.raycastTarget = false;
            coneImg.preserveAspect = false;
            _searchlightConeImg = coneImg;
            _searchlightCone = coneImg.rectTransform;
            _searchlightCone.pivot = new Vector2(0.5f, 0.08f);
            _searchlightCone.sizeDelta = new Vector2(430f, 540f);
            _searchlightCone.anchoredPosition = new Vector2(0f, 24f);

            var boatGlow = UiKit.CreateImage("BoatAmberAura", _boatPivot, wreckGlintSp, new Color(1f, 0.84f, 0.42f, 0.48f));
            boatGlow.raycastTarget = false;
            boatGlow.rectTransform.sizeDelta = new Vector2(184f, 184f);

            _boatSpriteImg = UiKit.CreateImage("BoatSprite", _boatPivot, UiKit.LoadArtSprite("Sprites/boat_trawler"));
            _boatSpriteImg.raycastTarget = false;
            _boatVisual = _boatSpriteImg.rectTransform;
            _boatVisual.sizeDelta = new Vector2(98f, 178f);

            // 灯塔撤离蓄力珐琅进度弧
            _extractRingFill = UiKit.CreateImage("ExtractRing", _boatPivot, arcTrackSp, new Color(0.28f, 1f, 0.64f, 0.96f));
            _extractRingFill.raycastTarget = false;
            _extractRingFill.type = Image.Type.Filled;
            _extractRingFill.fillMethod = Image.FillMethod.Radial360;
            _extractRingFill.fillOrigin = (int)Image.Origin360.Top;
            _extractRingFill.fillClockwise = true;
            _extractRingRt = _extractRingFill.rectTransform;
            _extractRingRt.sizeDelta = new Vector2(190f, 190f);
            _extractRingFill.gameObject.SetActive(false);

            // 玩家摸金船头顶实体高清雕塑血条（跟随船身且永远保持水平不倒转，饱满厚实一眼看清！）
            _boatHudRoot = UiKit.CreateRect("BoatOverheadHud", _worldRoot);
            _boatHudRoot.sizeDelta = new Vector2(152f, 36f);
            var boatHpFrame = UiKit.CreateSkinPanel("BoatHpFrame", _boatHudRoot, "UI/ui_hp_frame_dark", Color.white, true);
            boatHpFrame.pixelsPerUnitMultiplier = 3.2f;
            boatHpFrame.raycastTarget = false;
            UiKit.Stretch(boatHpFrame.rectTransform);
            _boatHpFill = UiKit.CreateSkinPanel("BoatHpFill", boatHpFrame.transform, "UI/ui_hp_fill_hero", Color.white, true);
            _boatHpFill.pixelsPerUnitMultiplier = 2.4f;
            _boatHpFill.raycastTarget = false;
            _boatHpFill.rectTransform.SetAnchors(0.05f, 0.16f, 0.95f, 0.84f);
            _boatHpText = UiKit.CreateText("BoatHpTxt", boatHpFrame.transform, "3/3", 24, UiKit.BrightIvory,
                TextAnchor.MiddleCenter, true, true, UiKit.OceanOutline);
            UiKit.Stretch(_boatHpText.rectTransform, 6f, 0f, 6f, 0f);

            // 暴风雨斜飞无缝暴雨层（置于动态光照层之下！让雨丝在探照灯光束内明亮闪烁、在暗夜边缘沉入深蓝风暴，电影级真实感！）
            var rainRt = UiKit.CreateRect("StormRainLayer", _seaViewport);
            UiKit.Stretch(rainRt);
            _stormRainImg = rainRt.gameObject.AddComponent<RawImage>();
            var rainSp = UiKit.LoadArtSprite("Vfx/fx_storm_rain");
            _stormRainImg.texture = rainSp != null ? rainSp.texture : Texture2D.blackTexture;
            _stormRainImg.color = new Color(0.76f, 0.92f, 1f, 0f);
            _stormRainImg.uvRect = new Rect(0f, 0f, 1.35f, 2.15f);
            _stormRainImg.raycastTarget = false;

            // 动态光照衰减与真实探照灯割暗层（浅湾澄明明澈 -> 险海暗夜压迫 + 探照灯收窄颤动 + 灯塔/大红/巨妖破暗辉光！）
            _dynamicLightingMat = CreateRuntimeShaderMaterial("Materials/Mat_DynamicLighting", "BlueDiver/DynamicLighting");
            if (_dynamicLightingMat != null)
            {
                var lightRt = UiKit.CreateRect("DynamicLightingLayer", _seaViewport);
                UiKit.Stretch(lightRt);
                _dynamicLightingImg = lightRt.gameObject.AddComponent<RawImage>();
                _dynamicLightingImg.texture = Texture2D.whiteTexture;
                _dynamicLightingImg.color = Color.white;
                _dynamicLightingImg.material = _dynamicLightingMat;
                _dynamicLightingImg.raycastTarget = false;
            }
            else
            {
                _fallbackFogImg = UiKit.CreateImage("FogMask", _seaViewport, vignetteSp, new Color(0.01f, 0.04f, 0.08f, 0.45f));
                _fallbackFogImg.raycastTarget = false;
                _fallbackFogImg.preserveAspect = false;
                UiKit.Stretch(_fallbackFogImg.rectTransform);
            }

            // 高空骤裂雷电束（风暴闪电瞬间照亮整片滔天巨浪与暗处海怪！）
            _lightningBoltImg = UiKit.CreateImage("StormLightningBolt", _seaViewport, UiKit.LoadArtSprite("Vfx/fx_lightning_arc"), new Color(0.84f, 0.95f, 1f, 0f));
            _lightningBoltImg.raycastTarget = false;
            _lightningBoltImg.preserveAspect = true;
            _lightningBoltRt = _lightningBoltImg.rectTransform;
            _lightningBoltRt.anchorMin = new Vector2(0.5f, 0.72f);
            _lightningBoltRt.anchorMax = new Vector2(0.5f, 0.72f);
            _lightningBoltRt.sizeDelta = new Vector2(520f, 520f);
            _lightningBoltImg.gameObject.SetActive(false);

            _dreadVignette = UiKit.CreateImage("DreadVignette", _seaViewport, vignetteSp, new Color(0.88f, 0.08f, 0.10f, 0f));
            _dreadVignette.raycastTarget = false;
            _dreadVignette.preserveAspect = false;
            UiKit.Stretch(_dreadVignette.rectTransform);

            // 2. 全屏双模触控层（点击导航 + 拖拽橡木舵轮走位）
            var touchGo = UiKit.CreateRect("SeaTouchPad", transform);
            UiKit.Stretch(touchGo);
            var touchImg = touchGo.gameObject.AddComponent<Image>();
            touchImg.color = new Color(0f, 0f, 0f, 0f);
            var steerer = touchGo.gameObject.AddComponent<SeaSteerPad>();
            steerer.Init(this);

            // 实体雕刻橡木黄铜 8 辐海船舵轮摇杆
            var jb = UiKit.CreateImage("JoyBase", transform, UiKit.LoadArtSprite("UI/ui_joy_wheel"), new Color(1f, 1f, 1f, 0.86f));
            jb.raycastTarget = false;
            _joyBaseRt = jb.rectTransform;
            _joyBaseRt.sizeDelta = new Vector2(176f, 176f);
            var jk = UiKit.CreateImage("JoyKnob", _joyBaseRt, glintDotSp, new Color(1f, 0.88f, 0.44f, 0.94f));
            jk.raycastTarget = false;
            _joyKnobRt = jk.rectTransform;
            _joyKnobRt.sizeDelta = new Vector2(56f, 56f);
            _joyBaseRt.gameObject.SetActive(false);

            BuildTopHud();
            BuildMiniRadar();
            BuildBottomActionCluster();
            BuildCargoHoldDrawer();
            BuildModDraftModal();
            BuildSinkingRescueModal();
        }

        /// <summary>
        /// 业界顶级《渔帆暗涌》式自然环岛群礁 + 远海迷雾 + 涌动暗流海界：
        /// 彻底消灭人工直尺石墙与底部黑屏露底！以错落松林火山小岛、沉船礁崖、低潮连礁、
        /// 远景迷雾岛影与缓缓漂流的月光海雾自然包裹整片可航港湾。
        /// </summary>
        void BuildNaturalArchipelagoBoundary()
        {
            _mistDriftNodes.Clear();
            _surfAnimNodes.Clear();

            var islandA = UiKit.LoadArtSprite("Sprites/island_archipelago_a"); // 弯月松林火山岛
            var islandB = UiKit.LoadArtSprite("Sprites/island_archipelago_b"); // 三峰尖礁岩柱
            var islandC = UiKit.LoadArtSprite("Sprites/island_archipelago_c"); // 沉船残骸礁岛
            var islandD = UiKit.LoadArtSprite("Sprites/island_archipelago_d"); // 低潮连礁弧带
            var reefA = UiKit.LoadArtSprite("Sprites/sea_reef_a");
            var reefB = UiKit.LoadArtSprite("Sprites/sea_reef_b");
            var surfSp = UiKit.LoadArtSprite("Vfx/fx_reef_surf_ring");
            var undertowSp = UiKit.LoadArtSprite("Vfx/fx_ocean_undertow");
            var mistBankSp = UiKit.LoadArtSprite("Vfx/fx_sea_mist_bank");
            var mistSwirlSp = UiKit.LoadArtSprite("Vfx/fx_sea_mist_swirl");

            Sprite[] pool = { islandA, islandB, islandC, islandD };
            Color distantTint = new Color(0.56f, 0.72f, 0.82f, 0.78f);

            // 1. 南方避风灯塔海湾（自然 U 形环抱港湾：左右松林峭岛夹峙、正南低潮散礁与开阔暮海自然淡入迷雾，绝无生硬黑底直墙！）
            PlaceNaturalIsland("SouthCove_SW_Pine", islandA, new Vector2(-465f, -775f), 360f, false, Color.white, surfSp, 0.3f);
            PlaceNaturalIsland("SouthCove_SE_Pine", islandA, new Vector2(475f, -758f), 350f, true, Color.white, surfSp, 1.8f);
            PlaceNaturalIsland("SouthCove_SW_Arc", islandD, new Vector2(-235f, -855f), 270f, false, new Color(0.90f, 0.95f, 0.98f, 0.96f), surfSp, 2.5f);
            PlaceNaturalIsland("SouthCove_SE_Arc", islandD, new Vector2(248f, -868f), 265f, true, new Color(0.90f, 0.95f, 0.98f, 0.96f), surfSp, 3.9f);
            PlaceNaturalIsland("SouthCove_CenterShoal", reefB, new Vector2(-12f, -948f), 210f, false, distantTint, undertowSp, 0.9f);
            PlaceNaturalIsland("SouthCove_FarW", islandC, new Vector2(-735f, -685f), 340f, false, Color.white, surfSp, 4.4f);
            PlaceNaturalIsland("SouthCove_FarE", islandB, new Vector2(745f, -660f), 330f, true, Color.white, surfSp, 5.1f);
            // 南海远景迷雾岛影（大气透视，让下方视界像真正的辽阔群岛！）
            PlaceNaturalIsland("SouthVista_W", islandB, new Vector2(-620f, -1045f), 320f, true, distantTint, null, 0f);
            PlaceNaturalIsland("SouthVista_E", islandC, new Vector2(610f, -1060f), 330f, false, distantTint, null, 0f);

            // 2. 西侧与东侧有机波浪形环岛礁链（随正弦弯折起伏 ±72px，大中小岛错落，彻底告别直线围栏！）
            float[] sideYs = { -420f, -170f, 90f, 350f, 610f, 860f };
            for (int i = 0; i < sideYs.Length; i++)
            {
                float y = sideYs[i];
                float waveW = Mathf.Sin(i * 1.35f + 0.4f) * 62f;
                float waveE = Mathf.Cos(i * 1.25f + 0.9f) * 62f;
                Sprite spW = pool[(i + 1) % pool.Length];
                Sprite spE = pool[(i + 2) % pool.Length];
                float szW = 285f + (i % 3) * 38f;
                float szE = 295f + ((i + 1) % 3) * 36f;

                PlaceNaturalIsland($"WestReef_{i}", spW, new Vector2(-VoyageSim.SeaHalfW - 115f + waveW, y), szW, i % 2 == 1, Color.white,
                    i % 2 == 0 ? surfSp : undertowSp, i * 1.1f);
                PlaceNaturalIsland($"EastReef_{i}", spE, new Vector2(VoyageSim.SeaHalfW + 115f + waveE, y + 35f), szE, i % 2 == 0, Color.white,
                    i % 2 == 1 ? surfSp : undertowSp, i * 1.4f + 2.0f);

                // 外圈远景暗蓝雾岛（营造无尽海湾纵深）
                if (i % 2 == 0)
                {
                    PlaceNaturalIsland($"WestVista_{i}", pool[(i + 3) % pool.Length],
                        new Vector2(-VoyageSim.SeaHalfW - 385f, y + 110f), 340f, i == 2, distantTint, null, 0f);
                    PlaceNaturalIsland($"EastVista_{i}", pool[i % pool.Length],
                        new Vector2(VoyageSim.SeaHalfW + 390f, y - 90f), 340f, i != 2, distantTint, null, 0f);
                }
            }

            // 3. 北方深渊血潮尖礁海湾（高危大红区外缘：尖峰礁柱 + 沉船残骸岛 + 涌动深海漩涡暗流！）
            float[] northXs = { -690f, -430f, -155f, 165f, 445f, 705f };
            for (int i = 0; i < northXs.Length; i++)
            {
                float x = northXs[i];
                float waveY = Mathf.Sin(i * 1.4f + 0.6f) * 58f;
                Sprite sp = (i == 1 || i == 4) ? islandC : (i % 2 == 0 ? islandB : islandA);
                float sz = 305f + (i % 2) * 45f;
                Color northRockCol = new Color(0.86f, 0.78f, 0.80f, 1f);
                PlaceNaturalIsland($"NorthAbyss_{i}", sp, new Vector2(x, VoyageSim.SeaMaxY + 118f + waveY), sz, i % 2 == 1,
                    northRockCol, i % 2 == 0 ? undertowSp : surfSp, i * 0.9f);
            }
            // 北方小散礁过渡
            PlaceNaturalIsland("NorthShoal_L", reefA, new Vector2(-295f, VoyageSim.SeaMaxY + 55f), 195f, false, new Color(0.84f, 0.78f, 0.82f, 1f), null, 0f);
            PlaceNaturalIsland("NorthShoal_R", reefB, new Vector2(315f, VoyageSim.SeaMaxY + 48f), 190f, true, new Color(0.84f, 0.78f, 0.82f, 1f), null, 0f);

            // 4. 外海环绕飘动体积海雾带（月光淡蓝雾卷 + 北方猩红暗潮雾云，柔化外海边界如实景大气！）
            AddDriftingMist("MistSouth_L", mistBankSp, new Vector2(-380f, -920f), 620f, new Color(0.74f, 0.88f, 0.94f, 0.34f), 26f, 0.5f, 0f);
            AddDriftingMist("MistSouth_C", mistBankSp, new Vector2(20f, -975f), 680f, new Color(0.68f, 0.84f, 0.92f, 0.36f), 32f, 2.1f, 0f);
            AddDriftingMist("MistSouth_R", mistBankSp, new Vector2(420f, -915f), 620f, new Color(0.74f, 0.88f, 0.94f, 0.34f), 28f, 3.8f, 0f);

            AddDriftingMist("MistWest_0", mistSwirlSp, new Vector2(-VoyageSim.SeaHalfW - 220f, -320f), 540f, new Color(0.70f, 0.86f, 0.94f, 0.34f), 22f, 1.0f, 4f);
            AddDriftingMist("MistWest_1", mistSwirlSp, new Vector2(-VoyageSim.SeaHalfW - 240f, 240f), 580f, new Color(0.70f, 0.86f, 0.94f, 0.36f), 24f, 2.7f, -3.5f);
            AddDriftingMist("MistWest_2", mistSwirlSp, new Vector2(-VoyageSim.SeaHalfW - 210f, 760f), 560f, new Color(0.82f, 0.56f, 0.62f, 0.34f), 20f, 4.2f, 4.5f);

            AddDriftingMist("MistEast_0", mistSwirlSp, new Vector2(VoyageSim.SeaHalfW + 220f, -260f), 540f, new Color(0.70f, 0.86f, 0.94f, 0.34f), 22f, 1.9f, -4f);
            AddDriftingMist("MistEast_1", mistSwirlSp, new Vector2(VoyageSim.SeaHalfW + 240f, 310f), 580f, new Color(0.70f, 0.86f, 0.94f, 0.36f), 24f, 3.4f, 3.5f);
            AddDriftingMist("MistEast_2", mistSwirlSp, new Vector2(VoyageSim.SeaHalfW + 210f, 810f), 560f, new Color(0.82f, 0.56f, 0.62f, 0.34f), 20f, 5.1f, -4.5f);

            AddDriftingMist("MistNorth_L", mistSwirlSp, new Vector2(-460f, VoyageSim.SeaMaxY + 210f), 620f, new Color(0.88f, 0.40f, 0.44f, 0.38f), 28f, 0.8f, 5f);
            AddDriftingMist("MistNorth_C", mistBankSp, new Vector2(0f, VoyageSim.SeaMaxY + 235f), 740f, new Color(0.86f, 0.36f, 0.40f, 0.40f), 34f, 2.4f, 0f);
            AddDriftingMist("MistNorth_R", mistSwirlSp, new Vector2(470f, VoyageSim.SeaMaxY + 210f), 620f, new Color(0.88f, 0.40f, 0.44f, 0.38f), 28f, 4.1f, -5f);
        }

        void PlaceNaturalIsland(string name, Sprite sp, Vector2 pos, float widthPx, bool flipX, Color tint, Sprite surfSp, float phase)
        {
            if (surfSp != null)
            {
                var surf = UiKit.CreateImage(name + "_Surf", _cliffLayer, surfSp, new Color(0.78f, 0.96f, 1f, 0.34f));
                surf.raycastTarget = false;
                surf.preserveAspect = true;
                float sDia = widthPx * 1.18f;
                surf.rectTransform.sizeDelta = new Vector2(sDia, sDia);
                surf.rectTransform.anchoredPosition = pos;
                _surfAnimNodes.Add(new SurfAnimNode
                {
                    Rt = surf.rectTransform,
                    Img = surf,
                    Phase = phase,
                    BaseScale = 1f,
                    RotSpeed = (phase % 2f > 1f ? 9f : -8f),
                });
            }

            var img = UiKit.CreateImage(name, _cliffLayer, sp, tint);
            img.raycastTarget = false;
            img.preserveAspect = true;
            float aspect = (sp != null && sp.rect.width > 1f) ? (sp.rect.height / sp.rect.width) : 0.84f;
            img.rectTransform.sizeDelta = new Vector2(widthPx, widthPx * aspect);
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.localScale = new Vector3(flipX ? -1f : 1f, 1f, 1f);
        }

        void AddDriftingMist(string name, Sprite sp, Vector2 basePos, float widthPx, Color col, float ampX, float phase, float rotSpeed)
        {
            var img = UiKit.CreateImage(name, _perimeterMistLayer, sp, col);
            img.raycastTarget = false;
            img.preserveAspect = true;
            float aspect = (sp != null && sp.rect.width > 1f) ? (sp.rect.height / sp.rect.width) : 0.65f;
            img.rectTransform.sizeDelta = new Vector2(widthPx, widthPx * aspect);
            img.rectTransform.anchoredPosition = basePos;
            _mistDriftNodes.Add(new MistDriftNode
            {
                Rt = img.rectTransform,
                Img = img,
                BasePos = basePos,
                Phase = phase,
                AmpX = ampX,
                BaseAlpha = col.a,
                RotSpeed = rotSpeed,
            });
        }

        Vector2 ComputeTargetCameraPos()
        {
            if (_sim == null) return Vector2.zero;
            if (_sim.Phase == VoyagePhase.CargoPacking)
            {
                float cx = Mathf.Clamp(_sim.BoatX, -(VoyageSim.SeaHalfW - 200f), VoyageSim.SeaHalfW - 200f);
                return new Vector2(cx, _sim.BoatY - 210f);
            }
            // 智能远景软夹紧：开局灯塔自然坐落在画面下三分之一避风港湾，前方 65% 全是波涛起伏的活态海面与沉船！
            float minCamY = VoyageSim.SeaMinY + 465f;
            float maxCamY = VoyageSim.SeaMaxY - 250f;
            float maxCamX = VoyageSim.SeaHalfW - 210f;
            float tx = Mathf.Clamp(_sim.BoatX, -maxCamX, maxCamX);
            float ty = Mathf.Clamp(_sim.BoatY + 135f, minCamY, maxCamY);
            return new Vector2(tx, ty);
        }

        void BuildTopHud()
        {
            _safeTopHud = UiKit.CreateRect("SafeTopHud", transform);
            ApplyTopSafeLayout();
            PortraitViewport.SafeAreaChanged += ApplyTopSafeLayout;

            // 左上：铆钉暗铁黄铜舰况牌 + 雕金绿盾耐久标 + 深渊暗潮进度条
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

            _hullCountText = UiKit.CreateText("HullTxt", leftBox.transform, "3/3", 25, UiKit.BrightIvory,
                TextAnchor.MiddleRight, true, true);
            _hullCountText.rectTransform.SetAnchors(0.60f, 0.50f, 0.915f, 0.86f);

            var track = UiKit.CreateSkinPanel("DreadTrack", leftBox.transform, "UI/ui_hp_frame_dark", Color.white, true);
            track.pixelsPerUnitMultiplier = 3.2f;
            track.raycastTarget = false;
            track.rectTransform.SetAnchors(0.075f, 0.12f, 0.925f, 0.48f);
            _dreadBarFill = UiKit.CreateSkinPanel("Fill", track.transform, "UI/ui_hp_fill_hero", Color.white, true);
            _dreadBarFill.pixelsPerUnitMultiplier = 2.4f;
            _dreadBarFill.raycastTarget = false;
            _dreadBarFill.rectTransform.SetAnchors(0.04f, 0.16f, 0.14f, 0.84f);
            _dreadText = UiKit.CreateText("DreadTxt", track.transform, "暗潮 0%", 24, UiKit.BrightIvory,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_dreadText.rectTransform);

            // 右上（胶囊安全区下方）：本局实时总战利品估值 + 船舱与击杀数（纯亮金+亮象牙，彻底清零灰字！）
            var valBox = UiKit.CreateSkinPanel("ValStatus", _safeTopHud, "UI/ui_hud_dark_plate", Color.white, true);
            valBox.raycastTarget = false;
            valBox.rectTransform.SetAnchors(0.548f, 0.00f, 0.975f, 1.00f);

            _haulValText = UiKit.CreateText("Val", valBox.transform, "¥0", 30, UiKit.BrightGold,
                TextAnchor.MiddleCenter, true, true);
            _haulValText.rectTransform.SetAnchors(0.08f, 0.49f, 0.92f, 0.87f);

            _holdUsageText = UiKit.CreateText("Use", valBox.transform, "舱 0/14 · 斩 0", 25, UiKit.BrightIvory,
                TextAnchor.MiddleCenter, true, true);
            _holdUsageText.rectTransform.SetAnchors(0.08f, 0.13f, 0.92f, 0.48f);

            // 精简动态告警/起吊条（平静航行自动隐藏，零长句说教！）
            _missionPlateSp = UiKit.LoadArtSprite("UI/ui_hud_dark_plate");
            _missionCrimsonSp = UiKit.LoadArtSprite("UI/ui_banner_crimson");
            _missionStripBg = UiKit.CreateSkinPanel("MissionStrip", transform, "UI/ui_hud_dark_plate", Color.white, true);
            _missionStripBg.raycastTarget = false;
            _missionStripObj = _missionStripBg.gameObject;
            _missionStripText = UiKit.CreateText("Txt", _missionStripBg.transform, "", 25,
                UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_missionStripText.rectTransform, 44f, 8f, 44f, 8f);
            _missionStripObj.SetActive(false);
        }

        void BuildMiniRadar()
        {
            var root = UiKit.CreateRect("MiniRadar", transform);
            _radarRoot = root.gameObject;

            var bg = UiKit.CreateImage("RadarBezel", root, UiKit.LoadArtSprite("UI/ui_radar_bezel"), Color.white);
            bg.preserveAspect = true;
            UiKit.Stretch(bg.rectTransform);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(OnClickAutoReturnHome);
            bg.gameObject.AddComponent<PressBounceFx>();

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

            var lbl = UiKit.CreateText("RadarLbl", lblPill.transform, "返航", 25, UiKit.BrightJade,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(lbl.rectTransform, 6f, 2f, 6f, 2f);

            ApplyTopSafeLayout();
        }

        Button CreateSkillMedallion(string name, Vector2 anchorPos, float diaPx, string iconArtPath, string labelPillPath,
            string labelText, Color labelColor, Action onClick, out Image iconImg, out Image cdRing, out Text labelOut,
            bool withPulseAura = false)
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
                if (name == "TurboBtn") _turboActiveGlow = aura;
            }

            iconImg = UiKit.CreateImage("Medallion", rt, UiKit.LoadArtSprite(iconArtPath), Color.white);
            iconImg.preserveAspect = true;
            UiKit.Stretch(iconImg.rectTransform);

            cdRing = UiKit.CreateImage("CdRing", rt, UiKit.LoadArtSprite("UI/ui_dial_arc_track"), new Color(0.32f, 0.96f, 1f, 0.92f));
            cdRing.raycastTarget = false;
            cdRing.type = Image.Type.Filled;
            cdRing.fillMethod = Image.FillMethod.Radial360;
            cdRing.fillOrigin = (int)Image.Origin360.Top;
            cdRing.fillClockwise = false;
            cdRing.fillAmount = 0f;
            cdRing.rectTransform.sizeDelta = new Vector2(diaPx * 1.24f, diaPx * 1.24f);
            cdRing.gameObject.SetActive(false);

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
            // 纯净战斗操控台：彻底移除莫名常驻广告钮，仅保留 3 枚功能一目了然的雕刻圆形黄铜圆章！
            _cargoToggleBtn = CreateSkillMedallion("CargoBtn", new Vector2(0.138f, 0.098f), 148f,
                "UI/skill_cargo", "UI/Studio/Pills/pill_obsidian", "船舱 0/14", new Color(0.92f, 0.98f, 1f),
                OnClickOpenCargo, out _, out _, out _cargoToggleText);

            _turboBtn = CreateSkillMedallion("TurboBtn", new Vector2(0.858f, 0.100f), 158f,
                "UI/skill_turbo", "UI/Studio/Pills/pill_crimson", "涡轮加速", new Color(1f, 0.96f, 0.84f),
                OnClickTurboDash, out _turboIconImg, out _turboCdRing, out _turboBtnText, withPulseAura: true);
            if (_turboActiveGlow != null) _turboActiveGlow.gameObject.SetActive(false);

            _sonarBtn = CreateSkillMedallion("SonarBtn", new Vector2(0.858f, 0.218f), 144f,
                "UI/skill_sonar", "UI/Studio/Pills/pill_jade", "重击声呐", new Color(0.92f, 1f, 0.94f),
                OnClickSonarPulse, out _sonarIconImg, out _sonarCdRing, out _sonarBtnText);
        }

        void BuildCargoHoldDrawer()
        {
            var drawer = UiKit.CreateSkinPanel("CargoHoldDrawer", transform, "UI/ui_hud_dark_plate", Color.white, true);
            drawer.rectTransform.SetAnchors(0.015f, 0.028f, 0.985f, 0.692f);
            _cargoDrawer = drawer.gameObject;

            // 极简顶栏：仅船舱容量 + 总价值（零说教短语、零灰字！）
            _cargoTitleText = UiKit.CreateText("Title", drawer.transform, "船舱 0/14", 29,
                UiKit.BrightGold, TextAnchor.MiddleLeft, true, true);
            _cargoTitleText.rectTransform.SetAnchors(0.06f, 0.908f, 0.56f, 0.962f);

            _cargoValHeaderText = UiKit.CreateText("Val", drawer.transform, "¥0", 31,
                UiKit.BrightJade, TextAnchor.MiddleRight, true, true);
            _cargoValHeaderText.rectTransform.SetAnchors(0.56f, 0.908f, 0.94f, 0.962f);

            // 新获宝物展示卡：大图 + 名称估值 + 仅两枚精雕圆形纯图标按钮（旋转 / 弃置）
            var stg = UiKit.CreateSkinPanel("StagingCard", drawer.transform, "UI/ui_hud_dark_plate", new Color(1f, 0.94f, 0.84f, 1f), true);
            stg.rectTransform.SetAnchors(0.050f, 0.742f, 0.950f, 0.898f);
            _stagingCardObj = stg.gameObject;

            var stgDrag = stg.gameObject.AddComponent<LootDragHandle>();
            stgDrag.InitPending(this);

            _stagingIcon = UiKit.CreateImage("Icon", stg.transform, null);
            _stagingIcon.raycastTarget = false;
            _stagingIcon.rectTransform.SetAnchors(0.03f, 0.08f, 0.185f, 0.92f);

            _stagingNameText = UiKit.CreateText("Name", stg.transform, "", 30, UiKit.BrightGold,
                TextAnchor.MiddleLeft, true, true);
            _stagingNameText.rectTransform.SetAnchors(0.195f, 0.50f, 0.585f, 0.92f);

            _stagingInfoText = UiKit.CreateText("Info", stg.transform, "", 25, UiKit.BrightIvory,
                TextAnchor.MiddleLeft, true, true);
            _stagingInfoText.rectTransform.SetAnchors(0.195f, 0.10f, 0.585f, 0.50f);

            _stagingShapePreview = UiKit.CreateRect("ShapeMini", stg.transform);
            _stagingShapePreview.SetAnchors(0.585f, 0.14f, 0.715f, 0.86f);

            // 纯图标 3D 圆形旋转钮（点击旋转 90° 并实时刷新绿框落位！）
            _rotatePendingBtn = UiKit.CreateCircleIconButton("RotBtn", stg.transform, "UI/icon_btn_rotate", () =>
            {
                _pendingRotation = (_pendingRotation + 1) % 4;
                AudioManager.Instance?.PlaySfx("sfx_grid_rotate", 0.90f);
                RefreshCargoDrawer();
            });
            _rotatePendingBtn.GetComponent<RectTransform>().SetAnchors(0.728f, 0.14f, 0.844f, 0.86f);

            // 纯图标 3D 圆形弃置钮（一键弃宝立刻回海！）
            _discardPendingBtn = UiKit.CreateCircleIconButton("DiscBtn", stg.transform, "UI/icon_btn_toss", () =>
            {
                _sim?.DiscardPendingLoot();
                AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.78f);
                CloseCargoImmediately();
            });
            _discardPendingBtn.GetComponent<RectTransform>().SetAnchors(0.854f, 0.14f, 0.970f, 0.86f);

            // 活体船舱羁绊实时状态条（位于新宝物展示卡下方、主炮徽章正上方，严格分区零压字！）
            _cargoSynergyText = UiKit.CreateText("SynergyBar", drawer.transform,
                "贴近炮/灯/引擎槽激活战船增益", 24, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            _cargoSynergyText.rectTransform.SetAnchors(0.05f, 0.692f, 0.95f, 0.738f);

            // 宽敞实木拼格船舱棋盘
            _gridBoardRt = UiKit.CreateRect("GridBoard", drawer.transform);
            _gridBoardRt.anchorMin = new Vector2(0.5f, 0.435f);
            _gridBoardRt.anchorMax = new Vector2(0.5f, 0.435f);
            _gridBoardRt.sizeDelta = new Vector2(640f, 440f);

            // 仅选中舱内旧宝物时才浮现的一键「扔海里腾格」单钮（平时完全隐藏零杂乱！）
            _jettisonChipBtn = UiKit.CreateSkinButton("JettisonChip", drawer.transform, "UI/ui_btn_coral",
                "扔掉腾格", UiKit.BrightIvory, 26, OnClickJettisonSelected);
            _jettisonChipBtn.GetComponent<RectTransform>().SetAnchors(0.22f, 0.154f, 0.78f, 0.214f);
            _jettisonChipLabel = _jettisonChipBtn.GetComponentInChildren<Text>();
            _jettisonChipBtn.gameObject.SetActive(false);

            // 底部唯一主行动 CTA（可装入时 = 雕塑翡翠大钮「收入船舱」一键装入并自动回海；查看船舱时 = 「继续航行」）
            _packHeroBtn = UiKit.CreateHeroSculptedButton("PackHeroBtn", drawer.transform, "UI/ui_hero_launch_btn",
                "收入船舱", UiKit.BrightIvory, 36, OnClickPackHero, UiKit.EmeraldOutline, breathe: true);
            _packHeroBtn.GetComponent<RectTransform>().SetAnchors(0.16f, 0.024f, 0.84f, 0.148f);
            _packHeroLabel = _packHeroBtn.GetComponentInChildren<Text>();

            // 仅满舱放不下时切换为清晰双钮：左【扩舱 +4格】(IAA) + 右【放弃返海】
            _basketAdBtn = UiKit.CreateAdButton("BasketAdBtn", drawer.transform, "扩舱 +4格", true, 30, OnClickBasketAd);
            _basketAdBtn.GetComponent<RectTransform>().SetAnchors(0.055f, 0.040f, 0.605f, 0.132f);
            _basketAdBtn.gameObject.SetActive(false);

            _abandonPendingBtn = UiKit.CreateSkinButton("AbandonPendingBtn", drawer.transform, "UI/ui_btn_coral",
                "放弃返海", UiKit.BrightIvory, 28, () =>
                {
                    _sim?.DiscardPendingLoot();
                    AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.78f);
                    CloseCargoImmediately();
                });
            _abandonPendingBtn.GetComponent<RectTransform>().SetAnchors(0.625f, 0.040f, 0.945f, 0.132f);
            _abandonPendingBtn.gameObject.SetActive(false);

            _dragGhostRt = UiKit.CreateRect("DragGhost", drawer.transform);
            _dragGhostRt.sizeDelta = new Vector2(180f, 180f);
            var ghostBg = UiKit.CreateImage("GhostAura", _dragGhostRt, UiKit.LoadArtSprite("Vfx/fx_wreck_glint"), new Color(1f, 0.90f, 0.46f, 0.55f));
            ghostBg.raycastTarget = false;
            UiKit.Stretch(ghostBg.rectTransform);
            _dragGhostIcon = UiKit.CreateImage("GhostIc", _dragGhostRt, null);
            _dragGhostIcon.raycastTarget = false;
            UiKit.Stretch(_dragGhostIcon.rectTransform, 10f, 10f, 10f, 10f);
            _dragJettisonHint = UiKit.CreateText("Jettison", _dragGhostRt, "松手扔海里", 26,
                new Color(1f, 0.42f, 0.34f), TextAnchor.MiddleCenter, true, true);
            _dragJettisonHint.rectTransform.anchoredPosition = new Vector2(0f, -104f);
            _dragJettisonHint.rectTransform.sizeDelta = new Vector2(240f, 44f);
            _dragGhostRt.gameObject.SetActive(false);

            _cargoDrawer.SetActive(false);
        }

        void BuildModDraftModal()
        {
            var bg = UiKit.CreatePanel("ModDraftModal", transform, new Color(0.02f, 0.05f, 0.09f, 0.80f), false);
            UiKit.Stretch(bg.rectTransform);
            _modDraftModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.05f, 0.19f, 0.95f, 0.81f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "深 海 战 船 改 装 · 3 选 1", "UI/ui_banner_crimson");

            var hint = UiKit.CreateText("Hint", card.transform, "任选 1 项立即武装战船（本航次生效）", 24,
                UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            hint.rectTransform.SetAnchors(0.06f, 0.80f, 0.94f, 0.87f);

            float yTop = 0.78f;
            float rowH = 0.225f;
            float gap = 0.025f;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float y1 = yTop - i * (rowH + gap);
                float y0 = y1 - rowH;

                var row = UiKit.CreateSkinPanel("ModChoice_" + i, card.transform, "UI/ui_hud_dark_plate", Color.white, true);
                row.rectTransform.SetAnchors(0.055f, y0, 0.945f, y1);
                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = row;
                btn.onClick.AddListener(() => OnClickChooseSeaMod(idx));
                row.gameObject.AddComponent<PressBounceFx>();
                _modCardObjs[i] = row.gameObject;

                var ic = UiKit.CreateImage("Icon", row.transform, UiKit.LoadArtSprite("UI/icon_mod_cannon"));
                ic.raycastTarget = false;
                ic.preserveAspect = true;
                ic.rectTransform.SetAnchors(0.04f, 0.14f, 0.23f, 0.86f);
                _modCardIcons[i] = ic;

                var title = UiKit.CreateText("Title", row.transform, "连锁雷叉 Lv.1", 30,
                    UiKit.BrightGold, TextAnchor.MiddleLeft, true, true);
                title.rectTransform.SetAnchors(0.25f, 0.50f, 0.74f, 0.90f);
                _modCardTitles[i] = title;

                var desc = UiKit.CreateText("Desc", row.transform, "命中弹射2道雷电链", 25,
                    UiKit.BrightIvory, TextAnchor.MiddleLeft, true, true);
                desc.rectTransform.SetAnchors(0.25f, 0.12f, 0.74f, 0.52f);
                _modCardDescs[i] = desc;

                var pickPill = UiKit.CreateSkinPanel("PickPill", row.transform, "UI/Studio/Pills/pill_jade", Color.white, true);
                pickPill.raycastTarget = false;
                pickPill.rectTransform.SetAnchors(0.75f, 0.24f, 0.955f, 0.76f);
                var pickTxt = UiKit.CreateText("Txt", pickPill.transform, "装备", 26,
                    UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
                UiKit.Stretch(pickTxt.rectTransform, 6f, 2f, 6f, 2f);
            }

            _modDraftModal.SetActive(false);
        }

        void OnClickChooseSeaMod(int index)
        {
            if (_sim == null || _sim.Phase != VoyagePhase.ModDraft) return;
            if (_sim.ChooseSeaMod(index))
            {
                AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.96f);
                PlatformService.VibrateMedium();
                SpawnWorldBurst("Vfx/fx_starburst", new Vector2(_sim.BoatX, _sim.BoatY), 230f,
                    new Color(0.55f, 1f, 0.85f, 0.96f), 0.42f, 0.4f, 1.45f, 110f);
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
            }
        }

        void RefreshModDraftModal()
        {
            if (_sim == null || _modDraftModal == null) return;
            for (int i = 0; i < 3; i++)
            {
                bool has = i < _sim.PendingModChoices.Count;
                _modCardObjs[i].SetActive(has);
                if (!has) continue;
                var kind = _sim.PendingModChoices[i];
                var def = GameDefs.GetSeaMod(kind);
                int nextLv = Mathf.Min(2, _sim.GetModLevel(kind) + 1);
                _modCardIcons[i].sprite = UiKit.LoadArtSprite(def.IconArt);
                _modCardTitles[i].text = $"{def.Name}  Lv.{nextLv}";
                _modCardDescs[i].text = nextLv >= 2 ? def.Lv2Desc : def.ShortDesc;
            }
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
                "战船遭深海怪群重创即将沉没！\n本局 ¥0 战利品即将全部沉海归零！", 28,
                new Color(0.68f, 0.12f, 0.10f), TextAnchor.MiddleCenter, true, false);
            _rescueDescText.rectTransform.SetAnchors(0.06f, 0.36f, 0.94f, 0.56f);

            var rescueBtn = UiKit.CreateAdButton("RescueBtn", card.transform, "满血无敌复活 · 震飞海怪！", false, 30, OnClickRescueReviveAd);
            rescueBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.18f, 0.94f, 0.33f);
            _rescueBtnLabel = rescueBtn.GetComponentInChildren<Text>();

            var abandonBtn = UiKit.CreateSkinButton("AbandonBtn", card.transform, "UI/Studio/Ad/ui_btn_soft_cream",
                "放弃战利品漂流返港（仅领 ¥300 救济）", UiKit.InkSub, 25, OnClickAbandonAtSea, null, true, false);
            abandonBtn.GetComponent<RectTransform>().SetAnchors(0.14f, 0.05f, 0.86f, 0.145f);

            _rescueModal.SetActive(false);
        }

        void OnDestroy()
        {
            PortraitViewport.SafeAreaChanged -= ApplyTopSafeLayout;
            if (_livingOceanMat != null) Destroy(_livingOceanMat);
            if (_dynamicLightingMat != null) Destroy(_dynamicLightingMat);
        }

        void ApplyTopSafeLayout()
        {
            if (_safeTopHud == null) return;
            float topFrac = Mathf.Clamp(PortraitViewport.TopSafeDesignPx / PortraitViewport.DesignH, 0.028f, 0.115f);
            float hudBottom = 1f - topFrac - 0.078f;
            _safeTopHud.SetAnchors(0f, hudBottom, 1f, 1f - topFrac);

            if (_missionStripBg != null)
                _missionStripBg.rectTransform.SetAnchors(0.025f, hudBottom - 0.056f, 0.775f, hudBottom - 0.004f);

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
            _camWorldPos = ComputeTargetCameraPos();
            _touchSteerActive = false;
            _steerInput = Vector2.zero;
            ClearAutoNav();
            _pendingRotation = 0;
            _selectedPlacedId = -1;
            _isDraggingLoot = false;
            _smoothedDanger = _sim.SeaDangerLevel;
            _lightningFlashTimer = 0f;
            _stormWaveSpawnAcc = 0f;
            _bowSprayAcc = 0f;
            for (int i = 0; i < _stormWavePool.Count; i++) _stormWavePool[i].Img.gameObject.SetActive(false);
            if (_lightningBoltImg != null) _lightningBoltImg.gameObject.SetActive(false);
            if (_maelstromImg != null) _maelstromImg.gameObject.SetActive(false);
            if (_dragGhostRt != null) _dragGhostRt.gameObject.SetActive(false);
            if (_joyBaseRt != null) _joyBaseRt.gameObject.SetActive(false);

            RebuildWorldEntities();
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
            UpdateLivingSeaAndLighting(0.016f);
            RefreshTopHud();
            RefreshBottomButtons();
        }

        public void TriggerShowcaseLightning(float flashRatio = 0.45f)
        {
            _lightningPeakDuration = 0.36f;
            _lightningFlashTimer = _lightningPeakDuration * Mathf.Clamp01(flashRatio);
            if (_lightningBoltImg != null)
            {
                _lightningBoltRt.anchorMin = new Vector2(0.76f, 0.72f);
                _lightningBoltRt.anchorMax = new Vector2(0.76f, 0.72f);
                _lightningBoltRt.anchoredPosition = Vector2.zero;
                _lightningBoltRt.localRotation = Quaternion.Euler(0f, 0f, -8f);
                _lightningBoltImg.color = new Color(0.84f, 0.96f, 1f, Mathf.Clamp01(flashRatio * 1.45f));
                _lightningBoltImg.gameObject.SetActive(true);
            }
        }

        void RebuildWorldEntities()
        {
            for (int i = _reefLayer.childCount - 1; i >= 0; i--) Destroy(_reefLayer.GetChild(i).gameObject);
            for (int i = _wreckLayer.childCount - 1; i >= 0; i--) Destroy(_wreckLayer.GetChild(i).gameObject);
            for (int i = _monsterLayer.childCount - 1; i >= 0; i--) Destroy(_monsterLayer.GetChild(i).gameObject);
            for (int i = _projectileLayer.childCount - 1; i >= 0; i--) Destroy(_projectileLayer.GetChild(i).gameObject);
            foreach (var kv in _radarWreckDots) if (kv.Value != null) Destroy(kv.Value.gameObject);
            foreach (var kv in _radarMonsterDots) if (kv.Value != null) Destroy(kv.Value.gameObject);
            _wreckVisuals.Clear();
            _monsterVisuals.Clear();
            _projVisuals.Clear();
            _orbVisuals.Clear();
            _overboardVisuals.Clear();
            _modCrateVisuals.Clear();
            _radarWreckDots.Clear();
            _radarMonsterDots.Clear();

            for (int i = 0; i < _orbitMineImgs.Count; i++) _orbitMineImgs[i].gameObject.SetActive(false);
            for (int i = 0; i < _chainArcPool.Count; i++) _chainArcPool[i].Img.gameObject.SetActive(false);
            for (int i = 0; i < _burstPool.Count; i++) _burstPool[i].Img.gameObject.SetActive(false);
            for (int i = 0; i < _floatLabelPool.Count; i++) _floatLabelPool[i].Txt.gameObject.SetActive(false);

            var beamSp = UiKit.LoadArtSprite("Vfx/fx_searchlight_beam");
            var glintSp = UiKit.LoadArtSprite("Vfx/fx_wreck_glint");
            var reefASp = UiKit.LoadArtSprite("Sprites/sea_reef_a");
            var reefBSp = UiKit.LoadArtSprite("Sprites/sea_reef_b");

            // 灯塔安全区（无圈光学绿金灯晕 + 旋转探照灯束 + 翡翠铭牌）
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

            // 中海实绘暗黑玄武岩暗礁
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
            SyncMonstersVisuals();
        }

        void SyncWreckNodes()
        {
            var glintSp = UiKit.LoadArtSprite("Vfx/fx_wreck_glint");
            var starSp = UiKit.LoadArtSprite("Vfx/fx_starburst");
            var arcSp = UiKit.LoadArtSprite("UI/ui_dial_arc_track");
            var blipSp = UiKit.LoadArtSprite("Vfx/fx_bubble_glow");

            for (int i = 0; i < _sim.Wrecks.Count; i++)
            {
                var w = _sim.Wrecks[i];
                if (!_wreckVisuals.TryGetValue(w.Id, out var vis))
                {
                    var root = UiKit.CreateRect("Wreck_" + w.Id, _wreckLayer);
                    root.sizeDelta = new Vector2(210f, 210f);
                    root.anchoredPosition = new Vector2(w.X, w.Y);

                    Color haloCol = GetWreckBeaconColor(w);
                    var halo = UiKit.CreateImage("Halo", root, glintSp, new Color(haloCol.r, haloCol.g, haloCol.b, 0.80f));
                    halo.raycastTarget = false;
                    halo.rectTransform.sizeDelta = new Vector2(236f, 236f);

                    var targetGlint = UiKit.CreateImage("TargetGlint", root, starSp, new Color(1f, 0.92f, 0.46f, 0.92f));
                    targetGlint.raycastTarget = false;
                    targetGlint.rectTransform.sizeDelta = new Vector2(204f, 204f);
                    targetGlint.gameObject.SetActive(false);

                    // 实时海面拉链起吊进度光弧（零切屏点转盘！）
                    var hoistArc = UiKit.CreateImage("HoistArc", root, arcSp, new Color(1f, 0.88f, 0.28f, 0.98f));
                    hoistArc.raycastTarget = false;
                    hoistArc.type = Image.Type.Filled;
                    hoistArc.fillMethod = Image.FillMethod.Radial360;
                    hoistArc.fillOrigin = (int)Image.Origin360.Top;
                    hoistArc.fillClockwise = true;
                    hoistArc.fillAmount = 0f;
                    hoistArc.rectTransform.sizeDelta = new Vector2(236f, 236f);
                    hoistArc.gameObject.SetActive(false);

                    var sp = UiKit.CreateImage("Ship", root, UiKit.LoadArtSprite("Sprites/sea_shipwreck"));
                    sp.raycastTarget = false;
                    sp.rectTransform.sizeDelta = new Vector2(158f, 150f);

                    // 起吊实时百分比暗金高对比铭牌（CR > 9.5，暴风红涡亮光下永远一眼清晰！）
                    var hoistPill = UiKit.CreateSkinPanel("HoistPill", root, "UI/Studio/Pills/pill_obsidian", Color.white, true);
                    hoistPill.raycastTarget = false;
                    hoistPill.rectTransform.anchoredPosition = new Vector2(0f, 96f);
                    hoistPill.rectTransform.sizeDelta = new Vector2(196f, 44f);
                    var hoistTxt = UiKit.CreateText("Pct", hoistPill.transform, "起吊 0%", 24, UiKit.BrightGold,
                        TextAnchor.MiddleCenter, true, true);
                    UiKit.Stretch(hoistTxt.rectTransform, 8f, 2f, 8f, 2f);
                    hoistPill.gameObject.SetActive(false);

                    string tagStr = w.IsLockedChestWreck ? "秘箱沉船" :
                        (w.Tier == LootRarity.Mythic ? "传世大红沉船!" :
                        (w.Tier == LootRarity.Epic ? "珍奇沉船" : "古物沉船"));
                    string pillArt = w.Tier == LootRarity.Mythic ? "UI/Studio/Pills/pill_crimson"
                        : ((w.Tier == LootRarity.Epic || w.IsLockedChestWreck) ? "UI/Studio/Pills/pill_gold" : "UI/Studio/Pills/pill_obsidian");

                    var tagPill = UiKit.CreateSkinPanel("TagPill", root, pillArt, Color.white, true);
                    tagPill.raycastTarget = false;
                    tagPill.rectTransform.anchoredPosition = new Vector2(0f, 94f);
                    tagPill.rectTransform.sizeDelta = new Vector2(204f, 42f);

                    var tag = UiKit.CreateText("Tag", tagPill.transform, tagStr, 24,
                        w.Tier == LootRarity.Mythic ? new Color(1f, 0.96f, 0.68f) : Color.white,
                        TextAnchor.MiddleCenter, true, true);
                    UiKit.Stretch(tag.rectTransform, 10f, 2f, 10f, 2f);

                    vis = new WreckVisual
                    {
                        Root = root, BeaconHalo = halo, TargetGlint = targetGlint, ShipSprite = sp,
                        HoistArc = hoistArc, HoistBadge = hoistPill.gameObject, HoistPctText = hoistTxt,
                        TagBadge = tagPill.gameObject, TagText = tag
                    };
                    _wreckVisuals[w.Id] = vis;

                    var rdot = UiKit.CreateImage("RWreck_" + w.Id, _radarRoot.transform, blipSp, haloCol);
                    rdot.raycastTarget = false;
                    rdot.rectTransform.sizeDelta = new Vector2(w.Tier == LootRarity.Mythic ? 17f : 13f, w.Tier == LootRarity.Mythic ? 17f : 13f);
                    _radarWreckDots[w.Id] = rdot;
                }

                bool visOn = !w.Salvaged;
                vis.Root.gameObject.SetActive(visOn);
                if (visOn)
                {
                    vis.Root.anchoredPosition = new Vector2(w.X, w.Y);
                    bool hoisting = _sim.ActiveHoistWreckId == w.Id;
                    bool targeted = _navTargetWreckId == w.Id || hoisting;
                    float pulse = (targeted ? 1.10f : 0.92f) + 0.14f * Mathf.Sin(Time.unscaledTime * 3.8f + w.PulseSeed);
                    vis.BeaconHalo.rectTransform.localScale = Vector3.one * pulse;
                    vis.BeaconHalo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 24f + w.PulseSeed * 40f) % 360f);
                    vis.TargetGlint.gameObject.SetActive(targeted);
                    if (targeted) vis.TargetGlint.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(Time.unscaledTime * 55f) % 360f);

                    Vector2 rel = new Vector2(w.X, w.Y) - _camWorldPos;
                    bool tagSafe = Mathf.Abs(rel.x) < 280f && rel.y > -460f && rel.y < 360f && _sim.Phase == VoyagePhase.Sailing;

                    // 实时起吊震动与圆弧进度条
                    bool showHoist = w.HoistProgress > 0.01f;
                    vis.HoistArc.gameObject.SetActive(showHoist);
                    vis.HoistBadge.SetActive(hoisting && tagSafe);
                    if (showHoist)
                    {
                        vis.HoistArc.fillAmount = w.HoistProgress;
                        vis.HoistArc.color = w.Tier == LootRarity.Mythic
                            ? new Color(1f, 0.34f, 0.24f, 0.98f)
                            : new Color(1f, 0.88f, 0.28f, 0.98f);
                    }
                    if (hoisting)
                    {
                        vis.HoistPctText.text = $"起吊 {Mathf.RoundToInt(w.HoistProgress * 100f)}%";
                        float shake = Mathf.Sin(Time.unscaledTime * 38f) * 3.5f;
                        vis.ShipSprite.rectTransform.anchoredPosition = new Vector2(shake, 0f);
                    }
                    else
                    {
                        vis.ShipSprite.rectTransform.anchoredPosition = Vector2.zero;
                    }

                    vis.TagBadge.SetActive(tagSafe && !hoisting);
                }

                if (_radarWreckDots.TryGetValue(w.Id, out var rd) && rd != null)
                {
                    rd.gameObject.SetActive(!w.Salvaged);
                    if (!w.Salvaged)
                    {
                        rd.rectTransform.anchoredPosition = WorldToRadarPos(w.X, w.Y);
                        rd.color = GetWreckBeaconColor(w);
                    }
                }
            }
        }

        void SyncMonstersVisuals()
        {
            var miasmaSp = UiKit.LoadArtSprite("Vfx/fx_kraken_miasma");
            var telegraphSp = UiKit.LoadArtSprite("Vfx/fx_boss_telegraph");
            var sonarSp = UiKit.LoadArtSprite("Vfx/fx_sonar_wave");
            var blipSp = UiKit.LoadArtSprite("Vfx/fx_bubble_glow");

            for (int i = 0; i < _sim.Monsters.Count; i++)
            {
                var m = _sim.Monsters[i];
                if (!_monsterVisuals.TryGetValue(m.Id, out var vis))
                {
                    var root = UiKit.CreateRect("Mob_" + m.Id, _monsterLayer);
                    bool isBoss = m.Kind == SeaMonsterKind.KrakenBoss;
                    bool isGalleon = m.Kind == SeaMonsterKind.GhostGalleon;
                    bool isMimic = m.Kind == SeaMonsterKind.MimicLighthouse;
                    bool isShark = m.Kind == SeaMonsterKind.SawShark;
                    bool isEliteHead = isBoss || isGalleon || isMimic;
                    root.sizeDelta = isGalleon ? new Vector2(220f, 260f) : (isBoss ? new Vector2(210f, 210f) : (isMimic ? new Vector2(190f, 210f) : (isShark ? new Vector2(150f, 150f) : new Vector2(110f, 110f))));

                    // 2.5s 电影级深渊红涡双眼破水预警层
                    var tele = UiKit.CreateImage("Telegraph", root, telegraphSp, new Color(1f, 1f, 1f, 0.96f));
                    tele.raycastTarget = false;
                    tele.rectTransform.sizeDelta = new Vector2(276f, 276f);
                    tele.gameObject.SetActive(false);

                    var telePill = UiKit.CreateSkinPanel("TelePill", root, "UI/Studio/Pills/pill_crimson", Color.white, true);
                    telePill.raycastTarget = false;
                    telePill.rectTransform.anchoredPosition = new Vector2(0f, 158f);
                    telePill.rectTransform.sizeDelta = new Vector2(236f, 44f);
                    var teleTxt = UiKit.CreateText("Txt", telePill.transform, "巨妖破水 2.5s", 24, new Color(1f, 0.96f, 0.72f),
                        TextAnchor.MiddleCenter, true, true);
                    UiKit.Stretch(teleTxt.rectTransform, 8f, 2f, 8f, 2f);
                    telePill.gameObject.SetActive(false);

                    Image miasma = null;
                    if (isBoss || isGalleon || isMimic)
                    {
                        var auraSp = isBoss ? miasmaSp : UiKit.LoadArtSprite("Vfx/fx_wreck_glint");
                        Color auraCol = isBoss
                            ? new Color(1f, 0.24f, 0.24f, 0.78f)
                            : (isGalleon ? new Color(0.32f, 1f, 0.78f, 0.72f) : new Color(0.42f, 1f, 0.76f, 0.48f));
                        miasma = UiKit.CreateImage("Miasma", root, auraSp, auraCol);
                        miasma.raycastTarget = false;
                        miasma.rectTransform.sizeDelta = isGalleon ? new Vector2(280f, 280f) : new Vector2(250f, 250f);
                    }

                    var stunWave = UiKit.CreateImage("StunWave", root, sonarSp, new Color(0.36f, 0.98f, 1f, 0.85f));
                    stunWave.raycastTarget = false;
                    stunWave.rectTransform.sizeDelta = isEliteHead ? new Vector2(216f, 216f) : new Vector2(128f, 128f);
                    stunWave.gameObject.SetActive(false);

                    string spPath = isBoss ? "Sprites/sea_kraken"
                        : (isGalleon ? "Sprites/sea_ghost_galleon"
                        : (isMimic ? (m.MimicDisguised ? "Sprites/sea_lighthouse" : "Sprites/sea_mimic_lighthouse")
                        : (isShark ? "Sprites/mob_abyss_shark" : "Sprites/mob_abyss_piranha")));
                    var body = UiKit.CreateImage("SeaMobSprite", root, UiKit.LoadArtSprite(spPath), Color.white);
                    body.raycastTarget = false;
                    body.preserveAspect = true;
                    body.rectTransform.sizeDelta = isGalleon ? new Vector2(142f, 248f)
                        : (isBoss ? new Vector2(186f, 178f)
                        : (isMimic ? new Vector2(174f, 198f)
                        : (isShark ? new Vector2(92f, 168f) : new Vector2(72f, 124f))));

                    // 世界空间雕塑高对比血条（严格高于海怪旋转外接圆，360° 游动绝不压画！）
                    var hpTrack = UiKit.CreateSkinPanel("HpTrack", root, "UI/ui_hp_frame_dark", Color.white, true);
                    hpTrack.pixelsPerUnitMultiplier = isEliteHead ? 3.0f : 3.8f;
                    hpTrack.raycastTarget = false;
                    hpTrack.rectTransform.sizeDelta = isEliteHead ? new Vector2(198f, 36f) : (isShark ? new Vector2(132f, 28f) : new Vector2(106f, 24f));
                    hpTrack.rectTransform.anchoredPosition = new Vector2(0f, isGalleon ? 148f : (isBoss ? 126f : (isMimic ? 126f : (isShark ? 108f : 86f))));
                    var hpFill = UiKit.CreateSkinPanel("Fill", hpTrack.transform, "UI/ui_hp_fill_enemy", Color.white, true);
                    hpFill.pixelsPerUnitMultiplier = 2.6f;
                    hpFill.raycastTarget = false;
                    hpFill.rectTransform.SetAnchors(0.05f, 0.16f, 0.95f, 0.84f);
                    Text hpNum = null;
                    if (isEliteHead)
                    {
                        hpNum = UiKit.CreateText("HpNum", hpTrack.transform, $"{m.Hp}/{m.MaxHp}", 24, UiKit.BrightIvory,
                            TextAnchor.MiddleCenter, true, true, UiKit.OceanOutline);
                        UiKit.Stretch(hpNum.rectTransform, 6f, 0f, 6f, 0f);
                    }
                    hpTrack.gameObject.SetActive(isBoss || isGalleon);

                    GameObject bossTagObj = null;
                    Text bossTagTxt = null;
                    if (isEliteHead)
                    {
                        string tagArt = isGalleon ? "UI/Studio/Pills/pill_obsidian" : "UI/Studio/Pills/pill_crimson";
                        string tagStr = isGalleon ? "幽灵宝船" : (isMimic ? "拟态灯妖" : "深渊巨妖");
                        var bPill = UiKit.CreateSkinPanel("BossTag", root, tagArt, Color.white, true);
                        bPill.raycastTarget = false;
                        bPill.rectTransform.sizeDelta = new Vector2(188f, 44f);
                        bPill.rectTransform.anchoredPosition = new Vector2(0f, isGalleon ? 194f : 172f);
                        bossTagTxt = UiKit.CreateText("T", bPill.transform, tagStr, 24,
                            UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                        UiKit.Stretch(bossTagTxt.rectTransform, 10f, 2f, 10f, 2f);
                        bossTagObj = bPill.gameObject;
                    }

                    var stunTxt = UiKit.CreateText("Stun", root, "晕眩!", 24, new Color(0.45f, 0.98f, 1f),
                        TextAnchor.MiddleCenter, true, true);
                    stunTxt.rectTransform.anchoredPosition = new Vector2(0f, isEliteHead ? -104f : -66f);
                    stunTxt.rectTransform.sizeDelta = new Vector2(160f, 38f);
                    stunTxt.gameObject.SetActive(false);

                    vis = new MonsterVisual
                    {
                        Root = root, TelegraphVortex = tele, TelegraphBadge = telePill.gameObject, TelegraphText = teleTxt,
                        MiasmaSwirl = miasma, StunWave = stunWave, Body = body,
                        HpBarRoot = hpTrack.gameObject, HpFill = hpFill, HpText = hpNum,
                        BossTagObj = bossTagObj, BossTagText = bossTagTxt, StunTag = stunTxt,
                        LastMimicDisguised = m.MimicDisguised,
                    };
                    _monsterVisuals[m.Id] = vis;

                    Color rCol = isBoss ? new Color(1f, 0.18f, 0.18f, 1f)
                        : (isGalleon ? new Color(1f, 0.90f, 0.28f, 1f)
                        : (isMimic ? new Color(0.32f, 1f, 0.62f, 0.92f)
                        : (isShark ? new Color(1f, 0.56f, 0.22f, 1f) : new Color(1f, 0.80f, 0.36f, 0.85f))));
                    var rdot = UiKit.CreateImage("RMob_" + m.Id, _radarRoot.transform, blipSp, rCol);
                    rdot.raycastTarget = false;
                    rdot.rectTransform.sizeDelta = isEliteHead ? new Vector2(18f, 18f) : new Vector2(11f, 11f);
                    _radarMonsterDots[m.Id] = rdot;
                }

                bool isTelegraph = m.TelegraphTimer > 0f;
                bool showAny = m.Alive || isTelegraph;
                vis.Root.gameObject.SetActive(showAny);

                if (showAny)
                {
                    vis.Root.anchoredPosition = new Vector2(m.X, m.Y);
                    Vector2 mRel = new Vector2(m.X, m.Y) - _camWorldPos;
                    bool badgeInView = _sim.Phase == VoyagePhase.Sailing && Mathf.Abs(mRel.x) < 300f && mRel.y > -460f && mRel.y < 330f;

                    vis.TelegraphVortex.gameObject.SetActive(isTelegraph);
                    vis.TelegraphBadge.SetActive(isTelegraph && badgeInView);
                    if (isTelegraph)
                    {
                        float u = 1f - Mathf.Clamp01(m.TelegraphTimer / VoyageSim.BossTelegraphDuration);
                        float sc = Mathf.Lerp(0.62f, 1.24f, u) + 0.08f * Mathf.Sin(Time.unscaledTime * 14f);
                        vis.TelegraphVortex.rectTransform.localScale = Vector3.one * sc;
                        vis.TelegraphVortex.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(Time.unscaledTime * 95f) % 360f);
                        vis.TelegraphText.text = $"巨妖破水 {m.TelegraphTimer:0.0}s";
                    }

                    vis.Body.gameObject.SetActive(m.Alive);
                    if (vis.MiasmaSwirl != null) vis.MiasmaSwirl.gameObject.SetActive(m.Alive);

                    // 拟态假灯塔伪装 <-> 识破现形动态切换立绘与警示牌！
                    if (m.Kind == SeaMonsterKind.MimicLighthouse && vis.LastMimicDisguised != m.MimicDisguised)
                    {
                        vis.LastMimicDisguised = m.MimicDisguised;
                        vis.Body.sprite = UiKit.LoadArtSprite(m.MimicDisguised ? "Sprites/sea_lighthouse" : "Sprites/sea_mimic_lighthouse");
                        if (vis.MiasmaSwirl != null)
                            vis.MiasmaSwirl.color = m.MimicDisguised ? new Color(0.42f, 1f, 0.76f, 0.48f) : new Color(1f, 0.22f, 0.28f, 0.82f);
                    }

                    bool showBossTag = m.Alive && badgeInView && (m.Kind != SeaMonsterKind.MimicLighthouse || !m.MimicDisguised || m.MimicRevealProgress > 0.05f);
                    if (vis.BossTagObj != null)
                    {
                        vis.BossTagObj.SetActive(showBossTag);
                        if (showBossTag && m.Kind == SeaMonsterKind.MimicLighthouse && vis.BossTagText != null)
                        {
                            vis.BossTagText.text = m.MimicDisguised
                                ? $"识破 {Mathf.RoundToInt(m.MimicRevealProgress * 100f)}%"
                                : "拟态灯妖";
                        }
                    }

                    if (m.Alive)
                    {
                        if (m.Kind == SeaMonsterKind.KrakenBoss || m.Kind == SeaMonsterKind.MimicLighthouse)
                        {
                            float pulse = m.MimicDisguised
                                ? (1f + 0.03f * Mathf.Sin(Time.unscaledTime * 11f))
                                : (0.94f + 0.08f * Mathf.Sin(Time.unscaledTime * 5.2f + m.Id));
                            vis.Body.rectTransform.localScale = Vector3.one * pulse;
                            vis.Body.rectTransform.localRotation = Quaternion.identity;
                            if (m.MimicDisguised && m.MimicRevealProgress > 0.05f)
                                vis.Body.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 42f) * 4f, 0f);
                            else
                                vis.Body.rectTransform.anchoredPosition = Vector2.zero;
                            if (vis.MiasmaSwirl != null)
                                vis.MiasmaSwirl.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(Time.unscaledTime * 42f) % 360f);
                        }
                        else if (m.Kind == SeaMonsterKind.GhostGalleon)
                        {
                            vis.Body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, m.AngleDeg - 90f);
                            vis.Body.rectTransform.localScale = Vector3.one;
                            if (vis.MiasmaSwirl != null)
                                vis.MiasmaSwirl.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 28f) % 360f);
                        }
                        else
                        {
                            // 鱼怪与锯齿鲨朝真实游动方向摆尾游弋！
                            float wag = Mathf.Sin(Time.unscaledTime * 9.5f + m.Id * 1.7f) * 6.5f;
                            vis.Body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, m.AngleDeg - 90f + wag);
                        }

                        // 受击闪白高亮反馈（伪装灯塔带诡异青绿微闪！）
                        vis.Body.color = m.HitFlashTimer > 0f
                            ? new Color(1f, 0.96f, 0.68f, 1f)
                            : (m.MimicDisguised ? new Color(0.84f, 1f, 0.88f, 1f) : Color.white);
                        if (m.HitFlashTimer > 0f)
                            vis.Body.rectTransform.localScale = Vector3.one * 1.12f;
                        else if (m.Kind != SeaMonsterKind.KrakenBoss && m.Kind != SeaMonsterKind.MimicLighthouse)
                            vis.Body.rectTransform.localScale = Vector3.one;

                        bool showHp = badgeInView && !m.MimicDisguised && (m.Kind == SeaMonsterKind.KrakenBoss || m.Kind == SeaMonsterKind.GhostGalleon || m.Kind == SeaMonsterKind.MimicLighthouse || m.Hp < m.MaxHp || m.Alerted);
                        vis.HpBarRoot.SetActive(showHp);
                        if (showHp)
                        {
                            float ratio = Mathf.Clamp01(m.Hp / (float)Mathf.Max(1, m.MaxHp));
                            vis.HpFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.05f, 0.95f, Mathf.Max(0.05f, ratio)), 0.84f);
                            if (vis.HpText != null) vis.HpText.text = $"{m.Hp}/{m.MaxHp}";
                        }

                        bool stunned = m.StunTimer > 0f;
                        vis.StunWave.gameObject.SetActive(stunned);
                        vis.StunTag.gameObject.SetActive(stunned && badgeInView);
                        if (stunned)
                        {
                            vis.StunWave.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 95f) % 360f);
                            vis.StunTag.text = $"晕眩 {m.StunTimer:0.0}s";
                        }
                    }
                    else
                    {
                        vis.HpBarRoot.SetActive(false);
                        vis.StunWave.gameObject.SetActive(false);
                        vis.StunTag.gameObject.SetActive(false);
                    }
                }

                if (_radarMonsterDots.TryGetValue(m.Id, out var rdot2) && rdot2 != null)
                {
                    rdot2.gameObject.SetActive(showAny);
                    if (showAny)
                    {
                        rdot2.rectTransform.anchoredPosition = WorldToRadarPos(m.X, m.Y);
                        if (m.Kind == SeaMonsterKind.KrakenBoss)
                        {
                            float p = 0.85f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f);
                            rdot2.rectTransform.localScale = Vector3.one * p;
                        }
                    }
                }
            }
        }

        void SyncProjectilesAndOrbs()
        {
            var harpoonSp = UiKit.LoadArtSprite("Sprites/proj_harpoon");
            var coinSp = UiKit.LoadArtSprite("UI/Icons/icon_coin");
            var glintSp = UiKit.LoadArtSprite("Vfx/fx_coin_glint");

            // 同步鱼叉弹道
            var activeProjIds = new HashSet<int>();
            for (int i = 0; i < _sim.Projectiles.Count; i++)
            {
                var p = _sim.Projectiles[i];
                if (!p.Alive) continue;
                activeProjIds.Add(p.Id);
                if (!_projVisuals.TryGetValue(p.Id, out var rt))
                {
                    var img = UiKit.CreateImage("Proj_" + p.Id, _projectileLayer, harpoonSp,
                        p.IsCrit ? new Color(1f, 0.94f, 0.44f, 1f) : Color.white);
                    img.raycastTarget = false;
                    img.preserveAspect = true;
                    rt = img.rectTransform;
                    rt.sizeDelta = p.IsCrit ? new Vector2(26f, 86f) : new Vector2(20f, 72f);
                    _projVisuals[p.Id] = rt;
                }
                rt.anchoredPosition = new Vector2(p.X, p.Y);
                rt.localRotation = Quaternion.Euler(0f, 0f, p.AngleDeg - 90f);
            }
            var removeProj = new List<int>();
            foreach (var kv in _projVisuals)
                if (!activeProjIds.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value.gameObject); removeProj.Add(kv.Key); }
            for (int i = 0; i < removeProj.Count; i++) _projVisuals.Remove(removeProj[i]);

            // 同步磁吸金币球
            var activeOrbIds = new HashSet<int>();
            for (int i = 0; i < _sim.GoldOrbs.Count; i++)
            {
                var o = _sim.GoldOrbs[i];
                if (!o.Alive) continue;
                activeOrbIds.Add(o.Id);
                if (!_orbVisuals.TryGetValue(o.Id, out var rt))
                {
                    rt = UiKit.CreateRect("Orb_" + o.Id, _projectileLayer);
                    rt.sizeDelta = new Vector2(46f, 46f);
                    var g = UiKit.CreateImage("G", rt, glintSp, new Color(1f, 0.88f, 0.36f, 0.86f));
                    g.raycastTarget = false;
                    UiKit.Stretch(g.rectTransform);
                    var c = UiKit.CreateImage("C", rt, coinSp, Color.white);
                    c.raycastTarget = false;
                    UiKit.Stretch(c.rectTransform, 6f, 6f, 6f, 6f);
                    _orbVisuals[o.Id] = rt;
                }
                rt.anchoredPosition = new Vector2(o.X, o.Y);
            }
            var removeOrb = new List<int>();
            foreach (var kv in _orbVisuals)
                if (!activeOrbIds.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value.gameObject); removeOrb.Add(kv.Key); }
            for (int i = 0; i < removeOrb.Count; i++) _orbVisuals.Remove(removeOrb[i]);

            // 同步环绕浮雷（仅在海面航行态显示，弹窗/船舱抽屉开启时隐藏杜绝跨层穿透！）
            for (int i = 0; i < _orbitMineImgs.Count; i++)
            {
                bool on = i < _sim.OrbitMines.Count && _sim.Phase == VoyagePhase.Sailing;
                _orbitMineImgs[i].gameObject.SetActive(on);
                if (!on) continue;
                var mine = _sim.OrbitMines[i];
                _orbitMineImgs[i].rectTransform.anchoredPosition = new Vector2(mine.X, mine.Y);
                _orbitMineImgs[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 115f + i * 90f) % 360f);
                _orbitMineImgs[i].color = mine.Ready ? Color.white : new Color(0.55f, 0.65f, 0.72f, 0.36f);
            }

            // 同步海面掉落「深海改装箱」（驶过即弹出 3 选 1 战船构筑！）
            var buoySp = UiKit.LoadArtSprite("Sprites/prop_overboard_buoy");
            var activeCrateIds = new HashSet<int>();
            for (int i = 0; i < _sim.ModCrates.Count; i++)
            {
                var cr = _sim.ModCrates[i];
                if (!cr.Alive) continue;
                activeCrateIds.Add(cr.Id);
                if (!_modCrateVisuals.TryGetValue(cr.Id, out var rt))
                {
                    rt = UiKit.CreateRect("ModCrate_" + cr.Id, _projectileLayer);
                    rt.sizeDelta = new Vector2(92f, 92f);
                    var aura = UiKit.CreateImage("A", rt, glintSp, new Color(0.42f, 1f, 0.84f, 0.92f));
                    aura.raycastTarget = false;
                    aura.rectTransform.sizeDelta = new Vector2(132f, 132f);
                    var ic = UiKit.CreateImage("Ic", rt, buoySp, Color.white);
                    ic.raycastTarget = false;
                    UiKit.Stretch(ic.rectTransform, 6f, 6f, 6f, 6f);
                    var pill = UiKit.CreateSkinPanel("P", rt, "UI/Studio/Pills/pill_jade", Color.white, true);
                    pill.raycastTarget = false;
                    pill.rectTransform.sizeDelta = new Vector2(126f, 36f);
                    pill.rectTransform.anchoredPosition = new Vector2(0f, 58f);
                    var pt = UiKit.CreateText("T", pill.transform, "改装箱", 24, UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
                    UiKit.Stretch(pt.rectTransform, 4f, 2f, 4f, 2f);
                    _modCrateVisuals[cr.Id] = rt;
                }
                float bob = Mathf.Sin(Time.unscaledTime * 5.2f + cr.Id) * 5f;
                rt.anchoredPosition = new Vector2(cr.X, cr.Y + bob);
                var pTr = rt.Find("P");
                if (pTr != null)
                {
                    Vector2 cRel = new Vector2(cr.X, cr.Y) - _camWorldPos;
                    bool nearBoatOrMine = VoyageSim.Dist(_sim.BoatX, _sim.BoatY, cr.X, cr.Y) < 185f;
                    bool showLbl = _sim.Phase == VoyagePhase.Sailing && !nearBoatOrMine && Mathf.Abs(cRel.x) < 300f && cRel.y > -460f && cRel.y < 340f;
                    pTr.gameObject.SetActive(showLbl);
                }
            }
            var rmCrates = new List<int>();
            foreach (var kv in _modCrateVisuals)
                if (!activeCrateIds.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value.gameObject); rmCrates.Add(kv.Key); }
            for (int i = 0; i < rmCrates.Count; i++) _modCrateVisuals.Remove(rmCrates[i]);

            // 同步受击震落入海的漂浮宝物（12s 紧急抢捞倒计时！）
            var activeObIds = new HashSet<int>();
            for (int i = 0; i < _sim.OverboardLoots.Count; i++)
            {
                var ob = _sim.OverboardLoots[i];
                if (!ob.Alive) continue;
                activeObIds.Add(ob.Id);
                if (!_overboardVisuals.TryGetValue(ob.Id, out var ov))
                {
                    var rt = UiKit.CreateRect("Overboard_" + ob.Id, _projectileLayer);
                    rt.sizeDelta = new Vector2(102f, 102f);
                    var aura = UiKit.CreateImage("A", rt, glintSp, new Color(1f, 0.36f, 0.24f, 0.94f));
                    aura.raycastTarget = false;
                    aura.rectTransform.sizeDelta = new Vector2(148f, 148f);
                    var crate = UiKit.CreateImage("B", rt, buoySp, Color.white);
                    crate.raycastTarget = false;
                    UiKit.Stretch(crate.rectTransform, 10f, 10f, 10f, 10f);
                    var ic = UiKit.CreateImage("L", rt, UiKit.LoadArtSprite("Sprites/" + ob.Item.Def.SpriteName), Color.white);
                    ic.raycastTarget = false;
                    ic.preserveAspect = true;
                    ic.rectTransform.sizeDelta = new Vector2(56f, 56f);
                    ic.rectTransform.anchoredPosition = new Vector2(0f, 14f);
                    var pill = UiKit.CreateSkinPanel("P", rt, "UI/Studio/Pills/pill_crimson", Color.white, true);
                    pill.raycastTarget = false;
                    pill.rectTransform.sizeDelta = new Vector2(142f, 38f);
                    pill.rectTransform.anchoredPosition = new Vector2(0f, 64f);
                    var tt = UiKit.CreateText("T", pill.transform, "速捞 12s", 24, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                    UiKit.Stretch(tt.rectTransform, 4f, 2f, 4f, 2f);
                    ov = new OverboardVisual { Root = rt, LootIcon = ic, TimerTxt = tt };
                    _overboardVisuals[ob.Id] = ov;
                }
                float bob = Mathf.Sin(Time.unscaledTime * 7.5f + ob.Id) * 6f;
                ov.Root.anchoredPosition = new Vector2(ob.X, ob.Y + bob);
                ov.TimerTxt.text = $"速捞 {Mathf.CeilToInt(ob.Life)}s";
                var opTr = ov.Root.Find("P");
                if (opTr != null)
                {
                    Vector2 oRel = new Vector2(ob.X, ob.Y) - _camWorldPos;
                    bool showLbl = _sim.Phase == VoyagePhase.Sailing && Mathf.Abs(oRel.x) < 300f && oRel.y > -460f && oRel.y < 340f;
                    opTr.gameObject.SetActive(showLbl);
                }
            }
            var rmOb = new List<int>();
            foreach (var kv in _overboardVisuals)
                if (!activeObIds.Contains(kv.Key)) { if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject); rmOb.Add(kv.Key); }
            for (int i = 0; i < rmOb.Count; i++) _overboardVisuals.Remove(rmOb[i]);
        }

        Color GetWreckBeaconColor(WreckNode w)
        {
            if (w.IsLockedChestWreck) return new Color(0.86f, 0.36f, 0.98f, 0.92f);
            return w.Tier switch
            {
                LootRarity.Mythic => new Color(1f, 0.24f, 0.18f, 0.98f),
                LootRarity.Epic => new Color(0.76f, 0.38f, 1f, 0.90f),
                LootRarity.Rare => new Color(0.28f, 0.86f, 1f, 0.88f),
                _ => new Color(0.32f, 0.94f, 0.58f, 0.86f),
            };
        }

        void Update()
        {
            if (_sim == null || !gameObject.activeInHierarchy) return;
            if (VfxOverlay.Instance != null && VfxOverlay.Instance.IsInHitStop) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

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

            if (Input.GetKeyDown(KeyCode.Q)) OnClickSonarPulse();
            if (Input.GetKeyDown(KeyCode.E)) OnClickTurboDash();

            _sim.Step(dt, move.x, move.y, out bool hitTaken, out _);
            ProcessSimCombatEvents();

            if (hitTaken)
            {
                TriggerShake(0.34f, 20f);
                _boatHpFlashTimer = 0.28f;
                AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.92f);
                PlatformService.VibrateMedium();
                SpawnWorldFloatLabel("耐久 -1", new Vector2(_sim.BoatX, _sim.BoatY + 148f),
                    new Color(1f, 0.34f, 0.28f), 32);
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
            RefreshTopHud();
            RefreshBottomButtons();
        }

        void ProcessSimCombatEvents()
        {
            // 同帧击杀去重：若同一坐标同帧同时触发 MonsterHit + MonsterKilled，优先弹金光击杀赏金字，杜绝压字！
            var killedPositions = new List<Vector2>();
            for (int i = 0; i < _sim.FrameEvents.Count; i++)
            {
                if (_sim.FrameEvents[i].Kind == SimEventKind.MonsterKilled)
                    killedPositions.Add(new Vector2(_sim.FrameEvents[i].X, _sim.FrameEvents[i].Y));
            }

            for (int i = 0; i < _sim.FrameEvents.Count; i++)
            {
                var ev = _sim.FrameEvents[i];
                switch (ev.Kind)
                {
                    case SimEventKind.HarpoonFired:
                        AudioManager.Instance?.PlaySfx("sfx_click", 0.42f, 1.35f);
                        SpawnWorldBurst("Vfx/fx_muzzle_flash", new Vector2(ev.X, ev.Y), 76f,
                            new Color(1f, 0.88f, 0.42f, 0.95f), 0.16f, 0.65f, 1.25f, 0f);
                        break;
                    case SimEventKind.MonsterHit:
                        AudioManager.Instance?.PlaySfx("sfx_fish_hit", ev.IsCrit ? 0.72f : 0.48f, ev.IsCrit ? 1.18f : 0.98f);
                        SpawnWorldBurst("Vfx/fx_hit_impact", new Vector2(ev.X, ev.Y), ev.IsCrit ? 116f : 86f,
                            ev.IsCrit ? new Color(1f, 0.90f, 0.38f, 0.98f) : new Color(0.55f, 0.96f, 1f, 0.94f), 0.24f, 0.55f, 1.30f, 120f);
                        bool killedHere = false;
                        for (int k = 0; k < killedPositions.Count; k++)
                            if ((killedPositions[k] - new Vector2(ev.X, ev.Y)).sqrMagnitude < 6400f) { killedHere = true; break; }
                        if (!killedHere)
                        {
                            // 偏移至受击侧翼上方，避免在飘升轨迹中压盖怪物头顶血条数字！
                            float sideX = (ev.X >= _sim.BoatX ? 96f : -96f);
                            SpawnWorldFloatLabel(ev.IsCrit ? $"-{ev.Value}!" : $"-{ev.Value}", new Vector2(ev.X + sideX, ev.Y - 12f),
                                ev.IsCrit ? new Color(1f, 0.90f, 0.28f) : Color.white, ev.IsCrit ? 30 : 25);
                        }
                        break;
                    case SimEventKind.MonsterKilled:
                        AudioManager.Instance?.PlaySfx(ev.IsCrit ? "sfx_crit_burst" : "sfx_fish_catch", ev.IsCrit ? 0.98f : 0.82f);
                        PlatformService.VibrateLight();
                        if (ev.IsCrit)
                        {
                            VfxOverlay.Instance?.TriggerHitStop(0.06f);
                            TriggerShake(0.32f, 18f);
                        }
                        else
                        {
                            TriggerShake(0.12f, 7f);
                        }
                        SpawnWorldBurst("Vfx/fx_hit_impact", new Vector2(ev.X, ev.Y), ev.IsCrit ? 260f : 145f,
                            ev.IsCrit ? new Color(1f, 0.86f, 0.30f, 1f) : new Color(0.42f, 0.98f, 1f, 0.96f), 0.42f, 0.45f, 1.45f, 90f);
                        SpawnWorldFloatLabel(ev.IsCrit ? $"屠妖 +¥{ev.Value:N0}!" : $"+¥{ev.Value}", new Vector2(ev.X, ev.Y + 48f),
                            new Color(1f, 0.92f, 0.40f), ev.IsCrit ? 34 : 28);
                        break;
                    case SimEventKind.CoinCollected:
                        AudioManager.Instance?.PlayCoinCombo(0.52f);
                        SpawnWorldBurst("Vfx/fx_coin_glint", new Vector2(_sim.BoatX, _sim.BoatY), 96f,
                            new Color(1f, 0.92f, 0.44f, 0.92f), 0.24f, 0.55f, 1.25f, 140f);
                        break;
                    case SimEventKind.HoistStarted:
                        AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.72f);
                        SpawnWorldFloatLabel("拉链起吊!", new Vector2(ev.X, ev.Y + 148f), new Color(1f, 0.92f, 0.44f), 26);
                        break;
                    case SimEventKind.LootAutoPacked:
                        AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.90f);
                        PlatformService.VibrateLight();
                        SpawnWorldBurst("Vfx/fx_coin_glint", new Vector2(ev.X, ev.Y), 190f,
                            new Color(0.56f, 1f, 0.76f, 0.96f), 0.45f, 0.45f, 1.40f, 80f);
                        SpawnWorldFloatLabel($"+¥{ev.Value:N0} 入舱!", new Vector2(ev.X, ev.Y + 128f),
                            new Color(0.56f, 1f, 0.78f), 30);
                        break;
                    case SimEventKind.LootNeedsPacking:
                        AudioManager.Instance?.PlayHighReward(ev.IsCrit ? "sfx_crit_burst" : "sfx_chest_open", 0.95f);
                        PlatformService.VibrateMedium();
                        break;
                    case SimEventKind.BossTelegraph:
                        AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.90f, 0.85f);
                        TriggerShake(0.26f, 12f);
                        PlatformService.VibrateMedium();
                        break;
                    case SimEventKind.BossBreached:
                        AudioManager.Instance?.PlaySfx("sfx_shark_roar", 1.0f, 1.05f);
                        TriggerShake(0.36f, 20f);
                        SpawnWorldBurst("Vfx/fx_splash", new Vector2(ev.X, ev.Y), 280f,
                            new Color(1f, 0.34f, 0.28f, 0.96f), 0.52f, 0.45f, 1.50f, 0f);
                        break;
                    case SimEventKind.LightningStrike:
                        TriggerStormLightningVisual(ev.X, ev.Y, ev.Value >= 2);
                        break;
                    case SimEventKind.MaelstromAwakened:
                        AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.76f, 0.72f);
                        TriggerShake(0.28f, 13f);
                        SpawnWorldFloatLabel("深渊漩涡苏醒!", new Vector2(ev.X, ev.Y + 152f),
                            new Color(1f, 0.44f, 0.34f), 30);
                        break;
                    case SimEventKind.ChainLightningArc:
                        SpawnChainLightningArc(new Vector2(ev.AuxX, ev.AuxY), new Vector2(ev.X, ev.Y));
                        break;
                    case SimEventKind.MineExploded:
                        AudioManager.Instance?.PlaySfx(ev.IsCrit ? "sfx_crit_burst" : "sfx_fish_hit", ev.IsCrit ? 0.90f : 0.56f, 0.85f);
                        if (ev.IsCrit) TriggerShake(0.22f, 13f);
                        SpawnWorldBurst("Vfx/fx_mine_explosion", new Vector2(ev.X, ev.Y), ev.IsCrit ? 220f : 122f,
                            Color.white, ev.IsCrit ? 0.38f : 0.24f, 0.45f, 1.38f, 40f);
                        break;
                    case SimEventKind.RamImpact:
                        AudioManager.Instance?.PlaySfx("sfx_crit_burst", 0.92f, 1.10f);
                        TriggerShake(0.24f, 15f);
                        SpawnWorldBurst("Vfx/fx_mine_explosion", new Vector2(ev.X, ev.Y), 205f,
                            new Color(1f, 0.92f, 0.58f, 0.98f), 0.34f, 0.45f, 1.35f, 70f);
                        SpawnWorldFloatLabel($"撞角 -{ev.Value}!", new Vector2(ev.X, ev.Y + 54f),
                            UiKit.BrightGold, 30);
                        break;
                    case SimEventKind.LootKnockedOverboard:
                        AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.96f, 0.76f);
                        TriggerShake(0.32f, 16f);
                        SpawnWorldFloatLabel("宝物落海! 速捞!", new Vector2(ev.X, ev.Y + 92f),
                            new Color(1f, 0.36f, 0.26f), 30);
                        break;
                    case SimEventKind.LootRecovered:
                        AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.96f);
                        SpawnWorldBurst("Vfx/fx_starburst", new Vector2(ev.X, ev.Y), 175f,
                            new Color(0.55f, 1f, 0.78f, 0.95f), 0.36f, 0.4f, 1.3f, 80f);
                        SpawnWorldFloatLabel("失而复得!", new Vector2(ev.X, ev.Y + 128f), UiKit.BrightJade, 30);
                        break;
                    case SimEventKind.MimicExposed:
                        AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.96f, 1.12f);
                        TriggerShake(0.30f, 15f);
                        SpawnWorldBurst("Vfx/fx_mine_explosion", new Vector2(ev.X, ev.Y), 250f,
                            new Color(0.95f, 0.32f, 0.45f, 0.96f), 0.46f, 0.42f, 1.45f, 65f);
                        SpawnWorldFloatLabel("拟态灯妖现形!", new Vector2(ev.X, ev.Y + 145f), new Color(1f, 0.44f, 0.36f), 32);
                        break;
                    case SimEventKind.GhostGalleonSunk:
                        AudioManager.Instance?.PlayHighReward("sfx_crit_burst", 1.0f);
                        VfxOverlay.Instance?.TriggerHitStop(0.06f);
                        TriggerShake(0.38f, 20f);
                        SpawnWorldBurst("Vfx/fx_starburst", new Vector2(ev.X, ev.Y), 320f,
                            new Color(1f, 0.90f, 0.38f, 1f), 0.55f, 0.40f, 1.55f, 90f);
                        break;
                    case SimEventKind.BloodTideEscapeStarted:
                        AudioManager.Instance?.PlaySfx("sfx_sonar_ping", 0.96f, 0.72f);
                        TriggerShake(0.30f, 14f);
                        PlatformService.VibrateMedium();
                        break;
                    case SimEventKind.ModDraftReady:
                        AudioManager.Instance?.PlaySfx("sfx_chest_open", 0.92f);
                        PlatformService.VibrateLight();
                        break;
                }
            }
        }

        void SpawnChainLightningArc(Vector2 fromWorld, Vector2 toWorld)
        {
            ChainArcFx slot = _chainArcPool[0];
            for (int i = 0; i < _chainArcPool.Count; i++)
                if (!_chainArcPool[i].Img.gameObject.activeSelf) { slot = _chainArcPool[i]; break; }
            Vector2 diff = toWorld - fromWorld;
            float len = Mathf.Clamp(diff.magnitude, 72f, 340f);
            // 严格匹配原图 412x192 (2.15:1) 等比缩放，杜绝任何拉伸变形告警！
            float h = Mathf.Clamp(len / 2.15f, 34f, 158f);
            float ang = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            slot.Rt.anchoredPosition = fromWorld;
            slot.Rt.sizeDelta = new Vector2(len, h);
            slot.Rt.localRotation = Quaternion.Euler(0f, 0f, ang);
            slot.Age = 0f;
            slot.Life = 0.24f;
            slot.Img.color = new Color(0.76f, 0.98f, 1f, 0.98f);
            slot.Img.gameObject.SetActive(true);
        }

        void TriggerStormLightningVisual(float worldX, float worldY, bool heavy)
        {
            _lightningPeakDuration = heavy ? 0.32f : 0.24f;
            _lightningFlashTimer = _lightningPeakDuration;
            if (_lightningBoltImg != null)
            {
                float anchorX = Mathf.Clamp(0.5f + (worldX - _camWorldPos.x) / 960f, 0.20f, 0.84f);
                _lightningBoltRt.anchorMin = new Vector2(anchorX, 0.72f);
                _lightningBoltRt.anchorMax = new Vector2(anchorX, 0.72f);
                _lightningBoltRt.anchoredPosition = Vector2.zero;
                _lightningBoltRt.localScale = new Vector3(UnityEngine.Random.value > 0.5f ? 1f : -1f, 1f, 1f);
                _lightningBoltRt.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-14f, 14f));
                _lightningBoltImg.color = new Color(0.86f, 0.96f, 1f, 0.92f);
                _lightningBoltImg.gameObject.SetActive(true);
            }
            if (heavy) TriggerShake(0.18f, 8f);
            AudioManager.Instance?.PlaySfx("sfx_dive_splash", heavy ? 0.58f : 0.38f, 0.52f);
        }

        void SpawnWorldBurst(string artPath, Vector2 worldPos, float sizePx, Color col, float life, float s0, float s1, float rotSpd)
        {
            WorldBurstFx slot = _burstPool[0];
            for (int i = 0; i < _burstPool.Count; i++)
            {
                if (!_burstPool[i].Img.gameObject.activeSelf) { slot = _burstPool[i]; break; }
            }
            slot.Img.sprite = UiKit.LoadArtSprite(artPath);
            slot.Img.color = col;
            slot.Rt.anchoredPosition = worldPos;
            slot.Rt.sizeDelta = new Vector2(sizePx, sizePx);
            slot.Rt.localScale = Vector3.one * s0;
            slot.Rt.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            slot.Age = 0f;
            slot.Life = life;
            slot.StartScale = s0;
            slot.EndScale = s1;
            slot.RotSpeed = rotSpd;
            slot.Img.gameObject.SetActive(true);
        }

        static readonly Vector2[] FloatStaggerOffsets =
        {
            new Vector2(0f, 0f),
            new Vector2(-92f, 52f),
            new Vector2(92f, 52f),
            new Vector2(0f, 102f),
            new Vector2(-128f, 102f),
            new Vector2(128f, 102f),
            new Vector2(-92f, -54f),
            new Vector2(92f, -54f),
        };

        void SpawnWorldFloatLabel(string text, Vector2 worldPos, Color col, int fontSize)
        {
            if (_sim != null && _sim.Phase != VoyagePhase.Sailing) return;

            // 空间错位排重：自动避开所有在场飘字、BOSS 破水预警铭牌及沉船名牌，彻底杜绝压字！
            Vector2 chosen = worldPos;
            for (int oi = 0; oi < FloatStaggerOffsets.Length; oi++)
            {
                Vector2 cand = worldPos + FloatStaggerOffsets[oi];
                bool clash = false;
                for (int i = 0; i < _floatLabelPool.Count; i++)
                {
                    var fl = _floatLabelPool[i];
                    if (!fl.Txt.gameObject.activeSelf) continue;
                    Vector2 p = fl.Rt.anchoredPosition;
                    if (Mathf.Abs(cand.x - p.x) < 178f && Mathf.Abs(cand.y - p.y) < 62f)
                    { clash = true; break; }
                }
                if (!clash && _sim != null)
                {
                    for (int i = 0; i < _sim.Monsters.Count; i++)
                    {
                        var m = _sim.Monsters[i];
                        if (m.TelegraphTimer > 0f && Mathf.Abs(cand.x - m.X) < 185f && Mathf.Abs(cand.y - (m.Y + 158f)) < 76f)
                        { clash = true; break; }
                        if (m.Alive && !m.MimicDisguised)
                        {
                            float hpY = m.Y + ((m.Kind == SeaMonsterKind.KrakenBoss || m.Kind == SeaMonsterKind.GhostGalleon || m.Kind == SeaMonsterKind.MimicLighthouse) ? 124f : 72f);
                            // 避开怪物血条与铭牌的完整飘升窗口（飘字会向上浮 52px）
                            if (Mathf.Abs(cand.x - m.X) < 168f && cand.y > (hpY - 102f) && cand.y < (hpY + 62f))
                            { clash = true; break; }
                        }
                    }
                }
                if (!clash && _sim != null)
                {
                    for (int i = 0; i < _sim.Wrecks.Count; i++)
                    {
                        var w = _sim.Wrecks[i];
                        if (!w.Salvaged && Mathf.Abs(cand.x - w.X) < 205f && cand.y > (w.Y + 94f - 108f) && cand.y < (w.Y + 94f + 72f))
                        { clash = true; break; }
                    }
                }
                if (!clash) { chosen = cand; break; }
            }

            WorldFloatLabel slot = _floatLabelPool[0];
            for (int i = 0; i < _floatLabelPool.Count; i++)
            {
                if (!_floatLabelPool[i].Txt.gameObject.activeSelf) { slot = _floatLabelPool[i]; break; }
            }
            slot.Txt.text = text;
            slot.Txt.fontSize = fontSize;
            slot.Txt.color = col;
            slot.BaseColor = col;
            slot.StartWorldPos = chosen;
            slot.Rt.anchoredPosition = chosen;
            slot.Age = 0f;
            slot.Life = 0.72f;
            slot.Txt.gameObject.SetActive(true);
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
                if (d <= 126f)
                {
                    ClearAutoNav();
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
            Vector2 targetCam = ComputeTargetCameraPos();
            _camWorldPos = Vector2.Lerp(_camWorldPos, targetCam, Mathf.Min(1f, dt * 6.8f));

            // 驱动外海自然拍岸浪环与缓缓飘动月光海雾（零每帧 GC！）
            float now = Time.unscaledTime;
            for (int i = 0; i < _surfAnimNodes.Count; i++)
            {
                var sn = _surfAnimNodes[i];
                if (sn.Rt == null) continue;
                float s = sn.BaseScale * (0.95f + 0.07f * Mathf.Sin(now * 1.9f + sn.Phase));
                sn.Rt.localScale = Vector3.one * s;
                sn.Rt.localRotation = Quaternion.Euler(0f, 0f, (now * sn.RotSpeed + sn.Phase * 45f) % 360f);
                var sc = sn.Img.color;
                sc.a = 0.24f + 0.14f * (0.5f + 0.5f * Mathf.Sin(now * 2.1f + sn.Phase));
                sn.Img.color = sc;
            }
            for (int i = 0; i < _mistDriftNodes.Count; i++)
            {
                var mn = _mistDriftNodes[i];
                if (mn.Rt == null) continue;
                float ox = Mathf.Sin(now * 0.42f + mn.Phase) * mn.AmpX;
                float oy = Mathf.Cos(now * 0.31f + mn.Phase) * (mn.AmpX * 0.35f);
                mn.Rt.anchoredPosition = mn.BasePos + new Vector2(ox, oy);
                if (mn.RotSpeed != 0f)
                    mn.Rt.localRotation = Quaternion.Euler(0f, 0f, (now * mn.RotSpeed + mn.Phase * 30f) % 360f);
                var mc = mn.Img.color;
                mc.a = mn.BaseAlpha * (0.82f + 0.18f * Mathf.Sin(now * 0.75f + mn.Phase));
                mn.Img.color = mc;
            }

            Vector2 shakeOff = Vector2.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                shakeOff = UnityEngine.Random.insideUnitCircle * (_shakeAmp * (_shakeTimer / 0.35f));
            }
            _worldRoot.anchoredPosition = -_camWorldPos + shakeOff;

            _boatPivot.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY);
            _boatPivot.localRotation = Quaternion.Euler(0f, 0f, _sim.BoatHeadingDeg - 90f);

            // 波涛涌浪下的真实船身俯仰横摇（浅湾平稳微漾 -> 风暴激浪剧烈颠簸劈波斩浪！）
            if (_boatVisual != null)
            {
                float d = _smoothedDanger;
                float heave = Mathf.Sin(now * (2.6f + d * 2.8f)) * (0.015f + d * 0.048f);
                float rollDeg = Mathf.Sin(now * (2.1f + d * 2.5f) + 0.8f) * (1.2f + d * 6.8f);
                _boatVisual.localScale = new Vector3(1f + heave * 0.65f, 1f - heave * 0.45f, 1f);
                _boatVisual.localRotation = Quaternion.Euler(0f, 0f, rollDeg);
            }

            // 同步玩家摸金船头顶实体血条（水平不旋转、红黄绿三态一眼看清！）
            if (_boatHudRoot != null)
            {
                bool showBoatHp = _sim.Phase == VoyagePhase.Sailing;
                _boatHudRoot.gameObject.SetActive(showBoatHp);
                if (showBoatHp)
                {
                    _boatHudRoot.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY + 114f);
                    float hpRatio = Mathf.Clamp01(_sim.HullHp / (float)Mathf.Max(1, _sim.MaxHullHp));
                    _boatHpFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.05f, 0.95f, Mathf.Max(0.06f, hpRatio)), 0.84f);
                    _boatHpFill.color = hpRatio > 0.60f
                        ? Color.white
                        : (hpRatio > 0.34f ? new Color(1f, 0.84f, 0.26f, 1f) : new Color(1f, 0.28f, 0.24f, 1f));
                    _boatHpText.text = $"{_sim.HullHp}/{_sim.MaxHullHp}";
                    if (_boatHpFlashTimer > 0f)
                    {
                        _boatHpFlashTimer = Mathf.Max(0f, _boatHpFlashTimer - dt);
                        float sc = 1f + 0.16f * (_boatHpFlashTimer / 0.28f);
                        _boatHudRoot.localScale = Vector3.one * sc;
                    }
                    else
                    {
                        _boatHudRoot.localScale = Vector3.one;
                    }
                }
            }

            // 无敌闪烁保护反馈
            if (_boatSpriteImg != null)
            {
                _boatSpriteImg.color = _sim.InvulnTimer > 0f
                    ? new Color(1f, 0.96f, 0.74f, (Mathf.Sin(Time.unscaledTime * 28f) > 0f ? 1f : 0.45f))
                    : Color.white;
            }

            if (_lighthouseBeamRt != null)
                _lighthouseBeamRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 0.85f) * 58f);

            if (_lighthouseBeaconRt != null)
            {
                float s = 0.96f + 0.06f * Mathf.Sin(Time.unscaledTime * 2.8f);
                _lighthouseBeaconRt.localScale = Vector3.one * s;
                _lighthouseBeaconRt.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 14f) % 360f);
            }
            if (_lighthouseLblObj != null)
            {
                Vector2 lhLblRel = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY - 130f) - _camWorldPos;
                bool lhSafe = _sim.Phase == VoyagePhase.Sailing && Mathf.Abs(lhLblRel.x) < 300f && lhLblRel.y > -510f && lhLblRel.y < 420f;
                _lighthouseLblObj.SetActive(lhSafe);
            }

            UpdateCourseAndEscapeDots();

            // 实时拉链锚链（只要靠近沉船自动锁链就显示，大红漩涡高张力时链条炽红震颤！）
            if (_sim.ActiveHoistWreckId >= 0)
            {
                var w = _sim.FindWreck(_sim.ActiveHoistWreckId);
                if (w != null && !w.Salvaged)
                {
                    Vector2 from = new Vector2(_sim.BoatX, _sim.BoatY);
                    Vector2 to = new Vector2(w.X, w.Y);
                    Vector2 diff = to - from;
                    _winchCableImg.gameObject.SetActive(true);
                    float tensionJitter = _sim.IsHoistUnderHighTension ? Mathf.Sin(now * 46f) * 2.5f : 0f;
                    _winchCableRt.anchoredPosition = from + new Vector2(tensionJitter, 0f);
                    _winchCableRt.sizeDelta = new Vector2(_sim.IsHoistUnderHighTension ? 26f : 22f, Mathf.Max(36f, diff.magnitude));
                    float ang = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg - 90f;
                    _winchCableRt.localRotation = Quaternion.Euler(0f, 0f, ang);
                    _winchCableImg.color = w.Tier == LootRarity.Mythic
                        ? Color.Lerp(new Color(1f, 0.84f, 0.42f, 1f), new Color(1f, 0.34f, 0.22f, 1f), 0.5f + 0.5f * Mathf.Sin(now * 14f))
                        : (_sim.IsHoistUnderHighTension ? new Color(1f, 0.78f, 0.42f, 1f) : Color.white);
                }
                else _winchCableImg.gameObject.SetActive(false);
            }
            else if (_winchCableImg.gameObject.activeSelf)
            {
                _winchCableImg.gameObject.SetActive(false);
            }

            // 传世大红深渊漩涡翻涌驱动
            if (_maelstromImg != null)
            {
                var mw = _sim.ActiveMaelstromWreckId >= 0 ? _sim.FindWreck(_sim.ActiveMaelstromWreckId) : null;
                bool showMaelstrom = mw != null && !mw.Salvaged && _sim.Phase == VoyagePhase.Sailing;
                _maelstromImg.gameObject.SetActive(showMaelstrom);
                if (showMaelstrom)
                {
                    _maelstromRt.anchoredPosition = new Vector2(mw.X, mw.Y);
                    _maelstromRt.localRotation = Quaternion.Euler(0f, 0f, -(now * 125f) % 360f);
                    float ms = 0.96f + 0.12f * Mathf.Sin(now * 6.5f);
                    _maelstromRt.localScale = Vector3.one * ms;
                    _maelstromImg.color = new Color(1f, 1f, 1f, 0.84f + 0.12f * Mathf.Sin(now * 9f));
                }
            }

            // 擦碰绝壁礁墙时迸出真实白浪花
            if (_sim.BrushedCliffThisFrame && UnityEngine.Random.value < 0.35f)
                SpawnWorldBurst("Vfx/fx_splash", new Vector2(_sim.BoatX, _sim.BoatY), 84f, new Color(0.84f, 0.96f, 1f, 0.72f), 0.32f, 0.5f, 1.25f, 0f);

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
                    wb.Life = _sim.TurboTimer > 0f ? 0.52f : 0.68f;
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
                    ? new Color(1f, 0.84f, 0.38f, (1f - u) * 0.70f)
                    : new Color(0.68f, 0.94f, 0.98f, (1f - u) * 0.45f);
            }

            // 推进世界空间光效爆破与伤害飘字
            for (int i = 0; i < _burstPool.Count; i++)
            {
                var b = _burstPool[i];
                if (!b.Img.gameObject.activeSelf) continue;
                b.Age += dt;
                float u = b.Age / Mathf.Max(0.05f, b.Life);
                if (u >= 1f) { b.Img.gameObject.SetActive(false); continue; }
                b.Rt.localScale = Vector3.one * Mathf.Lerp(b.StartScale, b.EndScale, u);
                if (b.RotSpeed != 0f) b.Rt.Rotate(0f, 0f, b.RotSpeed * dt);
                var c = b.Img.color;
                c.a = 1f - u * u;
                b.Img.color = c;
            }
            for (int i = 0; i < _chainArcPool.Count; i++)
            {
                var ca = _chainArcPool[i];
                if (!ca.Img.gameObject.activeSelf) continue;
                ca.Age += dt;
                float u = ca.Age / Mathf.Max(0.05f, ca.Life);
                if (u >= 1f) { ca.Img.gameObject.SetActive(false); continue; }
                var cc = ca.Img.color;
                cc.a = 1f - u;
                ca.Img.color = cc;
            }
            for (int i = 0; i < _floatLabelPool.Count; i++)
            {
                var fl = _floatLabelPool[i];
                if (!fl.Txt.gameObject.activeSelf) continue;
                fl.Age += dt;
                float u = fl.Age / Mathf.Max(0.05f, fl.Life);
                if (u >= 1f) { fl.Txt.gameObject.SetActive(false); continue; }
                fl.Rt.anchoredPosition = fl.StartWorldPos + new Vector2(0f, u * 64f);
                var c = fl.BaseColor;
                c.a = u < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (u - 0.6f) / 0.4f);
                fl.Txt.color = c;
                // 若飘字上升过程中逼近屏幕外或进入任意在场沉船名牌热区，自动让位消隐，彻底零压字！
                Vector2 flPos = fl.Rt.anchoredPosition;
                Vector2 flRel = flPos - _camWorldPos;
                bool hideFl = Mathf.Abs(flRel.x) > 330f || flRel.y < -520f || flRel.y > 420f;
                if (!hideFl && _sim != null)
                {
                    for (int wi = 0; wi < _sim.Wrecks.Count; wi++)
                    {
                        var ww = _sim.Wrecks[wi];
                        if (!ww.Salvaged && Mathf.Abs(flPos.x - ww.X) < 175f && Mathf.Abs(flPos.y - (ww.Y + 94f)) < 48f)
                        { hideFl = true; break; }
                    }
                }
                if (hideFl) fl.Txt.gameObject.SetActive(false);
            }

            // 声呐扩散波纹
            if (_sim.SonarWaveTimer > 0f)
            {
                _sonarRingImg.gameObject.SetActive(true);
                _sonarRingRt.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY);
                float u = 1f - (_sim.SonarWaveTimer / 1.05f);
                float dia = Mathf.Lerp(96f, 820f, u);
                _sonarRingRt.sizeDelta = new Vector2(dia, dia);
                _sonarRingImg.color = new Color(0.32f, 0.98f, 1f, (1f - u) * 0.90f);
            }
            else if (_sonarRingImg.gameObject.activeSelf)
            {
                _sonarRingImg.gameObject.SetActive(false);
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
            SyncMonstersVisuals();
            SyncProjectilesAndOrbs();
            UpdateLivingSeaAndLighting(dt);

            float dread01 = Mathf.Clamp01(_sim.Dread / 100f);
            AudioManager.Instance?.SetAbyssAmbience(Mathf.Max(dread01, _smoothedDanger * 0.85f));
            AudioManager.Instance?.SetBgmUrgency(dread01 >= 0.72f || _smoothedDanger >= 0.76f);
            float vigAlpha = dread01 > 0.48f
                ? ((dread01 - 0.48f) / 0.52f) * (0.24f + 0.14f * Mathf.Sin(Time.unscaledTime * 5.2f))
                : 0f;
            _dreadVignette.color = new Color(0.86f, 0.08f, 0.08f, vigAlpha);
        }

        Vector2 WorldToViewportUV(float wx, float wy, float vpW, float vpH)
        {
            Vector2 rootPos = _worldRoot.anchoredPosition;
            return new Vector2(
                0.5f + (wx + rootPos.x) / vpW,
                0.5f + (wy + rootPos.y) / vpH);
        }

        void SpawnStormWaveCrest(float danger, float preAge = 0f)
        {
            StormWaveNode slot = null;
            for (int i = 0; i < _stormWavePool.Count; i++)
            {
                if (!_stormWavePool[i].Img.gameObject.activeSelf) { slot = _stormWavePool[i]; break; }
            }
            if (slot == null) return;

            slot.WorldPos = _camWorldPos + new Vector2(
                UnityEngine.Random.Range(-390f, 390f),
                UnityEngine.Random.Range(-440f, 520f));
            // 尽量避开船头正中心（让玩家清晰看到战船与沉船，同时满屏波涛翻涌！）
            if ((slot.WorldPos - new Vector2(_sim.BoatX, _sim.BoatY)).sqrMagnitude < 130f * 130f)
                slot.WorldPos += new Vector2(UnityEngine.Random.value > 0.5f ? 190f : -190f, 150f);

            float speedScale = Mathf.Lerp(0.75f, 1.45f, danger);
            slot.Vel = new Vector2(-62f, -38f) * speedScale;
            slot.Life = UnityEngine.Random.Range(1.7f, 2.5f);
            slot.Age = Mathf.Clamp(preAge, 0f, slot.Life * 0.7f);
            slot.BaseSize = UnityEngine.Random.Range(155f, 245f) * Mathf.Lerp(0.82f, 1.18f, danger);
            slot.PeakAlpha = Mathf.Lerp(0.24f, 0.62f, danger);
            slot.Rt.sizeDelta = new Vector2(slot.BaseSize, slot.BaseSize);
            slot.Rt.anchoredPosition = slot.WorldPos;
            slot.Rt.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-14f, 8f));
            slot.Img.gameObject.SetActive(true);
        }

        void UpdateLivingSeaAndLighting(float dt)
        {
            if (_sim == null) return;
            float now = Time.unscaledTime;
            float targetDanger = _sim.SeaDangerLevel;
            if (Mathf.Abs(_smoothedDanger - targetDanger) > 0.35f)
                _smoothedDanger = targetDanger;
            else
                _smoothedDanger = Mathf.MoveTowards(_smoothedDanger, targetDanger, dt * 1.35f);
            float danger = _smoothedDanger;

            // 1. 闪电衰减与电弧动画
            float flashVal = 0f;
            if (_lightningFlashTimer > 0f)
            {
                _lightningFlashTimer = Mathf.Max(0f, _lightningFlashTimer - dt);
                float u = _lightningFlashTimer / Mathf.Max(0.05f, _lightningPeakDuration);
                // 真实双闪频闪感
                flashVal = Mathf.Clamp01(u * (0.72f + 0.38f * Mathf.Abs(Mathf.Sin(u * 14f))));
                if (_lightningBoltImg != null && _lightningBoltImg.gameObject.activeSelf)
                {
                    var bc = _lightningBoltImg.color;
                    bc.a = Mathf.Clamp01(u * 1.15f);
                    _lightningBoltImg.color = bc;
                    if (_lightningFlashTimer <= 0.001f) _lightningBoltImg.gameObject.SetActive(false);
                }
            }

            // 2. 更新 GPU 动态波涛大洋着色器（三阶海域色深 + 涌浪速度 + 白浪冠密度 + 闪电浪脊反光！）
            if (_livingOceanMat != null)
            {
                _livingOceanMat.SetFloat(PropStormIntensity, danger);
                _livingOceanMat.SetFloat(PropLightningFlash, flashVal);
            }

            // 3. 探照灯随凶险海域动态衰减（浅湾宽敞明亮 -> 险海收窄颤动；活体船舱「探照灯槽」羁绊可大幅扩宽光束并稳光！）
            float lanternBoost = _sim.Synergies.LanternRangeBonus;
            float flicker = 1.0f;
            if (danger > 0.52f)
            {
                float stormFrac = Mathf.Clamp01((danger - 0.52f) / 0.48f) * (_sim.Synergies.LanternPowerTier > 0 ? 0.40f : 1.0f);
                float sputter = Mathf.Sin(now * 21.5f) * Mathf.Sin(now * 9.3f);
                float dip = sputter < -0.58f ? 0.24f * stormFrac : 0.07f * stormFrac * (0.5f - 0.5f * sputter);
                flicker = Mathf.Clamp(1.0f - dip, 0.64f, 1.0f);
            }
            if (_searchlightCone != null && _searchlightConeImg != null)
            {
                float coneW = Mathf.Lerp(435f, 245f, danger) * (1f + lanternBoost * 0.45f);
                float coneH = Mathf.Lerp(545f, 330f, danger) * (1f + lanternBoost * 0.42f);
                _searchlightCone.sizeDelta = new Vector2(coneW, coneH);
                Color beamCol = Color.Lerp(
                    new Color(1f, 0.95f, 0.74f, 0.84f),
                    new Color(0.96f, 0.82f, 0.52f, 0.52f),
                    danger);
                beamCol.a *= flicker;
                _searchlightConeImg.color = beamCol;
            }

            // 4. 更新屏幕空间动态光照割暗着色器（像素级对齐船首探照灯 + 灯塔绿芒 + 大红漩涡 + 巨妖红涡！）
            if (_dynamicLightingMat != null && _seaViewport != null)
            {
                Rect vpRect = _seaViewport.rect;
                float vpW = Mathf.Max(360f, vpRect.width);
                float vpH = Mathf.Max(640f, vpRect.height);
                float aspect = vpW / vpH;

                Vector2 boatUv = WorldToViewportUV(_sim.BoatX, _sim.BoatY, vpW, vpH);
                float headRad = _sim.BoatHeadingDeg * Mathf.Deg2Rad;
                float beamLen = Mathf.Lerp(0.62f, 0.34f, danger) * (1f + lanternBoost * 0.42f);
                float coneCos = Mathf.Clamp(Mathf.Lerp(0.74f, 0.895f, danger) - lanternBoost * 0.14f, 0.64f, 0.92f);

                Vector2 lhUv = WorldToViewportUV(VoyageSim.LighthouseX, VoyageSim.LighthouseY, vpW, vpH);

                // 锁定当前起吊沉船或最近未打捞大红沉船，使其光柱刺破暴风暗夜！
                WreckNode beaconWreck = _sim.ActiveHoistWreckId >= 0 ? _sim.FindWreck(_sim.ActiveHoistWreckId) : null;
                if (beaconWreck == null)
                {
                    float bestD = 700f;
                    for (int i = 0; i < _sim.Wrecks.Count; i++)
                    {
                        var w = _sim.Wrecks[i];
                        if (w.Salvaged || w.Tier != LootRarity.Mythic) continue;
                        float d = VoyageSim.Dist(_sim.BoatX, _sim.BoatY, w.X, w.Y);
                        if (d < bestD) { bestD = d; beaconWreck = w; }
                    }
                }
                Vector4 mythicVec = new Vector4(0.5f, 0.5f, 0.18f, 0f);
                if (beaconWreck != null && !beaconWreck.Salvaged)
                {
                    Vector2 muv = WorldToViewportUV(beaconWreck.X, beaconWreck.Y, vpW, vpH);
                    float rad = beaconWreck.Tier == LootRarity.Mythic ? 0.22f : 0.16f;
                    mythicVec = new Vector4(muv.x, muv.y, rad, 0.92f);
                }

                // 锁定在场深渊巨妖或 2.5s 红涡预警点，令猩红破水预警永远在暗夜中触目惊心！
                Vector4 bossVec = new Vector4(0.5f, 0.5f, 0.18f, 0f);
                for (int i = 0; i < _sim.Monsters.Count; i++)
                {
                    var m = _sim.Monsters[i];
                    if (m.Kind == SeaMonsterKind.KrakenBoss && (m.Alive || m.TelegraphTimer > 0f))
                    {
                        Vector2 buv = WorldToViewportUV(m.X, m.Y, vpW, vpH);
                        bossVec = new Vector4(buv.x, buv.y, 0.21f, 0.94f);
                        break;
                    }
                }

                float darkAlpha = Mathf.Lerp(0.06f, 0.84f, danger);
                if (_sim.Phase == VoyagePhase.CargoPacking) darkAlpha = Mathf.Min(darkAlpha, 0.42f);

                _dynamicLightingMat.SetFloat(PropDarknessAlpha, darkAlpha);
                _dynamicLightingMat.SetVector(PropBoatScreenUV, new Vector4(boatUv.x, boatUv.y, aspect, flicker));
                _dynamicLightingMat.SetVector(PropBoatDirAndRange, new Vector4(Mathf.Cos(headRad), Mathf.Sin(headRad), beamLen, coneCos));
                _dynamicLightingMat.SetVector(PropLighthouseUV, new Vector4(lhUv.x, lhUv.y, 0.25f, 0.94f));
                _dynamicLightingMat.SetVector(PropMythicBeaconUV, mythicVec);
                _dynamicLightingMat.SetVector(PropBossBeaconUV, bossVec);
                _dynamicLightingMat.SetFloat(PropLightningFlash, flashVal);
            }

            // 5. 暴雨斜飞层（浅湾 0 透明度，置于动态光照下：探照灯束内雨丝清晰高亮，暗夜外围融入深海暴风！）
            if (_stormRainImg != null)
            {
                float rainAlpha = danger < 0.28f ? 0f : Mathf.Clamp01((danger - 0.28f) / 0.65f) * 0.52f;
                if (_sim.Phase != VoyagePhase.Sailing) rainAlpha *= 0.30f;
                _stormRainImg.color = new Color(0.84f, 0.96f, 1f, rainAlpha);
                if (rainAlpha > 0.01f)
                {
                    float rSpd = Mathf.Lerp(0.75f, 1.38f, danger);
                    _rainScrollX = (_rainScrollX + dt * 0.56f * rSpd) % 1f;
                    _rainScrollY = (_rainScrollY + dt * 1.62f * rSpd) % 1f;
                    _stormRainImg.uvRect = new Rect(_rainScrollX, _rainScrollY, 1.35f, 2.15f);
                }
            }

            // 6. 世界空间咆哮白浪冠滚涌池（进入涌浪/风暴水域即刻满海涌动大浪！）
            int activeWaves = 0;
            for (int i = 0; i < _stormWavePool.Count; i++)
            {
                var sw = _stormWavePool[i];
                if (!sw.Img.gameObject.activeSelf) continue;
                sw.Age += dt;
                float u = sw.Age / Mathf.Max(0.1f, sw.Life);
                if (u >= 1f) { sw.Img.gameObject.SetActive(false); continue; }
                activeWaves++;
                sw.WorldPos += sw.Vel * dt;
                sw.Rt.anchoredPosition = sw.WorldPos;
                float sc = Mathf.Lerp(0.60f, 1.18f, u);
                sw.Rt.localScale = Vector3.one * sc;
                float alpha = Mathf.Sin(u * Mathf.PI) * sw.PeakAlpha;
                sw.Img.color = new Color(0.86f, 0.97f, 1f, alpha);
            }
            if (danger >= 0.28f && _sim.Phase == VoyagePhase.Sailing)
            {
                // 初入风暴或截图切换时立即补齐 4 朵活跃浪冠，保证画面即刻波涛汹涌！
                int minWaves = danger >= 0.64f ? 5 : 3;
                while (activeWaves < minWaves)
                {
                    SpawnStormWaveCrest(danger, UnityEngine.Random.Range(0.25f, 1.15f));
                    activeWaves++;
                }
                _stormWaveSpawnAcc += dt * Mathf.Lerp(1.6f, 4.2f, danger);
                if (_stormWaveSpawnAcc >= 1f)
                {
                    _stormWaveSpawnAcc -= 1f;
                    SpawnStormWaveCrest(danger, 0f);
                }
            }

            // 7. 风暴劈浪船首水花飞溅
            if (danger >= 0.45f && _sim.BoatSpeed > 60f && _sim.Phase == VoyagePhase.Sailing)
            {
                _bowSprayAcc += dt * Mathf.Lerp(1.8f, 5.0f, danger);
                if (_bowSprayAcc >= 1f)
                {
                    _bowSprayAcc -= 1f;
                    float rad = _sim.BoatHeadingDeg * Mathf.Deg2Rad;
                    Vector2 bowPos = new Vector2(_sim.BoatX + Mathf.Cos(rad) * 68f, _sim.BoatY + Mathf.Sin(rad) * 68f);
                    SpawnWorldBurst("Vfx/fx_splash", bowPos, 86f, new Color(0.82f, 0.96f, 1f, 0.62f), 0.28f, 0.48f, 1.18f, 25f);
                }
            }
        }

        void UpdateCourseAndEscapeDots()
        {
            bool sailing = _sim.Phase == VoyagePhase.Sailing;
            Vector2 boat = new Vector2(_sim.BoatX, _sim.BoatY);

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
            Vector2 cDir = distCourse > 1f ? (courseTarget - boat) / distCourse : Vector2.up;
            float usableLen = Mathf.Max(0f, distCourse - 135f);
            for (int i = 0; i < _courseDots.Count; i++)
            {
                bool on = showCourse && usableLen > 90f;
                if (on)
                {
                    float u = (i + scroll) / _courseDots.Count;
                    float dAlong = Mathf.Lerp(62f, usableLen, u);
                    Vector2 dp = boat + cDir * dAlong;
                    if (IsOverlappingAnyWreckLabel(dp)) on = false;
                    else
                    {
                        _courseDots[i].rectTransform.anchoredPosition = dp;
                        _courseDots[i].color = _navTargetLighthouse
                            ? new Color(0.32f, 1f, 0.64f, 0.85f)
                            : new Color(1f, 0.88f, 0.42f, 0.78f);
                    }
                }
                _courseDots[i].gameObject.SetActive(on);
            }

            Vector2 home = new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY);
            float distHome = Vector2.Distance(boat, home);
            bool showEscape = sailing && _sim.TotalHaulValue > 0 && !_navTargetLighthouse && distHome > VoyageSim.LighthouseSafeRadius + 40f
                           && (_sim.BloodTideEscapeActive || _sim.Dread >= 42f || _sim.Hold.GetFreeCellCount() <= 4);
            for (int i = 0; i < _escapeDots.Count; i++)
            {
                bool on = showEscape;
                if (on)
                {
                    float u = (i + scroll) / _escapeDots.Count;
                    Vector2 dir = (home - boat).normalized;
                    float len = Mathf.Min(distHome - 80f, 440f);
                    Vector2 dp = boat + dir * Mathf.Lerp(65f, len, u);
                    if (IsOverlappingAnyWreckLabel(dp)) on = false;
                    else _escapeDots[i].rectTransform.anchoredPosition = dp;
                }
                _escapeDots[i].gameObject.SetActive(on);
            }
        }

        bool IsOverlappingAnyWreckLabel(Vector2 worldPos)
        {
            if (_sim == null) return false;
            for (int i = 0; i < _sim.Wrecks.Count; i++)
            {
                var w = _sim.Wrecks[i];
                if (w.Salvaged) continue;
                if (Mathf.Abs(worldPos.x - w.X) < 130f && Mathf.Abs(worldPos.y - (w.Y + 94f)) < 46f)
                    return true;
            }
            return false;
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
        }

        Vector2 WorldToRadarPos(float wx, float wy)
        {
            float nx = Mathf.Clamp(wx / VoyageSim.SeaHalfW, -1f, 1f);
            float midY = (VoyageSim.SeaMinY + VoyageSim.SeaMaxY) * 0.5f;
            float halfY = (VoyageSim.SeaMaxY - VoyageSim.SeaMinY) * 0.5f;
            float ny = Mathf.Clamp((wy - midY) / halfY, -1f, 1f);
            Vector2 v = new Vector2(nx, ny);
            if (v.magnitude > 0.90f) v = v.normalized * 0.90f;
            return v * RadarRadiusPx;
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
            _hullCountText.text = $"{_sim.HullHp}/{_sim.MaxHullHp}";
            _hullCountText.color = _sim.HullHp <= 1 ? new Color(1f, 0.42f, 0.34f) : UiKit.BrightIvory;

            float d01 = Mathf.Clamp01(_sim.Dread / 100f);
            float barRatio = Mathf.Max(d01, _sim.SeaDangerLevel * 0.85f);
            _dreadBarFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.04f, 0.96f, Mathf.Max(0.06f, barRatio)), 0.84f);
            int tier = _sim.SeaStateTier;
            _dreadBarFill.color = tier >= 2
                ? new Color(1f, 0.24f, 0.22f)
                : (tier == 1 ? new Color(1f, 0.74f, 0.22f) : Color.white);
            _dreadText.text = tier >= 2
                ? $"血潮风暴 {Mathf.RoundToInt(_sim.Dread)}%"
                : (tier == 1 ? $"迷雾涌浪 {Mathf.RoundToInt(_sim.Dread)}%" : $"浅湾平潮 {Mathf.RoundToInt(_sim.Dread)}%");

            int val = _sim.TotalHaulValue;
            _haulValText.text = $"¥{val:N0}";
            _holdUsageText.text = $"舱 {_sim.Hold.GetOccupiedLootCells()}/{_sim.Hold.GetTotalUsableCells()} · 斩 {_sim.MonstersKilled}";

            // 精简动态告警条：平静航行彻底隐藏，仅事件/红涡/起吊/撤离时亮出极短高信噪比提示！
            if (_sim.Phase != VoyagePhase.Sailing)
            {
                _missionStripObj.SetActive(false);
                return;
            }
            bool showBan = _sim.EventBannerTimer > 0f && !string.IsNullOrEmpty(_sim.LastEventBanner);
            bool bossWarning = false;
            for (int i = 0; i < _sim.Monsters.Count; i++)
                if (_sim.Monsters[i].TelegraphTimer > 0f) { bossWarning = true; break; }

            if (showBan)
            {
                _missionStripObj.SetActive(true);
                _missionStripBg.sprite = _missionCrimsonSp;
                _missionStripBg.color = Color.white;
                _missionStripText.alignment = TextAnchor.MiddleCenter;
                UiKit.Stretch(_missionStripText.rectTransform, 64f, 6f, 64f, 6f);
                _missionStripText.text = _sim.LastEventBanner;
            }
            else if (_sim.BloodTideEscapeActive)
            {
                _missionStripObj.SetActive(true);
                _missionStripBg.sprite = _missionCrimsonSp;
                _missionStripBg.color = Color.white;
                _missionStripText.alignment = TextAnchor.MiddleCenter;
                UiKit.Stretch(_missionStripText.rectTransform, 64f, 6f, 64f, 6f);
                _missionStripText.text = _sim.BloodTideEscapeTimer > 0f
                    ? $"血潮封锁 · 撤离 {_sim.BloodTideEscapeTimer:0.0}s (+30%)"
                    : "深渊狂怒 · 速冲南湾灯塔！";
            }
            else if (bossWarning)
            {
                _missionStripObj.SetActive(true);
                _missionStripBg.sprite = _missionCrimsonSp;
                _missionStripBg.color = Color.white;
                _missionStripText.alignment = TextAnchor.MiddleCenter;
                UiKit.Stretch(_missionStripText.rectTransform, 64f, 6f, 64f, 6f);
                _missionStripText.text = "红涡预警 · 巨妖即将破水！";
            }
            else if (_sim.ExtractCharge > 0.02f)
            {
                _missionStripObj.SetActive(true);
                _missionStripBg.sprite = _missionPlateSp;
                _missionStripBg.color = new Color(0.76f, 1f, 0.86f, 1f);
                _missionStripText.alignment = TextAnchor.MiddleCenter;
                UiKit.Stretch(_missionStripText.rectTransform, 32f, 8f, 32f, 8f);
                _missionStripText.text = $"灯塔撤离 {Mathf.RoundToInt(_sim.ExtractCharge * 100)}%";
            }
            else if (_sim.ActiveHoistWreckId >= 0)
            {
                var hw = _sim.FindWreck(_sim.ActiveHoistWreckId);
                int pct = hw != null ? Mathf.RoundToInt(hw.HoistProgress * 100f) : 0;
                _missionStripObj.SetActive(true);
                _missionStripBg.sprite = _missionPlateSp;
                _missionStripBg.color = new Color(1f, 0.94f, 0.74f, 1f);
                _missionStripText.alignment = TextAnchor.MiddleCenter;
                UiKit.Stretch(_missionStripText.rectTransform, 32f, 8f, 32f, 8f);
                _missionStripText.text = $"锚链起吊 {pct}%";
            }
            else
            {
                _missionStripObj.SetActive(false);
            }
        }

        void RefreshBottomButtons()
        {
            bool sailing = _sim.Phase == VoyagePhase.Sailing;
            _cargoToggleBtn.gameObject.SetActive(sailing);
            _sonarBtn.gameObject.SetActive(sailing);
            _turboBtn.gameObject.SetActive(sailing);
            if (!sailing) return;

            _cargoToggleText.text = $"船舱 {_sim.Hold.GetOccupiedLootCells()}/{_sim.Hold.GetTotalUsableCells()}";

            bool sonarReady = _sim.SonarCooldown <= 0.01f;
            _sonarBtn.interactable = sonarReady;
            _sonarBtnText.text = sonarReady ? "重击声呐" : $"冷却 {_sim.SonarCooldown:0.0}s";
            if (_sonarIconImg != null) _sonarIconImg.color = sonarReady ? Color.white : new Color(0.50f, 0.56f, 0.60f, 0.92f);
            if (_sonarCdRing != null)
            {
                _sonarCdRing.gameObject.SetActive(!sonarReady);
                if (!sonarReady) _sonarCdRing.fillAmount = Mathf.Clamp01(_sim.SonarCooldown / _sim.SonarCooldownMax);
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
                if (!turboReady && !turboActive) _turboCdRing.fillAmount = Mathf.Clamp01(_sim.TurboCooldown / VoyageSim.TurboCooldownMax);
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
        }

        void SyncOverlayVisibility()
        {
            _cargoDrawer.SetActive(_sim.Phase == VoyagePhase.CargoPacking);
            if (_modDraftModal != null) _modDraftModal.SetActive(_sim.Phase == VoyagePhase.ModDraft);
            _rescueModal.SetActive(_sim.Phase == VoyagePhase.SinkingRescue);
            if (_lighthouseLblObj != null) _lighthouseLblObj.SetActive(_sim.Phase == VoyagePhase.Sailing);

            if (_sim.Phase == VoyagePhase.ModDraft)
            {
                _touchSteerActive = false;
                _steerInput = Vector2.zero;
                ClearAutoNav();
                _joyBaseRt.gameObject.SetActive(false);
                for (int i = 0; i < _floatLabelPool.Count; i++) _floatLabelPool[i].Txt.gameObject.SetActive(false);
                RefreshModDraftModal();
            }
            else if (_sim.Phase == VoyagePhase.CargoPacking)
            {
                _touchSteerActive = false;
                _steerInput = Vector2.zero;
                ClearAutoNav();
                _joyBaseRt.gameObject.SetActive(false);
                for (int i = 0; i < _floatLabelPool.Count; i++) _floatLabelPool[i].Txt.gameObject.SetActive(false);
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
                int atRisk = _sim.TotalHaulValue;
                _rescueDescText.text = $"船体破裂！¥{atRisk:N0} 战利品即将沉海！";
                _rescueBtnLabel.text = $"满血无敌复活（保住 ¥{atRisk:N0}）";
            }
        }

        // =================== 双模操船：拖拽橡木舵轮 + 单点海面/沉船直航 ===================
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

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _worldRoot, e.position, e.pressEventCamera, out Vector2 worldTap))
            {
                WreckNode hitWreck = null;
                float bestWd = 135f;
                for (int i = 0; i < _sim.Wrecks.Count; i++)
                {
                    var w = _sim.Wrecks[i];
                    if (w.Salvaged) continue;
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
                    return;
                }

                if (Vector2.Distance(worldTap, new Vector2(VoyageSim.LighthouseX, VoyageSim.LighthouseY)) <= VoyageSim.LighthouseSafeRadius + 36f)
                {
                    OnClickAutoReturnHome();
                    return;
                }

                ClearAutoNav();
                _hasNavWaypoint = true;
                _navWaypointWorld = new Vector2(
                    Mathf.Clamp(worldTap.x, -VoyageSim.SeaHalfW + VoyageSim.CliffMarginX, VoyageSim.SeaHalfW - VoyageSim.CliffMarginX),
                    Mathf.Clamp(worldTap.y, VoyageSim.SeaMinY + VoyageSim.CliffMarginY, VoyageSim.SeaMaxY - VoyageSim.CliffMarginY));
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
            _sim.SetBanner("全速返航灯塔！", 1.8f);
        }

        void OnClickSonarPulse()
        {
            if (_sim == null) return;
            if (_sim.TryTriggerSonarPulse(out int hitCount, out int killed))
            {
                AudioManager.Instance?.PlaySfx("sfx_sonar_ping", 0.98f);
                TriggerShake(0.20f, 12f);
                PlatformService.VibrateMedium();
                if (killed > 0)
                    SpawnWorldFloatLabel($"声呐斩 {killed} 怪!", new Vector2(_sim.BoatX, _sim.BoatY + 150f), new Color(0.42f, 0.98f, 1f), 32);
            }
        }

        void OnClickTurboDash()
        {
            if (_sim == null) return;
            if (_sim.TryTriggerTurboDash())
            {
                AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.85f, 1.25f);
                PlatformService.VibrateLight();
            }
        }

        void OnClickOpenCargo()
        {
            if (_sim == null) return;
            if (_autoCloseCo != null) { StopCoroutine(_autoCloseCo); _autoCloseCo = null; }
            _sim.OpenCargoDrawer();
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
        }

        void CloseCargoImmediately()
        {
            if (_autoCloseCo != null) { StopCoroutine(_autoCloseCo); _autoCloseCo = null; }
            _selectedPlacedId = -1;
            _sim.CloseCargoDrawer(true);
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
        }

        IEnumerator AutoCloseCargoAfterSnap()
        {
            RefreshCargoDrawer();
            yield return new WaitForSecondsRealtime(0.28f);
            _autoCloseCo = null;
            if (_sim != null && _sim.Phase == VoyagePhase.CargoPacking && _sim.PendingLoot == null)
                CloseCargoImmediately();
        }

        void OnClickPackHero()
        {
            if (_sim == null) return;
            if (_sim.PendingLoot != null && !_sim.PendingLoot.IsPlaced)
            {
                // 优先落入当前推荐绿框位（与玩家看到的绿框 100% 一致！）
                bool ok = _hasSuggestedFit
                    ? _sim.TryPlacePendingLoot(_suggestGx, _suggestGy, _suggestRot)
                    : _sim.TryAutoFitPendingLoot();
                if (ok)
                {
                    AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.96f);
                    PlatformService.VibrateMedium();
                    VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(0f, -120f), 260f,
                        new Color(0.54f, 1f, 0.78f, 0.96f), 0.36f, 0.35f, 1.35f, 0f, 90f);
                    if (_autoCloseCo != null) StopCoroutine(_autoCloseCo);
                    _autoCloseCo = StartCoroutine(AutoCloseCargoAfterSnap());
                }
                else
                {
                    RefreshCargoDrawer();
                }
                return;
            }
            CloseCargoImmediately();
        }

        // =================== 极简丝滑实木船舱渲染与交互（零按钮堆砌、一触即入舱！） ===================
        void RefreshCargoDrawer()
        {
            if (_sim == null) return;
            var hold = _sim.Hold;

            _sim.RefreshCargoSynergies();
            var syn = _sim.Synergies;

            _cargoTitleText.text = $"船舱 {hold.GetOccupiedLootCells()}/{hold.GetTotalUsableCells()}";
            _cargoValHeaderText.text = $"¥{_sim.TotalHaulValue:N0}";

            if (_cargoSynergyText != null)
            {
                if (syn.ActiveCount == 0)
                {
                    _cargoSynergyText.text = "贴近炮/灯/引擎槽激活战船增益 · 珍宝相邻触发溢价";
                    _cargoSynergyText.color = UiKit.BrightIvory;
                }
                else
                {
                    var parts = new List<string>(4);
                    if (syn.CannonPowerTier >= 2) parts.Add("猩红爆炮+55%");
                    else if (syn.CannonPowerTier == 1) parts.Add("主炮+30%");
                    if (syn.LanternPowerTier > 0) parts.Add($"探照+{Mathf.RoundToInt(syn.LanternRangeBonus * 100f)}%");
                    if (syn.EnginePowerTier > 0) parts.Add($"航速+{Mathf.RoundToInt((syn.EngineSpeedMultiplier - 1f) * 100f)}%");
                    if (syn.RoyalPairCount > 0) parts.Add($"连携+{Mathf.RoundToInt(syn.AppraisalSetBonusRatio * 100f)}%");
                    _cargoSynergyText.text = "激活羁绊：" + string.Join(" · ", parts);
                    _cargoSynergyText.color = UiKit.BrightJade;
                }
            }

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
                    ? new Color(1f, 0.44f, 0.36f)
                    : UiKit.BrightGold;
                string cleanShape = p.Def.ShapeLabel.Replace("·大红", "").Replace("·秘箱", "");
                _stagingInfoText.text = $"¥{p.EstimatedValue:N0} · {cleanShape}";

                _hasSuggestedFit = hold.TryFindFit(p.Def, _pendingRotation, out _suggestGx, out _suggestGy, out _suggestRot);
                RebuildStagingPreview();
            }

            // 选中舱内旧宝物时仅浮现 1 枚清晰「扔掉腾格」单钮
            bool showJet = selectedItem != null;
            _jettisonChipBtn.gameObject.SetActive(showJet);
            if (showJet) _jettisonChipLabel.text = $"扔掉【{selectedItem.Def.Name}】腾格";

            // 底部行动区严格二元极简：可装入/查看 = 单枚雕塑大钮；满舱塞不下 = 扩舱 +4格 | 放弃返海
            bool fullBlocked = hasPending && !_hasSuggestedFit;
            _packHeroBtn.gameObject.SetActive(!fullBlocked);
            _basketAdBtn.gameObject.SetActive(fullBlocked && !hold.EmergencyBasketActive);
            _abandonPendingBtn.gameObject.SetActive(fullBlocked);
            if (fullBlocked && hold.EmergencyBasketActive)
            {
                _abandonPendingBtn.GetComponent<RectTransform>().SetAnchors(0.20f, 0.040f, 0.80f, 0.132f);
            }
            else
            {
                _abandonPendingBtn.GetComponent<RectTransform>().SetAnchors(0.625f, 0.040f, 0.945f, 0.132f);
            }
            if (!fullBlocked && _packHeroLabel != null)
                _packHeroLabel.text = hasPending ? "收入船舱" : "继续航行";

            for (int i = _gridBoardRt.childCount - 1; i >= 0; i--)
                Destroy(_gridBoardRt.GetChild(i).gameObject);
            _cellImages.Clear();
            _placedItemViews.Clear();

            float maxBoardW = 680f;
            float maxBoardH = hasPending ? 360f : 520f;
            _cellGap = 7f;
            float sizeW = (maxBoardW - _cellGap * (hold.Cols - 1)) / hold.Cols;
            float sizeH = (maxBoardH - _cellGap * (hold.Rows - 1)) / hold.Rows;
            _cellSize = Mathf.Clamp(Mathf.Min(sizeW, sizeH), 58f, 92f);

            float boardW = hold.Cols * _cellSize + (hold.Cols - 1) * _cellGap;
            float boardH = hold.Rows * _cellSize + (hold.Rows - 1) * _cellGap;
            _gridBoardRt.sizeDelta = new Vector2(boardW, boardH);
            _gridBoardRt.anchorMin = new Vector2(0.5f, hasPending ? 0.392f : 0.468f);
            _gridBoardRt.anchorMax = new Vector2(0.5f, hasPending ? 0.392f : 0.468f);
            _gridBoardRt.anchoredPosition = new Vector2(28f, 0f);

            // 实体战船模块槽雕刻徽章（66x66 大尺寸黄铜主炮/探照灯，让活体船舱羁绊一眼尊贵清晰！）
            float canCenterX = ((hold.BaseCols / 2 - 0.5f) * (_cellSize + _cellGap)) + _cellSize * 0.5f;
            var cannonBadge = UiKit.CreateImage("CannonSocketIcon", _gridBoardRt, UiKit.LoadArtSprite("UI/icon_mod_cannon"),
                syn.CannonPowerTier > 0 ? new Color(1f, 0.94f, 0.72f, 1f) : new Color(0.88f, 0.90f, 0.94f, 0.95f));
            cannonBadge.raycastTarget = false;
            cannonBadge.preserveAspect = true;
            var crt = cannonBadge.rectTransform;
            crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.zero; crt.pivot = new Vector2(0.5f, 0f);
            crt.sizeDelta = new Vector2(66f, 66f);
            crt.anchoredPosition = new Vector2(canCenterX, boardH + 4f);

            float lanCenterY = ((hold.BaseRows - 1.5f) * (_cellSize + _cellGap)) + _cellSize * 0.5f;
            var lanternBadge = UiKit.CreateImage("LanternSocketIcon", _gridBoardRt, UiKit.LoadArtSprite("UI/icon_mod_lantern"),
                syn.LanternPowerTier > 0 ? new Color(1f, 0.96f, 0.74f, 1f) : new Color(0.88f, 0.90f, 0.94f, 0.95f));
            lanternBadge.raycastTarget = false;
            lanternBadge.preserveAspect = true;
            var lrt = lanternBadge.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.zero; lrt.pivot = new Vector2(1f, 0.5f);
            lrt.sizeDelta = new Vector2(66f, 66f);
            lrt.anchoredPosition = new Vector2(-8f, lanCenterY);

            var suggestCells = new HashSet<GridCell>();
            if (hasPending && _hasSuggestedFit)
            {
                var sc = CargoHoldGrid.GetRotatedCells(_sim.PendingLoot.Def.BaseCells, _suggestRot);
                for (int i = 0; i < sc.Length; i++)
                    suggestCells.Add(new GridCell(_suggestGx + sc[i].X, _suggestGy + sc[i].Y));
            }

            for (int y = 0; y < hold.Rows; y++)
            {
                for (int x = 0; x < hold.Cols; x++)
                {
                    bool validCell = hold.IsCellInBounds(x, y);
                    bool isEng = hold.IsEngineCell(x, y);
                    bool isBasket = hold.IsEmergencyRow(y);
                    bool isSuggest = suggestCells.Contains(new GridCell(x, y));
                    bool isCanSock = hold.IsCannonSocketCell(x, y);
                    bool isLanSock = hold.IsLanternSocketCell(x, y);
                    bool isEngAdj = hold.IsEngineAdjacentCell(x, y);

                    string slotArt = (isBasket || isSuggest || isCanSock || isLanSock) ? "UI/ui_cargo_slot_gold" : "UI/ui_cargo_slot";
                    Color col = !validCell
                        ? new Color(0f, 0f, 0f, 0f)
                        : (isEng ? new Color(0.66f, 0.78f, 0.86f, 1f)
                        : (isSuggest ? new Color(0.66f, 1f, 0.80f, 1f)
                        : (isCanSock ? new Color(1f, 0.80f, 0.70f, 1f)
                        : (isLanSock ? new Color(1f, 0.94f, 0.68f, 1f)
                        : (isEngAdj ? new Color(0.76f, 0.96f, 0.92f, 1f) : Color.white)))));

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
                    else cell.raycastTarget = false;

                    _cellImages.Add(cell);
                }
            }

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
                    if (cells[k].Y < anchorCellY || (cells[k].Y == anchorCellY && cells[k].X > anchorCellX))
                    {
                        anchorCellX = cells[k].X;
                        anchorCellY = cells[k].Y;
                    }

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
                    trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.zero; trt.pivot = Vector2.zero;
                    trt.sizeDelta = new Vector2(_cellSize, _cellSize);
                    trt.anchoredPosition = new Vector2(px, py);

                    var handle = tile.gameObject.AddComponent<LootDragHandle>();
                    handle.InitPlaced(this, item);
                }

                bool isFullRect = cells.Length == bw * bh;
                float iconCenterX = sumCx / cells.Length;
                float iconCenterY = sumCy / cells.Length;
                float iconW = isFullRect ? (bw * _cellSize * 0.84f) : (_cellSize * 1.18f);
                float iconH = isFullRect ? (bh * _cellSize * 0.80f) : (_cellSize * 1.18f);

                var ic = UiKit.CreateImage("Art", itemRoot, UiKit.LoadArtSprite("Sprites/" + item.Def.SpriteName));
                ic.raycastTarget = false;
                var irt = ic.rectTransform;
                irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.zero;
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = new Vector2(iconW, iconH);
                irt.anchoredPosition = new Vector2(iconCenterX, iconCenterY);
                irt.localRotation = Quaternion.Euler(0f, 0f, -item.Rotation * 90f);

                string valTag = item.EstimatedValue >= 10000
                    ? $"¥{item.EstimatedValue / 1000f:0.0}k"
                    : $"¥{item.EstimatedValue:N0}";
                var valLbl = UiKit.CreateText("Val", itemRoot, valTag, 24, new Color(1f, 0.96f, 0.72f),
                    TextAnchor.LowerRight, true, true);
                var vrt = valLbl.rectTransform;
                vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.zero; vrt.pivot = Vector2.zero;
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
            if (_sim.PendingLoot != null)
            {
                if (TrySnapItemNearCell(_sim.PendingLoot, true, _pendingRotation, gx, gy))
                {
                    AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.96f);
                    PlatformService.VibrateMedium();
                    if (_autoCloseCo != null) StopCoroutine(_autoCloseCo);
                    _autoCloseCo = StartCoroutine(AutoCloseCargoAfterSnap());
                    return;
                }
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

        void OnClickJettisonSelected()
        {
            var sel = FindPlacedItemById(_selectedPlacedId);
            if (sel == null) return;
            _sim.Hold.RemoveItem(sel.InstanceId);
            _selectedPlacedId = -1;
            AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.82f);
            PlatformService.VibrateLight();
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
                    _cellImages[idx].color = isEng ? new Color(0.66f, 0.78f, 0.86f, 1f) : Color.white;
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
                        _dragItem = null;
                        if (_autoCloseCo != null) StopCoroutine(_autoCloseCo);
                        _autoCloseCo = StartCoroutine(AutoCloseCargoAfterSnap());
                        return;
                    }
                }
            }
            else if (!_dragFromPending && _dragJettisonHint.gameObject.activeSelf)
            {
                _sim.Hold.RemoveItem(_dragItem.InstanceId);
                if (_selectedPlacedId == _dragItem.InstanceId) _selectedPlacedId = -1;
                AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.78f);
            }

            _dragItem = null;
            RefreshCargoDrawer();
        }

        void OnClickBasketAd()
        {
            if (_sim == null || _sim.Hold.EmergencyBasketActive) return;
            _app.RequestRewardedAd("cargo_basket", "正在展开 4 格应急吊篮...", () =>
            {
                if (_sim.ApplyAdEmergencyBasket())
                {
                    AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.94f);
                    // 扩舱成功后直接顺手将新宝物装入并丝滑返回海战！
                    if (_sim.PendingLoot != null && _sim.TryAutoFitPendingLoot())
                    {
                        AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.96f);
                        if (_autoCloseCo != null) StopCoroutine(_autoCloseCo);
                        _autoCloseCo = StartCoroutine(AutoCloseCargoAfterSnap());
                    }
                    else
                    {
                        RefreshCargoDrawer();
                    }
                }
            });
        }

        void OnClickRescueReviveAd()
        {
            if (_sim == null || _sim.Phase != VoyagePhase.SinkingRescue) return;
            _app.RequestRewardedAd("rescue_revive", "紧急修复船体并充能满血清场冲击波...", () =>
            {
                if (_sim.ApplyAdRescueRevive())
                {
                    AudioManager.Instance?.PlaySfx("sfx_sonar_ping", 1.0f);
                    TriggerShake(0.32f, 18f);
                    _lastSyncedPhase = _sim.Phase;
                    SyncOverlayVisibility();
                    UiKit.SpawnFloatingToast("满血无敌复活！已清场震退海怪，速冲灯塔！",
                        new Vector2(0f, 210f), new Color(0.56f, 1f, 0.78f), 32);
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

        public void OnDrag(PointerEventData e) => _owner?.UpdateLootDrag(e);

        public void OnPointerUp(PointerEventData e)
        {
            bool quickTap = Vector2.Distance(_downScreenPos, e.position) < 20f;
            _owner?.EndLootDrag(e, quickTap);
        }
    }
}
