using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public enum LootRarity
    {
        Common = 0,   // 绿·常见
        Rare = 1,     // 蓝·古器
        Epic = 2,     // 紫·珍奇
        Mythic = 3,   // 红·传世大红
    }

    [Serializable]
    public struct GridCell : IEquatable<GridCell>
    {
        public int X;
        public int Y;

        public GridCell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(GridCell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridCell g && Equals(g);
        public override int GetHashCode() => (X * 397) ^ Y;
    }

    public enum DeckItemKind
    {
        Treasure = 0,       // 摸金秘宝（占格不打怪，回港高价变现，邻近齿轮/珍宝触发溢价！）
        HarpoonCannon = 1,  // 鱼叉主炮（1×2）：Lv1 单发 -> Lv2 双联 -> Lv3 黄金三联爆裂 -> Lv4 五道猩红穿透！
        TeslaCoil = 2,      // 雷电感电塔（1×1）：Lv1 2跳 -> Lv2 4跳 -> Lv3 6跳 -> Lv4 9跳紫金天雷清屏！
        MineBay = 3,        // 浮雷投掷舱（2×1）：Lv1 2枚 -> Lv2 3枚 -> Lv3 4枚 -> Lv4 6枚炼狱雷阵！
        FrostAnchor = 4,    // 寒潮冰锚（1×2）：寒潮减速冻结 + 邻炮冰爆 + 邻雷塔触发「超导冰雷核爆」！
        OverclockGear = 5,  // 超频罗盘（1×1）：邻接四向武器攻速狂飙 + 邻接秘宝估值大涨！
        DeckPlank = 6,      // 甲板扩建木板（1×2）：拖到锁定船舷铁栅上当场物理扩建战船甲板！
    }

    public sealed class LootDef
    {
        public string Id;
        public string Name;
        public string Subtitle;
        public string SpriteName;
        public LootRarity Rarity;
        public DeckItemKind ItemKind = DeckItemKind.Treasure;
        public GridCell[] BaseCells;
        public int BaseValue;
        public float DreadAdded;
        public int MinZoneIndex;
        public bool IsLockedChest;
        public string ShapeLabel;
    }

    public sealed class SeaZoneDef
    {
        public int Index;
        public string Id;
        public string Name;
        public string Subtitle;
        public int UnlockCost;
        public float ValueMultiplier;
        public int WreckCount;
        public float MythicChance;
        public float EpicChance;
        public float MonsterSpeed;
        public float DreadRateMultiplier;
        public float FogRadius;
    }

    public enum ShipUpgradeType
    {
        CargoHold = 0,
        Engine = 1,
        Winch = 2,
        Hull = 3,
        Sonar = 4,
    }

    [Serializable]
    public sealed class CodexEntry
    {
        public string LootId;
        public bool Discovered;
        public int TotalExtracted;
        public int BestValue;
    }

    /// <summary>
    /// 《暗潮摸金船》持久化玩家存档（SchemaVersion = 3，兼容旧版 bluediver 槽位平滑迁移，绝不崩溃）。
    /// </summary>
    [Serializable]
    public sealed class PlayerProgress
    {
        public int SchemaVersion = 3;
        public int Gold = 450;
        public int VoyageCount = 0;
        public int TotalExtractedCount = 0;
        public int BestSingleHaul = 0;
        public int TotalGoldEarned = 0;

        public int UnlockedZoneMax = 0;
        public int SelectedZoneIndex = 0;

        // 五大船坞升级（1..5）
        public int CargoLevel = 1;
        public int EngineLevel = 1;
        public int WinchLevel = 1;
        public int HullLevel = 1;
        public int SonarLevel = 1;

        public bool TutorialCompleted = false;
        public bool BgmMuted = false;
        public bool SfxMuted = false;
        public int DailySupplyClaimedVoyage = -1;
        public int TotalAdsWatched = 0;

        public List<CodexEntry> Codex = new List<CodexEntry>();

        public void MigrateIfNeeded()
        {
            if (SchemaVersion < 3)
            {
                // 从旧版旧方向存档平滑切换为《暗潮摸金船》新档起点，保留静音设置
                SchemaVersion = 3;
                Gold = Math.Max(450, Gold);
                VoyageCount = 0;
                TotalExtractedCount = 0;
                BestSingleHaul = 0;
                UnlockedZoneMax = 0;
                SelectedZoneIndex = 0;
                CargoLevel = 1;
                EngineLevel = 1;
                WinchLevel = 1;
                HullLevel = 1;
                SonarLevel = 1;
                TutorialCompleted = false;
                Codex = new List<CodexEntry>();
            }
            if (Codex == null) Codex = new List<CodexEntry>();
            CargoLevel = Math.Max(1, Math.Min(5, CargoLevel));
            EngineLevel = Math.Max(1, Math.Min(5, EngineLevel));
            WinchLevel = Math.Max(1, Math.Min(5, WinchLevel));
            HullLevel = Math.Max(1, Math.Min(5, HullLevel));
            SonarLevel = Math.Max(1, Math.Min(5, SonarLevel));
            UnlockedZoneMax = Math.Max(0, Math.Min(GameDefs.SeaZones.Length - 1, UnlockedZoneMax));
            SelectedZoneIndex = Math.Max(0, Math.Min(UnlockedZoneMax, SelectedZoneIndex));
        }

        public int GetUpgradeLevel(ShipUpgradeType type) => type switch
        {
            ShipUpgradeType.CargoHold => CargoLevel,
            ShipUpgradeType.Engine => EngineLevel,
            ShipUpgradeType.Winch => WinchLevel,
            ShipUpgradeType.Hull => HullLevel,
            ShipUpgradeType.Sonar => SonarLevel,
            _ => 1,
        };

        public void SetUpgradeLevel(ShipUpgradeType type, int lv)
        {
            lv = Math.Max(1, Math.Min(5, lv));
            switch (type)
            {
                case ShipUpgradeType.CargoHold: CargoLevel = lv; break;
                case ShipUpgradeType.Engine: EngineLevel = lv; break;
                case ShipUpgradeType.Winch: WinchLevel = lv; break;
                case ShipUpgradeType.Hull: HullLevel = lv; break;
                case ShipUpgradeType.Sonar: SonarLevel = lv; break;
            }
        }

        public CodexEntry GetOrCreateCodex(string lootId)
        {
            for (int i = 0; i < Codex.Count; i++)
                if (Codex[i].LootId == lootId) return Codex[i];
            var entry = new CodexEntry { LootId = lootId };
            Codex.Add(entry);
            return entry;
        }

        public int CountDiscoveredCodex()
        {
            int c = 0;
            for (int i = 0; i < Codex.Count; i++)
                if (Codex[i].Discovered) c++;
            return c;
        }

        public bool TryBuyUpgrade(ShipUpgradeType type, out int cost, out int newLevel)
        {
            int cur = GetUpgradeLevel(type);
            if (cur >= 5)
            {
                cost = 0;
                newLevel = cur;
                return false;
            }
            cost = GameDefs.GetUpgradeCost(type, cur);
            if (Gold < cost)
            {
                newLevel = cur;
                return false;
            }
            Gold -= cost;
            newLevel = cur + 1;
            SetUpgradeLevel(type, newLevel);
            return true;
        }

        public bool TryUnlockZone(int zoneIndex, out int cost)
        {
            if (zoneIndex <= UnlockedZoneMax || zoneIndex < 0 || zoneIndex >= GameDefs.SeaZones.Length)
            {
                cost = 0;
                return false;
            }
            if (zoneIndex != UnlockedZoneMax + 1)
            {
                cost = GameDefs.SeaZones[zoneIndex].UnlockCost;
                return false;
            }
            cost = GameDefs.SeaZones[zoneIndex].UnlockCost;
            if (Gold < cost) return false;
            Gold -= cost;
            UnlockedZoneMax = zoneIndex;
            SelectedZoneIndex = zoneIndex;
            return true;
        }
    }

    public static class GameDefs
    {
        public static readonly SeaZoneDef[] SeaZones =
        {
            new SeaZoneDef
            {
                Index = 0, Id = "mist_shoals", Name = "迷雾浅礁", Subtitle = "近岸沉船 · 摸金首航",
                UnlockCost = 0, ValueMultiplier = 1.0f, WreckCount = 7,
                MythicChance = 0.16f, EpicChance = 0.34f, MonsterSpeed = 138f, DreadRateMultiplier = 1.0f, FogRadius = 430f
            },
            new SeaZoneDef
            {
                Index = 1, Id = "wreck_grave", Name = "沉船墓地", Subtitle = "古船残骸 · 王冠现世",
                UnlockCost = 4200, ValueMultiplier = 1.65f, WreckCount = 9,
                MythicChance = 0.25f, EpicChance = 0.40f, MonsterSpeed = 165f, DreadRateMultiplier = 1.18f, FogRadius = 390f
            },
            new SeaZoneDef
            {
                Index = 2, Id = "ghost_trench", Name = "幽灵海沟", Subtitle = "双怪巡猎 · 龙珠秘宝",
                UnlockCost = 16000, ValueMultiplier = 2.55f, WreckCount = 10,
                MythicChance = 0.34f, EpicChance = 0.42f, MonsterSpeed = 192f, DreadRateMultiplier = 1.35f, FogRadius = 360f
            },
            new SeaZoneDef
            {
                Index = 3, Id = "cthulhu_abyss", Name = "克苏鲁深渊", Subtitle = "十万大红 · 极限撤离",
                UnlockCost = 58000, ValueMultiplier = 4.0f, WreckCount = 11,
                MythicChance = 0.44f, EpicChance = 0.38f, MonsterSpeed = 216f, DreadRateMultiplier = 1.55f, FogRadius = 340f
            },
        };

        public static readonly LootDef[] Loots =
        {
            new LootDef
            {
                Id = "pearl_shell", Name = "深海巨珠蚌", Subtitle = "1×1 填缝好货", SpriteName = "loot_pearl_shell",
                Rarity = LootRarity.Common, ShapeLabel = "1×1",
                BaseCells = new[] { new GridCell(0, 0) },
                BaseValue = 420, DreadAdded = 5f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "bronze_pocket", Name = "船长怀表罗盘", Subtitle = "古董航海计时器", SpriteName = "loot_compass",
                Rarity = LootRarity.Common, ShapeLabel = "2×1",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(1, 0) },
                BaseValue = 880, DreadAdded = 7f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "kelp_anchor", Name = "藻缠古铜锚", Subtitle = "旧船遗落的沉重锚铁", SpriteName = "loot_anchor",
                Rarity = LootRarity.Rare, ShapeLabel = "1×2",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(0, 1) },
                BaseValue = 1450, DreadAdded = 10f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "brass_sextant", Name = "镀金六分仪", Subtitle = "异形 L 格导航古器", SpriteName = "loot_sextant",
                Rarity = LootRarity.Rare, ShapeLabel = "L型·3格",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(0, 1), new GridCell(1, 0) },
                BaseValue = 2300, DreadAdded = 13f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "coral_trident", Name = "海王青铜戟", Subtitle = "珊瑚包裹的深海长兵", SpriteName = "loot_trident",
                Rarity = LootRarity.Rare, ShapeLabel = "1×3",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(0, 1), new GridCell(0, 2) },
                BaseValue = 2750, DreadAdded = 15f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "mutant_angler", Name = "异变金灯笼鱼", Subtitle = "荧光变异深海奇珍", SpriteName = "loot_angler",
                Rarity = LootRarity.Epic, ShapeLabel = "2×2",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(1, 0), new GridCell(0, 1), new GridCell(1, 1) },
                BaseValue = 4600, DreadAdded = 19f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "cthulhu_idol", Name = "翡翠深渊权杖", Subtitle = "异形 T 格古神圣物", SpriteName = "loot_jade_idol",
                Rarity = LootRarity.Epic, ShapeLabel = "T型·4格",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(1, 0), new GridCell(2, 0), new GridCell(1, 1) },
                BaseValue = 6200, DreadAdded = 23f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "locked_chest", Name = "秘锁黑铁宝箱", Subtitle = "回港撬锁必出大红/珍奇", SpriteName = "loot_locked_chest",
                Rarity = LootRarity.Epic, ShapeLabel = "2×2·秘箱",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(1, 0), new GridCell(0, 1), new GridCell(1, 1) },
                BaseValue = 1600, DreadAdded = 21f, MinZoneIndex = 0, IsLockedChest = true
            },
            new LootDef
            {
                Id = "admiral_scepter", Name = "皇室海将权杖剑", Subtitle = "【传世大红】4 格长刃", SpriteName = "loot_scepter",
                Rarity = LootRarity.Mythic, ShapeLabel = "1×4·大红",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(0, 1), new GridCell(0, 2), new GridCell(0, 3) },
                BaseValue = 10800, DreadAdded = 28f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "abyss_pearl", Name = "猩红深渊龙珠", Subtitle = "【传世大红】怨气涌动", SpriteName = "loot_dragon_pearl",
                Rarity = LootRarity.Mythic, ShapeLabel = "2×2·大红",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(1, 0), new GridCell(0, 1), new GridCell(1, 1) },
                BaseValue = 13800, DreadAdded = 32f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "emperor_crown", Name = "沉船黄金王冠", Subtitle = "【传世大红】2×3 绝世巨宝", SpriteName = "loot_crown",
                Rarity = LootRarity.Mythic, ShapeLabel = "2×3·大红",
                BaseCells = new[]
                {
                    new GridCell(0, 0), new GridCell(1, 0),
                    new GridCell(0, 1), new GridCell(1, 1),
                    new GridCell(0, 2), new GridCell(1, 2),
                },
                BaseValue = 19800, DreadAdded = 38f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "leviathan_heart", Name = "古神黄金圣匣", Subtitle = "【镇馆大红】异形 5 格秘宝", SpriteName = "loot_dragon_pearl",
                Rarity = LootRarity.Mythic, ShapeLabel = "大L型·5格",
                BaseCells = new[]
                {
                    new GridCell(0, 0), new GridCell(1, 0), new GridCell(2, 0),
                    new GridCell(0, 1), new GridCell(0, 2),
                },
                BaseValue = 25800, DreadAdded = 42f, MinZoneIndex = 1
            },
        };

        public static readonly LootDef[] DeckWeapons =
        {
            new LootDef
            {
                Id = "wpn_harpoon", Name = "鱼叉主炮", Subtitle = "2合1进化多联重炮", SpriteName = "mod_harpoon_cannon",
                Rarity = LootRarity.Common, ItemKind = DeckItemKind.HarpoonCannon, ShapeLabel = "1×2",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(0, 1) },
                BaseValue = 0, DreadAdded = 0f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "wpn_tesla", Name = "雷电感电塔", Subtitle = "高压链雷清扫怪潮", SpriteName = "mod_tesla_coil",
                Rarity = LootRarity.Common, ItemKind = DeckItemKind.TeslaCoil, ShapeLabel = "1×1",
                BaseCells = new[] { new GridCell(0, 0) },
                BaseValue = 0, DreadAdded = 0f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "wpn_mine", Name = "浮雷投掷舱", Subtitle = "环船旋转浮雷轰炸", SpriteName = "prop_naval_mine",
                Rarity = LootRarity.Common, ItemKind = DeckItemKind.MineBay, ShapeLabel = "2×1",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(1, 0) },
                BaseValue = 0, DreadAdded = 0f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "wpn_frost", Name = "寒潮冰锚", Subtitle = "减速控场+超导冰雷", SpriteName = "mod_frost_anchor",
                Rarity = LootRarity.Rare, ItemKind = DeckItemKind.FrostAnchor, ShapeLabel = "1×2",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(0, 1) },
                BaseValue = 0, DreadAdded = 0f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "wpn_gear", Name = "超频罗盘", Subtitle = "邻武器狂飙攻速", SpriteName = "mod_overclock_gear",
                Rarity = LootRarity.Rare, ItemKind = DeckItemKind.OverclockGear, ShapeLabel = "1×1",
                BaseCells = new[] { new GridCell(0, 0) },
                BaseValue = 0, DreadAdded = 0f, MinZoneIndex = 0
            },
            new LootDef
            {
                Id = "wpn_plank", Name = "甲板扩建板", Subtitle = "拖至船舷解锁+2新炮位", SpriteName = "mod_deck_plank",
                Rarity = LootRarity.Rare, ItemKind = DeckItemKind.DeckPlank, ShapeLabel = "+2格",
                BaseCells = new[] { new GridCell(0, 0), new GridCell(0, 1) },
                BaseValue = 0, DreadAdded = 0f, MinZoneIndex = 0
            },
        };

        public static LootDef FindLoot(string id)
        {
            for (int i = 0; i < Loots.Length; i++)
                if (Loots[i].Id == id) return Loots[i];
            for (int i = 0; i < DeckWeapons.Length; i++)
                if (DeckWeapons[i].Id == id) return DeckWeapons[i];
            return Loots[0];
        }

        public static LootDef FindDeckWeapon(DeckItemKind kind)
        {
            for (int i = 0; i < DeckWeapons.Length; i++)
                if (DeckWeapons[i].ItemKind == kind) return DeckWeapons[i];
            return DeckWeapons[0];
        }

        public static string GetWeaponTierName(DeckItemKind kind, int tier)
        {
            int t = Math.Max(1, Math.Min(4, tier));
            return kind switch
            {
                DeckItemKind.HarpoonCannon => t switch { 1 => "铜管鱼叉炮", 2 => "青铜双联炮", 3 => "黄金三联炮", _ => "猩红毁灭炮" },
                DeckItemKind.TeslaCoil     => t switch { 1 => "电弧感电塔", 2 => "双极雷暴塔", 3 => "天雷矩阵塔", _ => "雷神主宰塔" },
                DeckItemKind.MineBay       => t switch { 1 => "铁刺浮雷舱", 2 => "磁吸爆雷舱", 3 => "深水核雷舱", _ => "炼狱雷阵舱" },
                DeckItemKind.FrostAnchor   => t switch { 1 => "冰晶镇海锚", 2 => "极地寒流锚", 3 => "永冻深渊锚", _ => "冰神碎海锚" },
                DeckItemKind.OverclockGear => t switch { 1 => "黄铜超频轮", 2 => "双轴增幅轮", 3 => "黄金钟表核", _ => "神匠永动核" },
                DeckItemKind.DeckPlank     => "甲板扩建板",
                _ => "甲板武备",
            };
        }

        public static string GetWeaponTierDesc(DeckItemKind kind, int tier)
        {
            int t = Math.Max(1, Math.Min(4, tier));
            return kind switch
            {
                DeckItemKind.HarpoonCannon => t switch { 1 => "单发高速鱼叉", 2 => "双发齐射+暴击", 3 => "三联金焰溅射", _ => "五道猩红穿透狂轰" },
                DeckItemKind.TeslaCoil     => t switch { 1 => "2跳高压电弧链", 2 => "4跳麻痹连锁雷", 3 => "6跳天雷清屏爆", _ => "9跳紫金灭世天雷" },
                DeckItemKind.MineBay       => t switch { 1 => "2枚旋转铁浮雷", 2 => "3枚大范围爆雷", 3 => "4枚猩红深水核雷", _ => "6枚炼狱高频雷阵" },
                DeckItemKind.FrostAnchor   => t switch { 1 => "寒潮减速+邻炮冰爆", 2 => "极寒减速+超导冰雷", 3 => "大范围冰封+核爆", _ => "全屏冻裂+毁灭超导" },
                DeckItemKind.OverclockGear => t switch { 1 => "邻武器攻速+32%", 2 => "邻武器攻速+58%", 3 => "邻武器攻速+90%", _ => "邻武器攻速+130%" },
                _ => "",
            };
        }

        public static float GetOverclockSpeedBonus(int tier) => Math.Max(1, Math.Min(4, tier)) switch
        {
            1 => 0.32f,
            2 => 0.58f,
            3 => 0.90f,
            _ => 1.30f,
        };

        public static int GetTreasureSlotCap(int cargoLevel) => Math.Max(1, Math.Min(5, cargoLevel)) switch
        {
            1 => 4,
            2 => 5,
            3 => 6,
            4 => 7,
            _ => 8,
        };

        public static float GetWavePayoutMultiplier(int stage) => Math.Max(1, stage) switch
        {
            1 => 1.00f,
            2 => 1.80f,
            3 => 3.00f,
            _ => 3.00f + (stage - 3) * 0.80f,
        };

        public static SeaZoneDef GetZone(int index)
        {
            int clamped = Math.Max(0, Math.Min(SeaZones.Length - 1, index));
            return SeaZones[clamped];
        }

        public static void GetHoldDimensions(int cargoLevel, out int cols, out int rows)
        {
            // 一体化 6×3 战舰大甲板（初始解锁中央 9~18 格，局内拖「甲板扩建板」实时向外扩船！）
            cols = 6;
            rows = 3;
        }

        public static int GetStarterUnlockedDeckCells(int cargoLevel) => Math.Max(1, Math.Min(5, cargoLevel)) switch
        {
            1 => 10, // 中央 3×3 + 1 侧翼（起步 10 格，局内可扩至 18 格！）
            2 => 12, // 4×3
            3 => 14,
            4 => 16,
            _ => 18, // 6×3 满级巨舰
        };

        // v8.0《海盗掠夺》风格开放海域侧舷海战与卸货成长曲线（100% 向下兼容既有存档字段）
        public static float GetShipCruiseSpeed(int engineLevel) => 235f + (Math.Max(1, Math.Min(5, engineLevel)) - 1) * 28f; // 235..347 px/s 沉稳拟人航速
        public static float GetShipTurnRateDeg(int engineLevel) => 215f + (Math.Max(1, Math.Min(5, engineLevel)) - 1) * 18f; // 215..287 deg/s 厚重舵感
        public static int GetBroadsideCannonCount(int winchLevel) => Math.Max(1, Math.Min(5, winchLevel)) + 1; // 2, 3, 4, 5, 6 门单舷齐射重炮
        public static int GetBroadsideDamage(int winchLevel) => Math.Max(1, Math.Min(5, winchLevel)) switch
        {
            1 => 26,
            2 => 38,
            3 => 54,
            4 => 74,
            _ => 100,
        };
        public static float GetBroadsideRange(int winchLevel) => 330f + (Math.Max(1, Math.Min(5, winchLevel)) - 1) * 24f; // 330..426 px
        public static float GetBroadsideReload(int winchLevel) => Math.Max(0.62f, 1.04f - (Math.Max(1, Math.Min(5, winchLevel)) - 1) * 0.105f);
        public static int GetCargoCrateCap(int cargoLevel) => Math.Max(1, Math.Min(5, cargoLevel)) switch
        {
            1 => 12,
            2 => 18,
            3 => 26,
            4 => 36,
            _ => 50,
        };
        public static int GetShipMaxHp(int hullLevel) => Math.Max(1, Math.Min(5, hullLevel)) switch
        {
            1 => 100,
            2 => 150,
            3 => 210,
            4 => 280,
            _ => 360,
        };

        public static float GetBoatCruiseSpeed(int engineLevel) => GetShipCruiseSpeed(engineLevel);
        public static float GetBoatTurboSpeed(int engineLevel) => GetShipCruiseSpeed(engineLevel) * 1.45f;
        public static int GetEngineCellCount(int engineLevel) => engineLevel >= 3 ? 1 : 2;
        public static int GetMaxHullHp(int hullLevel) => 3 + (hullLevel - 1);

        // 兼容旧引用
        public static int GetCannonDamage(int cannonLevel) => GetBroadsideDamage(cannonLevel);
        public static int GetCannonBarrelCount(int cannonLevel) => GetBroadsideCannonCount(cannonLevel);
        public static float GetCannonFireInterval(int cannonLevel) => GetBroadsideReload(cannonLevel);
        public static float GetCannonRange(int cannonLevel) => GetBroadsideRange(cannonLevel);
        public static float GetLiveHoistDuration(int cannonLevel) => Math.Max(1.85f, 3.10f - (cannonLevel - 1) * 0.30f);

        public static float GetSonarCooldown(int sonarLevel) => Math.Max(5.5f, 9.5f - (sonarLevel - 1) * 1.0f);
        public static float GetSonarStunDuration(int sonarLevel) => 2.5f + (sonarLevel - 1) * 0.45f;
        public static int GetSonarDamage(int sonarLevel) => 55 + (sonarLevel - 1) * 30;
        public static float GetSonarRevealRadius(int sonarLevel) => 520f + (sonarLevel - 1) * 95f;

        public static int GetUpgradeCost(ShipUpgradeType type, int currentLevel)
        {
            int idx = Math.Max(0, Math.Min(3, currentLevel - 1));
            int[] table = type switch
            {
                ShipUpgradeType.Winch => new[] { 650, 1900, 5200, 14500 },
                ShipUpgradeType.CargoHold => new[] { 600, 1800, 4800, 13500 },
                ShipUpgradeType.Hull => new[] { 700, 2100, 5600, 15500 },
                ShipUpgradeType.Engine => new[] { 550, 1650, 4500, 12800 },
                ShipUpgradeType.Sonar => new[] { 800, 2400, 6200, 16800 },
                _ => new[] { 700, 2000, 5500, 15000 },
            };
            return table[idx];
        }

        public static string GetUpgradeTitle(ShipUpgradeType type) => type switch
        {
            ShipUpgradeType.Winch => "侧舷重炮",
            ShipUpgradeType.CargoHold => "秘宝货舱",
            ShipUpgradeType.Hull => "钢铁船甲",
            ShipUpgradeType.Engine => "破浪风帆",
            ShipUpgradeType.Sonar => "重击声呐",
            _ => "改装",
        };

        public static string GetUpgradeBenefitDesc(ShipUpgradeType type, int lv) => type switch
        {
            ShipUpgradeType.Winch => lv < 5
                ? $"左右舷齐射 {GetBroadsideCannonCount(lv)}→{GetBroadsideCannonCount(lv + 1)} 炮 · 单发 {GetBroadsideDamage(lv + 1)} 伤"
                : $"满级 {GetBroadsideCannonCount(5)} 门铁甲巨炮齐射",
            ShipUpgradeType.CargoHold => lv < 5
                ? $"载货上限 {GetCargoCrateCap(lv)} → {GetCargoCrateCap(lv + 1)} 箱"
                : $"满级 {GetCargoCrateCap(5)} 箱巨型货舱",
            ShipUpgradeType.Hull => lv < 5
                ? $"船体耐久 {GetShipMaxHp(lv)} → {GetShipMaxHp(lv + 1)} HP"
                : $"满级 {GetShipMaxHp(5)} HP 战列钢甲",
            ShipUpgradeType.Engine => lv < 5
                ? $"航速 {GetShipCruiseSpeed(lv):0} → {GetShipCruiseSpeed(lv + 1):0} · 操舵更灵巧"
                : "满级全帆战舰引擎",
            ShipUpgradeType.Sonar => lv < 5
                ? $"清弹震伤 {GetSonarDamage(lv + 1)} · 晕眩 {GetSonarStunDuration(lv + 1):0.0}s"
                : "满级深海破雾声呐",
            _ => "",
        };

        public static string GetRarityName(LootRarity r) => r switch
        {
            LootRarity.Common => "常见",
            LootRarity.Rare => "古器",
            LootRarity.Epic => "珍奇",
            LootRarity.Mythic => "传世大红",
            _ => "常见",
        };

        public static readonly SeaModDef[] SeaMods =
        {
            new SeaModDef
            {
                Kind = SeaModKind.ChainLightning,
                Name = "连锁雷叉",
                ShortDesc = "命中弹射2道雷电链",
                Lv2Desc = "命中弹射3道强雷链",
                IconArt = "Vfx/fx_chain_lightning",
                BadgeAccentHex = "#5CEBFF",
            },
            new SeaModDef
            {
                Kind = SeaModKind.OrbitMines,
                Name = "环绕水雷",
                ShortDesc = "2枚浮雷环船触爆清怪",
                Lv2Desc = "4枚重型浮雷环船轰炸",
                IconArt = "Sprites/prop_naval_mine",
                BadgeAccentHex = "#FF8C42",
            },
            new SeaModDef
            {
                Kind = SeaModKind.RamProw,
                Name = "破浪撞角",
                ShortDesc = "加速撞飞海怪造150伤",
                Lv2Desc = "加速烈焰撞角260伤",
                IconArt = "UI/skill_turbo",
                BadgeAccentHex = "#FFD152",
            },
            new SeaModDef
            {
                Kind = SeaModKind.CrimsonBlast,
                Name = "爆裂炎弹",
                ShortDesc = "鱼叉范围溅射+暴击25%",
                Lv2Desc = "大范围烈焰溅射+40%暴",
                IconArt = "Vfx/fx_mine_explosion",
                BadgeAccentHex = "#FF4D4D",
            },
            new SeaModDef
            {
                Kind = SeaModKind.RapidSalvo,
                Name = "疾风齐射",
                ShortDesc = "炮管+1 · 射速+22%",
                Lv2Desc = "炮管+2 · 射速+38%",
                IconArt = "UI/icon_mod_cannon",
                BadgeAccentHex = "#FFE270",
            },
            new SeaModDef
            {
                Kind = SeaModKind.MagnetSiphon,
                Name = "深海磁吸",
                ShortDesc = "吸金翻倍 · 起吊+35%",
                Lv2Desc = "全屏吸金 · 斩5怪回1血",
                IconArt = "UI/icon_mod_lantern",
                BadgeAccentHex = "#58FFA8",
            },
        };

        public static SeaModDef GetSeaMod(SeaModKind kind)
        {
            for (int i = 0; i < SeaMods.Length; i++)
                if (SeaMods[i].Kind == kind) return SeaMods[i];
            return SeaMods[0];
        }
    }

    public enum SeaModKind
    {
        ChainLightning = 0,
        OrbitMines = 1,
        RamProw = 2,
        CrimsonBlast = 3,
        RapidSalvo = 4,
        MagnetSiphon = 5,
    }

    public sealed class SeaModDef
    {
        public SeaModKind Kind;
        public string Name;
        public string ShortDesc;
        public string Lv2Desc;
        public string IconArt;
        public string BadgeAccentHex;
    }
}
