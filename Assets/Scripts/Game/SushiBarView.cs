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
    /// 夜晚海鲜寿司屋完整经营视图（选菜升星 + 60 秒冲刺 + 主厨3轨切鱼 + 5座食客冒泡 + 精准倒绿茶 + 狂磨芥末 + 热搜打烊报表）。
    /// </summary>
    public sealed class SushiBarView : MonoBehaviour
    {
        BlueDiverApp _app;
        SushiSim _sim;

        // 顶部 HUD（完全对齐《潜水员戴夫》班乔寿司屋 1080p 实机布局）
        Text _goldTxt;
        Text _likesTxt;
        Image _clockRing;
        Text _clockTxt;
        Text _reviewToastTxt;
        float _reviewToastTimer;

        // 墙面实时库存菜牌
        readonly List<Text> _wallStockTexts = new List<Text>();

        // 厨师 + 3 轨切鱼进度条 + 右侧山葵(芥末)竖条
        RectTransform _chefRt;
        readonly Image[] _cookFills = new Image[3];
        readonly Text[] _cookLabels = new Text[3];
        readonly GameObject[] _cookSlots = new GameObject[3];
        Image _wasabiFill;
        Text _wasabiWarnTxt;

        // 吧台 5 个座位 + 主角阿海端菜跑动
        readonly SeatVisual[] _seatViews = new SeatVisual[SushiSim.SeatCount];
        RectTransform _serverRt;
        Image _serverImg;
        Image _carryDishImg;

        // 倒绿茶精准迷你互动浮层
        GameObject _teaOverlay;
        Image _teaFillImg;
        Text _teaHintTxt;

        // 开店前菜单筹备弹窗 & 打烊热搜结算弹窗
        GameObject _prepModal;
        RectTransform _prepListRoot;
        readonly List<GameObject> _prepRows = new List<GameObject>();
        Text _prepHelperStatusTxt;

        GameObject _reportModal;
        Text _reportBodyTxt;
        Button _doubleRevBtn;

        float _wasabiSfxTimer;

        sealed class SeatVisual
        {
            public RectTransform Root;
            public Image PatronImg;
            public GameObject VipCrown;
            public GameObject BubbleObj;
            public Image BubbleIcon;
            public Image PatienceFill;
            public Text BubbleTag;
            public GameObject DirtyBadge;
            public GameObject EatBadge;
        }

        public static SushiBarView Create(Transform parent, BlueDiverApp app)
        {
            var rt = UiKit.CreateRect("SushiBarView", parent);
            UiKit.Stretch(rt);
            var v = rt.gameObject.AddComponent<SushiBarView>();
            v.Build(app);
            return v;
        }

        void Build(BlueDiverApp app)
        {
            _app = app;
            var root = (RectTransform)transform;

            var bg = UiKit.CreateImage("SushiBg", root, UiKit.LoadArtSprite("Bg/bg_sushi_interior"));
            UiKit.Stretch(bg.rectTransform);
            bg.preserveAspect = false;

            // 顶部信息栏（金币 + 热搜点赞 + 夜晚时钟）
            var top = UiKit.CreatePanel("TopHud", root, new Color(0.14f, 0.08f, 0.06f, 0.88f), true);
            top.rectTransform.SetAnchors(0.03f, 0.875f, 0.72f, 0.945f);

            _goldTxt = UiKit.CreateText("Gold", top.transform, "金币 0", 30, new Color(1f, 0.86f, 0.34f), TextAnchor.MiddleLeft, true, true);
            _goldTxt.rectTransform.SetAnchors(0.04f, 0.45f, 0.48f, 0.95f);

            _likesTxt = UiKit.CreateText("Likes", top.transform, "♥ +0  #蓝洞食堂", 26, new Color(1f, 0.56f, 0.72f), TextAnchor.MiddleLeft, true, true);
            _likesTxt.rectTransform.SetAnchors(0.48f, 0.45f, 0.98f, 0.95f);

            // 圆形倒计时夜钟
            var clockBg = UiKit.CreateImage("ClockBg", top.transform, UiKit.CircleSprite, new Color(0.08f, 0.14f, 0.24f, 1f));
            clockBg.rectTransform.SetAnchors(0.04f, 0.04f, 0.18f, 0.46f);
            _clockRing = UiKit.CreateImage("ClockRing", clockBg.transform, UiKit.RingSprite, new Color(1f, 0.78f, 0.26f, 1f));
            UiKit.Stretch(_clockRing.rectTransform, 3f, 3f, 3f, 3f);
            _clockRing.type = Image.Type.Filled;
            _clockRing.fillMethod = Image.FillMethod.Radial360;
            _clockRing.fillOrigin = (int)Image.Origin360.Top;
            _clockTxt = UiKit.CreateText("ClockTxt", top.transform, "营业剩余 60s", 24, new Color(1f, 0.95f, 0.80f), TextAnchor.MiddleLeft, false, true);
            _clockTxt.rectTransform.SetAnchors(0.20f, 0.04f, 0.96f, 0.46f);

            // 墙面挂式菜单库存条（紧贴顶栏下方）
            var wall = UiKit.CreatePanel("WallMenu", root, new Color(0.20f, 0.12f, 0.07f, 0.88f), true);
            wall.rectTransform.SetAnchors(0.03f, 0.805f, 0.97f, 0.865f);
            for (int i = 0; i < 5; i++)
            {
                var st = UiKit.CreateText("Stock_" + i, wall.transform, "", 20, new Color(1f, 0.94f, 0.80f), TextAnchor.MiddleCenter, false, true);
                st.rectTransform.SetAnchors(i * 0.2f + 0.01f, 0.05f, (i + 1) * 0.2f - 0.01f, 0.95f);
                _wallStockTexts.Add(st);
            }

            // 美食热搜弹幕短评条（严避右侧后厨进度栏，零重叠！）
            var rev = UiKit.CreatePanel("ReviewToast", root, new Color(0.96f, 0.88f, 0.92f, 0.94f), true);
            rev.rectTransform.SetAnchors(0.03f, 0.735f, 0.585f, 0.795f);
            _reviewToastTxt = UiKit.CreateText("RevTxt", rev.transform, "热搜动态：食客陆续进店，快准备上菜！", 21,
                new Color(0.26f, 0.10f, 0.16f), TextAnchor.MiddleLeft, true, false);
            _reviewToastTxt.rectTransform.SetAnchors(0.04f, 0f, 0.96f, 1f);

            // 右侧开放式主厨区（酷炫墨镜主厨自然立于原木厨台后方，无缝衔接木台面！）
            var chefImg = UiKit.CreateImage("ChefMaster", root, UiKit.LoadArtSprite("Sprites/chef_master"));
            _chefRt = chefImg.rectTransform;
            _chefRt.SetAnchors(0.70f, 0.415f, 0.98f, 0.62f);
            chefImg.raycastTarget = false;
            var chefCounter = UiKit.CreatePanel("ChefCounterLip", root, new Color(0.68f, 0.46f, 0.25f, 0.98f), true);
            chefCounter.rectTransform.SetAnchors(0.71f, 0.405f, 0.99f, 0.428f);
            chefCounter.raycastTarget = false;

            var kitchenPanel = UiKit.CreatePanel("KitchenQueue", root, new Color(0.10f, 0.16f, 0.24f, 0.90f), true);
            kitchenPanel.rectTransform.SetAnchors(0.60f, 0.675f, 0.97f, 0.795f);
            for (int i = 0; i < 3; i++)
            {
                float topY = 0.94f - i * 0.30f;
                float botY = topY - 0.25f;
                var slot = UiKit.CreatePanel("CookSlot_" + i, kitchenPanel.transform, new Color(0.06f, 0.10f, 0.16f, 0.95f), true);
                slot.rectTransform.SetAnchors(0.04f, botY, 0.96f, topY);
                var fill = UiKit.CreatePanel("Fill", slot.transform, new Color(0.24f, 0.86f, 0.56f, 1f), true);
                fill.rectTransform.SetAnchors(0f, 0f, 0.2f, 1f);
                var lbl = UiKit.CreateText("Lbl", slot.transform, "切鱼中...", 18, Color.white, TextAnchor.MiddleCenter, true, true);
                UiKit.Stretch(lbl.rectTransform);
                _cookSlots[i] = slot.gameObject;
                _cookFills[i] = fill;
                _cookLabels[i] = lbl;
                slot.gameObject.SetActive(false);
            }

            // 5 个吧台食客座位（精准对齐原木吧台与高脚凳，不再踩在桌面！）
            for (int i = 0; i < SushiSim.SeatCount; i++)
            {
                int seatIdx = i;
                float xMin = 0.02f + i * 0.172f;
                float xMax = xMin + 0.168f;
                var sRoot = UiKit.CreateRect("Seat_" + i, root);
                sRoot.SetAnchors(xMin, 0.21f, xMax, 0.54f);

                var pat = UiKit.CreateImage("Patron", sRoot, UiKit.LoadArtSprite("Sprites/guest_patron"));
                pat.rectTransform.SetAnchors(0.04f, 0.02f, 0.96f, 0.54f);
                var btn = sRoot.gameObject.AddComponent<Button>();
                btn.targetGraphic = pat;
                btn.onClick.AddListener(() => OnSeatClicked(seatIdx));

                var crown = UiKit.CreateText("Vip", sRoot, "★VIP", 22, new Color(1f, 0.86f, 0.24f), TextAnchor.MiddleCenter, true, true);
                crown.rectTransform.SetAnchors(0f, 0.52f, 1f, 0.64f);
                crown.gameObject.SetActive(false);

                // 点单气泡 + 耐心条
                var bub = UiKit.CreatePanel("Bubble", sRoot, new Color(1f, 0.98f, 0.92f, 0.96f), true);
                bub.rectTransform.SetAnchors(0.05f, 0.60f, 0.95f, 0.98f);
                var bIcon = UiKit.CreateImage("Icon", bub.transform, UiKit.LoadArtSprite("Sprites/dish_nigiri"));
                bIcon.rectTransform.SetAnchors(0.14f, 0.28f, 0.86f, 0.86f);
                var bTag = UiKit.CreateText("Tag", bub.transform, "点单", 18, new Color(0.16f, 0.12f, 0.08f), TextAnchor.MiddleCenter, true, false);
                bTag.rectTransform.SetAnchors(0.04f, 0.04f, 0.96f, 0.30f);
                var pTrack = UiKit.CreatePanel("PTrack", bub.transform, new Color(0.78f, 0.74f, 0.68f, 1f), true);
                pTrack.rectTransform.SetAnchors(0.08f, 0.88f, 0.92f, 0.96f);
                var pFill = UiKit.CreatePanel("PFill", pTrack.transform, new Color(0.22f, 0.82f, 0.44f, 1f), true);
                pFill.rectTransform.SetAnchors(0f, 0f, 1f, 1f);

                var dirty = UiKit.CreatePanel("Dirty", sRoot, new Color(0.92f, 0.54f, 0.14f, 0.94f), true);
                dirty.rectTransform.SetAnchors(0.10f, 0.56f, 0.90f, 0.74f);
                UiKit.CreateText("DT", dirty.transform, "擦桌", 22, Color.white, TextAnchor.MiddleCenter, true, true).rectTransform.SetAnchors(0, 0, 1, 1);

                var eat = UiKit.CreatePanel("Eat", sRoot, new Color(0.98f, 0.44f, 0.60f, 0.92f), true);
                eat.rectTransform.SetAnchors(0.12f, 0.56f, 0.88f, 0.72f);
                UiKit.CreateText("ET", eat.transform, "真香!", 22, Color.white, TextAnchor.MiddleCenter, true, true).rectTransform.SetAnchors(0, 0, 1, 1);

                _seatViews[i] = new SeatVisual
                {
                    Root = sRoot,
                    PatronImg = pat,
                    VipCrown = crown.gameObject,
                    BubbleObj = bub.gameObject,
                    BubbleIcon = bIcon,
                    PatienceFill = pFill,
                    BubbleTag = bTag,
                    DirtyBadge = dirty.gameObject,
                    EatBadge = eat.gameObject,
                };
            }

            // 最右侧山葵（芥末）竖向余量槽（自然贴齐右侧厨台下方，不压主厨！）
            var wCard = UiKit.CreatePanel("WasabiGauge", root, new Color(0.10f, 0.16f, 0.10f, 0.92f), true);
            wCard.rectTransform.SetAnchors(0.895f, 0.18f, 0.975f, 0.405f);
            var wIcon = UiKit.CreateImage("WIcon", wCard.transform, UiKit.LoadArtSprite("Sprites/item_wasabi"));
            wIcon.rectTransform.SetAnchors(0.08f, 0.78f, 0.92f, 0.98f);
            var wTrack = UiKit.CreatePanel("WTrack", wCard.transform, new Color(0.05f, 0.08f, 0.05f, 1f), true);
            wTrack.rectTransform.SetAnchors(0.24f, 0.06f, 0.76f, 0.76f);
            _wasabiFill = UiKit.CreatePanel("WFill", wTrack.transform, new Color(0.42f, 0.88f, 0.24f, 1f), true);
            _wasabiFill.rectTransform.SetAnchors(0f, 0f, 1f, 1f);
            _wasabiWarnTxt = UiKit.CreateText("WWarn", root, "没芥末了！", 26, new Color(1f, 0.36f, 0.26f), TextAnchor.MiddleRight, true, true);
            _wasabiWarnTxt.rectTransform.SetAnchors(0.54f, 0.155f, 0.89f, 0.205f);
            _wasabiWarnTxt.gameObject.SetActive(false);

            // 过道奔跑端菜的阿海大叔（立于暖木地板过道中）
            _serverImg = UiKit.CreateImage("DiverServer", root, UiKit.LoadArtSprite("Sprites/diver_serve"));
            _serverRt = _serverImg.rectTransform;
            _serverRt.anchorMin = new Vector2(0f, 0.155f);
            _serverRt.anchorMax = new Vector2(0f, 0.295f);
            _serverRt.sizeDelta = new Vector2(180f, 0f);
            _serverImg.raycastTarget = false;
            _carryDishImg = UiKit.CreateImage("CarryDish", _serverRt, UiKit.LoadArtSprite("Sprites/dish_nigiri"));
            _carryDishImg.rectTransform.SetAnchors(0.55f, 0.45f, 1.15f, 0.92f);
            _carryDishImg.gameObject.SetActive(false);

            // 底部 2 个大号手感按钮：【一键取餐上菜】+【按住狂磨芥末】
            var pickupBtn = UiKit.CreateButton("PickupBtn", root, "极速取餐上菜\n（或直接点食客头像）",
                new Color(0.90f, 0.46f, 0.14f, 1f), Color.white, 28, () =>
                {
                    if (_sim != null && _sim.TapKitchenPickupReady())
                        PlatformService.VibrateLight();
                }, true);
            pickupBtn.GetComponent<RectTransform>().SetAnchors(0.04f, 0.035f, 0.54f, 0.155f);

            var grindPanel = UiKit.CreatePanel("GrindBtn", root, new Color(0.28f, 0.68f, 0.22f, 1f), true);
            grindPanel.rectTransform.SetAnchors(0.57f, 0.035f, 0.96f, 0.155f);
            UiKit.CreateText("GLbl", grindPanel.transform, "按住狂磨芥末\n（补满后厨山葵）", 26, Color.white, TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.04f, 0.04f, 0.96f, 0.96f);
            var gTr = grindPanel.gameObject.AddComponent<EventTrigger>();
            AddTrigger(gTr, EventTriggerType.PointerDown, _ => _sim?.SetGrindingWasabi(true));
            AddTrigger(gTr, EventTriggerType.PointerUp, _ => _sim?.SetGrindingWasabi(false));
            AddTrigger(gTr, EventTriggerType.PointerExit, _ => _sim?.SetGrindingWasabi(false));

            BuildTeaPourOverlay(root);
            BuildPrepModal(root);
            BuildReportModal(root);
        }

        void BuildTeaPourOverlay(Transform root)
        {
            var bg = UiKit.CreatePanel("TeaOverlay", root, new Color(0.02f, 0.06f, 0.04f, 0.72f), false);
            UiKit.Stretch(bg.rectTransform);
            _teaOverlay = bg.gameObject;

            var card = UiKit.CreatePanel("TeaCard", bg.transform, new Color(0.11f, 0.20f, 0.15f, 0.98f), true);
            card.rectTransform.SetAnchors(0.16f, 0.28f, 0.84f, 0.74f);

            UiKit.CreateText("TH", card.transform, "精准倒绿茶！（停在亮绿区拿 1.5× 小费）", 28, new Color(0.76f, 1f, 0.68f), TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.05f, 0.84f, 0.95f, 0.96f);

            var cupIcon = UiKit.CreateImage("Cup", card.transform, UiKit.LoadArtSprite("Sprites/item_tea"));
            cupIcon.rectTransform.SetAnchors(0.10f, 0.28f, 0.56f, 0.80f);

            // 垂直茶水刻度条 + 亮绿 Perfect 目标带 [0.72, 0.90]
            var track = UiKit.CreatePanel("TeaTrack", card.transform, new Color(0.05f, 0.09f, 0.07f, 1f), true);
            track.rectTransform.SetAnchors(0.64f, 0.26f, 0.84f, 0.80f);
            _teaFillImg = UiKit.CreatePanel("TeaFill", track.transform, new Color(0.32f, 0.84f, 0.42f, 1f), true);
            _teaFillImg.rectTransform.SetAnchors(0f, 0f, 1f, 0.05f);
            var perfBand = UiKit.CreatePanel("PerfZone", track.transform, new Color(1f, 0.92f, 0.28f, 0.48f), false);
            perfBand.rectTransform.SetAnchors(0f, 0.72f, 1f, 0.90f);

            var stopBtn = UiKit.CreateButton("ReleaseTea", card.transform, "松手 / 点击停倒！", new Color(0.92f, 0.58f, 0.14f), Color.white, 30, () =>
            {
                _sim?.ReleaseTeaPour();
                _teaOverlay.SetActive(false);
            }, true);
            stopBtn.GetComponent<RectTransform>().SetAnchors(0.12f, 0.06f, 0.88f, 0.20f);
            _teaHintTxt = UiKit.CreateText("Hint", card.transform, "茶水注入中...", 22, Color.white, TextAnchor.MiddleCenter, false, false);
            _teaHintTxt.rectTransform.SetAnchors(0.10f, 0.21f, 0.90f, 0.26f);

            _teaOverlay.SetActive(false);
        }

        void BuildPrepModal(Transform root)
        {
            var bg = UiKit.CreatePanel("PrepModal", root, new Color(0.04f, 0.03f, 0.02f, 0.82f), false);
            UiKit.Stretch(bg.rectTransform);
            _prepModal = bg.gameObject;

            var card = UiKit.CreatePanel("Card", bg.transform, new Color(0.16f, 0.11f, 0.08f, 0.98f), true);
            card.rectTransform.SetAnchors(0.05f, 0.09f, 0.95f, 0.89f);

            UiKit.CreateText("Title", card.transform, "今晚海鲜菜单筹备（升级菜品赚翻倍！）", 32, new Color(1f, 0.88f, 0.46f), TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.04f, 0.90f, 0.96f, 0.98f);

            _prepListRoot = UiKit.CreateRect("List", card.transform);
            _prepListRoot.SetAnchors(0.04f, 0.26f, 0.96f, 0.89f);

            _prepHelperStatusTxt = UiKit.CreateText("HStat", card.transform, "当前帮手：0 名", 23, new Color(0.84f, 0.96f, 0.80f), TextAnchor.MiddleCenter, false, false);
            _prepHelperStatusTxt.rectTransform.SetAnchors(0.06f, 0.21f, 0.94f, 0.255f);

            var tempAdBtn = UiKit.CreateButton("TempHelperAd", card.transform, "[视频] 借用金牌临时工（自动磨芥末+倒茶！）",
                new Color(0.20f, 0.66f, 0.46f, 1f), Color.white, 24, () =>
                {
                    if (_sim.TempHelperHiredViaAd) return;
                    _app.RequestRewardedAd("sushi_temp_helper", "借用金牌临时工 1 晚：自动磨芥末、倒完美绿茶与擦桌！", () =>
                    {
                        _sim.HireTempServerViaAd();
                        RefreshPrepModal();
                        UiKit.SpawnFloatingToast("金牌临时工已就位！", new Vector2(0, 140), new Color(0.55f, 1f, 0.78f), 34);
                    });
                }, true);
            tempAdBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.125f, 0.94f, 0.205f);

            var openBtn = UiKit.CreateButton("OpenShopBtn", card.transform, "挂出营业牌 · 开店迎客！（60秒）",
                new Color(0.92f, 0.42f, 0.12f, 1f), Color.white, 34, () =>
                {
                    _prepModal.SetActive(false);
                    _sim.StartNightRush();
                    AudioManager.Instance?.Play("sfx_sushi_chop", 0.95f);
                }, true);
            openBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.025f, 0.94f, 0.11f);

            _prepModal.SetActive(false);
        }

        void BuildReportModal(Transform root)
        {
            var bg = UiKit.CreatePanel("ReportModal", root, new Color(0.04f, 0.03f, 0.02f, 0.86f), false);
            UiKit.Stretch(bg.rectTransform);
            _reportModal = bg.gameObject;

            var card = UiKit.CreatePanel("Card", bg.transform, new Color(0.18f, 0.12f, 0.08f, 0.98f), true);
            card.rectTransform.SetAnchors(0.07f, 0.18f, 0.93f, 0.82f);

            UiKit.CreateText("Title", card.transform, "今日蓝洞食堂 · 打烊营业报表", 36, new Color(1f, 0.88f, 0.40f), TextAnchor.MiddleCenter, true, true)
                .rectTransform.SetAnchors(0.05f, 0.84f, 0.95f, 0.96f);

            _reportBodyTxt = UiKit.CreateText("Body", card.transform, "", 28, new Color(0.98f, 0.96f, 0.90f), TextAnchor.MiddleCenter, false, true);
            _reportBodyTxt.rectTransform.SetAnchors(0.06f, 0.36f, 0.94f, 0.82f);

            _doubleRevBtn = UiKit.CreateButton("DoubleAd", card.transform, "[视频] 网红探店热搜 · 今晚营业额 ×2！",
                new Color(0.94f, 0.56f, 0.12f, 1f), Color.white, 29, () =>
                {
                    if (_sim == null || _sim.DoubleRevenueClaimed) return;
                    _app.RequestRewardedAd("sushi_double_revenue", $"美食热搜发酵：额外再领 +{ _sim.NightGoldEarned } 金币与双倍点赞！", () =>
                    {
                        int extra = _sim.ClaimDoubleRevenueViaAd();
                        AudioManager.Instance?.Play("sfx_fanfare", 0.95f);
                        _app.Save();
                        RefreshReportModal();
                        UiKit.SpawnFloatingToast($"热搜翻倍！再赚 +{extra} 金币！", new Vector2(0, 150), new Color(1f, 0.90f, 0.38f), 36);
                    });
                }, true);
            _doubleRevBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.19f, 0.92f, 0.33f);

            var nextBtn = UiKit.CreateButton("NextDay", card.transform, "迎向明天（返回渔船升级装备）",
                new Color(0.14f, 0.66f, 0.82f, 1f), Color.white, 28, () =>
                {
                    _reportModal.SetActive(false);
                    _app.OnSushiNightFinished();
                }, true);
            nextBtn.GetComponent<RectTransform>().SetAnchors(0.10f, 0.05f, 0.90f, 0.16f);

            _reportModal.SetActive(false);
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        public void BeginNight(PlayerProgress progress)
        {
            _sim = new SushiSim(progress, Environment.TickCount);
            _teaOverlay.SetActive(false);
            _reportModal.SetActive(false);
            RefreshPrepModal();
            _prepModal.SetActive(true);
            SyncVisuals();
        }

        public void ForceStartRushForQa()
        {
            if (_prepModal != null) _prepModal.SetActive(false);
            _sim?.StartNightRush();
        }

        void RefreshPrepModal()
        {
            for (int i = 0; i < _prepRows.Count; i++) Destroy(_prepRows[i]);
            _prepRows.Clear();

            var p = _app.Progress;
            _prepHelperStatusTxt.text = $"当前金币：{p.Gold}金  ·  自动服务帮手：{_sim.AutoHelpers} 名";

            int n = Math.Min(5, _sim.Menu.Count);
            for (int i = 0; i < n; i++)
            {
                var slot = _sim.Menu[i];
                var def = GameDefs.FindFish(slot.FishId);
                float top = 1f - i * 0.195f;
                float bot = top - 0.175f;

                var row = UiKit.CreatePanel("MRow_" + i, _prepListRoot, new Color(0.24f, 0.17f, 0.12f, 0.96f), true);
                row.rectTransform.SetAnchors(0f, bot, 1f, top);
                _prepRows.Add(row.gameObject);

                var ic = UiKit.CreateImage("Ic", row.transform, UiKit.LoadArtSprite("Sprites/" + def.DishSprite));
                ic.rectTransform.SetAnchors(0.02f, 0.10f, 0.18f, 0.90f);

                UiKit.CreateText("Nm", row.transform, $"{def.DishName}  Lv.{slot.DishLevel}", 25, new Color(1f, 0.94f, 0.78f), TextAnchor.MiddleLeft, true, true)
                    .rectTransform.SetAnchors(0.20f, 0.50f, 0.68f, 0.94f);
                UiKit.CreateText("St", row.transform, $"库存 {slot.Stock} 份 · 单价 {slot.UnitPrice}金", 21, new Color(0.84f, 0.96f, 1f), TextAnchor.MiddleLeft, false, false)
                    .rectTransform.SetAnchors(0.20f, 0.08f, 0.68f, 0.50f);

                int upCost = GameDefs.GetDishUpgradeCost(def, slot.DishLevel);
                string fid = slot.FishId;
                var upBtn = UiKit.CreateButton("UpDish", row.transform, upCost == 0 ? "满星" : $"升星涨价\n{upCost}金",
                    (upCost > 0 && p.Gold >= upCost) ? new Color(0.88f, 0.52f, 0.14f) : new Color(0.36f, 0.34f, 0.32f), Color.white, 21, () =>
                    {
                        if (_sim.UpgradeMenuDish(fid))
                        {
                            AudioManager.Instance?.PlayCoinCombo();
                            _app.Save();
                            RefreshPrepModal();
                        }
                        else UiKit.SpawnFloatingToast("金币不足，先开店大赚一笔！", Vector2.zero, new Color(1f, 0.55f, 0.50f), 28);
                    }, true);
                upBtn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.12f, 0.97f, 0.88f);
            }
        }

        void OnSeatClicked(int seatIndex)
        {
            if (_sim == null || !_sim.RushStarted || _sim.RushFinished) return;
            var st = _sim.Seats[seatIndex];
            if (st.State == SeatState.WaitingTea)
            {
                if (_sim.BeginTeaPour(seatIndex))
                {
                    _teaOverlay.SetActive(true);
                    AudioManager.Instance?.Play("sfx_tea_pour", 0.85f);
                }
                return;
            }
            _sim.InteractSeat(seatIndex);
        }

        void Update()
        {
            if (_sim == null || !_sim.RushStarted) return;

            if (!_sim.RushFinished)
            {
                if (_sim.IsGrindingWasabi)
                {
                    _wasabiSfxTimer -= Time.deltaTime;
                    if (_wasabiSfxTimer <= 0f)
                    {
                        _wasabiSfxTimer = 0.28f;
                        AudioManager.Instance?.Play("sfx_wasabi_grind", 0.78f, UnityEngine.Random.Range(0.95f, 1.08f));
                    }
                }

                _sim.Step(Time.deltaTime);
                HandleSushiEvents();

                if (_sim.RushFinished)
                {
                    _teaOverlay.SetActive(false);
                    AudioManager.Instance?.Play("sfx_fanfare", 0.95f);
                    AudioManager.Instance?.DuckBgm(2.0f);
                    _app.Save();
                    RefreshReportModal();
                    _reportModal.SetActive(true);
                }
            }

            if (_reviewToastTimer > 0f) _reviewToastTimer -= Time.deltaTime;
            SyncVisuals();
        }

        void HandleSushiEvents()
        {
            for (int i = 0; i < _sim.FrameEvents.Count; i++)
            {
                var ev = _sim.FrameEvents[i];
                float seatX = ev.SeatIndex >= 0 ? (SushiSim.SeatNormX(ev.SeatIndex) - 0.5f) * 980f : 0f;
                switch (ev.Kind)
                {
                    case "cook_done":
                        AudioManager.Instance?.Play("sfx_sushi_chop", 0.82f);
                        break;
                    case "serve_dish":
                        AudioManager.Instance?.PlayCoinCombo();
                        PlatformService.VibrateLight();
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(seatX, 120f), new Color(1f, 0.90f, 0.36f), 32);
                        break;
                    case "tea_perfect":
                        AudioManager.Instance?.Play("sfx_fish_catch", 0.90f);
                        PlatformService.VibrateMedium();
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(seatX, 160f), new Color(0.56f, 1f, 0.68f), 34);
                        break;
                    case "tea_good":
                    case "clean":
                        AudioManager.Instance?.PlayCoinCombo();
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(seatX, 120f), new Color(0.82f, 0.96f, 1f), 28);
                        break;
                    case "angry_leave":
                        UiKit.SpawnFloatingToast("[怒] " + ev.Label, new Vector2(seatX, 140f), new Color(1f, 0.38f, 0.34f), 30);
                        break;
                    case "wasabi_low":
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(0, 220f), new Color(1f, 0.42f, 0.30f), 32);
                        break;
                    case "review":
                        _reviewToastTxt.text = "[热搜] " + ev.Label;
                        _reviewToastTimer = 4.0f;
                        break;
                }
            }
        }

        void RefreshReportModal()
        {
            var p = _app.Progress;
            int shownGold = _sim.DoubleRevenueClaimed ? _sim.NightGoldEarned * 2 : _sim.NightGoldEarned;
            _reportBodyTxt.text =
                $"成功售出寿司：{_sim.DishesServed} 盘\n" +
                $"完美抹茶泡茶：{_sim.PerfectTeas} 杯\n" +
                $"折服美食评委：{_sim.VipDelighted} 位\n" +
                $"新增热搜点赞：+{(_sim.DoubleRevenueClaimed ? _sim.NightLikesEarned * 2 : _sim.NightLikesEarned)}（{p.CookstaRankName()}）\n\n" +
                $"<color=#FFD95A>今晚总计进账：{shownGold:N0} 金币</color>";

            _doubleRevBtn.interactable = !_sim.DoubleRevenueClaimed;
            var lbl = _doubleRevBtn.GetComponentInChildren<Text>();
            if (lbl != null)
                lbl.text = _sim.DoubleRevenueClaimed ? "已触发网红热搜双倍结算！" : "[视频] 网红探店热搜 · 今晚营业额 ×2！";
        }

        void SyncVisuals()
        {
            if (_sim == null) return;
            _goldTxt.text = $"金币 {_app.Progress.Gold + (_sim.RushFinished ? 0 : _sim.NightGoldEarned):N0}";
            _likesTxt.text = $"♥ +{_sim.NightLikesEarned}  #{_app.Progress.CookstaRankName()}";
            float tRatio = Mathf.Clamp01(_sim.TimeRemaining / SushiSim.RushDuration);
            _clockRing.fillAmount = tRatio;
            _clockTxt.text = _sim.RushStarted ? $"营业剩余 {Mathf.CeilToInt(_sim.TimeRemaining)}s" : "准备开张";

            // 墙面菜单库存
            for (int i = 0; i < _wallStockTexts.Count; i++)
            {
                if (i < _sim.Menu.Count)
                {
                    var m = _sim.Menu[i];
                    var f = GameDefs.FindFish(m.FishId);
                    _wallStockTexts[i].text = m.Stock > 0 ? $"{f.Name}\n{m.Stock}/{m.InitialStock}" : $"{f.Name}\n<color=#FF6666>售罄</color>";
                }
                else _wallStockTexts[i].text = "";
            }

            // 主厨动态呼吸切鱼
            bool cooking = _sim.KitchenQueue.Count > 0 && _sim.Wasabi > 0.5f;
            float chopOsc = cooking ? Mathf.Sin(Time.time * 16f) * 0.05f : Mathf.Sin(Time.time * 2.5f) * 0.015f;
            _chefRt.localScale = new Vector3(1f + chopOsc, 1f - chopOsc, 1f);

            // 3 轨切鱼进度条
            for (int i = 0; i < 3; i++)
            {
                if (i < _sim.KitchenQueue.Count)
                {
                    var ord = _sim.KitchenQueue[i];
                    var f = GameDefs.FindFish(ord.FishId);
                    _cookSlots[i].SetActive(true);
                    _cookFills[i].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ord.Progress), 1f);
                    _cookFills[i].color = ord.Ready ? new Color(1f, 0.78f, 0.22f) : new Color(0.24f, 0.86f, 0.56f);
                    _cookLabels[i].text = ord.Ready ? $"{f.Name} 就绪!" : $"切制 {f.Name} {(int)(ord.Progress * 100)}%";
                }
                else _cookSlots[i].SetActive(false);
            }

            // 芥末条
            float wRatio = Mathf.Clamp01(_sim.Wasabi / 100f);
            _wasabiFill.rectTransform.anchorMax = new Vector2(1f, wRatio);
            _wasabiFill.color = wRatio < 0.25f ? new Color(1f, 0.34f, 0.24f) : new Color(0.44f, 0.88f, 0.24f);
            _wasabiWarnTxt.gameObject.SetActive(_sim.RushStarted && wRatio < 0.22f);

            // 5 个座位食客状态
            for (int i = 0; i < SushiSim.SeatCount; i++)
            {
                var st = _sim.Seats[i];
                var sv = _seatViews[i];
                bool occupied = st.State != SeatState.Empty;
                sv.PatronImg.gameObject.SetActive(occupied && st.State != SeatState.DirtyPlate);
                sv.VipCrown.SetActive(occupied && st.IsVip && st.State != SeatState.DirtyPlate);
                sv.DirtyBadge.SetActive(st.State == SeatState.DirtyPlate);
                sv.EatBadge.SetActive(st.State == SeatState.Eating);

                bool showBubble = st.State == SeatState.WaitingTea || st.State == SeatState.WaitingDish;
                sv.BubbleObj.SetActive(showBubble);
                if (showBubble)
                {
                    sv.PatienceFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(st.Patience), 1f);
                    sv.PatienceFill.color = st.Patience < 0.30f ? new Color(0.95f, 0.26f, 0.22f) : new Color(0.22f, 0.82f, 0.44f);
                    if (st.State == SeatState.WaitingTea)
                    {
                        sv.BubbleIcon.sprite = UiKit.LoadArtSprite("Sprites/item_tea");
                        sv.BubbleTag.text = "点绿茶";
                    }
                    else
                    {
                        var f = GameDefs.FindFish(st.OrderedFishId);
                        sv.BubbleIcon.sprite = UiKit.LoadArtSprite("Sprites/" + f.DishSprite);
                        sv.BubbleTag.text = f.Name;
                    }
                }
            }

            // 阿海跑动位置
            float px = _sim.ServerX * 1020f;
            _serverRt.anchoredPosition = new Vector2(px, Mathf.Sin(Time.time * 10f) * 6f);
            _carryDishImg.gameObject.SetActive(!string.IsNullOrEmpty(_sim.CarryingFishId));

            // 倒绿茶实时刻度条
            if (_sim.TeaPouring)
            {
                _teaOverlay.SetActive(true);
                _teaFillImg.rectTransform.anchorMax = new Vector2(1f, Mathf.Clamp01(_sim.TeaFill));
                bool inZone = _sim.TeaFill >= 0.72f && _sim.TeaFill <= 0.90f;
                _teaHintTxt.text = inZone ? "就是现在！立刻松手拿 Perfect！" : "茶水上升中... 瞄准金色亮区！";
                _teaHintTxt.color = inZone ? new Color(1f, 0.92f, 0.32f) : Color.white;
            }
            else if (_teaOverlay.activeSelf)
            {
                _teaOverlay.SetActive(false);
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
