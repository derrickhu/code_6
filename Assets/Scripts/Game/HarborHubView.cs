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
    /// 《暗潮摸金船》迷雾码头旗舰主城：
    /// - 全屏《渔帆暗涌》油画风灯塔码头 + 轻晃实景摸金船；
    /// - 极简零堆砌顶栏（避让右侧微信胶囊）+ 中央实时船况/海域条 + 底部「出海摸金」主钮与三功能卡；
    /// - 船坞五大改装、12 件异形百宝藏馆、4 大递进海域航图、纯净档案与 5 连点 GM 认领码。
    /// </summary>
    public sealed class HarborHubView : MonoBehaviour
    {
        BlueDiverApp _app;
        RectTransform _safeTopRow;
        RectTransform _boatRt;
        Image _lanternGlow;

        Text _goldText;
        Text _voyageText;
        Text _zoneBadgeText;
        Text _shipSpecsText;
        Text _recordText;
        Text _launchBtnLabel;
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

            // 1. 全屏灯塔码头背景
            var bg = UiKit.CreateImage("HarborBg", transform, UiKit.LoadArtSprite("Bg/bg_harbor_dock"));
            UiKit.Stretch(bg.rectTransform);
            bg.preserveAspect = false;
            bg.raycastTarget = false;

            // 中心水面微暗暖灯晕（复用真实光学手绘辉光，零程序画圆）
            _lanternGlow = UiKit.CreateImage("LanternGlow", transform, UiKit.LoadArtSprite("Vfx/fx_wreck_glint"), new Color(1f, 0.80f, 0.42f, 0.42f));
            _lanternGlow.raycastTarget = false;
            _lanternGlow.rectTransform.SetAnchors(0.18f, 0.34f, 0.82f, 0.66f);

            // 2. 中央泊港实景摸金船（呼吸轻晃）
            var boatImg = UiKit.CreateImage("DockedBoat", transform, UiKit.LoadArtSprite("Sprites/boat_trawler"));
            boatImg.raycastTarget = false;
            _boatRt = boatImg.rectTransform;
            _boatRt.SetAnchors(0.32f, 0.38f, 0.68f, 0.65f);

            // 3. 顶部安全区资源栏（左对齐，右侧完全让给微信胶囊）
            _safeTopRow = UiKit.CreateRect("SafeTopRow", transform);
            ApplyTopSafeLayout();
            PortraitViewport.SafeAreaChanged += ApplyTopSafeLayout;

            _goldText = UiKit.CreateCurrencyPill("GoldPill", _safeTopRow, "UI/Studio/Pills/pill_obsidian",
                "UI/Icons/icon_coin", "¥450", new Color(1f, 0.90f, 0.48f), () => OpenModal("upgrade"));
            _goldText.rectTransform.parent.GetComponent<RectTransform>().SetAnchors(0.03f, 0.08f, 0.36f, 0.92f);

            var voyPill = UiKit.CreateSkinPanel("VoyagePill", _safeTopRow, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            voyPill.raycastTarget = false;
            voyPill.rectTransform.SetAnchors(0.38f, 0.08f, 0.61f, 0.92f);
            _voyageText = UiKit.CreateText("Val", voyPill.transform, "第 1 航次", 26, new Color(0.84f, 0.95f, 0.98f),
                TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_voyageText.rectTransform, 8f, 4f, 8f, 4f);

            var cfgBtn = UiKit.CreateSkinButton("SettingsBtn", _safeTopRow, "UI/Studio/Pills/pill_obsidian", "设置",
                new Color(0.92f, 0.95f, 0.98f), 26, () => OpenModal("profile"));
            cfgBtn.GetComponent<RectTransform>().SetAnchors(0.63f, 0.08f, 0.78f, 0.92f);

            // 4. 上中段：铆钉暗铁镶金铜航海航标牌（9-Slice 实体手绘底板，零裸色矩形！）
            var specPlate = UiKit.CreateSkinPanel("SpecPlate", transform, "UI/ui_hud_dark_plate", Color.white, true);
            specPlate.rectTransform.SetAnchors(0.05f, 0.692f, 0.95f, 0.848f);

            _zoneBadgeText = UiKit.CreateText("ZoneName", specPlate.transform, "海域 I · 迷雾浅礁（宝物 ×1.0）", 31,
                new Color(1f, 0.88f, 0.50f), TextAnchor.MiddleLeft, true, true);
            _zoneBadgeText.rectTransform.SetAnchors(0.07f, 0.56f, 0.69f, 0.86f);

            var switchZoneBtn = UiKit.CreateSkinButton("SwitchZoneBtn", specPlate.transform, "UI/ui_btn_ocean", "切海域",
                Color.white, 26, () => OpenModal("zones"));
            switchZoneBtn.GetComponent<RectTransform>().SetAnchors(0.70f, 0.55f, 0.93f, 0.86f);

            _shipSpecsText = UiKit.CreateText("Specs", specPlate.transform, "船舱 4×4(14格) · 耐久 3 · 引擎 Lv.1", 25,
                new Color(0.78f, 0.94f, 0.98f), TextAnchor.MiddleLeft, false, true);
            _shipSpecsText.rectTransform.SetAnchors(0.07f, 0.31f, 0.93f, 0.54f);

            _recordText = UiKit.CreateText("Record", specPlate.transform, "历史单局最高：¥0 · 目标：摸出传世大红安全返港！", 24,
                new Color(0.96f, 0.76f, 0.44f), TextAnchor.MiddleLeft, false, true);
            _recordText.rectTransform.SetAnchors(0.07f, 0.12f, 0.93f, 0.32f);

            // 5. 底部整洁操控坞（主 CTA + 3 功能卡，绝无杂乱贴片）
            var launchBtn = UiKit.CreateSkinButton("LaunchBtn", transform, "UI/ui_btn_jade", "出海摸金 · 探照迷雾浅礁",
                Color.white, 38, () => _app.StartVoyage());
            var launchRt = launchBtn.GetComponent<RectTransform>();
            launchRt.SetAnchors(0.10f, 0.175f, 0.90f, 0.265f);
            UiKit.AttachSheenSweep(launchRt);
            _launchBtnLabel = launchBtn.GetComponentInChildren<Text>();

            // 三列底部功能钮
            var upgBtn = UiKit.CreateSkinButton("UpgradeTab", transform, "UI/ui_btn_amber", "船坞改装",
                new Color(1f, 0.98f, 0.90f), 30, () => OpenModal("upgrade"));
            upgBtn.GetComponent<RectTransform>().SetAnchors(0.05f, 0.068f, 0.345f, 0.148f);
            var dot = UiKit.CreateImage("RedDot", upgBtn.transform, UiKit.LoadArtSprite("UI/Studio/Pills/pill_crimson"), Color.white);
            dot.raycastTarget = false;
            dot.rectTransform.SetAnchors(0.68f, 0.72f, 0.99f, 1.04f);
            var dotTxt = UiKit.CreateText("T", dot.transform, "可升", 24, new Color(1f, 0.96f, 0.80f), TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(dotTxt.rectTransform);
            _upgradeDot = dot.gameObject;

            var codexBtn = UiKit.CreateSkinButton("CodexTab", transform, "UI/ui_btn_ocean", "百宝藏馆 0/12",
                Color.white, 28, () => OpenModal("codex"));
            codexBtn.GetComponent<RectTransform>().SetAnchors(0.365f, 0.068f, 0.655f, 0.148f);
            _codexCountText = codexBtn.GetComponentInChildren<Text>();

            var zoneBtn = UiKit.CreateSkinButton("ZonesTab", transform, "UI/ui_btn_ocean", "海域航图",
                Color.white, 30, () => OpenModal("zones"));
            zoneBtn.GetComponent<RectTransform>().SetAnchors(0.675f, 0.068f, 0.95f, 0.148f);

            // 6. 弹窗遮罩与底板
            var backdrop = UiKit.CreatePanel("ModalBackdrop", transform, new Color(0.02f, 0.06f, 0.11f, 0.80f), false);
            UiKit.Stretch(backdrop.rectTransform);
            var bgBtn = backdrop.gameObject.AddComponent<Button>();
            bgBtn.targetGraphic = backdrop;
            bgBtn.onClick.AddListener(CloseModal);
            _modalBackdrop = backdrop.gameObject;

            var card = UiKit.CreateSkinPanel("ModalCard", backdrop.transform, "UI/ui_panel_maritime", Color.white, true);
            _modalCard = card.rectTransform;
            _modalCard.SetAnchors(0.05f, 0.13f, 0.95f, 0.86f);
            UiKit.AttachModalPop(card.gameObject);
            _modalBackdrop.SetActive(false);
        }

        void OnDestroy()
        {
            PortraitViewport.SafeAreaChanged -= ApplyTopSafeLayout;
        }

        void ApplyTopSafeLayout()
        {
            if (_safeTopRow == null) return;
            float topFrac = Mathf.Clamp(PortraitViewport.TopSafeDesignPx / PortraitViewport.DesignH, 0.028f, 0.115f);
            _safeTopRow.SetAnchors(0f, 1f - topFrac - 0.056f, 1f, 1f - topFrac);
        }

        void Update()
        {
            float t = Time.unscaledTime;
            if (_boatRt != null)
            {
                float bob = Mathf.Sin(t * 2.0f) * 0.008f;
                float tilt = Mathf.Sin(t * 1.4f) * 2.2f;
                _boatRt.SetAnchors(0.32f, 0.38f + bob, 0.68f, 0.65f + bob);
                _boatRt.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }
            if (_lanternGlow != null)
            {
                var c = _lanternGlow.color;
                c.a = 0.20f + 0.07f * Mathf.Sin(t * 3.1f);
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
            _zoneBadgeText.text = $"海域 {zone.Index + 1} · {zone.Name}（×{zone.ValueMultiplier:0.0}）";
            _shipSpecsText.text = $"船舱 {cols}×{rows}({usable}格) · {GameDefs.GetCannonBarrelCount(p.WinchLevel)}联鱼叉炮 Lv.{p.WinchLevel} · 耐久 {GameDefs.GetMaxHullHp(p.HullLevel)}";
            _recordText.text = p.BestSingleHaul > 0
                ? $"最高单局撤离：¥{p.BestSingleHaul:N0} · 藏馆 {p.CountDiscoveredCodex()}/{GameDefs.Loots.Length}"
                : "开船自动开炮屠海怪，贴近沉船拉链抢大红，冲回灯塔暴富改炮！";
            _launchBtnLabel.text = $"出海摸金 · {zone.Name}";
            _codexCountText.text = $"藏馆 {p.CountDiscoveredCodex()}/{GameDefs.Loots.Length}";

            // 红点提示：任一改装可立即买得起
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
            var bal = UiKit.CreateText("Bal", _modalCard, $"可用资金：¥{p.Gold:N0}（引擎 Lv.3 起缩至 1 格腾宝位！）", 26,
                UiKit.InkCaramel, TextAnchor.MiddleCenter, true, false);
            bal.rectTransform.SetAnchors(0.06f, 0.85f, 0.94f, 0.91f);

            ShipUpgradeType[] list =
            {
                ShipUpgradeType.CargoHold,
                ShipUpgradeType.Engine,
                ShipUpgradeType.Winch,
                ShipUpgradeType.Hull,
                ShipUpgradeType.Sonar,
            };

            float topY = 0.835f;
            float rowH = 0.146f;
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
                title.rectTransform.SetAnchors(0.04f, 0.50f, 0.64f, 0.92f);

                var desc = UiKit.CreateText("Desc", row.transform,
                    GameDefs.GetUpgradeBenefitDesc(uType, lv), 24, UiKit.InkSub, TextAnchor.MiddleLeft, false, false);
                desc.rectTransform.SetAnchors(0.04f, 0.10f, 0.64f, 0.50f);

                var btn = UiKit.CreatePriceButton("BuyBtn", row.transform, "升级", cost, canAfford, () =>
                {
                    if (_app.Progress.TryBuyUpgrade(uType, out int spent, out int newLv))
                    {
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.92f);
                        PlatformService.VibrateMedium();
                        _app.Save();
                        UiKit.SpawnFloatingToast($"{GameDefs.GetUpgradeTitle(uType)} 升至 Lv.{newLv}！", new Vector2(0f, 180f),
                            new Color(1f, 0.92f, 0.45f), 34);
                        Refresh();
                    }
                    else
                    {
                        UiKit.SpawnFloatingToast("资金不足，出海摸一趟大红立刻就能升级！", new Vector2(0f, 120f),
                            new Color(1f, 0.76f, 0.42f), 28);
                    }
                });
                btn.GetComponent<RectTransform>().SetAnchors(0.67f, 0.14f, 0.96f, 0.86f);
            }
        }

        void BuildCodexModal()
        {
            var p = _app.Progress;
            UiKit.CreateRibbonHeader(_modalCard, $"深 海 百 宝 藏 馆（{p.CountDiscoveredCodex()}/{GameDefs.Loots.Length}）", "UI/ui_banner_ocean");
            UiKit.CreateCloseOctagon(_modalCard, CloseModal);

            var sub = UiKit.CreateText("Sub", _modalCard, "首次成功撤离带回新珍宝，额外发放 ¥400 ~ ¥2,500 首获金赏！", 24,
                UiKit.InkSub, TextAnchor.MiddleCenter, false, false);
            sub.rectTransform.SetAnchors(0.05f, 0.855f, 0.95f, 0.905f);

            int cols = 3;
            int rows = 4;
            float left = 0.045f, right = 0.955f, top = 0.845f, bot = 0.045f;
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
                    entry.Discovered ? Color.white : new Color(0.12f, 0.16f, 0.20f, 0.78f));
                ic.raycastTarget = false;
                ic.rectTransform.SetAnchors(0.14f, 0.42f, 0.86f, 0.94f);

                Color rarCol = GetRarityColor(def.Rarity);
                var nameTxt = UiKit.CreateText("Name", tile.transform,
                    entry.Discovered ? def.Name : "？？？", 25,
                    entry.Discovered ? UiKit.InkDark : UiKit.InkSub, TextAnchor.MiddleCenter, true, false);
                nameTxt.rectTransform.SetAnchors(0.03f, 0.21f, 0.97f, 0.41f);

                string meta = entry.Discovered
                    ? $"{def.ShapeLabel} ¥{entry.BestValue:N0}"
                    : $"{GameDefs.GetRarityName(def.Rarity)}·{def.ShapeLabel}";
                var metaTxt = UiKit.CreateText("Meta", tile.transform, meta, 24,
                    entry.Discovered ? rarCol : UiKit.InkSub, TextAnchor.MiddleCenter, true, false);
                metaTxt.rectTransform.SetAnchors(0.02f, 0.03f, 0.98f, 0.22f);
            }
        }

        void BuildZonesModal()
        {
            UiKit.CreateRibbonHeader(_modalCard, "四 大 暗 潮 海 域 航 图", "UI/ui_banner_ocean");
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
                    $"海域 {i + 1} · {z.Name}   （估值 ×{z.ValueMultiplier:0.0}）", 30, UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
                title.rectTransform.SetAnchors(0.04f, 0.56f, 0.66f, 0.92f);

                var sub = UiKit.CreateText("Sub", row.transform,
                    $"{z.Subtitle} · 沉船 {z.WreckCount} 座 · 大红率 {(int)(z.MythicChance * 100)}%", 24,
                    UiKit.InkSub, TextAnchor.MiddleLeft, false, false);
                sub.rectTransform.SetAnchors(0.04f, 0.14f, 0.66f, 0.54f);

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
                        UiKit.SpawnFloatingToast($"已切换目标海域：{z.Name}！", new Vector2(0f, 160f), new Color(0.68f, 0.98f, 1f), 32);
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
                            UiKit.SpawnFloatingToast($"新海域解锁：{z.Name}！宝物价值暴涨！", new Vector2(0f, 180f), new Color(1f, 0.92f, 0.45f), 32);
                        }
                        else
                        {
                            UiKit.SpawnFloatingToast("资金不足，再捞一船大红即可解锁！", new Vector2(0f, 140f), new Color(1f, 0.76f, 0.42f), 28);
                        }
                    });
                    unlockBtn.GetComponent<RectTransform>().SetAnchors(0.68f, 0.16f, 0.96f, 0.84f);
                }
                else
                {
                    var locked = UiKit.CreateText("Lock", row.transform, "需先解锁前序海域", 24, UiKit.InkSub, TextAnchor.MiddleCenter, true, false);
                    locked.rectTransform.SetAnchors(0.68f, 0.20f, 0.96f, 0.80f);
                }
            }
        }

        void BuildProfileModal()
        {
            UiKit.CreateRibbonHeader(_modalCard, "船 长 档 案 与 设 置", "UI/ui_banner_ocean");
            UiKit.CreateCloseOctagon(_modalCard, CloseModal);

            var idCard = UiKit.CreateSkinPanel("IdCard", _modalCard, "UI/ui_card_cream", Color.white, true);
            idCard.rectTransform.SetAnchors(0.06f, 0.72f, 0.94f, 0.88f);

            var idTxt = UiKit.CreateText("IdTxt", idCard.transform,
                $"玩家ID：{PlatformService.ShortPlayerId}\n版本：{AppVersionInfo.Display} · {PlatformService.CloudSyncSummary}",
                26, UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
            idTxt.rectTransform.SetAnchors(0.05f, 0.12f, 0.70f, 0.88f);

            // 隐藏 5 连点 GM 认领码入口（使用统一包 FiveTapTrigger）
            var tapZone = idCard.gameObject.AddComponent<Button>();
            tapZone.targetGraphic = idCard;
            tapZone.onClick.AddListener(OnSecretGmTap);

            var copyBtn = UiKit.CreateSkinButton("CopyId", idCard.transform, "UI/ui_btn_ocean", "复制ID", Color.white, 26, () =>
            {
                PlatformService.CopyToClipboard(PlatformService.ShortPlayerId, () =>
                    UiKit.SpawnFloatingToast("玩家ID已复制！", new Vector2(0f, 160f), new Color(0.76f, 1f, 0.86f), 28));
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
                sfxOn ? "船舱与打捞音效：开" : "船舱与打捞音效：关", Color.white, 30, () =>
                {
                    bool nextMuted = !(AudioManager.Instance?.SfxMuted ?? false);
                    AudioManager.Instance?.SetSfxMuted(nextMuted);
                    _app.Progress.SfxMuted = nextMuted;
                    _app.Save();
                    RebuildModalBody();
                });
            sfxBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.43f, 0.92f, 0.53f);

            var hapBtn = UiKit.CreateSkinButton("HapticToggle", _modalCard, hapOn ? "UI/ui_btn_jade" : "UI/ui_btn_coral",
                hapOn ? "触感震动反馈：开" : "触感震动反馈：关", Color.white, 30, () =>
                {
                    PlatformService.SetHapticEnabled(!PlatformService.HapticEnabled);
                    RebuildModalBody();
                });
            hapBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.30f, 0.92f, 0.40f);

            var shareBtn = UiKit.CreateSkinButton("ShareBtn", _modalCard, "UI/ui_btn_amber", "分享炫耀最高摸金战绩", Color.white, 30, () =>
            {
                string msg = _app.Progress.BestSingleHaul > 0
                    ? $"我在《暗潮摸金船》单局极限撤离带出 ¥{_app.Progress.BestSingleHaul:N0} 传世大红，你敢出海吗？"
                    : CloudConfig.ShareTitle;
                PlatformService.ShareToFriend(msg);
                UiKit.SpawnFloatingToast("已唤起微信分享！", new Vector2(0f, 140f), new Color(1f, 0.92f, 0.45f), 28);
            });
            shareBtn.GetComponent<RectTransform>().SetAnchors(0.08f, 0.17f, 0.92f, 0.27f);

            // 仅开发工具 / 远程授权 GM 允许显示清档与加金测试钮
            if (PlatformService.GmAllowed)
            {
                var gmGold = UiKit.CreateSkinButton("GmGold", _modalCard, "UI/ui_btn_ocean", "GM +¥20,000", Color.white, 26, () =>
                {
                    _app.Progress.Gold += 20000;
                    _app.Save();
                    Refresh();
                    UiKit.SpawnFloatingToast("GM 注入 ¥20,000！", new Vector2(0f, 160f), new Color(0.65f, 1f, 0.85f), 28);
                });
                gmGold.GetComponent<RectTransform>().SetAnchors(0.08f, 0.05f, 0.48f, 0.13f);

                var gmWipe = UiKit.CreateSkinButton("GmWipe", _modalCard, "UI/ui_btn_coral", "GM 重置新档", Color.white, 26, () =>
                {
                    _ = PlatformService.ExecuteGmWipeSaveAsync(() => _app.ResetFreshProgress(), null);
                    CloseModal();
                });
                gmWipe.GetComponent<RectTransform>().SetAnchors(0.52f, 0.05f, 0.92f, 0.13f);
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
                    UiKit.SpawnFloatingToast($"GM 认领码已复制：{res.ClaimCode}", new Vector2(0f, 180f), new Color(1f, 0.94f, 0.50f), 30);
                }
            }
        }

        public static Color GetRarityColor(LootRarity r) => r switch
        {
            LootRarity.Common => new Color(0.07f, 0.41f, 0.22f, 1f),
            LootRarity.Rare => new Color(0.08f, 0.38f, 0.68f, 1f),
            LootRarity.Epic => new Color(0.48f, 0.16f, 0.68f, 1f),
            LootRarity.Mythic => new Color(0.76f, 0.12f, 0.10f, 1f),
            _ => UiKit.InkSub,
        };
    }
}
