using BlueDiver.Sim;
using NUnit.Framework;

namespace BlueDiver.Tests
{
    /// <summary>
    /// 《暗潮摸金船》v3.2 【武装摸金·实时搜打撤】纯 C# 确定性核心仿真与纯 IAA 闭环单元测试（7 项全覆盖）。
    /// 覆盖：俄方块拼舱与引擎占格、应急吊篮 +4 格、自动甲板鱼叉炮打怪爆磁吸金币、
    /// 零切屏实时锚链拉船起吊与自动装舱/大红弹舱、2.5s 深渊巨妖红涡破水预警与屠杀爆大红、
    /// 满血复活震飞海怪 IAA 闭环与秘箱撬锁、实景绝壁海界边界滑动与船坞改装推进。
    /// </summary>
    public sealed class BlueDiverSimTests
    {
        [Test]
        public void CargoHold_PolyominoRotationAndEngineCellConstraints_WorkAccurately()
        {
            var hold = new CargoHoldGrid(cargoLevel: 1, engineLevel: 1);
            Assert.AreEqual(4, hold.Cols);
            Assert.AreEqual(4, hold.Rows);
            Assert.AreEqual(14, hold.GetTotalUsableCells());
            Assert.IsTrue(hold.IsEngineCell(3, 0));
            Assert.IsTrue(hold.IsEngineCell(2, 0));

            var holdLv3Eng = new CargoHoldGrid(cargoLevel: 1, engineLevel: 3);
            Assert.AreEqual(15, holdLv3Eng.GetTotalUsableCells());
            Assert.IsFalse(holdLv3Eng.IsEngineCell(2, 0));

            var crown = hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, false);
            Assert.IsFalse(hold.CanPlace(crown.Def, 0, 2, 0));
            Assert.IsTrue(hold.TryPlace(crown, 0, 2, 1));
            Assert.AreEqual(6, hold.GetOccupiedLootCells());
            Assert.AreEqual(19800, hold.ComputeTotalEstimatedValue());
            Assert.IsTrue(hold.HasMythicLoot());

            var orb = hold.CreateUnplacedItem(GameDefs.FindLoot("abyss_pearl"), 13800, false);
            Assert.IsFalse(hold.CanPlace(orb.Def, 0, 0, 2));
            Assert.IsTrue(hold.TryPlace(orb, 0, 0, 0));
            Assert.AreEqual(4, hold.GetFreeCellCount());
        }

        [Test]
        public void CargoHold_EmergencyBasketAd_Unlocks4ExtraCellsForMythicLoot()
        {
            var hold = new CargoHoldGrid(cargoLevel: 1, engineLevel: 1);
            Assert.IsTrue(hold.TryAutoFit(hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, false)));
            Assert.IsTrue(hold.TryAutoFit(hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, false)));

            var pearl = hold.CreateUnplacedItem(GameDefs.FindLoot("abyss_pearl"), 13800, false);
            Assert.IsFalse(hold.TryAutoFit(pearl));

            Assert.IsTrue(hold.ActivateEmergencyBasket());
            Assert.IsFalse(hold.ActivateEmergencyBasket());
            Assert.AreEqual(18, hold.GetTotalUsableCells());
            Assert.IsTrue(hold.TryAutoFit(hold.CreateUnplacedItem(GameDefs.FindLoot("admiral_scepter"), 10800, false)));
        }

        [Test]
        public void VoyageSim_AutoHarpoonCannon_SlaysMonstersAndCollectsMagneticGold()
        {
            var p = new PlayerProgress { WinchLevel = 3 }; // 三联鱼叉炮
            var sim = new VoyageSim(p, seed: 42);
            Assert.GreaterOrEqual(sim.Monsters.Count, 8, "开局即应存在活跃巡逻鱼怪与守船巨鲨");

            // 把一只巡逻鱼怪放在射程内，模拟原地激战，鱼叉炮应自动开火并击杀爆出磁吸金币
            var mob = sim.Monsters[0];
            mob.X = sim.BoatX;
            mob.Y = sim.BoatY + 190f;
            mob.Alive = true;

            for (int i = 0; i < 160 && sim.RunBonusGold == 0; i++)
                sim.Step(0.05f, 0f, 0f, out _, out _);

            Assert.IsFalse(mob.Alive, "自动鱼叉炮应能击杀射程内的暗潮鱼怪");
            Assert.GreaterOrEqual(sim.MonstersKilled, 1);
            Assert.Greater(sim.RunBonusGold, 0, "击杀怪物掉落的磁吸金币应飞入战船计入收益");
        }

        [Test]
        public void VoyageSim_LiveWreckHoist_AutoPacksNormalAndOpensDrawerForMythic()
        {
            var p = new PlayerProgress { WinchLevel = 2 };
            var sim = new VoyageSim(p, seed: 55);

            // 1) 普通/古器沉船：靠近即自动拉链起吊，完成时自动装舱不打断战斗！
            var w1 = sim.Wrecks[0];
            w1.Tier = LootRarity.Rare;
            w1.IsLockedChestWreck = false;
            for (int i = 0; i < 200 && !w1.Salvaged; i++)
            {
                if (sim.Phase == VoyagePhase.ModDraft)
                {
                    sim.ChooseSeaMod(0);
                    continue;
                }
                float dx = w1.X - sim.BoatX;
                float dy = w1.Y - sim.BoatY;
                float dist = VoyageSim.Dist(sim.BoatX, sim.BoatY, w1.X, w1.Y);
                sim.Step(0.05f, dist > 70f ? dx : 0f, dist > 70f ? dy : 0f, out _, out _);
            }
            Assert.IsTrue(w1.Salvaged, "靠近沉船应自动拉链完成实时起吊，无需点转盘 QTE");
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase, "普通宝物自动装舱不应弹窗打断战斗");
            Assert.AreEqual(1, sim.Hold.Items.Count);

            // 2) 传世大红沉船：拉链完成时自动切入子弹时间船舱抽屉供玩家爽排！
            var wMythic = sim.Wrecks[sim.Wrecks.Count - 1];
            wMythic.Tier = LootRarity.Mythic;
            wMythic.Salvaged = false;
            wMythic.HoistProgress = 0.85f;
            // 把船移到大红沉船旁继续拉链至 100%（途经击杀掉落改装箱则自动挑选继续航行）
            for (int i = 0; i < 250 && sim.Phase != VoyagePhase.CargoPacking; i++)
            {
                if (sim.Phase == VoyagePhase.ModDraft)
                {
                    sim.ChooseSeaMod(0);
                    continue;
                }
                float dx = wMythic.X - sim.BoatX;
                float dy = wMythic.Y - sim.BoatY;
                float dist = VoyageSim.Dist(sim.BoatX, sim.BoatY, wMythic.X, wMythic.Y);
                sim.Step(0.05f, dist > 70f ? dx : 0f, dist > 70f ? dy : 0f, out _, out _);
            }
            Assert.AreEqual(VoyagePhase.CargoPacking, sim.Phase, "捞出传世大红应滑出船舱拼格高潮");
            Assert.IsNotNull(sim.PendingLoot);
            Assert.AreEqual(LootRarity.Mythic, sim.PendingLoot.Def.Rarity);
        }

        [Test]
        public void VoyageSim_BossTelegraphBreachSonarDamageAndExtraction_WorkEndToEnd()
        {
            var p = new PlayerProgress { WinchLevel = 4, SonarLevel = 2 };
            var sim = new VoyageSim(p, seed: 77);
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, true));
            // 驶出灯塔安全撤离区进入开阔中海再触发巨妖预警（否则停在灯塔内 1.6s 会直接完成安全撤离！）
            sim.PlaceBoatForShowcase(0f, 160f, 90f, -1);

            // 触发深渊巨妖：先进入 2.5s 红涡预警（Alive=false, TelegraphTimer>0），绝不凭空闪现！
            var boss = sim.SpawnBossWithTelegraph(false);
            Assert.IsFalse(boss.Alive);
            Assert.Greater(boss.TelegraphTimer, 2.0f);

            // 推进 2.6s -> 巨妖破水现身（若期间鱼叉炮击杀小怪触发改装3选1，自动选择后继续）
            for (int i = 0; i < 65 && !boss.Alive; i++)
            {
                if (sim.Phase == VoyagePhase.ModDraft)
                {
                    sim.ChooseSeaMod(0);
                    continue;
                }
                if (sim.Phase == VoyagePhase.CargoPacking)
                {
                    if (!sim.TryAutoFitPendingLoot()) sim.DiscardPendingLoot();
                    sim.CloseCargoDrawer(true);
                    continue;
                }
                sim.Step(0.05f, 0f, 0f, out _, out _);
            }
            Assert.IsTrue(boss.Alive, "2.5 秒红涡预警后深渊巨妖应破水而出");

            // 重击声呐不仅晕怪，还应实打实扣血！
            int hpBefore = boss.Hp;
            boss.X = sim.BoatX + 160f;
            boss.Y = sim.BoatY + 120f;
            Assert.IsTrue(sim.TryTriggerSonarPulse(out int hitCount, out _));
            Assert.GreaterOrEqual(hitCount, 1);
            Assert.Less(boss.Hp, hpBefore);
            Assert.Greater(boss.StunTimer, 2.0f);

            // 全速冲回灯塔安全撤离并上秤变现（若途中鱼叉炮轰杀爆出大红或改装箱，自动处理继续撤离！）
            for (int i = 0; i < 400 && sim.Phase != VoyagePhase.Extracted; i++)
            {
                if (sim.Phase == VoyagePhase.ModDraft)
                {
                    sim.ChooseSeaMod(0);
                    continue;
                }
                if (sim.Phase == VoyagePhase.CargoPacking)
                {
                    if (!sim.TryAutoFitPendingLoot()) sim.DiscardPendingLoot();
                    sim.CloseCargoDrawer(true);
                    continue;
                }
                sim.Step(0.05f, VoyageSim.LighthouseX - sim.BoatX, VoyageSim.LighthouseY - sim.BoatY, out _, out _);
            }
            Assert.AreEqual(VoyagePhase.Extracted, sim.Phase);

            var report = sim.BuildAppraisalReport();
            Assert.GreaterOrEqual(report.FinalPayout, 19800);
            int goldBefore = p.Gold;
            int paid = sim.CommitAppraisalToProgress(report);
            Assert.AreEqual(goldBefore + paid, p.Gold);
        }

        [Test]
        public void VoyageSim_SinkingReviveClearAndLockedChestPry_WorkDeterministically()
        {
            var p = new PlayerProgress();
            var sim = new VoyageSim(p, seed: 99);
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("locked_chest"), 1600, false));

            var boss = sim.SpawnBossWithTelegraph(false);
            boss.TelegraphTimer = 0f;
            boss.Alive = true;

            for (int step = 0; step < 260 && sim.Phase == VoyagePhase.Sailing; step++)
            {
                boss.X = sim.BoatX + 18f;
                boss.Y = sim.BoatY + 18f;
                sim.Step(0.25f, 0f, 1f, out _, out _);
            }
            Assert.AreEqual(VoyagePhase.SinkingRescue, sim.Phase);

            // 满血无敌复活 + 震退清场 -> 恢复满耐久回到活态海战
            Assert.IsTrue(sim.ApplyAdRescueRevive());
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase);
            Assert.AreEqual(sim.MaxHullHp, sim.HullHp);
            Assert.Greater(sim.InvulnTimer, 2.5f);

            var report = sim.BuildAppraisalReport();
            int valBefore = report.FinalPayout;
            Assert.IsTrue(sim.PryOpenLockedChest(report, 0));
            Assert.Greater(report.FinalPayout, valBefore);
        }

        [Test]
        public void VoyageSim_SeaCliffPerimeterClampsSmoothly_AndProgressionScalesCleanly()
        {
            var p = new PlayerProgress { Gold = 100000 };
            var sim = new VoyageSim(p, seed: 11);

            // 一直往东开撞到实景火山玄武岩峭壁边界 -> 平滑停在物理边界并上报擦墙事件
            bool brushed = false;
            for (int i = 0; i < 200; i++)
            {
                sim.Step(0.05f, 1f, 0f, out _, out _);
                if (sim.BrushedCliffThisFrame) brushed = true;
            }
            Assert.IsTrue(brushed, "靠近海域峭壁边缘应触发擦礁状态");
            Assert.LessOrEqual(sim.BoatX, VoyageSim.SeaHalfW - VoyageSim.CliffMarginX + 0.1f);

            // 船坞改装鱼叉炮升级验证
            Assert.IsTrue(p.TryBuyUpgrade(ShipUpgradeType.Winch, out _, out int cannonLv));
            Assert.AreEqual(2, cannonLv);
            Assert.AreEqual(2, GameDefs.GetCannonBarrelCount(cannonLv));
            Assert.Greater(GameDefs.GetCannonDamage(cannonLv), GameDefs.GetCannonDamage(1));
        }

        [Test]
        public void VoyageSim_ProgressiveSeaDanger_MythicMaelstromHeist_AndStormSwell_EscalateCleanly()
        {
            var p = new PlayerProgress { WinchLevel = 2 };
            var sim = new VoyageSim(p, seed: 123);

            // 1) 南方灯塔避风浅湾：应为 0 阶「浅湾平潮」，波涛平稳零横推漂流！
            Assert.AreEqual(0, sim.SeaStateTier, "开局南湾灯塔区应为 0 阶浅湾平潮");
            Assert.Less(sim.SeaDangerLevel, 0.25f);
            sim.Step(0.05f, 0f, 0f, out _, out _);
            Assert.AreEqual(0f, sim.StormSwellX, 0.001f);
            Assert.AreEqual(0f, sim.StormSwellY, 0.001f);

            // 2) 驶入中海携带珍奇战利品：进入 1 阶「迷雾涌浪」并产生风浪涌流
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("mutant_angler"), 4600, false));
            sim.PlaceBoatForShowcase(0f, 160f, 90f, -1, forceDread: 38f);
            Assert.AreEqual(1, sim.SeaStateTier, "中海携宝应进入 1 阶迷雾涌浪");

            // 3) 深入北方风暴海沟起吊传世大红沉船：瞬间升级 2 阶「血潮风暴」、苏醒深渊漩涡 + 雷暴 + 红涡巨妖护宝！
            var mythicWreck = sim.Wrecks[sim.Wrecks.Count - 1];
            mythicWreck.Tier = LootRarity.Mythic;
            mythicWreck.Salvaged = false;
            mythicWreck.HoistProgress = 0.0f;
            mythicWreck.X = 0f;
            mythicWreck.Y = 560f;
            sim.PlaceBoatForShowcase(mythicWreck.X - 110f, mythicWreck.Y - 90f, 45f, -1, forceDread: 68f);

            bool sawMaelstrom = false;
            bool sawLightning = false;
            bool sawBossTelegraph = false;
            for (int i = 0; i < 6; i++)
            {
                sim.Step(0.05f, 0f, 0f, out _, out _);
                for (int e = 0; e < sim.FrameEvents.Count; e++)
                {
                    if (sim.FrameEvents[e].Kind == SimEventKind.MaelstromAwakened) sawMaelstrom = true;
                    if (sim.FrameEvents[e].Kind == SimEventKind.LightningStrike) sawLightning = true;
                    if (sim.FrameEvents[e].Kind == SimEventKind.BossTelegraph) sawBossTelegraph = true;
                }
            }
            Assert.AreEqual(2, sim.SeaStateTier, "北方海沟起吊传世大红应升级至 2 阶血潮风暴");
            Assert.GreaterOrEqual(sim.SeaDangerLevel, 0.72f);
            Assert.AreEqual(mythicWreck.Id, sim.ActiveMaelstromWreckId, "起吊大红应激活深渊漩涡");
            Assert.IsTrue(sim.IsHoistUnderHighTension, "大红深渊漩涡起吊应处于高张力状态");
            Assert.IsTrue(sawMaelstrom, "大红沉船锁链应触发 MaelstromAwakened 事件");
            Assert.IsTrue(sawLightning, "大红漩涡苏醒应触发风暴雷电事件");
            Assert.IsTrue(sawBossTelegraph, "大红起吊应自动唤醒 2.5s 深渊巨妖红涡护宝");
            Assert.Greater(System.Math.Abs(sim.StormSwellX) + System.Math.Abs(sim.StormSwellY), 0.1f, "风暴海区应施加真实涌浪动力学推涌");

            // 4) 脱链滑落测试：拉远至断链外时，起吊进度缓慢滑落而非瞬间归零
            float progBeforeSlip = mythicWreck.HoistProgress;
            Assert.Greater(progBeforeSlip, 0.04f);
            sim.PlaceBoatForShowcase(mythicWreck.X, mythicWreck.Y - 340f, 90f, -1, forceDread: 68f);
            for (int i = 0; i < 6; i++) sim.Step(0.05f, 0f, 0f, out _, out _);
            Assert.Less(mythicWreck.HoistProgress, progBeforeSlip, "脱离锚链最大半径后起吊进度应缓慢滑落");
            Assert.Greater(mythicWreck.HoistProgress, 0f, "滑落应渐进保留部分进度而非瞬间清零");
        }

        [Test]
        public void CargoHold_LivingSynergies_AndOverboardKnockOffProtection_WorkAccurately()
        {
            var hold = new CargoHoldGrid(cargoLevel: 2, engineLevel: 2); // 5x4, engine at (3,0),(4,0)
            // 1) 把传世黄金王冠(2x3 -> 旋转为3x2)贴放在顶部主炮槽 + 左侧探照灯槽
            var crown = hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, false);
            Assert.IsTrue(hold.TryPlace(crown, 0, 2, 1)); // occupies x=0..2, y=2..3 (touches both Cannon & Lantern sockets!)

            // 2) 把异变金灯笼鱼(2x2)紧贴王冠且邻接引擎室 -> 激活全部四重羁绊（大红炮+强灯+引擎超频+珍宝相邻连携！）
            var angler = hold.CreateUnplacedItem(GameDefs.FindLoot("mutant_angler"), 4600, false);
            Assert.IsTrue(hold.TryPlace(angler, 3, 1, 0)); // occupies x=3..4, y=1..2 -> touches crown at (2,2) AND engine at (3,0)/(4,0)!

            var syn = hold.ComputeSynergies();
            Assert.AreEqual(2, syn.CannonPowerTier, "传世大红放顶炮槽应激活 2 阶猩红爆炮");
            Assert.IsTrue(syn.HasMythicCannonSplash);
            Assert.AreEqual(2, syn.LanternPowerTier, "高阶宝物放左探照灯槽应激活 2 阶强光破雾");
            Assert.AreEqual(2, syn.EnginePowerTier, "高阶宝物紧贴引擎室应激活 2 阶极速抗涡");
            Assert.GreaterOrEqual(syn.RoyalPairCount, 1, "珍奇与大红紧贴应触发相邻连携溢价");
            Assert.Greater(syn.AppraisalSetBonusRatio, 0.10f);

            // 3) 受重击外缘震落优先候选检验
            var cand = hold.PickKnockOffCandidate();
            Assert.IsNotNull(cand, "满2件以上宝物应能选出暴露外缘震落目标");
        }

        [Test]
        public void VoyageSim_SeaMods_GhostGalleon_MimicLighthouse_AndBloodTideEscape_WorkEndToEnd()
        {
            var p = new PlayerProgress { WinchLevel = 3, EngineLevel = 2 };
            var sim = new VoyageSim(p, seed: 2026);

            // 1) 验证活海域名场面：必刷移动幽灵宝船 + 伪装拟态假灯塔
            SeaMonster galleon = null;
            SeaMonster mimic = null;
            for (int i = 0; i < sim.Monsters.Count; i++)
            {
                if (sim.Monsters[i].Kind == SeaMonsterKind.GhostGalleon) galleon = sim.Monsters[i];
                if (sim.Monsters[i].Kind == SeaMonsterKind.MimicLighthouse) mimic = sim.Monsters[i];
            }
            Assert.IsNotNull(galleon, "每局应生成移动幽灵宝船");
            Assert.IsNotNull(mimic, "每局应生成深海拟态假灯塔");
            Assert.IsTrue(mimic.MimicDisguised, "拟态假灯塔初始应处于安全灯塔伪装状态");

            // 2) 探照灯对准拟态假灯塔照射 -> 识破现形！
            sim.PlaceBoatForShowcase(mimic.X, mimic.Y - 220f, 90f, -1);
            bool exposed = false;
            for (int i = 0; i < 40 && mimic.MimicDisguised; i++)
            {
                sim.Step(0.05f, 0f, 0f, out _, out _);
                for (int e = 0; e < sim.FrameEvents.Count; e++)
                    if (sim.FrameEvents[e].Kind == SimEventKind.MimicExposed) exposed = true;
            }
            Assert.IsFalse(mimic.MimicDisguised, "探照灯照稳应撕破拟态假灯塔伪装");
            Assert.IsTrue(exposed, "识破拟态应触发 MimicExposed 事件");

            // 3) 3 选 1 深海战船改造构筑 -> 装备环绕水雷 & 连锁雷叉生效
            Assert.IsTrue(sim.TriggerModDraftNow());
            Assert.AreEqual(VoyagePhase.ModDraft, sim.Phase);
            Assert.AreEqual(3, sim.PendingModChoices.Count);
            Assert.IsTrue(sim.ChooseSeaMod(0));
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase);
            Assert.AreEqual(1, sim.ModDraftsCompleted);

            sim.ActiveMods[SeaModKind.OrbitMines] = 1;
            sim.Step(0.05f, 0f, 0f, out _, out _);
            Assert.AreEqual(2, sim.OrbitMines.Count, "1级环绕水雷应生成 2 枚旋转浮雷");

            // 4) 大红入舱后触发 30 秒血潮封锁冲线 -> 限时冲回灯塔结算获得 +30% 血潮突围赏金！
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, true), 0, 1, 0);
            sim.PlaceBoatForShowcase(0f, 220f, 270f, -1);
            sim.Step(0.05f, 0f, -1f, out _, out _);
            Assert.IsTrue(sim.BloodTideEscapeActive, "大红入舱处于深海时应自动拉响 30 秒血潮封锁撤离警报");
            Assert.Greater(sim.BloodTideEscapeTimer, 25f);

            // 冲回灯塔安全撤离
            sim.PlaceBoatForShowcase(VoyageSim.LighthouseX, VoyageSim.LighthouseY + 20f, 270f, -1);
            for (int i = 0; i < 30 && sim.Phase != VoyagePhase.Extracted; i++)
                sim.Step(0.05f, 0f, 0f, out _, out _);
            Assert.AreEqual(VoyagePhase.Extracted, sim.Phase);
            Assert.Greater(sim.EscapeBonusGold, 0, "30 秒血潮倒计时内冲回灯塔应发放 +30% 绝命突围赏金");
            var rep = sim.BuildAppraisalReport();
            Assert.AreEqual(sim.EscapeBonusGold, rep.EscapeBonusGold);
        }
    }
}
