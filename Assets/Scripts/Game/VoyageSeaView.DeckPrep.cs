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
    /// 《暗潮摸金船》v6.0 【一体分屏 · 下半屏深木战舰实时甲板台】（Partial 2/2）：
    /// - 彻底消灭浅米黄 ERP 全屏弹窗与 5 按钮拼盘！全程常驻深海铆钉铜木战舰甲板，与上方狂涛大海浑然一体；
    /// - 6×3 物理扩船甲板：开局 10 格暗橡木炮位 + 两侧暗铁锁定船舷，战中随时拖【甲板扩建板】真实扩宽战舰至 18 格；
    /// - 战中实时 2合1 进化 + 实时能量连线 + 每门炮开火时对应甲板格子同步后坐跳动（RecoilPulse）；
    /// - 底部左侧 3 槽深木补给箱（击杀与跨海区自动空投，单点极速合成/扩船，也可按住直拖进任意格子）+ 右侧仅 2 枚规整铜钮！
    /// </summary>
    public sealed partial class VoyageSeaView
    {
        // 下半屏常驻深木战舰甲板台（无全屏弹窗！）
        RectTransform _deckConsoleRt;
        RectTransform _deckGridRt;
        RectTransform _deckLinkLayer;
        RectTransform _deckItemsLayer;
        Image _supplyBarFill;
        RectTransform _trayRowRt;

        // 右侧仅 2 枚规整铜钮（绝不堆 5 个花哨按钮！）
        Button _supplyRefreshBtn;
        Image _supplyRefreshBg;
        Text _supplyRefreshLabel;
        Button _primaryDeckBtn;
        Image _primaryDeckBg;
        Text _primaryDeckLabel;

        // 选中甲板件后的极简浮动微操作条（平时隐藏）
        GameObject _selActionBar;
        Text _selInfoText;
        Button _selRotateBtn;
        Button _selSellBtn;
        Text _selSellLabel;

        float _cellSize = 132f;
        float _cellGap = 8f;
        int _selectedDeckItemId = -1;
        readonly List<Image> _gridCellImgs = new List<Image>();
        readonly Dictionary<int, RectTransform> _deckItemTiles = new Dictionary<int, RectTransform>();

        // 实时拖拽浮影（战中与整备期全程通用！）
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
        bool _hoverCanExpand;
        bool _hoverCanPlace;

        // 沉船紧急复活弹窗（唯一保留的应急弹窗，统一暗海铜风格！）
        GameObject _rescueModal;
        Text _rescueDescText;

        void BuildDockedDeckConsole()
        {
            var consoleBg = UiKit.CreateSkinPanel("DockedDeckConsole", transform, "UI/ui_hud_dark_plate", new Color(0.94f, 0.96f, 1f, 1f), true);
            _deckConsoleRt = consoleBg.rectTransform;
            _deckConsoleRt.SetAnchors(0f, 0.004f, 1f, 0.422f);

            // 上区：深海实木凹槽甲板格盘（6×3 物理扩船炮位）
            var gridWell = UiKit.CreatePanel("DeckGridWell", _deckConsoleRt, new Color(0.036f, 0.072f, 0.104f, 0.84f), false);
            gridWell.raycastTarget = false;
            gridWell.rectTransform.SetAnchors(0.024f, 0.374f, 0.976f, 0.964f);

            _deckGridRt = UiKit.CreateRect("DeckGrid", gridWell.transform);
            _deckGridRt.anchorMin = new Vector2(0.5f, 0.5f);
            _deckGridRt.anchorMax = new Vector2(0.5f, 0.5f);

            // 选中甲板件的紧凑操作条（仅点击某格时弹出在格盘最上沿，绝不遮挡底部补给！）
            var selBar = UiKit.CreateSkinPanel("SelectedActionBar", _deckConsoleRt, "UI/Studio/Pills/pill_obsidian", Color.white, true);
            selBar.rectTransform.SetAnchors(0.03f, 0.878f, 0.97f, 0.968f);
            _selActionBar = selBar.gameObject;
            _selInfoText = UiKit.CreateText("Info", selBar.transform, "鱼叉主炮 Lv.1", 23,
                UiKit.BrightIvory, TextAnchor.MiddleLeft, true, true);
            _selInfoText.rectTransform.SetAnchors(0.035f, 0.06f, 0.52f, 0.94f);
            _selRotateBtn = UiKit.CreateSkinButton("RotBtn", selBar.transform, "UI/ui_btn_ocean", "旋转",
                UiKit.BrightIvory, 22, OnClickRotateSelected);
            _selRotateBtn.GetComponent<RectTransform>().SetAnchors(0.53f, 0.10f, 0.69f, 0.90f);
            _selSellBtn = UiKit.CreateSkinButton("SellBtn", selBar.transform, "UI/ui_btn_coral", "拆解",
                UiKit.BrightIvory, 22, OnClickSellSelected);
            _selSellBtn.GetComponent<RectTransform>().SetAnchors(0.705f, 0.10f, 0.885f, 0.90f);
            _selSellLabel = _selSellBtn.GetComponentInChildren<Text>();
            var closeSelBtn = UiKit.CreateSkinButton("CloseSelBtn", selBar.transform, "UI/Studio/Pills/pill_obsidian", "关",
                UiKit.BrightGold, 22, () => { _selectedDeckItemId = -1; RefreshSelectedBar(); RefreshDockedDeckGrid(); });
            closeSelBtn.GetComponent<RectTransform>().SetAnchors(0.90f, 0.10f, 0.98f, 0.90f);
            _selActionBar.SetActive(false);

            // 中缝：细长亮金【空投补给蓄能条】（杀怪蓄满自动往下方空槽掉新炮/扩建板！）
            var meterTrack = UiKit.CreateSkinPanel("SupplyMeterTrack", _deckConsoleRt, "UI/ui_hp_frame_dark", Color.white, true);
            meterTrack.pixelsPerUnitMultiplier = 3.6f;
            meterTrack.raycastTarget = false;
            meterTrack.rectTransform.SetAnchors(0.024f, 0.340f, 0.728f, 0.368f);
            _supplyBarFill = UiKit.CreateSkinPanel("Fill", meterTrack.transform, "UI/ui_bar_fill_gold", Color.white, true);
            _supplyBarFill.raycastTarget = false;
            _supplyBarFill.rectTransform.SetAnchors(0.01f, 0.14f, 0.12f, 0.86f);

            // 下区左侧：3 槽深橡木补给箱（单点极速合成/扩船，也可按住直拖进甲板！）
            _trayRowRt = UiKit.CreateRect("SupplyTrayRow", _deckConsoleRt);
            _trayRowRt.SetAnchors(0.024f, 0.024f, 0.728f, 0.330f);

            // 下区右侧：仅 2 枚规整铜钮（上：刷新/免费空投；下：开火远航 / 一键合体 / 2×加速）
            var rightCol = UiKit.CreateRect("RightActionCol", _deckConsoleRt);
            rightCol.SetAnchors(0.742f, 0.024f, 0.976f, 0.364f);

            _supplyRefreshBtn = UiKit.CreateSkinButton("RefreshSupplyBtn", rightCol, "UI/ui_btn_ocean", "刷新 ¥40\n余 ¥90",
                UiKit.BrightIvory, 23, OnClickRefreshOrAdSupply);
            _supplyRefreshBtn.GetComponent<RectTransform>().SetAnchors(0f, 0.525f, 1f, 1f);
            _supplyRefreshBg = _supplyRefreshBtn.GetComponent<Image>();
            _supplyRefreshLabel = _supplyRefreshBtn.GetComponentInChildren<Text>();

            _primaryDeckBtn = UiKit.CreateSkinButton("PrimaryDeckBtn", rightCol, "UI/ui_btn_jade", "开火远航!",
                UiKit.BrightIvory, 27, OnClickPrimaryDeckAction);
            _primaryDeckBtn.GetComponent<RectTransform>().SetAnchors(0f, 0f, 1f, 0.475f);
            _primaryDeckBg = _primaryDeckBtn.GetComponent<Image>();
            _primaryDeckLabel = _primaryDeckBtn.GetComponentInChildren<Text>();

            // 顶层拖拽幽灵浮影（置于 transform 最末，保证从托盘拖到甲板全程浮于最上层！）
            _dragGhostRt = UiKit.CreateRect("DragGhost", transform);
            _dragGhostRt.sizeDelta = new Vector2(126f, 126f);
            _dragGhostIcon = UiKit.CreateImage("Ic", _dragGhostRt, UiKit.LoadArtSprite("Sprites/mod_harpoon_cannon"), new Color(1f, 1f, 1f, 0.92f));
            _dragGhostIcon.raycastTarget = false;
            _dragGhostIcon.preserveAspect = true;
            UiKit.Stretch(_dragGhostIcon.rectTransform, 6f, 6f, 6f, 6f);
            var gPill = UiKit.CreateSkinPanel("Pill", _dragGhostRt, "UI/Studio/Pills/pill_jade", Color.white, true);
            gPill.raycastTarget = false;
            gPill.rectTransform.sizeDelta = new Vector2(154f, 38f);
            gPill.rectTransform.anchoredPosition = new Vector2(0f, 78f);
            _dragGhostTag = UiKit.CreateText("Txt", gPill.transform, "2合1进化!", 23, UiKit.BrightGold, TextAnchor.MiddleCenter, true, true);
            UiKit.Stretch(_dragGhostTag.rectTransform, 4f, 0f, 4f, 0f);
            _dragGhostRt.gameObject.SetActive(false);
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
                "战船遭狂潮重创即将沉没！\n本局战利品即将沉海归零！", 27,
                UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
            _rescueDescText.rectTransform.SetAnchors(0.06f, 0.36f, 0.94f, 0.55f);

            var rescueBtn = UiKit.CreateAdButton("RescueBtn", card.transform, "满血复活 · 震碎怪潮！", false, 29, OnClickRescueReviveAd);
            rescueBtn.GetComponent<RectTransform>().SetAnchors(0.06f, 0.18f, 0.94f, 0.33f);

            var abandonBtn = UiKit.CreateSkinButton("AbandonBtn", card.transform, "UI/Studio/Pills/pill_obsidian",
                "放弃战利品返港（仅领 ¥300 救济）", UiKit.BrightGold, 24, OnClickAbandonAtSea);
            abandonBtn.GetComponent<RectTransform>().SetAnchors(0.12f, 0.05f, 0.88f, 0.145f);

            _rescueModal.SetActive(false);
        }

        public void SyncOverlayVisibility()
        {
            if (_sim == null) return;
            bool inRescue = _sim.Phase == VoyagePhase.SinkingRescue;
            _rescueModal.SetActive(inRescue);
            if (inRescue)
                _rescueDescText.text = $"战船在【{_sim.GetSectorTitle(_sim.CurrentSector)}】遭重创！\n本局 ¥{_sim.ComputeProjectedCashOutGold():N0} 战利品即将沉海！";

            RefreshDockedDeckGrid();
            RefreshSupplyTrayUI();
            RefreshLiveDeckButtonsAndMeter();
            RefreshSelectedBar();

            if (inRescue || _sim.Phase == VoyagePhase.Extracted || _sim.Phase == VoyagePhase.LostAtSea)
            {
                CancelActiveDrag();
                for (int i = 0; i < _floatLabelPool.Count; i++) _floatLabelPool[i].Txt.gameObject.SetActive(false);
            }
        }

        void SyncLiveDeckIfChanged()
        {
            if (_sim == null || _isDraggingItem) return;

            int traySig = _sim.PrepTray.Count * 1009;
            for (int i = 0; i < _sim.PrepTray.Count; i++)
                traySig = traySig * 31 + _sim.PrepTray[i].InstanceId * 7 + _sim.PrepTray[i].MergeTier;
            if (traySig != _lastTrayVisualSignature)
            {
                _lastTrayVisualSignature = traySig;
                RefreshSupplyTrayUI();
            }

            int holdSig = _sim.Hold.GetTotalUsableCells() * 997 + _sim.Hold.Items.Count * 53;
            for (int i = 0; i < _sim.Hold.Items.Count; i++)
            {
                var it = _sim.Hold.Items[i];
                holdSig = holdSig * 31 + it.InstanceId * 13 + it.MergeTier * 5 + it.GridX * 3 + it.GridY * 11 + it.Rotation;
            }
            if (holdSig != _lastHoldVisualSignature)
            {
                _lastHoldVisualSignature = holdSig;
                RefreshDockedDeckGrid();
                RefreshSupplyTrayUI();
            }
        }

        void UpdateDeckTileRecoilPulses()
        {
            if (_sim == null || _deckItemTiles.Count == 0) return;
            for (int i = 0; i < _sim.Hold.Items.Count; i++)
            {
                var it = _sim.Hold.Items[i];
                if (_deckItemTiles.TryGetValue(it.InstanceId, out var trt) && trt != null)
                {
                    float s = 1f + it.RecoilPulse * 0.14f;
                    trt.localScale = new Vector3(s, s, 1f);
                }
            }
        }

        void RefreshLiveDeckButtonsAndMeter()
        {
            if (_sim == null || _supplyBarFill == null) return;

            _supplyBarFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.03f, 0.99f, Mathf.Clamp01(_sim.SupplyCharge)), 0.86f);

            bool canCoinRefresh = _sim.WaveCoins >= VoyageSim.RerollCost;
            _supplyRefreshBg.sprite = UiKit.LoadArtSprite(canCoinRefresh ? "UI/ui_btn_ocean" : "UI/ui_btn_amber");
            _supplyRefreshLabel.text = canCoinRefresh
                ? $"刷新 ¥{VoyageSim.RerollCost}\n余 ¥{_sim.WaveCoins}"
                : "免费空投\n看视频领";
            _supplyRefreshBtn.interactable = _sim.Phase == VoyagePhase.DeckPrep || _sim.Phase == VoyagePhase.Sailing;

            if (_sim.Phase == VoyagePhase.DeckPrep)
            {
                _primaryDeckBg.sprite = UiKit.LoadArtSprite("UI/ui_btn_jade");
                _primaryDeckLabel.text = "开火远航!";
                _primaryDeckBtn.interactable = true;
            }
            else if (_sim.Phase == VoyagePhase.Sailing)
            {
                int merges = _sim.CountAvailableMerges();
                if (merges > 0)
                {
                    _primaryDeckBg.sprite = UiKit.LoadArtSprite("UI/ui_btn_amber");
                    _primaryDeckLabel.text = $"一键合体\n({merges} 组可升)";
                }
                else
                {
                    _primaryDeckBg.sprite = UiKit.LoadArtSprite("UI/ui_btn_jade");
                    _primaryDeckLabel.text = _sim.BattleSpeedMultiplier > 1.2f ? "航速 2×" : "航速 1×";
                }
                _primaryDeckBtn.interactable = true;
            }
        }

        public void RefreshDockedDeckGrid()
        {
            if (_sim == null || _deckGridRt == null) return;
            _sim.RefreshDeckState();
            var hold = _sim.Hold;

            for (int i = _deckGridRt.childCount - 1; i >= 0; i--) Destroy(_deckGridRt.GetChild(i).gameObject);
            _gridCellImgs.Clear();
            _deckItemTiles.Clear();

            float maxW = 948f;
            float maxH = 442f;
            _cellGap = 8f;
            _cellSize = Mathf.Clamp(Mathf.Min((maxW - _cellGap * (hold.Cols - 1)) / hold.Cols, (maxH - _cellGap * (hold.Rows - 1)) / hold.Rows), 98f, 138f);
            float boardW = hold.Cols * _cellSize + (hold.Cols - 1) * _cellGap;
            float boardH = hold.Rows * _cellSize + (hold.Rows - 1) * _cellGap;
            _deckGridRt.sizeDelta = new Vector2(boardW, boardH);
            _deckGridRt.anchoredPosition = Vector2.zero;

            for (int y = 0; y < hold.Rows; y++)
            {
                for (int x = 0; x < hold.Cols; x++)
                {
                    bool unlocked = hold.IsCellUnlocked(x, y);
                    bool expandable = !unlocked && hold.IsExpandableLockedCell(x, y);
                    Color cellCol = unlocked
                        ? new Color(0.95f, 0.92f, 0.88f, 1f)
                        : (expandable ? new Color(0.28f, 0.37f, 0.46f, 0.72f) : new Color(0.18f, 0.24f, 0.30f, 0.52f));
                    var cellImg = UiKit.CreateSkinPanel($"Cell_{x}_{y}", _deckGridRt, "UI/ui_cargo_slot", cellCol, true);
                    cellImg.raycastTarget = false;
                    var crt = cellImg.rectTransform;
                    crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.zero; crt.pivot = Vector2.zero;
                    crt.sizeDelta = new Vector2(_cellSize, _cellSize);
                    crt.anchoredPosition = CellToLocalPos(x, y);
                    _gridCellImgs.Add(cellImg);

                    if (expandable)
                    {
                        var plusTxt = UiKit.CreateText("ExpandPlus", crt, "+", 32,
                            new Color(0.96f, 0.86f, 0.48f, 0.96f), TextAnchor.MiddleCenter, true, true);
                        UiKit.Stretch(plusTxt.rectTransform, 4f, 4f, 4f, 4f);
                    }
                }
            }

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
                Vector2 center = origin + new Vector2(pxW * 0.5f, pxH * 0.5f);
                itemCenters[item.InstanceId] = center;

                bool selected = item.InstanceId == _selectedDeckItemId;
                Color tileTint = item.IsWeapon ? GetWeaponTierFrameTint(item.MergeTier) : GetTreasureFrameTint(item.Def.Rarity);
                if (selected) tileTint = Color.Lerp(tileTint, Color.white, 0.35f);

                // 全甲板统一采用雕刻暗橡木+盘绳铜框（彻底消灭浅米黄/亮粉卡片贴片，传世大红内嵌鎏金辉光！）
                var tile = UiKit.CreateSkinPanel("DeckItem_" + item.InstanceId, _deckItemsLayer, "UI/ui_cargo_slot_gold", tileTint, true);
                var trt = tile.rectTransform;
                // 轴心放正中以支持开火时原地后坐弹跳动画（RecoilPulse）！
                trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.zero; trt.pivot = new Vector2(0.5f, 0.5f);
                trt.sizeDelta = new Vector2(pxW, pxH);
                trt.anchoredPosition = center;
                _deckItemTiles[item.InstanceId] = trt;

                if (item.IsTreasure && item.Def.Rarity >= LootRarity.Epic)
                {
                    var auraCol = item.Def.Rarity == LootRarity.Mythic
                        ? new Color(1f, 0.42f, 0.24f, 0.72f)
                        : new Color(0.86f, 0.58f, 1f, 0.55f);
                    var aura = UiKit.CreateImage("RelicAura", trt, UiKit.LoadArtSprite("Vfx/fx_wreck_glint"), auraCol);
                    aura.raycastTarget = false;
                    UiKit.Stretch(aura.rectTransform, 6f, 20f, 6f, 6f);
                }

                // 图标与底部 Lv 徽章严格分域，确保 0% 压字！
                var ic = UiKit.CreateImage("Icon", trt, UiKit.LoadArtSprite("Sprites/" + item.Def.SpriteName));
                ic.raycastTarget = false;
                ic.preserveAspect = true;
                UiKit.Stretch(ic.rectTransform, 8f, 36f, 8f, 6f);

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
                bPill.rectTransform.anchoredPosition = new Vector2(0f, 6f);
                bPill.rectTransform.sizeDelta = new Vector2(Mathf.Min(pxW - 14f, 108f), 34f);
                var bTxt = UiKit.CreateText("Txt", bPill.transform, badgeTxt, 22, bTxtCol, TextAnchor.MiddleCenter, true, bTxtCol == UiKit.BrightIvory);
                UiKit.Stretch(bTxt.rectTransform, 4f, 0f, 4f, 0f);

                var capturedItem = item;
                var et = tile.gameObject.AddComponent<EventTrigger>();
                AddTrigger(et, EventTriggerType.PointerClick, _ => OnClickDeckTile(capturedItem));
                AddTrigger(et, EventTriggerType.BeginDrag, d => BeginDragDeckItem(capturedItem, d as PointerEventData));
                AddTrigger(et, EventTriggerType.Drag, d => UpdateDragItem(d as PointerEventData));
                AddTrigger(et, EventTriggerType.EndDrag, d => EndDragItem(d as PointerEventData));
            }

            // 绘制相邻能量连线 + 发光接点珠（置于 _deckItemsLayer 之上以确保焊点光晕清晰耀眼！）
            var nodeOverlay = UiKit.CreateRect("DeckLinkNodes", _deckGridRt);
            UiKit.Stretch(nodeOverlay);
            var glintSp = UiKit.LoadArtSprite("Vfx/fx_coin_glint");
            for (int i = 0; i < _sim.ActiveDeckLinks.Count; i++)
            {
                var e = _sim.ActiveDeckLinks[i];
                if (!itemCenters.TryGetValue(e.FromInstanceId, out var a) || !itemCenters.TryGetValue(e.ToInstanceId, out var b))
                    continue;
                Color lineCol = e.Kind switch
                {
                    DeckLinkKind.Superconduct => new Color(0.36f, 0.96f, 1f, 0.96f),
                    DeckLinkKind.FrostHarpoon => new Color(0.56f, 0.92f, 1f, 0.92f),
                    DeckLinkKind.TreasureBoost => new Color(1f, 0.84f, 0.28f, 0.94f),
                    _ => new Color(0.36f, 1f, 0.72f, 0.94f),
                };
                Vector2 diff = b - a;
                float dist = diff.magnitude;
                if (dist < 4f) continue;
                var wire = UiKit.CreateImage("LinkWire_" + i, _deckLinkLayer, UiKit.RoundedSprite, lineCol);
                wire.raycastTarget = false;
                var wrt = wire.rectTransform;
                wrt.anchorMin = Vector2.zero; wrt.anchorMax = Vector2.zero;
                wrt.pivot = new Vector2(0.5f, 0.5f);
                wrt.anchoredPosition = (a + b) * 0.5f;
                wrt.sizeDelta = new Vector2(dist, 12f);
                wrt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);

                if (glintSp != null)
                {
                    var node = UiKit.CreateImage("LinkNode_" + i, nodeOverlay, glintSp, lineCol);
                    node.raycastTarget = false;
                    var nrt = node.rectTransform;
                    nrt.anchorMin = Vector2.zero; nrt.anchorMax = Vector2.zero;
                    nrt.pivot = new Vector2(0.5f, 0.5f);
                    nrt.anchoredPosition = (a + b) * 0.5f;
                    nrt.sizeDelta = new Vector2(36f, 36f);
                }
            }
        }

        void RefreshSupplyTrayUI()
        {
            if (_sim == null || _trayRowRt == null) return;
            for (int i = _trayRowRt.childCount - 1; i >= 0; i--) Destroy(_trayRowRt.GetChild(i).gameObject);

            const int slotCount = 3;
            float gap = 0.022f;
            float w = (1f - gap * (slotCount - 1)) / slotCount;
            for (int i = 0; i < slotCount; i++)
            {
                float x0 = i * (w + gap);
                float x1 = x0 + w;

                if (i >= _sim.PrepTray.Count)
                {
                    var empty = UiKit.CreateSkinPanel("EmptySlot_" + i, _trayRowRt, "UI/ui_cargo_slot", new Color(0.32f, 0.40f, 0.48f, 0.72f), true);
                    empty.raycastTarget = false;
                    empty.rectTransform.SetAnchors(x0, 0f, x1, 1f);
                    var etxt = UiKit.CreateText("EmptyTxt", empty.transform, "杀怪蓄满\n自动空投", 22,
                        UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
                    UiKit.Stretch(etxt.rectTransform, 6f, 6f, 6f, 6f);
                    continue;
                }

                int idx = i;
                var item = _sim.PrepTray[i];
                bool canMerge = item.IsWeapon && _sim.Hold.FindGridMergeTargetFor(item) != null;
                bool isPlank = item.IsPlank;
                bool isMythic = item.IsTreasure && item.Def.Rarity == LootRarity.Mythic;

                // 深橡木金属质感槽底（绝不用惨白/浅米黄卡片！）
                Color cardTint = canMerge
                    ? new Color(0.58f, 0.92f, 0.76f, 1f)
                    : (isPlank ? new Color(0.96f, 0.86f, 0.58f, 1f)
                    : (isMythic ? new Color(0.96f, 0.64f, 0.56f, 1f) : new Color(0.76f, 0.72f, 0.66f, 1f)));
                var card = UiKit.CreateSkinPanel("TraySlot_" + i, _trayRowRt, "UI/ui_cargo_slot_gold", cardTint, true);
                card.rectTransform.SetAnchors(x0, 0f, x1, 1f);

                // 顶部极简行动标签（可2合1 / 扩船+2格 / 传世大红 / 星级）
                string tagStr = canMerge ? "可2合1!"
                    : (isPlank ? "扩船+2格"
                    : (isMythic ? "传世大红!"
                    : (item.IsWeapon ? $"Lv.{item.MergeTier}" : $"¥{item.EstimatedValue / 1000f:0.0}k")));
                string tagSkin = canMerge ? "UI/Studio/Pills/pill_jade"
                    : (isPlank ? "UI/Studio/Pills/pill_gold"
                    : (isMythic ? "UI/Studio/Pills/pill_crimson" : "UI/Studio/Pills/pill_obsidian"));
                Color tagCol = isPlank ? UiKit.InkDark : (canMerge || isMythic ? UiKit.BrightGold : UiKit.BrightIvory);
                var tagBg = UiKit.CreateSkinPanel("TagPill", card.transform, tagSkin, Color.white, true);
                tagBg.raycastTarget = false;
                tagBg.rectTransform.SetAnchors(0.07f, 0.77f, 0.93f, 0.955f);
                var tagTxt = UiKit.CreateText("Txt", tagBg.transform, tagStr, 22, tagCol, TextAnchor.MiddleCenter, true, !isPlank);
                UiKit.Stretch(tagTxt.rectTransform, 4f, 0f, 4f, 0f);

                // 中央大图标（上下留足净空，零压字！）
                var ic = UiKit.CreateImage("Icon", card.transform, UiKit.LoadArtSprite("Sprites/" + item.Def.SpriteName));
                ic.raycastTarget = false;
                ic.preserveAspect = true;
                ic.rectTransform.SetAnchors(0.10f, 0.25f, 0.90f, 0.75f);

                // 底部暗黑铭牌短名（高对比亮象牙白，拒绝灰字！）
                string shortTitle = item.IsPlank ? "甲板扩建"
                    : (item.IsWeapon ? GetCompactWeaponName(item.Def.ItemKind) : ShortenName(item.Def.Name, 5));
                var nameBg = UiKit.CreateSkinPanel("NamePlate", card.transform, "UI/Studio/Pills/pill_obsidian", new Color(1f, 1f, 1f, 0.94f), true);
                nameBg.raycastTarget = false;
                nameBg.rectTransform.SetAnchors(0.05f, 0.04f, 0.95f, 0.23f);
                var nm = UiKit.CreateText("Name", nameBg.transform, shortTitle, 22, UiKit.BrightIvory, TextAnchor.MiddleCenter, true, true);
                UiKit.Stretch(nm.rectTransform, 4f, 0f, 4f, 0f);

                var et = card.gameObject.AddComponent<EventTrigger>();
                AddTrigger(et, EventTriggerType.PointerClick, _ => OnClickTrayCard(idx));
                AddTrigger(et, EventTriggerType.BeginDrag, d => BeginDragTrayItem(idx, d as PointerEventData));
                AddTrigger(et, EventTriggerType.Drag, d => UpdateDragItem(d as PointerEventData));
                AddTrigger(et, EventTriggerType.EndDrag, d => EndDragItem(d as PointerEventData));
            }
        }

        static string GetCompactWeaponName(DeckItemKind kind) => kind switch
        {
            DeckItemKind.HarpoonCannon => "鱼叉主炮",
            DeckItemKind.TeslaCoil => "雷电链塔",
            DeckItemKind.MineBay => "浮雷投舱",
            DeckItemKind.FrostAnchor => "寒潮冰锚",
            DeckItemKind.OverclockGear => "超频罗盘",
            DeckItemKind.DeckPlank => "甲板扩建",
            _ => "舰炮组件",
        };

        static string ShortenName(string s, int maxLen)
        {
            if (string.IsNullOrEmpty(s) || s.Length <= maxLen) return s ?? "";
            return s.Substring(0, maxLen);
        }

        void RefreshSelectedBar()
        {
            if (_sim == null || _selActionBar == null) return;
            CargoLootItem found = null;
            for (int i = 0; i < _sim.Hold.Items.Count; i++)
                if (_sim.Hold.Items[i].InstanceId == _selectedDeckItemId) { found = _sim.Hold.Items[i]; break; }
            if (found == null)
            {
                _selectedDeckItemId = -1;
                _selActionBar.SetActive(false);
                return;
            }
            _selActionBar.SetActive(true);
            string title = found.IsWeapon
                ? $"{GameDefs.GetWeaponTierName(found.Def.ItemKind, found.MergeTier)} Lv.{found.MergeTier}"
                : $"{found.Def.Name} ¥{found.EstimatedValue:N0}";
            _selInfoText.text = title;
            _selRotateBtn.gameObject.SetActive(found.Def.BaseCells.Length > 1);
            int refund = found.IsWeapon ? (35 * found.MergeTier) : 35;
            _selSellLabel.text = $"拆 +¥{refund}";
            _selSellBtn.interactable = !(found.IsWeapon && _sim.DeckPower.WeaponCount <= 1);
        }

        Vector2 CellToLocalPos(int gx, int gy) => new Vector2(gx * (_cellSize + _cellGap), gy * (_cellSize + _cellGap));

        bool ScreenPosToDeckCell(Vector2 screenPos, Camera cam, out int gx, out int gy)
        {
            gx = -1; gy = -1;
            if (_deckGridRt == null || _sim == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_deckGridRt, screenPos, cam, out var local)) return false;
            float px = local.x + _deckGridRt.sizeDelta.x * 0.5f;
            float py = local.y + _deckGridRt.sizeDelta.y * 0.5f;
            float step = _cellSize + _cellGap;
            gx = Mathf.FloorToInt(px / step);
            gy = Mathf.FloorToInt(py / step);
            return gx >= 0 && gx < _sim.Hold.Cols && gy >= 0 && gy < _sim.Hold.Rows;
        }

        // =========================================================================
        // 战中/备战全程无缝实时拖拽 2合1 / 扩船 / 移位
        // =========================================================================

        void BeginDragTrayItem(int trayIdx, PointerEventData pd)
        {
            if (_sim == null || trayIdx < 0 || trayIdx >= _sim.PrepTray.Count || pd == null) return;
            _isDraggingItem = true;
            _dragFromTray = true;
            _dragTrayIndex = trayIdx;
            _dragItem = _sim.PrepTray[trayIdx];
            _dragRot = 0;
            ShowDragGhost(_dragItem, pd);
            HighlightDragTargets();
        }

        void BeginDragDeckItem(CargoLootItem item, PointerEventData pd)
        {
            if (_sim == null || item == null || pd == null) return;
            _isDraggingItem = true;
            _dragFromTray = false;
            _dragTrayIndex = -1;
            _dragItem = item;
            _dragRot = item.Rotation;
            _selectedDeckItemId = item.InstanceId;
            ShowDragGhost(_dragItem, pd);
            HighlightDragTargets();
        }

        void ShowDragGhost(CargoLootItem item, PointerEventData pd)
        {
            _dragGhostIcon.sprite = UiKit.LoadArtSprite("Sprites/" + item.Def.SpriteName);
            _dragGhostTag.text = item.IsPlank ? "拖到+格扩船!" : (item.IsWeapon ? $"Lv.{item.MergeTier}" : item.Def.ShapeLabel);
            _dragGhostRt.SetAsLastSibling();
            _dragGhostRt.gameObject.SetActive(true);
            UpdateDragItem(pd);
        }

        void UpdateDragItem(PointerEventData pd)
        {
            if (!_isDraggingItem || pd == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, pd.position, pd.pressEventCamera, out var lp))
                _dragGhostRt.anchoredPosition = lp + new Vector2(0f, 52f);

            _hoverCanMerge = false;
            _hoverCanExpand = false;
            _hoverCanPlace = false;
            if (ScreenPosToDeckCell(pd.position, pd.pressEventCamera, out _hoverGx, out _hoverGy))
            {
                if (_dragItem.IsPlank)
                {
                    _hoverCanExpand = _sim.Hold.IsExpandableLockedCell(_hoverGx, _hoverGy);
                    _dragGhostTag.text = _hoverCanExpand ? "松手扩建 +2格!" : "拖向带+暗铁格";
                }
                else
                {
                    var hit = _sim.Hold.GetItemAt(_hoverGx, _hoverGy);
                    if (hit != null && hit.InstanceId != _dragItem.InstanceId && hit.CanMergeWith(_dragItem))
                    {
                        _hoverCanMerge = true;
                        _dragGhostTag.text = $"松手2合1 -> Lv.{hit.MergeTier + 1}!";
                    }
                    else if (_sim.Hold.CanPlace(_dragItem.Def, _dragRot, _hoverGx, _hoverGy, _dragFromTray ? -1 : _dragItem.InstanceId))
                    {
                        _hoverCanPlace = true;
                        _dragGhostTag.text = "松手安装";
                    }
                    else
                    {
                        _dragGhostTag.text = "空间不足";
                    }
                }
            }
            HighlightDragTargets();
        }

        void HighlightDragTargets()
        {
            if (_sim == null || _gridCellImgs.Count == 0) return;
            var hold = _sim.Hold;
            int idx = 0;
            for (int y = 0; y < hold.Rows; y++)
            {
                for (int x = 0; x < hold.Cols; x++)
                {
                    if (idx >= _gridCellImgs.Count) break;
                    var img = _gridCellImgs[idx++];
                    bool unlocked = hold.IsCellUnlocked(x, y);
                    bool expandable = !unlocked && hold.IsExpandableLockedCell(x, y);
                    var hit = hold.GetItemAt(x, y);

                    if (_isDraggingItem && _dragItem != null && _dragItem.IsPlank && expandable)
                    {
                        img.color = (x == _hoverGx && y == _hoverGy) ? new Color(0.32f, 1f, 0.72f, 1f) : new Color(0.38f, 0.88f, 0.68f, 0.94f);
                    }
                    else if (_isDraggingItem && _dragItem != null && hit != null && hit.InstanceId != _dragItem.InstanceId && hit.CanMergeWith(_dragItem))
                    {
                        img.color = new Color(0.36f, 1f, 0.76f, 1f);
                    }
                    else if (_isDraggingItem && x == _hoverGx && y == _hoverGy)
                    {
                        img.color = (_hoverCanMerge || _hoverCanExpand) ? new Color(0.36f, 1f, 0.76f, 1f)
                            : (_hoverCanPlace ? new Color(1f, 0.92f, 0.45f, 1f) : new Color(1f, 0.42f, 0.38f, 1f));
                    }
                    else
                    {
                        img.color = unlocked ? new Color(0.95f, 0.92f, 0.88f, 1f)
                            : (expandable ? new Color(0.28f, 0.37f, 0.46f, 0.72f) : new Color(0.18f, 0.24f, 0.30f, 0.52f));
                    }
                }
            }
        }

        void EndDragItem(PointerEventData pd)
        {
            if (!_isDraggingItem) return;
            bool acted = false;
            bool merged = false;
            bool expanded = false;
            CargoLootItem result = null;

            if (pd != null && ScreenPosToDeckCell(pd.position, pd.pressEventCamera, out int gx, out int gy))
            {
                if (_dragFromTray)
                    acted = _sim.TryPlaceOrMergeTrayItem(_dragTrayIndex, gx, gy, _dragRot, out merged, out expanded, out result);
                else
                    acted = _sim.TryMoveOrMergeDeckItem(_dragItem.InstanceId, gx, gy, _dragRot, out merged, out result);
            }

            CancelActiveDrag();
            if (acted)
            {
                PlayDeckActionFeedback(merged, expanded, result);
                _lastHoldVisualSignature = -1;
                _lastTrayVisualSignature = -1;
                RefreshDockedDeckGrid();
                RefreshSupplyTrayUI();
                RefreshLiveDeckButtonsAndMeter();
                RefreshSelectedBar();
            }
            else
            {
                HighlightDragTargets();
            }
        }

        void CancelActiveDrag()
        {
            _isDraggingItem = false;
            _dragFromTray = false;
            _dragTrayIndex = -1;
            _dragItem = null;
            _hoverGx = -99; _hoverGy = -99;
            if (_dragGhostRt != null) _dragGhostRt.gameObject.SetActive(false);
        }

        void PlayDeckActionFeedback(bool merged, bool expanded, CargoLootItem result)
        {
            if (expanded)
            {
                AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.96f, 1.10f);
                PlatformService.VibrateMedium();
                VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(0f, -260f), 300f,
                    new Color(0.36f, 1f, 0.76f, 0.98f), 0.52f, 0.35f, 1.40f, 0f, 85f);
            }
            else if (merged && result != null)
            {
                AudioManager.Instance?.PlayHighReward("sfx_upgrade_levelup", 0.96f);
                PlatformService.VibrateMedium();
                string wName = GameDefs.GetWeaponTierName(result.Def.ItemKind, result.MergeTier);
                UiKit.SpawnFloatingToast($"2合1进化！【{wName} Lv.{result.MergeTier}】", new Vector2(0f, -120f), UiKit.BrightGold, 30);
                VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(0f, -280f), 310f,
                    UiKit.BrightGold, 0.54f, 0.35f, 1.42f, 0f, 95f);
            }
            else
            {
                AudioManager.Instance?.PlaySfx("sfx_cargo_snap", 0.85f);
                PlatformService.VibrateLight();
            }
        }

        void OnClickTrayCard(int idx)
        {
            if (_sim == null || _isDraggingItem || idx < 0 || idx >= _sim.PrepTray.Count) return;
            if (_sim.TryAutoPlaceOrMergeTrayItem(idx, out bool merged, out bool expanded, out var res))
            {
                PlayDeckActionFeedback(merged, expanded, res);
                _lastHoldVisualSignature = -1;
                _lastTrayVisualSignature = -1;
                RefreshDockedDeckGrid();
                RefreshSupplyTrayUI();
                RefreshLiveDeckButtonsAndMeter();
                RefreshSelectedBar();
            }
            else
            {
                AudioManager.Instance?.PlaySfx("sfx_click", 0.55f, 0.78f);
                UiKit.SpawnFloatingToast("甲板已满！先2合1或拖扩建板扩船！", new Vector2(0f, -120f), new Color(1f, 0.84f, 0.38f), 28);
            }
        }

        void OnClickDeckTile(CargoLootItem item)
        {
            if (_sim == null || _isDraggingItem || item == null) return;
            // 若已选中同款同星武器再点另一件，顺手一键 2合1 进化！
            if (_selectedDeckItemId > 0 && _selectedDeckItemId != item.InstanceId)
            {
                CargoLootItem prev = null;
                for (int i = 0; i < _sim.Hold.Items.Count; i++)
                    if (_sim.Hold.Items[i].InstanceId == _selectedDeckItemId) { prev = _sim.Hold.Items[i]; break; }
                if (prev != null && prev.CanMergeWith(item) && _sim.TryMoveOrMergeDeckItem(prev.InstanceId, item.GridX, item.GridY, item.Rotation, out bool merged, out var res))
                {
                    _selectedDeckItemId = res != null ? res.InstanceId : -1;
                    PlayDeckActionFeedback(merged, false, res);
                    _lastHoldVisualSignature = -1;
                    RefreshDockedDeckGrid();
                    RefreshSupplyTrayUI();
                    RefreshSelectedBar();
                    return;
                }
            }
            _selectedDeckItemId = (_selectedDeckItemId == item.InstanceId) ? -1 : item.InstanceId;
            AudioManager.Instance?.PlaySfx("sfx_click", 0.55f, 1.08f);
            RefreshDockedDeckGrid();
            RefreshSelectedBar();
        }

        void OnClickRotateSelected()
        {
            if (_sim == null || _selectedDeckItemId <= 0) return;
            CargoLootItem found = null;
            for (int i = 0; i < _sim.Hold.Items.Count; i++)
                if (_sim.Hold.Items[i].InstanceId == _selectedDeckItemId) { found = _sim.Hold.Items[i]; break; }
            if (found != null && _sim.Hold.TryRotateInPlace(found))
            {
                _sim.RefreshDeckState();
                AudioManager.Instance?.PlaySfx("sfx_click", 0.65f, 1.2f);
                _lastHoldVisualSignature = -1;
                RefreshDockedDeckGrid();
                RefreshSelectedBar();
            }
        }

        void OnClickSellSelected()
        {
            if (_sim == null || _selectedDeckItemId <= 0) return;
            if (_sim.TrySellDeckItem(_selectedDeckItemId, out int earned))
            {
                _selectedDeckItemId = -1;
                AudioManager.Instance?.PlayCoinCombo(0.85f);
                UiKit.SpawnFloatingToast($"拆解获得 +¥{earned} 战备币", new Vector2(0f, -120f), UiKit.BrightGold, 28);
                _lastHoldVisualSignature = -1;
                RefreshDockedDeckGrid();
                RefreshSupplyTrayUI();
                RefreshLiveDeckButtonsAndMeter();
                RefreshSelectedBar();
            }
        }

        void OnClickRefreshOrAdSupply()
        {
            if (_sim == null) return;
            if (_sim.WaveCoins >= VoyageSim.RerollCost)
            {
                if (_sim.TryRerollPrepTray(false))
                {
                    AudioManager.Instance?.PlaySfx("sfx_click", 0.72f, 1.15f);
                    _lastTrayVisualSignature = -1;
                    RefreshSupplyTrayUI();
                    RefreshLiveDeckButtonsAndMeter();
                }
            }
            else
            {
                _app.RequestRewardedAd("deluxe_deck_reroll", "正在呼叫海上豪华补给空投...", () =>
                {
                    if (_sim.TryRerollPrepTray(true))
                    {
                        AudioManager.Instance?.PlayHighReward("sfx_upgrade_levelup", 0.95f);
                        _lastTrayVisualSignature = -1;
                        RefreshSupplyTrayUI();
                        RefreshLiveDeckButtonsAndMeter();
                    }
                });
            }
        }

        void OnClickPrimaryDeckAction()
        {
            if (_sim == null) return;
            if (_sim.Phase == VoyagePhase.DeckPrep)
            {
                if (_sim.StartVoyageSail())
                {
                    AudioManager.Instance?.PlaySfx("sfx_upgrade_levelup", 0.90f, 1.06f);
                    PlatformService.VibrateMedium();
                    _lastSyncedPhase = _sim.Phase;
                    RefreshLiveDeckButtonsAndMeter();
                    RefreshTopAndRailHud();
                }
                return;
            }
            if (_sim.Phase == VoyagePhase.Sailing)
            {
                if (_sim.CountAvailableMerges() > 0)
                {
                    if (_sim.TryOneTapMergeAll(out int cnt, out int topTier))
                    {
                        AudioManager.Instance?.PlayHighReward("sfx_upgrade_levelup", 0.98f);
                        PlatformService.VibrateMedium();
                        UiKit.SpawnFloatingToast($"连环合体 ×{cnt}！进化至 Lv.{topTier}！", new Vector2(0f, -120f), UiKit.BrightGold, 30);
                        VfxOverlay.Instance?.SpawnSpriteBurst("Vfx/fx_starburst", new Vector2(0f, -260f), 320f,
                            UiKit.BrightGold, 0.56f, 0.35f, 1.45f, 0f, 95f);
                        _lastHoldVisualSignature = -1;
                        _lastTrayVisualSignature = -1;
                        RefreshDockedDeckGrid();
                        RefreshSupplyTrayUI();
                        RefreshLiveDeckButtonsAndMeter();
                    }
                }
                else
                {
                    _sim.ToggleBattleSpeed();
                    AudioManager.Instance?.PlaySfx("sfx_click", 0.65f, _sim.BattleSpeedMultiplier > 1.2f ? 1.28f : 0.95f);
                    RefreshLiveDeckButtonsAndMeter();
                }
            }
        }

        void OnClickExtractNow()
        {
            if (_sim == null) return;
            if (_sim.ChooseExtractNow())
            {
                AudioManager.Instance?.PlayHighReward("sfx_fanfare", 0.94f);
                PlatformService.VibrateMedium();
                _lastSyncedPhase = _sim.Phase;
                _app.OnVoyageExtracted(_sim);
            }
        }

        void OnClickRescueReviveAd()
        {
            if (_sim == null) return;
            _app.RequestRewardedAd("rescue_revive", "紧急修复船体并发射超频声呐震碎怪潮...", () =>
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

        static Color GetWeaponTierFrameTint(int tier) => tier switch
        {
            1 => new Color(0.84f, 0.90f, 0.86f, 1f),
            2 => new Color(0.76f, 0.92f, 1f, 1f),
            3 => new Color(1f, 0.90f, 0.54f, 1f),
            _ => new Color(1f, 0.58f, 0.48f, 1f),
        };

        static Color GetTreasureFrameTint(LootRarity r) => r switch
        {
            LootRarity.Mythic => new Color(1f, 0.74f, 0.52f, 1f),
            LootRarity.Epic => new Color(0.86f, 0.76f, 1f, 1f),
            LootRarity.Rare => new Color(0.68f, 0.90f, 1f, 1f),
            _ => new Color(0.86f, 0.84f, 0.80f, 1f),
        };
    }
}
