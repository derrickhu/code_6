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
    /// 夜晚海鲜寿司屋 AAA 温馨居酒屋经营视图（零窗户黑框 · 四张实木高脚凳像素对齐 · 厨台真实遮挡）：
    /// - 4 位食客严格对齐 bg_sushi_interior.png 四张实木高脚凳（x = 0.130 / 0.352 / 0.570 / 0.785），点单云气泡严避三盏纸灯笼；
    /// - 赤木主厨置于右侧厨房暖帘下，并由像素级同源木质厨台前景（UI/ui_counter_lip）自然遮挡腰部，杜绝悬浮半截身；
    /// - 3 条出餐进度卡水平收口于梁顶（y = 0.800..0.836），彻底让出右侧纸灯笼与月光海景窗；
    /// - 等比例放大洁净奔跑阿海（无脚底灰团）+ 托盘料理 + 冲刺耐力条 + 主题祭典夜与海底调味料倍率加成。
    /// </summary>
    public sealed class SushiBarView : MonoBehaviour
    {
        BlueDiverApp _app;
        SushiSim _sim;
        GameObject _rushHudLayer;

        Text _goldTxt;
        Text _likesTxt;
        Image _clockRing;
        Text _clockTxt;
        GameObject _reviewToastObj;
        Text _reviewToastTxt;
        float _reviewToastTimer;

        readonly List<Text> _wallStockTexts = new List<Text>();

        RectTransform _chefRt;
        Image _chefImg;
        readonly Sprite[] _chefChopFrames = new Sprite[3];
        Sprite _chefAngrySprite;
        float _chefAnimPhase;
        float _steamSpawnTimer;
        readonly List<Image> _lanternGlows = new List<Image>();
        readonly List<RectTransform> _ambientSteams = new List<RectTransform>();

        // 桧木出餐台 3 个实体料理位（支持直点上菜 + 拖拽划给食客！彻底删掉屋顶蓝条与底部双大按钮）
        sealed class PassSlotVisual
        {
            public RectTransform Root;
            public Image ReadyGlow;
            public Image DishImg;
            public Image CookRing;
            public Text Label;
        }
        readonly PassSlotVisual[] _passSlots = new PassSlotVisual[3];
        GameObject _passEmptyHintObj;
        Image _dragGhostImg;
        RectTransform _dragGhostRt;
        int _draggingPassIdx = -1;

        // 实体山葵擦板交互台（支持按住 + 上下搓磨！）
        RectTransform _wasabiBoardRt;
        Image _wasabiFill;
        Text _wasabiWarnTxt;
        Text _wasabiLblTxt;
        float _wasabiRubAnim;

        // 顶部连击倍率徽章
        GameObject _comboBadgeObj;
        RectTransform _comboBadgeRt;
        Text _comboBadgeTxt;
        bool _signatureSliceShown;

        readonly SeatVisual[] _seatViews = new SeatVisual[SushiSim.SeatCount];
        RectTransform _serverShadowRt;
        RectTransform _serverRt;
        Image _serverImg;
        RectTransform _helperShadowRt;
        RectTransform _helperRt;
        Image _helperImg;
        readonly Sprite[] _serverRunFrames = new Sprite[3];
        float _serverAnimPhase;
        Image _carryDishImg;
        GameObject _staminaTrackObj;
        Image _staminaFillImg;

        // 首夜互动引导提示条（与热搜点评条复用安全空隙 y=0.646..0.686，互不重叠！）
        GameObject _sushiGuideObj;
        Text _sushiGuideTxt;
        GameObject _prepGuideBannerObj;

        // 吧台原地长按注茶小控件（不弹大黑罩打断节奏，紧贴该食客身旁即时升液！）
        GameObject _inlineTeaObj;
        RectTransform _inlineTeaRt;
        Image _teaFillImg;
        Text _teaHintTxt;
        float _teaPressStartTime;
        int _teaPressSeatIdx = -1;

        GameObject _prepModal;
        RectTransform _prepListWellRt;
        RectTransform _prepListRoot;
        readonly List<GameObject> _prepRows = new List<GameObject>();
        Text _prepHelperStatusTxt;

        GameObject _reportModal;
        Image _reportGradeBg;
        Text _reportGradeTxt;
        RectTransform _reportGradeRt;
        Text _reportBodyTxt;
        Button _doubleRevBtn;
        int _reportTargetGold;
        float _reportAnimTime;
        bool _reportAnimDone;
        bool _reportStampPlayed;

        float _wasabiSfxTimer;

        sealed class SeatVisual
        {
            public RectTransform Root;
            public Image HitArea;
            public Button SeatBtn;
            public GameObject StoolShadowObj;
            public Image PatronImg;
            public Image ServedDishImg;
            public GameObject DirtyPlateObj;
            public GameObject VipCrown;
            public GameObject BubbleObj;
            public Image BubbleBg;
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

            for (int i = 0; i < 3; i++)
            {
                _serverRunFrames[i] = UiKit.LoadArtSprite("Anim/diver_run_frame" + i) ?? UiKit.LoadArtSprite("Sprites/diver_serve");
                _chefChopFrames[i] = UiKit.LoadArtSprite("Anim/chef_chop_frame" + i) ?? UiKit.LoadArtSprite("Sprites/chef_master");
            }
            _chefAngrySprite = UiKit.LoadArtSprite("Anim/chef_angry_idle") ?? _chefChopFrames[0];

            // 1. 纯净手绘深夜居酒屋底图（彻底清除此前糊在海景窗上的黑框 WindowDim！）
            var bg = UiKit.CreateImage("SushiBg", root, UiKit.LoadArtSprite("Bg/bg_sushi_interior"));
            UiKit.Stretch(bg.rectTransform);
            bg.preserveAspect = false;
            bg.raycastTarget = false;

            // 2. 精准对齐原画三盏吊挂和风灯笼的柔和暖光呼吸晕（绝不遮挡月夜海窗）
            float[] lanternXs = { 0.172f, 0.478f, 0.772f };
            for (int i = 0; i < lanternXs.Length; i++)
            {
                var lg = UiKit.CreateImage("LanternGlow_" + i, root, UiKit.SoftAuraSprite, new Color(1f, 0.76f, 0.30f, 0.24f));
                lg.raycastTarget = false;
                lg.rectTransform.anchorMin = new Vector2(lanternXs[i], 0.748f);
                lg.rectTransform.anchorMax = new Vector2(lanternXs[i], 0.748f);
                lg.rectTransform.sizeDelta = new Vector2(210f, 210f);
                lg.rectTransform.anchoredPosition = Vector2.zero;
                _lanternGlows.Add(lg);
            }

            // 轻柔细微吧台热气烟缕（仅在吧台正上方升腾，零白块脏斑）
            var steamSp = UiKit.LoadArtSprite("Vfx/fx_steam") ?? UiKit.SoftAuraSprite;
            for (int i = 0; i < 3; i++)
            {
                var stFx = UiKit.CreateImage("CounterSteam_" + i, root, steamSp, new Color(1f, 0.98f, 0.92f, 0.24f));
                stFx.raycastTarget = false;
                var srt = stFx.rectTransform;
                srt.anchorMin = new Vector2(0.5f, 0.5f);
                srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.sizeDelta = new Vector2(68f, 68f);
                srt.anchoredPosition = new Vector2(-240f + i * 240f, -80f);
                _ambientSteams.Add(srt);
            }

            // 3. 右侧赤木主厨站立在厨房暖帘下，紧贴其前叠加右侧厨台木质前缘（UI/ui_counter_lip 仅覆盖右侧厨房 x=0.74..1.00！）
            _chefImg = UiKit.CreateImage("ChefMaster", root, _chefChopFrames[0]);
            _chefImg.preserveAspect = true;
            _chefRt = _chefImg.rectTransform;
            _chefRt.SetAnchors(0.790f, 0.360f, 1.020f, 0.566f);
            _chefImg.raycastTarget = false;

            var counterLip = UiKit.CreateImage("KitchenCounterLip", root, UiKit.LoadArtSprite("UI/ui_counter_lip"));
            counterLip.preserveAspect = false;
            counterLip.raycastTarget = false;
            counterLip.rectTransform.SetAnchors(0.740f, 0.340f, 1.000f, 0.455f);

            // 独立实机经营 HUD 与座位层（打开排菜单 / 打烊报表弹窗时自动隐退）
            var rushHud = UiKit.CreateRect("RushHudLayer", root);
            UiKit.Stretch(rushHud);
            _rushHudLayer = rushHud.gameObject;

            // === 4 席全身体座姿食客：精准实坐于 bg_sushi_interior.png 四张实木高脚凳上（x = 0.130 / 0.352 / 0.570 / 0.785）===
            for (int i = 0; i < SushiSim.SeatCount; i++)
            {
                int seatIdx = i;
                float cx = SushiSim.SeatNormX(i);
                float xMin = Mathf.Clamp(cx - 0.105f, 0.012f, 0.778f);
                float xMax = Mathf.Clamp(cx + 0.105f, 0.222f, 0.988f);
                var sRoot = UiKit.CreateRect("Seat_" + i, rushHud);
                sRoot.SetAnchors(xMin, 0.198f, xMax, 0.640f);

                var hitArea = sRoot.gameObject.AddComponent<Image>();
                hitArea.color = new Color(1f, 1f, 1f, 0.001f);
                hitArea.raycastTarget = true;

                // 吃完留下的真实脏碟与筷子（直接放在实木吧台桌面上 y_screen = 0.368..0.432！）
                var dirtyPlate = UiKit.CreateImage("DirtyPlate", sRoot, UiKit.LoadArtSprite("Sprites/prop_dirty_plate"));
                dirtyPlate.preserveAspect = true;
                dirtyPlate.raycastTarget = false;
                dirtyPlate.rectTransform.SetAnchors(0.16f, 0.380f, 0.84f, 0.525f);
                dirtyPlate.gameObject.SetActive(false);

                // 用餐期间放在实木吧台桌面、食客手前的真实寿司料理（置于 Patron 之前确保真实 2.5D 遮挡深度，绝不贴在食客背上！）
                var servedDish = UiKit.CreateImage("ServedDish", sRoot, UiKit.LoadArtSprite("Sprites/dish_nigiri"));
                servedDish.preserveAspect = true;
                servedDish.raycastTarget = false;
                bool facesRightDefault = (i == 0 || i == 2);
                if (facesRightDefault)
                    servedDish.rectTransform.SetAnchors(0.50f, 0.395f, 1.00f, 0.500f);
                else
                    servedDish.rectTransform.SetAnchors(-0.02f, 0.395f, 0.48f, 0.500f);
                servedDish.gameObject.SetActive(false);

                // 高脚凳坐垫柔和接触投影（让全身体食客稳稳“坐实”在木凳面上，零漂浮感！）
                var stoolShadow = UiKit.CreateImage("StoolShadow", sRoot, UiKit.SoftAuraSprite, new Color(0.08f, 0.04f, 0.02f, 0.46f));
                stoolShadow.raycastTarget = false;
                stoolShadow.rectTransform.SetAnchors(0.20f, 0.235f, 0.80f, 0.305f);

                string defaultPatron = (i % 2 == 0) ? "Sprites/patron_tourist" : "Sprites/patron_fisher";
                var pat = UiKit.CreateImage("Patron", sRoot, UiKit.LoadArtSprite(defaultPatron));
                pat.preserveAspect = true;
                pat.raycastTarget = false;
                // 脚底稳踩木凳脚踏(y≈0.21)，大腿稳坐木凳面(y≈0.32)，上半身伏于吧台前(y≈0.35..0.48)！
                pat.rectTransform.SetAnchors(-0.04f, 0.015f, 1.04f, 0.635f);
                var btn = sRoot.gameObject.AddComponent<Button>();
                btn.targetGraphic = hitArea;
                btn.onClick.AddListener(() => OnSeatClicked(seatIdx));
                var seatTr = sRoot.gameObject.AddComponent<EventTrigger>();
                AddTrigger(seatTr, EventTriggerType.PointerDown, _ => OnSeatPointerDown(seatIdx));
                AddTrigger(seatTr, EventTriggerType.PointerUp, _ => OnSeatPointerUp(seatIdx));
                AddTrigger(seatTr, EventTriggerType.PointerExit, _ => OnSeatPointerExit(seatIdx));

                var vipPill = UiKit.CreateSkinPanel("Vip", sRoot, "UI/Studio/Pills/pill_gold", Color.white, true);
                vipPill.raycastTarget = false;
                vipPill.rectTransform.SetAnchors(0.14f, 0.575f, 0.86f, 0.648f);
                UiKit.CreateText("VT", vipPill.transform, "★VIP", UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline)
                    .rectTransform.SetAnchors(0, 0, 1, 1);
                vipPill.gameObject.SetActive(false);

                // 点单云气泡稳稳悬于食客头顶、严格低于三盏纸灯笼底沿与热搜点评条（y_screen <= 0.646）
                var bub = UiKit.CreateImage("Bubble", sRoot, UiKit.LoadArtSprite("UI/ui_cloud_bubble"));
                bub.preserveAspect = true;
                bub.raycastTarget = false;
                bub.rectTransform.SetAnchors(-0.02f, 0.645f, 1.02f, 1.00f);

                var bIcon = UiKit.CreateImage("Icon", bub.transform, UiKit.LoadArtSprite("Sprites/dish_nigiri"));
                bIcon.raycastTarget = false;
                bIcon.rectTransform.SetAnchors(0.22f, 0.48f, 0.78f, 0.80f);

                var bTag = UiKit.CreateText("Tag", bub.transform, "点单", UiKit.FontMin, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
                bTag.rectTransform.SetAnchors(0.08f, 0.28f, 0.92f, 0.48f);

                var pTrack = UiKit.CreateSkinPanel("PTrack", bub.transform, "UI/ui_bar_track", Color.white, true);
                pTrack.raycastTarget = false;
                pTrack.rectTransform.SetAnchors(0.18f, 0.80f, 0.82f, 0.90f);
                var pFill = UiKit.CreateSkinPanel("PFill", pTrack.transform, "UI/ui_bar_fill_green", Color.white, true);
                pFill.raycastTarget = false;
                pFill.rectTransform.SetAnchors(0.02f, 0.12f, 0.98f, 0.88f);

                var dirty = UiKit.CreateSkinPanel("Dirty", sRoot, "UI/Studio/Pills/pill_gold", Color.white, true);
                dirty.raycastTarget = false;
                dirty.rectTransform.SetAnchors(0.10f, 0.56f, 0.90f, 0.68f);
                UiKit.CreateText("DT", dirty.transform, "擦桌", UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline)
                    .rectTransform.SetAnchors(0, 0, 1, 1);

                var eat = UiKit.CreateSkinPanel("Eat", sRoot, "UI/Studio/Pills/pill_crimson", Color.white, true);
                eat.raycastTarget = false;
                eat.rectTransform.SetAnchors(0.10f, 0.56f, 0.90f, 0.68f);
                UiKit.CreateText("ET", eat.transform, "真香!", UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline)
                    .rectTransform.SetAnchors(0, 0, 1, 1);

                _seatViews[i] = new SeatVisual
                {
                    Root = sRoot,
                    HitArea = hitArea,
                    SeatBtn = btn,
                    StoolShadowObj = stoolShadow.gameObject,
                    PatronImg = pat,
                    ServedDishImg = servedDish,
                    DirtyPlateObj = dirtyPlate.gameObject,
                    VipCrown = vipPill.gameObject,
                    BubbleObj = bub.gameObject,
                    BubbleBg = bub,
                    BubbleIcon = bIcon,
                    PatienceFill = pFill,
                    BubbleTag = bTag,
                    DirtyBadge = dirty.gameObject,
                    EatBadge = eat.gameObject,
                };
            }

            // === 顶部和风木梁 HUD 区（严格收口于三盏灯笼之上 y >= 0.800，严避右上微信胶囊 x <= 0.725）===
            _goldTxt = UiKit.CreateCurrencyPill("GoldPill", rushHud, "UI/ui_pill_nautical",
                "UI/Icons/icon_coin", "0", UiKit.InkDark, null, outline: false);
            _goldTxt.transform.parent.GetComponent<RectTransform>().SetAnchors(0.03f, 0.896f, 0.34f, 0.946f);

            _likesTxt = UiKit.CreateCurrencyPill("LikesPill", rushHud, "UI/ui_pill_nautical",
                "UI/Icons/icon_heart_star", "+0 赞 · ★1", UiKit.InkCaramel, null, outline: false);
            _likesTxt.transform.parent.GetComponent<RectTransform>().SetAnchors(0.355f, 0.896f, 0.725f, 0.946f);

            var clockPill = UiKit.CreateSkinPanel("ClockPill", rushHud, "UI/Studio/Pills/pill_gold", Color.white, true);
            clockPill.raycastTarget = false;
            clockPill.rectTransform.SetAnchors(0.03f, 0.844f, 0.285f, 0.888f);
            var clockBg = UiKit.CreateImage("ClockBg", clockPill.transform, UiKit.CircleSprite, new Color(0.10f, 0.14f, 0.24f, 1f));
            clockBg.rectTransform.SetAnchors(0.06f, 0.12f, 0.30f, 0.88f);
            _clockRing = UiKit.CreateImage("ClockRing", clockBg.transform, UiKit.RingSprite, new Color(1f, 0.82f, 0.28f, 1f));
            UiKit.Stretch(_clockRing.rectTransform, 3f, 3f, 3f, 3f);
            _clockRing.type = Image.Type.Filled;
            _clockRing.fillMethod = Image.FillMethod.Radial360;
            _clockRing.fillOrigin = (int)Image.Origin360.Top;
            _clockTxt = UiKit.CreateText("ClockTxt", clockPill.transform, "剩 60s", UiKit.FontMin, new Color(1f, 0.98f, 0.88f), TextAnchor.MiddleLeft, true, true, UiKit.WarmOutline);
            _clockTxt.rectTransform.SetAnchors(0.34f, 0.04f, 0.95f, 0.96f);

            var wall = UiKit.CreateSkinPanel("WallMenu", rushHud, "UI/ui_wood_sign", Color.white, true);
            wall.raycastTarget = false;
            wall.rectTransform.SetAnchors(0.298f, 0.842f, 0.97f, 0.890f);
            for (int i = 0; i < 4; i++)
            {
                var st = UiKit.CreateText("Stock_" + i, wall.transform, "", UiKit.FontMin, new Color(1f, 0.95f, 0.82f), TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
                st.rectTransform.SetAnchors(0.02f + i * 0.24f, 0.06f, 0.02f + (i + 1) * 0.24f, 0.94f);
                _wallStockTexts.Add(st);
            }

            // 连击倍率徽章（2 连以上在顶梁下方优雅弹出，不挡灯笼、不堆丑蓝条！）
            var comboBg = UiKit.CreateSkinPanel("ComboBadge", rushHud, "UI/Studio/Pills/pill_crimson", Color.white, true);
            comboBg.raycastTarget = false;
            _comboBadgeRt = comboBg.rectTransform;
            _comboBadgeRt.SetAnchors(0.28f, 0.790f, 0.72f, 0.834f);
            _comboBadgeTxt = UiKit.CreateText("ComboTxt", comboBg.transform, "★ 连击 ×2 · 小费加成!", 26,
                new Color(1f, 0.94f, 0.46f), TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
            UiKit.Stretch(_comboBadgeTxt.rectTransform, 8f, 2f, 8f, 2f);
            _comboBadgeObj = comboBg.gameObject;
            _comboBadgeObj.SetActive(false);

            // 食客热搜点评浮动条（严格位于纸灯笼圆底与食客气泡之间 y=0.646..0.684，彻底告别灯笼擦边！）
            var rev = UiKit.CreateSkinPanel("ReviewToast", rushHud, "UI/ui_pill_nautical", Color.white, true);
            rev.raycastTarget = false;
            rev.rectTransform.SetAnchors(0.08f, 0.646f, 0.92f, 0.684f);
            _reviewToastTxt = UiKit.CreateText("RevTxt", rev.transform, "", UiKit.FontMin,
                UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            _reviewToastTxt.rectTransform.SetAnchors(0.05f, 0.04f, 0.95f, 0.96f);
            _reviewToastObj = rev.gameObject;
            _reviewToastObj.SetActive(false);

            // 首夜动态操作指引胶囊（与 ReviewToast 互斥复用安全带，零重叠！）
            var sGuide = UiKit.CreateSkinPanel("SushiGuidePill", rushHud, "UI/Studio/Pills/pill_gold", Color.white, true);
            sGuide.raycastTarget = false;
            sGuide.rectTransform.SetAnchors(0.06f, 0.645f, 0.94f, 0.686f);
            _sushiGuideTxt = UiKit.CreateText("SGTxt", sGuide.transform, "赤木切鱼中，出锅后直接点/划左下桧木台寿司上菜！",
                UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
            _sushiGuideTxt.rectTransform.SetAnchors(0.04f, 0.04f, 0.96f, 0.96f);
            _sushiGuideObj = sGuide.gameObject;
            _sushiGuideObj.SetActive(false);

            // 热心小学徒实体可视帮手（雇佣后在吧台过道穿梭擦桌与磨芥末，略微抬高让出底部实体出餐台！）
            var hShadow = UiKit.CreateImage("HelperShadow", rushHud, UiKit.SoftAuraSprite, new Color(0.08f, 0.04f, 0.02f, 0.36f));
            hShadow.raycastTarget = false;
            _helperShadowRt = hShadow.rectTransform;
            _helperShadowRt.anchorMin = new Vector2(0f, 0.172f);
            _helperShadowRt.anchorMax = new Vector2(0f, 0.192f);
            _helperShadowRt.sizeDelta = new Vector2(132f, 0f);

            _helperImg = UiKit.CreateImage("HelperApprentice", rushHud, UiKit.LoadArtSprite("Sprites/helper_apprentice"));
            _helperImg.preserveAspect = true;
            _helperImg.raycastTarget = false;
            _helperRt = _helperImg.rectTransform;
            _helperRt.anchorMin = new Vector2(0f, 0.178f);
            _helperRt.anchorMax = new Vector2(0f, 0.320f);
            _helperRt.sizeDelta = new Vector2(240f, 0f);
            _helperShadowRt.gameObject.SetActive(false);
            _helperRt.gameObject.SetActive(false);

            // 阿海脚下独立木地板柔和接触影
            var srvShadow = UiKit.CreateImage("ServerShadow", rushHud, UiKit.SoftAuraSprite, new Color(0.08f, 0.04f, 0.02f, 0.44f));
            srvShadow.raycastTarget = false;
            _serverShadowRt = srvShadow.rectTransform;
            _serverShadowRt.anchorMin = new Vector2(0f, 0.160f);
            _serverShadowRt.anchorMax = new Vector2(0f, 0.184f);
            _serverShadowRt.sizeDelta = new Vector2(182f, 0f);

            // 地板过道前景奔跑阿海（站在木地板过道中央，彻底脱离底部出餐木台与山葵板！）
            _serverImg = UiKit.CreateImage("DiverServer", rushHud, _serverRunFrames[0]);
            _serverImg.preserveAspect = true;
            _serverRt = _serverImg.rectTransform;
            _serverRt.anchorMin = new Vector2(0f, 0.166f);
            _serverRt.anchorMax = new Vector2(0f, 0.344f);
            _serverRt.sizeDelta = new Vector2(348f, 0f);
            _serverImg.raycastTarget = false;

            _carryDishImg = UiKit.CreateImage("CarryDish", _serverRt, UiKit.LoadArtSprite("Sprites/dish_nigiri"));
            _carryDishImg.raycastTarget = false;
            _carryDishImg.rectTransform.SetAnchors(0.56f, 0.44f, 1.12f, 0.86f);
            _carryDishImg.gameObject.SetActive(false);

            var stTrack = UiKit.CreateSkinPanel("StaminaTrack", _serverRt, "UI/ui_bar_track", Color.white, true);
            stTrack.raycastTarget = false;
            stTrack.rectTransform.SetAnchors(0.24f, -0.055f, 0.76f, 0.025f);
            _staminaFillImg = UiKit.CreateSkinPanel("StaminaFill", stTrack.transform, "UI/ui_bar_fill_cyan", Color.white, true);
            _staminaFillImg.raycastTarget = false;
            _staminaFillImg.rectTransform.SetAnchors(0.02f, 0.14f, 0.98f, 0.86f);
            _staminaTrackObj = stTrack.gameObject;
            _staminaTrackObj.SetActive(false);

            // === 底部实体居酒屋交互台（彻底删掉两个通用模板矩形大按钮！）===
            // 左侧：手绘桧木出餐台（3 个可直点/可拖拽传菜的实体寿司盘位）
            var passBg = UiKit.CreateSkinPanel("SushiPassCounter", rushHud, "UI/ui_wood_sign", Color.white, true);
            passBg.raycastTarget = false;
            passBg.rectTransform.SetAnchors(0.024f, 0.018f, 0.688f, 0.156f);

            var trayDecor = UiKit.CreateImage("HinokiTray", passBg.transform, UiKit.LoadArtSprite("UI/ui_sushi_pass_tray"));
            trayDecor.preserveAspect = true;
            trayDecor.raycastTarget = false;
            trayDecor.color = new Color(1f, 0.98f, 0.94f, 0.95f);
            trayDecor.rectTransform.SetAnchors(0.04f, 0.04f, 0.96f, 0.92f);

            var emptyHint = UiKit.CreateText("PassEmptyHint", passBg.transform, "出餐桧木台 · 赤木切鱼中…", 26,
                new Color(0.32f, 0.20f, 0.09f), TextAnchor.MiddleCenter, true, false);
            emptyHint.rectTransform.SetAnchors(0.06f, 0.24f, 0.94f, 0.78f);
            _passEmptyHintObj = emptyHint.gameObject;

            for (int i = 0; i < 3; i++)
            {
                int slotIdx = i;
                float sx0 = 0.04f + i * 0.312f;
                float sx1 = sx0 + 0.296f;
                var slotRt = UiKit.CreateRect("PassSlot_" + i, passBg.transform);
                slotRt.SetAnchors(sx0, 0.08f, sx1, 0.94f);
                var slotHit = slotRt.gameObject.AddComponent<Image>();
                slotHit.color = new Color(1f, 1f, 1f, 0.001f);
                slotHit.raycastTarget = true;

                var glow = UiKit.CreateImage("ReadyGlow", slotRt, UiKit.SoftAuraSprite, new Color(1f, 0.88f, 0.34f, 0.82f));
                glow.raycastTarget = false;
                glow.rectTransform.SetAnchors(-0.06f, 0.14f, 1.06f, 1.02f);

                var dish = UiKit.CreateImage("Dish", slotRt, UiKit.LoadArtSprite("Sprites/dish_nigiri"));
                dish.preserveAspect = true;
                dish.raycastTarget = false;
                dish.rectTransform.SetAnchors(0.08f, 0.24f, 0.92f, 0.94f);

                var ring = UiKit.CreateImage("CookRing", slotRt, UiKit.RingSprite, new Color(0.32f, 0.92f, 0.44f, 0.95f));
                ring.raycastTarget = false;
                ring.rectTransform.SetAnchors(0.14f, 0.24f, 0.86f, 0.94f);
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top;

                var lbl = UiKit.CreateText("Lbl", slotRt, "点/划上菜", UiKit.FontMin, Color.white,
                    TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
                lbl.rectTransform.SetAnchors(-0.06f, 0.00f, 1.06f, 0.30f);

                var pTr = slotRt.gameObject.AddComponent<EventTrigger>();
                AddTrigger(pTr, EventTriggerType.PointerDown, d => OnPassSlotDown(slotIdx, d));
                AddTrigger(pTr, EventTriggerType.Drag, d => OnPassSlotDrag(slotIdx, d));
                AddTrigger(pTr, EventTriggerType.PointerUp, d => OnPassSlotUp(slotIdx, d));

                slotRt.gameObject.SetActive(false);
                _passSlots[i] = new PassSlotVisual
                {
                    Root = slotRt,
                    ReadyGlow = glow,
                    DishImg = dish,
                    CookRing = ring,
                    Label = lbl,
                };
            }

            // 右侧：实体鲨鱼皮山葵擦板（直接按住或上下搓磨即刻现磨，内嵌青翠山葵余量槽！）
            var wasabiStation = UiKit.CreateSkinPanel("WasabiStation", rushHud, "UI/ui_wood_sign", Color.white, true);
            wasabiStation.rectTransform.SetAnchors(0.706f, 0.018f, 0.976f, 0.162f);
            wasabiStation.gameObject.AddComponent<PressBounceFx>();

            var wBoard = UiKit.CreateImage("WasabiBoard", wasabiStation.transform, UiKit.LoadArtSprite("UI/ui_wasabi_board") ?? UiKit.LoadArtSprite("UI/Icons/icon_wasabi_grater"));
            wBoard.preserveAspect = true;
            wBoard.raycastTarget = false;
            _wasabiBoardRt = wBoard.rectTransform;
            _wasabiBoardRt.SetAnchors(0.04f, 0.18f, 0.72f, 0.96f);

            var wTrack = UiKit.CreatePanel("WTrack", wasabiStation.transform, new Color(0.08f, 0.12f, 0.06f, 0.95f), true);
            wTrack.raycastTarget = false;
            wTrack.rectTransform.SetAnchors(0.76f, 0.24f, 0.92f, 0.92f);
            _wasabiFill = UiKit.CreatePanel("WFill", wTrack.transform, new Color(0.42f, 0.88f, 0.24f, 1f), true);
            _wasabiFill.raycastTarget = false;
            _wasabiFill.rectTransform.SetAnchors(0f, 0f, 1f, 1f);

            _wasabiLblTxt = UiKit.CreateText("WLbl", wasabiStation.transform, "搓磨芥末", UiKit.FontMin,
                new Color(0.99f, 0.96f, 0.84f), TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
            _wasabiLblTxt.rectTransform.SetAnchors(0.00f, 0.02f, 1.00f, 0.28f);

            _wasabiWarnTxt = UiKit.CreateText("WWarn", rushHud, "芥末空了！搓磨右下山葵板！", 28,
                new Color(1f, 0.36f, 0.26f), TextAnchor.MiddleRight, true, true, UiKit.WarmOutline);
            _wasabiWarnTxt.rectTransform.SetAnchors(0.32f, 0.166f, 0.975f, 0.214f);
            _wasabiWarnTxt.gameObject.SetActive(false);

            var gTr = wasabiStation.gameObject.AddComponent<EventTrigger>();
            AddTrigger(gTr, EventTriggerType.PointerDown, _ =>
            {
                _sim?.SetGrindingWasabi(true);
                PlatformService.VibrateLight();
            });
            AddTrigger(gTr, EventTriggerType.Drag, d =>
            {
                if (_sim == null || !_sim.IsGrindingWasabi) return;
                var pe = (PointerEventData)d;
                float rub = Mathf.Abs(pe.delta.y) + Mathf.Abs(pe.delta.x) * 0.5f;
                if (rub > 1.5f)
                {
                    _sim.BoostWasabiRub(Mathf.Min(6.5f, rub * 0.16f));
                    _wasabiRubAnim += rub * 0.06f;
                }
            });
            AddTrigger(gTr, EventTriggerType.PointerUp, _ => _sim?.SetGrindingWasabi(false));
            AddTrigger(gTr, EventTriggerType.PointerExit, _ => _sim?.SetGrindingWasabi(false));

            // 拖拽传菜跟手幻影寿司盘
            _dragGhostImg = UiKit.CreateImage("DragDishGhost", rushHud, UiKit.LoadArtSprite("Sprites/dish_nigiri"), new Color(1f, 1f, 1f, 0.95f));
            _dragGhostImg.preserveAspect = true;
            _dragGhostImg.raycastTarget = false;
            _dragGhostRt = _dragGhostImg.rectTransform;
            _dragGhostRt.sizeDelta = new Vector2(148f, 148f);
            _dragGhostImg.gameObject.SetActive(false);

            BuildInlineTeaPourGauge(rushHud);
            BuildPrepModal(root);
            BuildReportModal(root);
        }

        void BuildInlineTeaPourGauge(Transform rushHud)
        {
            // 原地吧台注茶小控件：长按点茶食客时直接在其身旁浮出，绝不用大黑遮罩打断餐厅节奏！
            var card = UiKit.CreateSkinPanel("InlineTeaGauge", rushHud, "UI/ui_panel_izakaya", Color.white, true);
            card.raycastTarget = false;
            _inlineTeaRt = card.rectTransform;
            _inlineTeaRt.anchorMin = new Vector2(0.5f, 0.5f);
            _inlineTeaRt.anchorMax = new Vector2(0.5f, 0.5f);
            _inlineTeaRt.sizeDelta = new Vector2(246f, 290f);
            _inlineTeaObj = card.gameObject;

            var cupIcon = UiKit.CreateImage("Cup", card.transform, UiKit.LoadArtSprite("UI/ui_matcha_cup") ?? UiKit.LoadArtSprite("Sprites/item_tea"));
            cupIcon.preserveAspect = true;
            cupIcon.raycastTarget = false;
            cupIcon.rectTransform.SetAnchors(0.08f, 0.24f, 0.60f, 0.88f);

            var track = UiKit.CreateSkinPanel("TeaTrack", card.transform, "UI/ui_bar_track", Color.white, true);
            track.raycastTarget = false;
            track.rectTransform.SetAnchors(0.66f, 0.24f, 0.88f, 0.90f);
            _teaFillImg = UiKit.CreatePanel("TeaFill", track.transform, new Color(0.32f, 0.86f, 0.40f, 1f), true);
            _teaFillImg.raycastTarget = false;
            _teaFillImg.rectTransform.SetAnchors(0.10f, 0.02f, 0.90f, 0.06f);
            var perfBand = UiKit.CreatePanel("PerfZone", track.transform, new Color(1f, 0.86f, 0.22f, 0.62f), false);
            perfBand.raycastTarget = false;
            perfBand.rectTransform.SetAnchors(0.06f, 0.72f, 0.94f, 0.90f);

            _teaHintTxt = UiKit.CreateText("Hint", card.transform, "进金线立刻松手!", UiKit.FontMin, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            _teaHintTxt.rectTransform.SetAnchors(0.04f, 0.04f, 0.96f, 0.24f);

            _inlineTeaObj.SetActive(false);
        }

        void BuildPrepModal(Transform root)
        {
            var bg = UiKit.CreatePanel("PrepModal", root, new Color(0.05f, 0.03f, 0.02f, 0.76f), false);
            UiKit.Stretch(bg.rectTransform);
            _prepModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_izakaya", Color.white, true);
            card.rectTransform.SetAnchors(0.055f, 0.085f, 0.945f, 0.890f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "今 晚 海 鲜 排 菜 单", "UI/ui_banner_warm");

            var listWell = UiKit.CreateSkinPanel("ListWell", card.transform, "UI/ui_card_inset", Color.white, true);
            _prepListWellRt = listWell.rectTransform;
            _prepListWellRt.SetAnchors(0.045f, 0.275f, 0.955f, 0.905f);

            var prepGuide = UiKit.CreateSkinPanel("PrepGuideBanner", card.transform, "UI/Studio/Pills/pill_gold", Color.white, true);
            prepGuide.raycastTarget = false;
            prepGuide.rectTransform.SetAnchors(0.055f, 0.852f, 0.945f, 0.905f);
            UiKit.CreateText("PGTxt", prepGuide.transform, "刚捕的鲜鱼已排好菜单！直接点底部【开店迎客】卖寿司赚金！",
                UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline)
                .rectTransform.SetAnchors(0.04f, 0.04f, 0.96f, 0.96f);
            _prepGuideBannerObj = prepGuide.gameObject;
            _prepGuideBannerObj.SetActive(false);

            _prepListRoot = UiKit.CreateRect("List", listWell.transform);
            UiKit.Stretch(_prepListRoot, 10f, 10f, 10f, 10f);

            _prepHelperStatusTxt = UiKit.CreateText("HStat", card.transform, "今晚主题夜 · 调味料自动入菜加成", UiKit.FontMin,
                UiKit.InkCaramel, TextAnchor.MiddleCenter, true, false);
            _prepHelperStatusTxt.rectTransform.SetAnchors(0.04f, 0.218f, 0.96f, 0.270f);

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
                if (_rushHudLayer != null) _rushHudLayer.SetActive(true);
                _sim.StartNightRush();
                AudioManager.Instance?.Play("sfx_sushi_chop", 0.95f);
            }, "UI/Icons/icon_dock_sushi", true, true, UiKit.WarmOutline);
            openBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.032f, 0.94f, 0.120f);
            UiKit.AttachSheenSweep(openBtn.GetComponent<RectTransform>());

            _prepModal.SetActive(false);
        }

        void BuildReportModal(Transform root)
        {
            var bg = UiKit.CreatePanel("ReportModal", root, new Color(0.04f, 0.03f, 0.02f, 0.80f), false);
            UiKit.Stretch(bg.rectTransform);
            _reportModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_izakaya", Color.white, true);
            card.rectTransform.SetAnchors(0.055f, 0.17f, 0.945f, 0.83f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "打 烊 营 业 报 表", "UI/ui_banner_warm");

            var bodyCard = UiKit.CreateSkinPanel("BodyWell", card.transform, "UI/ui_card_cream", Color.white, true);
            bodyCard.rectTransform.SetAnchors(0.06f, 0.36f, 0.94f, 0.86f);

            // 顶部独立朱漆/金箔 S/A/B 评定盖章带（与下方报表文本严格分带零重叠）
            _reportGradeBg = UiKit.CreateSkinPanel("GradeStamp", bodyCard.transform, "UI/Studio/Pills/pill_crimson", Color.white, true);
            _reportGradeBg.raycastTarget = false;
            _reportGradeRt = _reportGradeBg.rectTransform;
            _reportGradeRt.SetAnchors(0.10f, 0.72f, 0.90f, 0.90f);
            _reportGradeTxt = UiKit.CreateText("GradeTxt", _reportGradeBg.transform, "★ S级评定 · 深蓝名店 ★", 28,
                Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
            _reportGradeTxt.rectTransform.SetAnchors(0.04f, 0.06f, 0.96f, 0.94f);

            _reportBodyTxt = UiKit.CreateText("Body", bodyCard.transform, "", 28, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            _reportBodyTxt.rectTransform.SetAnchors(0.04f, 0.08f, 0.96f, 0.70f);

            _doubleRevBtn = UiKit.CreateAdButton("DoubleAd", card.transform, "网红探店热搜 · 营业额 ×2", true, 30, () =>
            {
                if (_sim == null || _sim.DoubleRevenueClaimed) return;
                _app.RequestRewardedAd("sushi_double_revenue", $"美食热搜发酵：额外再领 +{_sim.NightGoldEarned} 金币与双倍点赞！", () =>
                {
                    int extra = _sim.ClaimDoubleRevenueViaAd();
                    AudioManager.Instance?.Play("sfx_fanfare", 0.95f);
                    VfxOverlay.Instance?.SpawnFlyingCoins(Vector2.zero, new Vector2(-280f, 840f), 8);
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
            if (_inlineTeaObj != null) _inlineTeaObj.SetActive(false);
            if (_dragGhostImg != null) _dragGhostImg.gameObject.SetActive(false);
            _draggingPassIdx = -1;
            _teaPressSeatIdx = -1;
            _signatureSliceShown = false;
            _reportModal.SetActive(false);
            _reviewToastObj.SetActive(false);
            _reviewToastTimer = 0f;

            // 前 90 秒零弹窗直插心流：第 1 天首夜自动满配开张，直接进入热闹营业，第 2 晚再解锁招牌菜与升星！
            bool fastTrackFirstNight = progress.Day == 1 && !progress.TutorialCompleted && progress.TutorialStep <= 3;
            if (fastTrackFirstNight)
            {
                _prepModal.SetActive(false);
                if (_rushHudLayer != null) _rushHudLayer.SetActive(true);
                _sim.StartNightRush();
                AudioManager.Instance?.Play("sfx_sushi_chop", 0.95f);
                UiKit.SpawnFloatingToast("首夜开张！赤木切好寿司后，直接点或划出餐木台传给食客！", new Vector2(0f, 180f), new Color(1f, 0.92f, 0.44f), 30);
            }
            else
            {
                if (_rushHudLayer != null) _rushHudLayer.SetActive(false);
                RefreshPrepModal();
                _prepModal.SetActive(true);
            }
            SyncVisuals();
        }

        public void ForceStartRushForQa()
        {
            if (_prepModal != null) _prepModal.SetActive(false);
            if (_reportModal != null) _reportModal.SetActive(false);
            if (_rushHudLayer != null) _rushHudLayer.SetActive(true);
            VfxOverlay.Instance?.ClearAll();
            if (PortraitViewport.FloatLayer != null)
            {
                for (int i = PortraitViewport.FloatLayer.childCount - 1; i >= 0; i--)
                    Destroy(PortraitViewport.FloatLayer.GetChild(i).gameObject);
            }
            // 使用确定性种子复现经典端盘奔跑+主厨切鱼双活体高光帧（确保双分辨率零随机漂移）
            _sim = new SushiSim(_app.Progress, seed: 20261210);
            _sim.StartNightRush();
            bool dispatched = false;
            for (int i = 0; i < 120; i++)
            {
                _sim.Step(0.05f);
                if (i >= 50 && !dispatched && _sim.TapKitchenPickupReady())
                {
                    dispatched = true;
                    break;
                }
            }
            SyncVisuals();
        }

        public void ForceFinishReportForQa()
        {
            if (_prepModal != null) _prepModal.SetActive(false);
            if (_rushHudLayer != null) _rushHudLayer.SetActive(false);
            VfxOverlay.Instance?.ClearAll();
            if (PortraitViewport.FloatLayer != null)
            {
                for (int i = PortraitViewport.FloatLayer.childCount - 1; i >= 0; i--)
                    Destroy(PortraitViewport.FloatLayer.GetChild(i).gameObject);
            }
            _sim = new SushiSim(_app.Progress, seed: 20261210);
            _sim.StartNightRush();
            for (int i = 0; i < 360 && !_sim.RushFinished; i++)
            {
                _sim.Step(0.05f);
                if (_sim.Wasabi < 30f) _sim.SetGrindingWasabi(true);
                else if (_sim.Wasabi > 80f) _sim.SetGrindingWasabi(false);
                if (_sim.CurrentTask == ServerTaskKind.Idle && !_sim.TapKitchenPickupReady())
                {
                    for (int s = 0; s < SushiSim.SeatCount; s++)
                    {
                        if (_sim.Seats[s].State == SeatState.WaitingTea && !_sim.TeaPouring) { _sim.BeginTeaPour(s); break; }
                        if (_sim.Seats[s].State == SeatState.DirtyPlate) { _sim.InteractSeat(s); break; }
                    }
                }
                if (_sim.TeaPouring && _sim.TeaFill >= 0.80f) _sim.ReleaseTeaPour();
            }
            VfxOverlay.Instance?.ClearAll();
            if (PortraitViewport.FloatLayer != null)
            {
                for (int i = PortraitViewport.FloatLayer.childCount - 1; i >= 0; i--)
                    Destroy(PortraitViewport.FloatLayer.GetChild(i).gameObject);
            }
            RefreshReportModal(snapImmediately: true);
            _reportModal.SetActive(true);
        }

        void RefreshPrepModal()
        {
            for (int i = 0; i < _prepRows.Count; i++) Destroy(_prepRows[i]);
            _prepRows.Clear();

            var p = _app.Progress;
            bool showPrepGuide = !p.TutorialCompleted && p.TutorialStep <= 3;
            if (_prepGuideBannerObj != null) _prepGuideBannerObj.SetActive(showPrepGuide);
            if (_prepListWellRt != null) _prepListWellRt.SetAnchors(0.045f, 0.275f, 0.955f, showPrepGuide ? 0.845f : 0.905f);
            var vipDef = !string.IsNullOrEmpty(_sim.VipWantedFishId) ? GameDefs.FindFish(_sim.VipWantedFishId) : null;
            string vipHint = vipDef != null ? $"VIP要【{vipDef.Name}】+{GameDefs.VipWantedBonusGold}金" : GameDefs.GetPartyName(p.Day);
            string spiceTag = p.SeasoningStock > 0 ? $" · 调味+{Math.Min(3, p.SeasoningStock) * 12}%" : "";
            _prepHelperStatusTxt.text = $"{vipHint}{spiceTag} · 金币 {p.Gold:N0}";

            int n = Math.Min(5, _sim.Menu.Count);
            for (int i = 0; i < n; i++)
            {
                var slot = _sim.Menu[i];
                var def = GameDefs.FindFish(slot.FishId);
                float top = 1f - i * 0.198f;
                float bot = top - 0.180f;

                int upCost = GameDefs.GetDishUpgradeCost(def, slot.DishLevel);
                bool canUp = upCost > 0 && p.Gold >= upCost;
                bool isParty = !string.IsNullOrEmpty(_sim.PartyFishId) && slot.FishId == _sim.PartyFishId;
                bool isSig = slot.FishId == _sim.SignatureFishId;
                var row = UiKit.CreateSkinPanel("MRow_" + i, _prepListRoot, (isSig || isParty || canUp) ? "UI/ui_card_gold" : "UI/ui_card_cream", Color.white, true);
                row.rectTransform.SetAnchors(0f, bot, 1f, top);
                _prepRows.Add(row.gameObject);

                var ic = UiKit.CreateImage("Ic", row.transform, UiKit.LoadArtSprite("Sprites/" + def.DishSprite));
                ic.rectTransform.SetAnchors(0.02f, 0.10f, 0.17f, 0.90f);

                string bonusSub = isSig ? " · 招牌+20%" : (isParty ? " · 祭+25%" : "");
                UiKit.CreateText("Nm", row.transform, $"{def.DishName} Lv.{slot.DishLevel}", 26, UiKit.InkDark, TextAnchor.MiddleLeft, true, false)
                    .rectTransform.SetAnchors(0.185f, 0.52f, 0.55f, 0.92f);
                UiKit.CreateText("St", row.transform, $"{slot.UnitPrice}金{bonusSub} · 存{slot.Stock}", UiKit.FontMin, UiKit.InkCaramel, TextAnchor.MiddleLeft, false, false)
                    .rectTransform.SetAnchors(0.185f, 0.08f, 0.55f, 0.50f);

                // 砍掉伪策略的 -/+ 份数按钮，升级为真正的【招牌力推 +25%】一键决策钮！
                string fid = slot.FishId;
                var sigBtn = UiKit.CreateSkinButton("SigBtn", row.transform,
                    isSig ? "UI/ui_btn_jade" : "UI/Studio/Ad/ui_btn_soft_cream",
                    isSig ? "★招牌" : "推招牌",
                    isSig ? Color.white : UiKit.InkDark, 26, () =>
                    {
                        if (_sim.SetSignatureDish(fid))
                        {
                            AudioManager.Instance?.PlayClick();
                            RefreshPrepModal();
                            UiKit.SpawnFloatingToast($"今晚力推招牌【{def.DishName}】售价 +20%！", new Vector2(0f, 140f), new Color(1f, 0.92f, 0.44f), 30);
                        }
                    }, null, true, isSig);
                sigBtn.GetComponent<RectTransform>().SetAnchors(0.56f, 0.16f, 0.725f, 0.84f);

                var upBtn = UiKit.CreatePriceButton("UpDish", row.transform, "升星", upCost, canUp, () =>
                {
                    if (_sim.UpgradeMenuDish(fid))
                    {
                        AudioManager.Instance?.Play("sfx_upgrade_levelup", 0.92f);
                        VfxOverlay.Instance?.SpawnUpgradeCelebration(Vector2.zero);
                        _app.Save();
                        RefreshPrepModal();
                    }
                    else UiKit.SpawnFloatingToast($"还差 {Math.Max(0, upCost - p.Gold)} 金币，开店大卖即可升星！", Vector2.zero, new Color(1f, 0.82f, 0.42f), 28);
                }, "UI/ui_btn_amber", "满星");
                upBtn.GetComponent<RectTransform>().SetAnchors(0.735f, 0.12f, 0.975f, 0.88f);
            }
        }

        void OnPassSlotDown(int slotIdx, BaseEventData data)
        {
            if (_sim == null || !_sim.RushStarted || _sim.RushFinished) return;
            if (slotIdx < 0 || slotIdx >= _sim.KitchenQueue.Count) return;
            var ord = _sim.KitchenQueue[slotIdx];
            if (!ord.Ready)
            {
                if (_sim.ChefHaltedNoWasabi)
                    UiKit.SpawnFloatingToast("芥末空了！搓磨右下山葵板让赤木复工！", new Vector2(0f, 180f), new Color(1f, 0.56f, 0.34f), 28);
                else
                    UiKit.SpawnFloatingToast($"赤木现切中 {(int)(ord.Progress * 100)}%，马上出锅！", new Vector2(0f, 180f), new Color(1f, 0.94f, 0.58f), 28);
                return;
            }
            _draggingPassIdx = slotIdx;
            var def = GameDefs.FindFish(ord.FishId);
            if (_dragGhostImg != null && def != null)
            {
                _dragGhostImg.sprite = UiKit.LoadArtSprite("Sprites/" + def.DishSprite);
                UpdateDragGhostPos((PointerEventData)data);
                _dragGhostImg.gameObject.SetActive(true);
            }
            PlatformService.VibrateLight();
        }

        void OnPassSlotDrag(int slotIdx, BaseEventData data)
        {
            if (_draggingPassIdx != slotIdx) return;
            UpdateDragGhostPos((PointerEventData)data);
        }

        void OnPassSlotUp(int slotIdx, BaseEventData data)
        {
            if (_draggingPassIdx != slotIdx) return;
            _draggingPassIdx = -1;
            if (_dragGhostImg != null) _dragGhostImg.gameObject.SetActive(false);
            if (_sim == null || !_sim.RushStarted || _sim.RushFinished) return;

            // 判断是否拖到了某位食客头顶附近（匹配则直奔该席，轻点则自动送给最急需该菜的食客！）
            int dropSeat = -1;
            var pe = (PointerEventData)data;
            var rootRt = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRt, pe.position, null, out var lp))
            {
                float normX = (lp.x / Mathf.Max(1f, rootRt.rect.width)) + 0.5f;
                float normY = (lp.y / Mathf.Max(1f, rootRt.rect.height)) + 0.5f;
                if (normY >= 0.22f && normY <= 0.72f)
                {
                    float bestD = 0.16f;
                    for (int s = 0; s < SushiSim.SeatCount; s++)
                    {
                        float d = Mathf.Abs(normX - SushiSim.SeatNormX(s));
                        if (d < bestD) { bestD = d; dropSeat = s; }
                    }
                }
            }

            if (_sim.TapPassOrder(slotIdx, dropSeat))
            {
                AudioManager.Instance?.PlayClick();
                PlatformService.VibrateLight();
            }
        }

        void UpdateDragGhostPos(PointerEventData pe)
        {
            if (_dragGhostRt == null) return;
            var rootRt = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRt, pe.position, null, out var lp))
                _dragGhostRt.anchoredPosition = lp + new Vector2(0f, 36f);
        }

        void OnSeatPointerDown(int seatIndex)
        {
            if (_sim == null || !_sim.RushStarted || _sim.RushFinished) return;
            var st = _sim.Seats[seatIndex];
            if (st.State == SeatState.WaitingTea)
            {
                // 桌前原地长按注茶：按住食客气泡立即开始注绿茶，不弹大黑窗打断节奏！
                if (_sim.BeginTeaPour(seatIndex, waitForHold: false))
                {
                    _teaPressSeatIdx = seatIndex;
                    _teaPressStartTime = Time.unscaledTime;
                    PlatformService.VibrateLight();
                }
            }
        }

        void OnSeatPointerUp(int seatIndex)
        {
            if (_sim == null || _teaPressSeatIdx != seatIndex) return;
            float held = Time.unscaledTime - _teaPressStartTime;
            _teaPressSeatIdx = -1;
            if (_sim.TeaPouring && _sim.TeaSeatIndex == seatIndex)
            {
                if (held < 0.18f && _sim.TeaFill < 0.14f)
                {
                    // 误短点时友好提示“长按住不松手”，不白白按溢浪费小费！
                    _sim.SetTeaHolding(false);
                    _sim.ReleaseTeaPour();
                    UiKit.SpawnFloatingToast("长按【按住倒茶】不松手，进金线再松拿 1.5× 小费！", new Vector2(0f, 180f), new Color(1f, 0.92f, 0.44f), 28);
                }
                else
                {
                    _sim.ReleaseTeaPour();
                }
            }
        }

        void OnSeatPointerExit(int seatIndex)
        {
            if (_sim != null && _teaPressSeatIdx == seatIndex && _sim.TeaPouring && _sim.TeaSeatIndex == seatIndex)
            {
                _teaPressSeatIdx = -1;
                _sim.ReleaseTeaPour();
            }
        }

        void OnSeatClicked(int seatIndex)
        {
            if (_sim == null || !_sim.RushStarted || _sim.RushFinished) return;
            var st = _sim.Seats[seatIndex];
            if (st.State == SeatState.WaitingTea) return; // 由长按 PointerDown/Up 原地倒茶处理

            if (_sim.InteractSeat(seatIndex))
            {
                PlatformService.VibrateLight();
            }
            else if (st.State == SeatState.WaitingDish)
            {
                if (_sim.ChefHaltedNoWasabi)
                {
                    UiKit.SpawnFloatingToast("芥末用完了！搓磨右下山葵板让赤木复工！", new Vector2(0f, 180f), new Color(1f, 0.56f, 0.34f), 28);
                }
                else
                {
                    float prog = _sim.GetSeatCookingProgress(seatIndex);
                    string msg = prog >= 0f
                        ? $"赤木现切中 {(int)(prog * 100)}%，出锅后点/划左下桧木台寿司！"
                        : "赤木正在备菜中，出锅后直接点/划寿司上菜！";
                    UiKit.SpawnFloatingToast(msg, new Vector2(0f, 180f), new Color(1f, 0.94f, 0.58f), 28);
                }
            }
        }

        void Update()
        {
            if (_sim == null || !_sim.RushStarted) return;
            if (_reportModal != null && _reportModal.activeSelf)
            {
                TickReportCeremony(Time.unscaledDeltaTime);
                return;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (!_sim.RushFinished)
            {
                float kx = Input.GetAxisRaw("Horizontal");
                bool kSprint = Input.GetKey(KeyCode.LeftShift);
                if (Mathf.Abs(kx) > 0.05f) _sim.SetManualMove(kx, kSprint);
                else _sim.SetManualMove(0f, false);

                if (_sim.IsGrindingWasabi)
                {
                    _wasabiSfxTimer -= dt;
                    if (_wasabiSfxTimer <= 0f)
                    {
                        _wasabiSfxTimer = 0.28f;
                        AudioManager.Instance?.Play("sfx_wasabi_grind", 0.78f, UnityEngine.Random.Range(0.95f, 1.08f));
                        VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(390f, -440f), 84f,
                            new Color(0.55f, 0.96f, 0.36f, 0.92f), 0.26f, 0.35f, 1.0f);
                    }
                }

                _sim.Step(dt);
                HandleSushiEvents();

                if (_sim.RushFinished)
                {
                    if (_inlineTeaObj != null) _inlineTeaObj.SetActive(false);
                    if (_dragGhostImg != null) _dragGhostImg.gameObject.SetActive(false);
                    _draggingPassIdx = -1;
                    _teaPressSeatIdx = -1;
                    if (_rushHudLayer != null) _rushHudLayer.SetActive(false);
                    VfxOverlay.Instance?.ClearAll();
                    if (PortraitViewport.FloatLayer != null)
                    {
                        for (int i = PortraitViewport.FloatLayer.childCount - 1; i >= 0; i--)
                            Destroy(PortraitViewport.FloatLayer.GetChild(i).gameObject);
                    }
                    AudioManager.Instance?.UpdateTeaPourLoop(false, 0f);
                    AudioManager.Instance?.SetBgmTempoPitch(1.0f);
                    AudioManager.Instance?.Play("sfx_fanfare", 0.95f);
                    AudioManager.Instance?.DuckBgm(2.0f);
                    _app.Save();
                    RefreshReportModal(snapImmediately: false);
                    _reportModal.SetActive(true);
                }
            }

            if (_reviewToastTimer > 0f)
            {
                _reviewToastTimer -= dt;
                if (_reviewToastTimer <= 0f && _reviewToastObj != null) _reviewToastObj.SetActive(false);
            }
            SyncVisuals(dt);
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
                        AudioManager.Instance?.Play("sfx_sushi_chop", 0.86f);
                        VfxOverlay.Instance?.SpawnSteamPuff(new Vector2(445f, -45f));
                        if (!_signatureSliceShown && ev.Label != null && (ev.Label.Contains("金枪") || ev.Label.Contains("白鲨") || ev.Label.Contains("电鳗") || ev.Label.Contains("狮鱼")))
                        {
                            _signatureSliceShown = true;
                            AudioManager.Instance?.Play("sfx_crit_burst", 0.78f, 1.16f);
                            VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(420f, -20f), 190f,
                                new Color(1f, 0.92f, 0.44f, 0.95f), 0.40f, 0.35f, 1.25f, 0f, 100f);
                            UiKit.SpawnFloatingToast("赤木特上现切 · " + ev.Label, new Vector2(0f, 220f), new Color(1f, 0.94f, 0.44f), 32);
                        }
                        break;
                    case "pickup_dish":
                        AudioManager.Instance?.PlayClick();
                        break;
                    case "serve_dish":
                        if (_sim.ServeCombo >= 3) AudioManager.Instance?.Play("sfx_crit_burst", 0.88f, 1.05f);
                        else AudioManager.Instance?.PlayCoinCombo();
                        PlatformService.VibrateLight();
                        VfxOverlay.Instance?.SpawnFlyingCoins(new Vector2(seatX, -235f), new Vector2(-340f, 820f), Math.Min(6, 3 + _sim.ServeCombo));
                        VfxOverlay.Instance?.SpawnHeartFountain(new Vector2(seatX, 185f), _sim.ServeCombo >= 3 ? 4 : 2);
                        VfxOverlay.Instance?.SpawnSteamPuff(new Vector2(seatX, -210f));
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(seatX, 175f), new Color(1f, 0.90f, 0.36f), 34);
                        break;
                    case "tea_perfect":
                        AudioManager.Instance?.Play("sfx_crit_burst", 0.92f, 1.12f);
                        PlatformService.VibrateMedium();
                        VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(seatX, 185f), 190f, new Color(1f, 0.92f, 0.44f, 0.95f), 0.42f, 0.35f, 1.3f, 0f, 95f);
                        VfxOverlay.Instance?.SpawnFlyingCoins(new Vector2(seatX, -235f), new Vector2(-340f, 820f), 4);
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(seatX, 185f), new Color(0.56f, 1f, 0.68f), 34);
                        break;
                    case "tea_good":
                    case "clean":
                        AudioManager.Instance?.PlayCoinCombo();
                        VfxOverlay.Instance?.SpawnFlyingCoins(new Vector2(seatX, -235f), new Vector2(-340f, 820f), 2);
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(seatX, 175f), new Color(0.82f, 0.96f, 1f), 30);
                        break;
                    case "angry_leave":
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(seatX, 140f), new Color(1f, 0.40f, 0.34f), 30);
                        break;
                    case "wasabi_low":
                        AudioManager.Instance?.Play("sfx_shark_roar", 0.72f, 1.25f);
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(0, 220f), new Color(1f, 0.44f, 0.32f), 32);
                        break;
                    case "stamina_tired":
                        UiKit.SpawnFloatingToast("阿海喘口气！", new Vector2((_sim.ServerX - 0.5f) * 940f, -240f), new Color(0.90f, 0.95f, 1f), 26);
                        break;
                    case "review":
                        _reviewToastTxt.text = ev.Label;
                        _reviewToastObj.SetActive(true);
                        _reviewToastTimer = 3.5f;
                        break;
                    case "fever_start":
                        AudioManager.Instance?.Play("sfx_fanfare", 0.96f, 1.08f);
                        PlatformService.VibrateMedium();
                        VfxOverlay.Instance?.SpawnUpgradeCelebration(new Vector2(0f, 180f));
                        _reviewToastTxt.text = "★ 深夜爆单狂热！最后 15 秒全场收益 +35%！";
                        _reviewToastObj.SetActive(true);
                        _reviewToastTimer = 4.0f;
                        break;
                    case "vip_bounty":
                        AudioManager.Instance?.Play("sfx_fanfare", 0.98f);
                        PlatformService.VibrateMedium();
                        VfxOverlay.Instance?.SpawnUpgradeCelebration(new Vector2(seatX, 180f));
                        VfxOverlay.Instance?.SpawnFlyingCoins(new Vector2(seatX, -235f), new Vector2(-340f, 820f), 8);
                        UiKit.SpawnFloatingToast(ev.Label, new Vector2(seatX, 185f), new Color(1f, 0.94f, 0.36f), 36);
                        break;
                    case "helper_act":
                        VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(seatX, -180f), 96f,
                            new Color(0.70f, 1f, 0.88f, 0.92f), 0.32f, 0.4f, 1.15f, 0f, 90f);
                        break;
                }
            }
        }

        void RefreshReportModal(bool snapImmediately = false)
        {
            _reportTargetGold = _sim.DoubleRevenueClaimed ? _sim.NightGoldEarned * 2 : _sim.NightGoldEarned;

            // S / A / B 营业评定朱漆盖章
            bool gradeS = _reportTargetGold >= 550 || _sim.DishesServed >= 6;
            bool gradeA = !gradeS && (_reportTargetGold >= 260 || _sim.DishesServed >= 3);
            if (_reportGradeBg != null)
            {
                _reportGradeBg.sprite = UiKit.LoadArtSprite(gradeS ? "UI/Studio/Pills/pill_crimson"
                    : (gradeA ? "UI/Studio/Pills/pill_gold" : "UI/Studio/Pills/pill_jade"));
            }
            if (_reportGradeTxt != null)
            {
                _reportGradeTxt.text = gradeS ? "★ S级评定 · 深蓝传奇 ★"
                    : (gradeA ? "★ A级评定 · 口碑爆棚 ★" : "★ B级评定 · 稳步开张 ★");
            }

            if (snapImmediately)
            {
                _reportAnimTime = 1f;
                _reportAnimDone = true;
                _reportStampPlayed = true;
                if (_reportGradeRt != null) _reportGradeRt.localScale = Vector3.one;
                WriteReportBodyText(_reportTargetGold);
            }
            else
            {
                _reportAnimTime = 0f;
                _reportAnimDone = false;
                _reportStampPlayed = false;
                if (_reportGradeRt != null) _reportGradeRt.localScale = new Vector3(1.8f, 1.8f, 1f);
                WriteReportBodyText(0);
            }

            _doubleRevBtn.interactable = !_sim.DoubleRevenueClaimed;
            var lbl = _doubleRevBtn.GetComponentInChildren<Text>();
            if (lbl != null)
                lbl.text = _sim.DoubleRevenueClaimed ? "已领取热搜双倍结算！" : "网红探店热搜 · 营业额 ×2";
        }

        void TickReportCeremony(float dt)
        {
            if (_reportAnimDone || _sim == null) return;
            _reportAnimTime += Mathf.Min(dt, 0.05f);

            // 金币数字在 0.56s 内平滑滚数上涨
            float p = Mathf.Clamp01(_reportAnimTime / 0.56f);
            float ease = 1f - (1f - p) * (1f - p);
            int displayGold = Mathf.RoundToInt(_reportTargetGold * ease);
            WriteReportBodyText(displayGold);

            // S/A/B 评定章在 0.14s~0.38s 弹性砸章落位
            if (_reportGradeRt != null)
            {
                float sp = Mathf.Clamp01((_reportAnimTime - 0.14f) / 0.24f);
                float stampScale = sp <= 0f ? 1.8f : Mathf.LerpUnclamped(1.8f, 1f, 1f - Mathf.Pow(1f - sp, 3f));
                _reportGradeRt.localScale = new Vector3(stampScale, stampScale, 1f);
                if (sp >= 0.85f && !_reportStampPlayed)
                {
                    _reportStampPlayed = true;
                    AudioManager.Instance?.Play("sfx_upgrade_levelup", 0.78f, 1.06f);
                }
            }

            if (p >= 1f && _reportAnimTime >= 0.42f)
            {
                _reportAnimDone = true;
                if (_reportGradeRt != null) _reportGradeRt.localScale = Vector3.one;
                WriteReportBodyText(_reportTargetGold);
            }
        }

        void WriteReportBodyText(int shownGold)
        {
            var p = _app.Progress;
            string spiceLine = _sim.SeasoningsUsedTonight > 0 ? $"  ·  调味+{_sim.SeasoningsUsedTonight * 12}%" : "";
            string nextTip;
            if (p.GetNextUpgradeHook(out string upLbl, out int missGold, out bool canAfford))
            {
                nextTip = canAfford
                    ? $"\n<color=#1D7A4E>★ 金币已足！回船即可升级【{upLbl}】！</color>"
                    : $"\n还差 {missGold} 金即可解锁【{upLbl}】，明天再潜一趟！";
            }
            else
            {
                nextTip = "\n全套潜水装备已顶配，直冲百米深海狩猎巨齿白鲨！";
            }
            _reportBodyTxt.text =
                $"售出寿司：{_sim.DishesServed} 盘  ·  完美绿茶：{_sim.PerfectTeas} 杯\n" +
                $"折服评委：{_sim.VipDelighted} 位  ·  点赞：+{(_sim.DoubleRevenueClaimed ? _sim.NightLikesEarned * 2 : _sim.NightLikesEarned)}{spiceLine}\n" +
                $"<color=#C96A08>今晚进账：{shownGold:N0} 金币（{p.CookstaRankName()}）</color>{nextTip}";
        }

        void SyncVisuals(float dt = 0.016f)
        {
            if (_sim == null) return;
            _goldTxt.text = $"{_app.Progress.Gold + (_sim.RushFinished ? 0 : _sim.NightGoldEarned):N0}";
            _likesTxt.text = $"+{_sim.NightLikesEarned} 赞 · ★{_app.Progress.CookstaRankStars()}";
            float tRatio = Mathf.Clamp01(_sim.TimeRemaining / SushiSim.RushDuration);
            _clockRing.fillAmount = tRatio;
            _clockTxt.text = !_sim.RushStarted ? "准备开张"
                : (_sim.IsFeverRush ? $"狂热 {Mathf.CeilToInt(_sim.TimeRemaining)}s" : $"剩 {Mathf.CeilToInt(_sim.TimeRemaining)}s");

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

            // 三盏真实纸灯笼柔和呼吸（最后 15 秒狂热爆单时刻暖光增幅跃动！）
            float feverBoost = _sim.IsFeverRush ? 0.22f : 0f;
            float lampFreq = _sim.IsFeverRush ? 9.0f : 3.6f;
            for (int i = 0; i < _lanternGlows.Count; i++)
            {
                float pulse = 0.18f + feverBoost + 0.12f * Mathf.Sin(Time.time * lampFreq + i * 1.2f);
                _lanternGlows[i].color = _sim.IsFeverRush
                    ? new Color(1f, 0.86f, 0.28f, pulse)
                    : new Color(1f, 0.76f, 0.30f, pulse);
            }
            for (int i = 0; i < _ambientSteams.Count; i++)
            {
                float phase = ((Time.time * 0.65f + i * 0.31f) % 1f);
                float baseX = -240f + i * 240f;
                _ambientSteams[i].anchoredPosition = new Vector2(baseX + Mathf.Sin(Time.time * 2.8f + i) * 18f, -155f + phase * 125f);
                float sc = 0.55f + phase * 0.55f;
                _ambientSteams[i].localScale = new Vector3(sc, sc, 1f);
            }

            // 赤木主厨三帧切鱼 / 缺芥末停工发飙
            bool cooking = _sim.KitchenQueue.Count > 0 && !_sim.ChefHaltedNoWasabi;
            if (_sim.ChefHaltedNoWasabi)
            {
                _chefImg.sprite = _chefAngrySprite;
                float angryShake = Mathf.Sin(Time.time * 28f) * 0.03f;
                _chefRt.localScale = new Vector3(1f + angryShake, 1f - angryShake, 1f);
            }
            else if (cooking)
            {
                _chefAnimPhase += dt * 7.5f;
                _chefImg.sprite = _chefChopFrames[((int)_chefAnimPhase) % 3];
                float chopOsc = Mathf.Sin(Time.time * 16f) * 0.035f;
                _chefRt.localScale = new Vector3(1f + chopOsc, 1f - chopOsc, 1f);
                _steamSpawnTimer -= dt;
                if (_steamSpawnTimer <= 0f)
                {
                    _steamSpawnTimer = 1.05f;
                    VfxOverlay.Instance?.SpawnSteamPuff(new Vector2(445f, -45f));
                }
            }
            else
            {
                _chefImg.sprite = _chefChopFrames[0];
                float idleOsc = Mathf.Sin(Time.time * 2.5f) * 0.012f;
                _chefRt.localScale = new Vector3(1f + idleOsc, 1f - idleOsc, 1f);
            }

            // 1. 底部桧木出餐台 3 个实体料理盘同步（切鱼环 + 出锅金晕弹跳，支持直点与拖拽传菜！）
            int qCount = _sim.KitchenQueue.Count;
            if (_passEmptyHintObj != null) _passEmptyHintObj.SetActive(qCount == 0);
            for (int i = 0; i < 3; i++)
            {
                var ps = _passSlots[i];
                if (ps == null) continue;
                if (i < qCount)
                {
                    var ord = _sim.KitchenQueue[i];
                    var f = GameDefs.FindFish(ord.FishId);
                    string sn = ShortFishMenuName(f.Id, f.Name);
                    ps.Root.gameObject.SetActive(true);
                    ps.DishImg.sprite = UiKit.LoadArtSprite("Sprites/" + f.DishSprite);
                    ps.DishImg.color = ord.Ready ? Color.white : new Color(0.62f, 0.62f, 0.62f, 0.85f);
                    ps.ReadyGlow.gameObject.SetActive(ord.Ready);
                    ps.CookRing.gameObject.SetActive(!ord.Ready);
                    if (!ord.Ready)
                    {
                        ps.CookRing.fillAmount = Mathf.Clamp01(ord.Progress);
                        ps.CookRing.color = _sim.ChefHaltedNoWasabi ? new Color(1f, 0.34f, 0.24f, 0.92f) : new Color(0.36f, 0.94f, 0.48f, 0.95f);
                        ps.Label.text = _sim.ChefHaltedNoWasabi ? "缺芥末" : $"{sn} {(int)(ord.Progress * 100)}%";
                        ps.Label.color = _sim.ChefHaltedNoWasabi ? new Color(1f, 0.56f, 0.42f) : new Color(0.95f, 0.96f, 0.88f);
                        ps.DishImg.rectTransform.localScale = Vector3.one * 0.90f;
                    }
                    else
                    {
                        float pop = 1.02f + Mathf.Sin(Time.time * 7.5f + i) * 0.06f;
                        ps.DishImg.rectTransform.localScale = new Vector3(pop, pop, 1f);
                        ps.ReadyGlow.color = new Color(1f, 0.88f, 0.34f, 0.55f + 0.30f * Mathf.Abs(Mathf.Sin(Time.time * 6f + i)));
                        ps.Label.text = $"{sn} 点/划";
                        ps.Label.color = new Color(1f, 0.96f, 0.54f);
                    }
                }
                else
                {
                    ps.Root.gameObject.SetActive(false);
                }
            }

            // 2. 连击徽章（2 连以上动态跳动）
            if (_comboBadgeObj != null)
            {
                bool showCombo = _sim.RushStarted && !_sim.RushFinished && _sim.ServeCombo >= 2;
                _comboBadgeObj.SetActive(showCombo);
                if (showCombo)
                {
                    int pct = Math.Min(4, _sim.ServeCombo - 1) * 3;
                    _comboBadgeTxt.text = $"★ 连击 ×{_sim.ServeCombo} · 小费+{pct}%";
                    float cSc = 1f + Mathf.Sin(Time.time * 9f) * 0.04f;
                    _comboBadgeRt.localScale = new Vector3(cSc, cSc, 1f);
                }
            }

            // 3. 实体山葵擦板（搓磨时晃动生屑 + 余量槽实时变色）
            float wRatio = Mathf.Clamp01(_sim.Wasabi / 100f);
            _wasabiFill.rectTransform.anchorMax = new Vector2(1f, wRatio);
            _wasabiFill.color = wRatio < 0.25f ? new Color(1f, 0.34f, 0.24f) : new Color(0.44f, 0.88f, 0.24f);
            _wasabiWarnTxt.gameObject.SetActive(_sim.RushStarted && wRatio < 0.22f);
            if (_wasabiBoardRt != null)
            {
                if (_sim.IsGrindingWasabi)
                {
                    _wasabiRubAnim += dt * 28f;
                    float jiggle = Mathf.Sin(_wasabiRubAnim) * 7f;
                    _wasabiBoardRt.localRotation = Quaternion.Euler(0f, 0f, jiggle);
                    _wasabiBoardRt.localScale = new Vector3(1.06f, 1.06f, 1f);
                }
                else if (wRatio < 0.25f)
                {
                    float warnSc = 1f + Mathf.Abs(Mathf.Sin(Time.time * 8f)) * 0.07f;
                    _wasabiBoardRt.localRotation = Quaternion.identity;
                    _wasabiBoardRt.localScale = new Vector3(warnSc, warnSc, 1f);
                }
                else
                {
                    _wasabiBoardRt.localRotation = Quaternion.identity;
                    _wasabiBoardRt.localScale = Vector3.one;
                }
            }
            if (_wasabiLblTxt != null)
                _wasabiLblTxt.text = _sim.IsGrindingWasabi ? $"现磨 {Mathf.CeilToInt(_sim.Wasabi)}%" : (wRatio < 0.25f ? "快搓磨!" : "搓磨芥末");

            // 深夜狂热最后 15 秒同步提升 BGM 节奏感
            AudioManager.Instance?.SetBgmTempoPitch(_sim.RushStarted && !_sim.RushFinished && _sim.IsFeverRush ? 1.08f : 1.0f);
            AudioManager.Instance?.UpdateTeaPourLoop(_sim.RushStarted && !_sim.RushFinished && _sim.TeaPouring && _sim.TeaHolding, _sim.TeaFill);

            // 4 个实木高脚凳食客同步
            for (int i = 0; i < SushiSim.SeatCount; i++)
            {
                var st = _sim.Seats[i];
                var sv = _seatViews[i];
                bool occupied = st.State != SeatState.Empty;
                bool showPatron = occupied && st.State != SeatState.DirtyPlate;
                sv.PatronImg.gameObject.SetActive(showPatron);
                if (sv.StoolShadowObj != null) sv.StoolShadowObj.SetActive(showPatron);
                if (sv.DirtyPlateObj != null) sv.DirtyPlateObj.SetActive(st.State == SeatState.DirtyPlate);
                if (sv.ServedDishImg != null)
                {
                    bool showServed = st.State == SeatState.Eating && !string.IsNullOrEmpty(st.OrderedFishId);
                    sv.ServedDishImg.gameObject.SetActive(showServed);
                    if (showServed)
                    {
                        var servedDef = GameDefs.FindFish(st.OrderedFishId);
                        if (servedDef != null)
                            sv.ServedDishImg.sprite = UiKit.LoadArtSprite("Sprites/" + servedDef.DishSprite);
                        bool patronFacesRight = st.IsVip || i == 0 || i == 2;
                        if (patronFacesRight)
                            sv.ServedDishImg.rectTransform.SetAnchors(0.50f, 0.395f, 1.00f, 0.500f);
                        else
                            sv.ServedDishImg.rectTransform.SetAnchors(-0.02f, 0.395f, 0.48f, 0.500f);
                    }
                }
                if (showPatron)
                {
                    // 四席 4 位完全独立全身体座姿食客（彻底告别左右镜像双胞胎感！）：旅游少女 / 老渔夫 / 美食评委 / 冲浪姑娘
                    string sp = st.IsVip ? "Sprites/patron_critic"
                              : (i == 0 ? "Sprites/patron_tourist"
                              : (i == 1 ? "Sprites/patron_fisher"
                              : (i == 2 ? "Sprites/patron_critic" : "Sprites/patron_surfer")));
                    sv.PatronImg.sprite = UiKit.LoadArtSprite(sp);
                    float flipX = 1f;
                    float scaleY;
                    float tiltZ = 0f;
                    if (st.State == SeatState.Eating)
                    {
                        scaleY = 1f + Mathf.Abs(Mathf.Sin(Time.time * 7.2f + i * 1.4f)) * 0.030f;
                        tiltZ = Mathf.Sin(Time.time * 7.2f + i * 1.4f) * 2.8f;
                    }
                    else if ((st.State == SeatState.WaitingDish || st.State == SeatState.WaitingTea) && st.Patience < 0.30f)
                    {
                        scaleY = 1f + Mathf.Sin(Time.time * 12f + i) * 0.018f;
                        tiltZ = Mathf.Sin(Time.time * 14f + i) * 2.2f;
                    }
                    else
                    {
                        scaleY = 1f + Mathf.Sin(Time.time * 2.4f + i * 1.3f) * 0.014f;
                    }
                    sv.PatronImg.rectTransform.localScale = new Vector3(flipX, scaleY, 1f);
                    sv.PatronImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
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
                        sv.BubbleIcon.sprite = UiKit.LoadArtSprite("UI/ui_matcha_cup") ?? UiKit.LoadArtSprite("Sprites/item_tea");
                        sv.BubbleTag.text = "按住倒茶";
                        if (sv.BubbleBg != null) sv.BubbleBg.color = new Color(0.92f, 1f, 0.94f, 1f);
                        sv.BubbleObj.transform.localScale = Vector3.one;
                    }
                    else
                    {
                        var f = GameDefs.FindFish(st.OrderedFishId);
                        sv.BubbleIcon.sprite = UiKit.LoadArtSprite("Sprites/" + f.DishSprite);
                        bool dishReady = _sim.HasReadyDishForSeat(i);
                        sv.BubbleTag.text = dishReady ? "点此上菜!" : ShortFishMenuName(f.Id, f.Name);
                        if (sv.BubbleBg != null)
                            sv.BubbleBg.color = dishReady ? new Color(1f, 0.95f, 0.72f, 1f) : Color.white;
                        float bSc = dishReady ? (1.03f + Mathf.Sin(Time.time * 8f + i) * 0.04f) : 1f;
                        sv.BubbleObj.transform.localScale = new Vector3(bSc, bSc, 1f);
                    }
                }
            }

            // 同步场内热心小学徒实体奔跑动画（雇佣后可见！）
            bool showHelper = _sim.RushStarted && _sim.AutoHelpers > 0 && _helperRt != null;
            if (_helperRt != null) _helperRt.gameObject.SetActive(showHelper);
            if (_helperShadowRt != null) _helperShadowRt.gameObject.SetActive(showHelper);
            if (showHelper)
            {
                float hx = _sim.HelperX * 980f;
                float hBob = _sim.IsHelperMoving ? Mathf.Abs(Mathf.Sin(Time.time * 13f)) * 9f : Mathf.Sin(Time.time * 3.2f) * 2.5f;
                _helperShadowRt.anchoredPosition = new Vector2(hx, 0f);
                _helperRt.anchoredPosition = new Vector2(hx, hBob);
                float hFlip = _sim.HelperFacingRight ? 1f : -1f;
                _helperRt.localScale = new Vector3(hFlip, 1f + (_sim.IsHelperMoving ? 0.02f : 0f), 1f);
            }

            // 阿海在木地板过道等比例洁净奔跑（脚下投影独立紧贴木地板）
            float px = _sim.ServerX * 980f;
            float runBob = _sim.IsServerMoving ? Mathf.Abs(Mathf.Sin(Time.time * (_sim.IsServerSprinting ? 18f : 11f))) * 10f : 0f;
            if (_serverShadowRt != null) _serverShadowRt.anchoredPosition = new Vector2(px, 0f);
            _serverRt.anchoredPosition = new Vector2(px, runBob);
            if (_sim.IsServerMoving)
            {
                _serverAnimPhase += dt * (_sim.IsServerSprinting ? 12f : 7f);
                _serverImg.sprite = _serverRunFrames[((int)_serverAnimPhase) % 3];
            }
            else
            {
                _serverImg.sprite = _serverRunFrames[0];
            }
            _serverImg.rectTransform.localScale = new Vector3(_sim.ServerFacingRight ? 1f : -1f, 1f, 1f);

            bool carrying = !string.IsNullOrEmpty(_sim.CarryingFishId);
            _carryDishImg.gameObject.SetActive(carrying);
            if (carrying)
            {
                var cf = GameDefs.FindFish(_sim.CarryingFishId);
                _carryDishImg.sprite = UiKit.LoadArtSprite("Sprites/" + cf.DishSprite);
            }

            bool showStamina = _sim.RushStarted && (_sim.ServerStamina < 0.98f || _sim.IsServerSprinting);
            _staminaTrackObj.SetActive(showStamina);
            if (showStamina)
            {
                _staminaFillImg.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_sim.ServerStamina), 0.86f);
                _staminaFillImg.sprite = UiKit.LoadArtSprite(_sim.TiredLockTimer > 0f ? "UI/ui_bar_fill_magenta" : "UI/ui_bar_fill_cyan");
            }

            // 首夜动态操作指引胶囊（展示当前最该做的动作，热搜点评弹出时自动让位，绝不重叠！）
            bool anyReadyDish = false;
            for (int i = 0; i < _sim.KitchenQueue.Count; i++) if (_sim.KitchenQueue[i].Ready) { anyReadyDish = true; break; }
            if (_sushiGuideObj != null)
            {
                bool showSGuide = _sim.IsFirstNightTutorial && _sim.RushStarted && !_sim.RushFinished
                               && (_reviewToastObj == null || !_reviewToastObj.activeSelf);
                _sushiGuideObj.SetActive(showSGuide);
                if (showSGuide && _sushiGuideTxt != null)
                {
                    bool anyTea = false, anyDirty = false;
                    for (int s = 0; s < SushiSim.SeatCount; s++)
                    {
                        if (_sim.Seats[s].State == SeatState.WaitingTea) anyTea = true;
                        if (_sim.Seats[s].State == SeatState.DirtyPlate) anyDirty = true;
                    }
                    if (_sim.Wasabi < 30f)
                        _sushiGuideTxt.text = "芥末快空啦！按住或搓磨右下【山葵擦板】给赤木续杯！";
                    else if (anyReadyDish)
                        _sushiGuideTxt.text = "寿司出锅！直接点或划动左下【桧木出餐台】传给食客！";
                    else if (anyTea)
                        _sushiGuideTxt.text = "食客要绿茶！直接长按【按住倒茶】气泡，进金线松手！";
                    else if (anyDirty)
                        _sushiGuideTxt.text = "食客吃完啦！点桌面【擦桌】清理脏盘迎下一位！";
                    else
                        _sushiGuideTxt.text = "赤木现切鲜鱼中，出锅后直接点/划左下桧木台寿司上菜！";
                }
            }

            // 原地吧台注茶小控件同步（紧贴正在倒茶的食客上方，绝不弹出全屏黑罩打断节奏！）
            if (_inlineTeaObj != null)
            {
                if (_sim.TeaPouring && _sim.TeaSeatIndex >= 0)
                {
                    _inlineTeaObj.SetActive(true);
                    float seatNorm = Mathf.Clamp(SushiSim.SeatNormX(_sim.TeaSeatIndex), 0.19f, 0.81f);
                    var rootRt = (RectTransform)transform;
                    float localX = (seatNorm - 0.5f) * Mathf.Max(580f, rootRt.rect.width);
                    _inlineTeaRt.anchoredPosition = new Vector2(localX, 115f);
                    _teaFillImg.rectTransform.anchorMax = new Vector2(0.90f, Mathf.Clamp01(_sim.TeaFill));
                    bool inZone = _sim.TeaFill >= 0.72f && _sim.TeaFill <= 0.90f;
                    _teaFillImg.color = inZone ? new Color(1f, 0.86f, 0.24f, 1f) : new Color(0.32f, 0.86f, 0.40f, 1f);
                    _teaHintTxt.text = inZone ? "快松手! 1.5×小费!" : "按住注茶 · 瞄金线";
                    _teaHintTxt.color = inZone ? new Color(0.84f, 0.36f, 0.04f) : UiKit.InkDark;
                }
                else if (_inlineTeaObj.activeSelf)
                {
                    _inlineTeaObj.SetActive(false);
                }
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
                case "jellyfish": return "水母";
                case "eel":       return "电鳗";
                case "reefshark": return "礁鲨";
                case "boss_shark": return "白鲨";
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
