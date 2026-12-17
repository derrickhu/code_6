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
    /// 《暗潮摸金船》v6.0 【一体分屏 · 无尽破浪远航 × 战中实时甲板 2合1 × 物理扩船】全流程双分辨率 GPU 实机验收驱动（9 屏全覆盖）。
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

        public string ProjectName => "暗潮摸金船 (code_6 v6.0)";
        public float DesignWidth => PortraitViewport.DesignW;
        public float DesignHeight => PortraitViewport.DesignH;

        public ArtStyleProfile GetArtStyleProfile() => new ArtStyleProfile
        {
            styleName = "dredge_dark_maritime_extraction",
            description = "《暗潮摸金船》v6.0：上半屏无尽滚动油彩活海激战 + 中部实木舰舷栏 + 下半屏深木战舰实时 2合1 甲板，零米黄弹窗零小笼子。",
            maxPureWhiteRatio = 0.20f,
            maxNeonGlareRatio = 0.14f,
            minStageLuminanceSpan = 0.24f,
            minStageFigureGroundSep = 0.04f,
            enforceTextContrast = true,
            minReadableFontDesignPx = 22f,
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
            p.BestSingleHaul = 28600;
            p.CargoLevel = 2;
            p.EngineLevel = 2;
            p.WinchLevel = 2;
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
                Label = "船坞实战改装弹窗（扩甲板/涡轮/炮增幅/钢甲/声呐）",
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
                Id = "04_split_deck_prep",
                Label = "一体分屏起手整备（上方活海直呈 + 下方 6x3 扩船甲板 + 2合1与扩建板）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.05f, y = 0.48f, w = 0.90f, h = 0.38f },
                SettleFrames = 8,
                ExtraWaitSec = 0.22f,
                EnterRoutine = EnterSplitDeckPrep,
            },
            new AuditScenario
            {
                Id = "05_split_sector1_battle",
                Label = "一体分屏海区1无尽远航激战（上屏狂潮割草+探照聚光 / 下屏实时2合1）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.05f, y = 0.48f, w = 0.90f, h = 0.38f },
                SettleFrames = 8,
                ExtraWaitSec = 0.24f,
                EnterRoutine = EnterSplitSector1Battle,
            },
            new AuditScenario
            {
                Id = "06_split_sector2_ghost_galleon",
                Label = "一体分屏鬼船海峡聚光拦截（幽灵宝船横穿 + 秘宝残骸 + 超导冰雷连线）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.05f, y = 0.48f, w = 0.90f, h = 0.38f },
                SettleFrames = 8,
                ExtraWaitSec = 0.24f,
                EnterRoutine = EnterSplitSector2GhostGalleon,
            },
            new AuditScenario
            {
                Id = "07_split_sector5_kraken_boss",
                Label = "一体分屏巨妖巢穴暴风决战（暴雨雷暴 + 深渊巨妖王 + Lv.3神装齐射 ×3.2）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.05f, y = 0.48f, w = 0.90f, h = 0.38f },
                SettleFrames = 8,
                ExtraWaitSec = 0.24f,
                EnterRoutine = EnterSplitSector5KrakenBoss,
            },
            new AuditScenario
            {
                Id = "08_blackmarket_appraisal",
                Label = "码头黑市鉴宝估价（随时返航海区倍率 + 连线溢价 + 传世大红）",
                IsGameplayStage = false,
                SettleFrames = 8,
                ExtraWaitSec = 0.22f,
                EnterRoutine = EnterAppraisal,
            },
        };

        IEnumerator EnterLoading()
        {
            App.SetLoadingProgressForInspect(0.74f, "正在装填甲板鱼叉炮与雷电塔...");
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

        IEnumerator EnterSplitDeckPrep()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.StartVoyage();
            var sim = App.VoyageView.ActiveSim;

            // 构建零重叠 6×3 扩船甲板：中央 12 格全线激活【超频+超导冰雷+秘宝溢价】+ 两侧暗铁可扩船格 + 底部亮绿【可2合1!】与【扩船+2格】！
            sim.Hold.ClearAll();
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 2), 1, 1, 0); // (1,1)+(1,2)
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.OverclockGear, 2), 2, 2, 0); // (2,2) 同步超频主炮+雷塔+龙珠!
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 2), 3, 2, 0);     // (3,2) 与冰锚触发超导冰雷!
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.FrostAnchor, 1), 4, 1, 0);   // (4,1)+(4,2)
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("abyss_pearl"), 13800, true), 2, 0, 0); // (2,0)..(3,1)

            sim.PrepTray.Clear();
            sim.PrepTray.Add(sim.Hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 2)); // 亮【可2合1!】
            sim.PrepTray.Add(sim.Hold.CreateUnplacedWeapon(DeckItemKind.DeckPlank, 1));     // 亮【扩船+2格】
            sim.PrepTray.Add(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("mutant_angler"), 4600, false));
            sim.SetupForShowcaseSector(1, VoyagePhase.DeckPrep);
            App.VoyageView.SyncOverlayVisibility();
            yield return null;
        }

        IEnumerator EnterSplitSector1Battle()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.SetupForShowcaseSector(1, VoyagePhase.Sailing);
            sim.SetFocusPoint(85f, 225f);
            App.VoyageView.SyncOverlayVisibility();
            for (int i = 0; i < 18; i++)
                sim.Step(0.05f, out _, out _);
            yield return null;
        }

        IEnumerator EnterSplitSector2GhostGalleon()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.SetupForShowcaseSector(2, VoyagePhase.Sailing);
            sim.SetFocusPoint(115f, 205f);
            App.VoyageView.SyncOverlayVisibility();
            for (int i = 0; i < 16; i++)
                sim.Step(0.05f, out _, out _);
            yield return null;
        }

        IEnumerator EnterSplitSector5KrakenBoss()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.Hold.TryAutoExpandPlank(out _);
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedWeapon(DeckItemKind.MineBay, 2));
            sim.SetupForShowcaseSector(5, VoyagePhase.Sailing);
            sim.SetFocusPoint(25f, 148f);
            App.VoyageView.SyncOverlayVisibility();
            for (int i = 0; i < 16; i++)
                sim.Step(0.05f, out _, out _);
            App.VoyageView.TriggerShowcaseLightning(0.42f);
            yield return null;
        }

        IEnumerator EnterAppraisal()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.SetupForShowcaseSector(3, VoyagePhase.Sailing);
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, true));
            sim.Hold.TryAutoFit(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("locked_chest"), 1600, false));
            sim.ChooseExtractNow();
            App.OnVoyageExtracted(sim);
            yield return null;
        }
    }
}
#endif
