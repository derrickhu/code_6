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

        // 左下斜角潜水电脑（金属 O2 表盘 + 冲刺耐力条 + 深度 + 负重）
        Image _o2Ring;
        Text _o2ValTxt;
        Image _dashFill;
        Text _depthTxt;
        Text _zoneTxt;
        Text _cargoTxt;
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

        // 左手全屏移动摇杆
        RectTransform _joyBase;
        RectTransform _joyKnob;
        bool _joyActive;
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

            // 极限闪避子弹时间全屏青金边缘光晕（平时关闭零像素开销）
            _dodgeVignette = UiKit.CreateImage("DodgeVignette", root, UiKit.RingSprite, new Color(0.45f, 0.96f, 1f, 0f));
            _dodgeVignette.preserveAspect = false;
            _dodgeVignette.raycastTarget = false;
            _dodgeVignette.rectTransform.SetAnchors(-0.18f, -0.18f, 1.18f, 1.18f);
            _dodgeVignette.gameObject.SetActive(false);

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

            // 顶部中：本趟潜海目标 / 实时渔获估价胶囊（当空运清包钮出现时自动退让，绝不重叠！）
            var goalPill = UiKit.CreateSkinPanel("DiveGoalPill", root, "UI/ui_pill_nautical", Color.white, true);
            goalPill.raycastTarget = false;
            goalPill.rectTransform.SetAnchors(0.305f, 0.892f, 0.725f, 0.942f);
            _goalPillTxt = UiKit.CreateText("GoalTxt", goalPill.transform, "本趟目标：捕鱼 0/3", UiKit.FontMin,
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

            // 首日潜海步进指引胶囊（固定于 y=0.722..0.778，与顶栏/捕鱼发现卡零重叠！）
            var dGuide = UiKit.CreateSkinPanel("DiveGuidePill", root, "UI/Studio/Pills/pill_gold", Color.white, true);
            dGuide.raycastTarget = false;
            dGuide.rectTransform.SetAnchors(0.055f, 0.722f, 0.945f, 0.778f);
            _diveGuideTxt = UiKit.CreateText("GuideTxt", dGuide.transform, "第 1/3 步：左手按住左侧滑动，游向发光鱼群！",
                UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
            _diveGuideTxt.rectTransform.SetAnchors(0.04f, 0.06f, 0.96f, 0.94f);
            _diveGuideObj = dGuide.gameObject;
            _diveGuideObj.SetActive(false);

            // 首潜手绘柔和光波 + 潜水手套指引导航（彻底告别生硬程序黄圈，且避让浅海鱼群！）
            var jGhost = UiKit.CreateImage("JoyGhost", root, UiKit.LoadArtSprite("Vfx/fx_bubble_glow") ?? UiKit.SoftAuraSprite, new Color(0.84f, 0.98f, 1f, 0.62f));
            jGhost.raycastTarget = false;
            _joyGhostRt = jGhost.rectTransform;
            _joyGhostRt.anchorMin = new Vector2(0.21f, 0.285f);
            _joyGhostRt.anchorMax = new Vector2(0.21f, 0.285f);
            _joyGhostRt.sizeDelta = new Vector2(142f, 142f);
            var jgHand = UiKit.CreateImage("Hand", _joyGhostRt, UiKit.LoadArtSprite("UI/Icons/icon_touch_hand") ?? UiKit.CircleSprite, Color.white);
            jgHand.preserveAspect = true;
            jgHand.raycastTarget = false;
            _joyGhostKnob = jgHand.rectTransform;
            _joyGhostKnob.sizeDelta = new Vector2(92f, 92f);
            UiKit.CreateText("JHint", _joyGhostRt, "单指滑屏游动", 26, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.OceanOutline)
                .rectTransform.SetAnchors(-0.35f, -0.44f, 1.35f, -0.02f);
            _joyGhostRt.gameObject.SetActive(false);

            // 左上捕鱼发现卡片（与顶栏留出优雅呼吸间距）
            var cCard = UiKit.CreateSkinPanel("CatchCard", root, "UI/ui_card_gold", Color.white, true);
            cCard.raycastTarget = false;
            cCard.rectTransform.SetAnchors(0.03f, 0.785f, 0.50f, 0.865f);
            _catchFishImg = UiKit.CreateImage("CFish", cCard.transform, UiKit.LoadArtSprite("Sprites/fish_clown"));
            _catchFishImg.raycastTarget = false;
            _catchFishImg.rectTransform.SetAnchors(0.04f, 0.10f, 0.30f, 0.90f);
            _catchTitleTxt = UiKit.CreateText("CT", cCard.transform, "小丑鱼 ★★★", 28, UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
            _catchTitleTxt.rectTransform.SetAnchors(0.32f, 0.48f, 0.96f, 0.92f);
            _catchSubTxt = UiKit.CreateText("CS", cCard.transform, "1.2kg · 已入渔箱", UiKit.FontMin, UiKit.InkCaramel, TextAnchor.MiddleLeft, false, false);
            _catchSubTxt.rectTransform.SetAnchors(0.32f, 0.08f, 0.96f, 0.50f);
            _catchCardObj = cCard.gameObject;
            _catchCardObj.SetActive(false);

            // 水压超限警示胶囊
            var pBan = UiKit.CreateSkinPanel("PressureWarn", root, "UI/Studio/Pills/pill_crimson", Color.white, true);
            pBan.raycastTarget = false;
            pBan.rectTransform.SetAnchors(0.12f, 0.815f, 0.88f, 0.863f);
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

            // 大鱼拉扯角力条
            var stCard = UiKit.CreateSkinPanel("StruggleCard", root, "UI/ui_dive_housing", Color.white, true);
            stCard.raycastTarget = false;
            stCard.rectTransform.SetAnchors(0.11f, 0.298f, 0.89f, 0.376f);
            UiKit.CreateText("STxt", stCard.transform, "狂点【鱼叉】把大鱼拽上来！", 28, new Color(1f, 0.92f, 0.42f), TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.04f, 0.48f, 0.96f, 0.94f);
            var stTrack = UiKit.CreateSkinPanel("STrack", stCard.transform, "UI/ui_bar_track", Color.white, true);
            stTrack.rectTransform.SetAnchors(0.06f, 0.14f, 0.94f, 0.44f);
            _struggleFill = UiKit.CreateSkinPanel("SFill", stTrack.transform, "UI/ui_bar_fill_green", Color.white, true);
            _struggleFill.rectTransform.SetAnchors(0.01f, 0.10f, 0.40f, 0.90f);
            _struggleObj = stCard.gameObject;
            _struggleObj.SetActive(false);

            // === 左下斜角潜水电脑仪表盘 ===
            var dashCard = UiKit.CreateSkinPanel("DiveDashboard", root, "UI/ui_dive_housing", Color.white, true);
            dashCard.raycastTarget = false;
            dashCard.rectTransform.SetAnchors(0.025f, 0.030f, 0.515f, 0.160f);

            var o2Bezel = UiKit.CreateImage("O2Bezel", dashCard.transform, UiKit.LoadArtSprite("UI/ui_o2_bezel"));
            o2Bezel.raycastTarget = false;
            o2Bezel.rectTransform.SetAnchors(0.03f, 0.08f, 0.38f, 0.92f);

            _o2Ring = UiKit.CreateImage("O2Ring", o2Bezel.transform, UiKit.RingSprite, new Color(0.22f, 0.90f, 1f, 1f));
            _o2Ring.raycastTarget = false;
            UiKit.Stretch(_o2Ring.rectTransform, 14f, 14f, 14f, 14f);
            _o2Ring.type = Image.Type.Filled;
            _o2Ring.fillMethod = Image.FillMethod.Radial360;
            _o2Ring.fillOrigin = (int)Image.Origin360.Top;
            _o2Ring.fillClockwise = false;

            _o2ValTxt = UiKit.CreateText("O2Num", o2Bezel.transform, "95", 34, Color.white, TextAnchor.MiddleCenter, true, true);
            _o2ValTxt.rectTransform.SetAnchors(0.14f, 0.44f, 0.86f, 0.82f);
            UiKit.CreateText("O2Lbl", o2Bezel.transform, "氧气", UiKit.FontMin, new Color(0.68f, 0.96f, 1f), TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.16f, 0.21f, 0.84f, 0.45f);

            UiKit.CreateText("DashLbl", dashCard.transform, "耐力", UiKit.FontMin, new Color(0.94f, 0.72f, 1f), TextAnchor.MiddleLeft, true, true)
                .rectTransform.SetAnchors(0.39f, 0.70f, 0.54f, 0.92f);
            var dashTrack = UiKit.CreateSkinPanel("DashTrack", dashCard.transform, "UI/ui_bar_track", Color.white, true);
            dashTrack.rectTransform.SetAnchors(0.54f, 0.74f, 0.95f, 0.89f);
            _dashFill = UiKit.CreateSkinPanel("DashFill", dashTrack.transform, "UI/ui_bar_fill_magenta", Color.white, true);
            _dashFill.rectTransform.SetAnchors(0.01f, 0.10f, 0.99f, 0.90f);

            _depthTxt = UiKit.CreateText("Depth", dashCard.transform, "7.5m", 32, Color.white, TextAnchor.MiddleLeft, true, true);
            _depthTxt.rectTransform.SetAnchors(0.40f, 0.39f, 0.70f, 0.72f);
            _zoneTxt = UiKit.CreateText("Zone", dashCard.transform, "阳光浅海", UiKit.FontMin, new Color(0.62f, 0.95f, 1f), TextAnchor.MiddleRight, true, false);
            _zoneTxt.rectTransform.SetAnchors(0.65f, 0.39f, 0.95f, 0.72f);

            var cIc = UiKit.CreateImage("CargoIc", dashCard.transform, UiKit.LoadArtSprite("UI/Icons/icon_crate_fish"));
            cIc.raycastTarget = false;
            cIc.rectTransform.SetAnchors(0.39f, 0.10f, 0.49f, 0.38f);
            _cargoTxt = UiKit.CreateText("Cargo", dashCard.transform, "0.0/14.0kg", UiKit.FontMin, new Color(0.96f, 0.98f, 0.84f), TextAnchor.MiddleLeft, false, true);
            _cargoTxt.rectTransform.SetAnchors(0.50f, 0.08f, 0.96f, 0.39f);

            // === 右下角 AAA 航海毛玻璃圆形战斗轮盘（零方框 · 零 AABB 重叠）===
            // 1) 冲刺脚蹼圆轮 (lower-left)
            var dashBtn = CreateWheelButton("DashBtn", root, "UI/ui_wheel_cyan", "UI/Icons/icon_fin_boost", "冲刺", null);
            dashBtn.GetComponent<RectTransform>().SetAnchors(0.542f, 0.032f, 0.716f, 0.130f);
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

            // 2) 近战潜水刀圆轮 (upper-left)
            var knifeBtn = CreateWheelButton("KnifeBtn", root, "UI/ui_wheel_crimson", "UI/Icons/icon_knife", "潜水刀", () =>
            {
                if (_sim != null && _sim.SwingKnife())
                {
                    AudioManager.Instance?.Play("sfx_knife_slash", 0.95f);
                    PlatformService.VibrateLight();
                }
            });
            knifeBtn.GetComponent<RectTransform>().SetAnchors(0.542f, 0.144f, 0.716f, 0.242f);

            // 3) 战术副武器圆轮 (upper-right)
            _secBtn = CreateWheelButton("SecondaryBtn", root, "UI/ui_wheel_glass", "UI/Icons/icon_gun_secondary", "副武", () =>
            {
                if (_sim == null) return;
                if (_sim.FireSecondaryWeapon())
                {
                    AudioManager.Instance?.Play("sfx_harpoon_fire", 0.92f, 1.18f);
                    PlatformService.VibrateMedium();
                }
                else
                {
                    UiKit.SpawnFloatingToast("游近深海武器箱或在【深海手机】锻造永久副武器！", new Vector2(0, 140), new Color(0.75f, 0.96f, 1f), 28);
                }
            });
            _secBtn.GetComponent<RectTransform>().SetAnchors(0.768f, 0.174f, 0.958f, 0.280f);
            _secBtnBg = _secBtn.GetComponent<Image>();
            _secBtnLbl = _secBtn.GetComponentInChildren<Text>();

            // 4) 黄金鱼叉主圆轮（按住拖曳 360° 自由瞄准 + 轻点智能锁鱼）
            var fireWheel = UiKit.CreateImage("HarpoonBtn", root, UiKit.LoadArtSprite("UI/ui_wheel_amber"));
            fireWheel.preserveAspect = true;
            fireWheel.rectTransform.SetAnchors(0.742f, 0.030f, 0.972f, 0.160f);
            fireWheel.gameObject.AddComponent<PressBounceFx>();

            var harpIc = UiKit.CreateImage("HarpIc", fireWheel.transform, UiKit.LoadArtSprite("UI/Icons/icon_harpoon_gold"));
            harpIc.raycastTarget = false;
            harpIc.rectTransform.SetAnchors(0.22f, 0.42f, 0.78f, 0.88f);
            UiKit.CreateText("HLbl", fireWheel.transform, "鱼叉", 28, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline)
                .rectTransform.SetAnchors(0.12f, 0.14f, 0.88f, 0.42f);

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
            _joyInput = Vector2.zero;
            _dashHeld = false;
            _aimDragActive = false;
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

            // 严格分层：锁鱼脉冲环 → 激光准星 → 英雄阿海（永久置顶于所有鱼群之上！）→ 钢索与鱼叉矛头 → 副武器弹道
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
                                VfxOverlay.Instance?.SpawnFlyingSprite("Sprites/" + latestDef.SpriteName, uiPos, new Vector2(-300f, -810f), 88f, 0.54f);
                        }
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
                        AudioManager.Instance?.Play("sfx_shark_roar", 0.92f);
                        PlatformService.VibrateMedium();
                        TriggerShake(0.24f, 18f);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 50f), new Color(1f, 0.34f, 0.30f), 36);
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

            float o2Ratio = Mathf.Clamp01(_sim.Oxygen / Mathf.Max(1f, _sim.MaxOxygen));
            _o2Ring.fillAmount = o2Ratio;
            _o2Ring.color = o2Ratio < 0.25f ? new Color(1f, 0.30f, 0.24f) : new Color(0.22f, 0.90f, 1f);
            _o2ValTxt.text = Mathf.CeilToInt(_sim.Oxygen).ToString();
            _dashFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_sim.DashStamina), 0.90f);
            _depthTxt.text = $"{_sim.DiverDepth:F1}m";
            _zoneTxt.text = _sim.InUpdraft ? "上升洋流↑" : GameDefs.GetDepthZoneName(_sim.DiverDepth);
            _cargoTxt.text = $"{_sim.CargoKg:F1}/{_sim.MaxCargoKg:F1}kg ({_sim.Bag.Count}条)";
            _cargoTxt.color = _sim.Overweight ? new Color(1f, 0.44f, 0.34f) : new Color(0.96f, 0.98f, 0.84f);

            // 更新副武器毛玻璃圆形轮盘状态
            bool hasSec = _sim.EquippedWeapon != SecondaryWeaponKind.None && _sim.WeaponAmmo > 0;
            _secBtnBg.sprite = UiKit.LoadArtSprite(hasSec ? "UI/ui_wheel_jade" : "UI/ui_wheel_glass");
            _secBtnLbl.color = hasSec ? Color.white : new Color(0.86f, 0.94f, 1f);
            _secBtnLbl.text = hasSec ? $"{GameDefs.GetSecondaryWeaponShort(_sim.EquippedWeapon)}×{_sim.WeaponAmmo}" : "副武";

            _pressureBanner.SetActive(_sim.PressureWarning);
            bool showAirlift = _sim.NearFullCargo || _sim.Bag.Count >= 4;
            _airliftBtnObj.SetActive(showAirlift);
            if (_goalPillObj != null)
            {
                _goalPillObj.SetActive(!showAirlift);
                if (!showAirlift && _goalPillTxt != null)
                {
                    if (_sim.IsFirstDayTutorial)
                    {
                        _goalPillTxt.text = _sim.Bag.Count >= 3
                            ? $"满载 {_sim.Bag.Count} 条！点左上返航开店"
                            : $"首潜目标：捕鲜鱼 {_sim.Bag.Count}/3";
                    }
                    else
                    {
                        var vipDef = !string.IsNullOrEmpty(_sim.VipWantedFishId) ? GameDefs.FindFish(_sim.VipWantedFishId) : null;
                        string vipTag = vipDef == null ? $"估价 {_sim.EstimateBagValue()}金"
                                      : (_sim.CaughtVipWantedThisDive ? "VIP鱼已到手★" : $"VIP要【{vipDef.Name}】");
                        _goalPillTxt.text = $"已捕 {_sim.Bag.Count} 条 · {vipTag}";
                    }
                }
            }

            // 动态切换左上角返航钮（安全水面/逃生舱/首潜满3条 = 翡翠绿安全返航；深水携带渔获 = 琥珀色紧急上浮确认）
            bool safeRet = _sim.IsSafeReturnAvailable || _sim.Bag.Count == 0;
            if (_surfaceBtnImg != null)
                _surfaceBtnImg.sprite = UiKit.LoadArtSprite(safeRet ? "UI/ui_btn_jade" : "UI/ui_btn_amber");
            if (_surfaceBtnTxt != null)
                _surfaceBtnTxt.text = safeRet ? "安全返航" : "紧急上浮";

            // 首日潜海 3 步交互教学（滑动游动 → 锁鱼射叉 → 满载3条返航开寿司店）
            if (_sim.IsFirstDayTutorial && _diveGuideObj != null)
            {
                bool hideGuideForModal = (_chestModal != null && _chestModal.activeSelf) || (_rescueModal != null && _rescueModal.activeSelf);
                _diveGuideObj.SetActive(!hideGuideForModal);
                float pulse = 0.92f + 0.14f * Mathf.Sin(Time.time * 7.5f);

                if (!_sim.HasMovedEver)
                {
                    _diveGuideTxt.text = "第 1/3 步：单指滑屏游向小鱼，靠近停顿自动射叉！";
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
                    _diveGuideTxt.text = $"第 2/3 步：靠拢锁环自动射叉，或点【鱼叉】精瞄！（{_sim.Bag.Count}/3）";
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
                    _diveGuideTxt.text = "第 3/3 步：已捕 3 条鲜鱼！点下方绿色按钮回船开寿司店！";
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
            // 大鱼角力时点击屏幕任意位置皆可强力拉扯，单手爽感拉满！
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
                _joyOrigin = lp;
                _joyInput = Vector2.zero;
                _joyBase.anchoredPosition = lp;
                _joyKnob.anchoredPosition = Vector2.zero;
                _joyBase.gameObject.SetActive(true);
            }
        }

        void OnOceanPointerDrag(BaseEventData data)
        {
            if (!_joyActive) return;
            var pe = (PointerEventData)data;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, pe.position, null, out var lp))
            {
                Vector2 delta = lp - _joyOrigin;
                const float maxR = 82f;
                Vector2 clamped = Vector2.ClampMagnitude(delta, maxR);
                _joyKnob.anchoredPosition = clamped;
                _joyInput = clamped / maxR;
            }
        }

        void OnOceanPointerUp(BaseEventData data)
        {
            bool wasMoving = _joyActive && _joyInput.sqrMagnitude > 0.04f;
            _joyActive = false;
            _joyInput = Vector2.zero;
            _joyBase.gameObject.SetActive(false);
            // 单手滑屏松手即射（Archero 零摩擦心流：停下拇指自动朝锁鱼目标射出鱼叉！）
            if (wasMoving && _sim != null && _sim.TryQuickReleaseAutoFire())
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
