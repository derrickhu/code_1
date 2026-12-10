using System;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// 局外统一新手指引与高亮控制器（业界顶级 UI 质感 + 5 重防卡死守卫）：
    /// 1) 通用顶层弹窗遮挡守卫（Universal Modal Occlusion Guard）：
    ///    绝对不允许聚光被上层弹窗挡住的底层按钮！若存在无关弹窗，优先聚光其关闭按钮或自动收起，彻底消灭「洞里是空白、点击无反应」死锁；
    /// 2) 校验当前打开的详情弹窗对象（例如是否打开了正确的乡亲），打开错误乡亲自动引导关闭；
    /// 3) 自动滚动 ScrollRect 使目标居中可见，并将洞框严格夹紧在屏幕安全范围内；
    /// 4) L1 强聚光闭环 + L2 中后期按需微引导 + 战败回流 3.8 秒脉冲高亮；
    /// 5) 连续洞外误触 3 次或超时 4.5 秒找不到目标时，优雅浮现右上角「跳过指引」安全胶囊兜底。
    /// </summary>
    public sealed class GuideCtrl : MonoBehaviour
    {
        static GuideCtrl _inst;
        static string _pendingPulseAnchor, _pendingPulseLabel;
        static float _pendingPulseDur;
        /// <summary>当前正在执行「功能体验 → 回出征开下一局」收口衔接的 L2 引导标记（跨重绘保持，进主线或点知道了清零）。</summary>
        static int _softFollowupFlag;

        HomeScreen _home;
        RectTransform _canvasRoot, _layer;

        RectTransform _overlay;
        GuideVisuals.SpotlightRig _spotRig;
        RectTransform _holeFrame, _holeGlow, _tipBox, _hand;
        Image _handRipple;
        RectTransform _skipPill;

        string _curId;
        string _curAnchor;
        bool _curBlocking;
        public static bool IsBlocking => _inst != null && _inst._showing && _inst._curBlocking;
        int _curSoftFlag;
        Rect _lastRect;
        float _animT, _shakeT, _missingT, _pauseRemain;
        int _outsideTaps;
        bool _showing;
        bool _dirty = true;

        // 战败回流高亮脉冲
        RectTransform _pulseRoot, _pulseFrame, _pulseArrow;
        string _pulseAnchor, _pulseLabel;
        float _pulseRemain, _pulseT;

        static SaveData S => Profile.S;

        public static void RequestPulse(string anchor, string label = null, float dur = 3.8f)
        {
            _pendingPulseAnchor = anchor;
            _pendingPulseLabel = label;
            _pendingPulseDur = dur;
            if (_inst != null) _inst.ConsumePendingPulse();
        }

        public static void Attach(HomeScreen home, RectTransform root)
        {
            if (home == null || root == null) return;
            if (_inst != null) Destroy(_inst.gameObject);
            var go = new GameObject("GuideCtrl", typeof(RectTransform));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _inst = go.AddComponent<GuideCtrl>();
            _inst._home = home;
            _inst._canvasRoot = Ui.Root;
            _inst._layer = rt;
            Profile.Changed += _inst.MarkDirty;
            _inst.ConsumePendingPulse();
        }

        void OnDestroy()
        {
            _spotRig?.Dispose();
            _spotRig = null;
            Profile.Changed -= MarkDirty;
            if (_inst == this) _inst = null;
        }

        public static void NotifyRefresh()
        {
            if (_inst != null) _inst._dirty = true;
        }

        /// <summary>单次战后返城期间已完成的软引导数量（硬上限 1 个，进下一局主线战斗时清零，杜绝软引导连环轰炸）。</summary>
        static int _softShownSinceBattle;

        /// <summary>L2 新功能引导完成了核心操作（如开箱/穿装备/合徽章/装配机关/领外观/领任务）后立即置位收口，不再跨页签反复催回出征打扰玩家。</summary>
        public static void NotifySoftAction(int flag)
        {
            if (flag != 0 && S != null && !Meta.HasGuideFlag(S, flag))
            {
                Meta.SetGuideFlag(S, flag);
                Profile.Save();
                _softShownSinceBattle++;
            }
            if (_softFollowupFlag == flag) _softFollowupFlag = 0;
            NotifyRefresh();
        }

        /// <summary>判断当前是否正处于指定 L2 功能引导流程中（含收口回出征阶段）。</summary>
        public static bool IsSoftGuiding(int flag)
        {
            if (flag == 0 || S == null) return false;
            if (_softFollowupFlag == flag && !Meta.HasGuideFlag(S, flag)) return true;
            return Meta.PendingSoftGuide(S) == flag;
        }

        /// <summary>清空当前收口衔接状态（用于 GM 跳关 / 重置指引）。</summary>
        public static void ResetSoftFollowup()
        {
            _softFollowupFlag = 0;
            NotifyRefresh();
        }

        /// <summary>返回 L2 软引导标识的中文名，供 GM 面板即时展示当前待测指引。</summary>
        public static string SoftGuideName(int flag)
        {
            switch (flag)
            {
                case Meta.GF_UltUnlock: return "5级终结技觉醒";
                case Meta.GF_DailyUnlock: return "军务与扫荡(七日/每日)";
                case Meta.GF_FortUnlock: return "村委·校场演武";
                case Meta.GF_GearBox: return "实体装备与装备箱";
                case Meta.GF_TotemMerge: return "徽章三合一升品";
                case Meta.GF_EscortUnlock: return "村委·截获外星补给";
                case Meta.GF_DefenseUnlock: return "村口防线机关";
                case Meta.GF_FreeSkin: return "免费装备幻化/华服";
                case Meta.GF_ForgeTotem: return "装备强化与徽章镶嵌";
                default: return "无";
            }
        }

        /// <summary>进入主线战斗时收口：将已完成操作并回流开局的 L2 引导标记置位，并重置单次返城软引导配额。</summary>
        public static void OnEnterMainBattle(SaveData s)
        {
            _softShownSinceBattle = 0;
            if (s == null) return;
            if (_softFollowupFlag != 0)
            {
                Meta.SetGuideFlag(s, _softFollowupFlag);
                _softFollowupFlag = 0;
            }
            if (Meta.PendingSoftGuide(s) == Meta.GF_UltUnlock)
                Meta.SetGuideFlag(s, Meta.GF_UltUnlock);
        }

        /// <summary>在短暂过渡特效（如强化火花 0.42s 后自动关窗）期间暂缓重算引导，避免闪出「请关闭弹窗」。</summary>
        public static void PauseFor(float seconds)
        {
            if (_inst != null) _inst._pauseRemain = Mathf.Max(_inst._pauseRemain, seconds);
        }

        void MarkDirty() => _dirty = true;

        void ConsumePendingPulse()
        {
            if (string.IsNullOrEmpty(_pendingPulseAnchor)) return;
            _pulseAnchor = _pendingPulseAnchor;
            _pulseLabel = _pendingPulseLabel;
            _pulseRemain = _pendingPulseDur > 0f ? _pendingPulseDur : 3.8f;
            _pulseT = 0f;
            _pendingPulseAnchor = null;
            _pendingPulseLabel = null;
            RebuildPulse();
        }

        /// <summary>全屏庆祝/领奖/确认/GM 弹窗播放期间，引导主动隐藏让路。</summary>
        bool IsFxPlaying()
        {
            if (_home == null || _home.Layer == null) return false;
            var lay = _home.Layer;
            for (int i = 0; i < lay.childCount; i++)
            {
                var ch = lay.GetChild(i);
                if (!ch.gameObject.activeSelf) continue;
                string n = ch.name;
                if (n.EndsWith("_closing")) continue;
                // fx_stat / fx_talent 是非阻挡悬浮飘条，绝不暂停引导，杜绝强化/镶嵌后凭空断档 1.5 秒
                if (n == "fx_stat" || n == "fx_talent") continue;
                if (n.StartsWith("fx_") || n == "modal_rewards" || n == "modal_confirm" || n == "modal_gm"
                    || n == "modal_gain_eq")
                    return true;
            }
            return false;
        }

        /// <summary>获取当前 Layer 最顶层激活的业务弹窗（忽略正在淡出的 _closing 与非阻挡节点）。</summary>
        Transform TopActiveModal(out string key)
        {
            key = null;
            if (_home == null || _home.Layer == null) return null;
            var lay = _home.Layer;
            for (int i = lay.childCount - 1; i >= 0; i--)
            {
                var ch = lay.GetChild(i);
                if (!ch.gameObject.activeSelf) continue;
                string n = ch.name;
                if (n.EndsWith("_closing")) continue;
                if (n.StartsWith("modal_"))
                {
                    key = n.Substring(6);
                    return ch;
                }
                if (n.StartsWith("pop_"))
                {
                    key = n.Substring(4);
                    return ch;
                }
            }
            return null;
        }

        bool HasModal(string key) => _home != null && _home.Layer != null
            && (MetaUi.IsOpen(_home.Layer, key) || _home.Layer.Find("pop_" + key) != null);

        struct StepSpec
        {
            public string Id;
            public string Anchor;
            public string Text;
            public string Badge;
            public bool Blocking;
            public int SoftFlag;
            /// <summary>该步骤期望处于最顶层的弹窗 key；null 表示期望无弹窗遮挡主页面。</summary>
            public string ExpectedModal;
            public Vector2 Pad;
        }

        /// <summary>
        /// 通用顶层弹窗遮挡守卫（核心防死锁装甲）：
        /// 任何 L1 强引导步骤，如果 Layer 顶层存在与 ExpectedModal 不符的弹窗，
        /// 绝对不能去聚光被盖在底下的按钮！改为先聚光该顶层弹窗的关闭按钮（若无关闭锚点则直接平滑收起）。
        /// </summary>
        bool EnforceModalGuard(ref StepSpec spec)
        {
            if (!spec.Blocking) return true;
            var top = TopActiveModal(out string topKey);
            if (top == null) return true;
            if (!string.IsNullOrEmpty(spec.ExpectedModal) && topKey == spec.ExpectedModal) return true;

            string closeAnchor = "modal_close_" + topKey;
            if (GuideAnchor.TryGetRect(closeAnchor, _canvasRoot, out _, out _))
            {
                spec = new StepSpec
                {
                    Id = "g_guard_close_" + topKey + "_" + spec.Id,
                    Anchor = closeAnchor,
                    Badge = spec.Badge,
                    Text = "先关闭当前页面，继续<color=#C94028>变强指引</color>！",
                    Blocking = true,
                    ExpectedModal = topKey,
                    Pad = new Vector2(12, 12)
                };
                return true;
            }

            // 没有关闭按钮锚点的轻浮层（如 pop_totem / 提示气泡 / 无 X 弹窗）：直接收起让路，杜绝挡住目标
            if (top.name.StartsWith("modal_")) MetaUi.Close(top as RectTransform);
            else Destroy(top.gameObject);
            _dirty = true;
            return false;
        }

        bool ResolveStep(out StepSpec spec)
        {
            spec = default;
            if (S == null || _home == null || Game.I == null || Application.isBatchMode) return false;
            if (IsFxPlaying()) return false;

            // 先幂等同步阶段（玩家提前完成任意一步自动推进，绝不卡死）
            if (Meta.SyncGuideProgress(S)) Profile.Save();

            // ================ 一、L1 核心局外变强四连闭环 ================
            if (Meta.InCoreGuide(S) && S.GuideStage >= Meta.GuideBattleDone)
            {
                if (!ResolveCoreStep(out spec)) return false;
                return EnforceModalGuard(ref spec);
            }

            // ================ 二、L2 中后期按需连贯微引导（操作到底并衔接到开下一局，绝不黑屏锁死） ================
            TopActiveModal(out string topModal);
            if (!ResolveSoftStep(topModal, out spec)) return false;
            // 仅当无弹窗且步骤在主页面，或顶层弹窗正是目标步骤弹窗时展示，杜绝隔弹窗误指底层
            if (topModal != spec.ExpectedModal) return false;
            return true;
        }

        bool ResolveCoreStep(out StepSpec spec)
        {
            spec = default;
            switch (S.GuideStage)
            {
                case Meta.GuideBattleDone:
                    if (_home.Tab != HomeScreen.TabShop)
                    {
                        spec = new StepSpec
                        {
                            Id = "g_tab_shop",
                            Anchor = "tab_0",
                            Badge = "变强指引 · 1/4",
                            Text = "刚缴获了大喇叭券！先去<color=#C94028>敲锣摇人</color>，把猛将请上幸福村！",
                            Blocking = true,
                            Pad = new Vector2(6, 6)
                        };
                        return true;
                    }
                    spec = new StepSpec
                    {
                        Id = "g_recruit_1",
                        Anchor = "shop_recruit_1",
                        Badge = "变强指引 · 1/4",
                        Text = "点<color=#C94028>擂鼓一抽</color>！首抽必出<color=#8E44AD>史诗猛将华木匠</color>助阵！",
                        Blocking = true,
                        Pad = new Vector2(10, 10)
                    };
                    return true;

                case Meta.GuideRecruitDone:
                    if (_home.Tab != HomeScreen.TabHero)
                    {
                        spec = new StepSpec
                        {
                            Id = "g_tab_hero",
                            Anchor = "tab_1",
                            Badge = "变强指引 · 2/4",
                            Text = "史诗乡亲<color=#8E44AD>华木匠</color>入伙！去<color=#C94028>乡亲页</color>派他上阵！",
                            Blocking = true,
                            Pad = new Vector2(6, 6)
                        };
                        return true;
                    }
                    if (_home.Swapping)
                    {
                        int targetSlot = 1;
                        var firstKind = Defs.Hero(Meta.GuideFirstHero).Kind;
                        for (int si = 0; si < S.Lineup.Length; si++)
                        {
                            if (Defs.Hero((HeroId)S.Lineup[si]).Kind == firstKind) { targetSlot = si; break; }
                        }
                        spec = new StepSpec
                        {
                            Id = "g_swap_slot",
                            Anchor = "hero_lineup_" + targetSlot,
                            Badge = "变强指引 · 2/4",
                            Text = "点选上方<color=#C94028>射手位</color>，换上史诗神射<color=#8E44AD>华木匠</color>！",
                            Blocking = true,
                            Pad = new Vector2(12, 12)
                        };
                        return true;
                    }
                    if (HasModal("hero") && MetaUi.OpenHeroId == Meta.GuideFirstHero)
                    {
                        spec = new StepSpec
                        {
                            Id = "g_hero_deploy",
                            Anchor = "hero_deploy",
                            Badge = "变强指引 · 2/4",
                            Text = "点<color=#C94028>上阵</color>替换初始射手，全队战力立刻飙升！",
                            Blocking = true,
                            ExpectedModal = "hero",
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    spec = new StepSpec
                    {
                        Id = "g_open_first_hero",
                        Anchor = "hero_card_" + Meta.GuideFirstHero,
                        Badge = "变强指引 · 2/4",
                        Text = "点开刚招募的<color=#8E44AD>小李广·华木匠</color>，准备派他上阵！",
                        Blocking = true,
                        Pad = new Vector2(8, 8)
                    };
                    return true;

                case Meta.GuideLineupDone:
                    var upH = Meta.FindGuideUpgradeHero(S);
                    if (!upH.HasValue) return false;
                    if (_home.Tab != HomeScreen.TabHero)
                    {
                        spec = new StepSpec
                        {
                            Id = "g_tab_hero_up",
                            Anchor = "tab_1",
                            Badge = "变强指引 · 3/4",
                            Text = "去<color=#C94028>乡亲页</color>升级主力，不仅加攻，全村暴伤永久+1%！",
                            Blocking = true,
                            Pad = new Vector2(6, 6)
                        };
                        return true;
                    }
                    if (HasModal("hero") && MetaUi.OpenHeroId.HasValue && Meta.CanLevel(S, MetaUi.OpenHeroId.Value))
                    {
                        spec = new StepSpec
                        {
                            Id = "g_hero_levelup",
                            Anchor = "hero_levelup",
                            Badge = "变强指引 · 3/4",
                            Text = "点<color=#1E8842>升级</color>！升到<color=#C94028>5级</color>更可在局内解锁<color=#C94028>专属大招</color>！",
                            Blocking = true,
                            ExpectedModal = "hero",
                            Pad = new Vector2(12, 12)
                        };
                        return true;
                    }
                    int luIdx = Array.IndexOf(S.Lineup, (int)upH.Value);
                    spec = new StepSpec
                    {
                        Id = "g_open_up_hero",
                        Anchor = luIdx >= 0 ? "hero_lineup_" + luIdx : "hero_card_" + upH.Value,
                        Badge = "变强指引 · 3/4",
                        Text = $"点开<color=#C94028>{Defs.Hero(upH.Value).Name}</color>，用碎片和金币升级变强！",
                        Blocking = true,
                        Pad = new Vector2(10, 10)
                    };
                    return true;

                case Meta.GuideHeroUpDone:
                    if (_home.Tab != HomeScreen.TabForge)
                    {
                        spec = new StepSpec
                        {
                            Id = "g_tab_forge",
                            Anchor = "tab_3",
                            Badge = "变强指引 · 4/6",
                            Text = "点<color=#C94028>村长</color>！强化装备与镶嵌徽章，全村一起变猛！",
                            Blocking = true,
                            Pad = new Vector2(6, 6)
                        };
                        return true;
                    }
                    if (HasModal("forge"))
                    {
                        spec = new StepSpec
                        {
                            Id = "g_forge_do",
                            Anchor = "forge_do",
                            Badge = "变强指引 · 4/6",
                            Text = "点<color=#C94028>强化</color>！槽位等级永久生效，换高阶装备<color=#1E8842>100%继承</color>！",
                            Blocking = true,
                            ExpectedModal = "forge",
                            Pad = new Vector2(12, 12)
                        };
                        return true;
                    }
                    spec = new StepSpec
                    {
                        Id = "g_forge_quick",
                        Anchor = "forge_quick_btn",
                        Badge = "变强指引 · 4/6",
                        Text = "用首通缴获的合金钢点<color=#C94028>强化</color>，立刻抬升全村攻击！",
                        Blocking = true,
                        Pad = new Vector2(10, 10)
                    };
                    return true;

                case Meta.GuideForgeDone:
                    if (_home.Tab != HomeScreen.TabForge)
                    {
                        spec = new StepSpec
                        {
                            Id = "g_tab_forge_totem",
                            Anchor = "tab_3",
                            Badge = "变强指引 · 5/6",
                            Text = "去<color=#C94028>村长页</color>镶嵌强力神宠徽章！",
                            Blocking = true,
                            Pad = new Vector2(6, 6)
                        };
                        return true;
                    }
                    if (_home.ForgeSubTab != 0)
                    {
                        spec = new StepSpec
                        {
                            Id = "g_forge_sub_totem",
                            Anchor = "forge_sub_0",
                            Badge = "变强指引 · 5/6",
                            Text = "先切回<color=#C94028>徽章</color>页签，把紫色神宠徽章嵌上！",
                            Blocking = true,
                            Pad = new Vector2(8, 8)
                        };
                        return true;
                    }
                    if (HasModal("totem"))
                    {
                        spec = new StepSpec
                        {
                            Id = "g_totem_equip",
                            Anchor = "totem_equip",
                            Badge = "变强指引 · 5/6",
                            Text = "点<color=#1E8842>镶嵌</color>！徽章自带强力实战词条，战力再飙升！",
                            Blocking = true,
                            ExpectedModal = "totem",
                            Pad = new Vector2(12, 12)
                        };
                        return true;
                    }
                    spec = new StepSpec
                    {
                        Id = "g_totem_pick",
                        Anchor = "forge_totem_best",
                        Badge = "变强指引 · 5/6",
                        Text = "点开这枚<color=#8E44AD>紫色神宠徽章</color>，嵌进装备槽位激活词条！",
                        Blocking = true,
                        Pad = new Vector2(8, 8)
                    };
                    return true;

                case Meta.GuideTotemDone:
                    if (_home.Tab != HomeScreen.TabBattle)
                    {
                        spec = new StepSpec
                        {
                            Id = "g_tab_battle",
                            Anchor = "tab_2",
                            Badge = "变强指引 · 4/4",
                            Text = "华木匠战力大涨！回<color=#C94028>守村</color>立刻检验新阵容的威力！",
                            Blocking = true,
                            Pad = new Vector2(6, 6)
                        };
                        return true;
                    }
                    if (S.Cleared >= 1 && S.Selected < 2)
                    {
                        // v1.0.8 自动切到第 2 关并刷新，省去冗余的手动点右箭头步骤，直达开战
                        S.Selected = Mathf.Min(Defs.LevelCount, 2);
                        Profile.Save();
                    }
                    spec = new StepSpec
                    {
                        Id = "g_start_lv2",
                        Anchor = "home_start_btn",
                        Badge = "变强指引 · 4/4",
                        Text = "点击<color=#C94028>开始挑战</color>！看看华木匠在第 2 关有多猛！",
                        Blocking = false,
                        Pad = new Vector2(12, 10)
                    };
                    return true;
            }
            return false;
        }

        bool BackToBattleStep(int softFlag, string idPrefix, string badge, string tabMsg, string startMsg, out StepSpec spec)
        {
            if (_home.Tab != HomeScreen.TabBattle)
            {
                spec = new StepSpec
                {
                    Id = idPrefix + "_tab_battle",
                    Anchor = "tab_2",
                    Badge = badge,
                    Text = tabMsg,
                    Blocking = false,
                    SoftFlag = softFlag,
                    Pad = new Vector2(6, 6)
                };
                return true;
            }
            spec = new StepSpec
            {
                Id = idPrefix + "_start",
                Anchor = "home_start_btn",
                Badge = badge,
                Text = startMsg,
                Blocking = false,
                SoftFlag = softFlag,
                Pad = new Vector2(12, 10)
            };
            return true;
        }

        bool ResolveSoftStep(string topModal, out StepSpec spec)
        {
            spec = default;
            if (_softFollowupFlag != 0 && Meta.HasGuideFlag(S, _softFollowupFlag))
                _softFollowupFlag = 0;

            // 单次返城硬上限 1 个软引导：若本趟回主城已消化过 1 个软引导，绝不紧接着弹出第 2 个，等下一局战后再优雅推进
            if (_softFollowupFlag == 0 && _softShownSinceBattle >= 1) return false;

            int soft = _softFollowupFlag != 0 ? _softFollowupFlag : Meta.PendingSoftGuide(S);
            if (soft == 0) return false;

            switch (soft)
            {
                case Meta.GF_UltUnlock:
                    return BackToBattleStep(Meta.GF_UltUnlock, "soft_ult", "5级突破 · 终结技觉醒",
                        "有乡亲升至<color=#C94028>5级</color>！回<color=#C94028>守村</color>体验专属大招与奥义！",
                        "点击<color=#C94028>开始挑战</color>！本局点书案即可刷出<color=#C94028>专属大招/奥义</color>！", out spec);

                case Meta.GF_ForgeTotem:
                    if (_home.Tab != HomeScreen.TabForge)
                    {
                        spec = new StepSpec
                        {
                            Id = "soft_forge_tab",
                            Anchor = "tab_3",
                            Badge = "战力进阶 · 村长装备",
                            Text = "去<color=#C94028>村长页</color>强化装备与镶嵌紫色徽章，全村战力暴涨！",
                            Blocking = false,
                            SoftFlag = Meta.GF_ForgeTotem,
                            Pad = new Vector2(6, 6)
                        };
                        return true;
                    }
                    if (Meta.NeedsGuideForge(S))
                    {
                        if (topModal == "forge")
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_forge_do",
                                Anchor = "forge_do",
                                Badge = "战力进阶 · 村长装备",
                                Text = "点<color=#C94028>强化</color>！槽位等级永久保留，换新装备<color=#1E8842>100%继承</color>！",
                                Blocking = false,
                                SoftFlag = Meta.GF_ForgeTotem,
                                ExpectedModal = "forge",
                                Pad = new Vector2(12, 12)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_forge_quick",
                            Anchor = "forge_quick_btn",
                            Badge = "战力进阶 · 村长装备",
                            Text = "用缴获的合金钢点<color=#C94028>强化</color>，立刻抬升全村攻击！",
                            Blocking = false,
                            SoftFlag = Meta.GF_ForgeTotem,
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    if (Meta.NeedsGuideTotem(S))
                    {
                        if (_home.ForgeSubTab != 0)
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_totem_sub_ft",
                                Anchor = "forge_sub_0",
                                Badge = "战力进阶 · 神宠徽章",
                                Text = "切回<color=#C94028>徽章</color>页签，把紫色神宠徽章嵌上！",
                                Blocking = false,
                                SoftFlag = Meta.GF_ForgeTotem,
                                Pad = new Vector2(8, 8)
                            };
                            return true;
                        }
                        if (topModal == "totem")
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_totem_equip",
                                Anchor = "totem_equip",
                                Badge = "战力进阶 · 神宠徽章",
                                Text = "点<color=#1E8842>镶嵌</color>！激活紫色徽章强力实战词条！",
                                Blocking = false,
                                SoftFlag = Meta.GF_ForgeTotem,
                                ExpectedModal = "totem",
                                Pad = new Vector2(12, 12)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_totem_pick",
                            Anchor = "forge_totem_best",
                            Badge = "战力进阶 · 神宠徽章",
                            Text = "点开这枚<color=#8E44AD>紫色神宠徽章</color>，嵌进装备槽位激活词条！",
                            Blocking = false,
                            SoftFlag = Meta.GF_ForgeTotem,
                            Pad = new Vector2(8, 8)
                        };
                        return true;
                    }
                    Meta.SetGuideFlag(S, Meta.GF_ForgeTotem);
                    Profile.Save();
                    return false;

                case Meta.GF_DailyUnlock:
                    if (topModal == "seven" || topModal == "tasks")
                    {
                        if (GuideAnchor.HasActive("quest_claim_btn"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_daily_claim_" + topModal,
                                Anchor = "quest_claim_btn",
                                Badge = "新功能 · 军务与扫荡",
                                Text = "点<color=#C94028>领取</color>把已达成的大喇叭券与好礼收入囊中！",
                                SoftFlag = Meta.GF_DailyUnlock,
                                ExpectedModal = topModal,
                                Pad = new Vector2(10, 10)
                            };
                            return true;
                        }
                        if (GuideAnchor.HasActive("quest_box_btn"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_daily_box_" + topModal,
                                Anchor = "quest_box_btn",
                                Badge = "新功能 · 军务与扫荡",
                                Text = "积分达标！点亮起的<color=#C94028>阶段宝箱</color>领额外大礼！",
                                SoftFlag = Meta.GF_DailyUnlock,
                                ExpectedModal = topModal,
                                Pad = new Vector2(10, 10)
                            };
                            return true;
                        }
                        bool claimedHere = _softFollowupFlag == Meta.GF_DailyUnlock;
                        spec = new StepSpec
                        {
                            Id = "soft_daily_close_" + topModal + (claimedHere ? "_done" : "_empty"),
                            Anchor = "modal_close_" + topModal,
                            Badge = "新功能 · 军务与扫荡",
                            Text = claimedHere
                                ? "奖励已领妥！关闭军务页，准备回<color=#C94028>守村</color>冲关！"
                                : "此页暂无可领项，先关闭查看其他可领好礼或去<color=#C94028>出征</color>！",
                            SoftFlag = Meta.GF_DailyUnlock,
                            ExpectedModal = topModal,
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    if (_softFollowupFlag == Meta.GF_DailyUnlock)
                    {
                        return BackToBattleStep(Meta.GF_DailyUnlock, "soft_daily_go", "新功能 · 军务与扫荡",
                            "军务奖励到手！回到<color=#C94028>出征</color>开启下一局！",
                            "点击<color=#C94028>开始挑战</color>！继续冲关还能顺路完成更多军务领大礼！", out spec);
                    }
                    bool hasSevenClaim = !Meta.SevenFinished(S) && Meta.SevenBadge(S, Profile.Today) > 0;
                    bool hasTaskClaim = Meta.TaskBadge(S) > 0;
                    if (!hasSevenClaim && !hasTaskClaim)
                    {
                        // 两边军务均已手动领光时，直接置位收口不再跨页打扰
                        NotifySoftAction(Meta.GF_DailyUnlock);
                        return false;
                    }
                    if (_home.Tab != HomeScreen.TabBattle)
                    {
                        spec = new StepSpec
                        {
                            Id = "soft_daily_tab",
                            Anchor = "tab_2",
                            Badge = "新功能 · 军务与扫荡",
                            Text = "村委任务开放！回<color=#C94028>守村</color>页领取七日与每日好礼！",
                            SoftFlag = Meta.GF_DailyUnlock,
                            Pad = new Vector2(6, 6)
                        };
                        return true;
                    }
                    spec = new StepSpec
                    {
                        Id = hasSevenClaim ? "soft_daily_seven" : "soft_daily_task",
                        Anchor = hasSevenClaim ? "home_side_seven" : "home_side_task",
                        Badge = "新功能 · 军务与扫荡",
                        Text = hasSevenClaim
                            ? "点开<color=#C94028>七日目标</color>，把已达成的大喇叭券与星钻先领走！"
                            : "点开<color=#C94028>每日任务</color>，把已达成的军饷与活跃度领走！",
                        SoftFlag = Meta.GF_DailyUnlock,
                        Pad = new Vector2(10, 10)
                    };
                    return true;

                case Meta.GF_FortUnlock:
                    if (topModal == "daily")
                    {
                        if (GuideAnchor.HasActive("daily_start_btn"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_fort_start",
                                Anchor = "daily_start_btn",
                                Badge = "新功能 · 村委演武",
                                Text = "免体力挑战！点这里直接开打<color=#C94028>校场演武</color>，稳拿大喇叭券与炼器石！",
                                SoftFlag = Meta.GF_FortUnlock,
                                ExpectedModal = "daily",
                                Pad = new Vector2(12, 10)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_fort_close",
                            Anchor = "modal_close_daily",
                            Badge = "新功能 · 村委演武",
                            Text = "今日校场次数已用完！关闭返回去<color=#C94028>出征</color>主线吧！",
                            SoftFlag = Meta.GF_FortUnlock,
                            ExpectedModal = "daily",
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    if (_softFollowupFlag == Meta.GF_FortUnlock)
                    {
                        return BackToBattleStep(Meta.GF_FortUnlock, "soft_fort_go", "新功能 · 村委演武",
                            "校场演武已了解！回<color=#C94028>守村</color>继续主线冲关！",
                            "点击<color=#C94028>开始挑战</color>开启下一局！", out spec);
                    }
                    spec = new StepSpec
                    {
                        Id = _home.Tab == HomeScreen.TabFort ? "soft_fort_bld" : "soft_fort_tab",
                        Anchor = _home.Tab == HomeScreen.TabFort ? "fort_bld_1" : "tab_4",
                        Badge = "新功能 · 村委演武",
                        Text = _home.Tab == HomeScreen.TabFort
                            ? "点进<color=#C94028>校场演武</color>！每日免体力开打，稳拿大喇叭券与寻宝锤！"
                            : "<color=#C94028>村委</color>已开放！去体验每日免体力的<color=#C94028>校场演武</color>！",
                        SoftFlag = Meta.GF_FortUnlock,
                        Pad = new Vector2(10, 10)
                    };
                    return true;

                case Meta.GF_GearBox:
                    if (topModal == "gearbox")
                    {
                        if (GuideAnchor.HasActive("gearbox_equip_btn"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_gearbox_wear",
                                Anchor = "gearbox_equip_btn",
                                Badge = "新功能 · 实体装备",
                                Text = "开出更强装备！点<color=#1E8842>立即穿戴</color>直接换上，强化等级100%继承！",
                                SoftFlag = Meta.GF_GearBox,
                                ExpectedModal = "gearbox",
                                Pad = new Vector2(12, 10)
                            };
                            return true;
                        }
                        if (S.GearBoxes > 0 && GuideAnchor.HasActive("gearbox_again_btn"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_gearbox_again",
                                Anchor = "gearbox_again_btn",
                                Badge = "新功能 · 实体装备",
                                Text = "还有装备箱未开！点<color=#C94028>再开一个</color>继续出高阶装备！",
                                SoftFlag = Meta.GF_GearBox,
                                ExpectedModal = "gearbox",
                                Pad = new Vector2(12, 10)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_gearbox_ok",
                            Anchor = "gearbox_ok_btn",
                            Badge = "新功能 · 实体装备",
                            Text = "装备已收入背包！点这里返回检查并换上最强装备！",
                            SoftFlag = Meta.GF_GearBox,
                            ExpectedModal = "gearbox",
                            Pad = new Vector2(12, 10)
                        };
                        return true;
                    }
                    if (topModal == "eq_detail")
                    {
                        if (GuideAnchor.HasActive("equip_wear_btn"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_equip_wear",
                                Anchor = "equip_wear_btn",
                                Badge = "新功能 · 实体装备",
                                Text = "点<color=#C94028>立即穿戴</color>换上这件更强装备，属性与词条即刻生效！",
                                SoftFlag = Meta.GF_GearBox,
                                ExpectedModal = "eq_detail",
                                Pad = new Vector2(12, 10)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_equip_close",
                            Anchor = "modal_close_eq_detail",
                            Badge = "新功能 · 实体装备",
                            Text = "装备已看妥！关闭详情页，准备回<color=#C94028>守村</color>试刀！",
                            SoftFlag = Meta.GF_GearBox,
                            ExpectedModal = "eq_detail",
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    if (S.GearBoxes > 0)
                    {
                        if (_home.Tab != HomeScreen.TabForge)
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_gearbox_tab",
                                Anchor = "tab_3",
                                Badge = "新功能 · 实体装备",
                                Text = "获得<color=#C94028>村长装备箱</color>！去<color=#C94028>村长</color>开箱穿戴，全村战力大涨！",
                                SoftFlag = Meta.GF_GearBox,
                                Pad = new Vector2(6, 6)
                            };
                            return true;
                        }
                        if (_home.ForgeSubTab != 1)
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_gearbox_sub",
                                Anchor = "forge_sub_1",
                                Badge = "新功能 · 实体装备",
                                Text = "切到<color=#C94028>装备</color>页签，开启装备箱并换上高阶装备！",
                                SoftFlag = Meta.GF_GearBox,
                                Pad = new Vector2(8, 8)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_gearbox_open",
                            Anchor = "forge_gearbox_btn",
                            Badge = "新功能 · 实体装备",
                            Text = "点<color=#C94028>开箱</color>！必得当前最高阶实体装备，带实战强力词条！",
                            SoftFlag = Meta.GF_GearBox,
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    if (Meta.HasAnyBetterEquip(S))
                    {
                        if (_home.Tab != HomeScreen.TabForge)
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_equip_tab",
                                Anchor = "tab_3",
                                Badge = "新功能 · 实体装备",
                                Text = "背包里有<color=#1E8842>更强装备</color>可换！去<color=#C94028>村长</color>一键穿上！",
                                SoftFlag = Meta.GF_GearBox,
                                Pad = new Vector2(6, 6)
                            };
                            return true;
                        }
                        if (_home.ForgeSubTab != 1)
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_equip_sub",
                                Anchor = "forge_sub_1",
                                Badge = "新功能 · 实体装备",
                                Text = "切到<color=#C94028>装备</color>页签，穿上带绿色向上箭头的新装备！",
                                SoftFlag = Meta.GF_GearBox,
                                Pad = new Vector2(8, 8)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_equip_pick",
                            Anchor = "forge_equip_best",
                            Badge = "新功能 · 实体装备",
                            Text = "点这件带<color=#1E8842>绿箭头</color>的更强装备，打开后立即穿戴！",
                            SoftFlag = Meta.GF_GearBox,
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    return BackToBattleStep(Meta.GF_GearBox, "soft_gearbox_go", "新功能 · 实体装备",
                        "最强装备已穿戴完毕！回<color=#C94028>守村</color>检验新装备的威力！",
                        "点击<color=#C94028>开始挑战</color>，带着新装备开启下一局！", out spec);

                case Meta.GF_TotemMerge:
                    if (topModal == "totem")
                    {
                        if (GuideAnchor.HasActive("totem_equip"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_totem_inlay",
                                Anchor = "totem_equip",
                                Badge = "变强技巧 · 徽章升品",
                                Text = "点<color=#1E8842>镶嵌</color>把新合出的高品徽章嵌上，词条立刻生效！",
                                SoftFlag = Meta.GF_TotemMerge,
                                ExpectedModal = "totem",
                                Pad = new Vector2(12, 10)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_totem_close",
                            Anchor = "modal_close_totem",
                            Badge = "变强技巧 · 徽章升品",
                            Text = "高品徽章已装妥！关闭详情回<color=#C94028>守村</color>开打！",
                            SoftFlag = Meta.GF_TotemMerge,
                            ExpectedModal = "totem",
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    if (Meta.CanMergeAnyTotem(S))
                    {
                        if (_home.Tab != HomeScreen.TabForge)
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_totem_tab",
                                Anchor = "tab_3",
                                Badge = "变强技巧 · 徽章升品",
                                Text = "集齐3枚同品徽章！去<color=#C94028>村长</color>一键合成更高品质！",
                                SoftFlag = Meta.GF_TotemMerge,
                                Pad = new Vector2(6, 6)
                            };
                            return true;
                        }
                        if (_home.ForgeSubTab != 0)
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_totem_sub",
                                Anchor = "forge_sub_0",
                                Badge = "变强技巧 · 徽章升品",
                                Text = "切到<color=#C94028>徽章</color>页签，把多余徽章一键合成升品！",
                                SoftFlag = Meta.GF_TotemMerge,
                                Pad = new Vector2(8, 8)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_totem_merge",
                            Anchor = "forge_totem_merge",
                            Badge = "变强技巧 · 徽章升品",
                            Text = "点<color=#1E8842>一键合成</color>！3枚同品徽章直接升至更高品质！",
                            SoftFlag = Meta.GF_TotemMerge,
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    if (Meta.FindGuideTotemId(S) > 0)
                    {
                        if (_home.Tab != HomeScreen.TabForge)
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_totem_equip_tab",
                                Anchor = "tab_3",
                                Badge = "变强技巧 · 徽章升品",
                                Text = "合出更高品质徽章！去<color=#C94028>村长</color>嵌进空槽！",
                                SoftFlag = Meta.GF_TotemMerge,
                                Pad = new Vector2(6, 6)
                            };
                            return true;
                        }
                        if (_home.ForgeSubTab != 0)
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_totem_equip_sub",
                                Anchor = "forge_sub_0",
                                Badge = "变强技巧 · 徽章升品",
                                Text = "切到<color=#C94028>徽章</color>页签，镶嵌新合出的高品徽章！",
                                SoftFlag = Meta.GF_TotemMerge,
                                Pad = new Vector2(8, 8)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_totem_pick",
                            Anchor = "forge_totem_best",
                            Badge = "变强技巧 · 徽章升品",
                            Text = "点开这枚<color=#8E44AD>高品徽章</color>，嵌进装备空槽激活词条！",
                            SoftFlag = Meta.GF_TotemMerge,
                            Pad = new Vector2(8, 8)
                        };
                        return true;
                    }
                    return BackToBattleStep(Meta.GF_TotemMerge, "soft_totem_go", "变强技巧 · 徽章升品",
                        "徽章升品已搞定！回<color=#C94028>守村</color>检验全村战力！",
                        "点击<color=#C94028>开始挑战</color>，带高品徽章开启下一局！", out spec);

                case Meta.GF_EscortUnlock:
                    if (topModal == "escort")
                    {
                        if (GuideAnchor.HasActive("escort_start_btn"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_escort_start",
                                Anchor = "escort_start_btn",
                                Badge = "新玩法 · 截获外星补给",
                                Text = "免体力拦截！点这里直接出发<color=#C94028>截获外星补给</color>狂赚金币合金钢！",
                                SoftFlag = Meta.GF_EscortUnlock,
                                ExpectedModal = "escort",
                                Pad = new Vector2(12, 10)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_escort_close",
                            Anchor = "modal_close_escort",
                            Badge = "新玩法 · 截获外星补给",
                            Text = "今日截获补给次数已清完！关闭回<color=#C94028>守村</color>继续冲关！",
                            SoftFlag = Meta.GF_EscortUnlock,
                            ExpectedModal = "escort",
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    if (_softFollowupFlag == Meta.GF_EscortUnlock)
                    {
                        return BackToBattleStep(Meta.GF_EscortUnlock, "soft_escort_go", "新玩法 · 截获外星补给",
                            "截获补给玩法已熟悉！回<color=#C94028>守村</color>继续主线征战！",
                            "点击<color=#C94028>开始挑战</color>开启下一局！", out spec);
                    }
                    spec = new StepSpec
                    {
                        Id = _home.Tab == HomeScreen.TabFort ? "soft_escort_bld" : "soft_escort_tab",
                        Anchor = _home.Tab == HomeScreen.TabFort ? "fort_bld_3" : "tab_4",
                        Badge = "新玩法 · 截获外星补给",
                        Text = _home.Tab == HomeScreen.TabFort
                            ? "点进<color=#C94028>截获外星补给</color>！截获外星搬运工狂赚海量金币合金钢！"
                            : "水寨<color=#C94028>截获外星补给</color>开放！去<color=#C94028>村委</color>截下外星军外星补给！",
                        SoftFlag = Meta.GF_EscortUnlock,
                        Pad = new Vector2(10, 10)
                    };
                    return true;

                case Meta.GF_DefenseUnlock:
                    if (topModal == "castleDef")
                    {
                        if (_softFollowupFlag != Meta.GF_DefenseUnlock && GuideAnchor.HasActive("defense_act_btn"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_defense_act",
                                Anchor = "defense_act_btn",
                                Badge = "新系统 · 村口防线",
                                Text = "点这里<color=#C94028>打造/装配</color>城防机关，局内助阵守城威力惊人！",
                                SoftFlag = Meta.GF_DefenseUnlock,
                                ExpectedModal = "castleDef",
                                Pad = new Vector2(10, 10)
                            };
                            return true;
                        }
                        bool anyEq = false;
                        if (S.MechSlot != null) for (int mi = 0; mi < S.MechSlot.Length; mi++) if (S.MechSlot[mi] > 0) { anyEq = true; break; }
                        spec = new StepSpec
                        {
                            Id = "soft_defense_close",
                            Anchor = "modal_close_castleDef",
                            Badge = "新系统 · 村口防线",
                            Text = anyEq
                                ? "城防机关已装配就绪！关闭窗口回<color=#C94028>守村</color>体验机关守城！"
                                : "逢5/10关满血宝箱可得玄铁打造机关！先关闭回<color=#C94028>守村</color>冲关！",
                            SoftFlag = Meta.GF_DefenseUnlock,
                            ExpectedModal = "castleDef",
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    if (_softFollowupFlag == Meta.GF_DefenseUnlock)
                    {
                        return BackToBattleStep(Meta.GF_DefenseUnlock, "soft_defense_go", "新系统 · 村口防线",
                            "村口防线就绪！回<color=#C94028>守村</color>看机关守城的威力！",
                            "点击<color=#C94028>开始挑战</color>，带城防机关开启下一局！", out spec);
                    }
                    spec = new StepSpec
                    {
                        Id = _home.Tab == HomeScreen.TabForge ? "soft_defense_badge" : "soft_defense_tab",
                        Anchor = _home.Tab == HomeScreen.TabForge ? "lord_badge_defense" : "tab_3",
                        Badge = "新系统 · 村口防线",
                        Text = _home.Tab == HomeScreen.TabForge
                            ? "点开<color=#C94028>城防</color>圆章，打造并装配连弩、震天雷助阵守城！"
                            : "通关第10关解锁<color=#C94028>村口防线机关</color>！去<color=#C94028>村长</color>打造装配！",
                        SoftFlag = Meta.GF_DefenseUnlock,
                        Pad = new Vector2(10, 10)
                    };
                    return true;

                case Meta.GF_FreeSkin:
                    if (topModal == "weaponSword")
                    {
                        if (_softFollowupFlag != Meta.GF_FreeSkin && GuideAnchor.HasActive("weapon_tab_skin"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_skin_wtab",
                                Anchor = "weapon_tab_skin",
                                Badge = "免费外观 · 永久加战",
                                Text = "切到<color=#C94028>武器幻化</color>页签，免费领取专属神剑外观！",
                                SoftFlag = Meta.GF_FreeSkin,
                                ExpectedModal = "weaponSword",
                                Pad = new Vector2(10, 10)
                            };
                            return true;
                        }
                        if (_softFollowupFlag != Meta.GF_FreeSkin && GuideAnchor.HasActive("skin_free_claim"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_skin_wclaim",
                                Anchor = "skin_free_claim",
                                Badge = "免费外观 · 永久加战",
                                Text = "点这里<color=#C94028>免费领</color>！永久叠全局攻击并自动幻化新扩音声波！",
                                SoftFlag = Meta.GF_FreeSkin,
                                ExpectedModal = "weaponSword",
                                Pad = new Vector2(10, 10)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_skin_wclose",
                            Anchor = "modal_close_weaponSword",
                            Badge = "免费外观 · 永久加战",
                            Text = "神剑幻化已穿戴！关闭窗口回<color=#C94028>守村</color>看新扩音声波！",
                            SoftFlag = Meta.GF_FreeSkin,
                            ExpectedModal = "weaponSword",
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    if (topModal == "lordSkin")
                    {
                        if (_softFollowupFlag != Meta.GF_FreeSkin && GuideAnchor.HasActive("skin_free_claim"))
                        {
                            spec = new StepSpec
                            {
                                Id = "soft_skin_lclaim",
                                Anchor = "skin_free_claim",
                                Badge = "免费外观 · 永久加战",
                                Text = "点这里<color=#C94028>免费领</color>！永久叠全村攻血并自动激活法相大招！",
                                SoftFlag = Meta.GF_FreeSkin,
                                ExpectedModal = "lordSkin",
                                Pad = new Vector2(10, 10)
                            };
                            return true;
                        }
                        spec = new StepSpec
                        {
                            Id = "soft_skin_lclose",
                            Anchor = "modal_close_lordSkin",
                            Badge = "免费外观 · 永久加战",
                            Text = "华服法相已穿戴！关闭窗口回<color=#C94028>守村</color>看新法相大招！",
                            SoftFlag = Meta.GF_FreeSkin,
                            ExpectedModal = "lordSkin",
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    if (_softFollowupFlag == Meta.GF_FreeSkin)
                    {
                        return BackToBattleStep(Meta.GF_FreeSkin, "soft_skin_go", "免费外观 · 永久加战",
                            "新外观战力已永久叠加！回<color=#C94028>守村</color>看实战特效！",
                            "点击<color=#C94028>开始挑战</color>，携全新外观开启下一局！", out spec);
                    }
                    if (Meta.HasFreeLordSkin(S) || Meta.HasFreeWeaponSkin(S))
                    {
                        bool freeLord = Meta.HasFreeLordSkin(S);
                        spec = new StepSpec
                        {
                            Id = _home.Tab == HomeScreen.TabForge ? "soft_skin_badge" : "soft_skin_tab",
                            Anchor = _home.Tab == HomeScreen.TabForge ? (freeLord ? "lord_badge_skin" : "lord_badge_weapon") : "tab_3",
                            Badge = "免费外观 · 永久加战",
                            Text = freeLord
                                ? (_home.Tab == HomeScreen.TabForge ? "点开<color=#C94028>华服</color>圆章，免费领走并换上新法相！" : "有可免费领取的<color=#C94028>华服法相</color>！去<color=#C94028>村长</color>领走并穿戴！")
                                : (_home.Tab == HomeScreen.TabForge ? "点开<color=#C94028>武器</color>圆章，免费领走并幻化新神剑！" : "有可免费领取的<color=#C94028>装备幻化</color>！去<color=#C94028>村长</color>领走并幻化！"),
                            SoftFlag = Meta.GF_FreeSkin,
                            Pad = new Vector2(10, 10)
                        };
                        return true;
                    }
                    return false;
            }
            return false;
        }

        void LateUpdate()
        {
            try
            {
                LateUpdateSafe();
            }
            catch (Exception e)
            {
                Analytics.ReportCaughtException("GuideCtrl.LateUpdate:" + (_curId ?? "none"), e);
                ClearOverlay();
            }
        }

        void LateUpdateSafe()
        {
            if (_layer != null) _layer.SetAsLastSibling();
            TickPulse();

            if (_pauseRemain > 0f)
            {
                _pauseRemain -= Time.unscaledDeltaTime;
                if (_showing) ClearOverlay();
                return;
            }

            if (!ResolveStep(out var spec))
            {
                if (_showing) ClearOverlay();
                _missingT = 0f;
                return;
            }

            bool wantAutoScroll = spec.Blocking || _curId != spec.Id;
            if (!GuideAnchor.TryGetRect(spec.Anchor, _canvasRoot, out var rect, out _, wantAutoScroll))
            {
                if (_showing) ClearOverlay();
                if (spec.Blocking)
                {
                    _missingT += Time.unscaledDeltaTime;
                    if (_missingT > 4.5f && _skipPill == null) ShowSafetySkip();
                }
                return;
            }

            _missingT = 0f;
            if (_skipPill != null && _outsideTaps < 3) { Destroy(_skipPill.gameObject); _skipPill = null; }

            // 洞口加适量留白，并严格夹紧在画布安全边框内，避免底部 Tab 框被底边裁切
            float cw = (_canvasRoot ? _canvasRoot.rect.width : 1080f) * 0.5f - 8f;
            float ch = Ui.Height * 0.5f - 8f;
            rect = Rect.MinMaxRect(
                Mathf.Max(-cw, rect.xMin - spec.Pad.x),
                Mathf.Max(-ch, rect.yMin - spec.Pad.y),
                Mathf.Min(cw, rect.xMax + spec.Pad.x),
                Mathf.Min(ch, rect.yMax + spec.Pad.y));

            bool rectMoved = Mathf.Abs(rect.x - _lastRect.x) > 1.5f || Mathf.Abs(rect.y - _lastRect.y) > 1.5f
                || Mathf.Abs(rect.width - _lastRect.width) > 1.5f || Mathf.Abs(rect.height - _lastRect.height) > 1.5f;

            if (!_showing || _curId != spec.Id || _dirty)
            {
                bool isNew = _curId != spec.Id;
                if (isNew) _outsideTaps = 0;
                _curId = spec.Id;
                _curAnchor = spec.Anchor;
                _curBlocking = spec.Blocking;
                _curSoftFlag = spec.SoftFlag;
                _lastRect = rect;
                _dirty = false;
                BuildOverlay(spec, rect, isNew);
                if (isNew) Analytics.GuideStep(spec.Id, S.GuideStage);
            }
            else if (rectMoved)
            {
                // 页面滑入/弹窗弹性缩放/滚动期间原地平滑更新洞框坐标，不销毁重建对话与手指，彻底消除闪烁！
                _lastRect = rect;
                UpdateHoleGeometry(rect);
            }

            TickOverlay();
        }

        void UpdateHoleGeometry(Rect r)
        {
            if (_overlay == null) return;
            bool circular = _spotRig != null && _spotRig.Circular;
            float cornerR = circular ? Mathf.Min(r.width, r.height) * 0.5f : Mathf.Min(28f, Mathf.Min(r.width, r.height) * 0.35f);
            _spotRig?.UpdateRect(r, cornerR, _curBlocking ? 0.64f : 0f);
            Vector2 center = r.center, sz = r.size;
            if (circular)
            {
                float d = Mathf.Max(sz.x, sz.y);
                if (_holeGlow != null) { _holeGlow.anchoredPosition = center; _holeGlow.sizeDelta = Vector2.one * (d + 46f); }
                if (_holeFrame != null) { _holeFrame.anchoredPosition = center; _holeFrame.sizeDelta = Vector2.one * (d + 28f); }
                if (_spotRig?.ReticleRipple != null)
                {
                    _spotRig.ReticleRipple.rectTransform.anchoredPosition = center;
                    _spotRig.ReticleRipple.rectTransform.sizeDelta = Vector2.one * (d + 16f);
                }
            }
            else
            {
                if (_holeGlow != null) { _holeGlow.anchoredPosition = center; _holeGlow.sizeDelta = sz + new Vector2(44f, 44f); }
                if (_holeFrame != null) { _holeFrame.anchoredPosition = center; _holeFrame.sizeDelta = sz + new Vector2(36f, 36f); }
            }
        }

        void ClearOverlay()
        {
            _spotRig?.Dispose();
            _spotRig = null;
            if (_overlay != null) Destroy(_overlay.gameObject);
            _overlay = null;
            _holeFrame = _holeGlow = _tipBox = _hand = null;
            _handRipple = null;
            _curId = null;
            _curBlocking = false;
            _showing = false;
        }

        void BuildOverlay(StepSpec spec, Rect r, bool popAnim)
        {
            _spotRig?.Dispose();
            _spotRig = null;
            if (_overlay != null) Destroy(_overlay.gameObject);
            _showing = true;
            if (popAnim) _animT = 0f;

            _overlay = Ui.Rect(_layer, "guideOverlay");
            _overlay.anchorMin = Vector2.zero;
            _overlay.anchorMax = Vector2.one;
            _overlay.offsetMin = _overlay.offsetMax = Vector2.zero;

            bool circular = r.width <= 136f && r.height <= 136f && Mathf.Abs(r.width - r.height) < 22f;
            float cornerR = circular ? Mathf.Min(r.width, r.height) * 0.5f : Mathf.Min(28f, Mathf.Min(r.width, r.height) * 0.35f);
            _spotRig = GuideVisuals.CreateSpotlight(_overlay, r, cornerR, spec.Blocking ? 0.64f : 0f, spec.Blocking, circular, OnTapOutside);
            _holeFrame = _spotRig.Frame;
            _holeGlow = _spotRig.Glow;

            BuildScrollTip(spec, r);

            Vector2 center = r.center;
            Vector2 sz = r.size;
            Vector2 handPos = center + new Vector2(Mathf.Min(36f, sz.x * 0.22f), -Mathf.Min(22f, sz.y * 0.16f));
            _handRipple = Ui.Box(_overlay, new Vector2(138f, 138f), handPos, Color.white.A(0f), Art.ThinRing, "ripple");
            _handRipple.raycastTarget = false;
            var handImg = Ui.Icon(_overlay, "ic_hand", 118f, handPos, "hand");
            handImg.raycastTarget = false;
            _hand = handImg.rectTransform;
            _hand.pivot = new Vector2(0.13f, 0.93f);

            if (popAnim)
            {
                var cg = _overlay.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                Tween.Fade(cg, 0f, 1f, 0.22f);
            }
        }

        void BuildScrollTip(StepSpec spec, Rect r)
        {
            const float boxW = 796f, boxH = 166f;
            float halfH = Ui.Height * 0.5f;
            float safeMaxY = halfH - Ui.SafeTop - 165f;
            float safeMinY = -halfH + Ui.SafeBottom + 165f;

            bool putAbove = r.center.y < 140f;
            float ty = putAbove
                ? r.yMax + boxH * 0.5f + 54f
                : r.yMin - boxH * 0.5f - 72f;
            ty = Mathf.Clamp(ty, safeMinY, safeMaxY);
            if (Mathf.Abs(ty - r.center.y) < (boxH + r.height) * 0.45f)
            {
                ty = Mathf.Clamp(putAbove ? r.yMin - boxH * 0.5f - 64f : r.yMax + boxH * 0.5f + 54f, safeMinY, safeMaxY);
            }

            // 锚点位于左右边栏时，对话卷轴向屏幕中心偏离边栏，杜绝指向手势遮挡右上角「知道了」按钮
            float tipX = r.center.x > 280f ? -74f : (r.center.x < -280f ? 74f : 0f);

            bool portraitRight = r.center.x < -120f;
            float side = portraitRight ? 1f : -1f;

            _tipBox = Ui.Rect(_overlay, "tipBox");
            _tipBox.sizeDelta = new Vector2(boxW, boxH);
            _tipBox.anchoredPosition = new Vector2(tipX, ty);

            var sh = Ui.Box(_tipBox, new Vector2(boxW + 10f, boxH + 12f), new Vector2(0f, -7f), new Color(0.02f, 0.05f, 0.10f, 0.45f), Art.Rounded);
            sh.raycastTarget = false;
            var outer = Ui.Box(_tipBox, new Vector2(boxW, boxH), Vector2.zero, Pal.Hex("213A54"), Art.Rounded);
            outer.raycastTarget = false;
            var goldEdge = Ui.Box(_tipBox, new Vector2(boxW - 6f, boxH - 6f), Vector2.zero, Pal.Hex("DFB04A"), Art.Rounded);
            goldEdge.raycastTarget = false;
            var cream = Ui.Box(_tipBox, new Vector2(boxW - 14f, boxH - 14f), Vector2.zero, Pal.Hex("F9F5EB"), Art.Rounded);
            cream.raycastTarget = false;
            var innerLine = Ui.Box(_tipBox, new Vector2(boxW - 28f, boxH - 28f), Vector2.zero, Pal.Hex("DFCFA8").A(0.65f), Art.GuideFrame);
            innerLine.type = Image.Type.Sliced;
            innerLine.raycastTarget = false;

            if (!string.IsNullOrEmpty(spec.Badge))
            {
                float badgeX = spec.Blocking ? -side * 124f : -side * 34f;
                var bgPill = Ui.Box(_tipBox, new Vector2(268f, 40f), new Vector2(badgeX, boxH * 0.5f - 2f), Pal.Hex("1D344C"), Art.Pill);
                bgPill.raycastTarget = false;
                var inPill = Ui.Box(_tipBox, new Vector2(262f, 34f), new Vector2(badgeX, boxH * 0.5f - 2f),
                    spec.Blocking ? Pal.Hex("D68C1E") : Pal.Hex("2A8A78"), Art.Pill);
                inPill.raycastTarget = false;
                var bTxt = Ui.Outlined(inPill.transform, spec.Badge, 21, Color.white, new Vector2(0f, 1f), new Vector2(252f, 34f), Pal.Hex("1B2838"), 1.6f);
                bTxt.raycastTarget = false;
            }

            float faceX = side * (boxW * 0.5f - 96f);
            var faceGlow = Ui.Box(_tipBox, new Vector2(150f, 150f), new Vector2(faceX, 16f), Pal.Gold.A(0.24f), Art.SoftDot);
            faceGlow.raycastTarget = false;
            var face = Ui.Icon(_tipBox, "lord_songjiang", 174f, new Vector2(faceX, 24f));
            face.raycastTarget = false;
            if (portraitRight) face.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            var tag = Ui.Box(_tipBox, new Vector2(102f, 34f), new Vector2(faceX, -62f), Pal.Hex("B83B28"), Art.Pill);
            tag.raycastTarget = false;
            var tagTxt = Ui.Outlined(tag.transform, "村长", 22, Color.white, new Vector2(0f, 1f), new Vector2(96f, 32f), Pal.Hex("54160E"), 1.6f);
            tagTxt.raycastTarget = false;

            float textW = boxW - 226f;
            var txt = Ui.Label(_tipBox, spec.Text, 31, Pal.Hex("1E2D3D"),
                new Vector2(-side * 78f, spec.Blocking ? -4f : -2f), new Vector2(textW, 118f), TextAnchor.MiddleLeft, Fonts.Heavy);
            txt.supportRichText = true;
            txt.lineSpacing = 1.08f;
            txt.raycastTarget = false;

            if (!spec.Blocking)
            {
                float okX = -side * (boxW * 0.5f - 82f);
                var okBg = Ui.Box(_tipBox, new Vector2(126f, 40f), new Vector2(okX, boxH * 0.5f - 2f), Pal.Hex("2B88C4"), Art.Pill, "okBtn");
                okBg.raycastTarget = true;
                Ui.Outlined(okBg.transform, "知道了", 21, Color.white, new Vector2(0f, 1f), new Vector2(118f, 34f), Pal.Ink, 1.5f).raycastTarget = false;
                int sf = spec.SoftFlag;
                string sid = spec.Id;
                Ui.Tap(okBg, () => DismissSoft(sf, sid), okBg.rectTransform);
            }
        }

        void DismissSoft(int softFlag, string id)
        {
            if (softFlag != 0)
            {
                Meta.SetGuideFlag(S, softFlag);
                if (_softFollowupFlag == softFlag) _softFollowupFlag = 0;
                _softShownSinceBattle++;
                Profile.Save();
            }
            else if ((id == "g_start_lv2" || id == "g_stage_next_lv2") && S.GuideStage < Meta.GuideLoopDone)
            {
                S.GuideStage = Meta.GuideLoopDone;
                S.TutorialDone = 1;
                Profile.Save();
            }
            Analytics.GuideStep(id + "_dismiss", S.GuideStage);
            ClearOverlay();
        }

        void OnTapOutside()
        {
            _shakeT = 0.32f;
            _outsideTaps++;
            Sfx.Play(Snd.Tick, 0.45f, 1.35f);
            if (_outsideTaps >= 3 && _skipPill == null) ShowSafetySkip();
        }

        void ShowSafetySkip()
        {
            _skipPill = Ui.Top(_layer, 396f, Ui.SafeTop + 186f, new Vector2(168f, 52f), "safetySkip");
            var bg = Ui.Box(_skipPill, new Vector2(168f, 52f), Vector2.zero, Pal.Hex("243444").A(0.92f), Art.Pill);
            Ui.Outlined(bg.transform, "跳过指引", 23, Pal.Hex("E8F0F8"), new Vector2(0f, 1f), new Vector2(158f, 44f), Pal.Ink, 1.5f).raycastTarget = false;
            Ui.Tap(bg, () =>
            {
                S.GuideStage = Meta.GuideLoopDone;
                S.TutorialDone = 1;
                Profile.Save();
                ClearOverlay();
                if (_skipPill != null) { Destroy(_skipPill.gameObject); _skipPill = null; }
                Ui.Toast("已跳过新手指引", 200);
            }, _skipPill);
        }

        void TickOverlay()
        {
            _animT += Time.unscaledDeltaTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(_animT * 5.2f);
            float shake = 0f;
            if (_shakeT > 0f)
            {
                _shakeT = Mathf.Max(0f, _shakeT - Time.unscaledDeltaTime);
                shake = Mathf.Sin(_shakeT * 55f) * 9f * (_shakeT / 0.32f);
            }

            float shakeKick = _shakeT > 0f ? (_shakeT / 0.32f) : 0f;
            if (_spotRig != null)
            {
                GuideVisuals.TickRig(_spotRig, _animT, _lastRect.center, shake, shakeKick);
            }
            if (_tipBox != null && _shakeT > 0f)
            {
                float bounce = 1f + 0.03f * Mathf.Sin((1f - _shakeT / 0.32f) * Mathf.PI);
                _tipBox.localScale = Vector3.one * bounce;
            }
            else if (_tipBox != null)
            {
                _tipBox.localScale = Vector3.one;
            }

            if (_hand != null && _handRipple != null)
            {
                // 目标贴近屏幕右缘（如弹窗关闭 X、右侧圆章）时从左下伸手，防止小手被右屏边裁切
                bool flipLeft = _lastRect.center.x > 340f;
                float dirX = flipLeft ? -1f : 1f;
                Vector2 targetPt = _lastRect.center + new Vector2(dirX * Mathf.Min(32f, _lastRect.width * 0.20f), -Mathf.Min(22f, _lastRect.height * 0.16f));
                float t = Mathf.Repeat(_animT, 1.15f) / 1.15f;
                float press = t < 0.34f ? Tween.OutCubic(t / 0.34f) : t < 0.58f ? 1f : 1f - Tween.OutCubic((t - 0.58f) / 0.42f);
                _hand.anchoredPosition = targetPt + new Vector2(dirX * 44f, -44f) * (1f - press);
                float hs = t > 0.34f && t < 0.58f ? 0.88f : 1f;
                _hand.localScale = new Vector3(flipLeft ? -hs : hs, hs, 1f);
                float rr = t < 0.34f ? 0f : (t - 0.34f) / 0.66f;
                _handRipple.rectTransform.anchoredPosition = targetPt;
                _handRipple.rectTransform.localScale = Vector3.one * (0.28f + 0.95f * rr);
                _handRipple.color = Pal.Hex("FFE98A").A(t < 0.34f ? 0f : (1f - rr) * 0.92f);
            }
        }

        // ---------------- 战败回流 3.8 秒目标脉冲高亮 ----------------

        void RebuildPulse()
        {
            if (_pulseRoot != null) Destroy(_pulseRoot.gameObject);
            _pulseRoot = _pulseFrame = _pulseArrow = null;
        }

        void TickPulse()
        {
            if (string.IsNullOrEmpty(_pulseAnchor)) return;
            if (_showing)
            {
                if (_pulseRoot != null) _pulseRoot.gameObject.SetActive(false);
                return;
            }
            _pulseRemain -= Time.unscaledDeltaTime;
            if (_pulseRemain <= 0f)
            {
                _pulseAnchor = null;
                RebuildPulse();
                return;
            }

            if (!GuideAnchor.TryGetRect(_pulseAnchor, _canvasRoot, out var r, out _))
            {
                if (_pulseRoot != null) _pulseRoot.gameObject.SetActive(false);
                return;
            }

            if (_pulseRoot == null)
            {
                _pulseRoot = Ui.Rect(_layer, "pulseHint");
                _pulseRoot.anchorMin = Vector2.zero;
                _pulseRoot.anchorMax = Vector2.one;
                _pulseRoot.offsetMin = _pulseRoot.offsetMax = Vector2.zero;

                var f = Ui.Box(_pulseRoot, r.size + new Vector2(36f, 36f), r.center, Color.white, Art.GuideCornerFrame, "pFrame");
                f.type = Image.Type.Sliced;
                f.raycastTarget = false;
                _pulseFrame = f.rectTransform;

                _pulseArrow = Ui.Rect(_pulseRoot, "pArrow");
                _pulseArrow.sizeDelta = new Vector2(220f, 80f);
                var pill = Ui.Box(_pulseArrow, new Vector2(210f, 44f), new Vector2(0f, 22f), Pal.Hex("1D7A42"), Art.Pill);
                pill.raycastTarget = false;
                string lbl = string.IsNullOrEmpty(_pulseLabel) ? "点这里变强！" : _pulseLabel;
                Ui.Outlined(pill.transform, lbl, 22, Color.white, new Vector2(0f, 1f), new Vector2(202f, 38f), Pal.Hex("0C321A"), 1.6f).raycastTarget = false;
                var ar = Ui.Icon(_pulseArrow, "ui/arrow", 44f, new Vector2(0f, -18f));
                ar.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                ar.color = Pal.Hex("7BFF8A");
                ar.raycastTarget = false;
            }

            _pulseRoot.gameObject.SetActive(true);
            _pulseT += Time.unscaledDeltaTime;
            float p = 0.5f + 0.5f * Mathf.Sin(_pulseT * 7f);
            _pulseFrame.anchoredPosition = r.center;
            _pulseFrame.sizeDelta = r.size + new Vector2(22f, 22f);
            _pulseFrame.localScale = Vector3.one * (1f + 0.045f * p);
            float aboveY = r.yMax + 58f + 10f * Mathf.Sin(_pulseT * 7.5f);
            _pulseArrow.anchoredPosition = new Vector2(Mathf.Clamp(r.center.x, -380f, 380f), Mathf.Min(aboveY, Ui.Height * 0.5f - Ui.SafeTop - 100f));
        }
    }
}
