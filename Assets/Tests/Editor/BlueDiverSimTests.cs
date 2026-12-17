using System.Collections.Generic;
using BlueDiver.Sim;
using NUnit.Framework;

namespace BlueDiver.Tests
{
    /// <summary>
    /// 《暗潮摸金船》v5.0 【甲板 2合1 合成质变 × 狂潮割草 × 贪婪撤离赌局】10 项全链路确定性单元测试。
    /// </summary>
    public sealed class BlueDiverSimTests
    {
        [Test]
        public void CargoHold_PolyominoRotationAndEngineCellConstraints_WorkAccurately()
        {
            var hold = new CargoHoldGrid(cargoLevel: 1, engineLevel: 1);
            Assert.AreEqual(5, hold.Cols);
            Assert.AreEqual(4, hold.Rows);
            Assert.IsTrue(hold.IsEngineCell(4, 0));
            Assert.IsTrue(hold.IsEngineCell(3, 0));
            Assert.AreEqual(18, hold.GetTotalUsableCells());

            var scepter = hold.CreateUnplacedItem(GameDefs.FindLoot("admiral_scepter"), 10800, false);
            Assert.IsTrue(hold.TryPlace(scepter, 0, 0, 0), "1x4 权杖可竖排放置");
            Assert.IsFalse(hold.CanPlace(GameDefs.FindLoot("pearl_shell"), 0, 4, 0), "引擎占格不可被覆盖");

            var holdCompact = new CargoHoldGrid(cargoLevel: 1, engineLevel: 3);
            Assert.IsTrue(holdCompact.IsEngineCell(4, 0));
            Assert.IsFalse(holdCompact.IsEngineCell(3, 0));
            Assert.AreEqual(19, holdCompact.GetTotalUsableCells());
        }

        [Test]
        public void CargoHold_EmergencyBasketAd_Unlocks4ExtraCells()
        {
            var hold = new CargoHoldGrid(cargoLevel: 1, engineLevel: 1);
            int before = hold.GetTotalUsableCells();
            Assert.IsTrue(hold.ActivateEmergencyBasket());
            Assert.AreEqual(before + 4, hold.GetTotalUsableCells());
            Assert.IsFalse(hold.ActivateEmergencyBasket(), "单局仅可激活一次应急吊篮");
        }

        [Test]
        public void DeckMerge_TrayToGrid_AndChainOneTapMerge_EvolveTiersCleanly()
        {
            var p = new PlayerProgress { CargoLevel = 2 };
            var sim = new VoyageSim(p, seed: 101);
            Assert.AreEqual(VoyagePhase.DeckPrep, sim.Phase, "起航应直达第1波甲板备战态");
            Assert.GreaterOrEqual(sim.CountAvailableMerges(), 1, "起手托盘应自带同款主炮立刻可2合1！");

            // 1) 将托盘第 0 件鱼叉主炮直接拖/点与甲板主炮 2合1 进化 Lv.2！
            int powerBefore = sim.DeckPower.TotalFirepower;
            Assert.IsTrue(sim.TryAutoPlaceOrMergeTrayItem(0, out bool merged, out var res));
            Assert.IsTrue(merged, "同型同星武器必须触发 2合1 合并升阶");
            Assert.AreEqual(2, res.MergeTier);
            Assert.Greater(sim.DeckPower.TotalFirepower, powerBefore, "合成 Lv.2 后甲板战力应显著跃升");

            // 2) 放置多件 Lv.1 雷电塔验证一键链式合成直冲 Lv.3！
            sim.Hold.ClearAll();
            sim.PrepTray.Clear();
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 1), 0, 1, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 1), 1, 1, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 2), 2, 1, 0);
            sim.PrepTray.Add(sim.Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 3));

            Assert.IsTrue(sim.TryOneTapMergeAll(out int merges, out int topTier));
            Assert.GreaterOrEqual(merges, 3, "应连环合并 Lv1+Lv1->Lv2 -> Lv2+Lv2->Lv3 -> Lv3+Lv3->Lv4!");
            Assert.AreEqual(4, topTier, "满星链式合成应直达 Lv.4 传世雷神塔");
        }

        [Test]
        public void DeckLinks_OverclockSuperconductFrostAndTreasureBoost_ComputeAccurately()
        {
            var hold = new CargoHoldGrid(cargoLevel: 2, engineLevel: 2);
            var cannon = hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 2);
            var gear = hold.CreateUnplacedWeapon(DeckItemKind.OverclockGear, 2);
            var tesla = hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 2);
            var frost = hold.CreateUnplacedWeapon(DeckItemKind.FrostAnchor, 1);
            var pearl = hold.CreateUnplacedItem(GameDefs.FindLoot("abyss_pearl"), 13800, true);

            Assert.IsTrue(hold.TryPlace(cannon, 0, 2, 0));
            Assert.IsTrue(hold.TryPlace(gear, 1, 2, 0));
            Assert.IsTrue(hold.TryPlace(tesla, 2, 2, 0));
            Assert.IsTrue(hold.TryPlace(frost, 3, 2, 0));
            Assert.IsTrue(hold.TryPlace(pearl, 1, 0, 0));

            var edges = new List<DeckLinkEdge>();
            var pow = hold.ComputeDeckPower(edges);
            Assert.AreEqual(2, pow.OverclockLinks, "超频罗盘应同时加速左侧鱼叉炮与右侧雷电塔");
            Assert.AreEqual(1, pow.SuperconductLinks, "寒潮冰锚紧邻雷电塔应激活超导冰雷连线");
            Assert.GreaterOrEqual(pow.TreasureBoostLinks, 1, "超频罗盘紧邻深渊龙珠应激活秘宝溢价连线");
            Assert.Greater(pow.TreasureValueBonusRatio, 0f);
            Assert.Greater(hold.GetWeaponAttackSpeedMultiplier(cannon), 1.50f, "Lv.2 超频罗盘应提供 +58% 攻速");
        }

        [Test]
        public void WaveBattle_DeckWeaponsFireSlaySwarmAndCollectGold_WorkEndToEnd()
        {
            var p = new PlayerProgress { WinchLevel = 2 };
            var sim = new VoyageSim(p, seed: 42);
            sim.TryOneTapMergeAll(out _, out _);
            while (sim.PrepTray.Count > 0)
                if (!sim.TryAutoPlaceOrMergeTrayItem(0, out _, out _)) break;

            Assert.IsTrue(sim.StartCurrentWaveBattle());
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase);
            Assert.GreaterOrEqual(sim.OrbitMines.Count, 2, "浮雷投掷舱装船后应生成至少 2 枚旋转浮雷");

            int firedEvents = 0;
            int chainEvents = 0;
            for (int i = 0; i < 360 && sim.Phase == VoyagePhase.Sailing; i++)
            {
                sim.Step(0.05f, 0.2f, 0.1f, out _, out _);
                for (int e = 0; e < sim.FrameEvents.Count; e++)
                {
                    if (sim.FrameEvents[e].Kind == SimEventKind.HarpoonFired) firedEvents++;
                    if (sim.FrameEvents[e].Kind == SimEventKind.ChainLightningArc) chainEvents++;
                }
            }

            Assert.Greater(firedEvents, 4, "甲板鱼叉炮应持续高频倾泻弹幕");
            Assert.Greater(chainEvents, 2, "甲板雷电塔应释放高压连锁闪电");
            Assert.Greater(sim.MonstersKilled, 5, "第 1 波狂潮海战应击杀大批海怪带来割草爽感");
            Assert.Greater(sim.RunBonusGold, 200, "击杀海怪磁吸金币应汇入本局总赏金");
            Assert.AreEqual(VoyagePhase.WaveDecision, sim.Phase, "第 1 波清场后应弹出波间撤离大赌局");
        }

        [Test]
        public void WaveDecision_GambleNextWaveRollsTreasureAndMergePity_OrExtractsWithBonus()
        {
            var p = new PlayerProgress { CargoLevel = 2 };
            var sim = new VoyageSim(p, seed: 88);
            sim.SetupForShowcaseWave(2, VoyagePhase.WaveDecision);

            int cashBefore = sim.ComputeProjectedCashOutGold();
            Assert.Greater(cashBefore, 2000);

            // 选择赌命迎战第 3 波：自动发 3 件新补给（含至少 1 件高价秘宝诱惑 + 战备币增长！）
            int coinsBefore = sim.WaveCoins;
            Assert.IsTrue(sim.ChooseGambleNextWave());
            Assert.AreEqual(VoyagePhase.DeckPrep, sim.Phase);
            Assert.AreEqual(3, sim.CurrentWave);
            Assert.Greater(sim.WaveCoins, coinsBefore);
            Assert.AreEqual(3, sim.PrepTray.Count);

            bool hasTreasureOffer = false;
            for (int i = 0; i < sim.PrepTray.Count; i++)
                if (sim.PrepTray[i].IsTreasure) hasTreasureOffer = true;
            Assert.IsTrue(hasTreasureOffer, "第 2 波起托盘必带高价秘宝，制造「装炮还是装大红」核心空间博弈");

            // 也可随时在备战期点「见好就收」安全带出变现
            Assert.IsTrue(sim.ChooseExtractNow());
            Assert.AreEqual(VoyagePhase.Extracted, sim.Phase);
        }

        [Test]
        public void ActiveSkills_SonarStunAndTurboRam_WorkWithHighImpact()
        {
            var p = new PlayerProgress { SonarLevel = 2, WinchLevel = 2 };
            var sim = new VoyageSim(p, seed: 77);
            sim.StartCurrentWaveBattle();

            var boss = sim.SpawnBossWithTelegraph(true);
            Assert.IsFalse(boss.Alive);
            Assert.Greater(boss.TelegraphTimer, 2.0f);

            for (int i = 0; i < 60 && !boss.Alive; i++)
                sim.Step(0.05f, 0f, 0f, out _, out _);
            Assert.IsTrue(boss.Alive, "2.5 秒红涡预警后深渊巨妖王应破水而出");

            int hpBefore = boss.Hp;
            boss.X = sim.BoatX + 140f;
            boss.Y = sim.BoatY + 90f;
            Assert.IsTrue(sim.TryTriggerSonarPulse(out int hitCnt, out _));
            Assert.GreaterOrEqual(hitCnt, 1);
            Assert.Less(boss.Hp, hpBefore);
            Assert.Greater(boss.StunTimer, 2.0f);

            Assert.IsTrue(sim.TryTriggerTurboDash());
            Assert.Greater(sim.TurboTimer, 2.0f);
        }

        [Test]
        public void RerollAndSell_PreserveEpicTreasuresAndFundRerollsCleanly()
        {
            var p = new PlayerProgress { CargoLevel = 2 };
            var sim = new VoyageSim(p, seed: 135);
            sim.PrepTray.Clear();
            sim.PrepTray.Add(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("abyss_pearl"), 13800, true));
            sim.PrepTray.Add(sim.Hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 1));
            sim.PrepTray.Add(sim.Hold.CreateUnplacedWeapon(DeckItemKind.MineBay, 1));

            int coinsBefore = sim.WaveCoins;
            Assert.IsTrue(sim.TryRerollPrepTray(false));
            Assert.AreEqual(coinsBefore - VoyageSim.RerollCost, sim.WaveCoins);

            bool keptPearl = false;
            for (int i = 0; i < sim.PrepTray.Count; i++)
                if (sim.PrepTray[i].Def.Id == "abyss_pearl") keptPearl = true;
            Assert.IsTrue(keptPearl, "刷新补给时必须保护托盘内未拾取的传世大红不被刷掉！");

            // 豪华广告刷新必出 Lv.2 高阶武备
            Assert.IsTrue(sim.TryRerollPrepTray(true));
            bool hasLv2 = false;
            for (int i = 0; i < sim.PrepTray.Count; i++)
                if (sim.PrepTray[i].IsWeapon && sim.PrepTray[i].MergeTier >= 2) hasLv2 = true;
            Assert.IsTrue(hasLv2, "豪华空投刷新应必出 Lv.2 高阶武备");
        }

        [Test]
        public void SinkingRescueRevive_AndLockedChestPry_WorkDeterministically()
        {
            var p = new PlayerProgress();
            var sim = new VoyageSim(p, seed: 99);
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("locked_chest"), 1600, false));
            sim.StartCurrentWaveBattle();

            var boss = sim.SpawnBossWithTelegraph(false);
            boss.TelegraphTimer = 0f;
            boss.Alive = true;

            for (int i = 0; i < 240 && sim.Phase == VoyagePhase.Sailing; i++)
            {
                boss.X = sim.BoatX + 12f;
                boss.Y = sim.BoatY + 12f;
                sim.Step(0.15f, 0f, 0f, out _, out _);
            }
            Assert.AreEqual(VoyagePhase.SinkingRescue, sim.Phase);
            Assert.IsTrue(sim.ApplyAdRescueRevive());
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase);
            Assert.AreEqual(sim.MaxHullHp, sim.HullHp);

            var report = sim.BuildAppraisalReport();
            Assert.AreEqual(1, report.Lines.Count, "黑市鉴宝清单应仅结算秘宝、不混入甲板炮");
            Assert.IsTrue(sim.PryOpenLockedChest(report, 0));
            Assert.IsTrue(report.Lines[0].ChestPriedOpen);
            Assert.Greater(report.FinalPayout, 3000);
        }

        [Test]
        public void AppraisalReport_AppliesWaveRiskMultiplierAndLinkBonus_Accurately()
        {
            var p = new PlayerProgress { CargoLevel = 2 };
            var sim = new VoyageSim(p, seed: 2026);
            sim.Hold.ClearAll();
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.OverclockGear, 2), 0, 1, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, true), 1, 1, 0);
            sim.SetupForShowcaseWave(4, VoyagePhase.WaveDecision);
            Assert.IsTrue(sim.ChooseExtractNow());

            var report = sim.BuildAppraisalReport();
            Assert.AreEqual(4, report.WavesCleared);
            Assert.Greater(report.WavePayoutMultiplier, 2.0f, "第 4 波撤离倍率应 >= 2.35x");
            Assert.Greater(report.SynergyBonusGold, 0, "紧邻超频罗盘的传世王冠应获得甲板连线溢价");
            Assert.Greater(report.EscapeBonusGold, 10000, "第 4 波赌命撤离应斩获巨额倍率赏金");

            int goldBefore = p.Gold;
            int paid = sim.CommitAppraisalToProgress(report);
            Assert.AreEqual(goldBefore + paid, p.Gold);
            Assert.IsTrue(p.GetOrCreateCodex("emperor_crown").Discovered);
        }
    }
}
