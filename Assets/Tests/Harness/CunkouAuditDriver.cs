#if STUDIO_TEST_HARNESS
using System.Collections;
using System.Collections.Generic;
using Liangshan;
using Liangshan.Sim;
using Studio.TestHarness;
using UnityEngine;

namespace Cunkou.TestHarness
{
    /// <summary>
    /// 《村口大战外星人》全界面双分辨率 4 层 TDD 审美与体验巡检驱动（com.studio.test-harness v2.3）：
    /// - 仅在构建宏 STUDIO_TEST_HARNESS + 命令行 -studio-audit 激活，微信/抖音正式包 0 字节入侵；
    /// - 覆盖合规启动页、五大旗舰主界页签、4★满星觉醒详情、6套装备披风、村口元素联招图鉴、双轨混音设置、v1.5.0 星际反攻篇终局界面与实机动态战斗舞台（0.35s 双帧像素活力核验）。
    /// </summary>
    public sealed class CunkouAuditDriver : IAestheticAuditDriver
    {
        LoadingScreen _loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoAttachIfAuditMode()
        {
            if (!DualResAuditRunner.HasCliAuditFlag(out string outDir, out string profile, out bool capsule))
                return;
            DualResAuditRunner.StartAudit(new CunkouAuditDriver(), outDir, profile, capsule);
        }

        public string ProjectName => "村口大战外星人 (code_1)";
        public float DesignWidth => Ui.W;
        public float DesignHeight => Ui.H;

        public ArtStyleProfile GetArtStyleProfile() => new ArtStyleProfile
        {
            styleName = "cunkou_04_scifi_village",
            description = "幸福村科幻塔防厚涂质感 UI + 冷暖分层战场舞台（高可读暖金墨色对比）。",
            maxPureWhiteRatio = 0.22f,
            maxNeonGlareRatio = 0.16f,
            minStageLuminanceSpan = 0.30f,
            minStageFigureGroundSep = 0.04f,
            enforceTextContrast = true,
            minBareTextContrast = 2.65f,
            minLargeTextContrast = 2.35f,
        };

        public IEnumerator WaitUntilGameReady()
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while ((Game.I == null || Ui.Root == null || Profile.S == null) && Time.realtimeSinceStartup < deadline)
                yield return null;

            // 构造丰富中后期活跃存档（全乡亲解锁、第 18 关进度、全部系统开放、引导已完成、零 Debug GM 按钮）
            var s = Meta.ExpectedSave(18);
            s.Cleared = 18;
            s.Selected = 19;
            s.GuideStage = Meta.GuideLoopDone;
            s.TutorialDone = 1;
            s.GuideFlags = ~0;
            s.Stamina = Meta.StaminaMax;
            s.Ingots = 2680;
            s.Copper = 48500;
            for (int i = 0; i < Defs.HeroCount; i++)
                if (s.HeroLv[i] < 1) s.HeroLv[i] = 5;
            // 上阵水火风电联动阵容（卢师父/吴校长/秦炮仗/樊神婆），直观展示元素联招与 4★ 形态
            s.Lineup = new[] { (int)HeroId.LuJunyi, (int)HeroId.WuYong, (int)HeroId.QinMing, (int)HeroId.FanRui };
            Profile.Volatile = true;
            Gm.Force = false;
            Profile.Use(s);
            for (int f = 0; f < 6; f++) yield return null;
        }

        public RectTransform ResolvePhoneRoot() => Ui.Root;

        public void ConfigureResolutionProfile(string profileName, bool simulateCapsule, float simulatedCapsuleBottomPx)
        {
            if (simulateCapsule)
            {
                Ui.FakeSafeTopPx = simulatedCapsuleBottomPx;
                // Ui.MeasureSafe 对 FakeSafeBottomPx 取半，传 5.2% 精确对齐 2.6% 全面屏底部安全区
                Ui.FakeSafeBottomPx = Screen.height * 0.052f;
            }
            else
            {
                Ui.FakeSafeTopPx = 0f;
                Ui.FakeSafeBottomPx = 0f;
            }
            Ui.InvalidateSafeArea();
            if (Game.I != null) Game.I.RefreshViewport();
        }

        public IReadOnlyList<AuditScenario> BuildScenarios() => new List<AuditScenario>
        {
            new AuditScenario
            {
                Id = "loading_boot",
                Label = "合规统一启动 Loading 页",
                IsLoadingScreen = true,
                SettleFrames = 8,
                ExtraWaitSec = 0.20f,
                EnterRoutine = EnterLoading,
                ExitRoutine = ExitLoading,
            },
            new AuditScenario
            {
                Id = "home_battle",
                Label = "主界面 · 守村出征页（旗舰底栏）",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = () => OpenHomeTab(HomeScreen.TabBattle),
            },
            new AuditScenario
            {
                Id = "home_hero",
                Label = "主界面 · 乡亲页（6预设阵容）",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = () => OpenHomeTab(HomeScreen.TabHero),
            },
            new AuditScenario
            {
                Id = "modal_hero_s4",
                Label = "乡亲详情 · 4★满星觉醒形态",
                SettleFrames = 10,
                ExtraWaitSec = 0.30f,
                EnterRoutine = EnterHeroDetailStar4,
                ExitRoutine = CloseModals,
            },
            new AuditScenario
            {
                Id = "modal_bond_tip",
                Label = "村口元素联招图鉴弹窗",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterBondTip,
                ExitRoutine = CloseModals,
            },
            new AuditScenario
            {
                Id = "home_forge",
                Label = "主界面 · 村长装备页",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = () => OpenHomeTab(HomeScreen.TabForge),
            },
            new AuditScenario
            {
                Id = "modal_cloak",
                Label = "披风洗炼弹窗（6套装备预设）",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterCloakModal,
                ExitRoutine = CloseModals,
            },
            new AuditScenario
            {
                Id = "home_fort",
                Label = "主界面 · 村委领地页（7地标含无尽守卫）",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = () => OpenHomeTab(HomeScreen.TabFort),
            },
            new AuditScenario
            {
                Id = "home_shop",
                Label = "主界面 · 供销社招募页",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = () => OpenHomeTab(HomeScreen.TabShop),
            },
            new AuditScenario
            {
                Id = "modal_settings",
                Label = "设置与双轨混音器弹窗",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterSettings,
                ExitRoutine = CloseModals,
            },
            new AuditScenario
            {
                Id = "home_battle_s101",
                Label = "主界面 · 第101关天时词条（星际反攻篇）",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterHomeBattleStage101,
                ExitRoutine = RestoreMidgameSave,
            },
            new AuditScenario
            {
                Id = "modal_centurion",
                Label = "破百飞升大捷卷轴（101-200关启幕）",
                SettleFrames = 10,
                ExtraWaitSec = 0.30f,
                EnterRoutine = EnterCenturionBanner,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_endless_hub",
                Label = "村口无尽守卫 · 每周重置大厅",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterEndlessHub,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_lord_skin_v150",
                Label = "破百新装 · 星际大村长（120关免费）",
                SettleFrames = 10,
                ExtraWaitSec = 0.30f,
                EnterRoutine = EnterLordSkinMarshal,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_weapon_skin_v150",
                Label = "破百武器幻化 · 星核太阿杖（150关免费）",
                SettleFrames = 10,
                ExtraWaitSec = 0.30f,
                EnterRoutine = EnterWeaponSkinTaiE,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_rank_endless",
                Label = "全服排行榜 · 无尽周榜4页签",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterRankEndless,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "battle_live",
                Label = "实机战斗舞台（0.35s 动画活力实测）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                MotionSampleDelaySec = 0.35f,
                StageViewportBox = new NormalizedRect { x = 0.05f, y = 0.14f, w = 0.90f, h = 0.50f },
                SettleFrames = 4,
                ExtraWaitSec = 0.05f,
                EnterRoutine = EnterLiveBattle,
                ExitRoutine = () => OpenHomeTab(HomeScreen.TabBattle),
            },
        };

        IEnumerator EnterLoading()
        {
            if (Game.I != null) Game.I.ShowHome(HomeScreen.TabBattle);
            yield return null;
            _loading = LoadingScreen.Open(true);
            _loading.SetProgressForInspect(0.68f, "正在进入幸福村…");
            yield return null;
        }

        IEnumerator ExitLoading()
        {
            if (_loading != null)
            {
                _loading.HideImmediate();
                _loading = null;
            }
            yield return null;
        }

        IEnumerator OpenHomeTab(int tab)
        {
            if (Game.I == null) yield break;
            if (Game.I.Home == null)
                Game.I.ShowHome(tab);
            else
            {
                CloseAllLayerModals();
                Game.I.Home.SetTab(tab);
            }
            yield return null;
        }

        IEnumerator EnterHeroDetailStar4()
        {
            yield return OpenHomeTab(HomeScreen.TabHero);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.HeroDetail(Game.I.Home.Layer, HeroId.LuJunyi, true);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterBondTip()
        {
            yield return OpenHomeTab(HomeScreen.TabHero);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.BondTip(Game.I.Home.Layer, Meta.Lineup(Profile.S));
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterCloakModal()
        {
            yield return OpenHomeTab(HomeScreen.TabForge);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.Cloak(Game.I.Home.Layer, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterSettings()
        {
            yield return OpenHomeTab(HomeScreen.TabBattle);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.Settings(Game.I.Home.Layer);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterHomeBattleStage101()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 125;
                s.Selected = 101;
                s.GuideFlags = ~0;
            }
            CloseAllLayerModals();
            if (Game.I != null) Game.I.ShowHome(HomeScreen.TabBattle);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterCenturionBanner()
        {
            var s = Profile.S;
            if (s != null) { s.Cleared = 100; s.Selected = 101; s.GuideFlags = ~0; }
            yield return OpenHomeTab(HomeScreen.TabBattle);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.ShowCenturionBanner(Game.I.Home.Layer, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterEndlessHub()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 125;
                Meta.EnsureEndlessWeek(s, Profile.TodayCst);
                s.EndlessBestWave = 18;
                s.EndlessBestKills = 240;
                s.EndlessAllTimeWave = 24;
                s.EndlessClaimed = 1;
            }
            yield return OpenHomeTab(HomeScreen.TabFort);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.EndlessHub(Game.I.Home.Layer, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterLordSkinMarshal()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 155;
                Meta.UnlockLordSkin(s, 4);
                Meta.EquipLordSkin(s, 4);
                Meta.UnlockWeaponSkin(s, 4);
                Meta.EquipWeaponSkin(s, 4);
            }
            yield return OpenHomeTab(HomeScreen.TabForge);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.LordAppearance(Game.I.Home.Layer, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterWeaponSkinTaiE()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 155;
                Meta.UnlockWeaponSkin(s, 4);
                Meta.EquipWeaponSkin(s, 4);
            }
            yield return OpenHomeTab(HomeScreen.TabForge);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.WeaponSword(Game.I.Home.Layer, null, 1);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterRankEndless()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 125;
                Meta.EnsureEndlessWeek(s, Profile.TodayCst);
                s.EndlessBestWave = 18;
                s.EndlessBestKills = 240;
            }
            yield return OpenHomeTab(HomeScreen.TabFort);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                RankUi.Open(Game.I.Home.Layer, RankService.BoardEndless, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator RestoreMidgameSave()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 18;
                s.Selected = 19;
                s.LordSkin = 0;
                s.WeaponSkin = 0;
                s.GuideFlags = ~0;
            }
            yield return null;
        }

        IEnumerator CloseModalsAndRestoreMidgame()
        {
            CloseAllLayerModals();
            yield return RestoreMidgameSave();
        }

        IEnumerator EnterLiveBattle()
        {
            if (Game.I == null) yield break;
            Game.I.StartLevel(24, false, false, false);
            float wait = Time.realtimeSinceStartup + 8f;
            while (Game.I.CurrentBattle == null && Time.realtimeSinceStartup < wait)
                yield return null;
            var bv = Game.I.CurrentBattle;
            if (bv != null)
            {
                bv.Speed = 1.8f;
                bv.Auto = new Bot(42);
                float minRunUntil = Time.realtimeSinceStartup + 4.0f;
                float maxRunUntil = Time.realtimeSinceStartup + 11.0f;
                while (Time.realtimeSinceStartup < maxRunUntil && bv != null && bv.B != null)
                {
                    if (Time.realtimeSinceStartup >= minRunUntil
                        && bv.B.Phase == Phase.Running
                        && bv.B.Enemies.Count >= 6
                        && bv.B.Shots.Count >= 1)
                        break;
                    yield return null;
                }
            }
        }

        IEnumerator CloseModals()
        {
            CloseAllLayerModals();
            yield return null;
        }

        static void CloseAllLayerModals()
        {
            var layer = Game.I?.Home?.Layer;
            if (layer == null) return;
            for (int i = layer.childCount - 1; i >= 0; i--)
                Object.Destroy(layer.GetChild(i).gameObject);
        }
    }
}
#endif
