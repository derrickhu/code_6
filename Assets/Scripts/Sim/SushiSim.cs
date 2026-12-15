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

    public enum ServerTaskKind
    {
        Idle = 0,
        FetchFromKitchen = 1,
        DeliverToSeat = 2,
        CleanSeat = 3,
        ApproachTea = 4,
        GrindWasabi = 5,
    }

    public sealed class MenuSlot
    {
        public string FishId;
        public int Stock;        // 今晚计划上架份数（剩余）
        public int InitialStock; // 今晚计划上架总份数
        public int FridgeMax;    // 冰箱总存量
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
        public string Kind; // "cook_done", "pickup_dish", "serve_dish", "tea_perfect", "tea_good", "clean", "angry_leave", "wasabi_low", "review", "stamina_tired"
        public int SeatIndex;
        public string Label;
        public int GoldDelta;
        public int LikesDelta;
    }

    /// <summary>
    /// 纯 C# 确定性夜晚海鲜寿司屋经营仿真（深度手操跑堂与排菜夜场）：
    /// - 营业前手动排菜与份数微调（- / + / 自动满配 / 菜品升星），避免剩菜浪费；
    /// - 实体物理跑堂阿海 + 奔跑耐力条：点击出餐口或食客后阿海加速奔跑至出餐口端起料理，再冲刺跑至食客吧台亲手上菜（拒绝瞬移！）；
    /// - 精准手冲抹茶、后厨芥末耗尽停工警报与急磨、擦拭脏盘、VIP 美食评委与 Cooksta 实时动态点评。
    /// </summary>
    public sealed class SushiSim
    {
        public const float RushDuration = 60f;
        public const int SeatCount = 4; // 精准对齐 bg_sushi_interior.png 四张实木高脚凳！
        public const float KitchenHatchX = 0.86f;
        public const float WasabiStationX = 0.90f;

        public string PartyFishId { get; private set; } = "";
        public string VipWantedFishId { get; private set; } = "";
        public string SignatureFishId { get; private set; } = "";
        public bool VipBountyFulfilled { get; private set; }
        public bool IsFeverRush => RushStarted && !RushFinished && TimeRemaining <= 15.0f;
        public int SeasoningsUsedTonight { get; private set; }
        public float SeasoningPriceMult => 1.0f + Math.Min(3, SeasoningsUsedTonight) * 0.12f;

        public bool RushStarted { get; private set; }
        public bool RushFinished { get; private set; }
        public float TimeRemaining { get; private set; } = RushDuration;
        public float Wasabi { get; private set; } = 100f;
        public bool ChefHaltedNoWasabi => RushStarted && !RushFinished && Wasabi <= 0.5f;
        public bool IsGrindingWasabi { get; private set; }
        public bool TeaPouring { get; private set; }
        public bool TeaHolding { get; private set; }
        public int TeaSeatIndex { get; private set; } = -1;
        public float TeaFill { get; private set; } // 0..1, perfect zone [0.72, 0.90]
        public bool IsFirstNightTutorial { get; private set; }
        float _ftueGraceElapsed;
        int _ftueGuestsSpawned;

        // 实体跑堂位置、朝向、奔跑耐力与动作状态机
        public float ServerX { get; private set; } = 0.80f;
        public float ServerTargetX { get; private set; } = 0.80f;
        public bool ServerFacingRight { get; private set; } = false;
        public bool IsServerMoving { get; private set; }
        public float ServerStamina { get; private set; } = 1.0f; // 0..1
        public bool IsServerSprinting { get; private set; }
        public float TiredLockTimer { get; private set; }
        public ServerTaskKind CurrentTask { get; private set; } = ServerTaskKind.Idle;
        public int PendingTaskSeat { get; private set; } = -1;
        public string PendingFetchFishId { get; private set; } = "";

        public string CarryingFishId { get; private set; } = "";
        public int CarryingForSeat { get; private set; } = -1;
        public int AutoHelpers { get; private set; }
        public float HelperX { get; private set; } = 0.88f;
        public float HelperTargetX { get; private set; } = 0.88f;
        public bool HelperFacingRight { get; private set; } = false;
        public bool IsHelperMoving { get; private set; }
        public bool TempHelperHiredViaAd { get; private set; }
        public int ServeCombo { get; private set; }
        public float ComboWindowTimer { get; private set; }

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
        bool _feverAnnounced;
        float _manualMoveDir;
        bool _manualSprint;

        static readonly string[] GuestNames = { "阿明", "小美", "美食家老陈", "冲浪客阿杰", "旅游博主林林", "渔民大伯", "探店达人酥酥" };

        public SushiSim(PlayerProgress progress, int seed = 20261209)
        {
            _progress = progress;
            _rng = new Random(seed);
            AutoHelpers = Math.Max(0, progress.PermanentServers);
            PartyFishId = GameDefs.GetPartyFeaturedFishId(progress.Day);
            VipWantedFishId = GameDefs.GetVipWantedFishId(progress.Day, progress.SuitLevel);
            VipBountyFulfilled = progress.VipOrderFulfilledDay == progress.Day;
            IsFirstNightTutorial = progress.Day == 1 && !progress.TutorialCompleted && progress.TutorialStep <= 3;
            for (int i = 0; i < SeatCount; i++)
                Seats[i] = new BarSeat { SeatIndex = i, CooldownBeforeNext = 0.7f + i * 1.15f };
            BuildAutoMenu();
            if (!string.IsNullOrEmpty(progress.SignatureDishFishId) && FindMenuSlot(progress.SignatureDishFishId) != null)
                SignatureFishId = progress.SignatureDishFishId;
            else if (Menu.Count > 0)
                SignatureFishId = Menu[0].FishId;
        }

        /// <summary>一键指定今晚招牌力推菜（售价 +25% 且食客优先点单！）。</summary>
        public bool SetSignatureDish(string fishId)
        {
            if (RushStarted || FindMenuSlot(fishId) == null) return false;
            SignatureFishId = fishId;
            _progress.SignatureDishFishId = fishId;
            return true;
        }

        public void BuildAutoMenu()
        {
            Menu.Clear();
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
                    FridgeMax = st.Count,
                    DishLevel = st.DishLevel,
                    UnitPrice = GameDefs.GetDishPrice(def, st.DishLevel),
                });
            }

            if (Menu.Count == 0)
            {
                Menu.Add(new MenuSlot
                {
                    FishId = "clownfish",
                    Stock = 12,
                    InitialStock = 12,
                    FridgeMax = 12,
                    DishLevel = 1,
                    UnitPrice = 24,
                });
            }
        }

        /// <summary>营业前手动排菜份数微调（-1 / +1，确保总上架份数至少为 1）。</summary>
        public bool AdjustMenuPortion(string fishId, int delta)
        {
            if (RushStarted) return false;
            var slot = FindMenuSlot(fishId);
            if (slot == null) return false;
            int target = Math.Max(0, Math.Min(slot.FridgeMax, slot.Stock + delta));
            if (target == slot.Stock) return false;

            // 防止全部菜单份数调成 0 导致无法营业
            if (target == 0)
            {
                int otherTotal = 0;
                for (int i = 0; i < Menu.Count; i++)
                    if (Menu[i] != slot) otherTotal += Menu[i].Stock;
                if (otherTotal <= 0) return false;
            }

            slot.Stock = target;
            slot.InitialStock = target;
            return true;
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
            var slot = FindMenuSlot(fishId);
            if (slot != null)
            {
                slot.DishLevel = st.DishLevel;
                slot.UnitPrice = GameDefs.GetDishPrice(def, st.DishLevel);
            }
            else
            {
                BuildAutoMenu();
            }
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
            ServerStamina = 1.0f;
            ServeCombo = 0;
            ComboWindowTimer = 0f;
            // 自动启用白天打捞的海底调味料（最多3瓶，每瓶提升今晚菜品售价+12%）
            SeasoningsUsedTonight = Math.Min(3, Math.Max(0, _progress.SeasoningStock));
            _progress.SeasoningStock = Math.Max(0, _progress.SeasoningStock - SeasoningsUsedTonight);
            _ftueGraceElapsed = 0f;
            _ftueGuestsSpawned = 0;
            _feverAnnounced = false;
            for (int i = 0; i < SeatCount; i++)
                Seats[i].CooldownBeforeNext = IsFirstNightTutorial ? (0.10f + i * 2.10f) : (0.15f + i * 1.15f);
        }

        public void SetManualMove(float dirX, bool sprint)
        {
            _manualMoveDir = Math.Max(-1f, Math.Min(1f, dirX));
            _manualSprint = sprint;
            if (Math.Abs(_manualMoveDir) > 0.1f)
            {
                CurrentTask = ServerTaskKind.Idle;
                PendingTaskSeat = -1;
            }
        }

        public void SetGrindingWasabi(bool active)
        {
            IsGrindingWasabi = active && RushStarted && !RushFinished;
            if (IsGrindingWasabi)
            {
                CurrentTask = ServerTaskKind.GrindWasabi;
                ServerTargetX = WasabiStationX;
            }
            else if (CurrentTask == ServerTaskKind.GrindWasabi)
            {
                CurrentTask = ServerTaskKind.Idle;
            }
        }

        public bool BeginTeaPour(int seatIndex, bool waitForHold = false)
        {
            if (!RushStarted || RushFinished || seatIndex < 0 || seatIndex >= SeatCount) return false;
            if (Seats[seatIndex].State != SeatState.WaitingTea) return false;
            TeaPouring = true;
            TeaHolding = !waitForHold;
            TeaSeatIndex = seatIndex;
            TeaFill = 0f;
            ServerTargetX = SeatNormX(seatIndex);
            CurrentTask = ServerTaskKind.ApproachTea;
            PendingTaskSeat = seatIndex;
            return true;
        }

        public void SetTeaHolding(bool holding)
        {
            if (!TeaPouring) return;
            TeaHolding = holding;
        }

        public void BoostWasabiRub(float delta)
        {
            if (!RushStarted || RushFinished || delta <= 0f) return;
            Wasabi = Math.Min(100f, Wasabi + delta);
            if (Wasabi > 30f) _wasabiAlertSent = false;
        }

        public bool HasReadyDishForSeat(int seatIndex)
        {
            if (seatIndex < 0 || seatIndex >= SeatCount) return false;
            var st = Seats[seatIndex];
            if (st.State != SeatState.WaitingDish) return false;
            if (!string.IsNullOrEmpty(CarryingFishId) && CarryingFishId == st.OrderedFishId) return true;
            for (int i = 0; i < KitchenQueue.Count; i++)
                if (KitchenQueue[i].Ready && KitchenQueue[i].FishId == st.OrderedFishId) return true;
            return false;
        }

        /// <summary>直点/划动桧木出餐台上的具体寿司盘：立刻派阿海冲向出餐口端起该菜，直奔目标食客（支持拖到指定座位）！</summary>
        public bool TapPassOrder(int queueIndex, int preferredSeat = -1)
        {
            if (!RushStarted || RushFinished) return false;
            if (queueIndex < 0 || queueIndex >= KitchenQueue.Count) return false;
            var ord = KitchenQueue[queueIndex];
            if (!ord.Ready) return false;

            BarSeat target = null;
            if (preferredSeat >= 0 && preferredSeat < SeatCount
                && Seats[preferredSeat].State == SeatState.WaitingDish
                && Seats[preferredSeat].OrderedFishId == ord.FishId)
            {
                target = Seats[preferredSeat];
            }
            if (target == null) target = FindMostUrgentSeatFor(ord.FishId);
            if (target == null) return false;

            // 若手里已经端着其它菜且目标正好要它，直接冲去送；否则直接换端当前点击的就绪料理（零卡手！）
            if (!string.IsNullOrEmpty(CarryingFishId) && CarryingFishId == target.OrderedFishId)
            {
                CarryingForSeat = target.SeatIndex;
                PendingTaskSeat = target.SeatIndex;
                CurrentTask = ServerTaskKind.DeliverToSeat;
                ServerTargetX = SeatNormX(target.SeatIndex);
                if (Math.Abs(ServerX - ServerTargetX) <= 0.085f) ServeDishToSeat(target);
                return true;
            }

            // 立刻端起该就绪盘冲向目标食客（拖放传菜零延迟卡顿，保留阿海高速奔跑送达仪式感！）
            KitchenQueue.RemoveAt(queueIndex);
            CarryingFishId = ord.FishId;
            CarryingForSeat = target.SeatIndex;
            PendingTaskSeat = target.SeatIndex;
            CurrentTask = ServerTaskKind.DeliverToSeat;
            ServerTargetX = SeatNormX(target.SeatIndex);
            var def = GameDefs.FindFish(ord.FishId);
            FrameEvents.Add(new SushiEvent { Kind = "pickup_dish", SeatIndex = target.SeatIndex, Label = "端起 " + def.DishName });
            if (Math.Abs(ServerX - ServerTargetX) <= 0.085f) ServeDishToSeat(target);
            return true;
        }

        public float GetSeatCookingProgress(int seatIndex)
        {
            if (seatIndex < 0 || seatIndex >= SeatCount) return -1f;
            var st = Seats[seatIndex];
            if (st.State != SeatState.WaitingDish) return -1f;
            for (int i = 0; i < KitchenQueue.Count; i++)
            {
                if (KitchenQueue[i].FishId == st.OrderedFishId && !KitchenQueue[i].Ready)
                    return KitchenQueue[i].Progress;
            }
            return -1f;
        }

        public int ReleaseTeaPour()
        {
            if (!TeaPouring) return 0;
            int sIdx = TeaSeatIndex;
            float fill = TeaFill;
            TeaPouring = false;
            TeaHolding = false;
            TeaSeatIndex = -1;
            TeaFill = 0f;
            CurrentTask = ServerTaskKind.Idle;
            PendingTaskSeat = -1;
            if (sIdx < 0 || sIdx >= SeatCount || Seats[sIdx].State != SeatState.WaitingTea) return 0;

            bool perfect = fill >= 0.72f && fill <= 0.90f;
            bool good = !perfect && fill >= 0.50f && fill <= 0.96f;
            int tip = perfect ? 45 : (good ? 26 : 12);
            int likes = perfect ? 10 : (good ? 5 : 1);
            if (Seats[sIdx].IsVip) { tip = (int)(tip * 1.6f); likes += 6; }
            if (IsFeverRush) tip = (int)Math.Round(tip * 1.5f);

            NightGoldEarned += tip;
            NightLikesEarned += likes;
            if (perfect)
            {
                PerfectTeas++;
                ServeCombo++;
                ComboWindowTimer = 5.8f;
            }

            FrameEvents.Add(new SushiEvent
            {
                Kind = perfect ? "tea_perfect" : "tea_good",
                SeatIndex = sIdx,
                Label = perfect ? $"完美泡茶 +{tip}金!" : (good ? $"抹茶好喝 +{tip}金" : $"稍溢 +{tip}金"),
                GoldDelta = tip,
                LikesDelta = likes,
            });

            AssignDishOrderToSeat(Seats[sIdx]);
            return tip;
        }

        /// <summary>
        /// 点击吧台座位：阿海开启冲刺跑堂（拒绝瞬移！）：
        /// - 脏盘：跑至该桌擦拭；
        /// - 待倒茶：跑至该桌倒抹茶；
        /// - 等菜：若已端着匹配料理直接跑去上菜；若未端菜则先冲到出餐口端起料理再冲回该桌亲手上菜！
        /// </summary>
        public bool InteractSeat(int seatIndex)
        {
            if (!RushStarted || RushFinished || seatIndex < 0 || seatIndex >= SeatCount) return false;
            var seat = Seats[seatIndex];

            if (seat.State == SeatState.DirtyPlate)
            {
                CurrentTask = ServerTaskKind.CleanSeat;
                PendingTaskSeat = seatIndex;
                ServerTargetX = SeatNormX(seatIndex);
                if (Math.Abs(ServerX - ServerTargetX) <= 0.085f) CompleteCleanTask(seat);
                return true;
            }
            if (seat.State == SeatState.WaitingTea)
            {
                return BeginTeaPour(seatIndex);
            }
            if (seat.State == SeatState.WaitingDish)
            {
                if (!string.IsNullOrEmpty(CarryingFishId) && CarryingFishId == seat.OrderedFishId)
                {
                    CarryingForSeat = seatIndex;
                    CurrentTask = ServerTaskKind.DeliverToSeat;
                    PendingTaskSeat = seatIndex;
                    ServerTargetX = SeatNormX(seatIndex);
                    if (Math.Abs(ServerX - ServerTargetX) <= 0.085f) ServeDishToSeat(seat);
                    return true;
                }

                // 寻找厨窗内已就绪的该道菜 → 派遣阿海冲向厨窗端菜再折返上菜！
                for (int i = 0; i < KitchenQueue.Count; i++)
                {
                    if (KitchenQueue[i].Ready && KitchenQueue[i].FishId == seat.OrderedFishId)
                    {
                        CurrentTask = ServerTaskKind.FetchFromKitchen;
                        PendingTaskSeat = seatIndex;
                        PendingFetchFishId = seat.OrderedFishId;
                        ServerTargetX = KitchenHatchX;
                        if (Math.Abs(ServerX - KitchenHatchX) <= 0.09f) TryExecuteKitchenPickup();
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>点击出餐口/端菜快捷按钮：阿海冲向出餐口端起最紧急的就绪料理，并自动冲刺送至对应食客！</summary>
        public bool TapKitchenPickupReady()
        {
            if (!RushStarted || RushFinished) return false;

            // 如果手里已经端着菜，直接加速送给需要它的最着急客人
            if (!string.IsNullOrEmpty(CarryingFishId))
            {
                BarSeat targetSeat = FindMostUrgentSeatFor(CarryingFishId);
                if (targetSeat != null)
                {
                    CarryingForSeat = targetSeat.SeatIndex;
                    CurrentTask = ServerTaskKind.DeliverToSeat;
                    PendingTaskSeat = targetSeat.SeatIndex;
                    ServerTargetX = SeatNormX(targetSeat.SeatIndex);
                    if (Math.Abs(ServerX - ServerTargetX) <= 0.085f) ServeDishToSeat(targetSeat);
                    return true;
                }
            }

            // 寻找厨窗就绪菜品
            for (int i = 0; i < KitchenQueue.Count; i++)
            {
                if (!KitchenQueue[i].Ready) continue;
                var ord = KitchenQueue[i];
                BarSeat best = FindMostUrgentSeatFor(ord.FishId);
                if (best != null)
                {
                    CurrentTask = ServerTaskKind.FetchFromKitchen;
                    PendingTaskSeat = best.SeatIndex;
                    PendingFetchFishId = ord.FishId;
                    ServerTargetX = KitchenHatchX;
                    if (Math.Abs(ServerX - KitchenHatchX) <= 0.09f) TryExecuteKitchenPickup();
                    return true;
                }
            }
            return false;
        }

        BarSeat FindMostUrgentSeatFor(string fishId)
        {
            BarSeat best = null;
            for (int s = 0; s < SeatCount; s++)
            {
                var st = Seats[s];
                if (st.State == SeatState.WaitingDish && st.OrderedFishId == fishId)
                {
                    if (best == null || st.Patience < best.Patience) best = st;
                }
            }
            return best;
        }

        bool TryExecuteKitchenPickup()
        {
            for (int i = 0; i < KitchenQueue.Count; i++)
            {
                if (!KitchenQueue[i].Ready) continue;
                if (!string.IsNullOrEmpty(PendingFetchFishId) && KitchenQueue[i].FishId != PendingFetchFishId) continue;

                var ord = KitchenQueue[i];
                KitchenQueue.RemoveAt(i);
                CarryingFishId = ord.FishId;
                BarSeat dest = (PendingTaskSeat >= 0 && PendingTaskSeat < SeatCount && Seats[PendingTaskSeat].State == SeatState.WaitingDish && Seats[PendingTaskSeat].OrderedFishId == ord.FishId)
                    ? Seats[PendingTaskSeat]
                    : FindMostUrgentSeatFor(ord.FishId);

                var def = GameDefs.FindFish(ord.FishId);
                FrameEvents.Add(new SushiEvent { Kind = "pickup_dish", SeatIndex = dest != null ? dest.SeatIndex : -1, Label = "端起 " + def.DishName });

                if (dest != null)
                {
                    CarryingForSeat = dest.SeatIndex;
                    PendingTaskSeat = dest.SeatIndex;
                    CurrentTask = ServerTaskKind.DeliverToSeat;
                    ServerTargetX = SeatNormX(dest.SeatIndex);
                }
                else
                {
                    CurrentTask = ServerTaskKind.Idle;
                    PendingTaskSeat = -1;
                }
                PendingFetchFishId = "";
                return true;
            }
            CurrentTask = ServerTaskKind.Idle;
            PendingFetchFishId = "";
            return false;
        }

        void CompleteCleanTask(BarSeat seat)
        {
            CleanSeat(seat);
            CurrentTask = ServerTaskKind.Idle;
            PendingTaskSeat = -1;
        }

        public void Step(float dt)
        {
            FrameEvents.Clear();
            if (!RushStarted || RushFinished) return;
            dt = Math.Min(0.05f, Math.Max(0f, dt));

            // 首夜第一道寿司上桌前给予最长 8 秒宽容教学窗口，新玩家绝不手忙脚乱
            bool inFtueGrace = IsFirstNightTutorial && DishesServed == 0 && _ftueGraceElapsed < 8.0f;
            if (inFtueGrace)
            {
                _ftueGraceElapsed += dt;
            }
            else
            {
                TimeRemaining = Math.Max(0f, TimeRemaining - dt);
                if (TimeRemaining <= 0f)
                {
                    FinishRush();
                    return;
                }
                if (IsFeverRush && !_feverAnnounced)
                {
                    _feverAnnounced = true;
                    // 狂热高潮启动时自动补足芥末 +28% 与满耐力，杜绝最后 15 秒冲刺瞬间赤木停工断流！
                    Wasabi = Math.Min(100f, Wasabi + 28f);
                    if (Wasabi > 30f) _wasabiAlertSent = false;
                    ServerStamina = 1.0f;
                    TiredLockTimer = 0f;
                    FrameEvents.Add(new SushiEvent
                    {
                        Kind = "fever_start",
                        SeatIndex = -1,
                        Label = "深夜爆单狂热！最后 15 秒收益 +35%！",
                    });
                }
            }

            if (TiredLockTimer > 0f) TiredLockTimer = Math.Max(0f, TiredLockTimer - dt);
            if (ComboWindowTimer > 0f)
            {
                ComboWindowTimer = Math.Max(0f, ComboWindowTimer - dt);
                if (ComboWindowTimer <= 0f) ServeCombo = 0;
            }

            // 1. 实体跑堂阿海物理移动 + 冲刺耐力机制
            UpdateServerMovement(dt);

            // 2. 现场磨芥末（直接按住/搓磨木板即刻现磨 0ms 响应，阿海同步跑位配合！）
            if (IsGrindingWasabi)
            {
                Wasabi = Math.Min(100f, Wasabi + dt * 88f);
                if (Wasabi > 30f) _wasabiAlertSent = false;
            }

            // 3. 倒茶进水条（支持真实按住倒茶、松手停倒）
            if (TeaPouring && TeaHolding)
            {
                TeaFill += dt * 0.58f;
                if (TeaFill >= 1.0f) ReleaseTeaPour();
            }

            // 4. 厨师 3 轨切鱼进度（芥末为 0 时后厨停工发飙提醒；深夜爆单狂热切鱼提速 35%！）
            if (Wasabi > 0.5f)
            {
                float cookSpeed = IsFeverRush ? 1.35f : 1.0f;
                for (int i = 0; i < KitchenQueue.Count; i++)
                {
                    var o = KitchenQueue[i];
                    if (!o.Ready)
                    {
                        o.Progress = Math.Min(1f, o.Progress + (dt * cookSpeed) / o.Duration);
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
                FrameEvents.Add(new SushiEvent { Kind = "wasabi_low", SeatIndex = -1, Label = "芥末告罄！赤木停工，快按住磨芥末！" });
            }

            // 5. 食客状态机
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
                        float patienceRate = inFtueGrace ? 0.25f : 1.0f;
                        seat.Patience = Math.Max(0f, seat.Patience - (dt * patienceRate) / seat.MaxPatience);
                        if (seat.Patience <= 0f)
                        {
                            AngryLeaves++;
                            ServeCombo = 0;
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

            // 6. 正式雇佣 / 临时服务员协作（160金小学徒专注擦桌+磨芥末+急茶保底，留出玩家端菜连击爽感；2人以上全自动上菜！）
            IsHelperMoving = false;
            if (AutoHelpers > 0)
            {
                float hDiff = HelperTargetX - HelperX;
                if (Math.Abs(hDiff) > 0.015f)
                {
                    float hStep = Math.Min(Math.Abs(hDiff), dt * 1.65f);
                    HelperX += Math.Sign(hDiff) * hStep;
                    HelperFacingRight = hDiff > 0f;
                    IsHelperMoving = true;
                }
                _autoHelperCooldown -= dt;
                if (Wasabi < 42f)
                {
                    HelperTargetX = WasabiStationX;
                    Wasabi = Math.Min(100f, Wasabi + dt * 58f * AutoHelpers);
                }
                if (_autoHelperCooldown <= 0f)
                {
                    _autoHelperCooldown = Math.Max(1.05f, 2.15f / AutoHelpers);
                    RunAutoHelperTick();
                }
            }
        }

        void UpdateServerMovement(float dt)
        {
            IsServerMoving = false;
            IsServerSprinting = false;

            if (Math.Abs(_manualMoveDir) > 0.1f)
            {
                bool wantSprint = _manualSprint && ServerStamina > 0.06f && TiredLockTimer <= 0f;
                float spd = wantSprint ? 1.85f : 0.95f;
                ServerX = Math.Max(0.08f, Math.Min(0.92f, ServerX + _manualMoveDir * spd * dt));
                ServerTargetX = ServerX;
                ServerFacingRight = _manualMoveDir > 0f;
                IsServerMoving = true;
                IsServerSprinting = wantSprint;
                UpdateStamina(dt, wantSprint);
                return;
            }

            float diff = ServerTargetX - ServerX;
            if (Math.Abs(diff) > 0.015f)
            {
                // 有明确跑堂任务时自动加速冲刺（耐力耗尽则短暂慢步喘气 0.7s 再继续跑）
                bool wantSprint = CurrentTask != ServerTaskKind.Idle && ServerStamina > 0.08f && TiredLockTimer <= 0f;
                float spd = wantSprint ? 1.95f : (TiredLockTimer > 0f ? 0.62f : 1.05f);
                float step = Math.Min(Math.Abs(diff), dt * spd);
                ServerX += Math.Sign(diff) * step;
                ServerFacingRight = diff > 0f;
                IsServerMoving = true;
                IsServerSprinting = wantSprint;
                UpdateStamina(dt, wantSprint);
            }
            else
            {
                UpdateStamina(dt, false);
            }

            // 到达目标点执行对应物理动作
            if (CurrentTask == ServerTaskKind.FetchFromKitchen && Math.Abs(ServerX - KitchenHatchX) <= 0.065f)
            {
                TryExecuteKitchenPickup();
            }
            else if (CurrentTask == ServerTaskKind.DeliverToSeat && PendingTaskSeat >= 0 && PendingTaskSeat < SeatCount)
            {
                var seat = Seats[PendingTaskSeat];
                if (seat.State != SeatState.WaitingDish || seat.OrderedFishId != CarryingFishId)
                {
                    // 原客人走了就自动转送给其他等同一道菜的客人
                    var alt = FindMostUrgentSeatFor(CarryingFishId);
                    if (alt != null)
                    {
                        PendingTaskSeat = alt.SeatIndex;
                        CarryingForSeat = alt.SeatIndex;
                        ServerTargetX = SeatNormX(alt.SeatIndex);
                    }
                    else
                    {
                        CarryingFishId = "";
                        CarryingForSeat = -1;
                        CurrentTask = ServerTaskKind.Idle;
                        PendingTaskSeat = -1;
                    }
                }
                else if (Math.Abs(ServerX - SeatNormX(seat.SeatIndex)) <= 0.065f)
                {
                    ServeDishToSeat(seat);
                    CurrentTask = ServerTaskKind.Idle;
                    PendingTaskSeat = -1;
                }
            }
            else if (CurrentTask == ServerTaskKind.CleanSeat && PendingTaskSeat >= 0 && PendingTaskSeat < SeatCount)
            {
                var seat = Seats[PendingTaskSeat];
                if (seat.State != SeatState.DirtyPlate)
                {
                    CurrentTask = ServerTaskKind.Idle;
                    PendingTaskSeat = -1;
                }
                else if (Math.Abs(ServerX - SeatNormX(seat.SeatIndex)) <= 0.065f)
                {
                    CompleteCleanTask(seat);
                }
            }
        }

        void UpdateStamina(float dt, bool sprinting)
        {
            if (sprinting)
            {
                ServerStamina = Math.Max(0f, ServerStamina - dt * 0.42f);
                if (ServerStamina <= 0.01f)
                {
                    TiredLockTimer = 0.70f;
                    FrameEvents.Add(new SushiEvent { Kind = "stamina_tired", SeatIndex = -1, Label = "喘口气..." });
                }
            }
            else
            {
                ServerStamina = Math.Min(1f, ServerStamina + dt * (IsServerMoving ? 0.22f : 0.52f));
            }
        }

        void RunAutoHelperTick()
        {
            for (int i = 0; i < SeatCount; i++)
            {
                if (Seats[i].State == SeatState.DirtyPlate)
                {
                    HelperTargetX = SeatNormX(i);
                    CleanSeat(Seats[i]);
                    FrameEvents.Add(new SushiEvent { Kind = "helper_act", SeatIndex = i, Label = "学徒擦桌" });
                    return;
                }
            }

            // 第 1 位小学徒（AutoHelpers == 1）专职后勤擦桌+磨芥末+紧急救茶，把最爽的端菜收钱留给玩家！
            // 第 2 位金牌帮手或雇佣临时工（AutoHelpers >= 2）再开启全自动帮端菜与全自动倒茶！
            if (AutoHelpers >= 2)
            {
                for (int i = 0; i < KitchenQueue.Count; i++)
                {
                    if (!KitchenQueue[i].Ready) continue;
                    var ord = KitchenQueue[i];
                    var best = FindMostUrgentSeatFor(ord.FishId);
                    if (best != null)
                    {
                        HelperTargetX = SeatNormX(best.SeatIndex);
                        KitchenQueue.RemoveAt(i);
                        ServeDishInternal(best, ord.FishId, clearServerTray: false);
                        FrameEvents.Add(new SushiEvent { Kind = "helper_act", SeatIndex = best.SeatIndex, Label = "帮手上菜" });
                        return;
                    }
                }
            }

            float teaRescueThreshold = AutoHelpers >= 2 ? 1.01f : 0.45f;
            for (int i = 0; i < SeatCount; i++)
            {
                if (Seats[i].State == SeatState.WaitingTea && !TeaPouring && Seats[i].Patience <= teaRescueThreshold)
                {
                    HelperTargetX = SeatNormX(i);
                    TeaPouring = true;
                    TeaSeatIndex = i;
                    TeaFill = 0.82f;
                    ReleaseTeaPour();
                    FrameEvents.Add(new SushiEvent { Kind = "helper_act", SeatIndex = i, Label = "学徒奉茶" });
                    return;
                }
            }
        }

        void SpawnGuestAt(BarSeat seat)
        {
            bool vip = _rng.NextDouble() < 0.22;
            seat.IsVip = vip;
            seat.GuestName = vip ? "★美食评委" : GuestNames[_rng.Next(GuestNames.Length)];
            seat.MaxPatience = vip ? 18f : 22f;
            seat.Patience = 1f;

            if (IsFirstNightTutorial && _ftueGuestsSpawned < 2)
            {
                // 首夜第 1 位食客必点鲜鱼寿司（先学会跑堂端菜），第 2 位必点绿茶（马上体验按住倒茶）
                int idx = _ftueGuestsSpawned++;
                if (idx == 0) AssignDishOrderToSeat(seat);
                else
                {
                    seat.State = SeatState.WaitingTea;
                    seat.OrderedFishId = "";
                }
                return;
            }

            if (_rng.NextDouble() < 0.36)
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
            MenuSlot chosen = null;
            // VIP 美食评委优先点今晚的「VIP 悬赏菜」（有库存即触发悬赏心愿单！）
            if (seat.IsVip && !VipBountyFulfilled && !string.IsNullOrEmpty(VipWantedFishId))
            {
                var vipSlot = FindMenuSlot(VipWantedFishId);
                if (vipSlot != null && vipSlot.Stock > 0) chosen = vipSlot;
            }
            if (chosen == null) chosen = PickAvailableMenuSlot(seat.IsVip);
            if (chosen == null)
            {
                seat.State = SeatState.Empty;
                seat.CooldownBeforeNext = 2.0f;
                return;
            }
            seat.State = SeatState.WaitingDish;
            seat.OrderedFishId = chosen.FishId;
            seat.Patience = 1f;
            seat.MaxPatience = seat.IsVip ? 20f : 24f;

            if (KitchenQueue.Count < 4)
            {
                bool isOpeningFirstDish = IsFirstNightTutorial && DishesServed == 0 && KitchenQueue.Count == 0;
                float dur = isOpeningFirstDish ? 1.45f : (seat.IsVip ? 3.0f : 2.5f);
                KitchenQueue.Add(new CookingOrder
                {
                    OrderId = _nextOrderId++,
                    SeatIndex = seat.SeatIndex,
                    FishId = chosen.FishId,
                    Progress = 0f,
                    Duration = dur,
                });
            }
        }

        void ServeDishToSeat(BarSeat seat)
        {
            ServeDishInternal(seat, seat.OrderedFishId, clearServerTray: true);
        }

        void ServeDishInternal(BarSeat seat, string fishId, bool clearServerTray)
        {
            MenuSlot slot = FindMenuSlot(fishId);
            int price = slot != null ? slot.UnitPrice : 36;
            if (slot != null && slot.Stock > 0)
            {
                slot.Stock--;
                var st = _progress.GetOrCreateStock(slot.FishId);
                if (st.Count > 0) st.Count--;
            }

            if (seat.Patience >= 0.35f || ComboWindowTimer > 0f) ServeCombo++;
            else ServeCombo = 1;
            ComboWindowTimer = 5.8f;

            // 多维收益加成采用加法叠加（防 14 天中后期指数通膨，同时保留每次连击爆单爽感！）
            float bonusAdd = 0f;
            bonusAdd += Math.Min(4, Math.Max(0, ServeCombo - 1)) * 0.03f;
            if (seat.Patience >= 0.55f) bonusAdd += 0.12f;
            bool isPartyDish = !string.IsNullOrEmpty(PartyFishId) && (fishId == PartyFishId || (PartyFishId == "reefshark" && fishId == "boss_shark"));
            if (isPartyDish) bonusAdd += 0.25f;
            if (!string.IsNullOrEmpty(SignatureFishId) && fishId == SignatureFishId) bonusAdd += 0.20f;
            if (IsFeverRush) bonusAdd += 0.35f;
            bonusAdd += (SeasoningPriceMult - 1.0f);
            float vipMult = seat.IsVip ? 1.35f : 1.0f;
            int earned = (int)Math.Round(price * (1.0f + bonusAdd) * vipMult);
            int likes = seat.IsVip ? 22 : (seat.Patience >= 0.55f ? 9 : 5);
            if (isPartyDish) likes += 6;

            // 满足今日 VIP 点名悬赏菜 → 额外爆赏 +180金 +35赞！
            bool hitVipBounty = seat.IsVip && !VipBountyFulfilled && !string.IsNullOrEmpty(VipWantedFishId) && fishId == VipWantedFishId;
            if (hitVipBounty)
            {
                VipBountyFulfilled = true;
                _progress.VipOrderFulfilledDay = _progress.Day;
                earned += GameDefs.VipWantedBonusGold;
                likes += GameDefs.VipWantedBonusLikes;
            }

            Wasabi = Math.Max(0f, Wasabi - 11f);
            NightGoldEarned += earned;
            NightLikesEarned += likes;
            DishesServed++;
            if (seat.IsVip) VipDelighted++;

            if (clearServerTray)
            {
                CarryingFishId = "";
                CarryingForSeat = -1;
            }
            seat.State = SeatState.Eating;
            seat.EatTimer = 3.2f;

            var def = GameDefs.FindFish(fishId);
            string comboTag = ServeCombo >= 2 ? $" {ServeCombo}连!" : "";
            FrameEvents.Add(new SushiEvent
            {
                Kind = hitVipBounty ? "vip_bounty" : "serve_dish",
                SeatIndex = seat.SeatIndex,
                Label = hitVipBounty ? $"VIP心愿达成！+{earned}金 ♥+{likes}" : $"+{earned}金 ♥+{likes}{comboTag}",
                GoldDelta = earned,
                LikesDelta = likes,
            });
            if (seat.IsVip || DishesServed % 3 == 1)
            {
                string post = $"{seat.GuestName}：「{def.DishName}太绝了！」♥+{likes}";
                _progress.AddCookstaPost($"第{_progress.Day}夜 · {post}");
                FrameEvents.Add(new SushiEvent
                {
                    Kind = "review",
                    SeatIndex = seat.SeatIndex,
                    Label = post,
                    LikesDelta = likes,
                });
            }
            _progress.AdvanceCommission(2, 1);
        }

        void CleanSeat(BarSeat seat)
        {
            seat.State = SeatState.Empty;
            seat.CooldownBeforeNext = IsFeverRush ? 1.35f : 2.3f;
            int cleanTip = IsFeverRush ? 15 : 10;
            NightGoldEarned += cleanTip;
            FrameEvents.Add(new SushiEvent
            {
                Kind = "clean",
                SeatIndex = seat.SeatIndex,
                Label = $"擦桌小费 +{cleanTip}金",
                GoldDelta = cleanTip,
            });
        }

        void FinishRush()
        {
            RushFinished = true;
            TeaPouring = false;
            TeaHolding = false;
            IsGrindingWasabi = false;
            CurrentTask = ServerTaskKind.Idle;
            _progress.Gold += NightGoldEarned;
            _progress.CookstaLikes += NightLikesEarned;
        }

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
            if (preferExpensive) return avail[0];
            if (!string.IsNullOrEmpty(SignatureFishId) && _rng.NextDouble() < 0.42)
            {
                for (int i = 0; i < avail.Count; i++)
                    if (avail[i].FishId == SignatureFishId) return avail[i];
            }
            return avail[_rng.Next(avail.Count)];
        }

        public MenuSlot FindMenuSlot(string fishId)
        {
            for (int i = 0; i < Menu.Count; i++)
                if (Menu[i].FishId == fishId) return Menu[i];
            return null;
        }

        // 精准匹配 bg_sushi_interior.png 四张实木高脚凳中心 X 坐标！
        static readonly float[] StoolNormXs = { 0.130f, 0.352f, 0.570f, 0.785f };
        public static float SeatNormX(int seatIndex) => StoolNormXs[Math.Max(0, Math.Min(StoolNormXs.Length - 1, seatIndex))];
    }
}
