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
    /// 渔船甲板主界面（忠实还原左渔船 + 右远景寿司屋 + 昼夜天色切换 + iDiver 装备/图鉴/补给手机坞）。
    /// </summary>
    public sealed class BoatHubView : MonoBehaviour
    {
        BlueDiverApp _app;
        Image _bgImg;
        Image _tintOverlay;
        RectTransform _diverRt;
        Text _goldTxt;
        Text _likesTxt;
        Text _dayPhaseTxt;
        Text _fridgeTxt;
        Text _ctaLabel;
        Text _ctaSub;
        Image _ctaBg;
        Text _guideBubble;
        Button _skipToNightBtn;

        GameObject _modalBackdrop;
        Text _modalTitle;
        RectTransform _modalContent;
        readonly List<GameObject> _modalItems = new List<GameObject>();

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

            // 船侧蔚蓝水波中摇曳待命的主角阿海大叔
            var diverImg = UiKit.CreateImage("DiverHero", root, UiKit.LoadArtSprite("Sprites/diver_swim"));
            _diverRt = diverImg.rectTransform;
            _diverRt.SetAnchors(0.32f, 0.34f, 0.64f, 0.46f);
            diverImg.raycastTarget = false;

            // 顶部资源条（避让微信右上角胶囊）
            var topBar = UiKit.CreatePanel("TopBar", root, new Color(0.05f, 0.14f, 0.24f, 0.82f), true);
            topBar.rectTransform.SetAnchors(0.03f, 0.875f, 0.72f, 0.945f);

            _goldTxt = UiKit.CreateText("Gold", topBar.transform, "金币 120", 29, new Color(1f, 0.86f, 0.34f), TextAnchor.MiddleLeft, true, true);
            _goldTxt.rectTransform.SetAnchors(0.04f, 0.48f, 0.52f, 0.96f);

            _likesTxt = UiKit.CreateText("Likes", topBar.transform, "♥ 18 ★1", 28, new Color(1f, 0.62f, 0.74f), TextAnchor.MiddleLeft, true, true);
            _likesTxt.rectTransform.SetAnchors(0.54f, 0.48f, 0.98f, 0.96f);

            _dayPhaseTxt = UiKit.CreateText("Day", topBar.transform, "第 1 天 · 上午晴朗", 24, new Color(0.80f, 0.96f, 1f), TextAnchor.MiddleLeft, false, true);
            _dayPhaseTxt.rectTransform.SetAnchors(0.04f, 0.04f, 0.58f, 0.48f);

            _fridgeTxt = UiKit.CreateText("Fridge", topBar.transform, "鱼仓 0 条", 24, new Color(0.68f, 1f, 0.82f), TextAnchor.MiddleRight, false, true);
            _fridgeTxt.rectTransform.SetAnchors(0.58f, 0.04f, 0.96f, 0.48f);

            // 顶部引导气泡（无遮挡非阻塞）
            var guideCard = UiKit.CreatePanel("GuideCard", root, new Color(0.07f, 0.20f, 0.32f, 0.86f), true);
            guideCard.rectTransform.SetAnchors(0.05f, 0.785f, 0.95f, 0.855f);
            _guideBubble = UiKit.CreateText("GuideTxt", guideCard.transform,
                "老船长：上午阳光正好！点下方按钮纵身潜入蓝洞捕鲜鱼！", 26, new Color(1f, 0.97f, 0.88f), TextAnchor.MiddleCenter, false, true);
            UiKit.Stretch(_guideBubble.rectTransform, 18f, 8f, 18f, 8f);

            // 中下部核心主 CTA（纵身入海 / 今晚开店！）
            var ctaBtn = UiKit.CreateButton("MainCta", root, "", new Color(0.09f, 0.64f, 0.82f, 1f), Color.white, 40, OnMainCtaClicked, true);
            ctaBtn.GetComponent<RectTransform>().SetAnchors(0.14f, 0.23f, 0.86f, 0.335f);
            _ctaBg = ctaBtn.GetComponent<Image>();
            _ctaLabel = UiKit.CreateText("CtaMain", ctaBtn.transform, "纵身潜入蓝洞", 42, Color.white, TextAnchor.MiddleCenter, true, true);
            _ctaLabel.rectTransform.SetAnchors(0.05f, 0.38f, 0.95f, 0.92f);
            _ctaSub = UiKit.CreateText("CtaSub", ctaBtn.transform, "上午潜 · 浅海/珊瑚层探索（60-90秒）", 23, new Color(0.92f, 0.99f, 1f), TextAnchor.MiddleCenter, false, true);
            _ctaSub.rectTransform.SetAnchors(0.05f, 0.08f, 0.95f, 0.40f);

            // 快捷直接体验夜晚寿司屋按钮（方便玩家/老板有鱼时随时提早开店！）
            _skipToNightBtn = UiKit.CreateButton("EarlySushiBtn", root, "直接提早进入夜晚寿司屋试营业 →",
                new Color(0.84f, 0.42f, 0.16f, 0.94f), new Color(1f, 0.96f, 0.86f), 25, () => _app.StartSushiNight(), true);
            _skipToNightBtn.GetComponent<RectTransform>().SetAnchors(0.18f, 0.165f, 0.82f, 0.215f);

            // 底部 iDiver 手机功能坞（4 个大图标入口）
            var dock = UiKit.CreatePanel("PhoneDock", root, new Color(0.06f, 0.12f, 0.20f, 0.94f), true);
            dock.rectTransform.SetAnchors(0.03f, 0.03f, 0.97f, 0.14f);

            AddDockBtn(dock.transform, 0, "装备升级", new Color(0.14f, 0.56f, 0.82f), OpenGearModal);
            AddDockBtn(dock.transform, 1, "海洋图鉴", new Color(0.16f, 0.64f, 0.56f), OpenMarincaModal);
            AddDockBtn(dock.transform, 2, "每日补给", new Color(0.88f, 0.58f, 0.14f), OpenSupplyModal);
            AddDockBtn(dock.transform, 3, "系统设置", new Color(0.32f, 0.40f, 0.52f), OpenSettingsModal);

            BuildModalShell(root);
        }

        void AddDockBtn(Transform dock, int idx, string title, Color col, Action onClick)
        {
            float w = 1f / 4f;
            var btn = UiKit.CreateButton("Dock_" + idx, dock, title, col, Color.white, 26, onClick, true);
            btn.GetComponent<RectTransform>().SetAnchors(idx * w + 0.015f, 0.12f, (idx + 1) * w - 0.015f, 0.88f);
        }

        void BuildModalShell(Transform root)
        {
            var bg = UiKit.CreatePanel("ModalBg", root, new Color(0.02f, 0.06f, 0.12f, 0.78f), false);
            UiKit.Stretch(bg.rectTransform);
            _modalBackdrop = bg.gameObject;

            var card = UiKit.CreatePanel("Card", bg.transform, new Color(0.10f, 0.18f, 0.28f, 0.98f), true);
            card.rectTransform.SetAnchors(0.05f, 0.11f, 0.95f, 0.87f);

            var hdr = UiKit.CreatePanel("Hdr", card.transform, new Color(0.14f, 0.30f, 0.46f, 1f), true);
            hdr.rectTransform.SetAnchors(0.02f, 0.90f, 0.98f, 0.985f);
            _modalTitle = UiKit.CreateText("Title", hdr.transform, "弹窗标题", 36, new Color(1f, 0.94f, 0.72f), TextAnchor.MiddleLeft, true, true);
            _modalTitle.rectTransform.SetAnchors(0.04f, 0f, 0.78f, 1f);

            var closeBtn = UiKit.CreateButton("Close", hdr.transform, "× 关闭", new Color(0.76f, 0.24f, 0.24f), Color.white, 26, CloseModal, true);
            closeBtn.GetComponent<RectTransform>().SetAnchors(0.78f, 0.14f, 0.97f, 0.86f);

            // 可滚动内容区
            var svGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            svGo.transform.SetParent(card.transform, false);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.SetAnchors(0.03f, 0.03f, 0.97f, 0.885f);
            svGo.GetComponent<Image>().color = new Color(0.07f, 0.13f, 0.21f, 0.55f);
            svGo.GetComponent<Mask>().showMaskGraphic = true;

            _modalContent = UiKit.CreateRect("Content", svGo.transform);
            _modalContent.anchorMin = new Vector2(0f, 1f);
            _modalContent.anchorMax = new Vector2(1f, 1f);
            _modalContent.pivot = new Vector2(0.5f, 1f);
            _modalContent.sizeDelta = new Vector2(0f, 900f);

            var vlg = _modalContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.padding = new RectOffset(14, 14, 14, 24);
            vlg.childControlHeight = false;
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
            if (_diverRt != null)
            {
                float bob = Mathf.Sin(Time.time * 2.1f) * 14f;
                _diverRt.anchoredPosition = new Vector2(0f, bob);
            }
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        public void Refresh()
        {
            var p = _app.Progress;
            _goldTxt.text = $"金币 {p.Gold:N0}";
            _likesTxt.text = $"♥ {p.CookstaLikes} · {p.CookstaRankStars()}★";
            string phaseName = p.Phase == DayPhase.Morning ? "上午晴朗" : (p.Phase == DayPhase.Afternoon ? "午后暖阳" : "夜幕降临");
            _dayPhaseTxt.text = $"第 {p.Day} 天 · {phaseName}";
            _fridgeTxt.text = $"鱼仓 {p.TotalFishInFridge()} 条";

            if (p.Phase == DayPhase.Morning)
            {
                _tintOverlay.color = new Color(0f, 0f, 0f, 0f);
                _ctaBg.color = new Color(0.08f, 0.64f, 0.84f, 1f);
                _ctaLabel.text = "纵身潜入蓝洞（上午潜）";
                _ctaSub.text = $"当前安全水深 {GameDefs.GetSafeDepth(p.SuitLevel):F0}m · 氧气 {GameDefs.GetMaxOxygen(p.O2Level):F0}";
                _guideBubble.text = "老船长：上午阳光正好！下潜抓鱼、开沉船神兵箱，满载而归今晚开店！";
                _skipToNightBtn.gameObject.SetActive(true);
            }
            else if (p.Phase == DayPhase.Afternoon)
            {
                _tintOverlay.color = new Color(0.95f, 0.48f, 0.14f, 0.22f);
                _ctaBg.color = new Color(0.14f, 0.56f, 0.86f, 1f);
                _ctaLabel.text = "午后再潜蓝洞（冲深海！）";
                _ctaSub.text = "备足高价蓝鳍金枪鱼与鲨鱼肉，今晚冲美食热搜！";
                _guideBubble.text = "老船长：下午还能再潜一趟冲深海大货，或者直接进寿司屋提早开张！";
                _skipToNightBtn.gameObject.SetActive(true);
            }
            else
            {
                _tintOverlay.color = new Color(0.04f, 0.08f, 0.24f, 0.46f);
                _ctaBg.color = new Color(0.90f, 0.42f, 0.12f, 1f);
                _ctaLabel.text = "夜幕降临 · 海鲜食堂开张！";
                _ctaSub.text = $"鱼仓已备好 {p.TotalFishInFridge()} 条鲜鱼 · 60 秒冲刺端菜倒茶磨芥末！";
                _guideBubble.text = "赤木主厨：刀已经磨好了！快把白天抓的鲜鱼端上桌大赚一笔！";
                _skipToNightBtn.gameObject.SetActive(false);
            }
        }

        void OnMainCtaClicked()
        {
            if (_app.Progress.Phase == DayPhase.Evening) _app.StartSushiNight();
            else _app.StartDiveSession();
        }

        void ClearModal()
        {
            for (int i = 0; i < _modalItems.Count; i++)
                if (_modalItems[i] != null) Destroy(_modalItems[i]);
            _modalItems.Clear();
        }

        void CloseModal() => _modalBackdrop.SetActive(false);

        void OpenGearModal()
        {
            ClearModal();
            _modalTitle.text = "iDiver 潜水装备与员工工坊";
            _modalBackdrop.SetActive(true);
            var p = _app.Progress;

            GearKind[] kinds = { GearKind.OxygenTank, GearKind.DivingSuit, GearKind.CargoBox, GearKind.Harpoon };
            string[] icons = { "[氧]", "[服]", "[箱]", "[叉]" };
            for (int i = 0; i < kinds.Length; i++)
            {
                var k = kinds[i];
                int lv = p.GetGearLevel(k);
                int cost = GameDefs.GetGearUpgradeCost(k, lv);
                var row = MakeRowCard(142f, new Color(0.14f, 0.24f, 0.36f, 0.96f));

                UiKit.CreateText("Name", row.transform, $"{icons[i]} {GameDefs.GetGearTitle(k)}  Lv.{lv}/{GameDefs.MaxGearLevel}",
                    30, new Color(1f, 0.95f, 0.78f), TextAnchor.MiddleLeft, true, true).rectTransform.SetAnchors(0.04f, 0.52f, 0.64f, 0.94f);
                string nextStat = lv < GameDefs.MaxGearLevel ? $" → {GameDefs.GetGearStatText(k, lv + 1)}" : "（已满级）";
                UiKit.CreateText("Stat", row.transform, GameDefs.GetGearStatText(k, lv) + nextStat,
                    22, new Color(0.76f, 0.94f, 1f), TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.04f, 0.10f, 0.64f, 0.50f);

                bool canBuy = cost > 0 && p.Gold >= cost;
                string lbl = cost == 0 ? "已满级" : $"升级\n{cost}金";
                var btn = UiKit.CreateButton("Up", row.transform, lbl,
                    canBuy ? new Color(0.16f, 0.72f, 0.44f) : new Color(0.35f, 0.40f, 0.46f), Color.white, 24, () =>
                    {
                        if (cost <= 0 || p.Gold < cost)
                        {
                            UiKit.SpawnFloatingToast("金币不足，去潜海开店赚金币吧！", Vector2.zero, new Color(1f, 0.55f, 0.50f), 30);
                            return;
                        }
                        p.Gold -= cost;
                        p.SetGearLevel(k, lv + 1);
                        AudioManager.Instance?.PlayCoinCombo();
                        _app.Save();
                        Refresh();
                        OpenGearModal();
                        UiKit.SpawnFloatingToast($"{GameDefs.GetGearTitle(k)} 升至 Lv.{lv + 1}！", new Vector2(0, 120), new Color(0.55f, 1f, 0.72f), 34);
                    }, true);
                btn.GetComponent<RectTransform>().SetAnchors(0.67f, 0.14f, 0.96f, 0.86f);
            }

            // 永久雇佣寿司屋服务员
            int srvCost = GameDefs.GetPermanentServerCost(p.PermanentServers);
            var srvRow = MakeRowCard(142f, new Color(0.24f, 0.20f, 0.14f, 0.96f));
            UiKit.CreateText("SName", srvRow.transform, $"[员] 食堂正式服务员（当前 {p.PermanentServers}/2 名）",
                29, new Color(1f, 0.88f, 0.52f), TextAnchor.MiddleLeft, true, true).rectTransform.SetAnchors(0.04f, 0.52f, 0.65f, 0.94f);
            UiKit.CreateText("SDesc", srvRow.transform, "夜晚自动帮你磨芥末、倒完美绿茶、擦桌端菜！",
                22, new Color(0.95f, 0.92f, 0.84f), TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.04f, 0.10f, 0.65f, 0.50f);
            var srvBtn = UiKit.CreateButton("Hire", srvRow.transform, srvCost == 0 ? "已满编" : $"雇佣\n{srvCost}金",
                (srvCost > 0 && p.Gold >= srvCost) ? new Color(0.90f, 0.52f, 0.16f) : new Color(0.36f, 0.38f, 0.42f), Color.white, 24, () =>
                {
                    if (srvCost <= 0 || p.Gold < srvCost)
                    {
                        UiKit.SpawnFloatingToast("金币不足，开店大卖再来雇佣吧！", Vector2.zero, new Color(1f, 0.55f, 0.50f), 30);
                        return;
                    }
                    p.Gold -= srvCost;
                    p.PermanentServers++;
                    AudioManager.Instance?.Play("sfx_fanfare", 0.8f);
                    _app.Save();
                    Refresh();
                    OpenGearModal();
                }, true);
            srvBtn.GetComponent<RectTransform>().SetAnchors(0.67f, 0.14f, 0.96f, 0.86f);
        }

        void OpenMarincaModal()
        {
            ClearModal();
            var p = _app.Progress;
            _modalTitle.text = $"蓝洞海洋图鉴（已发现 {p.DiscoveredSpeciesCount()}/{GameDefs.FishCatalog.Length}）";
            _modalBackdrop.SetActive(true);

            for (int i = 0; i < GameDefs.FishCatalog.Length; i++)
            {
                var def = GameDefs.FishCatalog[i];
                var st = p.GetOrCreateStock(def.Id);
                bool seen = st.TotalCaught > 0;
                var row = MakeRowCard(154f, def.IsBoss ? new Color(0.30f, 0.14f, 0.22f, 0.96f) : new Color(0.12f, 0.22f, 0.34f, 0.96f));

                var icon = UiKit.CreateImage("Icon", row.transform, UiKit.LoadArtSprite("Sprites/" + def.SpriteName),
                    seen ? Color.white : new Color(0.12f, 0.16f, 0.22f, 0.85f));
                icon.rectTransform.SetAnchors(0.02f, 0.12f, 0.24f, 0.88f);

                string starStr = seen ? new string('★', Math.Max(1, st.BestStars)) : "未捕获";
                UiKit.CreateText("Name", row.transform, $"{def.Name}  <color=#FFD95A>{starStr}</color>",
                    28, Color.white, TextAnchor.MiddleLeft, true, true).rectTransform.SetAnchors(0.26f, 0.62f, 0.96f, 0.94f);
                UiKit.CreateText("Meta", row.transform, $"水深 {def.MinDepth:F0}-{def.MaxDepth:F0}m · 售价 {GameDefs.GetDishPrice(def, st.DishLevel)}金 · 仓库 {st.Count} 条",
                    21, new Color(0.70f, 0.94f, 1f), TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.26f, 0.34f, 0.96f, 0.62f);
                UiKit.CreateText("Desc", row.transform, def.Flavor,
                    20, new Color(0.84f, 0.90f, 0.96f), TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.26f, 0.06f, 0.96f, 0.36f);
            }
        }

        void OpenSupplyModal()
        {
            ClearModal();
            var p = _app.Progress;
            _modalTitle.text = $"每日漂流补给（今日观影 {p.AdsWatchedToday} 次）";
            _modalBackdrop.SetActive(true);

            // 漂流补给箱
            var drift = MakeRowCard(150f, new Color(0.18f, 0.28f, 0.38f, 0.96f));
            UiKit.CreateText("D1", drift.transform, "神秘海上漂流补给箱", 30, new Color(1f, 0.90f, 0.48f), TextAnchor.MiddleLeft, true, true)
                .rectTransform.SetAnchors(0.04f, 0.54f, 0.64f, 0.94f);
            UiKit.CreateText("D2", drift.transform, "看激励视频立即领取 +260 金币 & 2 条新鲜红鲷鱼！", 22, Color.white, TextAnchor.MiddleLeft, false, false)
                .rectTransform.SetAnchors(0.04f, 0.10f, 0.64f, 0.52f);
            var dBtn = UiKit.CreateButton("GetDrift", drift.transform, "[视频] 免费领取", new Color(0.92f, 0.56f, 0.14f), Color.white, 24, () =>
            {
                _app.RequestRewardedAd("hub_drift_supply", "领取海上漂流箱：+260 金币 + 2 条红鲷鱼", () =>
                {
                    p.Gold += 260;
                    var st = p.GetOrCreateStock("snapper");
                    st.Count += 2;
                    st.TotalCaught += 2;
                    if (st.BestStars < 2) st.BestStars = 2;
                    _app.Save();
                    Refresh();
                    OpenSupplyModal();
                    UiKit.SpawnFloatingToast("获得 +260 金币 & 2 条红鲷鱼！", new Vector2(0, 120), new Color(1f, 0.90f, 0.42f), 34);
                });
            }, true);
            dBtn.GetComponent<RectTransform>().SetAnchors(0.66f, 0.18f, 0.96f, 0.82f);

            // 每日 1/3/6/9 观影里程碑宝箱
            for (int i = 0; i < GameDefs.AdMilestones.Length; i++)
            {
                int idx = i;
                int req = GameDefs.AdMilestones[idx];
                int reward = GameDefs.AdMilestoneRewards[idx];
                bool claimed = (p.ClaimedMilestoneMask & (1 << idx)) != 0;
                bool ready = !claimed && p.AdsWatchedToday >= req;

                var row = MakeRowCard(124f, new Color(0.12f, 0.21f, 0.32f, 0.96f));
                UiKit.CreateText("M1", row.transform, $"今日累计观影 {req} 次宝箱（奖励 {reward}金）",
                    27, Color.white, TextAnchor.MiddleLeft, true, true).rectTransform.SetAnchors(0.04f, 0.45f, 0.68f, 0.92f);
                UiKit.CreateText("M2", row.transform, $"当前进度：{Math.Min(p.AdsWatchedToday, req)}/{req}",
                    22, new Color(0.70f, 0.92f, 1f), TextAnchor.MiddleLeft, false, false).rectTransform.SetAnchors(0.04f, 0.10f, 0.68f, 0.45f);

                string btnTxt = claimed ? "已领取" : (ready ? "立即领取" : "未达标");
                var btn = UiKit.CreateButton("Claim", row.transform, btnTxt,
                    ready ? new Color(0.18f, 0.74f, 0.44f) : new Color(0.32f, 0.38f, 0.44f), Color.white, 24, () =>
                    {
                        if (!ready) return;
                        p.ClaimedMilestoneMask |= (1 << idx);
                        p.Gold += reward;
                        AudioManager.Instance?.PlayCoinCombo();
                        _app.Save();
                        Refresh();
                        OpenSupplyModal();
                        UiKit.SpawnFloatingToast($"领取里程碑奖励 +{reward} 金币！", new Vector2(0, 120), new Color(1f, 0.90f, 0.45f), 34);
                    }, true);
                btn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.18f, 0.96f, 0.82f);
            }
        }

        void OpenSettingsModal()
        {
            ClearModal();
            var p = _app.Progress;
            _modalTitle.text = "游戏设置与版本信息";
            _modalBackdrop.SetActive(true);

            var audioRow = MakeRowCard(136f, new Color(0.13f, 0.22f, 0.34f, 0.96f));
            var bgmBtn = UiKit.CreateButton("Bgm", audioRow.transform, p.BgmMuted ? "音乐：已关" : "音乐：开启",
                p.BgmMuted ? new Color(0.45f, 0.36f, 0.36f) : new Color(0.16f, 0.64f, 0.56f), Color.white, 26, () =>
                {
                    p.BgmMuted = !p.BgmMuted;
                    AudioManager.Instance?.SetBgmMuted(p.BgmMuted);
                    _app.Save();
                    OpenSettingsModal();
                }, true);
            bgmBtn.GetComponent<RectTransform>().SetAnchors(0.04f, 0.18f, 0.48f, 0.82f);

            var sfxBtn = UiKit.CreateButton("Sfx", audioRow.transform, p.SfxMuted ? "音效：已关" : "音效：开启",
                p.SfxMuted ? new Color(0.45f, 0.36f, 0.36f) : new Color(0.16f, 0.58f, 0.82f), Color.white, 26, () =>
                {
                    p.SfxMuted = !p.SfxMuted;
                    AudioManager.Instance?.SetSfxMuted(p.SfxMuted);
                    _app.Save();
                    OpenSettingsModal();
                }, true);
            sfxBtn.GetComponent<RectTransform>().SetAnchors(0.52f, 0.18f, 0.96f, 0.82f);

            var shareRow = MakeRowCard(124f, new Color(0.13f, 0.22f, 0.34f, 0.96f));
            var shareBtn = UiKit.CreateButton("Share", shareRow.transform, "分享给好友一起潜蓝洞", new Color(0.18f, 0.72f, 0.44f), Color.white, 26,
                () => PlatformService.ShareToFriend(), true);
            shareBtn.GetComponent<RectTransform>().SetAnchors(0.04f, 0.18f, 0.54f, 0.82f);
            var privBtn = UiKit.CreateButton("Privacy", shareRow.transform, "隐私保护指引", new Color(0.32f, 0.44f, 0.58f), Color.white, 24,
                () => PlatformService.OpenPrivacyContract(), true);
            privBtn.GetComponent<RectTransform>().SetAnchors(0.58f, 0.18f, 0.96f, 0.82f);

            var infoRow = MakeRowCard(130f, new Color(0.10f, 0.16f, 0.24f, 0.96f));
            UiKit.CreateText("Info", infoRow.transform,
                $"《{CloudConfig.GameName}》 {AppVersionInfo.Display}\n著作权人：{CloudConfig.CopyrightHolder}\n体验版测试账号：{CloudConfig.WechatAppId}",
                22, new Color(0.76f, 0.86f, 0.94f), TextAnchor.MiddleCenter, false, false).rectTransform.SetAnchors(0.04f, 0.08f, 0.96f, 0.92f);

            // 仅在开发者工具 / 编辑器开放快捷调测按钮（严格遵循 GM-only-on-devtools）
            if (PlatformService.IsWeChatDevtools())
            {
                var gmRow = MakeRowCard(124f, new Color(0.28f, 0.18f, 0.20f, 0.96f));
                var gmBtn = UiKit.CreateButton("Gm", gmRow.transform, "[DevTools] 一键补足满配金币与全图鉴鲜鱼",
                    new Color(0.76f, 0.34f, 0.26f), Color.white, 24, () =>
                    {
                        p.Gold += 2500;
                        foreach (var f in GameDefs.FishCatalog)
                        {
                            var st = p.GetOrCreateStock(f.Id);
                            st.Count += 3;
                            st.TotalCaught += 3;
                            st.BestStars = 3;
                        }
                        _app.Save();
                        Refresh();
                        UiKit.SpawnFloatingToast("已注入测试金币与全图鉴鲜鱼！", Vector2.zero, new Color(1f, 0.88f, 0.42f), 32);
                    }, true);
                gmBtn.GetComponent<RectTransform>().SetAnchors(0.05f, 0.18f, 0.95f, 0.82f);
            }
        }

        Image MakeRowCard(float height, Color color)
        {
            var img = UiKit.CreatePanel("Row", _modalContent, color, true);
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            _modalItems.Add(img.gameObject);
            return img;
        }
    }
}
