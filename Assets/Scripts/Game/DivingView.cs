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
    /// 白天深海蓝洞 AAA 潜猎视图（全面对标深海潜猎顶级质感 + 移动端竖屏单手畅爽手感）：
    /// - 英雄级放大潜水员并置顶鱼群之上（4帧踢水 + 挥刀帧 + 柔和潜光晕），12 株摇曳海底海草与远景银鱼群；
    /// - 精密激光瞄准线 + 旋转青金准星（Vfx/aim_reticle）+ 实体倒刺钢叉矛头（Sprites/harpoon_spearhead）；
    /// - 全 6 类海底可拾取道具（氧贝 / 神兵金箱 / 战术武器箱 / 紧急逃生舱 / 海底调味料箱 / 弹药补给箱）；
    /// - 右下角航海毛玻璃圆形战斗轮盘（鱼叉/潜水刀/副武器/冲刺，零笨重方框，零 AABB 重叠）；
    /// - 清空顶部大黑条，打开神兵/救援弹窗时自动隐退底层 HUD。
    /// </summary>
    public sealed class DivingView : MonoBehaviour
    {
        BlueDiverApp _app;
        DiveSim _sim;

        Image _reefBgA;
        Image _reefBgB;
        Image _midBgA;
        Image _midBgB;
        Image _abyssBgA;
        Image _abyssBgB;
        RectTransform _worldLayer;
        GameObject _hudLayer;

        RectTransform _diverRt;
        Image _diverImg;
        RectTransform _diverStatusRt;
        Image _diverO2Ring;
        Text _diverStatusTxt;
        GameObject _diverStaminaTrackObj;
        Image _diverStaminaFill;
        float _cargoPopTimer;
        int _lastBagCount;
        readonly Sprite[] _swimFrames = new Sprite[4];
        Sprite _knifeAtkSprite;
        float _swimAnimPhase;

        RectTransform _aimLineRt;
        Image _aimLineImg;
        RectTransform _aimReticleRt;
        Image _aimReticleImg;
        RectTransform _targetLockRt;
        Image _targetLockImg;
        Image _autoChargeRing;
        RectTransform _harpoonLineRt;
        RectTransform _harpoonHeadRt;
        RectTransform _subBoltRt;
        RectTransform _secShotRt;
        Image _secShotImg;
        float _harpoonRecoilTimer;
        float _dashTipCooldown;
        float _swimBubbleTimer;
        Image _dodgeVignette;
        Image _hypoxiaVignette;
        Image _hurtFlashOverlay;
        float _hurtFlashAlpha;
        float _heartbeatTimer;

        readonly List<RectTransform> _bubbles = new List<RectTransform>();
        readonly List<Vector2> _bubbleSpeeds = new List<Vector2>();
        readonly List<RectTransform> _kelpViews = new List<RectTransform>();
        readonly List<RectTransform> _baitSchools = new List<RectTransform>();

        readonly List<RectTransform> _reefViews = new List<RectTransform>();
        readonly List<RectTransform> _updraftViews = new List<RectTransform>();
        readonly Dictionary<int, FishVisual> _fishViews = new Dictionary<int, FishVisual>();
        readonly Dictionary<int, RectTransform> _propViews = new Dictionary<int, RectTransform>();

        // 顶栏返航/本趟目标 + 首日 3 步潜海互动引导
        Image _surfaceBtnImg;
        Text _surfaceBtnTxt;
        RectTransform _surfacePulseRing;
        GameObject _goalPillObj;
        Text _goalPillTxt;
        GameObject _diveGuideObj;
        Text _diveGuideTxt;
        RectTransform _joyGhostRt;
        RectTransform _joyGhostKnob;
        RectTransform _harpoonPulseRing;
        GameObject _retreatModal;
        Text _retreatBodyTxt;

        // 顶部精简潜深/氧压显示 + 空间黄铜指南针雷达（彻底取消易被左手拇指挡死的左下黑框仪表盘！）
        GameObject _radarCardObj;
        Image _radarCardBg;
        RectTransform _radarArrowRt;
        Text _radarLabelTxt;
        GameObject _pressureBanner;

        // 左上捕鱼发现卡片
        GameObject _catchCardObj;
        Image _catchFishImg;
        Text _catchTitleTxt;
        Text _catchSubTxt;
        float _catchCardTimer;

        // Boss 血条、空运清包钮、逃生舱/水面返航浮钮、角力条
        GameObject _bossBarObj;
        Image _bossHpFill;
        Text _bossNameTxt;
        GameObject _airliftBtnObj;
        GameObject _escapePodBtnObj;
        Text _escapePodBtnTxt;
        GameObject _struggleObj;
        Image _struggleFill;

        // 副武器圆形轮盘状态
        Image _secBtnBg;
        Text _secBtnLbl;
        Button _secBtn;

        // 全屏移动摇杆 & 直接点鱼瞄射识别
        RectTransform _joyBase;
        RectTransform _joyKnob;
        bool _joyActive;
        bool _oceanDragged;
        float _oceanDownTime;
        Vector2 _joyOrigin;
        Vector2 _joyInput;
        bool _dashHeld;

        // 右手鱼叉按住拖曳 360° 自由瞄准状态
        bool _aimDragActive;
        Vector2 _aimPointerDownPos;
        float _aimPointerDownTime;
        bool _aimPointerMoved;

        // 沉船 3 选 1 肉鸽弹窗 & 濒死救援弹窗
        GameObject _chestModal;
        readonly List<GameObject> _chestCards = new List<GameObject>();
        RectTransform _chestListRoot;

        GameObject _rescueModal;
        Text _rescueSummaryTxt;

        float _camDepth = 7.5f;
        float _shakeTimer;
        float _shakeMag;
        const float PixelsPerUnit = 78f;

        sealed class FishVisual
        {
            public RectTransform Root;
            public Image Body;
            public Image HpTrack;
            public Image HpFill;
            public GameObject AlertObj;
            public GameObject SleepObj;
            public RectTransform DangerLane;
            public float VisualFlipX;
        }

        public static DivingView Create(Transform parent, BlueDiverApp app)
        {
            var rt = UiKit.CreateRect("DivingView", parent);
            UiKit.Stretch(rt);
            var v = rt.gameObject.AddComponent<DivingView>();
            v.Build(app);
            return v;
        }

        void Build(BlueDiverApp app)
        {
            _app = app;
            var root = (RectTransform)transform;

            for (int i = 0; i < 4; i++)
                _swimFrames[i] = UiKit.LoadArtSprite("Anim/diver_swim_frame" + i) ?? UiKit.LoadArtSprite("Sprites/diver_swim");
            _knifeAtkSprite = UiKit.LoadArtSprite("Anim/diver_knife_attack") ?? _swimFrames[0];

            // 1. 三层手绘地貌无缝视差海底背景（0~40m 阳光浅礁 → 40~90m 沉船海藻林 → 90~150m 深海荧光遗迹）
            var reefSp = UiKit.LoadArtSprite("Bg/bg_reef_layer");
            _reefBgA = CreateScrollBg("ReefBgA", root, reefSp, false);
            _reefBgB = CreateScrollBg("ReefBgB", root, reefSp, true);

            var midSp = UiKit.LoadArtSprite("Bg/bg_mid_kelp") ?? reefSp;
            _midBgA = CreateScrollBg("MidBgA", root, midSp, false);
            _midBgB = CreateScrollBg("MidBgB", root, midSp, true);
            _midBgA.color = new Color(1f, 1f, 1f, 0f);
            _midBgB.color = new Color(1f, 1f, 1f, 0f);

            var abyssSp = UiKit.LoadArtSprite("Bg/bg_abyss_ruins") ?? midSp;
            _abyssBgA = CreateScrollBg("AbyssBgA", root, abyssSp, false);
            _abyssBgB = CreateScrollBg("AbyssBgB", root, abyssSp, true);
            _abyssBgA.color = new Color(1f, 1f, 1f, 0f);
            _abyssBgB.color = new Color(1f, 1f, 1f, 0f);

            // 远景微光游动银鱼群（非对称有机鱼群编队，自然融入蓝洞水体纵深，杜绝网格矩阵与生硬矩形光柱）
            var baitSp = UiKit.LoadArtSprite("Sprites/fish_snapper") ?? UiKit.LoadArtSprite("Sprites/fish_tuna") ?? UiKit.CircleSprite;
            Vector2[] organicOffsets =
            {
                new Vector2(-92f, 18f), new Vector2(-46f, -24f), new Vector2(-8f, 28f),
                new Vector2(34f, -6f), new Vector2(78f, 22f), new Vector2(108f, -18f),
            };
            float[] organicScales = { 0.78f, 1.05f, 0.86f, 1.12f, 0.90f, 0.74f };
            for (int i = 0; i < 4; i++)
            {
                var school = UiKit.CreateRect("BaitSchool_" + i, root);
                school.anchorMin = new Vector2(0.5f, 0.5f);
                school.anchorMax = new Vector2(0.5f, 0.5f);
                school.sizeDelta = new Vector2(280f, 108f);
                school.anchoredPosition = new Vector2(-280f + i * 195f, 460f - i * 150f);
                for (int k = 0; k < organicOffsets.Length; k++)
                {
                    var dot = UiKit.CreateImage("B_" + k, school, baitSp, new Color(0.66f, 0.94f, 1f, 0.30f));
                    dot.raycastTarget = false;
                    dot.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                    dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    float sc = organicScales[k];
                    dot.rectTransform.sizeDelta = new Vector2(44f * sc, 28f * sc);
                    dot.rectTransform.anchoredPosition = organicOffsets[k];
                }
                _baitSchools.Add(school);
            }

            var bubbleSp = UiKit.LoadArtSprite("Vfx/fx_bubble_glow") ?? UiKit.RingSprite;
            for (int i = 0; i < 16; i++)
            {
                var b = UiKit.CreateImage("Bubble_" + i, root, bubbleSp, new Color(0.90f, 0.99f, 1f, 0.42f));
                b.raycastTarget = false;
                var rt = b.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                float sz = UnityEngine.Random.Range(14f, 30f);
                rt.sizeDelta = new Vector2(sz, sz);
                rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-460f, 460f), UnityEngine.Random.Range(-900f, 900f));
                _bubbles.Add(rt);
                _bubbleSpeeds.Add(new Vector2(UnityEngine.Random.Range(-12f, 12f), UnityEngine.Random.Range(55f, 125f)));
            }

            // 2. 世界实体渲染层
            _worldLayer = UiKit.CreateRect("WorldLayer", root);
            _worldLayer.anchorMin = new Vector2(0.5f, 0.5f);
            _worldLayer.anchorMax = new Vector2(0.5f, 0.5f);
            _worldLayer.sizeDelta = Vector2.zero;

            // AAA 精密激光瞄准线 + 旋转青金准星（彻底告别丑白半圆块与粗棍！）
            _aimLineImg = UiKit.CreatePanel("AimLaser", _worldLayer, new Color(0.62f, 0.98f, 1f, 0.68f), false);
            _aimLineImg.raycastTarget = false;
            _aimLineRt = _aimLineImg.rectTransform;
            _aimLineRt.pivot = new Vector2(0f, 0.5f);
            _aimLineRt.sizeDelta = new Vector2(210f, 3.5f);

            _aimReticleImg = UiKit.CreateImage("AimReticle", _worldLayer,
                UiKit.LoadArtSprite("Vfx/aim_reticle") ?? UiKit.RingSprite, new Color(1f, 0.96f, 0.72f, 0.92f));
            _aimReticleImg.raycastTarget = false;
            _aimReticleRt = _aimReticleImg.rectTransform;
            _aimReticleRt.sizeDelta = new Vector2(72f, 72f);

            // 智能锁鱼高亮准星环 + 自动锁射金色蓄力环（单手停顿/游近即自动射叉，心流零打断！）
            _targetLockImg = UiKit.CreateImage("TargetLockRing", _worldLayer,
                UiKit.LoadArtSprite("Vfx/aim_reticle") ?? UiKit.RingSprite, new Color(1f, 0.88f, 0.28f, 0.88f));
            _targetLockImg.raycastTarget = false;
            _targetLockRt = _targetLockImg.rectTransform;
            _targetLockRt.sizeDelta = new Vector2(116f, 116f);

            _autoChargeRing = UiKit.CreateImage("AutoCharge", _targetLockRt, UiKit.RingSprite, new Color(0.45f, 1f, 0.78f, 0.95f));
            _autoChargeRing.raycastTarget = false;
            UiKit.Stretch(_autoChargeRing.rectTransform, -8f, -8f, -8f, -8f);
            _autoChargeRing.type = Image.Type.Filled;
            _autoChargeRing.fillMethod = Image.FillMethod.Radial360;
            _autoChargeRing.fillOrigin = (int)Image.Origin360.Top;
            _autoChargeRing.fillAmount = 0f;
            _targetLockRt.gameObject.SetActive(false);

            var hLine = UiKit.CreatePanel("HarpoonRope", _worldLayer, new Color(0.90f, 0.98f, 1f, 0.95f), false);
            hLine.raycastTarget = false;
            _harpoonLineRt = hLine.rectTransform;
            _harpoonLineRt.pivot = new Vector2(0f, 0.5f);
            _harpoonLineRt.sizeDelta = new Vector2(0f, 4f);

            var spearSp = UiKit.LoadArtSprite("Sprites/harpoon_spearhead") ?? UiKit.CircleSprite;
            var hHead = UiKit.CreateImage("HarpoonHead", _worldLayer, spearSp, Color.white);
            hHead.raycastTarget = false;
            _harpoonHeadRt = hHead.rectTransform;
            _harpoonHeadRt.sizeDelta = new Vector2(68f, 34f);

            var sHead = UiKit.CreateImage("SubBolt", _worldLayer, spearSp, new Color(0.58f, 0.98f, 1f, 1f));
            sHead.raycastTarget = false;
            _subBoltRt = sHead.rectTransform;
            _subBoltRt.sizeDelta = new Vector2(52f, 26f);

            _secShotImg = UiKit.CreateImage("SecShot", _worldLayer, UiKit.LoadArtSprite("Vfx/fx_electric_ring") ?? UiKit.CircleSprite, new Color(0.50f, 0.96f, 1f, 1f));
            _secShotImg.raycastTarget = false;
            _secShotRt = _secShotImg.rectTransform;
            _secShotRt.sizeDelta = new Vector2(48f, 48f);
            _secShotRt.gameObject.SetActive(false);

            // 英雄化立体潜水员阿海（等比例 276×178 绝不压扁 + 柔和潜光晕 + 随瞄准角俯仰 + 永远置顶于鱼群之上！）
            _diverImg = UiKit.CreateImage("Diver", _worldLayer, _swimFrames[0]);
            _diverImg.preserveAspect = true;
            _diverImg.raycastTarget = false;
            _diverRt = _diverImg.rectTransform;
            _diverRt.sizeDelta = new Vector2(276f, 178f);

            var diverGlow = UiKit.CreateImage("DiverAura", _diverRt, UiKit.SoftAuraSprite, new Color(0.55f, 0.96f, 1f, 0.22f));
            diverGlow.raycastTarget = false;
            diverGlow.rectTransform.SetAnchors(-0.10f, -0.14f, 1.10f, 1.14f);
            diverGlow.transform.SetAsFirstSibling();

            // 随身空间化状态环（Diegetic UI：氧气弧 + 实时背篓价值/负重 + 冲刺耐力条紧跟阿海，永不被拇指遮挡！）
            _diverStatusRt = UiKit.CreateRect("DiverDiegeticStatus", _worldLayer);
            _diverStatusRt.sizeDelta = new Vector2(246f, 246f);

            var o2Bg = UiKit.CreateImage("DiegeticO2Bg", _diverStatusRt, UiKit.RingSprite, new Color(0.03f, 0.10f, 0.16f, 0.44f));
            o2Bg.raycastTarget = false;
            UiKit.Stretch(o2Bg.rectTransform);

            _diverO2Ring = UiKit.CreateImage("DiegeticO2Fill", _diverStatusRt, UiKit.RingSprite, new Color(0.24f, 0.94f, 1f, 0.92f));
            _diverO2Ring.raycastTarget = false;
            UiKit.Stretch(_diverO2Ring.rectTransform);
            _diverO2Ring.type = Image.Type.Filled;
            _diverO2Ring.fillMethod = Image.FillMethod.Radial360;
            _diverO2Ring.fillOrigin = (int)Image.Origin360.Top;
            _diverO2Ring.fillClockwise = false;

            var statusPill = UiKit.CreatePanel("StatusPill", _diverStatusRt, new Color(0.04f, 0.12f, 0.20f, 0.80f), true);
            statusPill.raycastTarget = false;
            var spRt = statusPill.rectTransform;
            spRt.anchorMin = new Vector2(0.5f, 0f);
            spRt.anchorMax = new Vector2(0.5f, 0f);
            spRt.sizeDelta = new Vector2(286f, 44f);
            spRt.anchoredPosition = new Vector2(0f, -16f);
            _diverStatusTxt = UiKit.CreateText("STxt", spRt, "氧100% · 空箱", UiKit.FontMin, new Color(0.95f, 0.99f, 1f),
                TextAnchor.MiddleCenter, true, true, UiKit.OceanOutline);
            UiKit.Stretch(_diverStatusTxt.rectTransform, 8f, 2f, 8f, 2f);

            var dStTrack = UiKit.CreatePanel("DiegeticStaminaTrack", _diverStatusRt, new Color(0.04f, 0.10f, 0.16f, 0.78f), true);
            dStTrack.raycastTarget = false;
            var dstRt = dStTrack.rectTransform;
            dstRt.anchorMin = new Vector2(0.5f, 0f);
            dstRt.anchorMax = new Vector2(0.5f, 0f);
            dstRt.sizeDelta = new Vector2(156f, 12f);
            dstRt.anchoredPosition = new Vector2(0f, -40f);
            _diverStaminaFill = UiKit.CreateSkinPanel("Fill", dstRt, "UI/ui_bar_fill_magenta", Color.white, true);
            _diverStaminaFill.raycastTarget = false;
            _diverStaminaFill.rectTransform.SetAnchors(0.02f, 0.12f, 0.98f, 0.88f);
            _diverStaminaTrackObj = dStTrack.gameObject;
            _diverStaminaTrackObj.SetActive(false);

            // 3. 全屏触控摇杆捕获层
            var touchCatcher = UiKit.CreatePanel("TouchCatcher", root, new Color(0, 0, 0, 0), false);
            UiKit.Stretch(touchCatcher.rectTransform);
            var trigger = touchCatcher.gameObject.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.PointerDown, OnOceanPointerDown);
            AddTrigger(trigger, EventTriggerType.Drag, OnOceanPointerDrag);
            AddTrigger(trigger, EventTriggerType.PointerUp, OnOceanPointerUp);

            var jb = UiKit.CreateImage("JoyBase", root, UiKit.RingSprite, new Color(1f, 1f, 1f, 0.42f));
            jb.raycastTarget = false;
            _joyBase = jb.rectTransform;
            _joyBase.sizeDelta = new Vector2(174f, 174f);
            var jk = UiKit.CreateImage("JoyKnob", _joyBase, UiKit.CircleSprite, new Color(1f, 0.86f, 0.36f, 0.92f));
            jk.raycastTarget = false;
            _joyKnob = jk.rectTransform;
            _joyKnob.sizeDelta = new Vector2(74f, 74f);
            _joyBase.gameObject.SetActive(false);

            // 极限闪避青金晕 + 低氧红边心跳警示晕 + 受击全屏红闪（彻底告别“不知道咋回事突然暴毙”！）
            _dodgeVignette = UiKit.CreateImage("DodgeVignette", root, UiKit.RingSprite, new Color(0.45f, 0.96f, 1f, 0f));
            _dodgeVignette.preserveAspect = false;
            _dodgeVignette.raycastTarget = false;
            _dodgeVignette.rectTransform.SetAnchors(-0.18f, -0.18f, 1.18f, 1.18f);
            _dodgeVignette.gameObject.SetActive(false);

            _hypoxiaVignette = UiKit.CreateImage("HypoxiaVignette", root, UiKit.RingSprite, new Color(0.95f, 0.14f, 0.12f, 0f));
            _hypoxiaVignette.preserveAspect = false;
            _hypoxiaVignette.raycastTarget = false;
            _hypoxiaVignette.rectTransform.SetAnchors(-0.16f, -0.16f, 1.16f, 1.16f);
            _hypoxiaVignette.gameObject.SetActive(false);

            _hurtFlashOverlay = UiKit.CreatePanel("HurtFlash", root, new Color(0.96f, 0.16f, 0.12f, 0f), false);
            _hurtFlashOverlay.raycastTarget = false;
            UiKit.Stretch(_hurtFlashOverlay.rectTransform);
            _hurtFlashOverlay.gameObject.SetActive(false);

            // 独立 HUD 层：神兵三选一或濒死救援弹窗出现时自动隐退，保证界面零杂乱
            var hudRt = UiKit.CreateRect("DiveHudLayer", root);
            UiKit.Stretch(hudRt);
            _hudLayer = hudRt.gameObject;

            BuildDivingHud(hudRt);
            BuildChestModal(root);
            BuildRescueModal(root);
            BuildRetreatConfirmModal(root);
        }

        void BuildDivingHud(Transform root)
        {
            // 顶部左：安全返航 / 深水紧急上浮钮（严格避让右侧微信胶囊 x <= 0.725）
            var surfBtn = UiKit.CreateSkinButton("SurfaceBtn", root, "UI/ui_btn_jade", "安全返航", Color.white, 28, OnTopReturnClicked,
                "UI/Icons/icon_anchor_home", true, true);
            surfBtn.GetComponent<RectTransform>().SetAnchors(0.025f, 0.888f, 0.295f, 0.945f);
            _surfaceBtnImg = surfBtn.GetComponent<Image>();
            _surfaceBtnTxt = surfBtn.GetComponentInChildren<Text>();

            var surfPulse = UiKit.CreateImage("SurfacePulse", surfBtn.transform, UiKit.RingSprite, new Color(1f, 0.92f, 0.36f, 0.92f));
            surfPulse.raycastTarget = false;
            surfPulse.preserveAspect = false;
            _surfacePulseRing = surfPulse.rectTransform;
            _surfacePulseRing.SetAnchors(-0.08f, -0.16f, 1.08f, 1.16f);
            _surfacePulseRing.gameObject.SetActive(false);

            // 顶部中：实时水深 / 地貌 / 携货估价胶囊（永远在双手上方不被拇指挡住！满载时切换为空运清包钮）
            var goalPill = UiKit.CreateSkinPanel("DiveGoalPill", root, "UI/ui_pill_nautical", Color.white, true);
            goalPill.raycastTarget = false;
            goalPill.rectTransform.SetAnchors(0.305f, 0.892f, 0.725f, 0.942f);
            _goalPillTxt = UiKit.CreateText("GoalTxt", goalPill.transform, "7.5m 浅海 · 0金", UiKit.FontMin,
                UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            _goalPillTxt.rectTransform.SetAnchors(0.05f, 0.06f, 0.95f, 0.94f);
            _goalPillObj = goalPill.gameObject;

            // 顶部中：货箱将满时亮起翡翠绿激励空运清包钮
            var airBtn = UiKit.CreateAdButton("AirliftBtn", root, "空运清包", false, 27, () =>
            {
                if (_sim == null || _sim.Bag.Count == 0) return;
                _app.RequestRewardedAd("dive_airlift_drone", $"空运无人机把当前 {_sim.Bag.Count} 条鲜鱼运回渔船，立即清包！", () =>
                {
                    int moved = _sim.AirliftCargoViaAd();
                    UiKit.SpawnFloatingToast($"已空运 {moved} 条鱼回船！继续深潜！", new Vector2(0, 140), new Color(0.55f, 1f, 0.78f), 32);
                });
            });
            airBtn.GetComponent<RectTransform>().SetAnchors(0.305f, 0.888f, 0.725f, 0.945f);
            _airliftBtnObj = airBtn.gameObject;
            _airliftBtnObj.SetActive(false);

            // 右上空间黄铜指南针雷达（手绘黄铜海蓝宝指针实时 360° 指向高价值猎物 / 沉船金箱 / 救命氧贝，严避右侧微信胶囊与左侧发现卡！）
            var radarBg = UiKit.CreateSkinPanel("SonarRadarCard", root, "UI/ui_wood_sign", Color.white, true);
            radarBg.raycastTarget = false;
            radarBg.rectTransform.SetAnchors(0.520f, 0.818f, 0.972f, 0.870f);
            _radarCardBg = radarBg;
            _radarCardObj = radarBg.gameObject;
            var radarArrow = UiKit.CreateImage("RadarArrow", radarBg.transform, UiKit.LoadArtSprite("UI/ui_radar_arrow") ?? UiKit.CircleSprite);
            radarArrow.preserveAspect = true;
            radarArrow.raycastTarget = false;
            _radarArrowRt = radarArrow.rectTransform;
            _radarArrowRt.anchorMin = new Vector2(0.125f, 0.5f);
            _radarArrowRt.anchorMax = new Vector2(0.125f, 0.5f);
            _radarArrowRt.sizeDelta = new Vector2(78f, 42f);
            _radarArrowRt.anchoredPosition = Vector2.zero;
            _radarLabelTxt = UiKit.CreateText("RadarTxt", radarBg.transform, "探索悬赏大鱼", UiKit.FontMin,
                new Color(0.99f, 0.96f, 0.86f), TextAnchor.MiddleLeft, true, true, UiKit.WarmOutline);
            _radarLabelTxt.rectTransform.SetAnchors(0.24f, 0.08f, 0.96f, 0.92f);
            _radarCardObj.SetActive(false);

            // 首日潜海步进指引胶囊（固定于 y=0.735..0.790，与顶栏/雷达/发现卡零重叠！）
            var dGuide = UiKit.CreateSkinPanel("DiveGuidePill", root, "UI/Studio/Pills/pill_gold", Color.white, true);
            dGuide.raycastTarget = false;
            dGuide.rectTransform.SetAnchors(0.055f, 0.735f, 0.945f, 0.790f);
            _diveGuideTxt = UiKit.CreateText("GuideTxt", dGuide.transform, "左手滑屏游近小鱼，直接点鱼或拖拉【鱼叉】瞄射！",
                UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
            _diveGuideTxt.rectTransform.SetAnchors(0.04f, 0.06f, 0.96f, 0.94f);
            _diveGuideObj = dGuide.gameObject;
            _diveGuideObj.SetActive(false);

            // 首潜手绘柔和光波 + 潜水手套指引导航（位于左下开阔水域，避让浅海鱼群！）
            var jGhost = UiKit.CreateImage("JoyGhost", root, UiKit.LoadArtSprite("Vfx/fx_bubble_glow") ?? UiKit.SoftAuraSprite, new Color(0.84f, 0.98f, 1f, 0.62f));
            jGhost.raycastTarget = false;
            _joyGhostRt = jGhost.rectTransform;
            _joyGhostRt.anchorMin = new Vector2(0.21f, 0.215f);
            _joyGhostRt.anchorMax = new Vector2(0.21f, 0.215f);
            _joyGhostRt.sizeDelta = new Vector2(142f, 142f);
            var jgHand = UiKit.CreateImage("Hand", _joyGhostRt, UiKit.LoadArtSprite("UI/Icons/icon_touch_hand") ?? UiKit.CircleSprite, Color.white);
            jgHand.preserveAspect = true;
            jgHand.raycastTarget = false;
            _joyGhostKnob = jgHand.rectTransform;
            _joyGhostKnob.sizeDelta = new Vector2(92f, 92f);
            UiKit.CreateText("JHint", _joyGhostRt, "滑屏游动 · 点鱼射叉", 26, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.OceanOutline)
                .rectTransform.SetAnchors(-0.55f, -0.44f, 1.55f, -0.02f);
            _joyGhostRt.gameObject.SetActive(false);

            // 左上捕鱼发现卡片（与右上黄铜雷达严格分居左右，绝不重叠！）
            var cCard = UiKit.CreateSkinPanel("CatchCard", root, "UI/ui_card_gold", Color.white, true);
            cCard.raycastTarget = false;
            cCard.rectTransform.SetAnchors(0.025f, 0.806f, 0.500f, 0.874f);
            _catchFishImg = UiKit.CreateImage("CFish", cCard.transform, UiKit.LoadArtSprite("Sprites/fish_clown"));
            _catchFishImg.raycastTarget = false;
            _catchFishImg.rectTransform.SetAnchors(0.04f, 0.10f, 0.30f, 0.90f);
            _catchTitleTxt = UiKit.CreateText("CT", cCard.transform, "小丑鱼 ★★★", 28, UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
            _catchTitleTxt.rectTransform.SetAnchors(0.32f, 0.48f, 0.96f, 0.92f);
            _catchSubTxt = UiKit.CreateText("CS", cCard.transform, "1.2kg · 已入渔箱", UiKit.FontMin, UiKit.InkCaramel, TextAnchor.MiddleLeft, false, false);
            _catchSubTxt.rectTransform.SetAnchors(0.32f, 0.08f, 0.96f, 0.50f);
            _catchCardObj = cCard.gameObject;
            _catchCardObj.SetActive(false);

            // 水压超限警示胶囊（位于发现卡与雷达之下）
            var pBan = UiKit.CreateSkinPanel("PressureWarn", root, "UI/Studio/Pills/pill_crimson", Color.white, true);
            pBan.raycastTarget = false;
            pBan.rectTransform.SetAnchors(0.12f, 0.742f, 0.88f, 0.788f);
            UiKit.CreateText("PTxt", pBan.transform, "超过安全水深 · 氧气消耗加倍！", UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.04f, 0.04f, 0.96f, 0.96f);
            _pressureBanner = pBan.gameObject;
            _pressureBanner.SetActive(false);

            // Boss 雕塑血条
            var bossCard = UiKit.CreateSkinPanel("BossBar", root, "UI/ui_dive_housing", Color.white, true);
            bossCard.raycastTarget = false;
            bossCard.rectTransform.SetAnchors(0.08f, 0.728f, 0.92f, 0.798f);
            _bossNameTxt = UiKit.CreateText("BName", bossCard.transform, "巨齿白鲨·铁颚", 28, new Color(1f, 0.88f, 0.44f), TextAnchor.MiddleLeft, true, true);
            _bossNameTxt.rectTransform.SetAnchors(0.05f, 0.50f, 0.95f, 0.94f);
            var bTrack = UiKit.CreateSkinPanel("BTrack", bossCard.transform, "UI/ui_bar_track", Color.white, true);
            bTrack.rectTransform.SetAnchors(0.05f, 0.14f, 0.95f, 0.46f);
            _bossHpFill = UiKit.CreateSkinPanel("BFill", bTrack.transform, "UI/ui_bar_fill_gold", Color.white, true);
            _bossHpFill.rectTransform.SetAnchors(0.01f, 0.10f, 0.99f, 0.90f);
            _bossBarObj = bossCard.gameObject;
            _bossBarObj.SetActive(false);

            // 靠近紧急逃生舱 / 水面时的浮空快捷返航按钮（严格位于战斗轮盘之上 y >= 0.295）
            var podBtn = UiKit.CreateSkinButton("EscapePodCta", root, "UI/ui_btn_jade", "乘坐逃生舱返航", Color.white, 30, () =>
            {
                if (_sim == null) return;
                if (_sim.NearEscapePod != null)
                {
                    if (_sim.ActivateNearestEscapePod())
                    {
                        AudioManager.Instance?.Play("sfx_dive_splash", 1.0f);
                        _app.OnDiveComplete(_sim);
                    }
                }
                else if (_sim.NearSurface || (_sim.IsFirstDayTutorial && _sim.Bag.Count >= 3))
                {
                    AudioManager.Instance?.Play("sfx_dive_splash", 0.9f);
                    _sim.SurfaceSafely();
                    _app.OnDiveComplete(_sim);
                }
            }, "UI/Icons/icon_anchor_home", true, true);
            podBtn.GetComponent<RectTransform>().SetAnchors(0.14f, 0.298f, 0.86f, 0.368f);
            _escapePodBtnObj = podBtn.gameObject;
            _escapePodBtnTxt = podBtn.GetComponentInChildren<Text>();
            _escapePodBtnObj.SetActive(false);

            // 大鱼拉扯角力条（贴近鱼群搏斗焦点，狂点屏幕任意处拉鱼！）
            var stCard = UiKit.CreateSkinPanel("StruggleCard", root, "UI/ui_wood_sign", Color.white, true);
            stCard.raycastTarget = false;
            stCard.rectTransform.SetAnchors(0.11f, 0.298f, 0.89f, 0.376f);
            UiKit.CreateText("STxt", stCard.transform, "大鱼上钩！连点屏幕把大鱼拽进背篓！", 28, new Color(1f, 0.94f, 0.46f), TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline)
                .rectTransform.SetAnchors(0.04f, 0.48f, 0.96f, 0.94f);
            var stTrack = UiKit.CreateSkinPanel("STrack", stCard.transform, "UI/ui_bar_track", Color.white, true);
            stTrack.rectTransform.SetAnchors(0.06f, 0.14f, 0.94f, 0.44f);
            _struggleFill = UiKit.CreateSkinPanel("SFill", stTrack.transform, "UI/ui_bar_fill_green", Color.white, true);
            _struggleFill.rectTransform.SetAnchors(0.01f, 0.10f, 0.40f, 0.90f);
            _struggleObj = stCard.gameObject;
            _struggleObj.SetActive(false);

            // === 右下角极简航海圆形狩猎轮盘（完全解放左侧 55% 海域给左手滑屏，绝不再在左下塞黑框！）===
            // 1) 冲刺脚蹼圆轮
            var dashBtn = CreateWheelButton("DashBtn", root, "UI/ui_wheel_cyan", "UI/Icons/icon_fin_boost", "冲刺", null);
            dashBtn.GetComponent<RectTransform>().SetAnchors(0.558f, 0.036f, 0.720f, 0.128f);
            var dashTr = dashBtn.gameObject.AddComponent<EventTrigger>();
            AddTrigger(dashTr, EventTriggerType.PointerDown, _ =>
            {
                _dashHeld = true;
                if (_joyInput.sqrMagnitude < 0.04f && _dashTipCooldown <= 0f)
                {
                    _dashTipCooldown = 2.6f;
                    UiKit.SpawnFloatingToast("左手滑屏游动时按住【冲刺】可加速甩开鲨鱼！", new Vector2(0f, 120f), new Color(0.66f, 0.96f, 1f), 28);
                }
            });
            AddTrigger(dashTr, EventTriggerType.PointerUp, _ => _dashHeld = false);
            AddTrigger(dashTr, EventTriggerType.PointerExit, _ => _dashHeld = false);

            // 2) 近战潜水刀圆轮
            var knifeBtn = CreateWheelButton("KnifeBtn", root, "UI/ui_wheel_crimson", "UI/Icons/icon_knife", "近斩", () =>
            {
                if (_sim != null && _sim.SwingKnife())
                {
                    AudioManager.Instance?.Play("sfx_knife_slash", 0.95f);
                    PlatformService.VibrateLight();
                }
            });
            knifeBtn.GetComponent<RectTransform>().SetAnchors(0.558f, 0.144f, 0.720f, 0.236f);

            // 3) 战术副武器圆轮（仅拾取或装备副武器后高亮显现，平时隐藏防满屏冗余按钮！）
            _secBtn = CreateWheelButton("SecondaryBtn", root, "UI/ui_wheel_jade", "UI/Icons/icon_gun_secondary", "副武", () =>
            {
                if (_sim == null) return;
                if (_sim.FireSecondaryWeapon())
                {
                    AudioManager.Instance?.Play("sfx_harpoon_fire", 0.92f, 1.18f);
                    PlatformService.VibrateMedium();
                }
            });
            _secBtn.GetComponent<RectTransform>().SetAnchors(0.768f, 0.180f, 0.954f, 0.284f);
            _secBtnBg = _secBtn.GetComponent<Image>();
            _secBtnLbl = _secBtn.GetComponentInChildren<Text>();
            _secBtn.gameObject.SetActive(false);

            // 4) 核心黄金鱼叉主轮（按住拖曳 360° 缓时瞄准 · 松手劲射！）
            var fireWheel = UiKit.CreateImage("HarpoonBtn", root, UiKit.LoadArtSprite("UI/ui_wheel_amber"));
            fireWheel.preserveAspect = true;
            fireWheel.rectTransform.SetAnchors(0.735f, 0.032f, 0.970f, 0.166f);
            fireWheel.gameObject.AddComponent<PressBounceFx>();

            var harpIc = UiKit.CreateImage("HarpIc", fireWheel.transform, UiKit.LoadArtSprite("UI/Icons/icon_harpoon_gold"));
            harpIc.raycastTarget = false;
            harpIc.rectTransform.SetAnchors(0.20f, 0.42f, 0.80f, 0.88f);
            UiKit.CreateText("HLbl", fireWheel.transform, "拖瞄射叉", 26, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline)
                .rectTransform.SetAnchors(0.06f, 0.12f, 0.94f, 0.42f);

            var aimTr = fireWheel.gameObject.AddComponent<EventTrigger>();
            AddTrigger(aimTr, EventTriggerType.PointerDown, OnHarpoonDown);
            AddTrigger(aimTr, EventTriggerType.Drag, OnHarpoonDrag);
            AddTrigger(aimTr, EventTriggerType.PointerUp, OnHarpoonUp);

            var hPulse = UiKit.CreateImage("HarpoonPulse", fireWheel.transform, UiKit.RingSprite, new Color(1f, 0.92f, 0.34f, 0.95f));
            hPulse.raycastTarget = false;
            _harpoonPulseRing = hPulse.rectTransform;
            _harpoonPulseRing.SetAnchors(-0.10f, -0.10f, 1.10f, 1.10f);
            _harpoonPulseRing.gameObject.SetActive(false);
        }

        void OnTopReturnClicked()
        {
            if (_sim == null) return;
            if (_sim.IsSafeReturnAvailable || _sim.Bag.Count == 0)
            {
                AudioManager.Instance?.Play("sfx_dive_splash", 0.85f);
                _sim.SurfaceSafely();
                _app.OnDiveComplete(_sim);
                return;
            }
            // 深水未近逃生舱且背包有鱼：提示上浮策略，还原原版深海风险-回报张力！
            if (_hudLayer != null) _hudLayer.SetActive(false);
            if (_retreatBodyTxt != null)
            {
                _retreatBodyTxt.text =
                    $"当前水深 {_sim.DiverDepth:F1}m，背包携有 {_sim.Bag.Count} 条鲜鱼（估价 {_sim.EstimateBagValue()} 金）！\n" +
                    $"游回水面或 44m/92m 逃生舱可全员带回；紧急弃重上浮将仅保留最贵 1 条。";
            }
            if (_retreatModal != null) _retreatModal.SetActive(true);
        }

        void BuildRetreatConfirmModal(Transform root)
        {
            var bg = UiKit.CreatePanel("RetreatModal", root, new Color(0.03f, 0.08f, 0.14f, 0.80f), false);
            UiKit.Stretch(bg.rectTransform);
            _retreatModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.06f, 0.25f, 0.94f, 0.75f);
            UiKit.AttachModalPop(card.gameObject);
            UiKit.CreateRibbonHeader(card.transform, "紧 急 上 浮 确 认", "UI/ui_banner_warm");

            _retreatBodyTxt = UiKit.CreateText("Body", card.transform, "", 28, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            _retreatBodyTxt.rectTransform.SetAnchors(0.07f, 0.45f, 0.93f, 0.84f);

            var keepBtn = UiKit.CreateSkinButton("ContinueDive", card.transform, "UI/ui_btn_jade", "继续游回水面 / 逃生舱（保全部）",
                Color.white, 28, () =>
                {
                    _retreatModal.SetActive(false);
                    if (_hudLayer != null) _hudLayer.SetActive(true);
                }, null, true, true);
            keepBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.24f, 0.92f, 0.39f);

            var dropBtn = UiKit.CreateSkinButton("DropReturn", card.transform, "UI/Studio/Ad/ui_btn_soft_cream", "紧急上浮（仅留最贵 1 条返航）",
                UiKit.InkSub, 26, () =>
                {
                    _retreatModal.SetActive(false);
                    if (_hudLayer != null) _hudLayer.SetActive(true);
                    AudioManager.Instance?.Play("sfx_dive_splash", 0.85f);
                    _sim.GiveUpRescueKeepOne();
                    _app.OnDiveComplete(_sim);
                }, null, true, false);
            dropBtn.GetComponent<RectTransform>().SetAnchors(0.12f, 0.07f, 0.88f, 0.20f);

            _retreatModal.SetActive(false);
        }

        static Image CreateScrollBg(string name, Transform parent, Sprite sp, bool flippedSecond)
        {
            var img = UiKit.CreateImage(name, parent, sp);
            img.preserveAspect = false;
            img.raycastTarget = false;
            if (!flippedSecond)
            {
                UiKit.Stretch(img.rectTransform);
            }
            else
            {
                img.rectTransform.SetAnchors(0f, -1f, 1f, 0f);
                img.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            }
            return img;
        }

        static Button CreateWheelButton(string name, Transform parent, string wheelArt, string iconArt, string label, Action onClick)
        {
            var img = UiKit.CreateImage(name, parent, UiKit.LoadArtSprite(wheelArt) ?? UiKit.CircleSprite);
            img.preserveAspect = true;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            img.gameObject.AddComponent<PressBounceFx>();

            var ic = UiKit.CreateImage("Ic", img.transform, UiKit.LoadArtSprite(iconArt));
            ic.raycastTarget = false;
            ic.rectTransform.SetAnchors(0.23f, 0.44f, 0.77f, 0.86f);

            UiKit.CreateText("Lbl", img.transform, label, UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.OceanOutline)
                .rectTransform.SetAnchors(0.08f, 0.14f, 0.92f, 0.43f);

            if (onClick != null)
            {
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    PlatformService.VibrateLight();
                    onClick();
                });
            }
            return btn;
        }

        void OnHarpoonDown(BaseEventData data)
        {
            if (_sim == null) return;
            if (_sim.StrugglingFishId >= 0)
            {
                _sim.YankStrugglingFish();
                AudioManager.Instance?.Play("sfx_fish_hit", 0.88f, 1.12f);
                PlatformService.VibrateLight();
                return;
            }
            var pe = (PointerEventData)data;
            _aimDragActive = true;
            _aimPointerDownPos = pe.position;
            _aimPointerDownTime = Time.unscaledTime;
            _aimPointerMoved = false;
            _sim.SetAiming(true);
        }

        void OnHarpoonDrag(BaseEventData data)
        {
            if (!_aimDragActive || _sim == null) return;
            var pe = (PointerEventData)data;
            Vector2 delta = pe.position - _aimPointerDownPos;
            if (delta.sqrMagnitude >= 16f * 16f)
            {
                _aimPointerMoved = true;
                _sim.SetAiming(true, delta.x, -delta.y);
            }
        }

        void OnHarpoonUp(BaseEventData data)
        {
            if (!_aimDragActive || _sim == null) return;
            _aimDragActive = false;
            bool quickTap = !_aimPointerMoved && (Time.unscaledTime - _aimPointerDownTime < 0.22f);
            bool fired = quickTap
                ? _sim.FireHarpoon(null, null)
                : _sim.FireHarpoon(_sim.AimDirX, _sim.AimDirY);
            if (fired)
            {
                _harpoonRecoilTimer = 0.14f;
                AudioManager.Instance?.Play("sfx_harpoon_fire", 0.92f);
                PlatformService.VibrateLight();
            }
        }

        void BuildChestModal(Transform root)
        {
            var bg = UiKit.CreatePanel("ChestModal", root, new Color(0.02f, 0.06f, 0.14f, 0.82f), false);
            UiKit.Stretch(bg.rectTransform);
            _chestModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.055f, 0.15f, 0.945f, 0.84f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "沉 船 神 兵（3 选 1）", "UI/ui_banner_warm");

            _chestListRoot = UiKit.CreateRect("List", card.transform);
            _chestListRoot.SetAnchors(0.055f, 0.22f, 0.945f, 0.88f);

            var allBtn = UiKit.CreateAdButton("AllAd", card.transform, "三项神兵全都要", true, 32, () =>
            {
                _app.RequestRewardedAd("dive_chest_take_all", "沉船神兵三项全收，火力拉满横扫深海！", () =>
                {
                    _sim.PickAllChestPerksViaAd();
                    _chestModal.SetActive(false);
                    if (_hudLayer != null) _hudLayer.SetActive(true);
                    VfxOverlay.Instance?.SpawnUpgradeCelebration(Vector2.zero);
                    UiKit.SpawnFloatingToast("三项神兵全部觉醒！", new Vector2(0, 140), new Color(1f, 0.92f, 0.42f), 36);
                });
            });
            allBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.055f, 0.92f, 0.185f);

            _chestModal.SetActive(false);
        }

        void BuildRescueModal(Transform root)
        {
            var bg = UiKit.CreatePanel("RescueModal", root, new Color(0.04f, 0.02f, 0.06f, 0.86f), false);
            UiKit.Stretch(bg.rectTransform);
            _rescueModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.055f, 0.22f, 0.945f, 0.79f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "氧 气 告 急 ！", "UI/ui_banner_crimson");

            var ic = UiKit.CreateImage("DroneIc", card.transform, UiKit.LoadArtSprite("UI/Icons/icon_airlift"));
            ic.rectTransform.SetAnchors(0.36f, 0.64f, 0.64f, 0.88f);

            _rescueSummaryTxt = UiKit.CreateText("Summary", card.transform, "", 28, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            _rescueSummaryTxt.rectTransform.SetAnchors(0.07f, 0.42f, 0.93f, 0.64f);

            var rescueBtn = UiKit.CreateAdButton("RescueAd", card.transform, "无人机救援 · 满氧保鱼获", false, 30, () =>
            {
                _app.RequestRewardedAd("dive_rescue_drone", "紧急救援无人机：满氧护盾 5 秒并保住全部鲜鱼！", () =>
                {
                    _sim.RescueDroneReviveViaAd();
                    _rescueModal.SetActive(false);
                    if (_hudLayer != null) _hudLayer.SetActive(true);
                    UiKit.SpawnFloatingToast("救援满氧！全部鱼获已保住！", new Vector2(0, 140), new Color(0.52f, 1f, 0.78f), 36);
                });
            });
            rescueBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.21f, 0.92f, 0.37f);

            var giveUpBtn = UiKit.CreateSkinButton("GiveUp", card.transform, "UI/Studio/Ad/ui_btn_soft_cream",
                "放弃救援（仅留 1 条返航）", UiKit.InkSub, UiKit.FontMin, () =>
                {
                    _rescueModal.SetActive(false);
                    if (_hudLayer != null) _hudLayer.SetActive(true);
                    _sim.GiveUpRescueKeepOne();
                    _app.OnDiveComplete(_sim);
                }, null, true, false);
            giveUpBtn.GetComponent<RectTransform>().SetAnchors(0.14f, 0.06f, 0.86f, 0.175f);

            _rescueModal.SetActive(false);
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        public void BeginDive(PlayerProgress progress)
        {
            _sim = new DiveSim(progress, Environment.TickCount);
            _camDepth = _sim.DiverDepth;
            _joyActive = false;
            _oceanDragged = false;
            _joyInput = Vector2.zero;
            _dashHeld = false;
            _aimDragActive = false;
            _hurtFlashAlpha = 0f;
            _cargoPopTimer = 0f;
            _lastBagCount = 0;
            _heartbeatTimer = 0f;
            if (_hypoxiaVignette != null) _hypoxiaVignette.gameObject.SetActive(false);
            if (_hurtFlashOverlay != null) _hurtFlashOverlay.gameObject.SetActive(false);
            _joyBase.gameObject.SetActive(false);
            _chestModal.SetActive(false);
            _rescueModal.SetActive(false);
            if (_retreatModal != null) _retreatModal.SetActive(false);
            if (_hudLayer != null) _hudLayer.SetActive(true);
            _catchCardObj.SetActive(false);
            _catchCardTimer = 0f;
            _harpoonRecoilTimer = 0f;
            _dashTipCooldown = 0f;

            RebuildEntityVisuals();
            SyncVisuals();
        }

        void RebuildEntityVisuals()
        {
            for (int i = 0; i < _kelpViews.Count; i++) if (_kelpViews[i] != null) Destroy(_kelpViews[i].gameObject);
            _kelpViews.Clear();
            for (int i = 0; i < _reefViews.Count; i++) if (_reefViews[i] != null) Destroy(_reefViews[i].gameObject);
            _reefViews.Clear();
            for (int i = 0; i < _updraftViews.Count; i++) if (_updraftViews[i] != null) Destroy(_updraftViews[i].gameObject);
            _updraftViews.Clear();
            foreach (var kv in _fishViews) if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject);
            _fishViews.Clear();
            foreach (var kv in _propViews) if (kv.Value != null) Destroy(kv.Value.gameObject);
            _propViews.Clear();

            // 1. 渲染上升气泡洋流柱
            for (int i = 0; i < _sim.Updrafts.Count; i++)
            {
                var u = _sim.Updrafts[i];
                var col = UiKit.CreatePanel("Updraft_" + u.Id, _worldLayer, new Color(0.56f, 0.94f, 1f, 0.15f), true);
                col.raycastTarget = false;
                var rt = col.rectTransform;
                float midD = (u.DepthTop + u.DepthBottom) * 0.5f;
                float h = (u.DepthBottom - u.DepthTop) * PixelsPerUnit;
                rt.sizeDelta = new Vector2(u.HalfW * 2f * PixelsPerUnit, h);
                rt.anchoredPosition = new Vector2(u.X * PixelsPerUnit, -midD * PixelsPerUnit);
                _updraftViews.Add(rt);
            }

            // 2. 渲染 12 株摇曳水粉海底海草（紧贴峡谷两侧与礁盘，打造真实深海生态氛围）
            var kelpSp = UiKit.LoadArtSprite("Sprites/prop_kelp");
            if (kelpSp != null)
            {
                float[] kelpXs = { -5.1f, 4.9f, -4.4f, 5.2f, -3.6f, 4.2f, -5.0f, 4.7f, -4.0f, 5.0f, -4.6f, 4.4f };
                float[] kelpDs = { 9.5f, 13.0f, 22.5f, 31.0f, 43.0f, 54.0f, 67.0f, 79.0f, 94.0f, 108.0f, 122.0f, 136.0f };
                for (int i = 0; i < kelpXs.Length; i++)
                {
                    var k = UiKit.CreateImage("Kelp_" + i, _worldLayer, kelpSp, new Color(0.92f, 1f, 0.96f, 0.90f));
                    k.raycastTarget = false;
                    var krt = k.rectTransform;
                    krt.pivot = new Vector2(0.5f, 0.08f);
                    float sz = 148f + (i % 3) * 32f;
                    krt.sizeDelta = new Vector2(sz * 0.74f, sz);
                    krt.anchoredPosition = new Vector2(kelpXs[i] * PixelsPerUnit, -kelpDs[i] * PixelsPerUnit);
                    _kelpViews.Add(krt);
                }
            }

            // 3. 渲染实体珊瑚礁石障碍（100% 源自背景水粉岩体纹理采样）
            var reefSpA = UiKit.LoadArtSprite("Sprites/reef_obstacle_a");
            var reefSpB = UiKit.LoadArtSprite("Sprites/reef_obstacle_b");
            for (int i = 0; i < _sim.Reefs.Count; i++)
            {
                var r = _sim.Reefs[i];
                var img = UiKit.CreateImage("Reef_" + r.Id, _worldLayer, r.Variant == 0 ? reefSpA : reefSpB);
                img.preserveAspect = true;
                img.raycastTarget = false;
                float reefW = r.Variant == 0 ? r.HalfW * 2.15f * PixelsPerUnit : r.HalfH * 2.10f * PixelsPerUnit * 0.72f;
                float reefH = r.Variant == 0 ? reefW * 0.625f : r.HalfH * 2.10f * PixelsPerUnit;
                img.rectTransform.sizeDelta = new Vector2(reefW, reefH);
                img.rectTransform.anchoredPosition = new Vector2(r.X * PixelsPerUnit, -r.Depth * PixelsPerUnit);
                _reefViews.Add(img.rectTransform);
            }

            // 4. 渲染全 6 类海底道具（氧贝 / 神兵金箱 / 战术武器箱 / 紧急逃生舱 / 调味料箱 / 弹药箱）
            for (int i = 0; i < _sim.Props.Count; i++)
            {
                var prop = _sim.Props[i];
                string sp = prop.Kind == OceanPropKind.PerkChest ? "Sprites/prop_chest"
                          : prop.Kind == OceanPropKind.WeaponCrate ? "Sprites/prop_weapon_crate"
                          : prop.Kind == OceanPropKind.EscapePod ? "Sprites/prop_escape_pod"
                          : prop.Kind == OceanPropKind.IngredientBox ? "Sprites/prop_ingredient_box"
                          : prop.Kind == OceanPropKind.AmmoBox ? "Sprites/prop_ammo_box"
                          : "Sprites/prop_oxygen";
                var img = UiKit.CreateImage("Prop_" + prop.InstanceId, _worldLayer, UiKit.LoadArtSprite(sp));
                img.raycastTarget = false;
                float sz = prop.Kind == OceanPropKind.EscapePod ? 152f
                         : prop.Kind == OceanPropKind.PerkChest ? 124f
                         : prop.Kind == OceanPropKind.WeaponCrate ? 114f
                         : (prop.Kind == OceanPropKind.IngredientBox || prop.Kind == OceanPropKind.AmmoBox) ? 102f : 86f;
                img.rectTransform.sizeDelta = new Vector2(sz, sz);
                _propViews[prop.InstanceId] = img.rectTransform;
            }

            // 5. 渲染鱼群（合理区分小鱼/大鱼/Boss体量，确保英雄潜水员视觉焦距清晰领先浅海小鱼！）
            for (int i = 0; i < _sim.Fishes.Count; i++)
            {
                var f = _sim.Fishes[i];
                var rt = UiKit.CreateRect("Fish_" + f.InstanceId, _worldLayer);
                float baseSz = f.Def.IsBoss ? 340f : Mathf.Clamp(f.Def.VisualRadius * 145f, 94f, 232f);
                // 荧光水母采用竖长自然伞形比例，避免横向压扁
                rt.sizeDelta = f.Def.Id == "jellyfish"
                    ? new Vector2(baseSz * 0.82f, baseSz * 1.18f)
                    : new Vector2(baseSz, baseSz * 0.72f);

                var body = UiKit.CreateImage("Body", rt, UiKit.LoadArtSprite("Sprites/" + f.Def.SpriteName));
                body.raycastTarget = false;
                UiKit.Stretch(body.rectTransform);

                var hpTrack = UiKit.CreateSkinPanel("HpTrack", rt, "UI/ui_bar_track", Color.white, true);
                hpTrack.raycastTarget = false;
                hpTrack.rectTransform.SetAnchors(0.14f, 0.96f, 0.86f, 1.12f);
                var hpFill = UiKit.CreateSkinPanel("HpFill", hpTrack.transform, "UI/ui_bar_fill_green", Color.white, true);
                hpFill.raycastTarget = false;
                hpFill.rectTransform.SetAnchors(0.02f, 0.12f, 0.98f, 0.88f);
                hpTrack.gameObject.SetActive(false);

                var alert = UiKit.CreateText("Alert", rt, "!", 46, new Color(1f, 0.28f, 0.22f), TextAnchor.MiddleCenter, true, true);
                alert.rectTransform.SetAnchors(0.35f, 0.95f, 0.65f, 1.48f);
                alert.gameObject.SetActive(false);

                var sleep = UiKit.CreateText("Sleep", rt, "ZzZ 活捉", 26, new Color(0.68f, 0.94f, 1f), TextAnchor.MiddleCenter, true, true);
                sleep.rectTransform.SetAnchors(-0.15f, 0.96f, 1.15f, 1.46f);
                sleep.gameObject.SetActive(false);

                // 掠食鱼/鲨鱼红线扑咬预警轨道（看到红道向侧翼冲刺即可触发「极限闪避 · 2× 反杀暴击」！）
                RectTransform dangerLane = null;
                if (f.Def.Aggressive)
                {
                    var dl = UiKit.CreatePanel("DangerLane", rt, new Color(1f, 0.24f, 0.20f, 0.48f), true);
                    dl.raycastTarget = false;
                    dangerLane = dl.rectTransform;
                    dangerLane.anchorMin = new Vector2(0.5f, 0.5f);
                    dangerLane.anchorMax = new Vector2(0.5f, 0.5f);
                    dangerLane.pivot = new Vector2(0f, 0.5f);
                    dangerLane.sizeDelta = new Vector2(f.Def.IsBoss ? 440f : 310f, f.Def.IsBoss ? 44f : 28f);
                    dangerLane.anchoredPosition = Vector2.zero;
                    dangerLane.SetAsFirstSibling();
                    dangerLane.gameObject.SetActive(false);
                }

                _fishViews[f.InstanceId] = new FishVisual
                {
                    Root = rt,
                    Body = body,
                    HpTrack = hpTrack,
                    HpFill = hpFill,
                    AlertObj = alert.gameObject,
                    SleepObj = sleep.gameObject,
                    DangerLane = dangerLane,
                    VisualFlipX = f.FacingRight ? 1f : -1f,
                };
            }

            // 严格分层：随身氧气环 → 锁鱼脉冲环 → 激光准星 → 英雄阿海（永久置顶于所有鱼群之上！）→ 钢索与鱼叉矛头 → 副武器弹道
            _diverStatusRt.SetAsLastSibling();
            _targetLockRt.SetAsLastSibling();
            _aimLineRt.SetAsLastSibling();
            _aimReticleRt.SetAsLastSibling();
            _diverRt.SetAsLastSibling();
            _harpoonLineRt.SetAsLastSibling();
            _harpoonHeadRt.SetAsLastSibling();
            _subBoltRt.SetAsLastSibling();
            _secShotRt.SetAsLastSibling();
        }

        void Update()
        {
            if (_sim == null) return;
            if (VfxOverlay.Instance != null && VfxOverlay.Instance.IsInHitStop) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_catchCardTimer > 0f)
            {
                _catchCardTimer -= dt;
                if (_catchCardTimer <= 0f) _catchCardObj.SetActive(false);
            }
            if (_harpoonRecoilTimer > 0f) _harpoonRecoilTimer = Mathf.Max(0f, _harpoonRecoilTimer - dt);
            if (_dashTipCooldown > 0f) _dashTipCooldown = Mathf.Max(0f, _dashTipCooldown - dt);

            Vector2 move = _joyInput;
            float kx = Input.GetAxisRaw("Horizontal");
            float ky = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(kx) > 0.05f || Mathf.Abs(ky) > 0.05f)
                move = Vector2.ClampMagnitude(new Vector2(kx, ky), 1f);
            bool dash = _dashHeld || Input.GetKey(KeyCode.LeftShift);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.J))
            {
                if (_sim.FireHarpoon()) AudioManager.Instance?.Play("sfx_harpoon_fire", 0.9f);
            }
            if (Input.GetKeyDown(KeyCode.K))
            {
                if (_sim.SwingKnife()) AudioManager.Instance?.Play("sfx_knife_slash", 0.92f);
            }
            if (Input.GetKeyDown(KeyCode.L))
            {
                if (_sim.FireSecondaryWeapon()) AudioManager.Instance?.Play("sfx_harpoon_fire", 0.92f, 1.18f);
            }

            var prevOutcome = _sim.Outcome;
            if (_sim.Outcome == DiveOutcome.Running)
            {
                _sim.Step(dt, move.x, -move.y, dash);
                HandleFrameEvents();
            }

            if (_sim.Outcome != prevOutcome)
            {
                if (_sim.Outcome == DiveOutcome.WaitingChestPick) ShowChestPickModal();
                else if (_sim.Outcome == DiveOutcome.NearDeathPrompt) ShowNearDeathModal();
                else if (_sim.Outcome == DiveOutcome.ReturnedSafely || _sim.Outcome == DiveOutcome.RescuedKeepOne) _app.OnDiveComplete(_sim);
            }

            AnimateAmbientOcean(dt);
            SyncVisuals(dt);
        }

        void HandleFrameEvents()
        {
            for (int i = 0; i < _sim.FrameEvents.Count; i++)
            {
                var ev = _sim.FrameEvents[i];
                Vector2 uiPos = WorldToScreenOffset(ev.X, ev.Depth);
                switch (ev.Kind)
                {
                    case "hit":
                        AudioManager.Instance?.Play("sfx_fish_hit", 0.85f);
                        TriggerShake(0.08f, 6f);
                        VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_splash", uiPos, 132f, new Color(0.92f, 0.99f, 1f, 0.92f), 0.26f, 0.42f, 1.18f);
                        VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", uiPos, 92f, new Color(1f, 0.96f, 0.72f, 0.95f), 0.20f, 0.35f, 1.05f, 0f, 120f);
                        UiKit.SpawnFloatingToast(ev.Label, SafeToastAboveDiver(uiPos, 54f), new Color(1f, 0.92f, 0.44f), 28);
                        break;
                    case "knife_slash":
                        VfxOverlay.Instance?.SpawnKnifeSlash(uiPos, _sim.DiverFacingRight);
                        TriggerShake(0.09f, 7f);
                        break;
                    case "catch":
                        bool isThreeStar = ev.Label.Contains("★★★");
                        if (isThreeStar) AudioManager.Instance?.Play("sfx_crit_burst", 0.94f, 1f + Math.Min(4, Math.Max(0, _sim.CatchStreak - 1)) * 0.04f);
                        else AudioManager.Instance?.PlayCombo("sfx_fish_catch", Math.Max(0, _sim.CatchStreak - 1), 0.94f);
                        PlatformService.VibrateMedium();
                        TriggerShake(0.14f, isThreeStar ? 12f : 9f);
                        VfxOverlay.Instance?.SpawnCatchSplash(uiPos, isThreeStar);
                        UiKit.SpawnFloatingToast(ev.Label, SafeToastAboveDiver(uiPos, 135f), isThreeStar ? new Color(1f, 0.94f, 0.44f) : new Color(0.56f, 1f, 0.76f), 34);
                        ShowCatchDiscoveryCard();
                        if (_sim.Bag.Count > 0)
                        {
                            var latestDef = GameDefs.FindFish(_sim.Bag[_sim.Bag.Count - 1].FishId);
                            if (latestDef != null)
                            {
                                Vector2 packPos = WorldToScreenOffset(_sim.DiverX, _sim.DiverDepth) + new Vector2(0f, -110f);
                                VfxOverlay.Instance?.SpawnFlyingSprite("Sprites/" + latestDef.SpriteName, uiPos, packPos, 84f, 0.44f);
                            }
                        }
                        _cargoPopTimer = 0.34f;
                        break;
                    case "net_burst":
                        AudioManager.Instance?.Play("sfx_crit_burst", 0.92f, 1.08f);
                        VfxOverlay.Instance?.SpawnNetExpand(uiPos);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 60f), new Color(0.68f, 0.98f, 1f), 32);
                        break;
                    case "tranq_sleep":
                        AudioManager.Instance?.Play("sfx_fish_catch", 0.85f, 1.20f);
                        VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_bubble_glow", uiPos, 150f, new Color(0.66f, 0.92f, 1f, 0.92f), 0.45f, 0.4f, 1.3f);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 56f), new Color(0.68f, 0.94f, 1f), 30);
                        break;
                    case "shock_burst":
                        AudioManager.Instance?.Play("sfx_crit_burst", 0.96f, 0.92f);
                        TriggerShake(0.16f, 13f);
                        VfxOverlay.Instance?.SpawnElectricBurst(uiPos);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 56f), new Color(0.56f, 0.96f, 1f), 34);
                        break;
                    case "rock_clink":
                        AudioManager.Instance?.Play("sfx_click", 0.80f, 1.35f);
                        VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", uiPos, 86f, new Color(1f, 0.95f, 0.72f, 0.90f), 0.22f, 0.4f, 1.0f);
                        break;
                    case "weapon_crate":
                        AudioManager.Instance?.Play("sfx_upgrade_levelup", 0.94f);
                        VfxOverlay.Instance?.SpawnUpgradeCelebration(uiPos);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 64f), new Color(1f, 0.92f, 0.46f), 34);
                        break;
                    case "ingredient":
                        AudioManager.Instance?.Play("sfx_coin_ping", 0.92f, 1.15f);
                        VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", uiPos, 118f, new Color(1f, 0.86f, 0.42f, 0.95f), 0.34f, 0.4f, 1.2f);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 54f), new Color(1f, 0.90f, 0.44f), 32);
                        break;
                    case "ammo":
                        AudioManager.Instance?.Play("sfx_upgrade_levelup", 0.86f, 1.10f);
                        VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_bubble_glow", uiPos, 110f, new Color(0.60f, 1f, 0.78f, 0.92f), 0.30f, 0.4f, 1.15f);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 54f), new Color(0.62f, 1f, 0.78f), 32);
                        break;
                    case "hurt":
                        AudioManager.Instance?.Play("sfx_shark_roar", 0.96f);
                        PlatformService.VibrateMedium();
                        TriggerShake(0.28f, 20f);
                        VfxOverlay.Instance?.TriggerHitStop(0.045f);
                        _hurtFlashAlpha = 0.46f;
                        UiKit.SpawnFloatingToast(ev.Label, SafeToastAboveDiver(uiPos, 150f), new Color(1f, 0.34f, 0.30f), 38);
                        break;
                    case "low_o2":
                        AudioManager.Instance?.Play("sfx_shark_roar", 0.72f, 1.32f);
                        PlatformService.VibrateMedium();
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(0f, 230f), new Color(1f, 0.38f, 0.32f), 32);
                        break;
                    case "pressure_warn":
                        AudioManager.Instance?.Play("sfx_click", 0.90f, 0.78f);
                        PlatformService.VibrateLight();
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(0f, 210f), new Color(1f, 0.76f, 0.34f), 30);
                        break;
                    case "oxygen":
                        AudioManager.Instance?.Play("sfx_dive_splash", 0.82f, 1.25f);
                        VfxOverlay.Instance?.SpawnCatchSplash(uiPos, false);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 40f), new Color(0.55f, 0.96f, 1f), 32);
                        break;
                    case "chest":
                        AudioManager.Instance?.Play("sfx_chest_open", 0.95f);
                        VfxOverlay.Instance?.SpawnUpgradeCelebration(uiPos);
                        break;
                    case "boss_alert":
                        AudioManager.Instance?.Play("sfx_shark_roar", 1.0f);
                        AudioManager.Instance?.DuckBgm(2.2f);
                        TriggerShake(0.32f, 16f);
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(0, 260f), new Color(1f, 0.42f, 0.32f), 38);
                        break;
                    case "overweight":
                        UiKit.SpawnFloatingToast("货箱超重！可点顶部【空运清包】！", new Vector2(0, 200f), new Color(1f, 0.82f, 0.34f), 30);
                        break;
                    case "auto_fire":
                        _harpoonRecoilTimer = 0.13f;
                        AudioManager.Instance?.Play("sfx_harpoon_fire", 0.88f, 1.04f);
                        PlatformService.VibrateLight();
                        break;
                    case "perfect_dodge":
                        AudioManager.Instance?.Play("sfx_crit_burst", 0.96f, 1.18f);
                        PlatformService.VibrateMedium();
                        VfxOverlay.Instance?.SpawnElectricBurst(uiPos);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 74f), new Color(1f, 0.94f, 0.38f), 36);
                        break;
                    case "zone_enter":
                        AudioManager.Instance?.Play("sfx_fanfare", 0.82f);
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(0, 220f), new Color(0.62f, 0.98f, 1f), 34);
                        break;
                }
            }
        }

        void ShowCatchDiscoveryCard()
        {
            if (_sim.Bag.Count == 0) return;
            var latest = _sim.Bag[_sim.Bag.Count - 1];
            var def = GameDefs.FindFish(latest.FishId);
            if (def == null) return;
            _catchFishImg.sprite = UiKit.LoadArtSprite("Sprites/" + def.SpriteName);
            _catchTitleTxt.text = $"{def.Name}  <color=#C97A10>{new string('★', Math.Max(1, latest.Stars))}</color>";
            string pTag = latest.MeatPortions > 1 ? $"×{latest.MeatPortions}份" : "×1份";
            _catchSubTxt.text = $"{latest.WeightKg:F1}kg · 刺身 {pTag} · {latest.EstPrice}金";
            _catchCardObj.SetActive(true);
            _catchCardTimer = 2.6f;
        }

        void AnimateAmbientOcean(float dt)
        {
            float t = Time.time;
            // 真实三层地貌平滑淡入切换（0~32m 阳光浅礁 → 32~48m 渐变入沉船海藻林 → 82~98m 渐变入深海荧光遗迹）
            float midAlpha = Mathf.InverseLerp(32f, 48f, _camDepth);
            float abyssAlpha = Mathf.InverseLerp(82f, 98f, _camDepth);
            _reefBgA.color = Color.white;
            _reefBgB.color = Color.white;
            if (_midBgA != null) { _midBgA.color = new Color(1f, 1f, 1f, midAlpha); _midBgB.color = new Color(1f, 1f, 1f, midAlpha); }
            if (_abyssBgA != null) { _abyssBgA.color = new Color(1f, 1f, 1f, abyssAlpha); _abyssBgB.color = new Color(1f, 1f, 1f, abyssAlpha); }

            float scrollNorm = (_camDepth * 0.011f) % 2f;
            float yA = scrollNorm <= 1f ? scrollNorm : scrollNorm - 2f;
            float yB = yA - 1f;
            if (yB < -1f) yB += 2f;
            _reefBgA.rectTransform.SetAnchors(0f, yA, 1f, yA + 1f);
            _reefBgB.rectTransform.SetAnchors(0f, yB, 1f, yB + 1f);
            if (_midBgA != null)
            {
                _midBgA.rectTransform.SetAnchors(0f, yA, 1f, yA + 1f);
                _midBgB.rectTransform.SetAnchors(0f, yB, 1f, yB + 1f);
            }
            if (_abyssBgA != null)
            {
                _abyssBgA.rectTransform.SetAnchors(0f, yA, 1f, yA + 1f);
                _abyssBgB.rectTransform.SetAnchors(0f, yB, 1f, yB + 1f);
            }

            // 远景银鱼群悠然横游
            for (int i = 0; i < _baitSchools.Count; i++)
            {
                float dir = (i % 2 == 0) ? 1f : -1f;
                Vector2 p = _baitSchools[i].anchoredPosition + new Vector2(dir * (98f + i * 22f) * dt, Mathf.Sin(t * 2.4f + i) * 24f * dt);
                if (p.x > 640f) p.x = -640f;
                if (p.x < -640f) p.x = 640f;
                _baitSchools[i].anchoredPosition = p;
                _baitSchools[i].localScale = new Vector3(dir, 1f, 1f);
            }

            // 12 株海底海草自然洋流摇曳
            for (int i = 0; i < _kelpViews.Count; i++)
            {
                float sway = Mathf.Sin(t * (1.8f + (i % 3) * 0.35f) + i * 0.9f) * 7.5f;
                _kelpViews[i].localRotation = Quaternion.Euler(0f, 0f, sway);
            }

            for (int i = 0; i < _bubbles.Count; i++)
            {
                var rt = _bubbles[i];
                var spd = _bubbleSpeeds[i];
                Vector2 p = rt.anchoredPosition + new Vector2(Mathf.Sin(t * 2f + i) * spd.x, spd.y) * dt;
                if (p.y > 960f) { p.y = -960f; p.x = UnityEngine.Random.Range(-460f, 460f); }
                rt.anchoredPosition = p;
            }
        }

        void SyncVisuals(float dt = 0.016f)
        {
            _camDepth = Mathf.Lerp(_camDepth, _sim.DiverDepth, Mathf.Clamp01(dt * 6.5f));
            Vector2 shake = Vector2.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= dt;
                shake = UnityEngine.Random.insideUnitCircle * _shakeMag;
            }
            _worldLayer.anchoredPosition = new Vector2(0f, _camDepth * PixelsPerUnit) + shake;

            if (_sim.KnifeSwingTimer > 0f)
            {
                _diverImg.sprite = _knifeAtkSprite;
            }
            else
            {
                float rate = 4.2f + _sim.DiverSpeedNorm * 6.5f;
                _swimAnimPhase += dt * rate;
                int fIdx = ((int)_swimAnimPhase) & 3;
                if (_swimFrames[fIdx] != null) _diverImg.sprite = _swimFrames[fIdx];
            }

            float swimBob = Mathf.Sin(Time.time * 5.2f) * 7f;
            Vector2 aimDirScreen = new Vector2(_sim.AimDirX, -_sim.AimDirY).normalized;
            Vector2 recoilOff = _harpoonRecoilTimer > 0f ? (-aimDirScreen * (_harpoonRecoilTimer / 0.14f) * 16f) : Vector2.zero;
            _diverRt.anchoredPosition = new Vector2(_sim.DiverX * PixelsPerUnit, -_sim.DiverDepth * PixelsPerUnit + swimBob) + recoilOff;
            if (_diverStatusRt != null)
            {
                _diverStatusRt.anchoredPosition = _diverRt.anchoredPosition;
                if (_cargoPopTimer > 0f) _cargoPopTimer = Mathf.Max(0f, _cargoPopTimer - dt);
                float popSc = _cargoPopTimer > 0f ? (1f + Mathf.Sin((_cargoPopTimer / 0.34f) * Mathf.PI) * 0.14f) : 1f;
                _diverStatusRt.localScale = new Vector3(popSc, popSc, 1f);
            }
            float sx = _sim.DiverFacingRight ? 1f : -1f;
            float pitchDeg = Mathf.Clamp(-_sim.AimDirY * 26f, -24f, 24f) * (_sim.DiverFacingRight ? 1f : -1f);
            _diverRt.localRotation = Quaternion.Euler(0f, 0f, pitchDeg);
            _diverRt.localScale = new Vector3(sx, 1f + Mathf.Sin(Time.time * 6.0f) * 0.025f, 1f);
            _diverImg.color = (_sim.InvulnTimer > 0f && ((int)(Time.time * 14f) % 2 == 0))
                ? new Color(1f, 0.62f, 0.62f, 0.72f) : Color.white;

            // 脚蹼踢水气泡尾流 + 深海暗流压迫声场 + 极限闪避子弹时间青金边缘晕与 BGM 动态调速
            bool slowMo = _sim.DodgeSlowMoTimer > 0f;
            var activeBossNow = _sim.FindActiveBoss();
            bool nearBoss = activeBossNow != null && Mathf.Abs(activeBossNow.Depth - _sim.DiverDepth) < 22f;
            float abyssMix = Mathf.InverseLerp(62f, 92f, _sim.DiverDepth);
            if (nearBoss) abyssMix = Mathf.Max(abyssMix, 0.95f);
            AudioManager.Instance?.SetAbyssAmbience(abyssMix);
            AudioManager.Instance?.SetBgmTempoPitch(slowMo ? 0.84f : Mathf.Lerp(1.0f, 0.91f, abyssMix));
            if (_dodgeVignette != null)
            {
                _dodgeVignette.gameObject.SetActive(slowMo);
                if (slowMo)
                    _dodgeVignette.color = new Color(0.45f, 0.96f, 1f, Mathf.Clamp01(_sim.DodgeSlowMoTimer / 0.65f) * 0.44f);
            }
            if (_sim.Outcome == DiveOutcome.Running && _sim.DiverSpeedNorm > 0.16f)
            {
                _swimBubbleTimer -= dt;
                if (_swimBubbleTimer <= 0f)
                {
                    _swimBubbleTimer = _sim.DiverSpeedNorm > 0.85f ? 0.08f : 0.16f;
                    Vector2 finPos = WorldToScreenOffset(_sim.DiverX - (_sim.DiverFacingRight ? 1.12f : -1.12f), _sim.DiverDepth + 0.12f);
                    Vector2 jitter = new Vector2(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(-10f, 10f));
                    VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_bubble_glow", finPos + jitter,
                        UnityEngine.Random.Range(18f, 30f), new Color(0.88f, 0.99f, 1f, 0.72f),
                        0.55f, 0.55f, 1.15f, 0f, 0f, new Vector2(UnityEngine.Random.Range(-18f, 18f), 78f));
                }
            }

            // 智能锁鱼高亮准星环（牢牢套在即将命中的鱼体上！）
            var locked = _sim.LockedTargetFish;
            bool showLock = locked != null && locked.Alive && _sim.StrugglingFishId < 0;
            _targetLockRt.gameObject.SetActive(showLock);
            if (showLock)
            {
                _targetLockRt.anchoredPosition = new Vector2(locked.X * PixelsPerUnit, -locked.Depth * PixelsPerUnit);
                float lkSz = Mathf.Clamp(locked.Def.VisualRadius * 168f, 108f, 240f);
                _targetLockRt.sizeDelta = new Vector2(lkSz, lkSz);
                float lkPulse = 0.94f + 0.09f * Mathf.Sin(Time.time * 8f);
                _targetLockRt.localScale = new Vector3(lkPulse, lkPulse, 1f);
                _targetLockRt.localRotation = Quaternion.Euler(0f, 0f, -Time.time * 64f);
                if (_autoChargeRing != null)
                {
                    _autoChargeRing.fillAmount = Mathf.Clamp01(_sim.AutoFireCharge01);
                    _autoChargeRing.color = _sim.CounterCritReady ? new Color(1f, 0.88f, 0.22f, 0.98f) : new Color(0.45f, 1f, 0.78f, 0.92f);
                }
            }

            // AAA 精密激光线 + 旋转青金准星
            float aimDeg = Mathf.Atan2(-_sim.AimDirY, _sim.AimDirX) * Mathf.Rad2Deg;
            float beamLen = _sim.IsAiming ? 310f : 195f;
            Vector2 muzzle = _diverRt.anchoredPosition + aimDirScreen * 72f;
            _aimLineRt.anchoredPosition = muzzle;
            _aimLineRt.localRotation = Quaternion.Euler(0, 0, aimDeg);
            _aimLineRt.sizeDelta = new Vector2(beamLen - 54f, _sim.IsAiming ? 5.0f : 3.2f);
            _aimLineImg.color = _sim.IsAiming ? new Color(1f, 0.90f, 0.34f, 0.92f) : new Color(0.62f, 0.98f, 1f, 0.56f);

            _aimReticleRt.anchoredPosition = _diverRt.anchoredPosition + aimDirScreen * beamLen;
            _aimReticleRt.localRotation = Quaternion.Euler(0, 0, Time.time * (_sim.IsAiming ? 120f : 42f));
            float rScale = _sim.IsAiming ? (1.08f + 0.08f * Mathf.Sin(Time.time * 12f)) : 0.86f;
            _aimReticleRt.localScale = new Vector3(rScale, rScale, 1f);
            _aimReticleImg.color = _sim.IsAiming ? new Color(1f, 0.90f, 0.32f, 1f) : new Color(0.84f, 0.99f, 1f, 0.82f);

            // 实体钢索 + 倒刺钢叉矛头
            bool bActive = _sim.MainBolt.Active;
            _harpoonLineRt.gameObject.SetActive(bActive);
            _harpoonHeadRt.gameObject.SetActive(bActive);
            if (bActive)
            {
                Vector2 p0 = _diverRt.anchoredPosition;
                Vector2 p1 = new Vector2(_sim.MainBolt.X * PixelsPerUnit, -_sim.MainBolt.Depth * PixelsPerUnit);
                Vector2 delta = p1 - p0;
                float boltDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                _harpoonLineRt.anchoredPosition = p0;
                _harpoonLineRt.sizeDelta = new Vector2(delta.magnitude, 4.2f);
                _harpoonLineRt.localRotation = Quaternion.Euler(0, 0, boltDeg);
                _harpoonHeadRt.anchoredPosition = p1;
                _harpoonHeadRt.localRotation = Quaternion.Euler(0, 0, boltDeg);
            }
            _subBoltRt.gameObject.SetActive(_sim.SubBolt.Active);
            if (_sim.SubBolt.Active)
            {
                _subBoltRt.anchoredPosition = new Vector2(_sim.SubBolt.X * PixelsPerUnit, -_sim.SubBolt.Depth * PixelsPerUnit);
                float subDeg = Mathf.Atan2(-_sim.SubBolt.DirY, _sim.SubBolt.DirX) * Mathf.Rad2Deg;
                _subBoltRt.localRotation = Quaternion.Euler(0, 0, subDeg);
            }

            _secShotRt.gameObject.SetActive(_sim.SecShot.Active);
            if (_sim.SecShot.Active)
            {
                _secShotRt.anchoredPosition = new Vector2(_sim.SecShot.X * PixelsPerUnit, -_sim.SecShot.Depth * PixelsPerUnit);
                _secShotImg.color = _sim.SecShot.Kind == SecondaryWeaponKind.NetGun
                    ? new Color(1f, 0.92f, 0.50f, 1f) : new Color(0.45f, 0.96f, 1f, 1f);
            }

            for (int i = 0; i < _sim.Props.Count; i++)
            {
                var p = _sim.Props[i];
                if (_propViews.TryGetValue(p.InstanceId, out var rt) && rt != null)
                {
                    rt.gameObject.SetActive(!p.Collected);
                    rt.anchoredPosition = new Vector2(p.X * PixelsPerUnit, -p.Depth * PixelsPerUnit + Mathf.Sin(Time.time * 3f + p.InstanceId) * 6f);
                }
            }

            for (int i = 0; i < _sim.Fishes.Count; i++)
            {
                var f = _sim.Fishes[i];
                if (!_fishViews.TryGetValue(f.InstanceId, out var fv)) continue;
                fv.Root.gameObject.SetActive(f.Alive);
                if (!f.Alive) continue;

                fv.Root.anchoredPosition = new Vector2(f.X * PixelsPerUnit, -f.Depth * PixelsPerUnit);
                fv.VisualFlipX = Mathf.MoveTowards(fv.VisualFlipX, f.FacingRight ? 1f : -1f, dt * 11f);
                float renderFlip = Mathf.Abs(fv.VisualFlipX) < 0.14f ? (f.FacingRight ? 0.14f : -0.14f) : fv.VisualFlipX;
                bool isJelly = f.Def.Id == "jellyfish";
                float wiggle = f.SleepTimer > 0f ? 1f : (1f + Mathf.Sin(f.SwimPhase * (isJelly ? 2.4f : 2.0f)) * (isJelly ? 0.085f : 0.055f));
                float hitSquashX = f.HitFlashTimer > 0f ? 1.18f : 1f;
                float hitSquashY = f.HitFlashTimer > 0f ? 0.84f : 1f;
                fv.Body.rectTransform.localScale = new Vector3(renderFlip * wiggle * hitSquashX, (1f / wiggle) * hitSquashY, 1f);
                float swimTilt = f.SleepTimer > 0f ? 0f : Mathf.Sin(f.SwimPhase * 1.5f) * (isJelly ? 4.5f : 6.0f);
                fv.Body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, swimTilt);

                if (f.SleepTimer > 0f) fv.Body.color = new Color(0.72f, 0.88f, 1f, 0.92f);
                else if (f.HitFlashTimer > 0f) fv.Body.color = new Color(1f, 0.84f, 0.56f, 1f);
                else if (f.StunTimer > 0f) fv.Body.color = new Color(0.55f, 0.90f, 1f, 1f);
                else if (f.TelegraphTimer > 0f) fv.Body.color = new Color(1f, 0.36f, 0.30f, 1f);
                else fv.Body.color = Color.white;

                if (fv.AlertObj != null) fv.AlertObj.SetActive(f.TelegraphTimer > 0f);
                if (fv.SleepObj != null) fv.SleepObj.SetActive(f.SleepTimer > 0f);
                if (fv.DangerLane != null)
                {
                    bool showLane = f.TelegraphTimer > 0f;
                    fv.DangerLane.gameObject.SetActive(showLane);
                    if (showLane)
                    {
                        float deg = Mathf.Atan2(-f.ChargeDirY, f.ChargeDirX) * Mathf.Rad2Deg;
                        fv.DangerLane.localRotation = Quaternion.Euler(0f, 0f, deg);
                        float pulseAlpha = 0.34f + 0.28f * Mathf.Abs(Mathf.Sin(Time.time * 18f));
                        var dlImg = fv.DangerLane.GetComponent<Image>();
                        if (dlImg != null) dlImg.color = new Color(1f, 0.22f, 0.18f, pulseAlpha);
                    }
                }

                bool showHp = f.Hp < f.MaxHp && !f.Def.IsBoss;
                fv.HpTrack.gameObject.SetActive(showHp);
                if (showHp)
                    fv.HpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)f.Hp / Mathf.Max(1, f.MaxHp)), 0.88f);
            }

            // 1. 随身空间化氧气弧 + 背篓实价标签 + 冲刺耐力条（永远贴身可见，绝不被左手拇指遮挡！）
            float o2Ratio = Mathf.Clamp01(_sim.Oxygen / Mathf.Max(1f, _sim.MaxOxygen));
            int o2Pct = Mathf.CeilToInt(o2Ratio * 100f);
            if (_diverO2Ring != null)
            {
                _diverO2Ring.fillAmount = o2Ratio;
                bool lowO2 = o2Ratio < 0.28f;
                bool midO2 = !lowO2 && o2Ratio < 0.48f;
                float ringAlpha = lowO2 ? (0.72f + 0.28f * Mathf.Abs(Mathf.Sin(Time.time * 10f))) : (midO2 ? 0.78f : 0.56f);
                _diverO2Ring.color = lowO2
                    ? new Color(1f, 0.24f, 0.20f, ringAlpha)
                    : (midO2 ? new Color(1f, 0.78f, 0.24f, ringAlpha) : new Color(0.24f, 0.94f, 1f, ringAlpha));
            }
            if (_diverStatusTxt != null)
            {
                int bagVal = _sim.EstimateBagValue();
                if (_sim.Overweight)
                {
                    _diverStatusTxt.text = $"超重! {bagVal}金 快返航";
                    _diverStatusTxt.color = new Color(1f, 0.48f, 0.34f);
                }
                else if (o2Ratio < 0.28f)
                {
                    _diverStatusTxt.text = $"低氧 {o2Pct}% · 携{bagVal}金";
                    _diverStatusTxt.color = new Color(1f, 0.42f, 0.34f);
                }
                else if (_sim.Bag.Count > 0)
                {
                    _diverStatusTxt.text = $"氧{o2Pct}% · {_sim.Bag.Count}条 {bagVal}金";
                    _diverStatusTxt.color = new Color(1f, 0.94f, 0.56f);
                }
                else
                {
                    _diverStatusTxt.text = $"氧{o2Pct}% · {_sim.CargoKg:F0}/{_sim.MaxCargoKg:F0}kg";
                    _diverStatusTxt.color = new Color(0.92f, 0.99f, 1f);
                }
                _lastBagCount = _sim.Bag.Count;
            }
            if (_diverStaminaTrackObj != null)
            {
                bool showStam = _sim.IsDashing || _sim.DashStamina < 0.96f;
                _diverStaminaTrackObj.SetActive(showStam);
                if (showStam && _diverStaminaFill != null)
                    _diverStaminaFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_sim.DashStamina), 0.88f);
            }

            // 2. 全屏低氧心跳红晕 + 受击瞬时红闪（绝不可能莫名其妙暴毙！）
            if (_hypoxiaVignette != null)
            {
                bool showHypoxia = _sim.Outcome == DiveOutcome.Running && (o2Ratio < 0.34f || _sim.PressureWarning);
                _hypoxiaVignette.gameObject.SetActive(showHypoxia);
                if (showHypoxia)
                {
                    float severity = o2Ratio < 0.34f ? Mathf.InverseLerp(0.34f, 0.08f, o2Ratio) : 0.35f;
                    float beat = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * (5.0f + severity * 6.5f)));
                    _hypoxiaVignette.color = new Color(0.95f, 0.14f, 0.12f, Mathf.Lerp(0.18f, 0.56f, severity) * beat);
                    if (o2Ratio < 0.25f)
                    {
                        _heartbeatTimer -= dt;
                        if (_heartbeatTimer <= 0f)
                        {
                            _heartbeatTimer = Mathf.Lerp(0.95f, 0.48f, severity);
                            AudioManager.Instance?.Play("sfx_fish_hit", 0.35f, 0.58f);
                        }
                    }
                }
            }
            if (_hurtFlashOverlay != null)
            {
                if (_hurtFlashAlpha > 0.01f)
                {
                    _hurtFlashAlpha = Mathf.Max(0f, _hurtFlashAlpha - dt * 1.35f);
                    _hurtFlashOverlay.gameObject.SetActive(true);
                    _hurtFlashOverlay.color = new Color(0.96f, 0.16f, 0.12f, _hurtFlashAlpha);
                }
                else if (_hurtFlashOverlay.gameObject.activeSelf)
                {
                    _hurtFlashOverlay.gameObject.SetActive(false);
                }
            }

            // 3. 右上黄铜海蓝宝空间指南针雷达（实时 360° 指向高价猎物 / 沉船箱 / 救命氧贝！）
            if (_radarCardObj != null)
            {
                string rLabel = "";
                float rtx = 0f, rtd = 0f;
                bool rUrgent = false, rTreasure = false;
                bool hasRadar = _sim.Outcome == DiveOutcome.Running
                             && _sim.FindRadarTarget(out rLabel, out rtx, out rtd, out rUrgent, out rTreasure);
                _radarCardObj.SetActive(hasRadar);
                if (hasRadar)
                {
                    float rdx = rtx - _sim.DiverX;
                    float rdy = -(rtd - _sim.DiverDepth);
                    float rDeg = Mathf.Atan2(rdy, rdx) * Mathf.Rad2Deg;
                    if (_radarArrowRt != null) _radarArrowRt.localRotation = Quaternion.Euler(0f, 0f, rDeg);
                    if (_radarLabelTxt != null)
                    {
                        _radarLabelTxt.text = rLabel;
                        _radarLabelTxt.color = rUrgent
                            ? new Color(1f, 0.92f, 0.44f)
                            : (rTreasure ? new Color(0.76f, 1f, 0.88f) : new Color(0.99f, 0.96f, 0.86f));
                    }
                    if (_radarCardBg != null)
                        _radarCardBg.sprite = UiKit.LoadArtSprite(rUrgent ? "UI/Studio/Pills/pill_crimson" : "UI/ui_wood_sign");
                }
            }

            // 4. 战术副武器轮盘仅持有弹药时亮显，平时隐藏保持画面清爽
            bool hasSec = _sim.EquippedWeapon != SecondaryWeaponKind.None && _sim.WeaponAmmo > 0;
            if (_secBtn != null) _secBtn.gameObject.SetActive(hasSec);
            if (hasSec)
            {
                _secBtnBg.sprite = UiKit.LoadArtSprite("UI/ui_wheel_jade");
                _secBtnLbl.color = Color.white;
                _secBtnLbl.text = $"{GameDefs.GetSecondaryWeaponShort(_sim.EquippedWeapon)}×{_sim.WeaponAmmo}";
            }

            _pressureBanner.SetActive(_sim.PressureWarning);
            bool showAirlift = _sim.NearFullCargo || _sim.Bag.Count >= 4;
            _airliftBtnObj.SetActive(showAirlift);
            if (_goalPillObj != null)
            {
                _goalPillObj.SetActive(!showAirlift);
                if (!showAirlift && _goalPillTxt != null)
                {
                    string zoneShort = _sim.InUpdraft ? "上升洋流↑" : GameDefs.GetDepthZoneName(_sim.DiverDepth);
                    if (_sim.IsFirstDayTutorial)
                    {
                        _goalPillTxt.text = _sim.Bag.Count >= 3
                            ? $"{_sim.DiverDepth:F0}m · 满载{_sim.Bag.Count}条可返航"
                            : $"{_sim.DiverDepth:F0}m 浅礁 · 捕鱼 {_sim.Bag.Count}/3";
                    }
                    else
                    {
                        _goalPillTxt.text = $"{_sim.DiverDepth:F0}m {zoneShort} · 货箱{_sim.EstimateBagValue()}金";
                    }
                }
            }

            // 动态切换左上角返航牌匾（安全水面/逃生舱/首潜满3条 = 翡翠绿牌安全返航；深水携带渔获 = 朱漆牌紧急上浮确认）
            bool safeRet = _sim.IsSafeReturnAvailable || _sim.Bag.Count == 0;
            if (_surfaceBtnImg != null)
                _surfaceBtnImg.sprite = UiKit.LoadArtSprite(safeRet ? "UI/ui_btn_jade" : "UI/ui_btn_amber");
            if (_surfaceBtnTxt != null)
                _surfaceBtnTxt.text = safeRet ? (_sim.Bag.Count > 0 ? $"携{_sim.EstimateBagValue()}金返航" : "安全返航") : "紧急上浮";

            // 首日潜海 3 步交互教学（真正的主动狩猎：滑屏游近 → 点鱼直射/拖拉鱼叉瞄射 → 满载返航开店！）
            if (_sim.IsFirstDayTutorial && _diveGuideObj != null)
            {
                bool hideGuideForModal = (_chestModal != null && _chestModal.activeSelf) || (_rescueModal != null && _rescueModal.activeSelf);
                _diveGuideObj.SetActive(!hideGuideForModal);
                float pulse = 0.92f + 0.14f * Mathf.Sin(Time.time * 7.5f);

                if (!_sim.HasMovedEver)
                {
                    _diveGuideTxt.text = "第 1/3 步：左手滑屏游近鱼群，直接点鱼或拖拉【鱼叉】瞄射！";
                    if (_joyGhostRt != null)
                    {
                        _joyGhostRt.gameObject.SetActive(!hideGuideForModal);
                        float ang = Time.time * 3.0f;
                        _joyGhostKnob.anchoredPosition = new Vector2(Mathf.Cos(ang) * 44f, Mathf.Sin(ang) * 32f);
                    }
                    if (_harpoonPulseRing != null) _harpoonPulseRing.gameObject.SetActive(false);
                    if (_surfacePulseRing != null) _surfacePulseRing.gameObject.SetActive(false);
                }
                else if (_sim.Bag.Count < 3)
                {
                    _diveGuideTxt.text = $"第 2/3 步：点选鱼体直接射叉，或按拖右下【拖瞄射叉】精准狙击！（{_sim.Bag.Count}/3）";
                    if (_joyGhostRt != null) _joyGhostRt.gameObject.SetActive(false);
                    if (_harpoonPulseRing != null)
                    {
                        _harpoonPulseRing.gameObject.SetActive(true);
                        _harpoonPulseRing.localScale = new Vector3(pulse, pulse, 1f);
                    }
                    if (_surfacePulseRing != null) _surfacePulseRing.gameObject.SetActive(false);
                }
                else
                {
                    _diveGuideTxt.text = "第 3/3 步：已捕 3 条鲜鱼！点下方绿色牌匾回船开寿司店！";
                    if (_joyGhostRt != null) _joyGhostRt.gameObject.SetActive(false);
                    if (_harpoonPulseRing != null) _harpoonPulseRing.gameObject.SetActive(false);
                    if (_surfacePulseRing != null)
                    {
                        _surfacePulseRing.gameObject.SetActive(true);
                        _surfacePulseRing.localScale = new Vector3(pulse, pulse, 1f);
                    }
                }
            }
            else
            {
                if (_diveGuideObj != null) _diveGuideObj.SetActive(false);
                if (_joyGhostRt != null) _joyGhostRt.gameObject.SetActive(false);
                if (_harpoonPulseRing != null) _harpoonPulseRing.gameObject.SetActive(false);
                if (_surfacePulseRing != null) _surfacePulseRing.gameObject.SetActive(false);
            }

            bool readyTutReturn = _sim.IsFirstDayTutorial && _sim.Bag.Count >= 3;
            bool showEscape = _sim.StrugglingFishId < 0 && (_sim.NearEscapePod != null || _sim.NearSurface || readyTutReturn);
            _escapePodBtnObj.SetActive(showEscape);
            if (showEscape && _escapePodBtnTxt != null)
            {
                _escapePodBtnTxt.text = _sim.NearEscapePod != null ? "乘坐逃生舱安全返航"
                    : (readyTutReturn ? "满载 3 条鲜鱼 · 立即返航开店！" : "已达水面 · 登船返航");
            }

            var boss = _sim.FindActiveBoss();
            bool showBoss = boss != null && Mathf.Abs(boss.Depth - _sim.DiverDepth) < 22f;
            _bossBarObj.SetActive(showBoss);
            if (showBoss)
            {
                _bossNameTxt.text = $"{boss.Def.Name}  HP {boss.Hp}/{boss.MaxHp}";
                _bossHpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)boss.Hp / boss.MaxHp), 0.90f);
            }

            bool struggling = _sim.StrugglingFishId >= 0;
            _struggleObj.SetActive(struggling);
            if (struggling) _struggleFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_sim.StruggleProgress), 0.90f);
        }

        void ShowChestPickModal()
        {
            for (int i = 0; i < _chestCards.Count; i++) Destroy(_chestCards[i]);
            _chestCards.Clear();
            if (_hudLayer != null) _hudLayer.SetActive(false);
            _chestModal.SetActive(true);

            int n = _sim.PendingChestChoices.Count;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                var pk = _sim.PendingChestChoices[idx];
                float top = 1f - idx * 0.33f;
                float bot = top - 0.30f;

                var btn = UiKit.CreateSkinButton("Perk_" + idx, _chestListRoot, "UI/ui_card_cream", "", UiKit.InkDark, 28, () =>
                {
                    _sim.PickOneChestPerk(idx);
                    _chestModal.SetActive(false);
                    if (_hudLayer != null) _hudLayer.SetActive(true);
                    AudioManager.Instance?.Play("sfx_upgrade_levelup", 0.90f);
                    VfxOverlay.Instance?.SpawnUpgradeCelebration(Vector2.zero);
                    UiKit.SpawnFloatingToast($"装备 {pk.Name}！", new Vector2(0, 140), new Color(0.62f, 1f, 0.84f), 34);
                }, null, true, false);
                btn.GetComponent<RectTransform>().SetAnchors(0f, bot, 1f, top);
                _chestCards.Add(btn.gameObject);

                UiKit.CreateText("PName", btn.transform, $"{pk.Name}   <color=#C97A10>[{pk.Tag}]</color>",
                    30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.05f, 0.50f, 0.95f, 0.92f);
                UiKit.CreateText("PDesc", btn.transform, pk.Desc,
                    UiKit.FontMin, UiKit.InkSub, TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.05f, 0.10f, 0.95f, 0.50f);
            }
        }

        void ShowNearDeathModal()
        {
            if (_hudLayer != null) _hudLayer.SetActive(false);
            _rescueModal.SetActive(true);
            int est = _sim.EstimateBagValue();
            _rescueSummaryTxt.text = _sim.Bag.Count > 0
                ? $"背包携有 {_sim.Bag.Count} 条鲜鱼（夜市估价约 {est} 金币）！\n放弃救援将丢失除 1 条外的全部渔获！"
                : "本趟暂无鱼获，呼叫无人机即可满氧再探深海！";
        }

        Vector2 WorldToScreenOffset(float wx, float depth) => new Vector2(wx * PixelsPerUnit, (_camDepth - depth) * PixelsPerUnit);

        Vector2 SafeToastAboveDiver(Vector2 uiPos, float yOffset)
        {
            Vector2 p = uiPos + new Vector2(0f, yOffset);
            Vector2 diverPos = WorldToScreenOffset(_sim.DiverX, _sim.DiverDepth);
            if (Mathf.Abs(p.x - diverPos.x) < 230f && p.y > diverPos.y - 135f && p.y < diverPos.y + 175f)
                p.y = diverPos.y + 185f;
            if (_sim.LockedTargetFish != null && _sim.LockedTargetFish.Alive)
            {
                Vector2 lkPos = WorldToScreenOffset(_sim.LockedTargetFish.X, _sim.LockedTargetFish.Depth);
                if (Mathf.Abs(p.x - lkPos.x) < 230f && p.y > lkPos.y - 125f && p.y < lkPos.y + 150f)
                    p.y = Mathf.Max(p.y, lkPos.y + 165f);
            }
            p.y = Mathf.Clamp(p.y, -380f, 360f);
            return p;
        }

        void TriggerShake(float dur, float mag) { _shakeTimer = Mathf.Max(_shakeTimer, dur); _shakeMag = Mathf.Max(_shakeMag, mag); }

        void OnOceanPointerDown(BaseEventData data)
        {
            // 大鱼角力时点击屏幕任意位置皆可强力拉扯，爽感拉满！
            if (_sim != null && _sim.StrugglingFishId >= 0)
            {
                _sim.YankStrugglingFish();
                AudioManager.Instance?.Play("sfx_fish_hit", 0.88f, 1.12f);
                PlatformService.VibrateLight();
                return;
            }
            var pe = (PointerEventData)data;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, pe.position, null, out var lp))
            {
                _joyActive = true;
                _oceanDragged = false;
                _oceanDownTime = Time.unscaledTime;
                _joyOrigin = lp;
                _joyInput = Vector2.zero;
                _joyBase.anchoredPosition = lp;
                _joyKnob.anchoredPosition = Vector2.zero;
                _joyBase.gameObject.SetActive(false);
            }
        }

        void OnOceanPointerDrag(BaseEventData data)
        {
            if (!_joyActive) return;
            var pe = (PointerEventData)data;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, pe.position, null, out var lp))
            {
                Vector2 delta = lp - _joyOrigin;
                if (delta.sqrMagnitude >= 18f * 18f)
                {
                    _oceanDragged = true;
                    _joyBase.gameObject.SetActive(true);
                }
                if (_oceanDragged)
                {
                    const float maxR = 82f;
                    Vector2 clamped = Vector2.ClampMagnitude(delta, maxR);
                    _joyKnob.anchoredPosition = clamped;
                    _joyInput = clamped / maxR;
                }
            }
        }

        void OnOceanPointerUp(BaseEventData data)
        {
            bool wasDragged = _joyActive && _oceanDragged;
            bool wasQuickTap = _joyActive && !_oceanDragged && (Time.unscaledTime - _oceanDownTime < 0.30f);
            Vector2 tapLocal = _joyOrigin;
            _joyActive = false;
            _oceanDragged = false;
            _joyInput = Vector2.zero;
            _joyBase.gameObject.SetActive(false);

            if (_sim == null) return;
            if (wasQuickTap)
            {
                // 直接点击海域/鱼体 → 主动精准朝点击鱼方向发射鱼叉（单手/双手皆可指哪打哪！）
                float worldX = tapLocal.x / PixelsPerUnit;
                float worldDepth = _camDepth - (tapLocal.y / PixelsPerUnit);
                if (_sim.TryTapFireAtWorldPos(worldX, worldDepth))
                {
                    _harpoonRecoilTimer = 0.14f;
                    AudioManager.Instance?.Play("sfx_harpoon_fire", 0.92f, 1.02f);
                    PlatformService.VibrateLight();
                }
                return;
            }
            if (wasDragged && _sim.AutoFireEnabled && _sim.TryQuickReleaseAutoFire())
            {
                _harpoonRecoilTimer = 0.13f;
                AudioManager.Instance?.Play("sfx_harpoon_fire", 0.90f, 1.04f);
                PlatformService.VibrateLight();
            }
        }

        static void AddTrigger(EventTrigger tr, EventTriggerType type, Action<BaseEventData> cb)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(d => cb(d));
            tr.triggers.Add(entry);
        }
    }
}
