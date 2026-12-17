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
    /// 《暗潮摸金船》v6.0 【一体分屏 · 无尽破浪远航】主视图（Partial 1/2：上半屏 55% 无尽活海激战 + 中部铆钉舰舷护栏 + 探照灯聚光集火 + 极简顶栏）：
    /// - 彻底废除封闭小笼子地图与打断心流的波间全屏弹窗！大海通过 _ScrollOffset.y 永无止境向北破浪，两翼群岛与海面暗礁 1:1 物理同步向南掠过；
    /// - 点按或滑动上半屏任意海面，探照灯即刻聚光锁定幽灵宝船/秘宝残骸/深渊巨妖王，全舰齐射 +30% 集火暴击；
    /// - 顶栏精简为两块暗海铜铭板（左侧：海区航程进度 + 实时倍率；右侧：实时收益 + 随时可点【返航】见好就收）；
    /// - 中部实木舰舷栏自然分隔海面与甲板，内置耐久血条、实时战力与化学反应流派、以及【重击声呐】大招钮！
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

        // 视口内坐标基准偏移：让 BoatAnchorY(-162) 居中在海面视口下 1/3，SeaMaxY(640) 恰抵北方地平线！
        const float SeaWorldOffsetY = -158f;

        BlueDiverApp _app;
        VoyageSim _sim;
        public VoyageSim ActiveSim => _sim;

        // 上半屏无尽活海视口
        RectTransform _seaViewport;
        RectTransform _worldRoot;
        RectTransform _oceanLayer;
        Image _oceanImg;
        Material _livingOceanMat;
        RectTransform _stormWaveLayer;
        RectTransform _wakeLayer;
        RectTransform _sceneryLayer;
        RectTransform _monsterLayer;
        RectTransform _mineLayer;
        RectTransform _projectileLayer;
        RectTransform _worldFxLayer;
        RawImage _stormRainImg;
        Image _dynamicLightingOverlay;
        Material _dynamicLightingMat;
        Image _lightningBoltImg;
        RectTransform _lightningBoltRt;
        float _rainScrollX;
        float _rainScrollY;
        float _smoothedDanger;
        float _lightningFlashTimer;
        float _lightningPeakDuration = 0.28f;
        float _stormWaveSpawnAcc;

        readonly List<StormWaveNode> _stormWavePool = new List<StormWaveNode>();
        readonly Dictionary<int, SceneryVisual> _sceneryVisuals = new Dictionary<int, SceneryVisual>();

        // 主角战舰 & 探照灯聚光准星
        RectTransform _boatPivot;
        RectTransform _boatVisual;
        Image _boatSpriteImg;
        RectTransform _searchlightCone;
        Image _searchlightConeImg;
        Image _sonarRingImg;
        RectTransform _focusReticleRt;
        Image _focusReticleImg;
        Text _focusReticleLabel;

        // 实体池
        readonly Dictionary<int, MonsterVisual> _monsterVisuals = new Dictionary<int, MonsterVisual>();
        readonly Dictionary<int, RectTransform> _projVisuals = new Dictionary<int, RectTransform>();
        readonly Dictionary<int, RectTransform> _orbVisuals = new Dictionary<int, RectTransform>();
        readonly List<Image> _orbitMineImgs = new List<Image>();
        readonly List<ChainArcFx> _chainArcPool = new List<ChainArcFx>();
        readonly List<WakeBubble> _wakePool = new List<WakeBubble>();
        readonly List<WorldBurstFx> _burstPool = new List<WorldBurstFx>();
        readonly List<WorldFloatLabel> _floatLabelPool = new List<WorldFloatLabel>();
        int _wakeCursor;
        float _wakeSpawnAcc;

        // 顶部安全区极简双铜牌 HUD + 动态事件横幅
        RectTransform _safeTopHud;
        Text _sectorTitleText;
        Text _sectorMultText;
        Image _sectorBarFill;
        Text _haulGoldText;
        Button _extractTopBtn;
        Image _bannerPillBg;
        Text _bannerText;
        Image _dreadVignette;

        // 中部实木舰舷栏（衔接上方大海与下方甲板！）
        RectTransform _shipRailRt;
        Image _railHpFill;
        Text _railHpText;
        Text _railPowerText;
        Button _sonarBtn;
        Image _sonarCdFill;
        Text _sonarBtnText;
        float _hpFlashTimer;

        // 震屏与阶段跟踪
        float _shakeTimer;
        float _shakeAmp;
        VoyagePhase _lastSyncedPhase = VoyagePhase.DeckPrep;
        int _lastTrayVisualSignature = -1;
        int _lastHoldVisualSignature = -1;

        sealed class SceneryVisual
        {
            public RectTransform Root;
            public Image Body;
            public Image SurfRing;
            public int LastVariant;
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

        sealed class StormWaveNode
        {
            public RectTransform Rt;
            public Image Img;
            public Vector2 WorldPos;
            public Vector2 Vel;
            public float Age;
            public float Life;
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

            // 全局深海实木底板（消除任何刘海/全面屏黑缝）
            var rootBg = gameObject.AddComponent<Image>();
            rootBg.color = new Color(0.032f, 0.062f, 0.094f, 1f);
            rootBg.raycastTarget = false;

            // 1. 上半屏无尽破浪活海视口（y = 0.448 .. 1.00）
            _seaViewport = UiKit.CreateRect("SeaViewport", transform);
            _seaViewport.SetAnchors(0f, 0.448f, 1f, 1f);
            var seaBg = _seaViewport.gameObject.AddComponent<Image>();
            seaBg.color = new Color(0.020f, 0.072f, 0.112f, 1f);
            seaBg.raycastTarget = true; // 接收点按/拖拽海面探照灯聚光集火！
            _seaViewport.gameObject.AddComponent<RectMask2D>();

            var seaTrigger = _seaViewport.gameObject.AddComponent<EventTrigger>();
            AddTrigger(seaTrigger, EventTriggerType.PointerDown, OnSeaPointerFocus);
            AddTrigger(seaTrigger, EventTriggerType.Drag, OnSeaPointerFocus);

            _worldRoot = UiKit.CreateRect("WorldRoot", _seaViewport);
            _worldRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _worldRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _worldRoot.sizeDelta = Vector2.zero;
            _worldRoot.anchoredPosition = new Vector2(0f, SeaWorldOffsetY);

            // GPU 无尽滚动活海（_ScrollOffset.y 与两翼群岛 1:1 绝对同步！）
            _oceanLayer = UiKit.CreateRect("OceanSurface", _worldRoot);
            _oceanImg = _oceanLayer.gameObject.AddComponent<Image>();
            _oceanImg.sprite = UiKit.LoadArtSprite("Bg/bg_ocean_tile");
            _oceanImg.raycastTarget = false;
            float oceanW = 2200f;
            float oceanH = 2200f;
            float oceanCenterY = 210f;
            _oceanLayer.sizeDelta = new Vector2(oceanW, oceanH);
            _oceanLayer.anchoredPosition = new Vector2(0f, oceanCenterY);

            _livingOceanMat = CreateRuntimeShaderMaterial("Materials/Mat_LivingOcean", "BlueDiver/LivingOcean");
            if (_livingOceanMat != null)
            {
                _oceanImg.type = Image.Type.Simple;
                _oceanImg.color = Color.white;
                _oceanImg.material = _livingOceanMat;
                _livingOceanMat.SetVector(PropWorldOrigin, new Vector4(0f, oceanCenterY, oceanW, oceanH));
                _livingOceanMat.SetVector(PropScrollOffset, Vector4.zero);
                _livingOceanMat.SetFloat(PropStormIntensity, 0f);
                _livingOceanMat.SetFloat(PropLightningFlash, 0f);
            }
            else
            {
                _oceanImg.type = Image.Type.Tiled;
                _oceanImg.pixelsPerUnitMultiplier = 0.72f;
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
            _sceneryLayer = UiKit.CreateRect("PassingSceneryLayer", _worldRoot);
            _monsterLayer = UiKit.CreateRect("MonsterLayer", _worldRoot);
            _mineLayer = UiKit.CreateRect("OrbitMineLayer", _worldRoot);
            _projectileLayer = UiKit.CreateRect("ProjectileLayer", _worldRoot);
            _worldFxLayer = UiKit.CreateRect("WorldFxLayer", _worldRoot);

            var splashSp = UiKit.LoadArtSprite("Vfx/fx_splash");
            var beamSp = UiKit.LoadArtSprite("Vfx/fx_searchlight_beam");
            var sonarSp = UiKit.LoadArtSprite("Vfx/fx_sonar_wave");
            var vignetteSp = UiKit.LoadArtSprite("UI/ui_sea_vignette");

            for (int i = 0; i < 24; i++)
            {
                var wb = UiKit.CreateImage("Wake_" + i, _wakeLayer, splashSp, new Color(0.74f, 0.96f, 1f, 0f));
                wb.raycastTarget = false;
                wb.rectTransform.sizeDelta = new Vector2(46f, 46f);
                wb.gameObject.SetActive(false);
                _wakePool.Add(new WakeBubble { Rt = wb.rectTransform, Img = wb, Life = 0.65f });
            }

            var mineSp = UiKit.LoadArtSprite("Sprites/prop_naval_mine");
            for (int i = 0; i < 8; i++)
            {
                var mImg = UiKit.CreateImage("OrbitMine_" + i, _mineLayer, mineSp, Color.white);
                mImg.raycastTarget = false;
                mImg.preserveAspect = true;
                mImg.rectTransform.sizeDelta = new Vector2(56f, 56f);
                mImg.gameObject.SetActive(false);
                _orbitMineImgs.Add(mImg);
            }

            // 探照灯聚光锁火准星（点海即亮！）
            _focusReticleRt = UiKit.CreateRect("FocusReticle", _worldFxLayer);
            _focusReticleRt.sizeDelta = new Vector2(118f, 118f);
            _focusReticleImg = UiKit.CreateImage("Ring", _focusReticleRt, UiKit.LoadArtSprite("Vfx/aim_reticle"), new Color(1f, 0.88f, 0.34f, 0.94f));
            _focusReticleImg.raycastTarget = false;
            UiKit.Stretch(_focusReticleImg.rectTransform);
            var fPill = UiKit.CreateSkinPanel("FocusPill", _focusReticleRt, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            fPill.raycastTarget = false;
            fPill.rectTransform.sizeDelta = new Vector2(138f, 34f);
            fPill.rectTransform.anchoredPosition = new Vector2(0f, -72f);
            _focusReticleLabel = UiKit.CreateText("Txt", fPill.transform, "集火 +30%", 22, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_focusReticleLabel.rectTransform, 4f, 0f, 4f, 0f);
            _focusReticleRt.gameObject.SetActive(false);

            // 主角破浪战舰
            _boatPivot = UiKit.CreateRect("BoatPivot", _worldRoot);
            _boatPivot.sizeDelta = new Vector2(156f, 200f);

            var beamImg = UiKit.CreateImage("SearchlightBeam", _boatPivot, beamSp, new Color(1f, 0.94f, 0.72f, 0.78f));
            beamImg.raycastTarget = false;
            _searchlightCone = beamImg.rectTransform;
            _searchlightConeImg = beamImg;
            _searchlightCone.pivot = new Vector2(0.5f, 0.08f);
            _searchlightCone.anchoredPosition = new Vector2(0f, 52f);
            _searchlightCone.sizeDelta = new Vector2(420f, 520f);

            _sonarRingImg = UiKit.CreateImage("SonarRing", _boatPivot, sonarSp, new Color(0.36f, 0.98f, 1f, 0f));
            _sonarRingImg.raycastTarget = false;
            _sonarRingImg.rectTransform.sizeDelta = new Vector2(160f, 160f);

            _boatVisual = UiKit.CreateRect("BoatVisual", _boatPivot);
            UiKit.Stretch(_boatVisual);
            _boatSpriteImg = UiKit.CreateImage("BoatSprite", _boatVisual, UiKit.LoadArtSprite("Sprites/boat_trawler"), Color.white);
            _boatSpriteImg.raycastTarget = false;
            _boatSpriteImg.preserveAspect = true;
            UiKit.Stretch(_boatSpriteImg.rectTransform, 6f, 10f, 6f, 10f);

            // 电弧、爆破与反重叠飘字池
            var arcSp = UiKit.LoadArtSprite("Vfx/fx_chain_lightning");
            for (int i = 0; i < 16; i++)
            {
                var aImg = UiKit.CreateImage("ChainArc_" + i, _worldFxLayer, arcSp, new Color(0.66f, 0.96f, 1f, 0f));
                aImg.raycastTarget = false;
                aImg.rectTransform.pivot = new Vector2(0f, 0.5f);
                aImg.gameObject.SetActive(false);
                _chainArcPool.Add(new ChainArcFx { Rt = aImg.rectTransform, Img = aImg, Life = 0.24f });
            }
            for (int i = 0; i < 20; i++)
            {
                var bImg = UiKit.CreateImage("Burst_" + i, _worldFxLayer, splashSp, Color.white);
                bImg.raycastTarget = false;
                bImg.gameObject.SetActive(false);
                _burstPool.Add(new WorldBurstFx { Rt = bImg.rectTransform, Img = bImg });
            }
            for (int i = 0; i < 16; i++)
            {
                var flTxt = UiKit.CreateText("FloatDmg_" + i, _worldFxLayer, "", 28, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                flTxt.rectTransform.sizeDelta = new Vector2(260f, 50f);
                flTxt.gameObject.SetActive(false);
                _floatLabelPool.Add(new WorldFloatLabel { Rt = flTxt.rectTransform, Txt = flTxt });
            }

            // 风暴光影、斜雨、闪电（限制在 _seaViewport 上半屏，不污染下方甲板清晰度！）
            _dynamicLightingMat = CreateRuntimeShaderMaterial("Materials/Mat_DynamicSeaLighting", "BlueDiver/DynamicSeaLighting");
            if (_dynamicLightingMat != null)
            {
                _dynamicLightingOverlay = UiKit.CreateImage("DynamicSeaLighting", _seaViewport, null, Color.white);
                _dynamicLightingOverlay.raycastTarget = false;
                _dynamicLightingOverlay.material = _dynamicLightingMat;
                UiKit.Stretch(_dynamicLightingOverlay.rectTransform);
                _dynamicLightingMat.SetFloat(PropDarknessAlpha, 0.04f);
            }

            var rainTex = Resources.Load<Texture2D>("Art/Vfx/fx_storm_rain");
            if (rainTex != null)
            {
                var rainRt = UiKit.CreateRect("StormRainOverlay", _seaViewport);
                UiKit.Stretch(rainRt);
                _stormRainImg = rainRt.gameObject.AddComponent<RawImage>();
                _stormRainImg.texture = rainTex;
                _stormRainImg.color = new Color(0.84f, 0.96f, 1f, 0f);
                _stormRainImg.raycastTarget = false;
            }

            var boltSp = UiKit.LoadArtSprite("Vfx/fx_lightning_arc");
            if (boltSp != null)
            {
                _lightningBoltImg = UiKit.CreateImage("StormLightningBolt", _seaViewport, boltSp, new Color(0.84f, 0.96f, 1f, 0f));
                _lightningBoltImg.raycastTarget = false;
                _lightningBoltImg.preserveAspect = true;
                _lightningBoltRt = _lightningBoltImg.rectTransform;
                _lightningBoltRt.sizeDelta = new Vector2(210f, 520f);
                _lightningBoltImg.gameObject.SetActive(false);
            }

            _dreadVignette = UiKit.CreateImage("LowHpVignette", _seaViewport, vignetteSp, new Color(0.88f, 0.10f, 0.10f, 0f));
            _dreadVignette.raycastTarget = false;
            UiKit.Stretch(_dreadVignette.rectTransform);

            // 2. 顶栏双暗铜铭板 HUD + 中部舰舷护栏 + 下半屏一体化深木甲板台
            BuildTopSplitHud();
            BuildShipGunwaleRail();
            BuildDockedDeckConsole();
            BuildSinkingRescueModal();

            ApplyTopSafeLayout();
            PortraitViewport.SafeAreaChanged += ApplyTopSafeLayout;
        }

        void BuildTopSplitHud()
        {
            _safeTopHud = UiKit.CreateRect("SafeTopHud", transform);

            // 左侧暗海铜铭板：当前海区名 + 航程 + 倍率 + 航程进度条
            var leftPlate = UiKit.CreateSkinPanel("SectorPlate", _safeTopHud, "UI/ui_hud_dark_plate", Color.white, true);
            leftPlate.raycastTarget = false;
            leftPlate.rectTransform.SetAnchors(0.022f, 0.04f, 0.568f, 0.96f);

            _sectorTitleText = UiKit.CreateText("SectorTxt", leftPlate.transform, "澄澈浅礁 · 0m", 25,
                UiKit.BrightIvory, TextAnchor.MiddleLeft, true, true);
            _sectorTitleText.rectTransform.SetAnchors(0.045f, 0.42f, 0.72f, 0.92f);

            var multPill = UiKit.CreateSkinPanel("MultPill", leftPlate.transform, "UI/Studio/Pills/pill_crimson", Color.white, true);
            multPill.raycastTarget = false;
            multPill.rectTransform.SetAnchors(0.73f, 0.44f, 0.965f, 0.90f);
            _sectorMultText = UiKit.CreateText("Val", multPill.transform, "×1.0", 23,
                UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_sectorMultText.rectTransform, 4f, 0f, 4f, 0f);

            var barTrack = UiKit.CreateSkinPanel("BarTrack", leftPlate.transform, "UI/ui_hp_frame_dark", Color.white, true);
            barTrack.pixelsPerUnitMultiplier = 3.2f;
            barTrack.raycastTarget = false;
            barTrack.rectTransform.SetAnchors(0.045f, 0.12f, 0.96f, 0.36f);
            _sectorBarFill = UiKit.CreateSkinPanel("Fill", barTrack.transform, "UI/ui_bar_fill_cyan", Color.white, true);
            _sectorBarFill.raycastTarget = false;
            _sectorBarFill.rectTransform.SetAnchors(0.02f, 0.14f, 0.18f, 0.86f);

            // 右侧暗海铜铭板：实时可带走金币 + 随时一键【返航】按钮（彻底告别丑陋弹窗！）
            var rightPlate = UiKit.CreateSkinPanel("HaulPlate", _safeTopHud, "UI/ui_hud_dark_plate", Color.white, true);
            rightPlate.rectTransform.SetAnchors(0.582f, 0.04f, 0.978f, 0.96f);

            var coinIc = UiKit.CreateImage("CoinIc", rightPlate.transform, UiKit.LoadArtSprite("UI/Icons/icon_coin"));
            coinIc.raycastTarget = false;
            coinIc.preserveAspect = true;
            coinIc.rectTransform.SetAnchors(0.03f, 0.22f, 0.16f, 0.78f);

            _haulGoldText = UiKit.CreateText("GoldTxt", rightPlate.transform, "¥0", 27,
                UiKit.BrightGold, TextAnchor.MiddleLeft, true, true);
            _haulGoldText.rectTransform.SetAnchors(0.17f, 0.14f, 0.61f, 0.86f);

            _extractTopBtn = UiKit.CreateSkinButton("ExtractBtn", rightPlate.transform, "UI/ui_btn_jade", "返航",
                UiKit.BrightIvory, 24, OnClickExtractNow);
            _extractTopBtn.GetComponent<RectTransform>().SetAnchors(0.62f, 0.12f, 0.965f, 0.88f);

            // 动态战况横幅（悬于顶栏正下方，平时隐身绝不遮海！）
            _bannerPillBg = UiKit.CreateSkinPanel("EventBanner", transform, "UI/Studio/Pills/pill_obsidian", new Color(1f, 1f, 1f, 0.92f), true);
            _bannerPillBg.raycastTarget = false;
            _bannerText = UiKit.CreateText("Txt", _bannerPillBg.transform, "", 24, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_bannerText.rectTransform, 14f, 2f, 14f, 2f);
            _bannerPillBg.gameObject.SetActive(false);
        }

        void BuildShipGunwaleRail()
        {
            // 中部厚重暗橡木+铆钉铜护栏，将上方狂涛大海与下方战舰甲板浑然缝合成一艘真正的战舰！
            var railImg = UiKit.CreateSkinPanel("ShipGunwaleRail", transform, "UI/ui_wood_sign", new Color(0.56f, 0.50f, 0.46f, 1f), true);
            _shipRailRt = railImg.rectTransform;
            _shipRailRt.SetAnchors(0f, 0.415f, 1f, 0.462f);

            // 左侧：实木铆钉船体耐久血条
            var hpTrack = UiKit.CreateSkinPanel("RailHpTrack", _shipRailRt, "UI/ui_hp_frame_dark", Color.white, true);
            hpTrack.pixelsPerUnitMultiplier = 2.8f;
            hpTrack.raycastTarget = false;
            hpTrack.rectTransform.SetAnchors(0.022f, 0.14f, 0.275f, 0.86f);

            _railHpFill = UiKit.CreateSkinPanel("Fill", hpTrack.transform, "UI/ui_hp_fill_hero", Color.white, true);
            _railHpFill.pixelsPerUnitMultiplier = 2.6f;
            _railHpFill.raycastTarget = false;
            _railHpFill.rectTransform.SetAnchors(0.04f, 0.14f, 0.96f, 0.86f);

            _railHpText = UiKit.CreateText("HpTxt", hpTrack.transform, "耐久 5/5", 23,
                UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_railHpText.rectTransform, 6f, 0f, 6f, 0f);

            // 中央：暗铜凹槽战力与化学反应标签
            var powPlate = UiKit.CreateSkinPanel("RailPowPlate", _shipRailRt, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            powPlate.raycastTarget = false;
            powPlate.rectTransform.SetAnchors(0.288f, 0.14f, 0.728f, 0.86f);

            _railPowerText = UiKit.CreateText("PowTxt", powPlate.transform, "战力 180 · 超频×1", 23,
                UiKit.BrightJade, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_railPowerText.rectTransform, 10f, 0f, 10f, 0f);

            // 右侧：紧贴舰舷的【重击声呐】主动大招按钮（零杂乱浮空大圆！）
            _sonarBtn = UiKit.CreateSkinButton("RailSonarBtn", _shipRailRt, "UI/ui_btn_ocean", "",
                UiKit.BrightIvory, 23, OnClickSonarPulse);
            var srt = _sonarBtn.GetComponent<RectTransform>();
            srt.SetAnchors(0.742f, 0.10f, 0.978f, 0.90f);

            var sonarIc = UiKit.CreateImage("Ic", srt, UiKit.LoadArtSprite("UI/skill_sonar"), Color.white);
            sonarIc.raycastTarget = false;
            sonarIc.preserveAspect = true;
            sonarIc.rectTransform.SetAnchors(0.05f, 0.14f, 0.28f, 0.86f);

            _sonarBtnText = UiKit.CreateText("Lbl", srt, "重击声呐", 23, UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            _sonarBtnText.rectTransform.SetAnchors(0.27f, 0.08f, 0.96f, 0.92f);

            _sonarCdFill = UiKit.CreateImage("CdMask", srt, UiKit.RoundedSprite, new Color(0.02f, 0.06f, 0.10f, 0.65f));
            _sonarCdFill.raycastTarget = false;
            _sonarCdFill.type = Image.Type.Filled;
            _sonarCdFill.fillMethod = Image.FillMethod.Horizontal;
            _sonarCdFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _sonarCdFill.fillAmount = 0f;
            UiKit.Stretch(_sonarCdFill.rectTransform, 4f, 4f, 4f, 4f);
        }

        void ApplyTopSafeLayout()
        {
            if (_safeTopHud == null) return;
            float topFrac = Mathf.Clamp(PortraitViewport.TopSafeDesignPx / PortraitViewport.DesignH, 0.024f, 0.112f);
            float botFrac = Mathf.Clamp(PortraitViewport.BottomSafeDesignPx / PortraitViewport.DesignH, 0.004f, 0.030f);

            float hudH = 0.068f;
            float hudBottom = 1f - topFrac - hudH;
            _safeTopHud.SetAnchors(0f, hudBottom, 1f, 1f - topFrac);
            if (_bannerPillBg != null)
                _bannerPillBg.rectTransform.SetAnchors(0.10f, hudBottom - 0.044f, 0.90f, hudBottom - 0.006f);

            float deckTop = 0.418f + botFrac;
            float railBot = deckTop - 0.004f;
            float railTop = railBot + 0.046f;
            if (_deckConsoleRt != null) _deckConsoleRt.SetAnchors(0f, botFrac, 1f, deckTop);
            if (_shipRailRt != null) _shipRailRt.SetAnchors(0f, railBot, 1f, railTop);
            if (_seaViewport != null) _seaViewport.SetAnchors(0f, railTop - 0.008f, 1f, 1f);
        }

        void OnDestroy()
        {
            PortraitViewport.SafeAreaChanged -= ApplyTopSafeLayout;
            if (_livingOceanMat != null) Destroy(_livingOceanMat);
            if (_dynamicLightingMat != null) Destroy(_dynamicLightingMat);
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public void BeginVoyage(PlayerProgress progress)
        {
            _sim = new VoyageSim(progress);
            _smoothedDanger = _sim.SeaDangerLevel;
            _lightningFlashTimer = 0f;
            _stormWaveSpawnAcc = 0f;
            _selectedDeckItemId = -1;
            _isDraggingItem = false;
            _lastTrayVisualSignature = -1;
            _lastHoldVisualSignature = -1;
            if (_dragGhostRt != null) _dragGhostRt.gameObject.SetActive(false);
            for (int i = 0; i < _stormWavePool.Count; i++) _stormWavePool[i].Img.gameObject.SetActive(false);
            if (_lightningBoltImg != null) _lightningBoltImg.gameObject.SetActive(false);

            ClearWorldEntities();
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
            UpdateWorldVisuals(0.016f);
            RefreshTopAndRailHud();
        }

        public void TriggerShowcaseLightning(float flashRatio = 0.45f)
        {
            _lightningPeakDuration = 0.36f;
            _lightningFlashTimer = _lightningPeakDuration * Mathf.Clamp01(flashRatio);
            if (_lightningBoltImg != null)
            {
                _lightningBoltRt.anchorMin = new Vector2(0.78f, 0.70f);
                _lightningBoltRt.anchorMax = new Vector2(0.78f, 0.70f);
                _lightningBoltRt.anchoredPosition = Vector2.zero;
                _lightningBoltImg.color = new Color(0.84f, 0.96f, 1f, Mathf.Clamp01(flashRatio * 1.45f));
                _lightningBoltImg.gameObject.SetActive(true);
            }
        }

        void ClearWorldEntities()
        {
            for (int i = _sceneryLayer.childCount - 1; i >= 0; i--) Destroy(_sceneryLayer.GetChild(i).gameObject);
            for (int i = _monsterLayer.childCount - 1; i >= 0; i--) Destroy(_monsterLayer.GetChild(i).gameObject);
            for (int i = _projectileLayer.childCount - 1; i >= 0; i--) Destroy(_projectileLayer.GetChild(i).gameObject);
            _sceneryVisuals.Clear();
            _monsterVisuals.Clear();
            _projVisuals.Clear();
            _orbVisuals.Clear();

            for (int i = 0; i < _orbitMineImgs.Count; i++) _orbitMineImgs[i].gameObject.SetActive(false);
            for (int i = 0; i < _chainArcPool.Count; i++) _chainArcPool[i].Img.gameObject.SetActive(false);
            for (int i = 0; i < _burstPool.Count; i++) _burstPool[i].Img.gameObject.SetActive(false);
            for (int i = 0; i < _floatLabelPool.Count; i++) _floatLabelPool[i].Txt.gameObject.SetActive(false);
            for (int i = 0; i < _wakePool.Count; i++) _wakePool[i].Img.gameObject.SetActive(false);
        }

        void Update()
        {
            if (_sim == null || !gameObject.activeInHierarchy) return;
            if (VfxOverlay.Instance != null && VfxOverlay.Instance.IsInHitStop) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            if (_sim.Phase == VoyagePhase.Sailing && Input.GetKeyDown(KeyCode.Q))
                OnClickSonarPulse();
            if (_sim.Phase == VoyagePhase.DeckPrep && Input.GetKeyDown(KeyCode.Space))
                OnClickPrimaryDeckAction();

            _sim.Step(dt, out bool hitTaken, out _);
            ProcessSimCombatEvents();

            if (hitTaken)
            {
                TriggerShake(0.28f, 14f);
                _hpFlashTimer = 0.28f;
                AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.90f);
                PlatformService.VibrateMedium();
                SpawnWorldFloatLabel("船体 -1", new Vector2(_sim.BoatX, _sim.BoatY + 115f), new Color(1f, 0.34f, 0.28f), 30);
            }

            if (_sim.Phase != _lastSyncedPhase)
            {
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
                if (_sim.Phase == VoyagePhase.Extracted) { _app.OnVoyageExtracted(_sim); return; }
                if (_sim.Phase == VoyagePhase.LostAtSea) { _app.OnVoyageLostAtSea(_sim); return; }
            }

            // 若战斗中空投了新补给进托盘或自动放进王冠，实时无闪烁刷新底部甲板与补给槽！
            SyncLiveDeckIfChanged();
            UpdateDeckTileRecoilPulses();
            UpdateWorldVisuals(dt);
            RefreshTopAndRailHud();
        }

        void ProcessSimCombatEvents()
        {
            var killedPositions = new List<Vector2>();
            for (int i = 0; i < _sim.FrameEvents.Count; i++)
                if (_sim.FrameEvents[i].Kind == SimEventKind.MonsterKilled)
                    killedPositions.Add(new Vector2(_sim.FrameEvents[i].X, _sim.FrameEvents[i].Y));

            for (int i = 0; i < _sim.FrameEvents.Count; i++)
            {
                var ev = _sim.FrameEvents[i];
                switch (ev.Kind)
                {
                    case SimEventKind.HarpoonFired:
                        AudioManager.Instance?.PlaySfx("sfx_click", 0.34f, 1.32f);
                        SpawnWorldBurst("Vfx/fx_muzzle_flash", new Vector2(ev.X, ev.Y), ev.Value >= 3 ? 92f : 68f,
                            ev.Value >= 4 ? new Color(1f, 0.40f, 0.32f, 0.96f) : new Color(1f, 0.88f, 0.42f, 0.95f), 0.14f, 0.65f, 1.25f, 0f);
                        break;
                    case SimEventKind.MonsterHit:
                        AudioManager.Instance?.PlaySfx("sfx_fish_hit", ev.IsCrit ? 0.58f : 0.34f, ev.IsCrit ? 1.18f : 0.98f);
                        SpawnWorldBurst("Vfx/fx_hit_impact", new Vector2(ev.X, ev.Y), ev.IsCrit ? 102f : 72f,
                            ev.IsCrit ? new Color(1f, 0.90f, 0.38f, 0.98f) : new Color(0.55f, 0.96f, 1f, 0.92f), 0.20f, 0.55f, 1.26f, 110f);
                        bool killedHere = false;
                        for (int k = 0; k < killedPositions.Count; k++)
                            if ((killedPositions[k] - new Vector2(ev.X, ev.Y)).sqrMagnitude < 5200f) { killedHere = true; break; }
                        if (!killedHere)
                        {
                            float sideX = ev.X >= _sim.BoatX ? 74f : -74f;
                            SpawnWorldFloatLabel(ev.IsCrit ? $"-{ev.Value}!" : $"-{ev.Value}", new Vector2(ev.X + sideX, ev.Y - 8f),
                                ev.IsCrit ? UiKit.BrightGold : Color.white, ev.IsCrit ? 28 : 24);
                        }
                        break;
                    case SimEventKind.MonsterKilled:
                        AudioManager.Instance?.PlaySfx(ev.IsCrit ? "sfx_crit_burst" : "sfx_fish_catch", ev.IsCrit ? 0.92f : 0.64f);
                        if (ev.IsCrit) { VfxOverlay.Instance?.TriggerHitStop(0.050f); TriggerShake(0.28f, 14f); }
                        else TriggerShake(0.06f, 4f);
                        SpawnWorldBurst("Vfx/fx_hit_impact", new Vector2(ev.X, ev.Y), ev.IsCrit ? 230f : 126f,
                            ev.IsCrit ? new Color(1f, 0.86f, 0.30f, 1f) : new Color(0.42f, 0.98f, 1f, 0.96f), 0.34f, 0.45f, 1.42f, 90f);
                        SpawnWorldFloatLabel(ev.IsCrit ? $"大爆 +¥{ev.Value:N0}!" : $"+¥{ev.Value}", new Vector2(ev.X, ev.Y + 42f),
                            UiKit.BrightGold, ev.IsCrit ? 32 : 25);
                        break;
                    case SimEventKind.ChainLightningArc:
                        AudioManager.Instance?.PlaySfx("sfx_crit_burst", 0.34f, 1.52f);
                        SpawnChainLightningArc(new Vector2(ev.X, ev.Y), new Vector2(ev.AuxX, ev.AuxY), ev.IsCrit);
                        break;
                    case SimEventKind.SuperconductBlast:
                        AudioManager.Instance?.PlaySfx("sfx_crit_burst", 0.68f, 1.32f);
                        TriggerShake(0.12f, 7f);
                        SpawnWorldBurst("Vfx/fx_electric_ring", new Vector2(ev.X, ev.Y), 210f,
                            new Color(0.45f, 0.96f, 1f, 0.98f), 0.32f, 0.40f, 1.45f, 130f);
                        SpawnWorldFloatLabel($"超导爆 -{ev.Value}!", new Vector2(ev.X, ev.Y + 52f), new Color(0.55f, 0.98f, 1f), 26);
                        break;
                    case SimEventKind.FrostNovaBlast:
                        AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.56f, 1.35f);
                        SpawnWorldBurst("Vfx/fx_sonar_wave", new Vector2(ev.X, ev.Y), ev.Value * 1.15f,
                            new Color(0.52f, 0.94f, 1f, 0.86f), 0.44f, 0.35f, 1.16f, 45f);
                        break;
                    case SimEventKind.MineExploded:
                        AudioManager.Instance?.PlaySfx("sfx_crit_burst", 0.66f, 0.88f);
                        TriggerShake(0.14f, 8f);
                        SpawnWorldBurst("Vfx/fx_mine_explosion", new Vector2(ev.X, ev.Y), 196f, Color.white, 0.32f, 0.42f, 1.40f, 75f);
                        break;
                    case SimEventKind.SonarBlast:
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.95f);
                        TriggerShake(0.22f, 12f);
                        SpawnWorldBurst("Vfx/fx_sonar_wave", new Vector2(ev.X, ev.Y), 420f, new Color(0.36f, 0.98f, 1f, 0.94f), 0.44f, 0.35f, 1.35f, 65f);
                        break;
                    case SimEventKind.BossTelegraph:
                    case SimEventKind.BossBreached:
                        AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.98f);
                        TriggerShake(0.38f, 18f);
                        break;
                    case SimEventKind.LightningStrike:
                        TriggerStormLightningVisual(ev.X, ev.Value >= 2);
                        break;
                    case SimEventKind.SectorReached:
                    case SimEventKind.SupplyDropped:
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", ev.Kind == SimEventKind.SectorReached ? 0.92f : 0.68f);
                        if (ev.Kind == SimEventKind.SectorReached) PlatformService.VibrateMedium();
                        _lastTrayVisualSignature = -1;
                        break;
                    case SimEventKind.DeckExpanded:
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.94f, 1.12f);
                        PlatformService.VibrateMedium();
                        _lastHoldVisualSignature = -1;
                        break;
                    case SimEventKind.CoinCollected:
                        AudioManager.Instance?.PlaySfx("sfx_coin_clink", 0.32f, UnityEngine.Random.Range(0.95f, 1.20f));
                        break;
                }
            }
        }

        void UpdateWorldVisuals(float dt)
        {
            float now = Time.unscaledTime;

            Vector2 shakeOff = Vector2.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                shakeOff = UnityEngine.Random.insideUnitCircle * (_shakeAmp * (_shakeTimer / 0.32f));
            }
            _worldRoot.anchoredPosition = new Vector2(0f, SeaWorldOffsetY) + shakeOff;

            // 同步两翼无尽掠过群岛与礁石（与 Shader _ScrollOffset.y 1:1 绝对咬合！）
            SyncPassingSceneryVisuals(now);

            // 主角战舰姿态与破浪尾迹
            _boatPivot.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY);
            _boatPivot.localRotation = Quaternion.Euler(0f, 0f, _sim.BoatHeadingDeg - 90f);

            if (_boatVisual != null)
            {
                float d = _smoothedDanger;
                float heave = Mathf.Sin(now * (2.6f + d * 2.8f)) * (0.016f + d * 0.036f);
                float rollDeg = Mathf.Sin(now * (2.1f + d * 2.4f) + 0.8f) * (1.2f + d * 4.8f);
                _boatVisual.localScale = new Vector3(1f + heave * 0.6f, 1f - heave * 0.4f, 1f);
                _boatVisual.localRotation = Quaternion.Euler(0f, 0f, rollDeg);
            }

            if (_boatSpriteImg != null)
            {
                _boatSpriteImg.color = _sim.InvulnTimer > 0f
                    ? new Color(1f, 0.96f, 0.74f, (Mathf.Sin(now * 28f) > 0f ? 1f : 0.45f))
                    : (_sim.IsComboFrenzy ? new Color(1f, 0.94f, 0.72f, 1f) : Color.white);
            }

            // 探照灯聚光锁火准星
            bool showFocus = _sim.Phase == VoyagePhase.Sailing && _sim.HasFocusTarget;
            _focusReticleRt.gameObject.SetActive(showFocus);
            if (showFocus)
            {
                _focusReticleRt.anchoredPosition = new Vector2(_sim.FocusWorldX, _sim.FocusWorldY);
                _focusReticleImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (now * 75f) % 360f);
                float fp = 0.92f + 0.10f * Mathf.Sin(now * 9f);
                _focusReticleImg.rectTransform.localScale = Vector3.one * fp;
            }

            // 尾浪泡沫随海水向南拉长！
            float scrollVel = _sim.Phase == VoyagePhase.Sailing ? (145f * _sim.BattleSpeedMultiplier) : 132f;
            _wakeSpawnAcc += dt * (_sim.Phase == VoyagePhase.Sailing ? 14f : 14f);
            while (_wakeSpawnAcc >= 1f)
            {
                _wakeSpawnAcc -= 1f;
                var wb = _wakePool[_wakeCursor];
                _wakeCursor = (_wakeCursor + 1) % _wakePool.Count;
                wb.WorldPos = new Vector2(_sim.BoatX + UnityEngine.Random.Range(-18f, 18f), _sim.BoatY - 64f);
                wb.Age = 0f;
                wb.Life = 0.62f;
                wb.Rt.anchoredPosition = wb.WorldPos;
                wb.Img.gameObject.SetActive(true);
            }
            for (int i = 0; i < _wakePool.Count; i++)
            {
                var wb = _wakePool[i];
                if (!wb.Img.gameObject.activeSelf) continue;
                wb.Age += dt;
                float u = wb.Age / wb.Life;
                if (u >= 1f) { wb.Img.gameObject.SetActive(false); continue; }
                wb.WorldPos.y -= scrollVel * dt;
                wb.Rt.anchoredPosition = wb.WorldPos;
                wb.Rt.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.85f, u);
                wb.Img.color = new Color(0.74f, 0.96f, 1f, (1f - u) * 0.48f);
            }

            // 爆破、电弧与飘字更新
            for (int i = 0; i < _burstPool.Count; i++)
            {
                var b = _burstPool[i];
                if (!b.Img.gameObject.activeSelf) continue;
                b.Age += dt;
                float u = b.Age / Mathf.Max(0.05f, b.Life);
                if (u >= 1f) { b.Img.gameObject.SetActive(false); continue; }
                b.Rt.localScale = Vector3.one * Mathf.Lerp(b.StartScale, b.EndScale, u);
                if (b.RotSpeed != 0f) b.Rt.Rotate(0f, 0f, b.RotSpeed * dt);
                var c = b.Img.color; c.a = 1f - u * u; b.Img.color = c;
            }
            for (int i = 0; i < _chainArcPool.Count; i++)
            {
                var a = _chainArcPool[i];
                if (!a.Img.gameObject.activeSelf) continue;
                a.Age += dt;
                float u = a.Age / Mathf.Max(0.05f, a.Life);
                if (u >= 1f) { a.Img.gameObject.SetActive(false); continue; }
                var c = a.Img.color; c.a = (1f - u) * (0.72f + 0.28f * Mathf.Sin(a.Age * 55f)); a.Img.color = c;
            }
            for (int i = 0; i < _floatLabelPool.Count; i++)
            {
                var fl = _floatLabelPool[i];
                if (!fl.Txt.gameObject.activeSelf) continue;
                fl.Age += dt;
                float u = fl.Age / Mathf.Max(0.05f, fl.Life);
                if (u >= 1f) { fl.Txt.gameObject.SetActive(false); continue; }
                fl.Rt.anchoredPosition = fl.StartWorldPos + new Vector2(0f, u * 44f);
                var c = fl.BaseColor; c.a = u < 0.68f ? 1f : (1f - (u - 0.68f) / 0.32f); fl.Txt.color = c;
            }

            SyncMonstersVisuals();
            SyncProjectilesAndOrbs();
            UpdateLivingSeaAndLighting(dt);
        }

        void SyncPassingSceneryVisuals(float now)
        {
            string[] islandPaths =
            {
                "Sprites/island_archipelago_a",
                "Sprites/island_archipelago_b",
                "Sprites/island_archipelago_c",
                "Sprites/island_archipelago_d",
                "Sprites/sea_reef_a",
                "Sprites/sea_reef_b",
            };
            var surfSp = UiKit.LoadArtSprite("Vfx/fx_reef_surf_ring");

            for (int i = 0; i < _sim.Scenery.Count; i++)
            {
                var sc = _sim.Scenery[i];
                if (!_sceneryVisuals.TryGetValue(sc.Id, out var vis))
                {
                    var rt = UiKit.CreateRect("Scenery_" + sc.Id, _sceneryLayer);
                    rt.sizeDelta = new Vector2(sc.Size, sc.Size);
                    Image surf = null;
                    if (surfSp != null)
                    {
                        surf = UiKit.CreateImage("Surf", rt, surfSp, new Color(0.78f, 0.96f, 1f, 0.42f));
                        surf.raycastTarget = false;
                        surf.rectTransform.sizeDelta = new Vector2(sc.Size * 1.48f, sc.Size * 1.36f);
                    }
                    int v = Mathf.Clamp(sc.Variant, 0, islandPaths.Length - 1);
                    var body = UiKit.CreateImage("EnvIslandBg", rt, UiKit.LoadArtSprite(islandPaths[v]), new Color(0.92f, 0.96f, 0.98f, 0.95f));
                    body.raycastTarget = false;
                    body.preserveAspect = true;
                    UiKit.Stretch(body.rectTransform);
                    vis = new SceneryVisual { Root = rt, Body = body, SurfRing = surf, LastVariant = v };
                    _sceneryVisuals[sc.Id] = vis;
                }

                int curV = Mathf.Clamp(sc.Variant, 0, islandPaths.Length - 1);
                if (vis.LastVariant != curV)
                {
                    vis.LastVariant = curV;
                    vis.Body.sprite = UiKit.LoadArtSprite(islandPaths[curV]);
                }
                vis.Root.anchoredPosition = new Vector2(sc.X, sc.Y);
                vis.Body.rectTransform.localScale = new Vector3(sc.FlipX ? -1f : 1f, 1f, 1f);
                if (vis.SurfRing != null)
                {
                    float s = 0.96f + 0.06f * Mathf.Sin(now * 2.1f + sc.Id);
                    vis.SurfRing.rectTransform.localScale = Vector3.one * s;
                }
            }
        }

        void SyncMonstersVisuals()
        {
            var miasmaSp = UiKit.LoadArtSprite("Vfx/fx_kraken_miasma");
            var telegraphSp = UiKit.LoadArtSprite("Vfx/fx_boss_telegraph");
            var sonarSp = UiKit.LoadArtSprite("Vfx/fx_sonar_wave");
            bool sailing = _sim.Phase == VoyagePhase.Sailing;

            var activeIds = new HashSet<int>();
            for (int i = 0; i < _sim.Monsters.Count; i++)
            {
                var m = _sim.Monsters[i];
                bool showAny = sailing && (m.Alive || m.TelegraphTimer > 0f);
                if (!showAny) continue;
                activeIds.Add(m.Id);

                if (!_monsterVisuals.TryGetValue(m.Id, out var vis))
                {
                    var root = UiKit.CreateRect("Mob_" + m.Id, _monsterLayer);
                    bool isBoss = m.Kind == SeaMonsterKind.KrakenBoss;
                    bool isGalleon = m.Kind == SeaMonsterKind.GhostGalleon;
                    bool isMimic = m.Kind == SeaMonsterKind.MimicLighthouse;
                    bool isWreck = m.Kind == SeaMonsterKind.TreasureWreck;
                    bool isShark = m.Kind == SeaMonsterKind.SawShark;
                    bool isElite = isBoss || isGalleon || isMimic || isWreck;

                    root.sizeDelta = isGalleon ? new Vector2(210f, 220f)
                        : (isBoss ? new Vector2(215f, 215f)
                        : (isWreck ? new Vector2(168f, 168f)
                        : (isMimic ? new Vector2(180f, 196f)
                        : (isShark ? new Vector2(132f, 132f) : new Vector2(96f, 96f)))));

                    var tele = UiKit.CreateImage("Telegraph", root, telegraphSp, Color.white);
                    tele.raycastTarget = false;
                    tele.rectTransform.sizeDelta = new Vector2(260f, 260f);
                    tele.gameObject.SetActive(false);

                    var telePill = UiKit.CreateSkinPanel("TelePill", root, "UI/Studio/Pills/pill_crimson", Color.white, true);
                    telePill.raycastTarget = false;
                    telePill.rectTransform.anchoredPosition = new Vector2(0f, 138f);
                    telePill.rectTransform.sizeDelta = new Vector2(232f, 42f);
                    var teleTxt = UiKit.CreateText("Txt", telePill.transform, "巨妖破水 2.4s", 23, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                    UiKit.Stretch(teleTxt.rectTransform, 6f, 2f, 6f, 2f);
                    telePill.gameObject.SetActive(false);

                    Image miasma = null;
                    if (isElite)
                    {
                        var auraSp = isBoss ? miasmaSp : UiKit.LoadArtSprite("Vfx/fx_wreck_glint");
                        Color auraCol = isBoss ? new Color(1f, 0.24f, 0.24f, 0.78f)
                            : (isWreck ? new Color(1f, 0.86f, 0.30f, 0.85f)
                            : new Color(0.32f, 1f, 0.78f, 0.70f));
                        miasma = UiKit.CreateImage("Miasma", root, auraSp, auraCol);
                        miasma.raycastTarget = false;
                        miasma.rectTransform.sizeDelta = isWreck ? new Vector2(210f, 210f) : new Vector2(250f, 250f);
                    }

                    var stunWave = UiKit.CreateImage("StunWave", root, sonarSp, new Color(0.36f, 0.98f, 1f, 0.85f));
                    stunWave.raycastTarget = false;
                    stunWave.rectTransform.sizeDelta = isElite ? new Vector2(200f, 200f) : new Vector2(112f, 112f);
                    stunWave.gameObject.SetActive(false);

                    string spPath = isBoss ? "Sprites/sea_kraken"
                        : (isGalleon ? "Sprites/sea_ghost_galleon"
                        : (isWreck ? "Sprites/sea_shipwreck"
                        : (isMimic ? "Sprites/sea_mimic_lighthouse"
                        : (isShark ? "Sprites/mob_abyss_shark" : "Sprites/mob_abyss_piranha"))));
                    var body = UiKit.CreateImage("SeaMobSprite", root, UiKit.LoadArtSprite(spPath), Color.white);
                    body.raycastTarget = false;
                    body.preserveAspect = true;
                    body.rectTransform.sizeDelta = isGalleon ? new Vector2(138f, 224f)
                        : (isBoss ? new Vector2(194f, 184f)
                        : (isWreck ? new Vector2(156f, 134f)
                        : (isMimic ? new Vector2(166f, 188f)
                        : (isShark ? new Vector2(84f, 150f) : new Vector2(62f, 106f)))));

                    var hpTrack = UiKit.CreateSkinPanel("HpTrack", root, "UI/ui_hp_frame_dark", Color.white, true);
                    hpTrack.pixelsPerUnitMultiplier = isElite ? 3.0f : 3.8f;
                    hpTrack.raycastTarget = false;
                    hpTrack.rectTransform.sizeDelta = isElite ? new Vector2(174f, 32f) : (isShark ? new Vector2(110f, 22f) : new Vector2(82f, 18f));
                    hpTrack.rectTransform.anchoredPosition = new Vector2(0f, isGalleon ? 112f : (isBoss ? 94f : (isWreck ? 86f : (isShark ? 88f : 66f))));
                    var hpFill = UiKit.CreateSkinPanel("Fill", hpTrack.transform, "UI/ui_hp_fill_enemy", Color.white, true);
                    hpFill.pixelsPerUnitMultiplier = 2.6f;
                    hpFill.raycastTarget = false;
                    hpFill.rectTransform.SetAnchors(0.05f, 0.16f, 0.95f, 0.84f);
                    Text hpNum = null;
                    if (isElite)
                    {
                        hpNum = UiKit.CreateText("HpNum", hpTrack.transform, $"{m.Hp}/{m.MaxHp}", 22, UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
                        UiKit.Stretch(hpNum.rectTransform, 4f, 0f, 4f, 0f);
                    }

                    GameObject bossTagObj = null;
                    Text bossTagTxt = null;
                    if (isElite)
                    {
                        string pillSkin = isGalleon ? "UI/Studio/Pills/pill_jade"
                            : (isWreck ? "UI/Studio/Pills/pill_gold" : "UI/Studio/Pills/pill_crimson");
                        Color tagCol = isWreck ? UiKit.InkDark : UiKit.BrightGold;
                        var bp = UiKit.CreateSkinPanel("BossTag", root, pillSkin, Color.white, true);
                        bp.raycastTarget = false;
                        bp.rectTransform.sizeDelta = new Vector2(174f, 36f);
                        bp.rectTransform.anchoredPosition = new Vector2(0f, isGalleon ? 148f : (isWreck ? 122f : 130f));
                        string label = isGalleon ? "幽灵宝船" : (isWreck ? "秘宝残骸" : (isMimic ? "拟态灯妖" : "深渊巨妖王"));
                        bossTagTxt = UiKit.CreateText("Txt", bp.transform, label, 23, tagCol, TextAnchor.MiddleCenter, true, !isWreck);
                        UiKit.Stretch(bossTagTxt.rectTransform, 6f, 0f, 6f, 0f);
                        bossTagObj = bp.gameObject;
                    }

                    vis = new MonsterVisual
                    {
                        Root = root, TelegraphVortex = tele, TelegraphBadge = telePill.gameObject, TelegraphText = teleTxt,
                        MiasmaSwirl = miasma, StunWave = stunWave, Body = body, HpBarRoot = hpTrack.gameObject,
                        HpFill = hpFill, HpText = hpNum, BossTagObj = bossTagObj, BossTagText = bossTagTxt,
                    };
                    _monsterVisuals[m.Id] = vis;
                }

                vis.Root.gameObject.SetActive(true);
                vis.Root.anchoredPosition = new Vector2(m.X, m.Y);

                bool teleActive = m.TelegraphTimer > 0f;
                vis.TelegraphVortex.gameObject.SetActive(teleActive);
                vis.TelegraphBadge.SetActive(teleActive);
                if (teleActive)
                {
                    vis.TelegraphVortex.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(Time.unscaledTime * 120f) % 360f);
                    vis.TelegraphText.text = $"巨妖破水 {m.TelegraphTimer:0.0}s";
                }

                vis.Body.gameObject.SetActive(m.Alive);
                if (vis.MiasmaSwirl != null) vis.MiasmaSwirl.gameObject.SetActive(m.Alive);

                // 确保文字徽章严格在海面视口安全区内（横幅展开时自动收紧上限，全面屏胶囊下也绝对零重叠！）
                float topBadgeMaxY = (_bannerPillBg != null && _bannerPillBg.gameObject.activeSelf) ? 215f : 285f;
                bool badgeInView = Mathf.Abs(m.X) < 355f && m.Y > -120f && m.Y < topBadgeMaxY;
                if (vis.BossTagObj != null) vis.BossTagObj.SetActive(m.Alive && badgeInView);

                if (m.Alive)
                {
                    if (m.Kind == SeaMonsterKind.KrakenBoss || m.Kind == SeaMonsterKind.MimicLighthouse || m.Kind == SeaMonsterKind.TreasureWreck)
                    {
                        float pulse = 0.94f + 0.07f * Mathf.Sin(Time.unscaledTime * 4.6f + m.Id);
                        vis.Body.rectTransform.localScale = Vector3.one * pulse;
                        vis.Body.rectTransform.localRotation = Quaternion.identity;
                    }
                    else if (m.Kind == SeaMonsterKind.GhostGalleon)
                    {
                        vis.Body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, m.AngleDeg - 90f);
                        vis.Body.rectTransform.localScale = Vector3.one;
                    }
                    else
                    {
                        float wag = Mathf.Sin(Time.unscaledTime * 10f + m.Id * 1.7f) * 7f;
                        vis.Body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, m.AngleDeg - 90f + wag);
                        vis.Body.rectTransform.localScale = m.HitFlashTimer > 0f ? Vector3.one * 1.14f : Vector3.one;
                    }

                    vis.Body.color = m.HitFlashTimer > 0f
                        ? new Color(1f, 0.96f, 0.65f, 1f)
                        : (m.SlowTimer > 0f ? new Color(0.56f, 0.90f, 1f, 1f) : Color.white);

                    bool showHp = badgeInView && (m.Kind != SeaMonsterKind.Piranha || m.Hp < m.MaxHp);
                    vis.HpBarRoot.SetActive(showHp);
                    if (showHp)
                    {
                        float r = Mathf.Clamp01(m.Hp / (float)Mathf.Max(1, m.MaxHp));
                        vis.HpFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.05f, 0.95f, Mathf.Max(0.06f, r)), 0.84f);
                        if (vis.HpText != null) vis.HpText.text = $"{m.Hp}/{m.MaxHp}";
                    }
                    vis.StunWave.gameObject.SetActive(m.StunTimer > 0f);
                }
                else
                {
                    vis.HpBarRoot.SetActive(false);
                    vis.StunWave.gameObject.SetActive(false);
                }
            }

            var rm = new List<int>();
            foreach (var kv in _monsterVisuals)
                if (!activeIds.Contains(kv.Key)) { if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject); rm.Add(kv.Key); }
            for (int i = 0; i < rm.Count; i++) _monsterVisuals.Remove(rm[i]);
        }

        void SyncProjectilesAndOrbs()
        {
            var harpoonSp = UiKit.LoadArtSprite("Sprites/proj_harpoon");
            var coinSp = UiKit.LoadArtSprite("UI/Icons/icon_coin");
            var glintSp = UiKit.LoadArtSprite("Vfx/fx_coin_glint");
            bool sailing = _sim.Phase == VoyagePhase.Sailing;

            var activeProj = new HashSet<int>();
            if (sailing)
            {
                for (int i = 0; i < _sim.Projectiles.Count; i++)
                {
                    var p = _sim.Projectiles[i];
                    if (!p.Alive) continue;
                    activeProj.Add(p.Id);
                    if (!_projVisuals.TryGetValue(p.Id, out var rt))
                    {
                        Color col = p.IsFrost
                            ? new Color(0.56f, 0.96f, 1f, 1f)
                            : (p.Tier >= 4 ? new Color(1f, 0.36f, 0.28f, 1f)
                            : (p.Tier == 3 ? new Color(1f, 0.82f, 0.26f, 1f)
                            : (p.Tier == 2 ? new Color(1f, 0.94f, 0.56f, 1f) : Color.white)));
                        var img = UiKit.CreateImage("Proj_" + p.Id, _projectileLayer, harpoonSp, col);
                        img.raycastTarget = false;
                        img.preserveAspect = true;
                        rt = img.rectTransform;
                        float scale = p.Tier >= 4 ? 1.38f : (p.Tier == 3 ? 1.22f : (p.Tier == 2 ? 1.08f : 0.96f));
                        rt.sizeDelta = new Vector2(22f * scale, 70f * scale);
                        _projVisuals[p.Id] = rt;
                    }
                    rt.anchoredPosition = new Vector2(p.X, p.Y);
                    rt.localRotation = Quaternion.Euler(0f, 0f, p.AngleDeg - 90f);
                }
            }
            var rmP = new List<int>();
            foreach (var kv in _projVisuals)
                if (!activeProj.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value.gameObject); rmP.Add(kv.Key); }
            for (int i = 0; i < rmP.Count; i++) _projVisuals.Remove(rmP[i]);

            var activeOrb = new HashSet<int>();
            if (sailing)
            {
                for (int i = 0; i < _sim.GoldOrbs.Count; i++)
                {
                    var o = _sim.GoldOrbs[i];
                    if (!o.Alive) continue;
                    activeOrb.Add(o.Id);
                    if (!_orbVisuals.TryGetValue(o.Id, out var rt))
                    {
                        rt = UiKit.CreateRect("Orb_" + o.Id, _projectileLayer);
                        rt.sizeDelta = new Vector2(40f, 40f);
                        var g = UiKit.CreateImage("G", rt, glintSp, new Color(1f, 0.88f, 0.36f, 0.86f));
                        g.raycastTarget = false; UiKit.Stretch(g.rectTransform);
                        var c = UiKit.CreateImage("C", rt, coinSp, Color.white);
                        c.raycastTarget = false; UiKit.Stretch(c.rectTransform, 6f, 6f, 6f, 6f);
                        _orbVisuals[o.Id] = rt;
                    }
                    rt.anchoredPosition = new Vector2(o.X, o.Y);
                }
            }
            var rmO = new List<int>();
            foreach (var kv in _orbVisuals)
                if (!activeOrb.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value.gameObject); rmO.Add(kv.Key); }
            for (int i = 0; i < rmO.Count; i++) _orbVisuals.Remove(rmO[i]);

            // 舰首宽弧护航水雷阵
            for (int i = 0; i < _orbitMineImgs.Count; i++)
            {
                bool on = sailing && i < _sim.OrbitMines.Count;
                _orbitMineImgs[i].gameObject.SetActive(on);
                if (!on) continue;
                var mine = _sim.OrbitMines[i];
                _orbitMineImgs[i].rectTransform.anchoredPosition = new Vector2(mine.X, mine.Y);
                _orbitMineImgs[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 125f + i * 75f) % 360f);
                _orbitMineImgs[i].color = mine.Ready
                    ? (mine.PowerTier >= 3 ? new Color(1f, 0.72f, 0.48f, 1f) : Color.white)
                    : new Color(0.55f, 0.65f, 0.72f, 0.34f);
            }
        }

        void UpdateLivingSeaAndLighting(float dt)
        {
            float now = Time.unscaledTime;
            _smoothedDanger = Mathf.MoveTowards(_smoothedDanger, _sim.SeaDangerLevel, dt * 1.4f);
            float danger = _smoothedDanger;

            float flashVal = 0f;
            if (_lightningFlashTimer > 0f)
            {
                _lightningFlashTimer = Mathf.Max(0f, _lightningFlashTimer - dt);
                float u = _lightningFlashTimer / Mathf.Max(0.05f, _lightningPeakDuration);
                flashVal = Mathf.Clamp01(u * (0.72f + 0.38f * Mathf.Abs(Mathf.Sin(u * 14f))));
                if (_lightningBoltImg != null && _lightningBoltImg.gameObject.activeSelf)
                {
                    var bc = _lightningBoltImg.color; bc.a = Mathf.Clamp01(u * 1.15f); _lightningBoltImg.color = bc;
                    if (_lightningFlashTimer <= 0.001f) _lightningBoltImg.gameObject.SetActive(false);
                }
            }

            if (_livingOceanMat != null)
            {
                _livingOceanMat.SetVector(PropScrollOffset, new Vector4(0f, _sim.OceanScrollY, danger, 0f));
                _livingOceanMat.SetFloat(PropStormIntensity, danger);
                _livingOceanMat.SetFloat(PropLightningFlash, flashVal);
            }

            if (_searchlightCone != null && _searchlightConeImg != null)
            {
                float coneW = Mathf.Lerp(430f, 300f, danger);
                float coneH = Mathf.Lerp(510f, 400f, danger);
                _searchlightCone.sizeDelta = new Vector2(coneW, coneH);
                _searchlightConeImg.color = Color.Lerp(new Color(1f, 0.95f, 0.74f, 0.78f), new Color(0.96f, 0.84f, 0.56f, 0.58f), danger);
            }

            if (_dynamicLightingMat != null && _seaViewport != null)
            {
                Rect vpRect = _seaViewport.rect;
                float vpW = Mathf.Max(360f, vpRect.width);
                float vpH = Mathf.Max(420f, vpRect.height);
                Vector2 rootPos = _worldRoot.anchoredPosition;
                Vector2 boatUv = new Vector2(0.5f + (_sim.BoatX + rootPos.x) / vpW, 0.5f + (_sim.BoatY + rootPos.y) / vpH);
                float headRad = _sim.BoatHeadingDeg * Mathf.Deg2Rad;
                float darkAlpha = Mathf.Lerp(0.05f, 0.58f, danger);
                _dynamicLightingMat.SetFloat(PropDarknessAlpha, darkAlpha);
                _dynamicLightingMat.SetVector(PropBoatScreenUV, new Vector4(boatUv.x, boatUv.y, vpW / vpH, 1.0f));
                _dynamicLightingMat.SetVector(PropBoatDirAndRange, new Vector4(Mathf.Cos(headRad), Mathf.Sin(headRad), Mathf.Lerp(0.66f, 0.48f, danger), 0.78f));
                _dynamicLightingMat.SetVector(PropLighthouseUV, new Vector4(0.5f, 0.5f, 0.2f, 0f));
                _dynamicLightingMat.SetVector(PropMythicBeaconUV, new Vector4(0.5f, 0.5f, 0.2f, 0f));
                _dynamicLightingMat.SetVector(PropBossBeaconUV, new Vector4(0.5f, 0.5f, 0.2f, 0f));
                _dynamicLightingMat.SetFloat(PropLightningFlash, flashVal);
            }

            if (_stormRainImg != null)
            {
                float rainAlpha = danger < 0.35f ? 0f : Mathf.Clamp01((danger - 0.35f) / 0.60f) * 0.45f;
                _stormRainImg.color = new Color(0.84f, 0.96f, 1f, rainAlpha);
                if (rainAlpha > 0.01f)
                {
                    _rainScrollX = (_rainScrollX + dt * 0.52f) % 1f;
                    _rainScrollY = (_rainScrollY + dt * 1.56f) % 1f;
                    _stormRainImg.uvRect = new Rect(_rainScrollX, _rainScrollY, 1.35f, 1.60f);
                }
            }

            // 风暴浪峰随无尽大海向南狂涌
            if (danger >= 0.36f && _sim.Phase == VoyagePhase.Sailing)
            {
                _stormWaveSpawnAcc += dt * Mathf.Lerp(1.0f, 2.8f, danger);
                while (_stormWaveSpawnAcc >= 1f)
                {
                    _stormWaveSpawnAcc -= 1f;
                    for (int i = 0; i < _stormWavePool.Count; i++)
                    {
                        if (!_stormWavePool[i].Img.gameObject.activeSelf)
                        {
                            var sw = _stormWavePool[i];
                            sw.WorldPos = new Vector2(UnityEngine.Random.Range(-340f, 340f), UnityEngine.Random.Range(320f, 560f));
                            sw.Vel = new Vector2(-38f, -150f);
                            sw.Age = 0f; sw.Life = 2.0f; sw.PeakAlpha = Mathf.Lerp(0.22f, 0.48f, danger);
                            sw.Rt.sizeDelta = new Vector2(168f, 168f);
                            sw.Rt.anchoredPosition = sw.WorldPos;
                            sw.Img.gameObject.SetActive(true);
                            break;
                        }
                    }
                }
            }
            for (int i = 0; i < _stormWavePool.Count; i++)
            {
                var sw = _stormWavePool[i];
                if (!sw.Img.gameObject.activeSelf) continue;
                sw.Age += dt;
                float u = sw.Age / sw.Life;
                if (u >= 1f) { sw.Img.gameObject.SetActive(false); continue; }
                sw.WorldPos += sw.Vel * dt;
                sw.Rt.anchoredPosition = sw.WorldPos;
                sw.Img.color = new Color(0.84f, 0.96f, 1f, Mathf.Sin(u * Mathf.PI) * sw.PeakAlpha);
            }

            float lowHpVig = _sim.HullHp <= 1 ? (0.34f + 0.14f * Mathf.Sin(now * 8f)) : 0f;
            _dreadVignette.color = new Color(0.88f, 0.10f, 0.10f, _sim.Phase == VoyagePhase.Sailing ? lowHpVig : 0f);
        }

        void RefreshTopAndRailHud()
        {
            if (_sim == null) return;

            // 顶栏左侧：海区名 + 航程 + 倍率 + 进度条
            _sectorTitleText.text = $"{_sim.GetSectorTitle(_sim.CurrentSector)} · {Mathf.FloorToInt(_sim.VoyageDistance)}m";
            _sectorMultText.text = $"×{_sim.PayoutMultiplier:0.0}";
            _sectorBarFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.05f, 0.98f, Mathf.Clamp01(_sim.SectorProgress01)), 0.86f);

            // 顶栏右侧：实时总估值 + 随时返航
            _haulGoldText.text = $"¥{_sim.ComputeProjectedCashOutGold():N0}";
            _extractTopBtn.interactable = _sim.Phase == VoyagePhase.Sailing || _sim.Phase == VoyagePhase.DeckPrep;

            // 动态横幅（连斩狂热或关键海况提示）
            bool showBanner = _sim.IsComboFrenzy || (_sim.EventBannerTimer > 0f && !string.IsNullOrEmpty(_sim.LastEventBanner));
            _bannerPillBg.gameObject.SetActive(showBanner);
            if (showBanner)
            {
                _bannerText.text = _sim.IsComboFrenzy
                    ? $"连斩 ×{_sim.ComboCount} · 全舰射速暴走！"
                    : _sim.LastEventBanner;
            }

            // 中部舰舷栏：船体耐久 + 实时战力与流派 + 重击声呐
            float hpRatio = Mathf.Clamp01(_sim.HullHp / (float)Mathf.Max(1, _sim.MaxHullHp));
            _railHpFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.06f, 0.96f, Mathf.Max(0.06f, hpRatio)), 0.86f);
            _railHpFill.color = hpRatio > 0.55f ? Color.white : (hpRatio > 0.30f ? new Color(1f, 0.84f, 0.26f, 1f) : new Color(1f, 0.28f, 0.24f, 1f));
            _railHpText.text = $"耐久 {_sim.HullHp}/{_sim.MaxHullHp}";
            if (_hpFlashTimer > 0f) _hpFlashTimer = Mathf.Max(0f, _hpFlashTimer - Time.unscaledDeltaTime);

            var pow = _sim.DeckPower;
            string synTag = pow.SuperconductLinks > 0 ? "超导冰雷!"
                : (pow.FrostHarpoonLinks > 0 ? "冰爆叉!"
                : (pow.OverclockLinks > 0 ? $"超频×{pow.OverclockLinks}"
                : (pow.TreasureBoostLinks > 0 ? $"秘宝+{Mathf.RoundToInt(pow.TreasureValueBonusRatio * 100f)}%" : "拖同炮2合1")));
            _railPowerText.text = $"战力 {pow.TotalFirepower} · {synTag}";

            float sCd = _sim.SonarCooldown;
            bool sailing = _sim.Phase == VoyagePhase.Sailing;
            _sonarCdFill.fillAmount = (sailing && sCd > 0f) ? Mathf.Clamp01(sCd / Mathf.Max(0.1f, _sim.SonarCooldownMax)) : 0f;
            _sonarBtn.interactable = sailing && sCd <= 0f;
            _sonarBtnText.text = !sailing ? "重击声呐" : (sCd > 0f ? $"冷却 {sCd:0.0}s" : "重击声呐");

            // 底部空投补给能量条 + 动态右侧 2 钮文案实时同步
            RefreshLiveDeckButtonsAndMeter();
        }

        void TriggerShake(float dur, float amp)
        {
            if (dur > _shakeTimer) _shakeTimer = dur;
            if (amp > _shakeAmp) _shakeAmp = amp;
        }

        void SpawnChainLightningArc(Vector2 fromWorld, Vector2 toWorld, bool isCrit)
        {
            ChainArcFx slot = _chainArcPool[0];
            for (int i = 0; i < _chainArcPool.Count; i++)
                if (!_chainArcPool[i].Img.gameObject.activeSelf) { slot = _chainArcPool[i]; break; }
            Vector2 diff = toWorld - fromWorld;
            float len = Mathf.Clamp(diff.magnitude, 68f, 360f);
            float h = Mathf.Clamp(len / 2.25f, 32f, 152f);
            slot.Rt.anchoredPosition = fromWorld;
            slot.Rt.sizeDelta = new Vector2(len, h);
            slot.Rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
            slot.Age = 0f; slot.Life = 0.24f;
            slot.Img.color = isCrit ? new Color(0.88f, 0.72f, 1f, 0.98f) : new Color(0.68f, 0.98f, 1f, 0.96f);
            slot.Img.gameObject.SetActive(true);
        }

        void TriggerStormLightningVisual(float worldX, bool heavy)
        {
            _lightningPeakDuration = heavy ? 0.30f : 0.22f;
            _lightningFlashTimer = _lightningPeakDuration;
            if (_lightningBoltImg != null)
            {
                float anchorX = Mathf.Clamp(0.5f + worldX / 920f, 0.20f, 0.84f);
                _lightningBoltRt.anchorMin = new Vector2(anchorX, 0.72f);
                _lightningBoltRt.anchorMax = new Vector2(anchorX, 0.72f);
                _lightningBoltRt.anchoredPosition = Vector2.zero;
                _lightningBoltImg.color = new Color(0.86f, 0.96f, 1f, 0.90f);
                _lightningBoltImg.gameObject.SetActive(true);
            }
            if (heavy) TriggerShake(0.14f, 6f);
        }

        void SpawnWorldBurst(string artPath, Vector2 worldPos, float sizePx, Color col, float life, float s0, float s1, float rotSpd)
        {
            WorldBurstFx slot = _burstPool[0];
            for (int i = 0; i < _burstPool.Count; i++)
                if (!_burstPool[i].Img.gameObject.activeSelf) { slot = _burstPool[i]; break; }
            slot.Img.sprite = UiKit.LoadArtSprite(artPath);
            slot.Img.color = col;
            slot.Rt.anchoredPosition = worldPos;
            slot.Rt.sizeDelta = new Vector2(sizePx, sizePx);
            slot.Rt.localScale = Vector3.one * s0;
            slot.Rt.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            slot.Age = 0f; slot.Life = life; slot.StartScale = s0; slot.EndScale = s1; slot.RotSpeed = rotSpd;
            slot.Img.gameObject.SetActive(true);
        }

        static readonly Vector2[] FloatOffsets =
        {
            new Vector2(0f, 0f), new Vector2(-88f, 44f), new Vector2(88f, 44f), new Vector2(0f, 88f), new Vector2(-92f, -44f), new Vector2(92f, -44f),
        };

        void SpawnWorldFloatLabel(string text, Vector2 worldPos, Color col, int fontSize)
        {
            if (_sim != null && _sim.Phase != VoyagePhase.Sailing) return;
            // 严控飘字位于海面中部安全区（横幅开启时预留上飘 +44px 净空，双分辨率零压字！）
            float maxFloatY = (_bannerPillBg != null && _bannerPillBg.gameObject.activeSelf) ? 175f : 255f;
            if (Mathf.Abs(worldPos.x) > 330f || worldPos.y < -125f || worldPos.y > maxFloatY + 60f) return;

            Vector2 clampedBase = new Vector2(worldPos.x, Mathf.Min(worldPos.y, maxFloatY));
            Vector2 chosen = clampedBase;
            bool foundFree = false;
            for (int oi = 0; oi < FloatOffsets.Length; oi++)
            {
                Vector2 cand = clampedBase + FloatOffsets[oi];
                if (Mathf.Abs(cand.x) > 335f || cand.y < -125f || cand.y > maxFloatY) continue;

                bool clash = false;
                for (int i = 0; i < _floatLabelPool.Count; i++)
                {
                    var fl = _floatLabelPool[i];
                    if (!fl.Txt.gameObject.activeSelf) continue;
                    Vector2 p = fl.Rt.anchoredPosition;
                    if (Mathf.Abs(cand.x - p.x) < 185f && Mathf.Abs(cand.y - p.y) < 68f) { clash = true; break; }
                }
                if (!clash && _sim != null && _sim.HasFocusTarget)
                {
                    // 严防飘字压住探照灯准星下方【集火 +30%】标签！
                    if (Mathf.Abs(cand.x - _sim.FocusWorldX) < 170f && Mathf.Abs(cand.y - (_sim.FocusWorldY - 72f)) < 68f)
                        clash = true;
                }
                if (!clash && _sim != null)
                {
                    for (int i = 0; i < _sim.Monsters.Count; i++)
                    {
                        var m = _sim.Monsters[i];
                        if (!m.Alive) continue;
                        float hpY = m.Y + (m.Kind >= SeaMonsterKind.KrakenBoss ? 102f : 68f);
                        if (Mathf.Abs(cand.x - m.X) < 170f && cand.y > hpY - 92f && cand.y < hpY + 56f) { clash = true; break; }
                    }
                }
                if (!clash) { chosen = cand; foundFree = true; break; }
            }
            if (!foundFree) return;

            WorldFloatLabel slot = _floatLabelPool[0];
            for (int i = 0; i < _floatLabelPool.Count; i++)
                if (!_floatLabelPool[i].Txt.gameObject.activeSelf) { slot = _floatLabelPool[i]; break; }
            slot.Txt.text = text;
            slot.Txt.fontSize = fontSize;
            slot.Txt.color = col;
            slot.BaseColor = col;
            slot.StartWorldPos = chosen;
            slot.Rt.anchoredPosition = chosen;
            slot.Age = 0f; slot.Life = 0.65f;
            slot.Txt.gameObject.SetActive(true);
        }

        void OnClickSonarPulse()
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            if (_sim.TryTriggerSonarPulse(out _, out _)) ProcessSimCombatEvents();
        }

        void AddTrigger(EventTrigger et, EventTriggerType type, Action<BaseEventData> cb)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(d => cb?.Invoke(d));
            et.triggers.Add(entry);
        }

        void OnSeaPointerFocus(BaseEventData data)
        {
            if (_sim == null || _isDraggingItem) return;
            var pd = data as PointerEventData;
            if (pd == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldRoot, pd.position, pd.pressEventCamera, out var worldPt))
            {
                if (_sim.Phase == VoyagePhase.DeckPrep) _sim.StartVoyageSail();
                _sim.SetFocusPoint(worldPt.x, worldPt.y);
                if (pd.dragging == false)
                    AudioManager.Instance?.PlaySfx("sfx_click", 0.42f, 1.28f);
            }
        }
    }
}
