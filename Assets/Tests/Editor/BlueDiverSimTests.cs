using BlueDiver.Sim;
using NUnit.Framework;

namespace BlueDiver.Tests
{
    /// <summary>
    /// 《暗潮摸金船》纯 C# 确定性核心仿真与纯 IAA 经济闭环单元测试（100% 无 UnityEngine 依赖）。
    /// 覆盖：俄方块旋转与拼格、引擎占格缩减、应急吊篮 +4 格、环形指针暴击打捞、
    /// 怨气召怪、声呐震怪、灯塔撤离、船毁护金 IAA 闭环、回港黑市鉴宝与秘箱撬锁、船坞与海域推进。
    /// </summary>
    public sealed class BlueDiverSimTests
    {
        [Test]
        public void CargoHold_PolyominoRotationAndEngineCellConstraints_WorkAccurately()
        {
            // Lv1 货舱 4x4 (16格)，Lv1 引擎占右下 2 格 (2,0) 与 (3,0) -> 可用 14 格
            var hold = new CargoHoldGrid(cargoLevel: 1, engineLevel: 1);
            Assert.AreEqual(4, hold.Cols);
            Assert.AreEqual(4, hold.Rows);
            Assert.AreEqual(14, hold.GetTotalUsableCells());
            Assert.IsTrue(hold.IsEngineCell(3, 0));
            Assert.IsTrue(hold.IsEngineCell(2, 0));

            // Lv3 引擎浓缩为 1 格 -> 净腾出 1 格宝物空间！
            var holdLv3Eng = new CargoHoldGrid(cargoLevel: 1, engineLevel: 3);
            Assert.AreEqual(15, holdLv3Eng.GetTotalUsableCells());
            Assert.IsTrue(holdLv3Eng.IsEngineCell(3, 0));
            Assert.IsFalse(holdLv3Eng.IsEngineCell(2, 0));

            // 放不进引擎格
            var crown = hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, false); // 2x3
            Assert.IsFalse(hold.CanPlace(crown.Def, 0, 2, 0));

            // 旋转 90° 后变成 3x2，放进顶部 (0,2) 成功
            Assert.IsTrue(hold.TryPlace(crown, 0, 2, 1));
            Assert.AreEqual(6, hold.GetOccupiedLootCells());
            Assert.AreEqual(19800, hold.ComputeTotalEstimatedValue());
            Assert.IsTrue(hold.HasMythicLoot());

            // 放不下重叠件
            var orb = hold.CreateUnplacedItem(GameDefs.FindLoot("abyss_pearl"), 13800, false); // 2x2
            Assert.IsFalse(hold.CanPlace(orb.Def, 0, 0, 2));
            // 放进左下角 (0,0) 刚好不撞引擎也不撞王冠
            Assert.IsTrue(hold.TryPlace(orb, 0, 0, 0));
            Assert.AreEqual(10, hold.GetOccupiedLootCells());
            Assert.AreEqual(4, hold.GetFreeCellCount());
        }

        [Test]
        public void CargoHold_EmergencyBasketAd_Unlocks4ExtraCellsForMythicLoot()
        {
            var hold = new CargoHoldGrid(cargoLevel: 1, engineLevel: 1); // 14 usable cells
            var crown1 = hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, false);
            var crown2 = hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, false);
            Assert.IsTrue(hold.TryAutoFit(crown1));
            Assert.IsTrue(hold.TryAutoFit(crown2)); // 12 occupied, only 2 free

            // 此时再来一个 2x2 龙珠放不下
            var pearl = hold.CreateUnplacedItem(GameDefs.FindLoot("abyss_pearl"), 13800, false);
            Assert.IsFalse(hold.TryAutoFit(pearl));

            // 看视频激活「甲板应急吊篮 (+4 格)」-> 立刻多出 4 格，可容纳新件！
            Assert.IsTrue(hold.ActivateEmergencyBasket());
            Assert.IsFalse(hold.ActivateEmergencyBasket()); // 单航次仅 1 次
            Assert.AreEqual(18, hold.GetTotalUsableCells());
            var scepter = hold.CreateUnplacedItem(GameDefs.FindLoot("admiral_scepter"), 10800, false); // 1x4
            Assert.IsTrue(hold.TryAutoFit(scepter));
        }

        [Test]
        public void VoyageSim_SalvageDialCritAndPacking_TransitionCleanly()
        {
            var p = new PlayerProgress();
            var sim = new VoyageSim(p, seed: 42);
            Assert.GreaterOrEqual(sim.Wrecks.Count, 7);

            // 首座近岸沉船距离在正前方 ~235，驾船北上靠近
            var w1 = sim.Wrecks[0];
            for (int i = 0; i < 90; i++)
            {
                float dx = w1.X - sim.BoatX;
                float dy = w1.Y - sim.BoatY;
                sim.Step(0.05f, dx, dy, out _, out _);
                if (sim.NearbyWreckId == w1.Id) break;
            }
            Assert.AreEqual(w1.Id, sim.NearbyWreckId);
            Assert.IsTrue(sim.TryStartSalvage(w1.Id));
            Assert.AreEqual(VoyagePhase.Salvaging, sim.Phase);

            // 模拟精准踩中两次金色暴击区 -> 必完成打捞并产出待入舱宝物
            CargoLootItem hauled = null;
            for (int taps = 0; taps < 3 && hauled == null; taps++)
            {
                sim.Dial.NeedleDeg = sim.Dial.CritZoneDeg;
                var hit = sim.TapSalvageDial(out hauled);
                Assert.AreEqual(SalvageHitKind.Crit, hit);
            }
            Assert.IsNotNull(hauled);
            Assert.AreEqual(VoyagePhase.CargoPacking, sim.Phase);
            Assert.IsTrue(w1.Salvaged);
            Assert.IsTrue(sim.TryAutoFitPendingLoot());
            Assert.IsNull(sim.PendingLoot);
            Assert.AreEqual(1, sim.Hold.Items.Count);

            sim.CloseCargoDrawer(true);
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase);
        }

        [Test]
        public void VoyageSim_KrakenSpawnSonarStunAndLighthouseExtraction_WorkEndToEnd()
        {
            var p = new PlayerProgress();
            var sim = new VoyageSim(p, seed: 77);

            // 给船舱塞入一件传世大红 + 拉高怨气并远离灯塔
            var crown = sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, true);
            Assert.IsTrue(sim.Hold.TryAutoFit(crown));

            bool spawned = false;
            for (int i = 0; i < 160; i++)
            {
                sim.Step(0.25f, 0f, 1f, out _, out bool s);
                if (s) spawned = true;
                if (spawned) break;
            }
            Assert.IsTrue(spawned, "携带大红在深海久留应触发海怪觉醒");
            Assert.IsTrue(sim.Krakens[0].Active);

            // 将海怪拉到声呐有效范围内，发射声呐震晕
            sim.Krakens[0].X = sim.BoatX + 180f;
            sim.Krakens[0].Y = sim.BoatY + 120f;
            Assert.IsTrue(sim.TryTriggerSonarPulse(out int stunned, out _));
            Assert.GreaterOrEqual(stunned, 1);
            Assert.Greater(sim.Krakens[0].StunTimer, 2.0f);

            // 驾驶全速返航灯塔安全撤离
            for (int i = 0; i < 400 && sim.Phase == VoyagePhase.Sailing; i++)
            {
                float dx = VoyageSim.LighthouseX - sim.BoatX;
                float dy = VoyageSim.LighthouseY - sim.BoatY;
                sim.Step(0.05f, dx, dy, out _, out _);
            }
            Assert.AreEqual(VoyagePhase.Extracted, sim.Phase);

            // 生成黑市鉴宝报告并结算入账
            var report = sim.BuildAppraisalReport();
            Assert.AreEqual(1, report.Lines.Count);
            Assert.GreaterOrEqual(report.Lines[0].FinalValue, 19800);
            Assert.AreEqual(1, report.NewCodexCount);
            int beforeGold = p.Gold;
            int paid = sim.CommitAppraisalToProgress(report);
            Assert.AreEqual(beforeGold + paid, p.Gold);
            Assert.AreEqual(1, p.CountDiscoveredCodex());
        }

        [Test]
        public void VoyageSim_SinkingRescueAdAndLockedChestPry_WorkDeterministically()
        {
            var p = new PlayerProgress();
            var sim = new VoyageSim(p, seed: 99);
            var chest = sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("locked_chest"), 1600, false);
            Assert.IsTrue(sim.Hold.TryAutoFit(chest));

            // 模拟海怪反复扑击直至船体耐久归零 -> 进入船毁护金抉择而非直接清零
            sim.Krakens[0].Active = true;
            for (int step = 0; step < 250 && sim.Phase == VoyagePhase.Sailing; step++)
            {
                sim.Krakens[0].X = sim.BoatX + 20f;
                sim.Krakens[0].Y = sim.BoatY + 20f;
                sim.Step(0.25f, 0f, 1f, out _, out _);
            }
            Assert.AreEqual(VoyagePhase.SinkingRescue, sim.Phase);

            // 看广告「救生涡轮护金撤离」 -> 保住黑铁箱直接安全撤离！
            Assert.IsTrue(sim.ApplyAdRescueExtract());
            Assert.AreEqual(VoyagePhase.Extracted, sim.Phase);
            Assert.AreEqual(1, sim.Hold.Items.Count);

            // 回港当场撬开秘锁黑铁箱 -> 必出紫/传世大红，估值暴涨！
            var report = sim.BuildAppraisalReport();
            int valBefore = report.FinalPayout;
            Assert.IsTrue(sim.PryOpenLockedChest(report, 0));
            Assert.IsTrue(report.Lines[0].ChestPriedOpen);
            Assert.Greater(report.FinalPayout, valBefore);
        }

        [Test]
        public void Progression_UpgradesAndZoneUnlocks_ScaleCleanly()
        {
            var p = new PlayerProgress { Gold = 100000 };
            Assert.IsTrue(p.TryBuyUpgrade(ShipUpgradeType.CargoHold, out _, out int cLv));
            Assert.AreEqual(2, cLv);
            Assert.IsTrue(p.TryUnlockZone(1, out _));
            Assert.AreEqual(1, p.UnlockedZoneMax);
            Assert.AreEqual(1, p.SelectedZoneIndex);

            // 跨级解锁被拦截（必须顺序解锁海域）
            Assert.IsFalse(p.TryUnlockZone(3, out _));

            // 迁移保护：旧版 SchemaVersion 2 存档能无损升级为 v3
            var legacy = new PlayerProgress { SchemaVersion = 2, Gold = 120, BgmMuted = true };
            legacy.MigrateIfNeeded();
            Assert.AreEqual(3, legacy.SchemaVersion);
            Assert.GreaterOrEqual(legacy.Gold, 450);
            Assert.IsTrue(legacy.BgmMuted);
        }
    }
}
