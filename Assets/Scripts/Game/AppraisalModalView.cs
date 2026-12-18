using System;
using System.Collections;
using BlueDiver.Platform;
using BlueDiver.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace BlueDiver.Game
{
    /// <summary>
    /// 《暗潮摸金船》回港黑市大红上秤鉴宝台（10 秒极致爽感收口，彻底替代无聊点上菜！）：
    /// - 战利品逐件弹跳上秤鉴定，传世大红触发金红炸屏词条（皇室御印 ×1.5 / 深渊神迹 ×1.8）与藏馆首获金奖；
    /// - 秘锁黑铁箱现场震动，支持看视频【当场撬锁】72% 直接开出传世大红（IAA 钩子 #4A）；
    /// - 底部一键【黑市双倍竞拍】（IAA 钩子 #4B）或【收钱回港改船】！
    /// </summary>
    public sealed class AppraisalModalView : MonoBehaviour
    {
        BlueDiverApp _app;
        VoyageSim _sim;
        AppraisalReport _report;

        RectTransform _listContent;
        Text _subtitleText;
        Text _totalGoldText;
        Button _doubleBtn;
        Button _collectBtn;
        Text _doubleBtnLabel;

        bool _committed;

        public static AppraisalModalView Create(Transform parent, BlueDiverApp app)
        {
            var rt = UiKit.CreateRect("AppraisalModalView", parent);
            UiKit.Stretch(rt);
            var view = rt.gameObject.AddComponent<AppraisalModalView>();
            view.Build(app);
            return view;
        }

        void Build(BlueDiverApp app)
        {
            _app = app;

            var bg = UiKit.CreatePanel("Backdrop", transform, new Color(0.03f, 0.08f, 0.13f, 0.90f), false);
            UiKit.Stretch(bg.rectTransform);

            var card = UiKit.CreateSkinPanel("Card", transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.05f, 0.08f, 0.95f, 0.91f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "码 头 黑 市 鉴 宝 估 价", "UI/ui_banner_warm");

            _subtitleText = UiKit.CreateText("Sub", card.transform, "安全撤离 · 宝物鉴价", 26,
                UiKit.InkCaramel, TextAnchor.MiddleCenter, true, false);
            _subtitleText.rectTransform.SetAnchors(0.05f, 0.855f, 0.95f, 0.91f);

            // 滚动鉴宝清单区（9-Slice 内凹羊皮纸木框底板）
            var scrollPanel = UiKit.CreateSkinPanel("ListBg", card.transform, "UI/ui_card_inset", Color.white, true);
            scrollPanel.rectTransform.SetAnchors(0.05f, 0.28f, 0.95f, 0.845f);
            var sr = scrollPanel.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;

            var vp = UiKit.CreateRect("Viewport", scrollPanel.transform);
            UiKit.Stretch(vp, 6f, 6f, 6f, 6f);
            vp.gameObject.AddComponent<RectMask2D>();
            sr.viewport = vp;

            _listContent = UiKit.CreateRect("Content", vp);
            _listContent.anchorMin = new Vector2(0f, 1f);
            _listContent.anchorMax = new Vector2(1f, 1f);
            _listContent.pivot = new Vector2(0.5f, 1f);
            _listContent.sizeDelta = new Vector2(0f, 400f);
            sr.content = _listContent;

            // 总计大字面板
            var totBox = UiKit.CreateSkinPanel("TotalBox", card.transform, "UI/ui_card_gold", Color.white, true);
            totBox.rectTransform.SetAnchors(0.05f, 0.175f, 0.95f, 0.265f);

            var totLbl = UiKit.CreateText("Lbl", totBox.transform, "本次撤离净赚", 28, UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
            totLbl.rectTransform.SetAnchors(0.05f, 0.10f, 0.42f, 0.90f);

            _totalGoldText = UiKit.CreateText("Val", totBox.transform, "¥0", 42, new Color(0.76f, 0.16f, 0.10f),
                TextAnchor.MiddleRight, true, false);
            _totalGoldText.rectTransform.SetAnchors(0.42f, 0.06f, 0.95f, 0.94f);

            // 底部双按钮：黑市双倍竞拍 + 收钱回港
            _doubleBtn = UiKit.CreateAdButton("DoubleBtn", card.transform, "双倍竞拍", true, 30, OnClickDoubleSell);
            _doubleBtn.GetComponent<RectTransform>().SetAnchors(0.05f, 0.088f, 0.95f, 0.162f);
            _doubleBtnLabel = _doubleBtn.GetComponentInChildren<Text>();

            _collectBtn = UiKit.CreateSkinButton("CollectBtn", card.transform, "UI/ui_btn_jade", "收钱回港",
                UiKit.BrightIvory, 32, OnClickCollect);
            _collectBtn.GetComponent<RectTransform>().SetAnchors(0.05f, 0.018f, 0.95f, 0.080f);
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public void OpenForVoyage(VoyageSim sim)
        {
            _sim = sim;
            _committed = false;
            _report = sim.BuildAppraisalReport();
            SetVisible(true);
            RebuildLines();
            StartCoroutine(PlayAppraisalCadence());
        }

        public void OpenLostAtSea(VoyageSim sim)
        {
            _sim = sim;
            _committed = false;
            _report = null;
            SetVisible(true);
            ClearLines();
            _subtitleText.text = "船毁沉海，满舱战利品未能带回... 码头发放保险救济金";
            _totalGoldText.text = "+¥300 救济金";
            _doubleBtn.gameObject.SetActive(false);

            var row = UiKit.CreateSkinPanel("LostRow", _listContent, "UI/ui_card_cream", Color.white, true);
            row.rectTransform.anchorMin = new Vector2(0.02f, 1f);
            row.rectTransform.anchorMax = new Vector2(0.98f, 1f);
            row.rectTransform.pivot = new Vector2(0.5f, 1f);
            row.rectTransform.sizeDelta = new Vector2(0f, 160f);
            row.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            var txt = UiKit.CreateText("T", row.transform,
                "别灰心！轻推木质舵盘稳步绕航，看准敌舰红色侧舷预警扇走位反击，\n满载战利品箱随时回南方母港自动卸货修船并升级侧舷重炮！",
                26, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            UiKit.Stretch(txt.rectTransform, 18f, 12f, 18f, 12f);
            _listContent.sizeDelta = new Vector2(0f, 200f);
        }

        void ClearLines()
        {
            for (int i = _listContent.childCount - 1; i >= 0; i--)
                Destroy(_listContent.GetChild(i).gameObject);
        }

        void RebuildLines()
        {
            ClearLines();
            if (_report == null) return;

            bool hasRed = false;
            for (int i = 0; i < _report.Lines.Count; i++)
                if (_report.Lines[i].Def.Rarity == LootRarity.Mythic || (_report.Lines[i].PriedLootDef != null && _report.Lines[i].PriedLootDef.Rarity == LootRarity.Mythic))
                    hasRed = true;

            string rescueTag = _report.WasRescueExtracted ? "紧急护金撤离" : "灯塔安全撤离";
            string codexTag = _report.NewCodexCount > 0 ? $" · 新藏馆 +¥{_report.NewCodexBonusGold:N0}" : "";
            _subtitleText.text = rescueTag + (hasRed ? " · 传世大红！" : "") + codexTag;

            float itemH = 132f;
            float gap = 12f;
            float y = -10f;

            // 击杀海怪磁吸赏金单独成行，让玩家爽感清晰可见！
            if (_report.CombatBountyGold > 0)
            {
                var bountyRow = UiKit.CreateSkinPanel("BountyRow", _listContent, "UI/ui_card_gold", Color.white, true);
                bountyRow.rectTransform.anchorMin = new Vector2(0.01f, 1f);
                bountyRow.rectTransform.anchorMax = new Vector2(0.99f, 1f);
                bountyRow.rectTransform.pivot = new Vector2(0.5f, 1f);
                bountyRow.rectTransform.sizeDelta = new Vector2(0f, 110f);
                bountyRow.rectTransform.anchoredPosition = new Vector2(0f, y);
                y -= (110f + gap);

                var bic = UiKit.CreateImage("Icon", bountyRow.transform, UiKit.LoadArtSprite("UI/Icons/icon_coin"));
                bic.raycastTarget = false;
                bic.rectTransform.SetAnchors(0.03f, 0.14f, 0.18f, 0.86f);

                int kills = _sim != null ? _sim.MonstersKilled : 0;
                var bName = UiKit.CreateText("Name", bountyRow.transform, $"海域清剿赏金 · 击沉 {kills} 船怪", 27,
                    UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
                bName.rectTransform.SetAnchors(0.20f, 0.48f, 0.68f, 0.90f);

                var bSub = UiKit.CreateText("Sub", bountyRow.transform, "侧舷炮击沉与母港卸货总收益", 24,
                    UiKit.InkSub, TextAnchor.MiddleLeft, true, false);
                bSub.rectTransform.SetAnchors(0.20f, 0.10f, 0.68f, 0.48f);

                var bVal = UiKit.CreateText("Val", bountyRow.transform, $"+¥{_report.CombatBountyGold:N0}", 32,
                    UiKit.InkCaramel, TextAnchor.MiddleRight, true, false);
                bVal.rectTransform.SetAnchors(0.68f, 0.14f, 0.96f, 0.86f);
            }

            // v4.0 活体船舱「珍宝连携溢价」与「30s 血潮绝命冲线赏金」清晰独立结算行！
            if (_report.SynergyBonusGold > 0 || _report.EscapeBonusGold > 0)
            {
                int bonusSum = _report.SynergyBonusGold + _report.EscapeBonusGold;
                string bonusTitle = (_report.EscapeBonusGold > 0 && _report.SynergyBonusGold > 0)
                    ? $"第 {_report.WavesCleared} 海区倍率 ×{_report.WavePayoutMultiplier:0.0} + 连线溢价"
                    : (_report.EscapeBonusGold > 0
                        ? $"第 {_report.WavesCleared} 海区远航倍率赏金 ×{_report.WavePayoutMultiplier:0.0}"
                        : "甲板能量连线 · 珍宝溢价");
                var synRow = UiKit.CreateSkinPanel("SynergyBonusRow", _listContent, "UI/ui_card_gold", Color.white, true);
                synRow.rectTransform.anchorMin = new Vector2(0.01f, 1f);
                synRow.rectTransform.anchorMax = new Vector2(0.99f, 1f);
                synRow.rectTransform.pivot = new Vector2(0.5f, 1f);
                synRow.rectTransform.sizeDelta = new Vector2(0f, 102f);
                synRow.rectTransform.anchoredPosition = new Vector2(0f, y);
                y -= (102f + gap);

                var sic = UiKit.CreateImage("Icon", synRow.transform, UiKit.LoadArtSprite("UI/icon_mod_cannon"));
                sic.raycastTarget = false;
                sic.rectTransform.SetAnchors(0.03f, 0.12f, 0.18f, 0.88f);

                var sName = UiKit.CreateText("Name", synRow.transform, bonusTitle, 27,
                    new Color(0.76f, 0.14f, 0.08f), TextAnchor.MiddleLeft, true, false);
                sName.rectTransform.SetAnchors(0.20f, 0.14f, 0.68f, 0.86f);

                var sVal = UiKit.CreateText("Val", synRow.transform, $"+¥{bonusSum:N0}", 32,
                    new Color(0.78f, 0.14f, 0.08f), TextAnchor.MiddleRight, true, false);
                sVal.rectTransform.SetAnchors(0.68f, 0.14f, 0.96f, 0.86f);
            }

            for (int i = 0; i < _report.Lines.Count; i++)
            {
                int idx = i;
                var line = _report.Lines[i];
                var shownDef = line.ChestPriedOpen && line.PriedLootDef != null ? line.PriedLootDef : line.Def;
                bool isMythic = shownDef.Rarity == LootRarity.Mythic;

                var row = UiKit.CreateSkinPanel("Line_" + i, _listContent,
                    isMythic ? "UI/ui_card_gold" : "UI/ui_card_cream", Color.white, true);
                row.rectTransform.anchorMin = new Vector2(0.01f, 1f);
                row.rectTransform.anchorMax = new Vector2(0.99f, 1f);
                row.rectTransform.pivot = new Vector2(0.5f, 1f);
                row.rectTransform.sizeDelta = new Vector2(0f, itemH);
                row.rectTransform.anchoredPosition = new Vector2(0f, y);
                y -= (itemH + gap);

                var ic = UiKit.CreateImage("Icon", row.transform, UiKit.LoadArtSprite("Sprites/" + shownDef.SpriteName));
                ic.raycastTarget = false;
                ic.rectTransform.SetAnchors(0.02f, 0.10f, 0.20f, 0.90f);

                string newTag = line.IsNewCodex ? " [NEW!]" : "";
                var nameTxt = UiKit.CreateText("Name", row.transform,
                    $"{shownDef.Name}{newTag}", 28,
                    isMythic ? new Color(0.76f, 0.12f, 0.08f) : UiKit.InkDark, TextAnchor.MiddleLeft, true, false);
                nameTxt.rectTransform.SetAnchors(0.22f, 0.50f, 0.68f, 0.90f);

                var traitTxt = UiKit.CreateText("Trait", row.transform,
                    $"{GameDefs.GetRarityName(shownDef.Rarity)} · {line.TraitLabel}", 25,
                    HarborHubView.GetRarityColor(shownDef.Rarity), TextAnchor.MiddleLeft, true, false);
                traitTxt.rectTransform.SetAnchors(0.22f, 0.12f, 0.68f, 0.50f);

                if (line.IsLockedChest && !line.ChestPriedOpen)
                {
                    // IAA 钩子 #4A：当场撬开秘锁黑铁箱！
                    var pryBtn = UiKit.CreateAdButton("PryBtn", row.transform, "当场撬锁", false, 24, () => OnClickPryChest(idx));
                    pryBtn.GetComponent<RectTransform>().SetAnchors(0.67f, 0.16f, 0.97f, 0.84f);
                }
                else
                {
                    var valTxt = UiKit.CreateText("Val", row.transform, $"¥{line.FinalValue:N0}", 32,
                        isMythic ? new Color(0.78f, 0.14f, 0.08f) : UiKit.InkCaramel, TextAnchor.MiddleRight, true, false);
                    valTxt.rectTransform.SetAnchors(0.67f, 0.14f, 0.96f, 0.86f);
                }
            }

            _listContent.sizeDelta = new Vector2(0f, Mathf.Max(220f, -y + 20f));
            RefreshTotals();
        }

        void RefreshTotals()
        {
            if (_report == null) return;
            _totalGoldText.text = $"¥{_report.FinalPayout:N0}";
            bool showDouble = !_report.DoubledByAd && _report.FinalPayout > 0;
            _doubleBtn.gameObject.SetActive(showDouble);
            if (showDouble && _doubleBtnLabel != null)
                _doubleBtnLabel.text = $"双倍竞拍 · 实得 ¥{_report.FinalPayout * 2:N0}";
        }

        IEnumerator PlayAppraisalCadence()
        {
            if (_report == null) yield break;
            bool playedBig = false;
            for (int i = 0; i < _report.Lines.Count; i++)
            {
                var def = _report.Lines[i].Def;
                if (def.Rarity == LootRarity.Mythic)
                {
                    playedBig = true;
                    AudioManager.Instance?.PlayHighReward("sfx_crit_burst", 0.95f);
                    PlatformService.VibrateMedium();
                    VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(0f, 160f), 320f,
                        new Color(1f, 0.86f, 0.36f, 0.98f), 0.65f, 0.35f, 1.45f, 0f, 80f);
                }
                else
                {
                    AudioManager.Instance?.PlayCoinCombo(0.84f);
                }
                yield return new WaitForSecondsRealtime(0.14f);
            }
            if (playedBig) AudioManager.Instance?.PlayHighReward("sfx_fanfare", 0.90f);
        }

        void OnClickPryChest(int lineIdx)
        {
            if (_report == null || _sim == null) return;
            _app.RequestRewardedAd("chest_pry", "黑市铁匠正在强撬深渊黑铁箱...", () =>
            {
                if (_sim.PryOpenLockedChest(_report, lineIdx))
                {
                    var line = _report.Lines[lineIdx];
                    AudioManager.Instance?.PlaySfx("sfx_chest_open", 0.96f);
                    AudioManager.Instance?.PlayHighReward("sfx_crit_burst", 0.95f);
                    PlatformService.VibrateMedium();
                    VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(0f, 100f), 340f,
                        new Color(1f, 0.38f, 0.28f, 0.98f), 0.7f, 0.3f, 1.5f, 0f, 95f);
                    UiKit.SpawnFloatingToast($"撬箱炸出【{line.PriedLootDef.Name}】¥{line.FinalValue:N0}！",
                        new Vector2(0f, 220f), new Color(1f, 0.92f, 0.42f), 34);
                    RebuildLines();
                }
            });
        }

        void OnClickDoubleSell()
        {
            if (_report == null || _report.DoubledByAd) return;
            _app.RequestRewardedAd("appraise_double", "黑市神秘富商正在竞价加倍收购...", () =>
            {
                _report.DoubledByAd = true;
                AudioManager.Instance?.PlayHighReward("sfx_fanfare", 0.96f);
                PlatformService.VibrateMedium();
                RefreshTotals();
                UiKit.SpawnFloatingToast($"黑市竞拍翻倍！净赚 ¥{_report.FinalPayout:N0}！",
                    new Vector2(0f, 200f), new Color(1f, 0.94f, 0.45f), 36);
            });
        }

        void OnClickCollect()
        {
            if (_committed) return;
            _committed = true;
            int paid = _sim != null ? _sim.CommitAppraisalToProgress(_report) : 300;
            AudioManager.Instance?.PlayCoinCombo(0.92f);
            _app.Save();
            SetVisible(false);
            _app.ShowHarborHub();
            UiKit.SpawnFloatingToast($"入账 +¥{paid:N0}",
                new Vector2(0f, 180f), UiKit.BrightGold, 34);
        }
    }
}
