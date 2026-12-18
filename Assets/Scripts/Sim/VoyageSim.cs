using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public enum VoyagePhase
    {
        Sailing = 0,
        DockShipyard = 1,
        SinkingRescue = 2,
        Extracted = 3,
        LostAtSea = 4,
    }

    public enum SeaEntityKind
    {
        MerchantSchooner = 0, // Sector 1: 武装微弱商船，最爽入门侧舷提款机
        GhostSloop = 1,       // Sector 1: 巡逻幽灵快船，带红色侧舷蓄力预警！
        TreasureWreck = 2,    // Sector 1-2: 浮金沉船残骸，轰碎爆出古董秘宝
        Piranha = 3,          // Sector 1: 浅海巡游虎鱼群
        GhostFrigate = 4,     // Sector 2: 重型幽灵护卫舰，双舷三炮齐射！
        TreasureGalleon = 5,  // Sector 2: 皇家重金宝船，必掉珍奇/大红秘箱！
        SawShark = 6,         // Sector 2: 锯齿狂鲨，直线冲锋带红线预警
        KrakenBoss = 7,       // Sector 3: 深渊巨妖王，触手红圈砸击 + 墨球环射，必爆传世大红王冠！
    }

    public enum SimEventKind
    {
        BroadsideFired = 0,   // 我方左/右舷齐射（Value = 炮弹数, Flag = true 右舷 / false 左舷）
        EnemyBroadside = 1,   // 敌舰侧舷开火
        CannonImpact = 2,     // 炮弹命中木船/海怪（Value = 伤害）
        WaterSplash = 3,      // 炮弹落水溅起水柱
        EntitySunk = 4,       // 敌船/海怪击沉（Label = 名称, Value = 掉落箱数）
        CratePicked = 5,      // 货舱吸入战利品箱（Value = 金币估值）
        RelicPicked = 6,      // 捕获稀有/传世大红秘宝（Label = 宝物名, Value = 估值）
        CrateUnloaded = 7,    // 返抵母港码头自动卸货变现（Value = 金币入账, X/Y = 船位）
        HullRepaired = 8,     // 母港泊位自动修满船甲
        LighthouseFunding = 9,// 向雾海灯塔注入金币（Value = 单次注入金额）
        LighthouseLit = 10,   // 灯塔点亮驱散迷雾解锁新海区！（Label = 海区名）
        BoatDamaged = 11,     // 战船受击（Value = 掉血）
        SonarPulse = 12,      // 重击声呐清弹震晕（Value = 命中数）
        UpgradedLive = 13,    // 海上船坞实时改装升级（Label = 升级名）
        BossSlain = 14,       // 斩杀深渊巨妖王！
        CargoFullWarn = 15,   // 货舱已满提示返港卸货
    }

    public struct SimEvent
    {
        public SimEventKind Kind;
        public float X;
        public float Y;
        public int Value;
        public string Label;
        public bool Flag;
    }

    public sealed class ArchipelagoIsland
    {
        public int Id;
        public float X;
        public float Y;
        public float CollisionRadius;
        public float VisualSize;
        public int SpriteVariant; // 0..3 -> island_archipelago_a..d
        public float RotationDeg;
        public int Sector; // 0 = Bay, 1..3
    }

    public sealed class FogLighthouse
    {
        public int Id;
        public int SectorToUnlock; // 1 = Sector 2, 2 = Sector 3
        public string Name;
        public string SectorName;
        public float X;
        public float Y;
        public float TriggerRadius;
        public int UnlockCost;
        public int FundedGold;
        public bool IsLit;
    }

    public sealed class SeaEntity
    {
        public int Id;
        public SeaEntityKind Kind;
        public int Sector;
        public float X;
        public float Y;
        public float HomeX;
        public float HomeY;
        public float HeadingDeg;
        public float Speed;
        public float Radius;
        public float VisualSize;
        public int Hp;
        public int MaxHp;
        public bool Alive;
        public bool IsBoss;
        public float StunTimer;
        public float HitFlashTimer;

        // 巡逻航线参数
        public float PatrolRadius;
        public float PatrolAngle;
        public float PatrolDir;

        // 敌舰侧舷红扇预警 / 鲨鱼红线冲锋 / 巨妖蓄力
        public bool HasBroadside;
        public float AttackCooldown;
        public float TelegraphTimer;
        public float TelegraphDuration;
        public bool TelegraphStarboard; // true = 右舷预警, false = 左舷预警
        public float BroadsideRange;
        public int CannonCount;
        public int CannonDamage;

        // 巨鲨冲锋专用
        public bool IsCharging;
        public float ChargeDirX;
        public float ChargeDirY;
        public float ChargeDashTimer;
    }

    public sealed class CannonballProjectile
    {
        public int Id;
        public bool IsEnemy;
        public float StartX;
        public float StartY;
        public float TargetX;
        public float TargetY;
        public float X;
        public float Y;
        public float Elapsed;
        public float Duration;
        public float ArcPeakHeight;
        public int Damage;
        public float SplashRadius;
        public bool Alive;
        public bool IsInkBall;

        public float Progress01 => Duration > 0.001f ? Math.Max(0f, Math.Min(1f, Elapsed / Duration)) : 1f;
        public float ArcHeight => (float)Math.Sin(Progress01 * Math.PI) * ArcPeakHeight;
    }

    public sealed class DangerRing
    {
        public int Id;
        public float X;
        public float Y;
        public float Radius;
        public float Elapsed;
        public float Duration;
        public int Damage;
        public bool Alive;
        public float Progress01 => Duration > 0.001f ? Math.Max(0f, Math.Min(1f, Elapsed / Duration)) : 1f;
    }

    public sealed class SeaLootCrate
    {
        public int Id;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public int GoldValue;
        public LootDef RelicDef; // 非 null 时为稀有/传世大红秘宝！
        public float BobPhase;
        public float Age;
        public bool Alive;
    }

    public sealed class CarriedCrate
    {
        public int GoldValue;
        public int Tier; // 0 = 银木箱, 1 = 黄金箱, 2 = 皇家大红箱
    }

    public sealed class CarriedRelic
    {
        public int InstanceId;
        public LootDef Def;
        public int EstimatedValue;
    }

    public sealed class AppraisalLine
    {
        public LootDef Def;
        public int FinalValue;
        public string TraitLabel;
        public bool IsNewCodex;
        public bool IsLockedChest;
        public bool ChestPriedOpen;
        public LootDef PriedLootDef;
    }

    public sealed class AppraisalReport
    {
        public readonly List<AppraisalLine> Lines = new List<AppraisalLine>();
        public int BaseSum;
        public int CombatBountyGold;
        public int SynergyBonusGold;
        public int EscapeBonusGold;
        public int WavesCleared;
        public float WavePayoutMultiplier = 1f;
        public int NewCodexCount;
        public int NewCodexBonusGold;
        public bool WasRescueExtracted;
        public bool DoubledByAd;

        public int SingleTotal => BaseSum + CombatBountyGold + SynergyBonusGold + EscapeBonusGold + NewCodexBonusGold;
        public int FinalPayout => DoubledByAd ? SingleTotal * 2 : SingleTotal;
    }

    /// <summary>
    /// 《暗潮摸金船》v8.0 【纯正《Pirate Raid 海盗掠夺》开放群岛侧舷海战 × 拟人厚重舵感 × 战利品飘箱返港自动叮叮卸货 × 雾海灯塔解锁】确定性核心仿真器。
    /// </summary>
    public sealed class VoyageSim
    {
        // 3200 x 3000 开放群岛自由海域（告别狭小浴缸与单调竖版打飞机！）
        public const float WorldMinX = -1520f;
        public const float WorldMaxX = 1520f;
        public const float WorldMinY = -1260f;
        public const float WorldMaxY = 1720f;

        // 南方安全母港与自动卸货码头
        public const float HomeWharfX = 0f;
        public const float HomeWharfY = -920f;
        public const float HomeWharfRadius = 220f;
        public const float HomeLighthouseX = -250f;
        public const float HomeLighthouseY = -990f;
        public const float HomeShipyardBuoyX = 250f;
        public const float HomeShipyardBuoyY = -960f;

        public const float BoatStartX = 0f;
        public const float BoatStartY = -660f;
        public const float BoatRadius = 42f;

        // 侧舷扇形射界几何（与 fx_broadside_arc.png ±31 度像素级严丝合缝对齐！）
        public const float BroadsideHalfAngleDeg = 31f;
        public const float ShipAccel = 560f;
        public const float ShipCoastDrag = 400f;

        public readonly PlayerProgress Progress;
        public readonly SeaZoneDef Zone;
        public VoyagePhase Phase { get; private set; } = VoyagePhase.Sailing;

        // 战船运动学状态（拟人厚重帆船舵感：上限 235..347 px/s，角速度 215..287 deg/s，绝不瞬移！）
        public float BoatX { get; private set; } = BoatStartX;
        public float BoatY { get; private set; } = BoatStartY;
        public float BoatHeadingDeg { get; private set; } = 90f; // 90 deg = 正北 (+Y)
        public float BoatSpeed { get; private set; }
        public float BoatVx { get; private set; }
        public float BoatVy { get; private set; }
        public float BoatVelX => BoatVx;
        public float BoatVelY => BoatVy;

        public float RudderInputX { get; private set; }
        public float RudderInputY { get; private set; }
        public bool RudderActive { get; private set; }

        // 船体耐久与侧舷武装实时属性（局内改装立即可见！）
        public int HullHp { get; private set; }
        public int MaxHullHp => GameDefs.GetShipMaxHp(Progress.HullLevel);
        public float CruiseSpeed => GameDefs.GetShipCruiseSpeed(Progress.EngineLevel);
        public float TurnRateDeg => GameDefs.GetShipTurnRateDeg(Progress.EngineLevel);
        public int BroadsideCannons => GameDefs.GetBroadsideCannonCount(Progress.WinchLevel);
        public int BroadsideDamage => GameDefs.GetBroadsideDamage(Progress.WinchLevel);
        public float BroadsideRange => GameDefs.GetBroadsideRange(Progress.WinchLevel);
        public float BroadsideReloadDuration => GameDefs.GetBroadsideReload(Progress.WinchLevel);
        public int CargoCap => GameDefs.GetCargoCrateCap(Progress.CargoLevel);

        public float PortReloadTimer { get; private set; }
        public float StarboardReloadTimer { get; private set; }
        public bool PortHasTarget { get; private set; }
        public bool StarboardHasTarget { get; private set; }
        public float PortFlashTimer { get; private set; }
        public float StarboardFlashTimer { get; private set; }

        public float InvulnTimer { get; private set; }
        public float HitFlashTimer { get; private set; }
        public float SonarCooldownTimer { get; private set; }
        public float SonarCooldownMax => GameDefs.GetSonarCooldown(Progress.SonarLevel);
        public float SonarRingVisualTimer { get; private set; }

        // 货舱与卸货统计
        public readonly List<CarriedCrate> CarriedCrates = new List<CarriedCrate>();
        public readonly List<CarriedRelic> CarriedRelics = new List<CarriedRelic>();
        public List<CarriedRelic> CarriedTreasures => CarriedRelics; // 兼容旧访问器
        public int CargoCount => CarriedCrates.Count;
        public bool IsInHomeWharf { get; private set; }
        public bool IsNearShipyardBuoy { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public int SessionGoldEarned { get; private set; }
        public int CombatBountyGold { get; private set; }
        public int MonstersKilled { get; private set; }
        public int BossesKilled { get; private set; }
        public bool WasRescueExtracted { get; private set; }
        public int CurrentSector { get; private set; } = 1; // 1, 2, 3
        public float StormIntensity { get; private set; }
        public float BiomeDepth01 { get; private set; }

        // 开放海域世界集合
        public readonly List<ArchipelagoIsland> Islands = new List<ArchipelagoIsland>();
        public readonly List<FogLighthouse> Lighthouses = new List<FogLighthouse>();
        public readonly List<SeaEntity> Entities = new List<SeaEntity>();
        public readonly List<CannonballProjectile> Cannonballs = new List<CannonballProjectile>();
        public readonly List<DangerRing> DangerRings = new List<DangerRing>();
        public readonly List<SeaLootCrate> LootCrates = new List<SeaLootCrate>();
        public readonly List<SimEvent> FrameEvents = new List<SimEvent>();

        readonly Random _rng;
        int _nextId = 1;
        float _unloadTickTimer;
        float _repairAcc;
        float _fundTickTimer;
        float _ecosystemTimer;
        float _krakenRespawnTimer;
        float _cargoFullWarnCd;
        float _fogBarrierWarnCd;
        public string ActiveGuideBanner { get; private set; } = "";
        public float GuideBannerTimer { get; private set; }

        public VoyageSim(PlayerProgress progress, int seed = 0)
        {
            Progress = progress ?? new PlayerProgress();
            Progress.MigrateIfNeeded();
            Zone = GameDefs.GetZone(Progress.SelectedZoneIndex);
            _rng = seed != 0 ? new Random(seed) : new Random(Environment.TickCount ^ 0x51A73);

            HullHp = MaxHullHp;
            BuildArchipelagoWorld();
            SeedOpeningEntities();
            SetBanner("拖动舵盘起航 · 用左右侧舷炮轰沉商船与幽灵舰！", 4.5f);
        }

        void BuildArchipelagoWorld()
        {
            Islands.Clear();
            Lighthouses.Clear();

            // 宽阔航道群岛布局（任意两岛通道 >= 520px，绝不卡船！）
            AddIsland(-720f, -960f, 145f, 340f, 0, 12f, 0);
            AddIsland(720f, -940f, 150f, 350f, 1, -18f, 0);

            AddIsland(-780f, -340f, 130f, 310f, 2, 24f, 1);
            AddIsland(800f, -240f, 135f, 320f, 3, -32f, 1);
            AddIsland(-560f, 130f, 110f, 265f, 0, 44f, 1);
            AddIsland(580f, 150f, 115f, 275f, 1, -26f, 1);

            AddIsland(-920f, 580f, 145f, 345f, 2, -15f, 2);
            AddIsland(920f, 620f, 140f, 335f, 3, 35f, 2);
            AddIsland(-520f, 900f, 110f, 260f, 1, 18f, 2);
            AddIsland(540f, 920f, 110f, 260f, 0, -40f, 2);

            AddIsland(-980f, 1360f, 155f, 365f, 3, 28f, 3);
            AddIsland(980f, 1380f, 155f, 365f, 2, -22f, 3);

            // 两座海上雾域灯塔：向灯塔圈注入金币当场点亮驱雾解锁新海区！
            bool s2Lit = Progress.UnlockedZoneMax >= 1;
            bool s3Lit = Progress.UnlockedZoneMax >= 2;
            Lighthouses.Add(new FogLighthouse
            {
                Id = _nextId++,
                SectorToUnlock = 1,
                Name = "迷雾北灯塔",
                SectorName = "沉船海峡",
                X = 0f,
                Y = 240f,
                TriggerRadius = 195f,
                UnlockCost = 1500,
                FundedGold = s2Lit ? 1500 : 0,
                IsLit = s2Lit,
            });
            Lighthouses.Add(new FogLighthouse
            {
                Id = _nextId++,
                SectorToUnlock = 2,
                Name = "风暴深渊灯塔",
                SectorName = "克苏鲁风暴渊",
                X = 0f,
                Y = 1040f,
                TriggerRadius = 195f,
                UnlockCost = 5000,
                FundedGold = s3Lit ? 5000 : 0,
                IsLit = s3Lit,
            });
        }

        void AddIsland(float x, float y, float colR, float visSize, int variant, float rot, int sector)
        {
            Islands.Add(new ArchipelagoIsland
            {
                Id = _nextId++,
                X = x,
                Y = y,
                CollisionRadius = colR,
                VisualSize = visSize,
                SpriteVariant = variant,
                RotationDeg = rot,
                Sector = sector,
            });
        }

        void SeedOpeningEntities()
        {
            Entities.Clear();
            // 开局 3 秒一抬头就看到诱人商船与金光沉船，侧舷扫过立即 BOOM 爆箱！
            SpawnEntity(SeaEntityKind.MerchantSchooner, 1, 210f, -340f);
            SpawnEntity(SeaEntityKind.TreasureWreck, 1, -240f, -290f);
            SpawnEntity(SeaEntityKind.MerchantSchooner, 1, -360f, -60f);
            SpawnEntity(SeaEntityKind.GhostSloop, 1, 310f, -20f);
            SpawnEntity(SeaEntityKind.GhostSloop, 1, -180f, 110f);
            SpawnEntity(SeaEntityKind.Piranha, 1, 80f, -150f);
            SpawnEntity(SeaEntityKind.Piranha, 1, 430f, -380f);
            SpawnEntity(SeaEntityKind.TreasureWreck, 1, 480f, 20f);

            if (IsSectorUnlocked(2)) SeedSector2();
            if (IsSectorUnlocked(3)) SeedSector3();
        }

        void SeedSector2()
        {
            SpawnEntity(SeaEntityKind.GhostFrigate, 2, -260f, 520f);
            SpawnEntity(SeaEntityKind.GhostFrigate, 2, 290f, 660f);
            SpawnEntity(SeaEntityKind.TreasureGalleon, 2, 0f, 760f);
            SpawnEntity(SeaEntityKind.SawShark, 2, -420f, 440f);
            SpawnEntity(SeaEntityKind.SawShark, 2, 420f, 480f);
            SpawnEntity(SeaEntityKind.TreasureWreck, 2, -160f, 840f);
        }

        void SeedSector3()
        {
            SpawnEntity(SeaEntityKind.KrakenBoss, 3, 0f, 1400f);
            SpawnEntity(SeaEntityKind.GhostFrigate, 3, -380f, 1260f);
            SpawnEntity(SeaEntityKind.SawShark, 3, 390f, 1280f);
        }

        public bool IsSectorUnlocked(int sectorNumber)
        {
            if (sectorNumber <= 1) return true;
            if (sectorNumber == 2) return Lighthouses.Count > 0 && Lighthouses[0].IsLit;
            return Lighthouses.Count > 1 && Lighthouses[1].IsLit;
        }

        public SeaEntity SpawnEntity(SeaEntityKind kind, int sector, float x, float y)
        {
            var e = new SeaEntity
            {
                Id = _nextId++,
                Kind = kind,
                Sector = sector,
                X = x,
                Y = y,
                HomeX = x,
                HomeY = y,
                HeadingDeg = (float)(_rng.NextDouble() * 360.0),
                PatrolAngle = (float)(_rng.NextDouble() * Math.PI * 2.0),
                PatrolDir = _rng.NextDouble() < 0.5 ? 1f : -1f,
                Alive = true,
            };

            switch (kind)
            {
                case SeaEntityKind.MerchantSchooner:
                    e.MaxHp = 58;
                    e.Speed = 62f;
                    e.Radius = 46f;
                    e.VisualSize = 152f;
                    e.PatrolRadius = 180f;
                    e.HasBroadside = false;
                    break;
                case SeaEntityKind.GhostSloop:
                    e.MaxHp = 96;
                    e.Speed = 88f;
                    e.Radius = 48f;
                    e.VisualSize = 166f;
                    e.PatrolRadius = 220f;
                    e.HasBroadside = true;
                    e.BroadsideRange = 300f;
                    e.CannonCount = 2;
                    e.CannonDamage = 14;
                    e.AttackCooldown = 1.6f;
                    break;
                case SeaEntityKind.TreasureWreck:
                    e.MaxHp = 72;
                    e.Speed = 0f;
                    e.Radius = 50f;
                    e.VisualSize = 172f;
                    e.HeadingDeg = 90f;
                    break;
                case SeaEntityKind.Piranha:
                    e.MaxHp = 44;
                    e.Speed = 128f;
                    e.Radius = 34f;
                    e.VisualSize = 104f;
                    e.PatrolRadius = 160f;
                    e.CannonDamage = 10;
                    break;
                case SeaEntityKind.GhostFrigate:
                    e.MaxHp = 225;
                    e.Speed = 96f;
                    e.Radius = 56f;
                    e.VisualSize = 196f;
                    e.PatrolRadius = 250f;
                    e.HasBroadside = true;
                    e.BroadsideRange = 340f;
                    e.CannonCount = 3;
                    e.CannonDamage = 22;
                    e.AttackCooldown = 1.5f;
                    break;
                case SeaEntityKind.TreasureGalleon:
                    e.MaxHp = 290;
                    e.Speed = 74f;
                    e.Radius = 60f;
                    e.VisualSize = 210f;
                    e.PatrolRadius = 240f;
                    e.HasBroadside = true;
                    e.BroadsideRange = 310f;
                    e.CannonCount = 2;
                    e.CannonDamage = 18;
                    e.AttackCooldown = 2.0f;
                    break;
                case SeaEntityKind.SawShark:
                    e.MaxHp = 155;
                    e.Speed = 138f;
                    e.Radius = 44f;
                    e.VisualSize = 156f;
                    e.PatrolRadius = 210f;
                    e.AttackCooldown = 2.4f;
                    e.CannonDamage = 24;
                    break;
                case SeaEntityKind.KrakenBoss:
                    e.MaxHp = 1080;
                    e.Speed = 58f;
                    e.Radius = 86f;
                    e.VisualSize = 285f;
                    e.PatrolRadius = 150f;
                    e.IsBoss = true;
                    e.AttackCooldown = 1.8f;
                    e.CannonDamage = 28;
                    break;
            }
            e.Hp = e.MaxHp;
            Entities.Add(e);
            return e;
        }

        public void SetBanner(string msg, float duration = 3.0f)
        {
            ActiveGuideBanner = msg ?? "";
            GuideBannerTimer = duration;
        }

        /// <summary>设置虚拟舵盘摇杆输入（归一化 [-1..1]，带 12% 死区，彻底杜绝瞬移飞船！）。</summary>
        public void SetRudderInput(float x, float y)
        {
            float mag = (float)Math.Sqrt(x * x + y * y);
            if (mag < 0.12f)
            {
                RudderInputX = 0f;
                RudderInputY = 0f;
                RudderActive = false;
                return;
            }
            if (mag > 1f)
            {
                x /= mag;
                y /= mag;
            }
            RudderInputX = x;
            RudderInputY = y;
            RudderActive = true;
        }

        public void SetPhaseModal(VoyagePhase modal)
        {
            if (modal == VoyagePhase.DockShipyard || modal == VoyagePhase.Sailing)
                Phase = modal;
        }

        public bool TryPurchaseShipUpgrade(ShipUpgradeType type, out int spent, out int newLevel)
        {
            int hpBeforeMax = MaxHullHp;
            if (!Progress.TryBuyUpgrade(type, out spent, out newLevel))
                return false;

            if (type == ShipUpgradeType.Hull)
            {
                int delta = MaxHullHp - hpBeforeMax;
                HullHp = Math.Min(MaxHullHp, HullHp + Math.Max(20, delta));
            }
            FrameEvents.Add(new SimEvent
            {
                Kind = SimEventKind.UpgradedLive,
                X = BoatX,
                Y = BoatY,
                Value = newLevel,
                Label = $"{GameDefs.GetUpgradeTitle(type)} Lv.{newLevel}",
            });
            return true;
        }

        public bool TryTriggerSonarPulse(out int hitCount, out int clearedProjectiles)
        {
            hitCount = 0;
            clearedProjectiles = 0;
            if (Phase != VoyagePhase.Sailing || SonarCooldownTimer > 0f) return false;

            SonarCooldownTimer = SonarCooldownMax;
            SonarRingVisualTimer = 0.72f;
            float rad = GameDefs.GetSonarRevealRadius(Progress.SonarLevel);
            int dmg = GameDefs.GetSonarDamage(Progress.SonarLevel);
            float stun = GameDefs.GetSonarStunDuration(Progress.SonarLevel);

            for (int i = Cannonballs.Count - 1; i >= 0; i--)
            {
                var c = Cannonballs[i];
                if (c.Alive && c.IsEnemy && Dist(c.X, c.Y, BoatX, BoatY) <= rad)
                {
                    c.Alive = false;
                    clearedProjectiles++;
                }
            }
            for (int i = 0; i < Entities.Count; i++)
            {
                var e = Entities[i];
                if (!e.Alive) continue;
                if (Dist(e.X, e.Y, BoatX, BoatY) <= rad + e.Radius)
                {
                    e.StunTimer = Math.Max(e.StunTimer, e.IsBoss ? stun * 0.45f : stun);
                    e.TelegraphTimer = 0f;
                    e.IsCharging = false;
                    DamageEntity(e, dmg);
                    hitCount++;
                }
            }
            FrameEvents.Add(new SimEvent { Kind = SimEventKind.SonarPulse, X = BoatX, Y = BoatY, Value = hitCount });
            return true;
        }

        public bool ApplyAdRescueRevive()
        {
            if (Phase != VoyagePhase.SinkingRescue) return false;
            HullHp = MaxHullHp;
            InvulnTimer = 2.6f;
            BoatX = HomeWharfX;
            BoatY = BoatStartY;
            BoatHeadingDeg = 90f;
            BoatSpeed = 0f;
            Cannonballs.Clear();
            DangerRings.Clear();
            Phase = VoyagePhase.Sailing;
            SetBanner("船体紧急抢修完毕 · 满载宝物安然无恙！", 3.2f);
            return true;
        }

        public void ConfirmAbandonAtSea()
        {
            if (Phase != VoyagePhase.SinkingRescue) return;
            CarriedCrates.Clear();
            CarriedRelics.Clear();
            Phase = VoyagePhase.LostAtSea;
        }

        public void ForceExtractForTest()
        {
            Phase = VoyagePhase.Extracted;
        }

        public bool Step(float dt, out bool endedExtracted, out bool endedLost)
        {
            endedExtracted = false;
            endedLost = false;
            FrameEvents.Clear();

            if (dt <= 0f) return false;
            dt = Math.Min(dt, 0.06f);
            if (Phase != VoyagePhase.Sailing) return false;

            ElapsedSeconds += dt;
            if (InvulnTimer > 0f) InvulnTimer = Math.Max(0f, InvulnTimer - dt);
            if (HitFlashTimer > 0f) HitFlashTimer = Math.Max(0f, HitFlashTimer - dt);
            if (SonarCooldownTimer > 0f) SonarCooldownTimer = Math.Max(0f, SonarCooldownTimer - dt);
            if (SonarRingVisualTimer > 0f) SonarRingVisualTimer = Math.Max(0f, SonarRingVisualTimer - dt);
            if (PortReloadTimer > 0f) PortReloadTimer = Math.Max(0f, PortReloadTimer - dt);
            if (StarboardReloadTimer > 0f) StarboardReloadTimer = Math.Max(0f, StarboardReloadTimer - dt);
            if (PortFlashTimer > 0f) PortFlashTimer = Math.Max(0f, PortFlashTimer - dt);
            if (StarboardFlashTimer > 0f) StarboardFlashTimer = Math.Max(0f, StarboardFlashTimer - dt);
            if (GuideBannerTimer > 0f) GuideBannerTimer = Math.Max(0f, GuideBannerTimer - dt);
            if (_cargoFullWarnCd > 0f) _cargoFullWarnCd = Math.Max(0f, _cargoFullWarnCd - dt);
            if (_fogBarrierWarnCd > 0f) _fogBarrierWarnCd = Math.Max(0f, _fogBarrierWarnCd - dt);

            UpdateBoatKinematics(dt);
            UpdateSectorAndAtmosphere();
            UpdateHomeWharfAndLighthouses(dt);
            UpdatePlayerBroadsides();
            UpdateEntities(dt);
            UpdateCannonballs(dt);
            UpdateDangerRings(dt);
            UpdateLootCrates(dt);
            MaintainSeaEcosystem(dt);

            if (Phase == VoyagePhase.Extracted) endedExtracted = true;
            if (Phase == VoyagePhase.LostAtSea) endedLost = true;
            return true;
        }

        void UpdateBoatKinematics(float dt)
        {
            float maxSpd = CruiseSpeed;
            if (RudderActive)
            {
                float mag = (float)Math.Sqrt(RudderInputX * RudderInputX + RudderInputY * RudderInputY);
                float targetDeg = (float)(Math.Atan2(RudderInputY, RudderInputX) * 180.0 / Math.PI);
                float deltaAng = DeltaAngleDeg(BoatHeadingDeg, targetDeg);
                float maxTurn = TurnRateDeg * dt;
                if (Math.Abs(deltaAng) <= maxTurn) BoatHeadingDeg = targetDeg;
                else BoatHeadingDeg += Math.Sign(deltaAng) * maxTurn;
                BoatHeadingDeg = WrapAngle360(BoatHeadingDeg);

                // 转大弯时略微收油门，转向更稳不漂移！
                float alignFactor = 0.68f + 0.32f * Math.Max(0f, (float)Math.Cos(deltaAng * Math.PI / 180.0));
                float desiredSpd = maxSpd * Math.Min(1f, mag) * alignFactor;
                if (BoatSpeed < desiredSpd) BoatSpeed = Math.Min(desiredSpd, BoatSpeed + ShipAccel * dt);
                else BoatSpeed = Math.Max(desiredSpd, BoatSpeed - ShipCoastDrag * dt);
            }
            else
            {
                BoatSpeed = Math.Max(0f, BoatSpeed - ShipCoastDrag * dt);
            }

            // 硬上限保底，绝不超速瞬移！
            BoatSpeed = Math.Min(maxSpd, BoatSpeed);
            double rad = BoatHeadingDeg * Math.PI / 180.0;
            BoatVx = (float)Math.Cos(rad) * BoatSpeed;
            BoatVy = (float)Math.Sin(rad) * BoatSpeed;

            BoatX += BoatVx * dt;
            BoatY += BoatVy * dt;

            // 未点亮雾海灯塔时的平滑浓雾航道边界（提示玩家注金点亮灯塔！）
            float northLimit = WorldMaxY - 70f;
            if (!IsSectorUnlocked(2)) northLimit = 285f;
            else if (!IsSectorUnlocked(3)) northLimit = 1085f;

            if (BoatY > northLimit)
            {
                BoatY = northLimit;
                if (_fogBarrierWarnCd <= 0f)
                {
                    var lh = !IsSectorUnlocked(2) ? Lighthouses[0] : Lighthouses[1];
                    SetBanner($"前方浓雾封锁！向【{lh.Name}】注金 ¥{lh.UnlockCost - lh.FundedGold:N0} 驱雾！", 2.8f);
                    _fogBarrierWarnCd = 3.2f;
                }
            }

            BoatX = Clamp(BoatX, WorldMinX + 70f, WorldMaxX - 70f);
            BoatY = Clamp(BoatY, WorldMinY + 70f, WorldMaxY - 70f);

            // 群岛顺滑切线滑移碰撞（永不卡死！）
            for (int i = 0; i < Islands.Count; i++)
            {
                var isl = Islands[i];
                float dx = BoatX - isl.X;
                float dy = BoatY - isl.Y;
                float minD = isl.CollisionRadius + BoatRadius;
                float d2 = dx * dx + dy * dy;
                if (d2 < minD * minD)
                {
                    float d = (float)Math.Sqrt(Math.Max(0.01f, d2));
                    float nx = dx / d;
                    float ny = dy / d;
                    BoatX = isl.X + nx * minD;
                    BoatY = isl.Y + ny * minD;
                }
            }

            // 灯塔实体灯塔柱防穿模
            float ldx = BoatX - HomeLighthouseX;
            float ldy = BoatY - HomeLighthouseY;
            float lMin = 56f + BoatRadius;
            if (ldx * ldx + ldy * ldy < lMin * lMin)
            {
                float d = (float)Math.Sqrt(Math.Max(0.01f, ldx * ldx + ldy * ldy));
                BoatX = HomeLighthouseX + (ldx / d) * lMin;
                BoatY = HomeLighthouseY + (ldy / d) * lMin;
            }
        }

        void UpdateSectorAndAtmosphere()
        {
            if (BoatY >= 1060f) CurrentSector = 3;
            else if (BoatY >= 260f) CurrentSector = 2;
            else CurrentSector = 1;

            BiomeDepth01 = Clamp((BoatY - (-760f)) / (1360f - (-760f)), 0f, 1f);
            float targetStorm = CurrentSector == 1 ? 0.08f : (CurrentSector == 2 ? 0.46f : 0.92f);
            StormIntensity = StormIntensity + (targetStorm - StormIntensity) * 0.08f;
        }

        void UpdateHomeWharfAndLighthouses(float dt)
        {
            float dWharf = Dist(BoatX, BoatY, HomeWharfX, HomeWharfY);
            IsInHomeWharf = dWharf <= HomeWharfRadius;
            IsNearShipyardBuoy = Dist(BoatX, BoatY, HomeShipyardBuoyX, HomeShipyardBuoyY) <= 185f;

            if (IsInHomeWharf)
            {
                // 1) 自动快修船甲
                if (HullHp < MaxHullHp)
                {
                    _repairAcc += 65f * dt;
                    if (_repairAcc >= 1f)
                    {
                        int add = (int)_repairAcc;
                        _repairAcc -= add;
                        HullHp = Math.Min(MaxHullHp, HullHp + add);
                        if (HullHp >= MaxHullHp)
                            FrameEvents.Add(new SimEvent { Kind = SimEventKind.HullRepaired, X = BoatX, Y = BoatY, Value = MaxHullHp });
                    }
                }

                // 2) 经典《海盗掠夺》泊港自动逐箱飞卸变现（叮-叮-叮！）
                if (CarriedCrates.Count > 0)
                {
                    _unloadTickTimer -= dt;
                    if (_unloadTickTimer <= 0f)
                    {
                        _unloadTickTimer = 0.085f;
                        int last = CarriedCrates.Count - 1;
                        var crate = CarriedCrates[last];
                        CarriedCrates.RemoveAt(last);
                        Progress.Gold += crate.GoldValue;
                        Progress.TotalGoldEarned += crate.GoldValue;
                        SessionGoldEarned += crate.GoldValue;
                        if (SessionGoldEarned > Progress.BestSingleHaul)
                            Progress.BestSingleHaul = SessionGoldEarned;

                        FrameEvents.Add(new SimEvent
                        {
                            Kind = SimEventKind.CrateUnloaded,
                            X = BoatX,
                            Y = BoatY,
                            Value = crate.GoldValue,
                            Flag = crate.Tier >= 1,
                        });
                    }
                }
            }
            else
            {
                _unloadTickTimer = 0f;
            }

            // 3) 雾海灯塔靠近自动注金点亮解锁新海区！
            for (int i = 0; i < Lighthouses.Count; i++)
            {
                var lh = Lighthouses[i];
                if (lh.IsLit) continue;
                if (lh.SectorToUnlock == 2 && !IsSectorUnlocked(2)) continue;

                float d = Dist(BoatX, BoatY, lh.X, lh.Y);
                if (d <= lh.TriggerRadius && Progress.Gold > 0)
                {
                    _fundTickTimer -= dt;
                    if (_fundTickTimer <= 0f)
                    {
                        _fundTickTimer = 0.065f;
                        int remain = lh.UnlockCost - lh.FundedGold;
                        int stepGold = Math.Min(remain, Math.Min(Progress.Gold, Math.Max(50, lh.UnlockCost / 22)));
                        if (stepGold > 0)
                        {
                            Progress.Gold -= stepGold;
                            lh.FundedGold += stepGold;
                            FrameEvents.Add(new SimEvent
                            {
                                Kind = SimEventKind.LighthouseFunding,
                                X = lh.X,
                                Y = lh.Y,
                                Value = stepGold,
                            });

                            if (lh.FundedGold >= lh.UnlockCost)
                            {
                                lh.IsLit = true;
                                if (Progress.UnlockedZoneMax < lh.SectorToUnlock)
                                    Progress.UnlockedZoneMax = lh.SectorToUnlock;
                                if (lh.SectorToUnlock == 1) SeedSector2();
                                else if (lh.SectorToUnlock == 2) SeedSector3();

                                SetBanner($"灯塔点亮！迷雾退散 · 解锁【{lh.SectorName}】！", 4.2f);
                                FrameEvents.Add(new SimEvent
                                {
                                    Kind = SimEventKind.LighthouseLit,
                                    X = lh.X,
                                    Y = lh.Y,
                                    Value = lh.SectorToUnlock,
                                    Label = lh.SectorName,
                                });
                            }
                        }
                    }
                }
            }
        }

        void UpdatePlayerBroadsides()
        {
            float range = BroadsideRange;
            float portAngle = WrapAngle360(BoatHeadingDeg + 90f);
            float starboardAngle = WrapAngle360(BoatHeadingDeg - 90f);

            SeaEntity portTarget = FindBestBroadsideTarget(BoatX, BoatY, portAngle, range, BroadsideHalfAngleDeg);
            SeaEntity starboardTarget = FindBestBroadsideTarget(BoatX, BoatY, starboardAngle, range, BroadsideHalfAngleDeg);

            PortHasTarget = portTarget != null;
            StarboardHasTarget = starboardTarget != null;

            if (portTarget != null && PortReloadTimer <= 0f)
            {
                FirePlayerBroadside(portTarget, isStarboard: false);
                PortReloadTimer = BroadsideReloadDuration;
                PortFlashTimer = 0.22f;
            }
            if (starboardTarget != null && StarboardReloadTimer <= 0f)
            {
                FirePlayerBroadside(starboardTarget, isStarboard: true);
                StarboardReloadTimer = BroadsideReloadDuration;
                StarboardFlashTimer = 0.22f;
            }
        }

        public bool IsPointInBroadsideArc(float originX, float originY, float arcCenterDeg, float range, float halfAngleDeg, float targetX, float targetY, float targetRadius)
        {
            float dx = targetX - originX;
            float dy = targetY - originY;
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d > range + targetRadius || d < 18f) return false;
            float angTo = (float)(Math.Atan2(dy, dx) * 180.0 / Math.PI);
            float diff = Math.Abs(DeltaAngleDeg(arcCenterDeg, angTo));
            // 贴近目标的宽船体角度补偿
            float radiusAngPad = (float)(Math.Atan2(targetRadius * 0.72f, Math.Max(40f, d)) * 180.0 / Math.PI);
            return diff <= halfAngleDeg + radiusAngPad;
        }

        SeaEntity FindBestBroadsideTarget(float ox, float oy, float arcCenterDeg, float range, float halfAngleDeg)
        {
            SeaEntity best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < Entities.Count; i++)
            {
                var e = Entities[i];
                if (!e.Alive) continue;
                if (!IsPointInBroadsideArc(ox, oy, arcCenterDeg, range, halfAngleDeg, e.X, e.Y, e.Radius))
                    continue;
                float d = Dist(ox, oy, e.X, e.Y);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = e;
                }
            }
            return best;
        }

        void FirePlayerBroadside(SeaEntity primaryTarget, bool isStarboard)
        {
            int count = BroadsideCannons;
            int dmg = BroadsideDamage;
            double fwdRad = BoatHeadingDeg * Math.PI / 180.0;
            float fwdX = (float)Math.Cos(fwdRad);
            float fwdY = (float)Math.Sin(fwdRad);
            float sideSign = isStarboard ? -1f : 1f;
            // 右舷向量 = (fwdY, -fwdX), 左舷向量 = (-fwdY, fwdX)
            float sideX = -fwdY * sideSign;
            float sideY = fwdX * sideSign;

            for (int i = 0; i < count; i++)
            {
                float frac = count == 1 ? 0f : ((float)i / (count - 1) - 0.5f) * 2f; // -1..+1 沿船舷首尾分布
                float sx = BoatX + fwdX * (frac * 34f) + sideX * 26f;
                float sy = BoatY + fwdY * (frac * 34f) + sideY * 26f;

                // 轻度前置预判 + 自然齐射落点散布（弧线炮弹超带感！）
                float leadT = 0.24f;
                float eVx = (float)Math.Cos(primaryTarget.HeadingDeg * Math.PI / 180.0) * primaryTarget.Speed;
                float eVy = (float)Math.Sin(primaryTarget.HeadingDeg * Math.PI / 180.0) * primaryTarget.Speed;
                float jitterX = ((float)_rng.NextDouble() - 0.5f) * 28f + fwdX * (frac * 14f);
                float jitterY = ((float)_rng.NextDouble() - 0.5f) * 28f + fwdY * (frac * 14f);

                float tx = primaryTarget.X + eVx * leadT + jitterX;
                float ty = primaryTarget.Y + eVy * leadT + jitterY;
                float dist = Dist(sx, sy, tx, ty);
                float dur = Clamp(dist / 780f, 0.28f, 0.48f) + i * 0.025f;

                Cannonballs.Add(new CannonballProjectile
                {
                    Id = _nextId++,
                    IsEnemy = false,
                    StartX = sx,
                    StartY = sy,
                    TargetX = tx,
                    TargetY = ty,
                    X = sx,
                    Y = sy,
                    Elapsed = 0f,
                    Duration = dur,
                    ArcPeakHeight = 36f + Math.Min(42f, dist * 0.11f),
                    Damage = dmg,
                    SplashRadius = 46f,
                    Alive = true,
                });
            }

            FrameEvents.Add(new SimEvent
            {
                Kind = SimEventKind.BroadsideFired,
                X = BoatX + sideX * 30f,
                Y = BoatY + sideY * 30f,
                Value = count,
                Flag = isStarboard,
            });
        }

        void UpdateEntities(float dt)
        {
            for (int i = Entities.Count - 1; i >= 0; i--)
            {
                var e = Entities[i];
                if (!e.Alive)
                {
                    Entities.RemoveAt(i);
                    continue;
                }
                if (e.HitFlashTimer > 0f) e.HitFlashTimer = Math.Max(0f, e.HitFlashTimer - dt);
                if (e.StunTimer > 0f)
                {
                    e.StunTimer = Math.Max(0f, e.StunTimer - dt);
                    continue;
                }

                float dToBoat = Dist(e.X, e.Y, BoatX, BoatY);
                bool playerInSafeHarbor = IsInHomeWharf;

                switch (e.Kind)
                {
                    case SeaEntityKind.TreasureWreck:
                        // 静止沉船残骸，轻摇不漂移
                        break;

                    case SeaEntityKind.MerchantSchooner:
                        OrbitPatrol(e, dt, 0.42f);
                        break;

                    case SeaEntityKind.Piranha:
                        if (!playerInSafeHarbor && dToBoat < 420f)
                        {
                            SteerEntityToward(e, BoatX, BoatY, dt, 220f);
                            if (dToBoat < e.Radius + BoatRadius - 4f)
                            {
                                DamagePlayer(e.CannonDamage);
                                // 咬完弹开，防止贴脸秒杀
                                e.StunTimer = 0.85f;
                            }
                        }
                        else
                        {
                            OrbitPatrol(e, dt, 0.72f);
                        }
                        break;

                    case SeaEntityKind.GhostSloop:
                    case SeaEntityKind.GhostFrigate:
                    case SeaEntityKind.TreasureGalleon:
                        UpdateWarshipAi(e, dt, dToBoat, playerInSafeHarbor);
                        break;

                    case SeaEntityKind.SawShark:
                        UpdateSawSharkAi(e, dt, dToBoat, playerInSafeHarbor);
                        break;

                    case SeaEntityKind.KrakenBoss:
                        UpdateKrakenBossAi(e, dt, dToBoat, playerInSafeHarbor);
                        break;
                }

                // 防止敌舰闯入南方母港安全区
                if (e.Kind != SeaEntityKind.TreasureWreck && Dist(e.X, e.Y, HomeWharfX, HomeWharfY) < HomeWharfRadius + 85f)
                {
                    float dx = e.X - HomeWharfX;
                    float dy = e.Y - HomeWharfY;
                    float d = (float)Math.Sqrt(Math.Max(0.01f, dx * dx + dy * dy));
                    e.X = HomeWharfX + (dx / d) * (HomeWharfRadius + 85f);
                    e.Y = HomeWharfY + (dy / d) * (HomeWharfRadius + 85f);
                }
            }
        }

        void OrbitPatrol(SeaEntity e, float dt, float angSpeed)
        {
            e.PatrolAngle += e.PatrolDir * angSpeed * dt;
            float tx = e.HomeX + (float)Math.Cos(e.PatrolAngle) * e.PatrolRadius;
            float ty = e.HomeY + (float)Math.Sin(e.PatrolAngle) * e.PatrolRadius;
            SteerEntityToward(e, tx, ty, dt, 130f);
        }

        void SteerEntityToward(SeaEntity e, float tx, float ty, float dt, float turnRate)
        {
            float targetDeg = (float)(Math.Atan2(ty - e.Y, tx - e.X) * 180.0 / Math.PI);
            float diff = DeltaAngleDeg(e.HeadingDeg, targetDeg);
            float maxT = turnRate * dt;
            if (Math.Abs(diff) <= maxT) e.HeadingDeg = targetDeg;
            else e.HeadingDeg += Math.Sign(diff) * maxT;
            e.HeadingDeg = WrapAngle360(e.HeadingDeg);

            double rad = e.HeadingDeg * Math.PI / 180.0;
            e.X += (float)Math.Cos(rad) * e.Speed * dt;
            e.Y += (float)Math.Sin(rad) * e.Speed * dt;
            e.X = Clamp(e.X, WorldMinX + 90f, WorldMaxX - 90f);
            e.Y = Clamp(e.Y, WorldMinY + 110f, WorldMaxY - 90f);
        }

        void UpdateWarshipAi(SeaEntity e, float dt, float dToBoat, bool playerSafe)
        {
            if (e.AttackCooldown > 0f) e.AttackCooldown = Math.Max(0f, e.AttackCooldown - dt);

            // 若正在进行红色侧舷蓄力预警（0.95s 清晰红扇），保持直航让玩家绕开或穿T！
            if (e.TelegraphTimer > 0f)
            {
                e.TelegraphTimer -= dt;
                double rad = e.HeadingDeg * Math.PI / 180.0;
                e.X += (float)Math.Cos(rad) * (e.Speed * 0.55f) * dt;
                e.Y += (float)Math.Sin(rad) * (e.Speed * 0.55f) * dt;
                if (e.TelegraphTimer <= 0f)
                {
                    FireEnemyBroadside(e, e.TelegraphStarboard);
                    e.AttackCooldown = e.Kind == SeaEntityKind.GhostFrigate ? 2.6f : 3.1f;
                }
                return;
            }

            // 接敌时盘旋绕圈试图把侧舷对准玩家（经典海盗船走位！）
            if (!playerSafe && dToBoat < 540f)
            {
                float angToBoat = (float)(Math.Atan2(BoatY - e.Y, BoatX - e.X) * 180.0 / Math.PI);
                float desiredOrbitDeg = WrapAngle360(angToBoat + (e.PatrolDir > 0 ? 78f : -78f));
                if (dToBoat > 290f) desiredOrbitDeg = WrapAngle360(angToBoat + (e.PatrolDir > 0 ? 42f : -42f));

                float diff = DeltaAngleDeg(e.HeadingDeg, desiredOrbitDeg);
                float maxT = 115f * dt;
                e.HeadingDeg = WrapAngle360(e.HeadingDeg + Clamp(diff, -maxT, maxT));
                double rad = e.HeadingDeg * Math.PI / 180.0;
                e.X += (float)Math.Cos(rad) * e.Speed * dt;
                e.Y += (float)Math.Sin(rad) * e.Speed * dt;

                if (e.AttackCooldown <= 0f)
                {
                    float portDeg = WrapAngle360(e.HeadingDeg + 90f);
                    float starDeg = WrapAngle360(e.HeadingDeg - 90f);
                    if (IsPointInBroadsideArc(e.X, e.Y, portDeg, e.BroadsideRange, BroadsideHalfAngleDeg, BoatX, BoatY, BoatRadius))
                    {
                        e.TelegraphStarboard = false;
                        e.TelegraphDuration = 0.98f;
                        e.TelegraphTimer = e.TelegraphDuration;
                    }
                    else if (IsPointInBroadsideArc(e.X, e.Y, starDeg, e.BroadsideRange, BroadsideHalfAngleDeg, BoatX, BoatY, BoatRadius))
                    {
                        e.TelegraphStarboard = true;
                        e.TelegraphDuration = 0.98f;
                        e.TelegraphTimer = e.TelegraphDuration;
                    }
                }
            }
            else
            {
                OrbitPatrol(e, dt, 0.36f);
            }
        }

        void FireEnemyBroadside(SeaEntity e, bool isStarboard)
        {
            float arcDeg = WrapAngle360(e.HeadingDeg + (isStarboard ? -90f : 90f));
            double arcRad = arcDeg * Math.PI / 180.0;
            float dirX = (float)Math.Cos(arcRad);
            float dirY = (float)Math.Sin(arcRad);
            float perpX = -dirY;
            float perpY = dirX;

            float distToBoat = Clamp(Dist(e.X, e.Y, BoatX, BoatY), 150f, e.BroadsideRange);
            int cnt = Math.Max(1, e.CannonCount);
            for (int i = 0; i < cnt; i++)
            {
                float spread = cnt == 1 ? 0f : ((float)i / (cnt - 1) - 0.5f) * 2f;
                float tx = e.X + dirX * distToBoat + perpX * (spread * 62f);
                float ty = e.Y + dirY * distToBoat + perpY * (spread * 62f);
                Cannonballs.Add(new CannonballProjectile
                {
                    Id = _nextId++,
                    IsEnemy = true,
                    StartX = e.X + dirX * 24f,
                    StartY = e.Y + dirY * 24f,
                    TargetX = tx,
                    TargetY = ty,
                    X = e.X,
                    Y = e.Y,
                    Elapsed = 0f,
                    Duration = 0.62f,
                    ArcPeakHeight = 52f,
                    Damage = e.CannonDamage,
                    SplashRadius = 38f,
                    Alive = true,
                });
            }
            FrameEvents.Add(new SimEvent { Kind = SimEventKind.EnemyBroadside, X = e.X, Y = e.Y, Value = cnt });
        }

        void UpdateSawSharkAi(SeaEntity e, float dt, float dToBoat, bool playerSafe)
        {
            if (e.AttackCooldown > 0f) e.AttackCooldown = Math.Max(0f, e.AttackCooldown - dt);

            if (e.ChargeDashTimer > 0f)
            {
                e.ChargeDashTimer -= dt;
                e.X += e.ChargeDirX * 330f * dt;
                e.Y += e.ChargeDirY * 330f * dt;
                if (Dist(e.X, e.Y, BoatX, BoatY) < e.Radius + BoatRadius - 6f)
                {
                    DamagePlayer(e.CannonDamage);
                    e.ChargeDashTimer = 0f;
                    e.StunTimer = 0.9f;
                }
                return;
            }

            if (e.TelegraphTimer > 0f)
            {
                e.TelegraphTimer -= dt;
                if (e.TelegraphTimer <= 0f)
                {
                    e.IsCharging = false;
                    e.ChargeDashTimer = 0.72f;
                    e.AttackCooldown = 3.2f;
                }
                return;
            }

            if (!playerSafe && dToBoat < 420f && e.AttackCooldown <= 0f)
            {
                float dx = BoatX - e.X;
                float dy = BoatY - e.Y;
                float d = (float)Math.Sqrt(Math.Max(1f, dx * dx + dy * dy));
                e.ChargeDirX = dx / d;
                e.ChargeDirY = dy / d;
                e.HeadingDeg = WrapAngle360((float)(Math.Atan2(dy, dx) * 180.0 / Math.PI));
                e.IsCharging = true;
                e.TelegraphDuration = 0.85f;
                e.TelegraphTimer = e.TelegraphDuration;
                return;
            }
            OrbitPatrol(e, dt, 0.60f);
        }

        void UpdateKrakenBossAi(SeaEntity e, float dt, float dToBoat, bool playerSafe)
        {
            OrbitPatrol(e, dt, 0.28f);
            if (e.AttackCooldown > 0f) e.AttackCooldown = Math.Max(0f, e.AttackCooldown - dt);
            if (playerSafe || dToBoat > 680f || e.AttackCooldown > 0f) return;

            // 交替施放【触手红圈砸击】与【7 向墨球环射】
            e.PatrolDir = -e.PatrolDir;
            if (e.PatrolDir > 0f)
            {
                // 3 个可躲避的触手红圈预警（1.2s 充分走位空间）
                for (int k = 0; k < 3; k++)
                {
                    float offA = (float)(k * Math.PI * 2.0 / 3.0 + ElapsedSeconds);
                    float rx = k == 0 ? BoatX + BoatVx * 0.45f : BoatX + (float)Math.Cos(offA) * 165f;
                    float ry = k == 0 ? BoatY + BoatVy * 0.45f : BoatY + (float)Math.Sin(offA) * 165f;
                    DangerRings.Add(new DangerRing
                    {
                        Id = _nextId++,
                        X = rx,
                        Y = ry,
                        Radius = 86f,
                        Elapsed = 0f,
                        Duration = 1.25f,
                        Damage = e.CannonDamage,
                        Alive = true,
                    });
                }
            }
            else
            {
                // 7 向慢速弧线墨球，适合边绕圈边用侧舷猛轰！
                float baseA = (float)Math.Atan2(BoatY - e.Y, BoatX - e.X);
                for (int k = -3; k <= 3; k++)
                {
                    float a = baseA + k * 0.34f;
                    float dist = 360f;
                    Cannonballs.Add(new CannonballProjectile
                    {
                        Id = _nextId++,
                        IsEnemy = true,
                        IsInkBall = true,
                        StartX = e.X,
                        StartY = e.Y,
                        TargetX = e.X + (float)Math.Cos(a) * dist,
                        TargetY = e.Y + (float)Math.Sin(a) * dist,
                        X = e.X,
                        Y = e.Y,
                        Elapsed = 0f,
                        Duration = 0.88f,
                        ArcPeakHeight = 64f,
                        Damage = 22,
                        SplashRadius = 38f,
                        Alive = true,
                    });
                }
            }
            e.AttackCooldown = 2.65f;
        }

        void UpdateCannonballs(float dt)
        {
            for (int i = Cannonballs.Count - 1; i >= 0; i--)
            {
                var c = Cannonballs[i];
                if (!c.Alive)
                {
                    Cannonballs.RemoveAt(i);
                    continue;
                }
                c.Elapsed += dt;
                float p = c.Progress01;
                c.X = c.StartX + (c.TargetX - c.StartX) * p;
                c.Y = c.StartY + (c.TargetY - c.StartY) * p;

                if (c.Elapsed >= c.Duration)
                {
                    c.Alive = false;
                    if (!c.IsEnemy)
                    {
                        bool hitAny = false;
                        for (int j = 0; j < Entities.Count; j++)
                        {
                            var e = Entities[j];
                            if (!e.Alive) continue;
                            if (Dist(c.TargetX, c.TargetY, e.X, e.Y) <= c.SplashRadius + e.Radius)
                            {
                                DamageEntity(e, c.Damage);
                                hitAny = true;
                            }
                        }
                        FrameEvents.Add(new SimEvent
                        {
                            Kind = hitAny ? SimEventKind.CannonImpact : SimEventKind.WaterSplash,
                            X = c.TargetX,
                            Y = c.TargetY,
                            Value = hitAny ? c.Damage : 0,
                        });
                    }
                    else
                    {
                        if (!IsInHomeWharf && Dist(c.TargetX, c.TargetY, BoatX, BoatY) <= c.SplashRadius + BoatRadius * 0.85f)
                        {
                            DamagePlayer(c.Damage);
                            FrameEvents.Add(new SimEvent { Kind = SimEventKind.CannonImpact, X = c.TargetX, Y = c.TargetY, Value = c.Damage, Flag = true });
                        }
                        else
                        {
                            FrameEvents.Add(new SimEvent { Kind = SimEventKind.WaterSplash, X = c.TargetX, Y = c.TargetY });
                        }
                    }
                    Cannonballs.RemoveAt(i);
                }
            }
        }

        void UpdateDangerRings(float dt)
        {
            for (int i = DangerRings.Count - 1; i >= 0; i--)
            {
                var r = DangerRings[i];
                if (!r.Alive) { DangerRings.RemoveAt(i); continue; }
                r.Elapsed += dt;
                if (r.Elapsed >= r.Duration)
                {
                    r.Alive = false;
                    if (!IsInHomeWharf && Dist(r.X, r.Y, BoatX, BoatY) <= r.Radius + BoatRadius * 0.72f)
                        DamagePlayer(r.Damage);
                    FrameEvents.Add(new SimEvent { Kind = SimEventKind.WaterSplash, X = r.X, Y = r.Y, Flag = true });
                    DangerRings.RemoveAt(i);
                }
            }
        }

        void DamageEntity(SeaEntity e, int dmg)
        {
            if (!e.Alive) return;
            e.Hp -= dmg;
            e.HitFlashTimer = 0.14f;
            if (e.Hp <= 0)
            {
                e.Hp = 0;
                e.Alive = false;
                MonstersKilled++;
                if (e.IsBoss)
                {
                    BossesKilled++;
                    _krakenRespawnTimer = 26f;
                }
                SpawnEntityLoot(e);
            }
        }

        void SpawnEntityLoot(SeaEntity e)
        {
            int crateCount;
            int crateGold;
            LootDef relic = null;

            switch (e.Kind)
            {
                case SeaEntityKind.MerchantSchooner:
                    crateCount = 3; crateGold = 230; break;
                case SeaEntityKind.TreasureWreck:
                    crateCount = 3; crateGold = 260;
                    if (_rng.NextDouble() < 0.45) relic = PickRelicForSector(e.Sector, forceMythic: false);
                    break;
                case SeaEntityKind.Piranha:
                    crateCount = 2; crateGold = 160; break;
                case SeaEntityKind.GhostSloop:
                    crateCount = 4; crateGold = 280;
                    if (_rng.NextDouble() < 0.35) relic = PickRelicForSector(e.Sector, forceMythic: false);
                    break;
                case SeaEntityKind.SawShark:
                    crateCount = 4; crateGold = 360; break;
                case SeaEntityKind.GhostFrigate:
                    crateCount = 6; crateGold = 450;
                    if (_rng.NextDouble() < 0.55) relic = PickRelicForSector(2, forceMythic: false);
                    break;
                case SeaEntityKind.TreasureGalleon:
                    crateCount = 7; crateGold = 540;
                    relic = PickRelicForSector(2, forceMythic: _rng.NextDouble() < 0.38);
                    break;
                case SeaEntityKind.KrakenBoss:
                    crateCount = 10; crateGold = 680;
                    relic = PickRelicForSector(3, forceMythic: true);
                    break;
                default:
                    crateCount = 2; crateGold = 200; break;
            }

            float mult = Zone.ValueMultiplier;
            int finalGold = (int)Math.Round(crateGold * mult);
            for (int i = 0; i < crateCount; i++)
            {
                float a = (float)(i * Math.PI * 2.0 / Math.Max(1, crateCount) + _rng.NextDouble() * 0.5);
                float spd = 95f + (float)_rng.NextDouble() * 65f;
                LootCrates.Add(new SeaLootCrate
                {
                    Id = _nextId++,
                    X = e.X,
                    Y = e.Y,
                    Vx = (float)Math.Cos(a) * spd,
                    Vy = (float)Math.Sin(a) * spd,
                    GoldValue = finalGold,
                    BobPhase = (float)(_rng.NextDouble() * Math.PI * 2.0),
                    Alive = true,
                });
            }

            if (relic != null)
            {
                LootCrates.Add(new SeaLootCrate
                {
                    Id = _nextId++,
                    X = e.X,
                    Y = e.Y,
                    Vx = 0f,
                    Vy = 55f,
                    GoldValue = (int)Math.Round(relic.BaseValue * mult),
                    RelicDef = relic,
                    BobPhase = 0f,
                    Alive = true,
                });
            }

            string label = GetEntityName(e.Kind);
            FrameEvents.Add(new SimEvent
            {
                Kind = e.IsBoss ? SimEventKind.BossSlain : SimEventKind.EntitySunk,
                X = e.X,
                Y = e.Y,
                Value = crateCount,
                Label = label,
                Flag = e.IsBoss,
            });
            if (e.IsBoss) SetBanner("斩杀深渊巨妖王！满地传世黄金箱快拾取回港！", 4.5f);
        }

        LootDef PickRelicForSector(int sector, bool forceMythic)
        {
            if (forceMythic)
            {
                string[] mythics = { "emperor_crown", "abyss_pearl", "admiral_scepter" };
                return GameDefs.FindLoot(mythics[_rng.Next(mythics.Length)]);
            }
            if (sector >= 2)
            {
                string[] pool = { "locked_chest", "mutant_angler", "cthulhu_idol", "admiral_scepter" };
                return GameDefs.FindLoot(pool[_rng.Next(pool.Length)]);
            }
            string[] s1 = { "bronze_pocket", "kelp_anchor", "brass_sextant", "coral_trident", "locked_chest" };
            return GameDefs.FindLoot(s1[_rng.Next(s1.Length)]);
        }

        void UpdateLootCrates(float dt)
        {
            const float magnetRange = 175f;
            for (int i = LootCrates.Count - 1; i >= 0; i--)
            {
                var c = LootCrates[i];
                if (!c.Alive) { LootCrates.RemoveAt(i); continue; }
                c.Age += dt;
                c.X += c.Vx * dt;
                c.Y += c.Vy * dt;
                c.Vx *= (float)Math.Pow(0.06, dt);
                c.Vy *= (float)Math.Pow(0.06, dt);

                float d = Dist(c.X, c.Y, BoatX, BoatY);
                bool canCarry = c.RelicDef != null ? CarriedRelics.Count < 8 : CarriedCrates.Count < CargoCap;

                if (d < magnetRange)
                {
                    if (canCarry)
                    {
                        float pull = 420f + (1f - d / magnetRange) * 280f;
                        float inv = 1f / Math.Max(1f, d);
                        c.X += (BoatX - c.X) * inv * pull * dt;
                        c.Y += (BoatY - c.Y) * inv * pull * dt;

                        if (d < 46f)
                        {
                            c.Alive = false;
                            if (c.RelicDef != null)
                            {
                                CarriedRelics.Add(new CarriedRelic
                                {
                                    InstanceId = _nextId++,
                                    Def = c.RelicDef,
                                    EstimatedValue = c.GoldValue,
                                });
                                FrameEvents.Add(new SimEvent
                                {
                                    Kind = SimEventKind.RelicPicked,
                                    X = BoatX,
                                    Y = BoatY,
                                    Value = c.GoldValue,
                                    Label = c.RelicDef.Name,
                                    Flag = c.RelicDef.Rarity == LootRarity.Mythic,
                                });
                            }
                            else
                            {
                                int tier = c.GoldValue >= 550 ? 2 : (c.GoldValue >= 360 ? 1 : 0);
                                CarriedCrates.Add(new CarriedCrate { GoldValue = c.GoldValue, Tier = tier });
                                FrameEvents.Add(new SimEvent
                                {
                                    Kind = SimEventKind.CratePicked,
                                    X = BoatX,
                                    Y = BoatY,
                                    Value = c.GoldValue,
                                    Flag = tier >= 1,
                                });
                                if (CarriedCrates.Count >= CargoCap && _cargoFullWarnCd <= 0f)
                                {
                                    SetBanner("货舱已满！顺南向金箭头返港自动卸货升级重炮！", 3.4f);
                                    FrameEvents.Add(new SimEvent { Kind = SimEventKind.CargoFullWarn, X = BoatX, Y = BoatY });
                                    _cargoFullWarnCd = 6f;
                                }
                            }
                            LootCrates.RemoveAt(i);
                            continue;
                        }
                    }
                    else if (d < 92f && _cargoFullWarnCd <= 0f)
                    {
                        SetBanner("货舱已满！返航南方码头自动卸货变现！", 3.0f);
                        _cargoFullWarnCd = 5.5f;
                    }
                }

                if (c.Age > 90f && c.RelicDef == null)
                    LootCrates.RemoveAt(i);
            }
        }

        void DamagePlayer(int dmg)
        {
            if (InvulnTimer > 0f || IsInHomeWharf || Phase != VoyagePhase.Sailing) return;
            HullHp = Math.Max(0, HullHp - dmg);
            InvulnTimer = 0.65f;
            HitFlashTimer = 0.24f;
            FrameEvents.Add(new SimEvent { Kind = SimEventKind.BoatDamaged, X = BoatX, Y = BoatY, Value = dmg });

            if (HullHp <= 0)
            {
                Phase = VoyagePhase.SinkingRescue;
                RudderActive = false;
                BoatSpeed = 0f;
            }
        }

        void MaintainSeaEcosystem(float dt)
        {
            if (_krakenRespawnTimer > 0f)
            {
                _krakenRespawnTimer -= dt;
                if (_krakenRespawnTimer <= 0f && IsSectorUnlocked(3) && FindActiveBoss() == null)
                    SpawnEntity(SeaEntityKind.KrakenBoss, 3, 0f, 1400f);
            }

            _ecosystemTimer += dt;
            if (_ecosystemTimer < 3.4f) return;
            _ecosystemTimer = 0f;

            int s1Count = 0, s2Count = 0;
            for (int i = 0; i < Entities.Count; i++)
            {
                if (!Entities[i].Alive) continue;
                if (Entities[i].Sector == 1) s1Count++;
                else if (Entities[i].Sector == 2) s2Count++;
            }

            if (s1Count < 7)
            {
                SeaEntityKind k = _rng.NextDouble() < 0.40 ? SeaEntityKind.MerchantSchooner
                    : (_rng.NextDouble() < 0.55 ? SeaEntityKind.GhostSloop : SeaEntityKind.TreasureWreck);
                TrySpawnOffscreenInBand(k, 1, -1100f, 1100f, -460f, 140f);
            }
            if (IsSectorUnlocked(2) && s2Count < 6)
            {
                SeaEntityKind k = _rng.NextDouble() < 0.35 ? SeaEntityKind.TreasureGalleon
                    : (_rng.NextDouble() < 0.60 ? SeaEntityKind.GhostFrigate : SeaEntityKind.SawShark);
                TrySpawnOffscreenInBand(k, 2, -1150f, 1150f, 380f, 940f);
            }
        }

        void TrySpawnOffscreenInBand(SeaEntityKind kind, int sector, float minX, float maxX, float minY, float maxY)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float x = minX + (float)_rng.NextDouble() * (maxX - minX);
                float y = minY + (float)_rng.NextDouble() * (maxY - minY);
                if (Dist(x, y, BoatX, BoatY) < 580f) continue;
                bool hitIsland = false;
                for (int i = 0; i < Islands.Count; i++)
                {
                    if (Dist(x, y, Islands[i].X, Islands[i].Y) < Islands[i].CollisionRadius + 100f)
                    {
                        hitIsland = true;
                        break;
                    }
                }
                if (!hitIsland)
                {
                    SpawnEntity(kind, sector, x, y);
                    return;
                }
            }
        }

        public SeaEntity FindActiveBoss()
        {
            for (int i = 0; i < Entities.Count; i++)
                if (Entities[i].Alive && Entities[i].IsBoss) return Entities[i];
            return null;
        }

        public int ComputeProjectedCashOutGold()
        {
            int sum = SessionGoldEarned;
            for (int i = 0; i < CarriedCrates.Count; i++) sum += CarriedCrates[i].GoldValue;
            for (int i = 0; i < CarriedRelics.Count; i++) sum += CarriedRelics[i].EstimatedValue;
            return sum;
        }

        public string GetSectorTitle(int sec) => sec switch
        {
            1 => "迷雾浅礁",
            2 => "沉船海峡",
            _ => "克苏鲁风暴渊",
        };

        public static string GetEntityName(SeaEntityKind kind) => kind switch
        {
            SeaEntityKind.MerchantSchooner => "运宝商船",
            SeaEntityKind.GhostSloop => "幽灵快船",
            SeaEntityKind.TreasureWreck => "黄金沉船",
            SeaEntityKind.Piranha => "暗潮虎鱼",
            SeaEntityKind.GhostFrigate => "幽灵护卫舰",
            SeaEntityKind.TreasureGalleon => "皇家重金宝船",
            SeaEntityKind.SawShark => "深海锯齿鲨",
            SeaEntityKind.KrakenBoss => "深渊巨妖王",
            _ => "海盗船",
        };

        /// <summary>返回当前最优罗盘导航目标（货满回港卸货 / 金够点亮灯塔 / 北上寻宝）。</summary>
        public void GetCompassGuidance(out float targetX, out float targetY, out string hintLabel, out bool isReturnHome)
        {
            if (CarriedCrates.Count >= Math.Max(4, (int)(CargoCap * 0.78f)) && !IsInHomeWharf)
            {
                targetX = HomeWharfX;
                targetY = HomeWharfY;
                hintLabel = "回港卸货";
                isReturnHome = true;
                return;
            }
            for (int i = 0; i < Lighthouses.Count; i++)
            {
                var lh = Lighthouses[i];
                if (!lh.IsLit && Progress.Gold >= (lh.UnlockCost - lh.FundedGold))
                {
                    targetX = lh.X;
                    targetY = lh.Y;
                    hintLabel = "点亮灯塔";
                    isReturnHome = false;
                    return;
                }
            }
            if (IsSectorUnlocked(3))
            {
                var boss = FindActiveBoss();
                if (boss != null)
                {
                    targetX = boss.X;
                    targetY = boss.Y;
                    hintLabel = "讨伐巨妖";
                    isReturnHome = false;
                    return;
                }
            }
            targetX = HomeWharfX;
            targetY = HomeWharfY;
            hintLabel = "南方母港";
            isReturnHome = true;
        }

        // ================= 黑市大红鉴宝台兼容接口（无缝衔接 AppraisalModalView！） =================
        public AppraisalReport BuildAppraisalReport()
        {
            var r = new AppraisalReport
            {
                CombatBountyGold = SessionGoldEarned,
                WavesCleared = CurrentSector,
                WavePayoutMultiplier = 1f,
                WasRescueExtracted = WasRescueExtracted,
            };

            // 把船上未卸普通箱也折算进本次返港收益
            for (int i = 0; i < CarriedCrates.Count; i++)
                r.CombatBountyGold += CarriedCrates[i].GoldValue;

            for (int i = 0; i < CarriedRelics.Count; i++)
            {
                var rel = CarriedRelics[i];
                var entry = Progress.GetOrCreateCodex(rel.Def.Id);
                bool isNew = !entry.Discovered;
                float mult = rel.Def.Rarity == LootRarity.Mythic ? 1.45f : (rel.Def.Rarity == LootRarity.Epic ? 1.25f : 1.1f);
                string trait = rel.Def.Rarity == LootRarity.Mythic ? "皇室御印 ×1.45"
                    : (rel.Def.Rarity == LootRarity.Epic ? "古海奇珍 ×1.25" : "完好古器 ×1.10");
                int finalVal = (int)Math.Round(rel.EstimatedValue * mult);

                r.Lines.Add(new AppraisalLine
                {
                    Def = rel.Def,
                    FinalValue = finalVal,
                    TraitLabel = trait,
                    IsNewCodex = isNew,
                    IsLockedChest = rel.Def.IsLockedChest,
                });
                r.BaseSum += finalVal;
                if (isNew)
                {
                    r.NewCodexCount++;
                    r.NewCodexBonusGold += rel.Def.Rarity == LootRarity.Mythic ? 2500 : 800;
                }
            }
            return r;
        }

        public bool PryOpenLockedChest(AppraisalReport report, int lineIndex)
        {
            if (report == null || lineIndex < 0 || lineIndex >= report.Lines.Count) return false;
            var line = report.Lines[lineIndex];
            if (!line.IsLockedChest || line.ChestPriedOpen) return false;

            var prize = GameDefs.FindLoot(_rng.NextDouble() < 0.72 ? "abyss_pearl" : "emperor_crown");
            int newVal = (int)Math.Round(prize.BaseValue * Zone.ValueMultiplier * 1.35f);
            report.BaseSum += (newVal - line.FinalValue);
            line.FinalValue = newVal;
            line.ChestPriedOpen = true;
            line.PriedLootDef = prize;
            line.TraitLabel = "撬箱爆大红 ×1.35";
            return true;
        }

        public int CommitAppraisalToProgress(AppraisalReport report)
        {
            if (report == null)
            {
                Progress.Gold += 300;
                Progress.VoyageCount++;
                return 300;
            }
            // 注意 SessionGoldEarned 已在泊港卸货实时入账，此处仅追加未卸货箱 + 鉴宝秘宝 + 双倍差额！
            int alreadyCredited = SessionGoldEarned;
            int totalToAdd = Math.Max(0, report.FinalPayout - alreadyCredited);
            Progress.Gold += totalToAdd;
            Progress.TotalGoldEarned += totalToAdd;
            Progress.VoyageCount++;
            if (report.FinalPayout > Progress.BestSingleHaul)
                Progress.BestSingleHaul = report.FinalPayout;

            for (int i = 0; i < report.Lines.Count; i++)
            {
                var ln = report.Lines[i];
                var d = ln.ChestPriedOpen && ln.PriedLootDef != null ? ln.PriedLootDef : ln.Def;
                var ce = Progress.GetOrCreateCodex(d.Id);
                ce.Discovered = true;
                ce.TotalExtracted++;
                if (ln.FinalValue > ce.BestValue) ce.BestValue = ln.FinalValue;
                Progress.TotalExtractedCount++;
            }

            CarriedCrates.Clear();
            CarriedRelics.Clear();
            SessionGoldEarned = 0;
            return report.FinalPayout;
        }

        /// <summary>双分辨率 GPU 自动化验收场景布景（真实模拟《海盗掠夺》四大核心体验帧）。</summary>
        public void SetupForShowcase(int showcaseMode, VoyagePhase targetPhase = VoyagePhase.Sailing)
        {
            Cannonballs.Clear();
            DangerRings.Clear();
            LootCrates.Clear();
            Entities.Clear();
            CarriedCrates.Clear();
            CarriedRelics.Clear();
            Phase = VoyagePhase.Sailing;
            HullHp = MaxHullHp;
            PortReloadTimer = 0f;
            StarboardReloadTimer = 0f;

            if (showcaseMode == 1)
            {
                // 场景 A：Sector 1 侧舷炮海战（左舷正在轰击幽灵快船 + 敌舰亮红扇预警 + 右舷锁定商船 + 弧线重炮在飞！）
                BoatX = -30f; BoatY = -220f; BoatHeadingDeg = 82f; BoatSpeed = CruiseSpeed * 0.85f;
                SetRudderInput(0.22f, 0.94f);
                var sloop = SpawnEntity(SeaEntityKind.GhostSloop, 1, -285f, -175f);
                sloop.MaxHp = 380; sloop.Hp = 320;
                sloop.HeadingDeg = 86f;
                sloop.TelegraphStarboard = true;
                sloop.TelegraphDuration = 1.65f;
                sloop.TelegraphTimer = 1.35f; // 清晰展示敌舰红色侧舷蓄力预警扇！
                var merch = SpawnEntity(SeaEntityKind.MerchantSchooner, 1, 260f, -245f);
                merch.MaxHp = 320; merch.Hp = 270;
                merch.HeadingDeg = 104f;
                SpawnEntity(SeaEntityKind.TreasureWreck, 1, 185f, 45f);
                LootCrates.Add(new SeaLootCrate { Id = _nextId++, X = -125f, Y = -375f, GoldValue = 260, Alive = true });
                LootCrates.Add(new SeaLootCrate { Id = _nextId++, X = 85f, Y = -390f, GoldValue = 260, Alive = true });
                for (int k = 0; k < 5; k++) CarriedCrates.Add(new CarriedCrate { GoldValue = 240, Tier = 0 });
                CarriedRelics.Add(new CarriedRelic { InstanceId = _nextId++, Def = GameDefs.FindLoot("brass_sextant"), EstimatedValue = 2300 });
            }
            else if (showcaseMode == 2)
            {
                // 场景 B：南方母港泊位自动卸货变现（叮-叮-叮！）+ 实时船坞改装
                BoatX = 18f; BoatY = -860f; BoatHeadingDeg = 240f; BoatSpeed = 40f;
                SetRudderInput(0f, 0f);
                for (int k = 0; k < 9; k++) CarriedCrates.Add(new CarriedCrate { GoldValue = 320, Tier = 1 });
                CarriedRelics.Add(new CarriedRelic { InstanceId = _nextId++, Def = GameDefs.FindLoot("locked_chest"), EstimatedValue = 1600 });
                CarriedRelics.Add(new CarriedRelic { InstanceId = _nextId++, Def = GameDefs.FindLoot("emperor_crown"), EstimatedValue = 19800 });
                SpawnEntity(SeaEntityKind.MerchantSchooner, 1, 180f, -430f);
            }
            else if (showcaseMode == 3)
            {
                // 场景 C：迷雾北灯塔点亮边界 + Sector 2 皇家重金宝船激战！
                Lighthouses[0].FundedGold = 1100;
                Lighthouses[0].IsLit = true;
                BoatX = -35f; BoatY = 520f; BoatHeadingDeg = 95f; BoatSpeed = CruiseSpeed * 0.9f;
                SetRudderInput(-0.12f, 0.96f);
                var galleon = SpawnEntity(SeaEntityKind.TreasureGalleon, 2, 240f, 560f);
                galleon.HeadingDeg = 100f;
                galleon.TelegraphStarboard = false;
                galleon.TelegraphDuration = 1.0f;
                galleon.TelegraphTimer = 0.50f;
                SpawnEntity(SeaEntityKind.GhostFrigate, 2, -295f, 580f);
                LootCrates.Add(new SeaLootCrate { Id = _nextId++, X = 80f, Y = 410f, GoldValue = 540, Alive = true });
                LootCrates.Add(new SeaLootCrate { Id = _nextId++, X = -110f, Y = 430f, GoldValue = 13800, RelicDef = GameDefs.FindLoot("abyss_pearl"), Alive = true });
                for (int k = 0; k < 8; k++) CarriedCrates.Add(new CarriedCrate { GoldValue = 450, Tier = 1 });
            }
            else
            {
                // 场景 D：Sector 3 克苏鲁风暴深渊巨妖王侧舷决战！
                Lighthouses[0].IsLit = true; Lighthouses[0].FundedGold = Lighthouses[0].UnlockCost;
                Lighthouses[1].IsLit = true; Lighthouses[1].FundedGold = Lighthouses[1].UnlockCost;
                BoatX = -210f; BoatY = 1280f; BoatHeadingDeg = 35f; BoatSpeed = CruiseSpeed * 0.92f;
                SetRudderInput(0.75f, 0.55f);
                var boss = SpawnEntity(SeaEntityKind.KrakenBoss, 3, 20f, 1430f);
                boss.Hp = 640;
                DangerRings.Add(new DangerRing { Id = _nextId++, X = -65f, Y = 1210f, Radius = 88f, Elapsed = 0.65f, Duration = 1.25f, Damage = 28, Alive = true });
                LootCrates.Add(new SeaLootCrate { Id = _nextId++, X = -140f, Y = 1480f, GoldValue = 19800, RelicDef = GameDefs.FindLoot("emperor_crown"), Alive = true });
                CarriedRelics.Add(new CarriedRelic { InstanceId = _nextId++, Def = GameDefs.FindLoot("locked_chest"), EstimatedValue = 1600 });
                CarriedRelics.Add(new CarriedRelic { InstanceId = _nextId++, Def = GameDefs.FindLoot("emperor_crown"), EstimatedValue = 19800 });
                CarriedRelics.Add(new CarriedRelic { InstanceId = _nextId++, Def = GameDefs.FindLoot("abyss_pearl"), EstimatedValue = 13800 });
                SessionGoldEarned = 4800;
            }

            UpdateSectorAndAtmosphere();
            if (targetPhase == VoyagePhase.DockShipyard) Phase = VoyagePhase.DockShipyard;
            else if (targetPhase == VoyagePhase.SinkingRescue) { HullHp = 0; Phase = VoyagePhase.SinkingRescue; }
        }

        static float Dist(float x1, float y1, float x2, float y2)
        {
            float dx = x2 - x1;
            float dy = y2 - y1;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);

        public static float WrapAngle360(float deg)
        {
            deg %= 360f;
            if (deg < 0f) deg += 360f;
            return deg;
        }

        public static float DeltaAngleDeg(float current, float target)
        {
            float d = (target - current) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return d;
        }
    }
}
