using System;
using System.Collections.Generic;

namespace Liangshan.Sim
{
    /// <summary>实体装备数据（对标《永远的蔚蓝星球》：品阶 10~100 级 × 六阶品质 × 词条与神兵特效）。</summary>
    [Serializable]
    public sealed class EquipData
    {
        public int Id;
        /// <summary>部位 0..5：龙泉剑、凤翅盔、明光铠、踏云靴、青玉佩、盘龙角。</summary>
        public int Slot;
        /// <summary>品阶 1..10（显示为 10级 ~ 100级）。</summary>
        public int Tier = 1;
        /// <summary>品质 0凡品(灰) 1精良(绿) 2稀有(蓝) 3史诗(紫) 4传说(金) 5绝世(红)。</summary>
        public int Quality;
        /// <summary>词条类型数组（长度由品质决定：灰/绿0，蓝1，紫2，金2，红3）。</summary>
        public int[] AffixKind = new int[0];
        /// <summary>词条强度档 0..3。</summary>
        public int[] AffixRank = new int[0];
        /// <summary>洗炼锁定位（bit 0..2）。</summary>
        public int LockBits;
        /// <summary>保护锁：防止被一键分解。</summary>
        public bool Locked;
        /// <summary>是否已进行过「天火淬炼」直升一品（每件终身限 1 次）。</summary>
        public bool Tempered;
    }

    /// <summary>神匠三选一洗炼的候选词条组。</summary>
    public sealed class EquipWashOption
    {
        public int[] Kinds;
        public int[] Ranks;
        public bool HasSpecial;
        public bool HasT0;
    }

    /// <summary>
    /// 村长实体装备系统：
    /// 1) 槽位强化(EquipLv[6]) 100% 换装继承；
    /// 2) 实体背包(EquipBag) + 品阶(10~100级) + 六阶品质(灰/绿/蓝/紫/金/红，不做升品零沉没成本)；
    /// 3) 一键分解产出独立「炼器石(Cur.ForgeStone)」+ 少量精铁，供紫装及以上洗炼与锁条；
    /// 4) 神兵特效：多宝孔(青玉佩/盘龙角额外+1图腾孔)、开局加币(初始金币)、全村齐心、守村征战、防线铁壁；
    /// 5) 3 套配装预设（同步切换装备与神宠徽章）；
    /// 6) 5 项 IAA 创新：天火淬炼、烈火双倍熔炼、神匠三选一洗炼、汤隆定向打铁、卡关神兵试穿。
    /// </summary>
    public static partial class Meta
    {
        public const int EquipBagCap = 120;
        public const int EquipPresetCount = 6;
        public const int EquipMaxTier = 20;
        public const int EquipMaxQuality = 5;

        // IAA 装备创新每日上限
        public const int AdTemperMax = 2;
        public const int AdMeltDoubleMax = 3;
        public const int AdSmithWashMax = 3;
        public const int AdSmithCraftMax = 2;
        public const int AdGearTrialMax = 2;

        // 六阶装备品质名称与倍率（0凡品灰 1精良绿 2稀有蓝 3史诗紫 4传说金 5绝世红）
        public static readonly string[] EquipQualityNames = { "凡品", "精良", "稀有", "史诗", "传说", "绝世" };
        public static readonly float[] EquipQualityMul = { 1.00f, 1.08f, 1.15f, 1.30f, 1.50f, 1.72f };

        // 1..20 阶等效本体等级（用于槽位 65% + 装备本体 35% 的数值守恒拆分，严丝合缝贴合 1~200 关 ExpectedEquip）
        static readonly int[] EquipTierEquivLv =
        {
            0, 6, 12, 18, 24, 30, 35, 41, 46, 52, 58,
            64, 70, 76, 82, 88, 94, 100, 106, 112, 118
        };

        // 词条类型常量：0..9 普通词条，10..14 神兵特效词条
        public const int AffixAtkPct = 0;
        public const int AffixCrit = 1;
        public const int AffixCritDmg = 2;
        public const int AffixWallHp = 3;
        public const int AffixEliteCoin = 4;
        public const int AffixUltCd = 5;
        public const int AffixSlotLv = 6;
        public const int AffixBossDmg = 7;
        public const int AffixSpeed = 8;
        public const int AffixRoleDmg = 9;
        public const int AffixExtraTotem = 10;  // T0 多宝孔（仅青玉佩4 / 盘龙角5）
        public const int AffixStartCoins = 11;  // T0 开局加币（全部位）
        public const int AffixFourRoles = 12;   // T1 全村齐心（全部位）
        public const int AffixMainDmg = 13;     // T1 守村征战（明光铠2 / 踏云靴3 / 盘龙角5）
        public const int AffixWallShield = 14;  // T1 防线铁壁（凤翅盔1 / 明光铠2）
        public const int EquipAffixNormalCount = 10;
        public const int EquipAffixTotalCount = 15;

        static readonly float[][] EquipAffixVals =
        {
            new[] { 0.02f,  0.035f, 0.05f,  0.065f }, // 0 攻击力%
            new[] { 0.01f,  0.016f, 0.022f, 0.03f  }, // 1 暴击率
            new[] { 0.06f,  0.10f,  0.14f,  0.18f  }, // 2 暴击伤害
            new[] { 0.04f,  0.065f, 0.09f,  0.12f  }, // 3 防线生命
            new[] { 0.08f,  0.13f,  0.18f,  0.24f  }, // 4 击杀精英金币
            new[] { 0.025f, 0.045f, 0.065f, 0.09f  }, // 5 全村集合冷却缩减
            new[] { 1f,     2f,     3f,     4f     }, // 6 强身（对应部位强化+N）
            new[] { 0.04f,  0.065f, 0.09f,  0.12f  }, // 7 对首领伤害
            new[] { 0.015f, 0.025f, 0.035f, 0.045f }, // 8 全体攻速
            new[] { 0.04f,  0.065f, 0.09f,  0.12f  }, // 9 本部位对应职业伤害
            new[] { 1f,     1f,     1f,     1f     }, // 10 【多宝孔】本部位图腾孔+1
            new[] { 15f,    22f,    30f,    40f    }, // 11 【开局加币】开局能量币+N
            new[] { 0.06f,  0.09f,  0.12f,  0.15f  }, // 12 【全村齐心】上阵4职业全村增伤
            new[] { 0.08f,  0.12f,  0.15f,  0.18f  }, // 13 【守村征战】主线关卡增伤
            new[] { 0.08f,  0.12f,  0.15f,  0.18f  }, // 14 【防线铁壁】开局防线护盾
        };

        public static bool IsSpecialAffix(int kind) => kind >= AffixExtraTotem && kind < EquipAffixTotalCount;
        public static bool IsT0Affix(int kind) => kind == AffixExtraTotem || kind == AffixStartCoins;

        public static int EquipAffixSlots(int quality) =>
            quality >= 5 ? 3 : quality >= 3 ? 2 : quality == 2 ? 1 : 0;

        public static int EquipTierOfStage(int stage) =>
            Math.Max(1, Math.Min(EquipMaxTier, (Math.Max(1, stage) - 1) / 10 + 1));

        public static int EquipLevelOfTier(int tier) => Math.Max(1, Math.Min(EquipMaxTier, tier)) * 10;

        public static float EquipAffixVal(int kind, int rank)
        {
            if (kind < 0 || kind >= EquipAffixVals.Length) return 0f;
            int r = Math.Max(0, Math.Min(3, rank));
            return EquipAffixVals[kind][r];
        }

        public static string EquipAffixName(int kind, int slot)
        {
            switch (kind)
            {
                case AffixAtkPct: return "工具锋利";
                case AffixCrit: return "精准暴击";
                case AffixCritDmg: return "雷霆暴伤";
                case AffixWallHp: return "固若金汤";
                case AffixEliteCoin: return "击杀加币";
                case AffixUltCd: return "全村加速";
                case AffixSlotLv: return "强身锻体";
                case AffixBossDmg: return "擒贼擒王";
                case AffixSpeed: return "连珠快手";
                case AffixRoleDmg: return Defs.RoleName(Equips[slot % Equips.Length].Role) + "精研";
                case AffixExtraTotem: return "多宝孔";
                case AffixStartCoins: return "开局加币";
                case AffixFourRoles: return "全村齐心";
                case AffixMainDmg: return "守村征战";
                case AffixWallShield: return "防线铁壁";
                default: return "附加";
            }
        }

        public static string EquipAffixText(int kind, int rank, int slot, bool rich = false)
        {
            float v = EquipAffixVal(kind, rank);
            string val;
            switch (kind)
            {
                case AffixExtraTotem: val = "+1"; break;
                case AffixStartCoins:
                case AffixSlotLv: val = $"+{v:0}"; break;
                case AffixUltCd: val = $"-{v * 100:0.#}%"; break;
                default: val = $"+{v * 100:0.#}%"; break;
            }
            if (rich) val = IsT0Affix(kind) ? $"<color=#C96A04>{val}</color>" : IsSpecialAffix(kind) ? $"<color=#8A38C4>{val}</color>" : $"<color=#1E8A38>{val}</color>";
            switch (kind)
            {
                case AffixAtkPct: return $"全村攻击力 {val}";
                case AffixCrit: return $"全村暴击率 {val}";
                case AffixCritDmg: return $"全村暴击伤害 {val}";
                case AffixWallHp: return $"防线生命上限 {val}";
                case AffixEliteCoin: return $"击杀精英加币 {val}";
                case AffixUltCd: return $"全村集合冷却 {val}";
                case AffixSlotLv: return $"本部位强化等级 {val}";
                case AffixBossDmg: return $"对首领伤害 {val}";
                case AffixSpeed: return $"全村攻击速度 {val}";
                case AffixRoleDmg: return $"{Defs.RoleName(Equips[slot % Equips.Length].Role)}伤害 {val}";
                case AffixExtraTotem: return $"【多宝孔】本部位神宠徽章孔 {val}";
                case AffixStartCoins: return $"【开局加币】开局初始能量币 {val}";
                case AffixFourRoles: return $"【全村齐心】上阵4职业全村增伤 {val}";
                case AffixMainDmg: return $"【守村征战】主线关卡增伤 {val}";
                case AffixWallShield: return $"【防线铁壁】开局获得防线护盾 {val}";
                default: return val;
            }
        }

        public static bool EquipHasAffix(EquipData eq, int kind)
        {
            if (eq == null || eq.AffixKind == null) return false;
            for (int i = 0; i < eq.AffixKind.Length; i++)
                if (eq.AffixKind[i] == kind) return true;
            return false;
        }

        public static bool EquipHasSpecial(EquipData eq)
        {
            if (eq == null || eq.AffixKind == null) return false;
            for (int i = 0; i < eq.AffixKind.Length; i++)
                if (IsSpecialAffix(eq.AffixKind[i])) return true;
            return false;
        }

        public static bool EquipHasT0(EquipData eq)
        {
            if (eq == null || eq.AffixKind == null) return false;
            for (int i = 0; i < eq.AffixKind.Length; i++)
                if (IsT0Affix(eq.AffixKind[i])) return true;
            return false;
        }

        public static int EquipSlotLvBonus(EquipData eq)
        {
            if (eq == null || eq.AffixKind == null) return 0;
            int sum = 0;
            for (int i = 0; i < eq.AffixKind.Length; i++)
                if (eq.AffixKind[i] == AffixSlotLv) sum += (int)EquipAffixVal(AffixSlotLv, eq.AffixRank[i]);
            return sum;
        }

        public static bool HasExtraTotemSocket(SaveData s, int slot)
        {
            if (slot != 4 && slot != 5) return false;
            return EquipHasAffix(GetEquipped(s, slot), AffixExtraTotem);
        }

        // ---------------- 实体查找、迁移与同步 ----------------

        public static EquipData FindEquip(SaveData s, int id)
        {
            if (id <= 0 || s.EquipBag == null) return null;
            for (int i = 0; i < s.EquipBag.Count; i++)
                if (s.EquipBag[i].Id == id) return s.EquipBag[i];
            return null;
        }

        public static EquipData GetEquipped(SaveData s, int slot)
        {
            if (slot < 0 || slot >= Equips.Length || s.EquipEquipped == null || slot >= s.EquipEquipped.Length) return null;
            return FindEquip(s, s.EquipEquipped[slot]);
        }

        public static bool IsEquipEquipped(SaveData s, int id)
        {
            if (id <= 0 || s.EquipEquipped == null) return false;
            for (int i = 0; i < s.EquipEquipped.Length; i++)
                if (s.EquipEquipped[i] == id) return true;
            return false;
        }

        /// <summary>老存档品质(0..3)映射到新六阶品质(0灰/2蓝/3紫/4金)。</summary>
        public static int MigrateOldEquipQ(int oldQ) => oldQ <= 0 ? 0 : Math.Min(4, oldQ + 1);

        /// <summary>新六阶品质(0..5)映射回旧品质(0..3)，用于兼容旧接口与统计。</summary>
        public static int LegacyEquipQ(int newQ) => newQ <= 1 ? 0 : Math.Min(3, newQ - 1);

        /// <summary>同步兼容字段 EquipQ[6] 为当前穿戴装备品质（便于旧读点平滑过渡）。</summary>
        public static void SyncLegacyEquipQ(SaveData s)
        {
            if (s.EquipQ == null || s.EquipQ.Length != Equips.Length) s.EquipQ = new int[Equips.Length];
            for (int i = 0; i < Equips.Length; i++)
            {
                var eq = GetEquipped(s, i);
                s.EquipQ[i] = eq != null ? LegacyEquipQ(eq.Quality) : 0;
            }
        }

        /// <summary>把老存档或新开档初始化为 6 件实穿装备、3 套配装预设与 6×5 图腾槽。</summary>
        public static void NormalizeEquips(SaveData s)
        {
            if (s.EquipBag == null) s.EquipBag = new List<EquipData>();
            s.EquipEquipped = Fit(s.EquipEquipped, Equips.Length);
            if (s.NextEquipId < 1)
            {
                int mx = 0;
                for (int i = 0; i < s.EquipBag.Count; i++) if (s.EquipBag[i].Id > mx) mx = s.EquipBag[i].Id;
                s.NextEquipId = mx + 1;
            }
            // 确保每个部位都穿有一件实体装备（老存档按 Cleared 阶位 + 旧 EquipQ 无损迁移）
            int migTier = EquipTierOfStage(Math.Max(1, s.Cleared));
            var rng = new Rng(20261201 + s.Cleared * 97);
            for (int slot = 0; slot < Equips.Length; slot++)
            {
                var cur = FindEquip(s, s.EquipEquipped[slot]);
                if (cur != null && cur.Slot == slot) continue;
                int q = s.EquipQ != null && slot < s.EquipQ.Length ? MigrateOldEquipQ(s.EquipQ[slot]) : 0;
                var eq = CreateEquip(s, slot, migTier, q, rng, false);
                s.EquipEquipped[slot] = eq.Id;
            }
            // 修正词条数组长度
            for (int i = 0; i < s.EquipBag.Count; i++)
            {
                var e = s.EquipBag[i];
                e.Slot = Math.Max(0, Math.Min(Equips.Length - 1, e.Slot));
                e.Tier = Math.Max(1, Math.Min(EquipMaxTier, e.Tier));
                e.Quality = Math.Max(0, Math.Min(EquipMaxQuality, e.Quality));
                int need = EquipAffixSlots(e.Quality);
                if (e.AffixKind == null || e.AffixKind.Length != need || e.AffixRank == null || e.AffixRank.Length != need)
                {
                    e.AffixKind = Fit(e.AffixKind, need);
                    e.AffixRank = Fit(e.AffixRank, need);
                }
            }
            // 6 套配装预设（装备 + 图腾）：无损扩容保留老存档 3 套预设，并对历史 24 槽异构长度做整除对齐防错位
            s.EquipPreset = Math.Max(0, Math.Min(EquipPresetCount - 1, s.EquipPreset));
            if (s.EquipPresetGear == null || s.EquipPresetGear.Length != EquipPresetCount * Equips.Length)
            {
                var oldGear = s.EquipPresetGear;
                int oldP = oldGear != null && oldGear.Length % Equips.Length == 0 ? oldGear.Length / Equips.Length : 0;
                s.EquipPresetGear = new int[EquipPresetCount * Equips.Length];
                for (int p = 0; p < EquipPresetCount; p++)
                {
                    if (p < oldP) Array.Copy(oldGear, p * Equips.Length, s.EquipPresetGear, p * Equips.Length, Equips.Length);
                    else Array.Copy(s.EquipEquipped, 0, s.EquipPresetGear, p * Equips.Length, Equips.Length);
                }
            }
            if (s.EquipPresetTotem == null || s.EquipPresetTotem.Length != EquipPresetCount * TotemTotalSockets)
            {
                var oldTotem = s.EquipPresetTotem;
                int oldP = oldTotem != null && oldTotem.Length % TotemTotalSockets == 0 ? oldTotem.Length / TotemTotalSockets : 0;
                s.EquipPresetTotem = new int[EquipPresetCount * TotemTotalSockets];
                for (int p = 0; p < EquipPresetCount; p++)
                {
                    if (p < oldP) Array.Copy(oldTotem, p * TotemTotalSockets, s.EquipPresetTotem, p * TotemTotalSockets, TotemTotalSockets);
                    else if (s.TotemEquipped != null && s.TotemEquipped.Length == TotemTotalSockets)
                        Array.Copy(s.TotemEquipped, 0, s.EquipPresetTotem, p * TotemTotalSockets, TotemTotalSockets);
                }
            }
            SaveCurrentEquipPreset(s);
            SyncLegacyEquipQ(s);
        }

        // ---------------- 基础属性（70% 槽位强化 + 30% 装备本体，数值守恒） ----------------

        static float EquipSlotBase(int slot, int lv)
        {
            var d = Equips[slot];
            float v = 0f;
            for (int i = 1; i <= lv; i++) v += d.Per * (1f + 0.1f * Math.Min(10, (i - 1) / 10));
            return v;
        }

        /// <summary>按部位、槽位强化等级、装备品阶(1..10)、六阶品质(0..5)计算基础属性（65% 槽位 + 35% 装备本体，换高品装手感扎实）。</summary>
        public static float EquipValueByTier(int slot, int lv, int tier, int quality, int lvBonus = 0)
        {
            int effLv = Math.Max(0, lv + lvBonus);
            int t = Math.Max(1, Math.Min(EquipMaxTier, tier));
            int q = Math.Max(0, Math.Min(EquipMaxQuality, quality));
            int bodyLv = (effLv == 0 && t == 1 && q == 0) ? 0 : EquipTierEquivLv[t];
            float raw = EquipSlotBase(slot, effLv) * 0.65f + EquipSlotBase(slot, bodyLv) * 0.35f;
            return EquipCurve(slot, raw * EquipQualityMul[q]);
        }

        /// <summary>计算当前穿戴装备的部位基础属性（含槽位强化、装备品阶/品质与强身词条）。</summary>
        public static float EquipValueFor(SaveData s, int slot, int extraTier = 0)
        {
            var eq = GetEquipped(s, slot);
            int lv = s.EquipLv != null && slot < s.EquipLv.Length ? s.EquipLv[slot] : 0;
            if (eq == null) return EquipValue(slot, lv, s.EquipQ != null && slot < s.EquipQ.Length ? s.EquipQ[slot] : 0);
            int tier = Math.Min(EquipMaxTier, eq.Tier + extraTier);
            return EquipValueByTier(slot, lv, tier, eq.Quality, EquipSlotLvBonus(eq));
        }

        /// <summary>计算单件装备在当前槽位等级下的展示数值。</summary>
        public static float EquipItemValue(SaveData s, EquipData eq)
        {
            if (eq == null) return 0f;
            int lv = s.EquipLv != null && eq.Slot < s.EquipLv.Length ? s.EquipLv[eq.Slot] : 0;
            return EquipValueByTier(eq.Slot, lv, eq.Tier, eq.Quality, EquipSlotLvBonus(eq));
        }

        /// <summary>单件装备综合评分（用于背包排序、更强绿箭头提示与自动分解判定）。</summary>
        public static int EquipItemScore(EquipData eq)
        {
            if (eq == null) return 0;
            int s = eq.Tier * 120 + eq.Quality * 180;
            if (eq.AffixKind != null)
            {
                for (int i = 0; i < eq.AffixKind.Length; i++)
                {
                    int k = eq.AffixKind[i], r = i < eq.AffixRank.Length ? eq.AffixRank[i] : 0;
                    if (k == AffixExtraTotem) s += 500;
                    else if (k == AffixStartCoins) s += 320 + r * 40;
                    else if (IsSpecialAffix(k)) s += 190 + r * 30;
                    else s += 40 + r * 20;
                }
            }
            return s;
        }

        public static bool HasBetterEquipInBag(SaveData s, int slot)
        {
            var cur = GetEquipped(s, slot);
            int curScore = EquipItemScore(cur);
            if (s.EquipBag == null) return false;
            for (int i = 0; i < s.EquipBag.Count; i++)
            {
                var e = s.EquipBag[i];
                if (e.Slot == slot && e.Id != (cur?.Id ?? 0) && EquipItemScore(e) > curScore) return true;
            }
            return false;
        }

        public static bool HasAnyBetterEquip(SaveData s)
        {
            for (int i = 0; i < Equips.Length; i++) if (HasBetterEquipInBag(s, i)) return true;
            return false;
        }

        // ---------------- 装备生成与词条 Roll ----------------

        static List<int> SpecialPoolForSlot(int slot)
        {
            var pool = new List<int> { AffixStartCoins, AffixFourRoles };
            if (slot == 4 || slot == 5) pool.Add(AffixExtraTotem);
            if (slot == 2 || slot == 3 || slot == 5) pool.Add(AffixMainDmg);
            if (slot == 1 || slot == 2) pool.Add(AffixWallShield);
            return pool;
        }

        static int RollAffixRank(int quality, Rng rng)
        {
            float r = rng.F();
            if (quality >= 5) return r < 0.30f ? 3 : r < 0.75f ? 2 : 1;
            if (quality >= 4) return r < 0.16f ? 3 : r < 0.52f ? 2 : r < 0.85f ? 1 : 0;
            if (quality >= 3) return r < 0.06f ? 3 : r < 0.28f ? 2 : r < 0.68f ? 1 : 0;
            return r < 0.15f ? 1 : 0;
        }

        static void RollAffixes(int slot, int quality, int[] curKinds, int[] curRanks, int lockBits, Rng rng,
            out int[] outKinds, out int[] outRanks, bool guaranteeSpecial = false)
        {
            int n = EquipAffixSlots(quality);
            outKinds = new int[n];
            outRanks = new int[n];
            if (n == 0) return;

            int maxSpecial = quality >= 5 ? 2 : quality >= 4 ? 1 : 0;
            var used = new HashSet<int>();
            int specialCnt = 0;

            for (int i = 0; i < n; i++)
            {
                bool locked = curKinds != null && i < curKinds.Length && (lockBits & (1 << i)) != 0;
                if (locked)
                {
                    outKinds[i] = curKinds[i];
                    outRanks[i] = curRanks != null && i < curRanks.Length ? curRanks[i] : 0;
                    used.Add(outKinds[i]);
                    if (IsSpecialAffix(outKinds[i])) specialCnt++;
                }
                else
                {
                    outKinds[i] = -1;
                }
            }

            var spPool = SpecialPoolForSlot(slot);
            for (int i = 0; i < n; i++)
            {
                if (outKinds[i] >= 0) continue;
                bool wantSpecial = false;
                if (maxSpecial > specialCnt)
                {
                    // 保底特效或按品质概率出特效（金装 ~28%，红装 ~34%）
                    if (guaranteeSpecial && specialCnt == 0 && i == n - 1) wantSpecial = true;
                    else wantSpecial = rng.F() < (quality >= 5 ? 0.34f : 0.28f);
                }

                int picked = -1;
                if (wantSpecial)
                {
                    var avail = new List<int>();
                    for (int j = 0; j < spPool.Count; j++)
                        if (!used.Contains(spPool[j])) avail.Add(spPool[j]);
                    if (avail.Count > 0)
                    {
                        // T0（多宝孔/开局加币）权重稍低，保证稀有度与惊喜感
                        int totalW = 0;
                        var ws = new int[avail.Count];
                        for (int j = 0; j < avail.Count; j++)
                        {
                            ws[j] = avail[j] == AffixExtraTotem ? 14 : avail[j] == AffixStartCoins ? 18 : 34;
                            totalW += ws[j];
                        }
                        int roll = rng.Int(totalW);
                        int acc = 0;
                        for (int j = 0; j < avail.Count; j++)
                        {
                            acc += ws[j];
                            if (roll < acc) { picked = avail[j]; break; }
                        }
                        specialCnt++;
                    }
                }
                if (picked < 0)
                {
                    // 普通词条不重复
                    var normals = new List<int>();
                    for (int k = 0; k < EquipAffixNormalCount; k++)
                        if (!used.Contains(k)) normals.Add(k);
                    picked = normals.Count > 0 ? normals[rng.Int(normals.Count)] : rng.Int(EquipAffixNormalCount);
                }
                used.Add(picked);
                outKinds[i] = picked;
                outRanks[i] = picked == AffixExtraTotem ? 0 : RollAffixRank(quality, rng);
            }
        }

        public static EquipData CreateEquip(SaveData s, int slot, int tier, int quality, Rng rng, bool rollSpecial = true)
        {
            if (s.EquipBag == null) s.EquipBag = new List<EquipData>();
            if (s.NextEquipId < 1) s.NextEquipId = 1;
            int sl = Math.Max(0, Math.Min(Equips.Length - 1, slot));
            int t = Math.Max(1, Math.Min(EquipMaxTier, tier));
            int q = Math.Max(0, Math.Min(EquipMaxQuality, quality));
            int[] kinds, ranks;
            if (rollSpecial)
                RollAffixes(sl, q, null, null, 0, rng, out kinds, out ranks, false);
            else
            {
                int n = EquipAffixSlots(q);
                kinds = new int[n];
                ranks = new int[n];
                for (int i = 0; i < n; i++) { kinds[i] = (sl + i) % EquipAffixNormalCount; ranks[i] = 0; }
            }
            var eq = new EquipData
            {
                Id = s.NextEquipId++,
                Slot = sl,
                Tier = t,
                Quality = q,
                AffixKind = kinds,
                AffixRank = ranks,
            };
            s.EquipBag.Add(eq);
            TrimEquipBagIfOver(s);
            return eq;
        }

        /// <summary>超出背包上限(120)时，自动熔炼最差的一件未穿戴、未锁、无T0装备，永不丢好装。</summary>
        static void TrimEquipBagIfOver(SaveData s)
        {
            if (s.EquipBag == null) return;
            while (s.EquipBag.Count > EquipBagCap)
            {
                int worst = -1, worstScore = int.MaxValue;
                for (int i = 0; i < s.EquipBag.Count; i++)
                {
                    var e = s.EquipBag[i];
                    if (IsEquipEquipped(s, e.Id) || e.Locked || EquipHasT0(e)) continue;
                    int sc = EquipItemScore(e);
                    if (sc < worstScore) { worstScore = sc; worst = i; }
                }
                if (worst < 0) break;
                var victim = s.EquipBag[worst];
                MeltSingleRaw(s, victim, 1f, 1f, out _, out _);
                s.EquipBag.RemoveAt(worst);
            }
        }

        /// <summary>按场景掉落一件随机装备进背包（带隐藏保底：12 件必紫、45 件必金）。</summary>
        /// <param name="bonusQuality">0=主线/扫荡常规，1=校场/水寨高品（紫金翻倍），2=神兵装备箱（保底蓝起、高金红）</param>
        public static EquipData DropEquip(SaveData s, int stageForTier, int bonusQuality, Rng rng, int fixedSlot = -1)
        {
            int tier = EquipTierOfStage(stageForTier);
            if (bonusQuality == 1) tier = Math.Min(EquipMaxTier, tier + 1);

            s.EquipPityPurple++;
            s.EquipPityGold++;
            bool canRed = s.Cleared >= 49 || tier >= 6;
            float redMul = tier >= 16 ? 2.0f : tier >= 11 ? 1.5f : 1.0f;
            float r = rng.F() * 100f;
            int q;
            if (bonusQuality >= 2)
            {
                // 神兵装备箱：保底稀有(蓝)，高概率史诗(紫)/传说(金)，50关起出绝世(红)，百关后绝世掉率倍增
                if (canRed && r < 4f * redMul) q = 5;
                else if (r < 24f) q = 4;
                else if (r < 72f) q = 3;
                else q = 2;
            }
            else if (bonusQuality == 1)
            {
                // 校场/水寨：紫/金爆率翻倍
                if (canRed && r < 2f * redMul) q = 5;
                else if (r < 14f) q = 4;
                else if (r < 44f) q = 3;
                else if (r < 80f) q = 2;
                else q = 1;
            }
            else
            {
                // 主线 & 扫荡常规掉落
                if (canRed && r < 0.8f * redMul) q = 5;
                else if (r < 6f) q = 4;
                else if (r < 22f) q = 3;
                else if (r < 54f) q = 2;
                else if (r < 86f) q = 1;
                else q = 0;
            }
            if (s.EquipPityGold >= 45 && q < 4) q = 4;
            else if (s.EquipPityPurple >= 12 && q < 3) q = 3;
            if (q >= 4) { s.EquipPityGold = 0; s.EquipPityPurple = 0; }
            else if (q >= 3) s.EquipPityPurple = 0;

            int slot = fixedSlot >= 0 ? fixedSlot : rng.Int(Equips.Length);
            return CreateEquip(s, slot, tier, q, rng, true);
        }

        // ---------------- 穿戴（继承槽位强化）与保护锁 ----------------

        public static bool EquipItem(SaveData s, int equipId)
        {
            var eq = FindEquip(s, equipId);
            if (eq == null) return false;
            int slot = eq.Slot;
            bool hadExtra = HasExtraTotemSocket(s, slot);
            s.EquipEquipped[slot] = eq.Id;
            bool nowExtra = HasExtraTotemSocket(s, slot);
            // 若卸下了「多宝孔」装备，第 5 孔图腾自动退回图腾背包，绝不丢失
            if (hadExtra && !nowExtra && s.TotemEquipped != null)
            {
                int idx5 = slot * TotemSocketsPerSlot + 4;
                if (idx5 < s.TotemEquipped.Length) s.TotemEquipped[idx5] = 0;
            }
            SaveCurrentEquipPreset(s);
            SyncLegacyEquipQ(s);
            return true;
        }

        public static bool ToggleEquipLock(SaveData s, int equipId)
        {
            var eq = FindEquip(s, equipId);
            if (eq == null) return false;
            eq.Locked = !eq.Locked;
            return true;
        }

        // ---------------- 三套配装预设（装备 + 图腾同步切换） ----------------

        public static void SaveCurrentEquipPreset(SaveData s)
        {
            if (s.EquipPresetGear == null || s.EquipPresetGear.Length != EquipPresetCount * Equips.Length) return;
            int gOff = s.EquipPreset * Equips.Length;
            for (int i = 0; i < Equips.Length; i++) s.EquipPresetGear[gOff + i] = s.EquipEquipped[i];
            if (s.EquipPresetTotem != null && s.EquipPresetTotem.Length == EquipPresetCount * TotemTotalSockets
                && s.TotemEquipped != null && s.TotemEquipped.Length == TotemTotalSockets)
            {
                int tOff = s.EquipPreset * TotemTotalSockets;
                for (int i = 0; i < TotemTotalSockets; i++) s.EquipPresetTotem[tOff + i] = s.TotemEquipped[i];
            }
        }

        public static bool SwitchEquipPreset(SaveData s, int idx)
        {
            if (idx < 0 || idx >= EquipPresetCount || idx == s.EquipPreset) return false;
            SaveCurrentEquipPreset(s);
            s.EquipPreset = idx;
            int gOff = idx * Equips.Length;
            for (int i = 0; i < Equips.Length; i++)
            {
                int id = s.EquipPresetGear[gOff + i];
                if (FindEquip(s, id) != null) s.EquipEquipped[i] = id;
            }
            int tOff = idx * TotemTotalSockets;
            if (s.EquipPresetTotem != null && s.EquipPresetTotem.Length == EquipPresetCount * TotemTotalSockets)
            {
                var usedTotem = new HashSet<int>();
                for (int i = 0; i < TotemTotalSockets; i++)
                {
                    int slot = i / TotemSocketsPerSlot, sock = i % TotemSocketsPerSlot;
                    int tid = s.EquipPresetTotem[tOff + i];
                    bool ok = tid > 0 && TotemSocketOpen(s, slot, sock) && FindTotem(s, tid) != null && usedTotem.Add(tid);
                    s.TotemEquipped[i] = ok ? tid : 0;
                }
            }
            SaveCurrentEquipPreset(s);
            SyncLegacyEquipQ(s);
            return true;
        }

        // ---------------- 分解（熔炼产出炼器石 + 精铁，含 IAA 烈火双倍熔炼） ----------------

        static readonly int[] MeltForgeBase = { 5, 12, 26, 65, 160, 380 };
        static readonly int[] MeltIronBase = { 2, 4, 8, 14, 24, 40 };

        public static void MeltPreview(EquipData eq, out int forgeStones, out int iron)
        {
            if (eq == null) { forgeStones = 0; iron = 0; return; }
            int q = Math.Max(0, Math.Min(EquipMaxQuality, eq.Quality));
            float tierMul = 1f + (Math.Max(1, eq.Tier) - 1) * 0.14f;
            forgeStones = (int)Math.Round(MeltForgeBase[q] * tierMul);
            iron = (int)Math.Round(MeltIronBase[q] * (1f + (Math.Max(1, eq.Tier) - 1) * 0.08f));
        }

        static void MeltSingleRaw(SaveData s, EquipData eq, float stoneMul, float ironMul, out int fs, out int ir)
        {
            MeltPreview(eq, out int bfs, out int bir);
            fs = (int)Math.Round(bfs * stoneMul);
            ir = (int)Math.Round(bir * ironMul);
            s.ForgeStones += fs;
            s.Iron += ir;
        }

        /// <summary>自动勾选建议分解的低阶/低品装备（未穿戴、未保护锁、无 T0 特效，且评分低于同部位穿戴或背包最佳装备）。</summary>
        public static List<int> RecommendMeltIds(SaveData s, int maxQuality = 3)
        {
            var ids = new List<int>();
            if (s.EquipBag == null) return ids;
            // 计算每个部位的最高分装备（含已穿戴与背包内），绝不误删每个部位当前最强的一件
            var bestScore = new int[Equips.Length];
            var bestId = new int[Equips.Length];
            for (int slot = 0; slot < Equips.Length; slot++)
            {
                var cur = GetEquipped(s, slot);
                if (cur != null) { bestScore[slot] = EquipItemScore(cur); bestId[slot] = cur.Id; }
            }
            for (int i = 0; i < s.EquipBag.Count; i++)
            {
                var e = s.EquipBag[i];
                int sc = EquipItemScore(e);
                if (sc > bestScore[e.Slot]) { bestScore[e.Slot] = sc; bestId[e.Slot] = e.Id; }
            }
            for (int i = 0; i < s.EquipBag.Count; i++)
            {
                var e = s.EquipBag[i];
                if (IsEquipEquipped(s, e.Id) || e.Locked || EquipHasT0(e) || e.Id == bestId[e.Slot]) continue;
                if (e.Quality > maxQuality) continue;
                var cur = GetEquipped(s, e.Slot);
                if ((cur != null && EquipItemScore(e) <= EquipItemScore(cur)) || EquipItemScore(e) < bestScore[e.Slot])
                    ids.Add(e.Id);
            }
            return ids;
        }

        public static bool CanAdMeltDouble(SaveData s, int count) => count >= 3 && s.AdMeltDouble < AdMeltDoubleMax;

        /// <summary>批量分解装备；adDouble=true 为 IAA「烈火双倍熔炼」（炼器石×2、精铁×1.5）。</summary>
        public static int MeltEquips(SaveData s, IList<int> ids, bool adDouble, out int totalStones, out int totalIron)
        {
            totalStones = 0;
            totalIron = 0;
            if (ids == null || ids.Count == 0 || s.EquipBag == null) return 0;
            float stoneMul = adDouble ? 2.0f : 1.0f;
            float ironMul = adDouble ? 1.5f : 1.0f;
            var idSet = new HashSet<int>(ids);
            int melted = 0;
            for (int i = s.EquipBag.Count - 1; i >= 0; i--)
            {
                var e = s.EquipBag[i];
                if (!idSet.Contains(e.Id) || IsEquipEquipped(s, e.Id) || e.Locked) continue;
                MeltSingleRaw(s, e, stoneMul, ironMul, out int fs, out int ir);
                totalStones += fs;
                totalIron += ir;
                s.EquipBag.RemoveAt(i);
                melted++;
            }
            if (melted > 0 && adDouble) s.AdMeltDouble++;
            return melted;
        }

        // ---------------- 装备洗炼 & 锁词条 & IAA 神匠三选一 ----------------

        public static bool CanEquipWash(EquipData eq) => eq != null && eq.Quality >= 3;

        public static int LockedAffixCount(EquipData eq)
        {
            if (eq == null || eq.AffixKind == null) return 0;
            int n = 0;
            for (int i = 0; i < eq.AffixKind.Length; i++) if ((eq.LockBits & (1 << i)) != 0) n++;
            return n;
        }

        public static int EquipWashCost(EquipData eq)
        {
            if (eq == null || eq.Quality < 3) return 0;
            int locked = LockedAffixCount(eq);
            int baseCost = locked == 0 ? 30 : locked == 1 ? 75 : 180;
            float qMul = eq.Quality >= 5 ? 2.0f : eq.Quality == 4 ? 1.5f : 1.0f;
            return (int)Math.Round(baseCost * qMul);
        }

        public static bool ToggleAffixLock(SaveData s, int equipId, int idx)
        {
            var eq = FindEquip(s, equipId);
            if (eq == null || eq.AffixKind == null || idx < 0 || idx >= eq.AffixKind.Length) return false;
            int bit = 1 << idx;
            if ((eq.LockBits & bit) == 0 && LockedAffixCount(eq) >= eq.AffixKind.Length - 1) return false; // 至少留 1 条可洗
            eq.LockBits ^= bit;
            return true;
        }

        public static bool WashEquip(SaveData s, int equipId, Rng rng)
        {
            var eq = FindEquip(s, equipId);
            if (!CanEquipWash(eq)) return false;
            int cost = EquipWashCost(eq);
            if (s.ForgeStones < cost) return false;
            bool hadExtra = IsEquipEquipped(s, eq.Id) && HasExtraTotemSocket(s, eq.Slot);
            s.ForgeStones -= cost;
            RollAffixes(eq.Slot, eq.Quality, eq.AffixKind, eq.AffixRank, eq.LockBits, rng, out eq.AffixKind, out eq.AffixRank, false);
            CheckExtraTotemAfterChange(s, eq, hadExtra);
            return true;
        }

        public static bool CanAdSmithWash(SaveData s, EquipData eq) =>
            CanEquipWash(eq) && s.AdSmithWash < AdSmithWashMax;

        /// <summary>IAA「神匠三选一洗炼」：免本次炼器石，一次锻出 3 组候选词条（金/红第 1 组保底特效）。</summary>
        public static List<EquipWashOption> RollSmithWashOptions(SaveData s, int equipId, Rng rng)
        {
            var eq = FindEquip(s, equipId);
            if (!CanAdSmithWash(s, eq)) return null;
            s.AdSmithWash++;
            var list = new List<EquipWashOption>(3);
            for (int i = 0; i < 3; i++)
            {
                bool guar = i == 0 && eq.Quality >= 4;
                RollAffixes(eq.Slot, eq.Quality, eq.AffixKind, eq.AffixRank, eq.LockBits, rng, out var k, out var r, guar);
                bool sp = false, t0 = false;
                for (int j = 0; j < k.Length; j++) { if (IsSpecialAffix(k[j])) sp = true; if (IsT0Affix(k[j])) t0 = true; }
                list.Add(new EquipWashOption { Kinds = k, Ranks = r, HasSpecial = sp, HasT0 = t0 });
            }
            return list;
        }

        public static bool ApplySmithWashOption(SaveData s, int equipId, EquipWashOption opt)
        {
            var eq = FindEquip(s, equipId);
            if (eq == null || opt == null || opt.Kinds == null) return false;
            bool hadExtra = IsEquipEquipped(s, eq.Id) && HasExtraTotemSocket(s, eq.Slot);
            eq.AffixKind = (int[])opt.Kinds.Clone();
            eq.AffixRank = (int[])opt.Ranks.Clone();
            CheckExtraTotemAfterChange(s, eq, hadExtra);
            return true;
        }

        static void CheckExtraTotemAfterChange(SaveData s, EquipData eq, bool hadExtra)
        {
            if (hadExtra && IsEquipEquipped(s, eq.Id) && !HasExtraTotemSocket(s, eq.Slot))
            {
                int idx5 = eq.Slot * TotemSocketsPerSlot + 4;
                if (s.TotemEquipped != null && idx5 < s.TotemEquipped.Length) s.TotemEquipped[idx5] = 0;
            }
        }

        // ---------------- IAA 天火淬炼（品质直升一阶） & 汤隆定向打铁 ----------------

        public static bool CanAdTemper(SaveData s, EquipData eq) =>
            eq != null && !eq.Tempered && (eq.Quality == 3 || eq.Quality == 4) && s.AdTemper < AdTemperMax;

        /// <summary>IAA「天火淬炼」：紫→金 或 金→红 确定性直升一品，解锁新词条并保底至少 1 条神兵特效。</summary>
        public static bool TemperEquip(SaveData s, int equipId, Rng rng)
        {
            var eq = FindEquip(s, equipId);
            if (!CanAdTemper(s, eq)) return false;
            s.AdTemper++;
            eq.Tempered = true;
            eq.Quality = Math.Min(EquipMaxQuality, eq.Quality + 1);
            // 保留原有词条，新开词条槽或无特效时保底洗出 1 条神兵特效
            int oldLen = eq.AffixKind != null ? eq.AffixKind.Length : 0;
            int lockMask = 0;
            bool alreadySp = EquipHasSpecial(eq);
            if (alreadySp)
            {
                for (int i = 0; i < oldLen; i++) lockMask |= 1 << i;
            }
            else if (oldLen > 0)
            {
                // 保留第 0 条，其余位置保底出一条神兵特效
                lockMask = 1;
            }
            RollAffixes(eq.Slot, eq.Quality, eq.AffixKind, eq.AffixRank, lockMask, rng, out eq.AffixKind, out eq.AffixRank, true);
            SyncLegacyEquipQ(s);
            return true;
        }

        public static bool CanAdSmithCraft(SaveData s) => s.AdSmithCraft < AdSmithCraftMax;

        /// <summary>IAA「汤隆定向打铁」：自选部位，打造当阶保底史诗(紫)、35% 传说(金)、8% 绝世(红，50关起)的神兵。</summary>
        public static EquipData SmithCraftEquip(SaveData s, int slot, Rng rng)
        {
            if (!CanAdSmithCraft(s)) return null;
            s.AdSmithCraft++;
            int tier = EquipTierOfStage(Math.Max(1, s.Cleared + 1));
            bool canRed = s.Cleared >= 49 || tier >= 6;
            float r = rng.F() * 100f;
            int q = (canRed && r < 8f) ? 5 : r < 43f ? 4 : 3;
            return CreateEquip(s, slot, tier, q, rng, true);
        }

        // ---------------- 装备词条汇总进入战斗 Loadout ----------------

        static void ApplyEquipAffixes(SaveData s, Loadout lo, bool gearTrial)
        {
            // 检测阵容是否包含 4 种不同职业（「全村齐心」触发条件）
            bool fourRoles = false;
            if (lo.Lineup != null && lo.Lineup.Length >= 4)
            {
                int mask = 0, cnt = 0;
                for (int i = 0; i < lo.Lineup.Length; i++)
                {
                    int bit = 1 << (int)Defs.Hero(lo.Lineup[i]).Kind;
                    if ((mask & bit) == 0) { mask |= bit; cnt++; }
                }
                fourRoles = cnt >= 4;
            }

            float atkPct = 0f;
            int coinSum = 0;
            for (int slot = 0; slot < Equips.Length; slot++)
            {
                var eq = GetEquipped(s, slot);
                if (eq == null || eq.AffixKind == null) continue;
                for (int i = 0; i < eq.AffixKind.Length; i++)
                {
                    int k = eq.AffixKind[i];
                    int r = i < eq.AffixRank.Length ? eq.AffixRank[i] : 0;
                    float v = EquipAffixVal(k, r);
                    switch (k)
                    {
                        case AffixAtkPct: atkPct += v; break;
                        case AffixCrit: lo.Crit += v; break;
                        case AffixCritDmg: lo.CritDmg += v; break;
                        case AffixWallHp: lo.WallMul += v; break;
                        case AffixEliteCoin: lo.EliteCoinBonus += v; break;
                        case AffixUltCd: lo.LordCdMul *= 1f - v; break; // 修复 Bug：全村加速真正缩短全村集合冷却
                        case AffixBossDmg: lo.BossDmg += v; break;
                        case AffixSpeed: lo.AllSpeed += v; break;
                        case AffixRoleDmg: lo.RoleDmg[(int)Equips[slot].Role] += v; break;
                        case AffixStartCoins: coinSum += (int)v; break;
                        case AffixFourRoles: if (fourRoles) lo.ModeDmgMul += v; break; // 独立玩法/特效乘区
                        case AffixMainDmg: lo.MainStageDmg += v; break;
                        case AffixWallShield: lo.WallShieldPct += v; break;
                    }
                }
            }
            if (atkPct > 0f) lo.Atk *= 1f + atkPct;
            // 「开局加币」硬天花板 150 金币，护盾上限 40%，确保不打穿长线节奏
            lo.StartCoins += Math.Min(150, coinSum);
            lo.WallShieldPct = Math.Min(0.40f, lo.WallShieldPct);
            if (gearTrial)
            {
                // 卡关「神兵试穿」：当场临时额外 +60 开局能量币 & +15% 护盾
                lo.StartCoins += 60;
                lo.WallShieldPct = Math.Min(0.45f, lo.WallShieldPct + 0.15f);
            }
            // v1.5.0「星核神铸」共鸣光环（穿戴 T11+ 神兵 2/4/6 件自动激活，给 101~200 关掉装带来实质质变！）
            int godCnt = GodForgeEquippedCount(s, gearTrial ? 1 : 0);
            lo.GodForgeCount = godCnt;
            if (godCnt >= 2) lo.ReactionDmgMul += 0.20f;
            if (godCnt >= 4) { lo.Atk *= 1.12f; lo.StartCoins += 40; }
            if (godCnt >= 6) { lo.DmgMul += 0.18f; lo.Star4WallHealPct += 0.05f; }
        }
    }
}
