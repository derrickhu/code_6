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
    /// 渔船海湾旗舰主城（100% 遵守工作室 flagship-home-lobby-standard & avatar-profile-hub-standard）：
    /// - L3 顶栏：纯净头像个人中心一体枢纽（零齿轮、零底栏设置、零 Debug/GM 外露）+ 雕金资源胶囊；
    /// - L2 中景：全幅通透吉卜力海湾舞台 + 多帧浮动踢水阿海 + 左右对称无框 3D 精雕大图标；
    /// - L1 底部黄金拇指区：Day-1 新手引导丝带（首日完成后自动隐退）+ 单行状态丝带 + 超大呼吸主 CTA；
    /// - 个人中心底部版本号行静默挂载工作室 FiveTapTrigger → PublishDiagnosticDialog（含 6 位一次性认领码）。
    /// </summary>
    public sealed class BoatHubView : MonoBehaviour
    {
        BlueDiverApp _app;
        Image _bgImg;
        Image _tintOverlay;
        GameObject _hudLayer;
        RectTransform _diverRt;
        Image _diverImg;
        readonly Sprite[] _diverSwimFrames = new Sprite[4];
        readonly List<RectTransform> _harborFx = new List<RectTransform>();
        readonly List<Vector2> _harborFxOrigin = new List<Vector2>();

        Text _avatarDayTxt;
        Text _goldTxt;
        Text _likesTxt;
        Text _statusRibbonTxt;
        GameObject _ftueBannerObj;
        Text _ftueBannerTxt;

        RectTransform _ctaRt;
        Image _ctaBgImg;
        Image _ctaIconImg;
        Text _ctaLabel;
        GameObject _earlySushiWingObj;

        GameObject _modalBackdrop;
        Image _modalBannerImg;
        Text _modalTitle;
        RectTransform _modalContent;
        readonly List<GameObject> _modalItems = new List<GameObject>();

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

            _bgImg = UiKit.CreateImage("BoatBg", root, UiKit.LoadArtSprite("Bg/bg_boat_hub"));
            UiKit.Stretch(_bgImg.rectTransform);
            _bgImg.preserveAspect = false;

            _tintOverlay = UiKit.CreatePanel("TimeTint", root, new Color(0f, 0f, 0f, 0f), false);
            UiKit.Stretch(_tintOverlay.rectTransform);
            _tintOverlay.raycastTarget = false;

            // 吉卜力晴朗海湾大气纵深 + 动态海面波光与微风流云（赋予主城活体生机 + 强化冷背景/暖前景反差）
            var skyDepth = UiKit.CreatePanel("SkyDepthVeil", root, new Color(0.06f, 0.18f, 0.30f, 0.18f), false);
            skyDepth.raycastTarget = false;
            skyDepth.rectTransform.SetAnchors(0f, 0.56f, 1f, 0.88f);

            var cloudSp = UiKit.LoadArtSprite("Vfx/fx_steam") ?? UiKit.SoftAuraSprite;
            var glintSp = UiKit.LoadArtSprite("Vfx/fx_starburst") ?? UiKit.SoftAuraSprite;
            var bubbleSp = UiKit.LoadArtSprite("Vfx/fx_bubble_glow") ?? UiKit.SoftAuraSprite;
            for (int i = 0; i < 10; i++)
            {
                bool isCloud = i < 4;
                bool isGlint = i >= 4 && i < 8;
                var fx = UiKit.CreateImage("BayFx_" + i, root, isCloud ? cloudSp : (isGlint ? glintSp : bubbleSp),
                    isCloud ? new Color(1f, 0.99f, 0.96f, 0.56f) : (isGlint ? new Color(1f, 0.96f, 0.68f, 0.84f) : new Color(0.86f, 0.99f, 1f, 0.72f)));
                fx.raycastTarget = false;
                var frt = fx.rectTransform;
                frt.anchorMin = new Vector2(0.5f, 0.5f);
                frt.anchorMax = new Vector2(0.5f, 0.5f);
                frt.sizeDelta = isCloud ? new Vector2(320f + i * 35f, 130f) : (isGlint ? new Vector2(126f + (i - 4) * 18f, 64f) : new Vector2(68f, 68f));
                Vector2 orig = isCloud
                    ? new Vector2(-300f + i * 210f, 380f - (i % 2) * 120f)
                    : (isGlint ? new Vector2(-280f + (i - 4) * 185f, 20f + (i % 2) * 105f) : new Vector2(-140f + (i - 8) * 280f, -45f));
                frt.anchoredPosition = orig;
                _harborFx.Add(frt);
                _harborFxOrigin.Add(orig);
            }

            for (int i = 0; i < 4; i++)
                _diverSwimFrames[i] = UiKit.LoadArtSprite("Anim/diver_swim_frame" + i) ?? UiKit.LoadArtSprite("Sprites/diver_swim");

            _diverImg = UiKit.CreateImage("DiverHero", root, _diverSwimFrames[0]);
            _diverRt = _diverImg.rectTransform;
            _diverRt.SetAnchors(0.32f, 0.37f, 0.68f, 0.51f);
            _diverImg.raycastTarget = false;

            // 独立 HUD 容器：打开弹窗时整体隐退，杜绝底层按钮与文字在弹窗后方误触发或产生视觉干扰
            var hudRt = UiKit.CreateRect("HudLayer", root);
            UiKit.Stretch(hudRt);
            _hudLayer = hudRt.gameObject;

            // === L3 顶栏（严格避让微信右上角胶囊 x <= 0.725）===
            BuildAvatarHub(hudRt);

            _goldTxt = UiKit.CreateCurrencyPill("GoldPill", hudRt, "UI/Studio/Pills/pill_obsidian",
                "UI/Icons/icon_coin", "120", new Color(1f, 0.90f, 0.44f), () => OpenResourceGuideModal(true));
            _goldTxt.transform.parent.GetComponent<RectTransform>().SetAnchors(0.355f, 0.892f, 0.535f, 0.942f);

            _likesTxt = UiKit.CreateCurrencyPill("LikesPill", hudRt, "UI/Studio/Pills/pill_obsidian",
                "UI/Icons/icon_heart_star", "18 ★1", new Color(1f, 0.78f, 0.86f), () => OpenResourceGuideModal(false));
            _likesTxt.transform.parent.GetComponent<RectTransform>().SetAnchors(0.548f, 0.892f, 0.728f, 0.942f);

            // === L2 对称双翼无框 3D 精雕大图标 ===
            var gearWing = UiKit.CreateFramelessWingIcon("WingGear", hudRt, "UI/Icons/icon_dock_gear", "装备工坊", OpenGearModal, false);
            gearWing.GetComponent<RectTransform>().SetAnchors(0.025f, 0.675f, 0.170f, 0.780f);

            var marincaWing = UiKit.CreateFramelessWingIcon("WingMarinca", hudRt, "UI/Icons/icon_dock_marinca", "海洋图鉴", OpenMarincaModal, false);
            marincaWing.GetComponent<RectTransform>().SetAnchors(0.025f, 0.545f, 0.170f, 0.650f);

            var supplyWing = UiKit.CreateFramelessWingIcon("WingSupply", hudRt, "UI/Icons/icon_dock_supply", "每日补给", OpenSupplyModal, true);
            supplyWing.GetComponent<RectTransform>().SetAnchors(0.830f, 0.675f, 0.975f, 0.780f);

            var earlySushiWing = UiKit.CreateFramelessWingIcon("WingSushi", hudRt, "UI/Icons/icon_dock_sushi", "提早开店", () => _app.StartSushiNight(), true);
            earlySushiWing.GetComponent<RectTransform>().SetAnchors(0.830f, 0.545f, 0.975f, 0.650f);
            _earlySushiWingObj = earlySushiWing.gameObject;

            // === L1 底部黄金拇指区：首日 FTUE 轻引导丝带 + 状态丝带 + 超大呼吸主 CTA ===
            var ftuePill = UiKit.CreateSkinPanel("FtueRibbon", hudRt, "UI/Studio/Pills/pill_gold", new Color(1f, 1f, 1f, 0.96f), true);
            ftuePill.raycastTarget = false;
            ftuePill.rectTransform.SetAnchors(0.08f, 0.228f, 0.92f, 0.272f);
            _ftueBannerTxt = UiKit.CreateText("FtueTxt", ftuePill.transform, "新手任务：潜海抓 3 条鲜鱼并拾取副武器箱！",
                UiKit.FontMin, Color.white, TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
            UiKit.Stretch(_ftueBannerTxt.rectTransform, 14f, 4f, 14f, 4f);
            _ftueBannerObj = ftuePill.gameObject;

            var statusPill = UiKit.CreateSkinPanel("StatusRibbon", hudRt, "UI/Studio/Pills/pill_obsidian", new Color(1f, 1f, 1f, 0.92f), true);
            statusPill.raycastTarget = false;
            statusPill.rectTransform.SetAnchors(0.11f, 0.174f, 0.89f, 0.218f);

            var crateIc = UiKit.CreateImage("CrateIc", statusPill.transform, UiKit.LoadArtSprite("UI/Icons/icon_crate_fish"));
            crateIc.raycastTarget = false;
            crateIc.rectTransform.SetAnchors(0.03f, 0.08f, 0.13f, 0.92f);

            _statusRibbonTxt = UiKit.CreateText("StatusTxt", statusPill.transform, "上午晴朗 · 鱼仓 0 条 · 安全深 52m",
                UiKit.FontMin, new Color(0.95f, 0.99f, 1f), TextAnchor.MiddleCenter, true, true);
            _statusRibbonTxt.rectTransform.SetAnchors(0.13f, 0.04f, 0.96f, 0.96f);

            var ctaBtn = UiKit.CreateSkinButton("MainCta", hudRt, "UI/ui_btn_ocean", "", Color.white, 42, OnMainCtaClicked, null, true, true);
            _ctaRt = ctaBtn.GetComponent<RectTransform>();
            _ctaRt.SetAnchors(0.13f, 0.052f, 0.87f, 0.156f);
            _ctaBgImg = ctaBtn.GetComponent<Image>();

            _ctaIconImg = UiKit.CreateImage("CtaIcon", ctaBtn.transform, UiKit.LoadArtSprite("UI/Icons/icon_harpoon_gold"));
            _ctaIconImg.raycastTarget = false;
            _ctaIconImg.rectTransform.SetAnchors(0.10f, 0.12f, 0.28f, 0.90f);

            _ctaLabel = UiKit.CreateText("CtaMain", ctaBtn.transform, "纵 身 潜 海", 42, Color.white,
                TextAnchor.MiddleCenter, true, true, UiKit.OceanOutline);
            _ctaLabel.rectTransform.SetAnchors(0.24f, 0.12f, 0.88f, 0.92f);

            BuildModalShell(root);
        }

        void BuildAvatarHub(Transform root)
        {
            var hub = UiKit.CreateRect("AvatarProfileHub", root);
            hub.SetAnchors(0.025f, 0.882f, 0.340f, 0.952f);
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

            var namePill = UiKit.CreateSkinPanel("NamePill", hub, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            namePill.raycastTarget = false;
            namePill.rectTransform.SetAnchors(0.22f, 0.04f, 1.00f, 0.94f);

            UiKit.CreateText("Nick", namePill.transform, "阿海大叔", UiKit.FontMin, new Color(1f, 0.98f, 0.92f),
                TextAnchor.MiddleLeft, true, true).rectTransform.SetAnchors(0.24f, 0.48f, 0.96f, 0.94f);
            _avatarDayTxt = UiKit.CreateText("DaySub", namePill.transform, "第 1 天 · 上午", UiKit.FontMin,
                new Color(0.78f, 0.95f, 1f), TextAnchor.MiddleLeft, false, true);
            _avatarDayTxt.rectTransform.SetAnchors(0.24f, 0.06f, 0.96f, 0.50f);

            var avatarMask = UiKit.CreateImage("AvatarFace", hub, UiKit.LoadArtSprite("UI/Icons/icon_avatar_ahai"));
            avatarMask.raycastTarget = false;
            avatarMask.rectTransform.SetAnchors(0.00f, 0.02f, 0.38f, 0.98f);

            var ring = UiKit.CreateImage("AvatarRing", hub, UiKit.LoadArtSprite("UI/ui_avatar_ring"));
            ring.raycastTarget = false;
            ring.rectTransform.SetAnchors(-0.02f, -0.02f, 0.40f, 1.02f);
        }

        void BuildModalShell(Transform root)
        {
            var bg = UiKit.CreatePanel("ModalBg", root, new Color(0.03f, 0.08f, 0.15f, 0.74f), false);
            UiKit.Stretch(bg.rectTransform);
            _modalBackdrop = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.055f, 0.105f, 0.945f, 0.865f);

            _modalTitle = UiKit.CreateRibbonHeader(card.transform, "装备工坊", "UI/ui_banner_ocean");
            _modalBannerImg = _modalTitle.transform.parent.GetComponent<Image>();
            UiKit.CreateCloseOctagon(card.transform, CloseModal);

            var well = UiKit.CreateSkinPanel("ScrollWell", card.transform, "UI/ui_card_inset", Color.white, true);
            well.rectTransform.SetAnchors(0.045f, 0.040f, 0.955f, 0.905f);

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
            for (int i = 0; i < _harborFx.Count; i++)
            {
                Vector2 o = _harborFxOrigin[i];
                if (i < 4)
                {
                    float drift = ((t * (72f + i * 16f) + i * 270f) % 1160f) - 580f;
                    _harborFx[i].anchoredPosition = new Vector2(drift, o.y + Mathf.Sin(t * 2.2f + i) * 22f);
                }
                else if (i < 8)
                {
                    float s = 0.55f + 0.65f * Mathf.Abs(Mathf.Sin(t * (4.2f + i * 0.7f) + i));
                    _harborFx[i].anchoredPosition = new Vector2(o.x + Mathf.Sin(t * 3.4f + i) * 56f, o.y + Mathf.Cos(t * 3.1f + i) * 18f);
                    _harborFx[i].localScale = new Vector3(s, s * 0.78f, 1f);
                }
                else
                {
                    float rise = ((t * 95f + i * 110f) % 240f) - 80f;
                    _harborFx[i].anchoredPosition = new Vector2(o.x + Mathf.Sin(t * 3.8f + i) * 34f, o.y + rise);
                }
            }
            if (_diverRt != null)
            {
                _diverRt.anchoredPosition = new Vector2(Mathf.Sin(t * 2.2f) * 62f, Mathf.Sin(t * 3.8f) * 24f);
                int f = ((int)(t * 8.0f)) & 3;
                if (_diverSwimFrames[f] != null) _diverImg.sprite = _diverSwimFrames[f];
            }
            if (_ctaRt != null)
            {
                float s = 1f + Mathf.Sin(t * 2.8f) * 0.018f;
                _ctaRt.localScale = new Vector3(s, s, 1f);
            }
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);
        public void OpenGearForQa() => OpenGearModal();
        public void OpenMarincaForQa() => OpenMarincaModal();
        public void OpenSupplyForQa() => OpenSupplyModal();
        public void OpenProfileForQa() => OpenProfileModal();
        public void CloseModalForQa() => CloseModal();

        public void Refresh()
        {
            var p = _app.Progress;
            _goldTxt.text = $"{p.Gold:N0}";
            _likesTxt.text = $"{p.CookstaLikes} ★{p.CookstaRankStars()}";
            string shortPhase = p.Phase == DayPhase.Morning ? "上午" : (p.Phase == DayPhase.Afternoon ? "午后" : "夜晚");
            string fullPhase = p.Phase == DayPhase.Morning ? "上午晴朗" : (p.Phase == DayPhase.Afternoon ? "午后暖阳" : "夜幕降临");
            _avatarDayTxt.text = $"第 {p.Day} 天 · {shortPhase}";
            _statusRibbonTxt.text = $"{fullPhase} · 鱼仓 {p.TotalFishInFridge()} 份 · 安全深 {GameDefs.GetSafeDepth(p.SuitLevel):F0}m";

            // Day-1 交互式 3 步引导丝带（完成后自动消失，不挡视野）
            if (!p.TutorialCompleted)
            {
                _ftueBannerObj.SetActive(true);
                if (p.TutorialStep <= 0)
                    _ftueBannerTxt.text = "① 纵身潜海：按住鱼叉自由瞄准，拾取武器箱与逃生舱！";
                else if (p.TutorialStep == 1 || p.Phase == DayPhase.Evening)
                    _ftueBannerTxt.text = "② 开启夜场：点【今晚开张】或右翼【提早开店】排菜跑堂！";
                else
                    _ftueBannerTxt.text = "③ 升级装备：点左翼【装备工坊】升级氧气瓶或鱼叉枪！";
            }
            else
            {
                _ftueBannerObj.SetActive(false);
            }

            if (p.Phase == DayPhase.Morning)
            {
                _tintOverlay.color = new Color(0f, 0f, 0f, 0f);
                _ctaBgImg.sprite = UiKit.LoadArtSprite("UI/ui_btn_ocean");
                _ctaIconImg.sprite = UiKit.LoadArtSprite("UI/Icons/icon_harpoon_gold");
                _ctaLabel.text = "纵 身 潜 海";
                _earlySushiWingObj.SetActive(true);
            }
            else if (p.Phase == DayPhase.Afternoon)
            {
                _tintOverlay.color = new Color(0.95f, 0.50f, 0.16f, 0.20f);
                _ctaBgImg.sprite = UiKit.LoadArtSprite("UI/ui_btn_ocean");
                _ctaIconImg.sprite = UiKit.LoadArtSprite("UI/Icons/icon_harpoon_gold");
                _ctaLabel.text = "午 后 再 潜";
                _earlySushiWingObj.SetActive(true);
            }
            else
            {
                _tintOverlay.color = new Color(0.04f, 0.08f, 0.24f, 0.44f);
                _ctaBgImg.sprite = UiKit.LoadArtSprite("UI/ui_btn_amber");
                _ctaIconImg.sprite = UiKit.LoadArtSprite("UI/Icons/icon_dock_sushi");
                _ctaLabel.text = "今 晚 开 张";
                _earlySushiWingObj.SetActive(false);
            }
        }

        void OnMainCtaClicked()
        {
            if (_app.Progress.Phase == DayPhase.Evening) _app.StartSushiNight();
            else _app.StartDiveSession();
        }

        void ClearModal(string title, string bannerPath)
        {
            for (int i = 0; i < _modalItems.Count; i++)
                if (_modalItems[i] != null) Destroy(_modalItems[i]);
            _modalItems.Clear();
            _modalTitle.text = title;
            if (_modalBannerImg != null) _modalBannerImg.sprite = UiKit.LoadArtSprite(bannerPath);
            _modalBackdrop.SetActive(true);
            if (_hudLayer != null) _hudLayer.SetActive(false);
            PlatformService.SetNativeAuthOverlayVisible(false);
        }

        void CloseModal()
        {
            _modalBackdrop.SetActive(false);
            if (_hudLayer != null) _hudLayer.SetActive(true);
            PlatformService.SetNativeAuthOverlayVisible(true);
        }

        void OpenResourceGuideModal(bool isGold)
        {
            var p = _app.Progress;
            ClearModal(isGold ? "海岛金币来源" : "美食热搜口碑", "UI/ui_banner_warm");

            var head = MakeRowCard(176f, "UI/ui_card_gold");
            var ic = UiKit.CreateImage("Ic", head.transform, UiKit.LoadArtSprite(isGold ? "UI/Icons/icon_coin" : "UI/Icons/icon_heart_star"));
            ic.rectTransform.SetAnchors(0.04f, 0.14f, 0.24f, 0.86f);
            UiKit.CreateText("Name", head.transform, isGold ? $"当前持有：{p.Gold:N0} 金币" : $"热搜点赞：{p.CookstaLikes}（{p.CookstaRankName()}）",
                30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.26f, 0.50f, 0.96f, 0.90f);
            UiKit.CreateText("Use", head.transform, isGold ? "用途：升级潜水装备、菜品升星与雇佣帮手" : "用途：提升食堂星级、解锁更多高消费评委",
                UiKit.FontMin, UiKit.InkSub, TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.26f, 0.12f, 0.96f, 0.50f);

            AddGuideSourceRow("UI/Icons/icon_dock_sushi", "夜晚开店营业", "售卖高星鲜鱼料理赚取丰厚营收", "去开店", () => { CloseModal(); _app.StartSushiNight(); });
            AddGuideSourceRow("UI/Icons/icon_harpoon_gold", "白天潜海捕鱼", "深海抓大货与声纳珍珠直增收益", "去潜海", () => { CloseModal(); _app.StartDiveSession(); });
            AddGuideSourceRow("UI/Icons/icon_dock_supply", "每日海上补给", "漂流宝箱与累计观影里程碑领币", "去领取", () => OpenSupplyModal());
        }

        void AddGuideSourceRow(string iconPath, string title, string sub, string cta, Action go)
        {
            var row = MakeRowCard(152f, "UI/ui_card_cream");
            var ic = UiKit.CreateImage("Ic", row.transform, UiKit.LoadArtSprite(iconPath));
            ic.rectTransform.SetAnchors(0.03f, 0.14f, 0.20f, 0.86f);
            UiKit.CreateText("T", row.transform, title, 29, UiKit.InkDark, TextAnchor.MiddleLeft, true, false)
                .rectTransform.SetAnchors(0.22f, 0.50f, 0.68f, 0.90f);
            UiKit.CreateText("S", row.transform, sub, UiKit.FontMin, UiKit.InkSub, TextAnchor.MiddleLeft, false, false)
                .rectTransform.SetAnchors(0.22f, 0.10f, 0.68f, 0.50f);
            var btn = UiKit.CreateSkinButton("Go", row.transform, "UI/ui_btn_ocean", cta, Color.white, 28, go, null, true, true);
            btn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.18f, 0.96f, 0.82f);
        }

        void OpenGearModal()
        {
            ClearModal("潜 水 装 备 工 坊", "UI/ui_banner_ocean");
            var p = _app.Progress;

            GearKind[] kinds = { GearKind.OxygenTank, GearKind.DivingSuit, GearKind.CargoBox, GearKind.Harpoon };
            string[] icons = { "UI/Icons/icon_dock_gear", "UI/Icons/icon_fin_boost", "UI/Icons/icon_crate_fish", "UI/Icons/icon_harpoon_gold" };

            for (int i = 0; i < kinds.Length; i++)
            {
                var k = kinds[i];
                int lv = p.GetGearLevel(k);
                int cost = GameDefs.GetGearUpgradeCost(k, lv);
                bool canBuy = cost > 0 && p.Gold >= cost;
                var row = MakeRowCard(164f, canBuy ? "UI/ui_card_gold" : "UI/ui_card_cream");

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
                        p.TutorialStep = 4;
                        p.TutorialCompleted = true;
                    }
                    AudioManager.Instance?.Play("sfx_upgrade_levelup", 0.92f);
                    VfxOverlay.Instance?.SpawnUpgradeCelebration(new Vector2(0f, 120f));
                    _app.Save();
                    Refresh();
                    OpenGearModal();
                    UiKit.SpawnFloatingToast($"{GameDefs.GetGearTitle(k)} 升至 Lv.{lv + 1}！", new Vector2(0, 120), new Color(0.55f, 1f, 0.74f), 34);
                }, "UI/ui_btn_jade", "已满级");
                btn.GetComponent<RectTransform>().SetAnchors(0.69f, 0.14f, 0.96f, 0.86f);
            }

            int srvCost = GameDefs.GetPermanentServerCost(p.PermanentServers);
            bool canHire = srvCost > 0 && p.Gold >= srvCost;
            var srvRow = MakeRowCard(164f, canHire ? "UI/ui_card_gold" : "UI/ui_card_cream");
            var srvIc = UiKit.CreateImage("SIc", srvRow.transform, UiKit.LoadArtSprite("UI/Icons/icon_serve_tray"));
            srvIc.rectTransform.SetAnchors(0.03f, 0.14f, 0.21f, 0.86f);
            UiKit.CreateText("SName", srvRow.transform, $"正式服务员（{p.PermanentServers}/2）",
                30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false).rectTransform.SetAnchors(0.23f, 0.52f, 0.68f, 0.92f);
            UiKit.CreateText("SDesc", srvRow.transform, "夜晚自动磨芥末、倒绿茶与擦桌",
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
                OpenGearModal();
            }, "UI/ui_btn_amber", "已满编");
            srvBtn.GetComponent<RectTransform>().SetAnchors(0.69f, 0.14f, 0.96f, 0.86f);
        }

        void OpenMarincaModal()
        {
            var p = _app.Progress;
            ClearModal($"海 洋 图 鉴（{p.DiscoveredSpeciesCount()}/{GameDefs.FishCatalog.Length}）", "UI/ui_banner_ocean");

            for (int i = 0; i < GameDefs.FishCatalog.Length; i++)
            {
                var def = GameDefs.FishCatalog[i];
                var st = p.GetOrCreateStock(def.Id);
                bool seen = st.TotalCaught > 0;
                var row = MakeRowCard(170f, def.IsBoss ? "UI/ui_card_gold" : "UI/ui_card_cream");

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

        void OpenSupplyModal()
        {
            var p = _app.Progress;
            ClearModal($"海 上 补 给（今日 {p.AdsWatchedToday} 次）", "UI/ui_banner_warm");

            var drift = MakeRowCard(176f, "UI/ui_card_gold");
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

                var row = MakeRowCard(148f, ready ? "UI/ui_card_gold" : "UI/ui_card_cream");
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
            ClearModal("个 人 中 心", "UI/ui_banner_ocean");
            var p = _app.Progress;

            var card = MakeRowCard(296f, "UI/ui_dive_housing");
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
            AddProfileStatCell(card.transform, 2, "食堂星级", $"{p.CookstaRankStars()}★");

            var audioCard = MakeRowCard(176f, "UI/ui_card_cream");
            UiKit.CreateText("AH", audioCard.transform, "声音与触感", 28, UiKit.InkDark, TextAnchor.MiddleLeft, true, false)
                .rectTransform.SetAnchors(0.04f, 0.62f, 0.96f, 0.92f);

            var bgmBtn = UiKit.CreateSkinButton("Bgm", audioCard.transform, p.BgmMuted ? "UI/Studio/Ad/ui_btn_soft_cream" : "UI/ui_btn_jade",
                p.BgmMuted ? "音乐：关" : "音乐：开", p.BgmMuted ? UiKit.InkSub : Color.white, 26, () =>
                {
                    p.BgmMuted = !p.BgmMuted;
                    AudioManager.Instance?.SetBgmMuted(p.BgmMuted);
                    _app.Save();
                    OpenProfileModal();
                }, null, true, !p.BgmMuted);
            bgmBtn.GetComponent<RectTransform>().SetAnchors(0.04f, 0.12f, 0.34f, 0.58f);

            var sfxBtn = UiKit.CreateSkinButton("Sfx", audioCard.transform, p.SfxMuted ? "UI/Studio/Ad/ui_btn_soft_cream" : "UI/ui_btn_ocean",
                p.SfxMuted ? "音效：关" : "音效：开", p.SfxMuted ? UiKit.InkSub : Color.white, 26, () =>
                {
                    p.SfxMuted = !p.SfxMuted;
                    AudioManager.Instance?.SetSfxMuted(p.SfxMuted);
                    _app.Save();
                    OpenProfileModal();
                }, null, true, !p.SfxMuted);
            sfxBtn.GetComponent<RectTransform>().SetAnchors(0.36f, 0.12f, 0.66f, 0.58f);

            bool hap = PlatformService.HapticEnabled;
            var hapBtn = UiKit.CreateSkinButton("Hap", audioCard.transform, hap ? "UI/ui_btn_amber" : "UI/Studio/Ad/ui_btn_soft_cream",
                hap ? "震动：开" : "震动：关", hap ? Color.white : UiKit.InkSub, 26, () =>
                {
                    PlatformService.SetHapticEnabled(!hap);
                    OpenProfileModal();
                }, null, true, hap);
            hapBtn.GetComponent<RectTransform>().SetAnchors(0.68f, 0.12f, 0.96f, 0.58f);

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
