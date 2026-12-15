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
    /// 《暗潮摸金船》T0 旗舰主城（严格对齐 flagship-home-lobby / handcrafted-ui / avatar-profile-hub 标准）：
    /// - 顶栏纯净船长头像枢纽（点击直达个人中心，零「设置」杂钮、避让右上微信胶囊）+ 鎏金货币条；
    /// - 上中段：3D 手绘品牌 Logo + 铆钉古铜海域铭牌（零挡天大黑框、零说明文）；
    /// - 中景呼吸舞台：暖灯泊港实景摸金船 + 左右对称 3D 无框精雕大图标（船坞改装 / 百宝藏馆 / 海域航图）；
    /// - 底部黄金拇指区：唯一超大雕塑感立体主行动 CTA「出海摸金」（呼吸心跳 + 扫光 + 按压 0.94x）。
    /// </summary>
    public sealed class HarborHubView : MonoBehaviour
    {
        BlueDiverApp _app;
        RectTransform _safeTopRow;
        RectTransform _logoRt;
        RectTransform _zonePlaqueRt;
        RectTransform _boatRt;
        Image _lanternGlow;

        Text _goldText;
        Text _voyageText;
        Text _zoneBadgeText;
        Text _shipSpecsText;
        Text _codexCountText;
        GameObject _upgradeDot;

        // 统一弹窗容器
        GameObject _modalBackdrop;
        RectTransform _modalCard;
        string _activeModal = "";
        readonly FiveTapTrigger _gmFiveTap = new FiveTapTrigger(5, 3f);

        public static HarborHubView Create(Transform parent, BlueDiverApp app)
        {
            var rt = UiKit.CreateRect("HarborHubView", parent);
            UiKit.Stretch(rt);
            var view = rt.gameObject.AddComponent<HarborHubView>();
            view.Build(app);
            return view;
        }

        void Build(BlueDiverApp app)
        {
            _app = app;

            // 1. 全屏灯塔码头实景油画背景
            var bg = UiKit.CreateImage("HarborBg", transform, UiKit.LoadArtSprite("Bg/bg_harbor_dock"));
            UiKit.Stretch(bg.rectTransform);
            bg.preserveAspect = false;
            bg.raycastTarget = false;

            // 中心海湾暖灯微光（纯手绘光学辉光，零程序圆）
            _lanternGlow = UiKit.CreateImage("LanternGlow", transform, UiKit.LoadArtSprite("Vfx/fx_wreck_glint"),
                new Color(1f, 0.80f, 0.42f, 0.40f));
            _lanternGlow.raycastTarget = false;
            _lanternGlow.rectTransform.SetAnchors(0.18f, 0.34f, 0.82f, 0.66f);

            // 2. 中央泊港实景摸金船（大片透气水面舞台，轻晃呼吸）
            var boatImg = UiKit.CreateImage("DockedBoat", transform, UiKit.LoadArtSprite("Sprites/boat_trawler"));
            boatImg.raycastTarget = false;
            _boatRt = boatImg.rectTransform;
            _boatRt.SetAnchors(0.32f, 0.37f, 0.68f, 0.635f);

            // 3. 顶部安全区：纯净船长头像枢纽（左）+ 鎏金货币胶囊 + 航次徽章（右侧完整留给微信胶囊）
            _safeTopRow = UiKit.CreateRect("SafeTopRow", transform);
            ApplyTopSafeLayout();
            PortraitViewport.SafeAreaChanged += ApplyTopSafeLayout;

            BuildAvatarHubButton(_safeTopRow);

            _goldText = UiKit.CreateCurrencyPill("GoldPill", _safeTopRow, "UI/Studio/Pills/pill_obsidian",
                "UI/Icons/icon_coin", "¥450", UiKit.BrightGold, () => OpenModal("upgrade"));
            _goldText.rectTransform.parent.GetComponent<RectTransform>().SetAnchors(0.165f, 0.12f, 0.505f, 0.88f);

            var voyPill = UiKit.CreateSkinPanel("VoyagePill", _safeTopRow, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            voyPill.raycastTarget = false;
            voyPill.rectTransform.SetAnchors(0.525f, 0.12f, 0.745f, 0.88f);
            _voyageText = UiKit.CreateText("Val", voyPill.transform, "第 1 航次", 26, UiKit.BrightIvory,
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_voyageText.rectTransform, 8f, 4f, 8f, 4f);

            // 4. 上中段：3D 手绘品牌 Logo + 雕塑感铆钉古铜海域铭牌（彻底告别挡天大黑框！）
            var logoImg = UiKit.CreateImage("BrandLogo", transform, UiKit.LoadArtSprite("UI/loading_logo"));
            logoImg.raycastTarget = false;
            logoImg.preserveAspect = true;
            _logoRt = logoImg.rectTransform;
            _logoRt.SetAnchors(0.20f, 0.774f, 0.80f, 0.876f);

            var zonePlaqueBtn = UiKit.CreateHeroSculptedButton("ZonePlaque", transform, "UI/ui_lobby_zone_plaque",
                "海域 1 · 迷雾浅礁  ×1.0", UiKit.BrightGold, 28, () => OpenModal("zones"),
                UiKit.OceanOutline, breathe: false);
            _zonePlaqueRt = zonePlaqueBtn.GetComponent<RectTransform>();
            _zoneBadgeText = zonePlaqueBtn.GetComponentInChildren<Text>();
            ApplyTopSafeLayout();

            // 5. 左右双翼无框 3D 精雕大图标（对标 Royal Match / 弹壳特攻队，零黑框零死板矩形！）
            var upgWing = UiKit.CreateFramelessWingIcon("UpgradeWing", transform, "UI/icon_lobby_shipyard",
                "船坞改装", () => OpenModal("upgrade"), warmGlow: true);
            upgWing.GetComponent<RectTransform>().SetAnchors(0.035f, 0.450f, 0.245f, 0.585f);

            var dot = UiKit.CreateSkinPanel("RedDot", upgWing.transform, "UI/Studio/Pills/pill_crimson", Color.white, true);
            dot.raycastTarget = false;
            dot.rectTransform.SetAnchors(0.58f, 0.78f, 1.06f, 1.04f);
            var dotTxt = UiKit.CreateText("T", dot.transform, "可升", 24, UiKit.BrightIvory,
                TextAnchor.MiddleCenter, true, true, UiKit.WarmOutline);
            UiKit.Stretch(dotTxt.rectTransform, 4f, 2f, 4f, 2f);
            _upgradeDot = dot.gameObject;

            var codexWing = UiKit.CreateFramelessWingIcon("CodexWing", transform, "UI/icon_lobby_codex",
                "藏馆 0/12", () => OpenModal("codex"), warmGlow: false);
            codexWing.GetComponent<RectTransform>().SetAnchors(0.755f, 0.515f, 0.965f, 0.650f);
            _codexCountText = codexWing.GetComponentInChildren<Text>();

            var mapWing = UiKit.CreateFramelessWingIcon("MapWing", transform, "UI/icon_lobby_map",
                "海域航图", () => OpenModal("zones"), warmGlow: false);
            mapWing.GetComponent<RectTransform>().SetAnchors(0.755f, 0.355f, 0.965f, 0.490f);

            // 6. 极简单行亮象牙战船配装条（零灰字、零多行说明！）
            var specPill = UiKit.CreateSkinPanel("ShipSpecPill", transform, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            specPill.raycastTarget = false;
            specPill.rectTransform.SetAnchors(0.14f, 0.258f, 0.86f, 0.306f);
            _shipSpecsText = UiKit.CreateText("Specs", specPill.transform, "18格舱 · 1联鱼叉炮 · 耐久 3", 25,
                UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_shipSpecsText.rectTransform, 18f, 4f, 18f, 4f);

            // 7. 底部黄金拇指区（L1 绝对视觉王者）：雕塑感古铜翡翠立体主行动 CTA「出海摸金」
            var launchBtn = UiKit.CreateHeroSculptedButton("LaunchBtn", transform, "UI/ui_hero_launch_btn",
                "出海摸金", UiKit.BrightIvory, 44, () => _app.StartVoyage(), UiKit.EmeraldOutline, breathe: true);
            var launchRt = launchBtn.GetComponent<RectTransform>();
            launchRt.SetAnchors(0.11f, 0.088f, 0.89f, 0.236f);
            UiKit.AttachSheenSweep(launchRt);

            // 8. 弹窗遮罩与底板
            var backdrop = UiKit.CreatePanel("ModalBackdrop", transform, new Color(0.02f, 0.06f, 0.11f, 0.82f), false);
            UiKit.Stretch(backdrop.rectTransform);
            var bgBtn = backdrop.gameObject.AddComponent<Button>();
            bgBtn.targetGraphic = backdrop;
            bgBtn.onClick.AddListener(CloseModal);
            _modalBackdrop = backdrop.gameObject;

            var card = UiKit.CreateSkinPanel("ModalCard", backdrop.transform, "UI/ui_panel_maritime", Color.white, true);
            _modalCard = card.rectTransform;
            _modalCard.SetAnchors(0.05f, 0.12f, 0.95f, 0.86f);
            UiKit.AttachModalPop(card.gameObject);
            _modalBackdrop.SetActive(false);
        }

        void BuildAvatarHubButton(RectTransform parent)
        {
            var root = UiKit.CreateRect("AvatarHubBtn", parent);
            root.SetAnchors(0.028f, -0.08f, 0.152f, 1.08f);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            root.gameObject.AddComponent<PressBounceFx>();

            var face = UiKit.CreateImage("Face", root, UiKit.LoadArtSprite("UI/Icons/icon_avatar_ahai"));
            face.raycastTarget = false;
            face.preserveAspect = true;
            UiKit.Stretch(face.rectTransform, 6f, 6f, 6f, 6f);

            var ring = UiKit.CreateImage("Ring", root, UiKit.LoadArtSprite("UI/ui_avatar_ring"));
            ring.raycastTarget = false;
            ring.preserveAspect = true;
            UiKit.Stretch(ring.rectTransform);

            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                PlatformService.VibrateLight();
                OpenModal("profile");
            });
        }

        void OnDestroy()
        {
            PortraitViewport.SafeAreaChanged -= ApplyTopSafeLayout;
        }

        float _logoAnchorYMin = 0.774f;
        float _logoAnchorYMax = 0.876f;

        void ApplyTopSafeLayout()
        {
            if (_safeTopRow == null) return;
            float topFrac = Mathf.Clamp(PortraitViewport.TopSafeDesignPx / PortraitViewport.DesignH, 0.028f, 0.115f);
            float topBottom = 1f - topFrac - 0.062f;
            _safeTopRow.SetAnchors(0f, topBottom, 1f, 1f - topFrac);

            // 动态紧随顶栏下方排布 Logo 与海域铭牌，19.5:9 微信胶囊屏绝不重叠！
            _logoAnchorYMax = topBottom - 0.016f;
            _logoAnchorYMin = _logoAnchorYMax - 0.098f;
            if (_logoRt != null)
                _logoRt.SetAnchors(0.20f, _logoAnchorYMin, 0.80f, _logoAnchorYMax);
            if (_zonePlaqueRt != null)
                _zonePlaqueRt.SetAnchors(0.11f, _logoAnchorYMin - 0.088f, 0.89f, _logoAnchorYMin - 0.008f);
        }

        void Update()
        {
            float t = Time.unscaledTime;
            if (_boatRt != null)
            {
                float bob = Mathf.Sin(t * 2.0f) * 0.008f;
                float tilt = Mathf.Sin(t * 1.4f) * 2.2f;
                _boatRt.SetAnchors(0.32f, 0.37f + bob, 0.68f, 0.635f + bob);
                _boatRt.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }
            if (_logoRt != null)
            {
                float lb = Mathf.Sin(t * 1.6f) * 0.003f;
                _logoRt.SetAnchors(0.20f, _logoAnchorYMin + lb, 0.80f, _logoAnchorYMax + lb);
            }
            if (_lanternGlow != null)
            {
                var c = _lanternGlow.color;
                c.a = 0.24f + 0.08f * Mathf.Sin(t * 3.1f);
                _lanternGlow.color = c;
            }
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
            if (!visible) CloseModal();
        }

        public void Refresh()
        {
            var p = _app.Progress;
            var zone = GameDefs.GetZone(p.SelectedZoneIndex);
            GameDefs.GetHoldDimensions(p.CargoLevel, out int cols, out int rows);
            int usable = cols * rows - GameDefs.GetEngineCellCount(p.EngineLevel);

            _goldText.text = $"¥{p.Gold:N0}";
            _voyageText.text = $"第 {p.VoyageCount + 1} 航次";
            _zoneBadgeText.text = $"海域 {zone.Index + 1} · {zone.Name}  ×{zone.ValueMultiplier:0.0}";
            _shipSpecsText.text = $"{usable}格船舱 · {GameDefs.GetCannonBarrelCount(p.WinchLevel)}联鱼叉炮 · 耐久 {GameDefs.GetMaxHullHp(p.HullLevel)}";
            _codexCountText.text = $"藏馆 {p.CountDiscoveredCodex()}/{GameDefs.Loots.Length}";

            bool anyAffordable = false;
            foreach (ShipUpgradeType t in Enum.GetValues(typeof(ShipUpgradeType)))
            {
                int lv = p.GetUpgradeLevel(t);
                if (lv < 5 && p.Gold >= GameDefs.GetUpgradeCost(t, lv))
                {
                    anyAffordable = true;
                    break;
                }
            }
            if (_upgradeDot != null) _upgradeDot.SetActive(anyAffordable);

            if (!string.IsNullOrEmpty(_activeModal) && _modalBackdrop.activeSelf)
                RebuildModalBody();
        }

        public void OpenModal(string kind)
        {
            _activeModal = kind;
            _modalBackdrop.SetActive(true);
            PlatformService.SetNativeAuthOverlayVisible(false);
            RebuildModalBody();
        }

        public void CloseModal()
        {
            _activeModal = "";
            if (_modalBackdrop != null) _modalBackdrop.SetActive(false);
            PlatformService.SetNativeAuthOverlayVisible(true);
        }

        void RebuildModalBody()
        {
            for (int i = _modalCard.childCount - 1; i >= 0; i--)
                Destroy(_modalCard.GetChild(i).gameObject);

            if (_activeModal == "upgrade") BuildUpgradeModal();
            else if (_activeModal == "codex") BuildCodexModal();
            else if (_activeModal == "zones") BuildZonesModal();
            else BuildProfileModal();
        }

        void BuildUpgradeModal()
        {
            UiKit.CreateRibbonHeader(_modalCard, "船 坞 实 战 改 装", "UI/ui_banner_warm");
            UiKit.CreateCloseOctagon(_modalCard, CloseModal);

            var p = _app.Progress;
            var bal = UiKit.CreateText("Bal", _modalCard, $"可用资金：¥{p.Gold:N0}", 28,
                UiKit.InkCaramel, TextAnchor.MiddleCenter, true, false);
            bal.rectTransform.SetAnchors(0.06f, 0.855f, 0.94f, 0.910f);

            ShipUpgradeType[] list =
            {
                ShipUpgradeType.CargoHold,
                ShipUpgradeType.Engine,
                ShipUpgradeType.Winch,
                ShipUpgradeType.Hull,
                ShipUpgradeType.Sonar,
            };

            float topY = 0.840f;
            float rowH = 0.148f;
            float gap = 0.012f;
            for (int i = 0; i < list.Length; i++)
            {
                var uType = list[i];
                int lv = p.GetUpgradeLevel(uType);
                int cost = lv < 5 ? GameDefs.GetUpgradeCost(uType, lv) : 0;
                bool canAfford = cost > 0 && p.Gold >= cost;

                float yMax = topY - i * (rowH + gap);
                float yMin = yMax - rowH;
                var row = UiKit.CreateSkinPanel("Upg_" + uType, _modalCard,
                    canAfford ? "UI/ui_card_gold" : "UI/ui_card_cream", Color.white, true);
                row.rectTransform.SetAnchors(0.05f, yMin, 0.95f, yMax);

                var title = UiKit.CreateText("Title", row.transform,
                    $"{GameDefs.GetUpgradeTitle(uType)}   Lv.{lv}/5", 30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
                title.rectTransform.SetAnchors(0.045f, 0.50f, 0.65f, 0.92f);

                var desc = UiKit.CreateText("Desc", row.transform,
                    GameDefs.GetUpgradeBenefitDesc(uType, lv), 25, UiKit.InkSub, TextAnchor.MiddleLeft, true, false);
                desc.rectTransform.SetAnchors(0.045f, 0.10f, 0.65f, 0.50f);

                var btn = UiKit.CreatePriceButton("BuyBtn", row.transform, "升级", cost, canAfford, () =>
                {
                    if (_app.Progress.TryBuyUpgrade(uType, out int spent, out int newLv))
                    {
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.92f);
                        PlatformService.VibrateMedium();
                        _app.Save();
                        UiKit.SpawnFloatingToast($"{GameDefs.GetUpgradeTitle(uType)} Lv.{newLv}！", new Vector2(0f, 180f),
                            UiKit.BrightGold, 34);
                        Refresh();
                    }
                    else
                    {
                        UiKit.SpawnFloatingToast("资金不足", new Vector2(0f, 120f), new Color(1f, 0.78f, 0.42f), 28);
                    }
                });
                btn.GetComponent<RectTransform>().SetAnchors(0.67f, 0.14f, 0.96f, 0.86f);
            }
        }

        void BuildCodexModal()
        {
            var p = _app.Progress;
            UiKit.CreateRibbonHeader(_modalCard, $"深 海 藏 馆 ({p.CountDiscoveredCodex()}/{GameDefs.Loots.Length})", "UI/ui_banner_ocean");
            UiKit.CreateCloseOctagon(_modalCard, CloseModal);

            var sub = UiKit.CreateText("Sub", _modalCard, "首获新宝物额外奖励 ¥400 ~ ¥2,500", 25,
                UiKit.InkSub, TextAnchor.MiddleCenter, true, false);
            sub.rectTransform.SetAnchors(0.05f, 0.858f, 0.95f, 0.905f);

            int cols = 3;
            int rows = 4;
            float left = 0.045f, right = 0.955f, top = 0.848f, bot = 0.045f;
            float cw = (right - left) / cols;
            float ch = (top - bot) / rows;

            for (int i = 0; i < GameDefs.Loots.Length; i++)
            {
                var def = GameDefs.Loots[i];
                var entry = p.GetOrCreateCodex(def.Id);
                int r = i / cols;
                int c = i % cols;
                float x0 = left + c * cw + 0.008f;
                float x1 = left + (c + 1) * cw - 0.008f;
                float y1 = top - r * ch - 0.008f;
                float y0 = top - (r + 1) * ch + 0.008f;

                var tile = UiKit.CreateSkinPanel("Codex_" + def.Id, _modalCard,
                    entry.Discovered && def.Rarity == LootRarity.Mythic ? "UI/ui_card_gold" : "UI/ui_card_cream", Color.white, true);
                tile.rectTransform.SetAnchors(x0, y0, x1, y1);

                var ic = UiKit.CreateImage("Icon", tile.transform, UiKit.LoadArtSprite("Sprites/" + def.SpriteName),
                    entry.Discovered ? Color.white : new Color(0.14f, 0.18f, 0.22f, 0.82f));
                ic.raycastTarget = false;
                ic.rectTransform.SetAnchors(0.14f, 0.42f, 0.86f, 0.94f);

                Color rarCol = GetRarityColor(def.Rarity);
                var nameTxt = UiKit.CreateText("Name", tile.transform,
                    entry.Discovered ? def.Name : "未发现", 25,
                    entry.Discovered ? UiKit.InkDark : UiKit.InkSub, TextAnchor.MiddleCenter, true, false);
                nameTxt.rectTransform.SetAnchors(0.03f, 0.21f, 0.97f, 0.41f);

                string meta = entry.Discovered
                    ? $"¥{entry.BestValue:N0}"
                    : GameDefs.GetRarityName(def.Rarity);
                var metaTxt = UiKit.CreateText("Meta", tile.transform, meta, 24,
                    entry.Discovered ? rarCol : UiKit.InkSub, TextAnchor.MiddleCenter, true, false);
                metaTxt.rectTransform.SetAnchors(0.02f, 0.03f, 0.98f, 0.22f);
            }
        }

        void BuildZonesModal()
        {
            UiKit.CreateRibbonHeader(_modalCard, "暗 潮 海 域 航 图", "UI/ui_banner_ocean");
            UiKit.CreateCloseOctagon(_modalCard, CloseModal);

            var p = _app.Progress;
            float topY = 0.875f;
            float rowH = 0.185f;
            float gap = 0.02f;

            for (int i = 0; i < GameDefs.SeaZones.Length; i++)
            {
                var z = GameDefs.SeaZones[i];
                bool unlocked = i <= p.UnlockedZoneMax;
                bool selected = i == p.SelectedZoneIndex;
                bool nextUnlock = i == p.UnlockedZoneMax + 1;

                float y1 = topY - i * (rowH + gap);
                float y0 = y1 - rowH;
                var row = UiKit.CreateSkinPanel("Zone_" + z.Id, _modalCard,
                    selected ? "UI/ui_card_gold" : "UI/ui_card_cream", Color.white, true);
                row.rectTransform.SetAnchors(0.05f, y0, 0.95f, y1);

                var title = UiKit.CreateText("Title", row.transform,
                    $"海域 {i + 1} · {z.Name}   ×{z.ValueMultiplier:0.0}", 30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
                title.rectTransform.SetAnchors(0.045f, 0.54f, 0.66f, 0.92f);

                var sub = UiKit.CreateText("Sub", row.transform,
                    $"沉船 {z.WreckCount} 座 · 大红率 {(int)(z.MythicChance * 100)}%", 25,
                    UiKit.InkSub, TextAnchor.MiddleLeft, true, false);
                sub.rectTransform.SetAnchors(0.045f, 0.14f, 0.66f, 0.52f);

                if (selected)
                {
                    var badge = UiKit.CreateSkinButton("Sel", row.transform, "UI/ui_btn_jade", "当前出航", Color.white, 26, CloseModal);
                    badge.GetComponent<RectTransform>().SetAnchors(0.68f, 0.20f, 0.96f, 0.80f);
                }
                else if (unlocked)
                {
                    int idx = i;
                    var pick = UiKit.CreateSkinButton("Pick", row.transform, "UI/ui_btn_ocean", "切换海域", Color.white, 26, () =>
                    {
                        _app.Progress.SelectedZoneIndex = idx;
                        _app.Save();
                        CloseModal();
                        Refresh();
                        UiKit.SpawnFloatingToast($"已切换：{z.Name}", new Vector2(0f, 160f), UiKit.BrightJade, 32);
                    });
                    pick.GetComponent<RectTransform>().SetAnchors(0.68f, 0.20f, 0.96f, 0.80f);
                }
                else if (nextUnlock)
                {
                    int idx = i;
                    bool canAfford = p.Gold >= z.UnlockCost;
                    var unlockBtn = UiKit.CreatePriceButton("Unlock", row.transform, "解锁", z.UnlockCost, canAfford, () =>
                    {
                        if (_app.Progress.TryUnlockZone(idx, out _))
                        {
                            AudioManager.Instance?.PlayHighReward("sfx_fanfare", 0.92f);
                            _app.Save();
                            Refresh();
                            UiKit.SpawnFloatingToast($"解锁海域：{z.Name}！", new Vector2(0f, 180f), UiKit.BrightGold, 32);
                        }
                        else
                        {
                            UiKit.SpawnFloatingToast("资金不足", new Vector2(0f, 140f), new Color(1f, 0.78f, 0.42f), 28);
                        }
                    });
                    unlockBtn.GetComponent<RectTransform>().SetAnchors(0.68f, 0.16f, 0.96f, 0.84f);
                }
                else
                {
                    var locked = UiKit.CreateText("Lock", row.transform, "需先解锁前海域", 24, UiKit.InkSub, TextAnchor.MiddleCenter, true, false);
                    locked.rectTransform.SetAnchors(0.68f, 0.20f, 0.96f, 0.80f);
                }
            }
        }

        void BuildProfileModal()
        {
            UiKit.CreateRibbonHeader(_modalCard, "船 长 个 人 中 心", "UI/ui_banner_ocean");
            UiKit.CreateCloseOctagon(_modalCard, CloseModal);

            var idCard = UiKit.CreateSkinPanel("IdCard", _modalCard, "UI/ui_card_cream", Color.white, true);
            idCard.rectTransform.SetAnchors(0.06f, 0.72f, 0.94f, 0.88f);

            var idTxt = UiKit.CreateText("IdTxt", idCard.transform,
                $"玩家ID：{PlatformService.ShortPlayerId}\n单局最高：¥{_app.Progress.BestSingleHaul:N0}",
                26, UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
            idTxt.rectTransform.SetAnchors(0.05f, 0.12f, 0.70f, 0.88f);

            var copyBtn = UiKit.CreateSkinButton("CopyId", idCard.transform, "UI/ui_btn_ocean", "复制ID", Color.white, 26, () =>
            {
                PlatformService.CopyToClipboard(PlatformService.ShortPlayerId, () =>
                    UiKit.SpawnFloatingToast("玩家ID已复制", new Vector2(0f, 160f), UiKit.BrightJade, 28));
            });
            copyBtn.GetComponent<RectTransform>().SetAnchors(0.72f, 0.22f, 0.96f, 0.78f);

            bool bgmOn = !(AudioManager.Instance?.BgmMuted ?? false);
            bool sfxOn = !(AudioManager.Instance?.SfxMuted ?? false);
            bool hapOn = PlatformService.HapticEnabled;

            var bgmBtn = UiKit.CreateSkinButton("BgmToggle", _modalCard, bgmOn ? "UI/ui_btn_jade" : "UI/ui_btn_coral",
                bgmOn ? "背景音乐：开" : "背景音乐：关", Color.white, 30, () =>
                {
                    bool nextMuted = !(AudioManager.Instance?.BgmMuted ?? false);
                    AudioManager.Instance?.SetBgmMuted(nextMuted);
                    _app.Progress.BgmMuted = nextMuted;
                    _app.Save();
                    RebuildModalBody();
                });
            bgmBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.56f, 0.92f, 0.66f);

            var sfxBtn = UiKit.CreateSkinButton("SfxToggle", _modalCard, sfxOn ? "UI/ui_btn_jade" : "UI/ui_btn_coral",
                sfxOn ? "游戏音效：开" : "游戏音效：关", Color.white, 30, () =>
                {
                    bool nextMuted = !(AudioManager.Instance?.SfxMuted ?? false);
                    AudioManager.Instance?.SetSfxMuted(nextMuted);
                    _app.Progress.SfxMuted = nextMuted;
                    _app.Save();
                    RebuildModalBody();
                });
            sfxBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.43f, 0.92f, 0.53f);

            var hapBtn = UiKit.CreateSkinButton("HapticToggle", _modalCard, hapOn ? "UI/ui_btn_jade" : "UI/ui_btn_coral",
                hapOn ? "触感震动：开" : "触感震动：关", Color.white, 30, () =>
                {
                    PlatformService.SetHapticEnabled(!PlatformService.HapticEnabled);
                    RebuildModalBody();
                });
            hapBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.30f, 0.92f, 0.40f);

            var shareBtn = UiKit.CreateSkinButton("ShareBtn", _modalCard, "UI/ui_btn_amber", "分享战绩给好友", Color.white, 30, () =>
            {
                string msg = _app.Progress.BestSingleHaul > 0
                    ? $"我在《暗潮摸金船》单局极限撤离带出 ¥{_app.Progress.BestSingleHaul:N0} 传世大红，你敢出海吗？"
                    : CloudConfig.ShareTitle;
                PlatformService.ShareToFriend(msg);
                UiKit.SpawnFloatingToast("已唤起微信分享", new Vector2(0f, 140f), UiKit.BrightGold, 28);
            });
            shareBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.17f, 0.92f, 0.27f);

            // 底部整行纯净动态版本号（静默绑定 5 连点 GM 认领码与诊断窗）
            var verRow = UiKit.CreateRect("VersionRow", _modalCard);
            verRow.SetAnchors(0.08f, 0.04f, 0.92f, 0.13f);
            var verHit = verRow.gameObject.AddComponent<Image>();
            verHit.color = new Color(1f, 1f, 1f, 0.001f);
            var verBtn = verRow.gameObject.AddComponent<Button>();
            verBtn.targetGraphic = verHit;
            verBtn.onClick.AddListener(OnSecretGmTap);
            var verTxt = UiKit.CreateText("VerTxt", verRow, $"暗潮摸金船 {AppVersionInfo.Display}", 25,
                UiKit.InkSub, TextAnchor.MiddleCenter, true, false);
            UiKit.Stretch(verTxt.rectTransform);

            // 仅开发工具 / 远程授权 GM 允许显示清档与加金测试钮
            if (PlatformService.GmAllowed)
            {
                var gmGold = UiKit.CreateSkinButton("GmGold", _modalCard, "UI/ui_btn_ocean", "GM +¥20k", Color.white, 24, () =>
                {
                    _app.Progress.Gold += 20000;
                    _app.Save();
                    Refresh();
                    UiKit.SpawnFloatingToast("GM +¥20,000", new Vector2(0f, 160f), UiKit.BrightJade, 28);
                });
                gmGold.GetComponent<RectTransform>().SetAnchors(0.08f, 0.04f, 0.34f, 0.12f);

                var gmWipe = UiKit.CreateSkinButton("GmWipe", _modalCard, "UI/ui_btn_coral", "GM 重置档", Color.white, 24, () =>
                {
                    _ = PlatformService.ExecuteGmWipeSaveAsync(() => _app.ResetFreshProgress(), null);
                    CloseModal();
                });
                gmWipe.GetComponent<RectTransform>().SetAnchors(0.66f, 0.04f, 0.92f, 0.12f);
            }
        }

        async void OnSecretGmTap()
        {
            if (_gmFiveTap.RecordTap(Time.unscaledTime))
            {
                var res = await PlatformService.RequestClaimCodeAsync();
                if (res != null && res.Ok && !string.IsNullOrEmpty(res.ClaimCode))
                {
                    PlatformService.CopyToClipboard(res.ClaimCode);
                    UiKit.SpawnFloatingToast($"认领码已复制：{res.ClaimCode}", new Vector2(0f, 180f), UiKit.BrightGold, 30);
                }
            }
        }

        public static Color GetRarityColor(LootRarity r) => r switch
        {
            LootRarity.Common => new Color(0.05f, 0.44f, 0.22f, 1f),
            LootRarity.Rare => new Color(0.06f, 0.36f, 0.72f, 1f),
            LootRarity.Epic => new Color(0.50f, 0.14f, 0.72f, 1f),
            LootRarity.Mythic => new Color(0.80f, 0.10f, 0.08f, 1f),
            _ => UiKit.InkDark,
        };
    }
}
