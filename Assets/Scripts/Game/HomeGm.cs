#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR && !DOUYIN_MINIGAME
#define LIANGSHAN_WX
#endif
using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// GM 权限中心：同时支持「开发环境（编辑器/微信开发者工具）」与「经分通用游戏管理远程授权（GameManage）」。
    /// 注意：广告兜底 / 游戏圈模拟只看 IsDevEnv，真机 GM 账号仍走真实广告与游戏圈能力。
    /// </summary>
    public static class Gm
    {
        /// <summary>截图验收强制打开。正式包不要设。</summary>
        public static bool Force;

        public static bool RemoteEnabled { get; private set; }
        public static string RemoteScope { get; private set; } = "none";
        public static string RemoteMatchedBy { get; private set; } = "none";
        public static string RemoteRole { get; private set; } = "none";
        public static string RemoteLabel { get; private set; } = "";
        public static bool LastSyncOk { get; private set; }

        static string[] _remotePerms = Array.Empty<string>();

        /// <summary>远程 GM 权限状态发生变化时通知界面即时显隐 GM 入口。</summary>
        public static event Action Changed;

        static bool? _wxDevtools;

        /// <summary>是否处于本地开发环境（Unity 编辑器或微信开发者工具）。</summary>
        public static bool IsDevEnv
        {
            get
            {
                if (Force || Application.isEditor || DouyinBridge.IsDevtools) return true;
#if LIANGSHAN_WX
                if (_wxDevtools.HasValue) return _wxDevtools.Value;
                try
                {
                    var info = WeChatWASM.WX.GetSystemInfoSync();
                    _wxDevtools = info != null && string.Equals(info.platform, "devtools", StringComparison.OrdinalIgnoreCase);
                }
                catch (Exception)
                {
                    _wxDevtools = false;
                }
                return _wxDevtools.Value;
#else
                return false;
#endif
            }
        }

        /// <summary>当前是否允许显示和使用 GM 面板（开发环境或经分授权的 GM 账号）。</summary>
        public static bool Allowed => IsDevEnv || RemoteEnabled;

        /// <summary>标准细粒度权限校验（grant / skip_stage / difficulty / guide / battle_gm / wipe）。</summary>
        public static bool HasPermission(string perm)
        {
            if (IsDevEnv) return true;
            if (!RemoteEnabled) return false;
            if (string.IsNullOrEmpty(perm)) return true;
            if (_remotePerms == null || _remotePerms.Length == 0) return false;
            for (int i = 0; i < _remotePerms.Length; i++)
            {
                string p = _remotePerms[i];
                if (string.Equals(p, "*", StringComparison.Ordinal) ||
                    string.Equals(p, perm, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static string SourceSummary
        {
            get
            {
                if (RemoteEnabled)
                {
                    string scopeText = RemoteScope == "global" ? "全局GM" : "本游戏GM";
                    string credText = RemoteMatchedBy == "unionid" ? "·UnionID" : "";
                    string roleText = RemoteRole == "tester" ? "测试员" : "超级GM";
                    string tag = string.IsNullOrEmpty(RemoteLabel) ? "" : " · " + RemoteLabel;
                    return IsDevEnv
                        ? $"开发工具 + 经分授权（{scopeText}{credText}/{roleText}{tag}）"
                        : $"经分远程授权（{scopeText}{credText}/{roleText}{tag}）";
                }
                return DouyinBridge.IsDouyin ? "编辑器 / 抖音开发者工具环境" : "编辑器 / 微信开发者工具环境";
            }
        }

        public static void ApplyRemote(bool enabled, string scope, string role, string label, string[] permissions, string matchedBy = "openid")
        {
            bool prevAllowed = Allowed;
            string prevSig = BuildSignature();

            LastSyncOk = true;
            RemoteEnabled = enabled;
            RemoteScope = enabled && !string.IsNullOrEmpty(scope) ? scope : "none";
            RemoteMatchedBy = enabled && !string.IsNullOrEmpty(matchedBy) ? matchedBy : "none";
            RemoteRole = enabled && !string.IsNullOrEmpty(role) ? role : "none";
            RemoteLabel = enabled ? (label ?? "") : "";
            _remotePerms = enabled && permissions != null && permissions.Length > 0
                ? permissions
                : (enabled ? new[] { "*" } : Array.Empty<string>());

            if (prevAllowed != Allowed || prevSig != BuildSignature())
                Changed?.Invoke();
        }

        public static void ClearRemote()
        {
            bool hadRemote = RemoteEnabled || LastSyncOk;
            bool prevAllowed = Allowed;
            LastSyncOk = false;
            RemoteEnabled = false;
            RemoteScope = "none";
            RemoteMatchedBy = "none";
            RemoteRole = "none";
            RemoteLabel = "";
            _remotePerms = Array.Empty<string>();
            if (hadRemote || prevAllowed != Allowed)
                Changed?.Invoke();
        }

        static string BuildSignature()
        {
            string perms = _remotePerms != null ? string.Join(",", _remotePerms) : "";
            return $"{RemoteEnabled}|{RemoteScope}|{RemoteMatchedBy}|{RemoteRole}|{RemoteLabel}|{perms}";
        }

        public static float NudgeDifficulty(float delta)
        {
            var cfg = Balance.ExportCurrent();
            cfg.WaveStage.GlobalHpMul = Mathf.Clamp(Mathf.Round((cfg.WaveStage.GlobalHpMul + delta) * 100f) / 100f, 0.65f, 1.45f);
            cfg.WaveStage.GlobalAtkMul = Mathf.Clamp(Mathf.Round((cfg.WaveStage.GlobalAtkMul + delta * 0.8f) * 100f) / 100f, 0.60f, 1.50f);
            Balance.Apply(cfg);
            return Balance.Current.WaveStage.GlobalHpMul;
        }

        public static void ResetDifficulty()
        {
            var cfg = Balance.ExportCurrent();
            cfg.WaveStage.GlobalHpMul = 1.00f;
            cfg.WaveStage.GlobalAtkMul = 1.00f;
            Balance.Apply(cfg);
        }
    }

    /// <summary>主界面 GM：跳过还没打的关，发星钻等物资，实时微调测试难度或一键套用标准局外养成。</summary>
    public sealed partial class HomeScreen
    {
        Text _gmStatus;
        Text _gmSourceText;
        RectTransform _gmSlot;

        void BuildGm()
        {
            if (_gmSlot)
            {
                Destroy(_gmSlot.gameObject);
                _gmSlot = null;
            }
            if (!Gm.Allowed || !_page) return;
            // 收在右上体力栏正下方小胶囊，绝不遮挡村长背包格子、乡亲列表或底栏
            _gmSlot = Ui.Top(_page, 476, Ui.SafeTop + 122, new Vector2(92, 42), "gm");
            Ui.Btn(_gmSlot, "GM", new Vector2(92, 42), Vector2.zero, Pal.Slate, ShowGm, 22);
            _gmSlot.SetAsLastSibling();
        }

        void RefreshGmButton()
        {
            BuildGm();
            if (_gmSourceText) _gmSourceText.text = Gm.SourceSummary;
            if (!Gm.Allowed && Layer != null)
            {
                var open = Layer.Find("modal_gm") as RectTransform;
                if (open) MetaUi.Close(open);
            }
        }

        static bool RequireGmPerm(string perm, string name)
        {
            if (Gm.HasPermission(perm)) return true;
            Ui.Toast($"当前 GM 账号未开启「{name}」权限", 220);
            return false;
        }

        public void ShowGm()
        {
            if (!Gm.Allowed) return;
            const float H = 1820f;
            MetaUi.Modal(Layer, "gm", "GM", new Vector2(860, H), out var card, Pal.Slate);
            float y = H * 0.5f - 108f;
            _gmStatus = Ui.Label(card, GmFrontier(), 34, Pal.Ink, new Vector2(0, y), new Vector2(760, 52), TextAnchor.MiddleCenter, Fonts.Heavy);
            y -= 54f;
            _gmSourceText = Ui.Label(card, Gm.SourceSummary, 22, Pal.SubInk, new Vector2(-106, y), new Vector2(540, 42), TextAnchor.MiddleLeft);
            Ui.Btn(card, "刷新权限", new Vector2(180, 46), new Vector2(284, y), Pal.Slate, () =>
            {
                Ui.Toast("正在同步经分 GM 权限…", 180);
                GameManage.Refresh(true, ok =>
                {
                    if (_gmSourceText) _gmSourceText.text = Gm.SourceSummary;
                    if (!ok) Ui.Toast("权限同步失败，请稍后重试", 220);
                    else if (!Gm.Allowed) Ui.Toast("当前账号已取消 GM 权限", 220);
                    else Ui.Toast("已同步最新 GM 权限", 180);
                });
            }, 22);
            y -= 74f;

            // 测试期难度快调与局外养成模拟档位
            Ui.Btn(card, "难度 -10%", new Vector2(236, 72), new Vector2(-252f, y), Pal.Green, () => GmDiff(-0.10f), 28);
            Ui.Btn(card, "标准 1.0x", new Vector2(236, 72), new Vector2(0f, y), Pal.Slate, () => GmDiff(0f), 28);
            Ui.Btn(card, "难度 +10%", new Vector2(236, 72), new Vector2(252f, y), Pal.Red, () => GmDiff(0.10f), 28);
            y -= 84f;
            Ui.Btn(card, "套用本关标准养成", new Vector2(364, 72), new Vector2(-190f, y), Pal.Azure, () => GmApplyExpected(0), 28);
            Ui.Btn(card, "套用落后3关养成", new Vector2(364, 72), new Vector2(190f, y), Pal.Teal, () => GmApplyExpected(-3), 28);
            y -= 92f;

            void Big(string name, Color c, Action act)
            {
                Ui.Btn(card, name, new Vector2(560, 76), new Vector2(0, y), c, act, 34);
                y -= 84f;
            }
                string dyLabel = DouyinBridge.ForceSimulateDouyin ? "抖音入口模拟：已开启" : "抖音入口模拟：点击开启";
                Big(dyLabel, DouyinBridge.ForceSimulateDouyin ? Pal.Gold : Pal.Purple, () =>
                {
                    DouyinBridge.SetSimulate(!DouyinBridge.ForceSimulateDouyin);
                    Ui.Toast(DouyinBridge.ForceSimulateDouyin ? "已开启抖音侧边栏/桌面模拟" : "已恢复默认微信模式", 220);
                    ShowGm();
                });
            Big("跳过本关", Pal.Azure, () => GmSkip(1));
            Big("连跳五关", Pal.Teal, () => GmSkip(5));
            Big("关卡全开", Pal.Green, () => GmSkip(Defs.LevelCount));
            Big("解锁全部乡亲", Pal.Gold, GmUnlockAll);
            Ui.Btn(card, "重置新手指引", new Vector2(272, 76), new Vector2(-144f, y), Pal.Orange, () =>
            {
                if (!RequireGmPerm("guide", "指引调试")) return;
                S.GuideStage = S.Cleared >= 2 ? Meta.GuideLoopDone : S.Cleared >= 1 ? Meta.GuideBattleDone : Meta.GuideNone;
                S.GuideFlags = 0;
                S.TutorialDone = S.Cleared >= 1 ? 1 : 0;
                GuideCtrl.ResetSoftFollowup();
                Profile.Save();
                MetaUi.Close(Layer.Find("modal_gm") as RectTransform);
                Game.I.ShowHome(TabBattle);
                string tip = S.Cleared == 0 ? "已重置全流程指引（从第1关开始）"
                    : S.Cleared == 1 ? "已重置局外6步核心变强指引"
                    : $"已重置中后期功能指引（待触发：{GuideCtrl.SoftGuideName(Meta.PendingSoftGuide(S))}）";
                Ui.Toast(tip, 220);
            }, 28);
            Ui.Btn(card, "跳过全部指引", new Vector2(272, 76), new Vector2(144f, y), Pal.Slate, () =>
            {
                if (!RequireGmPerm("guide", "指引调试")) return;
                S.GuideStage = Meta.GuideLoopDone;
                S.TutorialDone = 1;
                S.GuideFlags = ~0;
                GuideCtrl.ResetSoftFollowup();
                Profile.Save();
                MetaUi.Close(Layer.Find("modal_gm") as RectTransform);
                Rebuild(false);
                Ui.Toast("已跳过全部新手指引", 200);
            }, 28);
            y -= 92f;
            Big("清档", Pal.Red, () =>
            {
                if (!RequireGmPerm("wipe", "清档重置")) return;
                MetaUi.Confirm(Layer, "本地和云端都换成新档\n铜钱、进度、乡亲都没了，不能恢复", WipeAll);
            });
            y -= 4f;
            Ui.Label(card, "发物资，直接写进存档", 24, Pal.SubInk, new Vector2(0, y), new Vector2(740, 36));
            y -= 64f;
            Ui.Btn(card, "发一套常用", new Vector2(560, 80), new Vector2(0, y), Pal.Gold, GmPack, 34);
            y -= 86f;
            var grants = new (string name, Cur cur, int n)[]
            {
                ("星钻", Cur.Ingot, 1000),
                ("铜钱", Cur.Copper, 10000),
                ("精铁", Cur.Iron, 500),
                ("招募令", Cur.Token, 20),
                ("洗炼石", Cur.Refine, 20),
                ("寻宝锤", Cur.Hammer, 20),
                ("体力", Cur.Stamina, 60),
                ("锦缎", Cur.Silk, 100),
                ("玄铁", Cur.Meteor, 20),
                ("天书残页", Cur.Page, 50),
                ("玄女天书", Cur.Tome, 10),
                ("装备箱", Cur.GearBox, 5),
            };
            for (int i = 0; i < grants.Length; i++)
            {
                var g = grants[i];
                Cur cur = g.cur;
                int n = g.n;
                string name = g.name;
                Ui.Btn(card, $"{name} +{n}", new Vector2(360, 68), new Vector2(i % 2 == 0 ? -190f : 190f, y - (i / 2) * 76f), Pal.Slate,
                    () => GmGive(cur, n, name), 28);
            }
        }

        void GmDiff(float delta)
        {
            if (!RequireGmPerm("difficulty", "难度微调")) return;
            if (Mathf.Abs(delta) < 0.001f) Gm.ResetDifficulty();
            else Gm.NudgeDifficulty(delta);
            float hpM = Balance.Current.WaveStage.GlobalHpMul;
            float atkM = Balance.Current.WaveStage.GlobalAtkMul;
            if (_gmStatus) _gmStatus.text = GmFrontier();
            Ui.Toast($"测试难度：怪血 ×{hpM:0.00} · 拆墙 ×{atkM:0.00}", 900);
        }

        void GmApplyExpected(int offset)
        {
            if (!RequireGmPerm("skip_stage", "跳关/标准养成")) return;
            int stage = Mathf.Clamp(S.Selected > 0 ? S.Selected : S.Cleared + 1, 1, Defs.LevelCount);
            int target = Mathf.Max(1, stage + offset);
            var exp = Meta.ExpectedSave(target);
            Array.Copy(exp.HeroLv, S.HeroLv, Mathf.Min(exp.HeroLv.Length, S.HeroLv.Length));
            Array.Copy(exp.Lineup, S.Lineup, S.Lineup.Length);
            if (exp.Presets != null && S.Presets != null)
                Array.Copy(exp.Presets, S.Presets, Mathf.Min(exp.Presets.Length, S.Presets.Length));
            Array.Copy(exp.EquipLv, S.EquipLv, S.EquipLv.Length);
            Array.Copy(exp.EquipQ, S.EquipQ, S.EquipQ.Length);
            S.Talent = exp.Talent;
            S.CloakLv = exp.CloakLv;
            S.CloakExp = exp.CloakExp;
            S.LordV2Migrated = 1;
            S.PageLv = exp.PageLv;
            S.Totems.Clear();
            S.Totems.AddRange(exp.Totems);
            Array.Copy(exp.TotemEquipped, S.TotemEquipped, S.TotemEquipped.Length);
            S.NextTotemId = exp.NextTotemId;
            S.Cleared = Mathf.Max(S.Cleared, stage - 1);
            S.Selected = stage;
            Profile.Save();
            Rebuild(false);
            if (_gmStatus) _gmStatus.text = GmFrontier();
            string label = offset == 0 ? $"第 {stage} 关标准养成" : $"第 {target} 关养成(落后{-offset}关)";
            Ui.Toast($"已套用：{label}（战力 {Meta.TeamPower(S)}）", 920);
        }

        void GmGive(Cur c, int n, string name)
        {
            if (!RequireGmPerm("grant", "发放物资")) return;
            Meta.Give(S, new Item(c, n));
            Profile.Save();
            if (_gmStatus) _gmStatus.text = $"{name} +{n}　现有 {Meta.Have(S, c)}";
            Ui.Toast($"{name} +{n}", 880);
        }

        void GmPack()
        {
            if (!RequireGmPerm("grant", "发放物资")) return;
            (Cur c, int n)[] pack =
            {
                (Cur.Ingot, 5000), (Cur.Copper, 50000), (Cur.Iron, 2000), (Cur.Token, 50),
                (Cur.Refine, 30), (Cur.Hammer, 30), (Cur.Stamina, 120), (Cur.Silk, 200),
                (Cur.Meteor, 30), (Cur.Page, 50), (Cur.Tome, 10), (Cur.GearBox, 10),
            };
            foreach (var p in pack) Meta.Give(S, new Item(p.c, p.n));
            Profile.Save();
            if (_gmStatus) _gmStatus.text = "已发一套：星钻 铜钱 精铁 招募令等";
            Ui.Toast("已发一套常用物资", 880);
        }

        void GmUnlockAll()
        {
            if (!RequireGmPerm("grant", "解锁乡亲")) return;
            int n = 0;
            for (int i = 0; i < Defs.HeroCount; i++)
            {
                if (S.HeroLv[i] > 0) continue;
                S.HeroLv[i] = 1;
                n++;
            }
            if (n == 0)
            {
                Ui.Toast("乡亲都已入伙", 880);
                return;
            }
            Profile.Save();
            if (_gmStatus) _gmStatus.text = $"新入伙 {n} 位，都是 1 级";
            Ui.Toast($"解锁 {n} 位乡亲", 880);
            Rebuild(false);
        }

        void WipeAll()
        {
            Profile.Reset();
            GuideCtrl.ResetSoftFollowup();
            PowerBanner.ResetBaseline();
            CloudSync.FlushNow("wipe");
            Game.I.ShowHome();
            Ui.Toast("已换成新档，云端一起盖掉", 880);
        }

        public void GmSkip(int count)
        {
            if (!RequireGmPerm("skip_stage", "跳关")) return;
            int from = S.Cleared + 1;
            if (from > Defs.LevelCount)
            {
                Ui.Toast("已经全部通关", 880);
                return;
            }
            // 跳过主线关视同已进下一局并通关，自动收口上一条处于「回出征开局」阶段的 L2 指引
            GuideCtrl.OnEnterMainBattle(S);
            int n = Mathf.Min(count, Defs.LevelCount - S.Cleared);
            var names = new List<string>();
            for (int i = 0; i < n; i++)
            {
                var st = Defs.Level(from + i);
                var r = Meta.BattleRewards(S, st, true, st.Waves, 1f, 0, new Rng(st.No * 97 + 11));
                if (r.Unlock.HasValue) names.Add(Defs.Hero(r.Unlock.Value).Name);
                Meta.Give(S, r);
                Meta.FinishMain(S, st, true, r);
            }
            Meta.SyncGuideProgress(S);
            Profile.Save();
            Rebuild(false);
            GuideCtrl.NotifyRefresh();
            if (_gmStatus) _gmStatus.text = GmFrontier();
            string who = names.Count > 0 ? "，" + string.Join("、", names) + "入伙" : "";
            string where = S.Cleared >= Defs.LevelCount ? "已全部通关" : "现在第 " + (S.Cleared + 1) + " 关";
            int nextSoft = Meta.PendingSoftGuide(S);
            string gHint = Meta.InCoreGuide(S) ? " · 待测：局外6步核心指引"
                : nextSoft != 0 ? $" · 待测：{GuideCtrl.SoftGuideName(nextSoft)}" : "";
            Ui.Toast($"跳过 {n} 关，{where}{who}{gHint}", 880);
        }

        static string GmFrontier()
        {
            float hpM = Balance.Current.WaveStage.GlobalHpMul;
            string diff = $"  |  难度 ×{hpM:0.00}";
            if (S.Cleared >= Defs.LevelCount) return "已全部通关" + diff;
            var st = Defs.Level(S.Cleared + 1);
            return "下一关 第 " + st.No + " 关·" + st.Name + diff;
        }
    }
}
