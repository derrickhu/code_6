using System;
using BlueDiver.Platform;
using BlueDiver.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace BlueDiver.Game
{
    /// <summary>
    /// 《暗潮摸金船》v8.0 海上无缝船坞改装弹窗 & 船毁护金复活弹窗（Partial 2/2）：
    /// - 卸完货点一下右下「船坞改装」，不用切回主城即可当场升级【侧舷重炮 2→6 门】【秘宝货舱】【钢铁船甲】【破浪风帆】【重击声呐】；
    /// - 全暗海铜木高对比风格，弹出时隐藏底层战斗 HUD 与血条，杜绝任何跨层文本碰撞！
    /// </summary>
    public sealed partial class VoyageSeaView
    {
        GameObject _dockShipyardModal;
        Text _dockGoldText;
        RectTransform _dockRowsRoot;

        GameObject _rescueModal;
        Text _rescueDescText;

        void BuildPausedOverlays()
        {
            BuildDockShipyardModal();
            BuildSinkingRescueModal();
        }

        void BuildDockShipyardModal()
        {
            var bg = UiKit.CreatePanel("DockShipyardModal", transform, new Color(0.02f, 0.05f, 0.09f, 0.84f), false);
            UiKit.Stretch(bg.rectTransform);
            var bgBtn = bg.gameObject.AddComponent<Button>();
            bgBtn.targetGraphic = bg;
            bgBtn.onClick.AddListener(CloseDockShipyardModal);
            _dockShipyardModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.05f, 0.11f, 0.95f, 0.88f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "海 上 船 坞 实 时 改 装", "UI/ui_banner_warm");
            UiKit.CreateCloseOctagon(card.transform, CloseDockShipyardModal);

            _dockGoldText = UiKit.CreateText("GoldBal", card.transform, "可用金币：¥450", 28,
                UiKit.InkCaramel, TextAnchor.MiddleCenter, true, false);
            _dockGoldText.rectTransform.SetAnchors(0.06f, 0.855f, 0.94f, 0.910f);

            _dockRowsRoot = UiKit.CreateRect("RowsRoot", card.transform);
            _dockRowsRoot.SetAnchors(0.045f, 0.135f, 0.955f, 0.845f);

            var backHubBtn = UiKit.CreateSkinButton("BackHarborBtn", card.transform, "UI/ui_btn_ocean",
                "返回主城码头", UiKit.BrightIvory, 26, () =>
                {
                    CloseDockShipyardModal();
                    _app.Save();
                    _app.ShowHarborHub();
                });
            backHubBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.032f, 0.48f, 0.112f);

            var resumeBtn = UiKit.CreateSkinButton("ResumeSeaBtn", card.transform, "UI/ui_btn_jade",
                "继续航行开炮", UiKit.BrightIvory, 28, CloseDockShipyardModal);
            resumeBtn.GetComponent<RectTransform>().SetAnchors(0.52f, 0.032f, 0.94f, 0.112f);

            _dockShipyardModal.SetActive(false);
        }

        void BuildSinkingRescueModal()
        {
            var bg = UiKit.CreatePanel("SinkingRescueModal", transform, new Color(0.10f, 0.02f, 0.03f, 0.86f), false);
            UiKit.Stretch(bg.rectTransform);
            _rescueModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_hud_dark_plate", Color.white, true);
            card.rectTransform.SetAnchors(0.06f, 0.27f, 0.94f, 0.74f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "战 船 进 水 · 宝 物 危 急 ！", "UI/ui_banner_crimson");

            var krakenIc = UiKit.CreateImage("Kraken", card.transform, UiKit.LoadArtSprite("Sprites/sea_kraken"));
            krakenIc.raycastTarget = false;
            krakenIc.preserveAspect = true;
            krakenIc.rectTransform.SetAnchors(0.32f, 0.56f, 0.68f, 0.86f);

            _rescueDescText = UiKit.CreateText("Desc", card.transform,
                "战船遭重炮击伤即将沉没！\n船上战利品与传世大红即将沉海！", 27,
                UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            _rescueDescText.rectTransform.SetAnchors(0.06f, 0.36f, 0.94f, 0.55f);

            var rescueBtn = UiKit.CreateAdButton("RescueBtn", card.transform, "满血护航拖回母港！", false, 29, OnClickRescueReviveAd);
            rescueBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.18f, 0.94f, 0.33f);

            var abandonBtn = UiKit.CreateSkinButton("AbandonBtn", card.transform, "UI/Studio/Pills/pill_obsidian",
                "放弃货舱返港（领 ¥300 救济）", UiKit.BrightGold, 24, OnClickAbandonAtSea);
            abandonBtn.GetComponent<RectTransform>().SetAnchors(0.12f, 0.05f, 0.88f, 0.145f);

            _rescueModal.SetActive(false);
        }

        public void OpenDockShipyardModal()
        {
            if (_sim == null) return;
            AudioManager.Instance?.PlayClick();
            _sim.SetRudderInput(0f, 0f);
            _sim.SetPhaseModal(VoyagePhase.DockShipyard);
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
        }

        public void CloseDockShipyardModal()
        {
            if (_sim == null) return;
            if (_sim.Phase == VoyagePhase.DockShipyard)
            {
                _sim.SetPhaseModal(VoyagePhase.Sailing);
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
            }
        }

        public void SyncOverlayVisibility()
        {
            if (_sim == null) return;
            bool sailing = _sim.Phase == VoyagePhase.Sailing;
            bool inYard = _sim.Phase == VoyagePhase.DockShipyard;
            bool inRescue = _sim.Phase == VoyagePhase.SinkingRescue;

            _dockShipyardModal.SetActive(inYard);
            _rescueModal.SetActive(inRescue);

            if (_safeTopHud != null) _safeTopHud.gameObject.SetActive(sailing);
            if (_shipyardBtnRoot != null) _shipyardBtnRoot.gameObject.SetActive(sailing);
            if (_sonarBtnRoot != null) _sonarBtnRoot.gameObject.SetActive(sailing);
            if (_boatHpRoot != null) _boatHpRoot.gameObject.SetActive(sailing);
            if (_landmarkLayer != null) _landmarkLayer.gameObject.SetActive(sailing);
            if (_entityLayer != null) _entityLayer.gameObject.SetActive(sailing);
            if (_worldFxLayer != null) _worldFxLayer.gameObject.SetActive(sailing);
            if (!sailing)
            {
                if (_bannerPillBg != null) _bannerPillBg.gameObject.SetActive(false);
                if (_compassRoot != null) _compassRoot.gameObject.SetActive(false);
                if (_wharfAppraiseBtnRoot != null) _wharfAppraiseBtnRoot.gameObject.SetActive(false);
                if (_joyRoot != null) _joyRoot.gameObject.SetActive(false);
                _joyDragging = false;
                _joyPointerId = -999;
                for (int i = 0; i < _floatLabelPool.Count; i++) _floatLabelPool[i].Txt.gameObject.SetActive(false);
                if (_wharfUnloadComboTxt != null) _wharfUnloadComboTxt.gameObject.SetActive(false);
            }

            if (inYard) RebuildDockShipyardRows();
            if (inRescue)
                _rescueDescText.text = $"战船在【{_sim.GetSectorTitle(_sim.CurrentSector)}】遭重创！\n船上 ¥{_sim.ComputeProjectedCashOutGold():N0} 战利品即将沉海！";
        }

        void RebuildDockShipyardRows()
        {
            if (_sim == null || _dockRowsRoot == null) return;
            var p = _sim.Progress;
            _dockGoldText.text = $"可用金币：¥{p.Gold:N0}   ·   当前侧舷 {_sim.BroadsideCannons} 炮";

            for (int i = _dockRowsRoot.childCount - 1; i >= 0; i--)
                Destroy(_dockRowsRoot.GetChild(i).gameObject);

            ShipUpgradeType[] order =
            {
                ShipUpgradeType.Winch,
                ShipUpgradeType.CargoHold,
                ShipUpgradeType.Hull,
                ShipUpgradeType.Engine,
                ShipUpgradeType.Sonar,
            };

            float gap = 0.018f;
            float rowH = (1f - gap * (order.Length - 1)) / order.Length;

            for (int i = 0; i < order.Length; i++)
            {
                var ut = order[i];
                int lv = p.GetUpgradeLevel(ut);
                int cost = lv < 5 ? GameDefs.GetUpgradeCost(ut, lv) : 0;
                bool canAfford = cost > 0 && p.Gold >= cost;

                float y1 = 1f - i * (rowH + gap);
                float y0 = y1 - rowH;
                var row = UiKit.CreateSkinPanel("DockRow_" + ut, _dockRowsRoot,
                    canAfford ? "UI/ui_card_gold" : "UI/ui_card_cream", Color.white, true);
                row.rectTransform.SetAnchors(0f, y0, 1f, y1);

                var title = UiKit.CreateText("Title", row.transform,
                    $"{GameDefs.GetUpgradeTitle(ut)}   Lv.{lv}/5", 29, UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
                title.rectTransform.SetAnchors(0.045f, 0.52f, 0.66f, 0.92f);

                var desc = UiKit.CreateText("Desc", row.transform,
                    GameDefs.GetUpgradeBenefitDesc(ut, lv), 24, UiKit.InkSub, TextAnchor.MiddleLeft, true, false);
                desc.rectTransform.SetAnchors(0.045f, 0.10f, 0.66f, 0.50f);

                var btn = UiKit.CreatePriceButton("BuyBtn", row.transform, "升级", cost, canAfford, () =>
                {
                    if (_sim.TryPurchaseShipUpgrade(ut, out _, out int newLv))
                    {
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.94f);
                        PlatformService.VibrateMedium();
                        _app.Save();
                        RebuildDockShipyardRows();
                        UiKit.SpawnFloatingToast($"{GameDefs.GetUpgradeTitle(ut)} Lv.{newLv}！", new Vector2(0f, 180f),
                            UiKit.BrightGold, 34);
                    }
                    else
                    {
                        UiKit.SpawnFloatingToast("金币不足 · 击沉商船回港卸货！", new Vector2(0f, 120f),
                            new Color(1f, 0.78f, 0.42f), 26);
                    }
                });
                btn.GetComponent<RectTransform>().SetAnchors(0.67f, 0.14f, 0.96f, 0.86f);
            }
        }

        void OnClickRescueReviveAd()
        {
            if (_sim == null) return;
            _app.RequestRewardedAd("rescue_revive", "紧急抢修船甲并护送全舱宝物返港...", () =>
            {
                if (_sim.ApplyAdRescueRevive())
                {
                    AudioManager.Instance?.PlayHighReward("sfx_upgrade_levelup", 0.98f);
                    PlatformService.VibrateMedium();
                    _lastSyncedPhase = _sim.Phase;
                    SyncOverlayVisibility();
                }
            });
        }

        void OnClickAbandonAtSea()
        {
            if (_sim == null) return;
            _sim.ConfirmAbandonAtSea();
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
            _app.OnVoyageLostAtSea(_sim);
        }
    }
}
