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
    /// 《暗潮摸金船》v5.0 航海主视图（Partial 2/2：甲板 2 合 1 合成备战板 + 能量连线 + 底部 3 槽补给托盘 + 波间撤离赌局弹窗）：
    /// - 兼顾单指点选极速合成与单指自由拖拽摆阵（拖动武器时所有可 2 合 1 目标格立刻亮起璀璨翡翠光环！）；
    /// - 紧邻超频罗盘与寒潮冰锚自动在甲板格上绘出可见能量连线（金青攻速线 / 电蓝超导冰雷线 / 暖金溢价线）；
    /// - 波间清场弹出心跳二选一赌局（稳收带出 vs 赌命再拼下一波赏金飙升 ×1.35~×3.20）。
    /// </summary>
    public sealed partial class VoyageSeaView
    {
        // BEAT 1: 甲板 2 合 1 备战板
        GameObject _deckPrepOverlay;
        RectTransform _deckPrepCard;
        Text _prepRibbonText;
        Text _prepPowerText;
        Text _prepCoinsText;
        RectTransform _deckGridRt;
        RectTransform _deckLinkLayer;
        RectTransform _deckItemsLayer;
        RectTransform _trayRowRt;

        Button _oneTapMergeBtn;
        Text _oneTapMergeLabel;
        Button _rerollBtn;
        Text _rerollLabel;
        Button _adDeluxeBtn;
        Text _adDeluxeLabel;
        Button _launchWaveBtn;
        Text _launchWaveLabel;
        Button _prepExtractBtn;
        GameObject _selActionBar;
        Text _selInfoText;
        Button _selRotateBtn;
        Button _selSellBtn;
        Text _selSellLabel;

        float _cellSize = 86f;
        float _cellGap = 7f;
        int _selectedDeckItemId = -1;
        readonly List<Image> _gridCellImgs = new List<Image>();

        // 拖拽浮影（支持从底部托盘拖入甲板，也支持甲板内互拖 2合1 / 挪位！）
        bool _isDraggingItem;
        bool _dragFromTray;
        int _dragTrayIndex = -1;
        CargoLootItem _dragItem;
        int _dragRot;
        RectTransform _dragGhostRt;
        Image _dragGhostIcon;
        Text _dragGhostTag;
        int _hoverGx = -99;
        int _hoverGy = -99;
        bool _hoverCanMerge;
        bool _hoverCanPlace;

        // BEAT 3: 波间撤离大赌局弹窗
        GameObject _waveDecisionModal;
        Text _decRibbonText;
        Text _decHaulValueText;
        Text _decSubMultText;
        Text _decTeaserText;
        Button _decGambleBtn;
        Text _decGambleLabel;
        Button _decExtractBtn;
        Text _decExtractLabel;

        // 沉船复活弹窗（IAA #2）
        GameObject _rescueModal;
        Text _rescueDescText;

        void BuildDeckPrepOverlay()
        {
            var bg = UiKit.CreatePanel("DeckPrepOverlay", transform, new Color(0.02f, 0.06f, 0.11f, 0.80f), false);
            UiKit.Stretch(bg.rectTransform);
            _deckPrepOverlay = bg.gameObject;

            var card = UiKit.CreateSkinPanel("DeckPrepCard", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            _deckPrepCard = card.rectTransform;
            _deckPrepCard.SetAnchors(0.025f, 0.018f, 0.975f, 0.905f);

            var ribbon = UiKit.CreateSkinPanel("PrepRibbon", card.transform, "UI/ui_banner_warm", Color.white, true);
            ribbon.raycastTarget = false;
            ribbon.rectTransform.SetAnchors(0.08f, 0.935f, 0.92f, 1.020f);
            _prepRibbonText = UiKit.CreateText("Txt", ribbon.transform, "第 1 波甲板备战 · 2合1进化", 30,
                UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            UiKit.Stretch(_prepRibbonText.rectTransform, 28f, 8f, 28f, 6f);

            // 顶部战力与战备币信息条（暗海铭板 + 高对比亮金/翡翠字！）
            var statPlate = UiKit.CreateSkinPanel("StatPlate", card.transform, "UI/ui_hud_dark_plate", Color.white, true);
            statPlate.raycastTarget = false;
            statPlate.rectTransform.SetAnchors(0.035f, 0.848f, 0.965f, 0.928f);

            _prepPowerText = UiKit.CreateText("Power", statPlate.transform, "战力 180 · 超频×1", 26,
                UiKit.BrightJade, TextAnchor.MiddleLeft, true, true);
            _prepPowerText.rectTransform.SetAnchors(0.04f, 0.08f, 0.62f, 0.92f);

            _prepCoinsText = UiKit.CreateText("Coins", statPlate.transform, "战备币 ¥110", 26,
                UiKit.BrightGold, TextAnchor.MiddleRight, true, true);
            _prepCoinsText.rectTransform.SetAnchors(0.60f, 0.08f, 0.96f, 0.92f);

            // 中央实木甲板格盘区（内凹羊皮纸木盘底框）
            var boardFrame = UiKit.CreateSkinPanel("BoardFrame", card.transform, "UI/ui_card_inset", Color.white, true);
            boardFrame.raycastTarget = false;
            boardFrame.rectTransform.SetAnchors(0.035f, 0.422f, 0.965f, 0.836f);

            _deckGridRt = UiKit.CreateRect("DeckGrid", boardFrame.transform);
            _deckGridRt.anchorMin = new Vector2(0.5f, 0.5f);
            _deckGridRt.anchorMax = new Vector2(0.5f, 0.5f);

            // 选中甲板件后的浮动微操作条（旋转 / 拆解换币）
            var selBar = UiKit.CreateSkinPanel("SelectedActionBar", card.transform, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            selBar.rectTransform.SetAnchors(0.04f, 0.428f, 0.96f, 0.484f);
            _selActionBar = selBar.gameObject;
            _selInfoText = UiKit.CreateText("Info", selBar.transform, "青铜双联炮 Lv.2 · 双发齐射", 24,
                UiKit.BrightIvory, TextAnchor.MiddleLeft, true, true);
            _selInfoText.rectTransform.SetAnchors(0.04f, 0.06f, 0.56f, 0.94f);
            _selRotateBtn = UiKit.CreateSkinButton("RotBtn", selBar.transform, "UI/ui_btn_ocean", "旋转",
                UiKit.BrightIvory, 24, OnClickRotateSelected);
            _selRotateBtn.GetComponent<RectTransform>().SetAnchors(0.57f, 0.10f, 0.74f, 0.90f);
            _selSellBtn = UiKit.CreateSkinButton("SellBtn", selBar.transform, "UI/ui_btn_coral", "拆解",
                UiKit.BrightIvory, 24, OnClickSellSelected);
            _selSellBtn.GetComponent<RectTransform>().SetAnchors(0.76f, 0.10f, 0.96f, 0.90f);
            _selSellLabel = _selSellBtn.GetComponentInChildren<Text>();
            _selActionBar.SetActive(false);

            // 中部 3 枚极速战术按钮：一键合成 | 刷新 ¥55 | 豪华刷新(广告)
            _oneTapMergeBtn = UiKit.CreateSkinButton("OneTapMergeBtn", card.transform, "UI/ui_btn_amber", "一键合成",
                UiKit.BrightIvory, 26, OnClickOneTapMerge);
            _oneTapMergeBtn.GetComponent<RectTransform>().SetAnchors(0.035f, 0.340f, 0.355f, 0.410f);
            _oneTapMergeLabel = _oneTapMergeBtn.GetComponentInChildren<Text>();

            _rerollBtn = UiKit.CreateSkinButton("RerollBtn", card.transform, "UI/ui_btn_ocean", "刷新 ¥55",
                UiKit.BrightIvory, 26, () => OnClickReroll(false));
            _rerollBtn.GetComponent<RectTransform>().SetAnchors(0.370f, 0.340f, 0.640f, 0.410f);
            _rerollLabel = _rerollBtn.GetComponentInChildren<Text>();

            _adDeluxeBtn = UiKit.CreateAdButton("AdDeluxeBtn", card.transform, "豪华空投", true, 24, () => OnClickReroll(true));
            _adDeluxeBtn.GetComponent<RectTransform>().SetAnchors(0.655f, 0.340f, 0.965f, 0.410f);
            _adDeluxeLabel = _adDeluxeBtn.GetComponentInChildren<Text>();

            // 底部 3 槽补给托盘（单点一键合体/上船，也支持按住直接拖进甲板格子！）
            _trayRowRt = UiKit.CreateRect("SupplyTrayRow", card.transform);
            _trayRowRt.SetAnchors(0.035f, 0.125f, 0.965f, 0.328f);

            // 底部巨大翠金开战 CTA（第 2 波起左侧附优雅「见好就收」撤离副钮）
            _prepExtractBtn = UiKit.CreateSkinButton("PrepExtractBtn", card.transform, "UI/ui_btn_ocean", "见好就收",
                UiKit.BrightIvory, 26, OnClickExtractNow);
            _prepExtractBtn.GetComponent<RectTransform>().SetAnchors(0.035f, 0.022f, 0.315f, 0.112f);

            _launchWaveBtn = UiKit.CreateSkinButton("LaunchWaveBtn", card.transform, "UI/ui_btn_jade", "迎战第 1 波 · 开火！",
                UiKit.BrightIvory, 32, OnClickLaunchWave);
            _launchWaveBtn.GetComponent<RectTransform>().SetAnchors(0.035f, 0.022f, 0.965f, 0.112f);
            _launchWaveLabel = _launchWaveBtn.GetComponentInChildren<Text>();

            // 拖拽半透明预览幽灵件
            _dragGhostRt = UiKit.CreateRect("DragGhost", _deckPrepOverlay.transform);
            _dragGhostRt.sizeDelta = new Vector2(120f, 120f);
            _dragGhostIcon = UiKit.CreateImage("Ic", _dragGhostRt, UiKit.LoadArtSprite("Sprites/mod_harpoon_cannon"), new Color(1f, 1f, 1f, 0.90f));
            _dragGhostIcon.raycastTarget = false;
            _dragGhostIcon.preserveAspect = true;
            UiKit.Stretch(_dragGhostIcon.rectTransform, 6f, 6f, 6f, 6f);
            var gPill = UiKit.CreateSkinPanel("Pill", _dragGhostRt, "UI/Studio/Pills/pill_jade", Color.white, true);
            gPill.raycastTarget = false;
            gPill.rectTransform.sizeDelta = new Vector2(148f, 38f);
            gPill.rectTransform.anchoredPosition = new Vector2(0f, 76f);
            _dragGhostTag = UiKit.CreateText("Txt", gPill.transform, "2合1 升级!", 24, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_dragGhostTag.rectTransform, 4f, 2f, 4f, 2f);
            _dragGhostRt.gameObject.SetActive(false);

            _deckPrepOverlay.SetActive(false);
        }

        void ApplyDeckPrepSafeLayout(float topSafeFrac)
        {
            if (_deckPrepCard == null) return;
            float topMax = Mathf.Clamp(0.955f - topSafeFrac, 0.855f, 0.925f);
            _deckPrepCard.SetAnchors(0.025f, 0.018f, 0.975f, topMax);
        }

        void BuildWaveDecisionModal()
        {
            var bg = UiKit.CreatePanel("WaveDecisionModal", transform, new Color(0.02f, 0.06f, 0.11f, 0.86f), false);
            UiKit.Stretch(bg.rectTransform);
            _waveDecisionModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("DecisionCard", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.055f, 0.19f, 0.945f, 0.81f);
            UiKit.AttachModalPop(card.gameObject);

            var rib = UiKit.CreateSkinPanel("Ribbon", card.transform, "UI/ui_banner_warm", Color.white, true);
            rib.raycastTarget = false;
            rib.rectTransform.SetAnchors(0.08f, 0.92f, 0.92f, 1.03f);
            _decRibbonText = UiKit.CreateText("Txt", rib.transform, "第 1 波狂潮清场！", 32, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            UiKit.Stretch(_decRibbonText.rectTransform, 24f, 6f, 24f, 4f);

            // 中央稳收收益展示卡
            var goldCard = UiKit.CreateSkinPanel("GoldCard", card.transform, "UI/ui_card_gold", Color.white, true);
            goldCard.raycastTarget = false;
            goldCard.rectTransform.SetAnchors(0.055f, 0.56f, 0.945f, 0.88f);

            var lbl = UiKit.CreateText("Lbl", goldCard.transform, "当前安全撤离即可带走", 26, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            lbl.rectTransform.SetAnchors(0.05f, 0.68f, 0.95f, 0.92f);

            _decHaulValueText = UiKit.CreateText("Val", goldCard.transform, "¥3,850", 48, new Color(0.74f, 0.14f, 0.08f), TextAnchor.MiddleCenter, true, false);
            _decHaulValueText.rectTransform.SetAnchors(0.05f, 0.28f, 0.95f, 0.72f);

            _decSubMultText = UiKit.CreateText("Mult", goldCard.transform, "当前倍率 ×1.00 · 下一波飙升至 ×1.35！", 25, UiKit.InkCaramel, TextAnchor.MiddleCenter, true, false);
            _decSubMultText.rectTransform.SetAnchors(0.04f, 0.05f, 0.96f, 0.30f);

            // 下一波高能预告 & 风险提示
            var teaserBox = UiKit.CreateSkinPanel("TeaserBox", card.transform, "UI/ui_card_inset", Color.white, true);
            teaserBox.raycastTarget = false;
            teaserBox.rectTransform.SetAnchors(0.055f, 0.34f, 0.945f, 0.535f);

            _decTeaserText = UiKit.CreateText("Teaser", teaserBox.transform,
                "第 2 波预告：幽灵宝船爆珍奇大宝 + 领 3 件神装！\n风险提示：沉船将损失甲板秘宝（可复活 1 次）",
                25, UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
            UiKit.Stretch(_decTeaserText.rectTransform, 18f, 10f, 18f, 10f);

            // 主赌局按钮：继续拼下一波！
            _decGambleBtn = UiKit.CreateSkinButton("GambleNextBtn", card.transform, "UI/ui_btn_amber", "赌命迎战第 2 波（×1.35 + 3神装）",
                UiKit.BrightIvory, 28, OnClickGambleNextWave);
            _decGambleBtn.GetComponent<RectTransform>().SetAnchors(0.055f, 0.185f, 0.945f, 0.310f);
            _decGambleLabel = _decGambleBtn.GetComponentInChildren<Text>();

            // 安全落袋按钮：见好就收！
            _decExtractBtn = UiKit.CreateSkinButton("SafeExtractBtn", card.transform, "UI/ui_btn_jade", "见好就收 · 安全带出 ¥3,850",
                UiKit.BrightIvory, 28, OnClickExtractNow);
            _decExtractBtn.GetComponent<RectTransform>().SetAnchors(0.055f, 0.045f, 0.945f, 0.160f);
            _decExtractLabel = _decExtractBtn.GetComponentInChildren<Text>();

            _waveDecisionModal.SetActive(false);
        }

        void BuildSinkingRescueModal()
        {
            var bg = UiKit.CreatePanel("SinkingRescueModal", transform, new Color(0.14f, 0.02f, 0.02f, 0.86f), false);
            UiKit.Stretch(bg.rectTransform);
            _rescueModal = bg.gameObject;

            var card = UiKit.CreateSkinPanel("Card", bg.transform, "UI/ui_panel_maritime", Color.white, true);
            card.rectTransform.SetAnchors(0.06f, 0.27f, 0.94f, 0.74f);
            UiKit.AttachModalPop(card.gameObject);

            UiKit.CreateRibbonHeader(card.transform, "船 体 破 裂 · 宝 物 危 急 ！", "UI/ui_banner_crimson");

            var krakenIc = UiKit.CreateImage("Kraken", card.transform, UiKit.LoadArtSprite("Sprites/sea_kraken"));
            krakenIc.raycastTarget = false;
            krakenIc.rectTransform.SetAnchors(0.32f, 0.56f, 0.68f, 0.86f);

            _rescueDescText = UiKit.CreateText("Desc", card.transform,
                "战船遭狂潮重创即将沉没！\n本局 ¥0 战利品即将全部沉海归零！", 28,
                new Color(0.68f, 0.12f, 0.10f), TextAnchor.MiddleCenter, true, false);
            _rescueDescText.rectTransform.SetAnchors(0.06f, 0.36f, 0.94f, 0.56f);

            var rescueBtn = UiKit.CreateAdButton("RescueBtn", card.transform, "满血复活 · 震碎怪潮！", false, 30, OnClickRescueReviveAd);
            rescueBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.18f, 0.94f, 0.33f);

            var abandonBtn = UiKit.CreateSkinButton("AbandonBtn", card.transform, "UI/Studio/Ad/ui_btn_soft_cream",
                "放弃战利品返港（仅领 ¥300 救济）", UiKit.InkSub, 25, OnClickAbandonAtSea, null, true, false);
            abandonBtn.GetComponent<RectTransform>().SetAnchors(0.14f, 0.05f, 0.86f, 0.145f);

            _rescueModal.SetActive(false);
        }

        public void SyncOverlayVisibility()
        {
            if (_sim == null) return;
            bool inPrep = _sim.Phase == VoyagePhase.DeckPrep || _sim.Phase == VoyagePhase.CargoPacking;
            bool inDec = _sim.Phase == VoyagePhase.WaveDecision;
            bool inRescue = _sim.Phase == VoyagePhase.SinkingRescue;

            _deckPrepOverlay.SetActive(inPrep);
            _waveDecisionModal.SetActive(inDec);
            _rescueModal.SetActive(inRescue);

            if (inPrep) RefreshDeckPrepUI();
            if (inDec) RefreshWaveDecisionUI();
            if (inRescue)
                _rescueDescText.text = $"战船遭第 {_sim.CurrentWave} 波狂潮重创！\n本局 ¥{_sim.TotalHaulValue:N0} 战利品即将沉海归零！";

            if (_sim.Phase != VoyagePhase.Sailing)
            {
                _touchSteerActive = false;
                _steerInput = Vector2.zero;
                if (_joyBaseRt != null) _joyBaseRt.gameObject.SetActive(false);
                // 切入备战/赌局/复活弹窗时立即清空残留海面飘字与电弧，严防透层压盖！
                for (int i = 0; i < _floatLabelPool.Count; i++) _floatLabelPool[i].Txt.gameObject.SetActive(false);
                for (int i = 0; i < _burstPool.Count; i++) _burstPool[i].Img.gameObject.SetActive(false);
                for (int i = 0; i < _chainArcPool.Count; i++) _chainArcPool[i].Img.gameObject.SetActive(false);
                for (int i = 0; i < _stormWavePool.Count; i++) _stormWavePool[i].Img.gameObject.SetActive(false);
                if (_lightningBoltImg != null) _lightningBoltImg.gameObject.SetActive(false);
            }
        }

        public void RefreshDeckPrepUI()
        {
            if (_sim == null || _deckGridRt == null) return;
            _sim.RefreshDeckState();
            var hold = _sim.Hold;
            var pow = _sim.DeckPower;

            _prepRibbonText.text = $"第 {_sim.CurrentWave}/{VoyageSim.MaxWaves} 波甲板备战 · 2合1进化";

            var linkParts = new List<string>(3);
            if (pow.OverclockLinks > 0) linkParts.Add($"超频×{pow.OverclockLinks}");
            if (pow.SuperconductLinks > 0) linkParts.Add("超导冰雷!");
            if (pow.FrostHarpoonLinks > 0) linkParts.Add("冰爆叉!");
            if (pow.TreasureBoostLinks > 0) linkParts.Add($"秘宝+{Mathf.RoundToInt(pow.TreasureValueBonusRatio * 100f)}%");
            string linkStr = linkParts.Count > 0 ? " · " + string.Join(" ", linkParts) : " · 拖相同武器2合1";
            _prepPowerText.text = $"战力 {pow.TotalFirepower}{linkStr}";
            _prepCoinsText.text = $"战备币 ¥{_sim.WaveCoins}";

            int mergeCnt = _sim.CountAvailableMerges();
            _oneTapMergeBtn.interactable = mergeCnt > 0;
            _oneTapMergeLabel.text = mergeCnt > 0 ? $"一键合成 ({mergeCnt})" : "暂无可合成";

            bool canReroll = _sim.WaveCoins >= VoyageSim.RerollCost;
            _rerollBtn.interactable = canReroll;
            _rerollLabel.text = $"刷新 ¥{VoyageSim.RerollCost}";

            // 若甲板快满且未开应急吊篮，右侧广告钮自动切为「扩舱 +4格」；否则为「豪华空投」(必出Lv.2武备！)
            bool offerBasket = !hold.EmergencyBasketActive && hold.GetFreeCellCount() <= 4;
            _adDeluxeBtn.interactable = offerBasket || !_sim.AdRerollUsedThisWave;
            _adDeluxeLabel.text = offerBasket ? "扩舱 +4格" : (_sim.AdRerollUsedThisWave ? "已空投" : "豪华空投");

            bool canExtract = _sim.WavesCleared >= 1;
            _prepExtractBtn.gameObject.SetActive(canExtract);
            _launchWaveBtn.GetComponent<RectTransform>().SetAnchors(canExtract ? 0.335f : 0.035f, 0.022f, 0.965f, 0.112f);
            _launchWaveLabel.text = $"迎战第 {_sim.CurrentWave} 波 · 开火！";

            // 重建甲板格盘
            for (int i = _deckGridRt.childCount - 1; i >= 0; i--) Destroy(_deckGridRt.GetChild(i).gameObject);
            _gridCellImgs.Clear();

            float maxW = 860f;
            float maxH = 590f;
            _cellGap = 8f;
            _cellSize = Mathf.Clamp(Mathf.Min((maxW - _cellGap * (hold.Cols - 1)) / hold.Cols, (maxH - _cellGap * (hold.Rows - 1)) / hold.Rows), 68f, 122f);
            float boardW = hold.Cols * _cellSize + (hold.Cols - 1) * _cellGap;
            float boardH = hold.Rows * _cellSize + (hold.Rows - 1) * _cellGap;
            _deckGridRt.sizeDelta = new Vector2(boardW, boardH);
            _deckGridRt.anchoredPosition = new Vector2(0f, 8f);

            for (int y = 0; y < hold.Rows; y++)
            {
                for (int x = 0; x < hold.Cols; x++)
                {
                    bool valid = hold.IsCellInBounds(x, y);
                    bool isEng = hold.IsEngineCell(x, y);
                    bool isBasket = hold.IsEmergencyRow(y);
                    var cellImg = UiKit.CreateSkinPanel($"Cell_{x}_{y}", _deckGridRt, isBasket ? "UI/ui_cargo_slot_gold" : "UI/ui_cargo_slot",
                        !valid ? new Color(0f, 0f, 0f, 0f) : (isEng ? new Color(0.68f, 0.78f, 0.86f, 1f) : Color.white), true);
                    cellImg.raycastTarget = false;
                    var crt = cellImg.rectTransform;
                    crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.zero; crt.pivot = Vector2.zero;
                    crt.sizeDelta = new Vector2(_cellSize, _cellSize);
                    crt.anchoredPosition = CellToLocalPos(x, y);
                    _gridCellImgs.Add(cellImg);

                    if (isEng)
                    {
                        var engIc = UiKit.CreateImage("EngIc", crt, UiKit.LoadArtSprite("Sprites/loot_engine"));
                        engIc.raycastTarget = false;
                        UiKit.Stretch(engIc.rectTransform, 8f, 8f, 8f, 8f);
                    }
                }
            }

            // 能量连线层置于物品图标底层缝隙之间，视觉更干净通透！
            _deckLinkLayer = UiKit.CreateRect("DeckLinkLayer", _deckGridRt);
            UiKit.Stretch(_deckLinkLayer);
            _deckItemsLayer = UiKit.CreateRect("DeckItemsLayer", _deckGridRt);
            UiKit.Stretch(_deckItemsLayer);

            var itemCenters = new Dictionary<int, Vector2>();
            for (int i = 0; i < hold.Items.Count; i++)
            {
                var item = hold.Items[i];
                var cells = CargoHoldGrid.GetRotatedCells(item.Def.BaseCells, item.Rotation);
                CargoHoldGrid.GetBounds(cells, out int bw, out int bh);
                float pxW = bw * _cellSize + (bw - 1) * _cellGap;
                float pxH = bh * _cellSize + (bh - 1) * _cellGap;
                Vector2 origin = CellToLocalPos(item.GridX, item.GridY);
                itemCenters[item.InstanceId] = origin + new Vector2(pxW * 0.5f, pxH * 0.5f);

                bool selected = item.InstanceId == _selectedDeckItemId;
                Color tileTint = item.IsWeapon ? GetWeaponTierFrameTint(item.MergeTier) : GetTreasureFrameTint(item.Def.Rarity);
                if (selected) tileTint = Color.Lerp(tileTint, Color.white, 0.35f);

                string panelSkin = (item.IsWeapon && item.MergeTier >= 3) || (item.IsTreasure && item.Def.Rarity >= LootRarity.Epic)
                    ? "UI/ui_card_gold" : "UI/ui_cargo_slot_gold";
                var tile = UiKit.CreateSkinPanel("DeckItem_" + item.InstanceId, _deckItemsLayer, panelSkin, tileTint, true);
                var trt = tile.rectTransform;
                trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.zero; trt.pivot = Vector2.zero;
                trt.sizeDelta = new Vector2(pxW, pxH);
                trt.anchoredPosition = origin;

                // 底部严格为 Lv 徽章预留 36px 净空，确保图标与星级字零重叠！
                var ic = UiKit.CreateImage("Icon", trt, UiKit.LoadArtSprite("Sprites/" + item.Def.SpriteName));
                ic.raycastTarget = false;
                ic.preserveAspect = true;
                UiKit.Stretch(ic.rectTransform, 10f, 38f, 10f, 8f);

                // 底部居中极简高对比星级/价值徽章（单行清晰零压字！）
                string badgeTxt = item.IsWeapon ? $"Lv.{item.MergeTier}" : $"¥{item.EstimatedValue / 1000f:0.0}k";
                string badgeSkin = item.IsWeapon
                    ? (item.MergeTier >= 4 ? "UI/Studio/Pills/pill_crimson" : (item.MergeTier == 3 ? "UI/Studio/Pills/pill_gold" : (item.MergeTier == 2 ? "UI/Studio/Pills/pill_azure" : "UI/Studio/Pills/pill_jade")))
                    : "UI/Studio/Pills/pill_obsidian";
                Color bTxtCol = (item.IsWeapon && item.MergeTier == 3) ? UiKit.InkDark : UiKit.BrightIvory;
                var bPill = UiKit.CreateSkinPanel("LvBadge", trt, badgeSkin, Color.white, true);
                bPill.raycastTarget = false;
                bPill.rectTransform.anchorMin = new Vector2(0.5f, 0f);
                bPill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                bPill.rectTransform.pivot = new Vector2(0.5f, 0f);
                bPill.rectTransform.sizeDelta = new Vector2(Mathf.Min(pxW - 6f, 96f), 32f);
                bPill.rectTransform.anchoredPosition = new Vector2(0f, 3f);
                var bt = UiKit.CreateText("T", bPill.transform, badgeTxt, 22, bTxtCol, TextAnchor.MiddleCenter, true, bTxtCol != UiKit.InkDark);
                UiKit.Stretch(bt.rectTransform, 2f, 0f, 2f, 0f);

                var capItem = item;
                var et = tile.gameObject.AddComponent<EventTrigger>();
                AddTrigger(et, EventTriggerType.PointerClick, d => OnClickDeckItem(capItem));
                AddTrigger(et, EventTriggerType.BeginDrag, d => OnBeginDragDeckItem(capItem, d as PointerEventData));
                AddTrigger(et, EventTriggerType.Drag, d => OnDragAnyItem(d as PointerEventData));
                AddTrigger(et, EventTriggerType.EndDrag, d => OnEndDragAnyItem(d as PointerEventData));
            }

            // 绘制甲板化学反应能量连线（全部使用手绘发光条资源，零程序几何！）
            var linkSp = UiKit.LoadArtSprite("UI/ui_bar_fill_cyan");
            var goldLinkSp = UiKit.LoadArtSprite("UI/ui_bar_fill_gold");
            var dotSp = UiKit.LoadArtSprite("Vfx/fx_bubble_glow");
            for (int i = 0; i < _sim.ActiveDeckLinks.Count; i++)
            {
                var edge = _sim.ActiveDeckLinks[i];
                if (!itemCenters.TryGetValue(edge.FromInstanceId, out var p1) || !itemCenters.TryGetValue(edge.ToInstanceId, out var p2))
                    continue;
                Vector2 diff = p2 - p1;
                float len = diff.magnitude;
                if (len < 10f) continue;

                Color lCol = edge.Kind switch
                {
                    DeckLinkKind.Superconduct => new Color(0.45f, 0.96f, 1f, 0.96f),
                    DeckLinkKind.FrostHarpoon => new Color(0.58f, 0.92f, 1f, 0.90f),
                    DeckLinkKind.TreasureBoost => new Color(1f, 0.88f, 0.34f, 0.94f),
                    _ => new Color(0.48f, 1f, 0.72f, 0.94f),
                };
                var lineImg = UiKit.CreateImage("DeckLink_" + i, _deckLinkLayer,
                    edge.Kind == DeckLinkKind.TreasureBoost ? goldLinkSp : linkSp, lCol);
                lineImg.raycastTarget = false;
                lineImg.preserveAspect = false;
                var lrt = lineImg.rectTransform;
                lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.zero; lrt.pivot = new Vector2(0f, 0.5f);
                lrt.anchoredPosition = p1;
                lrt.sizeDelta = new Vector2(len, 10f);
                lrt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);

                var node = UiKit.CreateImage("DeckLinkNode_" + i, _deckLinkLayer, dotSp, lCol);
                node.raycastTarget = false;
                node.rectTransform.anchorMin = Vector2.zero; node.rectTransform.anchorMax = Vector2.zero;
                node.rectTransform.sizeDelta = new Vector2(26f, 26f);
                node.rectTransform.anchoredPosition = (p1 + p2) * 0.5f;
            }

            RefreshSelectedActionBar();
            RebuildSupplyTrayCards();
        }

        void RefreshSelectedActionBar()
        {
            CargoLootItem sel = null;
            for (int i = 0; i < _sim.Hold.Items.Count; i++)
                if (_sim.Hold.Items[i].InstanceId == _selectedDeckItemId) { sel = _sim.Hold.Items[i]; break; }
            if (sel == null) { _selectedDeckItemId = -1; _selActionBar.SetActive(false); return; }

            _selActionBar.SetActive(true);
            if (sel.IsWeapon)
            {
                string nm = GameDefs.GetWeaponTierName(sel.Def.ItemKind, sel.MergeTier);
                string desc = GameDefs.GetWeaponTierDesc(sel.Def.ItemKind, sel.MergeTier);
                _selInfoText.text = $"{nm} Lv.{sel.MergeTier} · {desc}";
                _selSellLabel.text = $"拆 +¥{45 * sel.MergeTier}";
                _selSellBtn.interactable = _sim.DeckPower.WeaponCount > 1;
            }
            else
            {
                _selInfoText.text = $"{sel.Def.Name} · 估值 ¥{sel.EstimatedValue:N0}";
                _selSellLabel.text = "丢弃腾格";
                _selSellBtn.interactable = true;
            }
        }

        void RebuildSupplyTrayCards()
        {
            for (int i = _trayRowRt.childCount - 1; i >= 0; i--) Destroy(_trayRowRt.GetChild(i).gameObject);

            if (_sim.PrepTray.Count == 0)
            {
                var emptyCard = UiKit.CreateSkinPanel("EmptyTrayHint", _trayRowRt, "UI/ui_card_inset", Color.white, true);
                UiKit.Stretch(emptyCard.rectTransform);
                var et = UiKit.CreateText("Txt", emptyCard.transform, "本波补给已全部装船！可点【刷新】或直接【迎战开火】", 26,
                    UiKit.InkDark, TextAnchor.MiddleCenter, true, false);
                UiKit.Stretch(et.rectTransform, 18f, 10f, 18f, 10f);
                return;
            }

            int count = Mathf.Min(3, _sim.PrepTray.Count);
            float gap = 0.022f;
            float w = (1f - gap * (count - 1)) / 3f;
            float startX = (1f - (w * count + gap * (count - 1))) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                int idx = i;
                var item = _sim.PrepTray[i];
                bool canMerge = _sim.Hold.FindGridMergeTargetFor(item) != null;
                bool isRich = item.IsTreasure || item.MergeTier >= 2 || canMerge;

                var card = UiKit.CreateSkinPanel("TrayCard_" + i, _trayRowRt, isRich ? "UI/ui_card_gold" : "UI/ui_card_cream", Color.white, true);
                float x0 = startX + i * (w + gap);
                card.rectTransform.SetAnchors(x0, 0.02f, x0 + w, 0.98f);
                card.gameObject.AddComponent<PressBounceFx>();

                var ic = UiKit.CreateImage("Icon", card.transform, UiKit.LoadArtSprite("Sprites/" + item.Def.SpriteName));
                ic.raycastTarget = false;
                ic.preserveAspect = true;
                ic.rectTransform.SetAnchors(0.14f, 0.42f, 0.86f, 0.92f);

                string title = item.IsWeapon ? GameDefs.GetWeaponTierName(item.Def.ItemKind, item.MergeTier) : item.Def.Name;
                var titleTxt = UiKit.CreateText("Title", card.transform, title, 24,
                    item.IsTreasure && item.Def.Rarity == LootRarity.Mythic ? new Color(0.76f, 0.12f, 0.08f) : UiKit.InkDark,
                    TextAnchor.MiddleCenter, true, false);
                titleTxt.rectTransform.SetAnchors(0.04f, 0.22f, 0.96f, 0.44f);

                string sub = item.IsWeapon
                    ? $"Lv.{item.MergeTier} · {item.Def.ShapeLabel}"
                    : $"¥{item.EstimatedValue:N0} · {item.Def.ShapeLabel.Replace("·大红", "")}";
                var subTxt = UiKit.CreateText("Sub", card.transform, sub, 22, UiKit.InkCaramel, TextAnchor.MiddleCenter, true, false);
                subTxt.rectTransform.SetAnchors(0.04f, 0.04f, 0.96f, 0.24f);

                if (canMerge)
                {
                    var mp = UiKit.CreateSkinPanel("MergeTag", card.transform, "UI/Studio/Pills/pill_jade", Color.white, true);
                    mp.raycastTarget = false;
                    mp.rectTransform.SetAnchors(0.14f, 0.78f, 0.86f, 0.99f);
                    var mt = UiKit.CreateText("T", mp.transform, "2合1升级!", 22, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
                    UiKit.Stretch(mt.rectTransform, 4f, 0f, 4f, 0f);
                }

                var et = card.gameObject.AddComponent<EventTrigger>();
                AddTrigger(et, EventTriggerType.PointerClick, d => OnClickTrayCard(idx));
                AddTrigger(et, EventTriggerType.BeginDrag, d => OnBeginDragTrayCard(idx, d as PointerEventData));
                AddTrigger(et, EventTriggerType.Drag, d => OnDragAnyItem(d as PointerEventData));
                AddTrigger(et, EventTriggerType.EndDrag, d => OnEndDragAnyItem(d as PointerEventData));
            }
        }

        void RefreshWaveDecisionUI()
        {
            if (_sim == null) return;
            int cleared = Math.Max(1, _sim.WavesCleared);
            int nextWave = Math.Min(VoyageSim.MaxWaves, _sim.CurrentWave + 1);
            int cashOut = _sim.ComputeProjectedCashOutGold();
            float curMult = GameDefs.GetWavePayoutMultiplier(cleared);
            float nextMult = GameDefs.GetWavePayoutMultiplier(nextWave);

            _decRibbonText.text = $"第 {cleared} 波 狂 潮 清 场 ！";
            _decHaulValueText.text = $"¥{cashOut:N0}";
            _decSubMultText.text = $"当前倍率 ×{curMult:0.00} ｜ 拼下一波飙升至 ×{nextMult:0.00}！";
            _decTeaserText.text = $"{_sim.GetNextWaveTeaser(nextWave)}\n风险：若下波沉船将损失甲板秘宝（可复活 1 次）";
            _decGambleLabel.text = $"赌命迎战第 {nextWave} 波（×{nextMult:0.00} + 3神装）";
            _decExtractLabel.text = $"见好就收 · 安全带出 ¥{cashOut:N0}";
        }

        // =========================================================================
        // 拖拽与点击交互（支持单点秒合 + 精准拖拽 2 合 1！）
        // =========================================================================

        Vector2 CellToLocalPos(int gx, int gy) => new Vector2(gx * (_cellSize + _cellGap), gy * (_cellSize + _cellGap));

        void OnClickDeckItem(CargoLootItem item)
        {
            if (_isDraggingItem) return;
            _selectedDeckItemId = (_selectedDeckItemId == item.InstanceId) ? -1 : item.InstanceId;
            AudioManager.Instance?.PlayClick();
            RefreshDeckPrepUI();
        }

        void OnClickTrayCard(int trayIndex)
        {
            if (_isDraggingItem || _sim == null) return;
            if (_sim.TryAutoPlaceOrMergeTrayItem(trayIndex, out bool merged, out var res))
            {
                PlayPrepFeedback(merged, res);
                RefreshDeckPrepUI();
            }
            else
            {
                AudioManager.Instance?.PlaySfx("sfx_shark_roar", 0.45f, 1.3f);
                UiKit.SpawnFloatingToast("甲板已满！先 2合1 腾格或点【扩舱 +4格】", new Vector2(0f, 120f), UiKit.BrightGold, 28);
            }
        }

        void OnBeginDragTrayCard(int trayIndex, PointerEventData pd)
        {
            if (_sim == null || trayIndex < 0 || trayIndex >= _sim.PrepTray.Count) return;
            _isDraggingItem = true;
            _dragFromTray = true;
            _dragTrayIndex = trayIndex;
            _dragItem = _sim.PrepTray[trayIndex];
            _dragRot = 0;
            StartDragGhost(pd);
        }

        void OnBeginDragDeckItem(CargoLootItem item, PointerEventData pd)
        {
            if (_sim == null || item == null) return;
            _isDraggingItem = true;
            _dragFromTray = false;
            _dragTrayIndex = -1;
            _dragItem = item;
            _dragRot = item.Rotation;
            StartDragGhost(pd);
        }

        void StartDragGhost(PointerEventData pd)
        {
            _dragGhostIcon.sprite = UiKit.LoadArtSprite("Sprites/" + _dragItem.Def.SpriteName);
            _dragGhostTag.text = _dragItem.IsWeapon ? $"Lv.{_dragItem.MergeTier} 拖放/合成" : _dragItem.Def.Name;
            _dragGhostRt.gameObject.SetActive(true);
            OnDragAnyItem(pd);
        }

        void OnDragAnyItem(PointerEventData pd)
        {
            if (!_isDraggingItem || _dragItem == null || pd == null) return;
            var overlayRt = _deckPrepOverlay.GetComponent<RectTransform>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRt, pd.position, pd.pressEventCamera, out var ovPos);
            _dragGhostRt.anchoredPosition = ovPos + new Vector2(0f, 36f);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_deckGridRt, pd.position, pd.pressEventCamera, out var gLocal);
            float step = _cellSize + _cellGap;
            _hoverGx = Mathf.FloorToInt((gLocal.x + _cellGap * 0.5f) / step);
            _hoverGy = Mathf.FloorToInt((gLocal.y + _cellGap * 0.5f) / step);

            var hit = _sim.Hold.GetItemAt(_hoverGx, _hoverGy);
            _hoverCanMerge = hit != null && hit.InstanceId != _dragItem.InstanceId && hit.CanMergeWith(_dragItem);
            _hoverCanPlace = !_hoverCanMerge && _sim.Hold.CanPlace(_dragItem.Def, _dragRot, _hoverGx, _hoverGy, _dragFromTray ? -1 : _dragItem.InstanceId);

            _dragGhostTag.text = _hoverCanMerge ? $"松手 2合1 升 Lv.{_dragItem.MergeTier + 1}!" : (_hoverCanPlace ? "可放置" : "挪至空格或同类件");
            HighlightGridForDrag();
        }

        void HighlightGridForDrag()
        {
            var hold = _sim.Hold;
            var hoverCells = new HashSet<GridCell>();
            if (_hoverCanPlace)
            {
                var sc = CargoHoldGrid.GetRotatedCells(_dragItem.Def.BaseCells, _dragRot);
                for (int i = 0; i < sc.Length; i++) hoverCells.Add(new GridCell(_hoverGx + sc[i].X, _hoverGy + sc[i].Y));
            }

            int idx = 0;
            for (int y = 0; y < hold.Rows; y++)
            {
                for (int x = 0; x < hold.Cols; x++)
                {
                    if (idx >= _gridCellImgs.Count) return;
                    var img = _gridCellImgs[idx++];
                    if (!hold.IsCellInBounds(x, y)) continue;
                    var occ = hold.GetItemAt(x, y);
                    if (occ != null && occ.InstanceId != _dragItem.InstanceId && occ.CanMergeWith(_dragItem))
                        img.color = new Color(0.45f, 1f, 0.72f, 1f); // 所有可合成目标格高亮亮翠绿！
                    else if (hoverCells.Contains(new GridCell(x, y)))
                        img.color = new Color(1f, 0.94f, 0.55f, 1f);
                    else
                        img.color = hold.IsEngineCell(x, y) ? new Color(0.68f, 0.78f, 0.86f, 1f) : Color.white;
                }
            }
        }

        void OnEndDragAnyItem(PointerEventData pd)
        {
            if (!_isDraggingItem) return;
            _isDraggingItem = false;
            _dragGhostRt.gameObject.SetActive(false);

            bool ok = false;
            bool merged = false;
            CargoLootItem res = null;
            if (_dragFromTray)
                ok = _sim.TryPlaceOrMergeTrayItem(_dragTrayIndex, _hoverGx, _hoverGy, _dragRot, out merged, out res);
            else if (_dragItem != null)
                ok = _sim.TryMoveOrMergeDeckItem(_dragItem.InstanceId, _hoverGx, _hoverGy, _dragRot, out merged, out res);

            if (ok) PlayPrepFeedback(merged, res);
            RefreshDeckPrepUI();
        }

        void PlayPrepFeedback(bool merged, CargoLootItem res)
        {
            if (merged && res != null)
            {
                AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.98f, 1.05f + res.MergeTier * 0.08f);
                PlatformService.VibrateMedium();
                string nm = GameDefs.GetWeaponTierName(res.Def.ItemKind, res.MergeTier);
                UiKit.SpawnFloatingToast($"2合1 进化！【{nm} Lv.{res.MergeTier}】", new Vector2(0f, 160f), UiKit.BrightGold, 34);
            }
            else
            {
                AudioManager.Instance?.PlaySfx("sfx_coin_clink", 0.72f, 1.1f);
                PlatformService.VibrateLight();
            }
        }

        void OnClickOneTapMerge()
        {
            if (_sim == null) return;
            if (_sim.TryOneTapMergeAll(out int cnt, out int topTier))
            {
                AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 1.0f, 1.12f);
                PlatformService.VibrateMedium();
                UiKit.SpawnFloatingToast($"连环合成 ×{cnt}！最高进化 Lv.{topTier}！", new Vector2(0f, 180f), UiKit.BrightGold, 34);
                RefreshDeckPrepUI();
            }
        }

        void OnClickReroll(bool byAd)
        {
            if (_sim == null) return;
            bool offerBasket = byAd && !_sim.Hold.EmergencyBasketActive && _sim.Hold.GetFreeCellCount() <= 4;
            if (offerBasket)
            {
                _app.RequestRewardedAd("emergency_basket", "调遣甲板应急吊篮（立增 +4 格）...", () =>
                {
                    if (_sim.ApplyAdEmergencyBasket())
                    {
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.95f);
                        RefreshDeckPrepUI();
                    }
                });
                return;
            }
            if (byAd)
            {
                _app.RequestRewardedAd("deluxe_supply_reroll", "空投高阶甲板武备补给...", () =>
                {
                    if (_sim.TryRerollPrepTray(true))
                    {
                        AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.95f);
                        RefreshDeckPrepUI();
                    }
                });
            }
            else if (_sim.TryRerollPrepTray(false))
            {
                AudioManager.Instance?.PlaySfx("sfx_coin_clink", 0.85f);
                RefreshDeckPrepUI();
            }
        }

        void OnClickRotateSelected()
        {
            for (int i = 0; i < _sim.Hold.Items.Count; i++)
            {
                if (_sim.Hold.Items[i].InstanceId == _selectedDeckItemId)
                {
                    _sim.Hold.TryRotateInPlace(_sim.Hold.Items[i]);
                    _sim.RefreshDeckState();
                    RefreshDeckPrepUI();
                    return;
                }
            }
        }

        void OnClickSellSelected()
        {
            if (_sim.TrySellDeckItem(_selectedDeckItemId, out int coins))
            {
                _selectedDeckItemId = -1;
                AudioManager.Instance?.PlaySfx("sfx_coin_clink", 0.85f);
                UiKit.SpawnFloatingToast($"拆解成功 +¥{coins} 战备币", new Vector2(0f, 140f), UiKit.BrightGold, 28);
                RefreshDeckPrepUI();
            }
        }

        void OnClickLaunchWave()
        {
            if (_sim == null) return;
            _selectedDeckItemId = -1;
            if (_sim.StartCurrentWaveBattle())
            {
                AudioManager.Instance?.PlaySfx("sfx_foghorn_extract", 0.82f, 1.15f);
                PlatformService.VibrateMedium();
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
                RefreshTopHud();
            }
        }

        void OnClickGambleNextWave()
        {
            if (_sim == null) return;
            if (_sim.ChooseGambleNextWave())
            {
                AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.95f);
                PlatformService.VibrateMedium();
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
            }
        }

        void OnClickExtractNow()
        {
            if (_sim == null) return;
            if (_sim.ChooseExtractNow())
            {
                _lastSyncedPhase = _sim.Phase;
                SyncOverlayVisibility();
                _app.OnVoyageExtracted(_sim);
            }
        }

        void OnClickRescueReviveAd()
        {
            if (_sim == null) return;
            _app.RequestRewardedAd("sinking_revive", "紧急修补船壳，满血震碎周边怪潮...", () =>
            {
                if (_sim.ApplyAdRescueRevive())
                {
                    AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 1.0f);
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

        static Color GetWeaponTierFrameTint(int tier) => tier switch
        {
            1 => new Color(0.84f, 0.98f, 0.88f, 1f),
            2 => new Color(0.76f, 0.92f, 1f, 1f),
            3 => new Color(0.96f, 0.84f, 1f, 1f),
            _ => new Color(1f, 0.84f, 0.68f, 1f),
        };

        static Color GetTreasureFrameTint(LootRarity r) => r switch
        {
            LootRarity.Mythic => new Color(1f, 0.78f, 0.72f, 1f),
            LootRarity.Epic => new Color(0.95f, 0.84f, 1f, 1f),
            _ => new Color(1f, 0.96f, 0.84f, 1f),
        };
    }
}
