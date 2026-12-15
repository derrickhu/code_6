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

    public enum OceanPropKind
    {
        OxygenClam = 0,
        PerkChest = 1,
        WeaponCrate = 2,
        EscapePod = 3,
        IngredientBox = 4,
        AmmoBox = 5,
    }

    public sealed class CaughtItem
    {
        public string FishId;
        public int Stars; // 1 = 刀杀受损, 2 = 常规鱼叉, 3 = 鲜活网捕/催眠/完美拉扯(+肉份与溢价)
        public float WeightKg;
        public int EstPrice;
        public int MeatPortions = 1; // 三星鲜活捕捞可切出 2 份极品鱼肉！
    }

    public sealed class ReefObstacle
    {
        public int Id;
        public float X;
        public float Depth;
        public float HalfW;
        public float HalfH;
        public int Variant; // 0 = 横向珊瑚礁盘 (reef_obstacle_a), 1 = 竖向岩柱 (reef_obstacle_b)
    }

    public sealed class UpdraftZone
    {
        public int Id;
        public float X;
        public float DepthTop;
        public float DepthBottom;
        public float HalfW;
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
        public float TelegraphTimer;
        public float ChargeTimer;
        public float ChargeDirX;
        public float ChargeDirY;
        public float StunTimer;
        public float SleepTimer;     // >0 表示被麻醉枪催眠，靠近可三星鲜活收集！
        public float HitFlashTimer;
        public float SwimPhase;
        public bool Alive = true;
    }

    public sealed class OceanProp
    {
        public int InstanceId;
        public OceanPropKind Kind;
        public bool IsChest => Kind == OceanPropKind.PerkChest;
        public SecondaryWeaponKind GrantedWeapon;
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

    public sealed class SecondaryProjectile
    {
        public bool Active;
        public SecondaryWeaponKind Kind;
        public float X;
        public float Depth;
        public float DirX;
        public float DirY;
        public float TravelDist;
        public float MaxRange;
    }

    public sealed class DiveEvent
    {
        public string Kind; // "catch", "hit", "hurt", "oxygen", "chest", "weapon_crate", "knife_slash", "tranq_sleep", "net_burst", "shock_burst", "rock_clink", "escape_pod", "boss_alert", "overweight", "airlift", "rescue"
        public float X;
        public float Depth;
        public string Label;
        public int Value;
    }

    /// <summary>
    /// 纯 C# 确定性白天潜海核心仿真（三层蓝洞生态与深度潜猎战斗体系）：
    /// - 360° 按住拖曳自由瞄准（瞄准缓时 0.78x）+ 轻点智能锁鱼；
    /// - 近战潜水刀斩击（开箱/破袭/鲨鱼击退）+ 沉船战术武器箱（麻醉枪/钢网枪/雷电枪）+ 1~3星鱼获鲜活分级；
    /// - 实体珊瑚礁石滑动碰撞 + 海底上升气泡洋流 + 44m/92m/132m 紧急逃生舱 + 游回水面自然登船。
    /// </summary>
    public sealed class DiveSim
    {
        public const float WorldHalfWidth = 6.4f;
        public const float MinDepth = 2.0f;
        public const float MaxDepth = 148.0f;
        public const float DiverRadius = 0.48f;

        public DiveOutcome Outcome { get; private set; } = DiveOutcome.Running;
        public float DiverX { get; private set; }
        public float DiverDepth { get; private set; } = 7.5f;
        public float DiverSpeedNorm { get; private set; } // 0..1.6 用于驱动多帧踢水动画速率
        public bool DiverFacingRight { get; private set; } = true;
        public float AimDirX { get; private set; } = 1f;
        public float AimDirY { get; private set; } = 0f;
        public bool IsAiming { get; private set; }
        public float Oxygen { get; private set; }
        public float MaxOxygen { get; private set; }
        public float SafeDepth { get; private set; }
        public float MaxCargoKg { get; private set; }
        public float CargoKg { get; private set; }
        public float DashStamina { get; private set; } = 1f;
        public bool IsDashing { get; private set; }
        public bool InUpdraft { get; private set; }
        public bool PressureWarning { get; private set; }
        public bool Overweight => CargoKg > MaxCargoKg;
        public bool NearFullCargo => CargoKg >= MaxCargoKg * 0.90f;
        public bool NearSurface => DiverDepth <= 3.1f && (DiveElapsed > 2.5f || Bag.Count > 0);
        public bool IsFirstDayTutorial { get; private set; }
        public bool IsSafeReturnAvailable => NearSurface || NearEscapePod != null || (IsFirstDayTutorial && Bag.Count >= 3);
        public bool HasMovedEver { get; private set; }
        public bool HasFiredHarpoonEver { get; private set; }
        public FishEntity LockedTargetFish { get; private set; }
        public OceanProp NearEscapePod { get; private set; }

        // v2.0.0 主动狩猎心流：默认手动精准瞄射 + 极限闪避子弹时间 + 连捕连击 + 低氧/深水预警 + 空间雷达目标
        public bool AutoFireEnabled { get; set; } = false;
        public float AutoFireCharge01 { get; private set; }
        public float DodgeSlowMoTimer { get; private set; }
        public bool CounterCritReady { get; private set; }
        public int CatchStreak { get; private set; }
        public float CatchStreakTimer { get; private set; }
        public string VipWantedFishId { get; private set; } = "";
        public bool CaughtVipWantedThisDive { get; private set; }
        float _dodgeCooldown;
        float _evadeBoostTimer;
        DepthZone _deepestAnnouncedZone = DepthZone.Shallow;
        bool _lowO2Warned;
        bool _critO2Warned;
        bool _pressureWarned;

        public float InvulnTimer { get; private set; }
        public float DiveElapsed { get; private set; }
        public float HarpoonCooldown { get; private set; }
        public float KnifeCooldown { get; private set; }
        public float KnifeSwingTimer { get; private set; }
        public float SecondaryCooldown { get; private set; }
        public int BonusPearlGold { get; private set; }
        public int SeasoningsCollected { get; private set; }

        // 副武器背包（麻醉步枪 / 钢丝网枪 / 高压雷电枪）
        public SecondaryWeaponKind EquippedWeapon { get; private set; } = SecondaryWeaponKind.None;
        public int WeaponAmmo { get; private set; }

        // 大鱼拉扯角力机制
        public int StrugglingFishId { get; private set; } = -1;
        public float StruggleProgress { get; private set; }
        public float StruggleDecayRate { get; private set; } = 0.28f;

        // 肉鸽局内词条状态
        public bool HasLightning { get; private set; }
        public bool HasTwinBolt { get; private set; }
        public bool HasTurboFin { get; private set; }
        public bool HasSonarGold { get; private set; }
        public bool HasO2Boost { get; private set; }
        public bool HasIronShield { get; private set; }
        public readonly List<DivePerkDef> PendingChestChoices = new List<DivePerkDef>();

        public readonly List<ReefObstacle> Reefs = new List<ReefObstacle>();
        public readonly List<UpdraftZone> Updrafts = new List<UpdraftZone>();
        public readonly List<FishEntity> Fishes = new List<FishEntity>();
        public readonly List<OceanProp> Props = new List<OceanProp>();
        public readonly List<CaughtItem> Bag = new List<CaughtItem>();
        public readonly List<CaughtItem> BankedByAirlift = new List<CaughtItem>();
        public readonly HarpoonBolt MainBolt = new HarpoonBolt();
        public readonly HarpoonBolt SubBolt = new HarpoonBolt();
        public readonly SecondaryProjectile SecShot = new SecondaryProjectile();
        public readonly List<DiveEvent> FrameEvents = new List<DiveEvent>();

        readonly Random _rng;
        readonly int _baseHarpoonDmg;
        readonly int _baseKnifeDmg;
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
            _baseKnifeDmg = GameDefs.GetKnifeDamage(progress.HarpoonLevel);
            DiverX = 0f;
            DiverDepth = 7.5f;
            IsFirstDayTutorial = progress.Day == 1 && !progress.TutorialCompleted && progress.TutorialStep <= 1;
            AutoFireEnabled = progress.AutoAimFireEnabled;
            VipWantedFishId = GameDefs.GetVipWantedFishId(progress.Day, progress.SuitLevel);
            // 若已在 iDiver 手机武器工坊锻造装备了副武器，入水直接满弹携行！
            if (progress.EquippedLoadoutWeapon != SecondaryWeaponKind.None && progress.IsWeaponCrafted(progress.EquippedLoadoutWeapon))
            {
                EquippedWeapon = progress.EquippedLoadoutWeapon;
                WeaponAmmo = GameDefs.GetSecondaryWeaponMaxAmmo(EquippedWeapon);
            }
            SpawnWorld(progress.Day);
            LockedTargetFish = FindNearestAimTarget(6.6f);
            if (LockedTargetFish != null)
                SetAimDirection(LockedTargetFish.X - DiverX, LockedTargetFish.Depth - DiverDepth);
        }

        void SpawnWorld(int day)
        {
            Fishes.Clear();
            Props.Clear();
            Reefs.Clear();
            Updrafts.Clear();

            // 1. 有机实体珊瑚礁石障碍地形（避开 [0..13m] 首屏出生区，每层保留至少 6.5m 宽畅游通道）
            var reefSpecs = new (float x, float d, float hw, float hh, int v)[]
            {
                (-3.6f, 18.5f, 1.35f, 0.85f, 0),
                ( 3.5f, 29.0f, 1.40f, 0.90f, 0),
                (-3.3f, 47.0f, 1.15f, 1.25f, 1),
                ( 3.4f, 62.5f, 1.45f, 0.90f, 0),
                (-3.6f, 79.0f, 1.20f, 1.30f, 1),
                ( 3.5f, 96.5f, 1.45f, 0.95f, 0),
                (-3.5f, 113.0f, 1.25f, 1.25f, 1),
                ( 3.3f, 128.5f, 1.40f, 0.95f, 0),
                (-3.2f, 140.0f, 1.35f, 0.85f, 0),
            };
            for (int i = 0; i < reefSpecs.Length; i++)
            {
                var r = reefSpecs[i];
                float jitterX = (float)(_rng.NextDouble() * 0.6 - 0.3);
                Reefs.Add(new ReefObstacle
                {
                    Id = _nextEntityId++,
                    X = Math.Max(-WorldHalfWidth + r.hw + 0.3f, Math.Min(WorldHalfWidth - r.hw - 0.3f, r.x + jitterX)),
                    Depth = r.d,
                    HalfW = r.hw,
                    HalfH = r.hh,
                    Variant = r.v,
                });
            }

            // 2. 三处深海上升气泡洋流（助力上浮并微回氧气）
            Updrafts.Add(new UpdraftZone { Id = _nextEntityId++, X = 0.4f, DepthTop = 22f, DepthBottom = 38f, HalfW = 1.15f });
            Updrafts.Add(new UpdraftZone { Id = _nextEntityId++, X = -0.8f, DepthTop = 66f, DepthBottom = 86f, HalfW = 1.25f });
            Updrafts.Add(new UpdraftZone { Id = _nextEntityId++, X = 0.6f, DepthTop = 108f, DepthBottom = 130f, HalfW = 1.30f });

            // 3. 蓝洞三层鱼群生态（首日新档在主角正前方 2.1m 必刷 1 条温顺小丑鱼，入水 1 秒即进锁射心流！）
            if (IsFirstDayTutorial)
            {
                var introDef = GameDefs.FindFish("clownfish");
                Fishes.Add(new FishEntity
                {
                    InstanceId = _nextEntityId++,
                    Def = introDef,
                    X = 2.15f,
                    Depth = 7.4f,
                    HomeX = 2.15f,
                    HomeDepth = 7.4f,
                    Hp = introDef.MaxHp,
                    MaxHp = introDef.MaxHp,
                    FacingRight = false,
                    Vx = -0.65f,
                    SwimPhase = 0.5f,
                });
                SpawnFish("clownfish", 2, 6.2f, 10.0f);
            }
            SpawnFish("clownfish", 3, 5.2f, 12.5f);
            SpawnFish("snapper", 2, 6.2f, 13.8f);
            SpawnFish("clownfish", 4, 14f, 34f);
            SpawnFish("snapper", 4, 16f, 42f);
            SpawnFish("jellyfish", 3, 20f, 62f);

            // 中层珊瑚沉船与深海遗迹补密鱼群，彻底消除 4~6 秒空水赶路真空！
            SpawnFish("snapper", 3, 34f, 56f);
            SpawnFish("lionfish", 6, 40f, 84f);
            SpawnFish("tuna", 6, 44f, 96f);
            SpawnFish("eel", 5, 58f, 116f);

            SpawnFish("reefshark", 5, 74f, 136f);
            SpawnFish("tuna", 3, 86f, 126f);
            SpawnFish("eel", 3, 96f, 138f);
            SpawnFish("boss_shark", 1, 118f, 136f);

            // 4. 氧气贝壳
            float[] o2Depths = { 25f, 54f, 84f, 112f, 134f };
            for (int i = 0; i < o2Depths.Length; i++)
            {
                Props.Add(new OceanProp
                {
                    InstanceId = _nextEntityId++,
                    Kind = OceanPropKind.OxygenClam,
                    X = (i % 2 == 0 ? 1f : -1f) * (1.2f + (float)_rng.NextDouble() * 1.4f),
                    Depth = o2Depths[i],
                });
            }

            // 5. 发光沉船词条金箱（肉鸽 3 选 1；首个移至 28m 左侧礁台，避开出生区右下角按键遮挡与首潜前 3 条鱼教学）
            float[] chestDepths = { 28.0f, 68f, 112f };
            for (int i = 0; i < chestDepths.Length; i++)
            {
                Props.Add(new OceanProp
                {
                    InstanceId = _nextEntityId++,
                    Kind = OceanPropKind.PerkChest,
                    X = (i == 0 ? -2.6f : (i == 1 ? -1.4f : 1.9f)),
                    Depth = chestDepths[i],
                });
            }

            // 6. 战术副武器箱（麻醉步枪 / 钢丝网枪 / 高压雷电枪）
            var weaponSpawns = new (float x, float d, SecondaryWeaponKind w)[]
            {
                (-2.0f, 12.2f, SecondaryWeaponKind.NetGun),
                ( 1.8f, 52.0f, SecondaryWeaponKind.TranqRifle),
                (-1.6f, 100.0f, SecondaryWeaponKind.ShockHarpoon),
            };
            for (int i = 0; i < weaponSpawns.Length; i++)
            {
                Props.Add(new OceanProp
                {
                    InstanceId = _nextEntityId++,
                    Kind = OceanPropKind.WeaponCrate,
                    GrantedWeapon = weaponSpawns[i].w,
                    X = weaponSpawns[i].x,
                    Depth = weaponSpawns[i].d,
                });
            }

            // 7. 蓝洞三层紧急逃生舱浮标（44m / 92m / 132m）
            var podSpawns = new (float x, float d)[]
            {
                ( 1.9f, 44.0f),
                (-1.8f, 92.0f),
                ( 1.4f, 132.0f),
            };
            for (int i = 0; i < podSpawns.Length; i++)
            {
                Props.Add(new OceanProp
                {
                    InstanceId = _nextEntityId++,
                    Kind = OceanPropKind.EscapePod,
                    X = podSpawns[i].x,
                    Depth = podSpawns[i].d,
                });
            }

            // 8. 海底调味料沉箱（酱油/橄榄油/海盐，夜晚提升菜品营收 +12%/瓶！）
            var ingSpawns = new (float x, float d)[] { (-2.4f, 22.0f), (2.2f, 64.0f), (-2.1f, 108.0f) };
            for (int i = 0; i < ingSpawns.Length; i++)
            {
                Props.Add(new OceanProp
                {
                    InstanceId = _nextEntityId++,
                    Kind = OceanPropKind.IngredientBox,
                    X = ingSpawns[i].x,
                    Depth = ingSpawns[i].d,
                });
            }

            // 9. 防水弹药补给箱（补充副武器弹药 +3）
            var ammoSpawns = new (float x, float d)[] { (2.5f, 36.0f), (-2.3f, 78.0f), (2.2f, 118.0f) };
            for (int i = 0; i < ammoSpawns.Length; i++)
            {
                Props.Add(new OceanProp
                {
                    InstanceId = _nextEntityId++,
                    Kind = OceanPropKind.AmmoBox,
                    X = ammoSpawns[i].x,
                    Depth = ammoSpawns[i].d,
                });
            }
        }

        void SpawnFish(string id, int count, float minD, float maxD)
        {
            var def = GameDefs.FindFish(id);
            for (int i = 0; i < count; i++)
            {
                float x = (float)(_rng.NextDouble() * 2.0 - 1.0) * (WorldHalfWidth - 1.4f);
                float d = minD + (float)_rng.NextDouble() * (maxD - minD);
                // 避免鱼直接出生在礁石内部
                if (IsInsideAnyReef(x, d, def.VisualRadius + 0.25f)) x = 0f;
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

        bool IsInsideAnyReef(float x, float d, float pad)
        {
            for (int i = 0; i < Reefs.Count; i++)
            {
                var r = Reefs[i];
                if (Math.Abs(x - r.X) < r.HalfW + pad && Math.Abs(d - r.Depth) < r.HalfH + pad)
                    return true;
            }
            return false;
        }

        void ResolveReefCollision(ref float x, ref float d, float radius)
        {
            for (int i = 0; i < Reefs.Count; i++)
            {
                var r = Reefs[i];
                float closestX = Math.Max(r.X - r.HalfW, Math.Min(r.X + r.HalfW, x));
                float closestY = Math.Max(r.Depth - r.HalfH, Math.Min(r.Depth + r.HalfH, d));
                float dx = x - closestX;
                float dy = d - closestY;
                float distSq = dx * dx + dy * dy;
                if (distSq < radius * radius)
                {
                    if (distSq > 0.0001f)
                    {
                        float dist = (float)Math.Sqrt(distSq);
                        float push = radius - dist;
                        x += (dx / dist) * push;
                        d += (dy / dist) * push;
                    }
                    else
                    {
                        // 正中内部时沿最短轴推出
                        float penX = (r.HalfW + radius) - Math.Abs(x - r.X);
                        float penY = (r.HalfH + radius) - Math.Abs(d - r.Depth);
                        if (penX < penY) x += (x >= r.X ? 1f : -1f) * penX;
                        else d += (d >= r.Depth ? 1f : -1f) * penY;
                    }
                }
            }
        }

        public FishEntity FindNearestAimTarget(float maxRange = 6.2f)
        {
            FishEntity best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Fishes.Count; i++)
            {
                var f = Fishes[i];
                if (!f.Alive || f.SleepTimer > 0f) continue;
                float dx = f.X - DiverX;
                float dy = f.Depth - DiverDepth;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist > maxRange) continue;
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

        public void SetAiming(bool aiming, float? dirX = null, float? dirY = null)
        {
            IsAiming = aiming && Outcome == DiveOutcome.Running;
            if (IsAiming && dirX.HasValue && dirY.HasValue)
                SetAimDirection(dirX.Value, dirY.Value);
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
            IsAiming = false;
            if (Outcome != DiveOutcome.Running) return false;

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
            MainBolt.MaxRange = 5.6f;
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
                SubBolt.MaxRange = 5.1f;
                SubBolt.IsSubBolt = true;
            }

            HarpoonCooldown = 0.24f;
            HasFiredHarpoonEver = true;
            AutoFireCharge01 = 0f;
            return true;
        }

        /// <summary>单手滑屏松手即射（Archero 心流手感）：只要锁鱼环套住范围内鱼群，松开拇指 0 延迟自动射叉！</summary>
        public bool TryQuickReleaseAutoFire()
        {
            if (!AutoFireEnabled || Outcome != DiveOutcome.Running) return false;
            if (StrugglingFishId >= 0)
            {
                YankStrugglingFish();
                return true;
            }
            if (IsAiming || MainBolt.Active || HarpoonCooldown > 0f) return false;
            var target = LockedTargetFish ?? FindNearestAimTarget(5.8f);
            if (target == null || !target.Alive) return false;
            float dx = target.X - DiverX;
            float dy = target.Depth - DiverDepth;
            if (dx * dx + dy * dy > 5.8f * 5.8f) return false;
            bool ok = FireHarpoon(dx, dy);
            if (ok)
                FrameEvents.Add(new DiveEvent { Kind = "auto_fire", X = DiverX, Depth = DiverDepth, Label = "", Value = 0 });
            // 单手/双手点鱼即射：点击水域某点时自动轻度吸附附近 2.3m 活鱼并主动发射鱼叉！
            return ok;
        }

        public bool TryTapFireAtWorldPos(float worldX, float worldDepth)
        {
            if (Outcome != DiveOutcome.Running) return false;
            if (StrugglingFishId >= 0)
            {
                YankStrugglingFish();
                return true;
            }
            if (MainBolt.Active || HarpoonCooldown > 0f) return false;

            // 吸附点击点 2.35m 范围内的最近活鱼，保证触屏指哪打哪零误空！
            FishEntity best = null;
            float bestDistSq = 2.35f * 2.35f;
            for (int i = 0; i < Fishes.Count; i++)
            {
                var f = Fishes[i];
                if (!f.Alive || f.SleepTimer > 0f) continue;
                float fx = f.X - worldX;
                float fy = f.Depth - worldDepth;
                float dSq = fx * fx + fy * fy;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = f;
                }
            }
            float aimX = best != null ? (best.X - DiverX) : (worldX - DiverX);
            float aimY = best != null ? (best.Depth - DiverDepth) : (worldDepth - DiverDepth);
            if (aimX * aimX + aimY * aimY < 0.04f)
            {
                aimX = DiverFacingRight ? 1f : -1f;
                aimY = 0f;
            }
            return FireHarpoon(aimX, aimY);
        }

        /// <summary>近战潜水刀斩击：瞬间劈开附近武器箱/氧贝，击退冲锋鲨鱼并近战杀鱼（1~2星品质）！</summary>
        public bool SwingKnife()
        {
            if (Outcome != DiveOutcome.Running || KnifeCooldown > 0f) return false;
            KnifeCooldown = 0.34f;
            KnifeSwingTimer = 0.22f;

            float slashX = DiverX + (DiverFacingRight ? 1.05f : -1.05f);
            float slashD = DiverDepth;
            FrameEvents.Add(new DiveEvent { Kind = "knife_slash", X = slashX, Depth = slashD, Label = "", Value = _baseKnifeDmg });

            // 1. 劈开近处武器箱/氧气贝
            for (int i = 0; i < Props.Count; i++)
            {
                var p = Props[i];
                if (p.Collected || p.Kind == OceanPropKind.EscapePod) continue;
                float dx = p.X - slashX;
                float dy = p.Depth - slashD;
                if (dx * dx + dy * dy <= 1.85f * 1.85f)
                    CollectProp(p);
            }

            // 2. 斩击前方弧形范围内鱼群
            for (int i = 0; i < Fishes.Count; i++)
            {
                var f = Fishes[i];
                if (!f.Alive) continue;
                float dx = f.X - slashX;
                float dy = f.Depth - slashD;
                float hitR = f.Def.VisualRadius + 1.35f;
                if (dx * dx + dy * dy <= hitR * hitR)
                {
                    int dmg = _baseKnifeDmg;
                    bool crit = CounterCritReady;
                    if (crit) { dmg *= 2; CounterCritReady = false; }
                    f.Hp -= dmg;
                    f.HitFlashTimer = 0.16f;
                    f.ChargeTimer = 0f;
                    f.TelegraphTimer = 0f;
                    // 刀击强力击退
                    float kDir = f.X >= DiverX ? 1f : -1f;
                    f.X = Math.Max(-WorldHalfWidth + 0.6f, Math.Min(WorldHalfWidth - 0.6f, f.X + kDir * 1.15f));
                    f.StunTimer = Math.Max(f.StunTimer, 0.35f);
                    FrameEvents.Add(new DiveEvent { Kind = "hit", X = f.X, Depth = f.Depth, Label = crit ? ("反杀暴击 -" + dmg + "!") : ("斩 -" + dmg), Value = dmg });

                    if (f.Hp <= 0)
                    {
                        // 刀杀快速解围，但星级降为 1~2 星（近战解围与鲜活品控取舍）
                        int stars = HasSonarGold ? 3 : (f.Def.WeightKg <= 2.5f ? 2 : 1);
                        CompleteCatchWithStars(f, stars, meatPortions: 1);
                    }
                }
            }
            return true;
        }

        /// <summary>发射战术副武器（麻醉步枪 / 钢丝网枪 / 高压雷电枪）！</summary>
        public bool FireSecondaryWeapon(float? explicitDirX = null, float? explicitDirY = null)
        {
            if (Outcome != DiveOutcome.Running) return false;
            if (EquippedWeapon == SecondaryWeaponKind.None || WeaponAmmo <= 0) return false;
            if (SecondaryCooldown > 0f || SecShot.Active) return false;

            if (explicitDirX.HasValue && explicitDirY.HasValue)
                SetAimDirection(explicitDirX.Value, explicitDirY.Value);
            else
            {
                var t = FindNearestAimTarget(7.0f);
                if (t != null) SetAimDirection(t.X - DiverX, t.Depth - DiverDepth);
            }

            WeaponAmmo--;
            SecondaryCooldown = 0.42f;
            SecShot.Active = true;
            SecShot.Kind = EquippedWeapon;
            SecShot.X = DiverX;
            SecShot.Depth = DiverDepth;
            SecShot.DirX = AimDirX;
            SecShot.DirY = AimDirY;
            SecShot.TravelDist = 0f;
            SecShot.MaxRange = EquippedWeapon == SecondaryWeaponKind.NetGun ? 4.6f : 7.2f;
            return true;
        }

        public bool ActivateNearestEscapePod()
        {
            if (Outcome != DiveOutcome.Running || NearEscapePod == null) return false;
            FrameEvents.Add(new DiveEvent
            {
                Kind = "escape_pod",
                X = NearEscapePod.X,
                Depth = NearEscapePod.Depth,
                Label = "逃生舱急速上浮！",
                Value = Bag.Count
            });
            Outcome = DiveOutcome.ReturnedSafely;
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
                CompleteCatchWithStars(f, 3, meatPortions: f.Def.WeightKg >= 4.5f ? 2 : 1);
                StrugglingFishId = -1;
                MainBolt.Active = false;
            }
        }

        public void Step(float dt, float moveX, float moveY, bool dashHeld)
        {
            FrameEvents.Clear();
            if (Outcome != DiveOutcome.Running) return;

            dt = Math.Min(0.05f, Math.Max(0f, dt));
            if (DodgeSlowMoTimer > 0f) DodgeSlowMoTimer = Math.Max(0f, DodgeSlowMoTimer - dt);
            if (_dodgeCooldown > 0f) _dodgeCooldown = Math.Max(0f, _dodgeCooldown - dt);
            if (_evadeBoostTimer > 0f) _evadeBoostTimer = Math.Max(0f, _evadeBoostTimer - dt);
            if (CatchStreakTimer > 0f)
            {
                CatchStreakTimer = Math.Max(0f, CatchStreakTimer - dt);
                if (CatchStreakTimer <= 0f) CatchStreak = 0;
            }

            // 极限闪避子弹时间 (0.45x) / 瞄准缓时 (0.78x)
            float simDt = DodgeSlowMoTimer > 0f ? dt * 0.45f : (IsAiming ? dt * 0.78f : dt);
            DiveElapsed += simDt;
            if (InvulnTimer > 0f) InvulnTimer = Math.Max(0f, InvulnTimer - simDt);
            if (HarpoonCooldown > 0f) HarpoonCooldown = Math.Max(0f, HarpoonCooldown - simDt);
            if (KnifeCooldown > 0f) KnifeCooldown = Math.Max(0f, KnifeCooldown - simDt);
            if (KnifeSwingTimer > 0f) KnifeSwingTimer = Math.Max(0f, KnifeSwingTimer - simDt);
            if (SecondaryCooldown > 0f) SecondaryCooldown = Math.Max(0f, SecondaryCooldown - simDt);

            // 1. 游动、冲刺、洋流浮力与实体珊瑚礁石滑动碰撞
            float moveMag = (float)Math.Sqrt(moveX * moveX + moveY * moveY);
            if (moveMag > 1f) { moveX /= moveMag; moveY /= moveMag; }
            if (moveMag > 0.15f) HasMovedEver = true;

            IsDashing = dashHeld && moveMag > 0.15f && DashStamina > 0.06f && !IsAiming;
            if (IsDashing)
                DashStamina = Math.Max(0f, DashStamina - simDt * 0.48f);
            else
                DashStamina = Math.Min(1f, DashStamina + simDt * (HasTurboFin ? 0.55f : 0.28f));

            float baseSpeed = 4.5f * (HasTurboFin ? 1.30f : 1f);
            if (CatchStreak >= 3 && CatchStreakTimer > 0f) baseSpeed *= 1.12f;
            if (Overweight) baseSpeed *= 0.64f;
            if (IsDashing) baseSpeed *= 1.58f;
            else if (_evadeBoostTimer > 0f) baseSpeed *= 1.45f;
            if (IsAiming) baseSpeed *= 0.45f;
            if (StrugglingFishId >= 0) baseSpeed *= 0.35f;

            // 检测是否处于海底上升洋流中
            InUpdraft = false;
            float updraftLift = 0f;
            for (int i = 0; i < Updrafts.Count; i++)
            {
                var u = Updrafts[i];
                if (Math.Abs(DiverX - u.X) <= u.HalfW && DiverDepth >= u.DepthTop && DiverDepth <= u.DepthBottom)
                {
                    InUpdraft = true;
                    updraftLift = -3.2f; // 向上托举（深度减小）
                    Oxygen = Math.Min(MaxOxygen, Oxygen + 3.2f * simDt);
                    break;
                }
            }

            float nextX = DiverX + moveX * baseSpeed * simDt;
            float nextD = DiverDepth + (moveY * baseSpeed + updraftLift) * simDt;
            ResolveReefCollision(ref nextX, ref nextD, DiverRadius);
            DiverX = Math.Max(-WorldHalfWidth, Math.Min(WorldHalfWidth, nextX));
            DiverDepth = Math.Max(MinDepth, Math.Min(MaxDepth, nextD));
            DiverSpeedNorm = moveMag * (IsDashing ? 1.55f : 1f);

            if (!IsAiming && Math.Abs(moveX) > 0.12f && StrugglingFishId < 0)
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

            // 2. 氧气消耗（深水压强加倍消耗 + 冲刺微增 + 分级清晰警报，彻底杜绝无声突然暴毙！）
            PressureWarning = DiverDepth > SafeDepth;
            if (PressureWarning && !_pressureWarned)
            {
                _pressureWarned = true;
                FrameEvents.Add(new DiveEvent
                {
                    Kind = "pressure_warn",
                    X = DiverX,
                    Depth = DiverDepth,
                    Label = $"超过安全水深 {SafeDepth:F0}m！耗氧加倍，小心深水！",
                    Value = (int)SafeDepth,
                });
            }
            else if (!PressureWarning && DiverDepth < SafeDepth - 3f)
            {
                _pressureWarned = false;
            }

            float o2Drain = 1.48f;
            if (DiverDepth > 40f) o2Drain += 0.32f;
            if (DiverDepth > 90f) o2Drain += 0.50f;
            if (PressureWarning) o2Drain *= 1.75f;
            if (IsDashing) o2Drain += 0.85f;
            if (HasO2Boost) o2Drain *= 0.75f;

            Oxygen = Math.Max(0f, Oxygen - o2Drain * simDt);
            float o2Pct = Oxygen / Math.Max(1f, MaxOxygen);
            if (o2Pct <= 0.30f && !_lowO2Warned)
            {
                _lowO2Warned = true;
                FrameEvents.Add(new DiveEvent { Kind = "low_o2", X = DiverX, Depth = DiverDepth, Label = "氧气低于 30%！沿指针找氧气贝或准备上浮！", Value = 30 });
            }
            else if (o2Pct <= 0.16f && !_critO2Warned)
            {
                _critO2Warned = true;
                FrameEvents.Add(new DiveEvent { Kind = "low_o2", X = DiverX, Depth = DiverDepth, Label = "氧气告急！立刻上浮保住渔获！", Value = 16 });
            }
            else if (o2Pct >= 0.45f)
            {
                _lowO2Warned = false;
                _critO2Warned = false;
            }

            if (Oxygen <= 0f)
            {
                StrugglingFishId = -1;
                MainBolt.Active = false;
                SubBolt.Active = false;
                SecShot.Active = false;
                Outcome = DiveOutcome.NearDeathPrompt;
                return;
            }

            // 3. 更新鱼叉与副武器弹道
            UpdateBolt(MainBolt, simDt);
            UpdateBolt(SubBolt, simDt);
            UpdateSecondaryProjectile(simDt);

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
                    StruggleProgress -= StruggleDecayRate * simDt;
                    sf.X += (DiverX - sf.X) * simDt * 1.4f;
                    sf.Depth += (DiverDepth - sf.Depth) * simDt * 1.4f;
                    if (StruggleProgress <= 0f)
                    {
                        StrugglingFishId = -1;
                        MainBolt.Active = false;
                        sf.Vx = (sf.X >= DiverX ? 1f : -1f) * sf.Def.Speed * 1.4f;
                        FrameEvents.Add(new DiveEvent { Kind = "hit", X = sf.X, Depth = sf.Depth, Label = "挣脱了!", Value = 0 });
                    }
                }
            }

            // 5. 更新海洋鱼类 AI & 催眠活捉判定
            UpdateFishes(simDt);

            // 6. 互动海底道具（氧贝 / 词条金箱 / 战术武器箱 / 紧急逃生舱接近检测）
            UpdateProps();

            // 7. 实时刷新智能锁鱼目标（供潜海画面渲染脉冲锁定准星环，并与非手动瞄准射线完全对齐！）
            LockedTargetFish = FindNearestAimTarget(6.6f);
            if (!IsAiming && !MainBolt.Active && StrugglingFishId < 0 && LockedTargetFish != null)
                SetAimDirection(LockedTargetFish.X - DiverX, LockedTargetFish.Depth - DiverDepth);

            // 8. 鲨鱼/掠食者极限闪避判定：冲刺 OR 单手摇杆横向急甩脱离红线扑咬轨 → 触发 0.65s 子弹时间 + 2× 反杀暴击！
            if (DodgeSlowMoTimer <= 0f && _dodgeCooldown <= 0f && (IsDashing || moveMag >= 0.72f))
            {
                for (int i = 0; i < Fishes.Count; i++)
                {
                    var f = Fishes[i];
                    if (!f.Alive || !f.Def.Aggressive) continue;
                    if (f.TelegraphTimer <= 0f && f.ChargeTimer <= 0f) continue;
                    float dx = f.X - DiverX;
                    float dy = f.Depth - DiverDepth;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist <= f.Def.VisualRadius + 2.75f && dist > f.Def.VisualRadius + 0.50f)
                    {
                        float cdx = f.ChargeDirX;
                        float cdy = f.ChargeDirY;
                        if (Math.Abs(cdx) < 0.01f && Math.Abs(cdy) < 0.01f)
                        {
                            float dLen = Math.Max(0.1f, dist);
                            cdx = -dx / dLen;
                            cdy = -dy / dLen;
                        }
                        float crossPerp = Math.Abs(moveX * cdy - moveY * cdx);
                        bool sharpSingleHandEvade = !IsDashing && moveMag >= 0.72f && crossPerp >= 0.55f;
                        if (!IsDashing && !sharpSingleHandEvade) continue;

                        DodgeSlowMoTimer = 0.65f;
                        _dodgeCooldown = 3.2f;
                        if (sharpSingleHandEvade) _evadeBoostTimer = 0.22f;
                        CounterCritReady = true;
                        InvulnTimer = Math.Max(InvulnTimer, 0.55f);
                        FrameEvents.Add(new DiveEvent
                        {
                            Kind = "perfect_dodge",
                            X = DiverX,
                            Depth = DiverDepth,
                            Label = "极限闪避！下击 2× 暴击！",
                            Value = 2,
                        });
                        break;
                    }
                }
            }

            // 9. 单手自动锁射蓄力（游近自动锁射 / 停顿瞬间锁射，单指零门槛进入心流！）
            if (AutoFireEnabled && !IsAiming && !MainBolt.Active && HarpoonCooldown <= 0f && StrugglingFishId < 0 && LockedTargetFish != null && LockedTargetFish.Alive)
            {
                float tdx = LockedTargetFish.X - DiverX;
                float tdy = LockedTargetFish.Depth - DiverDepth;
                float tDist = (float)Math.Sqrt(tdx * tdx + tdy * tdy);
                if (moveMag < 0.12f && tDist <= 5.6f && (HasMovedEver || DiveElapsed > 0.72f))
                {
                    AutoFireCharge01 = Math.Min(1f, AutoFireCharge01 + dt / 0.24f);
                }
                else if (tDist <= 3.7f)
                {
                    AutoFireCharge01 = Math.Min(1f, AutoFireCharge01 + dt / 0.38f);
                }
                else
                {
                    AutoFireCharge01 = Math.Max(0f, AutoFireCharge01 - dt * 2.5f);
                }

                if (AutoFireCharge01 >= 1f)
                {
                    AutoFireCharge01 = 0f;
                    if (FireHarpoon(tdx, tdy))
                        FrameEvents.Add(new DiveEvent { Kind = "auto_fire", X = DiverX, Depth = DiverDepth, Label = "", Value = 0 });
                }
            }
            else
            {
                AutoFireCharge01 = Math.Max(0f, AutoFireCharge01 - dt * 3.0f);
            }

            // 10. 三层海底地貌跨层奇观抵达播报（40m 珊瑚沉船层 / 90m 深海荧光遗迹）
            var curZone = GameDefs.GetDepthZone(DiverDepth);
            if (curZone > _deepestAnnouncedZone)
            {
                _deepestAnnouncedZone = curZone;
                string zMsg = curZone == DepthZone.MidReef
                    ? "抵达【珊瑚沉船层 40m】· 蓝鳍金枪鱼与电鳗出没！"
                    : "抵达【深海荧光遗迹 90m】· 巨齿白鲨领地！";
                FrameEvents.Add(new DiveEvent { Kind = "zone_enter", X = DiverX, Depth = DiverDepth, Label = zMsg, Value = (int)curZone });
            }
        }

        void UpdateBolt(HarpoonBolt b, float dt)
        {
            if (!b.Active) return;
            float boltSpeed = b.Returning ? 15.0f : 16.5f;

            if (!b.Returning)
            {
                b.X += b.DirX * boltSpeed * dt;
                b.Depth += b.DirY * boltSpeed * dt;
                b.TravelDist += boltSpeed * dt;

                // 鱼叉撞击实体珊瑚礁石弹回并迸发火花！
                if (IsInsideAnyReef(b.X, b.Depth, 0.12f))
                {
                    b.Returning = true;
                    FrameEvents.Add(new DiveEvent { Kind = "rock_clink", X = b.X, Depth = b.Depth, Label = "铛!", Value = 0 });
                    return;
                }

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
                    b.Active = false;
                else
                {
                    b.X += (dx / dist) * boltSpeed * dt;
                    b.Depth += (dy / dist) * boltSpeed * dt;
                }
            }
        }

        void UpdateSecondaryProjectile(float dt)
        {
            if (!SecShot.Active) return;
            float spd = SecShot.Kind == SecondaryWeaponKind.NetGun ? 12.5f : 18.0f;
            SecShot.X += SecShot.DirX * spd * dt;
            SecShot.Depth += SecShot.DirY * spd * dt;
            SecShot.TravelDist += spd * dt;

            bool hitReef = IsInsideAnyReef(SecShot.X, SecShot.Depth, 0.12f);
            bool hitBoundary = SecShot.TravelDist >= SecShot.MaxRange || Math.Abs(SecShot.X) > WorldHalfWidth || SecShot.Depth < 1.5f || SecShot.Depth > MaxDepth;

            if (SecShot.Kind == SecondaryWeaponKind.NetGun)
            {
                bool hitAnyFish = false;
                for (int i = 0; i < Fishes.Count; i++)
                {
                    var f = Fishes[i];
                    if (!f.Alive) continue;
                    float dx = f.X - SecShot.X;
                    float dy = f.Depth - SecShot.Depth;
                    if (dx * dx + dy * dy <= (f.Def.VisualRadius + 0.6f) * (f.Def.VisualRadius + 0.6f))
                    {
                        hitAnyFish = true;
                        break;
                    }
                }
                if (hitAnyFish || hitReef || hitBoundary)
                {
                    // 展开钢丝鱼网 AoE 捕捞（最多 3 条中小鱼直接 ★★★ 鲜活入箱！）
                    int caught = 0;
                    for (int i = 0; i < Fishes.Count && caught < 3; i++)
                    {
                        var f = Fishes[i];
                        if (!f.Alive || f.Def.IsBoss) continue;
                        float dx = f.X - SecShot.X;
                        float dy = f.Depth - SecShot.Depth;
                        if (dx * dx + dy * dy <= 2.65f * 2.65f)
                        {
                            if (f.Def.WeightKg <= 6.0f)
                            {
                                CompleteCatchWithStars(f, 3, meatPortions: 2);
                                caught++;
                            }
                            else
                            {
                                f.StunTimer = Math.Max(f.StunTimer, 2.0f);
                                FrameEvents.Add(new DiveEvent { Kind = "hit", X = f.X, Depth = f.Depth, Label = "网缚减速!", Value = 0 });
                            }
                        }
                    }
                    FrameEvents.Add(new DiveEvent { Kind = "net_burst", X = SecShot.X, Depth = SecShot.Depth, Label = caught > 0 ? $"钢网三星活捉 x{caught}!" : "撒网展开!", Value = caught });
                    SecShot.Active = false;
                }
                return;
            }

            if (hitReef || hitBoundary)
            {
                SecShot.Active = false;
                return;
            }

            for (int i = 0; i < Fishes.Count; i++)
            {
                var f = Fishes[i];
                if (!f.Alive) continue;
                float dx = f.X - SecShot.X;
                float dy = f.Depth - SecShot.Depth;
                float r = f.Def.VisualRadius + 0.40f;
                if (dx * dx + dy * dy <= r * r)
                {
                    if (SecShot.Kind == SecondaryWeaponKind.TranqRifle)
                    {
                        if (!f.Def.IsBoss)
                        {
                            f.SleepTimer = 5.5f;
                            f.ChargeTimer = 0f;
                            f.TelegraphTimer = 0f;
                            FrameEvents.Add(new DiveEvent { Kind = "tranq_sleep", X = f.X, Depth = f.Depth, Label = "ZzZ 催眠成功!靠近活捉", Value = 0 });
                        }
                        else
                        {
                            int dmg = _baseHarpoonDmg + 24;
                            f.Hp -= dmg;
                            f.StunTimer = 1.6f;
                            FrameEvents.Add(new DiveEvent { Kind = "tranq_sleep", X = f.X, Depth = f.Depth, Label = $"麻醉麻痹 -{dmg}", Value = dmg });
                            if (f.Hp <= 0) CompleteCatchWithStars(f, 3, meatPortions: 2);
                        }
                    }
                    else if (SecShot.Kind == SecondaryWeaponKind.ShockHarpoon)
                    {
                        int dmg = (int)Math.Round(_baseHarpoonDmg * 2.15f) + 22;
                        f.Hp -= dmg;
                        f.StunTimer = 1.5f;
                        f.HitFlashTimer = 0.22f;
                        FrameEvents.Add(new DiveEvent { Kind = "shock_burst", X = f.X, Depth = f.Depth, Label = $"高压雷击 -{dmg}!", Value = dmg });
                        // 连锁电弧击伤 3.0m 内其它鱼
                        for (int j = 0; j < Fishes.Count; j++)
                        {
                            var o = Fishes[j];
                            if (!o.Alive || o == f) continue;
                            float odx = o.X - f.X;
                            float ody = o.Depth - f.Depth;
                            if (odx * odx + ody * ody <= 3.0f * 3.0f)
                            {
                                int arcDmg = dmg / 2;
                                o.Hp -= arcDmg;
                                o.StunTimer = 1.0f;
                                o.HitFlashTimer = 0.16f;
                                if (o.Hp <= 0) CompleteCatchWithStars(o, 3, meatPortions: 1);
                            }
                        }
                        if (f.Hp <= 0) CompleteCatchWithStars(f, 3, meatPortions: f.Def.WeightKg >= 4.5f ? 2 : 1);
                    }
                    SecShot.Active = false;
                    return;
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
            bool crit = CounterCritReady && !b.IsSubBolt;
            if (crit)
            {
                dmg = (int)Math.Round(dmg * 2.0f);
                CounterCritReady = false;
            }

            f.Hp -= dmg;
            f.HitFlashTimer = 0.16f;
            if (f.Hp > 0 || crit)
                FrameEvents.Add(new DiveEvent { Kind = "hit", X = f.X, Depth = f.Depth, Label = crit ? ("反杀暴击 -" + dmg + "!") : ("-" + dmg), Value = dmg });

            if (f.Hp <= 0)
            {
                if (!b.IsSubBolt && f.Def.WeightKg >= 3.2f && StrugglingFishId < 0)
                {
                    f.Hp = 1;
                    StrugglingFishId = f.InstanceId;
                    StruggleProgress = 0.36f;
                    StruggleDecayRate = f.Def.IsBoss ? 0.34f : 0.24f;
                    b.Returning = false;
                    return;
                }
                int stars = (f.Def.WeightKg < 4.5f || HasSonarGold) ? 3 : 2;
                CompleteCatchWithStars(f, stars, meatPortions: stars == 3 && f.Def.WeightKg >= 2.5f ? 2 : 1);
                b.Returning = true;
            }
            else
            {
                if (f.Def.Aggressive)
                    f.TelegraphTimer = Math.Max(f.TelegraphTimer, 0.50f);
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

        void CompleteCatchWithStars(FishEntity f, int stars, int meatPortions)
        {
            if (!f.Alive) return;
            f.Alive = false;
            stars = HasSonarGold ? 3 : Math.Max(1, Math.Min(3, stars));
            float mult = stars == 3 ? 1.35f : (stars == 2 ? 1.0f : 0.80f);
            int estPrice = (int)Math.Round(f.Def.BasePrice * mult);
            Bag.Add(new CaughtItem
            {
                FishId = f.Def.Id,
                Stars = stars,
                WeightKg = f.Def.WeightKg,
                EstPrice = estPrice,
                MeatPortions = Math.Max(1, meatPortions),
            });
            CargoKg += f.Def.WeightKg;
            CatchStreak = CatchStreakTimer > 0f ? CatchStreak + 1 : 1;
            CatchStreakTimer = 8.5f;
            if (CatchStreak >= 3) BonusPearlGold += Math.Min(35, CatchStreak * 5);
            if (HasSonarGold) BonusPearlGold += Math.Max(15, f.Def.BasePrice / 3);
            if (!string.IsNullOrEmpty(VipWantedFishId) && f.Def.Id == VipWantedFishId)
                CaughtVipWantedThisDive = true;

            string starText = stars == 3 ? "★★★" : (stars == 2 ? "★★" : "★");
            string portionSuffix = meatPortions > 1 ? $" x{meatPortions}份" : "";
            string streakSuffix = CatchStreak >= 2 ? $" · {CatchStreak}连捕!" : "";
            FrameEvents.Add(new DiveEvent
            {
                Kind = "catch",
                X = f.X,
                Depth = f.Depth,
                Label = $"{f.Def.Name} {starText}{portionSuffix}{streakSuffix}",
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

                float dx = DiverX - f.X;
                float dy = DiverDepth - f.Depth;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);

                // 被麻醉催眠的鱼静静漂浮，游过去直接三星鲜活活捉（2 份极品鱼肉！）
                if (f.SleepTimer > 0f)
                {
                    f.SleepTimer = Math.Max(0f, f.SleepTimer - dt);
                    f.Depth = Math.Max(f.Def.MinDepth, f.Depth - 0.12f * dt);
                    if (dist <= f.Def.VisualRadius + 1.15f)
                        CompleteCatchWithStars(f, 3, meatPortions: 2);
                    continue;
                }

                if (f.StunTimer > 0f)
                {
                    f.StunTimer = Math.Max(0f, f.StunTimer - dt);
                    continue;
                }
                if (f.InstanceId == StrugglingFishId) continue;

                if (f.Def.IsBoss && !_bossAnnounced && dist < 16f)
                {
                    _bossAnnounced = true;
                    FrameEvents.Add(new DiveEvent { Kind = "boss_alert", X = f.X, Depth = f.Depth, Label = "巨齿白鲨·铁颚 逼近！", Value = f.MaxHp });
                }

                if (f.Def.Aggressive)
                {
                    if (f.TelegraphTimer > 0f)
                    {
                        f.TelegraphTimer -= dt;
                        f.FacingRight = dx >= 0f;
                        // 预警前半段跟踪方向，后半段锁定红线冲刺轨道方便玩家极限闪避！
                        if (f.TelegraphTimer > 0.26f)
                        {
                            float len = Math.Max(0.1f, dist);
                            f.ChargeDirX = dx / len;
                            f.ChargeDirY = dy / len;
                        }
                        if (f.TelegraphTimer <= 0f)
                        {
                            if (Math.Abs(f.ChargeDirX) < 0.01f && Math.Abs(f.ChargeDirY) < 0.01f)
                            {
                                float len = Math.Max(0.1f, dist);
                                f.ChargeDirX = dx / len;
                                f.ChargeDirY = dy / len;
                            }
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
                            float len = Math.Max(0.1f, dist);
                            f.ChargeDirX = dx / len;
                            f.ChargeDirY = dy / len;
                        }
                        else
                            CruiseFish(f, dt);
                    }

                    float hitDist = f.Def.VisualRadius + 0.55f;
                    if (dist < hitDist && InvulnTimer <= 0f)
                    {
                        float dmgO2 = f.Def.IsBoss ? 28f : (f.Def.Id == "reefshark" ? 20f : 13f);
                        if (HasIronShield) dmgO2 *= 0.5f;
                        Oxygen = Math.Max(0f, Oxygen - dmgO2);
                        InvulnTimer = 2.0f;
                        f.ChargeTimer = 0f;
                        float kb = Math.Max(0.1f, dist);
                        float nx = DiverX + (dx / kb) * 1.65f;
                        float nd = DiverDepth + (dy / kb) * 1.25f;
                        ResolveReefCollision(ref nx, ref nd, DiverRadius);
                        DiverX = Math.Max(-WorldHalfWidth, Math.Min(WorldHalfWidth, nx));
                        DiverDepth = Math.Max(MinDepth, Math.Min(MaxDepth, nd));
                        FrameEvents.Add(new DiveEvent { Kind = "hurt", X = DiverX, Depth = DiverDepth, Label = $"受袭 -{dmgO2:F0} 氧气!", Value = (int)dmgO2 });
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

                // 鱼群同样绕开实体礁石
                float fx = f.X, fd = f.Depth;
                ResolveReefCollision(ref fx, ref fd, f.Def.VisualRadius * 0.7f);
                if (Math.Abs(fx - f.X) > 0.02f) { f.Vx = -f.Vx; f.FacingRight = f.Vx > 0f; }
                f.X = fx;
                f.Depth = fd;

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
            NearEscapePod = null;
            for (int i = 0; i < Props.Count; i++)
            {
                var p = Props[i];
                if (p.Collected) continue;
                float dx = p.X - DiverX;
                float dy = p.Depth - DiverDepth;
                float dSq = dx * dx + dy * dy;

                if (p.Kind == OceanPropKind.EscapePod)
                {
                    if (dSq <= 2.35f * 2.35f)
                        NearEscapePod = p;
                    continue;
                }

                if (dSq <= 1.45f * 1.45f)
                {
                    CollectProp(p);
                    if (Outcome == DiveOutcome.WaitingChestPick) return;
                }
            }
        }

        void CollectProp(OceanProp p)
        {
            if (p.Collected) return;
            p.Collected = true;
            if (p.Kind == OceanPropKind.OxygenClam)
            {
                float gain = MaxOxygen * 0.45f;
                Oxygen = Math.Min(MaxOxygen, Oxygen + gain);
                FrameEvents.Add(new DiveEvent { Kind = "oxygen", X = p.X, Depth = p.Depth, Label = $"+{gain:F0} O2", Value = (int)gain });
            }
            else if (p.Kind == OceanPropKind.WeaponCrate)
            {
                EquippedWeapon = p.GrantedWeapon == SecondaryWeaponKind.None ? SecondaryWeaponKind.NetGun : p.GrantedWeapon;
                WeaponAmmo = GameDefs.GetSecondaryWeaponMaxAmmo(EquippedWeapon);
                FrameEvents.Add(new DiveEvent
                {
                    Kind = "weapon_crate",
                    X = p.X,
                    Depth = p.Depth,
                    Label = $"拾取 {GameDefs.GetSecondaryWeaponName(EquippedWeapon)} x{WeaponAmmo}!",
                    Value = WeaponAmmo,
                });
            }
            else if (p.Kind == OceanPropKind.IngredientBox)
            {
                SeasoningsCollected++;
                FrameEvents.Add(new DiveEvent
                {
                    Kind = "ingredient",
                    X = p.X,
                    Depth = p.Depth,
                    Label = "秘制调味料 +1（今晚菜价+12%）",
                    Value = 1,
                });
            }
            else if (p.Kind == OceanPropKind.AmmoBox)
            {
                if (EquippedWeapon == SecondaryWeaponKind.None)
                    EquippedWeapon = SecondaryWeaponKind.NetGun;
                WeaponAmmo = Math.Min(GameDefs.GetSecondaryWeaponMaxAmmo(EquippedWeapon) + 3, WeaponAmmo + 3);
                FrameEvents.Add(new DiveEvent
                {
                    Kind = "ammo",
                    X = p.X,
                    Depth = p.Depth,
                    Label = $"副武弹药 +3（剩余 {WeaponAmmo}）",
                    Value = 3,
                });
            }
            else if (p.Kind == OceanPropKind.PerkChest)
            {
                BuildChestChoices();
                Outcome = DiveOutcome.WaitingChestPick;
                FrameEvents.Add(new DiveEvent { Kind = "chest", X = p.X, Depth = p.Depth, Label = "沉船神兵箱!", Value = 0 });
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

        public void RescueDroneReviveViaAd()
        {
            if (Outcome != DiveOutcome.NearDeathPrompt) return;
            Oxygen = MaxOxygen;
            InvulnTimer = 5.0f;
            RescueUsedThisDive = true;
            Outcome = DiveOutcome.Running;
            FrameEvents.Add(new DiveEvent { Kind = "rescue", X = DiverX, Depth = DiverDepth, Label = "救援满氧护盾！", Value = 100 });
        }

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

        public void SurfaceSafely() => Outcome = DiveOutcome.ReturnedSafely;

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

        /// <summary>
        /// 空间雷达目标指引：每时每刻告诉玩家“下一个最值得拼的目标在哪、值多少钱，或者该去哪救命撤退”！
        /// </summary>
        public bool FindRadarTarget(out string label, out float tx, out float td, out bool isUrgentSave, out bool isTreasure)
        {
            label = "";
            tx = DiverX;
            td = MinDepth;
            isUrgentSave = false;
            isTreasure = false;

            float o2Pct = Oxygen / Math.Max(1f, MaxOxygen);
            // 1. 低氧保命优先级最高：先指最近氧贝（20m内），否则指最近逃生舱或水面！
            if (o2Pct <= 0.32f)
            {
                isUrgentSave = true;
                OceanProp bestSave = null;
                float bestDist = float.MaxValue;
                for (int i = 0; i < Props.Count; i++)
                {
                    var p = Props[i];
                    if (p.Collected) continue;
                    if (p.Kind != OceanPropKind.OxygenClam && p.Kind != OceanPropKind.EscapePod) continue;
                    float dist = (float)Math.Sqrt((p.X - DiverX) * (p.X - DiverX) + (p.Depth - DiverDepth) * (p.Depth - DiverDepth));
                    if (dist < bestDist && dist < 24f)
                    {
                        bestDist = dist;
                        bestSave = p;
                    }
                }
                if (bestSave != null)
                {
                    tx = bestSave.X;
                    td = bestSave.Depth;
                    label = bestSave.Kind == OceanPropKind.OxygenClam
                        ? $"救命氧贝 {bestDist:F0}m"
                        : $"逃生舱撤离 {bestDist:F0}m";
                    return true;
                }
                tx = DiverX;
                td = MinDepth;
                label = $"上浮回船 {Math.Max(1f, DiverDepth - MinDepth):F0}m";
                return true;
            }

            // 2. 货箱快满或超重（或首潜抓够3条）：指向最近逃生舱/水面提示“保住巨款返航”！
            if (NearFullCargo || Overweight || (IsFirstDayTutorial && Bag.Count >= 3))
            {
                isUrgentSave = true;
                OceanProp bestPod = null;
                float bestPodDist = DiverDepth - MinDepth;
                for (int i = 0; i < Props.Count; i++)
                {
                    var p = Props[i];
                    if (p.Collected || p.Kind != OceanPropKind.EscapePod) continue;
                    float dist = (float)Math.Sqrt((p.X - DiverX) * (p.X - DiverX) + (p.Depth - DiverDepth) * (p.Depth - DiverDepth));
                    if (dist < bestPodDist) { bestPodDist = dist; bestPod = p; }
                }
                if (bestPod != null)
                {
                    tx = bestPod.X;
                    td = bestPod.Depth;
                    label = $"满载 {EstimateBagValue()}金 · 逃生舱 {bestPodDist:F0}m";
                }
                else
                {
                    tx = DiverX;
                    td = MinDepth;
                    label = $"满载 {EstimateBagValue()}金 · 回水面开店";
                }
                return true;
            }

            // 3. 优先指向安全深度范围内尚未抓到的 VIP 悬赏鱼
            if (!CaughtVipWantedThisDive && !string.IsNullOrEmpty(VipWantedFishId))
            {
                FishEntity bestVip = null;
                float bestDist = float.MaxValue;
                for (int i = 0; i < Fishes.Count; i++)
                {
                    var f = Fishes[i];
                    if (!f.Alive || f.Def.Id != VipWantedFishId) continue;
                    if (f.Depth > SafeDepth + 14f) continue;
                    float dist = (float)Math.Sqrt((f.X - DiverX) * (f.X - DiverX) + (f.Depth - DiverDepth) * (f.Depth - DiverDepth));
                    if (dist < bestDist) { bestDist = dist; bestVip = f; }
                }
                if (bestVip != null && bestDist > 4.2f)
                {
                    tx = bestVip.X;
                    td = bestVip.Depth;
                    label = $"悬赏 {bestVip.Def.Name} {bestDist:F0}m";
                    return true;
                }
            }

            // 4. 其次指向安全水深内的沉船神兵金箱 / 武器箱
            OceanProp bestChest = null;
            float bestChestDist = float.MaxValue;
            for (int i = 0; i < Props.Count; i++)
            {
                var p = Props[i];
                if (p.Collected) continue;
                if (p.Kind != OceanPropKind.PerkChest && p.Kind != OceanPropKind.WeaponCrate) continue;
                if (p.Depth > SafeDepth + 8f) continue;
                float dist = (float)Math.Sqrt((p.X - DiverX) * (p.X - DiverX) + (p.Depth - DiverDepth) * (p.Depth - DiverDepth));
                if (dist > 3.5f && dist < bestChestDist) { bestChestDist = dist; bestChest = p; }
            }
            if (bestChest != null && bestChestDist < 34f)
            {
                tx = bestChest.X;
                td = bestChest.Depth;
                isTreasure = true;
                label = bestChest.Kind == OceanPropKind.PerkChest
                    ? $"沉船神兵箱 {bestChestDist:F0}m"
                    : $"战术武器箱 {bestChestDist:F0}m";
                return true;
            }

            // 5. 指向安全深度内最值钱的稀有大鱼
            FishEntity prized = null;
            float bestScore = -1f;
            for (int i = 0; i < Fishes.Count; i++)
            {
                var f = Fishes[i];
                if (!f.Alive || f.Depth > SafeDepth + 10f) continue;
                float dist = (float)Math.Sqrt((f.X - DiverX) * (f.X - DiverX) + (f.Depth - DiverDepth) * (f.Depth - DiverDepth));
                if (dist < 4.0f || dist > 38f) continue;
                float score = f.Def.BasePrice / (4f + dist * 0.45f);
                if (score > bestScore) { bestScore = score; prized = f; }
            }
            if (prized != null)
            {
                float dist = (float)Math.Sqrt((prized.X - DiverX) * (prized.X - DiverX) + (prized.Depth - DiverDepth) * (prized.Depth - DiverDepth));
                tx = prized.X;
                td = prized.Depth;
                label = $"{prized.Def.Name}({prized.Def.BasePrice}金) {dist:F0}m";
                return true;
            }
            return false;
        }
    }
}
