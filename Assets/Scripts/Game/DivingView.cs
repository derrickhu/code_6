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
    /// 白天深海蓝洞潜猎视图（吉卜力多层珊瑚峡谷视差 + 戴夫斜角雕塑潜水仪表盘 + 捕鱼发现卡 + 3D 鱼叉/冲刺巨钮 + 航海羊皮纸神兵/救援弹窗）。
    /// </summary>
    public sealed class DivingView : MonoBehaviour
    {
        BlueDiverApp _app;
        DiveSim _sim;

        Image _reefBgA;
        Image _reefBgB;
        RectTransform _worldLayer;
        RectTransform _diverRt;
        Image _diverImg;
        Image _aimArcImg;
        RectTransform _aimLineRt;
        RectTransform _harpoonLineRt;
        RectTransform _harpoonHeadRt;
        RectTransform _subBoltRt;

        readonly List<RectTransform> _sunbeams = new List<RectTransform>();
        readonly List<RectTransform> _bubbles = new List<RectTransform>();
        readonly List<Vector2> _bubbleSpeeds = new List<Vector2>();

        readonly Dictionary<int, FishVisual> _fishViews = new Dictionary<int, FishVisual>();
        readonly Dictionary<int, RectTransform> _propViews = new Dictionary<int, RectTransform>();

        // 戴夫同款左下斜角潜水电脑（金属 O2 表盘 + 冲刺耐力条 + 深度 + 负重）
        Image _o2Ring;
        Text _o2ValTxt;
        Image _dashFill;
        Text _depthTxt;
        Text _zoneTxt;
        Text _cargoTxt;
        GameObject _pressureBanner;

        // 左上捕鱼发现卡片（戴夫经典金色新鱼滑出卡）
        GameObject _catchCardObj;
        Image _catchFishImg;
        Text _catchTitleTxt;
        Text _catchSubTxt;
        float _catchCardTimer;

        // Boss 血条 & 空运清包按钮 & 角力条
        GameObject _bossBarObj;
        Image _bossHpFill;
        Text _bossNameTxt;
        GameObject _airliftBtnObj;
        GameObject _struggleObj;
        Image _struggleFill;

        // 虚拟摇杆
        RectTransform _joyBase;
        RectTransform _joyKnob;
        bool _joyActive;
        Vector2 _joyOrigin;
        Vector2 _joyInput;
        bool _dashHeld;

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

            // 1. 吉卜力手绘海底珊瑚峡谷双帧无缝视差背景（随深度丝滑渐变，告别单调纯色！）
            var reefSp = UiKit.LoadArtSprite("Bg/bg_reef_layer");
            _reefBgA = UiKit.CreateImage("ReefBgA", root, reefSp);
            _reefBgA.preserveAspect = false;
            _reefBgA.raycastTarget = false;
            UiKit.Stretch(_reefBgA.rectTransform);

            _reefBgB = UiKit.CreateImage("ReefBgB", root, reefSp);
            _reefBgB.preserveAspect = false;
            _reefBgB.raycastTarget = false;
            _reefBgB.rectTransform.SetAnchors(0f, -1f, 1f, 0f);
            _reefBgB.rectTransform.localScale = new Vector3(1f, -1f, 1f); // 镜像首尾无缝拼接！

            // 柔和丁达尔阳光柱（浅中层随水深渐淡）
            for (int i = 0; i < 4; i++)
            {
                var beam = UiKit.CreatePanel("Beam_" + i, root, new Color(0.86f, 0.99f, 1f, 0.08f), false);
                beam.raycastTarget = false;
                var brt = beam.rectTransform;
                brt.SetAnchors(0.14f + i * 0.21f, 0.28f, 0.21f + i * 0.21f, 1.04f);
                brt.localRotation = Quaternion.Euler(0, 0, -9f + i * 3.0f);
                _sunbeams.Add(brt);
            }

            // 视差气泡粒子
            for (int i = 0; i < 16; i++)
            {
                var b = UiKit.CreateImage("Bubble_" + i, root, UiKit.RingSprite, new Color(0.90f, 0.99f, 1f, 0.36f));
                b.raycastTarget = false;
                var rt = b.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                float sz = UnityEngine.Random.Range(14f, 32f);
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

            // 鱼叉绳与瞄准虚线
            var aimLine = UiKit.CreatePanel("AimLine", _worldLayer, new Color(0.96f, 0.99f, 0.78f, 0.52f), false);
            aimLine.raycastTarget = false;
            _aimLineRt = aimLine.rectTransform;
            _aimLineRt.pivot = new Vector2(0f, 0.5f);
            _aimLineRt.sizeDelta = new Vector2(215f, 5f);

            var hLine = UiKit.CreatePanel("HarpoonRope", _worldLayer, new Color(0.88f, 0.97f, 1f, 0.94f), false);
            hLine.raycastTarget = false;
            _harpoonLineRt = hLine.rectTransform;
            _harpoonLineRt.pivot = new Vector2(0f, 0.5f);
            _harpoonLineRt.sizeDelta = new Vector2(0f, 6f);

            var hHead = UiKit.CreateImage("HarpoonHead", _worldLayer, UiKit.CircleSprite, new Color(1f, 0.86f, 0.30f, 1f));
            hHead.raycastTarget = false;
            _harpoonHeadRt = hHead.rectTransform;
            _harpoonHeadRt.sizeDelta = new Vector2(26f, 26f);

            var sHead = UiKit.CreateImage("SubBolt", _worldLayer, UiKit.CircleSprite, new Color(0.42f, 0.96f, 1f, 1f));
            sHead.raycastTarget = false;
            _subBoltRt = sHead.rectTransform;
            _subBoltRt.sizeDelta = new Vector2(20f, 20f);

            // 主角阿海大叔
            _diverImg = UiKit.CreateImage("Diver", _worldLayer, UiKit.LoadArtSprite("Sprites/diver_swim"));
            _diverImg.raycastTarget = false;
            _diverRt = _diverImg.rectTransform;
            _diverRt.sizeDelta = new Vector2(164f, 98f);

            // 发光弧形瞄准光环
            _aimArcImg = UiKit.CreateImage("AimArc", _worldLayer, UiKit.RingSprite, new Color(0.96f, 1f, 0.88f, 0.76f));
            _aimArcImg.raycastTarget = false;
            _aimArcImg.type = Image.Type.Filled;
            _aimArcImg.fillMethod = Image.FillMethod.Radial360;
            _aimArcImg.fillAmount = 0.24f;
            _aimArcImg.rectTransform.sizeDelta = new Vector2(198f, 198f);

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

            BuildDivingHud(root);
            BuildChestModal(root);
            BuildRescueModal(root);
        }

        void BuildDivingHud(Transform root)
        {
            // 顶部左：3D 翡翠船锚返航钮（安全避让右侧胶囊，热区 >= 96px）
            var surfBtn = UiKit.CreateSkinButton("SurfaceBtn", root, "UI/ui_btn_jade", "返航", Color.white, 30, () =>
            {
                AudioManager.Instance?.Play("sfx_dive_splash", 0.8f);
                _sim.SurfaceSafely();
                _app.OnDiveComplete(_sim);
            }, "UI/Icons/icon_anchor_home", true, true);
            surfBtn.GetComponent<RectTransform>().SetAnchors(0.03f, 0.888f, 0.29f, 0.945f);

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
            airBtn.GetComponent<RectTransform>().SetAnchors(0.31f, 0.888f, 0.69f, 0.945f);
            _airliftBtnObj = airBtn.gameObject;
            _airliftBtnObj.SetActive(false);

            // 左上捕鱼发现卡片（戴夫标志性金色新鱼通知卡）
            var cCard = UiKit.CreateSkinPanel("CatchCard", root, "UI/ui_card_gold", Color.white, true);
            cCard.raycastTarget = false;
            cCard.rectTransform.SetAnchors(0.03f, 0.795f, 0.47f, 0.878f);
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
            pBan.rectTransform.SetAnchors(0.12f, 0.818f, 0.88f, 0.868f);
            UiKit.CreateText("PTxt", pBan.transform, "超过安全水深 · 氧气消耗加倍！", UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.04f, 0.04f, 0.96f, 0.96f);
            _pressureBanner = pBan.gameObject;
            _pressureBanner.SetActive(false);

            // Boss 雕塑血条（高度 >= 62px，符合战斗主血条厚度红线）
            var bossCard = UiKit.CreateSkinPanel("BossBar", root, "UI/ui_dive_housing", Color.white, true);
            bossCard.raycastTarget = false;
            bossCard.rectTransform.SetAnchors(0.08f, 0.745f, 0.92f, 0.815f);
            _bossNameTxt = UiKit.CreateText("BName", bossCard.transform, "巨齿白鲨·铁颚", 28, new Color(1f, 0.88f, 0.44f), TextAnchor.MiddleLeft, true, true);
            _bossNameTxt.rectTransform.SetAnchors(0.05f, 0.50f, 0.95f, 0.94f);
            var bTrack = UiKit.CreateSkinPanel("BTrack", bossCard.transform, "UI/ui_bar_track", Color.white, true);
            bTrack.rectTransform.SetAnchors(0.05f, 0.14f, 0.95f, 0.46f);
            _bossHpFill = UiKit.CreateSkinPanel("BFill", bTrack.transform, "UI/ui_bar_fill_gold", Color.white, true);
            _bossHpFill.rectTransform.SetAnchors(0.01f, 0.10f, 0.99f, 0.90f);
            _bossBarObj = bossCard.gameObject;
            _bossBarObj.SetActive(false);

            // 大鱼拉扯角力条
            var stCard = UiKit.CreateSkinPanel("StruggleCard", root, "UI/ui_dive_housing", Color.white, true);
            stCard.raycastTarget = false;
            stCard.rectTransform.SetAnchors(0.11f, 0.255f, 0.89f, 0.340f);
            UiKit.CreateText("STxt", stCard.transform, "狂点【发射鱼叉】把大鱼拽上来！", 28, new Color(1f, 0.92f, 0.42f), TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.04f, 0.48f, 0.96f, 0.94f);
            var stTrack = UiKit.CreateSkinPanel("STrack", stCard.transform, "UI/ui_bar_track", Color.white, true);
            stTrack.rectTransform.SetAnchors(0.06f, 0.14f, 0.94f, 0.44f);
            _struggleFill = UiKit.CreateSkinPanel("SFill", stTrack.transform, "UI/ui_bar_fill_green", Color.white, true);
            _struggleFill.rectTransform.SetAnchors(0.01f, 0.10f, 0.40f, 0.90f);
            _struggleObj = stCard.gameObject;
            _struggleObj.SetActive(false);

            // === 戴夫灵魂左下斜角潜水电脑仪表盘 ===
            var dashCard = UiKit.CreateSkinPanel("DiveDashboard", root, "UI/ui_dive_housing", Color.white, true);
            dashCard.raycastTarget = false;
            dashCard.rectTransform.SetAnchors(0.025f, 0.032f, 0.555f, 0.168f);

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

            _o2ValTxt = UiKit.CreateText("O2Num", o2Bezel.transform, "95", 36, Color.white, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_o2ValTxt.rectTransform);

            // 顶部紫红冲刺耐力条
            var dashTrack = UiKit.CreateSkinPanel("DashTrack", dashCard.transform, "UI/ui_bar_track", Color.white, true);
            dashTrack.rectTransform.SetAnchors(0.40f, 0.74f, 0.94f, 0.89f);
            _dashFill = UiKit.CreateSkinPanel("DashFill", dashTrack.transform, "UI/ui_bar_fill_magenta", Color.white, true);
            _dashFill.rectTransform.SetAnchors(0.01f, 0.10f, 0.99f, 0.90f);

            _depthTxt = UiKit.CreateText("Depth", dashCard.transform, "7.5m", 34, Color.white, TextAnchor.MiddleLeft, true, true);
            _depthTxt.rectTransform.SetAnchors(0.40f, 0.39f, 0.70f, 0.72f);
            _zoneTxt = UiKit.CreateText("Zone", dashCard.transform, "阳光浅海", UiKit.FontMin, new Color(0.62f, 0.95f, 1f), TextAnchor.MiddleRight, true, false);
            _zoneTxt.rectTransform.SetAnchors(0.65f, 0.39f, 0.95f, 0.72f);

            var cIc = UiKit.CreateImage("CargoIc", dashCard.transform, UiKit.LoadArtSprite("UI/Icons/icon_crate_fish"));
            cIc.raycastTarget = false;
            cIc.rectTransform.SetAnchors(0.39f, 0.10f, 0.49f, 0.38f);
            _cargoTxt = UiKit.CreateText("Cargo", dashCard.transform, "0.0/14.0kg", UiKit.FontMin, new Color(0.96f, 0.98f, 0.84f), TextAnchor.MiddleLeft, false, true);
            _cargoTxt.rectTransform.SetAnchors(0.50f, 0.08f, 0.96f, 0.39f);

            // === 右下角立体手绘双操作巨钮：冲刺脚蹼 + 黄金鱼叉 ===
            var dashBtnObj = UiKit.CreateSkinPanel("DashBtn", root, "UI/ui_btn_ocean", Color.white, true);
            dashBtnObj.rectTransform.SetAnchors(0.568f, 0.036f, 0.715f, 0.150f);
            dashBtnObj.gameObject.AddComponent<PressBounceFx>();
            var finIc = UiKit.CreateImage("FinIc", dashBtnObj.transform, UiKit.LoadArtSprite("UI/Icons/icon_fin_boost"));
            finIc.raycastTarget = false;
            finIc.rectTransform.SetAnchors(0.14f, 0.36f, 0.86f, 0.92f);
            UiKit.CreateText("DLbl", dashBtnObj.transform, "冲刺", UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.06f, 0.08f, 0.94f, 0.40f);
            var dashTr = dashBtnObj.gameObject.AddComponent<EventTrigger>();
            AddTrigger(dashTr, EventTriggerType.PointerDown, _ => _dashHeld = true);
            AddTrigger(dashTr, EventTriggerType.PointerUp, _ => _dashHeld = false);
            AddTrigger(dashTr, EventTriggerType.PointerExit, _ => _dashHeld = false);

            var fireBtn = UiKit.CreateSkinButton("HarpoonBtn", root, "UI/ui_btn_amber", "", Color.white, 30, () =>
            {
                if (_sim != null && _sim.FireHarpoon())
                {
                    AudioManager.Instance?.Play("sfx_harpoon_fire", 0.92f);
                    PlatformService.VibrateLight();
                }
            }, null, true, true);
            fireBtn.GetComponent<RectTransform>().SetAnchors(0.728f, 0.036f, 0.972f, 0.172f);
            var harpIc = UiKit.CreateImage("HarpIc", fireBtn.transform, UiKit.LoadArtSprite("UI/Icons/icon_harpoon_gold"));
            harpIc.raycastTarget = false;
            harpIc.rectTransform.SetAnchors(0.18f, 0.38f, 0.82f, 0.94f);
            UiKit.CreateText("HLbl", fireBtn.transform, "发射鱼叉", 30, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline)
                .rectTransform.SetAnchors(0.06f, 0.08f, 0.94f, 0.42f);
        }

        void BuildChestModal(Transform root)
        {
            var bg = UiKit.CreatePanel("ChestModal", root, new Color(0.02f, 0.06f, 0.14f, 0.82f), false);
            UiKit.Stretch(bg.rectTransform);
            _chestModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.055f, 0.15f, 0.945f, 0.84f);

            UiKit.CreateRibbonHeader(card.transform, "沉 船 神 兵（3 选 1）", "UI/ui_banner_warm");

            _chestListRoot = UiKit.CreateRect("List", card.transform);
            _chestListRoot.SetAnchors(0.055f, 0.22f, 0.945f, 0.88f);

            var allBtn = UiKit.CreateAdButton("AllAd", card.transform, "三项神兵全都要", true, 32, () =>
            {
                _app.RequestRewardedAd("dive_chest_take_all", "沉船神兵三项全收，火力拉满横扫蓝洞！", () =>
                {
                    _sim.PickAllChestPerksViaAd();
                    _chestModal.SetActive(false);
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
                    UiKit.SpawnFloatingToast("救援满氧！全部鱼获已保住！", new Vector2(0, 140), new Color(0.52f, 1f, 0.78f), 36);
                });
            });
            rescueBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.21f, 0.92f, 0.37f);

            var giveUpBtn = UiKit.CreateSkinButton("GiveUp", card.transform, "UI/Studio/Ad/ui_btn_soft_cream",
                "放弃救援（仅留 1 条返航）", UiKit.InkSub, UiKit.FontMin, () =>
                {
                    _rescueModal.SetActive(false);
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
            _joyBase.gameObject.SetActive(false);
            _chestModal.SetActive(false);
            _rescueModal.SetActive(false);
            _catchCardObj.SetActive(false);
            _catchCardTimer = 0f;

            RebuildEntityVisuals();
            SyncVisuals();
        }

        void RebuildEntityVisuals()
        {
            foreach (var kv in _fishViews) if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject);
            _fishViews.Clear();
            foreach (var kv in _propViews) if (kv.Value != null) Destroy(kv.Value.gameObject);
            _propViews.Clear();

            for (int i = 0; i < _sim.Props.Count; i++)
            {
                var prop = _sim.Props[i];
                string sp = prop.IsChest ? "Sprites/prop_chest" : "Sprites/prop_oxygen";
                var img = UiKit.CreateImage("Prop_" + prop.InstanceId, _worldLayer, UiKit.LoadArtSprite(sp));
                img.raycastTarget = false;
                float sz = prop.IsChest ? 124f : 86f;
                img.rectTransform.sizeDelta = new Vector2(sz, sz);
                _propViews[prop.InstanceId] = img.rectTransform;
            }

            for (int i = 0; i < _sim.Fishes.Count; i++)
            {
                var f = _sim.Fishes[i];
                var rt = UiKit.CreateRect("Fish_" + f.InstanceId, _worldLayer);
                float baseSz = f.Def.IsBoss ? 320f : Mathf.Clamp(f.Def.VisualRadius * 165f, 108f, 240f);
                rt.sizeDelta = new Vector2(baseSz, baseSz * 0.72f);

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

                _fishViews[f.InstanceId] = new FishVisual
                {
                    Root = rt,
                    Body = body,
                    HpTrack = hpTrack,
                    HpFill = hpFill,
                };
            }

            _diverRt.SetAsLastSibling();
            _aimArcImg.rectTransform.SetAsLastSibling();
            _harpoonLineRt.SetAsLastSibling();
            _harpoonHeadRt.SetAsLastSibling();
            _subBoltRt.SetAsLastSibling();
        }

        void Update()
        {
            if (_sim == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_catchCardTimer > 0f)
            {
                _catchCardTimer -= dt;
                if (_catchCardTimer <= 0f) _catchCardObj.SetActive(false);
            }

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
            SyncVisuals();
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
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 40f), new Color(1f, 0.92f, 0.44f), 28);
                        break;
                    case "catch":
                        AudioManager.Instance?.Play("sfx_fish_catch", 0.92f);
                        PlatformService.VibrateMedium();
                        TriggerShake(0.14f, 10f);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 60f), new Color(0.56f, 1f, 0.76f), 34);
                        ShowCatchDiscoveryCard();
                        break;
                    case "hurt":
                        AudioManager.Instance?.Play("sfx_shark_roar", 0.92f);
                        PlatformService.VibrateMedium();
                        TriggerShake(0.24f, 18f);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 50f), new Color(1f, 0.34f, 0.30f), 36);
                        break;
                    case "oxygen":
                        AudioManager.Instance?.Play("sfx_dive_splash", 0.82f, 1.25f);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 40f), new Color(0.55f, 0.96f, 1f), 32);
                        break;
                    case "chest":
                        AudioManager.Instance?.Play("sfx_chest_open", 0.95f);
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
            _catchSubTxt.text = $"{latest.WeightKg:F1}kg · 估价 {GameDefs.GetDishPrice(def, 1)}金";
            _catchCardObj.SetActive(true);
            _catchCardTimer = 2.8f;
        }

        void AnimateAmbientOcean(float dt)
        {
            // 手绘珊瑚峡谷随水深缓慢视差滚动 + 丝滑水色渐变（浅海晴青 → 珊瑚湛蓝 → 深渊靛紫）
            float depth01 = Mathf.Clamp01(_camDepth / 135f);
            Color tintShallow = new Color(1f, 1f, 1f, 1f);
            Color tintMid = new Color(0.68f, 0.82f, 0.96f, 1f);
            Color tintAbyss = new Color(0.32f, 0.40f, 0.62f, 1f);
            Color curTint = depth01 < 0.5f
                ? Color.Lerp(tintShallow, tintMid, depth01 * 2f)
                : Color.Lerp(tintMid, tintAbyss, (depth01 - 0.5f) * 2f);
            _reefBgA.color = curTint;
            _reefBgB.color = curTint;

            // 视差平移（0.18x 世界卷动速率，双幅首尾镜像无缝循环）
            float scrollNorm = (_camDepth * 0.011f) % 2f;
            float yA = scrollNorm <= 1f ? scrollNorm : scrollNorm - 2f;
            float yB = yA - 1f;
            if (yB < -1f) yB += 2f;
            _reefBgA.rectTransform.SetAnchors(0f, yA, 1f, yA + 1f);
            _reefBgB.rectTransform.SetAnchors(0f, yB, 1f, yB + 1f);

            float beamAlpha = Mathf.Lerp(0.09f, 0.01f, depth01);
            for (int i = 0; i < _sunbeams.Count; i++)
            {
                var img = _sunbeams[i].GetComponent<Image>();
                if (img != null) img.color = new Color(0.86f, 0.99f, 1f, beamAlpha * (0.8f + 0.2f * Mathf.Sin(Time.time * 1.2f + i)));
            }

            for (int i = 0; i < _bubbles.Count; i++)
            {
                var rt = _bubbles[i];
                var spd = _bubbleSpeeds[i];
                Vector2 p = rt.anchoredPosition + new Vector2(Mathf.Sin(Time.time * 2f + i) * spd.x, spd.y) * dt;
                if (p.y > 960f) { p.y = -960f; p.x = UnityEngine.Random.Range(-460f, 460f); }
                rt.anchoredPosition = p;
            }
        }

        void SyncVisuals()
        {
            _camDepth = Mathf.Lerp(_camDepth, _sim.DiverDepth, Time.deltaTime * 6.5f);
            Vector2 shake = Vector2.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                shake = UnityEngine.Random.insideUnitCircle * _shakeMag;
            }
            _worldLayer.anchoredPosition = new Vector2(0f, _camDepth * PixelsPerUnit) + shake;

            float swimBob = Mathf.Sin(Time.time * 5.2f) * 7f;
            _diverRt.anchoredPosition = new Vector2(_sim.DiverX * PixelsPerUnit, -_sim.DiverDepth * PixelsPerUnit + swimBob);
            float sx = _sim.DiverFacingRight ? 1f : -1f;
            _diverRt.localScale = new Vector3(sx, 1f + Mathf.Sin(Time.time * 6.0f) * 0.03f, 1f);
            _diverImg.color = (_sim.InvulnTimer > 0f && ((int)(Time.time * 14f) % 2 == 0))
                ? new Color(1f, 0.62f, 0.62f, 0.72f) : Color.white;

            float aimDeg = Mathf.Atan2(-_sim.AimDirY, _sim.AimDirX) * Mathf.Rad2Deg;
            _aimArcImg.rectTransform.anchoredPosition = _diverRt.anchoredPosition;
            _aimArcImg.rectTransform.localRotation = Quaternion.Euler(0, 0, aimDeg + 132f);
            _aimLineRt.anchoredPosition = _diverRt.anchoredPosition;
            _aimLineRt.localRotation = Quaternion.Euler(0, 0, aimDeg);

            bool bActive = _sim.MainBolt.Active;
            _harpoonLineRt.gameObject.SetActive(bActive);
            _harpoonHeadRt.gameObject.SetActive(bActive);
            if (bActive)
            {
                Vector2 p0 = _diverRt.anchoredPosition;
                Vector2 p1 = new Vector2(_sim.MainBolt.X * PixelsPerUnit, -_sim.MainBolt.Depth * PixelsPerUnit);
                Vector2 delta = p1 - p0;
                _harpoonLineRt.anchoredPosition = p0;
                _harpoonLineRt.sizeDelta = new Vector2(delta.magnitude, 6f);
                _harpoonLineRt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                _harpoonHeadRt.anchoredPosition = p1;
            }
            _subBoltRt.gameObject.SetActive(_sim.SubBolt.Active);
            if (_sim.SubBolt.Active)
                _subBoltRt.anchoredPosition = new Vector2(_sim.SubBolt.X * PixelsPerUnit, -_sim.SubBolt.Depth * PixelsPerUnit);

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
                float flip = f.FacingRight ? 1f : -1f;
                float wiggle = 1f + Mathf.Sin(f.SwimPhase * 2f) * 0.05f;
                fv.Body.rectTransform.localScale = new Vector3(flip * wiggle, 1f / wiggle, 1f);

                if (f.HitFlashTimer > 0f) fv.Body.color = new Color(1f, 0.55f, 0.50f, 1f);
                else if (f.StunTimer > 0f) fv.Body.color = new Color(0.55f, 0.90f, 1f, 1f);
                else if (f.TelegraphTimer > 0f) fv.Body.color = new Color(1f, 0.36f, 0.30f, 1f);
                else fv.Body.color = Color.white;

                var alertTf = fv.Root.Find("Alert");
                if (alertTf != null) alertTf.gameObject.SetActive(f.TelegraphTimer > 0f);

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
            _zoneTxt.text = GameDefs.GetDepthZoneName(_sim.DiverDepth);
            _cargoTxt.text = $"{_sim.CargoKg:F1}/{_sim.MaxCargoKg:F1}kg ({_sim.Bag.Count}条)";
            _cargoTxt.color = _sim.Overweight ? new Color(1f, 0.44f, 0.34f) : new Color(0.96f, 0.98f, 0.84f);

            _pressureBanner.SetActive(_sim.PressureWarning);
            _airliftBtnObj.SetActive(_sim.NearFullCargo || _sim.Bag.Count >= 4);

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
            _rescueModal.SetActive(true);
            int est = _sim.EstimateBagValue();
            _rescueSummaryTxt.text = _sim.Bag.Count > 0
                ? $"背包携有 {_sim.Bag.Count} 条鲜鱼（夜市估价约 {est} 金币）！\n放弃救援将丢失除 1 条外的全部渔获！"
                : "本趟暂无鱼获，呼叫无人机即可满氧再探深海！";
        }

        Vector2 WorldToScreenOffset(float wx, float depth) => new Vector2(wx * PixelsPerUnit, (_camDepth - depth) * PixelsPerUnit);
        void TriggerShake(float dur, float mag) { _shakeTimer = Mathf.Max(_shakeTimer, dur); _shakeMag = Mathf.Max(_shakeMag, mag); }

        void OnOceanPointerDown(BaseEventData data)
        {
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
            _joyActive = false;
            _joyInput = Vector2.zero;
            _joyBase.gameObject.SetActive(false);
        }

        static void AddTrigger(EventTrigger tr, EventTriggerType type, Action<BaseEventData> cb)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(d => cb(d));
            tr.triggers.Add(entry);
        }
    }
}
