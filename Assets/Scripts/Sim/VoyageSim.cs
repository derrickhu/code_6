using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public enum VoyagePhase
    {
        Sailing = 0,       // 无尽向北破浪实时海战（上方激战 + 下方甲板随时 2合1 / 扩船 / 刷新，零弹窗打断！）
        CargoPacking = 1,  // 保留兼容
        SinkingRescue = 2, // 船体破裂生死复活抉择（IAA #2）
        Extracted = 3,     // 随时点击「返航变现」/ 破关回港 -> 黑市鉴宝
        LostAtSea = 4,     // 沉海归零
        ModDraft = 5,      // 保留兼容
        DeckPrep = 6,      // 开局 5 秒甲板起手整备（上方实景活海已实时呈现，零全屏遮罩！）
        WaveDecision = 7,  // 保留兼容（v6.0 全程无缝零弹窗！）
    }

    public enum SeaMonsterKind
    {
        Piranha = 0,         // 暗潮鱼怪群（成群自北地平线俯冲扑向舰首！）
        SawShark = 1,        // 锯齿巨鲨冲锋卫（重甲突击）
        KrakenBoss = 2,      // 深渊巨妖王（Sector 5+ 巨型 BOSS，2.5s 红涡破水！）
        GhostGalleon = 3,    // 横穿海面的幽灵宝船（点海聚光集火击沉 -> 必爆大红进托盘！）
        MimicLighthouse = 4, // 迷雾拟态灯妖（反杀爆双倍赏金 + 珍奇秘宝！）
        TreasureWreck = 5,   // 漂浮秘宝残骸（可聚光集火轰开，直接爆金雨 + 秘宝/扩建板！）
    }

    public enum SimEventKind
    {
        HarpoonFired = 0,
        MonsterHit = 1,
        MonsterKilled = 2,
        CoinCollected = 3,
        BossTelegraph = 7,
        BossBreached = 8,
        BoatHit = 9,
        SonarBlast = 10,
        LightningStrike = 11,
        ChainLightningArc = 13,
        MineExploded = 14,
        WeaponMerged = 22,
        FrostNovaBlast = 23,
        SuperconductBlast = 24,
        DeckExpanded = 25,
        SupplyDropped = 26,
        SectorReached = 27,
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

    public sealed class PassingScenery
    {
        public int Id;
        public float X;
        public float Y;
        public float Size;
        public int Variant; // 0..3 群岛 / 4..5 玄武岩暗礁
        public bool FlipX;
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
        public float LateralPhase;
        public float LateralAmp;
        public float HorizontalDir; // 幽灵宝船横穿方向 (-1 / +1)
        public bool IsAbyssalFrenzy;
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
        public int Tier;
        public int PierceLeft;
        public bool IsCrit;
        public bool IsFrost;
        public bool IsExplosive;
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
        public int EscapeBonusGold;
        public int NewCodexBonusGold;
        public int NewCodexCount;
        public int WavesCleared;
        public float WavePayoutMultiplier = 1.0f;
        public bool DoubledByAd;
        public bool WasRescueExtracted;
        public int FinalPayout => (BaseTotalGold + SynergyBonusGold + EscapeBonusGold + CombatBountyGold + NewCodexBonusGold) * (DoubledByAd ? 2 : 1);
    }

    /// <summary>
    /// 《暗潮摸金船》v6.0 【无尽破浪远航 × 一体分屏实时甲板 2合1 × 聚光集火 × 随时返航大赌局】核心仿真引擎：
    /// - 彻底消灭封闭小笼子与丑陋波间弹窗！大海永无止境向前奔涌，两翼群岛暗礁与海水 1:1 物理同步掠过；
    /// - 上半屏实时迎战自北方地平线涌来的海怪狂潮/幽灵宝船/秘宝残骸/深渊巨妖王，点海面可操控探照灯聚光集火 (+30%暴击)；
    /// - 下半屏战舰实木甲板全程实时可操作（战中随时拖 2合1 进化 Lv.1→Lv.4、拖扩建木板扩船至 18 格、连超频/超导冰雷、随时刷新补给）；
    /// - 随时可点顶栏「返航变现」见好就收，或顶着风暴倍率冲刺 ×3.20+ 深渊巨妖王暴富！
    /// </summary>
    public sealed class VoyageSim
    {
        // 上半屏无尽远航战斗视口坐标系（宽 960px，高 860px；船驻守下方 y=-170 昂首向北破浪！）
        public const float SeaHalfW = 450f;
        public const float SeaMinY = -250f;
        public const float SeaMaxY = 480f;
        public const float BoatAnchorY = -162f;
        public const float BoatCollisionRadius = 56f;
        public const float BossTelegraphDuration = 2.4f;
        public const int RerollCost = 40;
        public const float SectorDistanceSpan = 280f; // 每航行 280m 跨入更凶险高倍率新海区！

        public SeaZoneDef Zone { get; }
        public PlayerProgress Progress { get; }
        public CargoHoldGrid Hold { get; }
        public VoyagePhase Phase { get; private set; } = VoyagePhase.DeckPrep;

        // 无尽远航进度与海区倍率
        public float OceanScrollY { get; private set; }      // 驱动 Shader _ScrollOffset.y 与两翼岛礁 1:1 同步滚动！
        public float VoyageDistance { get; private set; }    // 实时航程（米）
        public int CurrentSector { get; private set; } = 1;  // 1=浅礁, 2=鬼船海峡, 3=拟态迷雾, 4=血潮暗渊, 5+=巨妖巢穴
        public float SectorProgress01 => (VoyageDistance % SectorDistanceSpan) / SectorDistanceSpan;
        public float PayoutMultiplier => GameDefs.GetWavePayoutMultiplier(CurrentSector);
        public float BattleSpeedMultiplier { get; private set; } = 1.0f;

        // 实时补给进度条 & 战备币
        public int WaveCoins { get; private set; } = 90;
        public float SupplyCharge { get; private set; }      // 0..1 杀怪/航程蓄满即向底部空托盘空投新武备/扩建板/秘宝！
        public int AdSupplyCountThisRun { get; private set; }

        // 连斩狂热
        public int ComboCount { get; private set; }
        public int BestCombo { get; private set; }
        public float ComboTimer { get; private set; }
        public bool IsComboFrenzy => ComboCount >= 10 && ComboTimer > 0f;

        // 战船状态与探照灯聚光锁火
        public float BoatX { get; private set; }
        public float BoatY => BoatAnchorY;
        public float BoatHeadingDeg { get; private set; } = 90f;
        public int HullHp { get; private set; }
        public int MaxHullHp { get; private set; }
        public float InvulnTimer { get; private set; }
        public bool HasFocusTarget { get; private set; }
        public int FocusMonsterId { get; private set; } = -1;
        public float FocusWorldX { get; private set; }
        public float FocusWorldY { get; private set; } = 240f;
        public float FocusTimer { get; private set; }

        // 海况险度 & 主动声呐大招
        public float SeaDangerLevel { get; private set; }
        public int SeaStateTier => SeaDangerLevel < 0.30f ? 0 : (SeaDangerLevel < 0.64f ? 1 : 2);
        public float ElapsedTime { get; private set; }
        public float SonarCooldown { get; private set; }
        public float SonarCooldownMax { get; }
        public float SonarWaveTimer { get; private set; }

        // 统计与收益
        public int RunBonusGold { get; private set; }
        public int MonstersKilled { get; private set; }
        public int BossesKilled { get; private set; }
        public int TotalMergesPerformed { get; private set; }
        public int TotalDeckExpansions { get; private set; }
        public int TotalHaulValue => Hold.ComputeTotalEstimatedValue() + RunBonusGold;
        public bool RescueAdUsed { get; private set; }
        public bool WasRescueExtracted { get; private set; }
        public int EscapeBonusGold { get; private set; }
        public string LastEventBanner { get; private set; } = "";
        public float EventBannerTimer { get; private set; }

        // 底部 3 槽补给托盘 & 甲板能量连线
        public readonly List<CargoLootItem> PrepTray = new List<CargoLootItem>();
        public readonly List<DeckLinkEdge> ActiveDeckLinks = new List<DeckLinkEdge>();
        public DeckPowerSummary DeckPower { get; private set; }

        // 战场实时实体
        public readonly List<PassingScenery> Scenery = new List<PassingScenery>();
        public readonly List<SeaMonster> Monsters = new List<SeaMonster>();
        public readonly List<HarpoonProjectile> Projectiles = new List<HarpoonProjectile>();
        public readonly List<GoldOrb> GoldOrbs = new List<GoldOrb>();
        public readonly List<OrbitMine> OrbitMines = new List<OrbitMine>();
        public readonly List<SimCombatEvent> FrameEvents = new List<SimCombatEvent>();

        readonly Random _rng;
        readonly List<string> _queuedBonusTreasures = new List<string>();
        int _nextEntityId = 1;
        float _spawnTimer;
        float _wreckSpawnTimer = 9f;
        float _lightningTimer = 4.2f;
        float _orbitMineBaseAngle;
        int _totalMineSlots;
        int _maxMineTier;
        int _highestSectorEventTriggered = 1;

        public VoyageSim(PlayerProgress progress, int? seed = null)
        {
            Progress = progress ?? new PlayerProgress();
            Zone = GameDefs.GetZone(Progress.SelectedZoneIndex);
            Hold = new CargoHoldGrid(Progress.CargoLevel, Progress.EngineLevel);
            MaxHullHp = GameDefs.GetMaxHullHp(Progress.HullLevel) + 2; // 充足爽感耐久（Lv1=5 格，容错丝滑）
            HullHp = MaxHullHp;
            SonarCooldownMax = GameDefs.GetSonarCooldown(Progress.SonarLevel);
            _rng = new Random(seed ?? (Environment.TickCount ^ (Progress.VoyageCount * 7919 + 137)));

            SeedInitialPassingScenery();
            SeedStarterDeckAndTray();
            RefreshDeckState();
            RefreshSeaDangerState();
            Phase = VoyagePhase.DeckPrep;
            SetBanner("拖动相同炮台 2合1 进化，或点【开火】即刻远航！", 3.5f);
        }

        void SeedInitialPassingScenery()
        {
            Scenery.Clear();
            // 沿左右远岸排布错落的暗黑群岛与玄武岩暗礁，随航行永续向下掠过（绝不堵死中间航道！）
            float[] ys = { -160f, 60f, 280f, 500f, 700f };
            for (int i = 0; i < ys.Length; i++)
            {
                bool left = i % 2 == 0;
                Scenery.Add(new PassingScenery
                {
                    Id = _nextEntityId++,
                    X = left ? (-SeaHalfW - 45f + (float)_rng.NextDouble() * 55f) : (SeaHalfW + 45f - (float)_rng.NextDouble() * 55f),
                    Y = ys[i],
                    Size = 230f + (float)_rng.NextDouble() * 110f,
                    Variant = i % 4,
                    FlipX = !left,
                });
            }
            // 两块远离船道的装饰性海面小礁石（随海水 1:1 匀速向下掠过，一眼展现真实破浪速度感！）
            Scenery.Add(new PassingScenery { Id = _nextEntityId++, X = -315f, Y = 190f, Size = 108f, Variant = 4, FlipX = false });
            Scenery.Add(new PassingScenery { Id = _nextEntityId++, X = 320f, Y = 440f, Size = 102f, Variant = 5, FlipX = true });
        }

        void SeedStarterDeckAndTray()
        {
            Hold.ClearAll();
            PrepTray.Clear();

            // 起手即亮能量连线：鱼叉主炮 Lv.1 (2,1) + 超频罗盘 Lv.1 (3,1)
            Hold.TryPlace(Hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 1), 2, 1, 0);
            Hold.TryPlace(Hold.CreateUnplacedWeapon(DeckItemKind.OverclockGear, 1), 3, 1, 0);
            if (Progress.WinchLevel >= 3)
                Hold.TryPlace(Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 1), 1, 1, 0);

            // 底部 3 槽：同款主炮（立刻 2合1！）+ 雷电塔 + 甲板扩建板（亲手扩船！）
            PrepTray.Add(Hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 1));
            PrepTray.Add(Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 1));
            if (Hold.GetLockedCellCount() > 0)
                PrepTray.Add(Hold.CreateUnplacedWeapon(DeckItemKind.DeckPlank, 1));
            else
                PrepTray.Add(Hold.CreateUnplacedWeapon(DeckItemKind.MineBay, 1));
        }

        public void RefreshDeckState()
        {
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

        public string GetSectorTitle(int sec) => sec switch
        {
            1 => "澄澈浅礁",
            2 => "鬼船海峡",
            3 => "拟态迷雾",
            4 => "血潮暗渊",
            5 => "巨妖巢穴",
            _ => $"无尽深渊 {sec - 4}",
        };

        public int ComputeProjectedCashOutGold()
        {
            int treasureVal = Hold.ComputeTotalEstimatedValue();
            int linkBonus = (int)Math.Round(treasureVal * DeckPower.TreasureValueBonusRatio);
            int riskBonus = (int)Math.Round((treasureVal + RunBonusGold) * Math.Max(0f, PayoutMultiplier - 1f));
            return treasureVal + linkBonus + RunBonusGold + riskBonus;
        }

        // =========================================================================
        // 实时一体化甲板操作（DeckPrep 与 Sailing 战斗中全程随时可用！）
        // =========================================================================

        bool CanEditDeckNow() => Phase == VoyagePhase.DeckPrep || Phase == VoyagePhase.Sailing || Phase == VoyagePhase.CargoPacking;

        public int CountAvailableMerges()
        {
            int count = 0;
            for (int i = 0; i < PrepTray.Count; i++)
                if (Hold.FindGridMergeTargetFor(PrepTray[i]) != null) count++;
            for (int i = 0; i < Hold.Items.Count; i++)
            {
                var a = Hold.Items[i];
                if (!a.IsWeapon || a.MergeTier >= 4) continue;
                for (int j = i + 1; j < Hold.Items.Count; j++)
                    if (a.CanMergeWith(Hold.Items[j])) { count++; break; }
            }
            return count;
        }

        public bool TryPlaceOrMergeTrayItem(int trayIndex, int gx, int gy, int rot, out bool merged, out bool expanded, out CargoLootItem result)
        {
            merged = false;
            expanded = false;
            result = null;
            if (!CanEditDeckNow() || trayIndex < 0 || trayIndex >= PrepTray.Count) return false;
            var incoming = PrepTray[trayIndex];

            // 1) 甲板扩建板：拖到任意相邻锁定铁栅格即刻物理扩船 +2 格！
            if (incoming.IsPlank)
            {
                if (Hold.TryExpandAt(gx, gy, out int opened) || Hold.TryAutoExpandPlank(out opened))
                {
                    PrepTray.RemoveAt(trayIndex);
                    expanded = true;
                    TotalDeckExpansions += opened;
                    RefreshDeckState();
                    FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.DeckExpanded, X = BoatX, Y = BoatY, Value = opened });
                    SetBanner($"船体扩建成功！新增 +{opened} 格甲板炮位！", 2.2f);
                    return true;
                }
                return false;
            }

            // 2) 优先检测落点是否命中同型同星武器 -> 原地 2合1 进化（满甲板也能合！）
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

            // 3) 常规空格放置
            if (Hold.TryPlace(incoming, gx, gy, rot))
            {
                PrepTray.RemoveAt(trayIndex);
                result = incoming;
                RefreshDeckState();
                return true;
            }
            return false;
        }

        public bool TryAutoPlaceOrMergeTrayItem(int trayIndex, out bool merged, out bool expanded, out CargoLootItem result)
        {
            merged = false;
            expanded = false;
            result = null;
            if (!CanEditDeckNow() || trayIndex < 0 || trayIndex >= PrepTray.Count) return false;
            var incoming = PrepTray[trayIndex];

            if (incoming.IsPlank)
            {
                if (Hold.TryAutoExpandPlank(out int opened))
                {
                    PrepTray.RemoveAt(trayIndex);
                    expanded = true;
                    TotalDeckExpansions += opened;
                    RefreshDeckState();
                    FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.DeckExpanded, X = BoatX, Y = BoatY, Value = opened });
                    SetBanner($"船体扩建成功！新增 +{opened} 格甲板炮位！", 2.2f);
                    return true;
                }
                // 若已满 18 格，自动转化为 +65 战备币绝不卡托盘！
                PrepTray.RemoveAt(trayIndex);
                WaveCoins += 65;
                expanded = true;
                SetBanner("战舰已满 18 格！扩建板折换 +¥65 战备币", 2.0f);
                return true;
            }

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
            if (!CanEditDeckNow()) return false;

            CargoLootItem moving = null;
            for (int i = 0; i < Hold.Items.Count; i++)
                if (Hold.Items[i].InstanceId == movingInstanceId) { moving = Hold.Items[i]; break; }
            if (moving == null) return false;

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

            if (Hold.TryPlace(moving, gx, gy, rot))
            {
                result = moving;
                RefreshDeckState();
                return true;
            }
            return false;
        }

        public bool TryOneTapMergeAll(out int mergeCount, out int highestTier)
        {
            mergeCount = 0;
            highestTier = 1;
            if (!CanEditDeckNow()) return false;

            bool progressed = true;
            while (progressed)
            {
                progressed = false;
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

                if (Hold.TryFindGridMergePair(out var src, out var dst) && Hold.TryMergeInto(src, dst))
                {
                    mergeCount++;
                    TotalMergesPerformed++;
                    if (dst.MergeTier > highestTier) highestTier = dst.MergeTier;
                    EmitMergeEvent(dst);
                    progressed = true;
                    continue;
                }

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
                SetBanner($"连环合体 ×{mergeCount}！进化至 Lv.{highestTier}！", 2.2f);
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
                Label = $"进化【{name} Lv.{upgraded.MergeTier}】！",
            });
        }

        public bool TrySellDeckItem(int instanceId, out int coinsEarned)
        {
            coinsEarned = 0;
            if (!CanEditDeckNow()) return false;
            CargoLootItem found = null;
            for (int i = 0; i < Hold.Items.Count; i++)
                if (Hold.Items[i].InstanceId == instanceId) { found = Hold.Items[i]; break; }
            if (found == null) return false;
            if (found.IsWeapon && DeckPower.WeaponCount <= 1) return false;
            if (Hold.RemoveItem(instanceId))
            {
                coinsEarned = found.IsWeapon ? (35 * found.MergeTier) : 35;
                WaveCoins += coinsEarned;
                RefreshDeckState();
                return true;
            }
            return false;
        }

        public bool TryRerollPrepTray(bool freeByAd)
        {
            if (!CanEditDeckNow()) return false;
            if (freeByAd)
            {
                AdSupplyCountThisRun++;
            }
            else
            {
                if (WaveCoins < RerollCost) return false;
                WaveCoins -= RerollCost;
            }

            // 保护托盘内珍奇/大红秘宝不被刷掉
            var kept = new List<CargoLootItem>();
            for (int i = 0; i < PrepTray.Count; i++)
                if (PrepTray[i].IsTreasure && PrepTray[i].Def.Rarity >= LootRarity.Epic)
                    kept.Add(PrepTray[i]);

            PrepTray.Clear();
            FillSupplyTray(freeByAd, kept);
            SetBanner(freeByAd ? "豪华空投送达！必含高阶武备/扩建板！" : "甲板补给已刷新！", 1.8f);
            return true;
        }

        void FillSupplyTray(bool deluxeAd, List<CargoLootItem> preserved)
        {
            if (preserved != null)
                for (int i = 0; i < preserved.Count && PrepTray.Count < 3; i++)
                    PrepTray.Add(preserved[i]);

            while (_queuedBonusTreasures.Count > 0 && PrepTray.Count < 3)
            {
                string tid = _queuedBonusTreasures[0];
                _queuedBonusTreasures.RemoveAt(0);
                var def = GameDefs.FindLoot(tid);
                PrepTray.Add(Hold.CreateUnplacedItem(def, (int)Math.Round(def.BaseValue * Zone.ValueMultiplier), true));
            }

            // 1) 智能 2合1 匹配保底：优先刷一件与甲板现有武器可合体的同星武备！
            if (PrepTray.Count < 3)
            {
                for (int i = 0; i < Hold.Items.Count; i++)
                {
                    var it = Hold.Items[i];
                    if (it.IsWeapon && it.MergeTier <= (CurrentSector >= 3 ? 2 : 1))
                    {
                        PrepTray.Add(Hold.CreateUnplacedWeapon(it.Def.ItemKind, deluxeAd ? Math.Max(2, it.MergeTier) : it.MergeTier));
                        break;
                    }
                }
            }

            // 2) 若船舷还有锁定铁栅且托盘尚无扩建板，较高概率刷「甲板扩建板」体验物理扩船爽感！
            bool hasPlank = false;
            for (int i = 0; i < PrepTray.Count; i++) if (PrepTray[i].IsPlank) hasPlank = true;
            if (!hasPlank && Hold.GetLockedCellCount() > 0 && PrepTray.Count < 3 && (deluxeAd || _rng.NextDouble() < 0.48))
            {
                PrepTray.Add(Hold.CreateUnplacedWeapon(DeckItemKind.DeckPlank, 1));
            }

            // 3) 若进入第 2 海区以上且尚无秘宝，加入一件高价秘宝制造「装炮还是装大红」的烧脑快感！
            bool hasTreasure = false;
            for (int i = 0; i < PrepTray.Count; i++) if (PrepTray[i].IsTreasure) hasTreasure = true;
            if (!hasTreasure && CurrentSector >= 2 && PrepTray.Count < 3 && _rng.NextDouble() < 0.58)
            {
                var td = RollSectorTreasure(CurrentSector, deluxeAd);
                PrepTray.Add(Hold.CreateUnplacedItem(td, (int)Math.Round(td.BaseValue * Zone.ValueMultiplier), CurrentSector >= 4));
            }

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
                var k = pool[_rng.Next(pool.Length)];
                int tier = deluxeAd ? 2 : (CurrentSector >= 4 && _rng.NextDouble() < 0.42 ? 2 : 1);
                PrepTray.Add(Hold.CreateUnplacedWeapon(k, tier));
            }
        }

        void DropOneLiveSupplyIntoTray()
        {
            if (PrepTray.Count >= 3)
            {
                // 托盘满时发战备币，绝不浪费！
                WaveCoins += 35;
                return;
            }
            if (_queuedBonusTreasures.Count > 0)
            {
                string tid = _queuedBonusTreasures[0];
                _queuedBonusTreasures.RemoveAt(0);
                var def = GameDefs.FindLoot(tid);
                PrepTray.Add(Hold.CreateUnplacedItem(def, (int)Math.Round(def.BaseValue * Zone.ValueMultiplier), true));
            }
            else if (Hold.GetLockedCellCount() > 0 && _rng.NextDouble() < 0.30)
            {
                PrepTray.Add(Hold.CreateUnplacedWeapon(DeckItemKind.DeckPlank, 1));
            }
            else
            {
                // 智能匹配甲板可合成武器
                DeckItemKind? match = null;
                int matchTier = 1;
                for (int i = 0; i < Hold.Items.Count; i++)
                {
                    if (Hold.Items[i].IsWeapon && Hold.Items[i].MergeTier <= 2 && _rng.NextDouble() < 0.65)
                    {
                        match = Hold.Items[i].Def.ItemKind;
                        matchTier = Hold.Items[i].MergeTier;
                        break;
                    }
                }
                DeckItemKind[] pool = { DeckItemKind.HarpoonCannon, DeckItemKind.TeslaCoil, DeckItemKind.MineBay, DeckItemKind.FrostAnchor, DeckItemKind.OverclockGear };
                var k = match ?? pool[_rng.Next(pool.Length)];
                PrepTray.Add(Hold.CreateUnplacedWeapon(k, match.HasValue ? matchTier : (CurrentSector >= 4 && _rng.NextDouble() < 0.35 ? 2 : 1)));
            }
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.SupplyDropped, X = BoatX, Y = BoatY, Value = PrepTray.Count });
        }

        LootDef RollSectorTreasure(int sector, bool boosted)
        {
            string[] ids = (sector >= 5 || (sector >= 4 && boosted))
                ? new[] { "emperor_crown", "abyss_pearl", "admiral_scepter" }
                : (sector >= 3
                    ? new[] { "abyss_pearl", "admiral_scepter", "cthulhu_idol", "locked_chest", "mutant_angler" }
                    : new[] { "mutant_angler", "locked_chest", "brass_sextant", "coral_trident" });
            return GameDefs.FindLoot(ids[_rng.Next(ids.Length)]);
        }

        public bool StartVoyageSail()
        {
            if (Phase == VoyagePhase.Sailing) return true;
            if (Phase != VoyagePhase.DeckPrep) return false;
            RefreshDeckState();
            if (DeckPower.WeaponCount == 0)
            {
                Hold.TryAutoFit(Hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 1));
                RefreshDeckState();
            }
            Phase = VoyagePhase.Sailing;
            _spawnTimer = 0.2f;
            SpawnForwardSquad(6, false);
            SetBanner("全速破浪远航！点海面聚光集火，战中随时 2合1！", 2.8f);
            return true;
        }

        public void ToggleBattleSpeed()
        {
            BattleSpeedMultiplier = BattleSpeedMultiplier > 1.2f ? 1.0f : 1.75f;
        }

        public void SetFocusPoint(float seaX, float seaY)
        {
            FocusWorldX = Clamp(seaX, -SeaHalfW + 30f, SeaHalfW - 30f);
            FocusWorldY = Clamp(seaY, BoatAnchorY + 80f, SeaMaxY - 40f);
            HasFocusTarget = true;
            FocusTimer = 5.5f;

            // 自动吸附点击点 135px 内最值得集火的目标（优先幽灵宝船/巨妖/秘宝残骸！）
            SeaMonster picked = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.TelegraphTimer > 0f) continue;
                float d = Dist(FocusWorldX, FocusWorldY, m.X, m.Y);
                if (d <= 155f)
                {
                    float prio = (m.Kind == SeaMonsterKind.GhostGalleon || m.Kind == SeaMonsterKind.TreasureWreck || m.Kind == SeaMonsterKind.KrakenBoss) ? 0.55f : 1.0f;
                    if (d * prio < bestScore) { bestScore = d * prio; picked = m; }
                }
            }
            FocusMonsterId = picked != null ? picked.Id : -1;
            if (picked != null)
            {
                FocusWorldX = picked.X;
                FocusWorldY = picked.Y;
            }
        }

        public bool ChooseExtractNow()
        {
            if (Phase != VoyagePhase.Sailing && Phase != VoyagePhase.DeckPrep && Phase != VoyagePhase.WaveDecision) return false;
            FinalizeExtractionBonus();
            Phase = VoyagePhase.Extracted;
            SetBanner("满载破浪返航！黑市上秤变现！", 2.4f);
            return true;
        }

        void FinalizeExtractionBonus()
        {
            int baseSum = Hold.ComputeTotalEstimatedValue() + RunBonusGold;
            EscapeBonusGold = (int)Math.Round(baseSum * Math.Max(0f, PayoutMultiplier - 1f));
        }

        // =========================================================================
        // 无尽破浪实时主循环 Step(dt)
        // =========================================================================

        public void Step(float rawDt, out bool hitTakenThisFrame, out bool bossEventThisFrame)
        {
            hitTakenThisFrame = false;
            bossEventThisFrame = false;
            FrameEvents.Clear();

            if (rawDt <= 0f) return;
            if (EventBannerTimer > 0f) EventBannerTimer = Math.Max(0f, EventBannerTimer - rawDt);

            // 即使在起手 DeckPrep 态，活海波涛与两翼群岛也自然巡航前行，一眼充满生机！
            if (Phase == VoyagePhase.DeckPrep)
            {
                ElapsedTime += rawDt;
                StepOceanScrollAndScenery(rawDt, 165f);
                BoatHeadingDeg = 90f + (float)Math.Sin(ElapsedTime * 3.0f) * 14f;
                return;
            }
            if (Phase != VoyagePhase.Sailing) return;

            float dt = rawDt * BattleSpeedMultiplier;
            ElapsedTime += dt;
            if (InvulnTimer > 0f) InvulnTimer = Math.Max(0f, InvulnTimer - dt);
            if (SonarCooldown > 0f) SonarCooldown = Math.Max(0f, SonarCooldown - dt);
            if (SonarWaveTimer > 0f) SonarWaveTimer = Math.Max(0f, SonarWaveTimer - dt);
            if (ComboTimer > 0f)
            {
                ComboTimer = Math.Max(0f, ComboTimer - dt);
                if (ComboTimer <= 0f) ComboCount = 0;
            }

            // 衰减甲板每个武器格的实时开火后坐脉冲
            for (int i = 0; i < Hold.Items.Count; i++)
                if (Hold.Items[i].RecoilPulse > 0f)
                    Hold.Items[i].RecoilPulse = Math.Max(0f, Hold.Items[i].RecoilPulse - rawDt * 5.2f);

            // 1. 无限向前破浪滚动（海面 + 远岸群岛 + 海面礁石 1:1 绝对同步！）
            float scrollSpeed = (135f + (Progress.EngineLevel - 1) * 16f) * (IsComboFrenzy ? 1.30f : 1.0f);
            StepOceanScrollAndScenery(dt, scrollSpeed);
            VoyageDistance += scrollSpeed * 0.085f * dt;
            UpdateSectorProgression(ref bossEventThisFrame);
            RefreshSeaDangerState();

            // 2. 探照灯聚光瞄准与战船灵动横移倾向
            StepFocusAndBoatSway(dt);

            // 3. 持续地平线怪潮 + 浮沉秘宝残骸 + 幽灵宝船/巨妖王
            StepEndlessSpawner(dt);

            // 4. 甲板武器独立齐射 + 旋转水雷 + 弹道 + 金币磁吸 + 闪电
            StepDeckWeapons(dt);
            StepOrbitMines(dt);
            StepProjectiles(dt);
            StepGoldOrbs(dt);
            StepStormLightning(dt);

            if (StepBossTelegraphs(dt)) bossEventThisFrame = true;
            if (StepMonsters(dt)) hitTakenThisFrame = true;
        }

        void StepOceanScrollAndScenery(float dt, float scrollPxPerSec)
        {
            float dy = scrollPxPerSec * dt;
            OceanScrollY += dy;
            for (int i = 0; i < Scenery.Count; i++)
            {
                var sc = Scenery[i];
                sc.Y -= dy;
                if (sc.Y < SeaMinY - 260f)
                {
                    sc.Y = SeaMaxY + 180f + (float)_rng.NextDouble() * 140f;
                    if (sc.Variant < 4)
                    {
                        bool left = sc.X < 0f;
                        sc.X = left ? (-SeaHalfW - 45f + (float)_rng.NextDouble() * 55f) : (SeaHalfW + 45f - (float)_rng.NextDouble() * 55f);
                        sc.Variant = _rng.Next(4);
                    }
                    else
                    {
                        sc.X = (sc.X < 0f ? -1f : 1f) * (275f + (float)_rng.NextDouble() * 95f);
                    }
                }
            }
        }

        void UpdateSectorProgression(ref bool bossEvt)
        {
            int newSector = 1 + (int)(VoyageDistance / SectorDistanceSpan);
            if (newSector > CurrentSector)
            {
                CurrentSector = newSector;
                WaveCoins += 55 + CurrentSector * 15;
                if (HullHp < MaxHullHp) HullHp++;
                // 每跨越一片新海域：直接向底部托盘空投补给，零弹窗打断！
                DropOneLiveSupplyIntoTray();
                if (PrepTray.Count < 3) DropOneLiveSupplyIntoTray();

                FrameEvents.Add(new SimCombatEvent
                {
                    Kind = SimEventKind.SectorReached,
                    X = BoatX,
                    Y = BoatY,
                    Value = CurrentSector,
                    Label = $"驶入【{GetSectorTitle(CurrentSector)}】· 赏金倍率 ×{PayoutMultiplier:0.0}！",
                });
                SetBanner($"驶入【{GetSectorTitle(CurrentSector)}】· 赏金 ×{PayoutMultiplier:0.0}！", 2.8f);

                if (CurrentSector > _highestSectorEventTriggered)
                {
                    _highestSectorEventTriggered = CurrentSector;
                    if (CurrentSector == 2 || CurrentSector == 4)
                    {
                        SpawnGhostGalleonPass();
                    }
                    else if (CurrentSector == 3)
                    {
                        SpawnMonsterAt((float)(_rng.NextDouble() * 340.0 - 170.0), SeaMaxY - 20f, SeaMonsterKind.MimicLighthouse);
                        SetBanner("拟态灯妖自迷雾现身！点海聚光集火反杀！", 2.6f);
                    }
                    else if (CurrentSector >= 5)
                    {
                        SpawnBossWithTelegraph(true);
                        bossEvt = true;
                    }
                }
            }
        }

        void StepFocusAndBoatSway(float dt)
        {
            if (HasFocusTarget)
            {
                FocusTimer -= dt;
                if (FocusTimer <= 0f) { HasFocusTarget = false; FocusMonsterId = -1; }
                else if (FocusMonsterId > 0)
                {
                    var fm = FindAliveMonsterById(FocusMonsterId);
                    if (fm != null) { FocusWorldX = fm.X; FocusWorldY = fm.Y; }
                    else { FocusMonsterId = -1; }
                }
            }

            float desiredX = HasFocusTarget ? Clamp(FocusWorldX * 0.34f, -150f, 150f) : (float)Math.Sin(ElapsedTime * 0.65f) * 32f;
            BoatX = Lerp(BoatX, desiredX, Math.Min(1f, dt * 3.4f));

            float aimX = HasFocusTarget ? FocusWorldX : BoatX;
            float aimY = HasFocusTarget ? FocusWorldY : (BoatY + 340f);
            float targetAng = (float)(Math.Atan2(aimY - BoatY, aimX - BoatX) * 180.0 / Math.PI);
            BoatHeadingDeg = LerpAngleDeg(BoatHeadingDeg, Clamp(targetAng, 38f, 142f), Math.Min(1f, dt * 9f));
        }

        void StepEndlessSpawner(float dt)
        {
            _spawnTimer -= dt;
            int alive = CountAliveMonsters();
            int cap = Math.Min(22, 10 + CurrentSector * 3);
            if (_spawnTimer <= 0f && alive < cap)
            {
                int batch = Math.Min(4 + CurrentSector / 2, cap - alive);
                SpawnForwardSquad(batch, CurrentSector >= 2);
                _spawnTimer = Math.Max(0.85f, 1.95f - CurrentSector * 0.18f);
            }

            // 每 11 秒自北方地平线漂来一艘「浮沉秘宝残骸」，点击聚光击碎直接掉大红/扩建板！
            _wreckSpawnTimer -= dt;
            if (_wreckSpawnTimer <= 0f)
            {
                _wreckSpawnTimer = 11.5f;
                float wx = (float)(_rng.NextDouble() * 520.0 - 260.0);
                SpawnMonsterAt(wx, SeaMaxY + 25f, SeaMonsterKind.TreasureWreck);
            }
        }

        void SpawnForwardSquad(int count, bool allowSharks)
        {
            float laneCenter = (float)(_rng.NextDouble() * 540.0 - 270.0);
            for (int i = 0; i < count; i++)
            {
                float sx = Clamp(laneCenter + (i - count * 0.5f) * 78f + (float)(_rng.NextDouble() * 44.0 - 22.0), -SeaHalfW + 58f, SeaHalfW - 58f);
                float sy = SeaMaxY + 10f + (float)_rng.NextDouble() * 110f;
                bool shark = allowSharks && _rng.NextDouble() < (0.16 + CurrentSector * 0.05);
                SpawnMonsterAt(sx, sy, shark ? SeaMonsterKind.SawShark : SeaMonsterKind.Piranha);
            }
        }

        void SpawnGhostGalleonPass()
        {
            bool fromLeft = _rng.NextDouble() > 0.5;
            var g = SpawnMonsterAt(fromLeft ? -SeaHalfW + 35f : SeaHalfW - 35f, 205f, SeaMonsterKind.GhostGalleon);
            g.HorizontalDir = fromLeft ? 1f : -1f;
            SetBanner("幽灵宝船横穿海峡！点它聚光集火爆传世大红！", 2.8f);
        }

        public SeaMonster SpawnBossWithTelegraph(bool frenzy)
        {
            var boss = SpawnMonsterAt(0f, 150f, SeaMonsterKind.KrakenBoss);
            boss.IsAbyssalFrenzy = frenzy;
            boss.TelegraphTimer = BossTelegraphDuration;
            boss.Alive = false;
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.BossTelegraph, X = boss.X, Y = boss.Y, Label = "深渊巨妖王 2.4s 破水来袭！" });
            SetBanner("红涡警报 · 深渊巨妖王破水来袭！", 2.8f);
            return boss;
        }

        SeaMonster SpawnMonsterAt(float x, float y, SeaMonsterKind kind)
        {
            float secScale = 1f + (CurrentSector - 1) * 0.30f + Zone.Index * 0.35f;
            int hp = kind switch
            {
                SeaMonsterKind.Piranha => (int)Math.Round(34 * secScale),
                SeaMonsterKind.SawShark => (int)Math.Round(108 * secScale),
                SeaMonsterKind.TreasureWreck => (int)Math.Round(120 * secScale),
                SeaMonsterKind.GhostGalleon => (int)Math.Round(360 * secScale),
                SeaMonsterKind.MimicLighthouse => (int)Math.Round(260 * secScale),
                _ => (int)Math.Round(760 * secScale),
            };
            float spd = kind switch
            {
                SeaMonsterKind.Piranha => 92f + CurrentSector * 10f,
                SeaMonsterKind.SawShark => 112f + CurrentSector * 10f,
                SeaMonsterKind.TreasureWreck => 72f,
                SeaMonsterKind.GhostGalleon => 88f,
                SeaMonsterKind.MimicLighthouse => 82f + CurrentSector * 6f,
                _ => 64f + Zone.Index * 6f,
            };
            int bounty = kind switch
            {
                SeaMonsterKind.Piranha => 75 + CurrentSector * 22 + Zone.Index * 35,
                SeaMonsterKind.SawShark => 240 + CurrentSector * 60 + Zone.Index * 80,
                SeaMonsterKind.TreasureWreck => 650 + CurrentSector * 180,
                SeaMonsterKind.GhostGalleon => 1800 + Zone.Index * 600,
                SeaMonsterKind.MimicLighthouse => 1500 + Zone.Index * 500,
                _ => 3600 + Zone.Index * 1200,
            };
            float radius = kind switch
            {
                SeaMonsterKind.KrakenBoss => 70f,
                SeaMonsterKind.GhostGalleon => 64f,
                SeaMonsterKind.TreasureWreck => 54f,
                SeaMonsterKind.MimicLighthouse => 52f,
                SeaMonsterKind.SawShark => 38f,
                _ => 26f,
            };
            var m = new SeaMonster
            {
                Id = _nextEntityId++,
                Kind = kind,
                X = Clamp(x, -SeaHalfW + 45f, SeaHalfW - 45f),
                Y = y,
                AngleDeg = 270f,
                Hp = hp,
                MaxHp = hp,
                Speed = spd,
                Radius = radius,
                GoldBounty = bounty,
                Alive = kind != SeaMonsterKind.KrakenBoss,
                TelegraphTimer = kind == SeaMonsterKind.KrakenBoss ? BossTelegraphDuration : 0f,
                LateralPhase = (float)(_rng.NextDouble() * 6.28),
                LateralAmp = kind == SeaMonsterKind.Piranha ? 45f : (kind == SeaMonsterKind.SawShark ? 28f : 0f),
            };
            Monsters.Add(m);
            return m;
        }

        // =========================================================================
        // 甲板各武备实时开火（开火同时触发对应甲板格子 RecoilPulse 跳动！）
        // =========================================================================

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
                    var target = PickCombatTarget(820f);
                    if (target == null) { wpn.FireTimer = 0.08f; continue; }
                    FireDeckHarpoonCannon(wpn, target);
                    float cd = Math.Max(0.18f, (wpn.MergeTier >= 4 ? 0.42f : 0.58f) / spdMul);
                    wpn.FireInterval = cd;
                    wpn.FireTimer = cd;
                    wpn.RecoilPulse = 1.0f;
                }
                else if (kind == DeckItemKind.TeslaCoil)
                {
                    var target = PickCombatTarget(760f);
                    if (target == null) { wpn.FireTimer = 0.10f; continue; }
                    FireDeckTeslaCoil(wpn, target);
                    float cd = Math.Max(0.55f, (wpn.MergeTier >= 4 ? 1.28f : 1.85f) / spdMul);
                    wpn.FireInterval = cd;
                    wpn.FireTimer = cd;
                    wpn.RecoilPulse = 1.0f;
                }
                else if (kind == DeckItemKind.FrostAnchor)
                {
                    var target = PickCombatTarget(620f);
                    if (target == null) { wpn.FireTimer = 0.14f; continue; }
                    FireDeckFrostAnchor(wpn);
                    float cd = Math.Max(1.05f, 2.65f / spdMul);
                    wpn.FireInterval = cd;
                    wpn.FireTimer = cd;
                    wpn.RecoilPulse = 1.0f;
                }
            }
        }

        SeaMonster PickCombatTarget(float maxRange)
        {
            if (HasFocusTarget && FocusMonsterId > 0)
            {
                var focused = FindAliveMonsterById(FocusMonsterId);
                if (focused != null && Dist(BoatX, BoatY, focused.X, focused.Y) <= maxRange)
                    return focused;
            }
            SeaMonster best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.TelegraphTimer > 0f || m.Y > SeaMaxY + 30f) continue;
                float d = Dist(BoatX, BoatY, m.X, m.Y);
                if (d > maxRange) continue;
                // 优先打冲到舰首跟前的威胁怪，若聚焦区附近有怪优先锁聚焦区
                float focusBias = HasFocusTarget ? Dist(FocusWorldX, FocusWorldY, m.X, m.Y) * 0.45f : 0f;
                float s = d + focusBias;
                if (s < bestScore) { bestScore = s; best = m; }
            }
            return best;
        }

        void FireDeckHarpoonCannon(CargoLootItem wpn, SeaMonster target)
        {
            int tier = wpn.MergeTier;
            int barrels = tier switch { 1 => 1, 2 => 2, 3 => 3, _ => 5 };
            int baseDmg = tier switch { 1 => 32, 2 => 46, 3 => 68, _ => 102 };
            baseDmg = (int)Math.Round(baseDmg * (1f + (Progress.WinchLevel - 1) * 0.12f));
            bool hasFrost = Hold.HasAdjacentWeaponKind(wpn, DeckItemKind.FrostAnchor, out _);
            if (hasFrost) baseDmg = (int)Math.Round(baseDmg * 1.32f);
            bool isFocused = HasFocusTarget && target.Id == FocusMonsterId;
            if (isFocused) baseDmg = (int)Math.Round(baseDmg * 1.30f);

            // 略微预判横穿宝船提前量，并赋予聚光集火弹道 +1 穿透，确保点谁打谁绝不被小怪挡枪！
            float leadX = target.X + (target.Kind == SeaMonsterKind.GhostGalleon ? target.HorizontalDir * target.Speed * 0.35f : 0f);
            float aimDeg = (float)(Math.Atan2(target.Y - BoatY, leadX - BoatX) * 180.0 / Math.PI);
            float spread = barrels == 1 ? 0f : (barrels == 2 ? 9f : (barrels == 3 ? 11f : 8.5f));
            float critChance = (tier >= 2 ? 0.24f : 0.14f) + (IsComboFrenzy ? 0.18f : 0f);

            for (int b = 0; b < barrels; b++)
            {
                float aDeg = aimDeg + (barrels == 1 ? 0f : (b - (barrels - 1) * 0.5f) * spread);
                float aRad = aDeg * (float)(Math.PI / 180.0);
                float pSpd = tier >= 3 ? 920f : 800f;
                bool crit = _rng.NextDouble() < critChance;
                Projectiles.Add(new HarpoonProjectile
                {
                    Id = _nextEntityId++,
                    X = BoatX + (float)Math.Cos(aRad) * 44f,
                    Y = BoatY + (float)Math.Sin(aRad) * 44f,
                    Vx = (float)Math.Cos(aRad) * pSpd,
                    Vy = (float)Math.Sin(aRad) * pSpd,
                    AngleDeg = aDeg,
                    Damage = crit ? (int)Math.Round(baseDmg * 1.65f) : baseDmg,
                    Tier = tier,
                    PierceLeft = (tier >= 4 ? 2 : (tier >= 3 ? 1 : 0)) + (isFocused ? 1 : 0),
                    IsCrit = crit || isFocused,
                    IsFrost = hasFrost,
                    IsExplosive = tier >= 3 || hasFrost,
                    Life = 1.05f,
                    Alive = true,
                });
            }
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.HarpoonFired, X = BoatX, Y = BoatY + 46f, Value = tier, IsCrit = tier >= 3 });
        }

        void FireDeckTeslaCoil(CargoLootItem wpn, SeaMonster first)
        {
            int tier = wpn.MergeTier;
            int jumps = tier switch { 1 => 2, 2 => 4, 3 => 6, _ => 9 };
            int boltDmg = tier switch { 1 => 38, 2 => 62, 3 => 96, _ => 154 };
            boltDmg = (int)Math.Round(boltDmg * (1f + (Progress.WinchLevel - 1) * 0.12f));
            bool superconduct = Hold.HasAdjacentWeaponKind(wpn, DeckItemKind.FrostAnchor, out _);

            var hitIds = new HashSet<int>();
            float fromX = BoatX;
            float fromY = BoatY + 34f;
            SeaMonster cur = first;

            for (int j = 0; j < jumps && cur != null; j++)
            {
                hitIds.Add(cur.Id);
                FrameEvents.Add(new SimCombatEvent
                {
                    Kind = SimEventKind.ChainLightningArc,
                    X = fromX, Y = fromY, AuxX = cur.X, AuxY = cur.Y,
                    Value = boltDmg, IsCrit = tier >= 3 || superconduct,
                });
                ApplyDamageToMonster(cur, boltDmg, tier >= 3 || superconduct, 0f, 1f);
                if (tier >= 2 && cur.Alive) cur.SlowTimer = Math.Max(cur.SlowTimer, 1.4f);

                if (superconduct)
                {
                    int blastDmg = (int)Math.Round(boltDmg * 0.65f);
                    FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.SuperconductBlast, X = cur.X, Y = cur.Y, Value = blastDmg, IsCrit = true });
                    for (int k = 0; k < Monsters.Count; k++)
                    {
                        var o = Monsters[k];
                        if (!o.Alive || o.Id == cur.Id || o.TelegraphTimer > 0f) continue;
                        if (Dist(cur.X, cur.Y, o.X, o.Y) <= 135f)
                        {
                            o.SlowTimer = Math.Max(o.SlowTimer, 1.8f);
                            ApplyDamageToMonster(o, blastDmg, true, 0f, 1f);
                        }
                    }
                }

                fromX = cur.X; fromY = cur.Y;
                SeaMonster next = null;
                float bestD = 320f;
                for (int k = 0; k < Monsters.Count; k++)
                {
                    var o = Monsters[k];
                    if (!o.Alive || o.TelegraphTimer > 0f || hitIds.Contains(o.Id)) continue;
                    float d = Dist(fromX, fromY, o.X, o.Y);
                    if (d < bestD) { bestD = d; next = o; }
                }
                cur = next;
            }
        }

        void FireDeckFrostAnchor(CargoLootItem wpn)
        {
            int tier = wpn.MergeTier;
            float rad = tier switch { 1 => 340f, 2 => 410f, 3 => 480f, _ => 560f };
            int dmg = tier switch { 1 => 32, 2 => 54, 3 => 88, _ => 142 };
            float slowDur = tier switch { 1 => 2.4f, 2 => 3.0f, 3 => 3.8f, _ => 4.5f };

            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.FrostNovaBlast, X = BoatX, Y = BoatY + 40f, Value = (int)rad, IsCrit = tier >= 3 });
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.TelegraphTimer > 0f) continue;
                if (Dist(BoatX, BoatY, m.X, m.Y) <= rad)
                {
                    m.SlowTimer = Math.Max(m.SlowTimer, slowDur);
                    ApplyDamageToMonster(m, dmg, tier >= 3, 0f, 1f);
                }
            }
        }

        void StepOrbitMines(float dt)
        {
            if (OrbitMines.Count == 0) return;
            _orbitMineBaseAngle += dt * (_maxMineTier >= 3 ? 3.0f : 2.3f);
            int mineDmg = _maxMineTier switch { 1 => 82, 2 => 132, 3 => 210, _ => 325 };
            float blastRad = _maxMineTier >= 3 ? 175f : 140f;
            float recharge = _maxMineTier >= 4 ? 1.4f : (_maxMineTier >= 3 ? 2.0f : 2.6f);

            // 舰首弧形护航雷阵：浮雷在船首前方 125~175px 宽弧扫荡，直接拦爆所有扑向船头的怪群！
            for (int i = 0; i < OrbitMines.Count; i++)
            {
                var mine = OrbitMines[i];
                if (mine.Cooldown > 0f) mine.Cooldown = Math.Max(0f, mine.Cooldown - dt);
                float arc = (float)Math.Sin(_orbitMineBaseAngle + i * (Math.PI * 2.0 / OrbitMines.Count)) * 1.15f;
                mine.AngleRad = (float)(Math.PI * 0.5) + arc;
                float rX = 165f + (i % 2) * 35f;
                float rY = 128f + (i % 2) * 28f;
                mine.X = BoatX + (float)Math.Cos(mine.AngleRad) * rX;
                mine.Y = BoatY + (float)Math.Sin(mine.AngleRad) * rY;
                if (!mine.Ready) continue;

                for (int j = 0; j < Monsters.Count; j++)
                {
                    var m = Monsters[j];
                    if (!m.Alive || m.TelegraphTimer > 0f) continue;
                    if (Dist(mine.X, mine.Y, m.X, m.Y) <= m.Radius + 34f)
                    {
                        mine.Cooldown = recharge;
                        FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.MineExploded, X = mine.X, Y = mine.Y, Value = mineDmg, IsCrit = _maxMineTier >= 3 });
                        for (int k = 0; k < Monsters.Count; k++)
                        {
                            var o = Monsters[k];
                            if (!o.Alive || o.TelegraphTimer > 0f) continue;
                            if (Dist(mine.X, mine.Y, o.X, o.Y) <= blastRad)
                                ApplyDamageToMonster(o, mineDmg, true, 0f, 1f);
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
                if (p.Life <= 0f || Math.Abs(p.X) > SeaHalfW + 80f || p.Y < SeaMinY - 80f || p.Y > SeaMaxY + 120f)
                {
                    p.Alive = false; Projectiles.RemoveAt(i); continue;
                }

                for (int j = 0; j < Monsters.Count; j++)
                {
                    var m = Monsters[j];
                    if (!m.Alive || m.TelegraphTimer > 0f) continue;
                    if (Dist(p.X, p.Y, m.X, m.Y) <= m.Radius + 20f)
                    {
                        ApplyDamageToMonster(m, p.Damage, p.IsCrit, p.Vx, p.Vy);
                        if (p.IsFrost && m.Alive) m.SlowTimer = Math.Max(m.SlowTimer, 2.0f);
                        if (p.IsExplosive)
                        {
                            int splashDmg = (int)Math.Round(p.Damage * 0.55f);
                            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.MineExploded, X = p.X, Y = p.Y, Value = splashDmg, IsCrit = p.Tier >= 3 });
                            for (int k = 0; k < Monsters.Count; k++)
                            {
                                var o = Monsters[k];
                                if (!o.Alive || o.Id == m.Id || o.TelegraphTimer > 0f) continue;
                                if (Dist(p.X, p.Y, o.X, o.Y) <= 110f)
                                    ApplyDamageToMonster(o, splashDmg, false, 0f, 1f);
                            }
                        }
                        if (p.PierceLeft > 0) { p.PierceLeft--; p.X += p.Vx * 0.04f; p.Y += p.Vy * 0.04f; }
                        else { p.Alive = false; Projectiles.RemoveAt(i); }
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
            if (m.Kind == SeaMonsterKind.Piranha || m.Kind == SeaMonsterKind.SawShark)
                m.Y = Math.Min(SeaMaxY, m.Y + (m.Kind == SeaMonsterKind.Piranha ? 20f : 10f));
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.MonsterHit, X = m.X, Y = m.Y, Value = dmg, IsCrit = isCrit });
            if (m.Hp <= 0) KillMonster(m);
        }

        void KillMonster(SeaMonster m)
        {
            if (!m.Alive) return;
            m.Alive = false;
            MonstersKilled++;
            ComboCount++;
            ComboTimer = 3.4f;
            if (ComboCount > BestCombo) BestCombo = ComboCount;
            WaveCoins += (m.Kind == SeaMonsterKind.Piranha ? 9 : 24);

            // 推进实时空投补给能量条：每斩杀约 8 只怪即自动往底部托盘空投 1 件新武备/扩建板！
            SupplyCharge += (m.Kind == SeaMonsterKind.Piranha ? 0.125f : 0.35f);
            if (SupplyCharge >= 1.0f)
            {
                SupplyCharge -= 1.0f;
                DropOneLiveSupplyIntoTray();
            }

            bool isBig = m.Kind == SeaMonsterKind.KrakenBoss || m.Kind == SeaMonsterKind.GhostGalleon
                      || m.Kind == SeaMonsterKind.MimicLighthouse || m.Kind == SeaMonsterKind.TreasureWreck;
            if (m.Kind == SeaMonsterKind.KrakenBoss) BossesKilled++;

            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.MonsterKilled, X = m.X, Y = m.Y, Value = m.GoldBounty, IsCrit = isBig });

            int orbCount = isBig ? 5 : 2;
            int eachGold = Math.Max(20, m.GoldBounty / orbCount);
            for (int k = 0; k < orbCount; k++)
            {
                double ang = _rng.NextDouble() * Math.PI * 2.0;
                GoldOrbs.Add(new GoldOrb
                {
                    Id = _nextEntityId++, X = m.X, Y = m.Y,
                    Vx = (float)Math.Cos(ang) * 140f, Vy = (float)Math.Sin(ang) * 140f,
                    Amount = eachGold, Alive = true,
                });
            }

            if (m.Kind == SeaMonsterKind.TreasureWreck)
            {
                var td = RollSectorTreasure(CurrentSector, false);
                _queuedBonusTreasures.Add(td.Id);
                DropOneLiveSupplyIntoTray();
                SetBanner($"轰开秘宝残骸！【{td.Name}】飞入甲板补给槽！", 2.5f);
            }
            else if (m.Kind == SeaMonsterKind.GhostGalleon)
            {
                _queuedBonusTreasures.Add(CurrentSector >= 4 ? "emperor_crown" : "abyss_pearl");
                DropOneLiveSupplyIntoTray();
                SetBanner("击沉幽灵宝船！传世大红空降底部托盘！", 2.8f);
            }
            else if (m.Kind == SeaMonsterKind.MimicLighthouse)
            {
                _queuedBonusTreasures.Add("cthulhu_idol");
                DropOneLiveSupplyIntoTray();
                SetBanner("反杀拟态灯妖！翡翠深渊权杖空降托盘！", 2.6f);
            }
            else if (m.Kind == SeaMonsterKind.KrakenBoss)
            {
                var crown = Hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), (int)Math.Round(19800 * Zone.ValueMultiplier), true);
                if (!Hold.TryAutoFit(crown))
                {
                    _queuedBonusTreasures.Add("emperor_crown");
                    DropOneLiveSupplyIntoTray();
                }
                SetBanner("屠灭深渊巨妖王！传世黄金王冠到手，可随时返航暴富！", 3.2f);
            }
        }

        void StepGoldOrbs(float dt)
        {
            for (int i = GoldOrbs.Count - 1; i >= 0; i--)
            {
                var o = GoldOrbs[i];
                if (!o.Alive) { GoldOrbs.RemoveAt(i); continue; }
                o.Age += dt;
                if (o.Age < 0.18f) { o.X += o.Vx * dt; o.Y += o.Vy * dt; o.Vx *= 0.9f; o.Vy *= 0.9f; }
                else
                {
                    float dx = BoatX - o.X, dy = BoatY - o.Y;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d <= 52f || o.Age > 2.0f)
                    {
                        RunBonusGold += o.Amount;
                        o.Alive = false;
                        FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.CoinCollected, X = BoatX, Y = BoatY, Value = o.Amount });
                        GoldOrbs.RemoveAt(i);
                        continue;
                    }
                    float pull = 620f + o.Age * 620f;
                    o.X += (dx / d) * pull * dt;
                    o.Y += (dy / d) * pull * dt;
                }
            }
        }

        bool StepBossTelegraphs(float dt)
        {
            bool evt = false;
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (m.TelegraphTimer > 0f)
                {
                    m.TelegraphTimer = Math.Max(0f, m.TelegraphTimer - dt);
                    if (m.TelegraphTimer <= 0f)
                    {
                        m.Alive = true;
                        evt = true;
                        FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.BossBreached, X = m.X, Y = m.Y, Label = "深渊巨妖王破水而出！" });
                        FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.LightningStrike, X = m.X, Y = m.Y + 80f, Value = 2 });
                        SetBanner("深渊巨妖王破水而出！全舰齐射！", 2.8f);
                    }
                }
            }
            return evt;
        }

        bool StepMonsters(float dt)
        {
            bool hitBoat = false;
            for (int i = Monsters.Count - 1; i >= 0; i--)
            {
                var m = Monsters[i];
                if (m.HitFlashTimer > 0f) m.HitFlashTimer = Math.Max(0f, m.HitFlashTimer - dt);
                if (m.SlowTimer > 0f) m.SlowTimer = Math.Max(0f, m.SlowTimer - dt);
                if (!m.Alive)
                {
                    if (m.TelegraphTimer <= 0f) Monsters.RemoveAt(i);
                    continue;
                }
                if (m.AttackCooldown > 0f) m.AttackCooldown = Math.Max(0f, m.AttackCooldown - dt);
                if (m.StunTimer > 0f) { m.StunTimer = Math.Max(0f, m.StunTimer - dt); continue; }

                float slowMul = m.SlowTimer > 0f ? 0.50f : 1.0f;

                if (m.Kind == SeaMonsterKind.GhostGalleon)
                {
                    // 横穿海峡：没打沉会逃出画外，强迫玩家立刻点击海面聚光集火拦截！
                    m.X += m.HorizontalDir * m.Speed * slowMul * dt;
                    m.Y += (float)Math.Sin(ElapsedTime * 1.4f + m.LateralPhase) * 18f * dt;
                    m.AngleDeg = m.HorizontalDir > 0f ? 0f : 180f;
                    if (Math.Abs(m.X) > SeaHalfW + 140f) { m.Alive = false; Monsters.RemoveAt(i); }
                    continue;
                }

                if (m.Kind == SeaMonsterKind.TreasureWreck)
                {
                    // 随波涛匀速漂过海峡，打碎即爆秘宝，放过则漂走！
                    m.Y -= m.Speed * dt;
                    if (m.Y < SeaMinY - 110f) { m.Alive = false; Monsters.RemoveAt(i); }
                    continue;
                }

                // 自北方地平线成群压向舰首！
                float dx = BoatX - m.X;
                float dy = BoatY - m.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d > 2f)
                {
                    float sway = (float)Math.Sin(ElapsedTime * 2.4f + m.LateralPhase) * m.LateralAmp;
                    m.X = Clamp(m.X + ((dx / d) * m.Speed * 0.55f + sway) * slowMul * dt, -SeaHalfW + 42f, SeaHalfW - 42f);
                    m.Y += (dy / d) * m.Speed * slowMul * dt;
                    m.AngleDeg = (float)(Math.Atan2(dy, dx) * 180.0 / Math.PI);
                }

                if (d <= m.Radius + BoatCollisionRadius && m.AttackCooldown <= 0f && InvulnTimer <= 0f)
                {
                    m.AttackCooldown = 1.4f;
                    InvulnTimer = 0.95f;
                    HullHp = Math.Max(0, HullHp - 1);
                    hitBoat = true;
                    FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.BoatHit, X = BoatX, Y = BoatY, Value = 1 });
                    // 撞船后弹回上方留出反打空间
                    m.Y += 125f;

                    if (HullHp <= 0)
                    {
                        Phase = RescueAdUsed ? VoyagePhase.LostAtSea : VoyagePhase.SinkingRescue;
                        SetBanner(Phase == VoyagePhase.SinkingRescue ? "船体破裂！紧急满甲复活震碎怪潮！" : "船毁沉海...", 2.5f);
                        return hitBoat;
                    }
                }
            }
            return hitBoat;
        }

        void StepStormLightning(float dt)
        {
            if (SeaDangerLevel < 0.55f) return;
            _lightningTimer -= dt;
            if (_lightningTimer <= 0f)
            {
                _lightningTimer = 4.2f + (float)_rng.NextDouble() * 3.0f;
                FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.LightningStrike, X = (float)(_rng.NextDouble() * 440.0 - 220.0), Y = 260f, Value = SeaStateTier });
            }
        }

        public void RefreshSeaDangerState()
        {
            float d = Clamp((VoyageDistance / (SectorDistanceSpan * 4.2f)), 0f, 1f);
            SeaDangerLevel = d;
        }

        SeaMonster FindAliveMonsterById(int id)
        {
            for (int i = 0; i < Monsters.Count; i++)
                if (Monsters[i].Id == id && Monsters[i].Alive) return Monsters[i];
            return null;
        }

        int CountAliveMonsters()
        {
            int c = 0;
            for (int i = 0; i < Monsters.Count; i++)
                if (Monsters[i].Alive || Monsters[i].TelegraphTimer > 0f) c++;
            return c;
        }

        // =========================================================================
        // 主动重击声呐大招 & IAA 激励复活 & 巡检演示钩子
        // =========================================================================

        public bool TryTriggerSonarPulse(out int hitCount, out int killedCount)
        {
            hitCount = 0;
            killedCount = 0;
            if (Phase != VoyagePhase.Sailing || SonarCooldown > 0f) return false;

            SonarCooldown = SonarCooldownMax;
            SonarWaveTimer = 1.05f;
            float stunDur = GameDefs.GetSonarStunDuration(Progress.SonarLevel);
            int sonarDmg = GameDefs.GetSonarDamage(Progress.SonarLevel) + CurrentSector * 22;
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.SonarBlast, X = BoatX, Y = BoatY + 40f, Value = sonarDmg });

            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.TelegraphTimer > 0f) continue;
                m.StunTimer = stunDur;
                if (m.Kind != SeaMonsterKind.GhostGalleon && m.Kind != SeaMonsterKind.TreasureWreck)
                    m.Y = Math.Min(SeaMaxY - 30f, m.Y + (m.Kind == SeaMonsterKind.KrakenBoss ? 120f : 220f));
                bool wasAlive = m.Alive;
                ApplyDamageToMonster(m, sonarDmg, true, 0f, 1f);
                hitCount++;
                if (wasAlive && !m.Alive) killedCount++;
            }
            SetBanner(killedCount > 0 ? $"舰首声呐震杀 {killedCount} 只海怪！" : $"重击声呐击退全屏 {hitCount} 只海怪！", 2.0f);
            return true;
        }

        public bool ApplyAdEmergencyBasket()
        {
            if (!Hold.ActivateEmergencyBasket()) return false;
            RefreshDeckState();
            SetBanner("船舷紧急扩建完成！新增战舰甲板炮位！", 2.0f);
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
                if (m.Kind != SeaMonsterKind.KrakenBoss) KillMonster(m);
                else { m.StunTimer = 4.0f; m.Y = Math.Min(SeaMaxY - 40f, m.Y + 240f); }
            }
            SetBanner("满血复活！震碎周边狂潮！", 2.2f);
            return true;
        }

        public void ConfirmAbandonAtSea()
        {
            if (Phase != VoyagePhase.SinkingRescue) return;
            Hold.ClearAll();
            RunBonusGold = 0;
            Phase = VoyagePhase.LostAtSea;
        }

        public void SetupForShowcaseSector(int sector, VoyagePhase targetPhase)
        {
            CurrentSector = Math.Max(1, sector);
            VoyageDistance = (CurrentSector - 1) * SectorDistanceSpan + 95f;
            _highestSectorEventTriggered = CurrentSector;
            RefreshDeckState();
            RefreshSeaDangerState();
            Phase = targetPhase;
            EventBannerTimer = 0f;
            LastEventBanner = "";
            if (targetPhase == VoyagePhase.Sailing)
            {
                Monsters.Clear();
                SpawnForwardSquad(6, CurrentSector >= 2);
                // 将先头部队直接带入海面中段激战带，一眼呈现高密度弹幕与链雷割草爽感！
                for (int i = 0; i < Monsters.Count; i++)
                {
                    Monsters[i].X = -240f + i * 95f;
                    Monsters[i].Y = 175f + (i % 2) * 90f;
                }
                if (CurrentSector == 2)
                {
                    SpawnGhostGalleonPass();
                    var g = Monsters[Monsters.Count - 1];
                    g.X = 115f;
                    g.Y = 205f;
                    g.HorizontalDir = -1f;
                    EventBannerTimer = 0f;
                    SpawnMonsterAt(-180f, 130f, SeaMonsterKind.TreasureWreck);
                }
                if (CurrentSector >= 5)
                {
                    var boss = SpawnBossWithTelegraph(true);
                    boss.TelegraphTimer = 0f;
                    boss.Alive = true;
                    boss.X = 25f;
                    boss.Y = 148f;
                    EventBannerTimer = 0f;
                }
            }
        }

        // =========================================================================
        // 黑市上秤鉴宝报告
        // =========================================================================

        public AppraisalReport BuildAppraisalReport()
        {
            RefreshDeckState();
            var report = new AppraisalReport
            {
                WasRescueExtracted = WasRescueExtracted,
                CombatBountyGold = RunBonusGold,
                WavesCleared = CurrentSector,
                WavePayoutMultiplier = PayoutMultiplier,
            };
            var newlySeen = new HashSet<string>();

            for (int i = 0; i < Hold.Items.Count; i++)
            {
                var item = Hold.Items[i];
                if (!item.IsTreasure) continue;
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
                else trait = "未开封（可撬锁）";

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
                    InstanceId = item.InstanceId, Def = def, BaseValue = item.EstimatedValue,
                    TraitMultiplier = mult, TraitLabel = trait, FinalValue = finalVal,
                    IsNewCodex = isNew, IsLockedChest = def.IsLockedChest,
                });
                report.BaseTotalGold += finalVal;
            }

            if (DeckPower.TreasureValueBonusRatio > 0f && report.BaseTotalGold > 0)
                report.SynergyBonusGold = (int)Math.Round(report.BaseTotalGold * DeckPower.TreasureValueBonusRatio);
            FinalizeExtractionBonus();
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
            string chosenId = _rng.NextDouble() < 0.72 ? mythicIds[_rng.Next(mythicIds.Length)] : epicIds[_rng.Next(epicIds.Length)];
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
            if (report == null) { Progress.Gold += 300; return 300; }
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
            float dx = x1 - x2, dy = y1 - y2;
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
