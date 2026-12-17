#if STUDIO_TEST_HARNESS
using System.Collections;
using System.Collections.Generic;
using BlueDiver.Game;
using BlueDiver.Sim;
using Studio.TestHarness;
using UnityEngine;

namespace BlueDiver.TestHarness
{
    /// <summary>
    /// 《暗潮摸金船》(code_6) 4 层实机审美 + 动态活力 + 全流程 TDD 体检驱动：
    /// 覆盖启动封面、迷雾码头主城、船坞改装、百宝藏馆、探照雾海航行、环形指针暴击打捞、
    /// 俄罗斯方块船舱拼格（含传世大红待入舱）、码头黑市大红鉴宝台共 8 大实机核心屏！
    /// </summary>
    public sealed class BlueDiverAuditDriver : IAestheticAuditDriver
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttachIfAuditMode()
        {
            if (!DualResAuditRunner.HasCliAuditFlag(out string outDir, out string profile, out bool capsule))
                return;
            DualResAuditRunner.StartAudit(new BlueDiverAuditDriver(), outDir, profile, capsule);
        }

        public string ProjectName => "暗潮摸金船 (code_6)";
        public float DesignWidth => PortraitViewport.DesignW;
        public float DesignHeight => PortraitViewport.DesignH;

        public ArtStyleProfile GetArtStyleProfile() => new ArtStyleProfile
        {
            styleName = "dredge_dark_maritime_extraction",
            description = "《渔帆暗涌》深海油彩微恐摸金：冷靛黑雾海洋对比暖琥珀探照灯与猩红/耀金传世大红，低噪暗金铜艺面板，严禁刺眼大面积纯白。",
            maxPureWhiteRatio = 0.20f,
            maxNeonGlareRatio = 0.14f,
            minStageLuminanceSpan = 0.28f,
            minStageFigureGroundSep = 0.04f,
            enforceTextContrast = true,
            minReadableFontDesignPx = 24f,
        };

        public IEnumerator WaitUntilGameReady()
        {
            int guard = 0;
            while ((BlueDiverApp.Instance == null || BlueDiverApp.Instance.HarborHub == null || PortraitViewport.PhoneRoot == null) && guard < 180)
            {
                guard++;
                yield return null;
            }
            for (int i = 0; i < 6; i++) yield return null;
        }

        public RectTransform ResolvePhoneRoot() => PortraitViewport.PhoneRoot;

        public void ConfigureResolutionProfile(string profileName, bool simulateCapsule, float simulatedCapsuleBottomPx)
        {
            float bottomSafePx = simulateCapsule ? Screen.height * 0.028f : 0f;
            PortraitViewport.SetSimulatedSafeInsets(simulateCapsule ? simulatedCapsuleBottomPx : 0f, bottomSafePx);
        }

        BlueDiverApp App => BlueDiverApp.Instance;

        void SeedShowcaseProgress()
        {
            var p = App.Progress;
            p.Gold = 12800;
            p.VoyageCount = 2;
            p.BestSingleHaul = 24600;
            p.CargoLevel = 2;
            p.EngineLevel = 2;
            p.UnlockedZoneMax = 1;
            p.SelectedZoneIndex = 0;
            p.TutorialCompleted = true;
            foreach (var id in new[] { "pearl_shell", "bronze_pocket", "brass_sextant", "mutant_angler", "emperor_crown" })
            {
                var c = p.GetOrCreateCodex(id);
                c.Discovered = true;
                c.TotalExtracted = 2;
                c.BestValue = GameDefs.FindLoot(id).BaseValue;
            }
        }

        public IReadOnlyList<AuditScenario> BuildScenarios() => new List<AuditScenario>
        {
            new AuditScenario
            {
                Id = "00_loading_screen",
                Label = "统一合规启动封面（暗潮摸金船 + CADPA 12+）",
                IsLoadingScreen = true,
                SettleFrames = 6,
                ExtraWaitSec = 0.10f,
                EnterRoutine = EnterLoading,
                ExitRoutine = ExitLoading,
            },
            new AuditScenario
            {
                Id = "01_harbor_hub",
                Label = "迷雾码头主城（实景泊港摸金船 + 暖灯海湾 + 极简操控坞）",
                IsGameplayStage = true,
                IsFtueStart = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.10f, y = 0.34f, w = 0.80f, h = 0.34f },
                SettleFrames = 8,
                ExtraWaitSec = 0.20f,
                EnterRoutine = EnterHarborHub,
            },
            new AuditScenario
            {
                Id = "02_shipyard_upgrade",
                Label = "船坞实战改装弹窗（扩舱/缩引擎/暴击绞盘/声呐）",
                IsGameplayStage = false,
                SettleFrames = 6,
                ExtraWaitSec = 0.15f,
                EnterRoutine = EnterShipyardModal,
            },
            new AuditScenario
            {
                Id = "03_codex_museum",
                Label = "深海百宝藏馆（12 件异形珍宝图鉴）",
                IsGameplayStage = false,
                SettleFrames = 6,
                ExtraWaitSec = 0.15f,
                EnterRoutine = EnterCodexModal,
            },
            new AuditScenario
            {
                Id = "04_voyage_sea_sailing",
                Label = "浅湾平潮实机海战（动态碧海波涛 + 宽幅明亮探照灯 + 双联鱼叉炮）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.05f, y = 0.25f, w = 0.90f, h = 0.50f },
                SettleFrames = 8,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterSeaSailing,
            },
            new AuditScenario
            {
                Id = "05_live_hoist_and_boss_telegraph",
                Label = "北方血潮风暴大红夺宝（环绕浮雷 + 幽灵宝船 + 深渊漩涡 + 巨妖红涡 + 30s血潮）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.05f, y = 0.25f, w = 0.90f, h = 0.50f },
                SettleFrames = 8,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterLiveHoistAndTelegraph,
            },
            new AuditScenario
            {
                Id = "06_cargo_tetris_packing",
                Label = "活体船舱羁绊拼格（炮/灯/引擎槽位 + 传世大红待入舱）",
                IsGameplayStage = true,
                SettleFrames = 6,
                ExtraWaitSec = 0.18f,
                EnterRoutine = EnterCargoPacking,
            },
            new AuditScenario
            {
                Id = "07_mod_draft_3pick",
                Label = "局内深海战船改造 3 选 1 构筑弹窗（连锁雷叉/环绕水雷/破浪撞角）",
                IsGameplayStage = false,
                SettleFrames = 6,
                ExtraWaitSec = 0.16f,
                EnterRoutine = EnterModDraft,
            },
            new AuditScenario
            {
                Id = "08_blackmarket_appraisal",
                Label = "码头黑市大红上秤鉴宝台（传世词条 + 船舱连携/血潮赏金 + 双倍竞拍）",
                IsGameplayStage = false,
                SettleFrames = 8,
                ExtraWaitSec = 0.22f,
                EnterRoutine = EnterAppraisal,
            },
        };

        IEnumerator EnterLoading()
        {
            App.SetLoadingProgressForInspect(0.72f, "正在校准探照灯与深海声呐...");
            yield return null;
        }

        IEnumerator ExitLoading()
        {
            App.HideLoadingForAudit();
            yield return null;
        }

        IEnumerator EnterHarborHub()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.ShowHarborHub();
            App.HarborHub.CloseModal();
            yield return null;
        }

        IEnumerator EnterShipyardModal()
        {
            App.ShowHarborHub();
            App.HarborHub.OpenModal("upgrade");
            yield return null;
        }

        IEnumerator EnterCodexModal()
        {
            App.ShowHarborHub();
            App.HarborHub.OpenModal("codex");
            yield return null;
        }

        IEnumerator EnterSeaSailing()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.Progress.WinchLevel = 2; // 双联鱼叉炮展示火力爽感
            App.StartVoyage();
            var sim = App.VoyageView.ActiveSim;
            // 在开阔水域迎战巡逻暗潮鱼怪与锯齿鲨，清晰展现双联自动鱼叉炮弹道、海怪血条、灯塔与火山绝壁海界！
            for (int i = 0; i < 14; i++)
                sim.Step(0.05f, -0.35f, 0.94f, out _, out _);
            yield return null;
        }

        IEnumerator EnterLiveHoistAndTelegraph()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null)
            {
                App.StartVoyage();
                sim = App.VoyageView.ActiveSim;
            }
            // 将镜头推进至北方凶险深渊风暴海域（BoatY ≈ +440, Dread = 74%，触发 血潮风暴 + 暴雨 + 涌浪 + 探照灯收窄颤动！）
            var w = sim.Wrecks[sim.Wrecks.Count - 1];
            w.Tier = LootRarity.Mythic;
            w.IsLockedChestWreck = false;
            w.Salvaged = false;
            w.X = -48f;
            w.Y = 530f;
            w.HoistProgress = 0.52f;
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("brass_sextant"), 2300, false));
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("mutant_angler"), 4600, false));

            // 停靠在大红沉船左下方黄金绕涡起吊位：展示 v4.0 环绕水雷 + 幽灵宝船 + 拟态灯妖 + 炽红锚链 + 深渊漩涡 + 巨妖红涡！
            sim.ActiveMods[SeaModKind.OrbitMines] = 1;
            sim.ActiveMods[SeaModKind.ChainLightning] = 1;
            sim.PlaceBoatForShowcase(w.X - 108f, w.Y - 98f, 44f, w.Id, forceDread: 74f);
            for (int i = 0; i < 6; i++)
                sim.Step(0.05f, 0f, 0f, out _, out _);
            sim.ModCrates.Clear();
            if (sim.Phase == VoyagePhase.ModDraft) sim.ChooseSeaMod(0);
            // 安排幽灵宝船与拟态灯妖位于开阔侧翼，与红涡巨妖、大红沉船构图零重叠！
            for (int i = 0; i < sim.Monsters.Count; i++)
            {
                var mm = sim.Monsters[i];
                if (mm.Kind == SeaMonsterKind.GhostGalleon)
                {
                    mm.Alive = true;
                    mm.X = w.X - 210f;
                    mm.Y = w.Y + 210f;
                    mm.PatrolHomeX = mm.X;
                    mm.PatrolHomeY = mm.Y;
                    mm.AngleDeg = -35f;
                }
                else if (mm.Kind == SeaMonsterKind.MimicLighthouse)
                {
                    mm.Alive = true;
                    mm.MimicDisguised = false;
                    mm.X = w.X + 205f;
                    mm.Y = w.Y - 220f;
                }
            }
            // 维持构图干净的 2.5s 深渊巨妖红涡破水预警在右上方，破暗双光点张力拉满！
            for (int i = sim.Monsters.Count - 1; i >= 0; i--)
                if (sim.Monsters[i].Kind == SeaMonsterKind.KrakenBoss) sim.Monsters.RemoveAt(i);
            var boss = sim.SpawnBossWithTelegraph(true);
            boss.X = w.X + 215f;
            boss.Y = w.Y + 35f;
            // 清理与红涡、大红沉船、幽灵宝船及拟态灯妖过近的其它非主沉船（确保电影级主体突出、零名牌拥挤！）
            for (int i = 0; i < sim.Wrecks.Count - 1; i++)
            {
                var ow = sim.Wrecks[i];
                if (VoyageSim.Dist(ow.X, ow.Y, boss.X, boss.Y) < 340f
                    || VoyageSim.Dist(ow.X, ow.Y, w.X, w.Y) < 380f
                    || VoyageSim.Dist(ow.X, ow.Y, w.X - 210f, w.Y + 210f) < 260f
                    || VoyageSim.Dist(ow.X, ow.Y, w.X + 205f, w.Y - 220f) < 260f)
                {
                    ow.X = (i % 2 == 0 ? -520f : 520f);
                    ow.Y = -260f + i * 55f;
                }
            }
            yield return null;
        }

        IEnumerator EnterCargoPacking()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null)
            {
                App.StartVoyage();
                sim = App.VoyageView.ActiveSim;
            }
            sim.CloseCargoDrawer(true);
            if (sim.Phase == VoyagePhase.ModDraft) sim.ChooseSeaMod(0);
            sim.ModCrates.Clear();
            // 清掉旧红涡预警防残留在船舱顶栏上方
            for (int i = sim.Monsters.Count - 1; i >= 0; i--)
                if (sim.Monsters[i].Kind == SeaMonsterKind.KrakenBoss && sim.Monsters[i].TelegraphTimer > 0f)
                    sim.Monsters.RemoveAt(i);
            sim.Hold.ClearAll();
            // 故意把珍奇鱼和六分仪摆在主炮槽/探照灯槽/引擎旁，展示活体船舱羁绊激活实效！
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("mutant_angler"), 4600, false), 1, 2, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("locked_chest"), 1600, false), 3, 2, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("brass_sextant"), 2300, false), 0, 1, 0);
            // 触发打捞出一件 2x3 传世黄金王冠待塞入舱
            var w = sim.Wrecks[0];
            w.Tier = LootRarity.Mythic;
            w.Salvaged = false;
            w.HoistProgress = 0.94f;
            sim.PlaceBoatForShowcase(w.X - 96f, w.Y - 82f, 42f, w.Id, forceDread: 32f);
            for (int i = 0; i < 40 && sim.Phase == VoyagePhase.Sailing; i++)
                sim.Step(0.05f, 0f, 0f, out _, out _);
            yield return null;
        }

        IEnumerator EnterModDraft()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null)
            {
                App.StartVoyage();
                sim = App.VoyageView.ActiveSim;
            }
            sim.CloseCargoDrawer(true);
            if (sim.Phase == VoyagePhase.ModDraft) sim.ChooseSeaMod(0);
            sim.ModCrates.Clear();
            sim.TriggerModDraftNow();
            yield return null;
        }

        IEnumerator EnterAppraisal()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null)
            {
                App.StartVoyage();
                sim = App.VoyageView.ActiveSim;
            }
            sim.CloseCargoDrawer(true);
            if (sim.Phase == VoyagePhase.ModDraft) sim.ChooseSeaMod(0);
            sim.ModCrates.Clear();
            if (sim.Phase == VoyagePhase.ModDraft) sim.ChooseSeaMod(0);
            sim.Hold.ClearAll();
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, true), 0, 1, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("mutant_angler"), 4600, false), 2, 2, 0);
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("locked_chest"), 1600, false));
            App.OnVoyageExtracted(sim);
            yield return null;
        }
    }
}
#endif
