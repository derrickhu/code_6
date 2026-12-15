using System;
using System.IO;
using System.Text.RegularExpressions;
using BlueDiver.Sim;
using NUnit.Framework;

namespace BlueDiver.Tests
{
    public sealed class BlueDiverSimTests
    {
        [Test]
        public void DiveSim_HarpoonCatch_ChestPerk_Airlift_And_RescueDrone_WorkDeterministically()
        {
            var p = new PlayerProgress();
            var sim = new DiveSim(p, seed: 42);
            Assert.Greater(sim.Fishes.Count, 15, "蓝洞三层生态应生成足量海洋鱼群");
            Assert.IsNotNull(sim.FindActiveBoss(), "百米深海必须刷新巨齿白鲨 Boss");
            Assert.GreaterOrEqual(sim.Reefs.Count, 8, "应生成实体珊瑚礁石障碍地形");
            Assert.GreaterOrEqual(sim.Updrafts.Count, 3, "应生成海底上升气泡洋流");

            // 1. 瞄准浅海鱼并捕获
            FishEntity target = null;
            for (int i = 0; i < sim.Fishes.Count; i++)
            {
                if (sim.Fishes[i].Def.Id == "clownfish") { target = sim.Fishes[i]; break; }
            }
            Assert.IsNotNull(target);
            for (int step = 0; step < 300 && target.Alive; step++)
            {
                float dx = target.X - sim.DiverX;
                float dy = target.Depth - sim.DiverDepth;
                sim.Step(0.05f, dx, dy, false);
                if (dx * dx + dy * dy < 16f) sim.FireHarpoon(dx, dy);
            }
            Assert.IsFalse(target.Alive, "小丑鱼应可被鱼叉正常捕获");
            Assert.GreaterOrEqual(sim.Bag.Count, 1, "捕获后应进入背包鱼获");

            // 2. 空运无人机清空负重并安全入库
            int moved = sim.AirliftCargoViaAd();
            Assert.GreaterOrEqual(moved, 1);
            Assert.AreEqual(0, sim.Bag.Count);
            Assert.AreEqual(moved, sim.BankedByAirlift.Count);

            // 3. 持续下潜触发沉船神兵箱与濒死救援
            bool openedChest = false;
            for (int step = 0; step < 4500 && sim.Outcome != DiveOutcome.NearDeathPrompt; step++)
            {
                if (sim.Outcome == DiveOutcome.WaitingChestPick)
                {
                    openedChest = true;
                    sim.PickAllChestPerksViaAd();
                }
                sim.Step(0.05f, 0f, 1f, true);
            }
            Assert.AreEqual(DiveOutcome.NearDeathPrompt, sim.Outcome, "氧气耗尽必须弹出濒死救援选择");
            if (openedChest) Assert.IsTrue(sim.HasLightning || sim.HasTwinBolt || sim.HasTurboFin || sim.HasSonarGold || sim.HasO2Boost || sim.HasIronShield);

            sim.RescueDroneReviveViaAd();
            Assert.AreEqual(DiveOutcome.Running, sim.Outcome);
            Assert.AreEqual(sim.MaxOxygen, sim.Oxygen, 0.1f);
            Assert.Greater(sim.InvulnTimer, 4.0f);
        }

        [Test]
        public void DiveSim_FreeAim_DiveKnife_SecondaryWeapons_ReefSlide_And_EscapePod_WorkFaithfully()
        {
            var p = new PlayerProgress();
            var sim = new DiveSim(p, seed: 77);

            // 1. 360度按住自由瞄准与缓时验证
            sim.SetAiming(true, 0.6f, 0.8f);
            Assert.IsTrue(sim.IsAiming);
            Assert.AreEqual(0.6f, sim.AimDirX, 0.02f);
            Assert.AreEqual(0.8f, sim.AimDirY, 0.02f);
            sim.SetAiming(false);

            // 2. 拾取浅海战术武器箱（钢丝网枪）并开火
            OceanProp weaponCrate = null;
            for (int i = 0; i < sim.Props.Count; i++)
                if (sim.Props[i].Kind == OceanPropKind.WeaponCrate) { weaponCrate = sim.Props[i]; break; }
            Assert.IsNotNull(weaponCrate, "浅海必须刷出战术副武器箱");

            for (int step = 0; step < 260 && !weaponCrate.Collected; step++)
            {
                sim.Step(0.05f, weaponCrate.X - sim.DiverX, weaponCrate.Depth - sim.DiverDepth, true);
            }
            Assert.IsTrue(weaponCrate.Collected, "游近应自动拾取战术副武器箱");
            Assert.AreNotEqual(SecondaryWeaponKind.None, sim.EquippedWeapon);
            int ammoBefore = sim.WeaponAmmo;
            Assert.IsTrue(sim.FireSecondaryWeapon(1f, 0f));
            Assert.AreEqual(ammoBefore - 1, sim.WeaponAmmo);
            for (int step = 0; step < 30; step++) sim.Step(0.05f, 0f, 0f, false);

            // 3. 近战潜水刀斩击验证
            Assert.IsTrue(sim.SwingKnife());
            Assert.Greater(sim.KnifeSwingTimer, 0f);
            Assert.IsFalse(sim.SwingKnife(), "冷却期间不应重复挥刀");

            // 4. 游近 44m 逃生舱并激活安全返航
            OceanProp pod = null;
            for (int i = 0; i < sim.Props.Count; i++)
                if (sim.Props[i].Kind == OceanPropKind.EscapePod) { pod = sim.Props[i]; break; }
            Assert.IsNotNull(pod, "必须配置紧急逃生舱");
            for (int step = 0; step < 800 && sim.NearEscapePod == null && sim.Outcome == DiveOutcome.Running; step++)
            {
                if (sim.Outcome == DiveOutcome.WaitingChestPick) sim.PickOneChestPerk(0);
                sim.Step(0.05f, pod.X - sim.DiverX, pod.Depth - sim.DiverDepth, false);
            }
            Assert.IsNotNull(sim.NearEscapePod, "游近逃生舱应检测到可用逃生舱");
            Assert.IsTrue(sim.ActivateNearestEscapePod());
            Assert.AreEqual(DiveOutcome.ReturnedSafely, sim.Outcome);
        }

        [Test]
        public void SushiSim_ManualMenuPortions_PhysicalServerRun_WasabiHalt_And_DoubleRevenue_WorkCleanly()
        {
            var p = new PlayerProgress { Gold = 260 };
            var tuna = p.GetOrCreateStock("tuna");
            tuna.Count = 6;
            tuna.TotalCaught = 6;
            tuna.BestStars = 3;
            var snapper = p.GetOrCreateStock("snapper");
            snapper.Count = 4;
            snapper.TotalCaught = 4;

            var sushi = new SushiSim(p, seed: 99);
            Assert.AreEqual(2, sushi.Menu.Count, "两种有库存鱼都应进入可选菜单");

            // 1. 营业前手动调整菜单份数（留 2 条蓝鳍金枪鱼在冰箱）
            Assert.IsTrue(sushi.AdjustMenuPortion("tuna", -2));
            Assert.AreEqual(4, sushi.FindMenuSlot("tuna").Stock);

            sushi.StartNightRush();

            // 2. 验证物理跑堂需要消耗奔跑时间与耐力（非瞬移）
            bool sawMoving = false;
            bool sawPickup = false;
            for (int step = 0; step < 1500 && !sushi.RushFinished; step++)
            {
                sushi.Step(0.05f);
                if (sushi.IsServerMoving) sawMoving = true;
                for (int e = 0; e < sushi.FrameEvents.Count; e++)
                    if (sushi.FrameEvents[e].Kind == "pickup_dish") sawPickup = true;

                if (sushi.Wasabi < 30f) sushi.SetGrindingWasabi(true);
                else if (sushi.Wasabi > 80f) sushi.SetGrindingWasabi(false);

                if (sushi.CurrentTask == ServerTaskKind.Idle)
                {
                    if (!sushi.TapKitchenPickupReady())
                    {
                        for (int s = 0; s < SushiSim.SeatCount; s++)
                        {
                            if (sushi.Seats[s].State == SeatState.DirtyPlate) { sushi.InteractSeat(s); break; }
                            if (sushi.Seats[s].State == SeatState.WaitingTea && !sushi.TeaPouring)
                            {
                                sushi.BeginTeaPour(s);
                                break;
                            }
                        }
                    }
                }
                if (sushi.TeaPouring && sushi.TeaFill >= 0.78f) sushi.ReleaseTeaPour();
            }

            Assert.IsTrue(sushi.RushFinished, "60 秒夜晚冲刺应准时打烊结算");
            Assert.IsTrue(sawMoving, "阿海必须真实物理奔跑跑堂");
            Assert.IsTrue(sawPickup, "阿海必须先跑到出餐口端起料理再送至食客");
            Assert.Greater(sushi.DishesServed, 0, "夜晚营业至少应售出寿司");
            Assert.Greater(sushi.NightGoldEarned, 0, "夜晚营业必须产出正金币收益");

            int goldBeforeDouble = p.Gold;
            int bonus = sushi.ClaimDoubleRevenueViaAd();
            Assert.AreEqual(sushi.NightGoldEarned, bonus);
            Assert.AreEqual(goldBeforeDouble + bonus, p.Gold);
        }

        [Test]
        public void GameDefs_AllEightSpecies_HaveUniqueDishSprites()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < GameDefs.FishCatalog.Length; i++)
            {
                var f = GameDefs.FishCatalog[i];
                Assert.IsFalse(string.IsNullOrEmpty(f.DishSprite), $"{f.Id} 缺少 DishSprite");
                Assert.IsTrue(seen.Add(f.DishSprite), $"料理贴图重复: {f.DishSprite} ({f.Id})，应保证一鱼一菜");
            }
            Assert.AreEqual(8, seen.Count, "8 种海洋鱼必须拥有 8 套独立专属料理手绘贴图");
        }

        [Test]
        public void Economy_14Day_ThreeArchetype_Progression_HasZeroInflationAndZeroSoftLock()
        {
            int[] dailyAds = { 0, 6, 10 };
            int[] finalGold = new int[3];
            int[] finalGearSum = new int[3];

            for (int a = 0; a < dailyAds.Length; a++)
            {
                var p = new PlayerProgress();
                for (int day = 1; day <= 14; day++)
                {
                    int baseCatch = 5 + p.CargoLevel * 2;
                    for (int c = 0; c < baseCatch; c++)
                    {
                        string fid = p.SuitLevel >= 3 && c % 4 == 0 ? "reefshark"
                                   : p.SuitLevel >= 2 && c % 2 == 0 ? "tuna"
                                   : "snapper";
                        var st = p.GetOrCreateStock(fid);
                        st.Count++;
                        st.TotalCaught++;
                        st.BestStars = 3;
                    }
                    var sushi = new SushiSim(p, seed: 1000 + day * 17 + a);
                    if (dailyAds[a] >= 6) sushi.HireTempServerViaAd();
                    sushi.StartNightRush();
                    for (int step = 0; step < 1500 && !sushi.RushFinished; step++)
                    {
                        sushi.Step(0.05f);
                        if (sushi.Wasabi < 25f) sushi.SetGrindingWasabi(true);
                        else if (sushi.Wasabi > 85f) sushi.SetGrindingWasabi(false);
                        if (sushi.CurrentTask == ServerTaskKind.Idle)
                        {
                            if (!sushi.TapKitchenPickupReady())
                            {
                                for (int s = 0; s < SushiSim.SeatCount; s++)
                                {
                                    if (sushi.Seats[s].State == SeatState.WaitingTea && !sushi.TeaPouring)
                                    {
                                        sushi.BeginTeaPour(s);
                                        break;
                                    }
                                    if (sushi.Seats[s].State == SeatState.DirtyPlate)
                                    {
                                        sushi.InteractSeat(s);
                                        break;
                                    }
                                }
                            }
                        }
                        if (sushi.TeaPouring && sushi.TeaFill >= 0.80f) sushi.ReleaseTeaPour();
                    }
                    if (dailyAds[a] >= 6) sushi.ClaimDoubleRevenueViaAd();
                    if (dailyAds[a] >= 10) p.Gold += 260;

                    for (int tries = 0; tries < 6; tries++)
                    {
                        int srvCost = GameDefs.GetPermanentServerCost(p.PermanentServers);
                        if (srvCost > 0 && p.Gold >= srvCost)
                        {
                            p.Gold -= srvCost;
                            p.PermanentServers++;
                            continue;
                        }
                        GearKind bestK = GearKind.OxygenTank;
                        int bestCost = int.MaxValue;
                        for (int gi = 0; gi < 4; gi++)
                        {
                            var gk = (GearKind)gi;
                            int c = GameDefs.GetGearUpgradeCost(gk, p.GetGearLevel(gk));
                            if (c > 0 && c < bestCost) { bestCost = c; bestK = gk; }
                        }
                        if (bestCost <= p.Gold)
                        {
                            p.Gold -= bestCost;
                            p.SetGearLevel(bestK, p.GetGearLevel(bestK) + 1);
                            continue;
                        }
                        bool upgradedDish = false;
                        for (int si = 0; si < p.Stocks.Count; si++)
                        {
                            var st = p.Stocks[si];
                            var def = GameDefs.FindFish(st.FishId);
                            int dc = GameDefs.GetDishUpgradeCost(def, st.DishLevel);
                            if (dc > 0 && p.Gold >= dc)
                            {
                                p.Gold -= dc;
                                st.DishLevel++;
                                upgradedDish = true;
                                break;
                            }
                        }
                        if (!upgradedDish) break;
                    }
                    p.Day++;
                }

                finalGold[a] = p.Gold;
                finalGearSum[a] = p.O2Level + p.SuitLevel + p.CargoLevel + p.HarpoonLevel;
                Assert.GreaterOrEqual(finalGearSum[a], 8, $"画像{a} 14天装备总等级不能停滞");
                Assert.Less(finalGold[a], 100000, $"画像{a} 14天金币不应出现指数通膨");
            }

            Assert.GreaterOrEqual(finalGearSum[1], finalGearSum[0]);
            Assert.GreaterOrEqual(finalGearSum[2], finalGearSum[1]);
        }

        [Test]
        public void WeaponWorkshop_CommissionChain_And_DivePickups_WorkDeterministically()
        {
            var p = new PlayerProgress { Gold = 700 };

            // 1. 永久锻造钢丝捕鱼网并自动装配进局内潜海
            Assert.IsFalse(p.IsWeaponCrafted(SecondaryWeaponKind.NetGun));
            Assert.IsTrue(p.CraftOrEquipWeapon(SecondaryWeaponKind.NetGun));
            Assert.IsTrue(p.IsWeaponCrafted(SecondaryWeaponKind.NetGun));
            Assert.AreEqual(SecondaryWeaponKind.NetGun, p.EquippedLoadoutWeapon);
            Assert.AreEqual(700 - GameDefs.GetWeaponCraftCost(SecondaryWeaponKind.NetGun), p.Gold);

            var sim = new DiveSim(p, seed: 303);
            Assert.AreEqual(SecondaryWeaponKind.NetGun, sim.EquippedWeapon, "已锻造装配的副武器应自动带入下一次潜海");
            Assert.Greater(sim.WeaponAmmo, 0);

            // 2. 拾取海底调味料箱与弹药箱
            OceanProp ingBox = null;
            OceanProp ammoBox = null;
            for (int i = 0; i < sim.Props.Count; i++)
            {
                if (ingBox == null && sim.Props[i].Kind == OceanPropKind.IngredientBox) ingBox = sim.Props[i];
                if (ammoBox == null && sim.Props[i].Kind == OceanPropKind.AmmoBox) ammoBox = sim.Props[i];
            }
            Assert.IsNotNull(ingBox, "蓝洞必须生成海底调味料箱");
            Assert.IsNotNull(ammoBox, "蓝洞必须生成战术弹药补给箱");

            for (int step = 0; step < 320 && !ingBox.Collected; step++)
                sim.Step(0.05f, ingBox.X - sim.DiverX, ingBox.Depth - sim.DiverDepth, true);
            Assert.IsTrue(ingBox.Collected, "游近应自动拾取海底调味料箱");
            Assert.GreaterOrEqual(sim.SeasoningsCollected, 1);

            // 3. 船长委托链推进与领奖
            p.AdvanceCommission(0, 3);
            Assert.IsTrue(p.CanClaimCommission());
            int goldBefore = p.Gold;
            int reward = p.ClaimCurrentCommission();
            Assert.AreEqual(GameDefs.Commissions[0].RewardGold, reward);
            Assert.AreEqual(goldBefore + reward, p.Gold);
            Assert.AreEqual(1, p.CommissionIndex);
        }

        [Test]
        public void SushiSim_FourStoolAlignment_PartyNight_And_SeasoningBoost_WorkCleanly()
        {
            Assert.AreEqual(4, SushiSim.SeatCount, "吧台座位数必须与 bg_sushi_interior.png 四张实木高脚凳严格一致");
            Assert.AreEqual(0.130f, SushiSim.SeatNormX(0), 0.002f);
            Assert.AreEqual(0.785f, SushiSim.SeatNormX(3), 0.002f);

            // 第 3 天为蓝鳍金枪鱼祭典（tuna 1.5x），叠加 2 瓶海底调味料（+24%）
            var p = new PlayerProgress { Day = 3, Gold = 100, SeasoningStock = 2 };
            var tuna = p.GetOrCreateStock("tuna");
            tuna.Count = 6;
            tuna.TotalCaught = 6;
            tuna.BestStars = 3;

            var sushi = new SushiSim(p, seed: 505);
            Assert.AreEqual("tuna", sushi.PartyFishId);
            sushi.StartNightRush();
            Assert.AreEqual(2, sushi.SeasoningsUsedTonight);
            Assert.AreEqual(0, p.SeasoningStock, "开业后自动消耗库存调味料入菜");
            Assert.AreEqual(1.24f, sushi.SeasoningPriceMult, 0.001f);

            for (int step = 0; step < 1500 && !sushi.RushFinished; step++)
            {
                sushi.Step(0.05f);
                if (sushi.Wasabi < 30f) sushi.SetGrindingWasabi(true);
                else if (sushi.Wasabi > 80f) sushi.SetGrindingWasabi(false);
                if (sushi.CurrentTask == ServerTaskKind.Idle && !sushi.TapKitchenPickupReady())
                {
                    for (int s = 0; s < SushiSim.SeatCount; s++)
                    {
                        if (sushi.Seats[s].State == SeatState.WaitingTea && !sushi.TeaPouring) { sushi.BeginTeaPour(s); break; }
                        if (sushi.Seats[s].State == SeatState.DirtyPlate) { sushi.InteractSeat(s); break; }
                    }
                }
                if (sushi.TeaPouring && sushi.TeaFill >= 0.78f) sushi.ReleaseTeaPour();
            }
            Assert.IsTrue(sushi.RushFinished);
            Assert.Greater(p.CookstaFeed.Count, 0, "夜晚售出寿司应自动生成 Cooksta 实时动态点评");
        }

        [Test]
        public void Day1Ftue_TrueHoldTeaPour_TargetLockOn_And_SafeReturnGate_WorkCleanly()
        {
            // 1. 首日潜海锁定最近鱼 + 移动追踪 + 满3条开启安全返航
            var p = new PlayerProgress();
            var dive = new DiveSim(p, seed: 123);
            Assert.IsTrue(dive.IsFirstDayTutorial);
            Assert.IsFalse(dive.HasMovedEver);
            Assert.IsFalse(dive.IsSafeReturnAvailable, "首潜 7.5m 未满 3 条鱼且不在水面/逃生舱时，应处于深水状态");
            Assert.IsNotNull(dive.LockedTargetFish, "首潜入水附近应存在可锁定的浅海鱼");

            dive.Step(0.05f, 0.8f, 0f, false);
            Assert.IsTrue(dive.HasMovedEver);

            // 捕获 3 条浅海鱼 → 立即解锁安全返航
            int guard = 0;
            while (dive.Bag.Count < 3 && guard < 600)
            {
                guard++;
                var t = dive.FindNearestAimTarget(12f);
                if (t == null) break;
                float dx = t.X - dive.DiverX;
                float dy = t.Depth - dive.DiverDepth;
                dive.Step(0.05f, dx, dy, false);
                if (dx * dx + dy * dy < 16f) dive.FireHarpoon(dx, dy);
            }
            Assert.GreaterOrEqual(dive.Bag.Count, 3, "首潜应能顺利捕获 3 条浅海鱼");
            Assert.IsTrue(dive.IsSafeReturnAvailable, "首潜满 3 条鱼后应自动开启安全返航");

            // 2. 首夜寿司屋：第1客点菜、第2客点绿茶 + 真实按住倒茶松手停倒
            var stock = p.GetOrCreateStock("clownfish");
            stock.Count = 6;
            stock.TotalCaught = 6;
            p.TutorialStep = 3;
            var sushi = new SushiSim(p, seed: 456);
            Assert.IsTrue(sushi.IsFirstNightTutorial);
            sushi.StartNightRush();

            int teaSeat = -1;
            bool sawCookingProg = false;
            for (int step = 0; step < 300 && teaSeat < 0; step++)
            {
                sushi.Step(0.05f);
                for (int s = 0; s < SushiSim.SeatCount; s++)
                {
                    if (sushi.GetSeatCookingProgress(s) >= 0f) sawCookingProg = true;
                    if (sushi.Seats[s].State == SeatState.WaitingTea) { teaSeat = s; break; }
                }
            }
            Assert.IsTrue(sawCookingProg, "应能查询等待中菜品的切鱼进度以提供即时反馈");
            Assert.GreaterOrEqual(teaSeat, 0, "首夜第二位食客应点绿茶以便教学按住倒茶");

            // waitForHold=true：未按住前茶水保持 0%，按住后稳步升至金区 [0.72, 0.90]，松手拿完美小费！
            Assert.IsTrue(sushi.BeginTeaPour(teaSeat, waitForHold: true));
            Assert.IsFalse(sushi.TeaHolding);
            for (int i = 0; i < 10; i++) sushi.Step(0.05f);
            Assert.AreEqual(0f, sushi.TeaFill, 0.001f, "松手等待按压期间茶水不得自动溢出");

            sushi.SetTeaHolding(true);
            for (int i = 0; i < 28 && sushi.TeaFill < 0.80f; i++) sushi.Step(0.05f);
            Assert.GreaterOrEqual(sushi.TeaFill, 0.72f);
            Assert.LessOrEqual(sushi.TeaFill, 0.90f);
            int tip = sushi.ReleaseTeaPour();
            Assert.GreaterOrEqual(tip, 45, "在金色区间松手必须获得完美泡茶小费");
            Assert.AreEqual(1, sushi.PerfectTeas);
        }

        [Test]
        public void FlowV160_SingleHandAutoFire_FeverRush_SignatureDish_And_OfflineFishFarm_WorkCleanly()
        {
            // 1. v2.0.0 默认关闭自动射叉（主动狩猎），手动开启辅助锁射后才自动射叉！
            var p = new PlayerProgress();
            var diveDefault = new DiveSim(p, seed: 160);
            Assert.IsFalse(diveDefault.AutoFireEnabled, "v2.0.0 默认必须为手动主动狩猎，绝不无脑自动打鱼");
            for (int step = 0; step < 30; step++)
            {
                diveDefault.Step(0.05f, 0f, 0f, false);
                for (int e = 0; e < diveDefault.FrameEvents.Count; e++)
                    Assert.AreNotEqual("auto_fire", diveDefault.FrameEvents[e].Kind, "关闭辅助锁射时严禁自动发射鱼叉");
            }
            p.AutoAimFireEnabled = true;
            var dive = new DiveSim(p, seed: 160);
            Assert.IsTrue(dive.AutoFireEnabled);
            bool sawAutoFire = false;
            for (int step = 0; step < 35 && !sawAutoFire; step++)
            {
                dive.Step(0.05f, 0f, 0f, false);
                for (int e = 0; e < dive.FrameEvents.Count; e++)
                    if (dive.FrameEvents[e].Kind == "auto_fire") sawAutoFire = true;
            }
            Assert.IsTrue(sawAutoFire, "手动开启辅助锁射后停顿在锁鱼范围内应自动发射鱼叉");

            // 2. 离线海湾养鱼场：三星鱼留种 → 次日/离线自动产出鲜鱼并可双倍收获
            var tuna = p.GetOrCreateStock("tuna");
            tuna.Count = 3;
            tuna.TotalCaught = 3;
            tuna.BestStars = 3;
            p.Day = 2;
            p.LastFarmClaimUnixSec = 100000L;
            long laterUnix = 100000L + 3600L; // 1 小时离线 = 4 条 + 次日晨红利 2 条 = 6 条
            int pending = p.GetPendingFarmFishCount(laterUnix);
            Assert.GreaterOrEqual(pending, 5, "三星蓝鳍金枪鱼留种后应产出离线与次日晨鲜鱼");
            int countBefore = tuna.Count;
            int harvested = p.HarvestFishFarm(laterUnix, 2, out string farmMsg);
            Assert.AreEqual(pending * 2, harvested);
            Assert.AreEqual(countBefore + harvested, tuna.Count);
            Assert.IsFalse(string.IsNullOrEmpty(farmMsg));
            Assert.AreEqual(0, p.GetPendingFarmFishCount(laterUnix), "收鱼后待收数应归零");

            // 3. 160 金首雇兼职小学徒 + 招牌力推 + 最后 15 秒深夜爆单狂热 (Fever)
            Assert.AreEqual(160, GameDefs.GetPermanentServerCost(0), "首位兼职小学徒门槛应降至 160 金实现第 1 晚结束即可减负");
            var sushi = new SushiSim(p, seed: 160);
            Assert.IsTrue(sushi.SetSignatureDish("tuna"));
            Assert.AreEqual("tuna", sushi.SignatureFishId);
            sushi.StartNightRush();
            bool sawFever = false;
            for (int step = 0; step < 1500 && !sushi.RushFinished; step++)
            {
                sushi.Step(0.05f);
                for (int e = 0; e < sushi.FrameEvents.Count; e++)
                    if (sushi.FrameEvents[e].Kind == "fever_start") sawFever = true;
            }
            Assert.IsTrue(sawFever, "营业最后 15 秒必须触发深夜爆单狂热事件");
        }

        [Test]
        public void FlowV163_SingleHandEvadeDodge_CatchStreak_FeverWasabiSurge_And_ApprenticeRoles_WorkCleanly()
        {
            // 1. 中深层补密鱼群 + 单手横向急甩触发极限闪避子弹时间（无需按冲刺键！）
            var p = new PlayerProgress { Day = 3, SuitLevel = 3, HarpoonLevel = 3, O2Level = 3 };
            var dive = new DiveSim(p, seed: 163);
            Assert.GreaterOrEqual(dive.Fishes.Count, 40, "补密后三层海域总鱼群应 >= 40 消除空水期");

            // 下潜至中层 46m（黄金狮鱼真实栖息层，避开上升洋流柱），验证单手垂直红线急甩触发极限闪避（无需按冲刺键！）
            dive.AutoFireEnabled = false;
            for (int k = 0; k < 350 && dive.DiverDepth < 46f; k++)
            {
                if (dive.Outcome == DiveOutcome.WaitingChestPick) dive.PickOneChestPerk(0);
                dive.Step(0.05f, 0.35f, 1f, false);
            }
            Assert.GreaterOrEqual(dive.DiverDepth, 45f);

            FishEntity predator = null;
            for (int i = 0; i < dive.Fishes.Count; i++)
                if (dive.Fishes[i].Def.Id == "lionfish" && dive.Fishes[i].Alive) { predator = dive.Fishes[i]; break; }
            Assert.IsNotNull(predator);
            predator.X = Math.Max(-DiveSim.WorldHalfWidth + 1f, dive.DiverX - 2.0f);
            predator.Depth = dive.DiverDepth;
            predator.TelegraphTimer = 0.20f;
            predator.ChargeDirX = 1f;
            predator.ChargeDirY = 0f;
            dive.Step(0.05f, 0f, 1.0f, dashHeld: false);
            Assert.Greater(dive.DodgeSlowMoTimer, 0.5f, "单手垂直红线急甩必须无需按冲刺键即可触发极限闪避子弹时间");
            Assert.IsTrue(dive.CounterCritReady, "极限闪避后必须激活下击 2x 反杀暴击");

            // 2. 潜海连捕 Streak（连续捕获 3 条鱼 → Streak=3 且触发珍珠红利）
            var dive2 = new DiveSim(new PlayerProgress { HarpoonLevel = 3 }, seed: 164);
            int caught = 0;
            int pearlBefore = dive2.BonusPearlGold;
            for (int i = 0; i < dive2.Fishes.Count && caught < 3; i++)
            {
                var f = dive2.Fishes[i];
                if (!f.Alive || f.Def.Id != "clownfish") continue;
                f.X = dive2.DiverX + 1.5f;
                f.Depth = dive2.DiverDepth;
                f.Hp = 1;
                dive2.FireHarpoon(1f, 0f);
                for (int s = 0; s < 15 && f.Alive; s++) dive2.Step(0.05f, 0f, 0f, false);
                if (!f.Alive) caught++;
                for (int s = 0; s < 10; s++) dive2.Step(0.05f, 0f, 0f, false);
            }
            Assert.AreEqual(3, caught);
            Assert.GreaterOrEqual(dive2.CatchStreak, 3, "连续捕鱼应累加连捕连击");
            Assert.Greater(dive2.BonusPearlGold, pearlBefore, "3 连捕应额外触发深海珍珠金币奖励");

            // 3. 夜场：首夜 1.5s 快速首单 + 160金小学徒不抢端菜 + 狂热开启自动补芥末
            var pNight = new PlayerProgress { Day = 2, PermanentServers = 1 };
            var st = pNight.GetOrCreateStock("tuna");
            st.Count = 12;
            st.TotalCaught = 12;
            var sushi = new SushiSim(pNight, seed: 163);
            sushi.StartNightRush();
            // 空跑 15 秒只靠 1 位小学徒：不抢端菜（DishesServed == 0）
            for (int s = 0; s < 300; s++) sushi.Step(0.05f);
            Assert.AreEqual(0, sushi.DishesServed, "首位 160 金小学徒专责后勤擦桌与磨芥末，不应隐形抢夺玩家端菜爽感");

            // 狂热启动（TimeRemaining <= 15s）自动补足芥末且满耐力，零罢工
            bool sawFever = false;
            float wasabiAtFever = 0f;
            for (int s = 0; s < 1000 && !sushi.RushFinished && !sawFever; s++)
            {
                sushi.Step(0.05f);
                for (int e = 0; e < sushi.FrameEvents.Count; e++)
                    if (sushi.FrameEvents[e].Kind == "fever_start") { sawFever = true; wasabiAtFever = sushi.Wasabi; }
            }
            Assert.IsTrue(sawFever);
            Assert.GreaterOrEqual(wasabiAtFever, 28f, "狂热启动必须自动补足芥末保证最后 15 秒高潮不卡停");
        }

        [Test]
        public void FlowV200_TapSnipe_RadarTarget_LowO2Alert_DirectPassServe_And_WasabiRub_WorkCleanly()
        {
            // 1. 存档 SchemaVersion 3 -> 4 自动迁移关闭无脑自动打鱼
            var legacy = new PlayerProgress { SchemaVersion = 3, AutoAimFireEnabled = true };
            legacy.MigrateIfNeeded();
            Assert.IsFalse(legacy.AutoAimFireEnabled, "旧档迁移到 v2.0.0 应切回手动主动狩猎默认模式");
            Assert.AreEqual(4, legacy.SchemaVersion);

            // 2. 直接点鱼发射 + 空间雷达指引 + 低氧清晰警报事件
            var p = new PlayerProgress { Day = 2, Gold = 100 };
            var dive = new DiveSim(p, seed: 200);
            Assert.IsFalse(dive.AutoFireEnabled);
            Assert.IsTrue(dive.FindRadarTarget(out string radarLbl, out _, out _, out bool urgent, out _), "潜海应始终有清晰空间雷达目标指引");
            Assert.IsFalse(string.IsNullOrEmpty(radarLbl));
            Assert.IsFalse(urgent, "满氧空箱时雷达应指向高价值猎物或宝箱");

            var target = dive.FindNearestAimTarget(8f);
            Assert.IsNotNull(target);
            Assert.IsTrue(dive.TryTapFireAtWorldPos(target.X + 0.3f, target.Depth - 0.2f), "点击鱼体附近应自动吸附并主动发射鱼叉");

            // 持续消耗氧气直到触发 low_o2 警报且雷达切换为救命撤退模式
            bool sawLowO2 = false;
            for (int s = 0; s < 1600 && !sawLowO2 && dive.Outcome == DiveOutcome.Running; s++)
            {
                if (dive.Outcome == DiveOutcome.WaitingChestPick) dive.PickOneChestPerk(0);
                dive.Step(0.05f, 0f, 0.2f, true);
                for (int e = 0; e < dive.FrameEvents.Count; e++)
                    if (dive.FrameEvents[e].Kind == "low_o2") sawLowO2 = true;
            }
            Assert.IsTrue(sawLowO2, "氧气低于 30% 时必须发出明确 low_o2 警示事件杜绝无声暴毙");
            Assert.IsTrue(dive.FindRadarTarget(out _, out _, out _, out bool urgentSave, out _));
            Assert.IsTrue(urgentSave, "低氧状态下空间雷达必须自动切换为指向氧贝/逃生舱/水面救命指引");

            // 3. 寿司屋桧木出餐台直点传菜 + 即时搓磨山葵板（0ms响应） + 升级牵引计算
            var p2 = new PlayerProgress { Day = 2, Gold = 350 };
            var st = p2.GetOrCreateStock("snapper");
            st.Count = 8;
            st.TotalCaught = 8;
            Assert.IsTrue(p2.GetNextUpgradeHook(out string upLbl, out int missGold, out bool canAfford));
            Assert.IsFalse(string.IsNullOrEmpty(upLbl));
            Assert.IsTrue(canAfford && missGold == 0, "350 金币应可明确提示可升级下级装备");

            var sushi = new SushiSim(p2, seed: 200);
            sushi.StartNightRush();
            bool servedViaPass = false;
            for (int s = 0; s < 600 && !servedViaPass; s++)
            {
                sushi.Step(0.05f);
                for (int q = 0; q < sushi.KitchenQueue.Count; q++)
                {
                    if (sushi.KitchenQueue[q].Ready)
                    {
                        Assert.IsTrue(sushi.TapPassOrder(q), "直点出餐台就绪盘应立即端菜冲向匹配食客");
                        servedViaPass = true;
                        break;
                    }
                }
            }
            Assert.IsTrue(servedViaPass, "应能通过直点桧木出餐台槽位完成端菜分发");
            for (int s = 0; s < 40; s++) sushi.Step(0.05f);
            Assert.GreaterOrEqual(sushi.DishesServed, 1);
            Assert.Greater(sushi.ComboWindowTimer, 0f, "上菜后应激活连击时间窗");

            // 即时搓磨山葵板立刻补充芥末（无需等待小人先走过去！）
            float beforeW = sushi.Wasabi;
            sushi.BoostWasabiRub(15f);
            Assert.Greater(sushi.Wasabi, beforeW, "搓磨山葵擦板应即时恢复芥末余量");
        }

        [Test]
        public void StaticHygiene_NoTrademarkStrings_NoEmojiOrBracketAdTags_InRuntimeCode()
        {
            string scriptsDir = Path.Combine(UnityEngine.Application.dataPath, "Scripts");
            Assert.IsTrue(Directory.Exists(scriptsDir));
            var banned = new Regex(@"(戴夫|班乔|柯布拉|🎬|💰|❤️|\[视频\]|\[广告\])");
            foreach (string file in Directory.GetFiles(scriptsDir, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains("/Editor/")) continue;
                string txt = File.ReadAllText(file);
                var m = banned.Match(txt);
                Assert.IsFalse(m.Success, $"运行时代码 {Path.GetFileName(file)} 含违禁词/表情/方括号广告标签: {m.Value}");
            }
        }
    }
}
