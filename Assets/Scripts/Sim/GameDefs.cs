using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public enum DayPhase
    {
        Morning = 0,
        Afternoon = 1,
        Evening = 2,
    }

    public enum DepthZone
    {
        Shallow = 0, // 0 - 40m
        MidReef = 1, // 40 - 90m
        Abyss = 2,   // 90 - 150m
    }

    public enum GearKind
    {
        OxygenTank = 0,
        DivingSuit = 1,
        CargoBox = 2,
        Harpoon = 3,
    }

    public enum SecondaryWeaponKind
    {
        None = 0,
        TranqRifle = 1,    // 催眠麻醉枪：催眠大鱼，游近鲜活三星捕捞(+额外肉份)
        NetGun = 2,        // 钢丝捕鱼网：AoE 撒网一次三星活捉鱼群
        ShockHarpoon = 3,  // 高压雷电枪：强穿透高压电击，专克暗礁鲨与巨齿白鲨
    }

    public sealed class FishDef
    {
        public string Id;
        public string Name;
        public string SpriteName;
        public string DishName;
        public string DishSprite;
        public DepthZone Zone;
        public float MinDepth;
        public float MaxDepth;
        public int MaxHp;
        public float WeightKg;
        public int BasePrice;
        public float Speed;
        public float VisualRadius;
        public bool Aggressive;
        public bool IsBoss;
        public string Flavor;
    }

    public sealed class DivePerkDef
    {
        public string Id;
        public string Name;
        public string Desc;
        public string Tag;
    }

    public sealed class CommissionDef
    {
        public int Id;
        public string Title;
        public string GoalText;
        public int TargetCount;
        public int RewardGold;
    }

    [Serializable]
    public sealed class FishStockEntry
    {
        public string FishId;
        public int Count;
        public int DishLevel = 1;
        public int BestStars;
        public int TotalCaught;
    }

    [Serializable]
    public sealed class PlayerProgress
    {
        public int SchemaVersion = 4;
        public int Gold = 120;
        public int Day = 1;
        public int PhaseInt = 0; // DayPhase
        public int CookstaLikes = 18;
        public int O2Level = 1;
        public int SuitLevel = 1;
        public int CargoLevel = 1;
        public int HarpoonLevel = 1;
        public int PermanentServers = 0;
        public int AdsWatchedToday = 0;
        public int TotalAdsWatched = 0;
        public int ClaimedMilestoneMask = 0;
        public bool BgmMuted = false;
        public bool SfxMuted = false;
        public float BgmVolume = 0.85f;
        public float SfxVolume = 0.90f;
        public bool TutorialCompleted = false;
        public int TutorialStep = 0;

        // v2.0.0 主动狩猎心流：默认手动精准瞄射（不再无脑自动放叉，设置中仍可按需开启辅助锁射）
        public bool AutoAimFireEnabled = false;
        public long LastFarmClaimUnixSec = 0;
        public int PendingFarmHarvestDay = 0;
        public int VipOrderFulfilledDay = 0;
        public string SignatureDishFishId = "";

        // iDiver 手机：永久武器工坊、海底调味料、船长委托链、剧情对话标记与 Cooksta 实时热搜流
        public int CraftedWeaponMask = 0;
        public int EquippedLoadoutWeaponInt = 0;
        public int SeasoningStock = 0;
        public int CommissionIndex = 0;
        public int CommissionProgress = 0;
        public int DialogueSeenMask = 0;
        public List<string> CookstaFeed = new List<string>();
        public List<FishStockEntry> Stocks = new List<FishStockEntry>();

        public DayPhase Phase
        {
            get => (DayPhase)Math.Max(0, Math.Min(2, PhaseInt));
            set => PhaseInt = (int)value;
        }

        public SecondaryWeaponKind EquippedLoadoutWeapon
        {
            get => (SecondaryWeaponKind)Math.Max(0, Math.Min(3, EquippedLoadoutWeaponInt));
            set => EquippedLoadoutWeaponInt = (int)value;
        }

        public bool IsWeaponCrafted(SecondaryWeaponKind kind)
        {
            if (kind == SecondaryWeaponKind.None) return false;
            return (CraftedWeaponMask & (1 << (int)kind)) != 0;
        }

        public bool CraftOrEquipWeapon(SecondaryWeaponKind kind)
        {
            if (kind == SecondaryWeaponKind.None) return false;
            if (IsWeaponCrafted(kind))
            {
                EquippedLoadoutWeapon = kind;
                return true;
            }
            int cost = GameDefs.GetWeaponCraftCost(kind);
            if (cost <= 0 || Gold < cost) return false;
            Gold -= cost;
            CraftedWeaponMask |= (1 << (int)kind);
            EquippedLoadoutWeapon = kind;
            return true;
        }

        public void AddCookstaPost(string post)
        {
            if (string.IsNullOrEmpty(post)) return;
            if (CookstaFeed == null) CookstaFeed = new List<string>();
            CookstaFeed.Insert(0, post);
            while (CookstaFeed.Count > 12) CookstaFeed.RemoveAt(CookstaFeed.Count - 1);
        }

        public void AdvanceCommission(int expectedId, int amount)
        {
            if (CommissionIndex != expectedId || amount <= 0) return;
            var def = GameDefs.GetCommission(CommissionIndex);
            if (def == null) return;
            CommissionProgress = Math.Min(def.TargetCount, CommissionProgress + amount);
        }

        public bool CanClaimCommission()
        {
            var def = GameDefs.GetCommission(CommissionIndex);
            return def != null && CommissionProgress >= def.TargetCount;
        }

        public int ClaimCurrentCommission()
        {
            var def = GameDefs.GetCommission(CommissionIndex);
            if (def == null || CommissionProgress < def.TargetCount) return 0;
            Gold += def.RewardGold;
            CommissionIndex++;
            CommissionProgress = 0;
            return def.RewardGold;
        }

        public int GetGearLevel(GearKind kind)
        {
            switch (kind)
            {
                case GearKind.OxygenTank: return Math.Max(1, O2Level);
                case GearKind.DivingSuit: return Math.Max(1, SuitLevel);
                case GearKind.CargoBox: return Math.Max(1, CargoLevel);
                default: return Math.Max(1, HarpoonLevel);
            }
        }

        public void SetGearLevel(GearKind kind, int lv)
        {
            lv = Math.Max(1, Math.Min(GameDefs.MaxGearLevel, lv));
            switch (kind)
            {
                case GearKind.OxygenTank: O2Level = lv; break;
                case GearKind.DivingSuit: SuitLevel = lv; break;
                case GearKind.CargoBox: CargoLevel = lv; break;
                case GearKind.Harpoon: HarpoonLevel = lv; break;
            }
        }

        public FishStockEntry GetOrCreateStock(string fishId)
        {
            for (int i = 0; i < Stocks.Count; i++)
                if (Stocks[i].FishId == fishId) return Stocks[i];
            var e = new FishStockEntry { FishId = fishId, Count = 0, DishLevel = 1, BestStars = 0, TotalCaught = 0 };
            Stocks.Add(e);
            return e;
        }

        public int TotalFishInFridge()
        {
            int sum = 0;
            for (int i = 0; i < Stocks.Count; i++) sum += Math.Max(0, Stocks[i].Count);
            return sum;
        }

        public int DiscoveredSpeciesCount()
        {
            int sum = 0;
            for (int i = 0; i < Stocks.Count; i++)
                if (Stocks[i].TotalCaught > 0) sum++;
            return sum;
        }

        public bool CanAffordAnyGearUpgrade()
        {
            for (int i = 0; i < 4; i++)
            {
                var k = (GearKind)i;
                int c = GameDefs.GetGearUpgradeCost(k, GetGearLevel(k));
                if (c > 0 && Gold >= c) return true;
            }
            return false;
        }

        public bool CanAffordAnyWeaponCraft()
        {
            SecondaryWeaponKind[] ws = { SecondaryWeaponKind.NetGun, SecondaryWeaponKind.TranqRifle, SecondaryWeaponKind.ShockHarpoon };
            for (int i = 0; i < ws.Length; i++)
            {
                if (IsWeaponCrafted(ws[i])) continue;
                int c = GameDefs.GetWeaponCraftCost(ws[i]);
                if (c > 0 && Gold >= c) return true;
            }
            return false;
        }

        public List<FishDef> GetFarmBreedingSpecies()
        {
            var list = new List<FishDef>();
            for (int i = 0; i < Stocks.Count; i++)
            {
                if (Stocks[i].BestStars >= 3)
                    list.Add(GameDefs.FindFish(Stocks[i].FishId));
            }
            list.Sort((a, b) => b.BasePrice.CompareTo(a.BasePrice));
            return list;
        }

        public int GetPendingFarmFishCount(long nowUnixSec)
        {
            var breeders = GetFarmBreedingSpecies();
            if (breeders.Count == 0) return 0;
            int offlineFish = 0;
            if (LastFarmClaimUnixSec > 0 && nowUnixSec > LastFarmClaimUnixSec)
                offlineFish = (int)Math.Min(12, (nowUnixSec - LastFarmClaimUnixSec) / 900L);
            int dailyBonus = Day > PendingFarmHarvestDay ? Math.Min(6, 1 + breeders.Count) : 0;
            return Math.Min(12, offlineFish + dailyBonus);
        }

        public int HarvestFishFarm(long nowUnixSec, int multiplier, out string summaryText)
        {
            summaryText = "";
            var breeders = GetFarmBreedingSpecies();
            int baseCount = GetPendingFarmFishCount(nowUnixSec);
            if (breeders.Count == 0 || baseCount <= 0) return 0;

            int total = baseCount * Math.Max(1, multiplier);
            var pickedNames = new List<string>();
            for (int i = 0; i < total; i++)
            {
                var def = breeders[i % Math.Min(3, breeders.Count)];
                var st = GetOrCreateStock(def.Id);
                st.Count++;
                if (pickedNames.Count < 2 && !pickedNames.Contains(def.Name))
                    pickedNames.Add(def.Name);
            }
            LastFarmClaimUnixSec = nowUnixSec;
            PendingFarmHarvestDay = Day;
            summaryText = string.Join("、", pickedNames) + $" 等共 {total} 份三星鲜鱼入仓！";
            return total;
        }

        public void MigrateIfNeeded()
        {
            if (SchemaVersion < 4)
            {
                AutoAimFireEnabled = false;
                SchemaVersion = 4;
            }
        }

        public bool GetNextUpgradeHook(out string label, out int missingGold, out bool canAfford)
        {
            GearKind bestKind = GearKind.Harpoon;
            int bestCost = int.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                var k = (GearKind)i;
                int c = GameDefs.GetGearUpgradeCost(k, GetGearLevel(k));
                if (c > 0 && c < bestCost)
                {
                    bestCost = c;
                    bestKind = k;
                }
            }
            if (bestCost == int.MaxValue)
            {
                label = "全套潜水装备已满级";
                missingGold = 0;
                canAfford = false;
                return false;
            }
            int nextLv = GetGearLevel(bestKind) + 1;
            label = $"{GameDefs.GetGearTitle(bestKind)} Lv.{nextLv}";
            canAfford = Gold >= bestCost;
            missingGold = Math.Max(0, bestCost - Gold);
            return true;
        }

        public int CookstaRankStars()
        {
            if (CookstaLikes >= 600) return 5;
            if (CookstaLikes >= 320) return 4;
            if (CookstaLikes >= 160) return 3;
            if (CookstaLikes >= 65) return 2;
            return 1;
        }

        public string CookstaRankName()
        {
            switch (CookstaRankStars())
            {
                case 5: return "黄金五星名店";
                case 4: return "网红人气名店";
                case 3: return "海岛口碑小馆";
                case 2: return "渔港新晋好店";
                default: return "海边无名小铺";
            }
        }
    }

    public static class GameDefs
    {
        public const int MaxGearLevel = 6;
        public const int MaxDishLevel = 5;
        public static readonly int[] AdMilestones = { 1, 3, 6, 9 };
        public static readonly int[] AdMilestoneRewards = { 180, 320, 520, 880 };

        public static readonly CommissionDef[] Commissions =
        {
            new CommissionDef { Id = 0, Title = "船长首潜试水", GoalText = "潜海捕获 3 条鲜鱼", TargetCount = 3, RewardGold = 160 },
            new CommissionDef { Id = 1, Title = "赤木秘制酱料", GoalText = "海底拾取 1 箱调味料", TargetCount = 1, RewardGold = 220 },
            new CommissionDef { Id = 2, Title = "深夜食客满堂", GoalText = "晚市售出 4 盘寿司", TargetCount = 4, RewardGold = 280 },
            new CommissionDef { Id = 3, Title = "金枪鱼祭典筹备", GoalText = "捕获 1 条蓝鳍金枪鱼", TargetCount = 1, RewardGold = 420 },
            new CommissionDef { Id = 4, Title = "百米深海霸主", GoalText = "击败巨齿白鲨·铁颚", TargetCount = 1, RewardGold = 880 },
        };

        public static CommissionDef GetCommission(int index)
        {
            if (index < 0 || index >= Commissions.Length) return null;
            return Commissions[index];
        }

        public static string GetPartyName(int day)
        {
            int m = ((Math.Max(1, day) - 1) % 4);
            switch (m)
            {
                case 1: return "红鲷炙烤祭（红鲷1.35×）";
                case 2: return "蓝鳍金枪鱼节（金枪1.35×）";
                case 3: return "深海鲨鱼盛宴（鲨鱼1.35×）";
                default: return "渔港迎新夜（口碑加速）";
            }
        }

        public static string GetPartyFeaturedFishId(int day)
        {
            int m = ((Math.Max(1, day) - 1) % 4);
            switch (m)
            {
                case 1: return "snapper";
                case 2: return "tuna";
                case 3: return "reefshark";
                default: return "";
            }
        }

        public static readonly FishDef[] FishCatalog =
        {
            new FishDef
            {
                Id = "clownfish", Name = "小丑鱼", SpriteName = "fish_clown",
                DishName = "珊瑚小丑握寿司", DishSprite = "dish_nigiri",
                Zone = DepthZone.Shallow, MinDepth = 6f, MaxDepth = 36f,
                MaxHp = 18, WeightKg = 0.8f, BasePrice = 32, Speed = 2.0f, VisualRadius = 0.55f,
                Aggressive = false, IsBoss = false, Flavor = "浅海阳光珊瑚间跃动的橙白精灵，肉质鲜甜弹嫩。"
            },
            new FishDef
            {
                Id = "snapper", Name = "红鲷鱼", SpriteName = "fish_snapper",
                DishName = "炙烤红鲷寿司", DishSprite = "dish_snapper",
                Zone = DepthZone.Shallow, MinDepth = 10f, MaxDepth = 45f,
                MaxHp = 26, WeightKg = 1.6f, BasePrice = 48, Speed = 2.4f, VisualRadius = 0.68f,
                Aggressive = false, IsBoss = false, Flavor = "渔港最受欢迎的红金鲷鱼，炙烤鱼皮香气四溢。"
            },
            new FishDef
            {
                Id = "jellyfish", Name = "荧光水母", SpriteName = "fish_jelly",
                DishName = "冰镇翡翠水母丝", DishSprite = "dish_jelly",
                Zone = DepthZone.Shallow, MinDepth = 18f, MaxDepth = 68f,
                MaxHp = 22, WeightKg = 1.2f, BasePrice = 62, Speed = 1.15f, VisualRadius = 0.66f,
                Aggressive = false, IsBoss = false, Flavor = "柔和粉光在深海漂浮，口感脆爽清凉，小心轻蛰。"
            },
            new FishDef
            {
                Id = "lionfish", Name = "黄金狮鱼", SpriteName = "fish_lion",
                DishName = "金鳞狮鱼薄造", DishSprite = "dish_lion",
                Zone = DepthZone.MidReef, MinDepth = 36f, MaxDepth = 88f,
                MaxHp = 42, WeightKg = 2.8f, BasePrice = 72, Speed = 2.3f, VisualRadius = 0.78f,
                Aggressive = true, IsBoss = false, Flavor = "背鳍如金羽舒展的领地鱼王，处理毒刺后堪称极品。"
            },
            new FishDef
            {
                Id = "tuna", Name = "蓝鳍金枪鱼", SpriteName = "fish_tuna",
                DishName = "极上大腹金枪鱼", DishSprite = "dish_sashimi",
                Zone = DepthZone.MidReef, MinDepth = 42f, MaxDepth = 105f,
                MaxHp = 68, WeightKg = 5.4f, BasePrice = 108, Speed = 3.6f, VisualRadius = 1.05f,
                Aggressive = false, IsBoss = false, Flavor = "深海疾驰的银蓝鱼雷！肥美油脂入口即化，食堂镇店之宝。"
            },
            new FishDef
            {
                Id = "eel", Name = "深海电鳗", SpriteName = "fish_eel",
                DishName = "炭火蒲烧电鳗", DishSprite = "dish_eel",
                Zone = DepthZone.MidReef, MinDepth = 58f, MaxDepth = 128f,
                MaxHp = 58, WeightKg = 3.8f, BasePrice = 98, Speed = 2.8f, VisualRadius = 0.92f,
                Aggressive = true, IsBoss = false, Flavor = "盘踞幽暗海崖的雷电猎手，炭火刷酱后焦香爆汁。"
            },
            new FishDef
            {
                Id = "reefshark", Name = "暗礁鲨", SpriteName = "fish_reefshark",
                DishName = "秘制礁鲨鱼翅碗", DishSprite = "dish_reefshark",
                Zone = DepthZone.Abyss, MinDepth = 72f, MaxDepth = 142f,
                MaxHp = 110, WeightKg = 8.2f, BasePrice = 165, Speed = 3.5f, VisualRadius = 1.32f,
                Aggressive = true, IsBoss = false, Flavor = "凶猛迅捷的深海猎手，发红光冲刺前务必闪避反击！"
            },
            new FishDef
            {
                Id = "boss_shark", Name = "巨齿白鲨·铁颚", SpriteName = "fish_boss_shark",
                DishName = "传说白鲨皇刺身船", DishSprite = "dish_bossshark",
                Zone = DepthZone.Abyss, MinDepth = 108f, MaxDepth = 144f,
                MaxHp = 240, WeightKg = 12.0f, BasePrice = 360, Speed = 3.8f, VisualRadius = 1.85f,
                Aggressive = true, IsBoss = true, Flavor = "称霸百米深海沉船海沟的传说巨兽！击败它今晚寿司屋必爆热搜。"
            }
        };

        public static readonly DivePerkDef[] DivePerks =
        {
            new DivePerkDef { Id = "lightning", Name = "雷电麻痹叉", Desc = "鱼叉伤害 +45% 且命中减速麻痹 1.2 秒", Tag = "输出质变" },
            new DivePerkDef { Id = "twin_bolt", Name = "双发连射叉", Desc = "每次发射追加 1 枚追踪副叉，极速收割鱼群", Tag = "群捕神技" },
            new DivePerkDef { Id = "turbo_fin", Name = "涡轮喷射脚蹼", Desc = "游速 +30%，冲刺耐力恢复翻倍，轻松遛鲨鱼", Tag = "机动保命" },
            new DivePerkDef { Id = "sonar_gold", Name = "深海声纳印记", Desc = "捕获全员必定三星品质且额外掉落深海珍珠金币", Tag = "暴富词条" },
            new DivePerkDef { Id = "o2_boost", Name = "浓缩深海氧瓶", Desc = "立即恢复 50% 氧气且氧气消耗降低 25%", Tag = "续航神装" },
            new DivePerkDef { Id = "iron_shield", Name = "合金防鲨护甲", Desc = "受到鲨鱼/电鳗撞击伤害减半并自动弹开敌人", Tag = "克制Boss" }
        };

        public static FishDef FindFish(string id)
        {
            for (int i = 0; i < FishCatalog.Length; i++)
                if (FishCatalog[i].Id == id) return FishCatalog[i];
            return FishCatalog[0];
        }

        public static string GetSecondaryWeaponName(SecondaryWeaponKind kind)
        {
            switch (kind)
            {
                case SecondaryWeaponKind.TranqRifle: return "催眠麻醉枪";
                case SecondaryWeaponKind.NetGun: return "钢丝捕鱼网";
                case SecondaryWeaponKind.ShockHarpoon: return "高压雷电枪";
                default: return "未拾取副武";
            }
        }

        public static string GetSecondaryWeaponShort(SecondaryWeaponKind kind)
        {
            switch (kind)
            {
                case SecondaryWeaponKind.TranqRifle: return "麻醉枪";
                case SecondaryWeaponKind.NetGun: return "钢网枪";
                case SecondaryWeaponKind.ShockHarpoon: return "雷电枪";
                default: return "副武器";
            }
        }

        public static string GetSecondaryWeaponDesc(SecondaryWeaponKind kind)
        {
            switch (kind)
            {
                case SecondaryWeaponKind.NetGun: return "广域撒网活捉多鱼，必出双份三星刺身";
                case SecondaryWeaponKind.TranqRifle: return "远距催眠大鱼，游近三星活捉双倍肉份";
                case SecondaryWeaponKind.ShockHarpoon: return "高压电弧贯穿鲨鱼与霸主，伤害翻倍";
                default: return "";
            }
        }

        public static int GetWeaponCraftCost(SecondaryWeaponKind kind)
        {
            switch (kind)
            {
                case SecondaryWeaponKind.NetGun: return 240;
                case SecondaryWeaponKind.TranqRifle: return 360;
                case SecondaryWeaponKind.ShockHarpoon: return 540;
                default: return 0;
            }
        }

        public static int GetSecondaryWeaponMaxAmmo(SecondaryWeaponKind kind)
        {
            switch (kind)
            {
                case SecondaryWeaponKind.TranqRifle: return 5;
                case SecondaryWeaponKind.NetGun: return 4;
                case SecondaryWeaponKind.ShockHarpoon: return 6;
                default: return 0;
            }
        }

        public static float GetMaxOxygen(int lv) => 95f + (Math.Max(1, lv) - 1) * 38f;
        public static float GetSafeDepth(int lv) => lv <= 1 ? 52f : lv == 2 ? 85f : lv == 3 ? 118f : 155f + (lv - 4) * 20f;
        public static float GetMaxCargoKg(int lv) => 14f + (Math.Max(1, lv) - 1) * 8.5f;
        public static int GetHarpoonDamage(int lv) => 22 + (Math.Max(1, lv) - 1) * 14;
        public static int GetKnifeDamage(int lv) => 16 + (Math.Max(1, lv) - 1) * 6;

        public static int GetGearUpgradeCost(GearKind kind, int currentLv)
        {
            if (currentLv >= MaxGearLevel) return 0;
            int baseCost = kind == GearKind.DivingSuit ? 140 : kind == GearKind.Harpoon ? 120 : 100;
            return (int)Math.Round(baseCost * Math.Pow(2.55, currentLv - 1));
        }

        public static string GetGearTitle(GearKind kind)
        {
            switch (kind)
            {
                case GearKind.OxygenTank: return "深海氧气瓶";
                case GearKind.DivingSuit: return "抗压潜水服";
                case GearKind.CargoBox: return "防水鱼获箱";
                default: return "机械鱼叉枪";
            }
        }

        public static string GetGearStatText(GearKind kind, int lv)
        {
            switch (kind)
            {
                case GearKind.OxygenTank: return $"最大氧气 {GetMaxOxygen(lv):F0} O2";
                case GearKind.DivingSuit: return $"安全水深 {GetSafeDepth(lv):F0}m";
                case GearKind.CargoBox: return $"货箱上限 {GetMaxCargoKg(lv):F1}kg";
                default: return $"鱼叉威力 {GetHarpoonDamage(lv)}";
            }
        }

        public static int GetDishPrice(FishDef fish, int dishLevel)
        {
            int lv = Math.Max(1, Math.Min(MaxDishLevel, dishLevel));
            return (int)Math.Round(fish.BasePrice * (1.0 + (lv - 1) * 0.30));
        }

        public static int GetDishUpgradeCost(FishDef fish, int currentDishLv)
        {
            if (currentDishLv >= MaxDishLevel) return 0;
            return (int)Math.Round(fish.BasePrice * 2.9 * Math.Pow(2.15, currentDishLv - 1));
        }

        public const int VipWantedBonusGold = 120;
        public const int VipWantedBonusLikes = 30;

        public static string GetVipWantedFishId(int day, int suitLevel)
        {
            int d = Math.Max(1, day);
            if (d == 1) return "snapper";
            if (d == 2) return suitLevel >= 2 ? "tuna" : "snapper";
            if (d == 3) return suitLevel >= 2 ? "tuna" : "lionfish";
            if (d == 4) return suitLevel >= 3 ? "eel" : "tuna";
            int m = (d - 5) % 4;
            if (m == 0) return suitLevel >= 3 ? "reefshark" : "tuna";
            if (m == 1) return suitLevel >= 3 ? "boss_shark" : "eel";
            if (m == 2) return "tuna";
            return suitLevel >= 2 ? "lionfish" : "snapper";
        }

        public static int GetPermanentServerCost(int currentServers)
        {
            if (currentServers >= 2) return 0;
            // 首位 160 金兼职小学徒：第 1 晚结束即可雇佣，立刻释放擦桌+磨芥末减负爽点！
            return currentServers == 0 ? 160 : 880;
        }

        public static string GetPermanentServerTitle(int currentServers)
        {
            if (currentServers == 0) return "热心小学徒";
            if (currentServers == 1) return "金牌主堂帮手";
            return "满编明星服务团";
        }

        public static DepthZone GetDepthZone(float depth)
        {
            if (depth < 40f) return DepthZone.Shallow;
            if (depth < 90f) return DepthZone.MidReef;
            return DepthZone.Abyss;
        }

        public static string GetDepthZoneName(float depth)
        {
            switch (GetDepthZone(depth))
            {
                case DepthZone.Shallow: return "阳光浅海";
                case DepthZone.MidReef: return "珊瑚中层";
                default: return "深海遗迹";
            }
        }
    }
}
