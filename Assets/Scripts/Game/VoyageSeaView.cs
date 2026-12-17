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
    /// 《暗潮摸金船》v7.0 【92% 全屏实景活海单指动作割草 × 动态暗夜探照光影 × 海面双选门与绿塔分岔撤离】（Partial 1/2）：
    /// - 彻底删除下半屏 46% 静态格子！全屏任意落指 1:1 相对增量丝滑直控摸金战船，零惯性零漂移、大拇指绝不遮挡船体；
    /// - 完整修复 Mat_DynamicLighting（BlueDiver/DynamicLighting）GPU 暗夜探照灯/绿灯塔/大红/巨妖动态光影，修复 sfx_coin 音效；
    /// - 严格伽利略同步：海面波涛、两翼群岛、秘宝沉船、双选武装门、绿光灯塔 1:1 锚定滚动；海怪只顺流前冲、永不倒游！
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

        // 100% 全屏实景活海视口
        RectTransform _seaViewport;
        RectTransform _worldRoot;
        RectTransform _oceanLayer;
        Image _oceanImg;
        Material _livingOceanMat;
        RectTransform _stormWaveLayer;
        RectTransform _wakeLayer;
        RectTransform _sceneryLayer;
        RectTransform _gateAndForkLayer;
        RectTransform _dangerLayer;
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

        // 主角战船 + 船尾贴身微血条
        RectTransform _boatPivot;
        RectTransform _boatVisual;
        Image _boatSpriteImg;
        RectTransform _searchlightCone;
        Image _searchlightConeImg;
        Image _sonarRingImg;
        RectTransform _boatHpRoot;
        Image _boatHpFill;
        Text _boatHpText;

        // 全屏 1:1 相对位移触控状态
        bool _dragActive;
        int _activePointerId = -999;
        Vector2 _lastDragLocal;

        // 世界实体视觉池
        readonly Dictionary<int, MonsterVisual> _monsterVisuals = new Dictionary<int, MonsterVisual>();
        readonly Dictionary<int, RectTransform> _projVisuals = new Dictionary<int, RectTransform>();
        readonly Dictionary<int, RectTransform> _enemyBulletVisuals = new Dictionary<int, RectTransform>();
        readonly Dictionary<int, DangerRingVisual> _dangerRingVisuals = new Dictionary<int, DangerRingVisual>();
        readonly Dictionary<int, RectTransform> _orbVisuals = new Dictionary<int, RectTransform>();
        readonly Dictionary<int, RectTransform> _gateVisuals = new Dictionary<int, RectTransform>();
        RectTransform _forkRoot;
        Text _forkLeftSubText;
        Text _forkRightSubText;
        int _activeForkId = -1;

        readonly List<Image> _orbitMineImgs = new List<Image>();
        readonly List<ChainArcFx> _chainArcPool = new List<ChainArcFx>();
        readonly List<WakeBubble> _wakePool = new List<WakeBubble>();
        readonly List<WorldBurstFx> _burstPool = new List<WorldBurstFx>();
        readonly List<WorldFloatLabel> _floatLabelPool = new List<WorldFloatLabel>();
        int _wakeCursor;
        float _wakeSpawnAcc;

        // 顶部极简透明悬浮 HUD（占屏 <= 7.5%，严格避让微信右上胶囊！）
        RectTransform _safeTopHud;
        Image _expBarFill;
        Text _levelBadgeText;
        Text _stageTitleText;
        Text _stageMultText;
        Image _stageBarFill;
        Text _haulGoldText;
        RectTransform _treasureBeltRt;
        int _lastTreasureBeltCount = -1;
        Image _bannerPillBg;
        Text _bannerText;
        Image _dreadVignette;

        // 右下角唯一透明声呐大招圆钮（底部常驻面板 = 0%！）
        RectTransform _sonarBtnRoot;
        Button _sonarBtn;
        Image _sonarCdMask;
        Text _sonarBtnText;

        // 震屏与状态同步
        float _shakeTimer;
        float _shakeAmp;
        VoyagePhase _lastSyncedPhase = VoyagePhase.Sailing;

        sealed class SceneryVisual
        {
            public RectTransform Root;
            public Image IslandBg;
            public Image SurfRing;
            public int LastVariant;
        }

        sealed class MonsterVisual
        {
            public RectTransform Root;
            public Image ChargeLaser;
            public Image MiasmaSwirl;
            public Image StunWave;
            public Image Body;
            public GameObject HpBarRoot;
            public Image HpFill;
            public Text HpText;
            public GameObject BossTagObj;
        }

        sealed class DangerRingVisual
        {
            public RectTransform Root;
            public Image OuterRing;
            public Image InnerFill;
        }

        sealed class ChainArcFx { public RectTransform Rt; public Image Img; public float Age; public float Life; }
        sealed class WakeBubble { public RectTransform Rt; public Image Img; public float Age; public float Life; public Vector2 WorldPos; }
        sealed class WorldBurstFx { public RectTransform Rt; public Image Img; public float Age; public float Life; public float StartScale; public float EndScale; public float RotSpeed; }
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

            // 1. 100% 全屏实景活海战场（底部零格盘、零遮挡！）
            _seaViewport = UiKit.CreateRect("SeaViewport", transform);
            UiKit.Stretch(_seaViewport);
            var seaBg = _seaViewport.gameObject.AddComponent<Image>();
            seaBg.color = new Color(0.018f, 0.068f, 0.110f, 1f);
            seaBg.raycastTarget = true; // 全屏任意位置单指按住 1:1 拖控战船！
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

            // GPU 无尽滚动活海（严格 1:1 锚定 _ScrollOffset.y！）
            _oceanLayer = UiKit.CreateRect("OceanSurface", _worldRoot);
            _oceanImg = _oceanLayer.gameObject.AddComponent<Image>();
            _oceanImg.sprite = UiKit.LoadArtSprite("Bg/bg_ocean_tile");
            _oceanImg.raycastTarget = false;
            float oceanW = 2400f;
            float oceanH = 2800f;
            _oceanLayer.sizeDelta = new Vector2(oceanW, oceanH);
            _oceanLayer.anchoredPosition = Vector2.zero;

            _livingOceanMat = CreateRuntimeShaderMaterial("Materials/Mat_LivingOcean", "BlueDiver/LivingOcean");
            if (_livingOceanMat != null)
            {
                _oceanImg.type = Image.Type.Simple;
                _oceanImg.color = Color.white;
                _oceanImg.material = _livingOceanMat;
                _livingOceanMat.SetVector(PropWorldOrigin, new Vector4(0f, 0f, oceanW, oceanH));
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
            for (int i = 0; i < 10; i++)
            {
                var wImg = UiKit.CreateImage("StormWave_" + i, _stormWaveLayer, waveCrestSp, new Color(0.84f, 0.96f, 1f, 0f));
                wImg.raycastTarget = false;
                wImg.preserveAspect = true;
                wImg.gameObject.SetActive(false);
                _stormWavePool.Add(new StormWaveNode { Rt = wImg.rectTransform, Img = wImg, Life = 2.0f });
            }

            _wakeLayer = UiKit.CreateRect("WakeLayer", _worldRoot);
            _sceneryLayer = UiKit.CreateRect("PassingSceneryLayer", _worldRoot);
            _gateAndForkLayer = UiKit.CreateRect("SeaGatesAndForkLayer", _worldRoot);
            _dangerLayer = UiKit.CreateRect("DangerTelegraphLayer", _worldRoot);
            _monsterLayer = UiKit.CreateRect("MonsterLayer", _worldRoot);
            _mineLayer = UiKit.CreateRect("OrbitMineLayer", _worldRoot);
            _projectileLayer = UiKit.CreateRect("ProjectileLayer", _worldRoot);
            _worldFxLayer = UiKit.CreateRect("WorldFxLayer", _worldRoot);

            var splashSp = UiKit.LoadArtSprite("Vfx/fx_splash");
            var beamSp = UiKit.LoadArtSprite("Vfx/fx_searchlight_beam");
            var sonarSp = UiKit.LoadArtSprite("Vfx/fx_sonar_wave");
            var vignetteSp = UiKit.LoadArtSprite("UI/ui_sea_vignette");

            for (int i = 0; i < 28; i++)
            {
                var wb = UiKit.CreateImage("Wake_" + i, _wakeLayer, splashSp, new Color(0.76f, 0.96f, 1f, 0f));
                wb.raycastTarget = false;
                wb.rectTransform.sizeDelta = new Vector2(48f, 48f);
                wb.gameObject.SetActive(false);
                _wakePool.Add(new WakeBubble { Rt = wb.rectTransform, Img = wb, Life = 0.65f });
            }

            var mineSp = UiKit.LoadArtSprite("Sprites/prop_naval_mine");
            for (int i = 0; i < 8; i++)
            {
                var mImg = UiKit.CreateImage("OrbitMine_" + i, _mineLayer, mineSp, Color.white);
                mImg.raycastTarget = false;
                mImg.preserveAspect = true;
                mImg.rectTransform.sizeDelta = new Vector2(58f, 58f);
                mImg.gameObject.SetActive(false);
                _orbitMineImgs.Add(mImg);
            }

            // 主角破浪战船 + 暖琥珀探照灯光锥 + 船尾贴身微血条
            _boatPivot = UiKit.CreateRect("BoatPivot", _worldRoot);
            _boatPivot.sizeDelta = new Vector2(158f, 206f);

            var beamImg = UiKit.CreateImage("SearchlightBeam", _boatPivot, beamSp, new Color(1f, 0.94f, 0.72f, 0.78f));
            beamImg.raycastTarget = false;
            _searchlightCone = beamImg.rectTransform;
            _searchlightConeImg = beamImg;
            _searchlightCone.pivot = new Vector2(0.5f, 0.08f);
            _searchlightCone.anchoredPosition = new Vector2(0f, 54f);
            _searchlightCone.sizeDelta = new Vector2(460f, 640f);

            _sonarRingImg = UiKit.CreateImage("SonarRing", _boatPivot, sonarSp, new Color(0.36f, 0.98f, 1f, 0f));
            _sonarRingImg.raycastTarget = false;
            _sonarRingImg.rectTransform.sizeDelta = new Vector2(180f, 180f);

            _boatVisual = UiKit.CreateRect("BoatVisual", _boatPivot);
            UiKit.Stretch(_boatVisual);
            _boatSpriteImg = UiKit.CreateImage("BoatSprite", _boatVisual, UiKit.LoadArtSprite("Sprites/boat_trawler"), Color.white);
            _boatSpriteImg.raycastTarget = false;
            _boatSpriteImg.preserveAspect = true;
            UiKit.Stretch(_boatSpriteImg.rectTransform, 6f, 10f, 6f, 10f);

            // 紧贴船尾正下方的紧凑清晰耐久条（视线永远不离开战船！）
            var hpTrack = UiKit.CreateSkinPanel("BoatHpBar", _worldFxLayer, "UI/ui_hp_frame_dark", Color.white, true);
            hpTrack.pixelsPerUnitMultiplier = 3.2f;
            hpTrack.raycastTarget = false;
            _boatHpRoot = hpTrack.rectTransform;
            _boatHpRoot.sizeDelta = new Vector2(126f, 28f);
            _boatHpFill = UiKit.CreateSkinPanel("Fill", hpTrack.transform, "UI/ui_hp_fill_hero", Color.white, true);
            _boatHpFill.pixelsPerUnitMultiplier = 2.6f;
            _boatHpFill.raycastTarget = false;
            _boatHpFill.rectTransform.SetAnchors(0.05f, 0.14f, 0.95f, 0.86f);
            _boatHpText = UiKit.CreateText("Txt", hpTrack.transform, "5/5", 22, UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_boatHpText.rectTransform, 4f, 0f, 4f, 0f);

            // 连锁电弧、爆破特效、受控反重叠飘字池
            var arcSp = UiKit.LoadArtSprite("Vfx/fx_chain_lightning");
            for (int i = 0; i < 18; i++)
            {
                var aImg = UiKit.CreateImage("ChainArc_" + i, _worldFxLayer, arcSp, new Color(0.66f, 0.96f, 1f, 0f));
                aImg.raycastTarget = false;
                aImg.rectTransform.pivot = new Vector2(0f, 0.5f);
                aImg.gameObject.SetActive(false);
                _chainArcPool.Add(new ChainArcFx { Rt = aImg.rectTransform, Img = aImg, Life = 0.24f });
            }
            for (int i = 0; i < 24; i++)
            {
                var bImg = UiKit.CreateImage("Burst_" + i, _worldFxLayer, splashSp, Color.white);
                bImg.raycastTarget = false;
                bImg.gameObject.SetActive(false);
                _burstPool.Add(new WorldBurstFx { Rt = bImg.rectTransform, Img = bImg });
            }
            for (int i = 0; i < 14; i++)
            {
                var flTxt = UiKit.CreateText("FloatDmg_" + i, _worldFxLayer, "", 28, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                flTxt.rectTransform.sizeDelta = new Vector2(260f, 48f);
                flTxt.gameObject.SetActive(false);
                _floatLabelPool.Add(new WorldFloatLabel { Rt = flTxt.rectTransform, Txt = flTxt });
            }

            // 修复！加载真实的 Materials/Mat_DynamicLighting (BlueDiver/DynamicLighting) 重燃深海暗夜探照灯光影！
            _dynamicLightingMat = CreateRuntimeShaderMaterial("Materials/Mat_DynamicLighting", "BlueDiver/DynamicLighting");
            if (_dynamicLightingMat != null)
            {
                _dynamicLightingOverlay = UiKit.CreateImage("DynamicSeaLighting", _seaViewport, null, Color.white);
                _dynamicLightingOverlay.raycastTarget = false;
                _dynamicLightingOverlay.material = _dynamicLightingMat;
                UiKit.Stretch(_dynamicLightingOverlay.rectTransform);
                _dynamicLightingMat.SetFloat(PropDarknessAlpha, 0.06f);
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
                _lightningBoltRt.sizeDelta = new Vector2(220f, 640f);
                _lightningBoltImg.gameObject.SetActive(false);
            }

            _dreadVignette = UiKit.CreateImage("LowHpVignette", _seaViewport, vignetteSp, new Color(0.88f, 0.10f, 0.10f, 0f));
            _dreadVignette.raycastTarget = false;
            UiKit.Stretch(_dreadVignette.rectTransform);

            // 2. 顶部极简透明悬浮 HUD + 右下角单枚声呐大招钮 + 暂停进化/满舱/复活弹窗
            BuildMinimalTopHud();
            BuildSingleThumbSonarButton();
            BuildPausedOverlays();

            ApplySafeAreaLayout();
            PortraitViewport.SafeAreaChanged += ApplySafeAreaLayout;
        }

        void BuildMinimalTopHud()
        {
            _safeTopHud = UiKit.CreateRect("SafeTopHud", transform);

            // 极顶细霓虹金经验条（直观制造“下一秒升级进化”的期待感！）
            var expTrack = UiKit.CreateSkinPanel("ExpTrack", _safeTopHud, "UI/ui_hp_frame_dark", Color.white, true);
            expTrack.pixelsPerUnitMultiplier = 3.8f;
            expTrack.raycastTarget = false;
            expTrack.rectTransform.SetAnchors(0.115f, 0.78f, 0.978f, 0.98f);
            _expBarFill = UiKit.CreateSkinPanel("Fill", expTrack.transform, "UI/ui_bar_fill_gold", Color.white, true);
            _expBarFill.raycastTarget = false;
            _expBarFill.rectTransform.SetAnchors(0.01f, 0.14f, 0.15f, 0.86f);

            var lvPill = UiKit.CreateSkinPanel("LvPill", _safeTopHud, "UI/Studio/Pills/pill_gold", Color.white, true);
            lvPill.raycastTarget = false;
            lvPill.rectTransform.SetAnchors(0.022f, 0.75f, 0.110f, 1.00f);
            _levelBadgeText = UiKit.CreateText("Txt", lvPill.transform, "Lv.1", 22, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            UiKit.Stretch(_levelBadgeText.rectTransform, 2f, 0f, 2f, 0f);

            // 左铭板：海区名 + 倍率 + 距灯塔/巨妖王进度条
            var leftPlate = UiKit.CreateSkinPanel("StagePlate", _safeTopHud, "UI/ui_hud_dark_plate", new Color(1f, 1f, 1f, 0.92f), true);
            leftPlate.raycastTarget = false;
            leftPlate.rectTransform.SetAnchors(0.022f, 0.04f, 0.515f, 0.72f);

            _stageTitleText = UiKit.CreateText("Title", leftPlate.transform, "澄澈浅礁 · 1/3", 24,
                UiKit.BrightIvory, TextAnchor.MiddleLeft, true, true);
            _stageTitleText.rectTransform.SetAnchors(0.045f, 0.42f, 0.73f, 0.92f);

            var multPill = UiKit.CreateSkinPanel("MultPill", leftPlate.transform, "UI/Studio/Pills/pill_crimson", Color.white, true);
            multPill.raycastTarget = false;
            multPill.rectTransform.SetAnchors(0.74f, 0.44f, 0.965f, 0.90f);
            _stageMultText = UiKit.CreateText("Val", multPill.transform, "×1.0", 22, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_stageMultText.rectTransform, 2f, 0f, 2f, 0f);

            var sTrack = UiKit.CreateSkinPanel("StageTrack", leftPlate.transform, "UI/ui_hp_frame_dark", Color.white, true);
            sTrack.pixelsPerUnitMultiplier = 3.4f;
            sTrack.raycastTarget = false;
            sTrack.rectTransform.SetAnchors(0.045f, 0.12f, 0.96f, 0.36f);
            _stageBarFill = UiKit.CreateSkinPanel("Fill", sTrack.transform, "UI/ui_bar_fill_cyan", Color.white, true);
            _stageBarFill.raycastTarget = false;
            _stageBarFill.rectTransform.SetAnchors(0.02f, 0.14f, 0.15f, 0.86f);

            // 右铭板：本局实时身价（财富暴涨第一锚点！）+ 已携秘宝紧凑小图标行
            var rightPlate = UiKit.CreateSkinPanel("HaulPlate", _safeTopHud, "UI/ui_hud_dark_plate", new Color(1f, 1f, 1f, 0.92f), true);
            rightPlate.raycastTarget = false;
            rightPlate.rectTransform.SetAnchors(0.530f, 0.04f, 0.978f, 0.72f);

            var coinIc = UiKit.CreateImage("CoinIc", rightPlate.transform, UiKit.LoadArtSprite("UI/Icons/icon_coin"));
            coinIc.raycastTarget = false;
            coinIc.preserveAspect = true;
            coinIc.rectTransform.SetAnchors(0.04f, 0.20f, 0.20f, 0.80f);

            _haulGoldText = UiKit.CreateText("Gold", rightPlate.transform, "¥0", 30,
                UiKit.BrightGold, TextAnchor.MiddleLeft, true, true);
            _haulGoldText.rectTransform.SetAnchors(0.22f, 0.14f, 0.96f, 0.86f);

            // 紧凑透明战利品迷你徽标排（悬浮于右铭板正下方，仅占 ~48px 高，零阻塞海面！）
            _treasureBeltRt = UiKit.CreateRect("TreasureBelt", transform);

            // 动态事件横幅（仅高光瞬间短暂亮出，平时隐身）
            _bannerPillBg = UiKit.CreateSkinPanel("EventBanner", transform, "UI/Studio/Pills/pill_obsidian", new Color(1f, 1f, 1f, 0.90f), true);
            _bannerPillBg.raycastTarget = false;
            _bannerText = UiKit.CreateText("Txt", _bannerPillBg.transform, "", 24, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_bannerText.rectTransform, 14f, 2f, 14f, 2f);
            _bannerPillBg.gameObject.SetActive(false);
        }

        void BuildSingleThumbSonarButton()
        {
            _sonarBtnRoot = UiKit.CreateRect("SonarThumbBtn", transform);
            _sonarBtnRoot.anchorMin = new Vector2(0.88f, 0.085f);
            _sonarBtnRoot.anchorMax = new Vector2(0.88f, 0.085f);
            _sonarBtnRoot.sizeDelta = new Vector2(138f, 138f);

            var bg = UiKit.CreateImage("Medallion", _sonarBtnRoot, UiKit.LoadArtSprite("UI/ui_wheel_cyan"), new Color(1f, 1f, 1f, 0.92f));
            UiKit.Stretch(bg.rectTransform);
            _sonarBtn = _sonarBtnRoot.gameObject.AddComponent<Button>();
            _sonarBtn.targetGraphic = bg;
            _sonarBtn.onClick.AddListener(OnClickSonarPulse);

            var ic = UiKit.CreateImage("Icon", _sonarBtnRoot, UiKit.LoadArtSprite("UI/skill_sonar"), Color.white);
            ic.raycastTarget = false;
            ic.preserveAspect = true;
            ic.rectTransform.SetAnchors(0.22f, 0.26f, 0.78f, 0.84f);

            _sonarCdMask = UiKit.CreateImage("CdMask", _sonarBtnRoot, UiKit.CircleSprite, new Color(0.02f, 0.05f, 0.09f, 0.72f));
            _sonarCdMask.raycastTarget = false;
            _sonarCdMask.type = Image.Type.Filled;
            _sonarCdMask.fillMethod = Image.FillMethod.Radial360;
            _sonarCdMask.fillOrigin = (int)Image.Origin360.Top;
            _sonarCdMask.fillClockwise = false;
            _sonarCdMask.fillAmount = 0f;
            UiKit.Stretch(_sonarCdMask.rectTransform, 10f, 10f, 10f, 10f);

            var tagPill = UiKit.CreateSkinPanel("Tag", _sonarBtnRoot, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            tagPill.raycastTarget = false;
            tagPill.rectTransform.sizeDelta = new Vector2(132f, 36f);
            tagPill.rectTransform.anchoredPosition = new Vector2(0f, -66f);
            _sonarBtnText = UiKit.CreateText("Txt", tagPill.transform, "清屏声呐", 22, UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_sonarBtnText.rectTransform, 4f, 0f, 4f, 0f);
        }

        void ApplySafeAreaLayout()
        {
            if (_safeTopHud == null) return;
            float topFrac = Mathf.Clamp(PortraitViewport.TopSafeDesignPx / PortraitViewport.DesignH, 0.024f, 0.112f);
            float botFrac = Mathf.Clamp(PortraitViewport.BottomSafeDesignPx / PortraitViewport.DesignH, 0.010f, 0.036f);

            float hudH = 0.088f;
            float hudBottom = 1f - topFrac - hudH;
            _safeTopHud.SetAnchors(0f, hudBottom, 1f, 1f - topFrac);

            if (_treasureBeltRt != null)
                _treasureBeltRt.SetAnchors(0.530f, hudBottom - 0.036f, 0.978f, hudBottom - 0.004f);
            if (_bannerPillBg != null)
                _bannerPillBg.rectTransform.SetAnchors(0.08f, hudBottom - 0.086f, 0.92f, hudBottom - 0.046f);
            if (_sonarBtnRoot != null)
            {
                float yAnchor = 0.078f + botFrac;
                _sonarBtnRoot.anchorMin = new Vector2(0.875f, yAnchor);
                _sonarBtnRoot.anchorMax = new Vector2(0.875f, yAnchor);
                _sonarBtnRoot.anchoredPosition = Vector2.zero;
            }
        }

        void OnDestroy()
        {
            PortraitViewport.SafeAreaChanged -= ApplySafeAreaLayout;
            if (_livingOceanMat != null) Destroy(_livingOceanMat);
            if (_dynamicLightingMat != null) Destroy(_dynamicLightingMat);
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
            if (!visible) _dragActive = false;
        }

        public void BeginVoyage(PlayerProgress progress)
        {
            _sim = new VoyageSim(progress);
            _smoothedDanger = _sim.SeaDangerLevel;
            _lightningFlashTimer = 0f;
            _stormWaveSpawnAcc = 0f;
            _dragActive = false;
            _activePointerId = -999;
            _lastTreasureBeltCount = -1;
            _activeForkId = -1;
            for (int i = 0; i < _stormWavePool.Count; i++) _stormWavePool[i].Img.gameObject.SetActive(false);
            if (_lightningBoltImg != null) _lightningBoltImg.gameObject.SetActive(false);

            ClearWorldEntities();
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
            UpdateWorldVisuals(0.016f);
            RefreshMinimalHud();
        }

        public void TriggerShowcaseLightning(float flashRatio = 0.45f)
        {
            _lightningPeakDuration = 0.36f;
            _lightningFlashTimer = _lightningPeakDuration * Mathf.Clamp01(flashRatio);
            if (_lightningBoltImg != null)
            {
                _lightningBoltRt.anchorMin = new Vector2(0.78f, 0.72f);
                _lightningBoltRt.anchorMax = new Vector2(0.78f, 0.72f);
                _lightningBoltRt.anchoredPosition = Vector2.zero;
                _lightningBoltImg.color = new Color(0.84f, 0.96f, 1f, Mathf.Clamp01(flashRatio * 1.45f));
                _lightningBoltImg.gameObject.SetActive(true);
            }
        }

        void ClearWorldEntities()
        {
            for (int i = _sceneryLayer.childCount - 1; i >= 0; i--) Destroy(_sceneryLayer.GetChild(i).gameObject);
            for (int i = _gateAndForkLayer.childCount - 1; i >= 0; i--) Destroy(_gateAndForkLayer.GetChild(i).gameObject);
            for (int i = _dangerLayer.childCount - 1; i >= 0; i--) Destroy(_dangerLayer.GetChild(i).gameObject);
            for (int i = _monsterLayer.childCount - 1; i >= 0; i--) Destroy(_monsterLayer.GetChild(i).gameObject);
            for (int i = _projectileLayer.childCount - 1; i >= 0; i--) Destroy(_projectileLayer.GetChild(i).gameObject);
            _sceneryVisuals.Clear();
            _gateVisuals.Clear();
            _forkRoot = null;
            _activeForkId = -1;
            _dangerRingVisuals.Clear();
            _monsterVisuals.Clear();
            _projVisuals.Clear();
            _enemyBulletVisuals.Clear();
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

            if (_sim.Phase == VoyagePhase.Sailing)
            {
                // 桌面/模拟器键盘直控兼容（手机端全屏单指 1:1 相对拖控！）
                float kx = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float ky = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                if (kx != 0f || ky != 0f)
                {
                    Vector2 kdir = new Vector2(kx, ky).normalized;
                    _sim.ApplyDirectBoatDelta(kdir.x * 620f * dt, kdir.y * 560f * dt);
                }
                if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Space)) OnClickSonarPulse();
            }

            _sim.Step(dt, out bool hitTaken, out _);
            ProcessSimCombatEvents();

            if (hitTaken)
            {
                TriggerShake(0.24f, 12f);
                AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.88f);
                PlatformService.VibrateMedium();
                float sideOff = _sim.BoatX > 160f ? -128f : 128f;
                SpawnWorldFloatLabel("船体 -1", new Vector2(_sim.BoatX + sideOff, _sim.BoatY - 10f), new Color(1f, 0.94f, 0.92f), 30);
            }

            if (_sim.Phase != _lastSyncedPhase)
            {
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
                if (_sim.Phase == VoyagePhase.Extracted)
                {
                    AudioManager.Instance?.PlaySfx("sfx_foghorn_extract", 0.96f);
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
            RefreshMinimalHud();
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
                        AudioManager.Instance?.PlaySfx("sfx_click", 0.30f, 1.38f, 0.08f);
                        SpawnWorldBurst("Vfx/fx_muzzle_flash", new Vector2(ev.X, ev.Y), ev.Value >= 3 ? 98f : 74f,
                            ev.Value >= 4 ? new Color(1f, 0.38f, 0.28f, 0.96f) : new Color(1f, 0.88f, 0.42f, 0.95f), 0.12f, 0.65f, 1.25f, 0f);
                        break;
                    case SimEventKind.MonsterHit:
                        AudioManager.Instance?.PlaySfx("sfx_fish_hit", ev.IsCrit ? 0.56f : 0.32f, ev.IsCrit ? 1.20f : 0.98f, 0.06f);
                        SpawnWorldBurst("Vfx/fx_hit_impact", new Vector2(ev.X, ev.Y), ev.IsCrit ? 104f : 72f,
                            ev.IsCrit ? new Color(1f, 0.90f, 0.38f, 0.98f) : new Color(0.55f, 0.96f, 1f, 0.92f), 0.18f, 0.55f, 1.26f, 110f);
                        bool killedHere = false;
                        for (int k = 0; k < killedPositions.Count; k++)
                            if ((killedPositions[k] - new Vector2(ev.X, ev.Y)).sqrMagnitude < 4800f) { killedHere = true; break; }
                        if (!killedHere && ev.IsCrit)
                            SpawnWorldFloatLabel($"-{ev.Value}!", new Vector2(ev.X, ev.Y + 24f), UiKit.BrightGold, 28);
                        break;
                    case SimEventKind.MonsterKilled:
                        AudioManager.Instance?.PlaySfx(ev.IsCrit ? "sfx_crit_burst" : "sfx_fish_catch", ev.IsCrit ? 0.92f : 0.62f, 1f, 0.05f);
                        if (ev.IsCrit) { VfxOverlay.Instance?.TriggerHitStop(0.055f); TriggerShake(0.28f, 14f); }
                        else TriggerShake(0.05f, 4f);
                        SpawnWorldBurst("Vfx/fx_hit_impact", new Vector2(ev.X, ev.Y), ev.IsCrit ? 240f : 132f,
                            ev.IsCrit ? new Color(1f, 0.86f, 0.30f, 1f) : new Color(0.42f, 0.98f, 1f, 0.96f), 0.32f, 0.45f, 1.42f, 90f);
                        SpawnWorldFloatLabel(ev.IsCrit ? $"大爆 +¥{ev.Value:N0}!" : $"+¥{ev.Value}", new Vector2(ev.X, ev.Y + 34f),
                            UiKit.BrightGold, ev.IsCrit ? 32 : 25);
                        break;
                    case SimEventKind.ChainLightningArc:
                        AudioManager.Instance?.PlaySfx("sfx_crit_burst", 0.34f, 1.52f, 0.06f);
                        SpawnChainLightningArc(new Vector2(ev.X, ev.Y), new Vector2(ev.AuxX, ev.AuxY), ev.IsCrit);
                        break;
                    case SimEventKind.SuperconductBlast:
                        AudioManager.Instance?.PlaySfx("sfx_crit_burst", 0.68f, 1.32f);
                        TriggerShake(0.12f, 7f);
                        SpawnWorldBurst("Vfx/fx_electric_ring", new Vector2(ev.X, ev.Y), 220f, new Color(0.45f, 0.96f, 1f, 0.98f), 0.30f, 0.40f, 1.45f, 130f);
                        break;
                    case SimEventKind.FrostNovaBlast:
                        AudioManager.Instance?.PlaySfx("sfx_dive_splash", 0.56f, 1.35f);
                        SpawnWorldBurst("Vfx/fx_sonar_wave", new Vector2(ev.X, ev.Y), ev.Value * 1.45f, new Color(0.52f, 0.94f, 1f, 0.86f), 0.42f, 0.35f, 1.18f, 45f);
                        break;
                    case SimEventKind.MineExploded:
                        AudioManager.Instance?.PlaySfx("sfx_crit_burst", 0.64f, 0.88f, 0.06f);
                        TriggerShake(0.12f, 7f);
                        SpawnWorldBurst("Vfx/fx_mine_explosion", new Vector2(ev.X, ev.Y), 196f, Color.white, 0.30f, 0.42f, 1.40f, 75f);
                        break;
                    case SimEventKind.SonarBlast:
                        AudioManager.Instance?.PlaySfx("sfx_sonar_ping", 0.96f);
                        TriggerShake(0.22f, 12f);
                        SpawnWorldBurst("Vfx/fx_sonar_wave", new Vector2(ev.X, ev.Y), 680f, new Color(0.36f, 0.98f, 1f, 0.94f), 0.46f, 0.25f, 1.40f, 55f);
                        break;
                    case SimEventKind.BossBreached:
                    case SimEventKind.BossSlain:
                        AudioManager.Instance?.PlaySfx(ev.Kind == SimEventKind.BossSlain ? "sfx_fanfare" : "sfx_shark_roar", 0.98f);
                        TriggerShake(0.38f, 18f);
                        break;
                    case SimEventKind.LightningStrike:
                        TriggerStormLightningVisual(ev.X, ev.Value >= 2);
                        break;
                    case SimEventKind.TreasurePicked:
                        AudioManager.Instance?.PlaySfx(ev.IsCrit ? "sfx_winch_crit" : "sfx_chest_open", 0.95f);
                        PlatformService.VibrateMedium();
                        SpawnWorldBurst("Vfx/fx_starburst", new Vector2(ev.X, ev.Y), 280f,
                            ev.IsCrit ? new Color(1f, 0.42f, 0.28f, 0.98f) : UiKit.BrightGold, 0.52f, 0.35f, 1.45f, 95f);
                        _lastTreasureBeltCount = -1;
                        break;
                    case SimEventKind.GatePassed:
                    case SimEventKind.StageEntered:
                    case SimEventKind.LevelUpReady:
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.94f);
                        PlatformService.VibrateMedium();
                        SpawnWorldBurst("Vfx/fx_starburst", new Vector2(ev.X, ev.Y), 260f, UiKit.BrightJade, 0.44f, 0.35f, 1.38f, 80f);
                        break;
                    case SimEventKind.CoinCollected:
                        // 修复！调用 AudioManager 真实存在的 sfx_coin（带音高连击阶梯！）
                        AudioManager.Instance?.PlayCoinCombo(0.46f);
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
                shakeOff = UnityEngine.Random.insideUnitCircle * (_shakeAmp * (_shakeTimer / 0.28f));
            }
            _worldRoot.anchoredPosition = shakeOff;

            SyncPassingSceneryVisuals(now);
            SyncSeaGatesAndForkVisuals(now);

            // 主角战船 1:1 位置 + 压浪假倾角（±18°）
            _boatPivot.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY);
            _boatPivot.localRotation = Quaternion.Euler(0f, 0f, _sim.BoatBankDeg);

            if (_boatVisual != null)
            {
                float d = _smoothedDanger;
                float heave = Mathf.Sin(now * (2.8f + d * 2.4f)) * (0.016f + d * 0.032f);
                _boatVisual.localScale = new Vector3(1f + heave * 0.5f, 1f - heave * 0.4f, 1f);
            }
            if (_boatSpriteImg != null)
            {
                _boatSpriteImg.color = _sim.InvulnTimer > 0f
                    ? new Color(1f, 0.96f, 0.74f, (Mathf.Sin(now * 28f) > 0f ? 1f : 0.45f))
                    : (_sim.IsComboFrenzy ? new Color(1f, 0.95f, 0.74f, 1f) : Color.white);
            }

            // 贴身船尾耐久血条
            if (_boatHpRoot != null)
            {
                _boatHpRoot.anchoredPosition = new Vector2(_sim.BoatX, _sim.BoatY - 98f);
                float hpRatio = Mathf.Clamp01(_sim.HullHp / (float)Mathf.Max(1, _sim.MaxHullHp));
                _boatHpFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.06f, 0.95f, Mathf.Max(0.06f, hpRatio)), 0.86f);
                _boatHpFill.color = hpRatio > 0.55f ? Color.white : (hpRatio > 0.30f ? new Color(1f, 0.84f, 0.26f, 1f) : new Color(1f, 0.28f, 0.24f, 1f));
                _boatHpText.text = $"{_sim.HullHp}/{_sim.MaxHullHp}";
            }

            // 尾浪泡沫严格按 OceanScrollSpeed 向南拉长！
            if (_sim.Phase == VoyagePhase.Sailing)
            {
                _wakeSpawnAcc += dt * 15f;
                while (_wakeSpawnAcc >= 1f)
                {
                    _wakeSpawnAcc -= 1f;
                    var wb = _wakePool[_wakeCursor];
                    _wakeCursor = (_wakeCursor + 1) % _wakePool.Count;
                    wb.WorldPos = new Vector2(_sim.BoatX + UnityEngine.Random.Range(-18f, 18f), _sim.BoatY - 68f);
                    wb.Age = 0f;
                    wb.Life = 0.62f;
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
                wb.WorldPos.y -= _sim.OceanScrollSpeed * dt;
                wb.Rt.anchoredPosition = wb.WorldPos;
                wb.Rt.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.85f, u);
                wb.Img.color = new Color(0.76f, 0.96f, 1f, (1f - u) * 0.46f);
            }

            // 特效池推进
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
                fl.Rt.anchoredPosition = fl.StartWorldPos + new Vector2(0f, u * 48f);
                var c = fl.BaseColor; c.a = u < 0.65f ? 1f : (1f - (u - 0.65f) / 0.35f); fl.Txt.color = c;
            }

            SyncMonstersVisuals();
            SyncProjectilesBulletsAndOrbs();
            UpdateLivingSeaAndLighting(dt);
        }

        void SyncPassingSceneryVisuals(float now)
        {
            string[] islandPaths = { "Sprites/island_archipelago_a", "Sprites/island_archipelago_b", "Sprites/island_archipelago_c", "Sprites/island_archipelago_d" };
            var surfSp = UiKit.LoadArtSprite("Vfx/fx_reef_surf_ring");

            for (int i = 0; i < _sim.Scenery.Count; i++)
            {
                var sc = _sim.Scenery[i];
                if (!_sceneryVisuals.TryGetValue(sc.Id, out var vis))
                {
                    var rt = UiKit.CreateRect("EnvScenery_" + sc.Id, _sceneryLayer);
                    rt.sizeDelta = new Vector2(sc.Size, sc.Size);
                    Image surf = null;
                    if (surfSp != null)
                    {
                        surf = UiKit.CreateImage("Surf", rt, surfSp, new Color(0.78f, 0.96f, 1f, 0.42f));
                        surf.raycastTarget = false;
                        surf.rectTransform.sizeDelta = new Vector2(sc.Size * 1.48f, sc.Size * 1.36f);
                    }
                    int v = Mathf.Clamp(sc.Variant, 0, islandPaths.Length - 1);
                    var bg = UiKit.CreateImage("EnvIslandBg", rt, UiKit.LoadArtSprite(islandPaths[v]), new Color(0.92f, 0.96f, 0.98f, 0.95f));
                    bg.raycastTarget = false;
                    bg.preserveAspect = true;
                    UiKit.Stretch(bg.rectTransform);
                    vis = new SceneryVisual { Root = rt, IslandBg = bg, SurfRing = surf, LastVariant = v };
                    _sceneryVisuals[sc.Id] = vis;
                }
                int curV = Mathf.Clamp(sc.Variant, 0, islandPaths.Length - 1);
                if (vis.LastVariant != curV) { vis.LastVariant = curV; vis.IslandBg.sprite = UiKit.LoadArtSprite(islandPaths[curV]); }
                vis.Root.anchoredPosition = new Vector2(sc.X, sc.Y);
                vis.IslandBg.rectTransform.localScale = new Vector3(sc.FlipX ? -1f : 1f, 1f, 1f);
                if (vis.SurfRing != null) vis.SurfRing.rectTransform.localScale = Vector3.one * (0.96f + 0.06f * Mathf.Sin(now * 2.1f + sc.Id));
            }
        }

        void SyncSeaGatesAndForkVisuals(float now)
        {
            // 1) 海面双选武装浮标门（开船直撞即可生效，零弹窗！）
            var activeGates = new HashSet<int>();
            for (int i = 0; i < _sim.SeaGates.Count; i++)
            {
                var g = _sim.SeaGates[i];
                if (g.Consumed) continue;
                activeGates.Add(g.Id);
                if (!_gateVisuals.TryGetValue(g.Id, out var rt))
                {
                    string skin = g.Buff == SeaGateBuffKind.BonusTreasure ? "UI/Studio/Pills/pill_gold"
                        : (g.Buff == SeaGateBuffKind.HealAndMagnet ? "UI/Studio/Pills/pill_jade" : "UI/Studio/Pills/pill_azure");
                    Color txtCol = g.Buff == SeaGateBuffKind.BonusTreasure ? UiKit.InkDark : UiKit.BrightIvory;
                    var img = UiKit.CreateSkinPanel("SeaGate_" + g.Id, _gateAndForkLayer, skin, new Color(1f, 1f, 1f, 0.92f), true);
                    img.raycastTarget = false;
                    rt = img.rectTransform;
                    rt.sizeDelta = new Vector2(g.HalfWidth * 1.92f, 84f);

                    var txt = UiKit.CreateText("Txt", rt, g.Label, 26, txtCol, TextAnchor.MiddleCenter, true, txtCol == UiKit.BrightIvory);
                    UiKit.Stretch(txt.rectTransform, 12f, 6f, 12f, 6f);
                    _gateVisuals[g.Id] = rt;
                }
                rt.anchoredPosition = new Vector2(g.X, g.Y);
                rt.gameObject.SetActive(g.Y < 560f && g.Y > -920f);
            }
            var rmG = new List<int>();
            foreach (var kv in _gateVisuals)
                if (!activeGates.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value.gameObject); rmG.Add(kv.Key); }
            for (int i = 0; i < rmG.Count; i++) _gateVisuals.Remove(rmG[i]);

            // 2) 实体海面分岔门（左：救赎绿光灯塔稳赚返航 vs 右：猩红风暴赌命深潜！）
            var fork = _sim.ActiveFork;
            if (fork == null || fork.Resolved)
            {
                if (_forkRoot != null) _forkRoot.gameObject.SetActive(false);
                return;
            }
            if (_forkRoot == null || _activeForkId != fork.Id)
            {
                if (_forkRoot != null) Destroy(_forkRoot.gameObject);
                _activeForkId = fork.Id;
                _forkRoot = UiKit.CreateRect("ExtractionFork_" + fork.Id, _gateAndForkLayer);
                _forkRoot.sizeDelta = new Vector2(960f, 320f);

                // 左航道：救赎绿光灯塔
                var leftNode = UiKit.CreateRect("LeftLighthouse", _forkRoot);
                leftNode.anchoredPosition = new Vector2(fork.LeftX, 0f);
                leftNode.sizeDelta = new Vector2(360f, 260f);
                var lHalo = UiKit.CreateImage("Halo", leftNode, UiKit.LoadArtSprite("Vfx/fx_sonar_wave"), new Color(0.28f, 1f, 0.72f, 0.82f));
                lHalo.raycastTarget = false; lHalo.rectTransform.sizeDelta = new Vector2(280f, 280f);
                var lTower = UiKit.CreateImage("EnvLighthouse", leftNode, UiKit.LoadArtSprite("Sprites/sea_lighthouse"), Color.white);
                lTower.raycastTarget = false; lTower.preserveAspect = true; lTower.rectTransform.sizeDelta = new Vector2(180f, 200f);
                var lPill = UiKit.CreateSkinPanel("Pill", leftNode, "UI/Studio/Pills/pill_jade", Color.white, true);
                lPill.raycastTarget = false; lPill.rectTransform.sizeDelta = new Vector2(340f, 64f); lPill.rectTransform.anchoredPosition = new Vector2(0f, -124f);
                _forkLeftSubText = UiKit.CreateText("Txt", lPill.transform, "左转安全返航", 24, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                UiKit.Stretch(_forkLeftSubText.rectTransform, 8f, 2f, 8f, 2f);

                // 右航道：猩红风暴深潜
                var rightNode = UiKit.CreateRect("RightStorm", _forkRoot);
                rightNode.anchoredPosition = new Vector2(fork.RightX, 0f);
                rightNode.sizeDelta = new Vector2(360f, 260f);
                var rSwirl = UiKit.CreateImage("Swirl", rightNode, UiKit.LoadArtSprite("Vfx/fx_maelstrom_pull"), new Color(1f, 0.30f, 0.24f, 0.90f));
                rSwirl.raycastTarget = false; rSwirl.rectTransform.sizeDelta = new Vector2(260f, 260f);
                var rPill = UiKit.CreateSkinPanel("Pill", rightNode, "UI/Studio/Pills/pill_crimson", Color.white, true);
                rPill.raycastTarget = false; rPill.rectTransform.sizeDelta = new Vector2(340f, 64f); rPill.rectTransform.anchoredPosition = new Vector2(0f, -124f);
                _forkRightSubText = UiKit.CreateText("Txt", rPill.transform, $"右转深潜 ×{fork.NextStageMultiplier:0.0}", 24, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                UiKit.Stretch(_forkRightSubText.rectTransform, 8f, 2f, 8f, 2f);
            }

            _forkRoot.gameObject.SetActive(true);
            _forkRoot.anchoredPosition = new Vector2(0f, fork.Y);
            if (_forkLeftSubText != null) _forkLeftSubText.text = $"左转返航 · 稳赚 ¥{_sim.ComputeProjectedCashOutGold():N0}";
            if (_forkRightSubText != null) _forkRightSubText.text = $"右转赌命深潜 · ×{fork.NextStageMultiplier:0.0}!";
        }

        void SyncMonstersVisuals()
        {
            var miasmaSp = UiKit.LoadArtSprite("Vfx/fx_kraken_miasma");
            var sonarSp = UiKit.LoadArtSprite("Vfx/fx_sonar_wave");
            var activeIds = new HashSet<int>();

            for (int i = 0; i < _sim.Monsters.Count; i++)
            {
                var m = _sim.Monsters[i];
                if (!m.Alive) continue;
                activeIds.Add(m.Id);

                if (!_monsterVisuals.TryGetValue(m.Id, out var vis))
                {
                    var root = UiKit.CreateRect("Mob_" + m.Id, _monsterLayer);
                    bool isBoss = m.Kind == SeaMonsterKind.KrakenBoss;
                    bool isGalleon = m.Kind == SeaMonsterKind.GhostGalleon;
                    bool isWreck = m.Kind == SeaMonsterKind.TreasureWreck;
                    bool isShark = m.Kind == SeaMonsterKind.SawShark;
                    bool isElite = isBoss || isGalleon || isWreck;

                    root.sizeDelta = isBoss ? new Vector2(260f, 260f)
                        : (isGalleon ? new Vector2(210f, 240f)
                        : (isWreck ? new Vector2(180f, 165f)
                        : (isShark ? new Vector2(140f, 165f) : new Vector2(96f, 118f))));

                    // 锯齿鲨 0.65s 猩红冲锋预警激光线！
                    Image laser = null;
                    if (isShark)
                    {
                        laser = UiKit.CreateImage("ChargeLaser", root, UiKit.RoundedSprite, new Color(1f, 0.22f, 0.18f, 0.65f));
                        laser.raycastTarget = false;
                        laser.rectTransform.pivot = new Vector2(0.5f, 1f);
                        laser.rectTransform.anchoredPosition = new Vector2(0f, -60f);
                        laser.rectTransform.sizeDelta = new Vector2(18f, 920f);
                        laser.gameObject.SetActive(false);
                    }

                    Image miasma = null;
                    if (isElite)
                    {
                        var auraSp = isBoss ? miasmaSp : UiKit.LoadArtSprite("Vfx/fx_wreck_glint");
                        Color auraCol = isBoss ? new Color(1f, 0.24f, 0.24f, 0.80f)
                            : (isWreck ? new Color(1f, 0.88f, 0.30f, 0.88f) : new Color(0.32f, 1f, 0.78f, 0.74f));
                        miasma = UiKit.CreateImage("Miasma", root, auraSp, auraCol);
                        miasma.raycastTarget = false;
                        miasma.rectTransform.sizeDelta = isBoss ? new Vector2(310f, 310f) : new Vector2(230f, 230f);
                    }

                    var stunWave = UiKit.CreateImage("StunWave", root, sonarSp, new Color(0.36f, 0.98f, 1f, 0.85f));
                    stunWave.raycastTarget = false;
                    stunWave.rectTransform.sizeDelta = isElite ? new Vector2(210f, 210f) : new Vector2(112f, 112f);
                    stunWave.gameObject.SetActive(false);

                    string spPath = isBoss ? "Sprites/sea_kraken"
                        : (isGalleon ? "Sprites/sea_ghost_galleon"
                        : (isWreck ? "Sprites/sea_shipwreck"
                        : (isShark ? "Sprites/mob_abyss_shark" : "Sprites/mob_abyss_piranha")));
                    var body = UiKit.CreateImage("SeaMobSprite", root, UiKit.LoadArtSprite(spPath), Color.white);
                    body.raycastTarget = false;
                    body.preserveAspect = true;
                    body.rectTransform.sizeDelta = isBoss ? new Vector2(246f, 234f)
                        : (isGalleon ? new Vector2(148f, 236f)
                        : (isWreck ? new Vector2(168f, 144f)
                        : (isShark ? new Vector2(92f, 168f) : new Vector2(68f, 116f))));

                    var hpTrack = UiKit.CreateSkinPanel("HpTrack", root, "UI/ui_hp_frame_dark", Color.white, true);
                    hpTrack.pixelsPerUnitMultiplier = isElite ? 3.0f : 3.8f;
                    hpTrack.raycastTarget = false;
                    hpTrack.rectTransform.sizeDelta = isBoss ? new Vector2(228f, 34f) : (isElite ? new Vector2(174f, 32f) : (isShark ? new Vector2(114f, 22f) : new Vector2(82f, 18f)));
                    hpTrack.rectTransform.anchoredPosition = new Vector2(0f, isBoss ? 128f : (isGalleon ? 126f : (isWreck ? 88f : (isShark ? 96f : 68f))));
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
                    if (isElite)
                    {
                        string pillSkin = isGalleon ? "UI/Studio/Pills/pill_jade" : (isWreck ? "UI/Studio/Pills/pill_gold" : "UI/Studio/Pills/pill_crimson");
                        Color tagCol = isWreck ? UiKit.InkDark : UiKit.BrightGold;
                        var bp = UiKit.CreateSkinPanel("BossTag", root, pillSkin, Color.white, true);
                        bp.raycastTarget = false;
                        bp.rectTransform.sizeDelta = new Vector2(186f, 38f);
                        bp.rectTransform.anchoredPosition = new Vector2(0f, isBoss ? 168f : (isGalleon ? 164f : 126f));
                        var bt = UiKit.CreateText("Txt", bp.transform, isGalleon ? "幽灵运宝船" : (isWreck ? "秘宝沉船" : "深渊巨妖王"), 23, tagCol, TextAnchor.MiddleCenter, true, !isWreck);
                        UiKit.Stretch(bt.rectTransform, 6f, 0f, 6f, 0f);
                        bossTagObj = bp.gameObject;
                    }

                    vis = new MonsterVisual
                    {
                        Root = root, ChargeLaser = laser, MiasmaSwirl = miasma, StunWave = stunWave,
                        Body = body, HpBarRoot = hpTrack.gameObject, HpFill = hpFill, HpText = hpNum, BossTagObj = bossTagObj,
                    };
                    _monsterVisuals[m.Id] = vis;
                }

                vis.Root.anchoredPosition = new Vector2(m.X, m.Y);

                // 锯齿鲨冲锋红线预警
                if (vis.ChargeLaser != null)
                {
                    bool tele = m.ChargeTelegraphTimer > 0f;
                    vis.ChargeLaser.gameObject.SetActive(tele);
                    if (tele)
                    {
                        float pulse = 0.50f + 0.45f * Mathf.Sin(Time.unscaledTime * 28f);
                        vis.ChargeLaser.color = new Color(1f, 0.22f, 0.16f, pulse);
                    }
                }

                // 朝向与挤压受击弹跳（绝不倒游穿帮！）
                float bounce = m.HitBounceTimer > 0f ? (1f + 0.16f * Mathf.Sin((m.HitBounceTimer / 0.14f) * Mathf.PI)) : 1f;
                if (m.Kind == SeaMonsterKind.KrakenBoss || m.Kind == SeaMonsterKind.TreasureWreck)
                {
                    float pulse = (0.95f + 0.06f * Mathf.Sin(Time.unscaledTime * 4.5f + m.Id)) * bounce;
                    vis.Body.rectTransform.localScale = Vector3.one * pulse;
                    vis.Body.rectTransform.localRotation = Quaternion.identity;
                }
                else if (m.Kind == SeaMonsterKind.GhostGalleon)
                {
                    // 保持 3/4 船体向上透视（微微左右倾斜 ≤12°），绝不横躺 90°！
                    vis.Body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, m.AngleDeg - 90f);
                    vis.Body.rectTransform.localScale = Vector3.one * bounce;
                }
                else
                {
                    float wag = Mathf.Sin(Time.unscaledTime * 11f + m.Id * 1.7f) * 6f;
                    vis.Body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, m.AngleDeg - 90f + wag);
                    vis.Body.rectTransform.localScale = Vector3.one * bounce;
                }

                vis.Body.color = m.HitFlashTimer > 0f
                    ? new Color(1f, 0.98f, 0.82f, 1f)
                    : (m.SlowTimer > 0f ? new Color(0.56f, 0.90f, 1f, 1f) : Color.white);

                bool badgeInView = Mathf.Abs(m.X) < 380f && m.Y > -740f && m.Y < 470f;
                if (vis.BossTagObj != null) vis.BossTagObj.SetActive(badgeInView);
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

            var rm = new List<int>();
            foreach (var kv in _monsterVisuals)
                if (!activeIds.Contains(kv.Key)) { if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject); rm.Add(kv.Key); }
            for (int i = 0; i < rm.Count; i++) _monsterVisuals.Remove(rm[i]);
        }

        void SyncProjectilesBulletsAndOrbs()
        {
            var harpoonSp = UiKit.LoadArtSprite("Sprites/proj_harpoon");
            var coinSp = UiKit.LoadArtSprite("UI/Icons/icon_coin");
            var glintSp = UiKit.LoadArtSprite("Vfx/fx_coin_glint");
            var ringSp = UiKit.LoadArtSprite("Vfx/fx_boss_telegraph");

            // 1) 我方暖金粗鱼叉弹幕（与冷深海高反差！）
            var activeProj = new HashSet<int>();
            for (int i = 0; i < _sim.Projectiles.Count; i++)
            {
                var p = _sim.Projectiles[i];
                if (!p.Alive) continue;
                activeProj.Add(p.Id);
                if (!_projVisuals.TryGetValue(p.Id, out var rt))
                {
                    Color col = p.Tier >= 4 ? new Color(1f, 0.38f, 0.24f, 1f)
                        : (p.Tier == 3 ? new Color(1f, 0.82f, 0.24f, 1f)
                        : (p.IsFrost ? new Color(0.62f, 0.96f, 1f, 1f) : new Color(1f, 0.92f, 0.48f, 1f)));
                    var img = UiKit.CreateImage("Proj_" + p.Id, _projectileLayer, harpoonSp, col);
                    img.raycastTarget = false;
                    img.preserveAspect = true;
                    rt = img.rectTransform;
                    float sc = p.Tier >= 4 ? 1.48f : (p.Tier == 3 ? 1.32f : 1.16f);
                    rt.sizeDelta = new Vector2(24f * sc, 78f * sc);
                    _projVisuals[p.Id] = rt;
                }
                rt.anchoredPosition = new Vector2(p.X, p.Y);
                rt.localRotation = Quaternion.Euler(0f, 0f, p.AngleDeg - 90f);
            }
            var rmP = new List<int>();
            foreach (var kv in _projVisuals)
                if (!activeProj.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value.gameObject); rmP.Add(kv.Key); }
            for (int i = 0; i < rmP.Count; i++) _projVisuals.Remove(rmP[i]);

            // 2) BOSS 扇形墨球弹幕（紫红高对比可擦弹！）
            var activeEb = new HashSet<int>();
            for (int i = 0; i < _sim.EnemyBullets.Count; i++)
            {
                var b = _sim.EnemyBullets[i];
                if (!b.Alive) continue;
                activeEb.Add(b.Id);
                if (!_enemyBulletVisuals.TryGetValue(b.Id, out var rt))
                {
                    var img = UiKit.CreateImage("EBullet_" + b.Id, _projectileLayer, glintSp, new Color(1f, 0.26f, 0.44f, 0.96f));
                    img.raycastTarget = false;
                    rt = img.rectTransform;
                    rt.sizeDelta = new Vector2(46f, 46f);
                    _enemyBulletVisuals[b.Id] = rt;
                }
                rt.anchoredPosition = new Vector2(b.X, b.Y);
            }
            var rmEb = new List<int>();
            foreach (var kv in _enemyBulletVisuals)
                if (!activeEb.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value.gameObject); rmEb.Add(kv.Key); }
            for (int i = 0; i < rmEb.Count; i++) _enemyBulletVisuals.Remove(rmEb[i]);

            // 3) BOSS 红圈预警触手砸击
            var activeRings = new HashSet<int>();
            for (int i = 0; i < _sim.DangerRings.Count; i++)
            {
                var dr = _sim.DangerRings[i];
                if (!dr.Alive) continue;
                activeRings.Add(dr.Id);
                if (!_dangerRingVisuals.TryGetValue(dr.Id, out var rv))
                {
                    var root = UiKit.CreateRect("DangerRing_" + dr.Id, _dangerLayer);
                    root.sizeDelta = new Vector2(dr.Radius * 2f, dr.Radius * 2f);
                    var outer = UiKit.CreateImage("Outer", root, ringSp, new Color(1f, 0.24f, 0.20f, 0.85f));
                    outer.raycastTarget = false; UiKit.Stretch(outer.rectTransform);
                    var inner = UiKit.CreateImage("Inner", root, UiKit.CircleSprite, new Color(1f, 0.18f, 0.16f, 0.34f));
                    inner.raycastTarget = false; UiKit.Stretch(inner.rectTransform);
                    rv = new DangerRingVisual { Root = root, OuterRing = outer, InnerFill = inner };
                    _dangerRingVisuals[dr.Id] = rv;
                }
                rv.Root.anchoredPosition = new Vector2(dr.X, dr.Y);
                float prog = 1f - Mathf.Clamp01(dr.Timer / Mathf.Max(0.05f, dr.Duration));
                rv.InnerFill.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.18f, 1.0f, prog);
                rv.OuterRing.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 90f) % 360f);
            }
            var rmR = new List<int>();
            foreach (var kv in _dangerRingVisuals)
                if (!activeRings.Contains(kv.Key)) { if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject); rmR.Add(kv.Key); }
            for (int i = 0; i < rmR.Count; i++) _dangerRingVisuals.Remove(rmR[i]);

            // 4) 金币与青蓝经验晶石磁吸球
            var activeOrb = new HashSet<int>();
            for (int i = 0; i < _sim.GoldOrbs.Count; i++)
            {
                var o = _sim.GoldOrbs[i];
                if (!o.Alive) continue;
                activeOrb.Add(o.Id);
                if (!_orbVisuals.TryGetValue(o.Id, out var rt))
                {
                    rt = UiKit.CreateRect("Orb_" + o.Id, _projectileLayer);
                    rt.sizeDelta = o.IsExpGem ? new Vector2(36f, 36f) : new Vector2(42f, 42f);
                    var g = UiKit.CreateImage("G", rt, glintSp, o.IsExpGem ? new Color(0.36f, 0.96f, 1f, 0.92f) : new Color(1f, 0.88f, 0.36f, 0.88f));
                    g.raycastTarget = false; UiKit.Stretch(g.rectTransform);
                    if (!o.IsExpGem)
                    {
                        var c = UiKit.CreateImage("C", rt, coinSp, Color.white);
                        c.raycastTarget = false; UiKit.Stretch(c.rectTransform, 6f, 6f, 6f, 6f);
                    }
                    _orbVisuals[o.Id] = rt;
                }
                rt.anchoredPosition = new Vector2(o.X, o.Y);
            }
            var rmO = new List<int>();
            foreach (var kv in _orbVisuals)
                if (!activeOrb.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value.gameObject); rmO.Add(kv.Key); }
            for (int i = 0; i < rmO.Count; i++) _orbVisuals.Remove(rmO[i]);

            // 5) 环船高速爆裂水雷阵
            bool sailingNow = _sim.Phase == VoyagePhase.Sailing;
            for (int i = 0; i < _orbitMineImgs.Count; i++)
            {
                bool on = sailingNow && i < _sim.OrbitMines.Count;
                _orbitMineImgs[i].gameObject.SetActive(on);
                if (!on) continue;
                var mine = _sim.OrbitMines[i];
                _orbitMineImgs[i].rectTransform.anchoredPosition = new Vector2(mine.X, mine.Y);
                _orbitMineImgs[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (Time.unscaledTime * 150f + i * 65f) % 360f);
                _orbitMineImgs[i].color = mine.Ready ? (mine.PowerTier >= 3 ? new Color(1f, 0.68f, 0.42f, 1f) : Color.white) : new Color(0.55f, 0.65f, 0.72f, 0.32f);
            }
        }

        void UpdateLivingSeaAndLighting(float dt)
        {
            float now = Time.unscaledTime;
            _smoothedDanger = Mathf.MoveTowards(_smoothedDanger, _sim.SeaDangerLevel, dt * 1.2f);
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
                _searchlightCone.sizeDelta = new Vector2(Mathf.Lerp(470f, 340f, danger), Mathf.Lerp(650f, 500f, danger));
                _searchlightConeImg.color = Color.Lerp(new Color(1f, 0.95f, 0.74f, 0.74f), new Color(1f, 0.88f, 0.56f, 0.68f), danger);
            }

            if (_dynamicLightingMat != null && _seaViewport != null)
            {
                Rect vpRect = _seaViewport.rect;
                float vpW = Mathf.Max(360f, vpRect.width);
                float vpH = Mathf.Max(640f, vpRect.height);
                Vector2 rootPos = _worldRoot.anchoredPosition;
                Vector2 boatUv = new Vector2(0.5f + (_sim.BoatX + rootPos.x) / vpW, 0.5f + (_sim.BoatY + rootPos.y) / vpH);
                float headRad = (90f + _sim.BoatBankDeg) * Mathf.Deg2Rad;
                // 浅礁通透明亮，暴雨/巨妖巢穴动态暗夜 + 暖金探照灯光柱劈开黑夜！
                float darkAlpha = Mathf.Lerp(0.05f, 0.58f, danger);
                _dynamicLightingMat.SetFloat(PropDarknessAlpha, darkAlpha);
                _dynamicLightingMat.SetVector(PropBoatScreenUV, new Vector4(boatUv.x, boatUv.y, vpW / vpH, 1.0f));
                _dynamicLightingMat.SetVector(PropBoatDirAndRange, new Vector4(Mathf.Cos(headRad), Mathf.Sin(headRad), Mathf.Lerp(0.58f, 0.48f, danger), 0.74f));

                if (_sim.ActiveFork != null && !_sim.ActiveFork.Resolved)
                {
                    Vector2 lhUv = new Vector2(0.5f + (_sim.ActiveFork.LeftX + rootPos.x) / vpW, 0.5f + (_sim.ActiveFork.Y + rootPos.y) / vpH);
                    _dynamicLightingMat.SetVector(PropLighthouseUV, new Vector4(lhUv.x, lhUv.y, 0.24f, 0.95f));
                }
                else _dynamicLightingMat.SetVector(PropLighthouseUV, new Vector4(0.5f, 0.5f, 0.2f, 0f));

                var boss = _sim.FindActiveBoss();
                if (boss != null)
                {
                    Vector2 bUv = new Vector2(0.5f + (boss.X + rootPos.x) / vpW, 0.5f + (boss.Y + rootPos.y) / vpH);
                    _dynamicLightingMat.SetVector(PropBossBeaconUV, new Vector4(bUv.x, bUv.y, 0.24f, 0.85f));
                }
                else _dynamicLightingMat.SetVector(PropBossBeaconUV, new Vector4(0.5f, 0.5f, 0.2f, 0f));

                _dynamicLightingMat.SetVector(PropMythicBeaconUV, new Vector4(0.5f, 0.5f, 0.2f, 0f));
                _dynamicLightingMat.SetFloat(PropLightningFlash, flashVal);
            }

            if (_stormRainImg != null)
            {
                float rainAlpha = danger < 0.36f ? 0f : Mathf.Clamp01((danger - 0.36f) / 0.55f) * 0.44f;
                _stormRainImg.color = new Color(0.84f, 0.96f, 1f, rainAlpha);
                if (rainAlpha > 0.01f)
                {
                    _rainScrollX = (_rainScrollX + dt * 0.52f) % 1f;
                    _rainScrollY = (_rainScrollY + dt * 1.65f) % 1f;
                    _stormRainImg.uvRect = new Rect(_rainScrollX, _rainScrollY, 1.35f, 2.0f);
                }
            }

            if (danger >= 0.36f && _sim.Phase == VoyagePhase.Sailing)
            {
                _stormWaveSpawnAcc += dt * Mathf.Lerp(1.2f, 3.0f, danger);
                while (_stormWaveSpawnAcc >= 1f)
                {
                    _stormWaveSpawnAcc -= 1f;
                    for (int i = 0; i < _stormWavePool.Count; i++)
                    {
                        if (!_stormWavePool[i].Img.gameObject.activeSelf)
                        {
                            var sw = _stormWavePool[i];
                            sw.WorldPos = new Vector2(UnityEngine.Random.Range(-380f, 380f), UnityEngine.Random.Range(420f, 880f));
                            sw.Vel = new Vector2(-36f, -_sim.OceanScrollSpeed);
                            sw.Age = 0f; sw.Life = 2.2f; sw.PeakAlpha = Mathf.Lerp(0.22f, 0.48f, danger);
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

        void RefreshMinimalHud()
        {
            if (_sim == null) return;
            float expFrac = Mathf.Clamp01(_sim.CurrentExp / (float)Mathf.Max(1, _sim.ExpToNextLevel));
            _expBarFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.03f, 0.99f, expFrac), 0.86f);
            _levelBadgeText.text = $"Lv.{_sim.RunLevel}";

            _stageTitleText.text = $"{_sim.GetStageTitle(_sim.CurrentStage)} · {_sim.CurrentStage}/3";
            _stageMultText.text = $"×{_sim.PayoutMultiplier:0.0}";
            _stageBarFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.05f, 0.98f, _sim.StageProgress01), 0.86f);
            _haulGoldText.text = $"¥{_sim.ComputeProjectedCashOutGold():N0}";

            if (_lastTreasureBeltCount != _sim.CarriedTreasures.Count)
            {
                _lastTreasureBeltCount = _sim.CarriedTreasures.Count;
                RebuildTreasureBelt();
            }

            bool showBanner = _sim.Phase == VoyagePhase.Sailing && (_sim.IsComboFrenzy || (_sim.EventBannerTimer > 0f && !string.IsNullOrEmpty(_sim.LastEventBanner)));
            _bannerPillBg.gameObject.SetActive(showBanner);
            if (showBanner)
                _bannerText.text = _sim.IsComboFrenzy ? $"连斩 ×{_sim.ComboCount} · 全舰火力暴走！" : _sim.LastEventBanner;

            float sCd = _sim.SonarCooldown;
            _sonarCdMask.fillAmount = sCd > 0f ? Mathf.Clamp01(sCd / Mathf.Max(0.1f, _sim.SonarCooldownMax)) : 0f;
            _sonarBtn.interactable = _sim.Phase == VoyagePhase.Sailing && sCd <= 0f;
            _sonarBtnText.text = sCd > 0f ? $"{sCd:0.0}s" : "清屏声呐";
        }

        void RebuildTreasureBelt()
        {
            if (_treasureBeltRt == null || _sim == null) return;
            for (int i = _treasureBeltRt.childCount - 1; i >= 0; i--) Destroy(_treasureBeltRt.GetChild(i).gameObject);

            int slots = Mathf.Min(6, _sim.TreasureCap);
            float gap = 0.025f;
            float w = (1f - gap * (slots - 1)) / slots;
            for (int i = 0; i < slots; i++)
            {
                float x0 = i * (w + gap);
                float x1 = x0 + w;
                bool has = i < _sim.CarriedTreasures.Count;
                var slot = UiKit.CreateSkinPanel("TBelt_" + i, _treasureBeltRt, has ? "UI/ui_cargo_slot_gold" : "UI/ui_cargo_slot",
                    has ? Color.white : new Color(0.45f, 0.52f, 0.58f, 0.55f), true);
                slot.raycastTarget = false;
                slot.rectTransform.SetAnchors(x0, 0f, x1, 1f);
                if (has)
                {
                    var ic = UiKit.CreateImage("Ic", slot.transform, UiKit.LoadArtSprite("Sprites/" + _sim.CarriedTreasures[i].Def.SpriteName));
                    ic.raycastTarget = false;
                    ic.preserveAspect = true;
                    UiKit.Stretch(ic.rectTransform, 4f, 4f, 4f, 4f);
                }
            }
        }

        void TriggerShake(float dur, float amp) { if (dur > _shakeTimer) _shakeTimer = dur; if (amp > _shakeAmp) _shakeAmp = amp; }

        void SpawnChainLightningArc(Vector2 fromWorld, Vector2 toWorld, bool isCrit)
        {
            ChainArcFx slot = _chainArcPool[0];
            for (int i = 0; i < _chainArcPool.Count; i++)
                if (!_chainArcPool[i].Img.gameObject.activeSelf) { slot = _chainArcPool[i]; break; }
            Vector2 diff = toWorld - fromWorld;
            float len = Mathf.Clamp(diff.magnitude, 72f, 420f);
            float h = Mathf.Clamp(len / 2.25f, 34f, 160f);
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
                float anchorX = Mathf.Clamp(0.5f + worldX / 960f, 0.20f, 0.84f);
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

        static readonly Vector2[] FloatOffsets = { Vector2.zero, new Vector2(-95f, 44f), new Vector2(95f, 44f), new Vector2(0f, 88f) };

        void SpawnWorldFloatLabel(string text, Vector2 worldPos, Color col, int fontSize)
        {
            if (_sim != null && _sim.Phase != VoyagePhase.Sailing) return;
            if (Mathf.Abs(worldPos.x) > 360f || worldPos.y < -660f || worldPos.y > 420f) return;

            Vector2 chosen = worldPos;
            bool foundFree = false;
            for (int oi = 0; oi < FloatOffsets.Length; oi++)
            {
                Vector2 cand = worldPos + FloatOffsets[oi];
                if (Mathf.Abs(cand.x) > 365f || cand.y < -660f || cand.y > 420f) continue;
                bool clash = false;
                for (int i = 0; i < _floatLabelPool.Count; i++)
                {
                    var fl = _floatLabelPool[i];
                    if (!fl.Txt.gameObject.activeSelf) continue;
                    if (Mathf.Abs(cand.x - fl.Rt.anchoredPosition.x) < 185f && Mathf.Abs(cand.y - fl.Rt.anchoredPosition.y) < 68f) { clash = true; break; }
                }
                if (!clash && _sim != null)
                {
                    for (int i = 0; i < _sim.Monsters.Count; i++)
                    {
                        var m = _sim.Monsters[i];
                        if (!m.Alive) continue;
                        if (Mathf.Abs(cand.x - m.X) < 165f && cand.y > m.Y + 45f && cand.y < m.Y + 205f) { clash = true; break; }
                    }
                    if (Mathf.Abs(cand.x - _sim.BoatX) < 140f && Mathf.Abs(cand.y - (_sim.BoatY - 104f)) < 52f) clash = true;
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
            slot.Age = 0f; slot.Life = 0.56f;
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

        // 全屏任意落指 1:1 相对增量拖控（零惯性、零漂移、手指永不遮船！）
        void OnSeaPointerDown(BaseEventData data)
        {
            if (_sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            var pd = data as PointerEventData;
            if (pd == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_seaViewport, pd.position, pd.pressEventCamera, out var lp))
            {
                _dragActive = true;
                _activePointerId = pd.pointerId;
                _lastDragLocal = lp;
            }
        }

        void OnSeaDrag(BaseEventData data)
        {
            if (!_dragActive || _sim == null || _sim.Phase != VoyagePhase.Sailing) return;
            var pd = data as PointerEventData;
            if (pd == null || pd.pointerId != _activePointerId) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_seaViewport, pd.position, pd.pressEventCamera, out var lp))
            {
                Vector2 delta = lp - _lastDragLocal;
                _lastDragLocal = lp;
                _sim.ApplyDirectBoatDelta(delta.x * 1.24f, delta.y * 1.18f);
            }
        }

        void OnSeaPointerUp(BaseEventData data)
        {
            var pd = data as PointerEventData;
            if (pd != null && pd.pointerId != _activePointerId) return;
            _dragActive = false;
            _activePointerId = -999;
        }
    }
}
