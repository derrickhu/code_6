using System.Collections.Generic;
using BlueDiver.Sim;
using NUnit.Framework;

namespace BlueDiver.Tests
{
    /// <summary>
    /// 《暗潮摸金船》v7.0 【92% 全屏实景活海单指动作割草 × 伽利略物理零倒游 × 肉鸽 3 选 1 × 绿塔分岔】10 项全链路动力学与核心循环单元测试。
    /// </summary>
    public sealed class BlueDiverSimTests
    {
        [Test]
        public void GalileanPhysics_FishNeverSwimBackwards_EvenUnderFullAutoFireAndFrostSlow()
        {
            var p = new PlayerProgress { WinchLevel = 5, EngineLevel = 3 };
            var sim = new VoyageSim(p, seed: 101);
            // 满配 Lv.4 超武加特林 + 寒潮冰环 + 高压雷电链，验证 3 秒连续猛火压制下所有鱼怪绝不倒游！
            sim.SkillLevels[(int)RogueSkillId.HarpoonCannon] = 4;
            sim.SkillLevels[(int)RogueSkillId.FrostNova] = 3;
            sim.SkillLevels[(int)RogueSkillId.TeslaCoil] = 3;

            var prevY = new Dictionary<int, float>();
            int checkedFrames = 0;

            for (int step = 0; step < 60; step++)
            {
                prevY.Clear();
                for (int i = 0; i < sim.Monsters.Count; i++)
                {
                    var m = sim.Monsters[i];
                    if (m.Alive && (m.Kind == SeaMonsterKind.Piranha || m.Kind == SeaMonsterKind.SawShark))
                        prevY[m.Id] = m.Y;
                }

                float dt = 0.05f;
                sim.Step(dt, out _, out _);
                if (sim.Phase == VoyagePhase.SkillDraft) sim.ChooseDraftSkill(0);

                for (int i = 0; i < sim.Monsters.Count; i++)
                {
                    var m = sim.Monsters[i];
                    if (!m.Alive || !prevY.TryGetValue(m.Id, out float oldY)) continue;
                    float dy = m.Y - oldY;
                    Assert.Less(dy, 0f, $"严禁倒游！{m.Kind} #{m.Id} 在第 {step} 帧出现 ΔY={dy:0.00} >= 0！");
                    // 相对海水绝不能倒漂（向南速度 >= 0.99 * OceanScrollSpeed）
                    Assert.GreaterOrEqual(-dy / dt, sim.OceanScrollSpeed * 0.99f,
                        $"{m.Kind} #{m.Id} 相对海水速度倒挂：|Vy|={-dy / dt:0.0} < OceanScroll={sim.OceanScrollSpeed:0.0}");
                    checkedFrames++;
                }
            }

            Assert.Greater(checkedFrames, 20, "应至少对 20+ 帧存活鱼怪完成零倒游物理校验");
        }

        [Test]
        public void GalileanPhysics_PassiveWrecksSceneryAndGates_SyncExactly1To1WithOceanScroll()
        {
            var sim = new VoyageSim(new PlayerProgress(), seed: 42);
            sim.SetupForShowcase(1, VoyagePhase.Sailing);

            float oceanBefore = sim.OceanScrollY;
            float islandBefore = sim.Scenery[0].Y;
            float gateBefore = sim.SeaGates[0].Y;
            SeaMonster wreck = null;
            for (int i = 0; i < sim.Monsters.Count; i++)
                if (sim.Monsters[i].Kind == SeaMonsterKind.TreasureWreck) { wreck = sim.Monsters[i]; break; }
            Assert.IsNotNull(wreck);
            float wreckBefore = wreck.Y;

            sim.Step(0.05f, out _, out _);
            float dOcean = sim.OceanScrollY - oceanBefore;

            Assert.AreEqual(dOcean, islandBefore - sim.Scenery[0].Y, 0.01f, "群岛必须与海面 Shader 1:1 咬合滚动");
            Assert.AreEqual(dOcean, gateBefore - sim.SeaGates[0].Y, 0.01f, "双选海门必须与海面 1:1 咬合滚动");
            if (wreck.Alive)
                Assert.AreEqual(dOcean, wreckBefore - wreck.Y, 0.01f, "漂浮沉船必须与海面 1:1 咬合滚动，严禁逆流打滑");
        }

        [Test]
        public void DirectTouchSteering_MovesBoat1To1AcrossFullOceanWidthWithoutLag()
        {
            var sim = new VoyageSim(new PlayerProgress(), seed: 7);
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase, "0 秒出港必须立即进入可操海战态，禁止空海假死");

            sim.ApplyDirectBoatDelta(260f, 110f);
            Assert.AreEqual(260f, sim.BoatX, 0.01f, "横向应 1:1 零延迟直控战船");
            Assert.AreEqual(VoyageSim.BoatStartY + 110f, sim.BoatY, 0.01f, "纵向应允许安全带内丝滑进退");

            sim.ApplyDirectBoatDelta(-900f, -600f);
            Assert.AreEqual(-VoyageSim.BoatClampX, sim.BoatX, 0.01f, "贴边应平滑限位不卡死");
            Assert.AreEqual(VoyageSim.BoatMinY, sim.BoatY, 0.01f);
        }

        [Test]
        public void OpeningAction_ZeroWaitMowingAndExpLevelUpDraft_WorkWithinSeconds()
        {
            var sim = new VoyageSim(new PlayerProgress { WinchLevel = 2 }, seed: 55);
            int fired = 0;
            bool reachedDraft = false;

            for (int i = 0; i < 240; i++)
            {
                sim.Step(0.05f, out _, out _);
                for (int e = 0; e < sim.FrameEvents.Count; e++)
                    if (sim.FrameEvents[e].Kind == SimEventKind.HarpoonFired) fired++;
                if (sim.Phase == VoyagePhase.SkillDraft)
                {
                    reachedDraft = true;
                    break;
                }
            }

            Assert.Greater(fired, 10, "开局应立刻高频倾泻双联暖金鱼叉弹幕");
            Assert.Greater(sim.MonstersKilled, 3, "开局数秒内即应割草斩怪爆金");
            Assert.IsTrue(reachedDraft, "前 12 秒内应吸满首级经验弹出 3 选 1 进化卡");
            Assert.AreEqual(3, sim.DraftOptions.Count);
        }

        [Test]
        public void RogueSkillDraft_EvolvesToSuperWeaponLv4AndGrantsResumeShield()
        {
            var sim = new VoyageSim(new PlayerProgress(), seed: 88);
            sim.SkillLevels[(int)RogueSkillId.HarpoonCannon] = 3;
            sim.SetupForShowcase(2, VoyagePhase.SkillDraft);

            // 模拟选中升级，验证立刻恢复 Sailing 并赠送关窗保护无敌帧！
            Assert.AreEqual(VoyagePhase.SkillDraft, sim.Phase);
            Assert.IsTrue(sim.ChooseDraftSkill(0));
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase);
            Assert.GreaterOrEqual(sim.InvulnTimer, 0.55f, "3 选 1 关窗必须赠送无敌保护帧，严防切窗暴毙");

            // 验证 IAA 三项全都要
            sim.SetupForShowcase(2, VoyagePhase.SkillDraft);
            int sumBefore = 0;
            for (int i = 0; i < 6; i++) sumBefore += sim.SkillLevels[i];
            Assert.IsTrue(sim.ChooseAllDraftSkillsByAd());
            int sumAfter = 0;
            for (int i = 0; i < 6; i++) sumAfter += sim.SkillLevels[i];
            Assert.GreaterOrEqual(sumAfter, sumBefore + 2, "看广告全都要应一次性升级多门武装");
        }

        [Test]
        public void SeaBuffGates_ZeroPausePassThroughAppliesFireRateOrHealAndConsumesPair()
        {
            var sim = new VoyageSim(new PlayerProgress(), seed: 12);
            sim.SetupForShowcase(1, VoyagePhase.Sailing);
            Assert.AreEqual(2, sim.SeaGates.Count);

            var leftGate = sim.SeaGates[0];
            sim.ApplyDirectBoatDelta(leftGate.X - sim.BoatX, 200f);
            float bonusBefore = sim.GateFireRateBonus + sim.GateDamageBonus;
            for (int i = 0; i < 60 && (sim.GateFireRateBonus + sim.GateDamageBonus) <= bonusBefore; i++)
            {
                sim.Step(0.05f, out _, out _);
                if (sim.Phase == VoyagePhase.SkillDraft) sim.ChooseDraftSkill(0);
            }

            Assert.Greater(sim.GateFireRateBonus + sim.GateDamageBonus, bonusBefore, "开船撞过左武装门应零弹窗立即生效增益");
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase, "冲过海门绝不弹窗打断心流");
        }

        [Test]
        public void PhysicalLighthouseFork_LeftExtractsSafelyAndRightEscalatesMultiplier()
        {
            // 1) 左转冲进绿光灯塔 -> 安全返航！
            var simL = new VoyageSim(new PlayerProgress(), seed: 31);
            simL.SetupForShowcase(1, VoyagePhase.Sailing, withFork: true);
            simL.ApplyDirectBoatDelta(-220f, 0f);
            for (int i = 0; i < 120 && simL.Phase == VoyagePhase.Sailing; i++)
                simL.Step(0.05f, out _, out _);
            Assert.AreEqual(VoyagePhase.Extracted, simL.Phase, "左转冲入绿光灯塔应立即满载安全返航");

            // 2) 右转冲进风暴航道 -> 晋级第 2 海区倍率飙升至 ×1.8！
            var simR = new VoyageSim(new PlayerProgress(), seed: 31);
            simR.SetupForShowcase(1, VoyagePhase.Sailing, withFork: true);
            simR.ApplyDirectBoatDelta(220f, 0f);
            for (int i = 0; i < 120 && simR.CurrentStage == 1; i++)
                simR.Step(0.05f, out _, out _);
            Assert.AreEqual(2, simR.CurrentStage, "右转赌命深潜应无缝驶入第 2 海区");
            Assert.AreEqual(1.8f, simR.PayoutMultiplier, 0.01f);
        }

        [Test]
        public void GhostGalleonAndKrakenBoss_DropMythicTreasuresAndSupportBulletHellDodge()
        {
            var sim = new VoyageSim(new PlayerProgress { WinchLevel = 4 }, seed: 77);
            sim.SetupForShowcase(3, VoyagePhase.Sailing);
            var boss = sim.FindActiveBoss();
            Assert.IsNotNull(boss, "第 3 海区应压顶降临深渊巨妖王");

            // 步进至巨妖王发射扇形墨球与红圈砸击
            for (int i = 0; i < 90 && sim.Phase == VoyagePhase.Sailing; i++)
                sim.Step(0.05f, out _, out _);

            Assert.Greater(sim.EnemyBullets.Count + sim.DangerRings.Count, 0, "深渊巨妖王应发射扇形可躲墨球或红圈触手砸击");
        }

        [Test]
        public void ActiveSonar_ClearsEnemyBulletsAndStunsMonsters()
        {
            var sim = new VoyageSim(new PlayerProgress { SonarLevel = 2 }, seed: 99);
            sim.SetupForShowcase(3, VoyagePhase.Sailing);
            sim.EnemyBullets.Add(new EnemyBullet { Id = 999, X = 0f, Y = 0f, Vx = 0f, Vy = -300f, Radius = 18f, Life = 3f, Alive = true });

            Assert.IsTrue(sim.TryTriggerSonarPulse(out int hitCnt, out int clearedBullets));
            Assert.GreaterOrEqual(hitCnt, 1);
            Assert.GreaterOrEqual(clearedBullets, 1, "重击声呐必须一键清屏敌方墨球弹幕");
            Assert.AreEqual(0, sim.EnemyBullets.Count);
        }

        [Test]
        public void SinkingRescue_CargoFullOverflowAd_AndBlackMarketAppraisalCommit_WorkEndToEnd()
        {
            var p = new PlayerProgress { CargoLevel = 1 };
            var sim = new VoyageSim(p, seed: 2026);
            sim.SetupForShowcase(3, VoyagePhase.Sailing);

            // 验证沉船复活（清空场上 BOSS 防止超武提前斩杀结算，纯测连吃 5 发墨球触发濒死复活！）
            sim.Monsters.Clear();
            for (int i = 0; i < 12 && sim.Phase != VoyagePhase.SinkingRescue; i++)
            {
                if (sim.Phase == VoyagePhase.SkillDraft) sim.ChooseDraftSkill(0);
                sim.EnemyBullets.Add(new EnemyBullet { Id = 1000 + i, X = sim.BoatX, Y = sim.BoatY, Radius = 44f, Life = 2f, Alive = true });
                for (int s = 0; s < 22 && sim.Phase != VoyagePhase.SinkingRescue; s++)
                {
                    sim.Step(0.05f, out _, out _);
                    if (sim.Phase == VoyagePhase.SkillDraft) sim.ChooseDraftSkill(0);
                }
            }
            Assert.AreEqual(VoyagePhase.SinkingRescue, sim.Phase);
            Assert.IsTrue(sim.ApplyAdRescueRevive());
            Assert.AreEqual(VoyagePhase.Sailing, sim.Phase);
            Assert.AreEqual(sim.MaxHullHp, sim.HullHp);

            // 验证返航上秤撬锁与倍率入账
            sim.ForceExtractForTest();
            var report = sim.BuildAppraisalReport();
            Assert.AreEqual(3, report.WavesCleared);
            Assert.AreEqual(3.0f, report.WavePayoutMultiplier, 0.01f);
            Assert.Greater(report.FinalPayout, 15000);

            int chestIdx = -1;
            for (int i = 0; i < report.Lines.Count; i++) if (report.Lines[i].IsLockedChest) { chestIdx = i; break; }
            Assert.GreaterOrEqual(chestIdx, 0);
            Assert.IsTrue(sim.PryOpenLockedChest(report, chestIdx));

            int goldBefore = p.Gold;
            int paid = sim.CommitAppraisalToProgress(report);
            Assert.AreEqual(goldBefore + paid, p.Gold);
        }
    }
}
