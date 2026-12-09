using System;
using System.Collections.Generic;

namespace BlueDiver.Sim
{
    public enum SeatState
    {
        Empty = 0,
        WaitingTea = 1,
        WaitingDish = 2,
        Eating = 3,
        DirtyPlate = 4,
    }

    public sealed class MenuSlot
    {
        public string FishId;
        public int Stock;
        public int InitialStock;
        public int DishLevel;
        public int UnitPrice;
    }

    public sealed class CookingOrder
    {
        public int OrderId;
        public int SeatIndex;
        public string FishId;
        public float Progress; // 0..1
        public float Duration;
        public bool Ready => Progress >= 1f;
    }

    public sealed class BarSeat
    {
        public int SeatIndex;
        public SeatState State = SeatState.Empty;
        public bool IsVip;
        public string GuestName;
        public string OrderedFishId;
        public float Patience; // 0..1
        public float MaxPatience;
        public float EatTimer;
        public float CooldownBeforeNext;
    }

    public sealed class SushiEvent
    {
        public string Kind; // "cook_done", "serve_dish", "tea_perfect", "tea_good", "clean", "angry_leave", "wasabi_low", "review"
        public int SeatIndex;
        public string Label;
        public int GoldDelta;
        public int LikesDelta;
    }

    /// <summary>
    /// 纯 C# 确定性夜晚海鲜寿司屋经营仿真（60 秒高能冲刺：排菜单 + 3轨切鱼 + 端菜 + 精准倒茶 + 磨芥末 + 擦桌 + 热搜报表）。
    /// </summary>
    public sealed class SushiSim
    {
        public const float RushDuration = 60f;
        public const int SeatCount = 5;

        public bool RushStarted { get; private set; }
        public bool RushFinished { get; private set; }
        public float TimeRemaining { get; private set; } = RushDuration;
        public float Wasabi { get; private set; } = 100f;
        public bool IsGrindingWasabi { get; private set; }
        public bool TeaPouring { get; private set; }
        public int TeaSeatIndex { get; private set; } = -1;
        public float TeaFill { get; private set; } // 0..1, perfect zone [0.72, 0.90]

        public float ServerX { get; private set; } = 0.85f; // normalized 0..1 along counter (right=kitchen)
        public float ServerTargetX { get; private set; } = 0.85f;
        public string CarryingFishId { get; private set; } = "";
        public int CarryingForSeat { get; private set; } = -1;
        public int AutoHelpers { get; private set; }
        public bool TempHelperHiredViaAd { get; private set; }

        public int NightGoldEarned { get; private set; }
        public int NightLikesEarned { get; private set; }
        public int DishesServed { get; private set; }
        public int PerfectTeas { get; private set; }
        public int VipDelighted { get; private set; }
        public int AngryLeaves { get; private set; }
        public bool DoubleRevenueClaimed { get; private set; }

        public readonly List<MenuSlot> Menu = new List<MenuSlot>();
        public readonly List<CookingOrder> KitchenQueue = new List<CookingOrder>();
        public readonly BarSeat[] Seats = new BarSeat[SeatCount];
        public readonly List<SushiEvent> FrameEvents = new List<SushiEvent>();

        readonly PlayerProgress _progress;
        readonly Random _rng;
        int _nextOrderId = 1;
        float _autoHelperCooldown;
        bool _wasabiAlertSent;

        static readonly string[] GuestNames = { "阿明", "小美", "美食家老陈", "冲浪客阿杰", "旅游博主林林", "渔民大伯", "探店达人酥酥" };

        public SushiSim(PlayerProgress progress, int seed = 20261209)
        {
            _progress = progress;
            _rng = new Random(seed);
            AutoHelpers = Math.Max(0, progress.PermanentServers);
            for (int i = 0; i < SeatCount; i++)
                Seats[i] = new BarSeat { SeatIndex = i, CooldownBeforeNext = 0.8f + i * 1.1f };
            BuildAutoMenu();
        }

        public void BuildAutoMenu()
        {
            Menu.Clear();
            // 按单价从高到低挑选最多 5 种有库存的鱼上今晚菜单
            var candidates = new List<FishStockEntry>();
            for (int i = 0; i < _progress.Stocks.Count; i++)
                if (_progress.Stocks[i].Count > 0) candidates.Add(_progress.Stocks[i]);

            candidates.Sort((a, b) =>
            {
                int pa = GameDefs.GetDishPrice(GameDefs.FindFish(a.FishId), a.DishLevel);
                int pb = GameDefs.GetDishPrice(GameDefs.FindFish(b.FishId), b.DishLevel);
                return pb.CompareTo(pa);
            });

            for (int i = 0; i < candidates.Count && Menu.Count < 5; i++)
            {
                var st = candidates[i];
                var def = GameDefs.FindFish(st.FishId);
                Menu.Add(new MenuSlot
                {
                    FishId = st.FishId,
                    Stock = st.Count,
                    InitialStock = st.Count,
                    DishLevel = st.DishLevel,
                    UnitPrice = GameDefs.GetDishPrice(def, st.DishLevel),
                });
            }

            // 保底招牌海带寿司（原版《潜水员戴夫》也有无限保底海苔卷，防止0鱼卡死！）
            if (Menu.Count == 0)
            {
                var clown = GameDefs.FindFish("clownfish");
                Menu.Add(new MenuSlot
                {
                    FishId = "clownfish",
                    Stock = 12,
                    InitialStock = 12,
                    DishLevel = 1,
                    UnitPrice = 24,
                });
            }
        }

        public bool UpgradeMenuDish(string fishId)
        {
            if (RushStarted) return false;
            var st = _progress.GetOrCreateStock(fishId);
            var def = GameDefs.FindFish(fishId);
            int cost = GameDefs.GetDishUpgradeCost(def, st.DishLevel);
            if (cost <= 0 || _progress.Gold < cost) return false;
            _progress.Gold -= cost;
            st.DishLevel++;
            BuildAutoMenu();
            return true;
        }

        public void HireTempServerViaAd()
        {
            if (TempHelperHiredViaAd) return;
            TempHelperHiredViaAd = true;
            AutoHelpers++;
        }

        public void StartNightRush()
        {
            if (RushStarted) return;
            RushStarted = true;
            RushFinished = false;
            TimeRemaining = RushDuration;
            Wasabi = 100f;
            for (int i = 0; i < SeatCount; i++)
                Seats[i].CooldownBeforeNext = 0.6f + i * 1.4f;
        }

        public void SetGrindingWasabi(bool active)
        {
            IsGrindingWasabi = active && RushStarted && !RushFinished;
        }

        public bool BeginTeaPour(int seatIndex)
        {
            if (!RushStarted || RushFinished || seatIndex < 0 || seatIndex >= SeatCount) return false;
            if (Seats[seatIndex].State != SeatState.WaitingTea) return false;
            TeaPouring = true;
            TeaSeatIndex = seatIndex;
            TeaFill = 0f;
            ServerTargetX = SeatNormX(seatIndex);
            return true;
        }

        public int ReleaseTeaPour()
        {
            if (!TeaPouring) return 0;
            int sIdx = TeaSeatIndex;
            float fill = TeaFill;
            TeaPouring = false;
            TeaSeatIndex = -1;
            TeaFill = 0f;
            if (sIdx < 0 || sIdx >= SeatCount || Seats[sIdx].State != SeatState.WaitingTea) return 0;

            bool perfect = fill >= 0.72f && fill <= 0.90f;
            bool good = !perfect && fill >= 0.50f && fill <= 0.96f;
            int tip = perfect ? 45 : (good ? 26 : 12);
            int likes = perfect ? 10 : (good ? 5 : 1);
            if (Seats[sIdx].IsVip) { tip = (int)(tip * 1.6f); likes += 6; }

            NightGoldEarned += tip;
            NightLikesEarned += likes;
            if (perfect) PerfectTeas++;

            FrameEvents.Add(new SushiEvent
            {
                Kind = perfect ? "tea_perfect" : "tea_good",
                SeatIndex = sIdx,
                Label = perfect ? $"完美泡茶 +{tip}金!" : (good ? $"抹茶好喝 +{tip}金" : $"稍溢 +{tip}金"),
                GoldDelta = tip,
                LikesDelta = likes,
            });

            // 喝完茶紧接着点寿司！
            AssignDishOrderToSeat(Seats[sIdx]);
            return tip;
        }

        /// <summary>玩家点击座位：待倒茶→开倒；脏盘→秒擦；已出餐匹配→冲刺端菜！</summary>
        public bool InteractSeat(int seatIndex)
        {
            if (!RushStarted || RushFinished || seatIndex < 0 || seatIndex >= SeatCount) return false;
            var seat = Seats[seatIndex];
            ServerTargetX = SeatNormX(seatIndex);

            if (seat.State == SeatState.DirtyPlate)
            {
                CleanSeat(seat);
                return true;
            }
            if (seat.State == SeatState.WaitingTea)
            {
                return BeginTeaPour(seatIndex);
            }
            if (seat.State == SeatState.WaitingDish)
            {
                // 如果手里已端着匹配菜直接上！否则自动去厨窗取该桌已就绪的菜
                if (!string.IsNullOrEmpty(CarryingFishId) && CarryingFishId == seat.OrderedFishId)
                {
                    ServeDishToSeat(seat);
                    return true;
                }
                for (int i = 0; i < KitchenQueue.Count; i++)
                {
                    if (KitchenQueue[i].Ready && KitchenQueue[i].FishId == seat.OrderedFishId)
                    {
                        CarryingFishId = KitchenQueue[i].FishId;
                        CarryingForSeat = seatIndex;
                        KitchenQueue.RemoveAt(i);
                        ServeDishToSeat(seat);
                        return true;
                    }
                }
            }
            return false;
        }

        public bool TapKitchenPickupReady()
        {
            if (!RushStarted || RushFinished) return false;
            for (int i = 0; i < KitchenQueue.Count; i++)
            {
                if (!KitchenQueue[i].Ready) continue;
                var ord = KitchenQueue[i];
                // 自动送到需要这道菜的最着急食客手里（单手小游戏极致爽快！）
                BarSeat best = null;
                for (int s = 0; s < SeatCount; s++)
                {
                    var st = Seats[s];
                    if (st.State == SeatState.WaitingDish && st.OrderedFishId == ord.FishId)
                    {
                        if (best == null || st.Patience < best.Patience) best = st;
                    }
                }
                KitchenQueue.RemoveAt(i);
                if (best != null)
                {
                    CarryingFishId = ord.FishId;
                    CarryingForSeat = best.SeatIndex;
                    ServerTargetX = SeatNormX(best.SeatIndex);
                    ServeDishToSeat(best);
                    return true;
                }
            }
            return false;
        }

        public void Step(float dt)
        {
            FrameEvents.Clear();
            if (!RushStarted || RushFinished) return;
            dt = Math.Min(0.05f, Math.Max(0f, dt));

            TimeRemaining = Math.Max(0f, TimeRemaining - dt);
            if (TimeRemaining <= 0f)
            {
                FinishRush();
                return;
            }

            // 服务员跑动
            float diff = ServerTargetX - ServerX;
            if (Math.Abs(diff) > 0.01f)
                ServerX += Math.Sign(diff) * Math.Min(Math.Abs(diff), dt * 1.45f);

            // 磨芥末
            if (IsGrindingWasabi)
            {
                Wasabi = Math.Min(100f, Wasabi + dt * 78f);
                if (Wasabi > 30f) _wasabiAlertSent = false;
            }

            // 倒茶进水条
            if (TeaPouring)
            {
                TeaFill += dt * 0.62f;
                if (TeaFill >= 1.0f) ReleaseTeaPour();
            }

            // 厨师 3 轨切鱼进度（芥末为 0 时后厨暂停提醒！）
            if (Wasabi > 0.5f)
            {
                for (int i = 0; i < KitchenQueue.Count; i++)
                {
                    var o = KitchenQueue[i];
                    if (!o.Ready)
                    {
                        o.Progress = Math.Min(1f, o.Progress + dt / o.Duration);
                        if (o.Ready)
                        {
                            var f = GameDefs.FindFish(o.FishId);
                            FrameEvents.Add(new SushiEvent
                            {
                                Kind = "cook_done",
                                SeatIndex = o.SeatIndex,
                                Label = f.DishName + " 出锅!",
                            });
                        }
                    }
                }
            }
            else if (!_wasabiAlertSent)
            {
                _wasabiAlertSent = true;
                FrameEvents.Add(new SushiEvent { Kind = "wasabi_low", SeatIndex = -1, Label = "[急] 芥末告罄！按住右侧磨芥末！" });
            }

            // 食客状态机
            for (int i = 0; i < SeatCount; i++)
            {
                var seat = Seats[i];
                switch (seat.State)
                {
                    case SeatState.Empty:
                        seat.CooldownBeforeNext -= dt;
                        if (seat.CooldownBeforeNext <= 0f && HasAnyMenuStock())
                            SpawnGuestAt(seat);
                        break;
                    case SeatState.WaitingTea:
                    case SeatState.WaitingDish:
                        seat.Patience = Math.Max(0f, seat.Patience - dt / seat.MaxPatience);
                        if (seat.Patience <= 0f)
                        {
                            AngryLeaves++;
                            seat.State = SeatState.Empty;
                            seat.CooldownBeforeNext = 2.6f;
                            FrameEvents.Add(new SushiEvent
                            {
                                Kind = "angry_leave",
                                SeatIndex = seat.SeatIndex,
                                Label = "等太久生气走了!",
                            });
                        }
                        break;
                    case SeatState.Eating:
                        seat.EatTimer -= dt;
                        if (seat.EatTimer <= 0f) seat.State = SeatState.DirtyPlate;
                        break;
                }
            }

            // 雇佣/临时工自动化（自动磨芥末 + 倒茶 + 擦桌 + 帮上菜）
            if (AutoHelpers > 0)
            {
                _autoHelperCooldown -= dt;
                if (Wasabi < 30f) Wasabi = Math.Min(100f, Wasabi + dt * 55f * AutoHelpers);
                if (_autoHelperCooldown <= 0f)
                {
                    _autoHelperCooldown = Math.Max(0.75f, 1.9f / AutoHelpers);
                    RunAutoHelperTick();
                }
            }
        }

        void RunAutoHelperTick()
        {
            // 优先擦脏盘
            for (int i = 0; i < SeatCount; i++)
                if (Seats[i].State == SeatState.DirtyPlate) { CleanSeat(Seats[i]); return; }
            // 其次帮上就绪菜
            if (TapKitchenPickupReady()) return;
            // 再帮倒完美绿茶
            for (int i = 0; i < SeatCount; i++)
            {
                if (Seats[i].State == SeatState.WaitingTea && !TeaPouring)
                {
                    TeaPouring = true;
                    TeaSeatIndex = i;
                    TeaFill = 0.82f;
                    ReleaseTeaPour();
                    return;
                }
            }
        }

        void SpawnGuestAt(BarSeat seat)
        {
            bool vip = _rng.NextDouble() < 0.22;
            seat.IsVip = vip;
            seat.GuestName = vip ? "★美食评委" : GuestNames[_rng.Next(GuestNames.Length)];
            seat.MaxPatience = vip ? 17f : 21f;
            seat.Patience = 1f;

            // 38% 几率进店先点一杯热绿茶！
            if (_rng.NextDouble() < 0.38)
            {
                seat.State = SeatState.WaitingTea;
                seat.OrderedFishId = "";
            }
            else
            {
                AssignDishOrderToSeat(seat);
            }
        }

        void AssignDishOrderToSeat(BarSeat seat)
        {
            MenuSlot chosen = PickAvailableMenuSlot(seat.IsVip);
            if (chosen == null)
            {
                seat.State = SeatState.Empty;
                seat.CooldownBeforeNext = 2.0f;
                return;
            }
            seat.State = SeatState.WaitingDish;
            seat.OrderedFishId = chosen.FishId;
            seat.Patience = 1f;
            seat.MaxPatience = seat.IsVip ? 19f : 23f;

            if (KitchenQueue.Count < 4)
            {
                KitchenQueue.Add(new CookingOrder
                {
                    OrderId = _nextOrderId++,
                    SeatIndex = seat.SeatIndex,
                    FishId = chosen.FishId,
                    Progress = 0f,
                    Duration = seat.IsVip ? 3.1f : 2.6f,
                });
            }
        }

        void ServeDishToSeat(BarSeat seat)
        {
            MenuSlot slot = FindMenuSlot(seat.OrderedFishId);
            int price = slot != null ? slot.UnitPrice : 36;
            if (slot != null && slot.Stock > 0)
            {
                slot.Stock--;
                var st = _progress.GetOrCreateStock(slot.FishId);
                if (st.Count > 0) st.Count--;
            }

            float speedBonus = seat.Patience >= 0.55f ? 1.15f : 1.0f;
            float vipMult = seat.IsVip ? 1.45f : 1.0f;
            int earned = (int)Math.Round(price * speedBonus * vipMult);
            int likes = seat.IsVip ? 22 : (seat.Patience >= 0.55f ? 9 : 5);

            Wasabi = Math.Max(0f, Wasabi - 14f);
            NightGoldEarned += earned;
            NightLikesEarned += likes;
            DishesServed++;
            if (seat.IsVip) VipDelighted++;

            CarryingFishId = "";
            CarryingForSeat = -1;
            seat.State = SeatState.Eating;
            seat.EatTimer = 3.2f;

            var def = GameDefs.FindFish(seat.OrderedFishId);
            FrameEvents.Add(new SushiEvent
            {
                Kind = "serve_dish",
                SeatIndex = seat.SeatIndex,
                Label = $"+{earned}金 ♥+{likes}",
                GoldDelta = earned,
                LikesDelta = likes,
            });
            if (seat.IsVip || DishesServed % 3 == 1)
            {
                FrameEvents.Add(new SushiEvent
                {
                    Kind = "review",
                    SeatIndex = seat.SeatIndex,
                    Label = $"{seat.GuestName}：「{def.DishName}太绝了！」♥+{likes}",
                    LikesDelta = likes,
                });
            }
        }

        void CleanSeat(BarSeat seat)
        {
            seat.State = SeatState.Empty;
            seat.CooldownBeforeNext = 2.3f;
            NightGoldEarned += 10;
            FrameEvents.Add(new SushiEvent
            {
                Kind = "clean",
                SeatIndex = seat.SeatIndex,
                Label = "擦桌小费 +10金",
                GoldDelta = 10,
            });
        }

        void FinishRush()
        {
            RushFinished = true;
            TeaPouring = false;
            IsGrindingWasabi = false;
            _progress.Gold += NightGoldEarned;
            _progress.CookstaLikes += NightLikesEarned;
        }

        /// <summary>纯 IAA 痛点 #4：网红探店热搜，今晚营业额与点赞翻倍！</summary>
        public int ClaimDoubleRevenueViaAd()
        {
            if (!RushFinished || DoubleRevenueClaimed) return 0;
            DoubleRevenueClaimed = true;
            _progress.Gold += NightGoldEarned;
            _progress.CookstaLikes += NightLikesEarned;
            return NightGoldEarned;
        }

        bool HasAnyMenuStock()
        {
            for (int i = 0; i < Menu.Count; i++)
                if (Menu[i].Stock > 0) return true;
            return false;
        }

        MenuSlot PickAvailableMenuSlot(bool preferExpensive)
        {
            var avail = new List<MenuSlot>();
            for (int i = 0; i < Menu.Count; i++)
                if (Menu[i].Stock > 0) avail.Add(Menu[i]);
            if (avail.Count == 0) return null;
            if (preferExpensive) return avail[0]; // sorted descending by price
            return avail[_rng.Next(avail.Count)];
        }

        MenuSlot FindMenuSlot(string fishId)
        {
            for (int i = 0; i < Menu.Count; i++)
                if (Menu[i].FishId == fishId) return Menu[i];
            return null;
        }

        public static float SeatNormX(int seatIndex) => 0.12f + seatIndex * 0.165f;
    }
}
