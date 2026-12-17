using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public enum VoyagePhase
    {
        Sailing = 0,       // 全屏 92% 无尽活海 1:1 丝滑直控激战（0 秒进局立刻开火割草！）
        SkillDraft = 1,    // 满经验暂停 3 选 1 武器进化（大卡 1 秒拍选，关窗赠 0.55s 无敌护盾！）
        CargoFull = 2,     // 秘宝宝舱全满又爆传世大红时的 1 次爽感抉择（看广告扩 +3 格全都要 vs 替换最便宜）
        SinkingRescue = 3, // 船毁护金满血复活（IAA #1 最高转化损失厌恶点）
        Extracted = 4,     // 左转冲入绿光灯塔安全返航 / 斩杀巨妖王凯旋 -> 回港黑市鉴宝
        LostAtSea = 5,     // 沉海归零
    }

    public enum SeaMonsterKind
    {
        Piranha = 0,         // 深海鱼怪群（成群自北方冲锋而来，绝对只顺流加速前进、永不倒游！）
        SawShark = 1,        // 锯齿巨鲨（0.65s 红线激光预警后高速直线冲刺，极具躲避爽感！）
        KrakenBoss = 2,      // 深渊巨妖王（第 3 海区压顶登场，发射扇形可躲墨球 + 红圈触手砸击！）
        GhostGalleon = 3,    // 逃窜的幽灵运宝船（向北逃窜、我们高速追尾击沉 -> 必爆传世大红 + 全屏磁铁！）
        MimicLighthouse = 4, // 拟态灯妖（高危精英，击杀爆珍奇秘宝！）
        TreasureWreck = 5,   // 漂浮秘宝沉船（严格 1:1 随海流漂来，打爆或贴脸撞开即喷经验雨与大红！）
    }

    public enum RogueSkillId
    {
        HarpoonCannon = 0,  // 重型鱼叉炮（Lv1双联 -> Lv2三联扇射 -> Lv3五联烈焰 -> Lv4超武猩红加特林！）
        TeslaCoil = 1,      // 高压雷电链（自动链雷 3->5->8 跳 -> Lv4超武雷神风暴！）
        OrbitMines = 2,     // 环船爆裂雷（2->4->6 枚高速环船触爆 -> Lv4超武核爆雷阵！）
        FrostNova = 3,      // 寒潮极光环（全船冰环减速+超导冰雷 -> Lv4超武绝对零度！）
        MagnetWinch = 4,    // 强磁摸金绞盘（大范围磁吸+沉船宝物增幅+立吸全场经验金币！）
        GreedOverdrive = 5, // 贪婪过载核心（每带 1 件大红全船射速+16%、炮伤+15%，越贪越无敌！）
    }

    public enum SeaGateBuffKind
    {
        FireRateUp = 0,     // 射速 +25%
        DamageUp = 1,       // 炮伤 +30%
        HealAndMagnet = 2,  // 耐久 +1 & 全屏吸金
        BonusTreasure = 3,  // 立刻空降 1 件珍奇秘宝！
    }

    public enum SimEventKind
    {
        HarpoonFired = 0,
        MonsterHit = 1,
        MonsterKilled = 2,
        CoinCollected = 3,
        BossBreached = 8,
        BoatHit = 9,
        SonarBlast = 10,
        LightningStrike = 11,
        ChainLightningArc = 13,
        MineExploded = 14,
        FrostNovaBlast = 23,
        SuperconductBlast = 24,
        TreasurePicked = 28,
        LevelUpReady = 29,
        GatePassed = 30,
        StageEntered = 31,
        BossSlain = 32,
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

    public sealed class CarriedTreasure
    {
        public int InstanceId;
        public LootDef Def;
        public int EstimatedValue;
        public bool IsDeepSeaMythic;
    }

    public sealed class RogueSkillOption
    {
        public RogueSkillId Skill;
        public int NextLevel;
        public bool IsSuperEvolution;
        public string Title;
        public string Desc;
        public string IconArt;
    }

    public sealed class SeaGateOption
    {
        public int Id;
        public float X;
        public float Y;
        public float HalfWidth;
        public SeaGateBuffKind Buff;
        public string Label;
        public bool IsLeft;
        public bool Consumed;
        public int PairId;
    }

    public sealed class ExtractionFork
    {
        public int Id;
        public float Y;
        public float LeftX;  // 左航道：救赎绿光灯塔（安全返航）
        public float RightX; // 右航道：猩红风暴深潜（翻倍倍率）
        public int TargetNextStage;
        public float NextStageMultiplier;
        public bool Resolved;
    }

    public sealed class SeaMonster
    {
        public int Id;
        public SeaMonsterKind Kind;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float AngleDeg;
        public int Hp;
        public int MaxHp;
        public float SwimSpeed; // 相对海水的游速（>0 朝南扑船，绝不比海水慢！）
        public float Radius;
        public int GoldBounty;
        public int ExpValue;
        public bool Alive;
        public float StunTimer;
        public float SlowTimer;
        public float HitSlowTimer;
        public float HitFlashTimer;
        public float HitBounceTimer;
        public float ChargeTelegraphTimer; // 锯齿鲨 0.65s 红线冲锋预警！
        public bool IsCharging;
        public float LateralPhase;
        public float LateralAmp;
        public float HorizontalDir;
        public float BossShootTimer;
        public float BossSlamTimer;
        public int BossMilestoneMask; // 75% / 50% / 25% 血量喷宝标记
    }

    public sealed class EnemyBullet
    {
        public int Id;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Radius;
        public float Life;
        public bool Alive;
    }

    public sealed class DangerRing
    {
        public int Id;
        public float X;
        public float Y;
        public float Radius;
        public float Timer;
        public float Duration;
        public bool Alive;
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
        public int GoldAmount;
        public int ExpAmount;
        public bool IsExpGem;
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
    /// 《暗潮摸金船》v7.0 【92% 全屏实景活海单指动作割草 × 伽利略真实海流物理 × 肉鸽 3 选 1 超武进化 × 海面实景灯塔分岔撤离】核心仿真引擎：
    /// - 彻底删除局内常驻 46% 静态格子！全屏 1:1 相对位移直控战船（手指不遮船、零惯性零漂移、宽容核心受击箱）；
    /// - 严格伽利略相对速度定律：海面/岛礁/沉船/武装门/灯塔严格以 -OceanScrollSpeed 1:1 同步南下；
    ///   所有扑船海怪屏幕下移速度严格满足 Vy = -(OceanScrollSpeed + SwimSpeed*slowMul)，彻底取消 +Y 瞬移击退，数学级 100% 根治“鱼倒游”；
    /// - 0 秒出港即开火割草：每 8~12 秒满经验暂停 3 选 1 进化（4 级超武质变）、海面零弹窗双选武装门、追尾击沉幽灵宝船爆传世大红、
    ///   38s / 68s 海面实体分岔（左转绿光灯塔稳赚撤离 vs 右转猩红风暴赌命冲 ×3.0 斩杀深渊巨妖王）！
    /// </summary>
    public sealed class VoyageSim
    {
        // 全屏 1080×1920 海洋世界坐标（中心 0,0；兼容 19.5:9 全面屏上下延展）
        public const float SeaHalfW = 460f;
        public const float BoatClampX = 405f;
        public const float BoatMinY = -680f;
        public const float BoatMaxY = 220f;
        public const float BoatStartY = -430f;
        public const float SpawnTopY = 1220f;
        public const float DespawnBottomY = -1260f;
        public const float BoatCoreHitRadius = 28f; // 宽容 45% 船舱核心判定，畅享极限擦弹爽感！
        public const float Stage1Duration = 38f;
        public const float Stage2Duration = 68f;

        public SeaZoneDef Zone { get; }
        public PlayerProgress Progress { get; }
        public VoyagePhase Phase { get; private set; } = VoyagePhase.Sailing;

        // 无尽海流与海区推进（1:1 锚定 Shader _ScrollOffset.y！）
        public float OceanScrollY { get; private set; }
        public float OceanScrollSpeed { get; private set; }
        public float VoyageDistance { get; private set; }
        public float ElapsedTime { get; private set; }
        public int CurrentStage { get; private set; } = 1; // 1=浅礁(×1.0), 2=鬼船暴雨(×1.8), 3=巨妖巢穴(×3.0)
        public float PayoutMultiplier => GameDefs.GetWavePayoutMultiplier(CurrentStage);
        public float StageProgress01
        {
            get
            {
                if (CurrentStage == 1) return Clamp(ElapsedTime / Stage1Duration, 0f, 1f);
                if (CurrentStage == 2) return Clamp((ElapsedTime - Stage1Duration) / (Stage2Duration - Stage1Duration), 0f, 1f);
                var boss = FindActiveBoss();
                if (boss != null && boss.MaxHp > 0) return Clamp(1f - boss.Hp / (float)boss.MaxHp, 0f, 1f);
                return 1f;
            }
        }

        // 战船状态（1:1 相对增量跟手操控 + 假倾角压浪！）
        public float BoatX { get; private set; }
        public float BoatY { get; private set; } = BoatStartY;
        public float BoatBankDeg { get; private set; } // 视觉压弯倾角 ±18°
        public int HullHp { get; private set; }
        public int MaxHullHp { get; private set; }
        public float InvulnTimer { get; private set; }
        public float SonarCooldown { get; private set; }
        public float SonarCooldownMax { get; }
        public float SonarWaveTimer { get; private set; }

        // 经验、升级 3 选 1 与武器等级
        public int RunLevel { get; private set; } = 1;
        public int CurrentExp { get; private set; }
        public int ExpToNextLevel { get; private set; } = 18;
        public readonly int[] SkillLevels = new int[6];
        public readonly List<RogueSkillOption> DraftOptions = new List<RogueSkillOption>();
        public float GateFireRateBonus { get; private set; }
        public float GateDamageBonus { get; private set; }

        // 摸金战利品带（零占屏底栏，彻底解放 92% 大海！）
        public int TreasureCap { get; private set; }
        public bool EmergencyNetUsed { get; private set; }
        public readonly List<CarriedTreasure> CarriedTreasures = new List<CarriedTreasure>();
        public CarriedTreasure PendingOverflowTreasure { get; private set; }

        // 连斩、海况险度与统计
        public int ComboCount { get; private set; }
        public int BestCombo { get; private set; }
        public float ComboTimer { get; private set; }
        public bool IsComboFrenzy => ComboCount >= 12 && ComboTimer > 0f;
        public float SeaDangerLevel { get; private set; }
        public int RunBonusGold { get; private set; }
        public int MonstersKilled { get; private set; }
        public int BossesKilled { get; private set; }
        public bool RescueAdUsed { get; private set; }
        public bool WasRescueExtracted { get; private set; }
        public int EscapeBonusGold { get; private set; }
        public string LastEventBanner { get; private set; } = "";
        public float EventBannerTimer { get; private set; }

        // 战场实时实体
        public readonly List<PassingScenery> Scenery = new List<PassingScenery>();
        public readonly List<SeaMonster> Monsters = new List<SeaMonster>();
        public readonly List<HarpoonProjectile> Projectiles = new List<HarpoonProjectile>();
        public readonly List<EnemyBullet> EnemyBullets = new List<EnemyBullet>();
        public readonly List<DangerRing> DangerRings = new List<DangerRing>();
        public readonly List<GoldOrb> GoldOrbs = new List<GoldOrb>();
        public readonly List<OrbitMine> OrbitMines = new List<OrbitMine>();
        public readonly List<SeaGateOption> SeaGates = new List<SeaGateOption>();
        public ExtractionFork ActiveFork { get; private set; }
        public readonly List<SimCombatEvent> FrameEvents = new List<SimCombatEvent>();

        readonly Random _rng;
        int _nextEntityId = 1;
        float _spawnTimer = 0.25f;
        float _wreckTimer = 5.5f;
        float _gateTimer = 13.5f;
        float _galleonTimer = 21.0f;
        float _lightningTimer = 4.0f;
        float _harpoonTimer;
        float _teslaTimer = 0.7f;
        float _frostTimer = 1.6f;
        float _orbitMineBaseAngle;
        bool _fork1Spawned;
        bool _fork2Spawned;
        bool _bossSpawned;

        public VoyageSim(PlayerProgress progress, int? seed = null)
        {
            Progress = progress ?? new PlayerProgress();
            Zone = GameDefs.GetZone(Progress.SelectedZoneIndex);
            MaxHullHp = GameDefs.GetMaxHullHp(Progress.HullLevel) + 2; // Lv1 = 5 格充沛容错
            HullHp = MaxHullHp;
            SonarCooldownMax = GameDefs.GetSonarCooldown(Progress.SonarLevel);
            TreasureCap = GameDefs.GetTreasureSlotCap(Progress.CargoLevel);
            _rng = new Random(seed ?? (Environment.TickCount ^ (Progress.VoyageCount * 7919 + 137)));

            // 起手即装 Lv.1 暖金双联重鱼叉炮（0 秒开火即爽！）
            SkillLevels[(int)RogueSkillId.HarpoonCannon] = 1;
            if (Progress.WinchLevel >= 3) SkillLevels[(int)RogueSkillId.TeslaCoil] = 1;
            if (Progress.WinchLevel >= 5) SkillLevels[(int)RogueSkillId.OrbitMines] = 1;

            OceanScrollSpeed = ComputeOceanScrollSpeed();
            RebuildOrbitMines();
            SeedInitialPassingScenery();
            RefreshSeaDangerState();

            // 0 秒进局立即开战，立刻从正前方游入首波脆皮鱼群（3 秒内必见割草爆金！）
            Phase = VoyagePhase.Sailing;
            SpawnOpeningWaveInSight();
            SetBanner("滑动控船走位割草，轰沉宝船抢传世大红！", 3.0f);
        }

        float ComputeOceanScrollSpeed()
        {
            float baseSpd = 192f + (Progress.EngineLevel - 1) * 16f + (CurrentStage - 1) * 24f;
            return baseSpd * (IsComboFrenzy ? 1.15f : 1.0f);
        }

        void SeedInitialPassingScenery()
        {
            Scenery.Clear();
            // 左右远岸错落分布，绝不侵占中心宽阔航道 [-380, +380]！
            float[] ys = { -760f, -240f, 260f, 760f, 1220f };
            for (int i = 0; i < ys.Length; i++)
            {
                bool left = i % 2 == 0;
                Scenery.Add(new PassingScenery
                {
                    Id = _nextEntityId++,
                    X = left ? (-SeaHalfW - 65f + (float)_rng.NextDouble() * 35f) : (SeaHalfW + 65f - (float)_rng.NextDouble() * 35f),
                    Y = ys[i],
                    Size = 240f + (float)_rng.NextDouble() * 110f,
                    Variant = i % 4,
                    FlipX = !left,
                });
            }
        }

        void SpawnOpeningWaveInSight()
        {
            // 开局 0.5 秒就有整齐鱼群自北方顺流扑来，1~2 枪秒杀爆金，零冷场！
            for (int i = 0; i < 6; i++)
            {
                float sx = -240f + i * 96f;
                float sy = 640f + (i % 2) * 110f;
                SpawnMonsterAt(sx, sy, SeaMonsterKind.Piranha);
            }
        }

        public string GetStageTitle(int stage) => stage switch
        {
            1 => "澄澈浅礁",
            2 => "鬼船暴雨",
            _ => "巨妖巢穴",
        };

        public int ComputeCarriedTreasureGold()
        {
            int sum = 0;
            for (int i = 0; i < CarriedTreasures.Count; i++) sum += CarriedTreasures[i].EstimatedValue;
            return sum;
        }

        public int ComputeProjectedCashOutGold()
        {
            int baseSum = ComputeCarriedTreasureGold() + RunBonusGold;
            return (int)Math.Round(baseSum * PayoutMultiplier);
        }

        public int ComputeCurrentFirepower()
        {
            int p = 100 + SkillLevels[(int)RogueSkillId.HarpoonCannon] * 95
                + SkillLevels[(int)RogueSkillId.TeslaCoil] * 85
                + SkillLevels[(int)RogueSkillId.OrbitMines] * 75
                + SkillLevels[(int)RogueSkillId.FrostNova] * 65
                + SkillLevels[(int)RogueSkillId.GreedOverdrive] * (25 + CarriedTreasures.Count * 22);
            return (int)Math.Round(p * (1f + GateDamageBonus + GateFireRateBonus * 0.6f));
        }

        public void SetBanner(string text, float duration = 2.4f)
        {
            LastEventBanner = text;
            EventBannerTimer = duration;
        }

        public SeaMonster FindActiveBoss()
        {
            for (int i = 0; i < Monsters.Count; i++)
                if (Monsters[i].Alive && Monsters[i].Kind == SeaMonsterKind.KrakenBoss) return Monsters[i];
            return null;
        }

        // =========================================================================
        // 1:1 零延迟相对位移控船（全屏任意落指，手指绝不遮挡战船！）
        // =========================================================================

        public void ApplyDirectBoatDelta(float dx, float dy)
        {
            if (Phase != VoyagePhase.Sailing) return;
            BoatX = Clamp(BoatX + dx, -BoatClampX, BoatClampX);
            BoatY = Clamp(BoatY + dy, BoatMinY, BoatMaxY);
            if (Math.Abs(dx) > 0.35f)
            {
                float targetBank = Clamp(-dx * 0.55f, -18f, 18f);
                BoatBankDeg = Lerp(BoatBankDeg, targetBank, 0.35f);
            }
        }

        // =========================================================================
        // 主仿真步进 Step(dt) — 严格伽利略相对物理！
        // =========================================================================

        public void Step(float dt, out bool hitTakenThisFrame, out bool bossEventThisFrame)
        {
            hitTakenThisFrame = false;
            bossEventThisFrame = false;
            FrameEvents.Clear();

            if (dt <= 0f) return;
            if (EventBannerTimer > 0f) EventBannerTimer = Math.Max(0f, EventBannerTimer - dt);
            if (Phase != VoyagePhase.Sailing) return;

            ElapsedTime += dt;
            if (InvulnTimer > 0f) InvulnTimer = Math.Max(0f, InvulnTimer - dt);
            if (SonarCooldown > 0f) SonarCooldown = Math.Max(0f, SonarCooldown - dt);
            if (SonarWaveTimer > 0f) SonarWaveTimer = Math.Max(0f, SonarWaveTimer - dt);
            if (ComboTimer > 0f)
            {
                ComboTimer = Math.Max(0f, ComboTimer - dt);
                if (ComboTimer <= 0f) ComboCount = 0;
            }
            BoatBankDeg = Lerp(BoatBankDeg, 0f, Math.Min(1f, dt * 8.5f));

            // 1. 海流与两翼风景 1:1 物理同步向南滚屏
            OceanScrollSpeed = ComputeOceanScrollSpeed();
            float scrollDy = OceanScrollSpeed * dt;
            OceanScrollY += scrollDy;
            VoyageDistance += scrollDy * 0.08f;
            StepScenery(scrollDy);
            RefreshSeaDangerState();

            // 2. 海区里程碑（38s 绿光灯塔分岔 #1 / 68s 绿光灯塔分岔 #2 / Stage 3 深渊巨妖王！）
            StepStageMilestones(ref bossEventThisFrame);

            // 3. 持续刷怪 + 沉船 + 海面零弹窗双选武装门 + 幽灵运宝船
            StepSpawners(dt);

            // 4. 自动高爽感弹幕（双/三/五联鱼叉 + 链雷 + 冰环 + 环船水雷）
            StepWeapons(dt);
            StepOrbitMines(dt);
            StepProjectiles(dt);
            StepSeaGates(scrollDy);
            StepExtractionFork(scrollDy);
            StepGoldAndExpOrbs(dt);
            StepStormLightning(dt);

            // 5. 敌方海怪（严守 Vy = -(V_scroll + V_swim) 零倒游定律！）与 BOSS 弹幕/红圈
            if (StepMonsters(dt, scrollDy)) hitTakenThisFrame = true;
            if (StepEnemyBulletsAndRings(dt, scrollDy)) hitTakenThisFrame = true;
        }

        void StepScenery(float scrollDy)
        {
            for (int i = 0; i < Scenery.Count; i++)
            {
                var sc = Scenery[i];
                sc.Y -= scrollDy;
                if (sc.Y < DespawnBottomY - 120f)
                {
                    sc.Y = SpawnTopY + 140f + (float)_rng.NextDouble() * 180f;
                    bool left = sc.X < 0f;
                    sc.X = left ? (-SeaHalfW - 65f + (float)_rng.NextDouble() * 35f) : (SeaHalfW + 65f - (float)_rng.NextDouble() * 35f);
                    sc.Variant = _rng.Next(4);
                }
            }
        }

        void StepStageMilestones(ref bool bossEvt)
        {
            // 第 1 段 38s：刷出实景分岔门（左：绿光灯塔稳赚返航 ×1.0 / 右：鬼船暴雨深潜 ×1.8！）
            if (CurrentStage == 1 && !_fork1Spawned && ElapsedTime >= Stage1Duration)
            {
                _fork1Spawned = true;
                ActiveFork = new ExtractionFork
                {
                    Id = _nextEntityId++,
                    Y = SpawnTopY + 40f,
                    LeftX = -230f,
                    RightX = 230f,
                    TargetNextStage = 2,
                    NextStageMultiplier = GameDefs.GetWavePayoutMultiplier(2),
                };
                SetBanner("前方海面分岔！左转绿塔稳赚返航 · 右转暴雨飙至 ×1.8！", 3.6f);
            }
            // 第 2 段 68s：刷出第 2 道分岔门（左：绿光灯塔带 ×1.8 返航 / 右：巨妖巢穴 ×3.0 抢王冠！）
            else if (CurrentStage == 2 && !_fork2Spawned && ElapsedTime >= Stage2Duration)
            {
                _fork2Spawned = true;
                ActiveFork = new ExtractionFork
                {
                    Id = _nextEntityId++,
                    Y = SpawnTopY + 40f,
                    LeftX = -230f,
                    RightX = 230f,
                    TargetNextStage = 3,
                    NextStageMultiplier = GameDefs.GetWavePayoutMultiplier(3),
                };
                SetBanner("终极分岔！左转稳带 ×1.8 大红 · 右转斩杀深渊巨妖王 ×3.0！", 3.6f);
            }
            // 第 3 段：深渊巨妖王压顶降临！
            else if (CurrentStage >= 3 && !_bossSpawned)
            {
                _bossSpawned = true;
                SpawnKrakenBoss();
                bossEvt = true;
            }
        }

        void StepSpawners(float dt)
        {
            if (ActiveFork != null && !ActiveFork.Resolved) return; // 分岔抉择前净空海面，专注左右选道！

            _spawnTimer -= dt;
            int cap = CurrentStage >= 3 ? 14 : (CurrentStage == 2 ? 20 : 16);
            if (_spawnTimer <= 0f && CountRegularMonsters() < cap)
            {
                int squad = CurrentStage == 1 ? 4 : (CurrentStage == 2 ? 5 : 3);
                float laneCenter = (float)(_rng.NextDouble() * 520.0 - 260.0);
                for (int i = 0; i < squad; i++)
                {
                    float sx = Clamp(laneCenter + (i - squad * 0.5f) * 84f + (float)(_rng.NextDouble() * 32.0 - 16.0), -BoatClampX + 20f, BoatClampX - 20f);
                    float sy = SpawnTopY + (float)_rng.NextDouble() * 140f;
                    bool isShark = (ElapsedTime > 12f || CurrentStage >= 2) && _rng.NextDouble() < (0.16 + CurrentStage * 0.08);
                    SpawnMonsterAt(sx, sy, isShark ? SeaMonsterKind.SawShark : SeaMonsterKind.Piranha);
                }
                _spawnTimer = CurrentStage == 1 ? 1.55f : (CurrentStage == 2 ? 1.35f : 2.1f);
            }

            // 每 10 秒必漂来一座发光【秘宝沉船】打爆爆大红/经验雨
            _wreckTimer -= dt;
            if (_wreckTimer <= 0f)
            {
                _wreckTimer = 10.5f;
                float wx = (float)(_rng.NextDouble() * 560.0 - 280.0);
                SpawnMonsterAt(wx, SpawnTopY + 30f, SeaMonsterKind.TreasureWreck);
            }

            // 每 15 秒海面刷出【双选武装浮标门】（零弹窗，开船撞过立刻变强！）
            _gateTimer -= dt;
            if (_gateTimer <= 0f && CurrentStage < 3)
            {
                _gateTimer = 15.5f;
                SpawnSeaGatePair();
            }

            // 每 22 秒出现一艘向北逃窜的【幽灵运宝船】，高速追尾击沉必爆传世大红！
            _galleonTimer -= dt;
            if (_galleonTimer <= 0f && !HasActiveGalleon())
            {
                _galleonTimer = 24.0f;
                float gx = (float)(_rng.NextDouble() * 440.0 - 220.0);
                SpawnMonsterAt(gx, SpawnTopY + 40f, SeaMonsterKind.GhostGalleon);
                SetBanner("幽灵运宝船现身前方！追尾轰沉必爆传世大红！", 2.8f);
            }
        }

        void SpawnSeaGatePair()
        {
            int pairId = _nextEntityId++;
            bool variantA = _rng.NextDouble() < 0.5;
            SeaGates.Add(new SeaGateOption
            {
                Id = _nextEntityId++, PairId = pairId, IsLeft = true,
                X = -215f, Y = SpawnTopY + 30f, HalfWidth = 155f,
                Buff = variantA ? SeaGateBuffKind.FireRateUp : SeaGateBuffKind.DamageUp,
                Label = variantA ? "射速 +25%" : "炮伤 +30%",
            });
            SeaGates.Add(new SeaGateOption
            {
                Id = _nextEntityId++, PairId = pairId, IsLeft = false,
                X = 215f, Y = SpawnTopY + 30f, HalfWidth = 155f,
                Buff = (HullHp < MaxHullHp) ? SeaGateBuffKind.HealAndMagnet : SeaGateBuffKind.BonusTreasure,
                Label = (HullHp < MaxHullHp) ? "耐久+1 吸金" : "空降珍奇宝",
            });
        }

        public SeaMonster SpawnKrakenBoss()
        {
            var boss = SpawnMonsterAt(0f, SpawnTopY - 20f, SeaMonsterKind.KrakenBoss);
            boss.BossShootTimer = 1.6f;
            boss.BossSlamTimer = 3.2f;
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.BossBreached, X = boss.X, Y = 290f, Label = "深渊巨妖王现身！斩杀独吞黄金王冠！" });
            SetBanner("深渊巨妖王破浪降临！走位躲红圈，全舰集火！", 3.0f);
            return boss;
        }

        SeaMonster SpawnMonsterAt(float x, float y, SeaMonsterKind kind)
        {
            float stScale = 1f + (CurrentStage - 1) * 0.48f + Zone.Index * 0.35f;
            int hp = kind switch
            {
                SeaMonsterKind.Piranha => (int)Math.Round(30 * stScale),
                SeaMonsterKind.SawShark => (int)Math.Round(105 * stScale),
                SeaMonsterKind.TreasureWreck => (int)Math.Round(95 * stScale),
                SeaMonsterKind.GhostGalleon => (int)Math.Round(340 * stScale),
                SeaMonsterKind.MimicLighthouse => (int)Math.Round(240 * stScale),
                _ => (int)Math.Round(3800 * stScale),
            };
            float swimSpd = kind switch
            {
                SeaMonsterKind.Piranha => 96f + CurrentStage * 18f,
                SeaMonsterKind.SawShark => 128f + CurrentStage * 18f,
                SeaMonsterKind.TreasureWreck => 0f, // 严格 1:1 随海流南漂！
                SeaMonsterKind.GhostGalleon => -92f, // 向北逃窜（比我们慢，所以我们在追尾它！）
                SeaMonsterKind.MimicLighthouse => 55f,
                _ => 0f,
            };
            int bounty = kind switch
            {
                SeaMonsterKind.Piranha => 65 + CurrentStage * 25 + Zone.Index * 30,
                SeaMonsterKind.SawShark => 240 + CurrentStage * 75,
                SeaMonsterKind.TreasureWreck => 750 + CurrentStage * 220,
                SeaMonsterKind.GhostGalleon => 2200 + Zone.Index * 600,
                SeaMonsterKind.MimicLighthouse => 1600,
                _ => 4800 + Zone.Index * 1400,
            };
            int exp = kind switch
            {
                SeaMonsterKind.Piranha => 4,
                SeaMonsterKind.SawShark => 10,
                SeaMonsterKind.TreasureWreck => 16,
                SeaMonsterKind.GhostGalleon => 24,
                _ => 45,
            };
            float radius = kind switch
            {
                SeaMonsterKind.KrakenBoss => 92f,
                SeaMonsterKind.GhostGalleon => 74f,
                SeaMonsterKind.TreasureWreck => 64f,
                SeaMonsterKind.SawShark => 44f,
                _ => 32f,
            };
            var m = new SeaMonster
            {
                Id = _nextEntityId++,
                Kind = kind,
                X = Clamp(x, -BoatClampX + 20f, BoatClampX - 20f),
                Y = y,
                AngleDeg = kind == SeaMonsterKind.GhostGalleon ? 90f : 270f,
                Hp = hp,
                MaxHp = hp,
                SwimSpeed = swimSpd,
                Radius = radius,
                GoldBounty = bounty,
                ExpValue = exp,
                Alive = true,
                LateralPhase = (float)(_rng.NextDouble() * 6.28),
                LateralAmp = kind == SeaMonsterKind.Piranha ? 48f : 0f,
                HorizontalDir = _rng.NextDouble() > 0.5 ? 1f : -1f,
            };
            Monsters.Add(m);
            return m;
        }

        // =========================================================================
        // 自动高爽感弹幕系统（暖金重叉炮 + 链雷 + 冰环 + 环船水雷 + 贪婪过载！）
        // =========================================================================

        void StepWeapons(float dt)
        {
            int greedLv = SkillLevels[(int)RogueSkillId.GreedOverdrive];
            float greedRateMul = 1f + greedLv * CarriedTreasures.Count * 0.16f;
            float greedDmgMul = 1f + greedLv * CarriedTreasures.Count * 0.15f;
            float globalRate = (1f + (Progress.WinchLevel - 1) * 0.10f + GateFireRateBonus) * greedRateMul * (IsComboFrenzy ? 1.25f : 1.0f);
            float globalDmg = (1f + (Progress.WinchLevel - 1) * 0.15f + GateDamageBonus) * greedDmgMul;

            // 1) 主武器：重型鱼叉炮（0 秒起手即高射速 4.8 发/s 双联暖金粗弹幕！）
            int hLv = Math.Max(1, SkillLevels[(int)RogueSkillId.HarpoonCannon]);
            _harpoonTimer -= dt;
            if (_harpoonTimer <= 0f)
            {
                FireMainHarpoonSalvo(hLv, globalDmg);
                float baseCd = hLv switch { 1 => 0.21f, 2 => 0.18f, 3 => 0.15f, _ => 0.11f };
                _harpoonTimer = Math.Max(0.075f, baseCd / globalRate);
            }

            // 2) 高压雷电链（Lv1+ 解锁，自动索敌弹射电弧！）
            int tLv = SkillLevels[(int)RogueSkillId.TeslaCoil];
            if (tLv > 0)
            {
                _teslaTimer -= dt;
                if (_teslaTimer <= 0f)
                {
                    if (FireChainLightning(tLv, globalDmg))
                    {
                        float cd = tLv >= 4 ? 0.72f : (1.35f - tLv * 0.18f);
                        _teslaTimer = Math.Max(0.42f, cd / globalRate);
                    }
                    else _teslaTimer = 0.12f;
                }
            }

            // 3) 寒潮极光冰环（Lv1+ 解锁，爆发冻结+伤害周边怪群，与链雷共鸣触发超导！）
            int fLv = SkillLevels[(int)RogueSkillId.FrostNova];
            if (fLv > 0)
            {
                _frostTimer -= dt;
                if (_frostTimer <= 0f)
                {
                    FireFrostNova(fLv, globalDmg);
                    _frostTimer = Math.Max(1.1f, (2.6f - fLv * 0.35f) / globalRate);
                }
            }
        }

        void FireMainHarpoonSalvo(int lv, float dmgMul)
        {
            // Lv1: 双联齐射 | Lv2: 三联扇射 | Lv3: 五联金焰爆裂 | Lv4: 超武猩红加特林七发穿透！
            int barrels = lv switch { 1 => 2, 2 => 3, 3 => 5, _ => 7 };
            int baseDmg = (int)Math.Round((lv switch { 1 => 26, 2 => 34, 3 => 46, _ => 62 }) * dmgMul);
            float spread = lv switch { 1 => 0f, 2 => 8.5f, 3 => 8.0f, _ => 6.8f };
            bool frostTip = SkillLevels[(int)RogueSkillId.FrostNova] >= 2;
            float critChance = 0.18f + (lv >= 3 ? 0.12f : 0f) + (IsComboFrenzy ? 0.15f : 0f);

            // 略微吸附正前方 35° 光锥内最近的高价值目标，保持“船头即准星”爽感！
            float aimDeg = 90f;
            var coneTarget = FindConeForwardTarget();
            if (coneTarget != null)
            {
                float d = (float)(Math.Atan2(coneTarget.Y - BoatY, coneTarget.X - BoatX) * 180.0 / Math.PI);
                aimDeg = Clamp(d, 64f, 116f);
            }

            for (int b = 0; b < barrels; b++)
            {
                float latOff = barrels == 2 ? (b == 0 ? -24f : 24f) : (b - (barrels - 1) * 0.5f) * 14f;
                float aDeg = aimDeg + (barrels == 2 ? 0f : (b - (barrels - 1) * 0.5f) * spread);
                float aRad = aDeg * (float)(Math.PI / 180.0);
                float pSpd = lv >= 4 ? 1580f : 1380f;
                bool crit = _rng.NextDouble() < critChance;
                Projectiles.Add(new HarpoonProjectile
                {
                    Id = _nextEntityId++,
                    X = BoatX + latOff,
                    Y = BoatY + 66f,
                    Vx = (float)Math.Cos(aRad) * pSpd,
                    Vy = (float)Math.Sin(aRad) * pSpd,
                    AngleDeg = aDeg,
                    Damage = crit ? (int)Math.Round(baseDmg * 1.65f) : baseDmg,
                    Tier = lv,
                    PierceLeft = lv >= 4 ? 2 : (lv >= 3 ? 1 : 0),
                    IsCrit = crit,
                    IsFrost = frostTip,
                    IsExplosive = lv >= 3,
                    Life = 1.15f,
                    Alive = true,
                });
            }
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.HarpoonFired, X = BoatX, Y = BoatY + 72f, Value = lv, IsCrit = lv >= 3 });
        }

        SeaMonster FindConeForwardTarget()
        {
            SeaMonster best = null;
            float bestDist = 920f;
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.Y < BoatY + 40f || m.Y > 980f) continue;
                float dx = Math.Abs(m.X - BoatX);
                float dy = m.Y - BoatY;
                if (dx > dy * 0.55f + 90f) continue;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < bestDist) { bestDist = d; best = m; }
            }
            return best;
        }

        bool FireChainLightning(int lv, float dmgMul)
        {
            SeaMonster first = null;
            float bestD = 880f;
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.Y > 980f || m.Y < BoatY - 120f) continue;
                float d = Dist(BoatX, BoatY, m.X, m.Y);
                if (d < bestD) { bestD = d; first = m; }
            }
            if (first == null) return false;

            int jumps = lv switch { 1 => 3, 2 => 5, 3 => 7, _ => 10 };
            int boltDmg = (int)Math.Round((lv switch { 1 => 42, 2 => 68, 3 => 104, _ => 155 }) * dmgMul);
            bool superconduct = SkillLevels[(int)RogueSkillId.FrostNova] > 0;

            var hitIds = new HashSet<int>();
            float fx = BoatX, fy = BoatY + 30f;
            SeaMonster cur = first;
            for (int j = 0; j < jumps && cur != null; j++)
            {
                hitIds.Add(cur.Id);
                FrameEvents.Add(new SimCombatEvent
                {
                    Kind = SimEventKind.ChainLightningArc,
                    X = fx, Y = fy, AuxX = cur.X, AuxY = cur.Y, Value = boltDmg, IsCrit = lv >= 3 || superconduct,
                });
                ApplyDamageToMonster(cur, boltDmg, lv >= 3 || superconduct);
                if (superconduct && cur.SlowTimer > 0f)
                {
                    int blast = (int)Math.Round(boltDmg * 0.65f);
                    FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.SuperconductBlast, X = cur.X, Y = cur.Y, Value = blast, IsCrit = true });
                    for (int k = 0; k < Monsters.Count; k++)
                    {
                        var o = Monsters[k];
                        if (!o.Alive || o.Id == cur.Id) continue;
                        if (Dist(cur.X, cur.Y, o.X, o.Y) <= 155f) ApplyDamageToMonster(o, blast, true);
                    }
                }
                fx = cur.X; fy = cur.Y;
                SeaMonster next = null;
                float nd = 380f;
                for (int k = 0; k < Monsters.Count; k++)
                {
                    var o = Monsters[k];
                    if (!o.Alive || hitIds.Contains(o.Id) || o.Y > 980f) continue;
                    float d = Dist(fx, fy, o.X, o.Y);
                    if (d < nd) { nd = d; next = o; }
                }
                cur = next;
            }
            return true;
        }

        void FireFrostNova(int lv, float dmgMul)
        {
            float rad = 280f + lv * 65f;
            int dmg = (int)Math.Round((36 + lv * 28) * dmgMul);
            float slowDur = 2.2f + lv * 0.6f;
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.FrostNovaBlast, X = BoatX, Y = BoatY, Value = (int)rad, IsCrit = lv >= 3 });
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive) continue;
                if (Dist(BoatX, BoatY, m.X, m.Y) <= rad)
                {
                    m.SlowTimer = Math.Max(m.SlowTimer, slowDur);
                    ApplyDamageToMonster(m, dmg, lv >= 3);
                }
            }
        }

        void RebuildOrbitMines()
        {
            int lv = SkillLevels[(int)RogueSkillId.OrbitMines];
            int count = lv switch { 0 => 0, 1 => 2, 2 => 4, 3 => 6, _ => 8 };
            while (OrbitMines.Count < count) OrbitMines.Add(new OrbitMine { Index = OrbitMines.Count, PowerTier = lv });
            while (OrbitMines.Count > count) OrbitMines.RemoveAt(OrbitMines.Count - 1);
            for (int i = 0; i < OrbitMines.Count; i++) OrbitMines[i].PowerTier = lv;
        }

        void StepOrbitMines(float dt)
        {
            if (OrbitMines.Count == 0) return;
            int lv = Math.Max(1, SkillLevels[(int)RogueSkillId.OrbitMines]);
            _orbitMineBaseAngle += dt * (2.6f + lv * 0.45f);
            int mineDmg = (int)Math.Round((lv switch { 1 => 78, 2 => 125, 3 => 195, _ => 290 }) * (1f + GateDamageBonus));
            float blastRad = lv >= 3 ? 175f : 140f;
            float recharge = lv >= 4 ? 1.1f : 2.1f;

            for (int i = 0; i < OrbitMines.Count; i++)
            {
                var mine = OrbitMines[i];
                if (mine.Cooldown > 0f) mine.Cooldown = Math.Max(0f, mine.Cooldown - dt);
                mine.AngleRad = _orbitMineBaseAngle + i * (float)(Math.PI * 2.0 / OrbitMines.Count);
                float r = 162f + (lv >= 4 ? 18f : 0f);
                mine.X = BoatX + (float)Math.Cos(mine.AngleRad) * r;
                mine.Y = BoatY + (float)Math.Sin(mine.AngleRad) * r;
                if (!mine.Ready) continue;

                for (int j = 0; j < Monsters.Count; j++)
                {
                    var m = Monsters[j];
                    if (!m.Alive) continue;
                    if (Dist(mine.X, mine.Y, m.X, m.Y) <= m.Radius + 36f)
                    {
                        mine.Cooldown = recharge;
                        FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.MineExploded, X = mine.X, Y = mine.Y, Value = mineDmg, IsCrit = lv >= 3 });
                        for (int k = 0; k < Monsters.Count; k++)
                        {
                            var o = Monsters[k];
                            if (!o.Alive) continue;
                            if (Dist(mine.X, mine.Y, o.X, o.Y) <= blastRad)
                                ApplyDamageToMonster(o, mineDmg, true);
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
                if (p.Life <= 0f || Math.Abs(p.X) > SeaHalfW + 100f || p.Y > SpawnTopY + 80f || p.Y < DespawnBottomY)
                {
                    p.Alive = false; Projectiles.RemoveAt(i); continue;
                }
                for (int j = 0; j < Monsters.Count; j++)
                {
                    var m = Monsters[j];
                    if (!m.Alive || m.Y > SpawnTopY - 40f) continue;
                    if (Dist(p.X, p.Y, m.X, m.Y) <= m.Radius + 24f)
                    {
                        ApplyDamageToMonster(m, p.Damage, p.IsCrit);
                        if (p.IsFrost && m.Alive) m.SlowTimer = Math.Max(m.SlowTimer, 2.0f);
                        if (p.IsExplosive)
                        {
                            int splash = (int)Math.Round(p.Damage * 0.55f);
                            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.MineExploded, X = p.X, Y = p.Y, Value = splash, IsCrit = p.Tier >= 3 });
                            for (int k = 0; k < Monsters.Count; k++)
                            {
                                var o = Monsters[k];
                                if (!o.Alive || o.Id == m.Id) continue;
                                if (Dist(p.X, p.Y, o.X, o.Y) <= 120f) ApplyDamageToMonster(o, splash, false);
                            }
                        }
                        if (p.PierceLeft > 0) { p.PierceLeft--; p.X += p.Vx * 0.03f; p.Y += p.Vy * 0.03f; }
                        else { p.Alive = false; Projectiles.RemoveAt(i); }
                        break;
                    }
                }
            }
        }

        // =========================================================================
        // 受击与击杀（彻底根除 +Y 倒退瞬移，改用瞬时闪白 + 挤压弹跳 + 微受击减速！）
        // =========================================================================

        void ApplyDamageToMonster(SeaMonster m, int dmg, bool isCrit)
        {
            if (m == null || !m.Alive) return;
            m.Hp = Math.Max(0, m.Hp - dmg);
            m.HitFlashTimer = 0.09f;
            m.HitBounceTimer = 0.14f;
            m.HitSlowTimer = 0.06f; // 极短受击顿挫（只减游泳加速度，绝不减海流，永不倒退！）
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.MonsterHit, X = m.X, Y = m.Y, Value = dmg, IsCrit = isCrit });

            // BOSS 每打掉 25% 血量现场喷一波金币与经验，战斗全程爽感不断！
            if (m.Kind == SeaMonsterKind.KrakenBoss && m.Alive && m.Hp > 0)
            {
                float ratio = m.Hp / (float)Math.Max(1, m.MaxHp);
                int bit = ratio <= 0.25f ? 4 : (ratio <= 0.50f ? 2 : (ratio <= 0.75f ? 1 : 0));
                if (bit > 0 && (m.BossMilestoneMask & bit) == 0)
                {
                    m.BossMilestoneMask |= bit;
                    SpawnRewardOrbs(m.X, m.Y, 6, 180, 5);
                    SetBanner("击伤巨妖王触手！喷出深海金雨！", 1.8f);
                }
            }

            if (m.Hp <= 0) KillMonster(m);
        }

        void KillMonster(SeaMonster m)
        {
            if (!m.Alive) return;
            m.Alive = false;
            MonstersKilled++;
            ComboCount++;
            ComboTimer = 3.6f;
            if (ComboCount > BestCombo) BestCombo = ComboCount;

            bool isBig = m.Kind == SeaMonsterKind.KrakenBoss || m.Kind == SeaMonsterKind.GhostGalleon
                      || m.Kind == SeaMonsterKind.TreasureWreck || m.Kind == SeaMonsterKind.MimicLighthouse;
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.MonsterKilled, X = m.X, Y = m.Y, Value = m.GoldBounty, IsCrit = isBig });

            int orbCnt = isBig ? 6 : 2;
            SpawnRewardOrbs(m.X, m.Y, orbCnt, Math.Max(20, m.GoldBounty / orbCnt), Math.Max(2, m.ExpValue / orbCnt));

            if (m.Kind == SeaMonsterKind.TreasureWreck)
            {
                GrantFoundTreasure(RollTreasureForStage(CurrentStage, false));
            }
            else if (m.Kind == SeaMonsterKind.GhostGalleon)
            {
                VacuumAllOrbsNow();
                GrantFoundTreasure(GameDefs.FindLoot(CurrentStage >= 2 ? "abyss_pearl" : "cthulhu_idol"), true);
            }
            else if (m.Kind == SeaMonsterKind.MimicLighthouse)
            {
                GrantFoundTreasure(GameDefs.FindLoot("admiral_scepter"), true);
            }
            else if (m.Kind == SeaMonsterKind.KrakenBoss)
            {
                BossesKilled++;
                VacuumAllOrbsNow();
                GrantFoundTreasure(GameDefs.FindLoot("emperor_crown"), true);
                FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.BossSlain, X = m.X, Y = m.Y, Value = 19800, IsCrit = true, Label = "斩杀深渊巨妖王！黄金王冠到手！" });
                FinalizeExtractionBonus();
                Phase = VoyagePhase.Extracted;
            }
        }

        void SpawnRewardOrbs(float x, float y, int count, int eachGold, int eachExp)
        {
            for (int k = 0; k < count; k++)
            {
                double ang = _rng.NextDouble() * Math.PI * 2.0;
                float spd = 110f + (float)_rng.NextDouble() * 90f;
                GoldOrbs.Add(new GoldOrb
                {
                    Id = _nextEntityId++, X = x, Y = y,
                    Vx = (float)Math.Cos(ang) * spd, Vy = (float)Math.Sin(ang) * spd,
                    GoldAmount = eachGold, ExpAmount = eachExp, IsExpGem = (k % 2 == 1), Alive = true,
                });
            }
        }

        public void VacuumAllOrbsNow()
        {
            for (int i = 0; i < GoldOrbs.Count; i++) GoldOrbs[i].Age = Math.Max(GoldOrbs[i].Age, 0.85f);
        }

        LootDef RollTreasureForStage(int stage, bool mythicGuaranteed)
        {
            if (mythicGuaranteed)
            {
                string[] mythics = { "emperor_crown", "abyss_pearl", "admiral_scepter" };
                return GameDefs.FindLoot(mythics[_rng.Next(mythics.Length)]);
            }
            string[] pool = stage >= 2
                ? new[] { "abyss_pearl", "admiral_scepter", "cthulhu_idol", "locked_chest", "mutant_angler" }
                : new[] { "mutant_angler", "locked_chest", "brass_sextant", "coral_trident", "kelp_anchor" };
            return GameDefs.FindLoot(pool[_rng.Next(pool.Length)]);
        }

        void GrantFoundTreasure(LootDef def, bool deepMythic = false)
        {
            if (def == null) return;
            float winchBonus = 1f + SkillLevels[(int)RogueSkillId.MagnetWinch] * 0.25f;
            int val = (int)Math.Round(def.BaseValue * Zone.ValueMultiplier * winchBonus);
            var t = new CarriedTreasure
            {
                InstanceId = _nextEntityId++,
                Def = def,
                EstimatedValue = val,
                IsDeepSeaMythic = deepMythic || def.Rarity == LootRarity.Mythic,
            };

            if (CarriedTreasures.Count < TreasureCap)
            {
                CarriedTreasures.Add(t);
                FrameEvents.Add(new SimCombatEvent
                {
                    Kind = SimEventKind.TreasurePicked, X = BoatX, Y = BoatY + 70f, Value = val,
                    IsCrit = def.Rarity >= LootRarity.Epic,
                    Label = def.Rarity == LootRarity.Mythic ? $"爆传世大红【{def.Name}】¥{val:N0}！" : $"捞得【{def.Name}】¥{val:N0}！",
                });
                SetBanner(def.Rarity == LootRarity.Mythic ? $"传世大红【{def.Name}】+¥{val:N0}！" : $"获得秘宝【{def.Name}】+¥{val:N0}", 2.5f);
            }
            else if (!EmergencyNetUsed && def.Rarity >= LootRarity.Epic && Phase == VoyagePhase.Sailing)
            {
                // 宝舱全满又爆大红/珍奇：触发高转化二选一（广告开应急金网 +3 槽全都要 vs 自动替换最便宜）！
                PendingOverflowTreasure = t;
                Phase = VoyagePhase.CargoFull;
            }
            else
            {
                TrySwapCheapestTreasure(t);
            }
        }

        void TrySwapCheapestTreasure(CarriedTreasure incoming)
        {
            if (CarriedTreasures.Count == 0) { CarriedTreasures.Add(incoming); return; }
            int minIdx = 0;
            for (int i = 1; i < CarriedTreasures.Count; i++)
                if (CarriedTreasures[i].EstimatedValue < CarriedTreasures[minIdx].EstimatedValue) minIdx = i;
            if (incoming.EstimatedValue > CarriedTreasures[minIdx].EstimatedValue)
            {
                var dropped = CarriedTreasures[minIdx];
                CarriedTreasures[minIdx] = incoming;
                SetBanner($"以【{incoming.Def.Name}】替换【{dropped.Def.Name}】！", 2.2f);
            }
            else
            {
                RunBonusGold += incoming.EstimatedValue / 2;
                SetBanner($"宝舱已满，【{incoming.Def.Name}】折算 +¥{incoming.EstimatedValue / 2:N0}！", 2.0f);
            }
        }

        public bool ResolveCargoFullExpandByAd()
        {
            if (Phase != VoyagePhase.CargoFull || EmergencyNetUsed) return false;
            EmergencyNetUsed = true;
            TreasureCap += 3;
            if (PendingOverflowTreasure != null)
            {
                CarriedTreasures.Add(PendingOverflowTreasure);
                PendingOverflowTreasure = null;
            }
            InvulnTimer = Math.Max(InvulnTimer, 0.7f);
            Phase = VoyagePhase.Sailing;
            SetBanner("应急金网展开 +3 宝位！全舱大红一网打尽！", 2.4f);
            return true;
        }

        public void ResolveCargoFullSwapCheapest()
        {
            if (Phase != VoyagePhase.CargoFull) return;
            if (PendingOverflowTreasure != null)
            {
                TrySwapCheapestTreasure(PendingOverflowTreasure);
                PendingOverflowTreasure = null;
            }
            InvulnTimer = Math.Max(InvulnTimer, 0.7f);
            Phase = VoyagePhase.Sailing;
        }

        // =========================================================================
        // 严格伽利略海流运动（怪物永不倒游！沉船/浮标/灯塔 1:1 咬合海水！）
        // =========================================================================

        bool StepMonsters(float dt, float scrollDy)
        {
            bool hitBoat = false;
            for (int i = Monsters.Count - 1; i >= 0; i--)
            {
                var m = Monsters[i];
                if (!m.Alive) { Monsters.RemoveAt(i); continue; }
                if (m.HitFlashTimer > 0f) m.HitFlashTimer = Math.Max(0f, m.HitFlashTimer - dt);
                if (m.HitBounceTimer > 0f) m.HitBounceTimer = Math.Max(0f, m.HitBounceTimer - dt);
                if (m.SlowTimer > 0f) m.SlowTimer = Math.Max(0f, m.SlowTimer - dt);
                if (m.HitSlowTimer > 0f) m.HitSlowTimer = Math.Max(0f, m.HitSlowTimer - dt);
                if (m.StunTimer > 0f) m.StunTimer = Math.Max(0f, m.StunTimer - dt);

                if (m.Kind == SeaMonsterKind.TreasureWreck)
                {
                    // 漂浮沉船：严格 1:1 随海流南下（绝不逆流打滑！）
                    m.Vx = 0f;
                    m.Vy = -OceanScrollSpeed;
                    m.Y -= scrollDy;
                    if (Dist(BoatX, BoatY, m.X, m.Y) <= m.Radius + 46f)
                    {
                        // 开船直接撞开/贴脸瞬间抢宝！
                        KillMonster(m);
                        continue;
                    }
                    if (m.Y < DespawnBottomY) { m.Alive = false; Monsters.RemoveAt(i); }
                    continue;
                }

                if (m.Kind == SeaMonsterKind.GhostGalleon)
                {
                    // 向北逃窜的幽灵宝船：头朝上(90°)，因速度慢于我方所以顺滑被我方追尾接近！
                    float slowMul = m.SlowTimer > 0f ? 0.55f : 1.0f;
                    float netSouth = Math.Max(42f, OceanScrollSpeed + m.SwimSpeed * slowMul); // 192 - 92 = 100 px/s 顺滑南下
                    m.Vx = (float)Math.Sin(ElapsedTime * 1.4f + m.LateralPhase) * 62f;
                    m.Vy = -netSouth;
                    m.X = Clamp(m.X + m.Vx * dt, -BoatClampX + 45f, BoatClampX - 45f);
                    m.Y += m.Vy * dt;
                    m.AngleDeg = 90f - m.Vx * 0.14f; // 保持直立 3/4 透视船头向北，绝不横躺 90°！
                    if (m.Y < DespawnBottomY) { m.Alive = false; Monsters.RemoveAt(i); }
                    continue;
                }

                if (m.Kind == SeaMonsterKind.KrakenBoss)
                {
                    StepKrakenBoss(m, dt);
                    continue;
                }

                // Piranha & SawShark：严守伽利略定律 Vy = -(OceanScrollSpeed + effectiveSwim) < -OceanScrollSpeed！
                float swimFactor = m.StunTimer > 0f ? 0f : ((m.SlowTimer > 0f ? 0.45f : 1f) * (m.HitSlowTimer > 0f ? 0.40f : 1f));

                if (m.Kind == SeaMonsterKind.SawShark)
                {
                    if (!m.IsCharging && m.ChargeTelegraphTimer <= 0f && m.Y <= 520f && m.Y > BoatY + 180f)
                    {
                        m.ChargeTelegraphTimer = 0.65f;
                    }
                    if (m.ChargeTelegraphTimer > 0f)
                    {
                        m.ChargeTelegraphTimer -= dt;
                        // 预警瞄准阶段稳稳随海流前移并微调对准玩家 X，绝不倒退！
                        float trackVx = Clamp((BoatX - m.X) * 2.2f, -140f, 140f);
                        m.Vx = trackVx;
                        m.Vy = -(OceanScrollSpeed + 18f);
                        m.X = Clamp(m.X + m.Vx * dt, -BoatClampX + 20f, BoatClampX - 20f);
                        m.Y += m.Vy * dt;
                        m.AngleDeg = 270f;
                        if (m.ChargeTelegraphTimer <= 0f) m.IsCharging = true;
                    }
                    else
                    {
                        float boost = m.IsCharging ? 340f : m.SwimSpeed;
                        m.Vx = 0f;
                        m.Vy = -(OceanScrollSpeed + boost * swimFactor);
                        m.Y += m.Vy * dt;
                        m.AngleDeg = 270f;
                    }
                }
                else
                {
                    // Piranha：迎面直扑 + 柔和向船微偏（越过船头后绝不掉头追尾！）
                    float steerVx = 0f;
                    if (m.Y > BoatY + 65f && m.StunTimer <= 0f)
                        steerVx = Clamp((BoatX - m.X) * 0.55f, -75f, 75f) + (float)Math.Sin(ElapsedTime * 3.0f + m.LateralPhase) * m.LateralAmp;
                    m.Vx = steerVx;
                    m.Vy = -(OceanScrollSpeed + m.SwimSpeed * swimFactor);
                    m.X = Clamp(m.X + m.Vx * dt, -BoatClampX + 16f, BoatClampX - 16f);
                    m.Y += m.Vy * dt;
                    // 朝向严格匹配真实合速度方向，绝不倒游穿帮！
                    m.AngleDeg = (float)(Math.Atan2(m.Vy, m.Vx) * 180.0 / Math.PI);
                }

                // 宽容受击核心判定（45% 船舱核心）
                if (InvulnTimer <= 0f && Dist(BoatX, BoatY, m.X, m.Y) <= m.Radius * 0.72f + BoatCoreHitRadius)
                {
                    hitBoat = ApplyBoatDamage(1);
                    // 撞击鱼怪直接被钢甲船首撞碎消散（绝不弹回上方倒退！）
                    m.Alive = false;
                    Monsters.RemoveAt(i);
                    if (Phase != VoyagePhase.Sailing) return hitBoat;
                    continue;
                }

                if (m.Y < DespawnBottomY) { m.Alive = false; Monsters.RemoveAt(i); }
            }
            return hitBoat;
        }

        void StepKrakenBoss(SeaMonster boss, float dt)
        {
            if (boss.Y > 300f)
            {
                boss.Vy = -260f;
                boss.Y = Math.Max(300f, boss.Y + boss.Vy * dt);
            }
            else
            {
                boss.Vx = (float)Math.Cos(ElapsedTime * 1.15f) * 165f;
                boss.Vy = 0f;
                boss.X = Clamp(boss.X + boss.Vx * dt, -220f, 220f);
            }
            boss.AngleDeg = 270f;
            if (boss.StunTimer > 0f) return;

            // 1) 规律发射 5 发扇形可擦弹深海墨球
            boss.BossShootTimer -= dt;
            if (boss.BossShootTimer <= 0f)
            {
                boss.BossShootTimer = 2.05f;
                float baseAng = (float)(Math.Atan2(BoatY - boss.Y, BoatX - boss.X) * 180.0 / Math.PI);
                for (int k = -2; k <= 2; k++)
                {
                    float rad = (baseAng + k * 15f) * (float)(Math.PI / 180.0);
                    float spd = 340f;
                    EnemyBullets.Add(new EnemyBullet
                    {
                        Id = _nextEntityId++, X = boss.X, Y = boss.Y - 40f,
                        Vx = (float)Math.Cos(rad) * spd, Vy = (float)Math.Sin(rad) * spd,
                        Radius = 18f, Life = 4.2f, Alive = true,
                    });
                }
            }

            // 2) 规律在玩家位置落下 0.85s 红圈预警触手砸击，引导走位！
            boss.BossSlamTimer -= dt;
            if (boss.BossSlamTimer <= 0f)
            {
                boss.BossSlamTimer = 3.4f;
                DangerRings.Add(new DangerRing
                {
                    Id = _nextEntityId++, X = BoatX, Y = BoatY,
                    Radius = 112f, Timer = 0.85f, Duration = 0.85f, Alive = true,
                });
            }
        }

        bool StepEnemyBulletsAndRings(float dt, float scrollDy)
        {
            bool hit = false;
            for (int i = EnemyBullets.Count - 1; i >= 0; i--)
            {
                var b = EnemyBullets[i];
                if (!b.Alive) { EnemyBullets.RemoveAt(i); continue; }
                b.Life -= dt;
                b.X += b.Vx * dt;
                b.Y += b.Vy * dt;
                if (b.Life <= 0f || Math.Abs(b.X) > SeaHalfW + 80f || b.Y < DespawnBottomY || b.Y > SpawnTopY)
                {
                    b.Alive = false; EnemyBullets.RemoveAt(i); continue;
                }
                if (InvulnTimer <= 0f && Dist(BoatX, BoatY, b.X, b.Y) <= b.Radius + BoatCoreHitRadius)
                {
                    b.Alive = false; EnemyBullets.RemoveAt(i);
                    hit = ApplyBoatDamage(1);
                    if (Phase != VoyagePhase.Sailing) return hit;
                }
            }

            for (int i = DangerRings.Count - 1; i >= 0; i--)
            {
                var r = DangerRings[i];
                if (!r.Alive) { DangerRings.RemoveAt(i); continue; }
                r.Timer -= dt;
                if (r.Timer <= 0f)
                {
                    r.Alive = false;
                    FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.MineExploded, X = r.X, Y = r.Y, Value = 0 });
                    if (InvulnTimer <= 0f && Dist(BoatX, BoatY, r.X, r.Y) <= r.Radius * 0.82f + BoatCoreHitRadius)
                    {
                        hit = ApplyBoatDamage(1);
                        if (Phase != VoyagePhase.Sailing) return hit;
                    }
                    DangerRings.RemoveAt(i);
                }
            }
            return hit;
        }

        bool ApplyBoatDamage(int dmg)
        {
            InvulnTimer = 0.85f;
            HullHp = Math.Max(0, HullHp - dmg);
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.BoatHit, X = BoatX, Y = BoatY, Value = dmg });
            if (HullHp <= 0)
            {
                Phase = RescueAdUsed ? VoyagePhase.LostAtSea : VoyagePhase.SinkingRescue;
                SetBanner(Phase == VoyagePhase.SinkingRescue ? "船体破裂！紧急满血复活保住全舱大红！" : "船毁沉海...", 2.6f);
            }
            return true;
        }

        // =========================================================================
        // 海面双选武装门（零弹窗！） & 实体绿光灯塔分岔抉择
        // =========================================================================

        void StepSeaGates(float scrollDy)
        {
            for (int i = SeaGates.Count - 1; i >= 0; i--)
            {
                var g = SeaGates[i];
                if (g.Consumed) { SeaGates.RemoveAt(i); continue; }
                g.Y -= scrollDy;
                if (Math.Abs(g.Y - BoatY) <= 58f && Math.Abs(g.X - BoatX) <= g.HalfWidth)
                {
                    ApplySeaGateBuff(g);
                    // 消费同对另一扇门
                    int pid = g.PairId;
                    for (int k = 0; k < SeaGates.Count; k++)
                        if (SeaGates[k].PairId == pid) SeaGates[k].Consumed = true;
                    continue;
                }
                if (g.Y < DespawnBottomY) SeaGates.RemoveAt(i);
            }
        }

        void ApplySeaGateBuff(SeaGateOption g)
        {
            switch (g.Buff)
            {
                case SeaGateBuffKind.FireRateUp: GateFireRateBonus += 0.25f; break;
                case SeaGateBuffKind.DamageUp: GateDamageBonus += 0.30f; break;
                case SeaGateBuffKind.HealAndMagnet:
                    HullHp = Math.Min(MaxHullHp, HullHp + 1);
                    VacuumAllOrbsNow();
                    break;
                case SeaGateBuffKind.BonusTreasure:
                    GrantFoundTreasure(RollTreasureForStage(CurrentStage, false));
                    break;
            }
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.GatePassed, X = g.X, Y = g.Y, Label = $"冲过海门！【{g.Label}】" });
            SetBanner($"武装增益到手：【{g.Label}】！", 2.0f);
        }

        void StepExtractionFork(float scrollDy)
        {
            if (ActiveFork == null || ActiveFork.Resolved) return;
            ActiveFork.Y -= scrollDy;

            if (ActiveFork.Y <= BoatY + 55f)
            {
                ActiveFork.Resolved = true;
                if (BoatX < 0f)
                {
                    // 左航道：冲进救赎绿光灯塔，稳赚返航上秤鉴宝！
                    FinalizeExtractionBonus();
                    Phase = VoyagePhase.Extracted;
                    SetBanner("冲入绿光灯塔！满载大红安全返航！", 2.5f);
                }
                else
                {
                    // 右航道：赌命闯入更深风暴海区，倍率暴涨 + 回 1 血！
                    CurrentStage = ActiveFork.TargetNextStage;
                    if (HullHp < MaxHullHp) HullHp++;
                    FrameEvents.Add(new SimCombatEvent
                    {
                        Kind = SimEventKind.StageEntered, X = BoatX, Y = BoatY, Value = CurrentStage,
                        Label = $"闯入【{GetStageTitle(CurrentStage)}】· 赏金飙升 ×{PayoutMultiplier:0.0}！",
                    });
                    SetBanner($"赌命深潜【{GetStageTitle(CurrentStage)}】！收益 ×{PayoutMultiplier:0.0}！", 2.8f);
                }
                ActiveFork = null;
            }
        }

        // =========================================================================
        // 金币/经验磁吸与肉鸽 3 选 1 进化
        // =========================================================================

        void StepGoldAndExpOrbs(float dt)
        {
            float magnetRad = 210f + SkillLevels[(int)RogueSkillId.MagnetWinch] * 135f;
            for (int i = GoldOrbs.Count - 1; i >= 0; i--)
            {
                var o = GoldOrbs[i];
                if (!o.Alive) { GoldOrbs.RemoveAt(i); continue; }
                o.Age += dt;
                if (o.Age < 0.16f)
                {
                    o.X += o.Vx * dt; o.Y += o.Vy * dt;
                    o.Vx *= 0.90f; o.Vy *= 0.90f;
                }
                else
                {
                    float dx = BoatX - o.X, dy = BoatY - o.Y;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d <= 54f)
                    {
                        RunBonusGold += o.GoldAmount;
                        AddExp(o.ExpAmount);
                        o.Alive = false;
                        FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.CoinCollected, X = BoatX, Y = BoatY, Value = o.GoldAmount });
                        GoldOrbs.RemoveAt(i);
                        continue;
                    }
                    if (d <= magnetRad || o.Age > 0.78f)
                    {
                        float pull = 780f + o.Age * 580f;
                        o.X += (dx / d) * pull * dt;
                        o.Y += (dy / d) * pull * dt;
                    }
                    else
                    {
                        // 未进入磁吸圈时随海流 1:1 飘过
                        o.Y -= OceanScrollSpeed * dt;
                        if (o.Y < DespawnBottomY) { o.Alive = false; GoldOrbs.RemoveAt(i); }
                    }
                }
            }
        }

        void AddExp(int amount)
        {
            if (amount <= 0) return;
            CurrentExp += amount;
            if (CurrentExp >= ExpToNextLevel && Phase == VoyagePhase.Sailing)
            {
                CurrentExp -= ExpToNextLevel;
                RunLevel++;
                ExpToNextLevel = 16 + (int)Math.Round(9.5 * Math.Pow(RunLevel, 1.28));
                BuildRogueDraftOptions();
                if (DraftOptions.Count > 0)
                {
                    Phase = VoyagePhase.SkillDraft;
                    FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.LevelUpReady, X = BoatX, Y = BoatY, Value = RunLevel });
                }
            }
        }

        void BuildRogueDraftOptions()
        {
            DraftOptions.Clear();
            var candidates = new List<RogueSkillId>();
            for (int i = 0; i < 6; i++)
                if (SkillLevels[i] < 4) candidates.Add((RogueSkillId)i);

            // 首次升级保底把核心爽感炮/雷/浮雷放前面！
            if (RunLevel == 2)
            {
                candidates.Clear();
                candidates.Add(RogueSkillId.HarpoonCannon);
                candidates.Add(RogueSkillId.TeslaCoil);
                candidates.Add(RogueSkillId.OrbitMines);
            }
            else
            {
                // 洗牌取 3 项
                for (int i = candidates.Count - 1; i > 0; i--)
                {
                    int j = _rng.Next(i + 1);
                    var tmp = candidates[i]; candidates[i] = candidates[j]; candidates[j] = tmp;
                }
            }

            for (int i = 0; i < candidates.Count && DraftOptions.Count < 3; i++)
            {
                var sk = candidates[i];
                int nextLv = SkillLevels[(int)sk] + 1;
                DraftOptions.Add(CreateSkillOption(sk, nextLv));
            }
        }

        public static RogueSkillOption CreateSkillOption(RogueSkillId sk, int nextLv)
        {
            bool super = nextLv >= 4;
            return sk switch
            {
                RogueSkillId.HarpoonCannon => new RogueSkillOption
                {
                    Skill = sk, NextLevel = nextLv, IsSuperEvolution = super,
                    IconArt = "Sprites/mod_harpoon_cannon",
                    Title = super ? "超武·猩红加特林" : (nextLv == 3 ? "五联爆裂叉炮" : "三联扇射叉炮"),
                    Desc = super ? "7道猩红穿透狂潮，全屏清怪！" : (nextLv == 3 ? "5连发烈焰爆裂鱼叉 + 穿透!" : "升级3联扇形齐射，伤害暴涨!"),
                },
                RogueSkillId.TeslaCoil => new RogueSkillOption
                {
                    Skill = sk, NextLevel = nextLv, IsSuperEvolution = super,
                    IconArt = "Sprites/mod_tesla_coil",
                    Title = super ? "超武·雷神风暴" : $"高压雷电链 Lv.{nextLv}",
                    Desc = super ? "10连跳毁灭天雷 + 冰雷超导核爆!" : $"自动劈落 {nextLv * 2 + 1} 跳高压连锁电弧!",
                },
                RogueSkillId.OrbitMines => new RogueSkillOption
                {
                    Skill = sk, NextLevel = nextLv, IsSuperEvolution = super,
                    IconArt = "Sprites/prop_naval_mine",
                    Title = super ? "超武·深渊核爆雷阵" : $"环船爆裂雷 Lv.{nextLv}",
                    Desc = super ? "8枚极速护航核雷，近身即灭!" : $"{nextLv * 2} 枚环船浮雷高速绞杀海怪!",
                },
                RogueSkillId.FrostNova => new RogueSkillOption
                {
                    Skill = sk, NextLevel = nextLv, IsSuperEvolution = super,
                    IconArt = "Sprites/mod_frost_anchor",
                    Title = super ? "超武·绝对零度" : $"寒潮极光环 Lv.{nextLv}",
                    Desc = super ? "超大冰爆冻结全场 + 引爆超导链雷!" : "周期爆发寒潮冰环减速伤敌!",
                },
                RogueSkillId.MagnetWinch => new RogueSkillOption
                {
                    Skill = sk, NextLevel = nextLv, IsSuperEvolution = super,
                    IconArt = "Sprites/mod_overclock_gear",
                    Title = $"强磁摸金绞盘 Lv.{nextLv}",
                    Desc = "吸金吸经验半径大涨 + 沉船大红估值 +25%!",
                },
                _ => new RogueSkillOption
                {
                    Skill = sk, NextLevel = nextLv, IsSuperEvolution = super,
                    IconArt = "Sprites/loot_crown",
                    Title = $"贪婪过载核心 Lv.{nextLv}",
                    Desc = "每携带1件秘宝，射速 +16% · 炮伤 +15%!",
                },
            };
        }

        public bool ChooseDraftSkill(int index)
        {
            if (Phase != VoyagePhase.SkillDraft || index < 0 || index >= DraftOptions.Count) return false;
            var opt = DraftOptions[index];
            SkillLevels[(int)opt.Skill] = Math.Min(4, opt.NextLevel);
            if (opt.Skill == RogueSkillId.OrbitMines) RebuildOrbitMines();
            if (opt.Skill == RogueSkillId.MagnetWinch) VacuumAllOrbsNow();
            DraftOptions.Clear();
            // 关窗保护铁律：赠送 0.65s 护盾无敌帧，彻底消灭关窗瞬间暴毙！
            InvulnTimer = Math.Max(InvulnTimer, 0.65f);
            Phase = VoyagePhase.Sailing;
            SetBanner(opt.IsSuperEvolution ? $"超武觉醒！【{opt.Title}】全屏割草！" : $"武装进化：【{opt.Title}】！", 2.2f);
            return true;
        }

        public bool ChooseAllDraftSkillsByAd()
        {
            if (Phase != VoyagePhase.SkillDraft || DraftOptions.Count == 0) return false;
            for (int i = 0; i < DraftOptions.Count; i++)
                SkillLevels[(int)DraftOptions[i].Skill] = Math.Min(4, DraftOptions[i].NextLevel);
            RebuildOrbitMines();
            VacuumAllOrbsNow();
            DraftOptions.Clear();
            InvulnTimer = Math.Max(InvulnTimer, 0.85f);
            Phase = VoyagePhase.Sailing;
            SetBanner("全副武装！三项神技同时觉醒！", 2.4f);
            return true;
        }

        // =========================================================================
        // 主动重击声呐（清弹 + 全屏眩晕 + 伤害） & 复活 & 巡检钩子
        // =========================================================================

        public bool TryTriggerSonarPulse(out int hitCount, out int clearedBullets)
        {
            hitCount = 0;
            clearedBullets = 0;
            if (Phase != VoyagePhase.Sailing || SonarCooldown > 0f) return false;
            SonarCooldown = SonarCooldownMax;
            SonarWaveTimer = 0.95f;
            float stunDur = GameDefs.GetSonarStunDuration(Progress.SonarLevel);
            int sonarDmg = GameDefs.GetSonarDamage(Progress.SonarLevel) + CurrentStage * 30;
            FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.SonarBlast, X = BoatX, Y = BoatY, Value = sonarDmg });

            // 声呐一键震碎全屏敌方墨球弹幕（顶级保命手感！）
            for (int i = EnemyBullets.Count - 1; i >= 0; i--) { EnemyBullets.RemoveAt(i); clearedBullets++; }
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive || m.Y > 980f) continue;
                m.StunTimer = stunDur;
                ApplyDamageToMonster(m, sonarDmg, true);
                hitCount++;
            }
            SetBanner(clearedBullets > 0 ? $"重击声呐清弹 {clearedBullets} 发 + 震晕全场！" : $"重击声呐震击全场 {hitCount} 只海怪！", 2.0f);
            return true;
        }

        public bool ApplyAdRescueRevive()
        {
            if (Phase != VoyagePhase.SinkingRescue || RescueAdUsed) return false;
            RescueAdUsed = true;
            HullHp = MaxHullHp;
            InvulnTimer = 3.2f;
            Phase = VoyagePhase.Sailing;
            SonarWaveTimer = 1.1f;
            EnemyBullets.Clear();
            DangerRings.Clear();
            for (int i = 0; i < Monsters.Count; i++)
            {
                var m = Monsters[i];
                if (!m.Alive) continue;
                if (m.Kind != SeaMonsterKind.KrakenBoss) KillMonster(m);
                else m.StunTimer = 3.5f;
            }
            SetBanner("满血复活！震碎周边狂潮保住大红！", 2.4f);
            return true;
        }

        public void ConfirmAbandonAtSea()
        {
            if (Phase != VoyagePhase.SinkingRescue) return;
            CarriedTreasures.Clear();
            RunBonusGold = 0;
            Phase = VoyagePhase.LostAtSea;
        }

        public bool ForceExtractForTest()
        {
            FinalizeExtractionBonus();
            Phase = VoyagePhase.Extracted;
            return true;
        }

        void FinalizeExtractionBonus()
        {
            int baseSum = ComputeCarriedTreasureGold() + RunBonusGold;
            EscapeBonusGold = (int)Math.Round(baseSum * Math.Max(0f, PayoutMultiplier - 1f));
        }

        void StepStormLightning(float dt)
        {
            if (SeaDangerLevel < 0.45f) return;
            _lightningTimer -= dt;
            if (_lightningTimer <= 0f)
            {
                _lightningTimer = 3.8f + (float)_rng.NextDouble() * 2.8f;
                FrameEvents.Add(new SimCombatEvent { Kind = SimEventKind.LightningStrike, X = (float)(_rng.NextDouble() * 520.0 - 260.0), Y = 360f, Value = CurrentStage });
            }
        }

        public void RefreshSeaDangerState()
        {
            float baseD = CurrentStage == 1 ? Clamp(ElapsedTime / Stage1Duration, 0f, 1f) * 0.28f
                : (CurrentStage == 2 ? 0.46f + Clamp((ElapsedTime - Stage1Duration) / 30f, 0f, 1f) * 0.26f : 0.92f);
            SeaDangerLevel = Clamp(baseD + CarriedTreasures.Count * 0.04f, 0f, 1f);
        }

        int CountRegularMonsters()
        {
            int c = 0;
            for (int i = 0; i < Monsters.Count; i++)
                if (Monsters[i].Alive && (Monsters[i].Kind == SeaMonsterKind.Piranha || Monsters[i].Kind == SeaMonsterKind.SawShark)) c++;
            return c;
        }

        bool HasActiveGalleon()
        {
            for (int i = 0; i < Monsters.Count; i++)
                if (Monsters[i].Alive && Monsters[i].Kind == SeaMonsterKind.GhostGalleon) return true;
            return false;
        }

        // =========================================================================
        // 巡检展示场景设置钩子
        // =========================================================================

        public void SetupForShowcase(int stage, VoyagePhase phase, bool withFork = false)
        {
            CurrentStage = Math.Max(1, Math.Min(3, stage));
            ElapsedTime = stage == 1 ? 14f : (stage == 2 ? 48f : 76f);
            Monsters.Clear();
            EnemyBullets.Clear();
            DangerRings.Clear();
            SeaGates.Clear();
            ActiveFork = null;
            EventBannerTimer = 0f;
            LastEventBanner = "";
            BoatX = 0f;
            BoatY = BoatStartY;

            SkillLevels[(int)RogueSkillId.HarpoonCannon] = stage >= 3 ? 4 : (stage == 2 ? 3 : 2);
            SkillLevels[(int)RogueSkillId.TeslaCoil] = stage >= 2 ? 2 : 1;
            SkillLevels[(int)RogueSkillId.OrbitMines] = stage >= 2 ? 2 : 1;
            SkillLevels[(int)RogueSkillId.FrostNova] = stage >= 3 ? 2 : 0;
            RebuildOrbitMines();

            CarriedTreasures.Clear();
            GrantFoundTreasure(GameDefs.FindLoot("brass_sextant"));
            if (stage >= 2) GrantFoundTreasure(GameDefs.FindLoot("abyss_pearl"), true);
            if (stage >= 3) GrantFoundTreasure(GameDefs.FindLoot("locked_chest"));
            RunBonusGold = stage * 2400;
            EventBannerTimer = 0f;

            OceanScrollSpeed = ComputeOceanScrollSpeed();
            RefreshSeaDangerState();

            if (withFork)
            {
                ActiveFork = new ExtractionFork
                {
                    Id = _nextEntityId++, Y = 260f, LeftX = -235f, RightX = 235f,
                    TargetNextStage = 2, NextStageMultiplier = 1.8f,
                };
                Phase = VoyagePhase.Sailing;
                return;
            }

            if (phase == VoyagePhase.SkillDraft)
            {
                RunLevel = 3;
                BuildRogueDraftOptions();
                Phase = VoyagePhase.SkillDraft;
                return;
            }

            Phase = VoyagePhase.Sailing;
            for (int i = 0; i < 6; i++)
                SpawnMonsterAt(-280f + i * 112f, 220f + (i % 2) * 140f, (i == 2 || i == 4) ? SeaMonsterKind.SawShark : SeaMonsterKind.Piranha);

            if (stage == 1)
            {
                SpawnMonsterAt(-180f, 90f, SeaMonsterKind.TreasureWreck);
                SpawnSeaGatePair();
                SeaGates[0].Y = 390f; SeaGates[1].Y = 390f;
            }
            else if (stage == 2)
            {
                SpawnMonsterAt(120f, 340f, SeaMonsterKind.GhostGalleon);
                SpawnMonsterAt(-210f, 180f, SeaMonsterKind.TreasureWreck);
            }
            else if (stage >= 3)
            {
                _bossSpawned = true;
                var boss = SpawnKrakenBoss();
                boss.Y = 285f;
                boss.BossShootTimer = 0.05f;
                boss.BossSlamTimer = 0.08f;
                EventBannerTimer = 0f;
            }
        }

        // =========================================================================
        // 黑市上秤鉴宝报告（无缝对接 AppraisalModalView！）
        // =========================================================================

        public AppraisalReport BuildAppraisalReport()
        {
            var report = new AppraisalReport
            {
                WasRescueExtracted = WasRescueExtracted,
                CombatBountyGold = RunBonusGold,
                WavesCleared = CurrentStage,
                WavePayoutMultiplier = PayoutMultiplier,
            };
            var newlySeen = new HashSet<string>();

            for (int i = 0; i < CarriedTreasures.Count; i++)
            {
                var item = CarriedTreasures[i];
                var def = item.Def;
                float mult = 1.0f;
                string trait = "标准品相";
                if (!def.IsLockedChest)
                {
                    if (def.Rarity == LootRarity.Mythic)
                    {
                        double r = _rng.NextDouble();
                        if (r < 0.28) { mult = 1.8f; trait = "深渊神迹 ×1.8"; }
                        else if (r < 0.68) { mult = 1.5f; trait = "皇室御印 ×1.5"; }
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
            float dx = x2 - x1, dy = y2 - y1;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
