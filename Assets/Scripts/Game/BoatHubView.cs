using System;
using System.Collections.Generic;
using BlueDiver.Platform;
using BlueDiver.Sim;
using Gp.PublishSdk;
using UnityEngine;
using UnityEngine.UI;

namespace BlueDiver.Game
{
    /// <summary>
    /// 渔船海湾 AAA 旗舰主城（纯通透吉卜力海景 · 零天空黑框 · 零脏污光团）：
    /// - 晴朗天空 100% 保留原始吉卜力手绘云朵与海天渐变；水面动态波光、岸边寿司屋暖灯脉动与水中踢水阿海精准落位；
    /// - 顶栏采用暖象牙黄铜航海胶囊（UI/ui_pill_nautical）与晴朗日光浑然一体，严格避让微信胶囊（x <= 0.728）；
    /// - 内置蓝洞 iDiver 智能手机（武器锻造 / 潜水装备 / 海洋图鉴 / Cooksta 热搜四合一）+ 船长委托一键领奖条；
    /// - 个人中心严格纯净四区，底部版本号静默挂载工作室 FiveTapTrigger → PublishDiagnosticDialog。
    /// </summary>
    public sealed class BoatHubView : MonoBehaviour
    {
        public enum PhoneTab
        {
            Weapons = 0,
            Gear = 1,
            Marinca = 2,
            Cooksta = 3,
        }

        BlueDiverApp _app;
        Image _bgImg;
        Image _tintOverlay;
        GameObject _hudLayer;

        RectTransform _diverRt;
        Image _diverImg;
        RectTransform _wakeRt;
        RectTransform _frontWaveRt;
        readonly Sprite[] _diverSwimFrames = new Sprite[4];
        readonly List<RectTransform> _waterGlints = new List<RectTransform>();
        readonly List<Vector2> _waterGlintOrigins = new List<Vector2>();
        readonly List<Image> _lanternGlows = new List<Image>();
        readonly List<RectTransform> _skyClouds = new List<RectTransform>();
        readonly List<RectTransform> _gullRoots = new List<RectTransform>();
        readonly List<RectTransform> _gullLeftWings = new List<RectTransform>();
        readonly List<RectTransform> _gullRightWings = new List<RectTransform>();

        Text _avatarDayTxt;
        Text _goldTxt;
        Text _likesTxt;

        GameObject _phoneWingObj;
        GameObject _gearWingObj;
        GameObject _supplyWingObj;
        GameObject _earlySushiWingObj;
        GameObject _phoneRedDot;
        GameObject _gearRedDot;
        GameObject _commissionRedDot;

        // 顶栏渔港悬赏 / 下一级装备升级牵引木牌（彻底替代枯燥的说教“玩法①②③”横幅！）
        GameObject _tutorialBannerObj;
        Image _bountyFishImg;
        Text _tutorialBannerTxt;
        RectTransform _guidePointerRt;
        Text _guidePointerTxt;
        Vector2 _guidePointerBasePos;

        // 潜海归来渔获装箱结算卡
        GameObject _haulModal;
        Image _haulFishImg;
        Text _haulTitleTxt;
        Text _haulBodyTxt;
        Text _haulCtaTxt;

        Image _commissionStripBg;
        Image _commissionStripIcon;
        Text _commissionStripTxt;

        GameObject _dialogueBarObj;
        Text _dialogueSpeakerTxt;
        Text _dialogueBodyTxt;

        RectTransform _ctaRt;
        Image _ctaBgImg;
        Image _ctaIconImg;
        Text _ctaLabel;

        GameObject _modalBackdrop;
        RectTransform _modalCardRt;
        Image _modalBannerImg;
        Text _modalTitle;
        GameObject _phoneTabBarObj;
        readonly Image[] _phoneTabBgs = new Image[4];
        readonly Text[] _phoneTabLabels = new Text[4];
        RectTransform _scrollWellRt;
        RectTransform _modalContent;
        readonly List<GameObject> _modalItems = new List<GameObject>();
        PhoneTab _currentPhoneTab = PhoneTab.Weapons;

        // 个人中心底部版本号 3 秒 5 连点统一触发器（唤起工作室中性账号诊断与认领码窗）
        readonly FiveTapTrigger _verFiveTap = new FiveTapTrigger(5, 3.0f);

        public static BoatHubView Create(Transform parent, BlueDiverApp app)
        {
            var rt = UiKit.CreateRect("BoatHubView", parent);
            UiKit.Stretch(rt);
            var v = rt.gameObject.AddComponent<BoatHubView>();
            v.Build(app);
            return v;
        }

        void Build(BlueDiverApp app)
        {
            _app = app;
            var root = (RectTransform)transform;

            // 1. 纯净无污染吉卜力手绘海湾底景（严禁在天空叠加任何黑框、暗幕或雾化脏团！）
            _bgImg = UiKit.CreateImage("BoatBg", root, UiKit.LoadArtSprite("Bg/bg_boat_hub"));
            UiKit.Stretch(_bgImg.rectTransform);
            _bgImg.preserveAspect = false;

            _tintOverlay = UiKit.CreatePanel("TimeTint", root, new Color(0f, 0f, 0f, 0f), false);
            UiKit.Stretch(_tintOverlay.rectTransform);
            _tintOverlay.raycastTarget = false;

            // 1b. 轻柔漂浮的高空淡云缕 + 2 只远景滑翔海鸥（零 HUD 遮挡，纯吉卜力海湾生命力）
            float[] cloudYs = { 0.72f, 0.79f, 0.85f };
            float[] cloudWs = { 240f, 300f, 210f };
            float[] cloudXs = { -260f, 180f, -40f };
            for (int i = 0; i < cloudYs.Length; i++)
            {
                var cl = UiKit.CreateImage("SkyCloud_" + i, root, UiKit.SoftAuraSprite, new Color(1f, 0.99f, 0.95f, 0.18f));
                cl.raycastTarget = false;
                var crt = cl.rectTransform;
                crt.anchorMin = new Vector2(0.5f, cloudYs[i]);
                crt.anchorMax = new Vector2(0.5f, cloudYs[i]);
                crt.sizeDelta = new Vector2(cloudWs[i], cloudWs[i] * 0.22f);
                crt.anchoredPosition = new Vector2(cloudXs[i], 0f);
                _skyClouds.Add(crt);
            }

            float[] gullYs = { 0.555f, 0.618f };
            float[] gullXs = { -190f, 260f };
            for (int i = 0; i < gullYs.Length; i++)
            {
                var gr = UiKit.CreateRect("BayGull_" + i, root);
                gr.anchorMin = new Vector2(0.5f, gullYs[i]);
                gr.anchorMax = new Vector2(0.5f, gullYs[i]);
                gr.sizeDelta = new Vector2(36f, 14f);
                gr.anchoredPosition = new Vector2(gullXs[i], 0f);
                float wingW = i == 0 ? 15f : 12f;
                var lw = UiKit.CreateImage("LW", gr, UiKit.RoundedSprite, new Color(0.99f, 0.99f, 1f, 0.82f));
                lw.raycastTarget = false;
                lw.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                lw.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                lw.rectTransform.pivot = new Vector2(1f, 0.5f);
                lw.rectTransform.sizeDelta = new Vector2(wingW, 3.4f);
                lw.rectTransform.anchoredPosition = Vector2.zero;

                var rw = UiKit.CreateImage("RW", gr, UiKit.RoundedSprite, new Color(0.99f, 0.99f, 1f, 0.82f));
                rw.raycastTarget = false;
                rw.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                rw.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rw.rectTransform.pivot = new Vector2(0f, 0.5f);
                rw.rectTransform.sizeDelta = new Vector2(wingW, 3.4f);
                rw.rectTransform.anchoredPosition = Vector2.zero;

                _gullRoots.Add(gr);
                _gullLeftWings.Add(lw.rectTransform);
                _gullRightWings.Add(rw.rectTransform);
            }

            // 2. 精准落位在水面通道 (y=0.22..0.42) 的精致日光水平波光（贴合原画笔触，零污染天空）
            var glintAnchors = new[]
            {
                new Vector2(0.45f, 0.405f), new Vector2(0.54f, 0.382f),
                new Vector2(0.49f, 0.345f), new Vector2(0.61f, 0.318f),
                new Vector2(0.42f, 0.285f), new Vector2(0.58f, 0.258f),
                new Vector2(0.32f, 0.215f), new Vector2(0.72f, 0.235f),
            };
            for (int i = 0; i < glintAnchors.Length; i++)
            {
                var g = UiKit.CreateImage("WaterGlint_" + i, root, UiKit.RoundedSprite,
                    new Color(0.96f, 0.99f, 1f, 0.62f));
                g.raycastTarget = false;
                var grt = g.rectTransform;
                Vector2 a = glintAnchors[i];
                grt.anchorMin = a;
                grt.anchorMax = a;
                grt.sizeDelta = new Vector2(44f + (i % 3) * 20f, 5.5f);
                grt.anchoredPosition = Vector2.zero;
                _waterGlints.Add(grt);
                _waterGlintOrigins.Add(Vector2.zero);
            }

            // 3. 悬崖寿司屋四盏灯笼柔和暖光呼吸（精准对齐原画 y=0.452）
            float[] lanternXs = { 0.712f, 0.812f, 0.854f, 0.952f };
            for (int i = 0; i < lanternXs.Length; i++)
            {
                var lg = UiKit.CreateImage("LanternGlow_" + i, root, UiKit.SoftAuraSprite,
                    new Color(1f, 0.68f, 0.24f, 0.42f));
                lg.raycastTarget = false;
                lg.rectTransform.anchorMin = new Vector2(lanternXs[i], 0.452f);
                lg.rectTransform.anchorMax = new Vector2(lanternXs[i], 0.452f);
                lg.rectTransform.sizeDelta = new Vector2(72f, 72f);
                lg.rectTransform.anchoredPosition = Vector2.zero;
                _lanternGlows.Add(lg);
            }

            // 4. 阿海在渔船右侧碧蓝海水中浮水踢水（严格位于水面通道 y=0.28..0.40 + 前景水波轻没下半身，与下方引导条留白清晰）
            var wake = UiKit.CreateImage("DiverWake", root, UiKit.SoftAuraSprite, new Color(0.88f, 0.99f, 1f, 0.42f));
            wake.raycastTarget = false;
            _wakeRt = wake.rectTransform;
            _wakeRt.SetAnchors(0.385f, 0.274f, 0.655f, 0.306f);

            for (int i = 0; i < 4; i++)
                _diverSwimFrames[i] = UiKit.LoadArtSprite("Anim/diver_swim_frame" + i) ?? UiKit.LoadArtSprite("Sprites/diver_swim");

            _diverImg = UiKit.CreateImage("DiverHero", root, _diverSwimFrames[0]);
            _diverImg.preserveAspect = true;
            _diverRt = _diverImg.rectTransform;
            _diverRt.SetAnchors(0.365f, 0.280f, 0.675f, 0.404f);
            _diverImg.raycastTarget = false;

            // 前景半透明碧蓝波纹带：柔和压住脚蹼下沿，让阿海真正泡在蓝洞海湾水里！
            var frontWave = UiKit.CreateImage("DiverFrontWave", root, UiKit.SoftAuraSprite, new Color(0.18f, 0.72f, 0.88f, 0.46f));
            frontWave.raycastTarget = false;
            _frontWaveRt = frontWave.rectTransform;
            _frontWaveRt.SetAnchors(0.375f, 0.266f, 0.665f, 0.300f);

            // 独立 HUD 容器：打开弹窗时整体隐退
            var hudRt = UiKit.CreateRect("HudLayer", root);
            UiKit.Stretch(hudRt);
            _hudLayer = hudRt.gameObject;

            // === L3 顶栏：日光暖象牙航海胶囊（与晴朗蓝天无缝协调，严格避让微信胶囊 x <= 0.728）===
            BuildAvatarHub(hudRt);

            _goldTxt = UiKit.CreateCurrencyPill("GoldPill", hudRt, "UI/ui_pill_nautical",
                "UI/Icons/icon_coin", "120", UiKit.InkDark, () => OpenResourceGuideModal(true), outline: false);
            _goldTxt.transform.parent.GetComponent<RectTransform>().SetAnchors(0.355f, 0.892f, 0.535f, 0.942f);

            _likesTxt = UiKit.CreateCurrencyPill("LikesPill", hudRt, "UI/ui_pill_nautical",
                "UI/Icons/icon_heart_star", "18 ★1", UiKit.InkCaramel, () => OpenPhoneModal(PhoneTab.Cooksta), outline: false);
            _likesTxt.transform.parent.GetComponent<RectTransform>().SetAnchors(0.548f, 0.892f, 0.728f, 0.942f);

            // === L2 左右对称无框 3D 精雕大图标（左：蓝洞手机 + 装备工坊；右：每日补给 + 提早开店）===
            var phoneWing = UiKit.CreateFramelessWingIcon("WingPhone", hudRt, "UI/Icons/icon_phone_idiver", "深海手机",
                () => OpenPhoneModal(PhoneTab.Weapons), true);
            phoneWing.GetComponent<RectTransform>().SetAnchors(0.025f, 0.675f, 0.172f, 0.782f);
            _phoneWingObj = phoneWing.gameObject;
            _phoneRedDot = CreateRedDotBadge(phoneWing.transform);

            var gearWing = UiKit.CreateFramelessWingIcon("WingGear", hudRt, "UI/Icons/icon_dock_gear", "装备工坊",
                () => OpenPhoneModal(PhoneTab.Gear), false);
            gearWing.GetComponent<RectTransform>().SetAnchors(0.025f, 0.542f, 0.172f, 0.648f);
            _gearWingObj = gearWing.gameObject;
            _gearRedDot = CreateRedDotBadge(gearWing.transform);

            var supplyWing = UiKit.CreateFramelessWingIcon("WingSupply", hudRt, "UI/Icons/icon_dock_supply", "每日补给",
                OpenSupplyModal, true);
            supplyWing.GetComponent<RectTransform>().SetAnchors(0.828f, 0.675f, 0.975f, 0.782f);
            _supplyWingObj = supplyWing.gameObject;

            var earlySushiWing = UiKit.CreateFramelessWingIcon("WingSushi", hudRt, "UI/Icons/icon_dock_sushi", "提早开店",
                () => _app.StartSushiNight(), true);
            earlySushiWing.GetComponent<RectTransform>().SetAnchors(0.828f, 0.542f, 0.975f, 0.648f);
            _earlySushiWingObj = earlySushiWing.gameObject;

            // === 渔港悬赏与下级装备成长牵引木牌（实绘焦烤杉木牌 + 目标鱼立绘，告别说教式规则条！）===
            var tutBar = UiKit.CreateSkinPanel("BountyHookCard", hudRt, "UI/ui_wood_sign", Color.white, true);
            tutBar.rectTransform.SetAnchors(0.055f, 0.804f, 0.945f, 0.870f);
            var tutBtn = tutBar.gameObject.AddComponent<Button>();
            tutBtn.targetGraphic = tutBar;
            tutBar.gameObject.AddComponent<PressBounceFx>();
            tutBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (_app.Progress.CanAffordAnyGearUpgrade() && _app.Progress.TutorialStep >= 3)
                    OpenPhoneModal(PhoneTab.Gear);
                else if (_app.Progress.Phase == DayPhase.Evening)
                    _app.StartSushiNight();
                else
                    _app.StartDiveSession();
            });
            _bountyFishImg = UiKit.CreateImage("BountyFish", tutBar.transform, UiKit.LoadArtSprite("Sprites/fish_snapper"));
            _bountyFishImg.preserveAspect = true;
            _bountyFishImg.raycastTarget = false;
            _bountyFishImg.rectTransform.SetAnchors(0.025f, 0.10f, 0.135f, 0.90f);
            _tutorialBannerTxt = UiKit.CreateText("TutTxt", tutBar.transform,
                "今日悬赏：潜海捕 3 条鲜鱼 · 赏 160 金",
                UiKit.FontMin, new Color(1f, 0.96f, 0.86f), TextAnchor.MiddleLeft, true, true, UiKit.WarmOutline);
            _tutorialBannerTxt.rectTransform.SetAnchors(0.145f, 0.08f, 0.965f, 0.92f);
            _tutorialBannerObj = tutBar.gameObject;
            _tutorialBannerObj.SetActive(true);

            var ptrBg = UiKit.CreateSkinPanel("GuidePointer", hudRt, "UI/Studio/Pills/pill_gold", Color.white, true);
            ptrBg.raycastTarget = false;
            _guidePointerRt = ptrBg.rectTransform;
            _guidePointerRt.anchorMin = new Vector2(0.5f, 0.244f);
            _guidePointerRt.anchorMax = new Vector2(0.5f, 0.244f);
            _guidePointerRt.sizeDelta = new Vector2(640f, 68f);
            _guidePointerBasePos = Vector2.zero;
            _guidePointerTxt = UiKit.CreateText("PtrTxt", ptrBg.transform, "点下方【纵身潜海】开始第一次捕鱼！▼",
                26, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
            _guidePointerTxt.rectTransform.SetAnchors(0.04f, 0.08f, 0.96f, 0.92f);
            _guidePointerRt.gameObject.SetActive(false);

            // === 可点跳过的渔船轻剧情对白气泡（仅首日首见弹出，点一下立刻收起）===
            BuildDialogueBar(hudRt);

            // === L1 底部黄金拇指区：单行暖象牙船长委托/祭典丝带（可点击领赏！）+ 超大呼吸主 CTA ===
            _commissionStripBg = UiKit.CreateSkinPanel("CommissionRibbon", hudRt, "UI/ui_pill_nautical", Color.white, true);
            _commissionStripBg.rectTransform.SetAnchors(0.068f, 0.172f, 0.932f, 0.224f);
            var stripBtn = _commissionStripBg.gameObject.AddComponent<Button>();
            stripBtn.targetGraphic = _commissionStripBg;
            _commissionStripBg.gameObject.AddComponent<PressBounceFx>();
            stripBtn.onClick.AddListener(OnCommissionStripClicked);
            _commissionRedDot = CreateRedDotBadge(_commissionStripBg.transform, 0.94f, 0.72f, 1.00f, 1.18f);

            _commissionStripIcon = UiKit.CreateImage("StripIc", _commissionStripBg.transform, UiKit.LoadArtSprite("UI/Icons/icon_crate_fish"));
            _commissionStripIcon.raycastTarget = false;
            _commissionStripIcon.rectTransform.SetAnchors(0.025f, 0.10f, 0.115f, 0.90f);

            _commissionStripTxt = UiKit.CreateText("StripTxt", _commissionStripBg.transform,
                "船长委托：潜海捕获 3 条鲜鱼 (0/3) · 赏160金",
                UiKit.FontMin, UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
            _commissionStripTxt.rectTransform.SetAnchors(0.125f, 0.06f, 0.965f, 0.94f);

            var ctaBtn = UiKit.CreateSkinButton("MainCta", hudRt, "UI/ui_btn_ocean", "", Color.white, 42, OnMainCtaClicked, null, true, true);
            _ctaRt = ctaBtn.GetComponent<RectTransform>();
            _ctaRt.SetAnchors(0.13f, 0.054f, 0.87f, 0.156f);
            _ctaBgImg = ctaBtn.GetComponent<Image>();
            UiKit.AttachSheenSweep(_ctaRt);

            _ctaIconImg = UiKit.CreateImage("CtaIcon", ctaBtn.transform, UiKit.LoadArtSprite("UI/Icons/icon_harpoon_gold"));
            _ctaIconImg.raycastTarget = false;
            _ctaIconImg.rectTransform.SetAnchors(0.10f, 0.12f, 0.28f, 0.90f);

            _ctaLabel = UiKit.CreateText("CtaMain", ctaBtn.transform, "纵 身 潜 海", 42, Color.white,
                TextAnchor.MiddleCenter, true, true, UiKit.OceanOutline);
            _ctaLabel.rectTransform.SetAnchors(0.24f, 0.12f, 0.88f, 0.92f);

            BuildModalShell(root);
            BuildHaulSummaryModal(root);
        }

        static GameObject CreateRedDotBadge(Transform parent, float x0 = 0.70f, float y0 = 0.76f, float x1 = 0.96f, float y1 = 0.98f)
        {
            var dot = UiKit.CreateImage("RedDot", parent, UiKit.CircleSprite, new Color(0.96f, 0.22f, 0.18f, 1f));
            dot.raycastTarget = false;
            dot.rectTransform.SetAnchors(x0, y0, x1, y1);
            var inner = UiKit.CreateImage("Hi", dot.transform, UiKit.CircleSprite, new Color(1f, 0.88f, 0.80f, 0.75f));
            inner.raycastTarget = false;
            inner.rectTransform.SetAnchors(0.24f, 0.52f, 0.52f, 0.80f);
            dot.gameObject.SetActive(false);
            return dot.gameObject;
        }

        void BuildHaulSummaryModal(Transform root)
        {
            var bg = UiKit.CreatePanel("HaulSummaryModal", root, new Color(0.03f, 0.08f, 0.15f, 0.78f), false);
            UiKit.Stretch(bg.rectTransform);
            _haulModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.06f, 0.21f, 0.94f, 0.79f);
            UiKit.AttachModalPop(card.gameObject);
            UiKit.CreateRibbonHeader(card.transform, "本 趟 渔 获 装 箱 结 算", "UI/ui_banner_warm");

            var showcase = UiKit.CreateSkinPanel("FishWell", card.transform, "UI/ui_card_gold", Color.white, true);
            showcase.rectTransform.SetAnchors(0.06f, 0.54f, 0.94f, 0.88f);
            _haulFishImg = UiKit.CreateImage("HiFish", showcase.transform, UiKit.LoadArtSprite("Sprites/fish_clown"));
            _haulFishImg.raycastTarget = false;
            _haulFishImg.rectTransform.SetAnchors(0.04f, 0.10f, 0.34f, 0.90f);
            _haulTitleTxt = UiKit.CreateText("HiTitle", showcase.transform, "头号鲜鱼：小丑鱼 ★★★", 30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
            _haulTitleTxt.rectTransform.SetAnchors(0.36f, 0.50f, 0.96f, 0.90f);
            UiKit.CreateText("HiSub", showcase.transform, "已全部送入冰仓，今晚可切片做高价寿司！", UiKit.FontMin, UiKit.InkCaramel, TextAnchor.MiddleLeft, false, false)
                .rectTransform.SetAnchors(0.36f, 0.10f, 0.96f, 0.50f);

            var bodyWell = UiKit.CreateSkinPanel("BodyWell", card.transform, "UI/ui_card_cream", Color.white, true);
            bodyWell.rectTransform.SetAnchors(0.06f, 0.24f, 0.94f, 0.51f);
            _haulBodyTxt = UiKit.CreateText("Body", bodyWell.transform, "", 28, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            UiKit.Stretch(_haulBodyTxt.rectTransform, 18f, 12f, 18f, 12f);

            var okBtn = UiKit.CreateSkinButton("HaulCta", card.transform, "UI/ui_btn_amber", "立即去开寿司店卖鱼！", Color.white, 34, () =>
            {
                _haulModal.SetActive(false);
                if (_hudLayer != null) _hudLayer.SetActive(true);
                _app.ClearPendingHaulSummary();
                if (_app.Progress.Phase == DayPhase.Evening && _app.Progress.TutorialStep == 2)
                    _app.StartSushiNight();
                else
                    Refresh();
            }, "UI/Icons/icon_dock_sushi", true, true, UiKit.WarmOutline);
            okBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.06f, 0.92f, 0.20f);
            _haulCtaTxt = okBtn.GetComponentInChildren<Text>();

            _haulModal.SetActive(false);
        }

        void BuildAvatarHub(Transform root)
        {
            var hub = UiKit.CreateRect("AvatarProfileHub", root);
            hub.SetAnchors(0.025f, 0.882f, 0.342f, 0.952f);
            var hit = hub.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            var btn = hub.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            hub.gameObject.AddComponent<PressBounceFx>();
            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                PlatformService.VibrateLight();
                OpenProfileModal();
            });

            var namePill = UiKit.CreateSkinPanel("NamePill", hub, "UI/ui_pill_nautical", Color.white, true);
            namePill.raycastTarget = false;
            namePill.rectTransform.SetAnchors(0.22f, 0.04f, 1.00f, 0.94f);

            UiKit.CreateText("Nick", namePill.transform, "阿海大叔", UiKit.FontMin, UiKit.InkDark,
                TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.24f, 0.48f, 0.96f, 0.94f);
            _avatarDayTxt = UiKit.CreateText("DaySub", namePill.transform, "第 1 天 · 上午", UiKit.FontMin,
                UiKit.InkCaramel, TextAnchor.MiddleLeft, true, false);
            _avatarDayTxt.rectTransform.SetAnchors(0.24f, 0.06f, 0.96f, 0.50f);

            var avatarMask = UiKit.CreateImage("AvatarFace", hub, UiKit.LoadArtSprite("UI/Icons/icon_avatar_ahai"));
            avatarMask.raycastTarget = false;
            avatarMask.rectTransform.SetAnchors(0.00f, 0.02f, 0.38f, 0.98f);

            var ring = UiKit.CreateImage("AvatarRing", hub, UiKit.LoadArtSprite("UI/ui_avatar_ring"));
            ring.raycastTarget = false;
            ring.rectTransform.SetAnchors(-0.02f, -0.02f, 0.40f, 1.02f);
        }

        void BuildDialogueBar(Transform hudRt)
        {
            var bar = UiKit.CreateSkinPanel("BoatDialogue", hudRt, "UI/ui_card_cream", Color.white, true);
            bar.rectTransform.SetAnchors(0.065f, 0.242f, 0.935f, 0.342f);
            var btn = bar.gameObject.AddComponent<Button>();
            btn.targetGraphic = bar;
            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                _dialogueBarObj.SetActive(false);
                _app.Progress.DialogueSeenMask |= (_app.Progress.Phase == DayPhase.Evening ? 2 : 1);
                _app.Save();
            });

            var av = UiKit.CreateImage("Av", bar.transform, UiKit.LoadArtSprite("UI/Icons/icon_avatar_ahai"));
            av.raycastTarget = false;
            av.rectTransform.SetAnchors(0.025f, 0.12f, 0.175f, 0.88f);

            _dialogueSpeakerTxt = UiKit.CreateText("Speaker", bar.transform, "船长电台（点击收起）", 26, UiKit.InkCaramel,
                TextAnchor.MiddleLeft, true, false);
            _dialogueSpeakerTxt.rectTransform.SetAnchors(0.195f, 0.62f, 0.96f, 0.92f);

            _dialogueBodyTxt = UiKit.CreateText("Body", bar.transform, "阿海！深海鱼群已刷新，顺手捞点海底调味料，晚上赤木等你开张！",
                26, UiKit.InkDark, TextAnchor.UpperLeft, false, false);
            _dialogueBodyTxt.rectTransform.SetAnchors(0.195f, 0.08f, 0.96f, 0.64f);

            _dialogueBarObj = bar.gameObject;
            _dialogueBarObj.SetActive(false);
        }

        void BuildModalShell(Transform root)
        {
            var bg = UiKit.CreatePanel("ModalBg", root, new Color(0.03f, 0.08f, 0.15f, 0.74f), false);
            UiKit.Stretch(bg.rectTransform);
            _modalBackdrop = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            _modalCardRt = card.rectTransform;
            _modalCardRt.SetAnchors(0.055f, 0.100f, 0.945f, 0.870f);
            UiKit.AttachModalPop(card.gameObject);

            _modalTitle = UiKit.CreateRibbonHeader(card.transform, "深海手机", "UI/ui_banner_ocean");
            _modalBannerImg = _modalTitle.transform.parent.GetComponent<Image>();
            UiKit.CreateCloseOctagon(card.transform, CloseModal);

            // iDiver 智能手机四合一标签栏（仅手机弹窗开启，其它独立弹窗自动隐藏）
            var tabBar = UiKit.CreateRect("PhoneTabBar", card.transform);
            tabBar.SetAnchors(0.045f, 0.842f, 0.955f, 0.905f);
            _phoneTabBarObj = tabBar.gameObject;
            string[] tabTitles = { "武器锻造", "潜水装备", "鱼塘图鉴", "热搜动态" };
            for (int i = 0; i < 4; i++)
            {
                int tabIdx = i;
                float x0 = i * 0.252f;
                float x1 = x0 + 0.242f;
                var tb = UiKit.CreateSkinButton("Tab_" + i, tabBar, "UI/Studio/Ad/ui_btn_soft_cream", tabTitles[i],
                    UiKit.InkDark, 26, () => OpenPhoneModal((PhoneTab)tabIdx), null, true, false);
                tb.GetComponent<RectTransform>().SetAnchors(x0, 0.04f, x1, 0.96f);
                _phoneTabBgs[i] = tb.GetComponent<Image>();
                _phoneTabLabels[i] = tb.GetComponentInChildren<Text>();
            }
            _phoneTabBarObj.SetActive(false);

            var well = UiKit.CreateSkinPanel("ScrollWell", card.transform, "UI/ui_card_inset", Color.white, true);
            _scrollWellRt = well.rectTransform;
            _scrollWellRt.SetAnchors(0.045f, 0.040f, 0.955f, 0.905f);

            var svGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
            svGo.transform.SetParent(well.transform, false);
            var svRt = svGo.GetComponent<RectTransform>();
            UiKit.Stretch(svRt, 8f, 8f, 8f, 8f);

            _modalContent = UiKit.CreateRect("Content", svGo.transform);
            _modalContent.anchorMin = new Vector2(0f, 1f);
            _modalContent.anchorMax = new Vector2(1f, 1f);
            _modalContent.pivot = new Vector2(0.5f, 1f);
            _modalContent.sizeDelta = new Vector2(0f, 900f);

            var vlg = _modalContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 18f;
            vlg.padding = new RectOffset(12, 12, 16, 28);
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;

            var csf = _modalContent.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = svGo.GetComponent<ScrollRect>();
            sr.viewport = svRt;
            sr.content = _modalContent;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;

            _modalBackdrop.SetActive(false);
        }

        void Update()
        {
            float t = Time.time;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            // 高空日光云缕与远景海鸥缓慢巡游，赋予港湾吉卜力活景生命力
            for (int i = 0; i < _skyClouds.Count; i++)
            {
                Vector2 cp = _skyClouds[i].anchoredPosition + new Vector2((11f + i * 3.5f) * dt, 0f);
                if (cp.x > 680f) cp.x = -680f;
                _skyClouds[i].anchoredPosition = cp;
            }
            for (int i = 0; i < _gullRoots.Count; i++)
            {
                float spd = i == 0 ? 30f : -24f;
                Vector2 gp = _gullRoots[i].anchoredPosition + new Vector2(spd * dt, Mathf.Sin(t * 2.1f + i * 2.3f) * 8f * dt);
                if (gp.x > 640f) gp.x = -640f;
                if (gp.x < -640f) gp.x = 640f;
                _gullRoots[i].anchoredPosition = gp;
                float flap = 8f + Mathf.Sin(t * 5.6f + i * 2.2f) * 20f;
                _gullLeftWings[i].localRotation = Quaternion.Euler(0f, 0f, -flap);
                _gullRightWings[i].localRotation = Quaternion.Euler(0f, 0f, flap);
            }

            // 水面日光波光轻颤（严格在水面通道内，保持吉卜力通透观感与自然生命力）
            for (int i = 0; i < _waterGlints.Count; i++)
            {
                float wave = Mathf.Sin(t * (2.6f + (i % 3) * 0.7f) + i * 1.15f);
                _waterGlints[i].anchoredPosition = new Vector2(wave * 28f, Mathf.Cos(t * 2.1f + i) * 4f);
                float sx = 0.70f + 0.45f * Mathf.Abs(Mathf.Sin(t * 3.1f + i * 0.8f));
                _waterGlints[i].localScale = new Vector3(sx, 1f, 1f);
            }

            // 悬崖寿司屋灯笼暖晕呼吸
            for (int i = 0; i < _lanternGlows.Count; i++)
            {
                float pulse = 0.34f + 0.18f * Mathf.Sin(t * 3.2f + i * 1.1f);
                _lanternGlows[i].color = new Color(1f, 0.68f, 0.24f, pulse);
                float s = 0.90f + 0.16f * Mathf.Sin(t * 2.8f + i);
                _lanternGlows[i].rectTransform.localScale = new Vector3(s, s, 1f);
            }

            // 阿海在碧蓝海湾水面自然浮水踢水
            if (_diverRt != null)
            {
                float dx = Mathf.Sin(t * 1.85f) * 48f;
                float dy = Mathf.Sin(t * 3.4f) * 10f;
                _diverRt.anchoredPosition = new Vector2(dx, dy);
                int f = ((int)(t * 7.5f)) & 3;
                if (_diverSwimFrames[f] != null) _diverImg.sprite = _diverSwimFrames[f];
                if (_wakeRt != null)
                {
                    _wakeRt.anchoredPosition = new Vector2(dx, dy * 0.4f);
                    float ws = 0.88f + 0.18f * Mathf.Sin(t * 4.0f);
                    _wakeRt.localScale = new Vector3(ws, ws * 0.85f, 1f);
                }
                if (_frontWaveRt != null)
                {
                    _frontWaveRt.anchoredPosition = new Vector2(dx * 0.65f + Mathf.Sin(t * 2.8f) * 14f, dy * 0.25f);
                }
            }

            if (_guidePointerRt != null && _guidePointerRt.gameObject.activeSelf)
            {
                float bounce = Mathf.Abs(Mathf.Sin(t * 4.5f)) * 16f;
                _guidePointerRt.anchoredPosition = _guidePointerBasePos + new Vector2(0f, bounce);
            }

            if (_ctaRt != null)
            {
                float s = 1f + Mathf.Sin(t * 2.8f) * 0.018f;
                _ctaRt.localScale = new Vector3(s, s, 1f);
            }
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);
        public void OpenPhoneWeaponsForQa() => OpenPhoneModal(PhoneTab.Weapons);
        public void OpenGearForQa() => OpenPhoneModal(PhoneTab.Gear);
        public void OpenMarincaForQa() => OpenPhoneModal(PhoneTab.Marinca);
        public void OpenSupplyForQa() => OpenSupplyModal();
        public void OpenProfileForQa() => OpenProfileModal();
        public void CloseModalForQa() => CloseModal();

        public void Refresh()
        {
            var p = _app.Progress;
            _goldTxt.text = $"{p.Gold:N0}";
            _likesTxt.text = $"{p.CookstaLikes} ★{p.CookstaRankStars()}";
            string shortPhase = p.Phase == DayPhase.Morning ? "上午" : (p.Phase == DayPhase.Afternoon ? "午后" : "夜晚");
            _avatarDayTxt.text = $"第 {p.Day} 天 · {shortPhase}";

            // 底部单行暖象牙条：可领委托赏金 > 海湾鱼塘可收鱼 > 首日委托 > 每日 VIP 点名悬赏清单（带着清单下海！）
            long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            int pendingFarm = p.GetPendingFarmFishCount(nowUnix);
            var vipDef = GameDefs.FindFish(GameDefs.GetVipWantedFishId(p.Day, p.SuitLevel));
            var comm = GameDefs.GetCommission(p.CommissionIndex);
            if (comm != null && p.CanClaimCommission())
            {
                _commissionStripBg.sprite = UiKit.LoadArtSprite("UI/Studio/Pills/pill_gold");
                _commissionStripIcon.sprite = UiKit.LoadArtSprite("UI/Icons/icon_coin");
                _commissionStripTxt.color = UiKit.InkDark;
                _commissionStripTxt.text = $"★ 委托完成【{comm.Title}】点击领 +{comm.RewardGold} 金币！";
            }
            else if (pendingFarm > 0 && p.TutorialCompleted)
            {
                _commissionStripBg.sprite = UiKit.LoadArtSprite("UI/Studio/Pills/pill_gold");
                _commissionStripIcon.sprite = UiKit.LoadArtSprite("UI/Icons/icon_crate_fish");
                _commissionStripTxt.color = UiKit.InkDark;
                _commissionStripTxt.text = $"★ 海湾鱼塘可收 {pendingFarm} 份三星鲜鱼！点击收鱼入仓";
            }
            else if (comm != null && (!p.TutorialCompleted || p.CommissionIndex == 0))
            {
                _commissionStripBg.sprite = UiKit.LoadArtSprite("UI/ui_pill_nautical");
                _commissionStripIcon.sprite = UiKit.LoadArtSprite("UI/Icons/icon_crate_fish");
                _commissionStripTxt.color = UiKit.InkDark;
                _commissionStripTxt.text = $"委托：{comm.GoalText}（{p.CommissionProgress}/{comm.TargetCount}）· 鱼仓 {p.TotalFishInFridge()}份";
            }
            else if (vipDef != null && p.VipOrderFulfilledDay != p.Day)
            {
                _commissionStripBg.sprite = UiKit.LoadArtSprite("UI/ui_pill_nautical");
                _commissionStripIcon.sprite = UiKit.LoadArtSprite("UI/Icons/icon_dock_sushi");
                _commissionStripTxt.color = UiKit.InkDark;
                _commissionStripTxt.text = $"今日VIP点菜：【{vipDef.Name}】赏+{GameDefs.VipWantedBonusGold}金 · 鱼仓 {p.TotalFishInFridge()}份";
            }
            else
            {
                _commissionStripBg.sprite = UiKit.LoadArtSprite("UI/ui_pill_nautical");
                _commissionStripIcon.sprite = UiKit.LoadArtSprite("UI/Icons/icon_dock_sushi");
                _commissionStripTxt.color = UiKit.InkDark;
                _commissionStripTxt.text = $"{GameDefs.GetPartyName(p.Day)} · 鱼仓 {p.TotalFishInFridge()}份 · 调味 {p.SeasoningStock}瓶";
            }

            // 红点通知系统（可升级装备 / 可锻造副武或鱼塘可收鱼 / 可领委托或鱼塘丰收）
            if (_gearRedDot != null) _gearRedDot.SetActive(p.CanAffordAnyGearUpgrade() || (GameDefs.GetPermanentServerCost(p.PermanentServers) > 0 && p.Gold >= GameDefs.GetPermanentServerCost(p.PermanentServers)));
            if (_phoneRedDot != null) _phoneRedDot.SetActive(p.CanAffordAnyWeaponCraft() || pendingFarm > 0);
            if (_commissionRedDot != null) _commissionRedDot.SetActive(p.CanClaimCommission() || (pendingFarm > 0 && p.TutorialCompleted));

            // 步进式核心循环新手引导（第 1 天上午→潜海→第 1 天夜晚开店→第 2 天升级装备，完成后自动隐退保持零干扰）
            bool showFtue = !p.TutorialCompleted;
            bool lockWingsForFirstDive = showFtue && p.TutorialStep <= 1 && p.Day == 1;
            bool lockWingsForFirstNight = showFtue && p.TutorialStep == 2 && p.Phase == DayPhase.Evening;
            if (_phoneWingObj != null) _phoneWingObj.SetActive(!lockWingsForFirstDive && !lockWingsForFirstNight);
            if (_gearWingObj != null) _gearWingObj.SetActive(!lockWingsForFirstDive && !lockWingsForFirstNight);
            if (_supplyWingObj != null) _supplyWingObj.SetActive(!lockWingsForFirstDive && !lockWingsForFirstNight);

            // 首潜前隐藏重复静态委托条，让海湾底部留出清爽吉卜力呼吸感（避免三层大条叠罗汉）
            if (_commissionStripBg != null) _commissionStripBg.gameObject.SetActive(!lockWingsForFirstDive);

            // 顶部渔港悬赏 & 下一级装备升级牵引木牌（每一天都给明确的目标猎物与升级诱因！）
            _dialogueBarObj.SetActive(false);
            if (_tutorialBannerObj != null)
            {
                _tutorialBannerObj.SetActive(true);
                if (showFtue && _guidePointerRt != null)
                {
                    _guidePointerRt.gameObject.SetActive(true);
                    if (p.TutorialStep <= 1)
                    {
                        if (_bountyFishImg != null) _bountyFishImg.sprite = UiKit.LoadArtSprite("Sprites/fish_clown");
                        _tutorialBannerTxt.text = "今日渔港悬赏：潜海亲手捕 3 条鲜鱼 · 赏 160 金";
                        _guidePointerRt.anchorMin = new Vector2(0.50f, 0.198f);
                        _guidePointerRt.anchorMax = new Vector2(0.50f, 0.198f);
                        _guidePointerRt.sizeDelta = new Vector2(640f, 68f);
                        _guidePointerBasePos = Vector2.zero;
                        _guidePointerTxt.text = "点下方【纵身潜海】开始第一次狩猎！▼";
                    }
                    else if (p.TutorialStep == 2 || p.Phase == DayPhase.Evening)
                    {
                        if (_bountyFishImg != null) _bountyFishImg.sprite = UiKit.LoadArtSprite("Sprites/dish_nigiri");
                        _tutorialBannerTxt.text = "鲜鱼已入冰仓！回寿司屋直点出餐台开张赚金！";
                        _guidePointerRt.anchorMin = new Vector2(0.50f, 0.242f);
                        _guidePointerRt.anchorMax = new Vector2(0.50f, 0.242f);
                        _guidePointerRt.sizeDelta = new Vector2(640f, 68f);
                        _guidePointerBasePos = Vector2.zero;
                        _guidePointerTxt.text = "鲜鱼满仓！点下方【今晚开张】营业！▼";
                    }
                    else
                    {
                        if (_bountyFishImg != null) _bountyFishImg.sprite = UiKit.LoadArtSprite("UI/Icons/icon_harpoon_gold");
                        _tutorialBannerTxt.text = "赚到第一桶金！点左侧【装备工坊】升级深潜！";
                        _guidePointerRt.anchorMin = new Vector2(0.52f, 0.596f);
                        _guidePointerRt.anchorMax = new Vector2(0.52f, 0.596f);
                        _guidePointerRt.sizeDelta = new Vector2(560f, 68f);
                        _guidePointerBasePos = Vector2.zero;
                        _guidePointerTxt.text = "◀ 点左侧【装备工坊】升级装备！";
                    }
                }
                else
                {
                    if (_guidePointerRt != null) _guidePointerRt.gameObject.SetActive(false);
                    bool hasHook = p.GetNextUpgradeHook(out string upLbl, out int missGold, out bool canAfford);
                    if (hasHook && canAfford)
                    {
                        if (_bountyFishImg != null) _bountyFishImg.sprite = UiKit.LoadArtSprite("UI/Icons/icon_harpoon_gold");
                        _tutorialBannerTxt.text = $"★ 金币已足！点击升级【{upLbl}】战力飙升！";
                    }
                    else if (vipDef != null && p.VipOrderFulfilledDay != p.Day)
                    {
                        if (_bountyFishImg != null) _bountyFishImg.sprite = UiKit.LoadArtSprite("Sprites/" + vipDef.SpriteName);
                        string tail = hasHook ? $" · 差{missGold}金升{upLbl}" : "";
                        _tutorialBannerTxt.text = $"今日悬赏【{vipDef.Name}】+{GameDefs.VipWantedBonusGold}金{tail}";
                    }
                    else if (hasHook)
                    {
                        if (_bountyFishImg != null) _bountyFishImg.sprite = UiKit.LoadArtSprite("Sprites/fish_tuna");
                        _tutorialBannerTxt.text = $"下级目标：再赚 {missGold} 金解锁【{upLbl}】！";
                    }
                    else
                    {
                        if (_bountyFishImg != null) _bountyFishImg.sprite = UiKit.LoadArtSprite("Sprites/fish_boss_shark");
                        _tutorialBannerTxt.text = "全套顶配出击！直冲百米深海狩猎巨齿白鲨！";
                    }
                }
            }

            if (p.Phase == DayPhase.Morning)
            {
                _tintOverlay.color = new Color(0f, 0f, 0f, 0f);
                _ctaBgImg.sprite = UiKit.LoadArtSprite("UI/ui_btn_ocean");
                _ctaIconImg.sprite = UiKit.LoadArtSprite("UI/Icons/icon_harpoon_gold");
                _ctaLabel.text = "纵 身 潜 海";
                // 仅冰箱真有鱼且已完成首日引导时才允许“提早开店”，避免空鱼仓误点跳海！
                _earlySushiWingObj.SetActive(!lockWingsForFirstDive && p.TotalFishInFridge() > 0 && p.TutorialStep >= 4);
            }
            else if (p.Phase == DayPhase.Afternoon)
            {
                _tintOverlay.color = new Color(0.95f, 0.50f, 0.16f, 0.18f);
                _ctaBgImg.sprite = UiKit.LoadArtSprite("UI/ui_btn_ocean");
                _ctaIconImg.sprite = UiKit.LoadArtSprite("UI/Icons/icon_harpoon_gold");
                _ctaLabel.text = "午 后 再 潜";
                _earlySushiWingObj.SetActive(p.TotalFishInFridge() > 0);
            }
            else
            {
                _tintOverlay.color = new Color(0.04f, 0.08f, 0.24f, 0.42f);
                _ctaBgImg.sprite = UiKit.LoadArtSprite("UI/ui_btn_amber");
                _ctaIconImg.sprite = UiKit.LoadArtSprite("UI/Icons/icon_dock_sushi");
                _ctaLabel.text = "今 晚 开 张";
                _earlySushiWingObj.SetActive(false);
            }

            // 若刚完成潜海返航，立刻弹出渔获装箱结算卡，让玩家直观看到“捕鱼 → 刺身份数 → 今晚估价”！
            var haul = _app.LastDiveHaul;
            if (haul != null && haul.PendingDisplay && _haulModal != null && !_modalBackdrop.activeSelf)
            {
                ShowHaulSummaryModal(haul);
            }
        }

        void ShowHaulSummaryModal(DiveHaulSummary haul)
        {
            var def = GameDefs.FindFish(haul.HighlightFishId);
            _haulFishImg.sprite = UiKit.LoadArtSprite("Sprites/" + def.SpriteName);
            string stars = haul.HighlightStars > 0 ? (" " + new string('★', Math.Min(3, haul.HighlightStars))) : "";
            _haulTitleTxt.text = $"头号战利品：{haul.HighlightFishName}{stars}";
            string extra = "";
            if (haul.Seasonings > 0) extra += $"  ·  调味料 +{haul.Seasonings}瓶";
            if (haul.PearlGold > 0) extra += $"  ·  珍珠 +{haul.PearlGold}金";
            string note = haul.WasEmergencyRetreat ? "\n（紧急上浮：仅带回最贵 1 条鲜鱼）" : "";
            _haulBodyTxt.text =
                $"本趟捕捞：{haul.CaughtCount} 条鲜鱼  →  切出 {haul.TotalPortions} 份刺身{extra}\n" +
                $"<color=#C96A08>今晚开店预计营收：约 {haul.EstimatedGold:N0} 金币！</color>{note}";
            if (_haulCtaTxt != null)
                _haulCtaTxt.text = _app.Progress.Phase == DayPhase.Evening ? "去开寿司店卖鱼赚钱！" : "收进鱼仓，继续出海！";
            if (_hudLayer != null) _hudLayer.SetActive(false);
            _haulModal.SetActive(true);
        }

        void OnCommissionStripClicked()
        {
            var p = _app.Progress;
            if (p.CanClaimCommission())
            {
                int reward = p.ClaimCurrentCommission();
                AudioManager.Instance?.PlayCoinCombo();
                VfxOverlay.Instance?.SpawnFlyingCoins(new Vector2(0f, -540f), new Vector2(-120f, 840f), 7);
                _app.Save();
                Refresh();
                UiKit.SpawnFloatingToast($"委托达成！领取赏金 +{reward} 金币！", new Vector2(0f, 140f), new Color(1f, 0.92f, 0.44f), 34);
            }
            else if (p.GetPendingFarmFishCount(DateTimeOffset.UtcNow.ToUnixTimeSeconds()) > 0 && p.TutorialCompleted)
            {
                OpenPhoneModal(PhoneTab.Marinca);
            }
            else
            {
                OpenPhoneModal(PhoneTab.Cooksta);
            }
        }

        void OnMainCtaClicked()
        {
            if (_app.Progress.Phase == DayPhase.Evening) _app.StartSushiNight();
            else _app.StartDiveSession();
        }

        void ClearModal(string title, string bannerPath, bool showPhoneTabs = false, float cardMinY = 0.100f, float cardMaxY = 0.870f)
        {
            if (_haulModal != null) _haulModal.SetActive(false);
            for (int i = 0; i < _modalItems.Count; i++)
                if (_modalItems[i] != null) Destroy(_modalItems[i]);
            _modalItems.Clear();
            if (_modalCardRt != null) _modalCardRt.SetAnchors(0.055f, cardMinY, 0.945f, cardMaxY);
            _modalTitle.text = title;
            if (_modalBannerImg != null) _modalBannerImg.sprite = UiKit.LoadArtSprite(bannerPath);
            if (_phoneTabBarObj != null) _phoneTabBarObj.SetActive(showPhoneTabs);
            if (_scrollWellRt != null)
                _scrollWellRt.SetAnchors(0.045f, 0.040f, 0.955f, showPhoneTabs ? 0.832f : 0.905f);
            _modalBackdrop.SetActive(true);
            if (_hudLayer != null) _hudLayer.SetActive(false);
            PlatformService.SetNativeAuthOverlayVisible(false);
        }

        void CloseModal()
        {
            _modalBackdrop.SetActive(false);
            if (_haulModal != null) _haulModal.SetActive(false);
            if (_hudLayer != null) _hudLayer.SetActive(true);
            PlatformService.SetNativeAuthOverlayVisible(true);
        }

        // ==================== 蓝洞 iDiver 智能手机四合一弹窗 ====================
        public void OpenPhoneModal(PhoneTab tab)
        {
            _currentPhoneTab = tab;
            string title = tab == PhoneTab.Weapons ? "深海手机 · 武器工坊"
                         : tab == PhoneTab.Gear ? "深海手机 · 潜水装备"
                         : tab == PhoneTab.Marinca ? $"深海手机 · 鱼塘图鉴（{_app.Progress.DiscoveredSpeciesCount()}/{GameDefs.FishCatalog.Length}）"
                         : "深海手机 · 热搜动态";
            string banner = tab == PhoneTab.Cooksta ? "UI/ui_banner_warm" : "UI/ui_banner_ocean";
            float minY = tab == PhoneTab.Weapons ? 0.195f : (tab == PhoneTab.Gear ? 0.155f : 0.100f);
            float maxY = tab == PhoneTab.Weapons ? 0.815f : (tab == PhoneTab.Gear ? 0.855f : 0.875f);
            ClearModal(title, banner, showPhoneTabs: true, cardMinY: minY, cardMaxY: maxY);

            for (int i = 0; i < 4; i++)
            {
                bool active = i == (int)tab;
                if (_phoneTabBgs[i] != null)
                    _phoneTabBgs[i].sprite = UiKit.LoadArtSprite(active ? "UI/ui_btn_ocean" : "UI/Studio/Ad/ui_btn_soft_cream");
                if (_phoneTabLabels[i] != null)
                    _phoneTabLabels[i].color = active ? Color.white : UiKit.InkDark;
            }

            switch (tab)
            {
                case PhoneTab.Weapons: PopulateWeaponWorkshop(); break;
                case PhoneTab.Gear: PopulateGearUpgrade(); break;
                case PhoneTab.Marinca: PopulateMarinca(); break;
                case PhoneTab.Cooksta: PopulateCookstaFeed(); break;
            }
        }

        void PopulateWeaponWorkshop()
        {
            var p = _app.Progress;
            var tipCard = MakeRowCard(144f, "UI/ui_card_gold");
            var ic = UiKit.CreateImage("PIc", tipCard.transform, UiKit.LoadArtSprite("UI/Icons/icon_phone_idiver"));
            ic.rectTransform.SetAnchors(0.03f, 0.14f, 0.18f, 0.86f);
            string eqName = p.EquippedLoadoutWeapon == SecondaryWeaponKind.None
                ? "未装配（海里可拾临时箱）"
                : GameDefs.GetSecondaryWeaponName(p.EquippedLoadoutWeapon) + "（满弹入海）";
            UiKit.CreateText("Eq1", tipCard.transform, $"出海副武：{eqName}", 28, UiKit.InkDark, TextAnchor.MiddleLeft, true, false)
                .rectTransform.SetAnchors(0.20f, 0.52f, 0.96f, 0.90f);
            UiKit.CreateText("Eq2", tipCard.transform, $"海底调味料：{p.SeasoningStock} 瓶 · 晚市入菜 +12%/瓶",
                UiKit.FontMin, UiKit.InkCaramel, TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.20f, 0.12f, 0.96f, 0.50f);

            SecondaryWeaponKind[] weapons = { SecondaryWeaponKind.NetGun, SecondaryWeaponKind.TranqRifle, SecondaryWeaponKind.ShockHarpoon };
            string[] wIcons = { "UI/Icons/icon_gun_net", "UI/Icons/icon_gun_tranq", "UI/Icons/icon_gun_shock" };

            for (int i = 0; i < weapons.Length; i++)
            {
                var wk = weapons[i];
                bool crafted = p.IsWeaponCrafted(wk);
                bool equipped = p.EquippedLoadoutWeapon == wk;
                int cost = GameDefs.GetWeaponCraftCost(wk);
                bool canCraft = !crafted && p.Gold >= cost;

                var row = MakeRowCard(182f, equipped ? "UI/ui_card_gold" : "UI/ui_card_cream");
                var wic = UiKit.CreateImage("WIc", row.transform, UiKit.LoadArtSprite(wIcons[i]));
                wic.rectTransform.SetAnchors(0.03f, 0.14f, 0.21f, 0.86f);

                string tag = equipped ? "  [已装配]" : (crafted ? "  [已拥有]" : "");
                UiKit.CreateText("WN", row.transform, $"{GameDefs.GetSecondaryWeaponName(wk)}{tag}", 30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false)
                    .rectTransform.SetAnchors(0.23f, 0.58f, 0.68f, 0.92f);
                UiKit.CreateText("WD", row.transform, GameDefs.GetSecondaryWeaponDesc(wk), UiKit.FontMin, UiKit.InkSub, TextAnchor.UpperLeft, false, false)
                    .rectTransform.SetAnchors(0.23f, 0.08f, 0.68f, 0.56f);

                if (equipped)
                {
                    var eqBtn = UiKit.CreateSkinButton("Eq", row.transform, "UI/ui_btn_jade", "出战中", Color.white, 26, null, null, true, true);
                    eqBtn.interactable = false;
                    eqBtn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.18f, 0.96f, 0.82f);
                }
                else if (crafted)
                {
                    var eqBtn = UiKit.CreateSkinButton("Equip", row.transform, "UI/ui_btn_ocean", "装配出海", Color.white, 26, () =>
                    {
                        p.CraftOrEquipWeapon(wk);
                        AudioManager.Instance?.Play("sfx_upgrade_levelup", 0.88f);
                        _app.Save();
                        Refresh();
                        OpenPhoneModal(PhoneTab.Weapons);
                        UiKit.SpawnFloatingToast($"已装配 {GameDefs.GetSecondaryWeaponName(wk)}！", new Vector2(0, 120), new Color(0.65f, 1f, 0.88f), 32);
                    }, null, true, true);
                    eqBtn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.18f, 0.96f, 0.82f);
                }
                else
                {
                    var craftBtn = UiKit.CreatePriceButton("Craft", row.transform, "锻造", cost, canCraft, () =>
                    {
                        if (!p.CraftOrEquipWeapon(wk))
                        {
                            UiKit.SpawnFloatingToast($"还差 {Math.Max(0, cost - p.Gold)} 金币即可永久锻造！", Vector2.zero, new Color(1f, 0.82f, 0.42f), 30);
                            return;
                        }
                        AudioManager.Instance?.Play("sfx_fanfare", 0.90f);
                        VfxOverlay.Instance?.SpawnUpgradeCelebration(new Vector2(0f, 120f));
                        _app.Save();
                        Refresh();
                        OpenPhoneModal(PhoneTab.Weapons);
                        UiKit.SpawnFloatingToast($"永久锻造并装配 {GameDefs.GetSecondaryWeaponName(wk)}！", new Vector2(0, 120), new Color(1f, 0.92f, 0.44f), 34);
                    }, "UI/ui_btn_amber", "已拥有");
                    craftBtn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.16f, 0.96f, 0.84f);
                }
            }
        }

        void PopulateGearUpgrade()
        {
            var p = _app.Progress;
            GearKind[] kinds = { GearKind.OxygenTank, GearKind.DivingSuit, GearKind.CargoBox, GearKind.Harpoon };
            string[] icons = { "UI/Icons/icon_dock_gear", "UI/Icons/icon_fin_boost", "UI/Icons/icon_crate_fish", "UI/Icons/icon_harpoon_gold" };

            for (int i = 0; i < kinds.Length; i++)
            {
                var k = kinds[i];
                int lv = p.GetGearLevel(k);
                int cost = GameDefs.GetGearUpgradeCost(k, lv);
                bool canBuy = cost > 0 && p.Gold >= cost;
                var row = MakeRowCard(158f, canBuy ? "UI/ui_card_gold" : "UI/ui_card_cream");

                var ic = UiKit.CreateImage("Ic", row.transform, UiKit.LoadArtSprite(icons[i]));
                ic.rectTransform.SetAnchors(0.03f, 0.14f, 0.21f, 0.86f);

                UiKit.CreateText("Name", row.transform, $"{GameDefs.GetGearTitle(k)}  Lv.{lv}/{GameDefs.MaxGearLevel}",
                    30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.22f, 0.52f, 0.68f, 0.92f);
                string curShort = FormatCompactGearStat(k, lv);
                string nextStat = lv < GameDefs.MaxGearLevel ? $" → {FormatCompactGearStat(k, lv + 1)}" : "（已满级）";
                UiKit.CreateText("Stat", row.transform, curShort + nextStat,
                    UiKit.FontMin, UiKit.InkCaramel, TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.22f, 0.12f, 0.68f, 0.50f);

                var btn = UiKit.CreatePriceButton("Up", row.transform, "升级", cost, canBuy, () =>
                {
                    if (cost <= 0 || p.Gold < cost)
                    {
                        UiKit.SpawnFloatingToast($"还差 {Math.Max(0, cost - p.Gold)} 金币，开店捕鱼即可升级！", Vector2.zero, new Color(1f, 0.82f, 0.42f), 30);
                        return;
                    }
                    p.Gold -= cost;
                    p.SetGearLevel(k, lv + 1);
                    if (!p.TutorialCompleted)
                    {
                        p.TutorialStep = 5;
                        p.TutorialCompleted = true;
                    }
                    AudioManager.Instance?.Play("sfx_upgrade_levelup", 0.92f);
                    VfxOverlay.Instance?.SpawnUpgradeCelebration(new Vector2(0f, 120f));
                    _app.Save();
                    Refresh();
                    OpenPhoneModal(PhoneTab.Gear);
                    UiKit.SpawnFloatingToast($"{GameDefs.GetGearTitle(k)} 升至 Lv.{lv + 1}！", new Vector2(0, 120), new Color(0.55f, 1f, 0.74f), 34);
                }, "UI/ui_btn_jade", "已满级");
                btn.GetComponent<RectTransform>().SetAnchors(0.69f, 0.14f, 0.96f, 0.86f);
            }

            int srvCost = GameDefs.GetPermanentServerCost(p.PermanentServers);
            bool canHire = srvCost > 0 && p.Gold >= srvCost;
            var srvRow = MakeRowCard(158f, canHire ? "UI/ui_card_gold" : "UI/ui_card_cream");
            var srvIc = UiKit.CreateImage("SIc", srvRow.transform, UiKit.LoadArtSprite("UI/Icons/icon_serve_tray"));
            srvIc.rectTransform.SetAnchors(0.03f, 0.14f, 0.21f, 0.86f);
            UiKit.CreateText("SName", srvRow.transform, $"{GameDefs.GetPermanentServerTitle(p.PermanentServers)}（{p.PermanentServers}/2）",
                30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.23f, 0.52f, 0.68f, 0.92f);
            string srvDesc = p.PermanentServers == 0
                ? "擦桌/磨芥末/救茶 · 专注端菜"
                : "全自动端菜、倒绿茶、磨芥末与擦桌";
            UiKit.CreateText("SDesc", srvRow.transform, srvDesc,
                UiKit.FontMin, UiKit.InkSub, TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.23f, 0.10f, 0.68f, 0.52f);
            var srvBtn = UiKit.CreatePriceButton("Hire", srvRow.transform, "雇佣", srvCost, canHire, () =>
            {
                if (srvCost <= 0 || p.Gold < srvCost)
                {
                    UiKit.SpawnFloatingToast($"还差 {Math.Max(0, srvCost - p.Gold)} 金币，开店大卖再来雇佣！", Vector2.zero, new Color(1f, 0.82f, 0.42f), 30);
                    return;
                }
                p.Gold -= srvCost;
                p.PermanentServers++;
                AudioManager.Instance?.Play("sfx_upgrade_levelup", 0.95f);
                VfxOverlay.Instance?.SpawnUpgradeCelebration(new Vector2(0f, 120f));
                _app.Save();
                Refresh();
                OpenPhoneModal(PhoneTab.Gear);
            }, "UI/ui_btn_amber", "已满编");
            srvBtn.GetComponent<RectTransform>().SetAnchors(0.69f, 0.14f, 0.96f, 0.86f);
        }

        void PopulateMarinca()
        {
            var p = _app.Progress;

            // === 离线海湾养鱼场（三星鲜鱼自动留种繁殖，离线/次日晨直接收鱼，强拉次留与复访！）===
            long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var breeders = p.GetFarmBreedingSpecies();
            int pendingFarm = p.GetPendingFarmFishCount(nowUnix);
            var farmCard = MakeRowCard(pendingFarm > 0 ? 186f : 148f, pendingFarm > 0 ? "UI/ui_card_gold" : "UI/ui_card_cream");
            var fIc = UiKit.CreateImage("FarmIc", farmCard.transform, UiKit.LoadArtSprite("UI/Icons/icon_crate_fish"));
            fIc.rectTransform.SetAnchors(0.03f, 0.14f, 0.20f, 0.86f);
            UiKit.CreateText("FT", farmCard.transform, $"海湾养鱼场（已育 {breeders.Count} 种三星鱼）",
                28, UiKit.InkDark, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.22f, 0.56f, 0.68f, 0.92f);
            string farmSub = pendingFarm > 0
                ? $"繁殖就绪 · 待收 {pendingFarm} 份三星鲜鱼！"
                : (breeders.Count == 0 ? "捕获任意 ★★★ 鲜鱼自动留种，离线产鱼！" : "三星鱼群繁殖中，每 15 分钟与次日晨产鱼！");
            UiKit.CreateText("FS", farmCard.transform, farmSub, UiKit.FontMin,
                pendingFarm > 0 ? UiKit.InkCaramel : UiKit.InkSub, TextAnchor.UpperLeft, false, false)
                .rectTransform.SetAnchors(0.22f, 0.08f, 0.68f, 0.54f);
            if (pendingFarm > 0)
            {
                var hBtn = UiKit.CreateSkinButton("Harvest", farmCard.transform, "UI/ui_btn_jade", $"收鱼 +{pendingFarm}", Color.white, 26, () =>
                {
                    int got = p.HarvestFishFarm(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), 1, out string desc);
                    if (got > 0)
                    {
                        AudioManager.Instance?.PlayCoinCombo();
                        _app.Save();
                        Refresh();
                        OpenPhoneModal(PhoneTab.Marinca);
                        UiKit.SpawnFloatingToast(desc, new Vector2(0, 120), new Color(0.60f, 1f, 0.82f), 32);
                    }
                }, null, true, true);
                hBtn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.52f, 0.96f, 0.90f);

                var hAdBtn = UiKit.CreateAdButton("Harvest2x", farmCard.transform, "双倍收鱼", true, 26, () =>
                {
                    _app.RequestRewardedAd("hub_farm_double_harvest", $"海湾鱼塘双倍丰收：直接带走 {pendingFarm * 2} 份三星鲜鱼！", () =>
                    {
                        int got = p.HarvestFishFarm(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), 2, out string desc);
                        if (got > 0)
                        {
                            VfxOverlay.Instance?.SpawnUpgradeCelebration(Vector2.zero);
                            _app.Save();
                            Refresh();
                            OpenPhoneModal(PhoneTab.Marinca);
                            UiKit.SpawnFloatingToast("双倍丰收！" + desc, new Vector2(0, 120), new Color(1f, 0.92f, 0.44f), 34);
                        }
                    });
                });
                hAdBtn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.08f, 0.96f, 0.46f);
            }
            else
            {
                var idleTag = UiKit.CreateSkinButton("FarmState", farmCard.transform, "UI/Studio/Ad/ui_btn_soft_cream",
                    breeders.Count > 0 ? "繁殖中" : "待留种", UiKit.InkSub, 26, null, null, true, false);
                idleTag.interactable = false;
                idleTag.GetComponent<RectTransform>().SetAnchors(0.70f, 0.20f, 0.96f, 0.80f);
            }

            for (int i = 0; i < GameDefs.FishCatalog.Length; i++)
            {
                var def = GameDefs.FishCatalog[i];
                var st = p.GetOrCreateStock(def.Id);
                bool seen = st.TotalCaught > 0;
                var row = MakeRowCard(164f, def.IsBoss ? "UI/ui_card_gold" : "UI/ui_card_cream");

                var icon = UiKit.CreateImage("Icon", row.transform, UiKit.LoadArtSprite("Sprites/" + def.SpriteName),
                    seen ? Color.white : new Color(0.25f, 0.30f, 0.36f, 0.72f));
                icon.rectTransform.SetAnchors(0.02f, 0.12f, 0.24f, 0.88f);

                string starStr = seen ? new string('★', Math.Max(1, st.BestStars)) : "未捕获";
                UiKit.CreateText("Name", row.transform, $"{def.Name}  <color=#C97A10>{starStr}</color>",
                    30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.26f, 0.56f, 0.96f, 0.92f);
                UiKit.CreateText("Meta", row.transform, $"水深 {def.MinDepth:F0}-{def.MaxDepth:F0}m · {def.DishName} {GameDefs.GetDishPrice(def, st.DishLevel)}金 · 存 {st.Count}",
                    UiKit.FontMin, UiKit.InkCaramel, TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.26f, 0.12f, 0.96f, 0.54f);
            }
        }

        void PopulateCookstaFeed()
        {
            var p = _app.Progress;
            var head = MakeRowCard(168f, "UI/ui_card_gold");
            var ic = UiKit.CreateImage("CIc", head.transform, UiKit.LoadArtSprite("UI/Icons/icon_heart_star"));
            ic.rectTransform.SetAnchors(0.03f, 0.14f, 0.21f, 0.86f);
            UiKit.CreateText("Rank", head.transform, $"{p.CookstaRankName()} · {p.CookstaLikes} 赞（★{p.CookstaRankStars()}）",
                30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.23f, 0.54f, 0.96f, 0.92f);
            UiKit.CreateText("Party", head.transform, $"今日主题夜：{GameDefs.GetPartyName(p.Day)}",
                UiKit.FontMin, UiKit.InkCaramel, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.23f, 0.12f, 0.96f, 0.52f);

            var comm = GameDefs.GetCommission(p.CommissionIndex);
            if (comm != null)
            {
                var cRow = MakeRowCard(154f, p.CanClaimCommission() ? "UI/ui_card_gold" : "UI/ui_card_cream");
                UiKit.CreateText("CT", cRow.transform, $"当前委托：{comm.Title}（+{comm.RewardGold}金）",
                    28, UiKit.InkDark, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.04f, 0.52f, 0.68f, 0.92f);
                UiKit.CreateText("CG", cRow.transform, $"{comm.GoalText} · 进度 {p.CommissionProgress}/{comm.TargetCount}",
                    UiKit.FontMin, UiKit.InkSub, TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.04f, 0.10f, 0.68f, 0.50f);
                bool ready = p.CanClaimCommission();
                var cBtn = UiKit.CreateSkinButton("CClaim", cRow.transform, ready ? "UI/ui_btn_jade" : "UI/Studio/Ad/ui_btn_soft_cream",
                    ready ? "领取赏金" : "进行中", ready ? Color.white : UiKit.InkSub, 26, () =>
                    {
                        if (!ready) return;
                        int r = p.ClaimCurrentCommission();
                        AudioManager.Instance?.PlayCoinCombo();
                        _app.Save();
                        Refresh();
                        OpenPhoneModal(PhoneTab.Cooksta);
                        UiKit.SpawnFloatingToast($"委托赏金 +{r} 金币！", new Vector2(0, 120), new Color(1f, 0.92f, 0.44f), 34);
                    }, null, true, ready);
                cBtn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.18f, 0.96f, 0.82f);
            }

            if (p.CookstaFeed == null || p.CookstaFeed.Count == 0)
            {
                var empty = MakeRowCard(124f, "UI/ui_card_cream");
                UiKit.CreateText("Em", empty.transform, "开店售出鲜鱼寿司后，食客与美食评委的热搜点评会实时刷屏这里！",
                    UiKit.FontMin, UiKit.InkSub, TextAnchor.MiddleCenter, false, false).rectTransform.SetAnchors(0.05f, 0.10f, 0.95f, 0.90f);
            }
            else
            {
                for (int i = 0; i < Math.Min(6, p.CookstaFeed.Count); i++)
                {
                    var post = MakeRowCard(114f, "UI/ui_card_cream");
                    UiKit.CreateText("P" + i, post.transform, p.CookstaFeed[i], UiKit.FontMin, UiKit.InkDark,
                        TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.05f, 0.10f, 0.95f, 0.90f);
                }
            }
        }

        void OpenResourceGuideModal(bool isGold)
        {
            var p = _app.Progress;
            ClearModal(isGold ? "海岛金币来源" : "美食热搜口碑", "UI/ui_banner_warm", false, 0.200f, 0.810f);

            var head = MakeRowCard(172f, "UI/ui_card_gold");
            var ic = UiKit.CreateImage("Ic", head.transform, UiKit.LoadArtSprite(isGold ? "UI/Icons/icon_coin" : "UI/Icons/icon_heart_star"));
            ic.rectTransform.SetAnchors(0.04f, 0.14f, 0.24f, 0.86f);
            UiKit.CreateText("Name", head.transform, isGold ? $"当前持有：{p.Gold:N0} 金币" : $"热搜点赞：{p.CookstaLikes}（{p.CookstaRankName()}）",
                30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.26f, 0.50f, 0.96f, 0.90f);
            UiKit.CreateText("Use", head.transform, isGold ? "用途：锻造永久副武器、升级装备、菜品升星与雇佣帮手" : "用途：提升店铺星级、解锁更多高消费评委",
                UiKit.FontMin, UiKit.InkSub, TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.26f, 0.12f, 0.96f, 0.50f);

            AddGuideSourceRow("UI/Icons/icon_dock_sushi", "夜晚开店营业", "售卖高星鲜鱼料理赚取丰厚营收", "去开店", () => { CloseModal(); _app.StartSushiNight(); });
            AddGuideSourceRow("UI/Icons/icon_harpoon_gold", "白天潜海捕鱼", "深海抓大货、捞调味料与声纳珍珠", "去潜海", () => { CloseModal(); _app.StartDiveSession(); });
            AddGuideSourceRow("UI/Icons/icon_dock_supply", "每日海上补给", "漂流宝箱与累计观影里程碑领币", "去领取", () => OpenSupplyModal());
        }

        void AddGuideSourceRow(string iconPath, string title, string sub, string cta, Action go)
        {
            var row = MakeRowCard(148f, "UI/ui_card_cream");
            var ic = UiKit.CreateImage("Ic", row.transform, UiKit.LoadArtSprite(iconPath));
            ic.rectTransform.SetAnchors(0.03f, 0.14f, 0.20f, 0.86f);
            UiKit.CreateText("T", row.transform, title, 29, UiKit.InkDark, TextAnchor.MiddleLeft, true, false)
                .rectTransform.SetAnchors(0.22f, 0.50f, 0.68f, 0.90f);
            UiKit.CreateText("S", row.transform, sub, UiKit.FontMin, UiKit.InkSub, TextAnchor.MiddleLeft, false, false)
                .rectTransform.SetAnchors(0.22f, 0.10f, 0.68f, 0.50f);
            var btn = UiKit.CreateSkinButton("Go", row.transform, "UI/ui_btn_ocean", cta, Color.white, 28, go, null, true, true);
            btn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.18f, 0.96f, 0.82f);
        }

        void OpenSupplyModal()
        {
            var p = _app.Progress;
            ClearModal($"海 上 补 给（今日 {p.AdsWatchedToday} 次）", "UI/ui_banner_warm", false, 0.195f, 0.815f);

            var drift = MakeRowCard(172f, "UI/ui_card_gold");
            var ic = UiKit.CreateImage("ChestIc", drift.transform, UiKit.LoadArtSprite("UI/Icons/icon_dock_supply"));
            ic.rectTransform.SetAnchors(0.03f, 0.14f, 0.22f, 0.86f);
            UiKit.CreateText("D1", drift.transform, "神秘漂流补给箱", 30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false)
                .rectTransform.SetAnchors(0.24f, 0.54f, 0.65f, 0.92f);
            UiKit.CreateText("D2", drift.transform, "+260 金币 · 红鲷鱼 ×2", UiKit.FontMin, UiKit.InkCaramel, TextAnchor.MiddleLeft, true, false)
                .rectTransform.SetAnchors(0.24f, 0.12f, 0.65f, 0.52f);
            var dBtn = UiKit.CreateAdButton("GetDrift", drift.transform, "免费领取", false, 26, () =>
            {
                _app.RequestRewardedAd("hub_drift_supply", "海上漂流箱：+260 金币 + 2 条新鲜红鲷鱼", () =>
                {
                    p.Gold += 260;
                    var st = p.GetOrCreateStock("snapper");
                    st.Count += 2;
                    st.TotalCaught += 2;
                    if (st.BestStars < 2) st.BestStars = 2;
                    VfxOverlay.Instance?.SpawnFlyingCoins(Vector2.zero, new Vector2(-120f, 840f), 6);
                    _app.Save();
                    Refresh();
                    OpenSupplyModal();
                    UiKit.SpawnFloatingToast("获得 +260 金币 & 红鲷鱼 ×2！", new Vector2(0, 120), new Color(1f, 0.92f, 0.44f), 34);
                });
            });
            dBtn.GetComponent<RectTransform>().SetAnchors(0.66f, 0.18f, 0.96f, 0.82f);

            for (int i = 0; i < GameDefs.AdMilestones.Length; i++)
            {
                int idx = i;
                int req = GameDefs.AdMilestones[idx];
                int reward = GameDefs.AdMilestoneRewards[idx];
                bool claimed = (p.ClaimedMilestoneMask & (1 << idx)) != 0;
                bool ready = !claimed && p.AdsWatchedToday >= req;

                var row = MakeRowCard(146f, ready ? "UI/ui_card_gold" : "UI/ui_card_cream");
                var coinIc = UiKit.CreateImage("C", row.transform, UiKit.LoadArtSprite("UI/Icons/icon_coin"));
                coinIc.rectTransform.SetAnchors(0.03f, 0.18f, 0.18f, 0.82f);
                UiKit.CreateText("M1", row.transform, $"累计补给 {req} 次宝箱（+{reward} 金）",
                    28, UiKit.InkDark, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.20f, 0.50f, 0.68f, 0.92f);
                UiKit.CreateText("M2", row.transform, $"今日进度：{Math.Min(p.AdsWatchedToday, req)}/{req}",
                    UiKit.FontMin, UiKit.InkSub, TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.20f, 0.10f, 0.68f, 0.50f);

                string btnTxt = claimed ? "已领取" : (ready ? "立即领取" : "未达标");
                string skin = ready ? "UI/ui_btn_jade" : "UI/Studio/Ad/ui_btn_soft_cream";
                var btn = UiKit.CreateSkinButton("Claim", row.transform, skin, btnTxt,
                    ready ? Color.white : UiKit.InkSub, UiKit.FontMin, () =>
                    {
                        if (!ready) return;
                        p.ClaimedMilestoneMask |= (1 << idx);
                        p.Gold += reward;
                        AudioManager.Instance?.PlayCoinCombo();
                        VfxOverlay.Instance?.SpawnFlyingCoins(Vector2.zero, new Vector2(-120f, 840f), 6);
                        _app.Save();
                        Refresh();
                        OpenSupplyModal();
                        UiKit.SpawnFloatingToast($"领取宝箱奖励 +{reward} 金币！", new Vector2(0, 120), new Color(1f, 0.92f, 0.45f), 34);
                    }, null, true, ready);
                btn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.18f, 0.96f, 0.82f);
            }
        }

        /// <summary>纯净四区个人中心（严格遵守 avatar-profile-hub-standard：零云同步钮、零 Debug/GM 外露）。</summary>
        void OpenProfileModal()
        {
            ClearModal("个 人 中 心", "UI/ui_banner_ocean", false, 0.215f, 0.800f);
            var p = _app.Progress;

            var card = MakeRowCard(284f, "UI/ui_dive_housing");
            var avFace = UiKit.CreateImage("Av", card.transform, UiKit.LoadArtSprite("UI/Icons/icon_avatar_ahai"));
            avFace.rectTransform.SetAnchors(0.04f, 0.44f, 0.24f, 0.90f);
            var avRing = UiKit.CreateImage("Ring", card.transform, UiKit.LoadArtSprite("UI/ui_avatar_ring"));
            avRing.rectTransform.SetAnchors(0.03f, 0.42f, 0.25f, 0.92f);

            UiKit.CreateText("Name", card.transform, "阿海大叔", 34, Color.white, TextAnchor.MiddleLeft, true, true)
                .rectTransform.SetAnchors(0.27f, 0.66f, 0.68f, 0.92f);
            UiKit.CreateText("Pid", card.transform, $"玩家 ID：{PlatformService.ShortPlayerId}", UiKit.FontMin,
                new Color(0.76f, 0.92f, 1f), TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.27f, 0.42f, 0.68f, 0.66f);

            var copyBtn = UiKit.CreateSkinButton("CopyId", card.transform, "UI/ui_btn_amber", "复制ID", Color.white, 26, () =>
            {
                PlatformService.CopyToClipboard(PlatformService.ShortPlayerId,
                    () => UiKit.SpawnFloatingToast("已复制玩家 ID", Vector2.zero, new Color(0.65f, 1f, 0.80f), 32));
            }, null, true, true);
            copyBtn.GetComponent<RectTransform>().SetAnchors(0.71f, 0.50f, 0.96f, 0.86f);

            AddProfileStatCell(card.transform, 0, "出海天数", $"第 {p.Day} 天");
            AddProfileStatCell(card.transform, 1, "已获图鉴", $"{p.DiscoveredSpeciesCount()}/{GameDefs.FishCatalog.Length}");
            AddProfileStatCell(card.transform, 2, "店铺星级", $"{p.CookstaRankStars()}★");

            var audioCard = MakeRowCard(254f, "UI/ui_card_cream");
            UiKit.CreateText("AH", audioCard.transform, "声音、触感与操作偏好", 28, UiKit.InkDark, TextAnchor.MiddleLeft, true, false)
                .rectTransform.SetAnchors(0.04f, 0.72f, 0.96f, 0.94f);

            var bgmBtn = UiKit.CreateSkinButton("Bgm", audioCard.transform, p.BgmMuted ? "UI/Studio/Ad/ui_btn_soft_cream" : "UI/ui_btn_jade",
                p.BgmMuted ? "音乐：关" : "音乐：开", p.BgmMuted ? UiKit.InkSub : Color.white, 26, () =>
                {
                    p.BgmMuted = !p.BgmMuted;
                    AudioManager.Instance?.SetBgmMuted(p.BgmMuted);
                    _app.Save();
                    OpenProfileModal();
                }, null, true, !p.BgmMuted);
            bgmBtn.GetComponent<RectTransform>().SetAnchors(0.04f, 0.40f, 0.485f, 0.68f);

            var sfxBtn = UiKit.CreateSkinButton("Sfx", audioCard.transform, p.SfxMuted ? "UI/Studio/Ad/ui_btn_soft_cream" : "UI/ui_btn_ocean",
                p.SfxMuted ? "音效：关" : "音效：开", p.SfxMuted ? UiKit.InkSub : Color.white, 26, () =>
                {
                    p.SfxMuted = !p.SfxMuted;
                    AudioManager.Instance?.SetSfxMuted(p.SfxMuted);
                    _app.Save();
                    OpenProfileModal();
                }, null, true, !p.SfxMuted);
            sfxBtn.GetComponent<RectTransform>().SetAnchors(0.515f, 0.40f, 0.96f, 0.68f);

            bool hap = PlatformService.HapticEnabled;
            var hapBtn = UiKit.CreateSkinButton("Hap", audioCard.transform, hap ? "UI/ui_btn_amber" : "UI/Studio/Ad/ui_btn_soft_cream",
                hap ? "震动：开" : "震动：关", hap ? Color.white : UiKit.InkSub, 26, () =>
                {
                    PlatformService.SetHapticEnabled(!hap);
                    OpenProfileModal();
                }, null, true, hap);
            hapBtn.GetComponent<RectTransform>().SetAnchors(0.04f, 0.08f, 0.485f, 0.36f);

            bool autoFire = p.AutoAimFireEnabled;
            var autoBtn = UiKit.CreateSkinButton("AutoFire", audioCard.transform, autoFire ? "UI/ui_btn_jade" : "UI/Studio/Ad/ui_btn_soft_cream",
                autoFire ? "辅助锁射：开" : "辅助锁射：关", autoFire ? Color.white : UiKit.InkSub, 26, () =>
                {
                    p.AutoAimFireEnabled = !p.AutoAimFireEnabled;
                    _app.Save();
                    OpenProfileModal();
                }, null, true, autoFire);
            autoBtn.GetComponent<RectTransform>().SetAnchors(0.515f, 0.08f, 0.96f, 0.36f);

            var socialRow = MakeRowCard(136f, "UI/ui_card_cream");
            var shareBtn = UiKit.CreateSkinButton("Share", socialRow.transform, "UI/ui_btn_jade", "分享给好友", Color.white, 28,
                () => PlatformService.ShareToFriend(), null, true, true);
            shareBtn.GetComponent<RectTransform>().SetAnchors(0.04f, 0.16f, 0.49f, 0.84f);

            var privBtn = UiKit.CreateSkinButton("Privacy", socialRow.transform, "UI/ui_btn_ocean", "隐私保护指引", Color.white, 28,
                () => PlatformService.OpenPrivacyContract(), null, true, true);
            privBtn.GetComponent<RectTransform>().SetAnchors(0.51f, 0.16f, 0.96f, 0.84f);

            // Zone 4: 整行纯净动态版本号（静默绑定 FiveTapTrigger → PublishDiagnosticDialog，零外露 Debug/GM！）
            var verRow = MakeRowCard(92f, "UI/ui_card_inset");
            var verBtn = verRow.gameObject.AddComponent<Button>();
            verBtn.targetGraphic = verRow;
            verBtn.onClick.AddListener(OnVersionSilentTap);
            UiKit.CreateText("Ver", verRow.transform, $"《{CloudConfig.GameName}》 {AppVersionInfo.Display}  ·  {CloudConfig.CopyrightHolder}",
                UiKit.FontMin, UiKit.InkSub, TextAnchor.MiddleCenter, false, false).rectTransform.SetAnchors(0.04f, 0.08f, 0.96f, 0.92f);
        }

        void AddProfileStatCell(Transform parent, int idx, string title, string value)
        {
            float w = 0.295f;
            float x0 = 0.04f + idx * 0.312f;
            var box = UiKit.CreatePanel("Stat_" + idx, parent, new Color(0.05f, 0.13f, 0.22f, 0.72f), true);
            box.raycastTarget = false;
            box.rectTransform.SetAnchors(x0, 0.08f, x0 + w, 0.36f);
            UiKit.CreateText("V", box.transform, value, 28, new Color(1f, 0.90f, 0.44f), TextAnchor.MiddleCenter, true, false)
                .rectTransform.SetAnchors(0.04f, 0.44f, 0.96f, 0.94f);
            UiKit.CreateText("K", box.transform, title, UiKit.FontMin, new Color(0.80f, 0.90f, 0.96f), TextAnchor.MiddleCenter, false, false)
                .rectTransform.SetAnchors(0.04f, 0.04f, 0.96f, 0.48f);
        }

        void OnVersionSilentTap()
        {
            if (!_verFiveTap.RecordTap()) return;
            PublishDiagnosticDialog.Show(new PublishDiagnosticOptions
            {
                GameName = CloudConfig.GameName,
                PlayerId = PlatformService.ShortPlayerId,
                CloudSyncStatus = PlatformService.CloudSyncSummary,
                ExtraInfo = $"GM权限：{(PlatformService.GmAllowed ? "已授权" : "普通模式")}  ·  活服：{PlatformService.LiveOps.ConfigVersion}",
                Font = UiKit.FontBold,
                ParentRoot = PortraitViewport.FloatLayer,
                RequestClaimCodeAsync = PlatformService.RequestClaimCodeAsync,
                OnToast = msg => UiKit.SpawnFloatingToast(msg, Vector2.zero, new Color(0.78f, 0.96f, 1f), 28),
            }, PortraitViewport.FloatLayer);
        }

        public async void TriggerGmWipeSave()
        {
            if (!PlatformService.GmAllowed) return;
            var res = await PlatformService.ExecuteGmWipeSaveAsync(
                () => _app.ResetFreshProgress(),
                () => _app.ShowBoatHub());
            UiKit.SpawnFloatingToast(res.Ok ? "GM 清档完成！" : ("清档提示：" + res.Error), Vector2.zero, new Color(1f, 0.88f, 0.42f), 28);
        }

        static string FormatCompactGearStat(GearKind kind, int level)
        {
            switch (kind)
            {
                case GearKind.OxygenTank: return $"氧气 {GameDefs.GetMaxOxygen(level):F0}";
                case GearKind.DivingSuit: return $"水深 {GameDefs.GetSafeDepth(level):F0}m";
                case GearKind.CargoBox:   return $"货箱 {GameDefs.GetMaxCargoKg(level):F1}kg";
                default:                  return $"威力 {GameDefs.GetHarpoonDamage(level)}";
            }
        }

        Image MakeRowCard(float height, string skinPath)
        {
            var img = UiKit.CreateSkinPanel("Row", _modalContent, skinPath, Color.white, true);
            img.rectTransform.sizeDelta = new Vector2(0f, height);
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            _modalItems.Add(img.gameObject);
            return img;
        }
    }
}
