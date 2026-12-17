using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public struct CargoSynergySummary
    {
        public int CannonPowerTier;
        public int LanternPowerTier;
        public int EnginePowerTier;
        public int RoyalPairCount;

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
        public float TreasureValueBonusRatio;
    }

    public sealed class CargoLootItem
    {
        public int InstanceId;
        public LootDef Def;
        public int GridX;
        public int GridY;
        public int Rotation;
        public int EstimatedValue;
        public bool IsCritUpgraded;
        public bool IsPlaced;
        public int MergeTier = 1;  // 1..4（绿->蓝->紫->传世金红！）
        public float FireTimer;
        public float FireInterval = 1f;
        public float RecoilPulse;  // 0..1 每次开火实时脉冲，驱动底部甲板格子同步后坐跳动！

        public bool IsPlank => Def != null && Def.ItemKind == DeckItemKind.DeckPlank;
        public bool IsWeapon => Def != null && Def.ItemKind != DeckItemKind.Treasure && Def.ItemKind != DeckItemKind.DeckPlank;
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
    /// 《暗潮摸金船》v6.0 一体化战舰可扩建甲板格盘（对标《保卫向日葵》×《背包乱斗》）：
    /// - 固定 6×3 巨舰船体骨架（18 格上限），开局解锁中央 10~18 格；
    /// - 局内掉落「甲板扩建板」拖到锁定铁栅即可当场物理解锁相邻船舷格，亲眼把小渔船扩建成 18 格重装战列舰！
    /// - 武器支持同型同星 2 合 1 升阶质变（Lv.1→Lv.4），且支持实时开火脉冲与四向化学反应连线！
    /// </summary>
    public sealed class CargoHoldGrid
    {
        public int BaseCols { get; private set; }
        public int BaseRows { get; private set; }
        public int Cols => BaseCols;
        public int Rows => BaseRows;
        public bool EmergencyBasketActive { get; private set; }
        public int EngineCellCount { get; private set; }

        readonly bool[,] _unlocked;
        readonly List<CargoLootItem> _items = new List<CargoLootItem>();
        public IReadOnlyList<CargoLootItem> Items => _items;
        int _nextInstanceId = 1;

        public CargoHoldGrid(int cargoLevel, int engineLevel)
        {
            GameDefs.GetHoldDimensions(cargoLevel, out int c, out int r);
            BaseCols = c;
            BaseRows = r;
            EngineCellCount = 0; // v6.0 一体化 6×3 战舰甲板：引擎独立为船尾动力推进，不浪费宝贵武器格！
            _unlocked = new bool[BaseCols, BaseRows];

            // 从船心向两翼优雅对称解锁初始甲板格
            int targetUnlock = GameDefs.GetStarterUnlockedDeckCells(cargoLevel);
            GridCell[] order =
            {
                // 中央 3×3 核心区 (x=1..3, y=0..2)
                new GridCell(2, 1), new GridCell(3, 1), new GridCell(1, 1),
                new GridCell(2, 2), new GridCell(3, 2), new GridCell(1, 2),
                new GridCell(2, 0), new GridCell(3, 0), new GridCell(1, 0),
                // 右翼第 4 列 (x=4)
                new GridCell(4, 1), new GridCell(4, 2), new GridCell(4, 0),
                // 左翼第 0 列 (x=0)
                new GridCell(0, 1), new GridCell(0, 2), new GridCell(0, 0),
                // 最右翼第 5 列 (x=5)
                new GridCell(5, 1), new GridCell(5, 2), new GridCell(5, 0),
            };
            for (int i = 0; i < order.Length && i < targetUnlock; i++)
                _unlocked[order[i].X, order[i].Y] = true;
        }

        public bool IsRawGridCoord(int gx, int gy) => gx >= 0 && gy >= 0 && gx < Cols && gy < Rows;
        public bool IsCellUnlocked(int gx, int gy) => IsRawGridCoord(gx, gy) && _unlocked[gx, gy];
        public bool IsCellInBounds(int gx, int gy) => IsCellUnlocked(gx, gy);
        public bool IsEngineCell(int gx, int gy) => false;
        public bool IsEmergencyRow(int gy) => false;

        public bool IsExpandableLockedCell(int gx, int gy)
        {
            if (!IsRawGridCoord(gx, gy) || _unlocked[gx, gy]) return false;
            return IsCellUnlocked(gx - 1, gy) || IsCellUnlocked(gx + 1, gy)
                || IsCellUnlocked(gx, gy - 1) || IsCellUnlocked(gx, gy + 1);
        }

        public int GetLockedCellCount()
        {
            int c = 0;
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                    if (!_unlocked[x, y]) c++;
            return c;
        }

        /// <summary>在指定锁定船舷格打上「甲板扩建板」，一次性解锁最多 2 个相邻锁定格！</summary>
        public bool TryExpandAt(int gx, int gy, out int unlockedNow)
        {
            unlockedNow = 0;
            if (!IsExpandableLockedCell(gx, gy)) return false;
            _unlocked[gx, gy] = true;
            unlockedNow++;

            // 同列优先连开第 2 格（1×2 木板一次扩 2 格，极度解压！）
            int[] dyTry = { 1, -1, 0, 0 };
            int[] dxTry = { 0, 0, 1, -1 };
            for (int i = 0; i < 4; i++)
            {
                int nx = gx + dxTry[i];
                int ny = gy + dyTry[i];
                if (IsRawGridCoord(nx, ny) && !_unlocked[nx, ny])
                {
                    _unlocked[nx, ny] = true;
                    unlockedNow++;
                    break;
                }
            }
            return unlockedNow > 0;
        }

        /// <summary>单点扩建板自动向相邻船舷扩建 +2 格！</summary>
        public bool TryAutoExpandPlank(out int unlockedNow)
        {
            unlockedNow = 0;
            for (int x = 0; x < Cols; x++)
            {
                for (int y = 1; y >= 0; y--) // 优先中排再下排
                {
                    if (IsExpandableLockedCell(x, y))
                        return TryExpandAt(x, y, out unlockedNow);
                }
                if (IsExpandableLockedCell(x, Rows - 1))
                    return TryExpandAt(x, Rows - 1, out unlockedNow);
            }
            return false;
        }

        /// <summary>应急扩舱（一次性解锁最多 4 格剩余锁定船舷，若已满则返回 false）。</summary>
        public bool ActivateEmergencyBasket()
        {
            if (EmergencyBasketActive) return false;
            int opened = 0;
            while (opened < 4 && TryAutoExpandPlank(out int n))
                opened += n;
            if (opened == 0) return false;
            EmergencyBasketActive = true;
            return true;
        }

        public int GetTotalUsableCells()
        {
            int c = 0;
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                    if (_unlocked[x, y]) c++;
            return c;
        }

        public int GetOccupiedLootCells()
        {
            int c = 0;
            for (int i = 0; i < _items.Count; i++)
                c += _items[i].Def.BaseCells.Length;
            return c;
        }

        public int GetFreeCellCount() => Math.Max(0, GetTotalUsableCells() - GetOccupiedLootCells());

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
                FireInterval = 1f,
            };
        }

        public CargoLootItem CreateUnplacedWeapon(DeckItemKind kind, int mergeTier = 1) =>
            CreateUnplacedItem(GameDefs.FindDeckWeapon(kind), 0, false, mergeTier);

        public bool TryMergeInto(CargoLootItem incoming, CargoLootItem target)
        {
            if (incoming == null || target == null || !target.IsPlaced) return false;
            if (!target.CanMergeWith(incoming)) return false;
            if (incoming.IsPlaced) RemoveItem(incoming.InstanceId);
            target.MergeTier = Math.Min(4, target.MergeTier + 1);
            target.FireTimer = 0f;
            target.RecoilPulse = 1.0f;
            return true;
        }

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

        public CargoSynergySummary ComputeSynergies() => new CargoSynergySummary();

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
                        DeckItemKind.HarpoonCannon => 52,
                        DeckItemKind.TeslaCoil     => 48,
                        DeckItemKind.MineBay       => 54,
                        DeckItemKind.FrostAnchor   => 44,
                        DeckItemKind.OverclockGear => 32,
                        _ => 30,
                    };
                    float tierMul = a.MergeTier switch { 1 => 1.0f, 2 => 2.15f, 3 => 3.9f, _ => 7.0f };
                    summary.TotalFirepower += (int)Math.Round(basePow * tierMul * spd);
                }
                else if (a.IsTreasure)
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
                            summary.TotalFirepower += 26;
                            outEdges?.Add(new DeckLinkEdge { FromInstanceId = a.InstanceId, ToInstanceId = b.InstanceId, Kind = DeckLinkKind.Overclock });
                        }
                        else if ((ka == DeckItemKind.FrostAnchor && kb == DeckItemKind.TeslaCoil)
                            || (kb == DeckItemKind.FrostAnchor && ka == DeckItemKind.TeslaCoil))
                        {
                            summary.SuperconductLinks++;
                            summary.TotalFirepower += 90;
                            outEdges?.Add(new DeckLinkEdge { FromInstanceId = a.InstanceId, ToInstanceId = b.InstanceId, Kind = DeckLinkKind.Superconduct });
                        }
                        else if ((ka == DeckItemKind.FrostAnchor && kb == DeckItemKind.HarpoonCannon)
                            || (kb == DeckItemKind.FrostAnchor && ka == DeckItemKind.HarpoonCannon))
                        {
                            summary.FrostHarpoonLinks++;
                            summary.TotalFirepower += 48;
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
                        bestTier = a.MergeTier; dst = a; src = b;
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

        public int ComputeTotalEstimatedValue()
        {
            int sum = 0;
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].IsTreasure) sum += _items[i].EstimatedValue;
            return sum;
        }

        public bool HasMythicLoot()
        {
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].IsTreasure && _items[i].Def.Rarity == LootRarity.Mythic) return true;
            return false;
        }

        public static GridCell[] GetRotatedCells(GridCell[] baseCells, int rotation)
        {
            int rot = ((rotation % 4) + 4) % 4;
            var result = new GridCell[baseCells.Length];
            int minX = int.MaxValue, minY = int.MaxValue;
            for (int i = 0; i < baseCells.Length; i++)
            {
                int x = baseCells[i].X, y = baseCells[i].Y;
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
                    if (it.GridX + cells[k].X == gx && it.GridY + cells[k].Y == gy)
                        return it;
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
                if (!IsCellUnlocked(cx, cy)) return false;
                var occ = GetItemAt(cx, cy);
                if (occ != null && occ.InstanceId != ignoreInstanceId) return false;
            }
            return true;
        }

        public bool TryPlace(CargoLootItem item, int gx, int gy, int rotation)
        {
            if (item == null || item.Def == null || item.IsPlank) return false;
            int normRot = ((rotation % 4) + 4) % 4;
            if (!CanPlace(item.Def, normRot, gx, gy, item.InstanceId)) return false;
            item.GridX = gx;
            item.GridY = gy;
            item.Rotation = normRot;
            if (!item.IsPlaced) { item.IsPlaced = true; _items.Add(item); }
            return true;
        }

        public bool TryFindFit(LootDef def, int preferredRot, out int outX, out int outY, out int outRot, int ignoreInstanceId = -1)
        {
            for (int rOff = 0; rOff < 4; rOff++)
            {
                int rot = (((preferredRot + rOff) % 4) + 4) % 4;
                for (int y = 0; y < Rows; y++)
                    for (int x = 0; x < Cols; x++)
                        if (CanPlace(def, rot, x, y, ignoreInstanceId))
                        {
                            outX = x; outY = y; outRot = rot; return true;
                        }
            }
            outX = -1; outY = -1; outRot = 0;
            return false;
        }

        public bool TryAutoFit(CargoLootItem item)
        {
            if (item == null || item.Def == null || item.IsPlank) return false;
            if (TryFindFit(item.Def, item.Rotation, out int gx, out int gy, out int rot, item.InstanceId))
                return TryPlace(item, gx, gy, rot);
            return false;
        }

        public bool TryRotateInPlace(CargoLootItem item)
        {
            if (item == null || !item.IsPlaced) return false;
            int nextRot = (item.Rotation + 1) % 4;
            int[] offsets = { 0, -1, 1, -2, 2 };
            for (int oy = 0; oy < offsets.Length; oy++)
                for (int ox = 0; ox < offsets.Length; ox++)
                    if (CanPlace(item.Def, nextRot, item.GridX + offsets[ox], item.GridY + offsets[oy], item.InstanceId))
                    {
                        item.GridX += offsets[ox]; item.GridY += offsets[oy]; item.Rotation = nextRot; return true;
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
