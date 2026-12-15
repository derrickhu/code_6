using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public enum VoyagePhase
    {
        Sailing = 0,
        Salvaging = 1,
        CargoPacking = 2,
        SinkingRescue = 3,
        Extracted = 4,
        LostAtSea = 5,
    }

    public enum SalvageHitKind
    {
        Miss = 0,
        Good = 1,
        Crit = 2,
        Snag = 3,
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
    }

    public sealed class ReefObstacle
    {
        public float X;
        public float Y;
        public float Radius;
    }

    public sealed class KrakenHunter
    {
        public int Id;
        public float X;
        public float Y;
        public float AngleDeg;
        public float StunTimer;
        public float AttackCooldown;
        public bool Active;
        public bool IsAbyssalFrenzy;
    }

    public sealed class SalvageDialState
    {
        public int WreckId;
        public LootRarity WreckTier;
        public float NeedleDeg;
        public float SpeedDegPerSec;
        public float Progress; // 0..1
        public float GoodZone1Deg;
        public float GoodZone2Deg;
        public float CritZoneDeg;
        public float SnagZoneDeg;
        public bool HasSnagZone;
        public int CritCount;
        public int TapCount;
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
        public int BaseTotalGold;
        public int NewCodexBonusGold;
        public int NewCodexCount;
        public bool DoubledByAd;
        public bool WasRescueExtracted;
        public int FinalPayout => (BaseTotalGold + NewCodexBonusGold) * (DoubledByAd ? 2 : 1);
    }

    /// <summary>
    /// 《暗潮摸金船》纯 C# 确定性出海仿真引擎：
    /// - 俯视角探照灯航行 + 礁石碰撞 + 声呐探雾；
    /// - 《渔帆暗涌》环形指针打捞微操（暴击金区提速+传世大红升档！）；
    /// - 俄罗斯方块船舱格盘实时接入（拼舱时海怪减速至 0.30× 子弹时间，紧张又公平）；
    /// - 怨气飙升召出克苏鲁触手猎杀 + 主动「声呐震怪」+「涡轮疾驰」极限冲灯塔撤离；
    /// - 船毁护金（IAA 损失厌恶神钩）+ 回港黑市大红上秤估价与秘箱撬锁。
    /// </summary>
    public sealed class VoyageSim
    {
        public const float SeaHalfW = 760f;
        public const float SeaMinY = -780f;
        public const float SeaMaxY = 980f;
        public const float LighthouseX = 0f;
        public const float LighthouseY = -620f;
        public const float LighthouseSafeRadius = 175f;
        public const float WreckInteractRadius = 115f;
        public const float BoatCollisionRadius = 32f;

        public SeaZoneDef Zone { get; }
        public PlayerProgress Progress { get; }
        public CargoHoldGrid Hold { get; }
        public VoyagePhase Phase { get; private set; } = VoyagePhase.Sailing;

        public float BoatX { get; private set; }
        public float BoatY { get; private set; }
        public float BoatHeadingDeg { get; private set; } = 90f; // 90° = North (Up)
        public float BoatSpeed { get; private set; }
        public int HullHp { get; private set; }
        public int MaxHullHp { get; private set; }
        public float InvulnTimer { get; private set; }

        public float Dread { get; private set; } // 0..100
        public float ElapsedTime { get; private set; }
        public float ExtractCharge { get; private set; } // 0..1 when inside lighthouse with cargo
        public float SonarCooldown { get; private set; }
        public float SonarCooldownMax { get; }
        public float SonarWaveTimer { get; private set; } // >0 visual ring expanding
        public float TurboTimer { get; private set; }
        public float TurboCooldown { get; private set; }
        public const float TurboCooldownMax = 5.5f;

        public bool RadarAdUsed { get; private set; }
        public bool RescueAdUsed { get; private set; }
        public bool WasRescueExtracted { get; private set; }

        public SalvageDialState Dial { get; private set; }
        public CargoLootItem PendingLoot { get; private set; }
        public int NearbyWreckId { get; private set; } = -1;

        public readonly List<WreckNode> Wrecks = new List<WreckNode>();
        public readonly List<ReefObstacle> Reefs = new List<ReefObstacle>();
        public readonly List<KrakenHunter> Krakens = new List<KrakenHunter>();

        public string LastEventBanner { get; private set; } = "";
        public float EventBannerTimer { get; private set; }

        readonly Random _rng;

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
        }

        void GenerateSeaArena()
        {
            // 生成暗礁（远离灯塔起航点）
            int reefCount = 8 + Zone.Index * 2;
            for (int i = 0; i < reefCount; i++)
            {
                for (int tries = 0; tries < 25; tries++)
                {
                    float rx = (float)(_rng.NextDouble() * 2.0 - 1.0) * (SeaHalfW - 120f);
                    float ry = -320f + (float)_rng.NextDouble() * (SeaMaxY - (-320f) - 100f);
                    float rad = 42f + (float)_rng.NextDouble() * 34f;
                    if (Dist(rx, ry, BoatX, BoatY) < 220f) continue;
                    bool overlap = false;
                    for (int k = 0; k < Reefs.Count; k++)
                        if (Dist(rx, ry, Reefs[k].X, Reefs[k].Y) < rad + Reefs[k].Radius + 135f) { overlap = true; break; }
                    if (!overlap)
                    {
                        Reefs.Add(new ReefObstacle { X = rx, Y = ry, Radius = rad });
                        break;
                    }
                }
            }

            // 生成阶梯式沉船点：
            // 1) 首座近岸沉船 100% 放在船头正前方 215m（开局 0 秒直接被探照灯照亮，一眼看懂目标！）
            Wrecks.Add(new WreckNode
            {
                Id = 1,
                X = (float)(_rng.NextDouble() * 60.0 - 30.0),
                Y = BoatY + 215f,
                Tier = LootRarity.Rare,
                Revealed = true,
                PulseSeed = 0.2f,
            });

            // 2) 中远海必保底至少 1 座「传世大红沉船」+ 1 座「秘锁黑铁箱沉船」，保证每局都有大红刺激！
            int totalWrecks = Zone.WreckCount;
            for (int i = 2; i <= totalWrecks; i++)
            {
                bool isGuaranteedMythic = i == totalWrecks;
                bool isGuaranteedChest = i == totalWrecks - 1;
                float minY = i <= 3 ? -260f : (isGuaranteedMythic ? 360f : 40f);
                float maxY = i <= 3 ? 220f : (SeaMaxY - 100f);

                float wx = 0f, wy = 200f;
                for (int tries = 0; tries < 35; tries++)
                {
                    wx = (float)(_rng.NextDouble() * 2.0 - 1.0) * (SeaHalfW - 110f);
                    wy = minY + (float)_rng.NextDouble() * (maxY - minY);
                    if (Dist(wx, wy, LighthouseX, LighthouseY) < LighthouseSafeRadius + 160f) continue;
                    bool bad = false;
                    for (int k = 0; k < Reefs.Count; k++)
                        if (Dist(wx, wy, Reefs[k].X, Reefs[k].Y) < Reefs[k].Radius + 105f) { bad = true; break; }
                    for (int k = 0; k < Wrecks.Count && !bad; k++)
                        if (Dist(wx, wy, Wrecks[k].X, Wrecks[k].Y) < 210f) { bad = true; break; }
                    if (!bad) break;
                }

                LootRarity tier;
                if (isGuaranteedMythic) tier = LootRarity.Mythic;
                else if (isGuaranteedChest) tier = LootRarity.Epic;
                else
                {
                    double r = _rng.NextDouble();
                    float depthBonus = Math.Max(0f, (wy + 200f) / 1100f) * 0.14f;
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
                    Revealed = i <= 2,
                    PulseSeed = (float)_rng.NextDouble() * 6.28f,
                });
            }

            // 预置 2 只深渊克苏鲁海怪（怨气达标后从迷雾觉醒）
            Krakens.Add(new KrakenHunter { Id = 1, X = -540f, Y = 620f, Active = false });
            Krakens.Add(new KrakenHunter { Id = 2, X = 540f, Y = 740f, Active = false });
        }

        public void SetBanner(string text, float duration = 2.2f)
        {
            LastEventBanner = text;
            EventBannerTimer = duration;
        }

        /// <summary>每帧仿真驱动。moveDir 为归一化航向输入（零向量表示停船）。</summary>
        public void Step(float dt, float moveX, float moveY, out bool hitTakenThisFrame, out bool monsterSpawnedThisFrame)
        {
            hitTakenThisFrame = false;
            monsterSpawnedThisFrame = false;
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

            // 打捞指针推进
            if (Phase == VoyagePhase.Salvaging && Dial != null)
            {
                Dial.NeedleDeg = (Dial.NeedleDeg + Dial.SpeedDegPerSec * dt) % 360f;
            }

            // 船体移动（仅航行阶段）
            if (Phase == VoyagePhase.Sailing)
            {
                float mag = (float)Math.Sqrt(moveX * moveX + moveY * moveY);
                float maxSpeed = TurboTimer > 0f
                    ? GameDefs.GetBoatTurboSpeed(Progress.EngineLevel)
                    : GameDefs.GetBoatCruiseSpeed(Progress.EngineLevel);

                if (mag > 0.08f)
                {
                    float nx = moveX / mag;
                    float ny = moveY / mag;
                    float targetDeg = (float)(Math.Atan2(ny, nx) * 180.0 / Math.PI);
                    BoatHeadingDeg = LerpAngleDeg(BoatHeadingDeg, targetDeg, Math.Min(1f, dt * 9.5f));
                    BoatSpeed = Lerp(BoatSpeed, maxSpeed * Math.Min(1f, mag), Math.Min(1f, dt * 8.5f));
                }
                else
                {
                    BoatSpeed = Lerp(BoatSpeed, 0f, Math.Min(1f, dt * 6.5f));
                }

                float rad = BoatHeadingDeg * (float)(Math.PI / 180.0);
                float nextX = Clamp(BoatX + (float)Math.Cos(rad) * BoatSpeed * dt, -SeaHalfW + 40f, SeaHalfW - 40f);
                float nextY = Clamp(BoatY + (float)Math.Sin(rad) * BoatSpeed * dt, SeaMinY + 50f, SeaMaxY - 50f);

                // 暗礁弹性推离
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
                BoatX = nextX;
                BoatY = nextY;

                // 探照灯 + 基础视野揭示沉船
                float revealDist = Zone.FogRadius + (Progress.SonarLevel - 1) * 35f;
                NearbyWreckId = -1;
                float bestNearDist = WreckInteractRadius;
                for (int i = 0; i < Wrecks.Count; i++)
                {
                    var w = Wrecks[i];
                    if (w.Salvaged) continue;
                    float d = Dist(BoatX, BoatY, w.X, w.Y);
                    if (d <= revealDist) w.Revealed = true;
                    if (d <= bestNearDist)
                    {
                        bestNearDist = d;
                        NearbyWreckId = w.Id;
                    }
                }

                // 灯塔安全区：有货时自动蓄满 0.75s 安全撤离！
                float dLight = Dist(BoatX, BoatY, LighthouseX, LighthouseY);
                if (dLight <= LighthouseSafeRadius)
                {
                    // 靠近灯塔光圈，海怪不敢进入，怨气缓慢回落
                    Dread = Math.Max(0f, Dread - dt * 12f);
                    if (Hold.Items.Count > 0)
                    {
                        ExtractCharge = Math.Min(1f, ExtractCharge + dt / 0.75f);
                        if (ExtractCharge >= 1f)
                        {
                            Phase = VoyagePhase.Extracted;
                            SetBanner("安全驶入灯塔光圈！满舱撤离成功！", 2.5f);
                            return;
                        }
                    }
                    else
                    {
                        ExtractCharge = 0f;
                    }
                }
                else
                {
                    ExtractCharge = Math.Max(0f, ExtractCharge - dt * 2.5f);
                    // 深海迷雾中若携带大红，怨气缓慢滋生，营造紧迫感
                    float passiveDread = Hold.HasMythicLoot() ? 1.85f : (Hold.Items.Count > 0 ? 0.55f : 0.15f);
                    Dread = Math.Min(100f, Dread + passiveDread * Zone.DreadRateMultiplier * dt);
                }
            }

            // 觉醒并推进克苏鲁海怪猎手（整理船舱/打捞时减速至 0.30× 子弹时间，紧张但公平！）
            float monsterTimeScale = Phase == VoyagePhase.Sailing ? 1.0f : 0.30f;
            if (Dread >= 42f && !Krakens[0].Active)
            {
                ActivateKraken(Krakens[0], false);
                monsterSpawnedThisFrame = true;
                SetBanner("深海怨气惊醒巨眼触手！快携宝撤回灯塔！", 2.6f);
            }
            if (Dread >= 78f && !Krakens[1].Active)
            {
                ActivateKraken(Krakens[1], true);
                monsterSpawnedThisFrame = true;
                SetBanner("猩红大红猎杀警报！双海怪正在合围！", 2.6f);
            }

            for (int i = 0; i < Krakens.Count; i++)
            {
                var k = Krakens[i];
                if (!k.Active) continue;
                k.IsAbyssalFrenzy = Dread >= 78f;
                if (k.AttackCooldown > 0f) k.AttackCooldown = Math.Max(0f, k.AttackCooldown - dt);
                if (k.StunTimer > 0f)
                {
                    k.StunTimer = Math.Max(0f, k.StunTimer - dt);
                    continue;
                }

                float dx = BoatX - k.X;
                float dy = BoatY - k.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                float dBoatToLight = Dist(BoatX, BoatY, LighthouseX, LighthouseY);

                // 灯塔光圈驱散海怪：船在安全圈内时海怪绕外围盘旋不敢扑入
                if (dBoatToLight <= LighthouseSafeRadius + 25f)
                {
                    float lx = k.X - LighthouseX;
                    float ly = k.Y - LighthouseY;
                    float ld = Math.Max(1f, (float)Math.Sqrt(lx * lx + ly * ly));
                    if (ld < LighthouseSafeRadius + 150f)
                    {
                        k.X += (lx / ld) * 140f * dt * monsterTimeScale;
                        k.Y += (ly / ld) * 140f * dt * monsterTimeScale;
                    }
                    continue;
                }

                if (d > 1f)
                {
                    float spd = Zone.MonsterSpeed * (k.IsAbyssalFrenzy ? 1.24f : 0.96f);
                    k.X += (dx / d) * spd * dt * monsterTimeScale;
                    k.Y += (dy / d) * spd * dt * monsterTimeScale;
                    k.AngleDeg = (float)(Math.Atan2(dy, dx) * 180.0 / Math.PI);
                }

                // 触手扑击判定
                if (d < 56f && k.AttackCooldown <= 0f && InvulnTimer <= 0f)
                {
                    k.AttackCooldown = 2.4f;
                    InvulnTimer = 1.45f;
                    HullHp = Math.Max(0, HullHp - 1);
                    hitTakenThisFrame = true;
                    // 撞击后略微弹开海怪防止粘死
                    if (d > 0.1f)
                    {
                        k.X -= (dx / d) * 110f;
                        k.Y -= (dy / d) * 110f;
                    }
                    if (HullHp <= 0)
                    {
                        if (Hold.Items.Count > 0 && !RescueAdUsed)
                        {
                            Phase = VoyagePhase.SinkingRescue;
                            SetBanner("船体破裂！即将沉没，立刻护金撤离！", 3.0f);
                        }
                        else
                        {
                            Phase = VoyagePhase.LostAtSea;
                            SetBanner("摸金船倾覆！战利品沉入深渊...", 3.0f);
                        }
                        return;
                    }
                    else
                    {
                        SetBanner($"遭海怪重击！船体耐久仅剩 {HullHp}/{MaxHullHp}！", 2.0f);
                    }
                }
            }
        }

        void ActivateKraken(KrakenHunter k, bool frenzy)
        {
            k.Active = true;
            k.IsAbyssalFrenzy = frenzy;
            // 在船体上方/侧方 460~560 距离的暗雾边缘现身（保证有足够反应空间，绝不贴脸秒杀）
            float ang = (float)(_rng.NextDouble() * Math.PI * 1.1 + Math.PI * 0.05);
            float dist = 480f;
            k.X = Clamp(BoatX + (float)Math.Cos(ang) * dist, -SeaHalfW + 60f, SeaHalfW - 60f);
            k.Y = Clamp(BoatY + (float)Math.Sin(ang) * dist, -200f, SeaMaxY - 60f);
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

        public bool TryStartSalvage(int wreckId)
        {
            if (Phase != VoyagePhase.Sailing) return false;
            var w = FindWreck(wreckId);
            if (w == null || w.Salvaged) return false;
            if (Dist(BoatX, BoatY, w.X, w.Y) > WreckInteractRadius + 28f) return false;

            Phase = VoyagePhase.Salvaging;
            BoatSpeed = 0f;
            float baseSpeed = 168f + (int)w.Tier * 26f + Zone.Index * 14f;
            float critDeg = (float)(_rng.NextDouble() * 360.0);
            Dial = new SalvageDialState
            {
                WreckId = w.Id,
                WreckTier = w.Tier,
                NeedleDeg = (critDeg + 150f) % 360f,
                SpeedDegPerSec = baseSpeed,
                Progress = 0f,
                CritZoneDeg = critDeg,
                GoodZone1Deg = (critDeg + 115f) % 360f,
                GoodZone2Deg = (critDeg + 240f) % 360f,
                SnagZoneDeg = (critDeg + 180f) % 360f,
                HasSnagZone = w.Tier >= LootRarity.Epic || Zone.Index >= 1,
                CritCount = 0,
                TapCount = 0,
            };
            return true;
        }

        public void CancelSalvage()
        {
            if (Phase == VoyagePhase.Salvaging)
            {
                Dial = null;
                Phase = VoyagePhase.Sailing;
            }
        }

        /// <summary>玩家点击打捞指针盘，返回命中判定与是否完成打捞产出宝物。</summary>
        public SalvageHitKind TapSalvageDial(out CargoLootItem hauledItem)
        {
            hauledItem = null;
            if (Phase != VoyagePhase.Salvaging || Dial == null) return SalvageHitKind.Miss;

            Dial.TapCount++;
            float critHalf = GameDefs.GetWinchCritHalfAngle(Progress.WinchLevel);
            float goodHalf = GameDefs.GetWinchGoodHalfAngle(Progress.WinchLevel);
            float needle = Dial.NeedleDeg;

            SalvageHitKind hit;
            if (AngleDiffDeg(needle, Dial.CritZoneDeg) <= critHalf)
            {
                hit = SalvageHitKind.Crit;
                Dial.CritCount++;
                Dial.Progress = Math.Min(1f, Dial.Progress + 0.56f);
                // 暴击后立即换位保持刺激节奏
                Dial.CritZoneDeg = (Dial.CritZoneDeg + 132f) % 360f;
                Dial.GoodZone1Deg = (Dial.CritZoneDeg + 110f) % 360f;
                Dial.GoodZone2Deg = (Dial.CritZoneDeg + 245f) % 360f;
            }
            else if (AngleDiffDeg(needle, Dial.GoodZone1Deg) <= goodHalf || AngleDiffDeg(needle, Dial.GoodZone2Deg) <= goodHalf)
            {
                hit = SalvageHitKind.Good;
                Dial.Progress = Math.Min(1f, Dial.Progress + 0.36f);
            }
            else if (Dial.HasSnagZone && AngleDiffDeg(needle, Dial.SnagZoneDeg) <= 22f)
            {
                hit = SalvageHitKind.Snag;
                Dial.Progress = Math.Max(0f, Dial.Progress - 0.14f);
                Dread = Math.Min(100f, Dread + 14f * Zone.DreadRateMultiplier);
            }
            else
            {
                hit = SalvageHitKind.Miss;
                Dread = Math.Min(100f, Dread + 7f * Zone.DreadRateMultiplier);
            }

            if (Dial.Progress >= 1f)
            {
                var w = FindWreck(Dial.WreckId);
                if (w != null) w.Salvaged = true;

                bool critBoosted = Dial.CritCount >= 2 || (Dial.CritCount == 1 && _rng.NextDouble() < GameDefs.GetWinchCritRarityBoost(Progress.WinchLevel));
                LootDef lootDef = RollLootFromWreck(w, critBoosted);
                int val = (int)Math.Round(lootDef.BaseValue * Zone.ValueMultiplier * (critBoosted ? 1.15f : 1.0f));
                Dread = Math.Min(100f, Dread + lootDef.DreadAdded * Zone.DreadRateMultiplier);

                PendingLoot = Hold.CreateUnplacedItem(lootDef, val, critBoosted);
                hauledItem = PendingLoot;
                Dial = null;
                Phase = VoyagePhase.CargoPacking;
                SetBanner(lootDef.Rarity == LootRarity.Mythic
                    ? $"惊天大红！捞出【{lootDef.Name}】估价 ¥{val:N0}！速塞入舱！"
                    : $"捞起【{lootDef.Name}】估价 ¥{val:N0}！拖入船舱拼格！", 2.8f);
            }

            return hit;
        }

        LootDef RollLootFromWreck(WreckNode w, bool critBoosted)
        {
            if (w != null && w.IsLockedChestWreck)
                return GameDefs.FindLoot("locked_chest");

            LootRarity target = w != null ? w.Tier : LootRarity.Rare;
            if (critBoosted && target < LootRarity.Mythic)
                target = (LootRarity)((int)target + 1);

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
            if (pool.Count == 0) return GameDefs.Loots[0];
            return pool[_rng.Next(pool.Count)];
        }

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
            Phase = VoyagePhase.Sailing;
        }

        public bool TryPlacePendingLoot(int gx, int gy, int rot)
        {
            if (PendingLoot == null) return false;
            if (Hold.TryPlace(PendingLoot, gx, gy, rot))
            {
                PendingLoot = null;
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
                return true;
            }
            return false;
        }

        public void DiscardPendingLoot()
        {
            PendingLoot = null;
        }

        /// <summary>主动技 1：高压声呐震怪（震退并晕眩周围海怪 + 揭示大范围沉船）。</summary>
        public bool TryTriggerSonarPulse(out int stunnedCount, out int revealedCount)
        {
            stunnedCount = 0;
            revealedCount = 0;
            if (Phase != VoyagePhase.Sailing || SonarCooldown > 0f) return false;

            SonarCooldown = SonarCooldownMax;
            SonarWaveTimer = 1.15f;
            float revealRad = GameDefs.GetSonarRevealRadius(Progress.SonarLevel);
            float stunDur = GameDefs.GetSonarStunDuration(Progress.SonarLevel);

            for (int i = 0; i < Wrecks.Count; i++)
            {
                var w = Wrecks[i];
                if (!w.Salvaged && !w.Revealed && Dist(BoatX, BoatY, w.X, w.Y) <= revealRad)
                {
                    w.Revealed = true;
                    revealedCount++;
                }
            }

            for (int i = 0; i < Krakens.Count; i++)
            {
                var k = Krakens[i];
                if (!k.Active) continue;
                float dx = k.X - BoatX;
                float dy = k.Y - BoatY;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= 360f)
                {
                    k.StunTimer = stunDur;
                    if (d > 0.1f)
                    {
                        k.X += (dx / d) * 145f;
                        k.Y += (dy / d) * 145f;
                    }
                    stunnedCount++;
                }
            }

            SetBanner(stunnedCount > 0
                ? $"高压声呐命中！震晕 {stunnedCount} 只海怪 {stunDur:0.0} 秒，快冲灯塔！"
                : $"声呐扫描完毕！发现 {revealedCount} 处新沉船！", 2.0f);
            return true;
        }

        /// <summary>主动技 2：涡轮疾驰（1.8 秒极速冲刺甩开触手）。</summary>
        public bool TryTriggerTurboDash()
        {
            if (Phase != VoyagePhase.Sailing || TurboCooldown > 0f) return false;
            TurboTimer = 1.85f;
            TurboCooldown = TurboCooldownMax;
            return true;
        }

        /// <summary>IAA 激励点 #1：甲板应急吊篮（+4 格临时外挂格，强行保住传世大红）。</summary>
        public bool ApplyAdEmergencyBasket()
        {
            if (!Hold.ActivateEmergencyBasket()) return false;
            SetBanner("甲板应急吊篮已展开（+4 宝物格）！快把大红塞进来！", 2.5f);
            return true;
        }

        /// <summary>IAA 激励点 #2：船毁护金撤离（保住全舱宝物并直接安全返港）。</summary>
        public bool ApplyAdRescueExtract()
        {
            if (Phase != VoyagePhase.SinkingRescue || RescueAdUsed) return false;
            RescueAdUsed = true;
            WasRescueExtracted = true;
            HullHp = 1;
            Phase = VoyagePhase.Extracted;
            SetBanner("救生涡轮启动！全舱大红无损撤回码头！", 2.6f);
            return true;
        }

        /// <summary>放弃护金，弃货漂流返港（仅领 ¥300 保险救济金）。</summary>
        public void ConfirmAbandonAtSea()
        {
            if (Phase != VoyagePhase.SinkingRescue) return;
            Hold.ClearAll();
            PendingLoot = null;
            Phase = VoyagePhase.LostAtSea;
        }

        /// <summary>IAA 激励点 #3：全图大红透视雷达 + 必刷 1 座近海传世红金沉船。</summary>
        public bool ApplyAdRadarReveal()
        {
            if (RadarAdUsed) return false;
            RadarAdUsed = true;
            for (int i = 0; i < Wrecks.Count; i++)
                Wrecks[i].Revealed = true;

            // 在船只附近 260~360 距离额外刷新一座必定红品的幽灵沉船！
            float rx = Clamp(BoatX + (BoatX > 0 ? -240f : 240f), -SeaHalfW + 120f, SeaHalfW - 120f);
            float ry = Clamp(BoatY + 210f, -200f, SeaMaxY - 120f);
            Wrecks.Add(new WreckNode
            {
                Id = Wrecks.Count + 100,
                X = rx,
                Y = ry,
                Tier = LootRarity.Mythic,
                Revealed = true,
                PulseSeed = 1.2f,
            });
            SetBanner("大红雷达开启！全图沉船已显形 + 附近刷出传世大红沉船！", 2.8f);
            return true;
        }

        /// <summary>回港黑市鉴宝报告生成：含大红高倍鉴定词条、藏馆首获金奖、秘锁黑铁箱识别。</summary>
        public AppraisalReport BuildAppraisalReport()
        {
            var report = new AppraisalReport { WasRescueExtracted = WasRescueExtracted };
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
                        mult = 1.2f;
                        trait = "完美打捞 ×1.2";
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
            return report;
        }

        /// <summary>IAA 激励点 #4A：回港当场撬开秘锁黑铁箱，必出紫/传世大红并重算估价！</summary>
        public bool PryOpenLockedChest(AppraisalReport report, int lineIndex)
        {
            if (report == null || lineIndex < 0 || lineIndex >= report.Lines.Count) return false;
            var line = report.Lines[lineIndex];
            if (!line.IsLockedChest || line.ChestPriedOpen) return false;

            // 70% 爆出传世大红，30% 爆出顶级紫珍奇！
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
                // 沉海救济金 ¥300 确保永不卡死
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
