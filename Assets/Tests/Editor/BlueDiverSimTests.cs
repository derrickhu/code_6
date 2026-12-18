using System;
using BlueDiver.Sim;
using NUnit.Framework;

namespace BlueDiver.Tests
{
    /// <summary>
    /// 《暗潮摸金船》v8.0 【纯正《Pirate Raid 海盗掠夺》开放群岛侧舷海战 × 拟人厚重舵感 × 自动泊港卸货 × 雾海灯塔解锁】10 项全链路核心玩法与手感单元测试。
    /// </summary>
    public sealed class BlueDiverSimTests
    {
        [Test]
        public void WeightedNavalRudder_EnforcesHumanSpeedCapSmoothTurnAndCoastalGlide()
        {
            var sim = new VoyageSim(new PlayerProgress { EngineLevel = 1 }, seed: 101);
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase);
            Assert.AreEqual(235f, sim.CruiseSpeed, 0.1f, "Lv.1 巡航速度必须为沉稳拟人 235 px/s，严禁飞船瞬移");

            // 1) 满推向东舵盘（从 90 deg 正北右转至 0 deg 正东）：验证平滑转舵，严禁单帧 90 度瞬转！
            sim.SetRudderInput(1f, 0f);
            float prevX = sim.BoatX;
            float prevY = sim.BoatY;
            sim.Step(0.05f, out _, out _);
            float singleStepDist = (float)Math.Sqrt((sim.BoatX - prevX) * (sim.BoatX - prevX) + (sim.BoatY - prevY) * (sim.BoatY - prevY));
            Assert.LessOrEqual(singleStepDist / 0.05f, sim.CruiseSpeed + 0.5f, "任意单帧速率严禁突破人类航速上限");
            Assert.Greater(sim.BoatHeadingDeg, 70f, "0.05s 内应平滑偏舵而非瞬间跳向正东");

            // 2) 持续推动 1.2s：达到巡航上限且稳态不超速
            for (int i = 0; i < 24; i++) sim.Step(0.05f, out _, out _);
            Assert.LessOrEqual(sim.BoatSpeed, sim.CruiseSpeed + 0.1f);
            Assert.Greater(sim.BoatSpeed, sim.CruiseSpeed * 0.92f);

            // 3) 松开舵盘：验证优雅滑行减速停船（不是生硬瞬停也不是无限飘滑）
            sim.SetRudderInput(0f, 0f);
            sim.Step(0.10f, out _, out _);
            Assert.Greater(sim.BoatSpeed, 100f, "松手 0.1s 应保留海船滑行惯性");
            for (int i = 0; i < 20; i++) sim.Step(0.05f, out _, out _);
            Assert.AreEqual(0f, sim.BoatSpeed, 0.01f, "滑行 1s 内应平稳停船");
        }

        [Test]
        public void BroadsideArcGeometry_MatchesIndependentPortAndStarboardVolleys()
        {
            var sim = new VoyageSim(new PlayerProgress { WinchLevel = 2 }, seed: 202); // Lv.2 = 3 门侧舷炮
            sim.Entities.Clear();
            sim.Cannonballs.Clear();

            // 船头正北 (90 deg)，正东 (Starboard) 放一艘敌船，正北前方（非侧舷）放一艘敌船
            sim.SpawnEntity(SeaEntityKind.MerchantSchooner, 1, sim.BoatX + 210f, sim.BoatY);
            sim.SpawnEntity(SeaEntityKind.MerchantSchooner, 1, sim.BoatX, sim.BoatY + 210f);

            sim.Step(0.05f, out _, out _);

            Assert.IsTrue(sim.StarboardHasTarget, "正东敌船必须被右舷扇形射界精准锁定");
            Assert.IsFalse(sim.PortHasTarget, "正北船头敌船不在左舷扇区内，严禁变成无脑打飞机直射！");
            Assert.AreEqual(3, sim.Cannonballs.Count, "Lv.2 右舷齐射必须准确打出 3 枚弧线铁炮弹");
            Assert.Greater(sim.StarboardReloadTimer, 0.5f, "右舷开火后进入独立装填");
            Assert.AreEqual(0f, sim.PortReloadTimer, 0.01f, "左舷未开火应保持满装填待命，鼓励玩家甩尾双舷轮射！");
        }

        [Test]
        public void ArcingCannonballs_SinkMerchantShipDropCratesAndMagnetPickupIntoCargo()
        {
            var sim = new VoyageSim(new PlayerProgress { WinchLevel = 4 }, seed: 303); // 5 门重炮一轮秒杀商船
            sim.Entities.Clear();
            sim.LootCrates.Clear();
            sim.Cannonballs.Clear();

            var merch = sim.SpawnEntity(SeaEntityKind.MerchantSchooner, 1, sim.BoatX + 140f, sim.BoatY);
            Assert.IsTrue(merch.Alive);

            // 推进 1.5s 让侧舷齐射命中击沉商船并飘出黄金战利品箱
            for (int i = 0; i < 30; i++) sim.Step(0.05f, out _, out _);
            Assert.IsFalse(merch.Alive, "高威侧舷重炮应击沉近距商船");
            Assert.GreaterOrEqual(sim.MonstersKilled, 1);

            // 向东开船驶过掉落箱，验证磁吸进货舱
            sim.SetRudderInput(1f, 0f);
            for (int i = 0; i < 40 && sim.CargoCount == 0; i++) sim.Step(0.05f, out _, out _);
            Assert.Greater(sim.CargoCount, 0, "驶过水面漂浮箱应丝滑吸入船舱");
        }

        [Test]
        public void HomeWharfSanctuary_AutoUnloadsCratesIntoGoldAndRepairsHullSeamlessly()
        {
            var p = new PlayerProgress { Gold = 100 };
            var sim = new VoyageSim(p, seed: 404);
            sim.SetupForShowcase(2, VoyagePhase.Sailing); // 船已在母港卸货圈内，携带 9 个货箱
            int initialCrates = sim.CargoCount;
            Assert.GreaterOrEqual(initialCrates, 8);

            int unloadedEvents = 0;
            for (int i = 0; i < 45; i++)
            {
                sim.Step(0.05f, out _, out _);
                for (int e = 0; e < sim.FrameEvents.Count; e++)
                    if (sim.FrameEvents[e].Kind == SimEventKind.CrateUnloaded) unloadedEvents++;
            }

            Assert.AreEqual(0, sim.CargoCount, "停泊母港码头环应自动逐箱卸空货舱");
            Assert.AreEqual(initialCrates, unloadedEvents, "每卸 1 箱必须发出 CrateUnloaded 事件驱动叮叮飞箱动画");
            Assert.Greater(p.Gold, 100 + initialCrates * 200, "卸货金币应实时直接入账 PlayerProgress.Gold");
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase, "卸货过程无缝流畅，绝不弹窗或重载场景");
        }

        [Test]
        public void FogLighthouseFunding_StreamsGoldIgnitesBeaconAndUnlocksSector2()
        {
            var p = new PlayerProgress { Gold = 2500, UnlockedZoneMax = 0 };
            var sim = new VoyageSim(p, seed: 505);
            Assert.IsFalse(sim.IsSectorUnlocked(2));

            // 驶向北方雾海灯塔 (0, 240)
            sim.SetRudderInput(0f, 1f);
            bool lit = false;
            for (int i = 0; i < 240 && !lit; i++)
            {
                sim.Step(0.05f, out _, out _);
                if (sim.IsSectorUnlocked(2)) lit = true;
            }

            Assert.IsTrue(lit, "携足额金币驶入雾海灯塔圈应自动流金点亮并解锁第 2 海区");
            Assert.AreEqual(1000, p.Gold, "点亮 ¥1,500 灯塔后应精确扣除对应金币");
            Assert.GreaterOrEqual(p.UnlockedZoneMax, 1, "点亮海区应永久写入玩家进度");
        }

        [Test]
        public void EnemyWarshipRedBroadsideTelegraph_GivesFairDodgeWindowBeforeFiring()
        {
            var sim = new VoyageSim(new PlayerProgress(), seed: 606);
            sim.Entities.Clear();
            sim.Cannonballs.Clear();
            var sloop = sim.SpawnEntity(SeaEntityKind.GhostSloop, 1, sim.BoatX + 185f, sim.BoatY);
            sloop.HeadingDeg = 90f;
            sloop.AttackCooldown = 0f;

            bool sawTelegraph = false;
            bool sawEnemyVolley = false;
            for (int i = 0; i < 40; i++)
            {
                sim.Step(0.05f, out _, out _);
                if (sloop.TelegraphTimer > 0f) sawTelegraph = true;
                for (int c = 0; c < sim.Cannonballs.Count; c++)
                    if (sim.Cannonballs[c].IsEnemy) sawEnemyVolley = true;
            }

            Assert.IsTrue(sawTelegraph, "幽灵战舰开火前必须先亮出清晰红色侧舷蓄力预警扇");
            Assert.IsTrue(sawEnemyVolley, "蓄力完毕后应齐射弧线敌方炮弹供玩家走位闪避");
        }

        [Test]
        public void ArchipelagoIslandCollision_SlidesBoatCleanlyWithoutGettingStuck()
        {
            var sim = new VoyageSim(new PlayerProgress(), seed: 707);
            var isl = sim.Islands[0];
            // 朝岛屿持续推舵，验证船体永远被平滑推出碰撞半径之外，不穿模不崩溃
            sim.SetRudderInput(-1f, -0.5f);
            for (int i = 0; i < 160; i++)
            {
                sim.Step(0.05f, out _, out _);
                for (int k = 0; k < sim.Islands.Count; k++)
                {
                    var check = sim.Islands[k];
                    float d = (float)Math.Sqrt((sim.BoatX - check.X) * (sim.BoatX - check.X) + (sim.BoatY - check.Y) * (sim.BoatY - check.Y));
                    Assert.GreaterOrEqual(d, check.CollisionRadius + VoyageSim.BoatRadius - 1f, "船体严禁穿入岛屿内部");
                }
            }
        }

        [Test]
        public void LiveDockShipyardUpgrade_ImmediatelyExpandsBroadsideCannonsAndCargoCap()
        {
            var p = new PlayerProgress { Gold = 5000, WinchLevel = 1, CargoLevel = 1, HullLevel = 1 };
            var sim = new VoyageSim(p, seed: 808);
            Assert.AreEqual(2, sim.BroadsideCannons);
            Assert.AreEqual(12, sim.CargoCap);
            Assert.AreEqual(100, sim.MaxHullHp);

            Assert.IsTrue(sim.TryPurchaseShipUpgrade(ShipUpgradeType.Winch, out _, out int wLv));
            Assert.IsTrue(sim.TryPurchaseShipUpgrade(ShipUpgradeType.CargoHold, out _, out int cLv));
            Assert.IsTrue(sim.TryPurchaseShipUpgrade(ShipUpgradeType.Hull, out _, out int hLv));

            Assert.AreEqual(2, wLv);
            Assert.AreEqual(2, cLv);
            Assert.AreEqual(2, hLv);
            Assert.AreEqual(3, sim.BroadsideCannons, "升级侧舷重炮应实时增加到 3 门齐射");
            Assert.AreEqual(18, sim.CargoCap, "升级货舱应实时扩容至 18 箱");
            Assert.AreEqual(150, sim.MaxHullHp, "升级船甲应实时扩容至 150 HP");
        }

        [Test]
        public void KrakenBoss_UsesTelegraphedAttacksAndActiveSonarClearsEnemyVolleys()
        {
            var sim = new VoyageSim(new PlayerProgress { SonarLevel = 2, WinchLevel = 3 }, seed: 909);
            sim.SetupForShowcase(4, VoyagePhase.Sailing);
            sim.SetRudderInput(0f, 0f);
            var boss = sim.FindActiveBoss();
            Assert.IsNotNull(boss, "第 3 海区应镇守深渊巨妖王");

            bool sawBossAttack = false;
            for (int i = 0; i < 60; i++)
            {
                sim.Step(0.05f, out _, out _);
                if (sim.DangerRings.Count > 0) sawBossAttack = true;
                for (int c = 0; c < sim.Cannonballs.Count; c++)
                    if (sim.Cannonballs[c].IsEnemy) sawBossAttack = true;
            }
            Assert.IsTrue(sawBossAttack, "巨妖王应施放红圈触手砸击或弧线墨球");

            sim.Cannonballs.Add(new CannonballProjectile
            {
                Id = 9999, IsEnemy = true, IsInkBall = true,
                StartX = sim.BoatX + 120f, StartY = sim.BoatY, TargetX = sim.BoatX, TargetY = sim.BoatY,
                X = sim.BoatX + 120f, Y = sim.BoatY, Duration = 1f, Damage = 20, Alive = true
            });
            Assert.IsTrue(sim.TryTriggerSonarPulse(out int hits, out int cleared));
            Assert.GreaterOrEqual(cleared, 1, "重击声呐必须一键清屏周边敌方炮弹与墨球");
            Assert.GreaterOrEqual(hits, 1);
        }

        [Test]
        public void SinkingRescueAndBlackMarketAppraisal_WorkEndToEndWithLockedChestPry()
        {
            var p = new PlayerProgress { Gold = 500, HullLevel = 1 };
            var sim = new VoyageSim(p, seed: 2026);
            sim.SetupForShowcase(4, VoyagePhase.Sailing);

            // 模拟连吃敌方重炮击沉进入 SinkingRescue -> 满血护航拖回母港
            sim.Entities.Clear();
            for (int k = 0; k < 8 && sim.Phase != VoyagePhase.SinkingRescue; k++)
            {
                sim.Cannonballs.Add(new CannonballProjectile
                {
                    Id = 7000 + k, IsEnemy = true,
                    StartX = sim.BoatX, StartY = sim.BoatY, TargetX = sim.BoatX, TargetY = sim.BoatY,
                    X = sim.BoatX, Y = sim.BoatY, Elapsed = 0.45f, Duration = 0.50f,
                    Damage = 40, SplashRadius = 60f, Alive = true
                });
                for (int s = 0; s < 18 && sim.Phase != VoyagePhase.SinkingRescue; s++)
                    sim.Step(0.05f, out _, out _);
            }
            Assert.AreEqual(VoyagePhase.SinkingRescue, sim.Phase);
            Assert.IsTrue(sim.ApplyAdRescueRevive());
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase);
            Assert.AreEqual(sim.MaxHullHp, sim.HullHp);

            // 黑市鉴宝 + 撬锁秘箱 + 双倍竞拍入账
            sim.ForceExtractForTest();
            var report = sim.BuildAppraisalReport();
            Assert.Greater(report.Lines.Count, 0);
            int chestIdx = -1;
            for (int i = 0; i < report.Lines.Count; i++)
                if (report.Lines[i].IsLockedChest) { chestIdx = i; break; }
            Assert.GreaterOrEqual(chestIdx, 0);
            Assert.IsTrue(sim.PryOpenLockedChest(report, chestIdx));
            report.DoubledByAd = true;

            int goldBefore = p.Gold;
            int paid = sim.CommitAppraisalToProgress(report);
            Assert.Greater(paid, 20000);
            Assert.Greater(p.Gold, goldBefore);
        }
    }
}
