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
                Label = "探照雾海实机航行（探照灯光束 + 发光沉船 + 触手海怪追击）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.05f, y = 0.25f, w = 0.90f, h = 0.50f },
                SettleFrames = 8,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterSeaSailing,
            },
            new AuditScenario
            {
                Id = "05_salvage_dial",
                Label = "环形指针暴击打捞盘（绿区/金暴击区/红礁区与旋转指针）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.12f, y = 0.08f, w = 0.76f, h = 0.48f },
                SettleFrames = 6,
                ExtraWaitSec = 0.15f,
                EnterRoutine = EnterSalvageDial,
            },
            new AuditScenario
            {
                Id = "06_cargo_tetris_packing",
                Label = "俄罗斯方块船舱拼格（大红黄金王冠待入舱 + 上半屏实时雾海）",
                IsGameplayStage = true,
                SettleFrames = 6,
                ExtraWaitSec = 0.18f,
                EnterRoutine = EnterCargoPacking,
            },
            new AuditScenario
            {
                Id = "07_blackmarket_appraisal",
                Label = "码头黑市大红上秤鉴宝台（传世词条 + 秘箱撬锁 + 双倍竞拍）",
                IsGameplayStage = false,
                SettleFrames = 8,
                ExtraWaitSec = 0.22f,
                EnterRoutine = EnterAppraisal,
            },
        };

        IEnumerator EnterLoading()
        {
            App.SetLoadingProgressForInspect(0.72f, "正在校准探照灯与深海声呐... 72%");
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
            App.StartVoyage();
            var sim = App.VoyageView.ActiveSim;
            // 推船向前靠近首座沉船，并放一只活跃海怪入镜展示强画面张力
            for (int i = 0; i < 30; i++)
                sim.Step(0.05f, 0f, 1f, out _, out _);
            sim.Krakens[0].Active = true;
            sim.Krakens[0].X = sim.BoatX + 190f;
            sim.Krakens[0].Y = sim.BoatY + 260f;
            yield return null;
        }

        IEnumerator EnterSalvageDial()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null)
            {
                App.StartVoyage();
                sim = App.VoyageView.ActiveSim;
            }
            var w = sim.Wrecks[0];
            for (int i = 0; i < 90 && sim.NearbyWreckId != w.Id; i++)
                sim.Step(0.05f, w.X - sim.BoatX, w.Y - sim.BoatY, out _, out _);
            sim.TryStartSalvage(w.Id);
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
            sim.CancelSalvage();
            sim.Hold.ClearAll();
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("brass_sextant"), 2300, false));
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("mutant_angler"), 4600, false));
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("locked_chest"), 1600, false));
            // 触发打捞出一件 2x3 传世黄金王冠待塞入舱
            var w = sim.Wrecks[0];
            w.Tier = LootRarity.Mythic;
            w.Salvaged = false;
            for (int i = 0; i < 90 && sim.NearbyWreckId != w.Id; i++)
                sim.Step(0.05f, w.X - sim.BoatX, w.Y - sim.BoatY, out _, out _);
            sim.TryStartSalvage(w.Id);
            if (sim.Dial != null)
            {
                sim.Dial.Progress = 0.9f;
                sim.Dial.NeedleDeg = sim.Dial.CritZoneDeg;
                sim.TapSalvageDial(out _);
            }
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
            sim.Hold.ClearAll();
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, true));
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("locked_chest"), 1600, false));
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("brass_sextant"), 2300, false));
            App.OnVoyageExtracted(sim);
            yield return null;
        }
    }
}
#endif
