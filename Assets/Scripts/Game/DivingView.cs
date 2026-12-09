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
    /// 白天深海蓝洞潜猎实机视图（忠实还原《潜水员戴夫》三层蓝洞水色、丁达尔光柱、弧形鱼叉瞄准、大鱼拉扯角力、鲨鱼Boss与纯IAA无人机救援）。
    /// </summary>
    public sealed class DivingView : MonoBehaviour
    {
        BlueDiverApp _app;
        DiveSim _sim;

        Image _oceanTopBg;
        Image _oceanBotBg;
        RectTransform _worldLayer;
        RectTransform _diverRt;
        Image _diverImg;
        Image _aimArcImg;
        RectTransform _aimLineRt;
        RectTransform _harpoonLineRt;
        RectTransform _harpoonHeadRt;
        RectTransform _subBoltRt;

        // 动态海洋光柱与气泡装饰
        readonly List<RectTransform> _sunbeams = new List<RectTransform>();
        readonly List<RectTransform> _bubbles = new List<RectTransform>();
        readonly List<Vector2> _bubbleSpeeds = new List<Vector2>();

        // 实体视觉池
        readonly Dictionary<int, FishVisual> _fishViews = new Dictionary<int, FishVisual>();
        readonly Dictionary<int, RectTransform> _propViews = new Dictionary<int, RectTransform>();

        // 原版左下角经典复合仪表盘（O2圆环 + 冲刺耐力条 + 深度 + 负重）
        Image _o2Ring;
        Text _o2ValTxt;
        Image _dashFill;
        Text _depthTxt;
        Text _zoneTxt;
        Text _cargoTxt;
        GameObject _pressureBanner;

        // 顶部 Boss 血条 & 快捷空运无人机按钮
        GameObject _bossBarObj;
        Image _bossHpFill;
        Text _bossNameTxt;
        GameObject _airliftBtnObj;

        // 大鱼拉扯角力条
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
            public Image AlertIcon;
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

            // 1. 无缝丝滑单张纵向渐变海洋背景（零硬接缝！）
            _oceanTopBg = UiKit.CreateImage("OceanGrad", root, BuildOceanGradientSprite());
            UiKit.Stretch(_oceanTopBg.rectTransform);
            _oceanTopBg.preserveAspect = false;
            _oceanBotBg = _oceanTopBg;

            // 丁达尔阳光柱（浅中层可见，随深度渐淡）
            for (int i = 0; i < 5; i++)
            {
                var beam = UiKit.CreatePanel("Beam_" + i, root, new Color(0.84f, 0.99f, 1f, 0.11f), false);
                beam.raycastTarget = false;
                var brt = beam.rectTransform;
                brt.anchorMin = new Vector2(0.08f + i * 0.20f, 0.25f);
                brt.anchorMax = new Vector2(0.17f + i * 0.20f, 1.04f);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                brt.localRotation = Quaternion.Euler(0, 0, -10f + i * 2.5f);
                _sunbeams.Add(brt);
            }

            // 视差气泡粒子
            for (int i = 0; i < 18; i++)
            {
                var b = UiKit.CreateImage("Bubble_" + i, root, UiKit.RingSprite, new Color(0.88f, 0.98f, 1f, 0.34f));
                b.raycastTarget = false;
                var rt = b.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                float sz = UnityEngine.Random.Range(14f, 34f);
                rt.sizeDelta = new Vector2(sz, sz);
                rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-500f, 500f), UnityEngine.Random.Range(-900f, 900f));
                _bubbles.Add(rt);
                _bubbleSpeeds.Add(new Vector2(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(55f, 130f)));
            }

            // 2. 世界渲染层（以屏幕中心为相机焦点）
            _worldLayer = UiKit.CreateRect("WorldLayer", root);
            _worldLayer.anchorMin = new Vector2(0.5f, 0.5f);
            _worldLayer.anchorMax = new Vector2(0.5f, 0.5f);
            _worldLayer.sizeDelta = Vector2.zero;

            // 两侧海底珊瑚岩壁剪影装饰（增加纵深与参照物速度感！）
            BuildDepthLandmarks();

            // 鱼叉绳与瞄准虚线
            var aimLine = UiKit.CreatePanel("AimLine", _worldLayer, new Color(0.95f, 0.98f, 0.72f, 0.45f), false);
            aimLine.raycastTarget = false;
            _aimLineRt = aimLine.rectTransform;
            _aimLineRt.pivot = new Vector2(0f, 0.5f);
            _aimLineRt.sizeDelta = new Vector2(210f, 5f);

            var hLine = UiKit.CreatePanel("HarpoonRope", _worldLayer, new Color(0.86f, 0.96f, 1f, 0.92f), false);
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
            _diverRt.sizeDelta = new Vector2(158f, 94f);

            // 原版标志性发光弧形瞄准光环
            _aimArcImg = UiKit.CreateImage("AimArc", _worldLayer, UiKit.RingSprite, new Color(0.96f, 1f, 0.85f, 0.72f));
            _aimArcImg.raycastTarget = false;
            _aimArcImg.type = Image.Type.Filled;
            _aimArcImg.fillMethod = Image.FillMethod.Radial360;
            _aimArcImg.fillAmount = 0.24f;
            _aimArcImg.rectTransform.sizeDelta = new Vector2(195f, 195f);

            // 3. 全屏触控摇杆捕获层（位于 HUD 下方，不挡按钮！）
            var touchCatcher = UiKit.CreatePanel("TouchCatcher", root, new Color(0, 0, 0, 0), false);
            UiKit.Stretch(touchCatcher.rectTransform);
            var trigger = touchCatcher.gameObject.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.PointerDown, OnOceanPointerDown);
            AddTrigger(trigger, EventTriggerType.Drag, OnOceanPointerDrag);
            AddTrigger(trigger, EventTriggerType.PointerUp, OnOceanPointerUp);

            // 浮动虚拟摇杆可视化
            var jb = UiKit.CreateImage("JoyBase", root, UiKit.RingSprite, new Color(1f, 1f, 1f, 0.38f));
            jb.raycastTarget = false;
            _joyBase = jb.rectTransform;
            _joyBase.sizeDelta = new Vector2(170f, 170f);
            var jk = UiKit.CreateImage("JoyKnob", _joyBase, UiKit.CircleSprite, new Color(0.98f, 0.84f, 0.34f, 0.88f));
            jk.raycastTarget = false;
            _joyKnob = jk.rectTransform;
            _joyKnob.sizeDelta = new Vector2(72f, 72f);
            _joyBase.gameObject.SetActive(false);

            BuildDivingHud(root);
            BuildChestModal(root);
            BuildRescueModal(root);
        }

        void BuildDepthLandmarks()
        {
            // 在 0~150m 的左右岩崖生成柔和冷色调有机圆礁群，提供自然深潜速度参照（无生硬方块边）
            Color[] zoneCols =
            {
                new Color(0.05f, 0.42f, 0.60f, 0.36f),
                new Color(0.05f, 0.24f, 0.46f, 0.50f),
                new Color(0.04f, 0.11f, 0.26f, 0.68f),
            };
            for (int d = 12; d <= 146; d += 12)
            {
                int z = d < 40 ? 0 : (d < 90 ? 1 : 2);
                bool left = (d / 12) % 2 == 0;
                for (int k = 0; k < 2; k++)
                {
                    var rock = UiKit.CreateImage($"Rock_{d}_{k}", _worldLayer, UiKit.CircleSprite, zoneCols[z]);
                    rock.raycastTarget = false;
                    var rt = rock.rectTransform;
                    float dia = UnityEngine.Random.Range(150f, 260f);
                    rt.sizeDelta = new Vector2(dia * 1.25f, dia * 0.85f);
                    float x = left ? -540f + k * 55f : 540f - k * 55f;
                    rt.anchoredPosition = new Vector2(x, -(d + k * 1.8f) * PixelsPerUnit);
                }
            }
        }

        void BuildDivingHud(Transform root)
        {
            // 顶部：水压警报 + Boss 血条 + 右上「浮出水面」撤离按钮（避让胶囊！）
            var surfBtn = UiKit.CreateButton("SurfaceBtn", root, "← 返回渔船", new Color(0.14f, 0.66f, 0.46f, 0.94f), Color.white, 26, () =>
            {
                AudioManager.Instance?.Play("sfx_dive_splash", 0.8f);
                _sim.SurfaceSafely();
                _app.OnDiveComplete(_sim);
            }, true);
            surfBtn.GetComponent<RectTransform>().SetAnchors(0.03f, 0.885f, 0.33f, 0.942f);

            // 空运无人机按钮（货箱快满时亮起，点击看激励视频清包续潜！）
            var airBtn = UiKit.CreateButton("AirliftBtn", root, "空运回船(清包)", new Color(0.92f, 0.56f, 0.12f, 0.96f), Color.white, 24, () =>
            {
                if (_sim == null || _sim.Bag.Count == 0) return;
                _app.RequestRewardedAd("dive_airlift_drone", $"空运无人机将当前 {_sim.Bag.Count} 条鲜鱼安全拉回船上，清空负重！", () =>
                {
                    int moved = _sim.AirliftCargoViaAd();
                    UiKit.SpawnFloatingToast($"已安全空运 {moved} 条鱼回船！继续深潜！", new Vector2(0, 140), new Color(0.55f, 1f, 0.78f), 32);
                });
            }, true);
            airBtn.GetComponent<RectTransform>().SetAnchors(0.35f, 0.885f, 0.72f, 0.942f);
            _airliftBtnObj = airBtn.gameObject;
            _airliftBtnObj.SetActive(false);

            // 水压超限警示条
            var pBan = UiKit.CreatePanel("PressureWarn", root, new Color(0.84f, 0.16f, 0.16f, 0.92f), true);
            pBan.rectTransform.SetAnchors(0.14f, 0.815f, 0.86f, 0.865f);
            UiKit.CreateText("PTxt", pBan.transform, "[警告] 超过潜水服安全深度！氧气消耗加倍！", 25, Color.white, TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.03f, 0f, 0.97f, 1f);
            _pressureBanner = pBan.gameObject;
            _pressureBanner.SetActive(false);

            // Boss 血条
            var bossCard = UiKit.CreatePanel("BossBar", root, new Color(0.16f, 0.05f, 0.10f, 0.92f), true);
            bossCard.rectTransform.SetAnchors(0.10f, 0.755f, 0.90f, 0.812f);
            _bossNameTxt = UiKit.CreateText("BName", bossCard.transform, "[BOSS] 巨齿白鲨·铁颚", 24, new Color(1f, 0.84f, 0.42f), TextAnchor.MiddleLeft, true, true);
            _bossNameTxt.rectTransform.SetAnchors(0.04f, 0.48f, 0.96f, 0.96f);
            var bTrack = UiKit.CreatePanel("BTrack", bossCard.transform, new Color(0.06f, 0.02f, 0.04f, 1f), true);
            bTrack.rectTransform.SetAnchors(0.04f, 0.14f, 0.96f, 0.44f);
            _bossHpFill = UiKit.CreatePanel("BFill", bTrack.transform, new Color(0.92f, 0.22f, 0.26f, 1f), true);
            _bossHpFill.rectTransform.SetAnchors(0f, 0f, 1f, 1f);
            _bossBarObj = bossCard.gameObject;
            _bossBarObj.SetActive(false);

            // 大鱼拉扯角力条（屏幕中下部高亮）
            var stCard = UiKit.CreatePanel("StruggleCard", root, new Color(0.06f, 0.14f, 0.24f, 0.94f), true);
            stCard.rectTransform.SetAnchors(0.14f, 0.26f, 0.86f, 0.34f);
            UiKit.CreateText("STxt", stCard.transform, "狂点【发射鱼叉】把大鱼拽上来！", 26, new Color(1f, 0.90f, 0.38f), TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.04f, 0.48f, 0.96f, 0.96f);
            var stTrack = UiKit.CreatePanel("STrack", stCard.transform, new Color(0.04f, 0.08f, 0.14f, 1f), true);
            stTrack.rectTransform.SetAnchors(0.06f, 0.14f, 0.94f, 0.44f);
            _struggleFill = UiKit.CreatePanel("SFill", stTrack.transform, new Color(0.24f, 0.90f, 0.56f, 1f), true);
            _struggleFill.rectTransform.SetAnchors(0f, 0f, 0.4f, 1f);
            _struggleObj = stCard.gameObject;
            _struggleObj.SetActive(false);

            // 原版灵魂左下角复合仪表盘（O2圆环 + 冲刺耐力 + 深度 + 负重）
            var dashCard = UiKit.CreatePanel("DiveDashboard", root, new Color(0.05f, 0.13f, 0.22f, 0.88f), true);
            dashCard.rectTransform.SetAnchors(0.03f, 0.035f, 0.56f, 0.165f);

            var o2Bg = UiKit.CreateImage("O2Bg", dashCard.transform, UiKit.CircleSprite, new Color(0.04f, 0.09f, 0.16f, 1f));
            o2Bg.rectTransform.SetAnchors(0.03f, 0.10f, 0.37f, 0.90f);
            _o2Ring = UiKit.CreateImage("O2Ring", o2Bg.transform, UiKit.RingSprite, new Color(0.18f, 0.82f, 0.98f, 1f));
            UiKit.Stretch(_o2Ring.rectTransform, 4f, 4f, 4f, 4f);
            _o2Ring.type = Image.Type.Filled;
            _o2Ring.fillMethod = Image.FillMethod.Radial360;
            _o2Ring.fillOrigin = (int)Image.Origin360.Top;
            _o2Ring.fillClockwise = false;
            _o2ValTxt = UiKit.CreateText("O2Num", o2Bg.transform, "95", 34, Color.white, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_o2ValTxt.rectTransform);
            var o2Lbl = UiKit.CreateText("O2Lbl", o2Bg.transform, "O2", 18, new Color(0.68f, 0.92f, 1f), TextAnchor.UpperCenter, false, false);
            o2Lbl.rectTransform.SetAnchors(0f, 0.62f, 1f, 0.94f);

            // 冲刺紫条
            var dashTrack = UiKit.CreatePanel("DashTrack", dashCard.transform, new Color(0.12f, 0.08f, 0.20f, 1f), true);
            dashTrack.rectTransform.SetAnchors(0.40f, 0.76f, 0.95f, 0.90f);
            _dashFill = UiKit.CreatePanel("DashFill", dashTrack.transform, new Color(0.76f, 0.42f, 0.98f, 1f), true);
            _dashFill.rectTransform.SetAnchors(0f, 0f, 1f, 1f);

            _depthTxt = UiKit.CreateText("Depth", dashCard.transform, "7.5m", 32, Color.white, TextAnchor.MiddleLeft, true, true);
            _depthTxt.rectTransform.SetAnchors(0.40f, 0.40f, 0.72f, 0.74f);
            _zoneTxt = UiKit.CreateText("Zone", dashCard.transform, "阳光浅海", 21, new Color(0.62f, 0.94f, 1f), TextAnchor.MiddleRight, false, false);
            _zoneTxt.rectTransform.SetAnchors(0.68f, 0.40f, 0.95f, 0.74f);
            _cargoTxt = UiKit.CreateText("Cargo", dashCard.transform, "负重 0.0/14.0kg", 22, new Color(0.95f, 0.96f, 0.82f), TextAnchor.MiddleLeft, false, true);
            _cargoTxt.rectTransform.SetAnchors(0.40f, 0.08f, 0.96f, 0.40f);

            // 右下角核心操作按钮：黄金鱼叉发射 + 青色冲刺推进
            var fireBtn = UiKit.CreateButton("HarpoonBtn", root, "发射鱼叉\n[捕鱼]", new Color(0.94f, 0.64f, 0.14f, 0.98f), Color.white, 30, () =>
            {
                if (_sim != null && _sim.FireHarpoon())
                {
                    AudioManager.Instance?.Play("sfx_harpoon_fire", 0.92f);
                    PlatformService.VibrateLight();
                }
            }, true);
            fireBtn.GetComponent<RectTransform>().SetAnchors(0.72f, 0.04f, 0.96f, 0.175f);

            var dashBtnObj = UiKit.CreatePanel("DashBtn", root, new Color(0.14f, 0.66f, 0.86f, 0.94f), true);
            dashBtnObj.rectTransform.SetAnchors(0.58f, 0.04f, 0.705f, 0.135f);
            UiKit.CreateText("DLbl", dashBtnObj.transform, "加速\n冲刺", 24, Color.white, TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.05f, 0.05f, 0.95f, 0.95f);
            var dashTr = dashBtnObj.gameObject.AddComponent<EventTrigger>();
            AddTrigger(dashTr, EventTriggerType.PointerDown, _ => _dashHeld = true);
            AddTrigger(dashTr, EventTriggerType.PointerUp, _ => _dashHeld = false);
            AddTrigger(dashTr, EventTriggerType.PointerExit, _ => _dashHeld = false);
        }

        void BuildChestModal(Transform root)
        {
            var bg = UiKit.CreatePanel("ChestModal", root, new Color(0.02f, 0.05f, 0.12f, 0.84f), false);
            UiKit.Stretch(bg.rectTransform);
            _chestModal = bg.gameObject;

            var card = UiKit.CreatePanel("Card", bg.transform, new Color(0.10f, 0.19f, 0.30f, 0.98f), true);
            card.rectTransform.SetAnchors(0.06f, 0.16f, 0.94f, 0.84f);

            UiKit.CreateText("H", card.transform, "开启沉船神兵箱！（3 选 1）", 36, new Color(1f, 0.88f, 0.38f), TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.05f, 0.87f, 0.95f, 0.97f);

            _chestListRoot = UiKit.CreateRect("List", card.transform);
            _chestListRoot.SetAnchors(0.05f, 0.22f, 0.95f, 0.85f);

            var allBtn = UiKit.CreateButton("AllAd", card.transform, "[视频] 看激励视频 · 三项神兵全都要！",
                new Color(0.92f, 0.56f, 0.12f, 1f), Color.white, 29, () =>
                {
                    _app.RequestRewardedAd("dive_chest_take_all", "沉船神兵三项全收，火力拉满横扫蓝洞！", () =>
                    {
                        _sim.PickAllChestPerksViaAd();
                        _chestModal.SetActive(false);
                        UiKit.SpawnFloatingToast("三项神兵全部觉醒！", new Vector2(0, 140), new Color(1f, 0.90f, 0.38f), 36);
                    });
                }, true);
            allBtn.GetComponent<RectTransform>().SetAnchors(0.07f, 0.05f, 0.93f, 0.18f);

            _chestModal.SetActive(false);
        }

        void BuildRescueModal(Transform root)
        {
            var bg = UiKit.CreatePanel("RescueModal", root, new Color(0.04f, 0.02f, 0.05f, 0.88f), false);
            UiKit.Stretch(bg.rectTransform);
            _rescueModal = bg.gameObject;

            var card = UiKit.CreatePanel("Card", bg.transform, new Color(0.16f, 0.10f, 0.16f, 0.98f), true);
            card.rectTransform.SetAnchors(0.07f, 0.24f, 0.93f, 0.78f);

            UiKit.CreateText("Title", card.transform, "[警报] 氧气耗尽！即将昏迷浮出！", 36, new Color(1f, 0.44f, 0.40f), TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.05f, 0.82f, 0.95f, 0.95f);

            _rescueSummaryTxt = UiKit.CreateText("Summary", card.transform, "", 27, new Color(0.98f, 0.95f, 0.88f), TextAnchor.MiddleCenter, false, true);
            _rescueSummaryTxt.rectTransform.SetAnchors(0.06f, 0.48f, 0.94f, 0.80f);

            var rescueBtn = UiKit.CreateButton("RescueAd", card.transform, "[视频] 紧急救援无人机\n满氧 + 5秒护盾 + 100% 保全鱼获！",
                new Color(0.14f, 0.74f, 0.46f, 1f), Color.white, 28, () =>
                {
                    _app.RequestRewardedAd("dive_rescue_drone", "紧急救援无人机：满氧无敌 5 秒并保住全部珍稀鱼获！", () =>
                    {
                        _sim.RescueDroneReviveViaAd();
                        _rescueModal.SetActive(false);
                        UiKit.SpawnFloatingToast("救援满氧！全部鱼获已保住！", new Vector2(0, 140), new Color(0.50f, 1f, 0.76f), 36);
                    });
                }, true);
            rescueBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.22f, 0.92f, 0.44f);

            var giveUpBtn = UiKit.CreateButton("GiveUp", card.transform, "放弃救援（仅保留 1 条最贵鲜鱼返航）",
                new Color(0.36f, 0.34f, 0.40f, 1f), new Color(0.86f, 0.88f, 0.92f), 24, () =>
                {
                    _sim.GiveUpRescueKeepOne();
                    _rescueModal.SetActive(false);
                    _app.OnDiveComplete(_sim);
                }, false);
            giveUpBtn.GetComponent<RectTransform>().SetAnchors(0.12f, 0.06f, 0.88f, 0.18f);

            _rescueModal.SetActive(false);
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        public void BeginDive(PlayerProgress progress)
        {
            ClearEntityViews();
            _sim = new DiveSim(progress, Environment.TickCount);
            _camDepth = _sim.DiverDepth;
            _joyActive = false;
            _joyInput = Vector2.zero;
            _dashHeld = false;
            _chestModal.SetActive(false);
            _rescueModal.SetActive(false);
            SpawnAllEntityViews();
            SyncVisuals();
        }

        void ClearEntityViews()
        {
            foreach (var kv in _fishViews) if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject);
            _fishViews.Clear();
            foreach (var kv in _propViews) if (kv.Value != null) Destroy(kv.Value.gameObject);
            _propViews.Clear();
        }

        void SpawnAllEntityViews()
        {
            for (int i = 0; i < _sim.Props.Count; i++)
            {
                var p = _sim.Props[i];
                var img = UiKit.CreateImage("Prop_" + p.InstanceId, _worldLayer,
                    UiKit.LoadArtSprite(p.IsChest ? "Sprites/prop_chest" : "Sprites/prop_oxygen"));
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = p.IsChest ? new Vector2(118f, 118f) : new Vector2(96f, 96f);
                _propViews[p.InstanceId] = img.rectTransform;
            }

            for (int i = 0; i < _sim.Fishes.Count; i++)
            {
                var f = _sim.Fishes[i];
                var root = UiKit.CreateRect("Fish_" + f.InstanceId, _worldLayer);
                float sz = f.Def.VisualRadius * 165f;
                root.sizeDelta = new Vector2(sz * 1.35f, sz);

                var body = UiKit.CreateImage("Body", root, UiKit.LoadArtSprite("Sprites/" + f.Def.SpriteName));
                UiKit.Stretch(body.rectTransform);
                body.raycastTarget = false;

                var alert = UiKit.CreateText("Alert", root, "!", 44, new Color(1f, 0.24f, 0.20f), TextAnchor.MiddleCenter, true, true);
                alert.rectTransform.SetAnchors(0.3f, 0.92f, 0.7f, 1.48f);
                alert.gameObject.SetActive(false);

                var hpTrack = UiKit.CreatePanel("HpTrack", root, new Color(0.05f, 0.08f, 0.14f, 0.85f), true);
                hpTrack.rectTransform.SetAnchors(0.15f, -0.18f, 0.85f, -0.04f);
                var hpFill = UiKit.CreatePanel("HpFill", hpTrack.transform, new Color(0.95f, 0.34f, 0.24f, 1f), true);
                hpFill.rectTransform.SetAnchors(0f, 0f, 1f, 1f);
                hpTrack.gameObject.SetActive(false);

                _fishViews[f.InstanceId] = new FishVisual
                {
                    Root = root,
                    Body = body,
                    AlertIcon = alert.gameObject.AddComponent<Image>(), // unused placeholder avoided below
                    HpTrack = hpTrack,
                    HpFill = hpFill,
                };
                // Keep clean text reference via child lookup
                Destroy(_fishViews[f.InstanceId].AlertIcon);
                _fishViews[f.InstanceId].AlertIcon = null;
            }

            // 把主角和鱼叉层提到实体最上方
            _aimLineRt.SetAsLastSibling();
            _harpoonLineRt.SetAsLastSibling();
            _harpoonHeadRt.SetAsLastSibling();
            _subBoltRt.SetAsLastSibling();
            _aimArcImg.transform.SetAsLastSibling();
            _diverRt.SetAsLastSibling();
        }

        void Update()
        {
            if (_sim == null) return;

            // 同时支持键盘 WASD + Space 方便桌面/开发者工具调测
            Vector2 move = _joyInput;
            float kx = Input.GetAxisRaw("Horizontal");
            float ky = -Input.GetAxisRaw("Vertical"); // 向下键 = 深度增加
            if (Mathf.Abs(kx) > 0.05f || Mathf.Abs(ky) > 0.05f) move = new Vector2(kx, ky);
            bool dash = _dashHeld || Input.GetKey(KeyCode.LeftShift);
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (_sim.FireHarpoon()) AudioManager.Instance?.Play("sfx_harpoon_fire", 0.9f);
            }

            if (_sim.Outcome == DiveOutcome.Running)
            {
                _sim.Step(Time.deltaTime, move.x, move.y, dash);
                HandleSimEvents();

                if (_sim.Outcome == DiveOutcome.WaitingChestPick) ShowChestPickModal();
                else if (_sim.Outcome == DiveOutcome.NearDeathPrompt) ShowNearDeathModal();
            }

            AnimateAmbientOcean(Time.deltaTime);
            SyncVisuals();
        }

        void HandleSimEvents()
        {
            for (int i = 0; i < _sim.FrameEvents.Count; i++)
            {
                var ev = _sim.FrameEvents[i];
                Vector2 uiPos = WorldToScreenOffset(ev.X, ev.Depth);
                switch (ev.Kind)
                {
                    case "hit":
                        AudioManager.Instance?.Play("sfx_fish_hit", 0.85f, UnityEngine.Random.Range(0.94f, 1.08f));
                        TriggerShake(0.08f, 6f);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 40f), new Color(1f, 0.90f, 0.42f), 28);
                        break;
                    case "catch":
                        AudioManager.Instance?.Play("sfx_fish_catch", 0.92f);
                        PlatformService.VibrateMedium();
                        TriggerShake(0.14f, 10f);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 60f), new Color(0.54f, 1f, 0.74f), 34);
                        break;
                    case "hurt":
                        AudioManager.Instance?.Play("sfx_shark_roar", 0.92f);
                        PlatformService.VibrateMedium();
                        TriggerShake(0.24f, 18f);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 50f), new Color(1f, 0.30f, 0.28f), 36);
                        break;
                    case "oxygen":
                        AudioManager.Instance?.Play("sfx_dive_splash", 0.82f, 1.25f);
                        UiKit.SpawnFloatingToast(ev.Label, uiPos + new Vector2(0, 40f), new Color(0.52f, 0.95f, 1f), 32);
                        break;
                    case "chest":
                        AudioManager.Instance?.Play("sfx_chest_open", 0.95f);
                        break;
                    case "boss_alert":
                        AudioManager.Instance?.Play("sfx_shark_roar", 1.0f);
                        AudioManager.Instance?.DuckBgm(2.2f);
                        TriggerShake(0.32f, 16f);
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(0, 260f), new Color(1f, 0.40f, 0.32f), 38);
                        break;
                    case "overweight":
                        UiKit.SpawnFloatingToast("货箱超重！可点顶部【空运回船】清包！", new Vector2(0, 200f), new Color(1f, 0.78f, 0.30f), 30);
                        break;
                }
            }
        }

        void AnimateAmbientOcean(float dt)
        {
            // 水色随实时深度丝滑整体渐变（无水平硬接缝！）
            float depth01 = Mathf.Clamp01(_camDepth / 135f);
            Color tintShallow = new Color(1f, 1f, 1f, 1f);
            Color tintMid = new Color(0.62f, 0.74f, 0.90f, 1f);
            Color tintAbyss = new Color(0.28f, 0.34f, 0.56f, 1f);
            _oceanTopBg.color = depth01 < 0.5f
                ? Color.Lerp(tintShallow, tintMid, depth01 * 2f)
                : Color.Lerp(tintMid, tintAbyss, (depth01 - 0.5f) * 2f);

            float beamAlpha = Mathf.Lerp(0.13f, 0.015f, depth01);
            for (int i = 0; i < _sunbeams.Count; i++)
            {
                var img = _sunbeams[i].GetComponent<Image>();
                if (img != null) img.color = new Color(0.84f, 0.99f, 1f, beamAlpha * (0.8f + 0.2f * Mathf.Sin(Time.time * 1.2f + i)));
            }

            for (int i = 0; i < _bubbles.Count; i++)
            {
                var rt = _bubbles[i];
                var spd = _bubbleSpeeds[i];
                Vector2 p = rt.anchoredPosition + new Vector2(Mathf.Sin(Time.time * 2f + i) * spd.x, spd.y) * dt;
                if (p.y > 960f) { p.y = -960f; p.x = UnityEngine.Random.Range(-500f, 500f); }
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

            // 主角定位与游动呼吸/朝向
            float swimBob = Mathf.Sin(Time.time * 5.2f) * 7f;
            _diverRt.anchoredPosition = new Vector2(_sim.DiverX * PixelsPerUnit, -_sim.DiverDepth * PixelsPerUnit + swimBob);
            float sx = _sim.DiverFacingRight ? 1f : -1f;
            _diverRt.localScale = new Vector3(sx, 1f + Mathf.Sin(Time.time * 6.0f) * 0.03f, 1f);
            _diverImg.color = (_sim.InvulnTimer > 0f && ((int)(Time.time * 14f) % 2 == 0))
                ? new Color(1f, 0.62f, 0.62f, 0.72f) : Color.white;

            // 弧形瞄准器与指向虚线（准确正对鱼叉前方！）
            float aimDeg = Mathf.Atan2(-_sim.AimDirY, _sim.AimDirX) * Mathf.Rad2Deg;
            _aimArcImg.rectTransform.anchoredPosition = _diverRt.anchoredPosition;
            _aimArcImg.rectTransform.localRotation = Quaternion.Euler(0, 0, aimDeg + 132f);
            _aimLineRt.anchoredPosition = _diverRt.anchoredPosition;
            _aimLineRt.localRotation = Quaternion.Euler(0, 0, aimDeg);

            // 鱼叉绳与弹头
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

            // 道具同步
            for (int i = 0; i < _sim.Props.Count; i++)
            {
                var p = _sim.Props[i];
                if (_propViews.TryGetValue(p.InstanceId, out var rt) && rt != null)
                {
                    rt.gameObject.SetActive(!p.Collected);
                    float bob = Mathf.Sin(Time.time * 3f + p.InstanceId) * 6f;
                    rt.anchoredPosition = new Vector2(p.X * PixelsPerUnit, -p.Depth * PixelsPerUnit + bob);
                }
            }

            // 鱼群与 Boss 同步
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
                    fv.HpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)f.Hp / Mathf.Max(1, f.MaxHp)), 1f);
            }

            // HUD 数值同步
            float o2Ratio = Mathf.Clamp01(_sim.Oxygen / Mathf.Max(1f, _sim.MaxOxygen));
            _o2Ring.fillAmount = o2Ratio;
            _o2Ring.color = o2Ratio < 0.25f ? new Color(1f, 0.28f, 0.24f) : new Color(0.20f, 0.86f, 1f);
            _o2ValTxt.text = Mathf.CeilToInt(_sim.Oxygen).ToString();
            _dashFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_sim.DashStamina), 1f);
            _depthTxt.text = $"{_sim.DiverDepth:F1}m";
            _zoneTxt.text = GameDefs.GetDepthZoneName(_sim.DiverDepth);
            _cargoTxt.text = $"负重 {_sim.CargoKg:F1}/{_sim.MaxCargoKg:F1}kg ({_sim.Bag.Count}条)";
            _cargoTxt.color = _sim.Overweight ? new Color(1f, 0.42f, 0.34f) : new Color(0.95f, 0.96f, 0.82f);

            _pressureBanner.SetActive(_sim.PressureWarning);
            _airliftBtnObj.SetActive(_sim.NearFullCargo || _sim.Bag.Count >= 4);

            var boss = _sim.FindActiveBoss();
            bool showBoss = boss != null && Mathf.Abs(boss.Depth - _sim.DiverDepth) < 22f;
            _bossBarObj.SetActive(showBoss);
            if (showBoss)
            {
                _bossNameTxt.text = $"[BOSS] {boss.Def.Name}  HP {boss.Hp}/{boss.MaxHp}";
                _bossHpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)boss.Hp / boss.MaxHp), 1f);
            }

            bool struggling = _sim.StrugglingFishId >= 0;
            _struggleObj.SetActive(struggling);
            if (struggling) _struggleFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_sim.StruggleProgress), 1f);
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

                var btn = UiKit.CreateButton("Perk_" + idx, _chestListRoot, "", new Color(0.14f, 0.28f, 0.42f, 0.98f), Color.white, 26, () =>
                {
                    _sim.PickOneChestPerk(idx);
                    _chestModal.SetActive(false);
                    UiKit.SpawnFloatingToast($"装备 {pk.Name}！", new Vector2(0, 140), new Color(0.62f, 1f, 0.84f), 34);
                }, true);
                btn.GetComponent<RectTransform>().SetAnchors(0f, bot, 1f, top);
                _chestCards.Add(btn.gameObject);

                UiKit.CreateText("PName", btn.transform, $"{pk.Name}   <color=#FFD95A>[{pk.Tag}]</color>",
                    30, Color.white, TextAnchor.MiddleLeft, true, true).rectTransform.SetAnchors(0.04f, 0.50f, 0.96f, 0.94f);
                UiKit.CreateText("PDesc", btn.transform, pk.Desc,
                    23, new Color(0.80f, 0.95f, 1f), TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.04f, 0.08f, 0.96f, 0.50f);
            }
        }

        void ShowNearDeathModal()
        {
            _rescueModal.SetActive(true);
            int est = _sim.EstimateBagValue();
            _rescueSummaryTxt.text = _sim.Bag.Count > 0
                ? $"本趟背包携带 {_sim.Bag.Count} 条鲜鱼（夜市估价约 {est} 金币）！\n放弃救援将丢失除 1 条外的全部渔获！"
                : "本趟暂无鱼获，可呼叫无人机满氧继续挑战深海大货！";
        }

        Vector2 WorldToScreenOffset(float wx, float depth)
        {
            return new Vector2(wx * PixelsPerUnit, (_camDepth - depth) * PixelsPerUnit);
        }

        void TriggerShake(float dur, float mag)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, dur);
            _shakeMag = Mathf.Max(_shakeMag, mag);
        }

        void OnOceanPointerDown(BaseEventData data)
        {
            var ped = (PointerEventData)data;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, ped.position, ped.pressEventCamera, out var lp))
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
            var ped = (PointerEventData)data;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, ped.position, ped.pressEventCamera, out var lp))
            {
                Vector2 d = lp - _joyOrigin;
                float maxR = 78f;
                Vector2 clamped = d.magnitude > maxR ? d.normalized * maxR : d;
                _joyKnob.anchoredPosition = clamped;
                // UI y 向上为正，深海 depth 向下为正，因此 y 取反
                _joyInput = new Vector2(clamped.x / maxR, -clamped.y / maxR);
            }
        }

        void OnOceanPointerUp(BaseEventData data)
        {
            _joyActive = false;
            _joyInput = Vector2.zero;
            _joyBase.gameObject.SetActive(false);
        }

        static Sprite BuildOceanGradientSprite()
        {
            const int h = 128;
            var tex = new Texture2D(2, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color bot = new Color(0.04f, 0.28f, 0.52f, 1f);
            Color mid = new Color(0.07f, 0.52f, 0.74f, 1f);
            Color top = new Color(0.16f, 0.82f, 0.92f, 1f);
            for (int y = 0; y < h; y++)
            {
                float u = y / (float)(h - 1);
                Color c = u < 0.55f ? Color.Lerp(bot, mid, u / 0.55f) : Color.Lerp(mid, top, (u - 0.55f) / 0.45f);
                tex.SetPixel(0, y, c);
                tex.SetPixel(1, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static void AddTrigger(EventTrigger tr, EventTriggerType type, Action<BaseEventData> cb)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(d => cb(d));
            tr.triggers.Add(entry);
        }
    }
}
