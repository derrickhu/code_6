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
    /// 《暗潮摸金船》v5.0 【甲板 2 合 1 合成质变 × 狂潮割草 × 贪婪撤离赌局】全流程双分辨率 GPU 实机验收驱动（9 屏全覆盖）。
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

        public string ProjectName => "暗潮摸金船 (code_6 v5.0)";
        public float DesignWidth => PortraitViewport.DesignW;
        public float DesignHeight => PortraitViewport.DesignH;

        public ArtStyleProfile GetArtStyleProfile() => new ArtStyleProfile
        {
            styleName = "dredge_dark_maritime_extraction",
            description = "《暗潮摸金船》v5.0：物理锚定油彩活海 + 甲板 2 合 1 合成发光连线 + 高密度怪潮割草 + 贪婪撤离赌局。",
            maxPureWhiteRatio = 0.20f,
            maxNeonGlareRatio = 0.14f,
            minStageLuminanceSpan = 0.28f,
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
                Label = "船坞实战改装弹窗（扩甲板/缩引擎/主炮/钢甲/声呐）",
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
                Id = "04_deck_prep_merge",
                Label = "甲板 2合1 合成备战板（超频+超导冰雷连线 + 秘宝挤格 + 3槽托盘）",
                IsGameplayStage = false,
                SettleFrames = 6,
                ExtraWaitSec = 0.16f,
                EnterRoutine = EnterDeckPrepMerge,
            },
            new AuditScenario
            {
                Id = "05_wave1_swarm_battle",
                Label = "物理锚定活海狂潮割草（双联炮 + 链雷 + 旋转浮雷 + 密集鱼群）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.05f, y = 0.24f, w = 0.90f, h = 0.52f },
                SettleFrames = 8,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterWave1SwarmBattle,
            },
            new AuditScenario
            {
                Id = "06_wave5_storm_boss",
                Label = "血潮终波巨妖王决战（暴雨雷暴 + 幽灵宝船 + 巨妖红涡 + Lv.3神装齐射）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.05f, y = 0.24f, w = 0.90f, h = 0.52f },
                SettleFrames = 8,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterWave5StormBoss,
            },
            new AuditScenario
            {
                Id = "07_wave_decision_gamble",
                Label = "波间撤离大赌局（见好就收稳赚 vs 赌命迎战下波翻倍+3神装）",
                IsGameplayStage = false,
                SettleFrames = 6,
                ExtraWaitSec = 0.16f,
                EnterRoutine = EnterWaveDecisionGamble,
            },
            new AuditScenario
            {
                Id = "08_blackmarket_appraisal",
                Label = "码头黑市鉴宝估价（波次翻倍倍率 + 连线溢价 + 传世大红）",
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

        IEnumerator EnterDeckPrepMerge()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.StartVoyage();
            var sim = App.VoyageView.ActiveSim;

            // 构建极具代表性的「甲板 2合1 + 超频罗盘 + 寒潮超导冰雷 + 传世大红龙珠占格」展示态！
            sim.Hold.ClearAll();
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 2), 0, 3, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.OverclockGear, 2), 1, 3, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 2), 2, 3, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.FrostAnchor, 1), 3, 3, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.MineBay, 1), 0, 0, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("abyss_pearl"), 13800, true), 1, 1, 0);

            sim.PrepTray.Clear();
            sim.PrepTray.Add(sim.Hold.CreateUnplacedWeapon(DeckItemKind.HarpoonCannon, 2)); // 亮「2合1升级!」
            sim.PrepTray.Add(sim.Hold.CreateUnplacedWeapon(DeckItemKind.TeslaCoil, 2));     // 亮「2合1升级!」
            sim.PrepTray.Add(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("mutant_angler"), 4600, false));
            sim.ForceSetPhaseForAudit(VoyagePhase.DeckPrep);
            sim.RefreshDeckState();
            App.VoyageView.SyncOverlayVisibility();
            yield return null;
        }

        IEnumerator EnterWave1SwarmBattle()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null)
            {
                App.StartVoyage();
                sim = App.VoyageView.ActiveSim;
            }
            sim.SetupForShowcaseWave(1, VoyagePhase.Sailing);
            App.VoyageView.SyncOverlayVisibility();
            for (int i = 0; i < 20; i++)
                sim.Step(0.05f, 0.35f, 0.25f, out _, out _);
            yield return null;
        }

        IEnumerator EnterWave5StormBoss()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null)
            {
                App.StartVoyage();
                sim = App.VoyageView.ActiveSim;
            }
            sim.SetupForShowcaseWave(5, VoyagePhase.Sailing);
            App.VoyageView.SyncOverlayVisibility();
            // 直接展现深渊巨妖王破水而出与狂暴怪潮正面硬刚的电影级风暴海战！
            var boss = sim.SpawnBossWithTelegraph(true);
            boss.TelegraphTimer = 0f;
            boss.Alive = true;
            boss.X = 115f;
            boss.Y = 185f;
            for (int i = 0; i < 16; i++)
                sim.Step(0.05f, -0.20f, 0.15f, out _, out _);
            App.VoyageView.TriggerShowcaseLightning(0.42f);
            yield return null;
        }

        IEnumerator EnterWaveDecisionGamble()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null)
            {
                App.StartVoyage();
                sim = App.VoyageView.ActiveSim;
            }
            sim.SetupForShowcaseWave(2, VoyagePhase.WaveDecision);
            App.VoyageView.SyncOverlayVisibility();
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
            sim.SetupForShowcaseWave(3, VoyagePhase.WaveDecision);
            sim.Hold.ClearAll();
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedWeapon(DeckItemKind.OverclockGear, 2), 0, 1, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("emperor_crown"), 19800, true), 1, 1, 0);
            sim.Hold.TryPlace(sim.Hold.CreateUnplacedItem(GameDefs.FindLoot("locked_chest"), 1600, false), 3, 1, 0);
            sim.ChooseExtractNow();
            App.OnVoyageExtracted(sim);
            yield return null;
        }
    }
}
#endif
