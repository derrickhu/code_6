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
    /// 《暗潮摸金船》v5.0 航海主视图（Partial 1/2：物理锚定活海战斗场 + 高密度怪潮割草 + 主动技 + 战况 HUD）：
    /// - GPU 活海着色器（BlueDiver/LivingOcean）严格绑定 rect UV，彻底消灭「海面漂移、礁石跟手滑」现象；
    /// - 每一门甲板炮/雷塔/浮雷/冰锚实时打出差异化弹幕、连锁闪电、超导冰雷核爆与冰霜新星；
    /// - 连斩狂热条 + 重击声呐 + 破浪撞角（撞怪爆伤 + 全屏吸金），每 20 秒一场肾上腺素狂潮！
    /// </summary>
    public sealed partial class VoyageSeaView : MonoBehaviour
    {
        static readonly int PropStormIntensity = Shader.PropertyToID("_StormIntensity");
        static readonly int PropLightningFlash = Shader.PropertyToID("_LightningFlash");
        static readonly int PropWorldOrigin = Shader.PropertyToID("_WorldOrigin");
        static readonly int PropDarknessAlpha = Shader.PropertyToID("_DarknessAlpha");
        static readonly int PropBoatScreenUV = Shader.PropertyToID("_BoatScreenUV");
        static readonly int PropBoatDirAndRange = Shader.PropertyToID("_BoatDirAndRange");
        static readonly int PropLighthouseUV = Shader.PropertyToID("_LighthouseUV");
        static readonly int PropMythicBeaconUV = Shader.PropertyToID("_MythicBeaconUV");
        static readonly int PropBossBeaconUV = Shader.PropertyToID("_BossBeaconUV");

        BlueDiverApp _app;
        VoyageSim _sim;
        public VoyageSim ActiveSim => _sim;

        // 海面世界层
        RectTransform _seaViewport;
        RectTransform _worldRoot;
        RectTransform _oceanLayer;
        Image _oceanImg;
        Material _livingOceanMat;
        RectTransform _stormWaveLayer;
        RectTransform _wakeLayer;
        RectTransform _reefLayer;
        RectTransform _cliffLayer;
        RectTransform _monsterLayer;
        RectTransform _projectileLayer;
        RectTransform _worldFxLayer;
        RectTransform _perimeterMistLayer;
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
        readonly List<MistDriftNode> _mistDriftNodes = new List<MistDriftNode>();
        readonly List<SurfAnimNode> _surfAnimNodes = new List<SurfAnimNode>();

        // 战船与世界血条
        RectTransform _boatPivot;
        RectTransform _boatVisual;
        Image _boatSpriteImg;
        RectTransform _searchlightCone;
        Image _searchlightConeImg;
        Image _sonarRingImg;
        Image _turboFlameImg;
        RectTransform _boatHudRoot;
        Image _boatHpFill;
        Text _boatHpText;
        float _boatHpFlashTimer;

        // 实体视觉池
        readonly Dictionary<int, MonsterVisual> _monsterVisuals = new Dictionary<int, MonsterVisual>();
        readonly Dictionary<int, RectTransform> _projVisuals = new Dictionary<int, RectTransform>();
        readonly Dictionary<int, RectTransform> _orbVisuals = new Dictionary<int, RectTransform>();
        readonly Dictionary<int, RectTransform> _crateVisuals = new Dictionary<int, RectTransform>();
        readonly List<Image> _orbitMineImgs = new List<Image>();
        readonly List<ChainArcFx> _chainArcPool = new List<ChainArcFx>();
        readonly List<WakeBubble> _wakePool = new List<WakeBubble>();
        readonly List<WorldBurstFx> _burstPool = new List<WorldBurstFx>();
        readonly List<WorldFloatLabel> _floatLabelPool = new List<WorldFloatLabel>();
        int _wakeCursor;
        float _wakeSpawnAcc;

        // 顶部安全区战斗 HUD
        RectTransform _safeTopHud;
        GameObject _battleHudRoot;
        Image _waveBarFill;
        Text _waveTimerText;
        Text _haulGoldText;
        Text _killCountText;
        Image _comboPillBg;
        Text _comboText;
        Image _dreadVignette;

        // 橡木船舵摇杆与底部 2 枚主动大招 + 战力徽章
        RectTransform _joyBaseRt;
        RectTransform _joyKnobRt;
        bool _touchSteerActive;
        Vector2 _touchOriginLocal;
        Vector2 _touchOriginScreen;
        Vector2 _steerInput;

        Button _sonarBtn;
        Image _sonarCdRing;
        Text _sonarBtnText;
        Button _turboBtn;
        Image _turboCdRing;
        Image _turboActiveGlow;
        Text _turboBtnText;
        Text _deckPowerHudText;

        // 震屏与相机
        float _shakeTimer;
        float _shakeAmp;
        Vector2 _camWorldPos;
        VoyagePhase _lastSyncedPhase = VoyagePhase.DeckPrep;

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
            public bool LastMimicDisguised;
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

            // 1. 全屏活海战区视口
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

            // 物理世界锁死的 GPU 活海面（BlueDiver/LivingOcean 通过 v.texcoord 与世界礁石 1:1 锚定，绝对零飘移！）
            _oceanLayer = UiKit.CreateRect("OceanSurface", _worldRoot);
            _oceanImg = _oceanLayer.gameObject.AddComponent<Image>();
            _oceanImg.sprite = UiKit.LoadArtSprite("Bg/bg_ocean_tile");
            _oceanImg.raycastTarget = false;
            float arenaW = VoyageSim.SeaHalfW * 2f + 2600f;
            float arenaH = (VoyageSim.SeaMaxY - VoyageSim.SeaMinY) + 2600f;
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
            _reefLayer = UiKit.CreateRect("ReefLayer", _worldRoot);
            _cliffLayer = UiKit.CreateRect("ArchipelagoPerimeter", _worldRoot);
            _monsterLayer = UiKit.CreateRect("MonsterLayer", _worldRoot);
            _projectileLayer = UiKit.CreateRect("ProjectileLayer", _worldRoot);
            _worldFxLayer = UiKit.CreateRect("WorldFxLayer", _worldRoot);
            _perimeterMistLayer = UiKit.CreateRect("PerimeterMistLayer", _worldRoot);

            BuildNaturalArchipelagoBoundary();

            var splashSp = UiKit.LoadArtSprite("Vfx/fx_splash");
            var beamSp = UiKit.LoadArtSprite("Vfx/fx_searchlight_beam");
            var sonarSp = UiKit.LoadArtSprite("Vfx/fx_sonar_wave");
            var vignetteSp = UiKit.LoadArtSprite("UI/ui_sea_vignette");

            for (int i = 0; i < 24; i++)
            {
                var img = UiKit.CreateImage("Wake_" + i, _wakeLayer, splashSp, new Color(0.74f, 0.94f, 0.98f, 0f));
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = new Vector2(36f, 36f);
                img.gameObject.SetActive(false);
                _wakePool.Add(new WakeBubble { Rt = img.rectTransform, Img = img, Life = 0.65f });
            }

            // 战船节点
            _boatPivot = UiKit.CreateRect("BoatPivot", _worldRoot);
            _boatPivot.sizeDelta = new Vector2(150f, 150f);

            var coneImg = UiKit.CreateImage("SearchlightCone", _boatPivot, beamSp, new Color(1f, 0.95f, 0.72f, 0.78f));
            coneImg.raycastTarget = false;
            coneImg.preserveAspect = false;
            _searchlightConeImg = coneImg;
            _searchlightCone = coneImg.rectTransform;
            _searchlightCone.pivot = new Vector2(0.5f, 0.08f);
            _searchlightCone.sizeDelta = new Vector2(400f, 510f);
            _searchlightCone.anchoredPosition = new Vector2(0f, 22f);

            _sonarRingImg = UiKit.CreateImage("SonarWave", _boatPivot, sonarSp, new Color(0.32f, 0.98f, 1f, 0f));
            _sonarRingImg.raycastTarget = false;
            _sonarRingImg.rectTransform.sizeDelta = new Vector2(120f, 120f);
            _sonarRingImg.gameObject.SetActive(false);

            _turboFlameImg = UiKit.CreateImage("TurboFlame", _boatPivot, UiKit.LoadArtSprite("Vfx/fx_starburst"), new Color(1f, 0.68f, 0.24f, 0f));
            _turboFlameImg.raycastTarget = false;
            _turboFlameImg.rectTransform.sizeDelta = new Vector2(115f, 115f);
            _turboFlameImg.rectTransform.anchoredPosition = new Vector2(0f, -64f);
            _turboFlameImg.gameObject.SetActive(false);

            _boatVisual = UiKit.CreateRect("BoatVisual", _boatPivot);
            _boatVisual.sizeDelta = new Vector2(124f, 146f);
            _boatSpriteImg = UiKit.CreateImage("BoatSprite", _boatVisual, UiKit.LoadArtSprite("Sprites/boat_trawler"));
            _boatSpriteImg.raycastTarget = false;
            UiKit.Stretch(_boatSpriteImg.rectTransform);

            // 战船头顶雕塑血条
            _boatHudRoot = UiKit.CreateRect("BoatWorldHud", _worldFxLayer);
            _boatHudRoot.sizeDelta = new Vector2(168f, 36f);
            var boatTrack = UiKit.CreateSkinPanel("Track", _boatHudRoot, "UI/ui_hp_frame_dark", Color.white, true);
            boatTrack.pixelsPerUnitMultiplier = 3.2f;
            boatTrack.raycastTarget = false;
            UiKit.Stretch(boatTrack.rectTransform);
            _boatHpFill = UiKit.CreateSkinPanel("Fill", boatTrack.transform, "UI/ui_hp_fill_hero", Color.white, true);
            _boatHpFill.pixelsPerUnitMultiplier = 2.6f;
            _boatHpFill.raycastTarget = false;
            _boatHpFill.rectTransform.SetAnchors(0.05f, 0.16f, 0.95f, 0.84f);
            _boatHpText = UiKit.CreateText("Txt", boatTrack.transform, "4/4", 24, UiKit.BrightIvory,
                TextAnchor.MiddleCenter, true, true, UiKit.OceanOutline);
            UiKit.Stretch(_boatHpText.rectTransform, 4f, 0f, 4f, 0f);

            // 环绕水雷池（8 枚上限，放 _worldFxLayer 永不被清！）
            var mineSp = UiKit.LoadArtSprite("Sprites/prop_naval_mine");
            for (int i = 0; i < 8; i++)
            {
                var mi = UiKit.CreateImage("OrbitMine_" + i, _worldFxLayer, mineSp, Color.white);
                mi.raycastTarget = false;
                mi.preserveAspect = true;
                mi.rectTransform.sizeDelta = new Vector2(68f, 68f);
                mi.gameObject.SetActive(false);
                _orbitMineImgs.Add(mi);
            }

            // 连锁电弧池（18 道支持 Lv.4 九跳全屏天雷！）
            var chainSp = UiKit.LoadArtSprite("Vfx/fx_chain_lightning");
            for (int i = 0; i < 18; i++)
            {
                var ci = UiKit.CreateImage("ChainArc_" + i, _worldFxLayer, chainSp, new Color(0.76f, 0.98f, 1f, 0.96f));
                ci.raycastTarget = false;
                ci.preserveAspect = false;
                ci.rectTransform.pivot = new Vector2(0f, 0.5f);
                ci.gameObject.SetActive(false);
                _chainArcPool.Add(new ChainArcFx { Rt = ci.rectTransform, Img = ci, Life = 0.24f });
            }

            // 爆破特效池 & 飘字池
            var impactSp = UiKit.LoadArtSprite("Vfx/fx_hit_impact");
            for (int i = 0; i < 24; i++)
            {
                var bImg = UiKit.CreateImage("Burst_" + i, _worldFxLayer, impactSp, Color.white);
                bImg.raycastTarget = false;
                bImg.gameObject.SetActive(false);
                _burstPool.Add(new WorldBurstFx { Rt = bImg.rectTransform, Img = bImg });
            }
            for (int i = 0; i < 16; i++)
            {
                var ft = UiKit.CreateText("Float_" + i, _worldFxLayer, "", 28, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                ft.rectTransform.sizeDelta = new Vector2(210f, 50f);
                ft.gameObject.SetActive(false);
                _floatLabelPool.Add(new WorldFloatLabel { Rt = ft.rectTransform, Txt = ft });
            }

            // 2. 暴雨、动态光照割暗、闪电与暗潮红雾
            var rainRt = UiKit.CreateRect("StormRainLayer", _seaViewport);
            UiKit.Stretch(rainRt);
            _stormRainImg = rainRt.gameObject.AddComponent<RawImage>();
            var rainSp = UiKit.LoadArtSprite("Vfx/fx_storm_rain");
            if (rainSp != null) _stormRainImg.texture = rainSp.texture;
            _stormRainImg.color = new Color(0.84f, 0.95f, 1f, 0f);
            _stormRainImg.raycastTarget = false;

            var dynLightRt = UiKit.CreateRect("DynamicLightingOverlay", _seaViewport);
            UiKit.Stretch(dynLightRt);
            _dynamicLightingOverlay = dynLightRt.gameObject.AddComponent<Image>();
            _dynamicLightingOverlay.raycastTarget = false;
            _dynamicLightingMat = CreateRuntimeShaderMaterial("Materials/Mat_DynamicLighting", "BlueDiver/DynamicLighting");
            if (_dynamicLightingMat != null)
            {
                _dynamicLightingOverlay.material = _dynamicLightingMat;
                _dynamicLightingOverlay.color = Color.white;
                _dynamicLightingMat.SetFloat(PropDarknessAlpha, 0.08f);
                _dynamicLightingMat.SetFloat(PropLightningFlash, 0f);
            }
            else
            {
                _dynamicLightingOverlay.color = new Color(0.01f, 0.03f, 0.06f, 0.10f);
            }

            _lightningBoltImg = UiKit.CreateImage("StormLightningBolt", _seaViewport, UiKit.LoadArtSprite("Vfx/fx_lightning_arc"), new Color(0.86f, 0.96f, 1f, 0f));
            _lightningBoltImg.raycastTarget = false;
            _lightningBoltImg.preserveAspect = true;
            _lightningBoltRt = _lightningBoltImg.rectTransform;
            _lightningBoltRt.sizeDelta = new Vector2(400f, 680f);
            _lightningBoltImg.gameObject.SetActive(false);

            _dreadVignette = UiKit.CreateImage("DreadVignette", _seaViewport, vignetteSp, new Color(0.90f, 0.12f, 0.10f, 0f));
            _dreadVignette.raycastTarget = false;
            _dreadVignette.preserveAspect = false;
            UiKit.Stretch(_dreadVignette.rectTransform);

            // 3. 全屏触控滑动摇杆层
            var touchZone = UiKit.CreatePanel("SteerTouchZone", _seaViewport, new Color(0f, 0f, 0f, 0f), false);
            UiKit.Stretch(touchZone.rectTransform);
            touchZone.raycastTarget = true;
            var et = touchZone.gameObject.AddComponent<EventTrigger>();
            AddTrigger(et, EventTriggerType.PointerDown, OnSteerPointerDown);
            AddTrigger(et, EventTriggerType.Drag, OnSteerDrag);
            AddTrigger(et, EventTriggerType.PointerUp, OnSteerPointerUp);

            var joyBaseImg = UiKit.CreateImage("JoyBase", _seaViewport, UiKit.LoadArtSprite("UI/ui_joy_wheel"), new Color(1f, 1f, 1f, 0.86f));
            joyBaseImg.raycastTarget = false;
            _joyBaseRt = joyBaseImg.rectTransform;
            _joyBaseRt.sizeDelta = new Vector2(184f, 184f);
            var joyKnobImg = UiKit.CreateImage("JoyKnob", _joyBaseRt, UiKit.LoadArtSprite("UI/ui_wheel_amber"), Color.white);
            joyKnobImg.raycastTarget = false;
            _joyKnobRt = joyKnobImg.rectTransform;
            _joyKnobRt.sizeDelta = new Vector2(72f, 72f);
            _joyBaseRt.gameObject.SetActive(false);

            // 4. 战斗 HUD + 甲板备战面板 + 波间撤离赌局 + 沉船复活
            BuildBattleHud();
            BuildDeckPrepOverlay();
            BuildWaveDecisionModal();
            BuildSinkingRescueModal();

            ApplyTopSafeLayout();
            PortraitViewport.SafeAreaChanged += ApplyTopSafeLayout;
        }

        void BuildNaturalArchipelagoBoundary()
        {
            var isles = new[]
            {
                UiKit.LoadArtSprite("Sprites/island_archipelago_a"),
                UiKit.LoadArtSprite("Sprites/island_archipelago_b"),
                UiKit.LoadArtSprite("Sprites/island_archipelago_c"),
                UiKit.LoadArtSprite("Sprites/island_archipelago_d"),
            };
            var surfSp = UiKit.LoadArtSprite("Vfx/fx_reef_surf_ring");
            var mistBankSp = UiKit.LoadArtSprite("Vfx/fx_sea_mist_bank");

            float halfW = VoyageSim.SeaHalfW;
            float minY = VoyageSim.SeaMinY;
            float maxY = VoyageSim.SeaMaxY;
            var islands = new (float x, float y, float w, float h, int idx, bool flip)[]
            {
                (-halfW - 115f, -340f, 360f, 300f, 0, false),
                (-halfW - 125f, -20f,  370f, 310f, 1, false),
                (-halfW - 120f, 310f,  380f, 310f, 2, false),
                ( halfW + 115f, -320f, 360f, 300f, 3, true),
                ( halfW + 125f,  10f,  370f, 310f, 0, true),
                ( halfW + 120f, 330f,  380f, 310f, 1, true),
                (-310f, maxY + 120f, 390f, 290f, 2, false),
                (  15f, maxY + 130f, 410f, 300f, 3, false),
                ( 325f, maxY + 120f, 390f, 290f, 0, true),
                (-310f, minY - 120f, 370f, 280f, 1, false),
                ( 310f, minY - 120f, 370f, 280f, 2, true),
            };
            for (int i = 0; i < islands.Length; i++)
            {
                var p = islands[i];
                if (surfSp != null)
                {
                    var sf = UiKit.CreateImage("IsleSurf_" + i, _cliffLayer, surfSp, new Color(0.76f, 0.94f, 0.98f, 0.30f));
                    sf.raycastTarget = false;
                    sf.rectTransform.anchoredPosition = new Vector2(p.x, p.y);
                    sf.rectTransform.sizeDelta = new Vector2(p.w * 1.18f, p.h * 1.15f);
                    _surfAnimNodes.Add(new SurfAnimNode { Rt = sf.rectTransform, Img = sf, Phase = i * 1.1f, BaseScale = 1f, RotSpeed = (i % 2 == 0 ? 3.5f : -3.0f) });
                }
                var isle = UiKit.CreateImage("ArchIsle_" + i, _cliffLayer, isles[p.idx], Color.white);
                isle.raycastTarget = false;
                isle.preserveAspect = true;
                isle.rectTransform.anchoredPosition = new Vector2(p.x, p.y);
                isle.rectTransform.sizeDelta = new Vector2(p.w, p.h);
                isle.rectTransform.localScale = new Vector3(p.flip ? -1f : 1f, 1f, 1f);
            }

            if (mistBankSp != null)
            {
                Vector2[] mistPts =
                {
                    new Vector2(-halfW - 60f, 200f), new Vector2(halfW + 60f, 200f),
                    new Vector2(0f, maxY + 70f), new Vector2(-halfW - 60f, -200f), new Vector2(halfW + 60f, -200f),
                };
                for (int i = 0; i < mistPts.Length; i++)
                {
                    var m = UiKit.CreateImage("Mist_" + i, _perimeterMistLayer, mistBankSp, new Color(0.56f, 0.72f, 0.80f, 0.24f));
                    m.raycastTarget = false;
                    m.rectTransform.anchoredPosition = mistPts[i];
                    m.rectTransform.sizeDelta = new Vector2(620f, 340f);
                    _mistDriftNodes.Add(new MistDriftNode { Rt = m.rectTransform, Img = m, BasePos = mistPts[i], Phase = i * 1.3f, AmpX = 24f, BaseAlpha = 0.24f });
                }
            }
        }

        void BuildBattleHud()
        {
            _battleHudRoot = UiKit.CreateRect("BattleHudRoot", transform).gameObject;
            UiKit.Stretch(_battleHudRoot.GetComponent<RectTransform>());

            _safeTopHud = UiKit.CreateRect("SafeTopHud", _battleHudRoot.transform);
            _safeTopHud.SetAnchors(0f, 0.88f, 1f, 0.965f);

            // 左顶：波次倒计时进度条
            var leftPlate = UiKit.CreateSkinPanel("WavePlate", _safeTopHud, "UI/ui_hud_dark_plate", Color.white, true);
            leftPlate.rectTransform.SetAnchors(0.025f, 0.04f, 0.505f, 0.96f);
            var barTrack = UiKit.CreateSkinPanel("Track", leftPlate.transform, "UI/ui_bar_track", Color.white, true);
            barTrack.rectTransform.SetAnchors(0.06f, 0.16f, 0.94f, 0.44f);
            _waveBarFill = UiKit.CreateSkinPanel("Fill", barTrack.transform, "UI/ui_bar_fill_cyan", Color.white, true);
            _waveBarFill.rectTransform.SetAnchors(0.01f, 0.12f, 0.99f, 0.88f);
            _waveTimerText = UiKit.CreateText("WaveTxt", leftPlate.transform, "第1/5波 · 18.0s", 26,
                UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            _waveTimerText.rectTransform.SetAnchors(0.04f, 0.46f, 0.96f, 0.92f);

            // 右顶：实时摸金收益 + 斩怪数
            var rightPlate = UiKit.CreateSkinPanel("HaulPlate", _safeTopHud, "UI/ui_hud_dark_plate", Color.white, true);
            rightPlate.rectTransform.SetAnchors(0.525f, 0.04f, 0.975f, 0.96f);
            _haulGoldText = UiKit.CreateText("Haul", rightPlate.transform, "¥0", 30,
                UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            _haulGoldText.rectTransform.SetAnchors(0.05f, 0.44f, 0.95f, 0.94f);
            _killCountText = UiKit.CreateText("Kills", rightPlate.transform, "斩 0 怪 · 币 110", 24,
                UiKit.BrightJade, TextAnchor.MiddleCenter, true, true);
            _killCountText.rectTransform.SetAnchors(0.05f, 0.06f, 0.95f, 0.46f);

            // 连斩狂热横幅胶囊（位于顶栏正下方居中）
            _comboPillBg = UiKit.CreateSkinPanel("ComboPill", _battleHudRoot.transform, "UI/Studio/Pills/pill_crimson", Color.white, true);
            _comboPillBg.raycastTarget = false;
            _comboPillBg.rectTransform.SetAnchors(0.25f, 0.815f, 0.75f, 0.865f);
            _comboText = UiKit.CreateText("Txt", _comboPillBg.transform, "连斩 ×12 · 火力狂热！", 26,
                UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_comboText.rectTransform, 10f, 2f, 10f, 2f);
            _comboPillBg.gameObject.SetActive(false);

            // 底部左侧：甲板战力实时标牌
            var powPill = UiKit.CreateSkinPanel("DeckPowerBadge", _battleHudRoot.transform, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            powPill.raycastTarget = false;
            powPill.rectTransform.SetAnchors(0.03f, 0.036f, 0.39f, 0.095f);
            _deckPowerHudText = UiKit.CreateText("Txt", powPill.transform, "战力 180", 26,
                UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_deckPowerHudText.rectTransform, 10f, 2f, 10f, 2f);

            // 底部右侧：2 枚雕塑主动大招圆章（重击声呐 + 破浪撞角）
            _sonarBtn = BuildSkillWheel("SonarBtn", _battleHudRoot.transform, new Vector2(0.84f, 0.195f), 156f,
                "UI/ui_wheel_cyan", "UI/skill_sonar", "重击声呐", out _sonarCdRing, out _sonarBtnText, out _, OnClickSonarPulse);
            _turboBtn = BuildSkillWheel("TurboBtn", _battleHudRoot.transform, new Vector2(0.84f, 0.082f), 156f,
                "UI/ui_wheel_amber", "UI/skill_turbo", "破浪撞角", out _turboCdRing, out _turboBtnText, out _turboActiveGlow, OnClickTurboDash);
        }

        Button BuildSkillWheel(string name, Transform parent, Vector2 anchor, float sizePx, string wheelSkin, string iconArt,
            string title, out Image cdRing, out Text labelText, out Image activeGlow, Action onClick)
        {
            var rt = UiKit.CreateRect(name, parent);
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(sizePx, sizePx);
            rt.anchoredPosition = Vector2.zero;

            activeGlow = UiKit.CreateImage("Glow", rt, UiKit.LoadArtSprite("Vfx/fx_starburst"), new Color(1f, 0.72f, 0.24f, 0.85f));
            activeGlow.raycastTarget = false;
            activeGlow.rectTransform.sizeDelta = new Vector2(sizePx * 1.28f, sizePx * 1.28f);
            activeGlow.gameObject.SetActive(false);

            var bg = UiKit.CreateImage("Wheel", rt, UiKit.LoadArtSprite(wheelSkin), Color.white);
            UiKit.Stretch(bg.rectTransform);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            bg.gameObject.AddComponent<PressBounceFx>();
            btn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); onClick?.Invoke(); });

            var ic = UiKit.CreateImage("Icon", rt, UiKit.LoadArtSprite(iconArt), Color.white);
            ic.raycastTarget = false;
            ic.preserveAspect = true;
            ic.rectTransform.SetAnchors(0.20f, 0.26f, 0.80f, 0.86f);

            cdRing = UiKit.CreateImage("CdMask", rt, UiKit.CircleSprite, new Color(0.02f, 0.05f, 0.09f, 0.72f));
            cdRing.raycastTarget = false;
            cdRing.type = Image.Type.Filled;
            cdRing.fillMethod = Image.FillMethod.Radial360;
            cdRing.fillOrigin = (int)Image.Origin360.Top;
            cdRing.fillClockwise = false;
            cdRing.fillAmount = 0f;
            UiKit.Stretch(cdRing.rectTransform, 10f, 10f, 10f, 10f);

            var pill = UiKit.CreateSkinPanel("Tag", rt, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            pill.raycastTarget = false;
            pill.rectTransform.sizeDelta = new Vector2(154f, 40f);
            pill.rectTransform.anchoredPosition = new Vector2(0f, -sizePx * 0.44f);
            labelText = UiKit.CreateText("Txt", pill.transform, title, 24, UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(labelText.rectTransform, 4f, 0f, 4f, 0f);
            return btn;
        }

        void ApplyTopSafeLayout()
        {
            if (_safeTopHud == null) return;
            float topFrac = Mathf.Clamp(PortraitViewport.TopSafeDesignPx / PortraitViewport.DesignH, 0.028f, 0.115f);
            float hudBottom = 1f - topFrac - 0.082f;
            _safeTopHud.SetAnchors(0f, hudBottom, 1f, 1f - topFrac);
            if (_comboPillBg != null)
                _comboPillBg.rectTransform.SetAnchors(0.25f, hudBottom - 0.056f, 0.75f, hudBottom - 0.008f);
            ApplyDeckPrepSafeLayout(topFrac);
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
            _camWorldPos = ComputeTargetCameraPos();
            _touchSteerActive = false;
            _steerInput = Vector2.zero;
            _smoothedDanger = _sim.SeaDangerLevel;
            _lightningFlashTimer = 0f;
            _stormWaveSpawnAcc = 0f;
            _selectedDeckItemId = -1;
            _isDraggingItem = false;
            if (_dragGhostRt != null) _dragGhostRt.gameObject.SetActive(false);
            if (_joyBaseRt != null) _joyBaseRt.gameObject.SetActive(false);
            for (int i = 0; i < _stormWavePool.Count; i++) _stormWavePool[i].Img.gameObject.SetActive(false);
            if (_lightningBoltImg != null) _lightningBoltImg.gameObject.SetActive(false);

            RebuildWorldEntities();
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
            UpdateWorldVisuals(0.016f);
            RefreshTopHud();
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
                _lightningBoltImg.color = new Color(0.84f, 0.96f, 1f, Mathf.Clamp01(flashRatio * 1.45f));
                _lightningBoltImg.gameObject.SetActive(true);
            }
        }

        void RebuildWorldEntities()
        {
            for (int i = _reefLayer.childCount - 1; i >= 0; i--) Destroy(_reefLayer.GetChild(i).gameObject);
            for (int i = _monsterLayer.childCount - 1; i >= 0; i--) Destroy(_monsterLayer.GetChild(i).gameObject);
            for (int i = _projectileLayer.childCount - 1; i >= 0; i--) Destroy(_projectileLayer.GetChild(i).gameObject);
            _monsterVisuals.Clear();
            _projVisuals.Clear();
            _orbVisuals.Clear();
            _crateVisuals.Clear();

            for (int i = 0; i < _orbitMineImgs.Count; i++) _orbitMineImgs[i].gameObject.SetActive(false);
            for (int i = 0; i < _chainArcPool.Count; i++) _chainArcPool[i].Img.gameObject.SetActive(false);
            for (int i = 0; i < _burstPool.Count; i++) _burstPool[i].Img.gameObject.SetActive(false);
            for (int i = 0; i < _floatLabelPool.Count; i++) _floatLabelPool[i].Txt.gameObject.SetActive(false);

            var reefASp = UiKit.LoadArtSprite("Sprites/sea_reef_a");
            var reefBSp = UiKit.LoadArtSprite("Sprites/sea_reef_b");
            var surfSp = UiKit.LoadArtSprite("Vfx/fx_reef_surf_ring");

            // 每块暗礁脚下配真实拍岸浪花环，与 1:1 锚定活海完美融为一体！
            for (int i = 0; i < _sim.Reefs.Count; i++)
            {
                var rf = _sim.Reefs[i];
                if (surfSp != null)
                {
                    var s = UiKit.CreateImage("ReefSurf_" + i, _reefLayer, surfSp, new Color(0.76f, 0.95f, 1f, 0.42f));
                    s.raycastTarget = false;
                    s.rectTransform.anchoredPosition = new Vector2(rf.X, rf.Y);
                    s.rectTransform.sizeDelta = new Vector2(rf.Radius * 3.55f, rf.Radius * 3.35f);
                }
                var rock = UiKit.CreateImage("Reef_" + i, _reefLayer, (i % 2 == 0) ? reefASp : reefBSp, Color.white);
                rock.raycastTarget = false;
                rock.preserveAspect = true;
                rock.rectTransform.sizeDelta = new Vector2(rf.Radius * 2.55f, rf.Radius * 2.35f);
                rock.rectTransform.anchoredPosition = new Vector2(rf.X, rf.Y);
                rock.rectTransform.localScale = new Vector3((i % 2 == 0) ? -1f : 1f, 1f, 1f);
            }
        }

        Vector2 ComputeTargetCameraPos()
        {
            if (_sim == null) return Vector2.zero;
            // 柔和跟船 + 严锁在海界内，海面与礁石 1:1 物理同步！
            float cx = Mathf.Clamp(_sim.BoatX * 0.62f, -195f, 195f);
            float cy = Mathf.Clamp(_sim.BoatY * 0.58f, -155f, 185f);
            return new Vector2(cx, cy);
        }

        void Update()
        {
            if (_sim == null || !gameObject.activeInHierarchy) return;
            if (VfxOverlay.Instance != null && VfxOverlay.Instance.IsInHitStop) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            Vector2 move = Vector2.zero;
            if (_sim.Phase == VoyagePhase.Sailing)
            {
                if (_touchSteerActive) move = _steerInput;
                else
                {
                    float kx = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                             - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                    float ky = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                             - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                    if (kx != 0f || ky != 0f) move = new Vector2(kx, ky).normalized;
                }
                if (Input.GetKeyDown(KeyCode.Q)) OnClickSonarPulse();
                if (Input.GetKeyDown(KeyCode.E)) OnClickTurboDash();
            }

            _sim.Step(dt, move.x, move.y, out bool hitTaken, out _);
            ProcessSimCombatEvents();

            if (hitTaken)
            {
                TriggerShake(0.32f, 18f);
                _boatHpFlashTimer = 0.28f;
                AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.90f);
                PlatformService.VibrateMedium();
                SpawnWorldFloatLabel("耐久 -1", new Vector2(_sim.BoatX, _sim.BoatY + 148f), new Color(1f, 0.34f, 0.28f), 32);
            }

            if (_sim.Phase != _lastSyncedPhase)
            {
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
                if (_sim.Phase == VoyagePhase.Extracted) { _app.OnVoyageExtracted(_sim); return; }
                if (_sim.Phase == VoyagePhase.LostAtSea) { _app.OnVoyageLostAtSea(_sim); return; }
            }

            UpdateWorldVisuals(dt);
            RefreshTopHud();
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
                        AudioManager.Instance?.PlaySfx("sfx_click", 0.38f, 1.32f);
                        SpawnWorldBurst("Vfx/fx_muzzle_flash", new Vector2(ev.X, ev.Y), ev.Value >= 3 ? 96f : 72f,
                            ev.Value >= 4 ? new Color(1f, 0.40f, 0.32f, 0.96f) : new Color(1f, 0.88f, 0.42f, 0.95f), 0.15f, 0.65f, 1.25f, 0f);
                        break;
                    case SimEventKind.MonsterHit:
                        AudioManager.Instance?.PlaySfx("sfx_fish_hit", ev.IsCrit ? 0.62f : 0.38f, ev.IsCrit ? 1.18f : 0.98f);
                        SpawnWorldBurst("Vfx/fx_hit_impact", new Vector2(ev.X, ev.Y), ev.IsCrit ? 108f : 78f,
                            ev.IsCrit ? new Color(1f, 0.90f, 0.38f, 0.98f) : new Color(0.55f, 0.96f, 1f, 0.92f), 0.22f, 0.55f, 1.28f, 110f);
                        bool killedHere = false;
                        for (int k = 0; k < killedPositions.Count; k++)
                            if ((killedPositions[k] - new Vector2(ev.X, ev.Y)).sqrMagnitude < 5600f) { killedHere = true; break; }
                        if (!killedHere)
                        {
                            float sideX = ev.X >= _sim.BoatX ? 96f : -96f;
                            SpawnWorldFloatLabel(ev.IsCrit ? $"-{ev.Value}!" : $"-{ev.Value}", new Vector2(ev.X + sideX, ev.Y - 12f),
                                ev.IsCrit ? UiKit.BrightGold : Color.white, ev.IsCrit ? 30 : 25);
                        }
                        break;
                    case SimEventKind.MonsterKilled:
                        AudioManager.Instance?.PlaySfx(ev.IsCrit ? "sfx_crit_burst" : "sfx_fish_catch", ev.IsCrit ? 0.95f : 0.68f);
                        if (ev.IsCrit) { VfxOverlay.Instance?.TriggerHitStop(0.055f); TriggerShake(0.30f, 16f); }
                        else TriggerShake(0.08f, 5f);
                        SpawnWorldBurst("Vfx/fx_hit_impact", new Vector2(ev.X, ev.Y), ev.IsCrit ? 250f : 138f,
                            ev.IsCrit ? new Color(1f, 0.86f, 0.30f, 1f) : new Color(0.42f, 0.98f, 1f, 0.96f), 0.38f, 0.45f, 1.45f, 90f);
                        SpawnWorldFloatLabel(ev.IsCrit ? $"大爆 +¥{ev.Value:N0}!" : $"+¥{ev.Value}", new Vector2(ev.X, ev.Y + 46f),
                            UiKit.BrightGold, ev.IsCrit ? 34 : 26);
                        break;
                    case SimEventKind.ChainLightningArc:
                        AudioManager.Instance?.PlaySfx("sfx_crit_burst", 0.36f, 1.52f);
                        SpawnChainLightningArc(new Vector2(ev.X, ev.Y), new Vector2(ev.AuxX, ev.AuxY), ev.IsCrit);
                        break;
                    case SimEventKind.SuperconductBlast:
                        AudioManager.Instance?.PlaySfx("sfx_crit_burst", 0.72f, 1.32f);
                        TriggerShake(0.14f, 8f);
                        SpawnWorldBurst("Vfx/fx_electric_ring", new Vector2(ev.X, ev.Y), 240f,
                            new Color(0.45f, 0.96f, 1f, 0.98f), 0.34f, 0.40f, 1.50f, 130f);
                        SpawnWorldFloatLabel($"超导爆 -{ev.Value}!", new Vector2(ev.X, ev.Y + 62f), new Color(0.55f, 0.98f, 1f), 28);
                        break;
                    case SimEventKind.FrostNovaBlast:
                        AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.62f, 1.35f);
                        SpawnWorldBurst("Vfx/fx_sonar_wave", new Vector2(ev.X, ev.Y), ev.Value * 1.45f,
                            new Color(0.52f, 0.94f, 1f, 0.88f), 0.48f, 0.35f, 1.18f, 45f);
                        break;
                    case SimEventKind.MineExploded:
                        AudioManager.Instance?.PlaySfx("sfx_crit_burst", 0.72f, 0.88f);
                        TriggerShake(0.15f, 9f);
                        SpawnWorldBurst("Vfx/fx_mine_explosion", new Vector2(ev.X, ev.Y), 220f, Color.white, 0.36f, 0.42f, 1.45f, 75f);
                        break;
                    case SimEventKind.RamImpact:
                        AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.72f, 1.25f);
                        TriggerShake(0.18f, 11f);
                        SpawnWorldBurst("Vfx/fx_starburst", new Vector2(ev.X, ev.Y), 210f, new Color(1f, 0.78f, 0.28f, 0.98f), 0.32f, 0.48f, 1.42f, 125f);
                        SpawnWorldFloatLabel($"撞碎 -{ev.Value}!", new Vector2(ev.X, ev.Y + 54f), new Color(1f, 0.80f, 0.30f), 30);
                        break;
                    case SimEventKind.SonarBlast:
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.95f);
                        TriggerShake(0.24f, 13f);
                        SpawnWorldBurst("Vfx/fx_sonar_wave", new Vector2(ev.X, ev.Y), 440f, new Color(0.36f, 0.98f, 1f, 0.94f), 0.44f, 0.35f, 1.35f, 65f);
                        break;
                    case SimEventKind.BossTelegraph:
                    case SimEventKind.BossBreached:
                        AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.98f);
                        TriggerShake(0.42f, 20f);
                        break;
                    case SimEventKind.LightningStrike:
                        TriggerStormLightningVisual(ev.X, ev.Value >= 2);
                        break;
                    case SimEventKind.FieldCratePicked:
                    case SimEventKind.WaveCleared:
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.98f);
                        PlatformService.VibrateMedium();
                        SpawnWorldBurst("Vfx/fx_starburst", new Vector2(ev.X, ev.Y), 280f, UiKit.BrightGold, 0.46f, 0.4f, 1.5f, 95f);
                        break;
                    case SimEventKind.CoinCollected:
                        AudioManager.Instance?.PlaySfx("sfx_coin_clink", 0.35f, UnityEngine.Random.Range(0.95f, 1.20f));
                        break;
                }
            }
        }

        void UpdateWorldVisuals(float dt)
        {
            Vector2 targetCam = ComputeTargetCameraPos();
            _camWorldPos = Vector2.Lerp(_camWorldPos, targetCam, Mathf.Min(1f, dt * 8.0f));

            float now = Time.unscaledTime;
            for (int i = 0; i < _surfAnimNodes.Count; i++)
            {
                var sn = _surfAnimNodes[i];
                if (sn.Rt == null) continue;
                sn.Rt.localScale = Vector3.one * (sn.BaseScale * (0.95f + 0.07f * Mathf.Sin(now * 1.9f + sn.Phase)));
                sn.Rt.localRotation = Quaternion.Euler(0f, 0f, (now * sn.RotSpeed + sn.Phase * 45f) % 360f);
            }
            for (int i = 0; i < _mistDriftNodes.Count; i++)
            {
                var mn = _mistDriftNodes[i];
                if (mn.Rt == null) continue;
                mn.Rt.anchoredPosition = mn.BasePos + new Vector2(Mathf.Sin(now * 0.42f + mn.Phase) * mn.AmpX, Mathf.Cos(now * 0.31f + mn.Phase) * 9f);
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

            if (_boatVisual != null)
            {
                float d = _smoothedDanger;
                float heave = Mathf.Sin(now * (2.6f + d * 2.8f)) * (0.015f + d * 0.042f);
                float rollDeg = Mathf.Sin(now * (2.1f + d * 2.4f) + 0.8f) * (1.2f + d * 5.8f);
                _boatVisual.localScale = new Vector3(1f + heave * 0.6f, 1f - heave * 0.4f, 1f);
                _boatVisual.localRotation = Quaternion.Euler(0f, 0f, rollDeg);
            }

            bool sailing = _sim.Phase == VoyagePhase.Sailing;
            if (_boatHudRoot != null)
            {
                _boatHudRoot.gameObject.SetActive(sailing);
                if (sailing)
                {
                    _boatHudRoot.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY + 112f);
                    float hpRatio = Mathf.Clamp01(_sim.HullHp / (float)Mathf.Max(1, _sim.MaxHullHp));
                    _boatHpFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.05f, 0.95f, Mathf.Max(0.06f, hpRatio)), 0.84f);
                    _boatHpFill.color = hpRatio > 0.55f ? Color.white : (hpRatio > 0.30f ? new Color(1f, 0.84f, 0.26f, 1f) : new Color(1f, 0.28f, 0.24f, 1f));
                    _boatHpText.text = $"{_sim.HullHp}/{_sim.MaxHullHp}";
                    if (_boatHpFlashTimer > 0f)
                    {
                        _boatHpFlashTimer = Mathf.Max(0f, _boatHpFlashTimer - dt);
                        _boatHudRoot.localScale = Vector3.one * (1f + 0.16f * (_boatHpFlashTimer / 0.28f));
                    }
                    else _boatHudRoot.localScale = Vector3.one;
                }
            }

            if (_boatSpriteImg != null)
            {
                _boatSpriteImg.color = _sim.InvulnTimer > 0f
                    ? new Color(1f, 0.96f, 0.74f, (Mathf.Sin(now * 28f) > 0f ? 1f : 0.45f))
                    : (_sim.IsComboFrenzy ? new Color(1f, 0.94f, 0.72f, 1f) : Color.white);
            }

            // 尾浪
            if (sailing && _sim.BoatSpeed > 40f)
            {
                _wakeSpawnAcc += dt * (_sim.TurboTimer > 0f ? 22f : 11f);
                while (_wakeSpawnAcc >= 1f)
                {
                    _wakeSpawnAcc -= 1f;
                    var wb = _wakePool[_wakeCursor];
                    _wakeCursor = (_wakeCursor + 1) % _wakePool.Count;
                    float rad = (_sim.BoatHeadingDeg + 180f) * Mathf.Deg2Rad;
                    wb.WorldPos = new Vector2(_sim.BoatX + Mathf.Cos(rad) * 56f, _sim.BoatY + Mathf.Sin(rad) * 56f);
                    wb.Age = 0f;
                    wb.Life = _sim.TurboTimer > 0f ? 0.50f : 0.64f;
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
                wb.Rt.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.80f, u);
                wb.Img.color = _sim.TurboTimer > 0f ? new Color(1f, 0.84f, 0.38f, (1f - u) * 0.70f) : new Color(0.68f, 0.94f, 0.98f, (1f - u) * 0.45f);
            }

            // 爆破 & 电弧 & 飘字推进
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
                fl.Rt.anchoredPosition = fl.StartWorldPos + new Vector2(0f, u * 52f);
                var c = fl.BaseColor; c.a = u < 0.7f ? 1f : (1f - (u - 0.7f) / 0.3f); fl.Txt.color = c;
            }

            bool turboOn = _sim.TurboTimer > 0f && sailing;
            _turboFlameImg.gameObject.SetActive(turboOn);
            if (turboOn)
            {
                _turboFlameImg.rectTransform.localScale = Vector3.one * (0.95f + 0.22f * Mathf.Sin(now * 26f));
                _turboFlameImg.color = new Color(1f, 0.72f, 0.24f, 0.88f);
            }

            SyncMonstersVisuals();
            SyncProjectilesAndOrbs();
            UpdateLivingSeaAndLighting(dt);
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
                    bool isShark = m.Kind == SeaMonsterKind.SawShark;
                    bool isElite = isBoss || isGalleon || isMimic;
                    root.sizeDelta = isGalleon ? new Vector2(220f, 260f) : (isBoss ? new Vector2(210f, 210f) : (isMimic ? new Vector2(190f, 210f) : (isShark ? new Vector2(142f, 142f) : new Vector2(102f, 102f))));

                    var tele = UiKit.CreateImage("Telegraph", root, telegraphSp, Color.white);
                    tele.raycastTarget = false;
                    tele.rectTransform.sizeDelta = new Vector2(270f, 270f);
                    tele.gameObject.SetActive(false);

                    var telePill = UiKit.CreateSkinPanel("TelePill", root, "UI/Studio/Pills/pill_crimson", Color.white, true);
                    telePill.raycastTarget = false;
                    telePill.rectTransform.anchoredPosition = new Vector2(0f, 154f);
                    telePill.rectTransform.sizeDelta = new Vector2(236f, 44f);
                    var teleTxt = UiKit.CreateText("Txt", telePill.transform, "巨妖破水 2.5s", 24, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                    UiKit.Stretch(teleTxt.rectTransform, 6f, 2f, 6f, 2f);
                    telePill.gameObject.SetActive(false);

                    Image miasma = null;
                    if (isElite)
                    {
                        var auraSp = isBoss ? miasmaSp : UiKit.LoadArtSprite("Vfx/fx_wreck_glint");
                        Color auraCol = isBoss ? new Color(1f, 0.24f, 0.24f, 0.78f) : new Color(0.32f, 1f, 0.78f, 0.68f);
                        miasma = UiKit.CreateImage("Miasma", root, auraSp, auraCol);
                        miasma.raycastTarget = false;
                        miasma.rectTransform.sizeDelta = new Vector2(260f, 260f);
                    }

                    var stunWave = UiKit.CreateImage("StunWave", root, sonarSp, new Color(0.36f, 0.98f, 1f, 0.85f));
                    stunWave.raycastTarget = false;
                    stunWave.rectTransform.sizeDelta = isElite ? new Vector2(210f, 210f) : new Vector2(118f, 118f);
                    stunWave.gameObject.SetActive(false);

                    string spPath = isBoss ? "Sprites/sea_kraken"
                        : (isGalleon ? "Sprites/sea_ghost_galleon"
                        : (isMimic ? (m.MimicDisguised ? "Sprites/sea_lighthouse" : "Sprites/sea_mimic_lighthouse")
                        : (isShark ? "Sprites/mob_abyss_shark" : "Sprites/mob_abyss_piranha")));
                    var body = UiKit.CreateImage("SeaMobSprite", root, UiKit.LoadArtSprite(spPath), Color.white);
                    body.raycastTarget = false;
                    body.preserveAspect = true;
                    body.rectTransform.sizeDelta = isGalleon ? new Vector2(142f, 248f)
                        : (isBoss ? new Vector2(190f, 182f)
                        : (isMimic ? new Vector2(174f, 198f)
                        : (isShark ? new Vector2(88f, 160f) : new Vector2(66f, 112f))));

                    var hpTrack = UiKit.CreateSkinPanel("HpTrack", root, "UI/ui_hp_frame_dark", Color.white, true);
                    hpTrack.pixelsPerUnitMultiplier = isElite ? 3.0f : 3.8f;
                    hpTrack.raycastTarget = false;
                    hpTrack.rectTransform.sizeDelta = isElite ? new Vector2(196f, 36f) : (isShark ? new Vector2(118f, 24f) : new Vector2(88f, 20f));
                    hpTrack.rectTransform.anchoredPosition = new Vector2(0f, isGalleon ? 148f : (isBoss ? 126f : (isMimic ? 126f : (isShark ? 102f : 76f))));
                    var hpFill = UiKit.CreateSkinPanel("Fill", hpTrack.transform, "UI/ui_hp_fill_enemy", Color.white, true);
                    hpFill.pixelsPerUnitMultiplier = 2.6f;
                    hpFill.raycastTarget = false;
                    hpFill.rectTransform.SetAnchors(0.05f, 0.16f, 0.95f, 0.84f);
                    Text hpNum = null;
                    if (isElite)
                    {
                        hpNum = UiKit.CreateText("HpNum", hpTrack.transform, $"{m.Hp}/{m.MaxHp}", 24, UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
                        UiKit.Stretch(hpNum.rectTransform, 4f, 0f, 4f, 0f);
                    }

                    GameObject bossTagObj = null;
                    Text bossTagTxt = null;
                    if (isElite)
                    {
                        string pillSkin = isGalleon ? "UI/Studio/Pills/pill_jade" : "UI/Studio/Pills/pill_crimson";
                        var bp = UiKit.CreateSkinPanel("BossTag", root, pillSkin, Color.white, true);
                        bp.raycastTarget = false;
                        bp.rectTransform.sizeDelta = new Vector2(188f, 42f);
                        bp.rectTransform.anchoredPosition = new Vector2(0f, isGalleon ? 192f : 172f);
                        bossTagTxt = UiKit.CreateText("Txt", bp.transform, isGalleon ? "幽灵宝船" : (isMimic ? "拟态灯妖" : "深渊巨妖王"), 24, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                        UiKit.Stretch(bossTagTxt.rectTransform, 6f, 2f, 6f, 2f);
                        bossTagObj = bp.gameObject;
                    }

                    vis = new MonsterVisual
                    {
                        Root = root, TelegraphVortex = tele, TelegraphBadge = telePill.gameObject, TelegraphText = teleTxt,
                        MiasmaSwirl = miasma, StunWave = stunWave, Body = body, HpBarRoot = hpTrack.gameObject,
                        HpFill = hpFill, HpText = hpNum, BossTagObj = bossTagObj, BossTagText = bossTagTxt,
                        LastMimicDisguised = m.MimicDisguised,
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

                if (m.Kind == SeaMonsterKind.MimicLighthouse && vis.LastMimicDisguised != m.MimicDisguised)
                {
                    vis.LastMimicDisguised = m.MimicDisguised;
                    vis.Body.sprite = UiKit.LoadArtSprite(m.MimicDisguised ? "Sprites/sea_lighthouse" : "Sprites/sea_mimic_lighthouse");
                }

                Vector2 rel = new Vector2(m.X, m.Y) - _camWorldPos;
                bool badgeInView = Mathf.Abs(rel.x) < 285f && rel.y > -460f && rel.y < 330f;

                if (vis.BossTagObj != null)
                {
                    vis.BossTagObj.SetActive(m.Alive && !m.MimicDisguised && badgeInView);
                }

                if (m.Alive)
                {
                    if (m.Kind == SeaMonsterKind.KrakenBoss || m.Kind == SeaMonsterKind.MimicLighthouse)
                    {
                        float pulse = 0.94f + 0.08f * Mathf.Sin(Time.unscaledTime * 5.2f + m.Id);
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

                    // 受击闪金 / 寒潮减速泛冰蓝！
                    vis.Body.color = m.HitFlashTimer > 0f
                        ? new Color(1f, 0.96f, 0.65f, 1f)
                        : (m.SlowTimer > 0f ? new Color(0.56f, 0.90f, 1f, 1f) : Color.white);

                    bool showHp = badgeInView && !m.MimicDisguised && (m.Kind != SeaMonsterKind.Piranha || m.Hp < m.MaxHp);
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
            var buoySp = UiKit.LoadArtSprite("Sprites/prop_overboard_buoy");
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
                        float scale = p.Tier >= 4 ? 1.42f : (p.Tier == 3 ? 1.24f : (p.Tier == 2 ? 1.10f : 1.0f));
                        rt.sizeDelta = new Vector2(22f * scale, 72f * scale);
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
                        rt.sizeDelta = new Vector2(44f, 44f);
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

            // 旋转水雷阵（最多 8 枚）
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

            // 战场秘宝浮箱
            var activeCrates = new HashSet<int>();
            if (sailing)
            {
                for (int i = 0; i < _sim.ModCrates.Count; i++)
                {
                    var cr = _sim.ModCrates[i];
                    if (!cr.Alive) continue;
                    activeCrates.Add(cr.Id);
                    if (!_crateVisuals.TryGetValue(cr.Id, out var rt))
                    {
                        rt = UiKit.CreateRect("Crate_" + cr.Id, _projectileLayer);
                        rt.sizeDelta = new Vector2(96f, 96f);
                        var aura = UiKit.CreateImage("A", rt, glintSp, new Color(1f, 0.84f, 0.32f, 0.92f));
                        aura.raycastTarget = false; aura.rectTransform.sizeDelta = new Vector2(138f, 138f);
                        var ic = UiKit.CreateImage("Ic", rt, buoySp, Color.white);
                        ic.raycastTarget = false; UiKit.Stretch(ic.rectTransform, 6f, 6f, 6f, 6f);
                        var pill = UiKit.CreateSkinPanel("P", rt, "UI/Studio/Pills/pill_gold", Color.white, true);
                        pill.raycastTarget = false; pill.rectTransform.sizeDelta = new Vector2(132f, 36f); pill.rectTransform.anchoredPosition = new Vector2(0f, 58f);
                        var pt = UiKit.CreateText("T", pill.transform, "大红浮箱", 24, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
                        UiKit.Stretch(pt.rectTransform, 4f, 2f, 4f, 2f);
                        _crateVisuals[cr.Id] = rt;
                    }
                    rt.anchoredPosition = new Vector2(cr.X, cr.Y + Mathf.Sin(Time.unscaledTime * 5.2f + cr.Id) * 5f);
                    var pTr = rt.Find("P");
                    if (pTr != null) pTr.gameObject.SetActive(VoyageSim.Dist(_sim.BoatX, _sim.BoatY, cr.X, cr.Y) >= 185f);
                }
            }
            var rmC = new List<int>();
            foreach (var kv in _crateVisuals)
                if (!activeCrates.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value.gameObject); rmC.Add(kv.Key); }
            for (int i = 0; i < rmC.Count; i++) _crateVisuals.Remove(rmC[i]);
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
                _livingOceanMat.SetFloat(PropStormIntensity, danger);
                _livingOceanMat.SetFloat(PropLightningFlash, flashVal);
            }

            if (_searchlightCone != null && _searchlightConeImg != null)
            {
                float coneW = Mathf.Lerp(430f, 290f, danger);
                float coneH = Mathf.Lerp(520f, 380f, danger);
                _searchlightCone.sizeDelta = new Vector2(coneW, coneH);
                _searchlightConeImg.color = Color.Lerp(new Color(1f, 0.95f, 0.74f, 0.80f), new Color(0.96f, 0.84f, 0.56f, 0.56f), danger);
            }

            if (_dynamicLightingMat != null && _seaViewport != null)
            {
                Rect vpRect = _seaViewport.rect;
                float vpW = Mathf.Max(360f, vpRect.width);
                float vpH = Mathf.Max(640f, vpRect.height);
                Vector2 rootPos = _worldRoot.anchoredPosition;
                Vector2 boatUv = new Vector2(0.5f + (_sim.BoatX + rootPos.x) / vpW, 0.5f + (_sim.BoatY + rootPos.y) / vpH);
                float headRad = _sim.BoatHeadingDeg * Mathf.Deg2Rad;
                float darkAlpha = _sim.Phase == VoyagePhase.Sailing ? Mathf.Lerp(0.06f, 0.68f, danger) : 0.24f;
                _dynamicLightingMat.SetFloat(PropDarknessAlpha, darkAlpha);
                _dynamicLightingMat.SetVector(PropBoatScreenUV, new Vector4(boatUv.x, boatUv.y, vpW / vpH, 1.0f));
                _dynamicLightingMat.SetVector(PropBoatDirAndRange, new Vector4(Mathf.Cos(headRad), Mathf.Sin(headRad), Mathf.Lerp(0.62f, 0.42f, danger), 0.74f));
                _dynamicLightingMat.SetVector(PropLighthouseUV, new Vector4(0.5f, 0.5f, 0.2f, 0f));
                _dynamicLightingMat.SetVector(PropMythicBeaconUV, new Vector4(0.5f, 0.5f, 0.2f, 0f));
                _dynamicLightingMat.SetVector(PropBossBeaconUV, new Vector4(0.5f, 0.5f, 0.2f, 0f));
                _dynamicLightingMat.SetFloat(PropLightningFlash, flashVal);
            }

            if (_stormRainImg != null)
            {
                float rainAlpha = danger < 0.35f ? 0f : Mathf.Clamp01((danger - 0.35f) / 0.60f) * 0.48f;
                if (_sim.Phase != VoyagePhase.Sailing) rainAlpha *= 0.25f;
                _stormRainImg.color = new Color(0.84f, 0.96f, 1f, rainAlpha);
                if (rainAlpha > 0.01f)
                {
                    _rainScrollX = (_rainScrollX + dt * 0.56f) % 1f;
                    _rainScrollY = (_rainScrollY + dt * 1.62f) % 1f;
                    _stormRainImg.uvRect = new Rect(_rainScrollX, _rainScrollY, 1.35f, 2.15f);
                }
            }

            // 风暴浪峰精灵
            if (danger >= 0.36f && _sim.Phase == VoyagePhase.Sailing)
            {
                _stormWaveSpawnAcc += dt * Mathf.Lerp(1.0f, 3.0f, danger);
                while (_stormWaveSpawnAcc >= 1f)
                {
                    _stormWaveSpawnAcc -= 1f;
                    for (int i = 0; i < _stormWavePool.Count; i++)
                    {
                        if (!_stormWavePool[i].Img.gameObject.activeSelf)
                        {
                            var sw = _stormWavePool[i];
                            sw.WorldPos = _camWorldPos + new Vector2(UnityEngine.Random.Range(-340f, 340f), UnityEngine.Random.Range(-380f, 420f));
                            sw.Vel = new Vector2(-58f, -34f);
                            sw.Age = 0f; sw.Life = 1.9f; sw.PeakAlpha = Mathf.Lerp(0.22f, 0.52f, danger);
                            sw.Rt.sizeDelta = new Vector2(180f, 180f);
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

        void RefreshTopHud()
        {
            if (_sim == null) return;
            bool sailing = _sim.Phase == VoyagePhase.Sailing;
            _battleHudRoot.SetActive(sailing);
            if (!sailing) return;

            float frac = Mathf.Clamp01(_sim.WaveTimeRemaining / Mathf.Max(1f, _sim.WaveDuration));
            _waveBarFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.02f, 0.99f, 1f - frac), 0.88f);
            _waveTimerText.text = $"第 {_sim.CurrentWave}/{VoyageSim.MaxWaves} 波 · {_sim.WaveTimeRemaining:0.0}s";
            _haulGoldText.text = $"¥{_sim.TotalHaulValue:N0}";
            _killCountText.text = $"斩 {_sim.MonstersKilled} 怪 · 币 {_sim.WaveCoins}";
            _deckPowerHudText.text = $"战力 {_sim.DeckPower.TotalFirepower}";

            bool showCombo = _sim.ComboCount >= 3;
            _comboPillBg.gameObject.SetActive(showCombo);
            if (showCombo)
                _comboText.text = _sim.IsComboFrenzy ? $"连斩 ×{_sim.ComboCount} · 火力狂热！" : $"连斩 ×{_sim.ComboCount}";

            // 主动技冷却
            float sCd = _sim.SonarCooldown;
            _sonarCdRing.fillAmount = sCd > 0f ? Mathf.Clamp01(sCd / Mathf.Max(0.1f, _sim.SonarCooldownMax)) : 0f;
            _sonarBtn.interactable = sCd <= 0f;
            _sonarBtnText.text = sCd > 0f ? $"{sCd:0.0}s" : "重击声呐";

            float tCd = _sim.TurboCooldown;
            _turboCdRing.fillAmount = tCd > 0f ? Mathf.Clamp01(tCd / VoyageSim.TurboCooldownMax) : 0f;
            _turboBtn.interactable = tCd <= 0f;
            _turboActiveGlow.gameObject.SetActive(_sim.TurboTimer > 0f);
            _turboBtnText.text = _sim.TurboTimer > 0f ? "狂撞中!" : (tCd > 0f ? $"{tCd:0.0}s" : "破浪撞角");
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
            float len = Mathf.Clamp(diff.magnitude, 72f, 360f);
            float h = Mathf.Clamp(len / 2.15f, 34f, 162f);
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
                float anchorX = Mathf.Clamp(0.5f + (worldX - _camWorldPos.x) / 900f, 0.20f, 0.84f);
                _lightningBoltRt.anchorMin = new Vector2(anchorX, 0.72f);
                _lightningBoltRt.anchorMax = new Vector2(anchorX, 0.72f);
                _lightningBoltRt.anchoredPosition = Vector2.zero;
                _lightningBoltImg.color = new Color(0.86f, 0.96f, 1f, 0.90f);
                _lightningBoltImg.gameObject.SetActive(true);
            }
            if (heavy) TriggerShake(0.16f, 7f);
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
            new Vector2(0f, 0f), new Vector2(-92f, 48f), new Vector2(92f, 48f), new Vector2(0f, 96f), new Vector2(-96f, -48f), new Vector2(96f, -48f),
        };

        void SpawnWorldFloatLabel(string text, Vector2 worldPos, Color col, int fontSize)
        {
            if (_sim != null && _sim.Phase != VoyagePhase.Sailing) return;
            // 严控世界空间飘字在视口内并自动避让所有活跃飘字与怪物血条，若密集连爆已满则自动节流避免叠字！
            Vector2 relCenter = worldPos - _camWorldPos;
            if (Mathf.Abs(relCenter.x) > 250f || relCenter.y < -420f || relCenter.y > 320f) return;

            Vector2 chosen = worldPos;
            bool foundFree = false;
            for (int oi = 0; oi < FloatOffsets.Length; oi++)
            {
                Vector2 cand = worldPos + FloatOffsets[oi];
                Vector2 cRel = cand - _camWorldPos;
                if (Mathf.Abs(cRel.x) > 265f || cRel.y < -440f || cRel.y > 330f) continue;

                bool clash = false;
                for (int i = 0; i < _floatLabelPool.Count; i++)
                {
                    var fl = _floatLabelPool[i];
                    if (!fl.Txt.gameObject.activeSelf) continue;
                    Vector2 p = fl.Rt.anchoredPosition;
                    if (Mathf.Abs(cand.x - p.x) < 195f && Mathf.Abs(cand.y - p.y) < 76f) { clash = true; break; }
                }
                if (!clash && _sim != null)
                {
                    for (int i = 0; i < _sim.Monsters.Count; i++)
                    {
                        var m = _sim.Monsters[i];
                        if (!m.Alive) continue;
                        float hpY = m.Y + (m.Kind >= SeaMonsterKind.KrakenBoss ? 126f : 76f);
                        if (Mathf.Abs(cand.x - m.X) < 175f && cand.y > hpY - 102f && cand.y < hpY + 62f) { clash = true; break; }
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
            slot.Age = 0f; slot.Life = 0.68f;
            slot.Txt.gameObject.SetActive(true);
        }

        void OnClickSonarPulse()
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            if (_sim.TryTriggerSonarPulse(out _, out _)) ProcessSimCombatEvents();
        }

        void OnClickTurboDash()
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            if (_sim.TryTriggerTurboDash())
            {
                AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.85f, 1.25f);
                PlatformService.VibrateLight();
            }
        }

        // 触控摇杆
        void AddTrigger(EventTrigger et, EventTriggerType type, Action<BaseEventData> cb)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(d => cb?.Invoke(d));
            et.triggers.Add(entry);
        }

        void OnSteerPointerDown(BaseEventData data)
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            var pd = data as PointerEventData;
            if (pd == null) return;
            _touchSteerActive = true;
            _touchOriginScreen = pd.position;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_seaViewport, pd.position, pd.pressEventCamera, out _touchOriginLocal);
            _steerInput = Vector2.zero;
            _joyBaseRt.anchoredPosition = _touchOriginLocal;
            _joyKnobRt.anchoredPosition = Vector2.zero;
            _joyBaseRt.gameObject.SetActive(true);
        }

        void OnSteerDrag(BaseEventData data)
        {
            if (!_touchSteerActive) return;
            var pd = data as PointerEventData;
            if (pd == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_seaViewport, pd.position, pd.pressEventCamera, out var curLocal);
            Vector2 delta = curLocal - _touchOriginLocal;
            float maxR = 88f;
            Vector2 clamped = delta.magnitude > maxR ? delta.normalized * maxR : delta;
            _joyKnobRt.anchoredPosition = clamped;
            _steerInput = clamped.magnitude > 8f ? clamped / maxR : Vector2.zero;
        }

        void OnSteerPointerUp(BaseEventData data)
        {
            _touchSteerActive = false;
            _steerInput = Vector2.zero;
            if (_joyBaseRt != null) _joyBaseRt.gameObject.SetActive(false);
        }
    }
}
