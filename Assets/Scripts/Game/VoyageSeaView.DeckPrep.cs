using System;
using BlueDiver.Platform;
using BlueDiver.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace BlueDiver.Game
{
    /// <summary>
    /// 《暗潮摸金船》v7.0 暂停高光抉择弹窗集（Partial 2/2）：
    /// - 彻底清除旧版下半屏 46% 静态格子！战斗期 0 常驻格盘；
    /// - 仅在满经验升级（3 选 1 超武进化）、秘宝宝舱满爆传世大红（IAA 应急金网 +3 槽）、以及船体破裂（IAA 满血复活）时暂停弹出统一暗海铜木高质感卡片！
    /// </summary>
    public sealed partial class VoyageSeaView
    {
        // 1) 升级肉鸽 3 选 1 进化弹窗（全局暂停，1 秒拍选即刻爽炸！）
        GameObject _skillDraftModal;
        Text _draftHeaderText;
        RectTransform _draftCardsRoot;
        Button _draftAllAdBtn;

        // 2) 宝舱已满又爆大红抉择弹窗（IAA #2：应急金网 +3 槽全都要 vs 替换最便宜）
        GameObject _cargoFullModal;
        Image _cargoFullIcon;
        Text _cargoFullDesc;

        // 3) 沉船满血护金复活弹窗（IAA #1）
        GameObject _rescueModal;
        Text _rescueDescText;

        void BuildPausedOverlays()
        {
            BuildSkillDraftModal();
            BuildCargoFullModal();
            BuildSinkingRescueModal();
        }

        void BuildSkillDraftModal()
        {
            var bg = UiKit.CreatePanel("SkillDraftModal", transform, new Color(0.02f, 0.05f, 0.09f, 0.84f), false);
            UiKit.Stretch(bg.rectTransform);
            _skillDraftModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("DraftCard", bg.transform, "UI/ui_hud_dark_plate", Color.white, true);
            card.rectTransform.SetAnchors(0.045f, 0.16f, 0.955f, 0.84f);
            UiKit.AttachModalPop(card.gameObject);

            var rib = UiKit.CreateSkinPanel("Ribbon", card.transform, "UI/ui_banner_warm", Color.white, true);
            rib.raycastTarget = false;
            rib.rectTransform.SetAnchors(0.08f, 0.92f, 0.92f, 1.03f);
            _draftHeaderText = UiKit.CreateText("Txt", rib.transform, "战船升级 · 选择武装进化", 30, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            UiKit.Stretch(_draftHeaderText.rectTransform, 24f, 6f, 24f, 4f);

            _draftCardsRoot = UiKit.CreateRect("CardsRoot", card.transform);
            _draftCardsRoot.SetAnchors(0.045f, 0.19f, 0.955f, 0.88f);

            // 底部唯一 IAA 激励加码按钮：看视频 3 项神技全都要！
            _draftAllAdBtn = UiKit.CreateAdButton("DraftAllAdBtn", card.transform, "三项武装全都要！", false, 28, OnClickDraftAllByAd);
            _draftAllAdBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.045f, 0.94f, 0.155f);

            _skillDraftModal.SetActive(false);
        }

        void BuildCargoFullModal()
        {
            var bg = UiKit.CreatePanel("CargoFullModal", transform, new Color(0.02f, 0.05f, 0.09f, 0.86f), false);
            UiKit.Stretch(bg.rectTransform);
            _cargoFullModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_hud_dark_plate", Color.white, true);
            card.rectTransform.SetAnchors(0.06f, 0.25f, 0.94f, 0.75f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "秘 宝 爆 舱 · 传 世 大 红 ！", "UI/ui_banner_warm");

            _cargoFullIcon = UiKit.CreateImage("LootIcon", card.transform, UiKit.LoadArtSprite("Sprites/loot_dragon_pearl"));
            _cargoFullIcon.raycastTarget = false;
            _cargoFullIcon.preserveAspect = true;
            _cargoFullIcon.rectTransform.SetAnchors(0.32f, 0.55f, 0.68f, 0.86f);

            _cargoFullDesc = UiKit.CreateText("Desc", card.transform, "秘宝宝舱已满！\n是否展开应急金网 +3 宝位全带回港？", 27,
                UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            _cargoFullDesc.rectTransform.SetAnchors(0.06f, 0.36f, 0.94f, 0.54f);

            var adBtn = UiKit.CreateAdButton("ExpandNetBtn", card.transform, "展开应急金网 +3 宝位！", false, 28, OnClickExpandNetAd);
            adBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.18f, 0.94f, 0.33f);

            var swapBtn = UiKit.CreateSkinButton("SwapBtn", card.transform, "UI/Studio/Pills/pill_obsidian",
                "替换舱内最便宜战利品", UiKit.BrightGold, 25, OnClickSwapCheapest);
            swapBtn.GetComponent<RectTransform>().SetAnchors(0.14f, 0.05f, 0.86f, 0.145f);

            _cargoFullModal.SetActive(false);
        }

        void BuildSinkingRescueModal()
        {
            var bg = UiKit.CreatePanel("SinkingRescueModal", transform, new Color(0.10f, 0.02f, 0.03f, 0.86f), false);
            UiKit.Stretch(bg.rectTransform);
            _rescueModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_hud_dark_plate", Color.white, true);
            card.rectTransform.SetAnchors(0.06f, 0.27f, 0.94f, 0.74f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "船 体 破 裂 · 宝 物 危 急 ！", "UI/ui_banner_crimson");

            var krakenIc = UiKit.CreateImage("Kraken", card.transform, UiKit.LoadArtSprite("Sprites/sea_kraken"));
            krakenIc.raycastTarget = false;
            krakenIc.preserveAspect = true;
            krakenIc.rectTransform.SetAnchors(0.32f, 0.56f, 0.68f, 0.86f);

            _rescueDescText = UiKit.CreateText("Desc", card.transform,
                "战船遭狂潮重创即将沉没！\n满舱大红即将沉海归零！", 27,
                UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            _rescueDescText.rectTransform.SetAnchors(0.06f, 0.36f, 0.94f, 0.55f);

            var rescueBtn = UiKit.CreateAdButton("RescueBtn", card.transform, "满血复活 · 震碎全屏怪潮！", false, 29, OnClickRescueReviveAd);
            rescueBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.18f, 0.94f, 0.33f);

            var abandonBtn = UiKit.CreateSkinButton("AbandonBtn", card.transform, "UI/Studio/Pills/pill_obsidian",
                "放弃战利品返港（仅领 ¥300 救济）", UiKit.BrightGold, 24, OnClickAbandonAtSea);
            abandonBtn.GetComponent<RectTransform>().SetAnchors(0.12f, 0.05f, 0.88f, 0.145f);

            _rescueModal.SetActive(false);
        }

        public void SyncOverlayVisibility()
        {
            if (_sim == null) return;
            bool sailing = _sim.Phase == VoyagePhase.Sailing;
            bool inDraft = _sim.Phase == VoyagePhase.SkillDraft;
            bool inFull = _sim.Phase == VoyagePhase.CargoFull;
            bool inRescue = _sim.Phase == VoyagePhase.SinkingRescue;

            _skillDraftModal.SetActive(inDraft);
            _cargoFullModal.SetActive(inFull);
            _rescueModal.SetActive(inRescue);

            // 弹出暂停抉择卡时收起底层战斗 HUD 与船尾血条/浮雷，画面更纯粹且零跨层重叠！
            if (_safeTopHud != null) _safeTopHud.gameObject.SetActive(sailing);
            if (_treasureBeltRt != null) _treasureBeltRt.gameObject.SetActive(sailing);
            if (_sonarBtnRoot != null) _sonarBtnRoot.gameObject.SetActive(sailing);
            if (_boatHpRoot != null) _boatHpRoot.gameObject.SetActive(sailing);
            if (!sailing)
            {
                if (_bannerPillBg != null) _bannerPillBg.gameObject.SetActive(false);
                for (int i = 0; i < _orbitMineImgs.Count; i++) _orbitMineImgs[i].gameObject.SetActive(false);
            }

            if (inDraft) RebuildSkillDraftCards();
            if (inFull && _sim.PendingOverflowTreasure != null)
            {
                var p = _sim.PendingOverflowTreasure;
                _cargoFullIcon.sprite = UiKit.LoadArtSprite("Sprites/" + p.Def.SpriteName);
                _cargoFullDesc.text = $"爆出【{p.Def.Name}】¥{p.EstimatedValue:N0}！\n当前 {_sim.TreasureCap} 格秘宝宝舱已满，展开应急金网全都要？";
            }
            if (inRescue)
                _rescueDescText.text = $"战船在【{_sim.GetStageTitle(_sim.CurrentStage)}】遭重创！\n本局 ¥{_sim.ComputeProjectedCashOutGold():N0} 满舱战利品即将沉海！";

            if (_sim.Phase != VoyagePhase.Sailing)
            {
                _dragActive = false;
                _activePointerId = -999;
                for (int i = 0; i < _floatLabelPool.Count; i++) _floatLabelPool[i].Txt.gameObject.SetActive(false);
            }
        }

        void RebuildSkillDraftCards()
        {
            if (_sim == null || _draftCardsRoot == null) return;
            _draftHeaderText.text = $"Lv.{_sim.RunLevel} 武装进化 · 3 选 1";
            for (int i = _draftCardsRoot.childCount - 1; i >= 0; i--) Destroy(_draftCardsRoot.GetChild(i).gameObject);

            int cnt = _sim.DraftOptions.Count;
            if (cnt == 0) return;
            float gap = 0.032f;
            float rowH = (1f - gap * (cnt - 1)) / cnt;

            for (int i = 0; i < cnt; i++)
            {
                int idx = i;
                var opt = _sim.DraftOptions[i];
                float y1 = 1f - i * (rowH + gap);
                float y0 = y1 - rowH;

                Color cardTint = opt.IsSuperEvolution ? new Color(1f, 0.78f, 0.52f, 1f) : new Color(0.82f, 0.88f, 0.94f, 1f);
                var rowBg = UiKit.CreateSkinPanel("DraftOpt_" + i, _draftCardsRoot, "UI/ui_cargo_slot_gold", cardTint, true);
                rowBg.rectTransform.SetAnchors(0f, y0, 1f, y1);
                var btn = rowBg.gameObject.AddComponent<Button>();
                btn.targetGraphic = rowBg;
                btn.onClick.AddListener(() => OnClickChooseDraft(idx));

                // 左侧大图标槽
                var iconBox = UiKit.CreateSkinPanel("IcBox", rowBg.transform, "UI/ui_cargo_slot", Color.white, true);
                iconBox.raycastTarget = false;
                iconBox.rectTransform.SetAnchors(0.03f, 0.12f, 0.25f, 0.88f);
                var ic = UiKit.CreateImage("Icon", iconBox.transform, UiKit.LoadArtSprite(opt.IconArt));
                ic.raycastTarget = false;
                ic.preserveAspect = true;
                UiKit.Stretch(ic.rectTransform, 8f, 8f, 8f, 8f);

                // 右侧清晰高对比标题 + 效果 + 等级徽章
                var titleTxt = UiKit.CreateText("Title", rowBg.transform, opt.Title, 30,
                    opt.IsSuperEvolution ? UiKit.BrightGold : UiKit.BrightIvory, TextAnchor.MiddleLeft, true, true);
                titleTxt.rectTransform.SetAnchors(0.28f, 0.52f, 0.78f, 0.90f);

                var descTxt = UiKit.CreateText("Desc", rowBg.transform, opt.Desc, 24,
                    new Color(0.92f, 0.97f, 1f, 1f), TextAnchor.MiddleLeft, true, true);
                descTxt.rectTransform.SetAnchors(0.28f, 0.12f, 0.96f, 0.52f);

                string badgeStr = opt.IsSuperEvolution ? "超武!" : $"Lv.{opt.NextLevel}";
                string badgeSkin = opt.IsSuperEvolution ? "UI/Studio/Pills/pill_crimson" : "UI/Studio/Pills/pill_jade";
                var badge = UiKit.CreateSkinPanel("LvBadge", rowBg.transform, badgeSkin, Color.white, true);
                badge.raycastTarget = false;
                badge.rectTransform.SetAnchors(0.79f, 0.56f, 0.965f, 0.88f);
                var bTxt = UiKit.CreateText("Txt", badge.transform, badgeStr, 23, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                UiKit.Stretch(bTxt.rectTransform, 4f, 0f, 4f, 0f);
            }
        }

        void OnClickChooseDraft(int idx)
        {
            if (_sim == null) return;
            if (_sim.ChooseDraftSkill(idx))
            {
                AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.92f);
                AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.94f);
                PlatformService.VibrateMedium();
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
            }
        }

        void OnClickDraftAllByAd()
        {
            if (_sim == null) return;
            _app.RequestRewardedAd("draft_all_three", "正在为战船加装全部三项核心武装...", () =>
            {
                if (_sim.ChooseAllDraftSkillsByAd())
                {
                    AudioManager.Instance?.PlayHighReward("sfx_fanfare", 0.96f);
                    PlatformService.VibrateMedium();
                    _lastSyncedPhase = _sim.Phase;
                    SyncOverlayVisibility();
                }
            });
        }

        void OnClickExpandNetAd()
        {
            if (_sim == null) return;
            _app.RequestRewardedAd("cargo_basket", "正在展开船舷应急金网 (+3 宝位)...", () =>
            {
                if (_sim.ResolveCargoFullExpandByAd())
                {
                    AudioManager.Instance?.PlayHighReward("sfx_upgrade_levelup", 0.96f);
                    _lastTreasureBeltCount = -1;
                    _lastSyncedPhase = _sim.Phase;
                    SyncOverlayVisibility();
                }
            });
        }

        void OnClickSwapCheapest()
        {
            if (_sim == null) return;
            _sim.ResolveCargoFullSwapCheapest();
            AudioManager.Instance?.PlaySfx("sfx_grid_snap", 0.85f);
            _lastTreasureBeltCount = -1;
            _lastSyncedPhase = _sim.Phase;
            SyncOverlayVisibility();
        }

        void OnClickRescueReviveAd()
        {
            if (_sim == null) return;
            _app.RequestRewardedAd("rescue_revive", "紧急修复船体并发射清屏声呐...", () =>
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
