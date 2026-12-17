using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public enum VoyagePhase
    {
        Sailing = 0,
        CargoPacking = 1,
        SinkingRescue = 2,
        Extracted = 3,
        LostAtSea = 4,
        ModDraft = 5, // 局内深海改造 3 选 1 构筑
    }

    public enum SeaMonsterKind
    {
        Piranha = 0,         // 巡逻暗潮鱼怪（开局 3 秒即有割草打击爽感）
        SawShark = 1,        // 锯齿巨鲨守卫（沉船护卫，拉链起吊噪音会吸引围攻）
        KrakenBoss = 2,      // 深渊巨妖 BOSS（2.5 秒沸腾红涡预警破水，可集火击杀必爆大红！）
        GhostGalleon = 3,    // 移动幽灵宝船（挂红灯笼巡海，击沉必爆大红+海量金币+改装箱！）
        MimicLighthouse = 4, // 深海拟态假灯塔（探照灯照稳 0.9s 识破真身，反杀爆双倍赏金！）
    }

    public enum SimEventKind
    {
        HarpoonFired = 0,
        MonsterHit = 1,
        MonsterKilled = 2,
        CoinCollected = 3,
        HoistStarted = 4,
        LootAutoPacked = 5,
        LootNeedsPacking = 6,
        BossTelegraph = 7,
        BossBreached = 8,
        BoatHit = 9,
        SonarBlast = 10,
        LightningStrike = 11,
        MaelstromAwakened = 12,
        ChainLightningArc = 13,
        MineExploded = 14,
        RamImpact = 15,
        LootKnockedOverboard = 16,
        LootRecovered = 17,
        MimicExposed = 18,
        GhostGalleonSunk = 19,
        BloodTideEscapeStarted = 20,
        ModDraftReady = 21,
    }

    public struct SimCombatEvent
    {
        public SimEventKind Kind;
        public float X;
        public float Y;
        public float AuxX;
        public float AuxY;
        public int Value;
        public bool IsCrit;
        public string Label;
    }

    public sealed class WreckNode
    {
        public int Id;
        public float X;
        public float Y;
        public LootRarity Tier;
        public bool IsLockedChestWreck;
        public bool Revealed;
        public bool Salvaged;
        public float PulseSeed;
        public float HoistProgress; // 0..1 实时海面拉链起吊进度（零切屏点运气！）
    }

    public sealed class ReefObstacle
    {
        public float X;
        public float Y;
        public float Radius;
    }

    public sealed class SeaMonster
    {
        public int Id;
        public SeaMonsterKind Kind;
        public float X;
        public float Y;
        public float AngleDeg;
        public int Hp;
        public int MaxHp;
        public float Speed;
        public float Radius;
        public int GoldBounty;
        public bool Alive;
        public float TelegraphTimer; // > 0 时表示深海红涡 2.5s 预警中，绝不凭空闪现！
        public float StunTimer;
        public float AttackCooldown;
        public float HitFlashTimer;
        public bool Alerted;
        public float PatrolHomeX;
        public float PatrolHomeY;
        public float PatrolPhase;
        public bool IsAbyssalFrenzy;
        public bool MimicDisguised;       // true = 伪装成绿光安全灯塔，需探照灯照稳识破！
        public float MimicRevealProgress; // 0..1 探照灯照射识破进度
    }

    public sealed class OverboardLoot
    {
        public int Id;
        public CargoLootItem Item;
        public float X;
        public float Y;
        public float Life;
        public float MaxLife;
        public bool Alive;
    }

    public sealed class ModCrateDrop
    {
        public int Id;
        public float X;
        public float Y;
        public float Age;
        public bool Alive;
    }

    public sealed class OrbitMine
    {
        public int Index;
        public float AngleRad;
        public float X;
        public float Y;
        public float Cooldown;
        public bool Ready => Cooldown <= 0f;
    }

    public sealed class HarpoonProjectile
    {
        public int Id;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float AngleDeg;
        public int Damage;
        public bool IsCrit;
        public float Life;
        public bool Alive;
    }

    public sealed class GoldOrb
    {
        public int Id;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Age;
        public int Amount;
        public bool Alive;
    }

    public sealed class AppraisalLineItem
    {
        public int InstanceId;
        public LootDef Def;
        public int BaseValue;
        public float TraitMultiplier;
        public string TraitLabel;
        public int FinalValue;
        public bool IsNewCodex;
        public bool IsLockedChest;
        public bool ChestPriedOpen;
        public LootDef PriedLootDef;
    }

    public sealed class AppraisalReport
    {
        public List<AppraisalLineItem> Lines = new List<AppraisalLineItem>();
        public int CombatBountyGold; // 击杀海怪磁吸金币直计本局总收益
        public int BaseTotalGold;
        public int SynergyBonusGold; // 活体船舱「珍宝连携」相邻溢价奖金
        public int EscapeBonusGold;  // 30 秒「血潮绝命冲线」+30% 突围赏金
        public int NewCodexBonusGold;
        public int NewCodexCount;
        public bool DoubledByAd;
        public bool WasRescueExtracted;
        public int FinalPayout => (BaseTotalGold + SynergyBonusGold + EscapeBonusGold + CombatBountyGold + NewCodexBonusGold) * (DoubledByAd ? 2 : 1);
    }

    /// <summary>
    /// 《暗潮摸金船》v3.2 【武装摸金 · 实时搜打撤】纯 C# 确定性核心仿真引擎：
    /// 1. 【打】自动甲板鱼叉炮（随改装 1~5 联发）+ 3 阶实景可击杀海怪（巡逻暗潮鱼 / 守船锯齿鲨 / 必爆大红深渊巨妖 BOSS）+ 磁吸爆金币；
    /// 2. 【搜】彻底砍掉无趣的切屏 QTE 转盘！靠近沉船自动抛下铁锚链 2~3 秒实时海面起吊，起吊噪音引怪围攻，边走位开炮边抢宝；
    /// 3. 【零打断拼舱】普通古物自动装舱不打断战斗；摸出传世大红、秘箱或满舱时才切入子弹时间实木船舱爽排取舍；
    /// 4. 【电影级预警】深渊巨妖出现前强制 2.5 秒沸腾红涡双眼预警，杜绝凭空闪现；
    /// 5. 【实景绝壁边界】明确可见的四边火山玄武岩海界，平滑滑边零空气墙卡死。
    /// </summary>
    public sealed class VoyageSim
    {
        public const float SeaHalfW = 740f;
        public const float SeaMinY = -740f;
        public const float SeaMaxY = 960f;
        public const float CliffMarginX = 52f;
        public const float CliffMarginY = 58f;

        public const float LighthouseX = 0f;
        public const float LighthouseY = -585f;
        public const float LighthouseSafeRadius = 178f;

        public const float WreckLatchRadius = 175f;
        public const float WreckTetherMaxRadius = 248f;
        public const float BoatCollisionRadius = 32f;
        public const float BossTelegraphDuration = 2.5f;
        public const float TurboCooldownMax = 5.2f;
        public const float AbyssTidePeakSec = 75f;

        public SeaZoneDef Zone { get; }
        public PlayerProgress Progress { get; }
        public CargoHoldGrid Hold { get; }
        public VoyagePhase Phase { get; private set; } = VoyagePhase.Sailing;

        public float BoatX { get; private set; }
        public float BoatY { get; private set; }
        public float BoatHeadingDeg { get; private set; } = 90f;
        public float BoatSpeed { get; private set; }
        public int HullHp { get; private set; }
        public int MaxHullHp { get; private set; }
        public float InvulnTimer { get; private set; }

        public float Dread { get; private set; } // 0..100 暗潮涨潮压力值
        public float SeaDangerLevel { get; private set; } // 0..1 连续海况凶险度（地理深水 + 携带宝物估值 + 暗潮压力 + 漩涡风暴）
        public int SeaStateTier => SeaDangerLevel < 0.30f ? 0 : (SeaDangerLevel < 0.64f ? 1 : 2); // 0=浅湾平潮, 1=迷雾涌浪, 2=血潮风暴
        public string SeaStateLabel => SeaStateTier == 0 ? "浅湾平潮" : (SeaStateTier == 1 ? "迷雾涌浪" : "血潮风暴");
        public float StormSwellX { get; private set; }
        public float StormSwellY { get; private set; }
        public int ActiveMaelstromWreckId { get; private set; } = -1;
        public bool IsHoistUnderHighTension { get; private set; }
        public float ElapsedTime { get; private set; }
        public float ExtractCharge { get; private set; }
        public float SonarCooldown { get; private set; }
        public float SonarCooldownMax { get; }
        public float SonarWaveTimer { get; private set; }
        public float TurboTimer { get; private set; }
        public float TurboCooldown { get; private set; }
        public float FireCooldown { get; private set; }

        public int RunBonusGold { get; private set; }
        public int MonstersKilled { get; private set; }
        public int BossesKilled { get; private set; }
        public int TotalHaulValue => Hold.ComputeTotalEstimatedValue() + RunBonusGold;

        public bool RescueAdUsed { get; private set; }
        public bool WasRescueExtracted { get; private set; }
        public bool BrushedCliffThisFrame { get; private set; }

        public int ActiveHoistWreckId { get; private set; } = -1;
        public CargoLootItem PendingLoot { get; private set; }
        public int NearbyWreckId { get; private set; } = -1;

        public readonly List<WreckNode> Wrecks = new List<WreckNode>();
        public readonly List<ReefObstacle> Reefs = new List<ReefObstacle>();
        public readonly List<SeaMonster> Monsters = new List<SeaMonster>();
        public readonly List<HarpoonProjectile> Projectiles = new List<HarpoonProjectile>();
        public readonly List<GoldOrb> GoldOrbs = new List<GoldOrb>();
        public readonly List<OverboardLoot> OverboardLoots = new List<OverboardLoot>();
        public readonly List<ModCrateDrop> ModCrates = new List<ModCrateDrop>();
        public readonly List<OrbitMine> OrbitMines = new List<OrbitMine>();
        public readonly Dictionary<SeaModKind, int> ActiveMods = new Dictionary<SeaModKind, int>();
        public readonly List<SeaModKind> PendingModChoices = new List<SeaModKind>(3);
        public readonly List<SimCombatEvent> FrameEvents = new List<SimCombatEvent>();

        public CargoSynergySummary Synergies { get; private set; }
        public bool BloodTideEscapeActive { get; private set; }
        public float BloodTideEscapeTimer { get; private set; }
        public bool AbyssalOverdrive { get; private set; }
        public int EscapeBonusGold { get; private set; }
        public int ModDraftsCompleted { get; private set; }
        public float GoldenRevealTimer { get; private set; } // 0.8s 扫金出大红光柱高光计时

        public string LastEventBanner { get; private set; } = "";
        public float EventBannerTimer { get; private set; }

        readonly Random _rng;
        int _nextEntityId = 1;
        bool _boss1Triggered;
        bool _boss2Triggered;
        float _respawnCheckTimer;
        float _lightningTimer = 4.2f;
        int _siphonKillCounter;
        float _orbitMineBaseAngle;

        public VoyageSim(PlayerProgress progress, int? seed = null)
        {
            Progress = progress ?? new PlayerProgress();
            Zone = GameDefs.GetZone(Progress.SelectedZoneIndex);
            Hold = new CargoHoldGrid(Progress.CargoLevel, Progress.EngineLevel);
            MaxHullHp = GameDefs.GetMaxHullHp(Progress.HullLevel);
            HullHp = MaxHullHp;
            SonarCooldownMax = GameDefs.GetSonarCooldown(Progress.SonarLevel);
            _rng = new Random(seed ?? (Environment.TickCount ^ (Progress.VoyageCount * 7919 + 137)));

            BoatX = LighthouseX;
            BoatY = LighthouseY + 115f;
            BoatHeadingDeg = 90f;

            GenerateSeaArena();
            RefreshCargoSynergies();
            RefreshSeaDangerState();
        }

        public int GetModLevel(SeaModKind kind) => ActiveMods.TryGetValue(kind, out int lv) ? lv : 0;

        public void RefreshCargoSynergies()
        {
            Synergies = Hold.ComputeSynergies();
        }

        void GenerateSeaArena()
        {
            // 1. 生成中海散落暗礁（远离南边灯塔港与边界绝壁）
            int reefCount = 6 + Zone.Index * 2;
            for (int i = 0; i < reefCount; i++)
            {
                for (int tries = 0; tries < 25; tries++)
                {
                    float rx = (float)(_rng.NextDouble() * 2.0 - 1.0) * (SeaHalfW - 170f);
                    float ry = -260f + (float)_rng.NextDouble() * (SeaMaxY - (-260f) - 160f);
                    float rad = 40f + (float)_rng.NextDouble() * 28f;
                    if (Dist(rx, ry, BoatX, BoatY) < 230f) continue;
                    bool overlap = false;
                    for (int k = 0; k < Reefs.Count; k++)
                        if (Dist(rx, ry, Reefs[k].X, Reefs[k].Y) < rad + Reefs[k].Radius + 150f) { overlap = true; break; }
                    if (!overlap)
                    {
                        Reefs.Add(new ReefObstacle { X = rx, Y = ry, Radius = rad });
                        break;
                    }
                }
            }

            // 2. 生成阶梯沉船点：首座沉船 100% 放在正前方 225px，开局 0 秒映入眼帘！
            Wrecks.Add(new WreckNode
            {
                Id = 1,
                X = (float)(_rng.NextDouble() * 70.0 - 35.0),
                Y = BoatY + 235f,
                Tier = LootRarity.Rare,
                Revealed = true,
                PulseSeed = 0.2f,
            });

            int totalWrecks = Zone.WreckCount;
            for (int i = 2; i <= totalWrecks; i++)
            {
                bool isGuaranteedMythic = i == totalWrecks;
                bool isGuaranteedChest = i == totalWrecks - 1;
                float minY = i <= 3 ? -220f : (isGuaranteedMythic ? 340f : 40f);
                float maxY = i <= 3 ? 210f : (SeaMaxY - 140f);

                float wx = 0f, wy = 200f;
                for (int tries = 0; tries < 35; tries++)
                {
                    wx = (float)(_rng.NextDouble() * 2.0 - 1.0) * (SeaHalfW - 150f);
                    wy = minY + (float)_rng.NextDouble() * (maxY - minY);
                    if (Dist(wx, wy, LighthouseX, LighthouseY) < LighthouseSafeRadius + 180f) continue;
                    bool bad = false;
                    for (int k = 0; k < Reefs.Count; k++)
                        if (Dist(wx, wy, Reefs[k].X, Reefs[k].Y) < Reefs[k].Radius + 115f) { bad = true; break; }
                    for (int k = 0; k < Wrecks.Count && !bad; k++)
                        if (Dist(wx, wy, Wrecks[k].X, Wrecks[k].Y) < 225f) { bad = true; break; }
                    if (!bad) break;
                }

                LootRarity tier;
                if (isGuaranteedMythic) tier = LootRarity.Mythic;
                else if (isGuaranteedChest) tier = LootRarity.Epic;
                else
                {
                    double r = _rng.NextDouble();
                    float depthBonus = Math.Max(0f, (wy + 200f) / 1100f) * 0.16f;
                    if (r < Zone.MythicChance + depthBonus) tier = LootRarity.Mythic;
                    else if (r < Zone.MythicChance + Zone.EpicChance + depthBonus) tier = LootRarity.Epic;
                    else if (r < 0.78) tier = LootRarity.Rare;
                    else tier = LootRarity.Common;
                }

                Wrecks.Add(new WreckNode
                {
                    Id = i,
                    X = wx,
                    Y = wy,
                    Tier = tier,
                    IsLockedChestWreck = isGuaranteedChest,
                    Revealed = true, // 全海域沉船均可视可规划，强化主动贪婪路线决策！
                    PulseSeed = (float)_rng.NextDouble() * 6.28f,
                });
            }

            // 3. 活跃海域怪物生态（开局第 2 秒就能迎面遭遇暗潮鱼怪，自动开炮打爆吸金币！）
            SpawnPatrolMob(BoatX - 135f, BoatY + 250f, SeaMonsterKind.Piranha);
            SpawnPatrolMob(BoatX + 150f, BoatY + 295f, SeaMonsterKind.Piranha);

            int extraPiranhas = 4 + Zone.Index * 2;
            for (int i = 0; i < extraPiranhas; i++)
            {
                float mx = (float)(_rng.NextDouble() * 2.0 - 1.0) * (SeaHalfW - 140f);
                float my = -160f + (float)_rng.NextDouble() * (SeaMaxY - (-160f) - 120f);
                SpawnPatrolMob(mx, my, SeaMonsterKind.Piranha);
            }

            // 在中北部高价值沉船旁配置「锯齿巨鲨守卫」
            int sharksPlaced = 0;
            for (int i = Wrecks.Count - 1; i >= 1 && sharksPlaced < 3 + Zone.Index; i--)
            {
                var w = Wrecks[i];
                float sx = Clamp(w.X + (sharksPlaced % 2 == 0 ? 110f : -110f), -SeaHalfW + 110f, SeaHalfW - 110f);
                float sy = Clamp(w.Y + 60f, -150f, SeaMaxY - 110f);
                SpawnPatrolMob(sx, sy, SeaMonsterKind.SawShark);
                sharksPlaced++;
            }

            // 4. v4.0 诡秘微恐活海域双名场面：移动幽灵宝船（中北海域巡游，击沉必爆大红+改装箱）+ 拟态假灯塔（中北迷雾伪装安全灯塔！）
            float gx = (_rng.NextDouble() > 0.5 ? 210f : -210f);
            var galleon = SpawnPatrolMob(gx, 360f, SeaMonsterKind.GhostGalleon);
            galleon.PatrolHomeX = 0f;
            galleon.PatrolHomeY = 390f;

            float mxMimic = gx > 0f ? -285f : 285f;
            var mimic = SpawnPatrolMob(mxMimic, 235f, SeaMonsterKind.MimicLighthouse);
            mimic.MimicDisguised = true;
            mimic.MimicRevealProgress = 0f;
        }

        SeaMonster SpawnPatrolMob(float x, float y, SeaMonsterKind kind)
        {
            int hp = kind switch
            {
                SeaMonsterKind.Piranha => 56 + Zone.Index * 24,
                SeaMonsterKind.SawShark => 155 + Zone.Index * 58,
                SeaMonsterKind.GhostGalleon => 460 + Zone.Index * 210,
                SeaMonsterKind.MimicLighthouse => 240 + Zone.Index * 90,
                _ => 460 + Zone.Index * 240,
            };
            float spd = kind switch
            {
                SeaMonsterKind.Piranha => 126f + Zone.Index * 10f,
                SeaMonsterKind.SawShark => 148f + Zone.Index * 12f,
                SeaMonsterKind.GhostGalleon => 78f + Zone.Index * 6f,
                SeaMonsterKind.MimicLighthouse => 162f + Zone.Index * 12f,
                _ => Zone.MonsterSpeed * 0.98f,
            };
            int bounty = kind switch
            {
                SeaMonsterKind.Piranha => 140 + Zone.Index * 70,
                SeaMonsterKind.SawShark => 480 + Zone.Index * 210,
                SeaMonsterKind.GhostGalleon => 2400 + Zone.Index * 950,
                SeaMonsterKind.MimicLighthouse => 1800 + Zone.Index * 720,
                _ => 2600 + Zone.Index * 1100,
            };
            float radius = kind switch
            {
                SeaMonsterKind.KrakenBoss => 58f,
                SeaMonsterKind.GhostGalleon => 64f,
                SeaMonsterKind.MimicLighthouse => 48f,
                SeaMonsterKind.SawShark => 42f,
                _ => 30f,
            };
            var m = new SeaMonster
            {
                Id = _nextEntityId++,
                Kind = kind,
                X = Clamp(x, -SeaHalfW + 85f, SeaHalfW - 85f),
                Y = Clamp(y, SeaMinY + 95f, SeaMaxY - 95f),
                AngleDeg = (float)(_rng.NextDouble() * 360.0),
                Hp = hp,
                MaxHp = hp,
                Speed = spd,
                Radius = radius,
                GoldBounty = bounty,
                Alive = kind != SeaMonsterKind.KrakenBoss,
                TelegraphTimer = kind == SeaMonsterKind.KrakenBoss ? BossTelegraphDuration : 0f,
                PatrolHomeX = x,
                PatrolHomeY = y,
                PatrolPhase = (float)(_rng.NextDouble() * 6.28),
            };
            Monsters.Add(m);
            return m;
        }

        public void SetBanner(string text, float duration = 2.4f)
        {
            LastEventBanner = text;
            EventBannerTimer = duration;
        }

        /// <summary>每帧仿真驱动。所有战斗/起吊/预警事件均写入 FrameEvents 供视图层表现。</summary>
        public void Step(float dt, float moveX, float moveY, out bool hitTakenThisFrame, out bool bossEventThisFrame)
        {
            hitTakenThisFrame = false;
            bossEventThisFrame = false;
            BrushedCliffThisFrame = false;
            FrameEvents.Clear();

            if (dt <= 0f) return;
            if (Phase == VoyagePhase.Extracted || Phase == VoyagePhase.LostAtSea || Phase == VoyagePhase.SinkingRescue)
                return;

            ElapsedTime += dt;
            if (EventBannerTimer > 0f) EventBannerTimer = Math.Max(0f, EventBannerTimer - dt);
            if (InvulnTimer > 0f) InvulnTimer = Math.Max(0f, InvulnTimer - dt);
            if (SonarCooldown > 0f) SonarCooldown = Math.Max(0f, SonarCooldown - dt);
            if (SonarWaveTimer > 0f) SonarWaveTimer = Math.Max(0f, SonarWaveTimer - dt);
            if (TurboTimer > 0f) TurboTimer = Math.Max(0f, TurboTimer - dt);
            if (TurboCooldown > 0f) TurboCooldown = Math.Max(0f, TurboCooldown - dt);
            if (FireCooldown > 0f) FireCooldown = Math.Max(0f, FireCooldown - dt);
            if (GoldenRevealTimer > 0f) GoldenRevealTimer = Math.Max(0f, GoldenRevealTimer - dt);

            float worldScale = Phase == VoyagePhase.Sailing ? 1.0f : (Phase == VoyagePhase.ModDraft ? 0.14f : 0.22f);

            // 1. 船体移动与实景绝壁边界平滑滑行 + 三阶海况波涛动力学 + 活体船舱羁绊 + 30s 血潮冲线
            if (Phase == VoyagePhase.Sailing)
            {
                RefreshCargoSynergies();
                RefreshSeaDangerState();
                StepBoatMovement(dt, moveX, moveY);
                StepOrbitMines(dt);
                StepLiveWreckHoisting(dt);
                if (Phase != VoyagePhase.Sailing) return;
                StepAutoHarpoonCannon();
                StepOverboardLoots(dt);
                if (Phase != VoyagePhase.Sailing) return;
                StepModCrates(dt);
                if (Phase != VoyagePhase.Sailing) return;
                StepLighthouseAndTidePressure(dt);
                StepBloodTideEscape(dt);
                RefreshSeaDangerState();
                StepStormLightning(dt);
                if (Phase != VoyagePhase.Sailing) return;
            }

            // 2. 弹道飞行与命中结算
            StepProjectiles(dt * worldScale);

            // 3. 磁吸金币飞船结算
            StepGoldOrbs(dt);

            // 4. 2.5 秒电影级深渊巨妖预警 & 生态刷新
            if (StepBossTelegraphsAndSpawns(dt * worldScale))
                bossEventThisFrame = true;

            // 5. 推进全部 3 阶海怪 AI 与碰撞
            if (StepMonsters(dt * worldScale))
                hitTakenThisFrame = true;
        }

        void StepBoatMovement(float dt, float moveX, float moveY)
        {
            float mag = (float)Math.Sqrt(moveX * moveX + moveY * moveY);
            float baseMaxSpeed = TurboTimer > 0f
                ? GameDefs.GetBoatTurboSpeed(Progress.EngineLevel)
                : GameDefs.GetBoatCruiseSpeed(Progress.EngineLevel);
            float maxSpeed = baseMaxSpeed * Synergies.EngineSpeedMultiplier;

            if (mag > 0.08f)
            {
                float nx = moveX / mag;
                float ny = moveY / mag;
                float targetDeg = (float)(Math.Atan2(ny, nx) * 180.0 / Math.PI);
                BoatHeadingDeg = LerpAngleDeg(BoatHeadingDeg, targetDeg, Math.Min(1f, dt * 10.5f));
                BoatSpeed = Lerp(BoatSpeed, maxSpeed * Math.Min(1f, mag), Math.Min(1f, dt * 9.0f));
            }
            else
            {
                BoatSpeed = Lerp(BoatSpeed, 0f, Math.Min(1f, dt * 7.5f));
            }

            float rad = BoatHeadingDeg * (float)(Math.PI / 180.0);
            float rawX = BoatX + (float)Math.Cos(rad) * BoatSpeed * dt;
            float rawY = BoatY + (float)Math.Sin(rad) * BoatSpeed * dt;

            // 1B. 波涛涌浪横摇漂流（浅湾平潮=0 绝对平稳，进入迷雾涌浪/血潮风暴后船身受真实风浪暗流推涌！）
            if (SeaDangerLevel >= 0.25f)
            {
                float swellAmp = Clamp((SeaDangerLevel - 0.22f) / 0.78f, 0f, 1f) * 34f;
                StormSwellX = (float)Math.Sin(ElapsedTime * 1.45f + BoatY * 0.0055f) * swellAmp;
                StormSwellY = (float)Math.Cos(ElapsedTime * 1.12f + BoatX * 0.0048f) * (swellAmp * 0.72f);
                // 仅在主动航行或风暴深海时施加体感涌浪漂流，避免静止锚泊误触
                float driftWeight = mag > 0.08f ? 1.0f : (SeaDangerLevel >= 0.58f ? 0.65f : 0.25f);
                rawX += StormSwellX * driftWeight * dt;
                rawY += StormSwellY * driftWeight * dt;
            }
            else
            {
                StormSwellX = 0f;
                StormSwellY = 0f;
            }

            // 1C. 传世大红深渊漩涡牵引：起吊大红沉船时，沉船下方苏醒狂暴暗潮漩涡产生切向旋流+温和回吸，迫使船长绕涡走位！
            if (ActiveMaelstromWreckId >= 0)
            {
                var mw = FindWreck(ActiveMaelstromWreckId);
                if (mw != null && !mw.Salvaged)
                {
                    float mx = mw.X - rawX;
                    float my = mw.Y - rawY;
                    float md = (float)Math.Sqrt(mx * mx + my * my);
                    if (md > 1f && md < WreckTetherMaxRadius + 80f)
                    {
                        float ux = mx / md;
                        float uy = my / md;
                        // 逆时针切向旋流 + 轻度向心吸力（活体船舱「引擎超频」可最高抵消 65% 漩涡拉扯！）
                        float resist = 1f - Synergies.MaelstromResist;
                        float swirl = 42f * resist;
                        float pull = (md > 125f ? 22f : 0f) * resist;
                        rawX += (-uy * swirl + ux * pull) * dt;
                        rawY += (ux * swirl + uy * pull) * dt;
                    }
                }
            }

            float minX = -SeaHalfW + CliffMarginX;
            float maxX = SeaHalfW - CliffMarginX;
            float minY = SeaMinY + CliffMarginY;
            float maxY = SeaMaxY - CliffMarginY;

            // 外海暗流弹性回推带（仿《渔帆暗涌》自然海界暗流，靠近外围环岛暗礁与浓雾时柔和回推而非生硬撞玻璃墙！）
            const float undertowBand = 58f;
            const float undertowPush = 140f;
            if (rawX < minX + undertowBand)
            {
                float t = Clamp((minX + undertowBand - rawX) / undertowBand, 0f, 1f);
                rawX += t * t * undertowPush * dt;
                if (t > 0.45f) BrushedCliffThisFrame = true;
            }
            else if (rawX > maxX - undertowBand)
            {
                float t = Clamp((rawX - (maxX - undertowBand)) / undertowBand, 0f, 1f);
                rawX -= t * t * undertowPush * dt;
                if (t > 0.45f) BrushedCliffThisFrame = true;
            }
            if (rawY < minY + undertowBand)
            {
                float t = Clamp((minY + undertowBand - rawY) / undertowBand, 0f, 1f);
                rawY += t * t * undertowPush * dt;
                if (t > 0.45f) BrushedCliffThisFrame = true;
            }
            else if (rawY > maxY - undertowBand)
            {
                float t = Clamp((rawY - (maxY - undertowBand)) / undertowBand, 0f, 1f);
                rawY -= t * t * undertowPush * dt;
                if (t > 0.45f) BrushedCliffThisFrame = true;
            }

            float nextX = Clamp(rawX, minX, maxX);
            float nextY = Clamp(rawY, minY, maxY);
            if (Math.Abs(rawX - nextX) > 0.5f || Math.Abs(rawY - nextY) > 0.5f)
                BrushedCliffThisFrame = true;

            // 中海玄武岩礁石平滑绕滑
            for (int i = 0; i < Reefs.Count; i++)
            {
                var rf = Reefs[i];
                float dx = nextX - rf.X;
                float dy = nextY - rf.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                float minDist = rf.Radius + BoatCollisionRadius;
                if (dist < minDist && dist > 0.001f)
                {
                    nextX = rf.X + (dx / dist) * minDist;
                    nextY = rf.Y + (dy / dist) * minDist;
                }
            }
            // 未打捞沉船实体船壳平滑绕行：防止拖网船直接压叠到沉船与起吊进度环上，始终拉出清晰紧绷锚链！
            for (int i = 0; i < Wrecks.Count; i++)
            {
                var w = Wrecks[i];
                if (w.Salvaged) continue;
                float dx = nextX - w.X;
                float dy = nextY - w.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                const float minWreckStandOff = 88f;
                if (dist < minWreckStandOff && dist > 0.001f)
                {
                    nextX = w.X + (dx / dist) * minWreckStandOff;
                    nextY = w.Y + (dy / dist) * minWreckStandOff;
                }
            }
            BoatX = Clamp(nextX, minX, maxX);
            BoatY = Clamp(nextY, minY, maxY);
        }

        public void PlaceBoatForShowcase(float x, float y, float headingDeg = 90f, int activeHoistWreckId = -1, float? forceDread = null)
        {
            BoatX = Clamp(x, -SeaHalfW + CliffMarginX, SeaHalfW - CliffMarginX);
            BoatY = Clamp(y, SeaMinY + CliffMarginY, SeaMaxY - CliffMarginY);
            BoatHeadingDeg = headingDeg;
            ActiveHoistWreckId = activeHoistWreckId;
            if (forceDread.HasValue) Dread = Clamp(forceDread.Value, 0f, 100f);
            var hw = FindWreck(activeHoistWreckId);
            ActiveMaelstromWreckId = (hw != null && !hw.Salvaged && hw.Tier == LootRarity.Mythic) ? hw.Id : -1;
            IsHoistUnderHighTension = hw != null && !hw.Salvaged && (hw.Tier == LootRarity.Mythic || Dist(BoatX, BoatY, hw.X, hw.Y) > 186f);
            RefreshSeaDangerState();
        }

        public void RefreshSeaDangerState()
        {
            // 1) 地理深度险度：南湾灯塔(-585..-300)=平静浅湾，中海(-120..+240)=迷雾涌浪，北海沟(+340..+880)=凶险风暴深渊
            float geo01 = Clamp((BoatY - (-300f)) / 820f, 0f, 1f);
            // 2) 贪婪负重险度：携带越昂贵的秘宝，暗潮越疯狂反扑！
            float greed01 = Clamp(TotalHaulValue / 22000f, 0f, 1f);
            // 3) 暗潮涨潮险度
            float dread01 = Clamp(Dread / 100f, 0f, 1f);
            // 4) 灯塔避风湾守护衰减：驶回南边灯塔避风湾时风平浪静、灯光重回澄明温暖！
            float distLight = Dist(BoatX, BoatY, LighthouseX, LighthouseY);
            float harborCalm = Clamp((distLight - (LighthouseSafeRadius * 0.88f)) / 215f, 0f, 1f);

            float rawDanger = Clamp(
                geo01 * 0.50f + dread01 * 0.36f + greed01 * 0.28f + (Hold.HasMythicLoot() ? 0.14f : 0f),
                0f, 1f);

            // 正在起吊传世大红沉船 或 已触发 30s 血潮封锁撤离时，海况推升至狂暴风暴态（冲回灯塔避风湾瞬间归于平静温暖！）
            if (ActiveMaelstromWreckId >= 0)
            {
                var mw = FindWreck(ActiveMaelstromWreckId);
                if (mw != null && !mw.Salvaged)
                    rawDanger = Math.Max(rawDanger, 0.78f);
                else
                    ActiveMaelstromWreckId = -1;
            }
            if (BloodTideEscapeActive)
                rawDanger = Math.Max(rawDanger, 0.80f);

            SeaDangerLevel = Clamp(rawDanger * harborCalm, 0f, 1f);
        }

        void StepStormLightning(float dt)
        {
            if (SeaDangerLevel < 0.52f)
            {
                _lightningTimer = Math.Max(_lightningTimer, 2.2f);
                return;
            }
            _lightningTimer -= dt;
            if (_lightningTimer <= 0f)
            {
                _lightningTimer = SeaDangerLevel >= 0.76f
                    ? (4.2f + (float)_rng.NextDouble() * 3.0f)
                    : (6.5f + (float)_rng.NextDouble() * 3.5f);
                float lx = Clamp(BoatX + (float)(_rng.NextDouble() * 2.0 - 1.0) * 240f, -SeaHalfW + 120f, SeaHalfW - 120f);
                float ly = Clamp(BoatY + 110f + (float)_rng.NextDouble() * 210f, SeaMinY + 200f, SeaMaxY - 90f);
                FrameEvents.Add(new SimCombatEvent
                {
                    Kind = SimEventKind.LightningStrike,
                    X = lx,
                    Y = ly,
                    Value = SeaStateTier,
                });
            }
        }

        void StepLiveWreckHoisting(float dt)
        {
            NearbyWreckId = -1;
            float bestDist = WreckLatchRadius;
            for (int i = 0; i < Wrecks.Count; i++)
            {
                var w = Wrecks[i];
                if (w.Salvaged) continue;
                float d = Dist(BoatX, BoatY, w.X, w.Y);
                if (d < bestDist)
                {
                    bestDist = d;
                    NearbyWreckId = w.Id;
                }
            }

            // 自动抛链挂载最近沉船（零点转盘 QTE，按宝物等级梯度递增挑战：浅湾古器轻松起吊 -> 秘箱引锯齿鲨伏击 -> 传世大红苏醒深渊漩涡+雷暴+巨妖守护！）
            WreckNode activeWreck = FindWreck(ActiveHoistWreckId);
            if (activeWreck == null || activeWreck.Salvaged || Dist(BoatX, BoatY, activeWreck.X, activeWreck.Y) > WreckTetherMaxRadius)
            {
                if (NearbyWreckId >= 0)
                {
                    ActiveHoistWreckId = NearbyWreckId;
                    activeWreck = FindWreck(ActiveHoistWreckId);
                    if (activeWreck != null)
                    {
                        bool isMythicWreck = activeWreck.Tier == LootRarity.Mythic;
                        bool isHeavyWreck = isMythicWreck || activeWreck.Tier == LootRarity.Epic || activeWreck.IsLockedChestWreck;
                        ActiveMaelstromWreckId = isMythicWreck ? activeWreck.Id : -1;

                        FrameEvents.Add(new SimCombatEvent
                        {
                            Kind = SimEventKind.HoistStarted,
                            X = activeWreck.X,
                            Y = activeWreck.Y,
                            Value = (int)activeWreck.Tier,
                            IsCrit = isMythicWreck,
                            Label = isMythicWreck
                                ? "大红沉船锁链！深渊漩涡苏醒！"
                                : (isHeavyWreck ? "重宝起吊！锯齿鲨群正在围攻！" : "锚链锁定，边打怪边起吊！")
                        });
                        if (isMythicWreck)
                        {
                            FrameEvents.Add(new SimCombatEvent
                            {
                                Kind = SimEventKind.MaelstromAwakened,
                                X = activeWreck.X,
                                Y = activeWreck.Y,
                                Label = "血潮漩涡苏醒！"
                            });
                            FrameEvents.Add(new SimCombatEvent
                            {
                                Kind = SimEventKind.LightningStrike,
                                X = activeWreck.X,
                                Y = activeWreck.Y + 120f,
                                Value = 2,
                            });
                            SetBanner("大红沉船！风暴漩涡苏醒，边绕涡边激战！", 2.6f);
                        }
                        else if (isHeavyWreck)
                        {
                            SetBanner("重宝起吊！守宝巨鲨正在扑来！", 2.2f);
                        }
                        AlertMonstersForHoist(activeWreck);
                    }
                }
                else
                {
                    ActiveHoistWreckId = -1;
                    ActiveMaelstromWreckId = -1;
                    activeWreck = null;
                }
            }

            // 未连接中的沉船起吊进度缓慢回落（重宝链条张力大，脱链后缓慢滑落，鼓励绕船缠斗！）
            for (int i = 0; i < Wrecks.Count; i++)
            {
                var w = Wrecks[i];
                if (w.Salvaged || w.Id == ActiveHoistWreckId) continue;
                float slipRate = (w.Tier == LootRarity.Mythic || w.Tier == LootRarity.Epic || w.IsLockedChestWreck) ? 0.14f : 0.22f;
                if (w.HoistProgress > 0f) w.HoistProgress = Math.Max(0f, w.HoistProgress - dt * slipRate);
            }

            if (activeWreck != null)
            {
                ActiveMaelstromWreckId = activeWreck.Tier == LootRarity.Mythic ? activeWreck.Id : -1;
                float distToWreck = Dist(BoatX, BoatY, activeWreck.X, activeWreck.Y);
                IsHoistUnderHighTension = activeWreck.Tier == LootRarity.Mythic || distToWreck > 186f;

                float tierMul = activeWreck.Tier == LootRarity.Mythic
                    ? 1.45f
                    : ((activeWreck.Tier == LootRarity.Epic || activeWreck.IsLockedChestWreck) ? 1.12f : 0.78f);
                int siphonLv = GetModLevel(SeaModKind.MagnetSiphon);
                float siphonBoost = siphonLv >= 2 ? 1.55f : (siphonLv == 1 ? 1.35f : 1.0f);
                float hoistDur = (GameDefs.GetLiveHoistDuration(Progress.WinchLevel) * tierMul) / siphonBoost;
                activeWreck.HoistProgress = Math.Min(1f, activeWreck.HoistProgress + dt / hoistDur);
                if (activeWreck.HoistProgress >= 1f)
                {
                    CompleteLiveHoist(activeWreck);
                }
            }
            else
            {
                ActiveMaelstromWreckId = -1;
                IsHoistUnderHighTension = false;
            }
        }

        void AlertMonstersForHoist(WreckNode w)
        {
            bool isMythic = w.Tier == LootRarity.Mythic;
            bool isHeavy = isMythic || w.Tier == LootRarity.Epic || w.IsLockedChestWreck;
            int maxAlert = isMythic ? 4 : (isHeavy ? 3 : 2);
            float alertRad = isMythic ? 720f : (isHeavy ? 620f : 520f);

            int alerted = 0;
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.TelegraphTimer > 0f) continue;
                if (Dist(m.X, m.Y, w.X, w.Y) <= alertRad)
                {
                    m.Alerted = true;
                    alerted++;
                    if (alerted >= maxAlert) break;
                }
            }

            // 按宝物层级精确配置护宝伏击，确保珍奇/大红绝非白捡！
            if (isMythic)
            {
                // 若当前场上尚无活跃或预警中的深渊巨妖，大红锁链瞬间唤醒 2.5s 红涡巨妖护宝！
                bool anyBossActive = false;
                for (int i = 0; i < Monsters.Count; i++)
                    if (Monsters[i].Kind == SeaMonsterKind.KrakenBoss && (Monsters[i].Alive || Monsters[i].TelegraphTimer > 0f))
                    { anyBossActive = true; break; }
                if (!anyBossActive && Dist(BoatX, BoatY, LighthouseX, LighthouseY) > LighthouseSafeRadius + 80f)
                {
                    _boss1Triggered = true;
                    SpawnBossWithTelegraph(Dread >= 65f);
                }
                if (CountAliveMinions() < 8)
                {
                    float ang = (float)(_rng.NextDouble() * Math.PI * 2.0);
                    var shark = SpawnPatrolMob(w.X + (float)Math.Cos(ang) * 340f, w.Y + (float)Math.Sin(ang) * 340f, SeaMonsterKind.SawShark);
                    shark.Alerted = true;
                }
            }
            else if (isHeavy && alerted < 2 && CountAliveMinions() < 8)
            {
                // 珍奇/秘箱沉船触发锯齿巨鲨护宝伏击
                float ang = (float)(_rng.NextDouble() * Math.PI * 2.0);
                var shark = SpawnPatrolMob(w.X + (float)Math.Cos(ang) * 360f, w.Y + (float)Math.Sin(ang) * 360f, SeaMonsterKind.SawShark);
                shark.Alerted = true;
            }
            else if (alerted == 0 && CountAliveMinions() < 7)
            {
                float ang = (float)(_rng.NextDouble() * Math.PI * 2.0);
                var mob = SpawnPatrolMob(w.X + (float)Math.Cos(ang) * 390f, w.Y + (float)Math.Sin(ang) * 390f, SeaMonsterKind.Piranha);
                mob.Alerted = true;
            }
        }

        void CompleteLiveHoist(WreckNode w)
        {
            w.Salvaged = true;
            w.HoistProgress = 1f;
            ActiveHoistWreckId = -1;
            ActiveMaelstromWreckId = -1;
            IsHoistUnderHighTension = false;

            LootDef lootDef = RollLootFromWreck(w, false);
            int val = (int)Math.Round(lootDef.BaseValue * Zone.ValueMultiplier);
            Dread = Math.Min(100f, Dread + lootDef.DreadAdded * Zone.DreadRateMultiplier);

            var item = Hold.CreateUnplacedItem(lootDef, val, false);
            AwardLootItem(item, w.X, w.Y);
        }

        void AwardLootItem(CargoLootItem item, float srcX, float srcY)
        {
            if (item.Def.Rarity == LootRarity.Mythic) GoldenRevealTimer = 0.85f;
            bool mustOpenDrawer = item.Def.Rarity == LootRarity.Mythic || item.Def.IsLockedChest;
            if (!mustOpenDrawer && Hold.TryAutoFit(item))
            {
                RefreshCargoSynergies();
                FrameEvents.Add(new SimCombatEvent
                {
                    Kind = SimEventKind.LootAutoPacked,
                    X = srcX,
                    Y = srcY,
                    Value = item.EstimatedValue,
                    Label = item.Def.Name,
                });
                SetBanner($"入舱：{item.Def.Name} ¥{item.EstimatedValue:N0}", 1.8f);
                return;
            }

            // 传世大红 / 秘锁黑铁箱 / 船舱满格 → 切入子弹时间实木船舱拼格爽感高潮！
            PendingLoot = item;
            Phase = VoyagePhase.CargoPacking;
            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.LootNeedsPacking,
                X = srcX,
                Y = srcY,
                Value = item.EstimatedValue,
                IsCrit = item.Def.Rarity == LootRarity.Mythic,
                Label = item.Def.Name,
            });
            SetBanner(item.Def.Rarity == LootRarity.Mythic
                ? $"大红！【{item.Def.Name}】¥{item.EstimatedValue:N0}"
                : $"船舱已满 · 请整理入舱", 2.2f);
        }

        void StepAutoHarpoonCannon()
        {
            if (FireCooldown > 0f) return;
            float range = GameDefs.GetCannonRange(Progress.WinchLevel) * (1f + Synergies.LanternRangeBonus * 0.45f);

            SeaMonster target = null;
            float bestDist = range;
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.TelegraphTimer > 0f || m.MimicDisguised) continue;
                float d = Dist(BoatX, BoatY, m.X, m.Y);
                if (d < bestDist)
                {
                    bestDist = d;
                    target = m;
                }
            }
            if (target == null) return;

            int rapidLv = GetModLevel(SeaModKind.RapidSalvo);
            int blastLv = GetModLevel(SeaModKind.CrimsonBlast);
            float intervalMul = rapidLv >= 2 ? 0.62f : (rapidLv == 1 ? 0.78f : 1.0f);
            FireCooldown = GameDefs.GetCannonFireInterval(Progress.WinchLevel) * intervalMul;

            int barrels = Math.Min(6, GameDefs.GetCannonBarrelCount(Progress.WinchLevel) + rapidLv);
            int baseDmg = (int)Math.Round(GameDefs.GetCannonDamage(Progress.WinchLevel) * Synergies.CannonDamageMultiplier);
            float critChance = 0.20f + (blastLv >= 2 ? 0.40f : (blastLv == 1 ? 0.25f : 0f));
            float baseAng = (float)(Math.Atan2(target.Y - BoatY, target.X - BoatX) * 180.0 / Math.PI);
            float spreadStep = barrels <= 2 ? 7.5f : 8.5f;

            for (int b = 0; b < barrels; b++)
            {
                float offsetDeg = (b - (barrels - 1) * 0.5f) * spreadStep;
                float angDeg = baseAng + offsetDeg;
                float rad = angDeg * (float)(Math.PI / 180.0);
                bool crit = _rng.NextDouble() < critChance;
                int dmg = crit ? (int)Math.Round(baseDmg * 1.55f) : baseDmg;

                Projectiles.Add(new HarpoonProjectile
                {
                    Id = _nextEntityId++,
                    X = BoatX + (float)Math.Cos(rad) * 42f,
                    Y = BoatY + (float)Math.Sin(rad) * 42f,
                    Vx = (float)Math.Cos(rad) * 790f,
                    Vy = (float)Math.Sin(rad) * 790f,
                    AngleDeg = angDeg,
                    Damage = dmg,
                    IsCrit = crit || Synergies.HasMythicCannonSplash || blastLv > 0,
                    Life = 0.76f,
                    Alive = true,
                });
            }

            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.HarpoonFired,
                X = BoatX,
                Y = BoatY,
                Value = barrels,
                IsCrit = Synergies.HasMythicCannonSplash || blastLv > 0,
            });
        }

        void StepProjectiles(float dt)
        {
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var p = Projectiles[i];
                if (!p.Alive) { Projectiles.RemoveAt(i); continue; }
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                p.Life -= dt;
                if (p.Life <= 0f || Math.Abs(p.X) > SeaHalfW || p.Y < SeaMinY || p.Y > SeaMaxY)
                {
                    p.Alive = false;
                    Projectiles.RemoveAt(i);
                    continue;
                }

                for (int j = 0; j < Monsters.Count; j++)
                {
                    var m = Monsters[j];
                    if (!m.Alive || m.TelegraphTimer > 0f || m.MimicDisguised) continue;
                    if (Dist(p.X, p.Y, m.X, m.Y) <= m.Radius + 16f)
                    {
                        p.Alive = false;
                        ApplyDamageToMonster(m, p.Damage, p.IsCrit, p.Vx, p.Vy, allowProc: true);
                        Projectiles.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        void ApplyDamageToMonster(SeaMonster m, int dmg, bool isCrit, float dirX, float dirY, bool allowProc = false)
        {
            if (!m.Alive || m.MimicDisguised) return;
            m.Hp = Math.Max(0, m.Hp - dmg);
            m.HitFlashTimer = 0.14f;
            if (m.Kind != SeaMonsterKind.GhostGalleon) m.Alerted = true;

            float mag = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
            if (mag > 0.1f && m.Kind != SeaMonsterKind.GhostGalleon)
            {
                float kb = m.Kind == SeaMonsterKind.KrakenBoss ? 7f : (m.Kind == SeaMonsterKind.SawShark ? 16f : 30f);
                m.X = Clamp(m.X + (dirX / mag) * kb, -SeaHalfW + 65f, SeaHalfW - 65f);
                m.Y = Clamp(m.Y + (dirY / mag) * kb, SeaMinY + 65f, SeaMaxY - 65f);
            }

            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.MonsterHit,
                X = m.X,
                Y = m.Y,
                Value = dmg,
                IsCrit = isCrit,
            });

            if (m.Hp <= 0)
            {
                KillMonster(m);
            }

            // 局内改造 & 活体船舱主炮羁绊二次特效（连锁雷叉弹射 + 爆裂炎弹/大红主炮范围溅射！）
            if (allowProc)
            {
                int chainLv = GetModLevel(SeaModKind.ChainLightning);
                if (chainLv > 0)
                {
                    int maxArcs = chainLv >= 2 ? 3 : 2;
                    int arcDmg = (int)Math.Round(dmg * (chainLv >= 2 ? 0.85f : 0.65f));
                    int jumped = 0;
                    for (int k = 0; k < Monsters.Count && jumped < maxArcs; k++)
                    {
                        var o = Monsters[k];
                        if (o.Id == m.Id || !o.Alive || o.TelegraphTimer > 0f || o.MimicDisguised) continue;
                        if (Dist(m.X, m.Y, o.X, o.Y) <= 275f)
                        {
                            FrameEvents.Add(new SimCombatEvent
                            {
                                Kind = SimEventKind.ChainLightningArc,
                                AuxX = m.X,
                                AuxY = m.Y,
                                X = o.X,
                                Y = o.Y,
                                Value = arcDmg,
                            });
                            ApplyDamageToMonster(o, arcDmg, false, o.X - m.X, o.Y - m.Y, allowProc: false);
                            jumped++;
                        }
                    }
                }

                int blastLv = GetModLevel(SeaModKind.CrimsonBlast);
                if (blastLv > 0 || Synergies.HasMythicCannonSplash)
                {
                    float splashRad = blastLv >= 2 ? 120f : (blastLv == 1 ? 92f : 82f);
                    float splashRatio = blastLv >= 2 ? 0.78f : 0.58f;
                    int splashDmg = Math.Max(12, (int)Math.Round(dmg * splashRatio));
                    FrameEvents.Add(new SimCombatEvent
                    {
                        Kind = SimEventKind.MineExploded,
                        X = m.X,
                        Y = m.Y,
                        Value = splashDmg,
                        IsCrit = false, // 轻量溅射爆闪
                    });
                    for (int k = 0; k < Monsters.Count; k++)
                    {
                        var o = Monsters[k];
                        if (o.Id == m.Id || !o.Alive || o.TelegraphTimer > 0f || o.MimicDisguised) continue;
                        if (Dist(m.X, m.Y, o.X, o.Y) <= splashRad)
                            ApplyDamageToMonster(o, splashDmg, false, o.X - m.X, o.Y - m.Y, allowProc: false);
                    }
                }
            }
        }

        void KillMonster(SeaMonster m)
        {
            m.Alive = false;
            MonstersKilled++;

            // 满级「深海磁吸」每斩 5 怪修复 +1 船体耐久！
            if (GetModLevel(SeaModKind.MagnetSiphon) >= 2 && HullHp < MaxHullHp)
            {
                _siphonKillCounter++;
                if (_siphonKillCounter >= 5)
                {
                    _siphonKillCounter = 0;
                    HullHp = Math.Min(MaxHullHp, HullHp + 1);
                    SetBanner("磁吸虹吸！耐久 +1", 1.8f);
                }
            }

            string mobName = m.Kind switch
            {
                SeaMonsterKind.KrakenBoss => "深渊巨妖",
                SeaMonsterKind.GhostGalleon => "幽灵宝船",
                SeaMonsterKind.MimicLighthouse => "拟态灯妖",
                SeaMonsterKind.SawShark => "锯齿巨鲨",
                _ => "暗潮鱼怪",
            };
            bool isBig = m.Kind == SeaMonsterKind.KrakenBoss || m.Kind == SeaMonsterKind.GhostGalleon || m.Kind == SeaMonsterKind.MimicLighthouse;

            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.MonsterKilled,
                X = m.X,
                Y = m.Y,
                Value = m.GoldBounty,
                IsCrit = isBig,
                Label = mobName,
            });

            // 爆出磁吸金币球自动飞入战船！
            int orbCount = m.Kind == SeaMonsterKind.GhostGalleon ? 7 : (m.Kind == SeaMonsterKind.KrakenBoss ? 5 : (m.Kind == SeaMonsterKind.MimicLighthouse ? 4 : (m.Kind == SeaMonsterKind.SawShark ? 3 : 2)));
            int perOrb = Math.Max(40, m.GoldBounty / orbCount);
            for (int k = 0; k < orbCount; k++)
            {
                float ang = (float)(k * (Math.PI * 2.0 / orbCount) + _rng.NextDouble() * 0.5);
                GoldOrbs.Add(new GoldOrb
                {
                    Id = _nextEntityId++,
                    X = m.X,
                    Y = m.Y,
                    Vx = (float)Math.Cos(ang) * 155f,
                    Vy = (float)Math.Sin(ang) * 155f,
                    Age = 0f,
                    Amount = k == 0 ? (m.GoldBounty - perOrb * (orbCount - 1)) : perOrb,
                    Alive = true,
                });
            }

            // 击杀锯齿巨鲨 / 幽灵宝船 / 拟态灯妖 / 每第 3 只怪 -> 海面掉落「深海改装箱」（驶过即触发 3 选 1 构筑！）
            bool shouldDropModCrate = (ModDraftsCompleted + ModCrates.Count) < 3 && (
                m.Kind == SeaMonsterKind.GhostGalleon
                || m.Kind == SeaMonsterKind.MimicLighthouse
                || m.Kind == SeaMonsterKind.SawShark
                || (MonstersKilled == 3 || MonstersKilled == 7));
            if (shouldDropModCrate)
            {
                ModCrates.Add(new ModCrateDrop
                {
                    Id = _nextEntityId++,
                    X = Clamp(m.X + 35f, -SeaHalfW + 100f, SeaHalfW - 100f),
                    Y = Clamp(m.Y - 25f, SeaMinY + 140f, SeaMaxY - 120f),
                    Age = 0f,
                    Alive = true,
                });
            }

            if (m.Kind == SeaMonsterKind.GhostGalleon)
            {
                GoldenRevealTimer = 0.90f;
                FrameEvents.Add(new SimCombatEvent
                {
                    Kind = SimEventKind.GhostGalleonSunk,
                    X = m.X,
                    Y = m.Y,
                    Value = m.GoldBounty,
                    IsCrit = true,
                    Label = "幽灵宝船沉没！爆出传世大红！",
                });
                var mythicDef = RollBossMythicLoot();
                int mythicVal = (int)Math.Round(mythicDef.BaseValue * Zone.ValueMultiplier * 1.20f);
                var galleonLoot = Hold.CreateUnplacedItem(mythicDef, mythicVal, true);
                SetBanner($"击沉幽灵宝船！爆大红【{mythicDef.Name}】！", 2.8f);
                AwardLootItem(galleonLoot, m.X, m.Y);
            }
            else if (m.Kind == SeaMonsterKind.MimicLighthouse)
            {
                var epicDef = RollLootFromWreck(new WreckNode { Tier = LootRarity.Epic }, false);
                int epicVal = (int)Math.Round(epicDef.BaseValue * Zone.ValueMultiplier * 1.25f);
                var mimicLoot = Hold.CreateUnplacedItem(epicDef, epicVal, true);
                SetBanner($"反杀拟态灯妖！双倍赏金 +【{epicDef.Name}】！", 2.6f);
                AwardLootItem(mimicLoot, m.X, m.Y);
            }
            else if (m.Kind == SeaMonsterKind.KrakenBoss)
            {
                BossesKilled++;
                Dread = Math.Max(0f, Dread - 38f);
                // 屠杀深渊巨妖 BOSS 必掉传世大红战利品！
                var mythicDef = RollBossMythicLoot();
                int mythicVal = (int)Math.Round(mythicDef.BaseValue * Zone.ValueMultiplier * 1.15f);
                var bossLoot = Hold.CreateUnplacedItem(mythicDef, mythicVal, true);
                SetBanner($"屠妖大红！【{mythicDef.Name}】+¥{m.GoldBounty:N0}", 2.6f);
                AwardLootItem(bossLoot, m.X, m.Y);
            }
        }

        void StepOrbitMines(float dt)
        {
            int mineLv = GetModLevel(SeaModKind.OrbitMines);
            int targetCount = mineLv >= 2 ? 4 : (mineLv == 1 ? 2 : 0);
            if (targetCount == 0)
            {
                if (OrbitMines.Count > 0) OrbitMines.Clear();
                return;
            }
            while (OrbitMines.Count < targetCount)
                OrbitMines.Add(new OrbitMine { Index = OrbitMines.Count });
            while (OrbitMines.Count > targetCount)
                OrbitMines.RemoveAt(OrbitMines.Count - 1);

            _orbitMineBaseAngle += dt * 2.35f;
            float orbitRad = 122f;
            int mineDmg = mineLv >= 2 ? 155 : 105;

            for (int i = 0; i < OrbitMines.Count; i++)
            {
                var mine = OrbitMines[i];
                if (mine.Cooldown > 0f) mine.Cooldown = Math.Max(0f, mine.Cooldown - dt);
                mine.AngleRad = _orbitMineBaseAngle + i * ((float)(Math.PI * 2.0) / targetCount);
                mine.X = BoatX + (float)Math.Cos(mine.AngleRad) * orbitRad;
                mine.Y = BoatY + (float)Math.Sin(mine.AngleRad) * orbitRad;
                if (!mine.Ready) continue;

                for (int j = 0; j < Monsters.Count; j++)
                {
                    var m = Monsters[j];
                    if (!m.Alive || m.TelegraphTimer > 0f || m.MimicDisguised) continue;
                    if (Dist(mine.X, mine.Y, m.X, m.Y) <= m.Radius + 30f)
                    {
                        mine.Cooldown = 3.2f;
                        FrameEvents.Add(new SimCombatEvent
                        {
                            Kind = SimEventKind.MineExploded,
                            X = mine.X,
                            Y = mine.Y,
                            Value = mineDmg,
                            IsCrit = true,
                        });
                        // 范围引爆周边全部海怪！
                        for (int k = 0; k < Monsters.Count; k++)
                        {
                            var o = Monsters[k];
                            if (!o.Alive || o.TelegraphTimer > 0f || o.MimicDisguised) continue;
                            if (Dist(mine.X, mine.Y, o.X, o.Y) <= 125f)
                                ApplyDamageToMonster(o, mineDmg, true, o.X - mine.X, o.Y - mine.Y, allowProc: false);
                        }
                        break;
                    }
                }
            }
        }

        void StepOverboardLoots(float dt)
        {
            int siphonLv = GetModLevel(SeaModKind.MagnetSiphon);
            float pullRad = siphonLv > 0 ? 185f : 112f;
            for (int i = OverboardLoots.Count - 1; i >= 0; i--)
            {
                var ob = OverboardLoots[i];
                if (!ob.Alive) { OverboardLoots.RemoveAt(i); continue; }
                ob.Life -= dt;
                if (ob.Life <= 0f)
                {
                    ob.Alive = false;
                    OverboardLoots.RemoveAt(i);
                    SetBanner($"落海宝物【{ob.Item.Def.Name}】沉入深渊...", 2.0f);
                    continue;
                }
                float dx = BoatX - ob.X;
                float dy = BoatY - ob.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= 62f)
                {
                    ob.Alive = false;
                    OverboardLoots.RemoveAt(i);
                    if (Hold.TryAutoFit(ob.Item))
                    {
                        RefreshCargoSynergies();
                        FrameEvents.Add(new SimCombatEvent
                        {
                            Kind = SimEventKind.LootRecovered,
                            X = BoatX,
                            Y = BoatY,
                            Value = ob.Item.EstimatedValue,
                            Label = ob.Item.Def.Name,
                        });
                        SetBanner($"失而复得！抢回【{ob.Item.Def.Name}】！", 2.0f);
                    }
                    else
                    {
                        AwardLootItem(ob.Item, BoatX, BoatY);
                    }
                    continue;
                }
                if (d <= pullRad && d > 1f)
                {
                    float spd = siphonLv > 0 ? 280f : 165f;
                    ob.X += (dx / d) * spd * dt;
                    ob.Y += (dy / d) * spd * dt;
                }
            }
        }

        void StepModCrates(float dt)
        {
            float grabRad = GetModLevel(SeaModKind.MagnetSiphon) > 0 ? 180f : 120f;
            for (int i = ModCrates.Count - 1; i >= 0; i--)
            {
                var cr = ModCrates[i];
                if (!cr.Alive) { ModCrates.RemoveAt(i); continue; }
                cr.Age += dt;
                // 掉落后 0.55s 落水弹跳展示期，让玩家清楚看到发光改装箱落水再自然吸入触发 3 选 1！
                if (cr.Age < 0.55f) continue;
                float dx = BoatX - cr.X;
                float dy = BoatY - cr.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= 56f)
                {
                    cr.Alive = false;
                    ModCrates.RemoveAt(i);
                    TriggerModDraftNow();
                    return;
                }
                if (d <= grabRad && d > 1f)
                {
                    cr.X += (dx / d) * 210f * dt;
                    cr.Y += (dy / d) * 210f * dt;
                }
            }
        }

        public bool TriggerModDraftNow()
        {
            if (Phase != VoyagePhase.Sailing && Phase != VoyagePhase.ModDraft) return false;
            PendingModChoices.Clear();
            var pool = new List<SeaModKind>();
            for (int i = 0; i < GameDefs.SeaMods.Length; i++)
            {
                var k = GameDefs.SeaMods[i].Kind;
                if (GetModLevel(k) < 2) pool.Add(k);
            }
            if (pool.Count == 0) return false;
            while (PendingModChoices.Count < 3 && pool.Count > 0)
            {
                int idx = _rng.Next(pool.Count);
                PendingModChoices.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            Phase = VoyagePhase.ModDraft;
            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.ModDraftReady,
                X = BoatX,
                Y = BoatY,
                Value = PendingModChoices.Count,
            });
            return true;
        }

        public bool ChooseSeaMod(int choiceIndex)
        {
            if (Phase != VoyagePhase.ModDraft || choiceIndex < 0 || choiceIndex >= PendingModChoices.Count)
                return false;
            var picked = PendingModChoices[choiceIndex];
            int newLv = Math.Min(2, GetModLevel(picked) + 1);
            ActiveMods[picked] = newLv;
            ModDraftsCompleted++;
            PendingModChoices.Clear();
            Phase = VoyagePhase.Sailing;
            var def = GameDefs.GetSeaMod(picked);
            SetBanner($"改装生效：【{def.Name} Lv.{newLv}】！", 2.2f);
            return true;
        }

        public void TryActivateBloodTideEscape()
        {
            if (BloodTideEscapeActive) return;
            if (!Hold.HasMythicLoot()) return;
            if (Dist(BoatX, BoatY, LighthouseX, LighthouseY) <= LighthouseSafeRadius + 40f) return;

            BloodTideEscapeActive = true;
            BloodTideEscapeTimer = 30.0f;
            AbyssalOverdrive = false;
            Dread = Math.Max(Dread, 74f);
            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.BloodTideEscapeStarted,
                X = BoatX,
                Y = BoatY,
                Value = 30,
                Label = "大红入舱！30s 血潮封锁 · 速冲南湾灯塔！",
            });
            SetBanner("血潮封锁 30s · 全速冲回灯塔 +30% 赏金！", 3.0f);

            // 若场上尚无活跃/预警巨妖，立刻召唤一只狂暴深渊巨妖追击制造电影级冲线高潮！
            bool hasBoss = false;
            for (int i = 0; i < Monsters.Count; i++)
                if (Monsters[i].Kind == SeaMonsterKind.KrakenBoss && (Monsters[i].Alive || Monsters[i].TelegraphTimer > 0f))
                { hasBoss = true; break; }
            if (!hasBoss)
            {
                _boss1Triggered = true;
                SpawnBossWithTelegraph(true);
            }
        }

        void StepBloodTideEscape(float dt)
        {
            if (!BloodTideEscapeActive)
            {
                if (Hold.HasMythicLoot()) TryActivateBloodTideEscape();
                return;
            }
            if (BloodTideEscapeTimer > 0f)
            {
                BloodTideEscapeTimer = Math.Max(0f, BloodTideEscapeTimer - dt);
                if (BloodTideEscapeTimer <= 0f)
                {
                    AbyssalOverdrive = true;
                    SetBanner("血潮超时！深渊狂怒全速追杀！", 2.6f);
                }
            }
        }

        void StepGoldOrbs(float dt)
        {
            for (int i = GoldOrbs.Count - 1; i >= 0; i--)
            {
                var o = GoldOrbs[i];
                if (!o.Alive) { GoldOrbs.RemoveAt(i); continue; }
                o.Age += dt;
                if (o.Age < 0.22f)
                {
                    o.X += o.Vx * dt;
                    o.Y += o.Vy * dt;
                    o.Vx *= 0.90f;
                    o.Vy *= 0.90f;
                }
                else
                {
                    float dx = BoatX - o.X;
                    float dy = BoatY - o.Y;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d <= 44f || o.Age > 2.4f)
                    {
                        RunBonusGold += o.Amount;
                        o.Alive = false;
                        FrameEvents.Add(new SimCombatEvent
                        {
                            Kind = SimEventKind.CoinCollected,
                            X = BoatX,
                            Y = BoatY,
                            Value = o.Amount,
                        });
                        GoldOrbs.RemoveAt(i);
                        continue;
                    }
                    float pullMul = GetModLevel(SeaModKind.MagnetSiphon) > 0 ? 1.85f : 1.0f;
                    float pull = (480f + o.Age * 520f) * pullMul;
                    o.X += (dx / d) * pull * dt;
                    o.Y += (dy / d) * pull * dt;
                }
            }
        }

        void StepLighthouseAndTidePressure(float dt)
        {
            float dLight = Dist(BoatX, BoatY, LighthouseX, LighthouseY);
            if (dLight <= LighthouseSafeRadius)
            {
                Dread = Math.Max(0f, Dread - dt * 14f);
                if (Hold.Items.Count > 0 || RunBonusGold > 0)
                {
                    ExtractCharge = Math.Min(1f, ExtractCharge + dt / 0.72f);
                    if (ExtractCharge >= 1f)
                    {
                        if (BloodTideEscapeActive && BloodTideEscapeTimer > 0f)
                            EscapeBonusGold = (int)Math.Round(Hold.ComputeTotalEstimatedValue() * 0.30f);
                        Phase = VoyagePhase.Extracted;
                        SetBanner(EscapeBonusGold > 0 ? $"绝命突围成功！+¥{EscapeBonusGold:N0} 赏金！" : "灯塔安全撤离！", 2.2f);
                    }
                }
                else
                {
                    ExtractCharge = 0f;
                }
            }
            else
            {
                ExtractCharge = Math.Max(0f, ExtractCharge - dt * 2.8f);
                // 清晰递增的暗潮涨潮压力（越往北深水区 & 携带宝物越多，暗潮攀升越快！）
                float northFactor = BoatY > 220f ? 1.55f : 1.0f;
                float greedRate = Hold.HasMythicLoot() ? 2.25f : (TotalHaulValue > 1500 ? 1.25f : 0.75f);
                Dread = Math.Min(100f, Dread + greedRate * northFactor * Zone.DreadRateMultiplier * dt);
            }
        }

        bool StepBossTelegraphsAndSpawns(float dt)
        {
            bool bossEvt = false;

            // Boss #1：怨气 >= 42% 或 航行满 30 秒，先进入 2.5 秒猩红沸腾红涡预警！
            if (!_boss1Triggered && (Dread >= 42f || ElapsedTime >= 30f) && Dist(BoatX, BoatY, LighthouseX, LighthouseY) > LighthouseSafeRadius + 40f)
            {
                _boss1Triggered = true;
                SpawnBossWithTelegraph(false);
                bossEvt = true;
            }
            // Boss #2：血潮狂暴（怨气 >= 78% 或 航行满 68 秒）
            if (!_boss2Triggered && (Dread >= 78f || ElapsedTime >= 68f) && Dist(BoatX, BoatY, LighthouseX, LighthouseY) > LighthouseSafeRadius + 40f)
            {
                _boss2Triggered = true;
                SpawnBossWithTelegraph(true);
                bossEvt = true;
            }

            // 倒计时推进正在预警中的深渊巨妖 → 2.5s 结束破水现身！
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (m.TelegraphTimer > 0f)
                {
                    m.TelegraphTimer = Math.Max(0f, m.TelegraphTimer - dt);
                    if (m.TelegraphTimer <= 0f)
                    {
                        m.Alive = true;
                        m.Alerted = true;
                        bossEvt = true;
                        FrameEvents.Add(new SimCombatEvent
                        {
                            Kind = SimEventKind.BossBreached,
                            X = m.X,
                            Y = m.Y,
                            Label = "深渊巨妖破水而出！"
                        });
                        FrameEvents.Add(new SimCombatEvent
                        {
                            Kind = SimEventKind.LightningStrike,
                            X = m.X,
                            Y = m.Y + 90f,
                            Value = 2,
                        });
                        SetBanner("深渊巨妖破水而出！", 2.4f);
                    }
                }
            }

            // 维持海域活态小怪生态（清光后缓慢从北暗潮补充）
            _respawnCheckTimer += dt;
            if (_respawnCheckTimer >= 6.5f)
            {
                _respawnCheckTimer = 0f;
                if (CountAliveMinions() < 4)
                {
                    float sx = (float)(_rng.NextDouble() * 2.0 - 1.0) * (SeaHalfW - 140f);
                    float sy = Clamp(BoatY + 380f, 0f, SeaMaxY - 120f);
                    SpawnPatrolMob(sx, sy, Dread >= 45f ? SeaMonsterKind.SawShark : SeaMonsterKind.Piranha);
                }
            }

            return bossEvt;
        }

        public SeaMonster SpawnBossWithTelegraph(bool frenzy)
        {
            float ang = (float)(_rng.NextDouble() * Math.PI * 0.9 + Math.PI * 0.05);
            float dist = 390f;
            float bx = Clamp(BoatX + (float)Math.Cos(ang) * dist, -SeaHalfW + 120f, SeaHalfW - 120f);
            float by = Clamp(BoatY + (float)Math.Sin(ang) * dist, -120f, SeaMaxY - 120f);
            var boss = SpawnPatrolMob(bx, by, SeaMonsterKind.KrakenBoss);
            boss.IsAbyssalFrenzy = frenzy;
            boss.TelegraphTimer = BossTelegraphDuration;
            boss.Alive = false;

            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.BossTelegraph,
                X = boss.X,
                Y = boss.Y,
                Label = frenzy ? "【血潮狂暴】第二只深渊巨妖正在破水而出！" : "【深渊预警】巨妖嗅到宝气正在沸水浮现！",
            });
            SetBanner(frenzy ? "血潮狂暴 · 巨妖来袭！" : "红涡预警 · 巨妖 2.5s 破水！", 2.6f);
            return boss;
        }

        bool StepMonsters(float dt)
        {
            bool hitBoat = false;
            float dBoatToLight = Dist(BoatX, BoatY, LighthouseX, LighthouseY);
            bool boatSafeInHarbor = dBoatToLight <= LighthouseSafeRadius + 18f;

            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (m.HitFlashTimer > 0f) m.HitFlashTimer = Math.Max(0f, m.HitFlashTimer - dt);
                if (!m.Alive || m.TelegraphTimer > 0f) continue;

                if (m.AttackCooldown > 0f) m.AttackCooldown = Math.Max(0f, m.AttackCooldown - dt);
                if (m.StunTimer > 0f)
                {
                    m.StunTimer = Math.Max(0f, m.StunTimer - dt);
                    continue;
                }

                float dx = BoatX - m.X;
                float dy = BoatY - m.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);

                // A. 深海拟态假灯塔逻辑：探照灯光束稳照 0.85s（或贴近 185px）即刻撕破伪装化为拟态灯妖！
                if (m.Kind == SeaMonsterKind.MimicLighthouse && m.MimicDisguised)
                {
                    float headRad = BoatHeadingDeg * (float)(Math.PI / 180.0);
                    float fx = (float)Math.Cos(headRad);
                    float fy = (float)Math.Sin(headRad);
                    float toMx = m.X - BoatX;
                    float toMy = m.Y - BoatY;
                    float cosAng = d > 1f ? ((toMx * fx + toMy * fy) / d) : 1f;
                    float beamRange = 430f * (1f + Synergies.LanternRangeBonus);
                    bool inLight = d <= beamRange && cosAng >= 0.68f;
                    if (inLight || d <= 185f)
                    {
                        float revRate = (Synergies.LanternPowerTier >= 2 ? 2.1f : (Synergies.LanternPowerTier == 1 ? 1.55f : 1.18f));
                        m.MimicRevealProgress = Math.Min(1f, m.MimicRevealProgress + dt * revRate);
                        if (m.MimicRevealProgress >= 1f)
                        {
                            m.MimicDisguised = false;
                            m.Alerted = true;
                            FrameEvents.Add(new SimCombatEvent
                            {
                                Kind = SimEventKind.MimicExposed,
                                X = m.X,
                                Y = m.Y,
                                Label = "识破拟态假灯塔！快开火反杀！",
                            });
                            SetBanner("识破拟态假灯塔！击杀爆双倍赏金！", 2.6f);
                        }
                    }
                    else
                    {
                        m.MimicRevealProgress = Math.Max(0f, m.MimicRevealProgress - dt * 0.4f);
                    }
                    continue;
                }

                // B. 移动幽灵宝船：沿中北海域大椭圆匀速巡航，供玩家围追拦截击沉爆大红！
                if (m.Kind == SeaMonsterKind.GhostGalleon)
                {
                    m.PatrolPhase += dt * 0.34f;
                    float tx = m.PatrolHomeX + (float)Math.Cos(m.PatrolPhase) * 340f;
                    float ty = m.PatrolHomeY + (float)Math.Sin(m.PatrolPhase * 0.85f) * 140f;
                    float gdx = tx - m.X;
                    float gdy = ty - m.Y;
                    float gd = (float)Math.Sqrt(gdx * gdx + gdy * gdy);
                    if (gd > 4f)
                    {
                        m.X = Clamp(m.X + (gdx / gd) * m.Speed * dt, -SeaHalfW + 100f, SeaHalfW - 100f);
                        m.Y = Clamp(m.Y + (gdy / gd) * m.Speed * dt, 60f, SeaMaxY - 120f);
                        m.AngleDeg = (float)(Math.Atan2(gdy, gdx) * 180.0 / Math.PI);
                    }
                    continue;
                }

                // 警戒半径判定（靠近或受击或起吊噪音触发追击）
                float aggroDist = m.Kind == SeaMonsterKind.KrakenBoss ? 1800f : (m.Kind == SeaMonsterKind.SawShark ? 390f : 310f);
                if (d <= aggroDist) m.Alerted = true;

                if (boatSafeInHarbor)
                {
                    // 灯塔安全光圈驱散海怪：不敢扑入港湾
                    float lx = m.X - LighthouseX;
                    float ly = m.Y - LighthouseY;
                    float ld = Math.Max(1f, (float)Math.Sqrt(lx * lx + ly * ly));
                    if (ld < LighthouseSafeRadius + 145f)
                    {
                        m.X = Clamp(m.X + (lx / ld) * 145f * dt, -SeaHalfW + 65f, SeaHalfW - 65f);
                        m.Y = Clamp(m.Y + (ly / ld) * 145f * dt, SeaMinY + 65f, SeaMaxY - 65f);
                    }
                    continue;
                }

                if (m.Alerted && d > 1f)
                {
                    float overdriveMul = AbyssalOverdrive ? 1.28f : 1.0f;
                    float spd = m.Speed * overdriveMul * (m.Kind == SeaMonsterKind.KrakenBoss && Dread >= 78f ? 1.18f : 1.0f);
                    m.X = Clamp(m.X + (dx / d) * spd * dt, -SeaHalfW + 65f, SeaHalfW - 65f);
                    m.Y = Clamp(m.Y + (dy / d) * spd * dt, SeaMinY + 65f, SeaMaxY - 65f);
                    m.AngleDeg = (float)(Math.Atan2(dy, dx) * 180.0 / Math.PI);
                }
                else
                {
                    // 巡逻小怪绕老巢悠闲游弋，海面永远生机勃勃
                    m.PatrolPhase += dt * 1.15f;
                    float tx = m.PatrolHomeX + (float)Math.Cos(m.PatrolPhase) * 95f;
                    float ty = m.PatrolHomeY + (float)Math.Sin(m.PatrolPhase * 0.8f) * 75f;
                    float pdx = tx - m.X;
                    float pdy = ty - m.Y;
                    float pd = (float)Math.Sqrt(pdx * pdx + pdy * pdy);
                    if (pd > 4f)
                    {
                        float pspd = m.Speed * 0.45f;
                        m.X = Clamp(m.X + (pdx / pd) * pspd * dt, -SeaHalfW + 65f, SeaHalfW - 65f);
                        m.Y = Clamp(m.Y + (pdy / pd) * pspd * dt, SeaMinY + 65f, SeaMaxY - 65f);
                        m.AngleDeg = (float)(Math.Atan2(pdy, pdx) * 180.0 / Math.PI);
                    }
                }

                // 扑击碰撞船体（若装备「破浪撞角」且处于涡轮加速冲刺中 -> 反撞碾飞海怪零掉血！）
                if (d < m.Radius + BoatCollisionRadius - 6f && m.AttackCooldown <= 0f)
                {
                    int ramLv = GetModLevel(SeaModKind.RamProw);
                    if (ramLv > 0 && TurboTimer > 0f)
                    {
                        int ramDmg = ramLv >= 2 ? 260 : 150;
                        m.AttackCooldown = 1.2f;
                        m.StunTimer = 1.3f;
                        InvulnTimer = Math.Max(InvulnTimer, 0.55f);
                        if (d > 0.1f)
                        {
                            m.X = Clamp(m.X - (dx / d) * 175f, -SeaHalfW + 65f, SeaHalfW - 65f);
                            m.Y = Clamp(m.Y - (dy / d) * 175f, SeaMinY + 65f, SeaMaxY - 65f);
                        }
                        FrameEvents.Add(new SimCombatEvent
                        {
                            Kind = SimEventKind.RamImpact,
                            X = m.X,
                            Y = m.Y,
                            Value = ramDmg,
                            IsCrit = true,
                        });
                        ApplyDamageToMonster(m, ramDmg, true, -dx, -dy, allowProc: false);
                        continue;
                    }

                    if (InvulnTimer > 0f) continue;

                    m.AttackCooldown = m.Kind == SeaMonsterKind.KrakenBoss ? 2.1f : 1.85f;
                    InvulnTimer = 1.35f;
                    HullHp = Math.Max(0, HullHp - 1);
                    hitBoat = true;
                    FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.BoatHit, X = BoatX, Y = BoatY, Value = 1 });

                    if (d > 0.1f)
                    {
                        m.X = Clamp(m.X - (dx / d) * 105f, -SeaHalfW + 65f, SeaHalfW - 65f);
                        m.Y = Clamp(m.Y - (dy / d) * 105f, SeaMinY + 65f, SeaMaxY - 65f);
                    }

                    // 《渔帆暗涌》式真实物理痛感：巨妖/巨鲨重击时若船舱有 >=2 件宝物，震落 1 件最暴露外缘宝物入海（12s 可掉头抢捞！）
                    bool heavyHit = m.Kind == SeaMonsterKind.KrakenBoss || m.Kind == SeaMonsterKind.SawShark || m.Kind == SeaMonsterKind.MimicLighthouse;
                    if (HullHp > 0 && heavyHit && Hold.Items.Count >= 2 && OverboardLoots.Count < 2)
                    {
                        var knockItem = Hold.PickKnockOffCandidate();
                        if (knockItem != null && Hold.RemoveItem(knockItem.InstanceId))
                        {
                            RefreshCargoSynergies();
                            float kAng = (float)(_rng.NextDouble() * Math.PI * 2.0);
                            float ox = Clamp(BoatX + (float)Math.Cos(kAng) * 105f, -SeaHalfW + 90f, SeaHalfW - 90f);
                            float oy = Clamp(BoatY + (float)Math.Sin(kAng) * 105f, SeaMinY + 120f, SeaMaxY - 100f);
                            OverboardLoots.Add(new OverboardLoot
                            {
                                Id = _nextEntityId++,
                                Item = knockItem,
                                X = ox,
                                Y = oy,
                                Life = 12.0f,
                                MaxLife = 12.0f,
                                Alive = true,
                            });
                            FrameEvents.Add(new SimCombatEvent
                            {
                                Kind = SimEventKind.LootKnockedOverboard,
                                X = ox,
                                Y = oy,
                                Value = knockItem.EstimatedValue,
                                Label = knockItem.Def.Name,
                            });
                            SetBanner($"重击震落【{knockItem.Def.Name}】入海！速捞回！", 2.4f);
                        }
                    }

                    if (HullHp <= 0)
                    {
                        if (TotalHaulValue > 0 && !RescueAdUsed)
                        {
                            Phase = VoyagePhase.SinkingRescue;
                            SetBanner("船体破裂！", 2.4f);
                        }
                        else
                        {
                            Phase = VoyagePhase.LostAtSea;
                            SetBanner("船毁沉海...", 2.2f);
                        }
                        return true;
                    }
                    else if (EventBannerTimer <= 0.1f)
                    {
                        SetBanner($"受击！耐久 {HullHp}/{MaxHullHp}", 1.6f);
                    }
                }
            }
            return hitBoat;
        }

        int CountAliveMinions()
        {
            int c = 0;
            for (int i = 0; i < Monsters.Count; i++)
                if (Monsters[i].Alive && Monsters[i].Kind != SeaMonsterKind.KrakenBoss) c++;
            return c;
        }

        public WreckNode FindWreck(int id)
        {
            for (int i = 0; i < Wrecks.Count; i++)
                if (Wrecks[i].Id == id) return Wrecks[i];
            return null;
        }

        public CargoLootItem GetCheapestPlacedItem()
        {
            CargoLootItem best = null;
            for (int i = 0; i < Hold.Items.Count; i++)
            {
                var it = Hold.Items[i];
                if (best == null || it.EstimatedValue < best.EstimatedValue)
                    best = it;
            }
            return best;
        }

        LootDef RollLootFromWreck(WreckNode w, bool forceMythic)
        {
            if (w != null && w.IsLockedChestWreck && !forceMythic)
                return GameDefs.FindLoot("locked_chest");

            LootRarity target = forceMythic ? LootRarity.Mythic : (w != null ? w.Tier : LootRarity.Rare);
            var pool = new List<LootDef>();
            for (int i = 0; i < GameDefs.Loots.Length; i++)
            {
                var d = GameDefs.Loots[i];
                if (d.IsLockedChest) continue;
                if (d.Rarity == target && d.MinZoneIndex <= Zone.Index)
                    pool.Add(d);
            }
            if (pool.Count == 0)
            {
                for (int i = 0; i < GameDefs.Loots.Length; i++)
                    if (GameDefs.Loots[i].Rarity == target && !GameDefs.Loots[i].IsLockedChest)
                        pool.Add(GameDefs.Loots[i]);
            }
            return pool.Count == 0 ? GameDefs.Loots[0] : pool[_rng.Next(pool.Count)];
        }

        LootDef RollBossMythicLoot() => RollLootFromWreck(null, true);

        public void OpenCargoDrawer()
        {
            if (Phase == VoyagePhase.Sailing)
                Phase = VoyagePhase.CargoPacking;
        }

        public void CloseCargoDrawer(bool discardPendingIfUnplaced)
        {
            if (Phase != VoyagePhase.CargoPacking) return;
            if (PendingLoot != null && !PendingLoot.IsPlaced && discardPendingIfUnplaced)
                PendingLoot = null;
            RefreshCargoSynergies();
            Phase = VoyagePhase.Sailing;
            if (Hold.HasMythicLoot()) TryActivateBloodTideEscape();
        }

        public bool TryPlacePendingLoot(int gx, int gy, int rot)
        {
            if (PendingLoot == null) return false;
            if (Hold.TryPlace(PendingLoot, gx, gy, rot))
            {
                PendingLoot = null;
                RefreshCargoSynergies();
                return true;
            }
            return false;
        }

        public bool TryAutoFitPendingLoot()
        {
            if (PendingLoot == null) return false;
            if (Hold.TryAutoFit(PendingLoot))
            {
                PendingLoot = null;
                RefreshCargoSynergies();
                return true;
            }
            return false;
        }

        public void DiscardPendingLoot()
        {
            PendingLoot = null;
        }

        /// <summary>主动技 1：重击声呐冲击波（范围高额轰击伤害 + 击退 + 晕眩周围全部海怪！）。</summary>
        public bool TryTriggerSonarPulse(out int hitCount, out int killedCount)
        {
            hitCount = 0;
            killedCount = 0;
            if (Phase != VoyagePhase.Sailing || SonarCooldown > 0f) return false;

            SonarCooldown = SonarCooldownMax;
            SonarWaveTimer = 1.05f;
            float stunDur = GameDefs.GetSonarStunDuration(Progress.SonarLevel);
            int sonarDmg = GameDefs.GetSonarDamage(Progress.SonarLevel);

            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.SonarBlast, X = BoatX, Y = BoatY, Value = sonarDmg });

            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.TelegraphTimer > 0f) continue;
                float dx = m.X - BoatX;
                float dy = m.Y - BoatY;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= 390f)
                {
                    m.StunTimer = stunDur;
                    if (d > 0.1f)
                    {
                        float push = m.Kind == SeaMonsterKind.KrakenBoss ? 115f : 165f;
                        m.X = Clamp(m.X + (dx / d) * push, -SeaHalfW + 65f, SeaHalfW - 65f);
                        m.Y = Clamp(m.Y + (dy / d) * push, SeaMinY + 65f, SeaMaxY - 65f);
                    }
                    bool wasAlive = m.Alive;
                    ApplyDamageToMonster(m, sonarDmg, true, dx, dy);
                    hitCount++;
                    if (wasAlive && !m.Alive) killedCount++;
                }
            }

            SetBanner(killedCount > 0
                ? $"高压声呐轰杀 {killedCount} 只海怪，震晕 {hitCount} 目标！"
                : (hitCount > 0 ? $"重击声呐命中 {hitCount} 只海怪（-{sonarDmg} 伤 + 晕眩 {stunDur:0.0}s）！" : "声呐冲击波已释放！"), 2.1f);
            return true;
        }

        /// <summary>主动技 2：涡轮加速喷火冲刺（1.9s 极速甩尾 + 短暂无敌冲阵）。</summary>
        public bool TryTriggerTurboDash()
        {
            if (Phase != VoyagePhase.Sailing || TurboCooldown > 0f) return false;
            TurboTimer = 1.90f;
            TurboCooldown = TurboCooldownMax;
            return true;
        }

        /// <summary>IAA 激励点 #1：甲板应急吊篮（+4 格临时外挂格，仅满舱装不下大红时强刚需触发）。</summary>
        public bool ApplyAdEmergencyBasket()
        {
            if (!Hold.ActivateEmergencyBasket()) return false;
            SetBanner("扩舱 +4 格成功！", 2.0f);
            return true;
        }

        /// <summary>IAA 激励点 #2：满血无敌复活 + 震退清场（保住全部战利品继续激战或冲灯塔）。</summary>
        public bool ApplyAdRescueRevive()
        {
            if (Phase != VoyagePhase.SinkingRescue || RescueAdUsed) return false;
            RescueAdUsed = true;
            HullHp = MaxHullHp;
            InvulnTimer = 3.5f;
            Phase = VoyagePhase.Sailing;
            SonarWaveTimer = 1.15f;

            // 复活金光冲击波：清飞周围小怪、震退并晕眩巨妖 4 秒！
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive) continue;
                float dx = m.X - BoatX;
                float dy = m.Y - BoatY;
                float d = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
                if (d <= 460f)
                {
                    if (m.Kind != SeaMonsterKind.KrakenBoss)
                    {
                        KillMonster(m);
                    }
                    else
                    {
                        m.StunTimer = 4.0f;
                        m.X = Clamp(m.X + (dx / d) * 240f, -SeaHalfW + 65f, SeaHalfW - 65f);
                        m.Y = Clamp(m.Y + (dy / d) * 240f, SeaMinY + 65f, SeaMaxY - 65f);
                    }
                }
            }
            SetBanner("满血无敌复活！", 2.2f);
            return true;
        }

        /// <summary>放弃船舱漂流返港（仅领 ¥300 保险救济金）。</summary>
        public void ConfirmAbandonAtSea()
        {
            if (Phase != VoyagePhase.SinkingRescue) return;
            Hold.ClearAll();
            RunBonusGold = 0;
            PendingLoot = null;
            Phase = VoyagePhase.LostAtSea;
        }

        /// <summary>回港黑市鉴宝报告生成：含大红高倍鉴定词条 + 击杀海怪赏金 + 藏馆首获金奖 + 秘锁黑铁箱。</summary>
        public AppraisalReport BuildAppraisalReport()
        {
            var report = new AppraisalReport
            {
                WasRescueExtracted = WasRescueExtracted,
                CombatBountyGold = RunBonusGold,
            };
            var newlySeenThisRun = new HashSet<string>();

            for (int i = 0; i < Hold.Items.Count; i++)
            {
                var item = Hold.Items[i];
                var def = item.Def;
                float mult = 1.0f;
                string trait = "标准品相";
                if (!def.IsLockedChest)
                {
                    if (def.Rarity == LootRarity.Mythic)
                    {
                        double r = _rng.NextDouble();
                        if (r < 0.25) { mult = 1.8f; trait = "深渊神迹 ×1.8"; }
                        else if (r < 0.65) { mult = 1.5f; trait = "皇室御印 ×1.5"; }
                        else { mult = 1.25f; trait = "传世完品 ×1.25"; }
                    }
                    else if (def.Rarity == LootRarity.Epic)
                    {
                        double r = _rng.NextDouble();
                        if (r < 0.45) { mult = 1.35f; trait = "沉船秘藏 ×1.35"; }
                        else { mult = 1.15f; trait = "极品保存 ×1.15"; }
                    }
                    else if (item.IsCritUpgraded)
                    {
                        mult = 1.25f;
                        trait = "屠魔战利 ×1.25";
                    }
                }
                else
                {
                    trait = "未开封（可撬锁）";
                }

                int finalVal = (int)Math.Round(item.EstimatedValue * mult);
                var codex = Progress.GetOrCreateCodex(def.Id);
                bool isNew = !codex.Discovered && !newlySeenThisRun.Contains(def.Id);
                if (isNew)
                {
                    newlySeenThisRun.Add(def.Id);
                    report.NewCodexCount++;
                    report.NewCodexBonusGold += def.Rarity == LootRarity.Mythic ? 2500 : (def.Rarity == LootRarity.Epic ? 1000 : 400);
                }

                report.Lines.Add(new AppraisalLineItem
                {
                    InstanceId = item.InstanceId,
                    Def = def,
                    BaseValue = item.EstimatedValue,
                    TraitMultiplier = mult,
                    TraitLabel = trait,
                    FinalValue = finalVal,
                    IsNewCodex = isNew,
                    IsLockedChest = def.IsLockedChest,
                });
                report.BaseTotalGold += finalVal;
            }
            RefreshCargoSynergies();
            if (Synergies.AppraisalSetBonusRatio > 0f)
                report.SynergyBonusGold = (int)Math.Round(report.BaseTotalGold * Synergies.AppraisalSetBonusRatio);
            report.EscapeBonusGold = EscapeBonusGold;
            return report;
        }

        /// <summary>IAA 激励点 #3A：回港当场撬开秘锁黑铁箱，必出紫/传世大红并重算估价！</summary>
        public bool PryOpenLockedChest(AppraisalReport report, int lineIndex)
        {
            if (report == null || lineIndex < 0 || lineIndex >= report.Lines.Count) return false;
            var line = report.Lines[lineIndex];
            if (!line.IsLockedChest || line.ChestPriedOpen) return false;

            string[] mythicIds = { "emperor_crown", "abyss_pearl", "admiral_scepter" };
            string[] epicIds = { "cthulhu_idol", "mutant_angler" };
            string chosenId = _rng.NextDouble() < 0.72
                ? mythicIds[_rng.Next(mythicIds.Length)]
                : epicIds[_rng.Next(epicIds.Length)];
            var prize = GameDefs.FindLoot(chosenId);
            int prizeVal = (int)Math.Round(prize.BaseValue * Zone.ValueMultiplier * 1.35f);

            report.BaseTotalGold -= line.FinalValue;
            line.ChestPriedOpen = true;
            line.PriedLootDef = prize;
            line.TraitLabel = prize.Rarity == LootRarity.Mythic ? "撬箱爆大红！×1.35" : "撬箱出珍奇！×1.35";
            line.FinalValue = prizeVal;
            report.BaseTotalGold += prizeVal;
            return true;
        }

        /// <summary>最终结算入账并永久写入藏馆图鉴。</summary>
        public int CommitAppraisalToProgress(AppraisalReport report)
        {
            Progress.VoyageCount++;
            if (report == null)
            {
                Progress.Gold += 300;
                return 300;
            }

            int payout = report.FinalPayout;
            Progress.Gold += payout;
            Progress.TotalGoldEarned += payout;
            Progress.TotalExtractedCount += report.Lines.Count;
            if (payout > Progress.BestSingleHaul) Progress.BestSingleHaul = payout;
            Progress.TutorialCompleted = true;

            for (int i = 0; i < report.Lines.Count; i++)
            {
                var line = report.Lines[i];
                var def = line.ChestPriedOpen && line.PriedLootDef != null ? line.PriedLootDef : line.Def;
                var entry = Progress.GetOrCreateCodex(def.Id);
                entry.Discovered = true;
                entry.TotalExtracted++;
                if (line.FinalValue > entry.BestValue) entry.BestValue = line.FinalValue;
            }
            return payout;
        }

        public static float Dist(float x1, float y1, float x2, float y2)
        {
            float dx = x1 - x2;
            float dy = y1 - y2;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        static float Lerp(float a, float b, float t) => a + (b - a) * t;

        public static float AngleDiffDeg(float a, float b)
        {
            float d = ((a - b + 540f) % 360f) - 180f;
            return Math.Abs(d);
        }

        static float LerpAngleDeg(float a, float b, float t)
        {
            float d = ((b - a + 540f) % 360f) - 180f;
            return a + d * t;
        }
    }
}
