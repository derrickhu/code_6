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
    /// 《暗潮摸金船》v8.0 【纯正《Pirate Raid 海盗掠夺》开放群岛侧舷海战视图】（Partial 1/2）：
    /// - 浮动半透明木质舵盘摇杆（拟人厚重航速与平滑舵向，彻底告别瞬移飞船！）；
    /// - 左右独立可见侧舷扇形射界（fx_broadside_arc ±31度，锁敌金光爆亮 + 弧线铸铁重炮齐射 + 白烟水柱）；
    /// - 敌舰红色侧舷蓄力预警扇 + 巨鲨冲锋红线 + 深渊巨妖红圈触手；
    /// - 世界锚定 4800×4800 活海三海区渐变着色器 + 动态暗夜探照光影 + 泊港自动逐箱飞卸叮叮变现 + 雾海灯塔注金驱雾！
    /// </summary>
    public sealed partial class VoyageSeaView : MonoBehaviour
    {
        static readonly int PropStormIntensity = Shader.PropertyToID("_StormIntensity");
        static readonly int PropLightningFlash = Shader.PropertyToID("_LightningFlash");
        static readonly int PropWorldOrigin = Shader.PropertyToID("_WorldOrigin");
        static readonly int PropScrollOffset = Shader.PropertyToID("_ScrollOffset");
        static readonly int PropDarknessAlpha = Shader.PropertyToID("_DarknessAlpha");
        static readonly int PropBoatScreenUV = Shader.PropertyToID("_BoatScreenUV");
        static readonly int PropBoatDirAndRange = Shader.PropertyToID("_BoatDirAndRange");
        static readonly int PropLighthouseUV = Shader.PropertyToID("_LighthouseUV");
        static readonly int PropMythicBeaconUV = Shader.PropertyToID("_MythicBeaconUV");
        static readonly int PropBossBeaconUV = Shader.PropertyToID("_BossBeaconUV");

        BlueDiverApp _app;
        VoyageSim _sim;
        public VoyageSim ActiveSim => _sim;
        public bool HasValidLivingOceanMaterial => _livingOceanMat != null;
        public bool HasValidDynamicLightingMaterial => _dynamicLightingMat != null;

        // 全屏开放海域视口与世界层级
        RectTransform _seaViewport;
        RectTransform _worldRoot;
        RectTransform _oceanLayer;
        Image _oceanImg;
        Material _livingOceanMat;

        RectTransform _stormWaveLayer;
        RectTransform _wakeLayer;
        RectTransform _landmarkLayer;
        RectTransform _islandLayer;
        RectTransform _dangerLayer;
        RectTransform _lootLayer;
        RectTransform _entityLayer;
        RectTransform _projectileLayer;
        RectTransform _worldFxLayer;

        RawImage _stormRainImg;
        Image _dynamicLightingOverlay;
        Material _dynamicLightingMat;
        Image _lightningBoltImg;
        RectTransform _lightningBoltRt;

        // 平滑前瞻跟随相机
        Vector2 _camPos;
        bool _camInitialized;
        float _rainScrollX;
        float _rainScrollY;
        float _lightningFlashTimer;
        float _lightningPeakDuration = 0.28f;
        float _stormWaveSpawnAcc;

        // 主角战船 + 左右独立可见侧舷扇形射界 + 船尾血条
        RectTransform _boatPivot;
        RectTransform _boatVisual;
        Image _boatSpriteImg;
        RectTransform _portArcRt;
        Image _portArcImg;
        RectTransform _starboardArcRt;
        Image _starboardArcImg;
        RectTransform _searchlightCone;
        Image _searchlightConeImg;
        Image _sonarRingImg;
        RectTransform _boatHpRoot;
        Image _boatHpFill;
        Text _boatHpText;

        // 浮动半透明木质虚拟舵盘（任意位置落指呼出，松手隐去！）
        RectTransform _joyRoot;
        Image _joyRingImg;
        RectTransform _joyKnobRt;
        Image _joyKnobImg;
        bool _joyDragging;
        int _joyPointerId = -999;
        Vector2 _joyOriginLocal;
        const float JoyMaxThrow = 68f;

        // 世界静态地标与动态实体视觉池
        readonly List<RectTransform> _islandVisuals = new List<RectTransform>();
        readonly Dictionary<int, LighthouseVisual> _lighthouseVisuals = new Dictionary<int, LighthouseVisual>();
        RectTransform _homeWharfRingRt;
        Image _homeWharfRingImg;
        RectTransform _homeWharfLabelRt;
        RectTransform _homeShipyardRingRt;
        RectTransform _homeShipyardLabelRt;

        // 泊港自动卸货累计金字（复用同一行弹跳，零文字叠压且超解压！）
        int _wharfUnloadComboGold;
        float _wharfUnloadComboTimer;
        Text _wharfUnloadComboTxt;
        RectTransform _wharfUnloadComboRt;

        readonly Dictionary<int, EntityVisual> _entityVisuals = new Dictionary<int, EntityVisual>();
        readonly Dictionary<int, CannonballVisual> _cannonVisuals = new Dictionary<int, CannonballVisual>();
        readonly Dictionary<int, DangerRingVisual> _dangerVisuals = new Dictionary<int, DangerRingVisual>();
        readonly Dictionary<int, LootCrateVisual> _lootVisuals = new Dictionary<int, LootCrateVisual>();

        readonly List<WakeBubble> _wakePool = new List<WakeBubble>();
        readonly List<WorldBurstFx> _burstPool = new List<WorldBurstFx>();
        readonly List<FlyingArcItem> _flyingArcPool = new List<FlyingArcItem>();
        readonly List<WorldFloatLabel> _floatLabelPool = new List<WorldFloatLabel>();
        readonly List<StormWaveNode> _stormWavePool = new List<StormWaveNode>();
        int _wakeCursor;
        float _wakeSpawnAcc;

        // 顶部极简高对比 HUD（避让右上微信胶囊）+ 边缘智能罗盘箭头
        RectTransform _safeTopHud;
        Text _sectorTitleText;
        Text _goldHudText;
        Text _cargoHudText;
        Image _cargoPillBg;
        Image _bannerPillBg;
        Text _bannerText;
        Image _dreadVignette;

        RectTransform _compassRoot;
        RectTransform _compassArrowRt;
        Text _compassLabel;

        // 右下双极简圆钮（船坞改装 + 重击声呐）与泊港鉴宝钮（0 底部格盘！）
        RectTransform _shipyardBtnRoot;
        GameObject _shipyardCanBuyBadge;
        RectTransform _sonarBtnRoot;
        Button _sonarBtn;
        Image _sonarCdMask;
        Text _sonarBtnText;
        RectTransform _wharfAppraiseBtnRoot;
        Text _wharfAppraiseLabel;

        float _shakeTimer;
        float _shakeAmp;
        VoyagePhase _lastSyncedPhase = VoyagePhase.Sailing;

        sealed class LighthouseVisual
        {
            public RectTransform Root;
            public Image TowerImg;
            public Image AuraImg;
            public Image RingImg;
            public GameObject CostPillObj;
            public Text CostLabel;
        }

        sealed class EntityVisual
        {
            public RectTransform Root;
            public Image Body;
            public Image BroadsideWarningArc;
            public Image ChargeLaser;
            public Image AuraFx;
            public Image StunFx;
            public GameObject HpBarRoot;
            public Image HpFill;
            public Text HpText;
            public GameObject BossTag;
        }

        sealed class CannonballVisual
        {
            public RectTransform ShadowRt;
            public RectTransform BallRt;
            public Image BallImg;
        }

        sealed class DangerRingVisual
        {
            public RectTransform Root;
            public Image OuterRing;
            public Image InnerFill;
        }

        sealed class LootCrateVisual
        {
            public RectTransform Root;
            public Image GlowImg;
            public Image IconImg;
        }

        sealed class WakeBubble { public RectTransform Rt; public Image Img; public float Age; public float Life; public Vector2 WorldPos; }
        sealed class WorldBurstFx { public RectTransform Rt; public Image Img; public float Age; public float Life; public float StartScale; public float EndScale; public float RotSpeed; }
        sealed class FlyingArcItem { public RectTransform Rt; public Image Img; public Vector2 StartWorld; public Vector2 EndWorld; public float Age; public float Life; public float PeakH; }
        sealed class WorldFloatLabel { public RectTransform Rt; public Text Txt; public float Age; public float Life; public Vector2 StartWorldPos; public Color BaseColor; }
        sealed class StormWaveNode { public RectTransform Rt; public Image Img; public Vector2 WorldPos; public Vector2 Vel; public float Age; public float Life; public float PeakAlpha; }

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

            // 1. 100% 全屏开放群岛活海视口
            _seaViewport = UiKit.CreateRect("SeaViewport", transform);
            UiKit.Stretch(_seaViewport);
            var seaBg = _seaViewport.gameObject.AddComponent<Image>();
            seaBg.color = new Color(0.015f, 0.062f, 0.105f, 1f);
            seaBg.raycastTarget = true;
            _seaViewport.gameObject.AddComponent<RectMask2D>();

            var seaTrigger = _seaViewport.gameObject.AddComponent<EventTrigger>();
            AddTrigger(seaTrigger, EventTriggerType.PointerDown, OnSeaPointerDown);
            AddTrigger(seaTrigger, EventTriggerType.Drag, OnSeaDrag);
            AddTrigger(seaTrigger, EventTriggerType.PointerUp, OnSeaPointerUp);
            AddTrigger(seaTrigger, EventTriggerType.Cancel, OnSeaPointerUp);

            _worldRoot = UiKit.CreateRect("WorldRoot", _seaViewport);
            _worldRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _worldRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _worldRoot.sizeDelta = Vector2.zero;
            _worldRoot.anchoredPosition = Vector2.zero;

            // 4800 x 4800 世界锚定活海平面（三海区纬度渐变，零飘动！）
            _oceanLayer = UiKit.CreateRect("OceanSurface", _worldRoot);
            _oceanImg = _oceanLayer.gameObject.AddComponent<Image>();
            _oceanImg.sprite = UiKit.LoadArtSprite("Bg/bg_ocean_tile");
            _oceanImg.raycastTarget = false;
            float oceanW = 4800f;
            float oceanH = 4800f;
            _oceanLayer.sizeDelta = new Vector2(oceanW, oceanH);
            _oceanLayer.anchoredPosition = new Vector2(0f, 220f);

            _livingOceanMat = CreateRuntimeShaderMaterial("Materials/Mat_LivingOcean", "BlueDiver/LivingOcean");
            if (_livingOceanMat != null)
            {
                _oceanImg.type = Image.Type.Simple;
                _oceanImg.color = Color.white;
                _oceanImg.material = _livingOceanMat;
                _livingOceanMat.SetVector(PropWorldOrigin, new Vector4(0f, 220f, oceanW, oceanH));
                _livingOceanMat.SetVector(PropScrollOffset, Vector4.zero);
                _livingOceanMat.SetFloat(PropStormIntensity, 0.08f);
                _livingOceanMat.SetFloat(PropLightningFlash, 0f);
            }
            else
            {
                _oceanImg.type = Image.Type.Tiled;
                _oceanImg.pixelsPerUnitMultiplier = 0.72f;
            }

            _stormWaveLayer = UiKit.CreateRect("StormWaveLayer", _worldRoot);
            var waveCrestSp = UiKit.LoadArtSprite("Vfx/fx_storm_wave_crest");
            for (int i = 0; i < 10; i++)
            {
                var wImg = UiKit.CreateImage("StormWave_" + i, _stormWaveLayer, waveCrestSp, new Color(0.84f, 0.96f, 1f, 0f));
                wImg.raycastTarget = false;
                wImg.preserveAspect = true;
                wImg.gameObject.SetActive(false);
                _stormWavePool.Add(new StormWaveNode { Rt = wImg.rectTransform, Img = wImg, Life = 2.1f });
            }

            _wakeLayer = UiKit.CreateRect("WakeLayer", _worldRoot);
            _landmarkLayer = UiKit.CreateRect("LandmarkLayer", _worldRoot);
            _islandLayer = UiKit.CreateRect("IslandLayer", _worldRoot);
            _dangerLayer = UiKit.CreateRect("DangerLayer", _worldRoot);
            _lootLayer = UiKit.CreateRect("LootCrateLayer", _worldRoot);
            _entityLayer = UiKit.CreateRect("EntityLayer", _worldRoot);

            BuildHomeHarborLandmarks();

            // 主角战船 + 左右独立可见侧舷扇形射界 + 暖金探照灯 + 船尾血条
            _boatPivot = UiKit.CreateRect("BoatPivot", _worldRoot);
            _boatPivot.sizeDelta = new Vector2(148f, 194f);

            var arcSp = UiKit.LoadArtSprite("Vfx/fx_broadside_arc");
            _portArcImg = UiKit.CreateImage("PortBroadsideArc", _boatPivot, arcSp, new Color(1f, 0.94f, 0.74f, 0.42f));
            _portArcImg.raycastTarget = false;
            _portArcRt = _portArcImg.rectTransform;
            _portArcRt.pivot = new Vector2(0.047f, 0.5f);
            _portArcRt.anchoredPosition = Vector2.zero;
            _portArcRt.localRotation = Quaternion.Euler(0f, 0f, 180f);

            _starboardArcImg = UiKit.CreateImage("StarboardBroadsideArc", _boatPivot, arcSp, new Color(1f, 0.94f, 0.74f, 0.42f));
            _starboardArcImg.raycastTarget = false;
            _starboardArcRt = _starboardArcImg.rectTransform;
            _starboardArcRt.pivot = new Vector2(0.047f, 0.5f);
            _starboardArcRt.anchoredPosition = Vector2.zero;
            _starboardArcRt.localRotation = Quaternion.identity;

            var beamSp = UiKit.LoadArtSprite("Vfx/fx_searchlight_beam");
            _searchlightConeImg = UiKit.CreateImage("SearchlightBeam", _boatPivot, beamSp, new Color(1f, 0.94f, 0.74f, 0.56f));
            _searchlightConeImg.raycastTarget = false;
            _searchlightCone = _searchlightConeImg.rectTransform;
            _searchlightCone.pivot = new Vector2(0.5f, 0.08f);
            _searchlightCone.anchoredPosition = new Vector2(0f, 48f);
            _searchlightCone.sizeDelta = new Vector2(360f, 520f);

            _sonarRingImg = UiKit.CreateImage("SonarRing", _boatPivot, UiKit.LoadArtSprite("Vfx/fx_sonar_wave"), new Color(0.36f, 0.98f, 1f, 0f));
            _sonarRingImg.raycastTarget = false;
            _sonarRingImg.rectTransform.sizeDelta = new Vector2(180f, 180f);

            _boatVisual = UiKit.CreateRect("BoatVisual", _boatPivot);
            UiKit.Stretch(_boatVisual);
            _boatSpriteImg = UiKit.CreateImage("BoatSprite", _boatVisual, UiKit.LoadArtSprite("Sprites/boat_trawler"), Color.white);
            _boatSpriteImg.raycastTarget = false;
            _boatSpriteImg.preserveAspect = true;
            UiKit.Stretch(_boatSpriteImg.rectTransform, 6f, 10f, 6f, 10f);

            _projectileLayer = UiKit.CreateRect("ProjectileLayer", _worldRoot);
            _worldFxLayer = UiKit.CreateRect("WorldFxLayer", _worldRoot);

            // 紧贴船下方的紧凑清晰耐久条
            var hpTrack = UiKit.CreateSkinPanel("BoatHpBar", _worldFxLayer, "UI/ui_hp_frame_dark", Color.white, true);
            hpTrack.pixelsPerUnitMultiplier = 3.2f;
            hpTrack.raycastTarget = false;
            _boatHpRoot = hpTrack.rectTransform;
            _boatHpRoot.sizeDelta = new Vector2(130f, 28f);
            _boatHpFill = UiKit.CreateSkinPanel("Fill", hpTrack.transform, "UI/ui_hp_fill_hero", Color.white, true);
            _boatHpFill.pixelsPerUnitMultiplier = 2.6f;
            _boatHpFill.raycastTarget = false;
            _boatHpFill.rectTransform.SetAnchors(0.05f, 0.14f, 0.95f, 0.86f);
            _boatHpText = UiKit.CreateText("Txt", hpTrack.transform, "100/100", 20, UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_boatHpText.rectTransform, 4f, 0f, 4f, 0f);

            InitWorldFxPools();

            // 暴雨雨丝 + 动态暗夜探照光影 Shader + 天雷闪烁层
            var rainGo = new GameObject("StormRainOverlay", typeof(RectTransform), typeof(RawImage));
            rainGo.transform.SetParent(_seaViewport, false);
            var rainRt = (RectTransform)rainGo.transform;
            UiKit.Stretch(rainRt);
            _stormRainImg = rainGo.GetComponent<RawImage>();
            var rainSp = UiKit.LoadArtSprite("Vfx/fx_storm_rain");
            if (rainSp != null) _stormRainImg.texture = rainSp.texture;
            _stormRainImg.raycastTarget = false;
            _stormRainImg.color = new Color(0.84f, 0.95f, 1f, 0f);

            _dynamicLightingOverlay = UiKit.CreateImage("DynamicSeaLighting", _seaViewport, null, Color.white);
            _dynamicLightingOverlay.raycastTarget = false;
            UiKit.Stretch(_dynamicLightingOverlay.rectTransform);
            _dynamicLightingMat = CreateRuntimeShaderMaterial("Materials/Mat_DynamicLighting", "BlueDiver/DynamicLighting");
            if (_dynamicLightingMat != null)
            {
                _dynamicLightingOverlay.material = _dynamicLightingMat;
                _dynamicLightingMat.SetFloat(PropDarknessAlpha, 0.06f);
                _dynamicLightingMat.SetFloat(PropLightningFlash, 0f);
            }
            else
            {
                _dynamicLightingOverlay.color = new Color(0.01f, 0.03f, 0.07f, 0f);
            }

            _lightningBoltImg = UiKit.CreateImage("StormLightningBolt", _seaViewport, UiKit.LoadArtSprite("Vfx/fx_lightning_arc"),
                new Color(0.84f, 0.96f, 1f, 0f));
            _lightningBoltImg.raycastTarget = false;
            _lightningBoltRt = _lightningBoltImg.rectTransform;
            _lightningBoltRt.sizeDelta = new Vector2(220f, 820f);
            _lightningBoltImg.gameObject.SetActive(false);

            _dreadVignette = UiKit.CreateImage("DreadVignette", _seaViewport, UiKit.LoadArtSprite("UI/ui_sea_vignette"),
                new Color(0.82f, 0.14f, 0.14f, 0f));
            _dreadVignette.raycastTarget = false;
            UiKit.Stretch(_dreadVignette.rectTransform);

            BuildFloatingJoystick();
            BuildMinimalTopHud();
            BuildCompassAndActionButtons();
            BuildPausedOverlays();
        }

        void BuildHomeHarborLandmarks()
        {
            // 南方母港自动卸货光环
            _homeWharfRingImg = UiKit.CreateImage("EnvHomeWharfRing", _landmarkLayer, UiKit.LoadArtSprite("Vfx/fx_reef_surf_ring"),
                new Color(0.32f, 0.96f, 0.72f, 0.72f));
            _homeWharfRingImg.raycastTarget = false;
            _homeWharfRingRt = _homeWharfRingImg.rectTransform;
            _homeWharfRingRt.anchoredPosition = new Vector2(VoyageSim.HomeWharfX, VoyageSim.HomeWharfY);
            _homeWharfRingRt.sizeDelta = new Vector2(VoyageSim.HomeWharfRadius * 2.05f, VoyageSim.HomeWharfRadius * 2.05f);

            var wharfGlow = UiKit.CreateImage("EnvHomeWharfGlow", _landmarkLayer, UiKit.LoadArtSprite("Vfx/fx_wreck_glint"),
                new Color(1f, 0.88f, 0.44f, 0.36f));
            wharfGlow.raycastTarget = false;
            wharfGlow.rectTransform.anchoredPosition = new Vector2(VoyageSim.HomeWharfX, VoyageSim.HomeWharfY);
            wharfGlow.rectTransform.sizeDelta = new Vector2(250f, 250f);

            var anchorIc = UiKit.CreateImage("EnvHomeAnchor", _landmarkLayer, UiKit.LoadArtSprite("UI/Icons/icon_anchor_home"), Color.white);
            anchorIc.raycastTarget = false;
            anchorIc.preserveAspect = true;
            anchorIc.rectTransform.anchoredPosition = new Vector2(VoyageSim.HomeWharfX, VoyageSim.HomeWharfY + 14f);
            anchorIc.rectTransform.sizeDelta = new Vector2(88f, 88f);

            var wharfPill = UiKit.CreateSkinPanel("EnvHomeWharfLabel", _landmarkLayer, "UI/Studio/Pills/pill_jade", Color.white, true);
            wharfPill.raycastTarget = false;
            _homeWharfLabelRt = wharfPill.rectTransform;
            _homeWharfLabelRt.anchoredPosition = new Vector2(VoyageSim.HomeWharfX, VoyageSim.HomeWharfY - 84f);
            _homeWharfLabelRt.sizeDelta = new Vector2(280f, 44f);
            var wTxt = UiKit.CreateText("Txt", wharfPill.transform, "母港码头 · 自动卸货修船", 22, UiKit.BrightIvory,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(wTxt.rectTransform, 10f, 2f, 10f, 2f);

            // 母港西南守望灯塔
            var homeLh = UiKit.CreateImage("EnvHomeLighthouse", _landmarkLayer, UiKit.LoadArtSprite("Sprites/sea_lighthouse"), Color.white);
            homeLh.raycastTarget = false;
            homeLh.preserveAspect = true;
            homeLh.rectTransform.anchoredPosition = new Vector2(VoyageSim.HomeLighthouseX, VoyageSim.HomeLighthouseY);
            homeLh.rectTransform.sizeDelta = new Vector2(180f, 210f);

            // 母港东侧海上船坞改装浮标
            var yardRing = UiKit.CreateImage("EnvShipyardRing", _landmarkLayer, UiKit.LoadArtSprite("Vfx/fx_reef_surf_ring"),
                new Color(1f, 0.80f, 0.34f, 0.62f));
            yardRing.raycastTarget = false;
            _homeShipyardRingRt = yardRing.rectTransform;
            _homeShipyardRingRt.anchoredPosition = new Vector2(VoyageSim.HomeShipyardBuoyX, VoyageSim.HomeShipyardBuoyY);
            _homeShipyardRingRt.sizeDelta = new Vector2(210f, 210f);

            var yardIc = UiKit.CreateImage("EnvShipyardIcon", _landmarkLayer, UiKit.LoadArtSprite("UI/icon_lobby_shipyard"), Color.white);
            yardIc.raycastTarget = false;
            yardIc.preserveAspect = true;
            yardIc.rectTransform.anchoredPosition = new Vector2(VoyageSim.HomeShipyardBuoyX, VoyageSim.HomeShipyardBuoyY + 12f);
            yardIc.rectTransform.sizeDelta = new Vector2(110f, 110f);

            var yardLbl = UiKit.CreateSkinPanel("EnvShipyardLabel", _landmarkLayer, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            yardLbl.raycastTarget = false;
            _homeShipyardLabelRt = yardLbl.rectTransform;
            _homeShipyardLabelRt.anchoredPosition = new Vector2(VoyageSim.HomeShipyardBuoyX, VoyageSim.HomeShipyardBuoyY - 64f);
            _homeShipyardLabelRt.sizeDelta = new Vector2(156f, 38f);
            var yTxt = UiKit.CreateText("Txt", yardLbl.transform, "船坞改装点", 22, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(yTxt.rectTransform, 6f, 2f, 6f, 2f);
        }

        void InitWorldFxPools()
        {
            var splashSp = UiKit.LoadArtSprite("Vfx/fx_splash");
            for (int i = 0; i < 32; i++)
            {
                var wb = UiKit.CreateImage("Wake_" + i, _wakeLayer, splashSp, new Color(0.76f, 0.96f, 1f, 0f));
                wb.raycastTarget = false;
                wb.rectTransform.sizeDelta = new Vector2(46f, 46f);
                wb.gameObject.SetActive(false);
                _wakePool.Add(new WakeBubble { Rt = wb.rectTransform, Img = wb, Life = 0.72f });
            }

            var burstSp = UiKit.LoadArtSprite("Vfx/fx_hit_impact");
            for (int i = 0; i < 30; i++)
            {
                var bImg = UiKit.CreateImage("Burst_" + i, _worldFxLayer, burstSp, Color.white);
                bImg.raycastTarget = false;
                bImg.gameObject.SetActive(false);
                _burstPool.Add(new WorldBurstFx { Rt = bImg.rectTransform, Img = bImg });
            }

            var chestSp = UiKit.LoadArtSprite("Sprites/loot_locked_chest");
            for (int i = 0; i < 18; i++)
            {
                var fImg = UiKit.CreateImage("FlyCrate_" + i, _worldFxLayer, chestSp, Color.white);
                fImg.raycastTarget = false;
                fImg.preserveAspect = true;
                fImg.rectTransform.sizeDelta = new Vector2(48f, 48f);
                fImg.gameObject.SetActive(false);
                _flyingArcPool.Add(new FlyingArcItem { Rt = fImg.rectTransform, Img = fImg });
            }

            for (int i = 0; i < 20; i++)
            {
                var fl = UiKit.CreateText("FloatLbl_" + i, _worldFxLayer, "", 28, UiKit.BrightGold,
                    TextAnchor.MiddleCenter, true, true);
                fl.raycastTarget = false;
                fl.horizontalOverflow = HorizontalWrapMode.Overflow;
                fl.verticalOverflow = VerticalWrapMode.Overflow;
                fl.rectTransform.sizeDelta = new Vector2(420f, 44f);
                fl.gameObject.SetActive(false);
                _floatLabelPool.Add(new WorldFloatLabel { Rt = fl.rectTransform, Txt = fl });
            }

            _wharfUnloadComboTxt = UiKit.CreateText("WharfUnloadCombo", _worldFxLayer, "", 34, UiKit.BrightGold,
                TextAnchor.MiddleCenter, true, true);
            _wharfUnloadComboTxt.raycastTarget = false;
            _wharfUnloadComboTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            _wharfUnloadComboRt = _wharfUnloadComboTxt.rectTransform;
            _wharfUnloadComboRt.sizeDelta = new Vector2(360f, 52f);
            _wharfUnloadComboTxt.gameObject.SetActive(false);
        }

        void BuildFloatingJoystick()
        {
            _joyRoot = UiKit.CreateRect("FloatingRudder", transform);
            _joyRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _joyRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _joyRoot.sizeDelta = new Vector2(162f, 162f);

            _joyRingImg = UiKit.CreateImage("Ring", _joyRoot, UiKit.LoadArtSprite("UI/ui_radar_bezel"),
                new Color(1f, 0.94f, 0.78f, 0.46f));
            _joyRingImg.raycastTarget = false;
            UiKit.Stretch(_joyRingImg.rectTransform);

            _joyKnobImg = UiKit.CreateImage("WheelKnob", _joyRoot, UiKit.LoadArtSprite("UI/ui_joy_wheel"),
                new Color(1f, 0.98f, 0.92f, 0.88f));
            _joyKnobImg.raycastTarget = false;
            _joyKnobRt = _joyKnobImg.rectTransform;
            _joyKnobRt.sizeDelta = new Vector2(86f, 86f);
            _joyKnobRt.anchoredPosition = Vector2.zero;

            _joyRoot.gameObject.SetActive(false);
        }

        void BuildMinimalTopHud()
        {
            _safeTopHud = UiKit.CreateRect("SafeTopHud", transform);
            ApplyTopSafeLayout();
            PortraitViewport.SafeAreaChanged += ApplyTopSafeLayout;

            // 左侧：海区名 + 当前金币（完整避让右上微信胶囊！）
            var secPill = UiKit.CreateSkinPanel("SectorPill", _safeTopHud, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            secPill.raycastTarget = false;
            secPill.rectTransform.SetAnchors(0.025f, 0.12f, 0.30f, 0.88f);
            _sectorTitleText = UiKit.CreateText("Txt", secPill.transform, "迷雾浅礁", 25, UiKit.BrightIvory,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_sectorTitleText.rectTransform, 8f, 2f, 8f, 2f);

            var goldPill = UiKit.CreateSkinPanel("GoldPill", _safeTopHud, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            goldPill.raycastTarget = false;
            goldPill.rectTransform.SetAnchors(0.315f, 0.12f, 0.545f, 0.88f);
            var coinIc = UiKit.CreateImage("Ic", goldPill.transform, UiKit.LoadArtSprite("UI/Icons/icon_coin"));
            coinIc.raycastTarget = false;
            coinIc.preserveAspect = true;
            coinIc.rectTransform.SetAnchors(0.05f, 0.14f, 0.28f, 0.86f);
            _goldHudText = UiKit.CreateText("Val", goldPill.transform, "¥450", 26, UiKit.BrightGold,
                TextAnchor.MiddleRight, true, true);
            _goldHudText.rectTransform.SetAnchors(0.28f, 0.08f, 0.94f, 0.92f);

            // 中右：货舱装载量（严格止步 x=0.755，把右上 24.5% 完完整整留给微信胶囊！）
            _cargoPillBg = UiKit.CreateSkinPanel("CargoPill", _safeTopHud, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            _cargoPillBg.raycastTarget = false;
            _cargoPillBg.rectTransform.SetAnchors(0.56f, 0.12f, 0.755f, 0.88f);
            _cargoHudText = UiKit.CreateText("Val", _cargoPillBg.transform, "货舱 0/12", 24, UiKit.BrightIvory,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_cargoHudText.rectTransform, 6f, 2f, 6f, 2f);

            // 顶部细长海况提示横幅（自动淡隐，绝不挡船！）
            _bannerPillBg = UiKit.CreateSkinPanel("GuideBanner", transform, "UI/Studio/Pills/pill_obsidian",
                new Color(1f, 1f, 1f, 0.92f), true);
            _bannerPillBg.raycastTarget = false;
            _bannerPillBg.rectTransform.SetAnchors(0.10f, 0.835f, 0.90f, 0.875f);
            _bannerText = UiKit.CreateText("Txt", _bannerPillBg.transform, "", 24, UiKit.BrightGold,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_bannerText.rectTransform, 14f, 2f, 14f, 2f);
            _bannerPillBg.gameObject.SetActive(false);
        }

        void BuildCompassAndActionButtons()
        {
            // 智能边缘黄金罗盘箭头（指向母港卸货 / 可点亮灯塔 / 巨妖 Boss）
            _compassRoot = UiKit.CreateRect("CompassGuide", transform);
            _compassRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _compassRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _compassRoot.sizeDelta = new Vector2(140f, 92f);

            var arrowImg = UiKit.CreateImage("Arrow", _compassRoot, UiKit.LoadArtSprite("UI/ui_radar_arrow"), Color.white);
            arrowImg.raycastTarget = false;
            arrowImg.preserveAspect = true;
            _compassArrowRt = arrowImg.rectTransform;
            _compassArrowRt.sizeDelta = new Vector2(76f, 38f);
            _compassArrowRt.anchoredPosition = new Vector2(0f, 24f);

            var lblBg = UiKit.CreateSkinPanel("LblBg", _compassRoot, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            lblBg.raycastTarget = false;
            lblBg.rectTransform.sizeDelta = new Vector2(138f, 34f);
            lblBg.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            _compassLabel = UiKit.CreateText("Txt", lblBg.transform, "回港卸货", 22, UiKit.BrightGold,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_compassLabel.rectTransform, 6f, 1f, 6f, 1f);
            _compassRoot.gameObject.SetActive(false);

            // 右下角极简双圆钮：船坞改装（上） + 重击声呐（下）
            _shipyardBtnRoot = UiKit.CreateRect("ShipyardQuickBtn", transform);
            _shipyardBtnRoot.SetAnchors(0.79f, 0.184f, 0.965f, 0.274f);
            var syImg = _shipyardBtnRoot.gameObject.AddComponent<Image>();
            syImg.sprite = UiKit.LoadArtSprite("UI/icon_lobby_shipyard");
            syImg.preserveAspect = true;
            var syBtn = _shipyardBtnRoot.gameObject.AddComponent<Button>();
            syBtn.targetGraphic = syImg;
            _shipyardBtnRoot.gameObject.AddComponent<PressBounceFx>();
            syBtn.onClick.AddListener(OpenDockShipyardModal);

            var syLblBg = UiKit.CreateSkinPanel("LblBg", _shipyardBtnRoot, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            syLblBg.raycastTarget = false;
            syLblBg.rectTransform.SetAnchors(0.02f, -0.10f, 0.98f, 0.22f);
            var syLbl = UiKit.CreateText("Txt", syLblBg.transform, "船坞改装", 22, UiKit.BrightIvory,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(syLbl.rectTransform, 2f, 0f, 2f, 0f);

            var badge = UiKit.CreateSkinPanel("UpgradeBadge", _shipyardBtnRoot, "UI/Studio/Pills/pill_jade", Color.white, true);
            badge.raycastTarget = false;
            badge.rectTransform.SetAnchors(0.54f, 0.72f, 0.98f, 1.00f);
            var bTxt = UiKit.CreateText("Txt", badge.transform, "可升", 22, UiKit.BrightIvory,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(bTxt.rectTransform, 2f, 0f, 2f, 0f);
            _shipyardCanBuyBadge = badge.gameObject;

            _sonarBtnRoot = UiKit.CreateRect("SonarQuickBtn", transform);
            _sonarBtnRoot.SetAnchors(0.79f, 0.064f, 0.965f, 0.154f);
            var sImg = _sonarBtnRoot.gameObject.AddComponent<Image>();
            sImg.sprite = UiKit.LoadArtSprite("UI/skill_sonar");
            sImg.preserveAspect = true;
            _sonarBtn = _sonarBtnRoot.gameObject.AddComponent<Button>();
            _sonarBtn.targetGraphic = sImg;
            _sonarBtnRoot.gameObject.AddComponent<PressBounceFx>();
            _sonarBtn.onClick.AddListener(OnClickSonar);

            _sonarCdMask = UiKit.CreateImage("CdMask", _sonarBtnRoot, UiKit.LoadArtSprite("UI/ui_wheel_glass"),
                new Color(0.02f, 0.06f, 0.12f, 0.78f));
            _sonarCdMask.raycastTarget = false;
            _sonarCdMask.type = Image.Type.Filled;
            _sonarCdMask.fillMethod = Image.FillMethod.Radial360;
            _sonarCdMask.fillAmount = 0f;
            UiKit.Stretch(_sonarCdMask.rectTransform, 6f, 6f, 6f, 6f);

            var sLblBg = UiKit.CreateSkinPanel("LblBg", _sonarBtnRoot, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            sLblBg.raycastTarget = false;
            sLblBg.rectTransform.SetAnchors(0.02f, -0.10f, 0.98f, 0.22f);
            _sonarBtnText = UiKit.CreateText("Txt", sLblBg.transform, "清弹声呐", 22, UiKit.BrightGold,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_sonarBtnText.rectTransform, 2f, 0f, 2f, 0f);

            // 左下角情境钮：仅在母港停泊且身上携带稀有/大红秘宝时亮起，直通黑市鉴宝台（×2 竞拍）！
            var appBtn = UiKit.CreateSkinButton("WharfAppraiseBtn", transform, "UI/ui_btn_amber",
                "黑市鉴宝 (×2)", UiKit.BrightIvory, 28, OnClickWharfAppraise);
            _wharfAppraiseBtnRoot = appBtn.GetComponent<RectTransform>();
            _wharfAppraiseBtnRoot.SetAnchors(0.04f, 0.064f, 0.50f, 0.138f);
            _wharfAppraiseLabel = appBtn.GetComponentInChildren<Text>();
            _wharfAppraiseBtnRoot.gameObject.SetActive(false);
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
            float topFrac = Mathf.Clamp(PortraitViewport.TopSafeDesignPx / PortraitViewport.DesignH, 0.026f, 0.112f);
            float yMax = 1f - topFrac;
            float yMin = yMax - 0.060f;
            _safeTopHud.SetAnchors(0f, yMin, 1f, yMax);
            if (_bannerPillBg != null)
                _bannerPillBg.rectTransform.SetAnchors(0.09f, yMin - 0.048f, 0.91f, yMin - 0.008f);
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
            if (!visible)
            {
                _joyDragging = false;
                _joyPointerId = -999;
                if (_joyRoot != null) _joyRoot.gameObject.SetActive(false);
            }
        }

        public void BeginVoyage(PlayerProgress progress)
        {
            _sim = new VoyageSim(progress);
            _camInitialized = false;
            _lastSyncedPhase = VoyagePhase.Sailing;
            _joyDragging = false;
            _joyPointerId = -999;
            if (_joyRoot != null) _joyRoot.gameObject.SetActive(false);

            ClearDynamicVisuals();
            BuildWorldIslandsAndLighthouses();
            SyncOverlayVisibility();
            RenderFrame(0.016f);
        }

        void ClearDynamicVisuals()
        {
            for (int i = 0; i < _islandVisuals.Count; i++)
                if (_islandVisuals[i] != null) Destroy(_islandVisuals[i].gameObject);
            _islandVisuals.Clear();

            foreach (var kv in _lighthouseVisuals)
                if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject);
            _lighthouseVisuals.Clear();

            foreach (var kv in _entityVisuals)
                if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject);
            _entityVisuals.Clear();

            foreach (var kv in _cannonVisuals)
            {
                if (kv.Value.ShadowRt != null) Destroy(kv.Value.ShadowRt.gameObject);
                if (kv.Value.BallRt != null) Destroy(kv.Value.BallRt.gameObject);
            }
            _cannonVisuals.Clear();

            foreach (var kv in _dangerVisuals)
                if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject);
            _dangerVisuals.Clear();

            foreach (var kv in _lootVisuals)
                if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject);
            _lootVisuals.Clear();

            for (int i = 0; i < _wakePool.Count; i++) _wakePool[i].Img.gameObject.SetActive(false);
            for (int i = 0; i < _burstPool.Count; i++) _burstPool[i].Img.gameObject.SetActive(false);
            for (int i = 0; i < _flyingArcPool.Count; i++) _flyingArcPool[i].Img.gameObject.SetActive(false);
            for (int i = 0; i < _floatLabelPool.Count; i++) _floatLabelPool[i].Txt.gameObject.SetActive(false);
        }

        void BuildWorldIslandsAndLighthouses()
        {
            string[] islandNames =
            {
                "Sprites/island_archipelago_a",
                "Sprites/island_archipelago_b",
                "Sprites/island_archipelago_c",
                "Sprites/island_archipelago_d",
            };
            var surfSp = UiKit.LoadArtSprite("Vfx/fx_reef_surf_ring");

            for (int i = 0; i < _sim.Islands.Count; i++)
            {
                var isl = _sim.Islands[i];
                var rt = UiKit.CreateRect("EnvIsland_" + isl.Id, _islandLayer);
                rt.anchoredPosition = new Vector2(isl.X, isl.Y);
                rt.sizeDelta = new Vector2(isl.VisualSize, isl.VisualSize);

                var surf = UiKit.CreateImage("EnvSurfRing", rt, surfSp, new Color(0.84f, 0.96f, 1f, 0.42f));
                surf.raycastTarget = false;
                UiKit.Stretch(surf.rectTransform, -18f, -18f, -18f, -18f);

                var sp = UiKit.LoadArtSprite(islandNames[isl.SpriteVariant % islandNames.Length]);
                var bg = UiKit.CreateImage("EnvIslandBg", rt, sp, Color.white);
                bg.raycastTarget = false;
                bg.preserveAspect = true;
                UiKit.Stretch(bg.rectTransform);
                bg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, isl.RotationDeg);
                _islandVisuals.Add(rt);
            }

            var lhSp = UiKit.LoadArtSprite("Sprites/sea_lighthouse");
            var glintSp = UiKit.LoadArtSprite("Vfx/fx_wreck_glint");
            for (int i = 0; i < _sim.Lighthouses.Count; i++)
            {
                var lh = _sim.Lighthouses[i];
                var root = UiKit.CreateRect("EnvFogLighthouse_" + lh.Id, _landmarkLayer);
                root.anchoredPosition = new Vector2(lh.X, lh.Y);
                root.sizeDelta = new Vector2(360f, 360f);

                var ring = UiKit.CreateImage("EnvFundRing", root, surfSp, new Color(1f, 0.84f, 0.34f, 0.65f));
                ring.raycastTarget = false;
                ring.rectTransform.sizeDelta = new Vector2(lh.TriggerRadius * 2f, lh.TriggerRadius * 2f);

                var aura = UiKit.CreateImage("EnvAura", root, glintSp, new Color(1f, 0.90f, 0.45f, 0.25f));
                aura.raycastTarget = false;
                aura.rectTransform.sizeDelta = new Vector2(260f, 260f);

                var tower = UiKit.CreateImage("EnvTower", root, lhSp, Color.white);
                tower.raycastTarget = false;
                tower.preserveAspect = true;
                tower.rectTransform.sizeDelta = new Vector2(168f, 196f);

                var pill = UiKit.CreateSkinPanel("EnvCostPill", root, "UI/Studio/Pills/pill_obsidian", Color.white, true);
                pill.raycastTarget = false;
                pill.rectTransform.anchoredPosition = new Vector2(0f, -112f);
                pill.rectTransform.sizeDelta = new Vector2(270f, 44f);
                var lbl = UiKit.CreateText("Txt", pill.transform, $"{lh.Name} · ¥{lh.UnlockCost:N0}", 23, UiKit.BrightGold,
                    TextAnchor.MiddleCenter, true, true);
                UiKit.Stretch(lbl.rectTransform, 8f, 2f, 8f, 2f);

                _lighthouseVisuals[lh.Id] = new LighthouseVisual
                {
                    Root = root,
                    TowerImg = tower,
                    AuraImg = aura,
                    RingImg = ring,
                    CostPillObj = pill.gameObject,
                    CostLabel = lbl,
                };
            }
        }

        public void TriggerShowcaseLightning(float peakSec = 0.36f)
        {
            _lightningPeakDuration = Mathf.Max(0.18f, peakSec);
            _lightningFlashTimer = _lightningPeakDuration;
        }

        public void ShowJoystickForShowcase(Vector2 localPos, Vector2 stickNorm)
        {
            if (_joyRoot == null) return;
            _joyRoot.anchoredPosition = localPos;
            _joyKnobRt.anchoredPosition = stickNorm * (JoyMaxThrow * 0.85f);
            _joyKnobRt.localRotation = Quaternion.Euler(0f, 0f, -stickNorm.x * 42f);
            _joyRoot.gameObject.SetActive(true);
        }

        public void HideJoystickImmediate()
        {
            _joyDragging = false;
            _joyPointerId = -999;
            if (_joyRoot != null) _joyRoot.gameObject.SetActive(false);
        }

        public void ClearFloatLabelsImmediate()
        {
            for (int i = 0; i < _floatLabelPool.Count; i++) _floatLabelPool[i].Txt.gameObject.SetActive(false);
            _wharfUnloadComboGold = 0;
            _wharfUnloadComboTimer = 0f;
            if (_wharfUnloadComboTxt != null) _wharfUnloadComboTxt.gameObject.SetActive(false);
        }

        void Update()
        {
            if (_sim == null || !gameObject.activeInHierarchy) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // 支持桌面键盘 WASD / 方向键测试体验（触摸拖舵优先）
            if (!_joyDragging && _sim.Phase == VoyagePhase.Sailing)
            {
                float kx = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float ky = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                if (kx != 0f || ky != 0f)
                    _sim.SetRudderInput(kx, ky);
                else if (!_joyDragging && Input.anyKey == false && _sim.RudderActive && !Application.isBatchMode)
                    _sim.SetRudderInput(0f, 0f);
            }

            if (_sim.Phase == VoyagePhase.Sailing)
            {
                _sim.Step(dt, out bool extracted, out bool lost);
                ProcessSimEvents();
                if (extracted) { _app.OnVoyageExtracted(_sim); return; }
                if (lost) { _app.OnVoyageLostAtSea(_sim); return; }
            }

            if (_sim.Phase != _lastSyncedPhase)
            {
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
            }

            RenderFrame(dt);
        }

        void ProcessSimEvents()
        {
            for (int i = 0; i < _sim.FrameEvents.Count; i++)
            {
                var ev = _sim.FrameEvents[i];
                switch (ev.Kind)
                {
                    case SimEventKind.BroadsideFired:
                        AudioManager.Instance?.PlaySfx("sfx_winch_crit", 0.56f);
                        SpawnWorldBurst("Vfx/fx_muzzle_flash", new Vector2(ev.X, ev.Y), 96f, new Color(1f, 0.88f, 0.48f, 0.96f), 0.18f, 0.55f, 1.35f, 180f);
                        SpawnWorldBurst("Vfx/fx_steam", new Vector2(ev.X, ev.Y), 118f, new Color(0.95f, 0.97f, 1f, 0.72f), 0.42f, 0.45f, 1.45f, 45f);
                        TriggerShake(0.08f, 4.5f);
                        break;

                    case SimEventKind.EnemyBroadside:
                        AudioManager.Instance?.PlaySfx("sfx_fish_hit", 0.50f);
                        SpawnWorldBurst("Vfx/fx_steam", new Vector2(ev.X, ev.Y), 108f, new Color(1f, 0.78f, 0.72f, 0.65f), 0.36f, 0.45f, 1.35f, -40f);
                        break;

                    case SimEventKind.CannonImpact:
                        AudioManager.Instance?.PlaySfx("sfx_fish_hit", ev.Flag ? 0.82f : 0.66f);
                        SpawnWorldBurst("Vfx/fx_mine_explosion", new Vector2(ev.X, ev.Y), 112f,
                            ev.Flag ? new Color(1f, 0.34f, 0.24f, 0.96f) : new Color(1f, 0.78f, 0.32f, 0.95f),
                            0.26f, 0.42f, 1.38f, 120f);
                        if (!ev.Flag && ev.Value > 0)
                            SpawnFloatLabel($"-{ev.Value}", new Vector2(ev.X, ev.Y + 84f), new Color(1f, 0.92f, 0.72f, 1f), 0.55f);
                        break;

                    case SimEventKind.WaterSplash:
                        SpawnWorldBurst("Vfx/fx_splash", new Vector2(ev.X, ev.Y), 92f, new Color(0.82f, 0.96f, 1f, 0.78f), 0.32f, 0.40f, 1.32f, 60f);
                        break;

                    case SimEventKind.EntitySunk:
                    case SimEventKind.BossSlain:
                        AudioManager.Instance?.PlaySfx(ev.Flag ? "sfx_fanfare" : "sfx_crit_burst", ev.Flag ? 0.98f : 0.84f);
                        PlatformService.VibrateMedium();
                        SpawnWorldBurst("Vfx/fx_starburst", new Vector2(ev.X, ev.Y), ev.Flag ? 340f : 196f,
                            ev.Flag ? new Color(1f, 0.86f, 0.34f, 1f) : new Color(1f, 0.72f, 0.28f, 0.95f),
                            0.55f, 0.35f, 1.50f, 95f);
                        SpawnFloatLabel($"击沉 {ev.Label}", new Vector2(ev.X, ev.Y + 96f), UiKit.BrightGold, 0.95f);
                        TriggerShake(ev.Flag ? 0.35f : 0.16f, ev.Flag ? 14f : 7.5f);
                        break;

                    case SimEventKind.CratePicked:
                        AudioManager.Instance?.PlayCoinCombo(0.72f);
                        SpawnWorldBurst("Vfx/fx_coin_glint", new Vector2(ev.X, ev.Y), 84f, UiKit.BrightGold, 0.26f, 0.45f, 1.25f, 90f);
                        break;

                    case SimEventKind.RelicPicked:
                        AudioManager.Instance?.PlayHighReward("sfx_chest_open", 0.92f);
                        PlatformService.VibrateMedium();
                        SpawnWorldBurst("Vfx/fx_starburst", new Vector2(ev.X, ev.Y), 210f,
                            ev.Flag ? new Color(1f, 0.36f, 0.26f, 0.98f) : UiKit.BrightGold, 0.55f, 0.35f, 1.45f, 110f);
                        SpawnFloatLabel($"获【{ev.Label}】", new Vector2(ev.X, ev.Y + 104f),
                            ev.Flag ? new Color(1f, 0.62f, 0.42f, 1f) : UiKit.BrightGold, 1.15f);
                        break;

                    case SimEventKind.CrateUnloaded:
                        AudioManager.Instance?.PlayCoinCombo(0.86f);
                        PlatformService.VibrateLight();
                        SpawnFlyingArcItem("Sprites/loot_locked_chest",
                            new Vector2(ev.X, ev.Y),
                            new Vector2(VoyageSim.HomeWharfX, VoyageSim.HomeWharfY),
                            0.36f, 92f);
                        SpawnWorldBurst("Vfx/fx_coin_glint", new Vector2(VoyageSim.HomeWharfX, VoyageSim.HomeWharfY), 108f, UiKit.BrightGold, 0.28f, 0.4f, 1.35f, 110f);
                        _wharfUnloadComboGold += ev.Value;
                        _wharfUnloadComboTimer = 1.15f;
                        if (_wharfUnloadComboTxt != null)
                        {
                            _wharfUnloadComboTxt.text = $"卸货入账 +¥{_wharfUnloadComboGold:N0}";
                            _wharfUnloadComboRt.anchoredPosition = new Vector2(VoyageSim.HomeWharfX, VoyageSim.HomeWharfY + 128f);
                            _wharfUnloadComboRt.localScale = Vector3.one * 1.24f;
                            _wharfUnloadComboTxt.gameObject.SetActive(true);
                        }
                        _app.Save();
                        break;

                    case SimEventKind.HullRepaired:
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.78f);
                        SpawnFloatLabel("船甲已修满!", new Vector2(ev.X, ev.Y + 64f), UiKit.BrightJade, 0.9f);
                        break;

                    case SimEventKind.LighthouseFunding:
                        AudioManager.Instance?.PlayCoinCombo(0.76f);
                        SpawnFlyingArcItem("UI/Icons/icon_coin",
                            new Vector2(_sim.BoatX, _sim.BoatY),
                            new Vector2(ev.X, ev.Y + 24f),
                            0.30f, 74f);
                        break;

                    case SimEventKind.LighthouseLit:
                        AudioManager.Instance?.PlayHighReward("sfx_fanfare", 0.98f);
                        PlatformService.VibrateMedium();
                        SpawnWorldBurst("Vfx/fx_starburst", new Vector2(ev.X, ev.Y), 420f, UiKit.BrightGold, 0.85f, 0.30f, 1.65f, 70f);
                        SpawnWorldBurst("Vfx/fx_sonar_wave", new Vector2(ev.X, ev.Y), 540f, new Color(0.55f, 1f, 0.82f, 0.95f), 0.72f, 0.25f, 1.80f, 0f);
                        SpawnFloatLabel($"解锁【{ev.Label}】!", new Vector2(ev.X, ev.Y + 95f), UiKit.BrightGold, 1.45f);
                        TriggerShake(0.28f, 10f);
                        _app.Save();
                        break;

                    case SimEventKind.BoatDamaged:
                        AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.82f);
                        PlatformService.VibrateMedium();
                        TriggerShake(0.20f, 11f);
                        SpawnFloatLabel($"-{ev.Value}", new Vector2(ev.X + 46f, ev.Y + 42f), new Color(1f, 0.44f, 0.40f, 1f), 0.75f);
                        break;

                    case SimEventKind.SonarPulse:
                        AudioManager.Instance?.PlaySfx("sfx_sonar_ping", 0.96f);
                        PlatformService.VibrateMedium();
                        TriggerShake(0.16f, 8f);
                        break;

                    case SimEventKind.UpgradedLive:
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.94f);
                        SpawnWorldBurst("Vfx/fx_starburst", new Vector2(_sim.BoatX, _sim.BoatY), 240f, UiKit.BrightGold, 0.55f, 0.35f, 1.45f, 90f);
                        SpawnFloatLabel(ev.Label, new Vector2(_sim.BoatX, _sim.BoatY + 72f), UiKit.BrightGold, 1.1f);
                        _app.Save();
                        break;
                }
            }
        }

        void RenderFrame(float dt)
        {
            if (_sim == null) return;
            float t = Time.unscaledTime;

            // 1. 平滑前瞻相机跟随（始终给玩家航向留出开阔视野！）
            float hRad = _sim.BoatHeadingDeg * Mathf.Deg2Rad;
            Vector2 lookTarget = new Vector2(
                _sim.BoatX + Mathf.Cos(hRad) * 62f,
                _sim.BoatY + Mathf.Sin(hRad) * 62f);
            lookTarget.x = Mathf.Clamp(lookTarget.x, VoyageSim.WorldMinX + 420f, VoyageSim.WorldMaxX - 420f);
            lookTarget.y = Mathf.Clamp(lookTarget.y, VoyageSim.WorldMinY + 620f, VoyageSim.WorldMaxY - 620f);

            if (!_camInitialized)
            {
                _camPos = lookTarget;
                _camInitialized = true;
            }
            else
            {
                float k = 1f - Mathf.Exp(-6.8f * dt);
                _camPos = Vector2.Lerp(_camPos, lookTarget, k);
            }

            Vector2 shakeOff = Vector2.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                float f = _shakeTimer * 4f;
                shakeOff = new Vector2(
                    Mathf.Sin(t * 78f) * _shakeAmp * Mathf.Min(1f, f),
                    Mathf.Cos(t * 92f) * _shakeAmp * Mathf.Min(1f, f));
            }
            _worldRoot.anchoredPosition = -_camPos + shakeOff;

            // 2. 更新世界锚定活海 Shader + 动态暗夜探照光影 Shader + 暴雨天雷
            UpdateOceanAndLighting(dt, t);

            // 3. 更新母港码头与雾海灯塔动画
            UpdateLandmarksVisuals(t);

            // 4. 更新主角战船 + 左右侧舷扇形射界（精确对齐 BroadsideRange！）
            UpdateBoatVisuals(dt, t);

            // 5. 同步敌船/海怪/炮弹/红圈/漂浮战利品箱与世界特效池
            SyncEntitiesVisuals(t);
            SyncCannonballsVisuals();
            SyncDangerRingsVisuals(t);
            SyncLootCratesVisuals(t);
            UpdateWorldFxPools(dt, t);

            // 6. 刷新顶部极简 HUD、边缘罗盘箭头与右下圆钮
            UpdateHudAndControls(t);
        }

        void UpdateOceanAndLighting(float dt, float t)
        {
            if (_lightningFlashTimer > 0f) _lightningFlashTimer = Mathf.Max(0f, _lightningFlashTimer - dt);
            float flash01 = _lightningFlashTimer > 0f ? Mathf.Clamp01(_lightningFlashTimer / Mathf.Max(0.1f, _lightningPeakDuration)) : 0f;
            float storm = _sim.StormIntensity;

            if (_livingOceanMat != null)
            {
                _livingOceanMat.SetFloat(PropStormIntensity, storm);
                _livingOceanMat.SetFloat(PropLightningFlash, flash01);
                _livingOceanMat.SetVector(PropScrollOffset, new Vector4(0f, 0f, _sim.BiomeDepth01 * 0.25f, 0f));
            }

            // 暴雨雨丝（仅深海风暴区显现）
            if (_stormRainImg != null)
            {
                float rainA = Mathf.Clamp01((storm - 0.35f) * 0.85f) * 0.58f;
                _stormRainImg.color = new Color(0.84f, 0.95f, 1f, rainA);
                if (rainA > 0.01f)
                {
                    _rainScrollX = (_rainScrollX + dt * 0.65f) % 1f;
                    _rainScrollY = (_rainScrollY + dt * 2.1f) % 1f;
                    _stormRainImg.uvRect = new Rect(_rainScrollX, _rainScrollY, 1.6f, 2.2f);
                }
            }

            // 偶发天雷闪烁（第 3 海区巨妖风暴渊氛围拉满！）
            if (_lightningBoltImg != null)
            {
                bool showBolt = flash01 > 0.35f;
                _lightningBoltImg.gameObject.SetActive(showBolt);
                if (showBolt)
                {
                    _lightningBoltRt.anchoredPosition = new Vector2(180f * Mathf.Sin(t * 17f), 260f);
                    _lightningBoltImg.color = new Color(0.86f, 0.96f, 1f, (flash01 - 0.3f) * 1.15f);
                }
            }

            // 动态暗夜光影（母港/第1海区明亮清透 -> 第2海区微雾暮色 -> 第3海区深渊暗夜探照灯！）
            if (_dynamicLightingMat != null)
            {
                float vw = Mathf.Max(1f, _seaViewport.rect.width);
                float vh = Mathf.Max(1f, _seaViewport.rect.height);
                Vector2 boatUv = WorldToViewportUv(_sim.BoatX, _sim.BoatY, vw, vh);
                float hRad = _sim.BoatHeadingDeg * Mathf.Deg2Rad;
                float darkAlpha = _sim.CurrentSector == 1 ? 0.07f : (_sim.CurrentSector == 2 ? 0.32f : 0.66f);

                _dynamicLightingMat.SetFloat(PropDarknessAlpha, darkAlpha);
                _dynamicLightingMat.SetFloat(PropLightningFlash, flash01);
                _dynamicLightingMat.SetVector(PropBoatScreenUV, new Vector4(boatUv.x, boatUv.y, vw / vh, 1.0f));
                _dynamicLightingMat.SetVector(PropBoatDirAndRange, new Vector4(Mathf.Cos(hRad), Mathf.Sin(hRad), 0.44f, 0.78f));

                // 寻找最近亮灯灯塔照明孔
                Vector2 lhUv = WorldToViewportUv(VoyageSim.HomeLighthouseX, VoyageSim.HomeLighthouseY, vw, vh);
                float lhBest = Vector2.Distance(new Vector2(_sim.BoatX, _sim.BoatY), new Vector2(VoyageSim.HomeLighthouseX, VoyageSim.HomeLighthouseY));
                for (int i = 0; i < _sim.Lighthouses.Count; i++)
                {
                    var lh = _sim.Lighthouses[i];
                    if (!lh.IsLit) continue;
                    float d = Vector2.Distance(new Vector2(_sim.BoatX, _sim.BoatY), new Vector2(lh.X, lh.Y));
                    if (d < lhBest) { lhBest = d; lhUv = WorldToViewportUv(lh.X, lh.Y, vw, vh); }
                }
                _dynamicLightingMat.SetVector(PropLighthouseUV, new Vector4(lhUv.x, lhUv.y, 0.30f, 0.92f));

                var boss = _sim.FindActiveBoss();
                if (boss != null)
                {
                    Vector2 bUv = WorldToViewportUv(boss.X, boss.Y, vw, vh);
                    _dynamicLightingMat.SetVector(PropBossBeaconUV, new Vector4(bUv.x, bUv.y, 0.24f, 0.82f));
                }
                else
                {
                    _dynamicLightingMat.SetVector(PropBossBeaconUV, new Vector4(0.5f, 0.5f, 0.15f, 0f));
                }
                _dynamicLightingMat.SetVector(PropMythicBeaconUV, new Vector4(0.5f, 0.5f, 0.14f, 0f));
            }

            if (_dreadVignette != null)
            {
                float hpRatio = (float)_sim.HullHp / Mathf.Max(1, _sim.MaxHullHp);
                float hurtA = _sim.HitFlashTimer > 0f ? 0.55f : (hpRatio < 0.32f ? (0.20f + 0.14f * Mathf.Sin(t * 7f)) : 0f);
                _dreadVignette.color = new Color(0.84f, 0.12f, 0.12f, hurtA);
            }
        }

        Vector2 WorldToViewportUv(float wx, float wy, float vw, float vh)
        {
            float sx = (wx - _camPos.x) / vw + 0.5f;
            float sy = (wy - _camPos.y) / vh + 0.5f;
            return new Vector2(sx, sy);
        }

        bool IsWorldLabelInSafeViewport(float wx, float wy)
        {
            float vw = _seaViewport != null && _seaViewport.rect.width > 100f ? _seaViewport.rect.width : 1080f;
            float vh = _seaViewport != null && _seaViewport.rect.height > 100f ? _seaViewport.rect.height : 1920f;
            float sx = wx - _camPos.x;
            float sy = wy - _camPos.y;
            return Mathf.Abs(sx) <= vw * 0.36f && sy >= -vh * 0.40f && sy <= vh * 0.28f;
        }

        void UpdateLandmarksVisuals(float t)
        {
            if (_homeWharfRingRt != null)
            {
                float pulse = 1f + 0.03f * Mathf.Sin(t * 3.0f);
                _homeWharfRingRt.localScale = Vector3.one * pulse;
                _homeWharfRingImg.color = _sim.IsInHomeWharf
                    ? new Color(0.36f, 1f, 0.72f, 0.92f)
                    : new Color(0.32f, 0.94f, 0.70f, 0.62f);
            }
            if (_homeWharfLabelRt != null)
                _homeWharfLabelRt.gameObject.SetActive(IsWorldLabelInSafeViewport(VoyageSim.HomeWharfX, VoyageSim.HomeWharfY - 84f));
            if (_homeShipyardRingRt != null)
                _homeShipyardRingRt.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(t * 2.6f + 1f));
            if (_homeShipyardLabelRt != null)
                _homeShipyardLabelRt.gameObject.SetActive(IsWorldLabelInSafeViewport(VoyageSim.HomeShipyardBuoyX, VoyageSim.HomeShipyardBuoyY - 64f));

            for (int i = 0; i < _sim.Lighthouses.Count; i++)
            {
                var lh = _sim.Lighthouses[i];
                if (!_lighthouseVisuals.TryGetValue(lh.Id, out var v)) continue;
                bool pillVisible = IsWorldLabelInSafeViewport(lh.X, lh.Y - 112f);
                if (v.CostPillObj != null) v.CostPillObj.SetActive(pillVisible);
                if (lh.IsLit)
                {
                    v.TowerImg.color = Color.white;
                    v.AuraImg.color = new Color(1f, 0.90f, 0.44f, 0.44f + 0.12f * Mathf.Sin(t * 3.2f));
                    v.RingImg.color = new Color(0.36f, 0.98f, 0.74f, 0.50f);
                    v.CostLabel.text = $"{lh.SectorName} · 已点亮";
                    v.CostLabel.color = UiKit.BrightJade;
                }
                else
                {
                    int remain = Math.Max(0, lh.UnlockCost - lh.FundedGold);
                    bool canFund = _sim.Progress.Gold >= remain;
                    v.TowerImg.color = new Color(0.56f, 0.66f, 0.78f, 1f);
                    v.AuraImg.color = new Color(1f, 0.80f, 0.36f, canFund ? (0.28f + 0.12f * Mathf.Sin(t * 5f)) : 0.10f);
                    v.RingImg.color = canFund ? new Color(1f, 0.86f, 0.32f, 0.86f) : new Color(0.75f, 0.82f, 0.90f, 0.48f);
                    v.CostLabel.text = $"{lh.Name} · ¥{remain:N0}";
                    v.CostLabel.color = canFund ? UiKit.BrightGold : UiKit.BrightIvory;
                }
            }
        }

        void UpdateBoatVisuals(float dt, float t)
        {
            _boatPivot.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY);
            _boatPivot.localRotation = Quaternion.Euler(0f, 0f, _sim.BoatHeadingDeg - 90f);

            // 轻微纵摇呼吸感，航行时更有劈波斩浪重量感
            float bob = 1f + 0.022f * Mathf.Sin(t * 3.8f);
            _boatVisual.localScale = new Vector3(bob, 1f / bob, 1f);
            _boatSpriteImg.color = _sim.HitFlashTimer > 0f
                ? new Color(1f, 0.48f, 0.42f, 1f)
                : Color.white;

            // 左右侧舷扇形射界（像素级匹配 BroadsideRange，锁敌瞬亮金焰！）
            float arcSidePx = _sim.BroadsideRange / 0.906f;
            _portArcRt.sizeDelta = new Vector2(arcSidePx, arcSidePx);
            _starboardArcRt.sizeDelta = new Vector2(arcSidePx, arcSidePx);

            _portArcImg.color = ComputeBroadsideArcColor(_sim.PortHasTarget, _sim.PortFlashTimer, _sim.PortReloadTimer, _sim.BroadsideReloadDuration);
            _starboardArcImg.color = ComputeBroadsideArcColor(_sim.StarboardHasTarget, _sim.StarboardFlashTimer, _sim.StarboardReloadTimer, _sim.BroadsideReloadDuration);

            // 暗夜探照灯在深海区更亮
            float coneA = _sim.CurrentSector == 1 ? 0.24f : (_sim.CurrentSector == 2 ? 0.52f : 0.82f);
            _searchlightConeImg.color = new Color(1f, 0.94f, 0.74f, coneA);

            // 声呐扩散波纹
            if (_sim.SonarRingVisualTimer > 0f)
            {
                float p = 1f - (_sim.SonarRingVisualTimer / 0.72f);
                float sz = Mathf.Lerp(160f, GameDefs.GetSonarRevealRadius(_sim.Progress.SonarLevel) * 2.1f, p);
                _sonarRingImg.rectTransform.sizeDelta = new Vector2(sz, sz);
                _sonarRingImg.color = new Color(0.38f, 0.98f, 1f, (1f - p) * 0.88f);
            }
            else
            {
                _sonarRingImg.color = new Color(0.38f, 0.98f, 1f, 0f);
            }

            // 船尾白浪尾迹（按真实航速自动产生弧形航迹！）
            if (_sim.BoatSpeed > 35f && _sim.Phase == VoyagePhase.Sailing)
            {
                _wakeSpawnAcc += dt * (_sim.BoatSpeed / 220f);
                if (_wakeSpawnAcc >= 0.055f)
                {
                    _wakeSpawnAcc = 0f;
                    float hRad = _sim.BoatHeadingDeg * Mathf.Deg2Rad;
                    var wb = _wakePool[_wakeCursor % _wakePool.Count];
                    _wakeCursor++;
                    wb.Age = 0f;
                    wb.WorldPos = new Vector2(_sim.BoatX - Mathf.Cos(hRad) * 58f, _sim.BoatY - Mathf.Sin(hRad) * 58f);
                    wb.Rt.anchoredPosition = wb.WorldPos;
                    wb.Rt.localScale = Vector3.one * 0.75f;
                    wb.Img.gameObject.SetActive(true);
                }
            }

            // 紧凑血条紧贴战船下方（与船体零遮挡、永不与飘字撞车）
            _boatHpRoot.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY - 102f);
            float hpPct = Mathf.Clamp01((float)_sim.HullHp / Mathf.Max(1, _sim.MaxHullHp));
            _boatHpFill.rectTransform.anchorMax = new Vector2(0.05f + 0.90f * hpPct, 0.86f);
            _boatHpText.text = $"{_sim.HullHp}/{_sim.MaxHullHp}";
        }

        static Color ComputeBroadsideArcColor(bool hasTarget, float flashTimer, float reloadTimer, float reloadMax)
        {
            if (flashTimer > 0f)
                return new Color(1f, 0.95f, 0.62f, 0.95f);
            if (hasTarget)
            {
                float ready = 1f - Mathf.Clamp01(reloadTimer / Mathf.Max(0.1f, reloadMax));
                return new Color(1f, 0.82f, 0.28f, 0.62f + 0.28f * ready);
            }
            return new Color(0.95f, 0.97f, 1f, 0.34f);
        }

        void SyncEntitiesVisuals(float t)
        {
            var aliveIds = new HashSet<int>();
            for (int i = 0; i < _sim.Entities.Count; i++)
            {
                var e = _sim.Entities[i];
                if (!e.Alive) continue;
                aliveIds.Add(e.Id);
                if (!_entityVisuals.TryGetValue(e.Id, out var v))
                {
                    v = CreateEntityVisual(e);
                    _entityVisuals[e.Id] = v;
                }

                v.Root.anchoredPosition = new Vector2(e.X, e.Y);
                v.Body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, e.HeadingDeg - 90f);
                v.Body.color = e.HitFlashTimer > 0f ? new Color(1f, 0.56f, 0.48f, 1f) : GetEntityTint(e.Kind);

                if (v.StunFx != null) v.StunFx.gameObject.SetActive(e.StunTimer > 0f);
                if (v.AuraFx != null)
                {
                    v.AuraFx.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * (e.IsBoss ? -42f : 28f));
                }

                // 敌舰红色侧舷蓄力预警扇（清晰告知玩家何时绕行或穿 T！）
                if (v.BroadsideWarningArc != null)
                {
                    bool tele = e.HasBroadside && e.TelegraphTimer > 0f;
                    v.BroadsideWarningArc.gameObject.SetActive(tele);
                    if (tele)
                    {
                        float arcPx = e.BroadsideRange / 0.906f;
                        v.BroadsideWarningArc.rectTransform.sizeDelta = new Vector2(arcPx, arcPx);
                        float arcDeg = e.HeadingDeg + (e.TelegraphStarboard ? -90f : 90f);
                        v.BroadsideWarningArc.rectTransform.localRotation = Quaternion.Euler(0f, 0f, arcDeg);
                        float p = 1f - Mathf.Clamp01(e.TelegraphTimer / Mathf.Max(0.1f, e.TelegraphDuration));
                        float pulse = 0.55f + 0.40f * p + 0.12f * Mathf.Sin(t * 28f);
                        v.BroadsideWarningArc.color = new Color(1f, 0.24f, 0.18f, Mathf.Clamp01(pulse));
                    }
                }

                // 巨鲨冲锋红线预警
                if (v.ChargeLaser != null)
                {
                    bool showLaser = e.Kind == SeaEntityKind.SawShark && e.IsCharging && e.TelegraphTimer > 0f;
                    v.ChargeLaser.gameObject.SetActive(showLaser);
                    if (showLaser)
                    {
                        v.ChargeLaser.rectTransform.localRotation = Quaternion.Euler(0f, 0f, e.HeadingDeg);
                        v.ChargeLaser.color = new Color(1f, 0.24f, 0.20f, 0.55f + 0.35f * Mathf.Sin(t * 32f));
                    }
                }

                // 血条（受击或 Boss 时常显）
                bool showHp = e.IsBoss || e.Hp < e.MaxHp || e.Kind == SeaEntityKind.TreasureGalleon;
                v.HpBarRoot.SetActive(showHp);
                if (showHp)
                {
                    float pct = Mathf.Clamp01((float)e.Hp / Mathf.Max(1, e.MaxHp));
                    v.HpFill.rectTransform.anchorMax = new Vector2(0.05f + 0.90f * pct, 0.86f);
                    if (v.HpText != null) v.HpText.text = $"{e.Hp}";
                }
            }

            var toRemove = new List<int>();
            foreach (var kv in _entityVisuals)
                if (!aliveIds.Contains(kv.Key)) toRemove.Add(kv.Key);
            for (int i = 0; i < toRemove.Count; i++)
            {
                Destroy(_entityVisuals[toRemove[i]].Root.gameObject);
                _entityVisuals.Remove(toRemove[i]);
            }
        }

        EntityVisual CreateEntityVisual(SeaEntity e)
        {
            var root = UiKit.CreateRect("Entity_" + e.Kind + "_" + e.Id, _entityLayer);
            root.sizeDelta = new Vector2(e.VisualSize, e.VisualSize);

            var v = new EntityVisual { Root = root };

            if (e.HasBroadside)
            {
                var warn = UiKit.CreateImage("EnemyBroadsideWarn", root, UiKit.LoadArtSprite("Vfx/fx_broadside_arc"),
                    new Color(1f, 0.24f, 0.18f, 0.75f));
                warn.raycastTarget = false;
                warn.rectTransform.pivot = new Vector2(0.047f, 0.5f);
                warn.rectTransform.anchoredPosition = Vector2.zero;
                warn.gameObject.SetActive(false);
                v.BroadsideWarningArc = warn;
            }

            if (e.Kind == SeaEntityKind.SawShark)
            {
                var laser = UiKit.CreateImage("SharkChargeLaser", root, UiKit.LoadArtSprite("Vfx/fx_slash_arc"),
                    new Color(1f, 0.24f, 0.20f, 0.80f));
                laser.raycastTarget = false;
                laser.rectTransform.pivot = new Vector2(0f, 0.5f);
                laser.rectTransform.sizeDelta = new Vector2(360f, 42f);
                laser.gameObject.SetActive(false);
                v.ChargeLaser = laser;
            }

            if (e.IsBoss || e.Kind == SeaEntityKind.TreasureGalleon || e.Kind == SeaEntityKind.TreasureWreck)
            {
                string auraPath = e.IsBoss ? "Vfx/fx_kraken_miasma" : "Vfx/fx_wreck_glint";
                Color auraCol = e.IsBoss ? new Color(0.86f, 0.18f, 0.24f, 0.62f) : new Color(1f, 0.88f, 0.42f, 0.54f);
                var aura = UiKit.CreateImage("AuraFx", root, UiKit.LoadArtSprite(auraPath), auraCol);
                aura.raycastTarget = false;
                aura.rectTransform.sizeDelta = new Vector2(e.VisualSize * 1.25f, e.VisualSize * 1.25f);
                v.AuraFx = aura;
            }

            var body = UiKit.CreateImage("EntitySprite", root, UiKit.LoadArtSprite(GetEntitySpritePath(e.Kind)), GetEntityTint(e.Kind));
            body.raycastTarget = false;
            body.preserveAspect = true;
            UiKit.Stretch(body.rectTransform);
            v.Body = body;

            var stun = UiKit.CreateImage("StunFx", root, UiKit.LoadArtSprite("Vfx/fx_electric_ring"), new Color(0.42f, 0.96f, 1f, 0.9f));
            stun.raycastTarget = false;
            stun.rectTransform.sizeDelta = new Vector2(e.VisualSize * 0.92f, e.VisualSize * 0.92f);
            stun.gameObject.SetActive(false);
            v.StunFx = stun;

            float barW = e.IsBoss ? 188f : 112f;
            float barH = e.IsBoss ? 28f : 22f;
            var hpTrack = UiKit.CreateSkinPanel("HpBar", root, "UI/ui_hp_frame_dark", Color.white, true);
            hpTrack.pixelsPerUnitMultiplier = 3.2f;
            hpTrack.raycastTarget = false;
            hpTrack.rectTransform.sizeDelta = new Vector2(barW, barH);
            hpTrack.rectTransform.anchoredPosition = new Vector2(0f, e.VisualSize * 0.52f + 16f);
            var hpFill = UiKit.CreateSkinPanel("Fill", hpTrack.transform, "UI/ui_hp_fill_enemy", Color.white, true);
            hpFill.pixelsPerUnitMultiplier = 2.6f;
            hpFill.raycastTarget = false;
            hpFill.rectTransform.SetAnchors(0.05f, 0.14f, 0.95f, 0.86f);
            v.HpBarRoot = hpTrack.gameObject;
            v.HpFill = hpFill;

            if (e.IsBoss)
            {
                var hpTxt = UiKit.CreateText("Txt", hpTrack.transform, $"{e.Hp}", 20, UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
                UiKit.Stretch(hpTxt.rectTransform, 4f, 0f, 4f, 0f);
                v.HpText = hpTxt;

                var bTag = UiKit.CreateSkinPanel("BossBadge", root, "UI/Studio/Pills/pill_crimson", Color.white, true);
                bTag.raycastTarget = false;
                bTag.rectTransform.sizeDelta = new Vector2(180f, 36f);
                bTag.rectTransform.anchoredPosition = new Vector2(0f, e.VisualSize * 0.52f + 50f);
                var bTxt = UiKit.CreateText("Txt", bTag.transform, "深渊巨妖王", 22, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                UiKit.Stretch(bTxt.rectTransform, 6f, 2f, 6f, 2f);
                v.BossTag = bTag.gameObject;
            }
            return v;
        }

        static string GetEntitySpritePath(SeaEntityKind kind) => kind switch
        {
            SeaEntityKind.MerchantSchooner => "Sprites/boat_trawler",
            SeaEntityKind.GhostSloop => "Sprites/sea_ghost_galleon",
            SeaEntityKind.TreasureWreck => "Sprites/sea_shipwreck",
            SeaEntityKind.Piranha => "Sprites/mob_abyss_piranha",
            SeaEntityKind.GhostFrigate => "Sprites/sea_ghost_galleon",
            SeaEntityKind.TreasureGalleon => "Sprites/sea_ghost_galleon",
            SeaEntityKind.SawShark => "Sprites/mob_abyss_shark",
            SeaEntityKind.KrakenBoss => "Sprites/sea_kraken",
            _ => "Sprites/sea_ghost_galleon",
        };

        static Color GetEntityTint(SeaEntityKind kind) => kind switch
        {
            SeaEntityKind.MerchantSchooner => new Color(1f, 0.90f, 0.66f, 1f),
            SeaEntityKind.GhostSloop => new Color(0.68f, 0.96f, 0.92f, 1f),
            SeaEntityKind.GhostFrigate => new Color(0.78f, 0.68f, 1f, 1f),
            SeaEntityKind.TreasureGalleon => new Color(1f, 0.86f, 0.44f, 1f),
            _ => Color.white,
        };

        void SyncCannonballsVisuals()
        {
            var aliveIds = new HashSet<int>();
            var ballSp = UiKit.LoadArtSprite("Vfx/fx_cannonball");
            var shadowSp = UiKit.LoadArtSprite("Vfx/fx_splash");

            for (int i = 0; i < _sim.Cannonballs.Count; i++)
            {
                var c = _sim.Cannonballs[i];
                if (!c.Alive) continue;
                aliveIds.Add(c.Id);
                if (!_cannonVisuals.TryGetValue(c.Id, out var v))
                {
                    var shImg = UiKit.CreateImage("CbShadow_" + c.Id, _projectileLayer, shadowSp, new Color(0.02f, 0.06f, 0.12f, 0.48f));
                    shImg.raycastTarget = false;
                    shImg.rectTransform.sizeDelta = new Vector2(28f, 16f);

                    Color tint = c.IsInkBall ? new Color(0.80f, 0.34f, 1f, 1f)
                        : (c.IsEnemy ? new Color(1f, 0.44f, 0.32f, 1f) : Color.white);
                    var bImg = UiKit.CreateImage("Cb_" + c.Id, _projectileLayer, ballSp, tint);
                    bImg.raycastTarget = false;
                    bImg.rectTransform.sizeDelta = new Vector2(c.IsEnemy ? 30f : 32f, c.IsEnemy ? 30f : 32f);

                    v = new CannonballVisual { ShadowRt = shImg.rectTransform, BallRt = bImg.rectTransform, BallImg = bImg };
                    _cannonVisuals[c.Id] = v;
                }

                float arcH = c.ArcHeight;
                float apexScale = 1f + 0.34f * Mathf.Sin(c.Progress01 * Mathf.PI);
                v.ShadowRt.anchoredPosition = new Vector2(c.X, c.Y);
                v.BallRt.anchoredPosition = new Vector2(c.X, c.Y + arcH);
                v.BallRt.localScale = Vector3.one * apexScale;
            }

            var toRemove = new List<int>();
            foreach (var kv in _cannonVisuals)
                if (!aliveIds.Contains(kv.Key)) toRemove.Add(kv.Key);
            for (int i = 0; i < toRemove.Count; i++)
            {
                var v = _cannonVisuals[toRemove[i]];
                Destroy(v.ShadowRt.gameObject);
                Destroy(v.BallRt.gameObject);
                _cannonVisuals.Remove(toRemove[i]);
            }
        }

        void SyncDangerRingsVisuals(float t)
        {
            var aliveIds = new HashSet<int>();
            var ringSp = UiKit.LoadArtSprite("Vfx/fx_boss_telegraph");
            for (int i = 0; i < _sim.DangerRings.Count; i++)
            {
                var r = _sim.DangerRings[i];
                if (!r.Alive) continue;
                aliveIds.Add(r.Id);
                if (!_dangerVisuals.TryGetValue(r.Id, out var v))
                {
                    var root = UiKit.CreateRect("DangerRing_" + r.Id, _dangerLayer);
                    var outer = UiKit.CreateImage("Outer", root, ringSp, new Color(1f, 0.24f, 0.20f, 0.90f));
                    outer.raycastTarget = false;
                    UiKit.Stretch(outer.rectTransform);
                    var inner = UiKit.CreateImage("Inner", root, ringSp, new Color(1f, 0.22f, 0.16f, 0.48f));
                    inner.raycastTarget = false;
                    UiKit.Stretch(inner.rectTransform);
                    v = new DangerRingVisual { Root = root, OuterRing = outer, InnerFill = inner };
                    _dangerVisuals[r.Id] = v;
                }
                v.Root.anchoredPosition = new Vector2(r.X, r.Y);
                v.Root.sizeDelta = new Vector2(r.Radius * 2f, r.Radius * 2f);
                v.InnerFill.rectTransform.localScale = Vector3.one * Mathf.Clamp(r.Progress01, 0.15f, 1f);
            }

            var toRemove = new List<int>();
            foreach (var kv in _dangerVisuals)
                if (!aliveIds.Contains(kv.Key)) toRemove.Add(kv.Key);
            for (int i = 0; i < toRemove.Count; i++)
            {
                Destroy(_dangerVisuals[toRemove[i]].Root.gameObject);
                _dangerVisuals.Remove(toRemove[i]);
            }
        }

        void SyncLootCratesVisuals(float t)
        {
            var aliveIds = new HashSet<int>();
            var glintSp = UiKit.LoadArtSprite("Vfx/fx_coin_glint");
            for (int i = 0; i < _sim.LootCrates.Count; i++)
            {
                var c = _sim.LootCrates[i];
                if (!c.Alive) continue;
                aliveIds.Add(c.Id);
                if (!_lootVisuals.TryGetValue(c.Id, out var v))
                {
                    var root = UiKit.CreateRect("LootCrate_" + c.Id, _lootLayer);
                    bool isRelic = c.RelicDef != null;
                    bool isMythic = isRelic && c.RelicDef.Rarity == LootRarity.Mythic;
                    float sz = isRelic ? 76f : 56f;
                    root.sizeDelta = new Vector2(sz, sz);

                    Color glowCol = isMythic ? new Color(1f, 0.34f, 0.22f, 0.85f)
                        : (isRelic ? new Color(1f, 0.84f, 0.30f, 0.78f) : new Color(1f, 0.90f, 0.45f, 0.56f));
                    var glow = UiKit.CreateImage("Glow", root, glintSp, glowCol);
                    glow.raycastTarget = false;
                    glow.rectTransform.sizeDelta = new Vector2(sz * 1.48f, sz * 1.48f);

                    string spPath = isRelic ? ("Sprites/" + c.RelicDef.SpriteName) : "Sprites/loot_locked_chest";
                    var ic = UiKit.CreateImage("WorldCrateArt", root, UiKit.LoadArtSprite(spPath), Color.white);
                    ic.raycastTarget = false;
                    ic.preserveAspect = true;
                    UiKit.Stretch(ic.rectTransform, 4f, 4f, 4f, 4f);

                    v = new LootCrateVisual { Root = root, GlowImg = glow, IconImg = ic };
                    _lootVisuals[c.Id] = v;
                }
                float bob = Mathf.Sin(t * 4.2f + c.BobPhase) * 6f;
                v.Root.anchoredPosition = new Vector2(c.X, c.Y + bob);
                v.GlowImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 48f);
            }

            var toRemove = new List<int>();
            foreach (var kv in _lootVisuals)
                if (!aliveIds.Contains(kv.Key)) toRemove.Add(kv.Key);
            for (int i = 0; i < toRemove.Count; i++)
            {
                Destroy(_lootVisuals[toRemove[i]].Root.gameObject);
                _lootVisuals.Remove(toRemove[i]);
            }
        }

        void UpdateWorldFxPools(float dt, float t)
        {
            for (int i = 0; i < _wakePool.Count; i++)
            {
                var w = _wakePool[i];
                if (!w.Img.gameObject.activeSelf) continue;
                w.Age += dt;
                if (w.Age >= w.Life) { w.Img.gameObject.SetActive(false); continue; }
                float p = w.Age / w.Life;
                w.Rt.anchoredPosition = w.WorldPos;
                w.Rt.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.85f, p);
                w.Img.color = new Color(0.80f, 0.96f, 1f, (1f - p) * 0.42f);
            }

            for (int i = 0; i < _burstPool.Count; i++)
            {
                var b = _burstPool[i];
                if (!b.Img.gameObject.activeSelf) continue;
                b.Age += dt;
                if (b.Age >= b.Life) { b.Img.gameObject.SetActive(false); continue; }
                float p = b.Age / b.Life;
                b.Rt.localScale = Vector3.one * Mathf.Lerp(b.StartScale, b.EndScale, p);
                b.Rt.Rotate(0f, 0f, b.RotSpeed * dt);
                var c = b.Img.color;
                c.a = (1f - p) * 0.92f;
                b.Img.color = c;
            }

            for (int i = 0; i < _flyingArcPool.Count; i++)
            {
                var f = _flyingArcPool[i];
                if (!f.Img.gameObject.activeSelf) continue;
                f.Age += dt;
                if (f.Age >= f.Life) { f.Img.gameObject.SetActive(false); continue; }
                float p = f.Age / f.Life;
                Vector2 pos = Vector2.Lerp(f.StartWorld, f.EndWorld, p);
                pos.y += Mathf.Sin(p * Mathf.PI) * f.PeakH;
                f.Rt.anchoredPosition = pos;
                f.Rt.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(p * Mathf.PI));
            }

            for (int i = 0; i < _floatLabelPool.Count; i++)
            {
                var fl = _floatLabelPool[i];
                if (!fl.Txt.gameObject.activeSelf) continue;
                fl.Age += dt;
                if (fl.Age >= fl.Life) { fl.Txt.gameObject.SetActive(false); continue; }
                float p = fl.Age / fl.Life;
                fl.Rt.anchoredPosition = fl.StartWorldPos + new Vector2(0f, p * 44f);
                var c = fl.BaseColor;
                c.a = p > 0.65f ? Mathf.Lerp(1f, 0f, (p - 0.65f) / 0.35f) : 1f;
                fl.Txt.color = c;
            }

            if (_wharfUnloadComboTimer > 0f && _wharfUnloadComboTxt != null)
            {
                _wharfUnloadComboTimer = Mathf.Max(0f, _wharfUnloadComboTimer - dt);
                _wharfUnloadComboRt.localScale = Vector3.Lerp(_wharfUnloadComboRt.localScale, Vector3.one, 10f * dt);
                if (_wharfUnloadComboTimer <= 0f)
                {
                    _wharfUnloadComboGold = 0;
                    _wharfUnloadComboTxt.gameObject.SetActive(false);
                }
            }

            // 风暴海浪漂浮泡沫带
            _stormWaveSpawnAcc += dt * (0.6f + _sim.StormIntensity * 2.2f);
            if (_stormWaveSpawnAcc >= 0.85f)
            {
                _stormWaveSpawnAcc = 0f;
                for (int i = 0; i < _stormWavePool.Count; i++)
                {
                    var sw = _stormWavePool[i];
                    if (sw.Img.gameObject.activeSelf) continue;
                    sw.Age = 0f;
                    sw.Life = 2.0f;
                    sw.PeakAlpha = 0.22f + _sim.StormIntensity * 0.32f;
                    sw.WorldPos = _camPos + new Vector2(UnityEngine.Random.Range(-520f, 520f), UnityEngine.Random.Range(-780f, 780f));
                    sw.Vel = new Vector2(-42f, -26f);
                    sw.Rt.sizeDelta = new Vector2(210f, 84f);
                    sw.Img.gameObject.SetActive(true);
                    break;
                }
            }
            for (int i = 0; i < _stormWavePool.Count; i++)
            {
                var sw = _stormWavePool[i];
                if (!sw.Img.gameObject.activeSelf) continue;
                sw.Age += dt;
                if (sw.Age >= sw.Life) { sw.Img.gameObject.SetActive(false); continue; }
                sw.WorldPos += sw.Vel * dt;
                sw.Rt.anchoredPosition = sw.WorldPos;
                float a = Mathf.Sin((sw.Age / sw.Life) * Mathf.PI) * sw.PeakAlpha;
                sw.Img.color = new Color(0.84f, 0.96f, 1f, a);
            }
        }

        void UpdateHudAndControls(float t)
        {
            _sectorTitleText.text = _sim.GetSectorTitle(_sim.CurrentSector);
            _goldHudText.text = $"¥{_sim.Progress.Gold:N0}";
            _cargoHudText.text = $"货舱 {_sim.CargoCount}/{_sim.CargoCap}";
            bool cargoFull = _sim.CargoCount >= _sim.CargoCap;
            _cargoHudText.color = cargoFull ? UiKit.BrightGold : UiKit.BrightIvory;

            bool showBanner = _sim.Phase == VoyagePhase.Sailing && _sim.GuideBannerTimer > 0f && !string.IsNullOrEmpty(_sim.ActiveGuideBanner);
            _bannerPillBg.gameObject.SetActive(showBanner);
            if (showBanner) _bannerText.text = _sim.ActiveGuideBanner;

            // 船坞可升级提示点
            bool canUpgrade = false;
            foreach (ShipUpgradeType ut in Enum.GetValues(typeof(ShipUpgradeType)))
            {
                int lv = _sim.Progress.GetUpgradeLevel(ut);
                if (lv < 5 && _sim.Progress.Gold >= GameDefs.GetUpgradeCost(ut, lv)) { canUpgrade = true; break; }
            }
            if (_shipyardCanBuyBadge != null) _shipyardCanBuyBadge.SetActive(canUpgrade);

            // 声呐冷却进度
            float cdFrac = Mathf.Clamp01(_sim.SonarCooldownTimer / Mathf.Max(0.1f, _sim.SonarCooldownMax));
            _sonarCdMask.fillAmount = cdFrac;
            _sonarBtnText.text = cdFrac > 0.01f ? $"{Mathf.CeilToInt(_sim.SonarCooldownTimer)}s" : "清弹声呐";

            // 泊港秘宝黑市鉴宝入口
            bool showAppraise = _sim.Phase == VoyagePhase.Sailing && _sim.IsInHomeWharf && _sim.CarriedRelics.Count > 0;
            _wharfAppraiseBtnRoot.gameObject.SetActive(showAppraise);
            if (showAppraise && _wharfAppraiseLabel != null)
                _wharfAppraiseLabel.text = $"黑市鉴宝 ({_sim.CarriedRelics.Count}件·×2)";

            // 边缘智能黄金罗盘箭头
            if (_sim.Phase == VoyagePhase.Sailing)
            {
                _sim.GetCompassGuidance(out float tx, out float ty, out string hint, out bool isHome);
                float dx = tx - _sim.BoatX;
                float dy = ty - _sim.BoatY;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                bool needArrow = dist > 540f && (isHome ? (_sim.CargoCount >= Math.Max(4, (int)(_sim.CargoCap * 0.72f))) : true);
                _compassRoot.gameObject.SetActive(needArrow);
                if (needArrow)
                {
                    float ang = Mathf.Atan2(dy, dx);
                    float edgeX = Mathf.Clamp(Mathf.Cos(ang) * 410f, -380f, 380f);
                    float edgeY = Mathf.Clamp(Mathf.Sin(ang) * 650f, -540f, 520f);
                    _compassRoot.anchoredPosition = new Vector2(edgeX, edgeY);
                    _compassArrowRt.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                    _compassLabel.text = hint;
                }
            }
            else
            {
                _compassRoot.gameObject.SetActive(false);
            }
        }

        // ================= 浮动虚拟舵盘触控逻辑（100% 拟人丝滑手感！） =================
        void AddTrigger(EventTrigger trigger, EventTriggerType type, Action<BaseEventData> cb)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(d => cb(d));
            trigger.triggers.Add(entry);
        }

        void OnSeaPointerDown(BaseEventData data)
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            var pe = data as PointerEventData;
            if (pe == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, pe.position, pe.pressEventCamera, out var local))
                return;

            _joyDragging = true;
            _joyPointerId = pe.pointerId;
            _joyOriginLocal = local;
            _joyRoot.anchoredPosition = local;
            _joyKnobRt.anchoredPosition = Vector2.zero;
            _joyRoot.gameObject.SetActive(true);
            _sim.SetRudderInput(0f, 0f);
        }

        void OnSeaDrag(BaseEventData data)
        {
            if (!_joyDragging || _sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            var pe = data as PointerEventData;
            if (pe == null || pe.pointerId != _joyPointerId) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, pe.position, pe.pressEventCamera, out var local))
                return;

            Vector2 delta = local - _joyOriginLocal;
            float mag = delta.magnitude;
            Vector2 clamped = mag > JoyMaxThrow ? (delta / mag) * JoyMaxThrow : delta;
            _joyKnobRt.anchoredPosition = clamped;
            _joyKnobRt.localRotation = Quaternion.Euler(0f, 0f, -clamped.x * 0.9f);

            Vector2 norm = clamped / JoyMaxThrow;
            _sim.SetRudderInput(norm.x, norm.y);
        }

        void OnSeaPointerUp(BaseEventData data)
        {
            var pe = data as PointerEventData;
            if (pe != null && pe.pointerId != _joyPointerId) return;
            _joyDragging = false;
            _joyPointerId = -999;
            if (_joyRoot != null) _joyRoot.gameObject.SetActive(false);
            _sim?.SetRudderInput(0f, 0f);
        }

        void OnClickSonar()
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            if (_sim.TryTriggerSonarPulse(out int hits, out int cleared))
            {
                string msg = cleared > 0 ? $"清弹 {cleared} 发 · 震伤 {hits} 敌！" : $"重击声呐震晕 {hits} 敌！";
                SpawnFloatLabel(msg, new Vector2(_sim.BoatX, _sim.BoatY + 76f), new Color(0.56f, 0.98f, 1f, 1f), 0.95f);
            }
        }

        void OnClickWharfAppraise()
        {
            if (_sim == null || _sim.CarriedRelics.Count == 0) return;
            _sim.ForceExtractForTest();
            _app.OnVoyageExtracted(_sim);
        }

        void TriggerShake(float duration, float amp)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeAmp = Mathf.Max(_shakeAmp, amp);
        }

        void SpawnWorldBurst(string artPath, Vector2 pos, float size, Color col, float life, float s0, float s1, float rotSpd)
        {
            for (int i = 0; i < _burstPool.Count; i++)
            {
                var b = _burstPool[i];
                if (b.Img.gameObject.activeSelf) continue;
                b.Img.sprite = UiKit.LoadArtSprite(artPath);
                b.Img.color = col;
                b.Rt.anchoredPosition = pos;
                b.Rt.sizeDelta = new Vector2(size, size);
                b.Rt.localScale = Vector3.one * s0;
                b.Age = 0f;
                b.Life = life;
                b.StartScale = s0;
                b.EndScale = s1;
                b.RotSpeed = rotSpd;
                b.Img.gameObject.SetActive(true);
                return;
            }
        }

        void SpawnFlyingArcItem(string artPath, Vector2 start, Vector2 end, float life, float peakH)
        {
            for (int i = 0; i < _flyingArcPool.Count; i++)
            {
                var f = _flyingArcPool[i];
                if (f.Img.gameObject.activeSelf) continue;
                f.Img.sprite = UiKit.LoadArtSprite(artPath);
                f.StartWorld = start;
                f.EndWorld = end;
                f.Age = 0f;
                f.Life = life;
                f.PeakH = peakH;
                f.Rt.anchoredPosition = start;
                f.Img.gameObject.SetActive(true);
                return;
            }
        }

        void SpawnFloatLabel(string text, Vector2 worldPos, Color col, float life)
        {
            if (!IsWorldLabelInSafeViewport(worldPos.x, worldPos.y)) return;

            // 反重叠智能排布：避开已激活的飘字与地上战利品箱图标，零文字撞压！
            Vector2 pos = worldPos;
            for (int iter = 0; iter < 4; iter++)
            {
                bool bumped = false;
                for (int i = 0; i < _floatLabelPool.Count; i++)
                {
                    var other = _floatLabelPool[i];
                    if (!other.Txt.gameObject.activeSelf) continue;
                    Vector2 op = other.Rt.anchoredPosition;
                    if (Mathf.Abs(pos.x - op.x) < 210f && Mathf.Abs(pos.y - op.y) < 56f)
                    {
                        // 若同区域连续伤害跳字过多，直接合并刷新，画面清爽零堆叠！
                        if (text.StartsWith("-") && other.Txt.text.StartsWith("-") && other.Age < 0.25f)
                        {
                            if (int.TryParse(text.Substring(1), out int n1) && int.TryParse(other.Txt.text.Substring(1), out int n2))
                            {
                                other.Txt.text = $"-{n1 + n2}";
                                other.Age = 0f;
                                return;
                            }
                        }
                        pos.y = op.y + 62f;
                        bumped = true;
                    }
                }
                if (_sim != null)
                {
                    for (int k = 0; k < _sim.LootCrates.Count; k++)
                    {
                        var cr = _sim.LootCrates[k];
                        if (!cr.Alive) continue;
                        if (Mathf.Abs(pos.x - cr.X) < 110f && Mathf.Abs(pos.y - cr.Y) < 68f)
                        {
                            pos.y = cr.Y + 76f;
                            bumped = true;
                        }
                    }
                }
                if (!bumped) break;
            }
            if (!IsWorldLabelInSafeViewport(pos.x, pos.y)) return;

            for (int i = 0; i < _floatLabelPool.Count; i++)
            {
                var fl = _floatLabelPool[i];
                if (fl.Txt.gameObject.activeSelf) continue;
                fl.Txt.text = text;
                fl.BaseColor = col;
                fl.Txt.color = col;
                fl.StartWorldPos = pos;
                fl.Rt.anchoredPosition = pos;
                fl.Age = 0f;
                fl.Life = life;
                fl.Txt.gameObject.SetActive(true);
                return;
            }
        }
    }
}
