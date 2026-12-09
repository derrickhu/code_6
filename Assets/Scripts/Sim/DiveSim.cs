using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public enum DiveOutcome
    {
        Running = 0,
        WaitingChestPick = 1,
        NearDeathPrompt = 2,
        ReturnedSafely = 3,
        RescuedKeepOne = 4,
    }

    public sealed class CaughtItem
    {
        public string FishId;
        public int Stars;
        public float WeightKg;
        public int EstPrice;
    }

    public sealed class FishEntity
    {
        public int InstanceId;
        public FishDef Def;
        public float X;
        public float Depth;
        public float Vx;
        public float Vy;
        public int Hp;
        public int MaxHp;
        public float HomeX;
        public float HomeDepth;
        public bool FacingRight = true;
        public float AIStateTimer;
        public float TelegraphTimer; // >0 means about to charge!
        public float ChargeTimer;
        public float ChargeDirX;
        public float ChargeDirY;
        public float StunTimer;
        public float HitFlashTimer;
        public float SwimPhase;
        public bool Alive = true;
    }

    public sealed class OceanProp
    {
        public int InstanceId;
        public bool IsChest; // true = shipwreck weapon chest, false = oxygen clam shell
        public float X;
        public float Depth;
        public bool Collected;
    }

    public sealed class HarpoonBolt
    {
        public bool Active;
        public float X;
        public float Depth;
        public float DirX;
        public float DirY;
        public float TravelDist;
        public float MaxRange;
        public bool Returning;
        public int HookedFishId = -1;
        public bool IsSubBolt;
    }

    public sealed class DiveEvent
    {
        public string Kind; // "catch", "hit", "hurt", "oxygen", "chest", "boss_alert", "overweight", "airlift", "rescue"
        public float X;
        public float Depth;
        public string Label;
        public int Value;
    }

    /// <summary>
    /// 纯 C# 确定性白天潜海核心仿真（85% 忠实还原《潜水员戴夫》蓝洞三层潜猎 + 15% 纯 IAA 微创新）。
    /// </summary>
    public sealed class DiveSim
    {
        public const float WorldHalfWidth = 6.4f;
        public const float MinDepth = 2.0f;
        public const float MaxDepth = 148.0f;

        public DiveOutcome Outcome { get; private set; } = DiveOutcome.Running;
        public float DiverX { get; private set; }
        public float DiverDepth { get; private set; } = 6f;
        public bool DiverFacingRight { get; private set; } = true;
        public float AimDirX { get; private set; } = 1f;
        public float AimDirY { get; private set; } = 0f;
        public float Oxygen { get; private set; }
        public float MaxOxygen { get; private set; }
        public float SafeDepth { get; private set; }
        public float MaxCargoKg { get; private set; }
        public float CargoKg { get; private set; }
        public float DashStamina { get; private set; } = 1f;
        public bool IsDashing { get; private set; }
        public bool PressureWarning { get; private set; }
        public bool Overweight => CargoKg > MaxCargoKg;
        public bool NearFullCargo => CargoKg >= MaxCargoKg * 0.90f;
        public float InvulnTimer { get; private set; }
        public float DiveElapsed { get; private set; }
        public float HarpoonCooldown { get; private set; }
        public int BonusPearlGold { get; private set; }

        // 原版灵魂：大鱼拉扯角力机制
        public int StrugglingFishId { get; private set; } = -1;
        public float StruggleProgress { get; private set; } // 0..1, reaches 1 => caught!
        public float StruggleDecayRate { get; private set; } = 0.28f;

        // 肉鸽局内词条状态
        public bool HasLightning { get; private set; }
        public bool HasTwinBolt { get; private set; }
        public bool HasTurboFin { get; private set; }
        public bool HasSonarGold { get; private set; }
        public bool HasO2Boost { get; private set; }
        public bool HasIronShield { get; private set; }
        public readonly List<DivePerkDef> PendingChestChoices = new List<DivePerkDef>();

        public readonly List<FishEntity> Fishes = new List<FishEntity>();
        public readonly List<OceanProp> Props = new List<OceanProp>();
        public readonly List<CaughtItem> Bag = new List<CaughtItem>();
        public readonly List<CaughtItem> BankedByAirlift = new List<CaughtItem>();
        public readonly HarpoonBolt MainBolt = new HarpoonBolt();
        public readonly HarpoonBolt SubBolt = new HarpoonBolt();
        public readonly List<DiveEvent> FrameEvents = new List<DiveEvent>();

        readonly Random _rng;
        readonly int _baseHarpoonDmg;
        int _nextEntityId = 1;
        bool _bossAnnounced;
        bool _overweightAlerted;
        public bool RescueUsedThisDive { get; private set; }
        public int AirliftCountThisDive { get; private set; }

        public DiveSim(PlayerProgress progress, int seed = 20261209)
        {
            _rng = new Random(seed);
            MaxOxygen = GameDefs.GetMaxOxygen(progress.O2Level);
            Oxygen = MaxOxygen;
            SafeDepth = GameDefs.GetSafeDepth(progress.SuitLevel);
            MaxCargoKg = GameDefs.GetMaxCargoKg(progress.CargoLevel);
            _baseHarpoonDmg = GameDefs.GetHarpoonDamage(progress.HarpoonLevel);
            DiverX = 0f;
            DiverDepth = 7.5f;
            SpawnWorld(progress.Day);
        }

        void SpawnWorld(int day)
        {
            Fishes.Clear();
            Props.Clear();

            // 浅海鱼群：首屏 [5..13m] 必刷 4 条活跃鱼群保证入水 0 秒满屏生机！
            SpawnFish("clownfish", 3, 5.2f, 12.5f);
            SpawnFish("snapper", 2, 6.2f, 13.8f);
            SpawnFish("clownfish", 4, 14f, 34f);
            SpawnFish("snapper", 4, 16f, 42f);
            SpawnFish("jellyfish", 3, 20f, 62f);

            // 中层高价鱼群 (40 - 90m)
            SpawnFish("lionfish", 4, 42f, 84f);
            SpawnFish("tuna", 4, 46f, 98f);
            SpawnFish("eel", 3, 62f, 118f);

            // 深海猎手 & 巨齿白鲨 Boss (90 - 146m)
            SpawnFish("reefshark", 3, 76f, 134f);
            SpawnFish("boss_shark", 1, 118f, 136f);

            // 氧气贝壳 (每层分布，提供续航路线规划)
            float[] o2Depths = { 26f, 56f, 86f, 114f, 134f };
            for (int i = 0; i < o2Depths.Length; i++)
            {
                Props.Add(new OceanProp
                {
                    InstanceId = _nextEntityId++,
                    IsChest = false,
                    X = (i % 2 == 0 ? -1f : 1f) * (1.8f + (float)_rng.NextDouble() * 3.0f),
                    Depth = o2Depths[i],
                });
            }

            // 发光沉船武器箱 (首潜 14m 即可见第一个金箱体验肉鸽 3 选 1，中层和深海各 1 个！)
            float[] chestDepths = { 14.5f, 64f, 110f };
            for (int i = 0; i < chestDepths.Length; i++)
            {
                Props.Add(new OceanProp
                {
                    InstanceId = _nextEntityId++,
                    IsChest = true,
                    X = (i == 0 ? 2.4f : (i == 1 ? -2.9f : 2.8f)),
                    Depth = chestDepths[i],
                });
            }
        }

        void SpawnFish(string id, int count, float minD, float maxD)
        {
            var def = GameDefs.FindFish(id);
            for (int i = 0; i < count; i++)
            {
                float x = (float)(_rng.NextDouble() * 2.0 - 1.0) * (WorldHalfWidth - 1.2f);
                float d = minD + (float)_rng.NextDouble() * (maxD - minD);
                bool right = _rng.Next(2) == 0;
                Fishes.Add(new FishEntity
                {
                    InstanceId = _nextEntityId++,
                    Def = def,
                    X = x,
                    Depth = d,
                    HomeX = x,
                    HomeDepth = d,
                    Hp = def.MaxHp,
                    MaxHp = def.MaxHp,
                    FacingRight = right,
                    Vx = (right ? 1f : -1f) * def.Speed * 0.55f,
                    SwimPhase = (float)(_rng.NextDouble() * Math.PI * 2.0),
                });
            }
        }

        public FishEntity FindNearestAimTarget(float maxRange = 6.2f)
        {
            FishEntity best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Fishes.Count; i++)
            {
                var f = Fishes[i];
                if (!f.Alive) continue;
                float dx = f.X - DiverX;
                float dy = f.Depth - DiverDepth;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist > maxRange) continue;
                // Slightly prefer fish in front of diver
                float facingBias = ((dx >= 0f) == DiverFacingRight) ? 0.85f : 1.08f;
                float score = dist * facingBias;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = f;
                }
            }
            return best;
        }

        public void SetAimDirection(float dx, float dy)
        {
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f) return;
            AimDirX = dx / len;
            AimDirY = dy / len;
            if (Math.Abs(AimDirX) > 0.1f) DiverFacingRight = AimDirX >= 0f;
        }

        public bool FireHarpoon(float? explicitDirX = null, float? explicitDirY = null)
        {
            if (Outcome != DiveOutcome.Running) return false;

            // 如果正在与大鱼拉扯，点击鱼叉键 = 强力拉扯！
            if (StrugglingFishId >= 0)
            {
                YankStrugglingFish();
                return true;
            }

            if (HarpoonCooldown > 0f || MainBolt.Active) return false;

            if (explicitDirX.HasValue && explicitDirY.HasValue)
            {
                SetAimDirection(explicitDirX.Value, explicitDirY.Value);
            }
            else
            {
                var target = FindNearestAimTarget(6.6f);
                if (target != null)
                    SetAimDirection(target.X - DiverX, target.Depth - DiverDepth);
                else
                    SetAimDirection(DiverFacingRight ? 1f : -1f, 0.05f);
            }

            MainBolt.Active = true;
            MainBolt.Returning = false;
            MainBolt.HookedFishId = -1;
            MainBolt.X = DiverX;
            MainBolt.Depth = DiverDepth;
            MainBolt.DirX = AimDirX;
            MainBolt.DirY = AimDirY;
            MainBolt.TravelDist = 0f;
            MainBolt.MaxRange = 5.4f;
            MainBolt.IsSubBolt = false;

            if (HasTwinBolt)
            {
                SubBolt.Active = true;
                SubBolt.Returning = false;
                SubBolt.HookedFishId = -1;
                SubBolt.X = DiverX;
                SubBolt.Depth = DiverDepth;
                float angle = (float)Math.Atan2(AimDirY, AimDirX) + 0.16f;
                SubBolt.DirX = (float)Math.Cos(angle);
                SubBolt.DirY = (float)Math.Sin(angle);
                SubBolt.TravelDist = 0f;
                SubBolt.MaxRange = 5.0f;
                SubBolt.IsSubBolt = true;
            }

            HarpoonCooldown = 0.24f;
            return true;
        }

        public void YankStrugglingFish()
        {
            if (StrugglingFishId < 0) return;
            var f = FindFishById(StrugglingFishId);
            if (f == null || !f.Alive)
            {
                StrugglingFishId = -1;
                return;
            }
            float power = 0.22f + (HasLightning ? 0.08f : 0f) + (_baseHarpoonDmg * 0.002f);
            StruggleProgress = Math.Min(1f, StruggleProgress + power);
            f.HitFlashTimer = 0.12f;
            FrameEvents.Add(new DiveEvent { Kind = "hit", X = f.X, Depth = f.Depth, Label = "拉扯!", Value = 0 });
            if (StruggleProgress >= 1f)
            {
                CompleteCatch(f, perfect: true);
                StrugglingFishId = -1;
                MainBolt.Active = false;
            }
        }

        public void Step(float dt, float moveX, float moveY, bool dashHeld)
        {
            FrameEvents.Clear();
            if (Outcome != DiveOutcome.Running) return;

            dt = Math.Min(0.05f, Math.Max(0f, dt));
            DiveElapsed += dt;
            if (InvulnTimer > 0f) InvulnTimer = Math.Max(0f, InvulnTimer - dt);
            if (HarpoonCooldown > 0f) HarpoonCooldown = Math.Max(0f, HarpoonCooldown - dt);

            // 1. 游动与冲刺物理
            float moveMag = (float)Math.Sqrt(moveX * moveX + moveY * moveY);
            if (moveMag > 1f) { moveX /= moveMag; moveY /= moveMag; }

            IsDashing = dashHeld && moveMag > 0.15f && DashStamina > 0.06f;
            if (IsDashing)
                DashStamina = Math.Max(0f, DashStamina - dt * 0.48f);
            else
                DashStamina = Math.Min(1f, DashStamina + dt * (HasTurboFin ? 0.55f : 0.28f));

            float baseSpeed = 4.4f * (HasTurboFin ? 1.30f : 1f);
            if (Overweight) baseSpeed *= 0.64f;
            if (IsDashing) baseSpeed *= 1.58f;
            if (StrugglingFishId >= 0) baseSpeed *= 0.35f;

            DiverX = Math.Max(-WorldHalfWidth, Math.Min(WorldHalfWidth, DiverX + moveX * baseSpeed * dt));
            DiverDepth = Math.Max(MinDepth, Math.Min(MaxDepth, DiverDepth + moveY * baseSpeed * dt));
            if (Math.Abs(moveX) > 0.12f && StrugglingFishId < 0)
            {
                DiverFacingRight = moveX > 0f;
                var nearest = FindNearestAimTarget(6.4f);
                if (nearest != null)
                    SetAimDirection(nearest.X - DiverX, nearest.Depth - DiverDepth);
                else
                {
                    AimDirX = DiverFacingRight ? 1f : -1f;
                    AimDirY = moveY * 0.45f;
                }
            }

            // 2. 氧气消耗（深水压强加倍消耗 + 冲刺微增消耗）
            PressureWarning = DiverDepth > SafeDepth;
            float o2Drain = 1.65f;
            if (DiverDepth > 40f) o2Drain += 0.35f;
            if (DiverDepth > 90f) o2Drain += 0.55f;
            if (PressureWarning) o2Drain *= 1.85f;
            if (IsDashing) o2Drain += 0.95f;
            if (HasO2Boost) o2Drain *= 0.75f;

            Oxygen = Math.Max(0f, Oxygen - o2Drain * dt);
            if (Oxygen <= 0f)
            {
                StrugglingFishId = -1;
                MainBolt.Active = false;
                SubBolt.Active = false;
                Outcome = DiveOutcome.NearDeathPrompt;
                return;
            }

            // 3. 更新鱼叉弹道
            UpdateBolt(MainBolt, dt);
            UpdateBolt(SubBolt, dt);

            // 4. 更新大鱼拉扯角力
            if (StrugglingFishId >= 0)
            {
                var sf = FindFishById(StrugglingFishId);
                if (sf == null || !sf.Alive)
                {
                    StrugglingFishId = -1;
                }
                else
                {
                    StruggleProgress -= StruggleDecayRate * dt;
                    sf.X += (DiverX - sf.X) * dt * 1.4f;
                    sf.Depth += (DiverDepth - sf.Depth) * dt * 1.4f;
                    if (StruggleProgress <= 0f)
                    {
                        StrugglingFishId = -1;
                        MainBolt.Active = false;
                        sf.Vx = (sf.X >= DiverX ? 1f : -1f) * sf.Def.Speed * 1.4f;
                        FrameEvents.Add(new DiveEvent { Kind = "hit", X = sf.X, Depth = sf.Depth, Label = "挣脱了!", Value = 0 });
                    }
                }
            }

            // 5. 更新海洋鱼类 AI & Boss 战
            UpdateFishes(dt);

            // 6. 互动海底道具（氧气贝壳 + 沉船武器箱）
            UpdateProps();
        }

        void UpdateBolt(HarpoonBolt b, float dt)
        {
            if (!b.Active) return;
            float boltSpeed = b.Returning ? 14.5f : 16.0f;

            if (!b.Returning)
            {
                b.X += b.DirX * boltSpeed * dt;
                b.Depth += b.DirY * boltSpeed * dt;
                b.TravelDist += boltSpeed * dt;

                // 碰撞鱼群
                for (int i = 0; i < Fishes.Count; i++)
                {
                    var f = Fishes[i];
                    if (!f.Alive) continue;
                    float dx = f.X - b.X;
                    float dy = f.Depth - b.Depth;
                    float r = f.Def.VisualRadius + 0.35f;
                    if (dx * dx + dy * dy <= r * r)
                    {
                        OnBoltHitFish(b, f);
                        return;
                    }
                }

                if (b.TravelDist >= b.MaxRange || Math.Abs(b.X) > WorldHalfWidth + 0.3f || b.Depth < 1.5f || b.Depth > MaxDepth + 0.5f)
                    b.Returning = true;
            }
            else
            {
                float dx = DiverX - b.X;
                float dy = DiverDepth - b.Depth;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist < 0.65f)
                {
                    b.Active = false;
                }
                else
                {
                    b.X += (dx / dist) * boltSpeed * dt;
                    b.Depth += (dy / dist) * boltSpeed * dt;
                }
            }
        }

        void OnBoltHitFish(HarpoonBolt b, FishEntity f)
        {
            int dmg = _baseHarpoonDmg;
            if (HasLightning)
            {
                dmg = (int)Math.Round(dmg * 1.45f);
                f.StunTimer = 1.2f;
            }
            if (b.IsSubBolt) dmg = Math.Max(10, (int)(dmg * 0.65f));

            f.Hp -= dmg;
            f.HitFlashTimer = 0.16f;
            FrameEvents.Add(new DiveEvent { Kind = "hit", X = f.X, Depth = f.Depth, Label = "-" + dmg, Value = dmg });

            if (f.Hp <= 0)
            {
                // 大鱼/Boss 触发原版灵魂拉扯角力（小鱼直接一叉捕获！）
                if (!b.IsSubBolt && f.Def.WeightKg >= 4.5f && StrugglingFishId < 0)
                {
                    f.Hp = 1;
                    StrugglingFishId = f.InstanceId;
                    StruggleProgress = 0.36f;
                    StruggleDecayRate = f.Def.IsBoss ? 0.34f : 0.24f;
                    b.Returning = false;
                    return;
                }
                CompleteCatch(f, perfect: f.Def.WeightKg < 4.5f || HasSonarGold);
                b.Returning = true;
            }
            else
            {
                // 受惊逃窜或愤怒反击
                if (f.Def.Aggressive)
                {
                    f.TelegraphTimer = Math.Max(f.TelegraphTimer, 0.50f);
                }
                else
                {
                    float fleeDir = f.X >= DiverX ? 1f : -1f;
                    f.Vx = fleeDir * f.Def.Speed * 1.65f;
                    f.FacingRight = fleeDir > 0f;
                    f.AIStateTimer = 1.8f;
                }
                b.Returning = true;
            }
        }

        void CompleteCatch(FishEntity f, bool perfect)
        {
            if (!f.Alive) return;
            f.Alive = false;
            int stars = (perfect || HasSonarGold) ? 3 : 2;
            int estPrice = (int)Math.Round(f.Def.BasePrice * (stars == 3 ? 1.25f : 1.0f));
            Bag.Add(new CaughtItem
            {
                FishId = f.Def.Id,
                Stars = stars,
                WeightKg = f.Def.WeightKg,
                EstPrice = estPrice,
            });
            CargoKg += f.Def.WeightKg;
            if (HasSonarGold) BonusPearlGold += Math.Max(15, f.Def.BasePrice / 3);

            FrameEvents.Add(new DiveEvent
            {
                Kind = "catch",
                X = f.X,
                Depth = f.Depth,
                Label = $"{f.Def.Name} {(stars == 3 ? "★★★" : "★★")}",
                Value = estPrice,
            });

            if (Overweight && !_overweightAlerted)
            {
                _overweightAlerted = true;
                FrameEvents.Add(new DiveEvent
                {
                    Kind = "overweight",
                    X = DiverX,
                    Depth = DiverDepth,
                    Label = "货箱超重！游速下降",
                    Value = 0,
                });
            }
        }

        void UpdateFishes(float dt)
        {
            for (int i = 0; i < Fishes.Count; i++)
            {
                var f = Fishes[i];
                if (!f.Alive) continue;
                f.SwimPhase += dt * (f.Def.IsBoss ? 2.5f : 4.2f);
                if (f.HitFlashTimer > 0f) f.HitFlashTimer = Math.Max(0f, f.HitFlashTimer - dt);
                if (f.StunTimer > 0f)
                {
                    f.StunTimer = Math.Max(0f, f.StunTimer - dt);
                    continue;
                }
                if (f.InstanceId == StrugglingFishId) continue;

                float dx = DiverX - f.X;
                float dy = DiverDepth - f.Depth;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);

                if (f.Def.IsBoss && !_bossAnnounced && dist < 16f)
                {
                    _bossAnnounced = true;
                    FrameEvents.Add(new DiveEvent { Kind = "boss_alert", X = f.X, Depth = f.Depth, Label = "[警报] 巨齿白鲨·铁颚 逼近！", Value = f.MaxHp });
                }

                if (f.Def.Aggressive)
                {
                    if (f.TelegraphTimer > 0f)
                    {
                        f.TelegraphTimer -= dt;
                        f.FacingRight = dx >= 0f;
                        if (f.TelegraphTimer <= 0f)
                        {
                            float len = Math.Max(0.1f, dist);
                            f.ChargeDirX = dx / len;
                            f.ChargeDirY = dy / len;
                            f.ChargeTimer = f.Def.IsBoss ? 0.95f : 0.72f;
                        }
                    }
                    else if (f.ChargeTimer > 0f)
                    {
                        f.ChargeTimer -= dt;
                        float chargeSpd = f.Def.Speed * (f.Def.IsBoss ? 2.25f : 1.95f);
                        f.X += f.ChargeDirX * chargeSpd * dt;
                        f.Depth += f.ChargeDirY * chargeSpd * dt;
                        f.FacingRight = f.ChargeDirX >= 0f;
                    }
                    else
                    {
                        float aggroRange = f.Def.IsBoss ? 9.5f : 5.6f;
                        if (dist < aggroRange)
                        {
                            f.TelegraphTimer = f.Def.IsBoss ? 0.72f : 0.62f;
                        }
                        else
                        {
                            CruiseFish(f, dt);
                        }
                    }

                    // 攻击判定
                    float hitDist = f.Def.VisualRadius + 0.55f;
                    if (dist < hitDist && InvulnTimer <= 0f)
                    {
                        float dmgO2 = f.Def.IsBoss ? 28f : (f.Def.Id == "reefshark" ? 20f : 13f);
                        if (HasIronShield) dmgO2 *= 0.5f;
                        Oxygen = Math.Max(0f, Oxygen - dmgO2);
                        InvulnTimer = 1.25f;
                        f.ChargeTimer = 0f;
                        // 击退
                        float kb = Math.Max(0.1f, dist);
                        DiverX = Math.Max(-WorldHalfWidth, Math.Min(WorldHalfWidth, DiverX + (dx / kb) * 1.4f));
                        DiverDepth = Math.Max(MinDepth, Math.Min(MaxDepth, DiverDepth + (dy / kb) * 1.1f));
                        FrameEvents.Add(new DiveEvent { Kind = "hurt", X = DiverX, Depth = DiverDepth, Label = $"-{dmgO2:F0} O2!", Value = (int)dmgO2 });
                    }
                }
                else
                {
                    if (f.AIStateTimer > 0f)
                    {
                        f.AIStateTimer -= dt;
                        f.X += f.Vx * dt;
                    }
                    else
                    {
                        CruiseFish(f, dt);
                    }
                }

                // 边界回弹
                if (f.X < -WorldHalfWidth + 0.6f) { f.X = -WorldHalfWidth + 0.6f; f.Vx = Math.Abs(f.Vx); f.FacingRight = true; }
                if (f.X > WorldHalfWidth - 0.6f) { f.X = WorldHalfWidth - 0.6f; f.Vx = -Math.Abs(f.Vx); f.FacingRight = false; }
                f.Depth = Math.Max(f.Def.MinDepth, Math.Min(f.Def.MaxDepth, f.Depth));
            }
        }

        void CruiseFish(FishEntity f, float dt)
        {
            if (Math.Abs(f.Vx) < 0.3f) f.Vx = (f.FacingRight ? 1f : -1f) * f.Def.Speed * 0.58f;
            f.X += f.Vx * dt;
            f.Depth += (float)Math.Sin(f.SwimPhase) * 0.45f * dt;
            if (Math.Abs(f.X - f.HomeX) > 3.6f)
            {
                f.Vx = -f.Vx;
                f.FacingRight = f.Vx > 0f;
            }
        }

        void UpdateProps()
        {
            for (int i = 0; i < Props.Count; i++)
            {
                var p = Props[i];
                if (p.Collected) continue;
                float dx = p.X - DiverX;
                float dy = p.Depth - DiverDepth;
                if (dx * dx + dy * dy <= 1.45f * 1.45f)
                {
                    p.Collected = true;
                    if (!p.IsChest)
                    {
                        float gain = MaxOxygen * 0.45f;
                        Oxygen = Math.Min(MaxOxygen, Oxygen + gain);
                        FrameEvents.Add(new DiveEvent { Kind = "oxygen", X = p.X, Depth = p.Depth, Label = $"+{gain:F0} O2", Value = (int)gain });
                    }
                    else
                    {
                        BuildChestChoices();
                        Outcome = DiveOutcome.WaitingChestPick;
                        FrameEvents.Add(new DiveEvent { Kind = "chest", X = p.X, Depth = p.Depth, Label = "沉船神兵箱!", Value = 0 });
                        return;
                    }
                }
            }
        }

        void BuildChestChoices()
        {
            PendingChestChoices.Clear();
            var pool = new List<DivePerkDef>();
            for (int i = 0; i < GameDefs.DivePerks.Length; i++)
            {
                var pk = GameDefs.DivePerks[i];
                if (IsPerkOwned(pk.Id)) continue;
                pool.Add(pk);
            }
            if (pool.Count < 3)
            {
                for (int i = 0; i < GameDefs.DivePerks.Length && pool.Count < 3; i++)
                    if (!pool.Contains(GameDefs.DivePerks[i])) pool.Add(GameDefs.DivePerks[i]);
            }
            for (int k = 0; k < 3 && pool.Count > 0; k++)
            {
                int idx = _rng.Next(pool.Count);
                PendingChestChoices.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
        }

        bool IsPerkOwned(string id)
        {
            switch (id)
            {
                case "lightning": return HasLightning;
                case "twin_bolt": return HasTwinBolt;
                case "turbo_fin": return HasTurboFin;
                case "sonar_gold": return HasSonarGold;
                case "o2_boost": return HasO2Boost;
                case "iron_shield": return HasIronShield;
                default: return false;
            }
        }

        void ApplyPerkInternal(string id)
        {
            switch (id)
            {
                case "lightning": HasLightning = true; break;
                case "twin_bolt": HasTwinBolt = true; break;
                case "turbo_fin": HasTurboFin = true; break;
                case "sonar_gold": HasSonarGold = true; break;
                case "o2_boost":
                    HasO2Boost = true;
                    Oxygen = Math.Min(MaxOxygen, Oxygen + MaxOxygen * 0.5f);
                    break;
                case "iron_shield": HasIronShield = true; break;
            }
        }

        public void PickOneChestPerk(int index)
        {
            if (Outcome != DiveOutcome.WaitingChestPick || index < 0 || index >= PendingChestChoices.Count) return;
            ApplyPerkInternal(PendingChestChoices[index].Id);
            PendingChestChoices.Clear();
            Outcome = DiveOutcome.Running;
        }

        public void PickAllChestPerksViaAd()
        {
            if (Outcome != DiveOutcome.WaitingChestPick) return;
            for (int i = 0; i < PendingChestChoices.Count; i++)
                ApplyPerkInternal(PendingChestChoices[i].Id);
            PendingChestChoices.Clear();
            Outcome = DiveOutcome.Running;
        }

        /// <summary>纯 IAA 痛点 #2：海底空运无人机清空负重并将鱼获提前安全送回船上！</summary>
        public int AirliftCargoViaAd()
        {
            int count = Bag.Count;
            if (count == 0) return 0;
            BankedByAirlift.AddRange(Bag);
            Bag.Clear();
            CargoKg = 0f;
            _overweightAlerted = false;
            AirliftCountThisDive++;
            FrameEvents.Add(new DiveEvent { Kind = "airlift", X = DiverX, Depth = DiverDepth, Label = $"空运回船 {count} 条鱼！", Value = count });
            return count;
        }

        /// <summary>纯 IAA 痛点 #1：濒死紧急救援无人机（回满氧气 + 5 秒无敌 + 100% 保住全部鱼获继续潜海！）</summary>
        public void RescueDroneReviveViaAd()
        {
            if (Outcome != DiveOutcome.NearDeathPrompt) return;
            Oxygen = MaxOxygen;
            InvulnTimer = 5.0f;
            RescueUsedThisDive = true;
            Outcome = DiveOutcome.Running;
            FrameEvents.Add(new DiveEvent { Kind = "rescue", X = DiverX, Depth = DiverDepth, Label = "救援满氧护盾！", Value = 100 });
        }

        /// <summary>放弃救援：只保留价值最高的 1 条鱼并返航（完全还原原版《潜水员戴夫》濒死机制！）。</summary>
        public void GiveUpRescueKeepOne()
        {
            if (Bag.Count > 1)
            {
                CaughtItem best = Bag[0];
                for (int i = 1; i < Bag.Count; i++)
                    if (Bag[i].EstPrice > best.EstPrice) best = Bag[i];
                Bag.Clear();
                Bag.Add(best);
                CargoKg = best.WeightKg;
            }
            Outcome = DiveOutcome.RescuedKeepOne;
        }

        public void SurfaceSafely()
        {
            Outcome = DiveOutcome.ReturnedSafely;
        }

        public List<CaughtItem> CollectAllSafeFish()
        {
            var all = new List<CaughtItem>(BankedByAirlift.Count + Bag.Count);
            all.AddRange(BankedByAirlift);
            all.AddRange(Bag);
            return all;
        }

        public int EstimateBagValue()
        {
            int sum = 0;
            for (int i = 0; i < Bag.Count; i++) sum += Bag[i].EstPrice;
            return sum;
        }

        public FishEntity FindFishById(int id)
        {
            for (int i = 0; i < Fishes.Count; i++)
                if (Fishes[i].InstanceId == id) return Fishes[i];
            return null;
        }

        public FishEntity FindActiveBoss()
        {
            for (int i = 0; i < Fishes.Count; i++)
                if (Fishes[i].Alive && Fishes[i].Def.IsBoss) return Fishes[i];
            return null;
        }
    }
}
