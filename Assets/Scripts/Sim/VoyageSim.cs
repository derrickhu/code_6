using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public enum VoyagePhase
    {
        Sailing = 0,       // 狂潮海战割草中（18~30s 高密度波次海战！）
        CargoPacking = 1,  // 兼容：局内查看甲板
        SinkingRescue = 2, // 船体破裂生死复活抉择（IAA #2）
        Extracted = 3,     // 安全撤离 / 终波大捷 -> 黑市鉴宝
        LostAtSea = 4,     // 沉海归零
        ModDraft = 5,      // 保留枚举兼容
        DeckPrep = 6,      // 【BEAT 1】甲板备战：2合1合成质变 + 能量连线排阵 + 补给刷新！
        WaveDecision = 7,  // 【BEAT 3】波间撤离赌局：见好就收带出 vs 赌命再拼下一波赏金翻倍！
    }

    public enum SeaMonsterKind
    {
        Piranha = 0,         // 暗潮鱼怪潮（成群涌来，割草爽感核心！）
        SawShark = 1,        // 锯齿巨鲨冲锋卫（高血量突击精英）
        KrakenBoss = 2,      // 深渊巨妖王（Wave 5 终极 BOSS，2.5s 红涡破水预警！）
        GhostGalleon = 3,    // 移动幽灵宝船（Wave 2/4 劫掠目标，击沉必送大红秘宝进补给托盘！）
        MimicLighthouse = 4, // 深海拟态灯妖（Wave 3 伏击精英，探照灯破伪反杀爆双倍赏金！）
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
        WeaponMerged = 22,       // 2合1合成质变！
        FrostNovaBlast = 23,     // 寒潮冰锚全屏减速冰爆！
        SuperconductBlast = 24,  // 寒潮冰锚 × 雷电塔「超导冰雷核爆」！
        WaveCleared = 25,        // 波次清场！
        FieldCratePicked = 26,   // 战场抢捞发光秘宝浮箱！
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
        public float HoistProgress;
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
        public float TelegraphTimer;
        public float StunTimer;
        public float SlowTimer;
        public float AttackCooldown;
        public float HitFlashTimer;
        public bool Alerted;
        public float PatrolHomeX;
        public float PatrolHomeY;
        public float PatrolPhase;
        public bool IsAbyssalFrenzy;
        public bool MimicDisguised;
        public float MimicRevealProgress;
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
        public string BonusTreasureId; // 抢捞即锁定高阶秘宝进下一波补给托盘 + 回1血！
    }

    public sealed class OrbitMine
    {
        public int Index;
        public float AngleRad;
        public float X;
        public float Y;
        public float Cooldown;
        public int PowerTier;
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
        public int Tier;         // 1..4 视觉弹道分化（白叉/金双叉/爆炎三叉/猩红穿透）
        public int PierceLeft;   // 高阶炮穿透怪潮数量
        public bool IsCrit;
        public bool IsFrost;     // 紧邻寒潮冰锚 -> 冰爆穿刺叉！
        public bool IsExplosive; // Lv3+ 范围爆裂溅射！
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
        public int CombatBountyGold;
        public int BaseTotalGold;
        public int SynergyBonusGold;
        public int EscapeBonusGold; // 波次贪婪翻倍赏金（×1.35 ~ ×3.20）
        public int NewCodexBonusGold;
        public int NewCodexCount;
        public int WavesCleared;
        public float WavePayoutMultiplier = 1.0f;
        public bool DoubledByAd;
        public bool WasRescueExtracted;
        public int FinalPayout => (BaseTotalGold + SynergyBonusGold + EscapeBonusGold + CombatBountyGold + NewCodexBonusGold) * (DoubledByAd ? 2 : 1);
    }

    /// <summary>
    /// 《暗潮摸金船》v5.0 【甲板 2 合 1 合成质变 × 狂潮割草 × 贪婪撤离赌局】核心仿真引擎（纯 C# 零 Unity 依赖）：
    /// - BEAT 1 (DeckPrep)：5×4+ 甲板格盘直接摆武器与秘宝；同型同星 2 合 1 升阶质变（Lv.1→Lv.4），超频罗盘与寒潮冰锚亮出能量连线触发超导冰雷/冰爆鱼叉！
    /// - BEAT 2 (Sailing)：18~30 秒高密度海怪狂潮割草（20~55 怪潮 + 幽灵宝船 + 拟态灯妖 + 深渊巨妖王），甲板每一门炮/雷塔/浮雷/冰锚独立倾泻弹幕，连斩狂热清屏爆金！
    /// - BEAT 3 (WaveDecision)：每波清场二选一心跳赌局——见好就收带出全舱秘宝，还是赌命迎战下一波赏金翻倍（最高 ×3.20）并再领 3 件神装！
    /// </summary>
    public sealed class VoyageSim
    {
        // 紧凑高能海战竞技场（零空旷慢逛！全视野波涛暗礁+密集怪潮！）
        public const float SeaHalfW = 480f;
        public const float SeaMinY = -430f;
        public const float SeaMaxY = 470f;
        public const float CliffMarginX = 48f;
        public const float CliffMarginY = 52f;

        public const float LighthouseX = 0f;
        public const float LighthouseY = -360f;
        public const float LighthouseSafeRadius = 115f;

        public const float BoatCollisionRadius = 30f;
        public const float BossTelegraphDuration = 2.5f;
        public const float TurboCooldownMax = 5.0f;
        public const int MaxWaves = 5;
        public const int RerollCost = 55;

        public SeaZoneDef Zone { get; }
        public PlayerProgress Progress { get; }
        public CargoHoldGrid Hold { get; }
        public VoyagePhase Phase { get; private set; } = VoyagePhase.DeckPrep;

        // 波次进度与备战经济
        public int CurrentWave { get; private set; } = 1;
        public int WavesCleared { get; private set; } = 0;
        public float WaveDuration { get; private set; } = 18f;
        public float WaveTimeRemaining { get; private set; } = 18f;
        public int WaveCoins { get; private set; } = 110;
        public bool AdRerollUsedThisWave { get; private set; }
        public int WaveMonstersRemainingToSpawn { get; private set; }

        // 连斩狂热系统
        public int ComboCount { get; private set; }
        public int BestCombo { get; private set; }
        public float ComboTimer { get; private set; }
        public bool IsComboFrenzy => ComboCount >= 10 && ComboTimer > 0f;

        // 战船状态
        public float BoatX { get; private set; }
        public float BoatY { get; private set; }
        public float BoatHeadingDeg { get; private set; } = 90f;
        public float BoatSpeed { get; private set; }
        public int HullHp { get; private set; }
        public int MaxHullHp { get; private set; }
        public float InvulnTimer { get; private set; }

        public float Dread { get; private set; }
        public float SeaDangerLevel { get; private set; }
        public int SeaStateTier => SeaDangerLevel < 0.30f ? 0 : (SeaDangerLevel < 0.64f ? 1 : 2);
        public string SeaStateLabel => SeaStateTier == 0 ? "浅湾平潮" : (SeaStateTier == 1 ? "迷雾涌浪" : "血潮风暴");
        public float StormSwellX { get; private set; }
        public float StormSwellY { get; private set; }
        public float ElapsedTime { get; private set; }
        public float SonarCooldown { get; private set; }
        public float SonarCooldownMax { get; }
        public float SonarWaveTimer { get; private set; }
        public float TurboTimer { get; private set; }
        public float TurboCooldown { get; private set; }

        public int RunBonusGold { get; private set; }
        public int MonstersKilled { get; private set; }
        public int BossesKilled { get; private set; }
        public int TotalMergesPerformed { get; private set; }
        public int TotalHaulValue => Hold.ComputeTotalEstimatedValue() + RunBonusGold;

        public bool RescueAdUsed { get; private set; }
        public bool WasRescueExtracted { get; private set; }
        public bool BrushedCliffThisFrame { get; private set; }

        // 备战底部托盘与甲板联动快照
        public readonly List<CargoLootItem> PrepTray = new List<CargoLootItem>();
        public readonly List<DeckLinkEdge> ActiveDeckLinks = new List<DeckLinkEdge>();
        public DeckPowerSummary DeckPower { get; private set; }
        public CargoSynergySummary Synergies { get; private set; }

        // 战场实体列表
        public readonly List<WreckNode> Wrecks = new List<WreckNode>();
        public readonly List<ReefObstacle> Reefs = new List<ReefObstacle>();
        public readonly List<SeaMonster> Monsters = new List<SeaMonster>();
        public readonly List<HarpoonProjectile> Projectiles = new List<HarpoonProjectile>();
        public readonly List<GoldOrb> GoldOrbs = new List<GoldOrb>();
        public readonly List<OverboardLoot> OverboardLoots = new List<OverboardLoot>();
        public readonly List<ModCrateDrop> ModCrates = new List<ModCrateDrop>();
        public readonly List<OrbitMine> OrbitMines = new List<OrbitMine>();
        public readonly List<SimCombatEvent> FrameEvents = new List<SimCombatEvent>();

        // 兼容字段（供 HUD / Audit 读取）
        public int ActiveHoistWreckId => -1;
        public int ActiveMaelstromWreckId => -1;
        public bool IsHoistUnderHighTension => false;
        public bool BloodTideEscapeActive => CurrentWave >= MaxWaves && Phase == VoyagePhase.Sailing;
        public float BloodTideEscapeTimer => WaveTimeRemaining;
        public int EscapeBonusGold { get; private set; }
        public string LastEventBanner { get; private set; } = "";
        public float EventBannerTimer { get; private set; }

        readonly Random _rng;
        readonly List<string> _earnedBonusTreasures = new List<string>();
        int _nextEntityId = 1;
        float _spawnTimer;
        float _waveElapsed;
        bool _waveSpecialSpawned;
        bool _waveBossSpawned;
        float _lightningTimer = 4.0f;
        float _orbitMineBaseAngle;
        int _totalMineSlots;
        int _maxMineTier;

        public VoyageSim(PlayerProgress progress, int? seed = null)
        {
            Progress = progress ?? new PlayerProgress();
            Zone = GameDefs.GetZone(Progress.SelectedZoneIndex);
            Hold = new CargoHoldGrid(Progress.CargoLevel, Progress.EngineLevel);
            MaxHullHp = GameDefs.GetMaxHullHp(Progress.HullLevel) + 1; // 宽容爽感血量起步（Lv1 = 4 格耐久！）
            HullHp = MaxHullHp;
            SonarCooldownMax = GameDefs.GetSonarCooldown(Progress.SonarLevel);
            _rng = new Random(seed ?? (Environment.TickCount ^ (Progress.VoyageCount * 7919 + 137)));

            BoatX = 0f;
            BoatY = -60f;
            BoatHeadingDeg = 90f;

            GenerateCompactBattleReefs();
            SeedWaveOneStarterDeck();
            RefreshDeckState();
            RefreshSeaDangerState();
            Phase = VoyagePhase.DeckPrep;
            SetBanner("拖动相同武器 2合1 进化双联炮，再点开战！", 3.5f);
        }

        void GenerateCompactBattleReefs()
        {
            // 四角点缀 4 座实绘玄武岩礁石（锚定波涛海面视觉参照物，绝不挡住中心走位！）
            Reefs.Clear();
            Reefs.Add(new ReefObstacle { X = -285f, Y = 225f, Radius = 44f });
            Reefs.Add(new ReefObstacle { X = 290f, Y = 195f, Radius = 42f });
            Reefs.Add(new ReefObstacle { X = -275f, Y = -215f, Radius = 40f });
            Reefs.Add(new ReefObstacle { X = 280f, Y = -200f, Radius = 44f });
        }

        /// <summary>Wave 1 极速 5 秒爽感起手：甲板自带 1 炮+1 超频轮（已亮能量连线），底部托盘送同款 1 炮（立刻 2合1！）+ 雷电塔 + 浮雷舱！</summary>
        void SeedWaveOneStarterDeck()
        {
            Hold.ClearAll();
            PrepTray.Clear();

            var starterCannon = Hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 1);
            var starterGear = Hold.CreateUnplacedWeapon(DeckItemKind.OverclockGear, 1);
            Hold.TryPlace(starterCannon, 1, 1, 0);
            Hold.TryPlace(starterGear, 2, 1, 0);

            // 若局外船坞鱼叉炮已升至 Lv.3+，开局额外多送一门 1 级雷电塔在甲板上彰显局外成长！
            if (Progress.WinchLevel >= 3)
            {
                var bonusTesla = Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 1);
                Hold.TryPlace(bonusTesla, 2, 2, 0);
            }

            PrepTray.Add(Hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 1)); // 与甲板主炮立刻 2合1！
            PrepTray.Add(Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 1));
            PrepTray.Add(Hold.CreateUnplacedWeapon(DeckItemKind.MineBay, 1));
        }

        public void RefreshDeckState()
        {
            Synergies = Hold.ComputeSynergies();
            DeckPower = Hold.ComputeDeckPower(ActiveDeckLinks);
            RebuildOrbitMinesFromDeck();
        }

        void RebuildOrbitMinesFromDeck()
        {
            int count = 0;
            int bestTier = 1;
            for (int i = 0; i < Hold.Items.Count; i++)
            {
                var it = Hold.Items[i];
                if (it.Def.ItemKind == DeckItemKind.MineBay)
                {
                    count += it.MergeTier switch { 1 => 2, 2 => 3, 3 => 4, _ => 6 };
                    if (it.MergeTier > bestTier) bestTier = it.MergeTier;
                }
            }
            _totalMineSlots = Math.Min(8, count);
            _maxMineTier = bestTier;
            while (OrbitMines.Count < _totalMineSlots)
                OrbitMines.Add(new OrbitMine { Index = OrbitMines.Count, PowerTier = bestTier });
            while (OrbitMines.Count > _totalMineSlots)
                OrbitMines.RemoveAt(OrbitMines.Count - 1);
            for (int i = 0; i < OrbitMines.Count; i++)
                OrbitMines[i].PowerTier = bestTier;
        }

        public void SetBanner(string text, float duration = 2.4f)
        {
            LastEventBanner = text;
            EventBannerTimer = duration;
        }

        // =========================================================================
        // BEAT 1: 甲板备战（2合1 合成、单指拖拽、一键链式合成、刷新补给、开战！）
        // =========================================================================

        public int CountAvailableMerges()
        {
            int count = 0;
            // 托盘 -> 甲板可合成数
            for (int i = 0; i < PrepTray.Count; i++)
                if (Hold.FindGridMergeTargetFor(PrepTray[i]) != null) count++;
            // 甲板内互相可合成数
            for (int i = 0; i < Hold.Items.Count; i++)
            {
                var a = Hold.Items[i];
                if (!a.IsWeapon || a.MergeTier >= 4) continue;
                for (int j = i + 1; j < Hold.Items.Count; j++)
                    if (a.CanMergeWith(Hold.Items[j])) { count++; break; }
            }
            return count;
        }

        public bool TryPlaceOrMergeTrayItem(int trayIndex, int gx, int gy, int rot, out bool merged, out CargoLootItem result)
        {
            merged = false;
            result = null;
            if (Phase != VoyagePhase.DeckPrep && Phase != VoyagePhase.CargoPacking) return false;
            if (trayIndex < 0 || trayIndex >= PrepTray.Count) return false;
            var incoming = PrepTray[trayIndex];

            // 1) 优先检测落点是否命中甲板同类同星武器 -> 满舱也能原地 2合1 升阶！
            var hit = Hold.GetItemAt(gx, gy);
            if (hit != null && hit.CanMergeWith(incoming))
            {
                if (Hold.TryMergeInto(incoming, hit))
                {
                    PrepTray.RemoveAt(trayIndex);
                    merged = true;
                    result = hit;
                    TotalMergesPerformed++;
                    RefreshDeckState();
                    EmitMergeEvent(hit);
                    return true;
                }
            }

            // 2) 常规空格放置
            if (Hold.TryPlace(incoming, gx, gy, rot))
            {
                PrepTray.RemoveAt(trayIndex);
                result = incoming;
                RefreshDeckState();
                return true;
            }
            return false;
        }

        public bool TryAutoPlaceOrMergeTrayItem(int trayIndex, out bool merged, out CargoLootItem result)
        {
            merged = false;
            result = null;
            if (Phase != VoyagePhase.DeckPrep && Phase != VoyagePhase.CargoPacking) return false;
            if (trayIndex < 0 || trayIndex >= PrepTray.Count) return false;
            var incoming = PrepTray[trayIndex];

            // 1) 优先直接与甲板同星武器 2合1！
            var target = Hold.FindGridMergeTargetFor(incoming);
            if (target != null && Hold.TryMergeInto(incoming, target))
            {
                PrepTray.RemoveAt(trayIndex);
                merged = true;
                result = target;
                TotalMergesPerformed++;
                RefreshDeckState();
                EmitMergeEvent(target);
                return true;
            }

            // 2) 否则自动寻找空位塞入
            if (Hold.TryAutoFit(incoming))
            {
                PrepTray.RemoveAt(trayIndex);
                result = incoming;
                RefreshDeckState();
                return true;
            }
            return false;
        }

        public bool TryMoveOrMergeDeckItem(int movingInstanceId, int gx, int gy, int rot, out bool merged, out CargoLootItem result)
        {
            merged = false;
            result = null;
            if (Phase != VoyagePhase.DeckPrep && Phase != VoyagePhase.CargoPacking) return false;

            CargoLootItem moving = null;
            for (int i = 0; i < Hold.Items.Count; i++)
                if (Hold.Items[i].InstanceId == movingInstanceId) { moving = Hold.Items[i]; break; }
            if (moving == null) return false;

            // 1) 拖到另一件同型同星武器上 -> 原地 2合1 升阶并腾出宝贵甲板格！
            var hit = Hold.GetItemAt(gx, gy);
            if (hit != null && hit.InstanceId != moving.InstanceId && hit.CanMergeWith(moving))
            {
                if (Hold.TryMergeInto(moving, hit))
                {
                    merged = true;
                    result = hit;
                    TotalMergesPerformed++;
                    RefreshDeckState();
                    EmitMergeEvent(hit);
                    return true;
                }
            }

            // 2) 常规挪位
            if (Hold.TryPlace(moving, gx, gy, rot))
            {
                result = moving;
                RefreshDeckState();
                return true;
            }
            return false;
        }

        /// <summary>爽感核心按钮：「一键链式合成」—— 自动将托盘与甲板所有同星武备连环 2合1 升级至最高星级！</summary>
        public bool TryOneTapMergeAll(out int mergeCount, out int highestTier)
        {
            mergeCount = 0;
            highestTier = 1;
            if (Phase != VoyagePhase.DeckPrep && Phase != VoyagePhase.CargoPacking) return false;

            bool progressed = true;
            while (progressed)
            {
                progressed = false;

                // 优先：托盘中武器直接合成进甲板
                for (int i = 0; i < PrepTray.Count; i++)
                {
                    var target = Hold.FindGridMergeTargetFor(PrepTray[i]);
                    if (target != null && Hold.TryMergeInto(PrepTray[i], target))
                    {
                        PrepTray.RemoveAt(i);
                        mergeCount++;
                        TotalMergesPerformed++;
                        if (target.MergeTier > highestTier) highestTier = target.MergeTier;
                        EmitMergeEvent(target);
                        progressed = true;
                        break;
                    }
                }
                if (progressed) continue;

                // 其次：甲板内部两件同类同星武器 2合1 腾格
                if (Hold.TryFindGridMergePair(out var src, out var dst) && Hold.TryMergeInto(src, dst))
                {
                    mergeCount++;
                    TotalMergesPerformed++;
                    if (dst.MergeTier > highestTier) highestTier = dst.MergeTier;
                    EmitMergeEvent(dst);
                    progressed = true;
                    continue;
                }

                // 最后：托盘内如果两件相同且甲板装得下，先合并成一件升阶武器再入舱
                for (int i = 0; i < PrepTray.Count && !progressed; i++)
                {
                    for (int j = i + 1; j < PrepTray.Count; j++)
                    {
                        if (PrepTray[i].CanMergeWith(PrepTray[j]))
                        {
                            PrepTray[i].MergeTier = Math.Min(4, PrepTray[i].MergeTier + 1);
                            PrepTray.RemoveAt(j);
                            mergeCount++;
                            TotalMergesPerformed++;
                            if (PrepTray[i].MergeTier > highestTier) highestTier = PrepTray[i].MergeTier;
                            EmitMergeEvent(PrepTray[i]);
                            progressed = true;
                            break;
                        }
                    }
                }
            }

            if (mergeCount > 0)
            {
                RefreshDeckState();
                SetBanner($"连环合体 ×{mergeCount}！升阶至 Lv.{highestTier}！", 2.4f);
            }
            return mergeCount > 0;
        }

        void EmitMergeEvent(CargoLootItem upgraded)
        {
            string name = GameDefs.GetWeaponTierName(upgraded.Def.ItemKind, upgraded.MergeTier);
            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.WeaponMerged,
                X = BoatX,
                Y = BoatY,
                Value = upgraded.MergeTier,
                IsCrit = upgraded.MergeTier >= 3,
                Label = $"合成【{name} Lv.{upgraded.MergeTier}】！",
            });
            SetBanner($"合成质变：【{name} Lv.{upgraded.MergeTier}】！", 2.2f);
        }

        public bool TrySellDeckItem(int instanceId, out int coinsEarned)
        {
            coinsEarned = 0;
            if (Phase != VoyagePhase.DeckPrep && Phase != VoyagePhase.CargoPacking) return false;
            CargoLootItem found = null;
            for (int i = 0; i < Hold.Items.Count; i++)
                if (Hold.Items[i].InstanceId == instanceId) { found = Hold.Items[i]; break; }
            if (found == null) return false;
            // 至少保留 1 件武器避免空手开战
            if (found.IsWeapon && DeckPower.WeaponCount <= 1) return false;

            if (Hold.RemoveItem(instanceId))
            {
                coinsEarned = found.IsWeapon ? (45 * found.MergeTier) : 40;
                WaveCoins += coinsEarned;
                RefreshDeckState();
                SetBanner($"拆解腾格 +¥{coinsEarned} 战备币", 1.8f);
                return true;
            }
            return false;
        }

        public bool TryRerollPrepTray(bool freeByAd)
        {
            if (Phase != VoyagePhase.DeckPrep) return false;
            if (freeByAd)
            {
                if (AdRerollUsedThisWave) return false;
                AdRerollUsedThisWave = true;
            }
            else
            {
                if (WaveCoins < RerollCost) return false;
                WaveCoins -= RerollCost;
            }

            // 保留托盘里未捡的高价大红/紫秘宝，仅刷新武器与普通位，绝不坑玩家！
            var keptTreasures = new List<CargoLootItem>();
            for (int i = 0; i < PrepTray.Count; i++)
                if (PrepTray[i].IsTreasure && PrepTray[i].Def.Rarity >= LootRarity.Epic)
                    keptTreasures.Add(PrepTray[i]);

            PrepTray.Clear();
            RollFreshTrayItems(CurrentWave, freeByAd, keptTreasures);
            SetBanner(freeByAd ? "豪华空投刷新：必出高阶武备！" : "补给托盘已刷新！", 2.0f);
            return true;
        }

        void RollFreshTrayItems(int wave, bool deluxeAd, List<CargoLootItem> preservedTreasures)
        {
            // 1) 把战场上打沉幽灵船/拟态灯妖赢得的 bonus 秘宝优先塞入托盘！
            if (preservedTreasures != null)
            {
                for (int i = 0; i < preservedTreasures.Count && PrepTray.Count < 2; i++)
                    PrepTray.Add(preservedTreasures[i]);
            }
            while (_earnedBonusTreasures.Count > 0 && PrepTray.Count < 2)
            {
                string tid = _earnedBonusTreasures[0];
                _earnedBonusTreasures.RemoveAt(0);
                var def = GameDefs.FindLoot(tid);
                int val = (int)Math.Round(def.BaseValue * Zone.ValueMultiplier);
                PrepTray.Add(Hold.CreateUnplacedItem(def, val, true));
            }

            // 2) 智能 2合1 保底槽：必定刷 1 件与甲板现有低星武器同型同星的武备，保证每波都有「叮！」的合成爽感！
            DeckItemKind? mergeHintKind = null;
            int mergeHintTier = 1;
            for (int i = 0; i < Hold.Items.Count; i++)
            {
                var it = Hold.Items[i];
                if (it.IsWeapon && it.MergeTier <= (wave >= 3 ? 2 : 1))
                {
                    mergeHintKind = it.Def.ItemKind;
                    mergeHintTier = deluxeAd ? Math.Min(2, it.MergeTier) : it.MergeTier;
                    break;
                }
            }
            if (mergeHintKind.HasValue && PrepTray.Count < 3)
            {
                PrepTray.Add(Hold.CreateUnplacedWeapon(mergeHintKind.Value, deluxeAd ? Math.Max(2, mergeHintTier) : mergeHintTier));
            }

            // 3) 贪婪秘宝诱惑槽（Wave 2+ 若托盘尚无秘宝，必给 1 件高价秘宝制造「装炮还是装大红」的烧脑快感！）
            bool hasTreasure = false;
            for (int i = 0; i < PrepTray.Count; i++) if (PrepTray[i].IsTreasure) hasTreasure = true;
            if (!hasTreasure && wave >= 2 && PrepTray.Count < 3)
            {
                var lootDef = RollTreasureForWave(wave, deluxeAd);
                int val = (int)Math.Round(lootDef.BaseValue * Zone.ValueMultiplier);
                PrepTray.Add(Hold.CreateUnplacedItem(lootDef, val, wave >= 4));
            }

            // 4) 补齐至 3 件补给（含冰锚/超频罗盘/雷塔/主炮/浮雷舱）
            DeckItemKind[] pool =
            {
                DeckItemKind.HarpoonCannon,
                DeckItemKind.TeslaCoil,
                DeckItemKind.MineBay,
                DeckItemKind.FrostAnchor,
                DeckItemKind.OverclockGear,
            };
            while (PrepTray.Count < 3)
            {
                var kind = pool[_rng.Next(pool.Length)];
                int tier = deluxeAd ? 2 : (wave >= 4 && _rng.NextDouble() < 0.45 ? 2 : 1);
                PrepTray.Add(Hold.CreateUnplacedWeapon(kind, tier));
            }
        }

        LootDef RollTreasureForWave(int wave, bool boosted)
        {
            string[] ids;
            if (wave >= 5 || (wave >= 4 && boosted))
                ids = new[] { "emperor_crown", "abyss_pearl", "admiral_scepter" };
            else if (wave >= 3)
                ids = new[] { "abyss_pearl", "admiral_scepter", "cthulhu_idol", "locked_chest", "mutant_angler" };
            else
                ids = new[] { "mutant_angler", "locked_chest", "brass_sextant", "coral_trident" };
            return GameDefs.FindLoot(ids[_rng.Next(ids.Length)]);
        }

        /// <summary>点击「迎战第 X 波」：清场准备并启动 18~30 秒高密度狂潮海战！</summary>
        public bool StartCurrentWaveBattle()
        {
            if (Phase != VoyagePhase.DeckPrep && Phase != VoyagePhase.CargoPacking) return false;

            // 保底防呆：如果玩家完全没把武器拖上去，自动把托盘里第一件武器装进甲板，绝不空手挨打！
            RefreshDeckState();
            if (DeckPower.WeaponCount == 0)
            {
                for (int i = 0; i < PrepTray.Count; i++)
                {
                    if (PrepTray[i].IsWeapon && Hold.TryAutoFit(PrepTray[i]))
                    {
                        PrepTray.RemoveAt(i);
                        break;
                    }
                }
                if (Hold.Items.Count == 0)
                    Hold.TryAutoFit(Hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 1));
                RefreshDeckState();
            }

            Monsters.Clear();
            Projectiles.Clear();
            GoldOrbs.Clear();
            ModCrates.Clear();
            OverboardLoots.Clear();

            BoatX = 0f;
            BoatY = -65f;
            BoatHeadingDeg = 90f;
            InvulnTimer = 0.8f;
            SonarCooldown = 0f;
            TurboCooldown = 0f;
            ComboCount = 0;
            ComboTimer = 0f;

            // 每波战前小修 1 格船壳，保持爽快推进感
            if (CurrentWave > 1 && HullHp < MaxHullHp)
                HullHp = Math.Min(MaxHullHp, HullHp + 1);

            WaveDuration = CurrentWave switch { 1 => 18f, 2 => 21f, 3 => 23f, 4 => 25f, _ => 30f };
            WaveTimeRemaining = WaveDuration;
            _waveElapsed = 0f;
            _waveSpecialSpawned = false;
            _waveBossSpawned = false;
            _spawnTimer = 0.25f;
            WaveMonstersRemainingToSpawn = CurrentWave switch { 1 => 22, 2 => 30, 3 => 38, 4 => 46, _ => 54 };

            for (int i = 0; i < Hold.Items.Count; i++)
                Hold.Items[i].FireTimer = 0.12f * (i % 4);
            for (int i = 0; i < OrbitMines.Count; i++)
                OrbitMines[i].Cooldown = 0f;

            Dread = CurrentWave switch { 1 => 10f, 2 => 34f, 3 => 58f, 4 => 78f, _ => 94f };
            Phase = VoyagePhase.Sailing;
            RefreshSeaDangerState();

            // 开战第 0 秒即刷出首批 5 只先遣鱼怪，0.5 秒开火零冷场！
            SpawnSwarmSquad(5, CurrentWave >= 2);
            SetBanner(GetWaveBannerTitle(CurrentWave), 2.5f);
            return true;
        }

        public string GetWaveBannerTitle(int wave) => wave switch
        {
            1 => "第 1 波 · 浅湾鱼怪狂潮来袭！",
            2 => "第 2 波 · 迷雾鲨群 + 幽灵宝船现身！",
            3 => "第 3 波 · 暗潮暴雨 + 拟态灯妖伏击！",
            4 => "第 4 波 · 血潮大军 + 传世秘宝浮箱！",
            _ => "终波第 5 波 · 深渊巨妖王决战（×3.20 暴富）！",
        };

        public string GetNextWaveTeaser(int nextWave) => nextWave switch
        {
            2 => "第 2 波：拦截幽灵宝船爆珍奇大宝 + 领 3 件武备",
            3 => "第 3 波：暴雨破暗反杀拟态灯妖 + 冲 Lv.3 神装",
            4 => "第 4 波：血潮暴风抢传世大红箱 + 2.35× 赏金",
            _ => "终波第 5 波：击杀深渊巨妖王 · 3.20× 终极暴富！",
        };

        public int ComputeProjectedCashOutGold()
        {
            int treasureVal = Hold.ComputeTotalEstimatedValue();
            int linkBonus = (int)Math.Round(treasureVal * DeckPower.TreasureValueBonusRatio);
            float mult = GameDefs.GetWavePayoutMultiplier(Math.Max(1, WavesCleared));
            int riskBonus = (int)Math.Round((treasureVal + RunBonusGold) * Math.Max(0f, mult - 1f));
            return treasureVal + linkBonus + RunBonusGold + riskBonus;
        }

        // =========================================================================
        // BEAT 3: 波间撤离大赌局（见好就收 vs 赌命再拼下一波！）
        // =========================================================================

        public bool ChooseExtractNow()
        {
            if (Phase != VoyagePhase.WaveDecision && Phase != VoyagePhase.DeckPrep) return false;
            FinalizeWaveExtractionBonus();
            Phase = VoyagePhase.Extracted;
            SetBanner("满载安全撤离！黑市上秤变现！", 2.4f);
            return true;
        }

        public bool ChooseGambleNextWave()
        {
            if (Phase != VoyagePhase.WaveDecision) return false;
            if (CurrentWave >= MaxWaves)
            {
                FinalizeWaveExtractionBonus();
                Phase = VoyagePhase.Extracted;
                return true;
            }
            CurrentWave++;
            AdRerollUsedThisWave = false;
            WaveCoins += 75 + CurrentWave * 20;
            PrepTray.Clear();
            RollFreshTrayItems(CurrentWave, false, null);
            RefreshDeckState();
            RefreshSeaDangerState();
            Phase = VoyagePhase.DeckPrep;
            SetBanner($"第 {CurrentWave} 波备战！2合1 进化神装再冲大红！", 2.6f);
            return true;
        }

        void FinalizeWaveExtractionBonus()
        {
            float mult = GameDefs.GetWavePayoutMultiplier(Math.Max(1, WavesCleared));
            int baseSum = Hold.ComputeTotalEstimatedValue() + RunBonusGold;
            EscapeBonusGold = (int)Math.Round(baseSum * Math.Max(0f, mult - 1f));
        }

        // =========================================================================
        // BEAT 2: 狂潮海战割草实时仿真 Step()
        // =========================================================================

        public void Step(float dt, float moveX, float moveY, out bool hitTakenThisFrame, out bool bossEventThisFrame)
        {
            hitTakenThisFrame = false;
            bossEventThisFrame = false;
            BrushedCliffThisFrame = false;
            FrameEvents.Clear();

            if (dt <= 0f) return;
            if (EventBannerTimer > 0f) EventBannerTimer = Math.Max(0f, EventBannerTimer - dt);

            if (Phase != VoyagePhase.Sailing) return;

            ElapsedTime += dt;
            _waveElapsed += dt;
            WaveTimeRemaining = Math.Max(0f, WaveTimeRemaining - dt);
            if (InvulnTimer > 0f) InvulnTimer = Math.Max(0f, InvulnTimer - dt);
            if (SonarCooldown > 0f) SonarCooldown = Math.Max(0f, SonarCooldown - dt);
            if (SonarWaveTimer > 0f) SonarWaveTimer = Math.Max(0f, SonarWaveTimer - dt);
            if (TurboTimer > 0f) TurboTimer = Math.Max(0f, TurboTimer - dt);
            if (TurboCooldown > 0f) TurboCooldown = Math.Max(0f, TurboCooldown - dt);
            if (ComboTimer > 0f)
            {
                ComboTimer = Math.Max(0f, ComboTimer - dt);
                if (ComboTimer <= 0f) ComboCount = 0;
            }

            RefreshSeaDangerState();
            StepBoatMovement(dt, moveX, moveY);
            StepWaveSpawner(dt, ref bossEventThisFrame);
            StepDeckWeapons(dt);
            StepOrbitMines(dt);
            StepProjectiles(dt);
            StepGoldOrbs(dt);
            StepFieldCrates(dt);
            StepStormLightning(dt);

            if (StepBossTelegraphs(dt)) bossEventThisFrame = true;
            if (StepMonsters(dt)) hitTakenThisFrame = true;

            if (Phase != VoyagePhase.Sailing) return;

            CheckWaveCompletion();
        }

        void StepBoatMovement(float dt, float moveX, float moveY)
        {
            float mag = (float)Math.Sqrt(moveX * moveX + moveY * moveY);
            float baseMaxSpeed = TurboTimer > 0f
                ? GameDefs.GetBoatTurboSpeed(Progress.EngineLevel) * 1.15f
                : GameDefs.GetBoatCruiseSpeed(Progress.EngineLevel) * 1.12f;

            if (mag > 0.08f)
            {
                float nx = moveX / mag;
                float ny = moveY / mag;
                float targetHeading = (float)(Math.Atan2(ny, nx) * 180.0 / Math.PI);
                BoatHeadingDeg = LerpAngleDeg(BoatHeadingDeg, targetHeading, Math.Min(1f, dt * 13f));
                BoatSpeed = Lerp(BoatSpeed, baseMaxSpeed * Math.Min(1f, mag), Math.Min(1f, dt * 11f));
            }
            else
            {
                BoatSpeed = Lerp(BoatSpeed, 0f, Math.Min(1f, dt * 9f));
            }

            float rad = BoatHeadingDeg * (float)(Math.PI / 180.0);
            float rawX = BoatX + (float)Math.Cos(rad) * BoatSpeed * dt;
            float rawY = BoatY + (float)Math.Sin(rad) * BoatSpeed * dt;

            // 风暴浪涌微横摇（仅深波风暴时柔和推涌）
            if (SeaDangerLevel >= 0.45f)
            {
                float swellAmp = (SeaDangerLevel - 0.40f) * 24f;
                StormSwellX = (float)Math.Sin(ElapsedTime * 1.6f) * swellAmp;
                StormSwellY = (float)Math.Cos(ElapsedTime * 1.2f) * (swellAmp * 0.65f);
                rawX += StormSwellX * 0.45f * dt;
                rawY += StormSwellY * 0.45f * dt;
            }
            else
            {
                StormSwellX = 0f;
                StormSwellY = 0f;
            }

            float minX = -SeaHalfW + CliffMarginX;
            float maxX = SeaHalfW - CliffMarginX;
            float minY = SeaMinY + CliffMarginY;
            float maxY = SeaMaxY - CliffMarginY;

            float nextX = Clamp(rawX, minX, maxX);
            float nextY = Clamp(rawY, minY, maxY);
            if (Math.Abs(rawX - nextX) > 0.5f || Math.Abs(rawY - nextY) > 0.5f)
                BrushedCliffThisFrame = true;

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
            BoatX = Clamp(nextX, minX, maxX);
            BoatY = Clamp(nextY, minY, maxY);
        }

        void StepWaveSpawner(float dt, ref bool bossEvt)
        {
            // 波次特色名场面：Wave 2 幽灵宝船 / Wave 3 拟态灯妖 / Wave 4 幽灵宝船+大红箱 / Wave 5 深渊巨妖王！
            if (!_waveSpecialSpawned && _waveElapsed >= 4.2f)
            {
                _waveSpecialSpawned = true;
                if (CurrentWave == 2 || CurrentWave == 4)
                {
                    var gal = SpawnMonsterAt(-SeaHalfW + 90f, 180f, SeaMonsterKind.GhostGalleon);
                    gal.PatrolHomeX = 0f;
                    gal.PatrolHomeY = 185f;
                    SetBanner("幽灵宝船驶入！击沉必爆传世大红！", 2.6f);
                }
                else if (CurrentWave == 3)
                {
                    var mim = SpawnMonsterAt(210f, 160f, SeaMonsterKind.MimicLighthouse);
                    mim.MimicDisguised = true;
                    mim.MimicRevealProgress = 0.2f;
                    SetBanner("诡异绿光灯塔逼近！探照灯照破真身反杀！", 2.6f);
                }
                if (CurrentWave == 4)
                {
                    ModCrates.Add(new ModCrateDrop
                    {
                        Id = _nextEntityId++,
                        X = 0f,
                        Y = 230f,
                        Age = 0.6f,
                        Alive = true,
                        BonusTreasureId = "abyss_pearl",
                    });
                }
            }

            if (CurrentWave >= MaxWaves && !_waveBossSpawned && _waveElapsed >= 2.2f)
            {
                _waveBossSpawned = true;
                SpawnBossWithTelegraph(true);
                bossEvt = true;
            }

            // 持续高密度刷怪潮（保持屏幕 8~18 只活怪，彻底告别冷清空海！）
            _spawnTimer -= dt;
            int aliveNow = CountAliveMonsters();
            int targetConcurrent = CurrentWave switch { 1 => 9, 2 => 12, 3 => 15, 4 => 18, _ => 16 };
            if (_spawnTimer <= 0f && WaveMonstersRemainingToSpawn > 0 && aliveNow < targetConcurrent)
            {
                int batch = Math.Min(WaveMonstersRemainingToSpawn, Math.Min(4, targetConcurrent - aliveNow + 1));
                SpawnSwarmSquad(batch, CurrentWave >= 2);
                WaveMonstersRemainingToSpawn -= batch;
                _spawnTimer = CurrentWave switch { 1 => 1.65f, 2 => 1.45f, 3 => 1.25f, 4 => 1.05f, _ => 1.35f };
            }
        }

        void SpawnSwarmSquad(int count, bool allowSharks)
        {
            double baseAng = _rng.NextDouble() * Math.PI * 2.0;
            for (int i = 0; i < count; i++)
            {
                double ang = baseAng + (i - count * 0.5) * 0.32 + (_rng.NextDouble() - 0.5) * 0.18;
                float dist = 340f + (float)_rng.NextDouble() * 140f;
                float sx = Clamp(BoatX + (float)Math.Cos(ang) * dist, -SeaHalfW + 55f, SeaHalfW - 55f);
                float sy = Clamp(BoatY + (float)Math.Sin(ang) * dist, SeaMinY + 55f, SeaMaxY - 55f);
                // 避免贴脸刷新
                if (Dist(sx, sy, BoatX, BoatY) < 220f)
                {
                    sx = sx >= 0 ? SeaHalfW - 70f : -SeaHalfW + 70f;
                    sy = SeaMaxY - 75f;
                }
                bool isShark = allowSharks && _rng.NextDouble() < (0.14 + CurrentWave * 0.05);
                SpawnMonsterAt(sx, sy, isShark ? SeaMonsterKind.SawShark : SeaMonsterKind.Piranha);
            }
        }

        SeaMonster SpawnMonsterAt(float x, float y, SeaMonsterKind kind)
        {
            float waveScale = 1f + (CurrentWave - 1) * 0.24f + Zone.Index * 0.35f;
            int hp = kind switch
            {
                SeaMonsterKind.Piranha => (int)Math.Round(34 * waveScale),
                SeaMonsterKind.SawShark => (int)Math.Round(105 * waveScale),
                SeaMonsterKind.GhostGalleon => (int)Math.Round(340 * waveScale),
                SeaMonsterKind.MimicLighthouse => (int)Math.Round(240 * waveScale),
                _ => (int)Math.Round(680 * waveScale),
            };
            float spd = kind switch
            {
                SeaMonsterKind.Piranha => 112f + CurrentWave * 9f,
                SeaMonsterKind.SawShark => 142f + CurrentWave * 10f,
                SeaMonsterKind.GhostGalleon => 78f,
                SeaMonsterKind.MimicLighthouse => 136f + CurrentWave * 8f,
                _ => 128f + Zone.Index * 10f,
            };
            int bounty = kind switch
            {
                SeaMonsterKind.Piranha => 85 + CurrentWave * 25 + Zone.Index * 40,
                SeaMonsterKind.SawShark => 260 + CurrentWave * 65 + Zone.Index * 90,
                SeaMonsterKind.GhostGalleon => 1600 + Zone.Index * 600,
                SeaMonsterKind.MimicLighthouse => 1400 + Zone.Index * 500,
                _ => 3200 + Zone.Index * 1200,
            };
            float radius = kind switch
            {
                SeaMonsterKind.KrakenBoss => 62f,
                SeaMonsterKind.GhostGalleon => 64f,
                SeaMonsterKind.MimicLighthouse => 48f,
                SeaMonsterKind.SawShark => 38f,
                _ => 26f,
            };
            var m = new SeaMonster
            {
                Id = _nextEntityId++,
                Kind = kind,
                X = Clamp(x, -SeaHalfW + 60f, SeaHalfW - 60f),
                Y = Clamp(y, SeaMinY + 60f, SeaMaxY - 60f),
                AngleDeg = (float)(_rng.NextDouble() * 360.0),
                Hp = hp,
                MaxHp = hp,
                Speed = spd,
                Radius = radius,
                GoldBounty = bounty,
                Alive = kind != SeaMonsterKind.KrakenBoss,
                TelegraphTimer = kind == SeaMonsterKind.KrakenBoss ? BossTelegraphDuration : 0f,
                Alerted = true,
                PatrolHomeX = x,
                PatrolHomeY = y,
                PatrolPhase = (float)_rng.NextDouble() * 6.28f,
            };
            Monsters.Add(m);
            return m;
        }

        public SeaMonster SpawnBossWithTelegraph(bool frenzy)
        {
            float bx = Clamp(BoatX + (BoatX > 0 ? -180f : 180f), -SeaHalfW + 110f, SeaHalfW - 110f);
            float by = Clamp(BoatY + 240f, -80f, SeaMaxY - 110f);
            var boss = SpawnMonsterAt(bx, by, SeaMonsterKind.KrakenBoss);
            boss.IsAbyssalFrenzy = frenzy;
            boss.TelegraphTimer = BossTelegraphDuration;
            boss.Alive = false;
            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.BossTelegraph,
                X = boss.X,
                Y = boss.Y,
                Label = "深渊巨妖王 2.5s 破水来袭！",
            });
            SetBanner("红涡预警 · 深渊巨妖王 2.5s 破水而出！", 2.6f);
            return boss;
        }

        /// <summary>甲板每一件武备独立驱动射击/放电/冰爆，真正做到「摆上去什么炮、合到几星，海面就炸出什么弹幕」！</summary>
        void StepDeckWeapons(float dt)
        {
            float globalMul = (1f + (Progress.WinchLevel - 1) * 0.14f) * (IsComboFrenzy ? 1.32f : 1.0f);

            for (int i = 0; i < Hold.Items.Count; i++)
            {
                var wpn = Hold.Items[i];
                if (!wpn.IsWeapon) continue;
                var kind = wpn.Def.ItemKind;
                if (kind == DeckItemKind.MineBay || kind == DeckItemKind.OverclockGear) continue;

                wpn.FireTimer -= dt;
                if (wpn.FireTimer > 0f) continue;

                float spdMul = Hold.GetWeaponAttackSpeedMultiplier(wpn) * globalMul;
                if (kind == DeckItemKind.HarpoonCannon)
                {
                    var target = FindNearestAliveMonster(490f);
                    if (target == null) { wpn.FireTimer = 0.08f; continue; }
                    FireDeckHarpoonCannon(wpn, target);
                    wpn.FireTimer = Math.Max(0.18f, (wpn.MergeTier >= 4 ? 0.44f : 0.62f) / spdMul);
                }
                else if (kind == DeckItemKind.TeslaCoil)
                {
                    var target = FindNearestAliveMonster(460f);
                    if (target == null) { wpn.FireTimer = 0.10f; continue; }
                    FireDeckTeslaCoil(wpn, target);
                    wpn.FireTimer = Math.Max(0.55f, (wpn.MergeTier >= 4 ? 1.35f : 1.95f) / spdMul);
                }
                else if (kind == DeckItemKind.FrostAnchor)
                {
                    var target = FindNearestAliveMonster(390f);
                    if (target == null) { wpn.FireTimer = 0.14f; continue; }
                    FireDeckFrostAnchor(wpn);
                    wpn.FireTimer = Math.Max(1.05f, 2.75f / spdMul);
                }
            }
        }

        void FireDeckHarpoonCannon(CargoLootItem wpn, SeaMonster target)
        {
            int tier = wpn.MergeTier;
            int barrels = tier switch { 1 => 1, 2 => 2, 3 => 3, _ => 5 };
            int baseDmg = tier switch { 1 => 30, 2 => 44, 3 => 64, _ => 96 };
            baseDmg = (int)Math.Round(baseDmg * (1f + (Progress.WinchLevel - 1) * 0.12f));
            bool hasFrost = Hold.HasAdjacentWeaponKind(wpn, DeckItemKind.FrostAnchor, out _);
            if (hasFrost) baseDmg = (int)Math.Round(baseDmg * 1.32f);

            float aimDeg = (float)(Math.Atan2(target.Y - BoatY, target.X - BoatX) * 180.0 / Math.PI);
            float spread = barrels == 1 ? 0f : (barrels == 2 ? 10f : (barrels == 3 ? 12f : 9.5f));
            float critChance = (tier >= 2 ? 0.22f : 0.12f) + (IsComboFrenzy ? 0.18f : 0f);

            for (int b = 0; b < barrels; b++)
            {
                float offDeg = barrels == 1 ? 0f : (b - (barrels - 1) * 0.5f) * spread;
                float aDeg = aimDeg + offDeg;
                float aRad = aDeg * (float)(Math.PI / 180.0);
                float pSpd = tier >= 3 ? 860f : 740f;
                bool crit = _rng.NextDouble() < critChance;
                Projectiles.Add(new HarpoonProjectile
                {
                    Id = _nextEntityId++,
                    X = BoatX + (float)Math.Cos(aRad) * 34f,
                    Y = BoatY + (float)Math.Sin(aRad) * 34f,
                    Vx = (float)Math.Cos(aRad) * pSpd,
                    Vy = (float)Math.Sin(aRad) * pSpd,
                    AngleDeg = aDeg,
                    Damage = crit ? (int)Math.Round(baseDmg * 1.65f) : baseDmg,
                    Tier = tier,
                    PierceLeft = tier >= 4 ? 2 : (tier >= 3 ? 1 : 0),
                    IsCrit = crit,
                    IsFrost = hasFrost,
                    IsExplosive = tier >= 3 || hasFrost,
                    Life = 0.92f,
                    Alive = true,
                });
            }
            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.HarpoonFired,
                X = BoatX + (float)Math.Cos(aimDeg * Math.PI / 180.0) * 38f,
                Y = BoatY + (float)Math.Sin(aimDeg * Math.PI / 180.0) * 38f,
                Value = tier,
                IsCrit = tier >= 3,
            });
        }

        void FireDeckTeslaCoil(CargoLootItem wpn, SeaMonster first)
        {
            int tier = wpn.MergeTier;
            int jumps = tier switch { 1 => 2, 2 => 4, 3 => 6, _ => 9 };
            int boltDmg = tier switch { 1 => 36, 2 => 58, 3 => 92, _ => 148 };
            boltDmg = (int)Math.Round(boltDmg * (1f + (Progress.WinchLevel - 1) * 0.12f));
            bool superconduct = Hold.HasAdjacentWeaponKind(wpn, DeckItemKind.FrostAnchor, out _);

            var hitIds = new HashSet<int>();
            float fromX = BoatX;
            float fromY = BoatY;
            SeaMonster cur = first;

            for (int j = 0; j < jumps && cur != null; j++)
            {
                hitIds.Add(cur.Id);
                FrameEvents.Add(new SimCombatEvent
                {
                    Kind = SimEventKind.ChainLightningArc,
                    X = fromX,
                    Y = fromY,
                    AuxX = cur.X,
                    AuxY = cur.Y,
                    Value = boltDmg,
                    IsCrit = tier >= 3 || superconduct,
                });

                ApplyDamageToMonster(cur, boltDmg, tier >= 3 || superconduct, cur.X - fromX, cur.Y - fromY);
                if (tier >= 2 && cur.Alive) cur.SlowTimer = Math.Max(cur.SlowTimer, 1.4f);

                // 化学反应：「寒潮冰锚 × 雷电塔 = 超导冰雷核爆」！
                if (superconduct)
                {
                    int blastDmg = (int)Math.Round(boltDmg * 0.65f);
                    FrameEvents.Add(new SimCombatEvent
                    {
                        Kind = SimEventKind.SuperconductBlast,
                        X = cur.X,
                        Y = cur.Y,
                        Value = blastDmg,
                        IsCrit = true,
                    });
                    for (int k = 0; k < Monsters.Count; k++)
                    {
                        var o = Monsters[k];
                        if (!o.Alive || o.Id == cur.Id || o.TelegraphTimer > 0f) continue;
                        if (Dist(cur.X, cur.Y, o.X, o.Y) <= 130f)
                        {
                            o.SlowTimer = Math.Max(o.SlowTimer, 1.8f);
                            ApplyDamageToMonster(o, blastDmg, true, o.X - cur.X, o.Y - cur.Y);
                        }
                    }
                }

                fromX = cur.X;
                fromY = cur.Y;
                SeaMonster next = null;
                float bestD = 310f;
                for (int k = 0; k < Monsters.Count; k++)
                {
                    var o = Monsters[k];
                    if (!o.Alive || o.TelegraphTimer > 0f || o.MimicDisguised || hitIds.Contains(o.Id)) continue;
                    float d = Dist(fromX, fromY, o.X, o.Y);
                    if (d < bestD) { bestD = d; next = o; }
                }
                cur = next;
            }
        }

        void FireDeckFrostAnchor(CargoLootItem wpn)
        {
            int tier = wpn.MergeTier;
            float rad = tier switch { 1 => 270f, 2 => 320f, 3 => 365f, _ => 430f };
            int dmg = tier switch { 1 => 30, 2 => 52, 3 => 84, _ => 135 };
            float slowDur = tier switch { 1 => 2.2f, 2 => 2.8f, 3 => 3.5f, _ => 4.2f };

            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.FrostNovaBlast,
                X = BoatX,
                Y = BoatY,
                Value = (int)rad,
                IsCrit = tier >= 3,
            });
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.TelegraphTimer > 0f || m.MimicDisguised) continue;
                if (Dist(BoatX, BoatY, m.X, m.Y) <= rad)
                {
                    m.SlowTimer = Math.Max(m.SlowTimer, slowDur);
                    ApplyDamageToMonster(m, dmg, tier >= 3, m.X - BoatX, m.Y - BoatY);
                }
            }
        }

        void StepOrbitMines(float dt)
        {
            if (OrbitMines.Count == 0) return;
            float spinSpd = _maxMineTier >= 3 ? 3.2f : 2.5f;
            _orbitMineBaseAngle += dt * spinSpd;
            float orbitRad = 114f;
            int mineDmg = _maxMineTier switch { 1 => 76, 2 => 122, 3 => 195, _ => 305 };
            float blastRad = _maxMineTier >= 3 ? 165f : 132f;
            float recharge = _maxMineTier >= 4 ? 1.5f : (_maxMineTier >= 3 ? 2.1f : 2.8f);

            for (int i = 0; i < OrbitMines.Count; i++)
            {
                var mine = OrbitMines[i];
                if (mine.Cooldown > 0f) mine.Cooldown = Math.Max(0f, mine.Cooldown - dt);
                mine.AngleRad = _orbitMineBaseAngle + (float)(Math.PI * 2.0 * i / OrbitMines.Count);
                mine.X = BoatX + (float)Math.Cos(mine.AngleRad) * orbitRad;
                mine.Y = BoatY + (float)Math.Sin(mine.AngleRad) * orbitRad;
                if (!mine.Ready) continue;

                for (int j = 0; j < Monsters.Count; j++)
                {
                    var m = Monsters[j];
                    if (!m.Alive || m.TelegraphTimer > 0f || m.MimicDisguised) continue;
                    if (Dist(mine.X, mine.Y, m.X, m.Y) <= m.Radius + 32f)
                    {
                        mine.Cooldown = recharge;
                        FrameEvents.Add(new SimCombatEvent
                        {
                            Kind = SimEventKind.MineExploded,
                            X = mine.X,
                            Y = mine.Y,
                            Value = mineDmg,
                            IsCrit = _maxMineTier >= 3,
                        });
                        for (int k = 0; k < Monsters.Count; k++)
                        {
                            var o = Monsters[k];
                            if (!o.Alive || o.TelegraphTimer > 0f) continue;
                            if (Dist(mine.X, mine.Y, o.X, o.Y) <= blastRad)
                                ApplyDamageToMonster(o, mineDmg, true, o.X - mine.X, o.Y - mine.Y);
                        }
                        break;
                    }
                }
            }
        }

        void StepProjectiles(float dt)
        {
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var p = Projectiles[i];
                if (!p.Alive) { Projectiles.RemoveAt(i); continue; }
                p.Life -= dt;
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                if (p.Life <= 0f || Math.Abs(p.X) > SeaHalfW + 80f || p.Y < SeaMinY - 80f || p.Y > SeaMaxY + 80f)
                {
                    p.Alive = false;
                    Projectiles.RemoveAt(i);
                    continue;
                }

                for (int j = 0; j < Monsters.Count; j++)
                {
                    var m = Monsters[j];
                    if (!m.Alive || m.TelegraphTimer > 0f || m.MimicDisguised) continue;
                    if (Dist(p.X, p.Y, m.X, m.Y) <= m.Radius + 18f)
                    {
                        ApplyDamageToMonster(m, p.Damage, p.IsCrit, p.Vx, p.Vy);
                        if (p.IsFrost && m.Alive) m.SlowTimer = Math.Max(m.SlowTimer, 2.0f);

                        if (p.IsExplosive)
                        {
                            int splashDmg = (int)Math.Round(p.Damage * 0.55f);
                            FrameEvents.Add(new SimCombatEvent
                            {
                                Kind = SimEventKind.MineExploded,
                                X = p.X,
                                Y = p.Y,
                                Value = splashDmg,
                                IsCrit = p.Tier >= 3,
                            });
                            for (int k = 0; k < Monsters.Count; k++)
                            {
                                var o = Monsters[k];
                                if (!o.Alive || o.Id == m.Id || o.TelegraphTimer > 0f) continue;
                                if (Dist(p.X, p.Y, o.X, o.Y) <= 108f)
                                {
                                    if (p.IsFrost) o.SlowTimer = Math.Max(o.SlowTimer, 1.5f);
                                    ApplyDamageToMonster(o, splashDmg, false, o.X - p.X, o.Y - p.Y);
                                }
                            }
                        }

                        if (p.PierceLeft > 0)
                        {
                            p.PierceLeft--;
                            p.X += p.Vx * 0.04f;
                            p.Y += p.Vy * 0.04f;
                        }
                        else
                        {
                            p.Alive = false;
                            Projectiles.RemoveAt(i);
                        }
                        break;
                    }
                }
            }
        }

        void ApplyDamageToMonster(SeaMonster m, int dmg, bool isCrit, float pushDx, float pushDy)
        {
            if (m == null || !m.Alive) return;
            m.Hp = Math.Max(0, m.Hp - dmg);
            m.HitFlashTimer = 0.14f;
            float pd = (float)Math.Sqrt(pushDx * pushDx + pushDy * pushDy);
            if (pd > 0.1f && m.Kind != SeaMonsterKind.KrakenBoss && m.Kind != SeaMonsterKind.GhostGalleon)
            {
                float kb = m.Kind == SeaMonsterKind.SawShark ? 12f : 24f;
                m.X = Clamp(m.X + (pushDx / pd) * kb, -SeaHalfW + 55f, SeaHalfW - 55f);
                m.Y = Clamp(m.Y + (pushDy / pd) * kb, SeaMinY + 55f, SeaMaxY - 55f);
            }
            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.MonsterHit,
                X = m.X,
                Y = m.Y,
                Value = dmg,
                IsCrit = isCrit,
            });
            if (m.Hp <= 0) KillMonster(m);
        }

        void KillMonster(SeaMonster m)
        {
            if (!m.Alive) return;
            m.Alive = false;
            MonstersKilled++;
            ComboCount++;
            ComboTimer = 3.2f;
            if (ComboCount > BestCombo) BestCombo = ComboCount;
            WaveCoins += (m.Kind == SeaMonsterKind.Piranha ? 10 : 28);

            bool isBig = m.Kind == SeaMonsterKind.KrakenBoss || m.Kind == SeaMonsterKind.GhostGalleon || m.Kind == SeaMonsterKind.MimicLighthouse;
            if (m.Kind == SeaMonsterKind.KrakenBoss) BossesKilled++;

            FrameEvents.Add(new SimCombatEvent
            {
                Kind = SimEventKind.MonsterKilled,
                X = m.X,
                Y = m.Y,
                Value = m.GoldBounty,
                IsCrit = isBig,
            });

            int orbCount = isBig ? 6 : (m.Kind == SeaMonsterKind.SawShark ? 3 : 2);
            int eachGold = Math.Max(20, m.GoldBounty / orbCount);
            for (int k = 0; k < orbCount; k++)
            {
                double ang = _rng.NextDouble() * Math.PI * 2.0;
                float spd = 120f + (float)_rng.NextDouble() * 140f;
                GoldOrbs.Add(new GoldOrb
                {
                    Id = _nextEntityId++,
                    X = m.X,
                    Y = m.Y,
                    Vx = (float)Math.Cos(ang) * spd,
                    Vy = (float)Math.Sin(ang) * spd,
                    Age = 0f,
                    Amount = eachGold,
                    Alive = true,
                });
            }

            if (m.Kind == SeaMonsterKind.GhostGalleon)
            {
                FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.GhostGalleonSunk, X = m.X, Y = m.Y, Value = m.GoldBounty });
                ModCrates.Add(new ModCrateDrop
                {
                    Id = _nextEntityId++,
                    X = m.X,
                    Y = m.Y,
                    Age = 0.25f,
                    Alive = true,
                    BonusTreasureId = CurrentWave >= 4 ? "emperor_crown" : "admiral_scepter",
                });
                SetBanner("击沉幽灵宝船！快冲过去抢传世秘宝浮箱！", 2.6f);
            }
            else if (m.Kind == SeaMonsterKind.MimicLighthouse)
            {
                _earnedBonusTreasures.Add("cthulhu_idol");
                SetBanner("反杀拟态灯妖！下波必送【翡翠深渊权杖】！", 2.6f);
            }
            else if (m.Kind == SeaMonsterKind.KrakenBoss)
            {
                // 斩杀终波巨妖王：直接塞入传世黄金王冠！
                var crown = Hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"),
                    (int)Math.Round(19800 * Zone.ValueMultiplier), true);
                if (!Hold.TryAutoFit(crown))
                    RunBonusGold += crown.EstimatedValue;
                SetBanner("屠灭深渊巨妖王！传世黄金王冠到手！", 3.0f);
            }
        }

        void StepGoldOrbs(float dt)
        {
            for (int i = GoldOrbs.Count - 1; i >= 0; i--)
            {
                var o = GoldOrbs[i];
                if (!o.Alive) { GoldOrbs.RemoveAt(i); continue; }
                o.Age += dt;
                if (o.Age < 0.20f)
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
                    if (d <= 48f || o.Age > 2.2f)
                    {
                        RunBonusGold += o.Amount;
                        o.Alive = false;
                        FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.CoinCollected, X = BoatX, Y = BoatY, Value = o.Amount });
                        GoldOrbs.RemoveAt(i);
                        continue;
                    }
                    float pull = (TurboTimer > 0f ? 920f : 560f) + o.Age * 580f;
                    o.X += (dx / d) * pull * dt;
                    o.Y += (dy / d) * pull * dt;
                }
            }
        }

        void StepFieldCrates(float dt)
        {
            for (int i = ModCrates.Count - 1; i >= 0; i--)
            {
                var cr = ModCrates[i];
                if (!cr.Alive) { ModCrates.RemoveAt(i); continue; }
                cr.Age += dt;
                float dx = BoatX - cr.X;
                float dy = BoatY - cr.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= 68f)
                {
                    cr.Alive = false;
                    ModCrates.RemoveAt(i);
                    if (!string.IsNullOrEmpty(cr.BonusTreasureId))
                        _earnedBonusTreasures.Add(cr.BonusTreasureId);
                    if (HullHp < MaxHullHp) HullHp++;
                    WaveCoins += 60;
                    FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.FieldCratePicked, X = BoatX, Y = BoatY, Value = 60 });
                    SetBanner("抢到秘宝浮箱！回血+1 & 下波必出传世大红！", 2.4f);
                    continue;
                }
                if (d <= 190f && d > 1f)
                {
                    cr.X += (dx / d) * 240f * dt;
                    cr.Y += (dy / d) * 240f * dt;
                }
            }
        }

        bool StepBossTelegraphs(float dt)
        {
            bool bossEvt = false;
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
                        FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.BossBreached, X = m.X, Y = m.Y, Label = "深渊巨妖王破水而出！" });
                        FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.LightningStrike, X = m.X, Y = m.Y + 80f, Value = 2 });
                        SetBanner("深渊巨妖王破水而出！全炮齐射！", 2.5f);
                    }
                }
            }
            return bossEvt;
        }

        bool StepMonsters(float dt)
        {
            bool hitBoat = false;
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (m.HitFlashTimer > 0f) m.HitFlashTimer = Math.Max(0f, m.HitFlashTimer - dt);
                if (m.SlowTimer > 0f) m.SlowTimer = Math.Max(0f, m.SlowTimer - dt);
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

                // 拟态灯妖：探照灯照稳 0.8s 或靠近 210px 即破除伪装！
                if (m.Kind == SeaMonsterKind.MimicLighthouse && m.MimicDisguised)
                {
                    float headRad = BoatHeadingDeg * (float)(Math.PI / 180.0);
                    float cosAng = d > 1f ? (((m.X - BoatX) * (float)Math.Cos(headRad) + (m.Y - BoatY) * (float)Math.Sin(headRad)) / d) : 1f;
                    if ((d <= 440f && cosAng >= 0.65f) || d <= 210f)
                    {
                        m.MimicRevealProgress = Math.Min(1f, m.MimicRevealProgress + dt * 1.4f);
                        if (m.MimicRevealProgress >= 1f)
                        {
                            m.MimicDisguised = false;
                            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.MimicExposed, X = m.X, Y = m.Y, Label = "识破拟态灯妖！" });
                            SetBanner("识破拟态灯妖！全火力反杀爆秘宝！", 2.4f);
                        }
                    }
                    continue;
                }

                // 幽灵宝船：横向巡航供玩家拦截击沉！
                if (m.Kind == SeaMonsterKind.GhostGalleon)
                {
                    m.PatrolPhase += dt * 0.42f;
                    float tx = m.PatrolHomeX + (float)Math.Cos(m.PatrolPhase) * 290f;
                    float ty = m.PatrolHomeY + (float)Math.Sin(m.PatrolPhase * 1.5f) * 115f;
                    float gdx = tx - m.X;
                    float gdy = ty - m.Y;
                    float gd = (float)Math.Sqrt(gdx * gdx + gdy * gdy);
                    float effSpd = m.Speed * (m.SlowTimer > 0f ? 0.58f : 1f);
                    if (gd > 4f)
                    {
                        m.X = Clamp(m.X + (gdx / gd) * effSpd * dt, -SeaHalfW + 85f, SeaHalfW - 85f);
                        m.Y = Clamp(m.Y + (gdy / gd) * effSpd * dt, SeaMinY + 95f, SeaMaxY - 95f);
                        m.AngleDeg = (float)(Math.Atan2(gdy, gdx) * 180.0 / Math.PI);
                    }
                    continue;
                }

                // 主动追击战船
                if (d > 2f)
                {
                    float effSpd = m.Speed * (m.SlowTimer > 0f ? 0.54f : 1f);
                    m.X += (dx / d) * effSpd * dt;
                    m.Y += (dy / d) * effSpd * dt;
                    m.AngleDeg = (float)(Math.Atan2(dy, dx) * 180.0 / Math.PI);
                }

                float hitDist = m.Radius + BoatCollisionRadius;
                if (d <= hitDist)
                {
                    // 涡轮破浪撞角：开启涡轮冲刺期间撞怪直接反杀爆伤 + 弹飞！
                    if (TurboTimer > 0f)
                    {
                        int ramDmg = 175 + Progress.WinchLevel * 30;
                        m.StunTimer = 1.4f;
                        if (d > 0.1f)
                        {
                            m.X = Clamp(m.X - (dx / d) * 135f, -SeaHalfW + 55f, SeaHalfW - 55f);
                            m.Y = Clamp(m.Y - (dy / d) * 135f, SeaMinY + 55f, SeaMaxY - 55f);
                        }
                        FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.RamImpact, X = m.X, Y = m.Y, Value = ramDmg, IsCrit = true });
                        ApplyDamageToMonster(m, ramDmg, true, -dx, -dy);
                        continue;
                    }

                    if (m.AttackCooldown <= 0f && InvulnTimer <= 0f)
                    {
                        m.AttackCooldown = 1.35f;
                        InvulnTimer = 1.05f;
                        HullHp = Math.Max(0, HullHp - 1);
                        hitBoat = true;
                        FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.BoatHit, X = BoatX, Y = BoatY, Value = 1 });

                        if (d > 0.1f)
                        {
                            m.X = Clamp(m.X - (dx / d) * 85f, -SeaHalfW + 55f, SeaHalfW - 55f);
                            m.Y = Clamp(m.Y - (dy / d) * 85f, SeaMinY + 55f, SeaMaxY - 55f);
                        }

                        if (HullHp <= 0)
                        {
                            Phase = RescueAdUsed ? VoyagePhase.LostAtSea : VoyagePhase.SinkingRescue;
                            SetBanner(Phase == VoyagePhase.SinkingRescue ? "船体破裂！紧急满甲复活保宝！" : "船毁沉海...", 2.5f);
                            return hitBoat;
                        }
                    }
                }
            }
            return hitBoat;
        }

        void CheckWaveCompletion()
        {
            bool bossAlive = false;
            bool bossPending = false;
            for (int i = 0; i < Monsters.Count; i++)
            {
                if (Monsters[i].Kind == SeaMonsterKind.KrakenBoss)
                {
                    if (Monsters[i].Alive) bossAlive = true;
                    if (Monsters[i].TelegraphTimer > 0f) bossPending = true;
                }
            }

            bool waveDone;
            if (CurrentWave >= MaxWaves)
                waveDone = (_waveBossSpawned && !bossAlive && !bossPending) || WaveTimeRemaining <= 0f;
            else
                waveDone = WaveTimeRemaining <= 0f || (WaveMonstersRemainingToSpawn <= 0 && CountAliveMonsters() == 0);

            if (!waveDone) return;

            // 清场收割全部场上金币球
            for (int i = 0; i < GoldOrbs.Count; i++)
                if (GoldOrbs[i].Alive) RunBonusGold += GoldOrbs[i].Amount;
            GoldOrbs.Clear();
            Projectiles.Clear();
            Monsters.Clear();

            WavesCleared = Math.Max(WavesCleared, CurrentWave);
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.WaveCleared, X = BoatX, Y = BoatY, Value = CurrentWave });

            if (CurrentWave >= MaxWaves)
            {
                FinalizeWaveExtractionBonus();
                Phase = VoyagePhase.Extracted;
                SetBanner("五波血潮全破！3.20× 传世暴富回港！", 2.8f);
            }
            else
            {
                Phase = VoyagePhase.WaveDecision;
                SetBanner($"第 {CurrentWave} 波清场！稳收撤离还是赌下一波翻倍？", 2.8f);
            }
        }

        void StepStormLightning(float dt)
        {
            if (SeaDangerLevel < 0.55f) return;
            _lightningTimer -= dt;
            if (_lightningTimer <= 0f)
            {
                _lightningTimer = 4.0f + (float)_rng.NextDouble() * 3.0f;
                FrameEvents.Add(new SimCombatEvent
                {
                    Kind = SimEventKind.LightningStrike,
                    X = BoatX + (float)(_rng.NextDouble() * 2.0 - 1.0) * 220f,
                    Y = BoatY + 120f,
                    Value = SeaStateTier,
                });
            }
        }

        public void RefreshSeaDangerState()
        {
            // 按波次递进：Wave 1 澄澈浅湾 -> Wave 2 迷雾涌浪 -> Wave 3-5 血潮风暴惊雷！
            float waveBase = CurrentWave switch { 1 => 0.10f, 2 => 0.38f, 3 => 0.64f, 4 => 0.82f, _ => 0.96f };
            SeaDangerLevel = Clamp(waveBase, 0f, 1f);
        }

        SeaMonster FindNearestAliveMonster(float maxRange)
        {
            SeaMonster best = null;
            float bestD = maxRange;
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.TelegraphTimer > 0f || m.MimicDisguised) continue;
                float d = Dist(BoatX, BoatY, m.X, m.Y);
                if (d < bestD) { bestD = d; best = m; }
            }
            return best;
        }

        int CountAliveMonsters()
        {
            int c = 0;
            for (int i = 0; i < Monsters.Count; i++)
                if (Monsters[i].Alive || Monsters[i].TelegraphTimer > 0f) c++;
            return c;
        }

        // =========================================================================
        // 主动技 & IAA 激励钩子 & 巡检展示钩子
        // =========================================================================

        public bool TryTriggerSonarPulse(out int hitCount, out int killedCount)
        {
            hitCount = 0;
            killedCount = 0;
            if (Phase != VoyagePhase.Sailing || SonarCooldown > 0f) return false;

            SonarCooldown = SonarCooldownMax;
            SonarWaveTimer = 1.05f;
            float stunDur = GameDefs.GetSonarStunDuration(Progress.SonarLevel);
            int sonarDmg = GameDefs.GetSonarDamage(Progress.SonarLevel) + CurrentWave * 18;
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.SonarBlast, X = BoatX, Y = BoatY, Value = sonarDmg });

            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.TelegraphTimer > 0f) continue;
                float dx = m.X - BoatX;
                float dy = m.Y - BoatY;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= 410f)
                {
                    m.StunTimer = stunDur;
                    if (d > 0.1f)
                    {
                        float push = m.Kind == SeaMonsterKind.KrakenBoss ? 110f : 175f;
                        m.X = Clamp(m.X + (dx / d) * push, -SeaHalfW + 55f, SeaHalfW - 55f);
                        m.Y = Clamp(m.Y + (dy / d) * push, SeaMinY + 55f, SeaMaxY - 55f);
                    }
                    bool wasAlive = m.Alive;
                    ApplyDamageToMonster(m, sonarDmg, true, dx, dy);
                    hitCount++;
                    if (wasAlive && !m.Alive) killedCount++;
                }
            }
            SetBanner(killedCount > 0 ? $"重击声呐轰杀 {killedCount} 只海怪！" : $"重击声呐震晕 {hitCount} 只海怪！", 2.0f);
            return true;
        }

        public bool TryTriggerTurboDash()
        {
            if (Phase != VoyagePhase.Sailing || TurboCooldown > 0f) return false;
            TurboTimer = 2.40f;
            TurboCooldown = TurboCooldownMax;
            SetBanner("破浪撞角启动！撞飞海怪 & 全屏吸金！", 1.8f);
            return true;
        }

        public bool ApplyAdEmergencyBasket()
        {
            if (!Hold.ActivateEmergencyBasket()) return false;
            RefreshDeckState();
            SetBanner("应急扩舱 +4 格已开启！", 2.0f);
            return true;
        }

        public bool ApplyAdRescueRevive()
        {
            if (Phase != VoyagePhase.SinkingRescue || RescueAdUsed) return false;
            RescueAdUsed = true;
            HullHp = MaxHullHp;
            InvulnTimer = 3.5f;
            Phase = VoyagePhase.Sailing;
            SonarWaveTimer = 1.15f;
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive) continue;
                float dx = m.X - BoatX;
                float dy = m.Y - BoatY;
                float d = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
                if (d <= 440f)
                {
                    if (m.Kind != SeaMonsterKind.KrakenBoss) KillMonster(m);
                    else
                    {
                        m.StunTimer = 4.0f;
                        m.X = Clamp(m.X + (dx / d) * 210f, -SeaHalfW + 55f, SeaHalfW - 55f);
                        m.Y = Clamp(m.Y + (dy / d) * 210f, SeaMinY + 55f, SeaMaxY - 55f);
                    }
                }
            }
            SetBanner("满血无敌复活！震碎周边怪潮！", 2.2f);
            return true;
        }

        public void ConfirmAbandonAtSea()
        {
            if (Phase != VoyagePhase.SinkingRescue) return;
            Hold.ClearAll();
            RunBonusGold = 0;
            Phase = VoyagePhase.LostAtSea;
        }

        /// <summary>供自动化双端巡检展示指定波次与阶段。</summary>
        public void SetupForShowcaseWave(int wave, VoyagePhase targetPhase)
        {
            CurrentWave = Math.Max(1, Math.Min(MaxWaves, wave));
            WavesCleared = Math.Max(0, CurrentWave - 1);
            RefreshDeckState();
            RefreshSeaDangerState();
            if (targetPhase == VoyagePhase.Sailing)
            {
                StartCurrentWaveBattle();
            }
            else if (targetPhase == VoyagePhase.WaveDecision)
            {
                WavesCleared = CurrentWave;
                RunBonusGold = Math.Max(RunBonusGold, 2450 * CurrentWave);
                Phase = VoyagePhase.WaveDecision;
            }
            else
            {
                Phase = targetPhase;
            }
        }

        public void ForceSetPhaseForAudit(VoyagePhase p) => Phase = p;

        // =========================================================================
        // 黑市上秤鉴宝结算（仅对甲板秘宝上秤 + 斩怪赏金 + 连线溢价 + 波次翻倍奖！）
        // =========================================================================

        public AppraisalReport BuildAppraisalReport()
        {
            RefreshDeckState();
            float multWave = GameDefs.GetWavePayoutMultiplier(Math.Max(1, WavesCleared));
            var report = new AppraisalReport
            {
                WasRescueExtracted = WasRescueExtracted,
                CombatBountyGold = RunBonusGold,
                WavesCleared = Math.Max(1, WavesCleared),
                WavePayoutMultiplier = multWave,
            };
            var newlySeen = new HashSet<string>();

            for (int i = 0; i < Hold.Items.Count; i++)
            {
                var item = Hold.Items[i];
                if (!item.IsTreasure) continue; // 武备为局内构筑模块，秘宝上秤变现！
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
                }
                else
                {
                    trait = "未开封（可撬锁）";
                }

                int finalVal = (int)Math.Round(item.EstimatedValue * mult);
                var codex = Progress.GetOrCreateCodex(def.Id);
                bool isNew = !codex.Discovered && !newlySeen.Contains(def.Id);
                if (isNew)
                {
                    newlySeen.Add(def.Id);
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

            if (DeckPower.TreasureValueBonusRatio > 0f && report.BaseTotalGold > 0)
                report.SynergyBonusGold = (int)Math.Round(report.BaseTotalGold * DeckPower.TreasureValueBonusRatio);
            FinalizeWaveExtractionBonus();
            report.EscapeBonusGold = EscapeBonusGold;
            return report;
        }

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

        public static float LerpAngleDeg(float a, float b, float t)
        {
            float d = ((b - a + 540f) % 360f) - 180f;
            return a + d * t;
        }
    }
}
