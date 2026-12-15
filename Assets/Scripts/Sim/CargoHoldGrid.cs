using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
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

        public int ComputeTotalEstimatedValue()
        {
            int sum = 0;
            for (int i = 0; i < _items.Count; i++)
                sum += _items[i].EstimatedValue;
            return sum;
        }

        public bool HasMythicLoot()
        {
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].Def.Rarity == LootRarity.Mythic) return true;
            return false;
        }

        public CargoLootItem CreateUnplacedItem(LootDef def, int value, bool critUpgraded)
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
            };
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
