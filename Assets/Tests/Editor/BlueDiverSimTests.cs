using System.Collections.Generic;
using BlueDiver.Sim;
using NUnit.Framework;

namespace BlueDiver.Tests
{
    /// <summary>
    /// 《暗潮摸金船》v6.0 【一体分屏 · 无尽破浪远航 × 战中实时甲板 2合1 × 物理扩船】10 项全链路确定性单元测试。
    /// </summary>
    public sealed class BlueDiverSimTests
    {
        [Test]
        public void CargoHold_Expandable6x3DeckAndDeckPlankUnlock_WorkAccurately()
        {
            var hold = new CargoHoldGrid(cargoLevel: 1, engineLevel: 1);
            Assert.AreEqual(6, hold.Cols);
            Assert.AreEqual(3, hold.Rows);
            Assert.AreEqual(10, hold.GetTotalUsableCells(), "Lv1 应解锁中央 10 格暗橡木甲板");
            Assert.AreEqual(8, hold.GetLockedCellCount(), "两侧尚有 8 格暗铁船舷等待扩建");

            // 未解锁格不可直接放炮
            Assert.IsFalse(hold.CanPlace(GameDefs.FindLoot("wpn_harpoon"), 0, 0, 0), "锁定船舷格不可放置武器");

            // 拖【甲板扩建板】到可扩格，直接物理扩建 +2 格！
            Assert.IsTrue(hold.TryAutoExpandPlank(out int opened));
            Assert.AreEqual(2, opened);
            Assert.AreEqual(12, hold.GetTotalUsableCells());
        }

        [Test]
        public void CargoHold_EmergencyBasketAd_UnlocksExtraCellsOnce()
        {
            var hold = new CargoHoldGrid(cargoLevel: 1, engineLevel: 1);
            int before = hold.GetTotalUsableCells();
            Assert.IsTrue(hold.ActivateEmergencyBasket());
            Assert.Greater(hold.GetTotalUsableCells(), before);
            Assert.IsFalse(hold.ActivateEmergencyBasket(), "单局仅可激活一次应急扩舱");
        }

        [Test]
        public void DeckMerge_TrayToGrid_AndLiveBattleChainMerge_EvolveTiersCleanly()
        {
            var p = new PlayerProgress { CargoLevel = 2 };
            var sim = new VoyageSim(p, seed: 101);
            Assert.AreEqual(VoyagePhase.DeckPrep, sim.Phase);
            Assert.GreaterOrEqual(sim.CountAvailableMerges(), 1, "起手托盘应自带同款主炮立刻可2合1");

            // 1) 单点托盘第 0 件主炮即刻 2合1 进化 Lv.2
            int powerBefore = sim.DeckPower.TotalFirepower;
            Assert.IsTrue(sim.TryAutoPlaceOrMergeTrayItem(0, out bool merged, out bool expanded, out var res));
            Assert.IsTrue(merged);
            Assert.IsFalse(expanded);
            Assert.AreEqual(2, res.MergeTier);
            Assert.Greater(sim.DeckPower.TotalFirepower, powerBefore);

            // 2) 开战后战斗中（Sailing 态）依然可实时一键连环 2合1 直冲 Lv.4 雷神塔！
            Assert.IsTrue(sim.StartVoyageSail());
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase);
            sim.Hold.ClearAll();
            sim.PrepTray.Clear();
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 1), 1, 1, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 1), 2, 1, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 2), 3, 1, 0);
            sim.PrepTray.Add(sim.Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 3));

            Assert.IsTrue(sim.TryOneTapMergeAll(out int merges, out int topTier));
            Assert.GreaterOrEqual(merges, 3, "战中实时一键合体应连环冲上 Lv.4");
            Assert.AreEqual(4, topTier);
        }

        [Test]
        public void DeckPlank_InTray_ExpandsShipDeckMidBattleAndConvertsWhenFull()
        {
            var p = new PlayerProgress { CargoLevel = 1 };
            var sim = new VoyageSim(p, seed: 55);
            sim.StartVoyageSail();
            sim.PrepTray.Clear();
            sim.PrepTray.Add(sim.Hold.CreateUnplacedWeapon(DeckItemKind.DeckPlank, 1));

            int usableBefore = sim.Hold.GetTotalUsableCells();
            Assert.IsTrue(sim.TryAutoPlaceOrMergeTrayItem(0, out _, out bool expanded, out _));
            Assert.IsTrue(expanded);
            Assert.AreEqual(usableBefore + 2, sim.Hold.GetTotalUsableCells(), "战中点扩建板应即时物理扩船 +2 格");
            Assert.AreEqual(2, sim.TotalDeckExpansions);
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

            Assert.IsTrue(hold.TryPlace(cannon, 1, 1, 0));
            Assert.IsTrue(hold.TryPlace(gear, 2, 2, 0));
            Assert.IsTrue(hold.TryPlace(tesla, 3, 2, 0));
            Assert.IsTrue(hold.TryPlace(frost, 4, 1, 0));
            Assert.IsTrue(hold.TryPlace(pearl, 2, 0, 0));

            var edges = new List<DeckLinkEdge>();
            var pow = hold.ComputeDeckPower(edges);
            Assert.AreEqual(2, pow.OverclockLinks);
            Assert.AreEqual(1, pow.SuperconductLinks);
            Assert.GreaterOrEqual(pow.TreasureBoostLinks, 1);
            Assert.Greater(pow.TreasureValueBonusRatio, 0f);
            Assert.Greater(hold.GetWeaponAttackSpeedMultiplier(cannon), 1.50f);
        }

        [Test]
        public void EndlessOceanScroll_ScenerySyncAndSectorProgression_WorkEndToEnd()
        {
            var p = new PlayerProgress { WinchLevel = 2, EngineLevel = 2 };
            var sim = new VoyageSim(p, seed: 42);
            sim.TryOneTapMergeAll(out _, out _);
            while (sim.PrepTray.Count > 0)
                if (!sim.TryAutoPlaceOrMergeTrayItem(0, out _, out _, out _)) break;
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedWeapon(DeckItemKind.MineBay, 1));
            sim.RefreshDeckState();

            Assert.IsTrue(sim.StartVoyageSail());
            Assert.GreaterOrEqual(sim.OrbitMines.Count, 2, "浮雷舱装船后应生成舰首弧形护航水雷");

            float scrollStart = sim.OceanScrollY;
            int firedEvents = 0;
            int chainEvents = 0;
            for (int i = 0; i < 420 && sim.Phase == VoyagePhase.Sailing; i++)
            {
                sim.Step(0.05f, out _, out _);
                for (int e = 0; e < sim.FrameEvents.Count; e++)
                {
                    if (sim.FrameEvents[e].Kind == SimEventKind.HarpoonFired) firedEvents++;
                    if (sim.FrameEvents[e].Kind == SimEventKind.ChainLightningArc) chainEvents++;
                }
            }

            Assert.Greater(sim.OceanScrollY - scrollStart, 2000f, "大海应永无止境向北奔涌滚屏");
            Assert.Greater(sim.VoyageDistance, 200f, "远航航程应持续累积推进海区");
            Assert.Greater(firedEvents, 4, "甲板鱼叉炮应高频齐射");
            Assert.Greater(chainEvents, 2, "甲板雷电塔应释放连锁闪电");
            Assert.Greater(sim.MonstersKilled, 6, "无尽远航应流畅清剿怪潮");
            Assert.Greater(sim.RunBonusGold, 200, "杀怪磁吸金币应持续汇入本局总赏金");
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase, "v6.0 全程无缝零弹窗打断！");
        }

        [Test]
        public void SearchlightFocusFire_LocksGhostGalleonAndBoostsDamage()
        {
            var p = new PlayerProgress { CargoLevel = 2 };
            var sim = new VoyageSim(p, seed: 77);
            sim.SetupForShowcaseSector(2, VoyagePhase.Sailing);

            SeaMonster galleon = null;
            for (int i = 0; i < sim.Monsters.Count; i++)
                if (sim.Monsters[i].Kind == SeaMonsterKind.GhostGalleon) { galleon = sim.Monsters[i]; break; }
            Assert.IsNotNull(galleon, "第 2 海区鬼船海峡应刷新横穿幽灵宝船");

            sim.SetFocusPoint(galleon.X + 15f, galleon.Y - 10f);
            Assert.IsTrue(sim.HasFocusTarget);
            Assert.AreEqual(galleon.Id, sim.FocusMonsterId, "点海面应自动吸附锁定幽灵宝船聚光集火");

            int hpBefore = galleon.Hp;
            for (int i = 0; i < 35; i++)
                sim.Step(0.05f, out _, out _);
            Assert.Less(galleon.Hp, hpBefore, "聚光集火应指挥全舰炮火迅速削减幽灵宝船血量");
        }

        [Test]
        public void ActiveSonar_StunsBossAndSpeedToggle_WorksCleanly()
        {
            var p = new PlayerProgress { SonarLevel = 2, WinchLevel = 2 };
            var sim = new VoyageSim(p, seed: 77);
            sim.StartVoyageSail();

            var boss = sim.SpawnBossWithTelegraph(true);
            Assert.IsFalse(boss.Alive);
            Assert.Greater(boss.TelegraphTimer, 2.0f);

            for (int i = 0; i < 60 && !boss.Alive; i++)
                sim.Step(0.05f, out _, out _);
            Assert.IsTrue(boss.Alive, "2.4 秒红涡预警后深渊巨妖王应破水而出");

            int hpBefore = boss.Hp;
            Assert.IsTrue(sim.TryTriggerSonarPulse(out int hitCnt, out _));
            Assert.GreaterOrEqual(hitCnt, 1);
            Assert.Less(boss.Hp, hpBefore);
            Assert.Greater(boss.StunTimer, 2.0f);

            Assert.AreEqual(1.0f, sim.BattleSpeedMultiplier);
            sim.ToggleBattleSpeed();
            Assert.Greater(sim.BattleSpeedMultiplier, 1.5f);
        }

        [Test]
        public void Reroll_PreservesEpicTreasuresAndDeluxeAdRollsTier2()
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
            Assert.IsTrue(keptPearl, "刷新补给必须保护托盘内传世大红不被刷掉");

            Assert.IsTrue(sim.TryRerollPrepTray(true));
            bool hasLv2 = false;
            for (int i = 0; i < sim.PrepTray.Count; i++)
                if (sim.PrepTray[i].IsWeapon && sim.PrepTray[i].MergeTier >= 2) hasLv2 = true;
            Assert.IsTrue(hasLv2, "免费空投刷新应必含 Lv.2 高阶武备");
        }

        [Test]
        public void SinkingRescueRevive_AnytimeExtractAndLockedChestPry_WorkDeterministically()
        {
            var p = new PlayerProgress { CargoLevel = 2 };
            var sim = new VoyageSim(p, seed: 99);
            sim.Hold.ClearAll();
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.OverclockGear, 2), 1, 1, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("locked_chest"), 1600, false), 2, 0, 0);
            sim.SetupForShowcaseSector(4, VoyagePhase.Sailing);

            var boss = sim.SpawnBossWithTelegraph(false);
            boss.TelegraphTimer = 0f;
            boss.Alive = true;

            for (int i = 0; i < 240 && sim.Phase == VoyagePhase.Sailing; i++)
            {
                boss.X = sim.BoatX + 10f;
                boss.Y = sim.BoatY + 10f;
                sim.Step(0.15f, out _, out _);
            }
            Assert.AreEqual(VoyagePhase.SinkingRescue, sim.Phase);
            Assert.IsTrue(sim.ApplyAdRescueRevive());
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase);
            Assert.AreEqual(sim.MaxHullHp, sim.HullHp);

            // 随时点击【返航】见好就收 -> 黑市上秤按海区倍率翻倍并可撬锁开大红！
            Assert.IsTrue(sim.ChooseExtractNow());
            Assert.AreEqual(VoyagePhase.Extracted, sim.Phase);

            var report = sim.BuildAppraisalReport();
            Assert.AreEqual(4, report.WavesCleared);
            Assert.Greater(report.WavePayoutMultiplier, 2.2f);
            Assert.AreEqual(1, report.Lines.Count);
            Assert.IsTrue(sim.PryOpenLockedChest(report, 0));
            Assert.IsTrue(report.Lines[0].ChestPriedOpen);
            Assert.Greater(report.FinalPayout, 6000);

            int goldBefore = p.Gold;
            int paid = sim.CommitAppraisalToProgress(report);
            Assert.AreEqual(goldBefore + paid, p.Gold);
        }
    }
}
