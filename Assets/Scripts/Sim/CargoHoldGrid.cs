using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public struct CargoSynergySummary
    {
        public int CannonPowerTier;   // 0=无, 1=炮口充能(+30%伤), 2=大红猩红爆燃炮(+55%伤+溅射)
        public int LanternPowerTier;  // 0=无, 1=强光破雾(+28%光锥+减闪), 2=耀日破暗(+45%光锥+2x破拟态)
        public int EnginePowerTier;   // 0=无, 1=引擎超频(+16%速+抗涡40%), 2=极速抗涡(+28%速+抗涡65%)
        public int RoyalPairCount;    // 珍奇/大红相邻连携对数（每对+15%回港鉴宝溢价，上限+45%）

        public float CannonDamageMultiplier => CannonPowerTier >= 2 ? 1.55f : (CannonPowerTier == 1 ? 1.30f : 1.0f);
        public bool HasMythicCannonSplash => CannonPowerTier >= 2;
        public float LanternRangeBonus => LanternPowerTier >= 2 ? 0.45f : (LanternPowerTier == 1 ? 0.28f : 0f);
        public float EngineSpeedMultiplier => EnginePowerTier >= 2 ? 1.28f : (EnginePowerTier == 1 ? 1.16f : 1.0f);
        public float MaelstromResist => EnginePowerTier >= 2 ? 0.65f : (EnginePowerTier == 1 ? 0.40f : 0f);
        public float AppraisalSetBonusRatio => Math.Min(0.45f, RoyalPairCount * 0.15f);
        public int ActiveCount => (CannonPowerTier > 0 ? 1 : 0) + (LanternPowerTier > 0 ? 1 : 0)
                                + (EnginePowerTier > 0 ? 1 : 0) + (RoyalPairCount > 0 ? 1 : 0);
    }

    public enum DeckLinkKind
    {
        Overclock = 0,     // 超频罗盘 -> 武器（攻速狂飙，金青能量线）
        Superconduct = 1,  // 寒潮冰锚 <-> 雷电感电塔（超导冰雷核爆，电光冰蓝线）
        FrostHarpoon = 2,  // 寒潮冰锚 <-> 鱼叉主炮（冰爆穿刺叉，寒晶青线）
        TreasureBoost = 3, // 超频罗盘 / 珍宝 <-> 秘宝（估值溢价，璀璨金线）
    }

    public struct DeckLinkEdge
    {
        public int FromInstanceId;
        public int ToInstanceId;
        public DeckLinkKind Kind;
    }

    public struct DeckPowerSummary
    {
        public int TotalFirepower;
        public int WeaponCount;
        public int TreasureCount;
        public int MaxWeaponTier;
        public int OverclockLinks;
        public int SuperconductLinks;
        public int FrostHarpoonLinks;
        public int TreasureBoostLinks;
        public float TreasureValueBonusRatio; // 最高 +80% 秘宝溢价！
    }

    public sealed class CargoLootItem
    {
        public int InstanceId;
        public LootDef Def;
        public int GridX;
        public int GridY;
        public int Rotation; // 0, 1, 2, 3 (90 deg clockwise steps)
        public int EstimatedValue;
        public bool IsCritUpgraded;
        public bool IsPlaced;
        public int MergeTier = 1; // 1=Lv.1(绿), 2=Lv.2(蓝), 3=Lv.3(紫), 4=Lv.4(传世金红!)
        public float FireTimer;

        public bool IsWeapon => Def != null && Def.ItemKind != DeckItemKind.Treasure;
        public bool IsTreasure => Def != null && Def.ItemKind == DeckItemKind.Treasure;

        public bool CanMergeWith(CargoLootItem other)
        {
            if (other == null || other.InstanceId == InstanceId) return false;
            if (!IsWeapon || !other.IsWeapon) return false;
            return Def.ItemKind == other.Def.ItemKind
                && MergeTier == other.MergeTier
                && MergeTier < 4;
        }
    }

    /// <summary>
    /// 《暗潮摸金船》核心俄罗斯方块船舱格盘引擎（纯 C# 零 Unity 依赖）：
    /// - 支持任意不规则多联骨牌（1×1 / 2×1 / L型 / T型 / 2×2 / 2×3 / 1×4 / 5格大L）90°顺时针旋转与无碰撞检测；
    /// - 支持实体「船载引擎」占格（引擎 Lv3 起从 2×1 浓缩为 1×1，真正释放船舱宝物格！）；
    /// - 支持局内 IAA 原生神钩「甲板应急吊篮 +4 格」动态扩容（整行外挂 4 格立即可塞大红！）；
    /// - 支持智能「一键速塞」与单指自由挪动、旋转、丢弃。
    /// </summary>
    public sealed class CargoHoldGrid
    {
        public int BaseCols { get; private set; }
        public int BaseRows { get; private set; }
        public int Cols => BaseCols;
        public int Rows => BaseRows + (EmergencyBasketActive ? 1 : 0);
        public bool EmergencyBasketActive { get; private set; }
        public int EngineCellCount { get; private set; }

        readonly List<CargoLootItem> _items = new List<CargoLootItem>();
        public IReadOnlyList<CargoLootItem> Items => _items;

        int _nextInstanceId = 1;

        public CargoHoldGrid(int cargoLevel, int engineLevel)
        {
            GameDefs.GetHoldDimensions(cargoLevel, out int c, out int r);
            BaseCols = c;
            BaseRows = r;
            EngineCellCount = GameDefs.GetEngineCellCount(engineLevel);
        }

        public bool IsEngineCell(int gx, int gy)
        {
            // 船尾（底部最右角）为船载引擎实体安装位
            if (gy != 0) return false;
            if (EngineCellCount <= 1) return gx == BaseCols - 1;
            return gx == BaseCols - 1 || gx == BaseCols - 2;
        }

        /// <summary>顶舱壁「主炮弹药槽」感应格：把宝物贴放于此可直接强化鱼叉炮火力！</summary>
        public bool IsCannonSocketCell(int gx, int gy)
        {
            if (gy != BaseRows - 1) return false;
            int mid = BaseCols / 2;
            return gx == mid - 1 || gx == mid;
        }

        /// <summary>左舱壁「探照灯槽」感应格：把宝物贴放于此可强化探照灯视野并撕裂风暴暗夜！</summary>
        public bool IsLanternSocketCell(int gx, int gy)
        {
            if (gx != 0) return false;
            return gy == BaseRows - 2 || gy == BaseRows - 1;
        }

        /// <summary>引擎室紧邻「超频联动格」：贴着引擎室放置宝物可提升航速并抵抗大红漩涡拉扯！</summary>
        public bool IsEngineAdjacentCell(int gx, int gy)
        {
            if (!IsCellInBounds(gx, gy) || IsEngineCell(gx, gy)) return false;
            return IsEngineCell(gx - 1, gy) || IsEngineCell(gx + 1, gy)
                || IsEngineCell(gx, gy - 1) || IsEngineCell(gx, gy + 1);
        }

        /// <summary>实时计算活体船舱羁绊（主炮充能 + 探照强光 + 引擎超频 + 珍宝相邻连携溢价）。</summary>
        public CargoSynergySummary ComputeSynergies()
        {
            var s = new CargoSynergySummary();
            var pairs = new HashSet<long>();

            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                var cells = GetRotatedCells(it.Def.BaseCells, it.Rotation);
                bool isMythic = it.Def.Rarity == LootRarity.Mythic;
                bool isHigh = isMythic || it.Def.Rarity == LootRarity.Epic;

                for (int k = 0; k < cells.Length; k++)
                {
                    int cx = it.GridX + cells[k].X;
                    int cy = it.GridY + cells[k].Y;

                    if (IsCannonSocketCell(cx, cy))
                        s.CannonPowerTier = Math.Max(s.CannonPowerTier, isMythic ? 2 : 1);
                    if (IsLanternSocketCell(cx, cy))
                        s.LanternPowerTier = Math.Max(s.LanternPowerTier, isHigh ? 2 : 1);
                    if (IsEngineAdjacentCell(cx, cy))
                        s.EnginePowerTier = Math.Max(s.EnginePowerTier, isHigh ? 2 : 1);

                    // 珍奇/传世大红相邻连携（四向正交紧贴即可触发套装溢价！）
                    if (isHigh)
                    {
                        CheckRoyalNeighbor(it, cx + 1, cy, pairs);
                        CheckRoyalNeighbor(it, cx, cy + 1, pairs);
                    }
                }
            }
            s.RoyalPairCount = pairs.Count;
            return s;
        }

        void CheckRoyalNeighbor(CargoLootItem src, int nx, int ny, HashSet<long> pairs)
        {
            if (!IsCellInBounds(nx, ny)) return;
            var other = GetItemAt(nx, ny);
            if (other == null || other.InstanceId == src.InstanceId) return;
            if (other.Def.Rarity != LootRarity.Epic && other.Def.Rarity != LootRarity.Mythic) return;
            int a = Math.Min(src.InstanceId, other.InstanceId);
            int b = Math.Max(src.InstanceId, other.InstanceId);
            pairs.Add(((long)a << 32) | (uint)b);
        }

        public bool IsItemSynergized(CargoLootItem it)
        {
            if (it == null || !it.IsPlaced) return false;
            var cells = GetRotatedCells(it.Def.BaseCells, it.Rotation);
            bool isHigh = it.Def.Rarity == LootRarity.Epic || it.Def.Rarity == LootRarity.Mythic;
            for (int k = 0; k < cells.Length; k++)
            {
                int cx = it.GridX + cells[k].X;
                int cy = it.GridY + cells[k].Y;
                if (IsCannonSocketCell(cx, cy) || IsLanternSocketCell(cx, cy) || IsEngineAdjacentCell(cx, cy))
                    return true;
                if (isHigh)
                {
                    int[] dxs = { 1, -1, 0, 0 };
                    int[] dys = { 0, 0, 1, -1 };
                    for (int d = 0; d < 4; d++)
                    {
                        var o = GetItemAt(cx + dxs[d], cy + dys[d]);
                        if (o != null && o.InstanceId != it.InstanceId && (o.Def.Rarity == LootRarity.Epic || o.Def.Rarity == LootRarity.Mythic))
                            return true;
                    }
                }
            }
            return false;
        }

        /// <summary>受重击时选取最暴露的外缘舱位宝物震落入海（藏在内侧安全核心的传世大红优先级最低，策略摆放真能护宝！）。</summary>
        public CargoLootItem PickKnockOffCandidate()
        {
            if (_items.Count < 2) return null;
            CargoLootItem best = null;
            int bestScore = int.MinValue;
            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                var cells = GetRotatedCells(it.Def.BaseCells, it.Rotation);
                int edgeTouches = 0;
                for (int k = 0; k < cells.Length; k++)
                {
                    int cx = it.GridX + cells[k].X;
                    int cy = it.GridY + cells[k].Y;
                    if (cx == 0 || cx == BaseCols - 1 || cy == 0 || cy >= BaseRows - 1)
                        edgeTouches++;
                }
                // 外缘接触格越多越容易被巨浪/怪撞震落；同等暴露度优先震落应急吊篮/外围件
                int score = edgeTouches * 100 + (IsEmergencyRow(it.GridY) ? 180 : 0) - (it.Def.Rarity == LootRarity.Mythic ? 25 : 0);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = it;
                }
            }
            return best;
        }

        public bool IsEmergencyRow(int gy) => EmergencyBasketActive && gy == BaseRows;

        public bool IsCellInBounds(int gx, int gy)
        {
            if (gx < 0 || gy < 0 || gx >= Cols || gy >= Rows) return false;
            if (IsEmergencyRow(gy))
            {
                // 外挂应急吊篮精准提供 4 格（居中/靠左连续 4 格）
                return gx < Math.Min(4, Cols);
            }
            return true;
        }

        public bool ActivateEmergencyBasket()
        {
            if (EmergencyBasketActive) return false;
            EmergencyBasketActive = true;
            return true;
        }

        public int GetTotalUsableCells()
        {
            int count = 0;
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                    if (IsCellInBounds(x, y) && !IsEngineCell(x, y))
                        count++;
            return count;
        }

        public int GetOccupiedLootCells()
        {
            int count = 0;
            for (int i = 0; i < _items.Count; i++)
                count += _items[i].Def.BaseCells.Length;
            return count;
        }

        public int GetFreeCellCount() => Math.Max(0, GetTotalUsableCells() - GetOccupiedLootCells());

        public bool HasMythicLoot()
        {
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].IsTreasure && _items[i].Def.Rarity == LootRarity.Mythic) return true;
            return false;
        }

        public CargoLootItem CreateUnplacedItem(LootDef def, int value, bool critUpgraded, int mergeTier = 1)
        {
            return new CargoLootItem
            {
                InstanceId = _nextInstanceId++,
                Def = def,
                GridX = -1,
                GridY = -1,
                Rotation = 0,
                EstimatedValue = value,
                IsCritUpgraded = critUpgraded,
                IsPlaced = false,
                MergeTier = Math.Max(1, Math.Min(4, mergeTier)),
                FireTimer = 0f,
            };
        }

        public CargoLootItem CreateUnplacedWeapon(DeckItemKind kind, int mergeTier = 1)
        {
            return CreateUnplacedItem(GameDefs.FindDeckWeapon(kind), 0, false, mergeTier);
        }

        /// <summary>甲板 2 合 1 升阶质变（支持托盘拖入甲板原地合成，也支持甲板内两件同类同星互拖合体腾格！）。</summary>
        public bool TryMergeInto(CargoLootItem incoming, CargoLootItem target)
        {
            if (incoming == null || target == null || !target.IsPlaced) return false;
            if (!target.CanMergeWith(incoming)) return false;
            if (incoming.IsPlaced) RemoveItem(incoming.InstanceId);
            target.MergeTier = Math.Min(4, target.MergeTier + 1);
            target.FireTimer = 0f;
            return true;
        }

        /// <summary>检查某件已放置物品是否正交紧贴另一件指定类型的甲板模块。</summary>
        public bool HasAdjacentWeaponKind(CargoLootItem item, DeckItemKind kind, out int maxAdjacentTier)
        {
            maxAdjacentTier = 0;
            if (item == null || !item.IsPlaced) return false;
            var cells = GetRotatedCells(item.Def.BaseCells, item.Rotation);
            int[] dxs = { 1, -1, 0, 0 };
            int[] dys = { 0, 0, 1, -1 };
            bool found = false;
            for (int k = 0; k < cells.Length; k++)
            {
                int cx = item.GridX + cells[k].X;
                int cy = item.GridY + cells[k].Y;
                for (int d = 0; d < 4; d++)
                {
                    var o = GetItemAt(cx + dxs[d], cy + dys[d]);
                    if (o != null && o.InstanceId != item.InstanceId && o.Def.ItemKind == kind)
                    {
                        found = true;
                        if (o.MergeTier > maxAdjacentTier) maxAdjacentTier = o.MergeTier;
                    }
                }
            }
            return found;
        }

        /// <summary>计算单件武器受邻接「超频罗盘」加成的总射速倍率（可叠加多个超频罗盘！）。</summary>
        public float GetWeaponAttackSpeedMultiplier(CargoLootItem wpn)
        {
            if (wpn == null || !wpn.IsPlaced || !wpn.IsWeapon) return 1f;
            var seen = new HashSet<int>();
            float bonus = 0f;
            var cells = GetRotatedCells(wpn.Def.BaseCells, wpn.Rotation);
            int[] dxs = { 1, -1, 0, 0 };
            int[] dys = { 0, 0, 1, -1 };
            for (int k = 0; k < cells.Length; k++)
            {
                int cx = wpn.GridX + cells[k].X;
                int cy = wpn.GridY + cells[k].Y;
                for (int d = 0; d < 4; d++)
                {
                    var o = GetItemAt(cx + dxs[d], cy + dys[d]);
                    if (o != null && o.InstanceId != wpn.InstanceId && o.Def.ItemKind == DeckItemKind.OverclockGear && seen.Add(o.InstanceId))
                        bonus += GameDefs.GetOverclockSpeedBonus(o.MergeTier);
                }
            }
            return 1f + Math.Min(2.4f, bonus);
        }

        /// <summary>扫描当前甲板全部能量连线（超频攻速线 + 超导冰雷线 + 冰爆鱼叉线 + 秘宝溢价线）与综合战力面板。</summary>
        public DeckPowerSummary ComputeDeckPower(List<DeckLinkEdge> outEdges = null)
        {
            outEdges?.Clear();
            var summary = new DeckPowerSummary();
            var edgeKeys = new HashSet<long>();
            int[] dxs = { 1, 0 };
            int[] dys = { 0, 1 };

            for (int i = 0; i < _items.Count; i++)
            {
                var a = _items[i];
                if (a.IsWeapon)
                {
                    summary.WeaponCount++;
                    if (a.MergeTier > summary.MaxWeaponTier) summary.MaxWeaponTier = a.MergeTier;
                    float spd = GetWeaponAttackSpeedMultiplier(a);
                    int basePow = a.Def.ItemKind switch
                    {
                        DeckItemKind.HarpoonCannon => 48,
                        DeckItemKind.TeslaCoil     => 44,
                        DeckItemKind.MineBay       => 52,
                        DeckItemKind.FrostAnchor   => 40,
                        DeckItemKind.OverclockGear => 30,
                        _ => 30,
                    };
                    float tierMul = a.MergeTier switch { 1 => 1.0f, 2 => 2.15f, 3 => 3.9f, _ => 7.0f };
                    summary.TotalFirepower += (int)Math.Round(basePow * tierMul * spd);
                }
                else
                {
                    summary.TreasureCount++;
                }

                var cells = GetRotatedCells(a.Def.BaseCells, a.Rotation);
                for (int k = 0; k < cells.Length; k++)
                {
                    int cx = a.GridX + cells[k].X;
                    int cy = a.GridY + cells[k].Y;
                    for (int d = 0; d < 2; d++)
                    {
                        var b = GetItemAt(cx + dxs[d], cy + dys[d]);
                        if (b == null || b.InstanceId == a.InstanceId) continue;
                        int lo = Math.Min(a.InstanceId, b.InstanceId);
                        int hi = Math.Max(a.InstanceId, b.InstanceId);
                        long key = ((long)lo << 32) | (uint)hi;
                        if (!edgeKeys.Add(key)) continue;

                        DeckItemKind ka = a.Def.ItemKind;
                        DeckItemKind kb = b.Def.ItemKind;

                        if ((ka == DeckItemKind.OverclockGear && b.IsWeapon && kb != DeckItemKind.OverclockGear)
                            || (kb == DeckItemKind.OverclockGear && a.IsWeapon && ka != DeckItemKind.OverclockGear))
                        {
                            summary.OverclockLinks++;
                            summary.TotalFirepower += 24;
                            outEdges?.Add(new DeckLinkEdge { FromInstanceId = a.InstanceId, ToInstanceId = b.InstanceId, Kind = DeckLinkKind.Overclock });
                        }
                        else if ((ka == DeckItemKind.FrostAnchor && kb == DeckItemKind.TeslaCoil)
                            || (kb == DeckItemKind.FrostAnchor && ka == DeckItemKind.TeslaCoil))
                        {
                            summary.SuperconductLinks++;
                            summary.TotalFirepower += 85;
                            outEdges?.Add(new DeckLinkEdge { FromInstanceId = a.InstanceId, ToInstanceId = b.InstanceId, Kind = DeckLinkKind.Superconduct });
                        }
                        else if ((ka == DeckItemKind.FrostAnchor && kb == DeckItemKind.HarpoonCannon)
                            || (kb == DeckItemKind.FrostAnchor && ka == DeckItemKind.HarpoonCannon))
                        {
                            summary.FrostHarpoonLinks++;
                            summary.TotalFirepower += 45;
                            outEdges?.Add(new DeckLinkEdge { FromInstanceId = a.InstanceId, ToInstanceId = b.InstanceId, Kind = DeckLinkKind.FrostHarpoon });
                        }
                        else if ((ka == DeckItemKind.OverclockGear && b.IsTreasure) || (kb == DeckItemKind.OverclockGear && a.IsTreasure)
                            || (a.IsTreasure && b.IsTreasure && (a.Def.Rarity >= LootRarity.Epic || b.Def.Rarity >= LootRarity.Epic)))
                        {
                            summary.TreasureBoostLinks++;
                            outEdges?.Add(new DeckLinkEdge { FromInstanceId = a.InstanceId, ToInstanceId = b.InstanceId, Kind = DeckLinkKind.TreasureBoost });
                        }
                    }
                }
            }

            summary.TreasureValueBonusRatio = Math.Min(0.80f, summary.TreasureBoostLinks * 0.20f);
            return summary;
        }

        /// <summary>检查当前甲板上是否存在任意可 2 合 1 的武备对，优先返回最高星级对！</summary>
        public bool TryFindGridMergePair(out CargoLootItem src, out CargoLootItem dst)
        {
            src = null; dst = null;
            int bestTier = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                var a = _items[i];
                if (!a.IsWeapon || a.MergeTier >= 4) continue;
                for (int j = i + 1; j < _items.Count; j++)
                {
                    var b = _items[j];
                    if (a.CanMergeWith(b) && a.MergeTier >= bestTier)
                    {
                        bestTier = a.MergeTier;
                        dst = a;
                        src = b;
                    }
                }
            }
            return src != null && dst != null;
        }

        public CargoLootItem FindGridMergeTargetFor(CargoLootItem incoming)
        {
            if (incoming == null || !incoming.IsWeapon) return null;
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].CanMergeWith(incoming)) return _items[i];
            return null;
        }

        public bool HasAnyTreasure()
        {
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].IsTreasure) return true;
            return false;
        }

        public int ComputeTotalEstimatedValue()
        {
            int sum = 0;
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].IsTreasure) sum += _items[i].EstimatedValue;
            return sum;
        }

        public static GridCell[] GetRotatedCells(GridCell[] baseCells, int rotation)
        {
            int rot = ((rotation % 4) + 4) % 4;
            var result = new GridCell[baseCells.Length];
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            for (int i = 0; i < baseCells.Length; i++)
            {
                int x = baseCells[i].X;
                int y = baseCells[i].Y;
                int rx, ry;
                switch (rot)
                {
                    case 1: rx = y; ry = -x; break;
                    case 2: rx = -x; ry = -y; break;
                    case 3: rx = -y; ry = x; break;
                    default: rx = x; ry = y; break;
                }
                result[i] = new GridCell(rx, ry);
                if (rx < minX) minX = rx;
                if (ry < minY) minY = ry;
            }
            for (int i = 0; i < result.Length; i++)
                result[i] = new GridCell(result[i].X - minX, result[i].Y - minY);
            return result;
        }

        public static void GetBounds(GridCell[] cells, out int width, out int height)
        {
            int maxX = 0, maxY = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].X > maxX) maxX = cells[i].X;
                if (cells[i].Y > maxY) maxY = cells[i].Y;
            }
            width = maxX + 1;
            height = maxY + 1;
        }

        public CargoLootItem GetItemAt(int gx, int gy)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                var cells = GetRotatedCells(it.Def.BaseCells, it.Rotation);
                for (int k = 0; k < cells.Length; k++)
                {
                    if (it.GridX + cells[k].X == gx && it.GridY + cells[k].Y == gy)
                        return it;
                }
            }
            return null;
        }

        public bool CanPlace(LootDef def, int rotation, int gx, int gy, int ignoreInstanceId = -1)
        {
            var cells = GetRotatedCells(def.BaseCells, rotation);
            for (int i = 0; i < cells.Length; i++)
            {
                int cx = gx + cells[i].X;
                int cy = gy + cells[i].Y;
                if (!IsCellInBounds(cx, cy)) return false;
                if (IsEngineCell(cx, cy)) return false;
                var occ = GetItemAt(cx, cy);
                if (occ != null && occ.InstanceId != ignoreInstanceId) return false;
            }
            return true;
        }

        public bool TryPlace(CargoLootItem item, int gx, int gy, int rotation)
        {
            if (item == null || item.Def == null) return false;
            int normRot = ((rotation % 4) + 4) % 4;
            if (!CanPlace(item.Def, normRot, gx, gy, item.InstanceId)) return false;

            item.GridX = gx;
            item.GridY = gy;
            item.Rotation = normRot;
            if (!item.IsPlaced)
            {
                item.IsPlaced = true;
                _items.Add(item);
            }
            return true;
        }

        public bool TryFindFit(LootDef def, int preferredRot, out int outX, out int outY, out int outRot, int ignoreInstanceId = -1)
        {
            for (int rOffset = 0; rOffset < 4; rOffset++)
            {
                int rot = (((preferredRot + rOffset) % 4) + 4) % 4;
                for (int y = 0; y < Rows; y++)
                {
                    for (int x = 0; x < Cols; x++)
                    {
                        if (CanPlace(def, rot, x, y, ignoreInstanceId))
                        {
                            outX = x;
                            outY = y;
                            outRot = rot;
                            return true;
                        }
                    }
                }
            }
            outX = -1;
            outY = -1;
            outRot = 0;
            return false;
        }

        public bool TryAutoFit(CargoLootItem item)
        {
            if (item == null || item.Def == null) return false;
            if (TryFindFit(item.Def, item.Rotation, out int gx, out int gy, out int rot, item.InstanceId))
                return TryPlace(item, gx, gy, rot);
            return false;
        }

        public bool TryRotateInPlace(CargoLootItem item)
        {
            if (item == null || !item.IsPlaced) return false;
            int nextRot = (item.Rotation + 1) % 4;
            // 优先原地旋转，放不下时尝试邻近 1 格微移自动贴合，手感极其顺滑
            int[] offsets = { 0, -1, 1, -2, 2 };
            for (int oy = 0; oy < offsets.Length; oy++)
            {
                for (int ox = 0; ox < offsets.Length; ox++)
                {
                    int tx = item.GridX + offsets[ox];
                    int ty = item.GridY + offsets[oy];
                    if (CanPlace(item.Def, nextRot, tx, ty, item.InstanceId))
                    {
                        item.GridX = tx;
                        item.GridY = ty;
                        item.Rotation = nextRot;
                        return true;
                    }
                }
            }
            return false;
        }

        public bool RemoveItem(int instanceId)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].InstanceId == instanceId)
                {
                    _items[i].IsPlaced = false;
                    _items.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public void ClearAll()
        {
            for (int i = 0; i < _items.Count; i++) _items[i].IsPlaced = false;
            _items.Clear();
        }
    }
}
