using System;
using System.Collections.Generic;

namespace Liangshan.Sim
{
    [Serializable]
    public sealed class TotemData
    {
        public int Id;
        public int Beast;
        public int Slot;
        /// <summary>1 稀有(蓝) 2 史诗(紫) 3 传说(金) 4 绝世(橙红)。</summary>
        public int Rarity;
        public int Kind;
        public bool Locked;
    }

    /// <summary>
    /// 局外「神宠徽章」与「天罡战氅」养成体系（对标《永远的蔚蓝星球》主公系统）：
    /// 六大装备部位各设 4 个图腾孔（共 24 孔），支持镶嵌、三合一升品合成、改装芯片重洗词条；
    /// 商城支持「心愿单 UP 招募」与「破译扳手抽图腾」。
    /// </summary>
    public static partial class Meta
    {
        public const int TotemSocketsPerSlot = 5;
        public const int TotemTotalSockets = 6 * TotemSocketsPerSlot;
        public static readonly int[] TotemSocketUnlockCleared = { 0, 3, 8, 15 };

        public static readonly string[] BeastNames = { "中华大黄徽章", "铁掌藏獒徽章", "追风猎犬徽章", "战斗公鸡徽章", "镇塘金龟徽章", "村霸大鹅徽章" };
        public static readonly string[] BeastIcons = { "totem_tiger", "totem_bear", "totem_wolf", "totem_hawk", "totem_turtle", "totem_qilin" };
        public static readonly string[] TotemRarityNames = { "普通", "稀有", "史诗", "传说", "绝世" };
        public static readonly int[] TotemBaseAtk = { 0, 2, 5, 11, 22 };

        public const int TotemBaseKindCount = 8 + Defs.RoleCount; // 0..13 常规图腾
        public const int TotemKindLordCast = TotemBaseKindCount;      // 14 【声波共振】每次挥剑叠全村终伤
        public const int TotemKindPerkStack = TotemBaseKindCount + 1; // 15 【兵法积势】每选1张卡叠全村伤
        public const int TotemKindSummon2Star = TotemBaseKindCount + 2; // 16 【星宿降临】召唤直接2星概率
        public const int TotemKindFlyArmor = TotemBaseKindCount + 3;  // 17 【伏空破甲】对飞行/重甲伤害
        public const int TotemKindCount = TotemBaseKindCount + 4;     // 共 18 种
        public const int TotemStartCoinsCap = 240;

        public static bool IsRareMechTotem(int kind) => kind >= TotemBaseKindCount && kind < TotemKindCount;

        static readonly float[][] TotemVals =
        {
            new[] { 0.04f, 0.07f, 0.11f, 0.16f }, // 0 全村伤害
            new[] { 0.10f, 0.18f, 0.28f, 0.42f }, // 1 全村集合剑气伤害
            new[] { 0.08f, 0.14f, 0.22f, 0.32f }, // 2 对前3波外星军伤害
            new[] { 0.10f, 0.18f, 0.28f, 0.40f }, // 3 对减速/眩晕外星军伤害
            new[] { 0.08f, 0.15f, 0.24f, 0.36f }, // 4 对精英与首领伤害
            new[] { 15f,   25f,   40f,   60f   }, // 5 开局初始能量币（多枚封顶 +240）
            new[] { 0.02f, 0.035f,0.055f,0.08f }, // 6 全村暴击率
            new[] { 0.02f, 0.04f, 0.06f, 0.09f }, // 7 寨墙受到伤害减免
            new[] { 0.06f, 0.11f, 0.18f, 0.26f }, // 8..13 职业伤害
            new[] { 0.02f, 0.035f,0.06f, 0.095f}, // 14 【声波共振】每次喊话全村终伤
            new[] { 0.008f,0.012f,0.020f,0.032f}, // 15 【兵法积势】每选1张卡全村伤
            new[] { 0.03f, 0.05f, 0.09f, 0.14f }, // 16 【星宿降临】召唤直接2星概率
            new[] { 0.08f, 0.14f, 0.22f, 0.34f }, // 17 【伏空破甲】对飞行与重甲伤害
        };

        public static float TotemVal(int kind, int rarity)
        {
            int r = Math.Max(1, Math.Min(4, rarity)) - 1;
            int row = kind < 8 ? kind : kind < TotemBaseKindCount ? 8 : Math.Min(TotemVals.Length - 1, 9 + (kind - TotemBaseKindCount));
            return TotemVals[row][r];
        }

        public static string TotemFullName(TotemData t) =>
            $"{BeastNames[t.Beast % BeastNames.Length]}·{Equips[t.Slot % Equips.Length].Name}";

        public static string TotemIcon(TotemData t) => BeastIcons[t.Beast % BeastIcons.Length];

        public static int TotemAtk(TotemData t) => TotemBaseAtk[Math.Max(1, Math.Min(4, t.Rarity))];

        public static string TotemEffectText(TotemData t, bool richGreen = false)
        {
            float v = TotemVal(t.Kind, t.Rarity);
            string num = t.Kind == 5 ? $"+{v:0}" : $"+{v * 100:0.#}%";
            if (richGreen) num = IsRareMechTotem(t.Kind) ? $"<color=#C96A04>{num}</color>" : $"<color=#1E9438>{num}</color>";
            switch (t.Kind)
            {
                case 0: return $"乡亲最终伤害 {num}";
                case 1: return $"村长「{Defs.LordSkillName}」伤害 {num}";
                case 2: return $"对前三波出现的外星军伤害 {num}";
                case 3: return $"对减速、眩晕状态外星军伤害 {num}";
                case 4: return $"对精英与首领外星军伤害 {num}";
                case 5: return $"开局初始能量币 {num}";
                case 6: return $"全村暴击率 {num}";
                case 7: return $"防线受到的伤害减免 {num}";
                case TotemKindLordCast: return $"【声波共振】每次喊话全村终伤 {num}（上限4层）";
                case TotemKindPerkStack: return $"【越战越勇】局内每选1张卡全村伤 {num}";
                case TotemKindSummon2Star: return $"【天降强援】摇出乡亲 {num} 概率直接2星";
                case TotemKindFlyArmor: return $"【防空破甲】对飞碟与重甲外星军伤害 {num}";
                default: return $"{Defs.RoleName((Role)(t.Kind - 8))}职业伤害 {num}";
            }
        }

        public static bool TotemSocketOpen(SaveData s, int socket) =>
            socket >= 0 && socket < TotemSocketUnlockCleared.Length && s.Cleared >= TotemSocketUnlockCleared[socket];

        /// <summary>按具体部位判断图腾孔是否开放：前 4 孔按关卡进度解锁，第 5 孔由青玉佩/盘龙角「多宝孔」神兵特效开启。</summary>
        public static bool TotemSocketOpen(SaveData s, int slot, int socket)
        {
            if (socket < 0 || socket >= TotemSocketsPerSlot) return false;
            if (socket < TotemSocketUnlockCleared.Length) return s.Cleared >= TotemSocketUnlockCleared[socket];
            return HasExtraTotemSocket(s, slot);
        }

        public static int TotemSocketCountForSlot(SaveData s, int slot) =>
            HasExtraTotemSocket(s, slot) ? 5 : 4;

        public static TotemData FindTotem(SaveData s, int id)
        {
            if (id <= 0 || s.Totems == null) return null;
            for (int i = 0; i < s.Totems.Count; i++)
                if (s.Totems[i].Id == id) return s.Totems[i];
            return null;
        }

        /// <summary>这枚未镶嵌的图腾镶上后，该部位兽魂总攻击会变高：有空孔直接加攻，孔满则必须高于当前最弱的一枚。</summary>
        public static bool TotemStrengthensEquip(SaveData s, TotemData t)
        {
            if (t == null || IsTotemEquipped(s, t.Id) || s.TotemEquipped == null) return false;
            if (t.Slot < 0 || t.Slot >= Equips.Length) return false;
            int atk = TotemAtk(t);
            int weakest = int.MaxValue;
            bool empty = false, anyOpen = false;
            int b = t.Slot * TotemSocketsPerSlot;
            for (int k = 0; k < TotemSocketsPerSlot; k++)
            {
                if (!TotemSocketOpen(s, t.Slot, k)) continue;
                anyOpen = true;
                int id = b + k < s.TotemEquipped.Length ? s.TotemEquipped[b + k] : 0;
                if (id <= 0) { empty = true; continue; }
                var on = FindTotem(s, id);
                int a = on != null ? TotemAtk(on) : 0;
                if (a < weakest) weakest = a;
            }
            if (!anyOpen) return false;
            return empty || atk > weakest;
        }

        public static bool HasAnyBetterTotem(SaveData s)
        {
            if (s?.Totems == null) return false;
            for (int i = 0; i < s.Totems.Count; i++)
                if (TotemStrengthensEquip(s, s.Totems[i])) return true;
            return false;
        }

        public static bool IsTotemEquipped(SaveData s, int id)
        {
            if (id <= 0 || s.TotemEquipped == null) return false;
            for (int i = 0; i < s.TotemEquipped.Length; i++)
                if (s.TotemEquipped[i] == id) return true;
            return false;
        }

        public static int EquippedSocketOf(SaveData s, int id)
        {
            if (id <= 0 || s.TotemEquipped == null) return -1;
            for (int i = 0; i < s.TotemEquipped.Length; i++)
                if (s.TotemEquipped[i] == id) return i;
            return -1;
        }

        static int RollTotemKind(int rarity, Rng rng, int exclude = -1)
        {
            // 史诗(2)及以上品质有概率出 4 类高追逐机制图腾；稀有(1)只出常规词条
            int pool = rarity >= 2 ? TotemKindCount : TotemBaseKindCount;
            if (exclude >= 0 && exclude < pool)
            {
                int next = rng.Int(pool - 1);
                return next >= exclude ? next + 1 : next;
            }
            return rng.Int(pool);
        }

        public static TotemData RollTotem(SaveData s, int rarity, Rng rng, int fixedSlot = -1)
        {
            if (s.NextTotemId < 1) s.NextTotemId = 1;
            int slot = fixedSlot >= 0 ? fixedSlot : rng.Int(Equips.Length);
            int rar = Math.Max(1, Math.Min(4, rarity));
            var t = new TotemData
            {
                Id = s.NextTotemId++,
                Beast = rng.Int(BeastNames.Length),
                Slot = slot,
                Rarity = rar,
                Kind = RollTotemKind(rar, rng),
            };
            s.Totems.Add(t);
            return t;
        }

        /// <summary>镶嵌图腾到对应部位的第一个空槽（满槽时替换第 0 槽）；若已镶嵌则卸下。</summary>
        public static bool ToggleInlayTotem(SaveData s, int totemId)
        {
            var t = FindTotem(s, totemId);
            if (t == null) return false;
            int cur = EquippedSocketOf(s, totemId);
            if (cur >= 0)
            {
                s.TotemEquipped[cur] = 0;
                SaveCurrentEquipPreset(s);
                return true;
            }
            int baseIdx = t.Slot * TotemSocketsPerSlot;
            int target = -1;
            for (int k = 0; k < TotemSocketsPerSlot; k++)
            {
                if (!TotemSocketOpen(s, t.Slot, k)) continue;
                if (s.TotemEquipped[baseIdx + k] == 0) { target = baseIdx + k; break; }
            }
            if (target < 0) target = baseIdx;
            s.TotemEquipped[target] = t.Id;
            SaveCurrentEquipPreset(s);
            return true;
        }

        public const int TotemRefineLuckMax = 15;

        public static int RefineStoneCost(int rarity) => rarity <= 2 ? 1 : rarity == 3 ? 2 : 3;

        /// <summary>洗炼史诗及以上品质图腾，重随一条不同的词条。</summary>
        public static bool CanRefineTotem(SaveData s, TotemData t) =>
            t != null && t.Rarity >= 2 && !t.Locked && s.RefineStones >= RefineStoneCost(t.Rarity);

        /// <summary>直接洗炼（兼容旧接口并同步累计吉运值）。</summary>
        public static bool RefineTotem(SaveData s, int totemId, Rng rng)
        {
            int nextKind = RollRefineCandidate(s, totemId, rng);
            if (nextKind < 0) return false;
            return ApplyRefineCandidate(s, totemId, nextKind);
        }

        /// <summary>v1.1.0 洗炼防坑核心：先扣石并摇出候选新词条，不直接覆盖原词条，供玩家「保留原词条 vs 采用新词条」二选一，同时累计吉运保底值。</summary>
        public static int RollRefineCandidate(SaveData s, int totemId, Rng rng)
        {
            var t = FindTotem(s, totemId);
            if (!CanRefineTotem(s, t)) return -1;
            s.RefineStones -= RefineStoneCost(t.Rarity);
            if (s.TotemRefineLuck < TotemRefineLuckMax) s.TotemRefineLuck++;
            return RollTotemKind(t.Rarity, rng, t.Kind);
        }

        public static bool ApplyRefineCandidate(SaveData s, int totemId, int newKind)
        {
            var t = FindTotem(s, totemId);
            if (t == null || t.Locked || newKind < 0 || newKind >= TotemKindCount) return false;
            t.Kind = newKind;
            return true;
        }

        public static bool CanClaimRefineLuckPick(SaveData s, TotemData t) =>
            s != null && t != null && t.Rarity >= 2 && !t.Locked && s.TotemRefineLuck >= TotemRefineLuckMax;

        /// <summary>v1.1.0 吉运满 15 次免费自选任意合法图腾词条（绝世/传说含稀有机关词条），选完清零保底进度。</summary>
        public static bool ApplyRefineLuckPick(SaveData s, int totemId, int chosenKind)
        {
            var t = FindTotem(s, totemId);
            if (!CanClaimRefineLuckPick(s, t)) return false;
            int maxKind = t.Rarity >= 3 ? TotemKindCount : TotemBaseKindCount;
            if (chosenKind < 0 || chosenKind >= maxKind) return false;
            s.TotemRefineLuck = 0;
            t.Kind = chosenKind;
            return true;
        }

        /// <summary>一键合成：每 3 个同品质、未镶嵌、未上锁的图腾（最高传说合绝世）合成为 1 个高一阶图腾。</summary>
        public static List<TotemData> MergeAllTotems(SaveData s, Rng rng)
        {
            var created = new List<TotemData>();
            for (int r = 1; r <= 3; r++)
            {
                while (true)
                {
                    var free = new List<TotemData>();
                    foreach (var t in s.Totems)
                        if (t.Rarity == r && !t.Locked && !IsTotemEquipped(s, t.Id)) free.Add(t);
                    if (free.Count < 3) break;
                    for (int i = 0; i < 3; i++) s.Totems.Remove(free[i]);
                    created.Add(RollTotem(s, r + 1, rng));
                }
            }
            return created;
        }

        public static bool CanMergeAnyTotem(SaveData s)
        {
            int[] cnt = new int[5];
            foreach (var t in s.Totems)
                if (t.Rarity >= 1 && t.Rarity <= 3 && !t.Locked && !IsTotemEquipped(s, t.Id))
                    if (++cnt[t.Rarity] >= 3) return true;
            return false;
        }

        // ---------------- 兽魂寻宝（图腾抽卡） ----------------

        public const int TotemPullIngot1 = 120, TotemPullIngot10 = 1080, TotemOrangePity = 30;

        public static List<TotemData> PullTotems(SaveData s, int n, Rng rng)
        {
            var list = new List<TotemData>();
            bool purple = false;
            for (int i = 0; i < n; i++)
            {
                s.TotemPity++;
                float r = rng.F();
                int rar = r < 0.02f ? 4 : r < 0.10f ? 3 : r < 0.42f ? 2 : 1;
                if (s.TotemPity >= TotemOrangePity && rar < 3) rar = 3;
                if (n >= 10 && i == n - 1 && !purple && rar < 2) rar = 2;
                if (rar >= 2) purple = true;
                if (rar >= 3) s.TotemPity = 0;
                list.Add(RollTotem(s, rar, rng));
            }
            return list;
        }

        // ---------------- 天罡战氅（村长披风） ----------------

        public const int CloakMax = 25;
        public static int CloakSilkCost(int lv) => lv < 8 ? 180 + 120 * lv : 180 + 120 * lv + (lv - 7) * (lv - 6) * 55;
        public static int CloakCopperCost(int lv) => 900 + 650 * lv + (lv >= 10 ? (lv - 9) * 900 : 0);
        public static float CloakWallBonus(int lv) => 0.03f * lv;
        public static float CloakDmgBonus(int lv) => 0.02f * lv;

        public static bool CanCloakUp(SaveData s) =>
            s.CloakLv < CloakMax && s.Silk >= CloakSilkCost(s.CloakLv) && s.Copper >= CloakCopperCost(s.CloakLv);

        public static bool UpgradeCloak(SaveData s)
        {
            if (!CanCloakUp(s)) return false;
            s.Silk -= CloakSilkCost(s.CloakLv);
            s.Copper -= CloakCopperCost(s.CloakLv);
            s.CloakLv++;
            return true;
        }

        /// <summary>v1.2.0 Sprint B3：「一键最优穿戴」—— 1 键自动穿戴 6 部位最高评分神兵并镶嵌最高品阶/机制优先神宠徽章。</summary>
        public static AutoEquipResult AutoEquipOptimal(SaveData s)
        {
            var res = new AutoEquipResult { PowerBefore = TeamPower(s), PowerAfter = TeamPower(s) };
            if (s == null) return res;
            if (s.TotemEquipped == null || s.TotemEquipped.Length < TotemTotalSockets)
                s.TotemEquipped = new int[TotemTotalSockets];

            // 1. 6 部位神兵一键换最优
            if (s.EquipBag != null && s.EquipBag.Count > 0)
            {
                for (int slot = 0; slot < Equips.Length; slot++)
                {
                    var cur = GetEquipped(s, slot);
                    int bestScore = EquipItemScore(cur);
                    EquipData best = null;
                    for (int i = 0; i < s.EquipBag.Count; i++)
                    {
                        var e = s.EquipBag[i];
                        if (e == null || e.Slot != slot) continue;
                        int sc = EquipItemScore(e);
                        if (sc > bestScore)
                        {
                            bestScore = sc;
                            best = e;
                        }
                    }
                    if (best != null && (cur == null || best.Id != cur.Id) && EquipItem(s, best.Id))
                        res.EquipChanges++;
                }
            }

            // 2. 6 部位开放图腾孔一键镶嵌最高品阶 + 稀有机制优先图腾（严格防重复槽位脏写、防同集合无谓重排）
            if (s.TotemEquipped != null)
            {
                var used = new HashSet<int>();
                for (int slot = 0; slot < Equips.Length; slot++)
                {
                    var cands = new List<TotemData>();
                    if (s.Totems != null)
                    {
                        for (int i = 0; i < s.Totems.Count; i++)
                        {
                            var t = s.Totems[i];
                            if (t != null && t.Slot == slot) cands.Add(t);
                        }
                    }
                    cands.Sort((a, b) =>
                    {
                        int c = b.Rarity.CompareTo(a.Rarity);
                        if (c != 0) return c;
                        c = (IsRareMechTotem(b.Kind) ? 1 : 0).CompareTo(IsRareMechTotem(a.Kind) ? 1 : 0);
                        if (c != 0) return c;
                        c = TotemAtk(b).CompareTo(TotemAtk(a));
                        if (c != 0) return c;
                        return a.Id.CompareTo(b.Id);
                    });

                    int baseIdx = slot * TotemSocketsPerSlot;
                    var desired = new int[TotemSocketsPerSlot];
                    var desiredSet = new HashSet<int>();
                    int pick = 0;
                    for (int k = 0; k < TotemSocketsPerSlot; k++)
                    {
                        if (!TotemSocketOpen(s, slot, k)) { desired[k] = 0; continue; }
                        int targetId = 0;
                        while (pick < cands.Count)
                        {
                            var cand = cands[pick++];
                            if (used.Add(cand.Id)) { targetId = cand.Id; break; }
                        }
                        desired[k] = targetId;
                        if (targetId > 0) desiredSet.Add(targetId);
                    }

                    // 校验当前已镶集合：若无重复/越界脏数据且集合已完全等价，则不触发无谓挪槽与假提示
                    var curSet = new HashSet<int>();
                    bool dirty = false;
                    for (int k = 0; k < TotemSocketsPerSlot; k++)
                    {
                        int curId = s.TotemEquipped[baseIdx + k];
                        if (curId <= 0) continue;
                        if (!TotemSocketOpen(s, slot, k) || FindTotem(s, curId) == null || !curSet.Add(curId))
                            dirty = true;
                    }
                    if (!dirty && curSet.SetEquals(desiredSet)) continue;

                    for (int k = 0; k < TotemSocketsPerSlot; k++)
                    {
                        if (s.TotemEquipped[baseIdx + k] != desired[k])
                        {
                            s.TotemEquipped[baseIdx + k] = desired[k];
                            res.TotemChanges++;
                        }
                    }
                }
                if (res.TotemChanges > 0) SaveCurrentEquipPreset(s);
            }

            res.PowerAfter = TeamPower(s);
            return res;
        }

        // ---------------- 汇总进战斗 Loadout ----------------

        static void ApplyTotemsAndCloak(SaveData s, Loadout lo)
        {
            if (s.TotemEquipped == null) return;
            int totemCoins = 0;
            for (int i = 0; i < s.TotemEquipped.Length; i++)
            {
                int id = s.TotemEquipped[i];
                if (id <= 0) continue;
                var t = FindTotem(s, id);
                if (t == null) continue;
                lo.Atk += TotemAtk(t);
                float v = TotemVal(t.Kind, t.Rarity);
                switch (t.Kind)
                {
                    case 0: lo.DmgMul += v; break;
                    case 1: lo.LordPct *= 1f + v; break;
                    case 2: lo.EarlyWaveDmg += v; break;
                    case 3: lo.ControlDmg += v; break;
                    case 4: lo.EliteDmg += v; lo.BossDmg += v; break;
                    case 5: totemCoins += (int)v; break;
                    case 6: lo.Crit += v; break;
                    case 7: lo.WallResist = Math.Min(0.65f, lo.WallResist + v); break;
                    case TotemKindLordCast: lo.LordCastDmgStack += v; break;
                    case TotemKindPerkStack: lo.PerkDmgStack += v; break;
                    case TotemKindSummon2Star: lo.Summon2StarChance = Math.Min(0.45f, lo.Summon2StarChance + v); break;
                    case TotemKindFlyArmor: lo.FlyDmg += v; lo.ArmorDmg += v; break;
                    default:
                        int role = t.Kind - 8;
                        if (role >= 0 && role < lo.RoleDmg.Length) lo.RoleDmg[role] += v;
                        break;
                }
            }
            lo.StartCoins += Math.Min(TotemStartCoinsCap, totemCoins);
        }
    }
}
