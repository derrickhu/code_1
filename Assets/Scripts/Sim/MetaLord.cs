using System;
using System.Collections.Generic;

namespace Liangshan.Sim
{
    /// <summary>武器幻化定义：收集提供永久基础攻击，穿戴赋予「全村集合」专属元素特效与机制。</summary>
    public sealed class WeaponSkinDef
    {
        public int Id;
        public string Name, Title, Icon, TintHex, Desc, EffectDesc;
        public int CollectAtk;
        /// <summary>免费解锁所需通关数（0=默认拥有）；若未达通关数也可用星钻提前解锁。</summary>
        public int FreeStage;
        public int IngotCost;
    }

    /// <summary>华服 · 村长法相定义：收集永久加攻/防线生命，穿戴同步换装（主城+防线+头像）并激活专属法相大招。</summary>
    public sealed class LordSkinDef
    {
        public int Id;
        public string Name, Title, Portrait, BattleArt, TintHex, SkillName, SkillTag, SkillDesc, SynergyDesc;
        public int CollectAtk;
        public float CollectWallPct;
        /// <summary>免费解锁所需通关数（0=默认拥有）；未达关数亦可用星钻提前解锁。</summary>
        public int FreeStage;
        public int IngotCost;
        /// <summary>联动武器幻化 ID（-1 无）。</summary>
        public int SynergyWeaponId;
    }

    /// <summary>防线 · 幸福村机关定义（对标《永远的蔚蓝星球》防线机关，水浒特色重构）。</summary>
    public sealed class CastleMechDef
    {
        public int Id;
        public string Name, Tag, Icon, TintHex, Desc, Lv5Desc, Lv10Desc;
        /// <summary>true=主动点击释放，false=自动触发/常驻光环。</summary>
        public bool Active;
        public float Cooldown;
        public int UnlockStage;
    }

    /// <summary>
    /// 村长局外系统 2.0（对标《永远的蔚蓝星球》架构整合）：
    /// 1) 武器 · 神兵剑诀（左轨残页修为 + 右轨 8 阶天书绝学 + 4 把武器幻化）；
    /// 2) 披风 · 天罡战氅（锦缎洗炼即升阶 1..10 阶 + 5 槽可重复差异化词条 + 3 套方案联动 + 罡风护主技）；
    /// 3) 防线 · 幸福村机关（玄铁打造升级 6 大水浒村口机关 + Lv.5/Lv.10 质变 + 最多 3 槽装配）；
    /// 4) 老存档 100% 无损迁移。
    /// </summary>
    public static partial class Meta
    {
        // ============================================================
        // 1. 武器幻化（首批 4 把，收集永久加攻，穿戴改剑气机制）
        // ============================================================

        public const int WeaponSkinCount = 5;

        public static readonly WeaponSkinDef[] WeaponSkins =
        {
            new WeaponSkinDef
            {
                Id = 0, Name = "村口大喇叭", Title = "村长扩音器", Icon = "eq_weapon", TintHex = "FFFFFF",
                CollectAtk = 0, FreeStage = 0, IngotCost = 0,
                Desc = "经典声波",
                EffectDesc = "经典高音扩音声波，横扫外星阵型"
            },
            new WeaponSkinDef
            {
                Id = 1, Name = "液氮冰筒", Title = "冰冻改装", Icon = "wp_frost", TintHex = "7CE6FF",
                CollectAtk = 20, FreeStage = 15, IngotCost = 600,
                Desc = "寒霜控场",
                EffectDesc = "液氮声波附加 2.5s 减速与 0.6s 冰冻，触发受控增伤。"
            },
            new WeaponSkinDef
            {
                Id = 2, Name = "烈焰喇叭", Title = "烈焰改装", Icon = "wp_flame", TintHex = "FF8458",
                CollectAtk = 35, FreeStage = 35, IngotCost = 1000,
                Desc = "灼烧禁疗",
                EffectDesc = "炙热声波引燃外星人 4s（18%/s 灼烧）并附带减疗。"
            },
            new WeaponSkinDef
            {
                Id = 3, Name = "高压电喇叭", Title = "高压电改", Icon = "wp_thunder", TintHex = "CFA0FF",
                CollectAtk = 50, FreeStage = 60, IngotCost = 1500,
                Desc = "雷链斩首",
                EffectDesc = "命中劈落 3 道连锁天雷（40% 伤），对首领 +25%。"
            },
            new WeaponSkinDef
            {
                Id = 4, Name = "星核太阿杖", Title = "至尊神器", Icon = "wp_tai_e", TintHex = "F6B848",
                CollectAtk = 75, FreeStage = 150, IngotCost = 2200,
                Desc = "星核破界",
                EffectDesc = "附挂火电双印触发元素联招 + 追劈星穹雷斩，对首领 +35%。"
            },
        };

        // ============================================================
        // 1B. 华服 · 村长法相（阶段三精装 + v1.5.0 破百星际大村长：真换装 + 收集属性 + 专属法相技）
        // ============================================================

        public const int LordSkinCount = 5;

        public static readonly LordSkinDef[] LordSkins =
        {
            new LordSkinDef
            {
                Id = 0, Name = "经典村长", Title = "初始", Portrait = "lord_songjiang", BattleArt = "prop_songjiang",
                TintHex = "489CE0", SkillName = "全村集合", SkillTag = "经典正统",
                SkillDesc = "村长标准防晒斗笠装，坐镇幸福村口",
                SynergyDesc = "适配全部武器幻化与机关",
                CollectAtk = 0, CollectWallPct = 0f, FreeStage = 0, IngotCost = 0, SynergyWeaponId = -1
            },
            new LordSkinDef
            {
                Id = 1, Name = "雪乡棉袄", Title = "史诗", Portrait = "lord_frost", BattleArt = "lord_frost",
                TintHex = "8E56E0", SkillName = "冷库寒流", SkillTag = "控场·增伤",
                SkillDesc = "每2次声波冻前排1.2s · 终伤+4%×5",
                SynergyDesc = "配「液氮冰筒」：冰冻延长至 1.8s",
                CollectAtk = 18, CollectWallPct = 0.08f, FreeStage = 20, IngotCost = 800, SynergyWeaponId = 1
            },
            new LordSkinDef
            {
                Id = 2, Name = "红火村长", Title = "传说", Portrait = "lord_flame", BattleArt = "lord_flame",
                TintHex = "E87818", SkillName = "辣椒火箭", SkillTag = "群伤·提速",
                SkillDesc = "每2次声波全屏220%灼烧 · 攻速+3%×5",
                SynergyDesc = "配「烈焰喇叭」：灼烧爆伤 +35%",
                CollectAtk = 30, CollectWallPct = 0.12f, FreeStage = 40, IngotCost = 1200, SynergyWeaponId = 2
            },
            new LordSkinDef
            {
                Id = 3, Name = "星际村长", Title = "绝世", Portrait = "lord_star", BattleArt = "lord_star",
                TintHex = "D9363E", SkillName = "拖拉机冲锋", SkillTag = "破甲·击退",
                SkillDesc = "每2次声波全屏击退破甲 · 终伤+5%×5",
                SynergyDesc = "配「高压电喇叭」：追加 2 道锁头天雷",
                CollectAtk = 48, CollectWallPct = 0.16f, FreeStage = 70, IngotCost = 1800, SynergyWeaponId = 3
            },
            new LordSkinDef
            {
                Id = 4, Name = "星际大村长", Title = "星核", Portrait = "lord_marshal", BattleArt = "lord_marshal",
                TintHex = "E69A28", SkillName = "星际村帅印", SkillTag = "破百·全能",
                SkillDesc = "每2波240%破甲24% · 终伤+6%×5",
                SynergyDesc = "配「星核太阿杖」：爆印回墙 3%",
                CollectAtk = 72, CollectWallPct = 0.22f, FreeStage = 120, IngotCost = 2400, SynergyWeaponId = 4
            },
        };

        public static bool HasLordSkin(SaveData s, int id) =>
            id == 0 || (id > 0 && id < LordSkinCount && ((s.LordSkinMask | 1) & (1 << id)) != 0);

        public static bool CanFreeUnlockLordSkin(SaveData s, int id) =>
            id > 0 && id < LordSkinCount && !HasLordSkin(s, id) && s.Cleared >= LordSkins[id].FreeStage;

        public static bool CanUnlockLordSkin(SaveData s, int id) =>
            id > 0 && id < LordSkinCount && !HasLordSkin(s, id)
            && (s.Cleared >= LordSkins[id].FreeStage || s.Ingots >= LordSkins[id].IngotCost);

        public static bool UnlockLordSkin(SaveData s, int id)
        {
            if (id <= 0 || id >= LordSkinCount || HasLordSkin(s, id)) return false;
            var d = LordSkins[id];
            if (s.Cleared < d.FreeStage)
            {
                if (s.Ingots < d.IngotCost) return false;
                s.Ingots -= d.IngotCost;
            }
            s.LordSkinMask |= (1 << id) | 1;
            s.LordSkin = id;
            return true;
        }

        public static bool EquipLordSkin(SaveData s, int id)
        {
            if (id < 0 || id >= LordSkinCount || !HasLordSkin(s, id)) return false;
            s.LordSkin = id;
            return true;
        }

        public static void LordSkinCollectBonus(SaveData s, out int atk, out float wallPct)
        {
            atk = 0;
            wallPct = 0f;
            for (int i = 0; i < LordSkinCount; i++)
            {
                if (!HasLordSkin(s, i)) continue;
                atk += LordSkins[i].CollectAtk;
                wallPct += LordSkins[i].CollectWallPct;
            }
        }

        public static bool HasAnyLordSkinRedDot(SaveData s)
        {
            for (int i = 1; i < LordSkinCount; i++)
                if (CanFreeUnlockLordSkin(s, i)) return true;
            return false;
        }

        public static string LordPortrait(SaveData s)
        {
            int id = s != null && HasLordSkin(s, s.LordSkin) ? s.LordSkin : 0;
            return LordSkins[id].Portrait;
        }

        public static string LordBattleArt(int lordSkinId)
        {
            int id = lordSkinId >= 0 && lordSkinId < LordSkinCount ? lordSkinId : 0;
            return LordSkins[id].BattleArt;
        }

        public static bool HasWeaponSkin(SaveData s, int id) =>
            id == 0 || (id > 0 && id < WeaponSkinCount && ((s.WeaponSkinMask | 1) & (1 << id)) != 0);

        public static bool CanFreeUnlockWeaponSkin(SaveData s, int id) =>
            id > 0 && id < WeaponSkinCount && !HasWeaponSkin(s, id) && s.Cleared >= WeaponSkins[id].FreeStage;

        public static bool CanUnlockWeaponSkin(SaveData s, int id) =>
            id > 0 && id < WeaponSkinCount && !HasWeaponSkin(s, id)
            && (s.Cleared >= WeaponSkins[id].FreeStage || s.Ingots >= WeaponSkins[id].IngotCost);

        public static bool UnlockWeaponSkin(SaveData s, int id)
        {
            if (id <= 0 || id >= WeaponSkinCount || HasWeaponSkin(s, id)) return false;
            var d = WeaponSkins[id];
            if (s.Cleared < d.FreeStage)
            {
                if (s.Ingots < d.IngotCost) return false;
                s.Ingots -= d.IngotCost;
            }
            s.WeaponSkinMask |= (1 << id) | 1;
            s.WeaponSkin = id;
            return true;
        }

        public static bool EquipWeaponSkin(SaveData s, int id)
        {
            if (id < 0 || id >= WeaponSkinCount || !HasWeaponSkin(s, id)) return false;
            s.WeaponSkin = id;
            return true;
        }

        public static int WeaponSkinCollectAtk(SaveData s)
        {
            int sum = 0;
            for (int i = 0; i < WeaponSkins.Length; i++)
                if (HasWeaponSkin(s, i)) sum += WeaponSkins[i].CollectAtk;
            return sum;
        }

        public static bool HasAnyWeaponSkinRedDot(SaveData s)
        {
            for (int i = 1; i < WeaponSkinCount; i++)
                if (CanFreeUnlockWeaponSkin(s, i)) return true;
            return false;
        }

        // ============================================================
        // 2. 披风 · 天罡战氅（洗炼即升级 1..10 阶 + 3 套方案 + 罡风护主技）
        // ============================================================

        public const int CloakTierMax = 15;
        public const int CloakSlotsMax = 5;
        public const int CloakSkillMax = 10;
        public const int CloakRarityCount = 5; // 0普通(绿) 1精良(蓝) 2史诗(紫) 3传说(金) 4不朽(红)
        public const int CloakKindCount = 9 + Defs.RoleCount; // 15 种差异化词条

        public static readonly int[] CloakTierExp =
            { 0, 300, 900, 2000, 3800, 6500, 10500, 16000, 23000, 32000, 44000, 58000, 74000, 92000, 112000 };
        public static readonly string[] CloakTierNames =
        {
            "粗布马甲", "劳保蓝衫", "花格棉袄", "反光背心", "迷彩冲锋衣",
            "防风军大衣", "脉冲护盾袍", "电焊防护服", "反重力风衣", "终极护村战袍",
            "星核能量袍", "纳米战甲衣", "防弹战术衣", "宇航防辐射服", "银河战甲衫"
        };
        public static readonly int[] CloakTierSlots = { 1, 2, 3, 3, 4, 4, 5, 5, 5, 5, 5, 5, 5, 5, 5 };
        public static readonly string[] CloakRarityNames = { "普通", "精良", "史诗", "传说", "不朽" };
        public static readonly int[] CloakWashCosts = { 150, 300, 500, 800, 1200 };

        static readonly float[][] CloakVals =
        {
            new[] { 0.04f,  0.065f, 0.09f,  0.115f, 0.14f  }, // 0 主线关卡增伤（进 ModeDmgMul）
            new[] { 0.08f,  0.13f,  0.18f,  0.23f,  0.28f  }, // 1 全村暴击伤害
            new[] { 0.03f,  0.045f, 0.065f, 0.085f, 0.105f }, // 2 全村最终伤害（进 DmgMul）
            new[] { 0.05f,  0.08f,  0.11f,  0.145f, 0.18f  }, // 3 对精英与首领伤害
            new[] { 0.05f,  0.08f,  0.12f,  0.16f,  0.20f  }, // 4 无视外星军物理抗性
            new[] { 0.05f,  0.08f,  0.12f,  0.16f,  0.20f  }, // 5 防线生命上限
            new[] { 0.30f,  0.50f,  0.75f,  1.05f,  1.40f  }, // 6 防线受击反伤（× 村长攻）
            new[] { 0.015f, 0.025f, 0.035f, 0.05f,  0.065f }, // 7 每波结束寨墙回复
            new[] { 0.012f, 0.02f,  0.03f,  0.04f,  0.05f  }, // 8 全村暴击率
            new[] { 0.05f,  0.08f,  0.11f,  0.14f,  0.17f  }, // 9..14 六大职业专属增伤
        };

        /// <summary>按累计洗炼经验计算当前披风品阶（1..10）。</summary>
        public static int CloakTier(SaveData s)
        {
            int exp = Math.Max(0, s.CloakExp);
            int tier = 1;
            for (int i = 1; i < CloakTierExp.Length; i++)
                if (exp >= CloakTierExp[i]) tier = i + 1;
            return Math.Min(CloakTierMax, tier);
        }

        public static int CloakNextExp(int tier) => tier >= CloakTierMax ? CloakTierExp[CloakTierMax - 1] : CloakTierExp[tier];
        public static int CloakSlots(int tier) => CloakTierSlots[Math.Max(0, Math.Min(CloakTierMax - 1, tier - 1))];
        public static float CloakTierWall(int tier) => 0.06f * Math.Max(0, tier - 1);
        public static float CloakTierDmg(int tier) => 0.025f * Math.Max(0, tier - 1);

        public static float CloakValue(int kind, int rarity)
        {
            int r = Math.Max(0, Math.Min(CloakRarityCount - 1, rarity));
            return CloakVals[Math.Min(Math.Max(0, kind), 9)][r];
        }

        public static string CloakStatName(int kind)
        {
            switch (kind)
            {
                case 0: return "主线关卡增伤";
                case 1: return "全村暴击伤害";
                case 2: return "全村最终伤害";
                case 3: return "精英与首领伤害";
                case 4: return "无视外星军物抗";
                case 5: return "防线生命上限";
                case 6: return "防线受击反伤";
                case 7: return "每波防线回复";
                case 8: return "全村暴击率";
                default: return Defs.RoleName((Role)(kind - 9)) + "职业伤害";
            }
        }

        public static string CloakAffixText(int kind, int rarity, bool rich = false)
        {
            float v = CloakValue(kind, rarity);
            string num = kind == 6 ? $"{v * 100:0}%攻" : $"+{v * 100:0.#}%";
            if (rich) num = $"<color=#1E9438>{num}</color>";
            return $"{CloakStatName(kind)} {num}";
        }

        static int CloakPresetIndex(SaveData s) => Math.Max(0, Math.Min(EquipPresetCount - 1, s.EquipPreset));

        public static bool CloakAffixOf(SaveData s, int slot, out int kind, out int rarity, int preset = -1)
        {
            int p = preset >= 0 ? Math.Max(0, Math.Min(EquipPresetCount - 1, preset)) : CloakPresetIndex(s);
            int idx = p * CloakSlotsMax + slot;
            if (s.CloakAffix == null || idx < 0 || idx >= s.CloakAffix.Length) { kind = 0; rarity = 0; return false; }
            int v = s.CloakAffix[idx] - 1;
            if (v < 0) { kind = 0; rarity = 0; return false; }
            kind = v / CloakRarityCount;
            rarity = v % CloakRarityCount;
            return true;
        }

        public static int CloakLockMask(SaveData s, int preset = -1)
        {
            int p = preset >= 0 ? Math.Max(0, Math.Min(EquipPresetCount - 1, preset)) : CloakPresetIndex(s);
            return s.CloakLock != null && p < s.CloakLock.Length ? s.CloakLock[p] : 0;
        }

        public static bool IsCloakSlotLocked(SaveData s, int slot) => (CloakLockMask(s) & (1 << slot)) != 0;

        public static void ToggleCloakLock(SaveData s, int slot)
        {
            if (slot < 0 || slot >= CloakSlotsMax) return;
            EnsureLordV2Arrays(s);
            int p = CloakPresetIndex(s);
            int slots = CloakSlots(CloakTier(s));
            if (slot >= slots) return;
            int mask = s.CloakLock[p];
            int bit = 1 << slot;
            if ((mask & bit) == 0)
            {
                int locked = 0;
                for (int i = 0; i < slots; i++) if ((mask & (1 << i)) != 0) locked++;
                if (locked >= slots - 1) return; // 至少留 1 条可洗
            }
            s.CloakLock[p] = mask ^ bit;
        }

        public static int CloakWashCost(SaveData s)
        {
            int slots = CloakSlots(CloakTier(s));
            int mask = CloakLockMask(s);
            int locked = 0;
            for (int i = 0; i < slots; i++) if ((mask & (1 << i)) != 0) locked++;
            return CloakWashCosts[Math.Min(CloakWashCosts.Length - 1, locked)];
        }

        public static bool CanWashCloak(SaveData s)
        {
            int slots = CloakSlots(CloakTier(s));
            if (slots <= 0 || s.Silk < CloakWashCost(s)) return false;
            int mask = CloakLockMask(s);
            for (int i = 0; i < slots; i++) if ((mask & (1 << i)) == 0) return true;
            return false;
        }

        static int RollCloakAffix(int tier, Rng rng)
        {
            int kind = rng.Int(CloakKindCount);
            // 品阶越高，不朽(红)/传说(金)/史诗(紫)权重显著提升
            float w0 = Math.Max(8f, 52f - 4.5f * tier);
            float w1 = Math.Max(16f, 32f - 1.5f * tier);
            float w2 = 12f + 2.4f * tier;
            float w3 = Math.Max(0f, tier >= 2 ? 3f + 2.2f * (tier - 1) : 0f);
            float w4 = Math.Max(0f, tier >= 4 ? 1.5f + 1.4f * (tier - 3) : 0f);
            float r = rng.F() * (w0 + w1 + w2 + w3 + w4);
            int rar = r < w0 ? 0 : r < w0 + w1 ? 1 : r < w0 + w1 + w2 ? 2 : r < w0 + w1 + w2 + w3 ? 3 : 4;
            return kind * CloakRarityCount + rar + 1;
        }

        /// <summary>洗炼当前方案的天罡战氅词条：消耗锦缎，全额计入披风经验自动升阶；新开槽位立即补齐。</summary>
        public static bool WashCloak(SaveData s, Rng rng)
        {
            EnsureLordV2Arrays(s);
            if (!CanWashCloak(s)) return false;
            int cost = CloakWashCost(s);
            s.Silk -= cost;
            s.CloakExp += cost;
            s.CloakLv = CloakTier(s); // 同步旧展示字段
            int tier = CloakTier(s);
            int slots = CloakSlots(tier);
            int p = CloakPresetIndex(s);
            int mask = s.CloakLock[p];
            int off = p * CloakSlotsMax;
            for (int i = 0; i < slots; i++)
                if ((mask & (1 << i)) == 0 || s.CloakAffix[off + i] == 0)
                    s.CloakAffix[off + i] = RollCloakAffix(tier, rng);
            // 其它方案如果因升阶新开了槽位，也顺带给个默认初值避免空窗
            for (int op = 0; op < EquipPresetCount; op++)
            {
                if (op == p) continue;
                int oOff = op * CloakSlotsMax;
                for (int i = 0; i < slots; i++)
                    if (s.CloakAffix[oOff + i] == 0) s.CloakAffix[oOff + i] = RollCloakAffix(tier, rng);
            }
            return true;
        }

        // ---- 披风特技「罡风护主」（半血全屏震慑 + 护盾，升级不加洗炼经验） ----

        public static int CloakSkillSilkCost(int lv) => 220 + 140 * lv;
        public static int CloakSkillCopperCost(int lv) => 1200 + 800 * lv;
        public static float CloakSkillStun(int lv) => lv <= 0 ? 0f : 2.0f + 0.2f * lv;
        public static float CloakSkillShieldPct(int lv) => lv <= 0 ? 0f : 0.09f + 0.011f * lv;

        public static bool CanUpgradeCloakSkill(SaveData s) =>
            s.CloakSkillLv < CloakSkillMax
            && s.Silk >= CloakSkillSilkCost(s.CloakSkillLv)
            && s.Copper >= CloakSkillCopperCost(s.CloakSkillLv);

        public static bool UpgradeCloakSkill(SaveData s)
        {
            if (!CanUpgradeCloakSkill(s)) return false;
            s.Silk -= CloakSkillSilkCost(s.CloakSkillLv);
            s.Copper -= CloakSkillCopperCost(s.CloakSkillLv);
            s.CloakSkillLv++;
            return true;
        }

        public static bool HasCloakRedDot(SaveData s) => CanWashCloak(s) || CanUpgradeCloakSkill(s);

        // ============================================================
        // 3. 防线 · 幸福村机关（6 大水浒机关，消耗玄铁 + 铜钱，最多装配 3 个）
        // ============================================================

        public const int MechCount = 6;
        public const int MechMaxLv = 10;
        public const int MechSlotMax = 3;
        public static readonly int[] MechSlotUnlockCleared = { 10, 25, 45 };

        public const int MechFlag = 0;   // 杏黄大旗（辅助·主动）
        public const int MechCannon = 1; // 村口礼花炮（进攻·主动）
        public const int MechTrap = 2;   // 地刺减速带（控制·自动）
        public const int MechShield = 3; // 钢板护村墙（防御·自动）
        public const int MechDrum = 4;   // 广场大音箱（辅助·光环）
        public const int MechHook = 5;   // 强磁牵引网（控制·主动）

        public static readonly CastleMechDef[] CastleMechs =
        {
            new CastleMechDef
            {
                Id = MechFlag, Name = "杏黄大旗", Tag = "辅助·主动", Icon = "ic_flag", TintHex = "E09B18",
                Active = true, Cooldown = 45f, UnlockStage = 10,
                Desc = "8秒全村攻速 +25%(+2%/级)、暴击 +10%(+1%/级)。",
                Lv5Desc = "5级：大招冷却 -3秒",
                Lv10Desc = "10级：期间终伤 +20%"
            },
            new CastleMechDef
            {
                Id = MechCannon, Name = "村口礼花炮", Tag = "进攻·主动", Icon = "ic_bomb", TintHex = "E0542C",
                Active = true, Cooldown = 50f, UnlockStage = 10,
                Desc = "向密集外星群连轰多发礼花，高额范围伤并灼烧 5 秒。",
                Lv5Desc = "5级：精英/首领伤 +50%",
                Lv10Desc = "10级：末炮眩晕 1.5秒"
            },
            new CastleMechDef
            {
                Id = MechTrap, Name = "地刺减速带", Tag = "控制·自动", Icon = "ic_wall", TintHex = "2B93C8",
                Active = false, Cooldown = 14f, UnlockStage = 15,
                Desc = "每 14 秒前沿弹出减速地刺，眩晕 1.4 秒并减速 5 秒。",
                Lv5Desc = "5级：范围扩大·晕 +0.6s",
                Lv10Desc = "10级：永久破甲 +15%"
            },
            new CastleMechDef
            {
                Id = MechShield, Name = "钢板护村墙", Tag = "防御·自动", Icon = "eq_armor", TintHex = "2E9B5C",
                Active = false, Cooldown = 0f, UnlockStage = 15,
                Desc = "受击概率格挡；首次 <30% 血触发 3 秒无敌回血。",
                Lv5Desc = "5级：飞行/远程伤 -15%",
                Lv10Desc = "10级：无敌后获 18% 盾"
            },
            new CastleMechDef
            {
                Id = MechDrum, Name = "广场大音箱", Tag = "辅助·光环", Icon = "ic_active", TintHex = "D4483B",
                Active = false, Cooldown = 0f, UnlockStage = 20,
                Desc = "常驻光环：全村独立最终伤害 +8%(+1.2%/级)。",
                Lv5Desc = "5级：合3★全村 +15%伤",
                Lv10Desc = "10级：开局能量币 +30"
            },
            new CastleMechDef
            {
                Id = MechHook, Name = "强磁牵引网", Tag = "控制·主动", Icon = "sk_aoyi_bind", TintHex = "8A4EE0",
                Active = true, Cooldown = 42f, UnlockStage = 25,
                Desc = "强磁网拉拢村口外星群，清护盾并造成范围伤。",
                Lv5Desc = "5级：聚拢易伤 +20%",
                Lv10Desc = "10级：聚拢眩晕 1.5秒"
            },
        };

        public static bool IsCastleDefenseUnlocked(SaveData s) =>
            s.Cleared >= MechSlotUnlockCleared[0] || s.FlagLv > 0 || AnyMechOwned(s);

        static bool AnyMechOwned(SaveData s)
        {
            if (s.MechLv == null) return false;
            for (int i = 0; i < s.MechLv.Length; i++) if (s.MechLv[i] > 0) return true;
            return false;
        }

        public static int OpenMechSlots(SaveData s)
        {
            int n = 0;
            for (int i = 0; i < MechSlotUnlockCleared.Length; i++)
                if (s.Cleared >= MechSlotUnlockCleared[i]) n++;
            if (n == 0 && (s.FlagLv > 0 || AnyMechOwned(s))) n = 1;
            return Math.Min(MechSlotMax, n);
        }

        public static int MechMeteorCost(int lv) => lv <= 0 ? 2 : 1 + lv;
        public static int MechCopperCost(int lv) => 1500 * (lv + 1);

        public static bool CanUpgradeMech(SaveData s, int id)
        {
            if (id < 0 || id >= MechCount) return false;
            EnsureLordV2Arrays(s);
            int lv = s.MechLv[id];
            if (lv >= MechMaxLv) return false;
            if (lv == 0 && !IsCastleDefenseUnlocked(s)) return false;
            return s.Meteor >= MechMeteorCost(lv) && s.Copper >= MechCopperCost(lv);
        }

        public static bool UpgradeMech(SaveData s, int id)
        {
            if (!CanUpgradeMech(s, id)) return false;
            int lv = s.MechLv[id];
            s.Meteor -= MechMeteorCost(lv);
            s.Copper -= MechCopperCost(lv);
            s.MechLv[id] = lv + 1;
            // 首次打造时若有空装配槽，自动装上省一次点击
            if (lv == 0 && EquippedMechSlotOf(s, id) < 0)
            {
                int open = OpenMechSlots(s);
                for (int i = 0; i < open; i++)
                    if (s.MechSlot[i] == 0) { s.MechSlot[i] = id + 1; break; }
            }
            return true;
        }

        public static int EquippedMechSlotOf(SaveData s, int id)
        {
            if (s.MechSlot == null) return -1;
            for (int i = 0; i < s.MechSlot.Length; i++)
                if (s.MechSlot[i] == id + 1) return i;
            return -1;
        }

        public static bool ToggleEquipMech(SaveData s, int id)
        {
            if (id < 0 || id >= MechCount) return false;
            EnsureLordV2Arrays(s);
            if (s.MechLv[id] <= 0) return false;
            int cur = EquippedMechSlotOf(s, id);
            if (cur >= 0) { s.MechSlot[cur] = 0; return true; }
            int open = OpenMechSlots(s);
            if (open <= 0) return false;
            for (int i = 0; i < open; i++)
                if (s.MechSlot[i] == 0) { s.MechSlot[i] = id + 1; return true; }
            s.MechSlot[0] = id + 1; // 满槽时替换第 1 槽
            return true;
        }

        public static bool HasCastleDefenseRedDot(SaveData s)
        {
            if (!IsCastleDefenseUnlocked(s)) return false;
            for (int i = 0; i < MechCount; i++)
                if (CanUpgradeMech(s, i)) return true;
            return false;
        }

        /// <summary>广场大音箱光环最终伤害加成。</summary>
        public static float MechDrumDmgBonus(int lv) => lv <= 0 ? 0f : 0.068f + 0.012f * lv;

        /// <summary>钢板护村墙格挡概率。</summary>
        public static float MechShieldBlockChance(int lv) => lv <= 0 ? 0f : 0.072f + 0.008f * lv;

        // ============================================================
        // 4. 老存档无损迁移 & 数组补齐
        // ============================================================

        static void EnsureLordV2Arrays(SaveData s)
        {
            s.WeaponSkinMask |= 1;
            if (s.WeaponSkin < 0 || s.WeaponSkin >= WeaponSkinCount || !HasWeaponSkin(s, s.WeaponSkin))
                s.WeaponSkin = 0;
            s.LordSkinMask |= 1;
            if (s.LordSkin < 0 || s.LordSkin >= LordSkinCount || !HasLordSkin(s, s.LordSkin))
                s.LordSkin = 0;
            s.CloakAffix = Fit(s.CloakAffix, EquipPresetCount * CloakSlotsMax);
            s.CloakLock = Fit(s.CloakLock, EquipPresetCount);
            s.MechLv = Fit(s.MechLv, MechCount);
            s.MechSlot = Fit(s.MechSlot, MechSlotMax);
        }

        /// <summary>将旧版「天赋树 + 纯数值披风 + 杏黄旗」无损迁入 2.0 架构（幂等，只执行一次）。</summary>
        public static void NormalizeLordV2(SaveData s)
        {
            EnsureLordV2Arrays(s);

            if (s.LordV2Migrated == 0)
            {
                s.LordV2Migrated = 1;

                // 1) 老天赋树：按已点节点退还铜钱（避免与新版左轨修为双算或亏损），并按每 3 格折算提升 PageLv
                if (s.Talent > 0)
                {
                    int spentCopper = 0;
                    for (int i = 1; i <= s.Talent; i++) spentCopper += TalentCost(i);
                    int targetPage = Math.Min(PageMax, Math.Max(s.PageLv, s.Talent / 3));
                    int pageDiff = targetPage - s.PageLv;
                    s.PageLv = targetPage;
                    // 若折算提升低于原天赋投入，退还 60% 铜钱
                    int refund = Math.Max(0, spentCopper - pageDiff * 500);
                    s.Copper += refund;
                    s.Talent = 0;
                }

                // 2) 老披风 + 老杏黄旗 → 新版天罡战氅（经验 + 词条 + 罡风护主技）
                int estExp = 0;
                for (int lv = 0; lv < s.CloakLv; lv++) estExp += 180 + 120 * lv;
                estExp += s.FlagLv * 320;
                if (estExp > s.CloakExp) s.CloakExp = estExp;
                if (s.CloakSkillLv <= 0) s.CloakSkillLv = Math.Max(s.FlagLv, s.CloakLv > 0 ? 1 : 0);

                // 老杏黄旗词条映射到披风方案 0
                if (s.FlagAffix != null)
                {
                    int openSlots = CloakSlots(CloakTier(s));
                    for (int i = 0; i < Math.Min(s.FlagAffix.Length, CloakSlotsMax); i++)
                    {
                        if (s.FlagAffix[i] <= 0 || s.CloakAffix[i] > 0) continue;
                        int v = s.FlagAffix[i] - 1;
                        int oldKind = v / 4;
                        int oldQ = Math.Min(CloakRarityCount - 1, v % 4);
                        int newKind = oldKind == 0 ? 2 : (oldKind == 1 || oldKind == 2) ? 3
                            : oldKind == 3 ? 5 : oldKind == 4 ? 0 : oldKind == 5 ? 8
                            : Math.Min(CloakKindCount - 1, 9 + (oldKind - 6));
                        s.CloakAffix[i] = newKind * CloakRarityCount + oldQ + 1;
                    }
                    s.CloakLock[0] = s.FlagLock & ((1 << openSlots) - 1);
                }

                // 3) 老杏黄旗等级 → 自动解锁村口机关「杏黄大旗」并继承等级
                if (s.FlagLv > 0 && s.MechLv[MechFlag] < s.FlagLv)
                {
                    s.MechLv[MechFlag] = Math.Min(MechMaxLv, s.FlagLv);
                    if (EquippedMechSlotOf(s, MechFlag) < 0) s.MechSlot[0] = MechFlag + 1;
                }
            }

            // 达到第 10 关且防线尚未拥有任何机关时，免费赠送 Lv.1「杏黄大旗」并装配，立即可体验
            if (s.Cleared >= MechSlotUnlockCleared[0] && !AnyMechOwned(s))
            {
                s.MechLv[MechFlag] = 1;
                s.MechSlot[0] = MechFlag + 1;
            }

            // 确保已开始洗炼或升阶后的披风槽位有有效词条（新号首次洗炼前保持空位，首次洗炼激活首条词条）
            int curTier = CloakTier(s);
            s.CloakLv = curTier;
            if (s.CloakExp > 0 || curTier > 1)
            {
                int curSlots = CloakSlots(curTier);
                var initRng = new Rng(20261202 + s.Cleared * 37);
                for (int p = 0; p < EquipPresetCount; p++)
                {
                    int off = p * CloakSlotsMax;
                    for (int i = 0; i < curSlots; i++)
                        if (s.CloakAffix[off + i] == 0) s.CloakAffix[off + i] = RollCloakAffix(curTier, initRng);
                }
            }
        }

        // ============================================================
        // 5. 汇总新体系进战斗 Loadout（武器幻化 / 披风 / 村口机关）
        // ============================================================

        static void ApplyLordV2(SaveData s, Loadout lo)
        {
            // 1) 村长等级真实轻加成（Lv.2 起每级 +2 攻击、+1.5% 防线生命）
            int lordLv = LordLevel(s, out _);
            int lordBonus = Math.Max(0, lordLv - 1);
            lo.Atk += 2f * lordBonus;
            lo.WallMul += 0.015f * lordBonus;

            // 2) 武器幻化收集攻击 + 华服法相收集攻击/寨墙 + 穿戴 ID
            lo.Atk += WeaponSkinCollectAtk(s);
            lo.WeaponSkin = HasWeaponSkin(s, s.WeaponSkin) ? s.WeaponSkin : 0;
            LordSkinCollectBonus(s, out int lsAtk, out float lsWall);
            lo.Atk += lsAtk;
            lo.WallMul += lsWall;
            lo.LordSkin = HasLordSkin(s, s.LordSkin) ? s.LordSkin : 0;

            // 3) 披风品阶底座（墙血 + 独立全局终伤）+ 当前方案词条 + 罡风护主技
            int tier = CloakTier(s);
            lo.WallMul += CloakTierWall(tier);
            lo.DmgMul += CloakTierDmg(tier);
            if (s.CloakSkillLv > 0)
            {
                lo.FlagStun = Math.Max(lo.FlagStun, CloakSkillStun(s.CloakSkillLv));
                lo.CloakShieldPct = CloakSkillShieldPct(s.CloakSkillLv);
            }
            int openCloak = CloakSlots(tier);
            for (int i = 0; i < openCloak; i++)
            {
                if (!CloakAffixOf(s, i, out int ck, out int cr)) continue;
                float v = CloakValue(ck, cr);
                switch (ck)
                {
                    case 0: lo.MainStageDmg += v; break; // 进玩法/特效独立乘区（主线生效）
                    case 1: lo.CritDmg += v; break;
                    case 2: lo.DmgMul += v; break;
                    case 3: lo.EliteDmg += v; lo.BossDmg += v; break;
                    case 4: lo.ArmorPen += v; break;
                    case 5: lo.WallMul += v; break;
                    case 6: lo.WallReflectPct += v; break;
                    case 7: lo.WallWaveHealPct += v; break;
                    case 8: lo.Crit += v; break;
                    default: lo.RoleDmg[ck - 9] += v; break;
                }
            }
            lo.ArmorPen = Math.Min(0.65f, lo.ArmorPen);
            lo.WallWaveHealPct = Math.Min(0.25f, lo.WallWaveHealPct);

            // 4) 防线 · 幸福村机关（收集已装配机关 + 光环即刻入池）
            int openMech = OpenMechSlots(s);
            var ids = new List<int>(openMech);
            var lvs = new List<int>(openMech);
            if (s.MechSlot != null && s.MechLv != null)
            {
                for (int i = 0; i < openMech && i < s.MechSlot.Length; i++)
                {
                    int mid = s.MechSlot[i] - 1;
                    if (mid < 0 || mid >= MechCount || s.MechLv[mid] <= 0) continue;
                    int mlv = s.MechLv[mid];
                    ids.Add(mid);
                    lvs.Add(mlv);
                    if (mid == MechDrum)
                    {
                        lo.DmgMul += MechDrumDmgBonus(mlv);
                        if (mlv >= 10) lo.StartCoins += 30;
                    }
                }
            }
            lo.MechIds = ids.ToArray();
            lo.MechLvs = lvs.ToArray();
        }
    }
}
