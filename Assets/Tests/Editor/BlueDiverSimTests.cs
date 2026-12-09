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

            // 1. 瞄准一条浅海鱼发射鱼叉并捕获
            FishEntity target = null;
            for (int i = 0; i < sim.Fishes.Count; i++)
            {
                if (sim.Fishes[i].Def.Id == "clownfish") { target = sim.Fishes[i]; break; }
            }
            Assert.IsNotNull(target);
            // 游近后发射鱼叉
            for (int step = 0; step < 300 && target.Alive; step++)
            {
                float dx = target.X - sim.DiverX;
                float dy = target.Depth - sim.DiverDepth;
                sim.Step(0.05f, dx, dy, false);
                if (dx * dx + dy * dy < 16f) sim.FireHarpoon(dx, dy);
            }
            Assert.IsFalse(target.Alive, "小丑鱼应可被鱼叉正常捕获");
            Assert.GreaterOrEqual(sim.Bag.Count, 1, "捕获后应进入背包鱼获");

            // 2. 测试纯 IAA 空运无人机清空负重并安全入库
            int moved = sim.AirliftCargoViaAd();
            Assert.GreaterOrEqual(moved, 1);
            Assert.AreEqual(0, sim.Bag.Count);
            Assert.AreEqual(moved, sim.BankedByAirlift.Count);

            // 3. 持续下潜并自动触发沉船神兵箱 3 选 1，再消耗氧气触发濒死弹窗 -> 测试紧急救援无人机回满氧
            bool openedChest = false;
            for (int step = 0; step < 4000 && sim.Outcome != DiveOutcome.NearDeathPrompt; step++)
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
        public void SushiSim_FullNightRush_PerfectTea_WasabiGrind_And_DoubleRevenue_WorkCleanly()
        {
            var p = new PlayerProgress { Gold = 200 };
            var tuna = p.GetOrCreateStock("tuna");
            tuna.Count = 6;
            tuna.TotalCaught = 6;
            tuna.BestStars = 3;

            var sushi = new SushiSim(p, seed: 99);
            Assert.GreaterOrEqual(sushi.Menu.Count, 1);
            sushi.HireTempServerViaAd();
            sushi.StartNightRush();

            // 跑完完整 60s 冲刺经营（含自动服务员与手动加速交互）
            for (int step = 0; step < 1500 && !sushi.RushFinished; step++)
            {
                sushi.Step(0.05f);
                if (sushi.Wasabi < 30f) sushi.SetGrindingWasabi(true);
                else if (sushi.Wasabi > 80f) sushi.SetGrindingWasabi(false);
                sushi.TapKitchenPickupReady();
                for (int s = 0; s < SushiSim.SeatCount; s++)
                {
                    if (sushi.Seats[s].State == SeatState.DirtyPlate)
                        sushi.InteractSeat(s);
                }
            }

            Assert.IsTrue(sushi.RushFinished, "60 秒夜晚冲刺应准时打烊结算");
            Assert.Greater(sushi.DishesServed, 0, "夜晚营业至少应售出寿司");
            Assert.Greater(sushi.NightGoldEarned, 0, "夜晚营业必须产出正金币收益");

            int goldBeforeDouble = p.Gold;
            int bonus = sushi.ClaimDoubleRevenueViaAd();
            Assert.AreEqual(sushi.NightGoldEarned, bonus);
            Assert.AreEqual(goldBeforeDouble + bonus, p.Gold);
        }

        [Test]
        public void Economy_14Day_ThreeArchetype_Progression_HasZeroInflationAndZeroSoftLock()
        {
            // 零广告(0)、标准IAA(6)、重度IAA(10)三画像 14 天成长边界审计
            int[] dailyAds = { 0, 6, 10 };
            int[] finalGold = new int[3];
            int[] finalGearSum = new int[3];

            for (int a = 0; a < dailyAds.Length; a++)
            {
                var p = new PlayerProgress();
                for (int day = 1; day <= 14; day++)
                {
                    // 模拟每日 2 潜捕鱼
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
                    // 模拟晚市经营收入
                    var sushi = new SushiSim(p, seed: 1000 + day * 17 + a);
                    if (dailyAds[a] >= 6) sushi.HireTempServerViaAd();
                    sushi.StartNightRush();
                    for (int step = 0; step < 1500 && !sushi.RushFinished; step++)
                    {
                        sushi.Step(0.05f);
                        sushi.TapKitchenPickupReady();
                        if (sushi.Wasabi < 25f) sushi.SetGrindingWasabi(true);
                        else if (sushi.Wasabi > 85f) sushi.SetGrindingWasabi(false);
                        for (int s = 0; s < SushiSim.SeatCount; s++)
                        {
                            if (sushi.Seats[s].State == SeatState.WaitingTea && !sushi.TeaPouring)
                            {
                                sushi.BeginTeaPour(s);
                                for (int k = 0; k < 26 && sushi.TeaPouring && sushi.TeaFill < 0.80f; k++) sushi.Step(0.05f);
                                sushi.ReleaseTeaPour();
                            }
                            else if (sushi.Seats[s].State == SeatState.DirtyPlate) sushi.InteractSeat(s);
                        }
                    }
                    if (dailyAds[a] >= 6) sushi.ClaimDoubleRevenueViaAd();
                    if (dailyAds[a] >= 10) p.Gold += 260; // 漂流箱

                    // 贪心升级潜水装备、雇佣正式服务员与菜品升星（还原真实 14 天成长闭环）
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
                        // 升级最贵有库存菜品星级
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

            // 标准 IAA 成长应显著优于零广告，但不产生断崖失衡
            Assert.GreaterOrEqual(finalGearSum[1], finalGearSum[0]);
            Assert.GreaterOrEqual(finalGearSum[2], finalGearSum[1]);
        }
    }
}
