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
    /// 夜晚海鲜寿司屋完整经营视图（和风雪松原木和纸弹窗 + 3 款零双凳穿帮坐姿食客 + 云朵手绘点单气泡 + 浮空切鱼细条 + 3D 釉面大钮）。
    /// </summary>
    public sealed class SushiBarView : MonoBehaviour
    {
        BlueDiverApp _app;
        SushiSim _sim;

        Text _goldTxt;
        Text _likesTxt;
        Image _clockRing;
        Text _clockTxt;
        Text _reviewToastTxt;
        float _reviewToastTimer;

        readonly List<Text> _wallStockTexts = new List<Text>();

        RectTransform _chefRt;
        readonly Image[] _cookFills = new Image[3];
        readonly Text[] _cookLabels = new Text[3];
        readonly GameObject[] _cookSlots = new GameObject[3];
        Image _wasabiFill;
        Text _wasabiWarnTxt;

        readonly SeatVisual[] _seatViews = new SeatVisual[SushiSim.SeatCount];
        RectTransform _serverRt;
        Image _serverImg;
        Image _carryDishImg;

        GameObject _teaOverlay;
        Image _teaFillImg;
        Text _teaHintTxt;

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

            // === 顶部和风资源胶囊（严避右上微信胶囊 x <= 0.725）===
            _goldTxt = UiKit.CreateCurrencyPill("GoldPill", root, "UI/Studio/Pills/pill_obsidian",
                "UI/Icons/icon_coin", "0", new Color(1f, 0.90f, 0.44f));
            _goldTxt.transform.parent.GetComponent<RectTransform>().SetAnchors(0.03f, 0.892f, 0.34f, 0.944f);

            _likesTxt = UiKit.CreateCurrencyPill("LikesPill", root, "UI/Studio/Pills/pill_obsidian",
                "UI/Icons/icon_heart_star", "+0 · 蓝洞食堂", new Color(1f, 0.78f, 0.86f));
            _likesTxt.transform.parent.GetComponent<RectTransform>().SetAnchors(0.355f, 0.892f, 0.725f, 0.944f);

            // 第二排左：精致营业倒计时夜钟胶囊
            var clockPill = UiKit.CreateSkinPanel("ClockPill", root, "UI/Studio/Pills/pill_gold", Color.white, true);
            clockPill.raycastTarget = false;
            clockPill.rectTransform.SetAnchors(0.03f, 0.832f, 0.32f, 0.880f);
            var clockBg = UiKit.CreateImage("ClockBg", clockPill.transform, UiKit.CircleSprite, new Color(0.10f, 0.14f, 0.24f, 1f));
            clockBg.rectTransform.SetAnchors(0.06f, 0.12f, 0.28f, 0.88f);
            _clockRing = UiKit.CreateImage("ClockRing", clockBg.transform, UiKit.RingSprite, new Color(1f, 0.82f, 0.28f, 1f));
            UiKit.Stretch(_clockRing.rectTransform, 3f, 3f, 3f, 3f);
            _clockRing.type = Image.Type.Filled;
            _clockRing.fillMethod = Image.FillMethod.Radial360;
            _clockRing.fillOrigin = (int)Image.Origin360.Top;
            _clockTxt = UiKit.CreateText("ClockTxt", clockPill.transform, "剩 60s", UiKit.FontMin, new Color(1f, 0.98f, 0.88f), TextAnchor.MiddleLeft, true, true, UiKit.WarmOutline);
            _clockTxt.rectTransform.SetAnchors(0.32f, 0.04f, 0.95f, 0.96f);

            // 第二排右：和风原木实时菜单库存匾（紧贴顶栏下方，字号 >= 26px 单行清晰！）
            var wall = UiKit.CreateSkinPanel("WallMenu", root, "UI/ui_wood_sign", Color.white, true);
            wall.raycastTarget = false;
            wall.rectTransform.SetAnchors(0.335f, 0.828f, 0.97f, 0.882f);
            for (int i = 0; i < 4; i++)
            {
                var st = UiKit.CreateText("Stock_" + i, wall.transform, "", UiKit.FontMin, new Color(1f, 0.95f, 0.82f), TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
                st.rectTransform.SetAnchors(0.02f + i * 0.24f, 0.06f, 0.02f + (i + 1) * 0.24f, 0.94f);
                _wallStockTexts.Add(st);
            }

            // 左侧温润奶油热搜动态条（严避右侧灯笼与后厨条）
            var rev = UiKit.CreateSkinPanel("ReviewToast", root, "UI/Studio/Pills/pill_ivory", Color.white, true);
            rev.raycastTarget = false;
            rev.rectTransform.SetAnchors(0.03f, 0.768f, 0.58f, 0.818f);
            _reviewToastTxt = UiKit.CreateText("RevTxt", rev.transform, "热搜：食客进店，准备上菜！", UiKit.FontMin,
                UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            _reviewToastTxt.rectTransform.SetAnchors(0.05f, 0.04f, 0.95f, 0.96f);

            // 右侧主厨（自然贴合背景原木厨台后沿，双分辨率零悬空！）
            var chefImg = UiKit.CreateImage("ChefMaster", root, UiKit.LoadArtSprite("Sprites/chef_master"));
            _chefRt = chefImg.rectTransform;
            _chefRt.SetAnchors(0.71f, 0.390f, 0.98f, 0.608f);
            chefImg.raycastTarget = false;

            // 3 轨纤巧浮空切鱼进度胶囊（去掉笨重暗黑大盒子，完全露出暖灯笼与夜海！）
            for (int i = 0; i < 3; i++)
            {
                float topY = 0.812f - i * 0.044f;
                float botY = topY - 0.038f;
                var slot = UiKit.CreateSkinPanel("CookSlot_" + i, root, "UI/ui_bar_track", Color.white, true);
                slot.raycastTarget = false;
                slot.rectTransform.SetAnchors(0.61f, botY, 0.97f, topY);
                var fill = UiKit.CreateSkinPanel("Fill", slot.transform, "UI/ui_bar_fill_green", Color.white, true);
                fill.raycastTarget = false;
                fill.rectTransform.SetAnchors(0.01f, 0.10f, 0.25f, 0.90f);
                var lbl = UiKit.CreateText("Lbl", slot.transform, "切鱼中", UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true);
                UiKit.Stretch(lbl.rectTransform, 6f, 0f, 6f, 0f);
                _cookSlots[i] = slot.gameObject;
                _cookFills[i] = fill;
                _cookLabels[i] = lbl;
                slot.gameObject.SetActive(false);
            }

            // 5 个吧台食客座位（全部采用零自带凳子的 3 款手绘半身坐姿食客 + 云朵手绘点单气泡！）
            for (int i = 0; i < SushiSim.SeatCount; i++)
            {
                int seatIdx = i;
                float xMin = 0.02f + i * 0.170f;
                float xMax = xMin + 0.168f;
                var sRoot = UiKit.CreateRect("Seat_" + i, root);
                sRoot.SetAnchors(xMin, 0.250f, xMax, 0.635f);

                // 食客上半身自然坐在吧台高脚凳上方（y=0.04..0.48 精准坐齐木凳顶沿，零双凳穿帮！）
                string defaultPatron = (i % 2 == 0) ? "Sprites/patron_tourist" : "Sprites/patron_fisher";
                var pat = UiKit.CreateImage("Patron", sRoot, UiKit.LoadArtSprite(defaultPatron));
                pat.rectTransform.SetAnchors(0.02f, 0.04f, 0.98f, 0.48f);
                var btn = sRoot.gameObject.AddComponent<Button>();
                btn.targetGraphic = pat;
                btn.onClick.AddListener(() => OnSeatClicked(seatIdx));

                // VIP 金色珐琅角标
                var vipPill = UiKit.CreateSkinPanel("Vip", sRoot, "UI/Studio/Pills/pill_gold", Color.white, true);
                vipPill.raycastTarget = false;
                vipPill.rectTransform.SetAnchors(0.10f, 0.46f, 0.90f, 0.55f);
                UiKit.CreateText("VT", vipPill.transform, "★VIP", UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline)
                    .rectTransform.SetAnchors(0, 0, 1, 1);
                vipPill.gameObject.SetActive(false);

                // 圆润手绘云朵点单气泡（方正锚框配合等比保圆润，菜名与进度条 100% 落于奶油云朵内芯！）
                var bub = UiKit.CreateImage("Bubble", sRoot, UiKit.LoadArtSprite("UI/ui_cloud_bubble"));
                bub.preserveAspect = true;
                bub.raycastTarget = false;
                bub.rectTransform.SetAnchors(-0.04f, 0.56f, 1.04f, 0.81f);

                var bIcon = UiKit.CreateImage("Icon", bub.transform, UiKit.LoadArtSprite("Sprites/dish_nigiri"));
                bIcon.raycastTarget = false;
                bIcon.rectTransform.SetAnchors(0.22f, 0.44f, 0.78f, 0.78f);

                var bTag = UiKit.CreateText("Tag", bub.transform, "点单", UiKit.FontMin, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
                bTag.rectTransform.SetAnchors(0.08f, 0.26f, 0.92f, 0.45f);

                var pTrack = UiKit.CreateSkinPanel("PTrack", bub.transform, "UI/ui_bar_track", Color.white, true);
                pTrack.raycastTarget = false;
                pTrack.rectTransform.SetAnchors(0.18f, 0.80f, 0.82f, 0.90f);
                var pFill = UiKit.CreateSkinPanel("PFill", pTrack.transform, "UI/ui_bar_fill_green", Color.white, true);
                pFill.raycastTarget = false;
                pFill.rectTransform.SetAnchors(0.02f, 0.12f, 0.98f, 0.88f);

                var dirty = UiKit.CreateSkinPanel("Dirty", sRoot, "UI/Studio/Pills/pill_gold", Color.white, true);
                dirty.raycastTarget = false;
                dirty.rectTransform.SetAnchors(0.08f, 0.48f, 0.92f, 0.62f);
                UiKit.CreateText("DT", dirty.transform, "擦桌", UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline)
                    .rectTransform.SetAnchors(0, 0, 1, 1);

                var eat = UiKit.CreateSkinPanel("Eat", sRoot, "UI/Studio/Pills/pill_crimson", Color.white, true);
                eat.raycastTarget = false;
                eat.rectTransform.SetAnchors(0.08f, 0.48f, 0.92f, 0.62f);
                UiKit.CreateText("ET", eat.transform, "真香!", UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline)
                    .rectTransform.SetAnchors(0, 0, 1, 1);

                _seatViews[i] = new SeatVisual
                {
                    Root = sRoot,
                    PatronImg = pat,
                    VipCrown = vipPill.gameObject,
                    BubbleObj = bub.gameObject,
                    BubbleIcon = bIcon,
                    PatienceFill = pFill,
                    BubbleTag = bTag,
                    DirtyBadge = dirty.gameObject,
                    EatBadge = eat.gameObject,
                };
            }

            // 右侧和风木框山葵（芥末）竖向余量槽
            var wCard = UiKit.CreateSkinPanel("WasabiGauge", root, "UI/ui_wood_sign", Color.white, true);
            wCard.raycastTarget = false;
            wCard.rectTransform.SetAnchors(0.900f, 0.175f, 0.975f, 0.410f);
            var wIcon = UiKit.CreateImage("WIcon", wCard.transform, UiKit.LoadArtSprite("Sprites/item_wasabi"));
            wIcon.raycastTarget = false;
            wIcon.rectTransform.SetAnchors(0.06f, 0.78f, 0.94f, 0.98f);
            var wTrack = UiKit.CreatePanel("WTrack", wCard.transform, new Color(0.10f, 0.14f, 0.08f, 0.95f), true);
            wTrack.raycastTarget = false;
            wTrack.rectTransform.SetAnchors(0.24f, 0.06f, 0.76f, 0.76f);
            _wasabiFill = UiKit.CreatePanel("WFill", wTrack.transform, new Color(0.42f, 0.88f, 0.24f, 1f), true);
            _wasabiFill.raycastTarget = false;
            _wasabiFill.rectTransform.SetAnchors(0f, 0f, 1f, 1f);
            _wasabiWarnTxt = UiKit.CreateText("WWarn", root, "没芥末了！", 28, new Color(1f, 0.36f, 0.26f), TextAnchor.MiddleRight, true, true);
            _wasabiWarnTxt.rectTransform.SetAnchors(0.56f, 0.155f, 0.89f, 0.205f);
            _wasabiWarnTxt.gameObject.SetActive(false);

            // 地板过道奔跑端菜的阿海大叔
            _serverImg = UiKit.CreateImage("DiverServer", root, UiKit.LoadArtSprite("Sprites/diver_serve"));
            _serverRt = _serverImg.rectTransform;
            _serverRt.anchorMin = new Vector2(0f, 0.158f);
            _serverRt.anchorMax = new Vector2(0f, 0.285f);
            _serverRt.sizeDelta = new Vector2(174f, 0f);
            _serverImg.raycastTarget = false;
            _carryDishImg = UiKit.CreateImage("CarryDish", _serverRt, UiKit.LoadArtSprite("Sprites/dish_nigiri"));
            _carryDishImg.raycastTarget = false;
            _carryDishImg.rectTransform.SetAnchors(0.55f, 0.45f, 1.15f, 0.92f);
            _carryDishImg.gameObject.SetActive(false);

            // === 底部双立体 3D 釉面行动巨钮（带漆盘/山葵手绘大图标）===
            var pickupBtn = UiKit.CreateSkinButton("PickupBtn", root, "UI/ui_btn_amber", "极速上菜", Color.white, 36, () =>
            {
                if (_sim != null && _sim.TapKitchenPickupReady())
                    PlatformService.VibrateLight();
            }, "UI/Icons/icon_serve_tray", true, true, UiKit.WarmOutline);
            pickupBtn.GetComponent<RectTransform>().SetAnchors(0.03f, 0.032f, 0.52f, 0.146f);

            var grindPanel = UiKit.CreateSkinPanel("GrindBtn", root, "UI/ui_btn_jade", Color.white, true);
            grindPanel.rectTransform.SetAnchors(0.54f, 0.032f, 0.97f, 0.146f);
            grindPanel.gameObject.AddComponent<PressBounceFx>();
            var wGrater = UiKit.CreateImage("GIc", grindPanel.transform, UiKit.LoadArtSprite("UI/Icons/icon_wasabi_grater"));
            wGrater.raycastTarget = false;
            wGrater.rectTransform.SetAnchors(0.05f, 0.12f, 0.27f, 0.88f);
            UiKit.CreateText("GLbl", grindPanel.transform, "按住磨芥末", 32, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.OceanOutline)
                .rectTransform.SetAnchors(0.25f, 0.08f, 0.95f, 0.94f);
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
            var bg = UiKit.CreatePanel("TeaOverlay", root, new Color(0.02f, 0.06f, 0.04f, 0.76f), false);
            UiKit.Stretch(bg.rectTransform);
            _teaOverlay = bg.gameObject;

            var card = UiKit.CreateSkinPanel("TeaCard", bg.transform, "UI/ui_panel_izakaya", Color.white, true);
            card.rectTransform.SetAnchors(0.11f, 0.26f, 0.89f, 0.76f);
            UiKit.CreateRibbonHeader(card.transform, "精 准 倒 绿 茶", "UI/ui_banner_warm");

            var cupIcon = UiKit.CreateImage("Cup", card.transform, UiKit.LoadArtSprite("Sprites/item_tea"));
            cupIcon.rectTransform.SetAnchors(0.10f, 0.30f, 0.56f, 0.80f);

            var track = UiKit.CreateSkinPanel("TeaTrack", card.transform, "UI/ui_bar_track", Color.white, true);
            track.rectTransform.SetAnchors(0.64f, 0.28f, 0.84f, 0.80f);
            _teaFillImg = UiKit.CreatePanel("TeaFill", track.transform, new Color(0.32f, 0.84f, 0.42f, 1f), true);
            _teaFillImg.rectTransform.SetAnchors(0.10f, 0.02f, 0.90f, 0.08f);
            var perfBand = UiKit.CreatePanel("PerfZone", track.transform, new Color(1f, 0.86f, 0.22f, 0.56f), false);
            perfBand.rectTransform.SetAnchors(0.06f, 0.72f, 0.94f, 0.90f);

            _teaHintTxt = UiKit.CreateText("Hint", card.transform, "停在金色亮区拿 1.5× 小费！", UiKit.FontMin, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            _teaHintTxt.rectTransform.SetAnchors(0.08f, 0.20f, 0.92f, 0.28f);

            var stopBtn = UiKit.CreateSkinButton("ReleaseTea", card.transform, "UI/ui_btn_amber", "松手停倒", Color.white, 34, () =>
            {
                _sim?.ReleaseTeaPour();
                _teaOverlay.SetActive(false);
            }, null, true, true, UiKit.WarmOutline);
            stopBtn.GetComponent<RectTransform>().SetAnchors(0.14f, 0.055f, 0.86f, 0.19f);

            _teaOverlay.SetActive(false);
        }

        void BuildPrepModal(Transform root)
        {
            var bg = UiKit.CreatePanel("PrepModal", root, new Color(0.05f, 0.03f, 0.02f, 0.76f), false);
            UiKit.Stretch(bg.rectTransform);
            _prepModal = bg.gameObject;

            // 和风雪松原木奶油和纸窗（89% 黄金宽比，彻底告别黑棕压抑感！）
            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_izakaya", Color.white, true);
            card.rectTransform.SetAnchors(0.055f, 0.085f, 0.945f, 0.890f);

            UiKit.CreateRibbonHeader(card.transform, "今 晚 海 鲜 菜 单", "UI/ui_banner_warm");

            var listWell = UiKit.CreateSkinPanel("ListWell", card.transform, "UI/ui_card_inset", Color.white, true);
            listWell.rectTransform.SetAnchors(0.045f, 0.275f, 0.955f, 0.905f);

            _prepListRoot = UiKit.CreateRect("List", listWell.transform);
            UiKit.Stretch(_prepListRoot, 10f, 10f, 10f, 10f);

            _prepHelperStatusTxt = UiKit.CreateText("HStat", card.transform, "当前金币：120 · 自动帮手：0 名", UiKit.FontMin,
                UiKit.InkCaramel, TextAnchor.MiddleCenter, true, false);
            _prepHelperStatusTxt.rectTransform.SetAnchors(0.05f, 0.220f, 0.95f, 0.268f);

            var tempAdBtn = UiKit.CreateAdButton("TempHelperAd", card.transform, "借用金牌临时工（自动磨芥末+倒茶）", false, 26, () =>
            {
                if (_sim.TempHelperHiredViaAd) return;
                _app.RequestRewardedAd("sushi_temp_helper", "金牌临时工助阵 1 晚：自动磨芥末、倒绿茶与擦桌！", () =>
                {
                    _sim.HireTempServerViaAd();
                    RefreshPrepModal();
                    UiKit.SpawnFloatingToast("金牌临时工已就位！", new Vector2(0, 140), new Color(0.55f, 1f, 0.78f), 34);
                });
            });
            tempAdBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.132f, 0.94f, 0.214f);

            var openBtn = UiKit.CreateSkinButton("OpenShopBtn", card.transform, "UI/ui_btn_amber", "开 店 迎 客", Color.white, 38, () =>
            {
                _prepModal.SetActive(false);
                _sim.StartNightRush();
                AudioManager.Instance?.Play("sfx_sushi_chop", 0.95f);
            }, "UI/Icons/icon_dock_sushi", true, true, UiKit.WarmOutline);
            openBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.032f, 0.94f, 0.120f);

            _prepModal.SetActive(false);
        }

        void BuildReportModal(Transform root)
        {
            var bg = UiKit.CreatePanel("ReportModal", root, new Color(0.04f, 0.03f, 0.02f, 0.80f), false);
            UiKit.Stretch(bg.rectTransform);
            _reportModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_izakaya", Color.white, true);
            card.rectTransform.SetAnchors(0.055f, 0.17f, 0.945f, 0.83f);

            UiKit.CreateRibbonHeader(card.transform, "打 烊 营 业 报 表", "UI/ui_banner_warm");

            var bodyCard = UiKit.CreateSkinPanel("BodyWell", card.transform, "UI/ui_card_cream", Color.white, true);
            bodyCard.rectTransform.SetAnchors(0.06f, 0.36f, 0.94f, 0.86f);

            _reportBodyTxt = UiKit.CreateText("Body", bodyCard.transform, "", 30, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            UiKit.Stretch(_reportBodyTxt.rectTransform, 18f, 14f, 18f, 14f);

            _doubleRevBtn = UiKit.CreateAdButton("DoubleAd", card.transform, "网红探店热搜 · 营业额 ×2", true, 30, () =>
            {
                if (_sim == null || _sim.DoubleRevenueClaimed) return;
                _app.RequestRewardedAd("sushi_double_revenue", $"美食热搜发酵：额外再领 +{_sim.NightGoldEarned} 金币与双倍点赞！", () =>
                {
                    int extra = _sim.ClaimDoubleRevenueViaAd();
                    AudioManager.Instance?.Play("sfx_fanfare", 0.95f);
                    _app.Save();
                    RefreshReportModal();
                    UiKit.SpawnFloatingToast($"热搜翻倍！再赚 +{extra} 金币！", new Vector2(0, 150), new Color(1f, 0.90f, 0.38f), 36);
                });
            });
            _doubleRevBtn.GetComponent<RectTransform>().SetAnchors(0.07f, 0.195f, 0.93f, 0.330f);

            var nextBtn = UiKit.CreateSkinButton("NextDay", card.transform, "UI/ui_btn_ocean", "迎 向 明 天", Color.white, 34, () =>
            {
                _reportModal.SetActive(false);
                _app.OnSushiNightFinished();
            }, "UI/Icons/icon_anchor_home", true, true);
            nextBtn.GetComponent<RectTransform>().SetAnchors(0.10f, 0.055f, 0.90f, 0.172f);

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
            _prepHelperStatusTxt.text = $"持有金币：{p.Gold:N0}  ·  自动帮手：{_sim.AutoHelpers} 名";

            int n = Math.Min(5, _sim.Menu.Count);
            for (int i = 0; i < n; i++)
            {
                var slot = _sim.Menu[i];
                var def = GameDefs.FindFish(slot.FishId);
                float top = 1f - i * 0.198f;
                float bot = top - 0.180f;

                int upCost = GameDefs.GetDishUpgradeCost(def, slot.DishLevel);
                bool canUp = upCost > 0 && p.Gold >= upCost;
                var row = UiKit.CreateSkinPanel("MRow_" + i, _prepListRoot, canUp ? "UI/ui_card_gold" : "UI/ui_card_cream", Color.white, true);
                row.rectTransform.SetAnchors(0f, bot, 1f, top);
                _prepRows.Add(row.gameObject);

                var ic = UiKit.CreateImage("Ic", row.transform, UiKit.LoadArtSprite("Sprites/" + def.DishSprite));
                ic.rectTransform.SetAnchors(0.02f, 0.10f, 0.19f, 0.90f);

                UiKit.CreateText("Nm", row.transform, $"{def.DishName} Lv.{slot.DishLevel}", 28, UiKit.InkDark, TextAnchor.MiddleLeft, true, false)
                    .rectTransform.SetAnchors(0.21f, 0.50f, 0.68f, 0.92f);
                UiKit.CreateText("St", row.transform, $"存 {slot.Stock} 份 · 单价 {slot.UnitPrice}金", UiKit.FontMin, UiKit.InkCaramel, TextAnchor.MiddleLeft, false, false)
                    .rectTransform.SetAnchors(0.21f, 0.08f, 0.68f, 0.50f);

                string fid = slot.FishId;
                var upBtn = UiKit.CreatePriceButton("UpDish", row.transform, "升星", upCost, canUp, () =>
                {
                    if (_sim.UpgradeMenuDish(fid))
                    {
                        AudioManager.Instance?.PlayCoinCombo();
                        _app.Save();
                        RefreshPrepModal();
                    }
                    else UiKit.SpawnFloatingToast($"还差 {Math.Max(0, upCost - p.Gold)} 金币，开店大卖即可升星！", Vector2.zero, new Color(1f, 0.82f, 0.42f), 28);
                }, "UI/ui_btn_amber", "满星");
                upBtn.GetComponent<RectTransform>().SetAnchors(0.69f, 0.12f, 0.97f, 0.88f);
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
                float seatX = ev.SeatIndex >= 0 ? (SushiSim.SeatNormX(ev.SeatIndex) - 0.5f) * 940f : 0f;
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
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(seatX, 140f), new Color(1f, 0.40f, 0.34f), 30);
                        break;
                    case "wasabi_low":
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(0, 220f), new Color(1f, 0.44f, 0.32f), 32);
                        break;
                    case "review":
                        _reviewToastTxt.text = ev.Label;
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
                $"售出寿司：{_sim.DishesServed} 盘  ·  完美绿茶：{_sim.PerfectTeas} 杯\n" +
                $"折服评委：{_sim.VipDelighted} 位  ·  新增点赞：+{(_sim.DoubleRevenueClaimed ? _sim.NightLikesEarned * 2 : _sim.NightLikesEarned)}\n\n" +
                $"<color=#C96A08>今晚进账：{shownGold:N0} 金币（{p.CookstaRankName()}）</color>";

            _doubleRevBtn.interactable = !_sim.DoubleRevenueClaimed;
            var lbl = _doubleRevBtn.GetComponentInChildren<Text>();
            if (lbl != null)
                lbl.text = _sim.DoubleRevenueClaimed ? "已领取热搜双倍结算！" : "网红探店热搜 · 营业额 ×2";
        }

        void SyncVisuals()
        {
            if (_sim == null) return;
            _goldTxt.text = $"{_app.Progress.Gold + (_sim.RushFinished ? 0 : _sim.NightGoldEarned):N0}";
            _likesTxt.text = $"+{_sim.NightLikesEarned} · {_app.Progress.CookstaRankName()}";
            float tRatio = Mathf.Clamp01(_sim.TimeRemaining / SushiSim.RushDuration);
            _clockRing.fillAmount = tRatio;
            _clockTxt.text = _sim.RushStarted ? $"剩 {Mathf.CeilToInt(_sim.TimeRemaining)}s" : "准备开张";

            // 和风木匾单行简明库存（26px 零挤压）
            for (int i = 0; i < _wallStockTexts.Count; i++)
            {
                if (i < _sim.Menu.Count)
                {
                    var m = _sim.Menu[i];
                    var f = GameDefs.FindFish(m.FishId);
                    string shortNm = ShortFishMenuName(f.Id, f.Name);
                    _wallStockTexts[i].text = m.Stock > 0 ? $"{shortNm}{m.Stock}" : $"<color=#FF8877>{shortNm}空</color>";
                }
                else _wallStockTexts[i].text = "";
            }

            bool cooking = _sim.KitchenQueue.Count > 0 && _sim.Wasabi > 0.5f;
            float chopOsc = cooking ? Mathf.Sin(Time.time * 16f) * 0.045f : Mathf.Sin(Time.time * 2.5f) * 0.014f;
            _chefRt.localScale = new Vector3(1f + chopOsc, 1f - chopOsc, 1f);

            for (int i = 0; i < 3; i++)
            {
                if (i < _sim.KitchenQueue.Count)
                {
                    var ord = _sim.KitchenQueue[i];
                    var f = GameDefs.FindFish(ord.FishId);
                    string sn = f.Name.Length > 3 ? f.Name.Substring(f.Name.Length - 3) : f.Name;
                    _cookSlots[i].SetActive(true);
                    _cookFills[i].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ord.Progress), 0.90f);
                    _cookFills[i].sprite = UiKit.LoadArtSprite(ord.Ready ? "UI/ui_bar_fill_gold" : "UI/ui_bar_fill_green");
                    _cookLabels[i].text = ord.Ready ? $"{sn} 就绪" : $"{sn} {(int)(ord.Progress * 100)}%";
                }
                else _cookSlots[i].SetActive(false);
            }

            float wRatio = Mathf.Clamp01(_sim.Wasabi / 100f);
            _wasabiFill.rectTransform.anchorMax = new Vector2(1f, wRatio);
            _wasabiFill.color = wRatio < 0.25f ? new Color(1f, 0.34f, 0.24f) : new Color(0.44f, 0.88f, 0.24f);
            _wasabiWarnTxt.gameObject.SetActive(_sim.RushStarted && wRatio < 0.22f);

            // 5 个座位食客状态（VIP 显示单片眼镜美食评委，其余交替草帽游客与渔夫大叔，零双凳穿帮！）
            for (int i = 0; i < SushiSim.SeatCount; i++)
            {
                var st = _sim.Seats[i];
                var sv = _seatViews[i];
                bool occupied = st.State != SeatState.Empty;
                bool showPatron = occupied && st.State != SeatState.DirtyPlate;
                sv.PatronImg.gameObject.SetActive(showPatron);
                if (showPatron)
                {
                    string sp = st.IsVip ? "Sprites/patron_critic" : (i % 2 == 0 ? "Sprites/patron_tourist" : "Sprites/patron_fisher");
                    sv.PatronImg.sprite = UiKit.LoadArtSprite(sp);
                }
                sv.VipCrown.SetActive(showPatron && st.IsVip);
                sv.DirtyBadge.SetActive(st.State == SeatState.DirtyPlate);
                sv.EatBadge.SetActive(st.State == SeatState.Eating);

                bool showBubble = st.State == SeatState.WaitingTea || st.State == SeatState.WaitingDish;
                sv.BubbleObj.SetActive(showBubble);
                if (showBubble)
                {
                    sv.PatienceFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(st.Patience), 0.88f);
                    sv.PatienceFill.sprite = UiKit.LoadArtSprite(st.Patience < 0.32f ? "UI/ui_bar_fill_gold" : "UI/ui_bar_fill_green");
                    if (st.State == SeatState.WaitingTea)
                    {
                        sv.BubbleIcon.sprite = UiKit.LoadArtSprite("Sprites/item_tea");
                        sv.BubbleTag.text = "点绿茶";
                    }
                    else
                    {
                        var f = GameDefs.FindFish(st.OrderedFishId);
                        sv.BubbleIcon.sprite = UiKit.LoadArtSprite("Sprites/" + f.DishSprite);
                        sv.BubbleTag.text = f.Name.Length > 3 ? f.Name.Substring(f.Name.Length - 3) : f.Name;
                    }
                }
            }

            float px = _sim.ServerX * 980f;
            _serverRt.anchoredPosition = new Vector2(px, Mathf.Sin(Time.time * 10f) * 6f);
            _carryDishImg.gameObject.SetActive(!string.IsNullOrEmpty(_sim.CarryingFishId));

            if (_sim.TeaPouring)
            {
                _teaOverlay.SetActive(true);
                _teaFillImg.rectTransform.anchorMax = new Vector2(0.90f, Mathf.Clamp01(_sim.TeaFill));
                bool inZone = _sim.TeaFill >= 0.72f && _sim.TeaFill <= 0.90f;
                _teaHintTxt.text = inZone ? "就是现在！松手拿完美小费！" : "茶水上升中... 瞄准金色亮区！";
                _teaHintTxt.color = inZone ? new Color(0.84f, 0.42f, 0.04f) : UiKit.InkDark;
            }
            else if (_teaOverlay.activeSelf)
            {
                _teaOverlay.SetActive(false);
            }
        }

        static string ShortFishMenuName(string fishId, string fallback)
        {
            switch (fishId)
            {
                case "tuna":      return "金枪";
                case "lionfish":  return "狮鱼";
                case "snapper":   return "红鲷";
                case "clownfish": return "小丑";
                case "jelly":     return "水母";
                case "eel":       return "电鳗";
                case "reefshark": return "礁鲨";
                case "bossshark": return "白鲨";
                default:          return fallback.Length > 2 ? fallback.Substring(0, 2) : fallback;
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
