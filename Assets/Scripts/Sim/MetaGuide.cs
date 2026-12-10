using System;
using System.Collections.Generic;

namespace Liangshan.Sim
{
    /// <summary>战败智能变强诊断卡数据（纯逻辑产出，UI 按此直接渲染并直达对应养成锚点）。</summary>
    public sealed class UpgradeHint
    {
        public string Id;
        public string Title;
        public string Sub;
        public string Icon;
        public string AccentHex;
        /// <summary>目标主页签：0商城 1乡亲 2守村 3村长 4山寨。</summary>
        public int Tab;
        /// <summary>可选子页签（村长：0图腾 1装备 2材料；商城：0招募 1寻宝）。</summary>
        public int SubTab = -1;
        /// <summary>可选目标乡亲（点击直接打开或定位）。</summary>
        public HeroId? Hero;
        /// <summary>跳转后需要闪烁高亮的目标锚点名。</summary>
        public string Anchor;
        public int Priority;
    }

    /// <summary>
    /// 新手指引状态机、渐进功能解锁（Progressive Disclosure）与战败智能变强诊断器。
    /// 纯逻辑层，零 Unity 依赖，100% 可单测验证。
    /// </summary>
    public static partial class Meta
    {
        // ---------------- 主线强引导阶段 ----------------
        public const int GuideNone = 0;
        public const int GuideBattleDone = 10;
        public const int GuideRecruitDone = 20;
        public const int GuideLineupDone = 30;
        public const int GuideHeroUpDone = 40;
        public const int GuideForgeDone = 50;
        public const int GuideTotemDone = 60;
        public const int GuideLoopDone = 100;

        /// <summary>新手首抽保底史诗乡亲：小李广花荣（箭雨穿透，替换初始射手孔亮，品质跃升感知极强）。</summary>
        public const HeroId GuideFirstHero = HeroId.HuaRong;

        // ---------------- 中后期 L2 软引导位掩码 ----------------
        public const int GF_FirstChest = 1 << 0;     // 通第1关：关卡宝箱
        public const int GF_DailyUnlock = 1 << 1;    // 通第2关：签到/任务/七日/扫荡开放
        public const int GF_UltUnlock = 1 << 2;      // 首次乡亲达5级：终结技/大招入强化池
        public const int GF_FortUnlock = 1 << 3;     // 通第3关：山寨 & 校场演武开放
        public const int GF_TotemMerge = 1 << 4;     // 首次满足图腾三合一合成
        public const int GF_GearBox = 1 << 5;        // 通第5关：首个神兵装备箱 & 剑诀
        public const int GF_EscortUnlock = 1 << 6;   // 通第6关：水寨智取生辰纲开放
        public const int GF_DefenseUnlock = 1 << 7;  // 通第10关：村口防线机关开放
        public const int GF_FreeSkin = 1 << 8;       // 15/20关：首个免费武器幻化或华服法相可领
        public const int GF_ForgeTotem = 1 << 9;     // 通第2关：非阻挡软引导神兵强化与图腾镶嵌（从L1后拆出，大幅减负）

        public static bool HasGuideFlag(SaveData s, int flag) => (s.GuideFlags & flag) != 0;
        public static void SetGuideFlag(SaveData s, int flag) => s.GuideFlags |= flag;

        /// <summary>
        /// 老档无损迁移 + 状态幂等自愈：
        /// 1) 老玩家（TutorialDone==1 或已通>=2关 或已招募过）直接标为闭环已完成，绝不打扰；
        /// 2) 已通第1关的新号，若 GuideStage 仍为 0 则推进到 GuideBattleDone；
        /// 3) 引导中途如果玩家提前完成了某一步动作，自动幂等跃迁，永不卡死。
        /// </summary>
        public static void NormalizeGuide(SaveData s)
        {
            if (s.GuideStage == 0)
            {
                if (s.TutorialDone != 0 || s.Cleared >= 2 || s.Pulls > 0)
                    s.GuideStage = GuideLoopDone;
                else if (s.Cleared >= 1)
                    s.GuideStage = GuideBattleDone;
            }
            SyncGuideProgress(s);
        }

        /// <summary>根据存档真实状态自动幂等推进局外引导阶段（任何提前完成或跳步操作都丝滑衔接）。</summary>
        public static bool SyncGuideProgress(SaveData s)
        {
            int before = s.GuideStage;
            if (s.GuideStage >= GuideLoopDone) return false;
            if (s.Cleared >= 2)
            {
                s.GuideStage = GuideLoopDone;
                s.TutorialDone = 1;
                return s.GuideStage != before;
            }
            if (s.GuideStage < GuideBattleDone && (s.Cleared >= 1 || s.TutorialDone != 0))
                s.GuideStage = GuideBattleDone;

            if (s.GuideStage == GuideBattleDone)
            {
                if (s.Pulls >= 1 || s.Tokens < 1)
                    s.GuideStage = GuideRecruitDone;
            }
            if (s.GuideStage == GuideRecruitDone)
            {
                bool hasFirst = s.HeroLv[(int)GuideFirstHero] > 0;
                bool deployed = hasFirst && Array.IndexOf(s.Lineup, (int)GuideFirstHero) >= 0;
                if (!hasFirst || deployed)
                    s.GuideStage = GuideLineupDone;
            }
            if (s.GuideStage == GuideLineupDone)
            {
                if (AnyHeroLeveled(s) || FindGuideUpgradeHero(s) == null)
                    s.GuideStage = GuideTotemDone;
            }
            // 兼容旧版停留在强化/图腾强引导阶段的在途存档：直接平滑跃迁到回出征开第 2 关，强化与图腾改由通第 2 关后的非阻挡软引导承接
            if (s.GuideStage == GuideHeroUpDone || s.GuideStage == GuideForgeDone)
                s.GuideStage = GuideTotemDone;
            return s.GuideStage != before;
        }

        static bool AnyHeroLeveled(SaveData s)
        {
            foreach (var lv in s.HeroLv) if (lv > 1) return true;
            return false;
        }

        static bool AnyEquipForged(SaveData s)
        {
            foreach (var lv in s.EquipLv) if (lv > 0) return true;
            return false;
        }

        static bool AnyTotemEquipped(SaveData s)
        {
            foreach (var tid in s.TotemEquipped) if (tid > 0) return true;
            return false;
        }

        public static bool NeedsGuideForge(SaveData s) => !AnyEquipForged(s) && FindGuideForgeSlot(s) >= 0;

        public static bool NeedsGuideTotem(SaveData s) => !AnyTotemEquipped(s) && FindGuideTotemId(s) > 0;

        /// <summary>
        /// v1.0.8 新手极简变强闭环：首抽拿到史诗花荣后「一键上阵并升级」，
        /// 自动将花荣编入主力射手位（槽位 1）、用首抽附赠碎片升至 2 级、推进引导至出征第 2 关并选中第 2 关，
        /// 将原 L1→L2 10 步强引导大幅精简至 4 步，直击 L1→L2 33% 流失痛点。
        /// </summary>
        public static bool QuickDeployAndUpgradeGuideHero(SaveData s, out bool deployed, out bool leveled)
        {
            deployed = false;
            leveled = false;
            if (s == null || s.HeroLv[(int)GuideFirstHero] <= 0) return false;

            if (Array.IndexOf(s.Lineup, (int)GuideFirstHero) < 0)
            {
                int slot = 1;
                if (s.Lineup != null && s.Lineup.Length > 0)
                {
                    for (int i = 0; i < s.Lineup.Length; i++)
                    {
                        if (Defs.Hero((HeroId)s.Lineup[i]).Kind == Role.Archer) { slot = i; break; }
                    }
                    SetLineup(s, slot, GuideFirstHero);
                    deployed = true;
                }
            }
            if (CanLevel(s, GuideFirstHero) && LevelUp(s, GuideFirstHero))
                leveled = true;

            if (s.Cleared >= 1 && s.Selected < 2)
                s.Selected = Math.Min(Defs.LevelCount, 2);
            SyncGuideProgress(s);
            return deployed || leveled;
        }

        public enum BattleCoachKind { None = 0, Enhance = 1, Merge = 2, Summon = 3 }

        /// <summary>
        /// 前期关卡（1~2 关教学后）后台静默护航决策器：
        /// 仅在外星军压近/防线掉血（struggling）或玩家久未操作且握有可转化战力时介入，按「书案强化 → 合成升星 → 战鼓召唤」择优轻提示。
        /// </summary>
        public static BattleCoachKind PickBattleCoachHint(
            Battle b, bool hasMergePair, float idleSec, out bool struggling)
        {
            struggling = false;
            if (b == null || b.Phase != Phase.Running || b.Stage.Mode != StageMode.Main || b.Stage.No > 2)
                return BattleCoachKind.None;

            bool enemyNear = false;
            int alive = 0;
            foreach (var e in b.Enemies)
            {
                if (e.Dead) continue;
                alive++;
                if (e.Pos.Y <= Layout.StopY + 2.8f) enemyNear = true;
            }
            if (alive == 0) return BattleCoachKind.None;

            bool wallHurt = b.WallMax > 0f && b.Wall < b.WallMax * 0.90f;
            struggling = enemyNear || wallHurt;

            int heroes = 0;
            foreach (var sl in b.Slots) if (sl.Unit != null) heroes++;

            bool shouldNudge = (struggling && idleSec >= 2.2f)
                || (heroes <= 3 && idleSec >= 3.8f)
                || idleSec >= 6.2f;
            if (!shouldNudge) return BattleCoachKind.None;

            if (b.Recruited >= Defs.EnhanceUnlockSummons && b.SpendableCoins >= b.EnhanceCost && b.Choices == null)
                return BattleCoachKind.Enhance;
            if (hasMergePair)
                return BattleCoachKind.Merge;
            if (b.HasEmptySlot() && b.SpendableCoins >= b.SummonCost)
                return BattleCoachKind.Summon;
            return BattleCoachKind.None;
        }

        /// <summary>找到当前局外引导最推荐升级的乡亲（优先已上阵的花荣，其次任意可升级上阵乡亲，再其次任意可升级乡亲）。</summary>
        public static HeroId? FindGuideUpgradeHero(SaveData s)
        {
            if (CanLevel(s, GuideFirstHero)) return GuideFirstHero;
            foreach (var h in Lineup(s)) if (CanLevel(s, h)) return h;
            for (int i = 0; i < Defs.HeroCount; i++) if (CanLevel(s, (HeroId)i)) return (HeroId)i;
            return null;
        }

        /// <summary>找到当前局外引导最推荐强化的装备槽位（优先龙泉剑 0，其次任意可强化槽位）。</summary>
        public static int FindGuideForgeSlot(SaveData s)
        {
            if (CanForge(s, 0)) return 0;
            for (int i = 0; i < Equips.Length; i++) if (CanForge(s, i)) return i;
            return -1;
        }

        /// <summary>找到当前局外引导最推荐镶嵌的未镶嵌高品图腾 ID。</summary>
        public static int FindGuideTotemId(SaveData s)
        {
            TotemData best = null;
            foreach (var t in s.Totems)
            {
                if (IsTotemEquipped(s, t.Id)) continue;
                if (!HasFreeTotemSocket(s, t.Slot)) continue;
                if (best == null || t.Rarity > best.Rarity) best = t;
            }
            return best?.Id ?? 0;
        }

        static bool HasFreeTotemSocket(SaveData s, int slot)
        {
            int baseIdx = slot * TotemSocketsPerSlot;
            int cnt = TotemSocketCountForSlot(s, slot);
            for (int k = 0; k < cnt; k++)
                if (TotemSocketOpen(s, slot, k) && s.TotemEquipped[baseIdx + k] == 0) return true;
            return false;
        }

        // ---------------- 渐进式功能解锁 / 主城脱噪规则 ----------------

        /// <summary>是否处于核心新手强引导期（未完成局外四连升闭环且未通第 2 关）。</summary>
        public static bool InCoreGuide(SaveData s) => s.GuideStage < GuideLoopDone && s.Cleared < 2;

        /// <summary>是否开放底部第 5 页签「山寨」：通第 3 关或完成核心闭环且已过第 2 关后展示（3关前隐藏减少新手认知负担）。</summary>
        public static bool GuideShowFortTab(SaveData s) => s.Cleared >= 3 || (s.GuideStage >= GuideLoopDone && s.Cleared >= 2);

        /// <summary>是否展示主城出征页左右核心补给圆章（签到/福利/聚义宴/星级箱 + 任务/七日/冲刺）：完成局外核心闭环、通第 2 关，或通 1 关次日回流时亮出。</summary>
        public static bool GuideShowSideDocks(SaveData s) =>
            s.Cleared >= 2 || s.GuideStage >= GuideLoopDone || (s.Cleared >= 1 && s.Born > 0 && s.Day >= s.Born);

        /// <summary>是否展示次要社交/排行入口（游戏圈/排行榜）：通第 2 关后出现，首日早期零干扰。</summary>
        public static bool GuideShowSocialSides(SaveData s) => s.Cleared >= 2;

        /// <summary>v1.0.12 P0-3：首关通关即亮出离线巡村挂机入口，让新玩家第一时间看见持续产出的挂机宝箱。</summary>
        public static bool GuideShowPatrol(SaveData s) => s.Cleared >= 1;

        /// <summary>是否需要首登直入第 1 关导演战斗。</summary>
        public static bool ShouldAutoStartFirstBattle(SaveData s) =>
            s.Cleared == 0 && s.Battles == 0 && s.GuideStage == GuideNone && s.TutorialDone == 0;

        /// <summary>
        /// 检测当前是否满足某个中后期 L2 软引导触发条件，返回最高优先级的 Flag（0 表示无）。
        /// v1.0.8 错峰节流（消除通 L2 后 13~16 步软引导连环轰炸）：
        /// - 通第 2 关：仅开放日常/七日（GF_DailyUnlock）；
        /// - 通第 3 关：开放神兵强化与图腾镶嵌（GF_ForgeTotem）；
        /// - 通第 4 关起：依次错峰开放山寨/校场（GF_FortUnlock）、装备箱（GF_GearBox）、图腾合成（GF_TotemMerge）；
        /// 配合 GuideCtrl「单次战后最多 1 个软引导」硬闸门，确保每场战斗间隙清爽不打扰。
        /// </summary>
        public static int PendingSoftGuide(SaveData s)
        {
            if (InCoreGuide(s)) return 0;

            // 1) 通第 2 关：日常/七日/扫荡大开（第 2 关战后只推这一项，杜绝 L2→L3 断崖）
            if (s.Cleared >= 2 && !HasGuideFlag(s, GF_DailyUnlock))
                return GF_DailyUnlock;
            // 2) 首次有乡亲达 5 级：提示大招/奥义已进局内强化池（至少通 3 关后推，避免跟 L2 撞车）
            if (s.Cleared >= 3 && !HasGuideFlag(s, GF_UltUnlock))
            {
                foreach (var lv in s.HeroLv)
                    if (lv >= UltLv) return GF_UltUnlock;
            }
            // 3) 通第 3 关且仍有未强化的神兵或未镶嵌图腾：非阻挡轻引导去村长页体验
            if (s.Cleared >= 3 && !HasGuideFlag(s, GF_ForgeTotem) && (NeedsGuideForge(s) || NeedsGuideTotem(s)))
                return GF_ForgeTotem;
            // 4) 通第 4 关：山寨与校场演武开放（底栏页签仍在通 3 关可见，引导延至通 4 关错峰不撞车）
            if (s.Cleared >= 4 && !HasGuideFlag(s, GF_FortUnlock))
                return GF_FortUnlock;
            // 5) 通第 4 关起首次拿到神兵装备箱或背包首次有更强神兵
            if (s.Cleared >= 4 && (s.GearBoxes > 0 || HasAnyBetterEquip(s)) && !HasGuideFlag(s, GF_GearBox))
                return GF_GearBox;
            // 6) 通第 4 关起首次可图腾三合一合成
            if (s.Cleared >= 4 && CanMergeAnyTotem(s) && !HasGuideFlag(s, GF_TotemMerge))
                return GF_TotemMerge;
            // 7) 通第 6 关：水寨智取生辰纲开放
            if (s.Cleared >= 6 && !HasGuideFlag(s, GF_EscortUnlock))
                return GF_EscortUnlock;
            // 8) 通第 10 关：村口防线机关开放
            if (s.Cleared >= MechSlotUnlockCleared[0] && !HasGuideFlag(s, GF_DefenseUnlock))
                return GF_DefenseUnlock;
            // 9) 15/20 关首次可免费领武器幻化或华服法相
            if (!HasGuideFlag(s, GF_FreeSkin) && (HasFreeWeaponSkin(s) || HasFreeLordSkin(s)))
                return GF_FreeSkin;

            return 0;
        }

        public static bool HasFreeWeaponSkin(SaveData s)
        {
            for (int i = 1; i < WeaponSkinCount; i++) if (CanFreeUnlockWeaponSkin(s, i)) return true;
            return false;
        }

        public static bool HasFreeLordSkin(SaveData s)
        {
            for (int i = 1; i < LordSkinCount; i++) if (CanFreeUnlockLordSkin(s, i)) return true;
            return false;
        }

        /// <summary>返回指定关卡第一个可领取星级宝箱的索引（0/1/2），无则 -1。</summary>
        public static int FirstClaimableChest(SaveData s, int levelNo)
        {
            for (int k = 0; k < 3; k++)
                if (CanOpenLevelChest(s, levelNo, k)) return k;
            return -1;
        }

        /// <summary>检测关卡闭区间 [fromLevel, toLevel] 内是否存在任意可领取星级宝箱。</summary>
        public static bool HasClaimableChestInRange(SaveData s, int fromLevel, int toLevel)
        {
            if (toLevel < fromLevel) return false;
            int lo = Math.Max(1, fromLevel);
            int hi = Math.Min(Defs.LevelCount, Math.Min(s.Cleared, toLevel));
            for (int lv = lo; lv <= hi; lv++)
                if (FirstClaimableChest(s, lv) >= 0) return true;
            return false;
        }

        // ---------------- 战败智能「变强诊断器」 ----------------

        /// <summary>
        /// 实时扫描玩家存档短板，按战力即时收益排出 Top N 条「立即可变强」诊断建议，
        /// 驱动战败界面直达卡 + 跳转后目标按钮光圈闪烁。
        /// </summary>
        public static List<UpgradeHint> DiagnoseUpgrades(SaveData s, int maxCount = 3)
        {
            var list = new List<UpgradeHint>();

            // P1: 有更强神兵装备可穿 或 有神兵装备箱未开
            if (s.GearBoxes > 0 || HasAnyBetterEquip(s))
            {
                list.Add(new UpgradeHint
                {
                    Id = "equip_gear",
                    Title = s.GearBoxes > 0 ? "开启装备箱" : "换上更强装备",
                    Sub = s.GearBoxes > 0 ? $"背包有 {s.GearBoxes} 只装备箱" : "穿戴无损继承强化",
                    Icon = "eq_weapon",
                    AccentHex = "E88A24",
                    Tab = 3,
                    SubTab = 1,
                    Anchor = "forge_sub_1",
                    Priority = 100
                });
            }

            // P2: 有更好神宠徽章可镶嵌 或 可三合一升品
            if (HasAnyBetterTotem(s) || CanMergeAnyTotem(s))
            {
                bool better = HasAnyBetterTotem(s);
                list.Add(new UpgradeHint
                {
                    Id = "totem_up",
                    Title = better ? "镶嵌神宠徽章" : "徽章三合一升品",
                    Sub = better ? "空孔/高品徽章待装配" : "合出高品强力词条",
                    Icon = "totem_tiger",
                    AccentHex = "9A5CE6",
                    Tab = 3,
                    SubTab = 0,
                    Anchor = better ? "forge_totem_best" : "forge_totem_merge",
                    Priority = 92
                });
            }

            // P3: 上阵乡亲可升级（如果正好差1级到5级开大招，优先级最高！）
            HeroId? bestHero = null;
            int bestHeroScore = -1;
            foreach (var h in Lineup(s))
            {
                if (!CanLevel(s, h)) continue;
                int lv = s.HeroLv[(int)h];
                int score = lv == UltLv - 1 ? 120 : lv == PassiveLv - 1 ? 105 : 85 + Defs.Hero(h).Rarity * 3;
                if (score > bestHeroScore) { bestHeroScore = score; bestHero = h; }
            }
            if (!bestHero.HasValue)
            {
                for (int i = 0; i < Defs.HeroCount; i++)
                    if (CanLevel(s, (HeroId)i)) { bestHero = (HeroId)i; bestHeroScore = 65; break; }
            }
            if (bestHero.HasValue)
            {
                var hd = Defs.Hero(bestHero.Value);
                int lv = s.HeroLv[(int)bestHero.Value];
                string sub = lv == UltLv - 1
                    ? $"{hd.Name}升5级解锁{(hd.HasUlt ? "大招" : "奥义")}！"
                    : $"{hd.Name} Lv.{lv}→{lv + 1} · 全村暴伤+1%";
                list.Add(new UpgradeHint
                {
                    Id = "hero_up",
                    Title = "升级上阵乡亲",
                    Sub = sub,
                    Icon = hd.Art,
                    AccentHex = "36B864",
                    Tab = 1,
                    Hero = bestHero.Value,
                    Anchor = "hero_card_" + bestHero.Value,
                    Priority = bestHeroScore
                });
            }

            // P4: 手里有大喇叭券或破译扳手未用
            if (s.Tokens >= 1 || s.Hammers >= 1)
            {
                bool tok = s.Tokens >= 1;
                list.Add(new UpgradeHint
                {
                    Id = "recruit_go",
                    Title = tok ? "敲锣摇新乡亲" : "神宠徽章寻宝",
                    Sub = tok ? $"持有 {s.Tokens} 枚大喇叭券" : $"持有 {s.Hammers} 把破译扳手",
                    Icon = tok ? "ic_token" : "ic_hammer",
                    AccentHex = "2B88C4",
                    Tab = 0,
                    SubTab = tok ? 0 : 1,
                    Anchor = tok ? "shop_recruit_1" : "shop_totem_1",
                    Priority = tok ? (s.Tokens >= 10 ? 96 : 82) : 76
                });
            }

            // P5: 村长装备强化 / 手册研读 / 免费换装
            int forgeSlot = FindGuideForgeSlot(s);
            if (forgeSlot >= 0 || CanPage(s) || CanTome(s))
            {
                bool isForge = forgeSlot >= 0;
                list.Add(new UpgradeHint
                {
                    Id = "lord_forge",
                    Title = isForge ? "强化村长装备" : "研读守村手册",
                    Sub = isForge ? $"{Equips[forgeSlot].Name}可立刻强化" : "提升村长声波与全村攻击",
                    Icon = isForge ? Equips[forgeSlot].Icon : "eq_weapon",
                    AccentHex = "D89216",
                    Tab = 3,
                    Anchor = isForge ? "forge_quick_btn" : "lord_badge_weapon",
                    Priority = 78
                });
            }

            // P6: 免费皮肤 / 村口机关红点
            if (HasFreeWeaponSkin(s) || HasFreeLordSkin(s) || HasCastleDefenseRedDot(s))
            {
                bool skin = HasFreeWeaponSkin(s) || HasFreeLordSkin(s);
                list.Add(new UpgradeHint
                {
                    Id = "lord_v2",
                    Title = skin ? "免费领喇叭/新衣" : "升级村口防线",
                    Sub = skin ? "永久叠全村攻血+专属大招" : "解锁强力村口机关助战",
                    Icon = skin ? "ic_crown" : "ic_flag",
                    AccentHex = "D9483B",
                    Tab = 3,
                    Anchor = HasFreeLordSkin(s) ? "lord_badge_skin" : HasFreeWeaponSkin(s) ? "lord_badge_weapon" : "lord_badge_defense",
                    Priority = 88
                });
            }

            // P7: 兜底补给（免费扫荡 / 关卡宝箱 / 游历）
            if (list.Count < maxCount)
            {
                bool hasSweep = s.Cleared >= 1 && SweepLeft(s) > 0;
                list.Add(new UpgradeHint
                {
                    Id = "supply_farm",
                    Title = hasSweep ? "免费扫荡赚金币" : "领村委补给",
                    Sub = hasSweep ? $"今日剩 {SweepLeft(s)} 次免费扫荡" : "巡村/任务/宝箱一键领料",
                    Icon = "ic_sweep",
                    AccentHex = "2EB8A6",
                    Tab = 2,
                    Anchor = hasSweep ? "home_patrol" : "home_chests",
                    Priority = 40
                });
            }

            list.Sort((a, b) => b.Priority.CompareTo(a.Priority));
            if (list.Count > maxCount) list.RemoveRange(maxCount, list.Count - maxCount);
            return list;
        }
    }
}
