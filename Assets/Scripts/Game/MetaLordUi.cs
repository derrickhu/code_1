using System;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>村长 2.0 界面：武器（装备守村手册+武器幻化）、披风（洗炼即升级+3套方案+罡风护主）、防线（幸福村6大机关）、法相预告。</summary>
    public static partial class MetaUi
    {
        static Color CloakQualColor(int r) =>
            r >= 4 ? Pal.Hex("E8453C") : r == 3 ? Pal.Hex("E89A1C") : r == 2 ? Pal.Hex("9B4EE0") : r == 1 ? Pal.Hex("3488D8") : Pal.Hex("2E9A54");

        // ============================================================
        // 1. 武器 · 装备守村手册（左轨残页修为 + 右轨8阶村委手册绝学） + 武器幻化
        // ============================================================

        public static void WeaponSword(Transform layer, Action changed = null, int subTab = 0)
        {
            float ph = Mathf.Min(1600, Ui.Height - Ui.SafeTop - 200);
            Modal(layer, "weaponSword", "武器 · 装备守村手册", new Vector2(980, ph), out var p, Pal.Hex("3B5B84"));
            float top = ph * 0.5f;

            // 顶部双段式胶囊切换栏（复刻游戏顶级凹槽滑块风格，彻底杜绝镂空边框）
            float segY = top - 92f;
            var segBg = Ui.Skin(p, "modal_well", new Vector2(900, 82), new Vector2(0, segY), 1f, null, "wSegTrack");
            segBg.raycastTarget = true;
            string[] tabs = { "装备守村手册", "武器幻化" };
            for (int i = 0; i < 2; i++)
            {
                bool on = i == subTab;
                float sx = (i - 0.5f) * 440f;
                int ci = i;
                bool red = i == 0 ? (Meta.CanPage(S) || Meta.CanTome(S)) : Meta.HasAnyWeaponSkinRedDot(S);
                if (on)
                {
                    var pill = Ui.Skin(p, "vtab_on", new Vector2(438, 68), new Vector2(sx, segY + 1f), 0.72f, null, "wt" + i);
                    Ui.Outlined(p, tabs[i], 30, Color.white, new Vector2(sx, segY + 2f), new Vector2(390, 52), Pal.Hex("0E4440"), 2.0f);
                    Ui.Tap(pill, () => { Sfx.Play(Snd.Tab, 0.8f); WeaponSword(layer, changed, ci); });
                    if (red) Dot(pill.transform, new Vector2(194, 24));
                }
                else
                {
                    var hit = Ui.Box(p, new Vector2(438, 68), new Vector2(sx, segY), new Color(0, 0, 0, 0), Art.White, "wt" + i);
                    Ui.Label(p, tabs[i], 28, WarmSub, new Vector2(sx, segY), new Vector2(390, 52), TextAnchor.MiddleCenter, Fonts.Heavy);
                    Ui.Tap(hit, () => { Sfx.Play(Snd.Tab, 0.8f); WeaponSword(layer, changed, ci); });
                    if (red) Dot(hit.transform, new Vector2(194, 24));
                    if (i == 1) GuideAnchor.Bind(hit.transform, "weapon_tab_skin");
                }
            }

            if (subTab == 0) BuildWeaponTomeBody(layer, p, top, changed);
            else BuildWeaponSkinBody(layer, p, top, changed);
        }

        static void BuildWeaponTomeBody(Transform layer, Transform p, float top, Action changed)
        {
            var lo = Meta.BuildLoadout(S);
            var skin = Meta.WeaponSkins[Mathf.Clamp(lo.WeaponSkin, 0, Meta.WeaponSkinCount - 1)];

            // 顶部扩音声波总览黑底条
            Ui.Skin(p, "dark", new Vector2(900, 126), new Vector2(0, top - 210), 1f);
            Ui.Outlined(p, $"{Defs.LordSkillName}（{skin.Name}）：每 {lo.LordCd:0.#} 秒 · {lo.LordPct * 100:0}% 攻 · 连斩 {lo.LordHits} 道",
                27, Pal.Champagne, new Vector2(0, top - 186), new Vector2(860, 42), Pal.Ink, 1.8f);
            Meta.PageMilestoneSum(S.PageLv, out var pWall, out var pCoins, out var pDmg);
            Ui.Label(p, $"守村手册底座：攻击 +{Meta.PageAtk(S.PageLv):0}   防线 +{pWall * 100:0}%   开局金币 +{pCoins}   终伤 +{pDmg * 100:0}%",
                21, Pal.Hex("E8F2FA"), new Vector2(0, top - 234), new Vector2(860, 36), TextAnchor.MiddleCenter, Fonts.Bold);

            // 左轨 · 守村手册修为（村委手册残页 + 金币）
            float y = top - 306f;
            Ui.Label(p, "左轨 · 守村手册修为", 28, WarmTitle, new Vector2(-280, y), new Vector2(340, 40), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(p, $"Lv.{S.PageLv}/{Meta.PageMax}", 26, Pal.Azure, new Vector2(340, y), new Vector2(200, 40), TextAnchor.MiddleRight, Fonts.Heavy);

            var up = Ui.Rect(p, "upper");
            up.anchoredPosition = new Vector2(0, y - 134);
            up.sizeDelta = new Vector2(900, 206);
            Ui.Skin(up, "row", new Vector2(900, 206), Vector2.zero, 0.72f);
            Slot(up, "slot_blue", 122, new Vector2(-360, 4));
            Ui.Icon(up, "ic_page", 86, new Vector2(-360, 6));
            OneLine(Ui.Label(up, $"每级：攻击力 +{Meta.PageAtkPerLv:0}，{Defs.LordSkillName}伤害 +{Meta.PageLord * 100:0}%", 23, Pal.Cream,
                new Vector2(34, 62), new Vector2(640, 38), TextAnchor.MiddleLeft, Fonts.Bold));
            OneLine(Ui.Label(up, Meta.PageNextMilestoneText(S.PageLv), 21, Pal.Champagne,
                new Vector2(34, 20), new Vector2(640, 36), TextAnchor.MiddleLeft, Fonts.Bold));
            if (S.PageLv < Meta.PageMax)
            {
                int pc = Meta.PageCost(S.PageLv), cc = Meta.PageCopper(S.PageLv);
                OneLine(Ui.Label(up, $"村委手册残页 {Ui.Num(S.Pages)}/{pc}    金币 {Ui.Num(S.Copper)}/{Ui.Num(cc)}", 21,
                    S.Pages >= pc && S.Copper >= cc ? Pal.Hex("6EE89A") : Pal.Hex("FF746A"),
                    new Vector2(-42, -48), new Vector2(490, 38), TextAnchor.MiddleLeft, Fonts.Bold));
                bool can = Meta.CanPage(S);
                var b = Ui.Btn(up, "研读", new Vector2(180, 82), new Vector2(336, -34), can ? Pal.Azure : Pal.Slate, () =>
                {
                    float before = Meta.TeamPower(S);
                    if (!Meta.LearnPage(S))
                    {
                        Sfx.Play(Snd.Deny);
                        Ui.Toast(S.Pages < pc ? "村委手册残页不足：关卡宝箱与巡村获取" : "金币不足", 200);
                        return;
                    }
                    Save();
                    Sfx.Play(Snd.Unlock, 0.8f);
                    WeaponSword(layer, changed, 0);
                    MetaFx.StatUp(layer, "战力", before, Meta.TeamPower(S));
                    changed?.Invoke();
                }, 32);
                if (can) Dot(b, new Vector2(82, 32));
            }
            else
                Ui.Outlined(up, "修为已臻圆满", 28, Pal.Champagne, new Vector2(326, -34), new Vector2(220, 44), Pal.Ink, 1.8f);

            // 右轨 · 村委手册绝学（8 节点可滚动列表）
            float y2 = y - 268f;
            Ui.Label(p, "右轨 · 村委手册绝学（8 阶质变）", 28, WarmTitle, new Vector2(-200, y2), new Vector2(500, 40), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(p, $"村委手册 {S.Tomes}", 24, Pal.Azure, new Vector2(330, y2), new Vector2(240, 40), TextAnchor.MiddleRight, Fonts.Heavy);

            const float rowStep = 124f;
            float listTop = y2 - 34f;
            float listBot = -top + 38f;
            float contentH = Mathf.Max(listTop - listBot, Meta.TomeNodes.Length * rowStep + 28f);
            var content = ScrollList(p, 900f, listTop, listBot, contentH, 0f, true);
            for (int i = 0; i < Meta.TomeNodes.Length; i++)
            {
                var nd = Meta.TomeNodes[i];
                bool on = i < S.TomeNodes, next = i == S.TomeNodes;
                var r = TopChild(content, "tn" + i, -64f - i * rowStep, new Vector2(868, 112));
                Ui.Skin(r, on ? "row_claim" : next ? "row" : "row_done", new Vector2(868, 112), Vector2.zero, 0.72f);
                MetaFx.Hex(r, "ic_tome", 80, new Vector2(-368, 0), !on && !next, on ? 4 : 2);
                Ui.Label(r, $"{i + 1}. {nd.Name}", 26, on ? Pal.Champagne : WarmTitle, new Vector2(-60, 22), new Vector2(490, 36), TextAnchor.MiddleLeft, Fonts.Heavy);
                var dt = Ui.Label(r, nd.Desc, 19, WarmSub, new Vector2(-60, -18), new Vector2(490, 44), TextAnchor.MiddleLeft, Fonts.Bold);
                dt.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (on)
                {
                    Check(r, new Vector2(288, 0), 32);
                    Ui.Label(r, "已参悟", 23, Pal.Champagne, new Vector2(352, 0), new Vector2(120, 38), TextAnchor.MiddleLeft, Fonts.Heavy);
                }
                else if (next)
                {
                    bool can = Meta.CanTome(S);
                    var b = Ui.Btn(r, $"参悟 {nd.Cost}", new Vector2(194, 76), new Vector2(320, 0), can ? Pal.Gold : Pal.Slate, () =>
                    {
                        float before = Meta.TeamPower(S);
                        if (!Meta.LearnTome(S))
                        {
                            Sfx.Play(Snd.Deny);
                            Ui.Toast("村委手册不足：逢 5、10 关满血宝箱获取", 200);
                            return;
                        }
                        Save();
                        Sfx.Play(Snd.Unlock);
                        WeaponSword(layer, changed, 0);
                        MetaFx.TalentUp(layer, "ic_tome", nd.Name);
                        MetaFx.StatUp(layer, "战力", before, Meta.TeamPower(S));
                        changed?.Invoke();
                    }, 26, "ic_tome");
                    if (can) Dot(b, new Vector2(86, 30));
                }
                else
                    Ui.Label(r, $"需 {nd.Cost} 本", 21, WarmSub, new Vector2(330, 0), new Vector2(180, 36), TextAnchor.MiddleCenter, Fonts.Bold);
            }
        }

        static void BuildWeaponSkinBody(Transform layer, Transform p, float top, Action changed)
        {
            int colAtk = Meta.WeaponSkinCollectAtk(S);
            int ownedCnt = 0;
            for (int i = 0; i < Meta.WeaponSkinCount; i++) if (Meta.HasWeaponSkin(S, i)) ownedCnt++;

            // 顶部精炼数据横幅：突出「已收集数量」与「收集总攻」两大核心锚点
            Ui.Skin(p, "dark", new Vector2(900, 118), new Vector2(0, top - 204), 1f);
            Badge(p, $"已收集 {ownedCnt}/{Meta.WeaponSkinCount}", Pal.Hex("2E6B9E"), new Vector2(168, 42), new Vector2(-334, top - 182), 20);
            Ui.Outlined(p, $"收集永久加成：全局攻击 +{colAtk}", 29, Pal.Champagne,
                new Vector2(84, top - 182), new Vector2(610, 44), Pal.Ink, 1.8f, TextAnchor.MiddleLeft);
            Ui.Label(p, "收集攻击永久叠加生效；穿戴即可切换「全村集合」扩音声波形态与元素特效", 20, Pal.Hex("D6E8F8"),
                new Vector2(0, top - 230), new Vector2(856, 34), TextAnchor.MiddleCenter, Fonts.Bold);

            // 严格品质阶梯：初始蓝 -> 15关史诗紫 -> 35关传说橙 -> 60关绝世红 -> 150关星核至尊
            string[] slotSkins = { "slot_blue", "slot_purple", "slot_orange", "slot_red", "slot_red" };
            string[] tierTags = { "初始", "史诗", "传说", "绝世", "星核" };
            Color[] tierCols = { Pal.Hex("2E7DC4"), Pal.Hex("8A44CC"), Pal.Hex("D87414"), Pal.Hex("CE2C36"), Pal.Hex("C88612") };
            Color[] tagCols = { Pal.Hex("2B88A8"), Pal.Hex("2484C8"), Pal.Hex("D44B26"), Pal.Hex("A83268"), Pal.Hex("B85814") };

            const float cardH = 224f;
            const float cardStep = 240f;
            float listTop = top - 280f;
            float listBot = -top + 38f;
            float contentH = Mathf.Max(listTop - listBot, Meta.WeaponSkins.Length * cardStep + 34f);
            var content = ScrollList(p, 900f, listTop, listBot, contentH, 0f, true);

            bool boundWeaponSkinClaim = false;
            for (int i = 0; i < Meta.WeaponSkins.Length; i++)
            {
                var d = Meta.WeaponSkins[i];
                bool owned = Meta.HasWeaponSkin(S, d.Id);
                bool eq = S.WeaponSkin == d.Id;
                bool canFree = Meta.CanFreeUnlockWeaponSkin(S, d.Id);
                Color tint = Pal.Hex(d.TintHex);

                var r = TopChild(content, "ws" + i, -122f - i * cardStep, new Vector2(868, cardH));
                Ui.Skin(r, eq ? "row_claim" : "row", new Vector2(868, cardH), Vector2.zero, 0.72f);

                // 左区：严格品质雕花框（蓝->紫->橙->红）+ 品质角标 + 元素柔光 + 定制高清神剑
                Slot(r, slotSkins[i], 144, new Vector2(-340, 8));
                Ui.Box(r, new Vector2(126, 126), new Vector2(-340, 8), tint.A(owned ? 0.34f : 0.16f), Art.SoftDot);
                var ic = Ui.Icon(r, d.Icon, 108, new Vector2(-340, 10));
                ic.color = owned ? Color.white : new Color(0.66f, 0.68f, 0.74f, 0.90f);
                Badge(r, tierTags[i], tierCols[i], new Vector2(84, 28), new Vector2(-340, -68), 16);

                // 中区上行（y=+68）：武器名 + 副称（左侧限宽，绝不与右侧收集攻徽章重叠）
                OneLine(Ui.Label(r, $"{d.Name}  <color=#9BB5D4>· {d.Title}</color>", 26, WarmTitle,
                    new Vector2(-96, 68), new Vector2(310, 38), TextAnchor.MiddleLeft, Fonts.Heavy));
                if (d.CollectAtk > 0)
                    Badge(r, $"收集 攻+{d.CollectAtk}", Pal.Hex("C87616"), new Vector2(146, 36), new Vector2(138, 68), 18);
                else
                    Badge(r, "初始武器", Pal.Hex("6D8296"), new Vector2(124, 34), new Vector2(148, 68), 18);

                // 中区核心特性槽（y=+2，独立暖底框，机制标签 + 简明效果，视觉层次一目了然）
                var fxBox = Ui.Box(r, new Vector2(466, 70), new Vector2(-22, 2), eq ? Pal.Hex("F5E8C2") : Pal.Hex("EFEBE2"), Art.RoundedSmall);
                Badge(fxBox.transform, d.Desc, tagCols[i], new Vector2(114, 34), new Vector2(-164, 0), 17);
                var et = Ui.Label(fxBox.transform, d.EffectDesc, 16, Pal.Hex("2D2822"), new Vector2(64, 0), new Vector2(320, 66), TextAnchor.MiddleLeft, Fonts.Bold);
                et.horizontalOverflow = HorizontalWrapMode.Wrap;
                et.verticalOverflow = VerticalWrapMode.Truncate;
                et.resizeTextForBestFit = false;
                et.lineSpacing = 1.06f;

                // 中区底行（y=-68）：清晰状态/进度条
                string subTxt = owned
                    ? "✓ 已拥有 · 收集攻击永久生效"
                    : $"通关第 {d.FreeStage} 关免费领（当前 {S.Cleared}/{d.FreeStage}）";
                OneLine(Ui.Label(r, subTxt, 19, owned ? Pal.Hex("6EE89A") : WarmSub,
                    new Vector2(-22, -68), new Vector2(466, 32), TextAnchor.MiddleLeft, Fonts.Bold));

                // 右区：单颗居中操作按钮
                int cid = d.Id;
                if (eq)
                {
                    Badge(r, "穿戴中", Pal.GreenDeep, new Vector2(168, 62), new Vector2(324, 0), 25);
                }
                else if (owned)
                {
                    Ui.Btn(r, "穿戴", new Vector2(182, 78), new Vector2(324, 0), Pal.Azure, () =>
                    {
                        Meta.EquipWeaponSkin(S, cid);
                        Save();
                        if (!Meta.HasGuideFlag(S, Meta.GF_FreeSkin)) GuideCtrl.NotifySoftAction(Meta.GF_FreeSkin);
                        Sfx.Play(Snd.Unlock, 0.8f);
                        WeaponSword(layer, changed, 1);
                        Ui.Toast($"已幻化武器：{d.Name}", 180);
                        changed?.Invoke();
                    }, 28);
                }
                else if (canFree)
                {
                    var b = Ui.Btn(r, "免费领", new Vector2(182, 78), new Vector2(324, 0), Pal.Gold, () =>
                    {
                        float before = Meta.TeamPower(S);
                        Meta.UnlockWeaponSkin(S, cid);
                        Save();
                        if (!Meta.HasGuideFlag(S, Meta.GF_FreeSkin)) GuideCtrl.NotifySoftAction(Meta.GF_FreeSkin);
                        Sfx.Play(Snd.Jackpot, 0.7f);
                        WeaponSword(layer, changed, 1);
                        MetaFx.StatUp(layer, "战力", before, Meta.TeamPower(S));
                        changed?.Invoke();
                    }, 28);
                    Dot(b, new Vector2(80, 32));
                    if (!boundWeaponSkinClaim) { GuideAnchor.Bind(b, "skin_free_claim"); boundWeaponSkinClaim = true; }
                }
                else
                {
                    bool canBuy = S.Ingots >= d.IngotCost;
                    Ui.Btn(r, $"{d.IngotCost}", new Vector2(182, 78), new Vector2(324, 0), canBuy ? Pal.Gold : Pal.Slate, () =>
                    {
                        float before = Meta.TeamPower(S);
                        if (!Meta.UnlockWeaponSkin(S, cid))
                        {
                            Sfx.Play(Snd.Deny);
                            Ui.Toast($"星钻不足，或通关第 {d.FreeStage} 关免费解锁", 200);
                            return;
                        }
                        Save();
                        Sfx.Play(Snd.Jackpot, 0.7f);
                        WeaponSword(layer, changed, 1);
                        MetaFx.StatUp(layer, "战力", before, Meta.TeamPower(S));
                        changed?.Invoke();
                    }, 28, "ic_ingot");
                }
            }
        }

        // ============================================================
        // 2. 披风 · 天罡防风衣（洗炼即升级 1..10 阶 + 3 套方案 + 罡风护主）
        // ============================================================

        public static void Cloak(Transform layer, Action changed = null)
        {
            float ph = Mathf.Min(1640, Ui.Height - Ui.SafeTop - 180);
            Modal(layer, "cloak", "披风 · 天罡防风衣", new Vector2(980, ph), out var p, Pal.Hex("2C6E9E"));
            float top = ph * 0.5f;

            int tier = Meta.CloakTier(S);
            int openSlots = Meta.CloakSlots(tier);
            string tierName = Meta.CloakTierNames[Mathf.Clamp(tier - 1, 0, Meta.CloakTierNames.Length - 1)];

            // 1) 顶部披风品阶与洗炼经验条
            Ui.Skin(p, "dark", new Vector2(900, 232), new Vector2(0, top - 166), 1f);
            Ui.Box(p, new Vector2(204, 204), new Vector2(-334, top - 166), Pal.Azure.A(0.36f), Art.SoftDot);
            var ic = Ui.Icon(p, "eq_cloak", 168, new Vector2(-334, top - 164));
            Tween.Run(ic, 999f, k => ic.rectTransform.anchoredPosition = new Vector2(-334, top - 164 + 4f * Mathf.Sin(k * 999f * 2.2f)));

            Ui.Outlined(p, $"{tierName} · {tier}阶/{Meta.CloakTierMax}阶", 33, Pal.Champagne,
                new Vector2(66, top - 96), new Vector2(560, 44), Pal.Ink, 1.8f, TextAnchor.MiddleLeft);
            Ui.Label(p, $"品阶底座：防线生命 <color=#7CE898>+{Meta.CloakTierWall(tier) * 100:0}%</color>   全局终伤 <color=#7CE898>+{Meta.CloakTierDmg(tier) * 100:0.#}%</color>",
                22, Pal.Hex("EAF4FC"), new Vector2(66, top - 144), new Vector2(560, 36), TextAnchor.MiddleLeft, Fonts.Bold);

            int curBase = Meta.CloakTierExp[tier - 1];
            int nxtExp = Meta.CloakNextExp(tier);
            float frac = tier >= Meta.CloakTierMax ? 1f : Mathf.Clamp01((S.CloakExp - curBase) / (float)Mathf.Max(1, nxtExp - curBase));
            string expTxt = tier >= Meta.CloakTierMax ? "已达不朽满阶" : $"洗炼经验 {S.CloakExp}/{nxtExp}（洗炼自动升阶）";
            Bar(p, new Vector2(66, top - 194), new Vector2(548, 30), frac, Pal.Hex("4AB8F0"), expTxt);

            Ui.Label(p, $"已开词条槽 {openSlots}/{Meta.CloakSlotsMax} · 升阶显著提升传说/不朽词条概率",
                19, Pal.Hex("FFE69E"), new Vector2(66, top - 242), new Vector2(560, 32), TextAnchor.MiddleLeft, Fonts.Bold);

            // 2) 独立标题行 + 满宽 6 方案大热区切换栏（136×58 拇指舒适热区，零缩字零拥挤）
            float hdrY = top - 304f;
            var cloakLbl = Ui.Label(p, "披风词条（可叠加 · 随配装方案独立保存）", 24, WarmTitle, new Vector2(0, hdrY), new Vector2(890, 38), TextAnchor.MiddleLeft, Fonts.Heavy);
            cloakLbl.resizeTextForBestFit = false;
            float barY = top - 358f;
            for (int pi = 0; pi < Meta.EquipPresetCount; pi++)
            {
                bool on = pi == S.EquipPreset;
                float px = -370f + pi * 148f;
                var btn = Ui.Pill(p, new Vector2(136f, 58f), new Vector2(px, barY), on ? Ui.PillStyle.Gold : Ui.PillStyle.Obsidian, "cp" + pi);
                Ui.Outlined(btn.transform, $"方案 {pi + 1}", 22, on ? Pal.Hex("FFF8DC") : Pal.Hex("D8E6F2"), Vector2.zero, new Vector2(118, 42), Pal.Ink, 1.4f);
                int cpi = pi;
                Ui.Tap(btn, () =>
                {
                    if (S.EquipPreset == cpi) return;
                    Meta.SwitchEquipPreset(S, cpi);
                    Save();
                    Sfx.Play(Snd.Tab, 0.8f);
                    Cloak(layer, changed);
                    changed?.Invoke();
                }, btn.transform);
            }

            // 3) 5 条披风词条行
            const float rowStep = 86f;
            int[] unlockTiers = { 1, 2, 3, 5, 7 };
            for (int i = 0; i < Meta.CloakSlotsMax; i++)
            {
                var r = Ui.Rect(p, "ca" + i);
                r.anchoredPosition = new Vector2(0, barY - 82f - i * rowStep);
                r.sizeDelta = new Vector2(900, 78);
                bool slotOpen = i < openSlots;
                bool hasAffix = slotOpen && Meta.CloakAffixOf(S, i, out _, out _);
                Ui.Skin(r, slotOpen ? "row" : "row_done", new Vector2(900, 78), Vector2.zero, 0.72f);
                if (hasAffix)
                {
                    Meta.CloakAffixOf(S, i, out int k, out int rar);
                    Badge(r, Meta.CloakRarityNames[rar], CloakQualColor(rar), new Vector2(110, 42), new Vector2(-372, 0), 21);
                    Ui.Label(r, Meta.CloakAffixText(k, rar, true), 25, Pal.Cream, new Vector2(-18, 0), new Vector2(560, 44), TextAnchor.MiddleLeft, Fonts.Bold);
                    bool locked = Meta.IsCloakSlotLocked(S, i);
                    var lkHit = Ui.Box(r, new Vector2(62, 62), new Vector2(394, 0), new Color(0, 0, 0, 0), Art.White, "lockHit");
                    var lk = Ui.Icon(lkHit.transform, "ic_lock", 48, Vector2.zero);
                    lk.raycastTarget = false;
                    lk.color = locked ? Color.white : new Color(0.55f, 0.55f, 0.58f, 0.38f);
                    int si = i;
                    Ui.Tap(lkHit, () =>
                    {
                        Meta.ToggleCloakLock(S, si);
                        Save();
                        Sfx.Play(Snd.Tap, 0.7f);
                        Cloak(layer, changed);
                    }, lkHit.transform);
                }
                else if (slotOpen)
                {
                    Ui.Label(r, "已开启 · 点击下方「洗炼披风」激活首条词条", 22, WarmSub, Vector2.zero, new Vector2(740, 38), TextAnchor.MiddleCenter, Fonts.Bold);
                }
                else
                {
                    Ui.Label(r, $"披风达到 {unlockTiers[i]} 阶自动解锁（继续洗炼累积经验）", 21, WarmSub, Vector2.zero, new Vector2(740, 38), TextAnchor.MiddleCenter, Fonts.Bold);
                }
            }

            // 4) 洗炼按钮行
            float washY = barY - 82f - Meta.CloakSlotsMax * rowStep - 16f;
            int wCost = Meta.CloakWashCost(S);
            OneLine(Ui.Label(p, $"防弹布 {Ui.Num(S.Silk)}/{wCost}（点锁保留词条，洗炼同步升阶）", 21,
                S.Silk >= wCost ? Pal.Hex("6EE89A") : Pal.Hex("FF746A"), new Vector2(-124, washY), new Vector2(560, 40), TextAnchor.MiddleLeft, Fonts.Bold));
            bool canWash = Meta.CanWashCloak(S);
            var wb = Ui.Btn(p, "洗炼披风", new Vector2(256, 84), new Vector2(318, washY), canWash ? Pal.Azure : Pal.Slate, () =>
            {
                float before = Meta.TeamPower(S);
                int prevTier = Meta.CloakTier(S);
                if (!Meta.WashCloak(S, new Rng(Environment.TickCount)))
                {
                    Sfx.Play(Snd.Deny);
                    Ui.Toast(S.Silk < wCost ? "防弹布不足：关卡宝箱、巡村、集市获取" : "至少保留 1 条未锁定词条", 200);
                    return;
                }
                Save();
                Sfx.Play(Snd.Merge, 0.85f);
                Cloak(layer, changed);
                if (Meta.CloakTier(S) > prevTier)
                    Ui.Toast($"天罡防风衣进阶至 {Meta.CloakTier(S)} 阶【{Meta.CloakTierNames[Meta.CloakTier(S) - 1]}】！", 220);
                MetaFx.StatUp(layer, "战力", before, Meta.TeamPower(S));
                changed?.Invoke();
            }, 30, "ic_silk");
            if (canWash) Dot(wb, new Vector2(114, 34));

            // 5) 底部披风特技「罡风护主」卡（升级不加洗炼经验）
            float skY = -top + 132f;
            var sk = Ui.Rect(p, "cloakSkill");
            sk.anchoredPosition = new Vector2(0, skY);
            sk.sizeDelta = new Vector2(900, 194);
            Ui.Skin(sk, "modal_well", new Vector2(900, 194), Vector2.zero, 0.85f);
            Slot(sk, "slot_blue", 116, new Vector2(-364, 0));
            Ui.Icon(sk, "eq_cloak", 82, new Vector2(-364, 2));
            int slv = S.CloakSkillLv;
            Ui.Label(sk, $"披风特技 · 罡风护主  Lv.{slv}/{Meta.CloakSkillMax}", 25, WarmTitle, new Vector2(-28, 56), new Vector2(520, 36), TextAnchor.MiddleLeft, Fonts.Heavy);
            string skDesc = slv > 0
                ? $"防线首次跌破半血：震慑全场 {Meta.CloakSkillStun(slv):0.#} 秒（首领35%）并获 {Meta.CloakSkillShieldPct(slv) * 100:0.#}% 护盾"
                : "激活后，防线首次跌破半血触发全场震慑与百分比护盾救场";
            var skt = Ui.Label(sk, skDesc, 19, Pal.Hex("C8DDF4"), new Vector2(-28, 2), new Vector2(520, 56), TextAnchor.MiddleLeft, Fonts.Bold);
            skt.horizontalOverflow = HorizontalWrapMode.Wrap;
            skt.lineSpacing = 1.12f;
            if (slv < Meta.CloakSkillMax)
            {
                int sc = Meta.CloakSkillSilkCost(slv), cc = Meta.CloakSkillCopperCost(slv);
                OneLine(Ui.Label(sk, $"防弹布 {Ui.Num(S.Silk)}/{sc}   金币 {Ui.Num(S.Copper)}/{Ui.Num(cc)}（升技不加洗炼经验）",
                    18, S.Silk >= sc && S.Copper >= cc ? Pal.Hex("6EE89A") : Pal.Hex("FF746A"),
                    new Vector2(-28, -58), new Vector2(520, 32), TextAnchor.MiddleLeft, Fonts.Bold));
                bool canSk = Meta.CanUpgradeCloakSkill(S);
                var sb = Ui.Btn(sk, slv <= 0 ? "激活" : "升技", new Vector2(168, 82), new Vector2(336, 0), canSk ? Pal.Gold : Pal.Slate, () =>
                {
                    float before = Meta.TeamPower(S);
                    if (!Meta.UpgradeCloakSkill(S))
                    {
                        Sfx.Play(Snd.Deny);
                        Ui.Toast(S.Silk < sc ? "防弹布不足" : "金币不足", 200);
                        return;
                    }
                    Save();
                    Sfx.Play(Snd.Unlock, 0.85f);
                    Cloak(layer, changed);
                    MetaFx.StatUp(layer, "战力", before, Meta.TeamPower(S));
                    changed?.Invoke();
                }, 28);
                if (canSk) Dot(sb, new Vector2(72, 32));
            }
            else
                Ui.Outlined(sk, "特技已满级", 26, Pal.Champagne, new Vector2(330, 0), new Vector2(180, 42), Pal.Ink, 1.8f);
        }

        // ============================================================
        // 3. 防线 · 幸福村机关（3 装配槽 + 6 大村口防线机关）
        // ============================================================

        public static void CastleDefense(Transform layer, Action changed = null)
        {
            float ph = Mathf.Min(1640, Ui.Height - Ui.SafeTop - 180);
            Modal(layer, "castleDef", "防线 · 幸福村机关", new Vector2(980, ph), out var p, Pal.Hex("A86E1E"));
            float top = ph * 0.5f;

            bool unlocked = Meta.IsCastleDefenseUnlocked(S);
            int openSlots = Meta.OpenMechSlots(S);
            int equippedCnt = 0;
            if (S.MechSlot != null)
                for (int i = 0; i < Math.Min(openSlots, S.MechSlot.Length); i++)
                    if (S.MechSlot[i] > 0) equippedCnt++;

            // 1) 顶部 3 个防线装配槽（实心底板 + 清晰状态层级）
            Ui.Skin(p, "dark", new Vector2(900, 218), new Vector2(0, top - 158), 1f);
            Ui.Outlined(p, unlocked
                    ? $"已装配 {equippedCnt}/{openSlots} 槽 · 玄铁 {S.Meteor}（主动机关战内点按释放）"
                    : $"通关主线第 {Meta.MechSlotUnlockCleared[0]} 关开启村口防线",
                24, Pal.Champagne, new Vector2(0, top - 82), new Vector2(860, 38), Pal.Ink, 1.6f);

            for (int i = 0; i < Meta.MechSlotMax; i++)
            {
                float sx = (i - 1) * 276f;
                bool open = i < openSlots;
                int mid = open && S.MechSlot != null && i < S.MechSlot.Length ? S.MechSlot[i] - 1 : -1;
                var cell = Ui.Rect(p, "ms" + i);
                cell.anchoredPosition = new Vector2(sx, top - 180);
                cell.sizeDelta = new Vector2(256, 128);
                Ui.Skin(cell, !open ? "row_done" : mid >= 0 ? "row_claim" : "row", new Vector2(256, 128), Vector2.zero, 0.72f);
                if (!open)
                {
                    Ui.Icon(cell, "ic_lock", 44, new Vector2(0, 18));
                    Ui.Label(cell, $"第 {Meta.MechSlotUnlockCleared[i]} 关解锁", 20, Pal.Hex("7C766E"), new Vector2(0, -34), new Vector2(236, 32), TextAnchor.MiddleCenter, Fonts.Bold);
                }
                else if (mid >= 0 && mid < Meta.MechCount)
                {
                    // 选中态叠加四季鎏金四角框，不镂空！
                    Ui.Skin(cell, "forge_sel", new Vector2(262, 134), Vector2.zero, 0.85f);
                    var d = Meta.CastleMechs[mid];
                    int lv = S.MechLv[mid];
                    Slot(cell, "slot_orange", 76, new Vector2(-78, 0));
                    Ui.Icon(cell, d.Icon, 54, new Vector2(-78, 2));
                    OneLine(Ui.Label(cell, d.Name, 22, WarmTitle, new Vector2(40, 20), new Vector2(154, 34), TextAnchor.MiddleLeft, Fonts.Heavy));
                    OneLine(Ui.Label(cell, $"Lv.{lv} · {d.Tag}", 17, Pal.Champagne, new Vector2(40, -18), new Vector2(154, 28), TextAnchor.MiddleLeft, Fonts.Bold));
                    int capMid = mid;
                    Ui.Tap(cell.GetComponentInChildren<Image>(), () =>
                    {
                        Meta.ToggleEquipMech(S, capMid);
                        Save();
                        Sfx.Play(Snd.Tap, 0.8f);
                        CastleDefense(layer, changed);
                        changed?.Invoke();
                    }, cell);
                }
                else
                {
                    Ui.Label(cell, "+", 36, Pal.Hex("A69E90"), new Vector2(0, 16), new Vector2(60, 44), TextAnchor.MiddleCenter, Fonts.Heavy);
                    Ui.Label(cell, $"槽位 {i + 1} · 可装配", 19, Pal.Hex("7C7466"), new Vector2(0, -28), new Vector2(228, 32), TextAnchor.MiddleCenter, Fonts.Bold);
                }
            }

            // 2) 下区：6 大村口防线机关列表（黄金三段严格不重叠布局，底部留足呼吸空间）
            const float cardH = 228f;
            const float rowStep = 244f;
            float listTop = top - 284f;
            float listBot = -top + 38f;
            float contentH = Mathf.Max(listTop - listBot, Meta.MechCount * rowStep + 40f);
            var content = ScrollList(p, 900f, listTop, listBot, contentH, 0f, true);

            bool boundDefAct = false;
            for (int i = 0; i < Meta.MechCount; i++)
            {
                var d = Meta.CastleMechs[i];
                int lv = S.MechLv != null && i < S.MechLv.Length ? S.MechLv[i] : 0;
                bool eq = Meta.EquippedMechSlotOf(S, i) >= 0;
                Color tagCol = Pal.Hex(d.TintHex);

                var r = TopChild(content, "mech" + i, -122f - i * rowStep, new Vector2(868, cardH));
                Ui.Skin(r, eq ? "row_claim" : lv > 0 ? "row" : "row_done", new Vector2(868, cardH), Vector2.zero, 0.72f);

                // 左区：雕花槽 + 机关图标 + 机制类型胶囊
                Slot(r, eq ? "slot_orange" : lv > 0 ? "slot_purple" : "slot_wood", 122, new Vector2(-350, 18));
                var ic = Ui.Icon(r, d.Icon, 82, new Vector2(-350, 20));
                if (lv <= 0) ic.color = new Color(0.68f, 0.68f, 0.72f, 0.92f);
                Badge(r, d.Tag, tagCol, new Vector2(128, 34), new Vector2(-350, -68), 17);

                // 中区上行（y=+72）：机关名 + 状态徽章（单行清晰零碰撞）
                string statusTag = lv > 0 ? $"<color=#FFE27A>Lv.{lv}/{Meta.MechMaxLv}</color>" : "<color=#9BB5D4>未打造</color>";
                OneLine(Ui.Label(r, $"{d.Name}   {statusTag}", 26, WarmTitle, new Vector2(-60, 74), new Vector2(396, 38), TextAnchor.MiddleLeft, Fonts.Heavy));
                if (eq)
                    Badge(r, "已装配", Pal.GreenDeep, new Vector2(96, 32), new Vector2(160, 74), 17);

                // 中区核心效果行（y=+18，最多 2 行清爽 Medium 正文，与上下留足 12px 呼吸缝）
                var dt = Ui.Label(r, d.Desc, 18, Pal.Hex("D2E4F8"), new Vector2(-26, 18), new Vector2(468, 54), TextAnchor.MiddleLeft, Fonts.Bold);
                dt.horizontalOverflow = HorizontalWrapMode.Wrap;
                dt.verticalOverflow = VerticalWrapMode.Truncate;
                dt.resizeTextForBestFit = true;
                dt.resizeTextMinSize = 16;
                dt.resizeTextMaxSize = dt.fontSize;
                dt.lineSpacing = 1.08f;

                // 中区底行（y=-58，独立浅暖底质变框，5级/10级各占 1 干净单行，数学上绝不重叠！）
                var mBox = Ui.Box(r, new Vector2(468, 66), new Vector2(-26, -58), eq ? Pal.Hex("F5E8C2") : Pal.Hex("EFEBE2"), Art.RoundedSmall);
                string m5 = lv >= 5 ? $"<color=#1E8A38>✓ {d.Lv5Desc}</color>" : $"<color=#7A746C>◦ {d.Lv5Desc}</color>";
                string m10 = lv >= 10 ? $"<color=#C96A04>✓ {d.Lv10Desc}</color>" : $"<color=#7A746C>◦ {d.Lv10Desc}</color>";
                OneLine(Ui.Label(mBox.transform, m5, 17, Pal.Hex("6B655D"), new Vector2(4, 15), new Vector2(444, 28), TextAnchor.MiddleLeft, Fonts.Bold));
                OneLine(Ui.Label(mBox.transform, m10, 17, Pal.Hex("6B655D"), new Vector2(4, -15), new Vector2(444, 28), TextAnchor.MiddleLeft, Fonts.Bold));

                // 右区：根据打造状态动态居中排布按钮与消耗
                int cid = i;
                if (lv > 0)
                {
                    var eqBtn = Ui.Btn(r, eq ? "卸下" : "装配", new Vector2(174, 58), new Vector2(326, 62), eq ? Pal.Slate : Pal.Azure, () =>
                    {
                        Meta.ToggleEquipMech(S, cid);
                        Save();
                        if (!Meta.HasGuideFlag(S, Meta.GF_DefenseUnlock)) GuideCtrl.NotifySoftAction(Meta.GF_DefenseUnlock);
                        Sfx.Play(Snd.Tab, 0.8f);
                        CastleDefense(layer, changed);
                        changed?.Invoke();
                    }, 24);
                    if (!eq && !boundDefAct && equippedCnt < openSlots) { GuideAnchor.Bind(eqBtn, "defense_act_btn"); boundDefAct = true; }
                }

                if (lv < Meta.MechMaxLv)
                {
                    int mc = Meta.MechMeteorCost(lv), cc = Meta.MechCopperCost(lv);
                    bool canUp = Meta.CanUpgradeMech(S, cid);
                    float btnY = lv > 0 ? -12f : 12f;
                    float costY = lv > 0 ? -74f : -54f;
                    var ub = Ui.Btn(r, lv <= 0 ? "打造" : "升级", new Vector2(174, lv > 0 ? 64 : 74), new Vector2(326, btnY), canUp ? Pal.Gold : Pal.Slate, () =>
                    {
                        float before = Meta.TeamPower(S);
                        if (!Meta.UpgradeMech(S, cid))
                        {
                            Sfx.Play(Snd.Deny);
                            Ui.Toast(!unlocked ? $"需先通关第 {Meta.MechSlotUnlockCleared[0]} 关" : S.Meteor < mc ? "玄铁不足：逢5/10关满血宝箱获取" : "金币不足", 200);
                            return;
                        }
                        Save();
                        if (!Meta.HasGuideFlag(S, Meta.GF_DefenseUnlock)) GuideCtrl.NotifySoftAction(Meta.GF_DefenseUnlock);
                        Sfx.Play(Snd.Forge);
                        CastleDefense(layer, changed);
                        MetaFx.StatUp(layer, "战力", before, Meta.TeamPower(S));
                        changed?.Invoke();
                    }, 26, "ic_meteor");
                    if (canUp) Dot(ub, new Vector2(78, 26));
                    if (canUp && !boundDefAct) { GuideAnchor.Bind(ub, "defense_act_btn"); boundDefAct = true; }
                    OneLine(Ui.Label(r, $"玄铁 {mc} · 铜 {Ui.Num(cc)}", 17,
                        S.Meteor >= mc && S.Copper >= cc ? Pal.GreenDeep : Pal.Hex("C8423B"),
                        new Vector2(326, costY), new Vector2(196, 28), TextAnchor.MiddleCenter, Fonts.Bold));
                }
                else
                {
                    Ui.Outlined(r, "已满级", 25, Pal.Champagne, new Vector2(326, -24), new Vector2(160, 40), Pal.Ink, 1.8f);
                }
            }
            if (!boundDefAct && !Meta.HasGuideFlag(S, Meta.GF_DefenseUnlock))
                GuideCtrl.NotifySoftAction(Meta.GF_DefenseUnlock);
        }

        // ============================================================
        // 4. 新装 · 村长法相（阶段三精装：真换装 + 收集属性 + 专属法相大招）
        // ============================================================

        public static void LordAppearancePreview(Transform layer) => LordAppearance(layer, null);

        public static void LordAppearance(Transform layer, Action changed = null)
        {
            float ph = Mathf.Min(1640, Ui.Height - Ui.SafeTop - 180);
            Modal(layer, "lordSkin", "新装 · 村长法相", new Vector2(980, ph), out var p, Pal.Hex("6B3496"));
            float top = ph * 0.5f;

            int lv = Meta.LordLevel(S, out float prog);
            int lvBonus = Mathf.Max(0, lv - 1);
            int curId = Meta.HasLordSkin(S, S.LordSkin) ? S.LordSkin : 0;
            var curDef = Meta.LordSkins[curId];
            Meta.LordSkinCollectBonus(S, out int colAtk, out float colWall);
            int ownedCnt = 0;
            for (int i = 0; i < Meta.LordSkinCount; i++) if (Meta.HasLordSkin(S, i)) ownedCnt++;

            // 1) 顶部统帅法相展示台（实时呈现当前穿戴新装立绘 + 收集总加成 + 村长等级）
            Ui.Skin(p, "dark", new Vector2(900, 252), new Vector2(0, top - 176), 1f);
            Color curTint = Pal.Hex(curDef.TintHex);
            Ui.Box(p, new Vector2(220, 220), new Vector2(-322, top - 176), curTint.A(0.32f), Art.SoftDot);
            var heroPic = Ui.Icon(p, curDef.Portrait, 206, new Vector2(-322, top - 178));
            Tween.Run(heroPic, 999f, k => heroPic.rectTransform.anchoredPosition = new Vector2(-322, top - 178 + 4f * Mathf.Sin(k * 999f * 2.1f)));

            Ui.Outlined(p, $"{curDef.Name} · 村长 Lv.{lv}", 31, Pal.Champagne,
                new Vector2(28, top - 92), new Vector2(430, 42), Pal.Ink, 1.8f, TextAnchor.MiddleLeft);
            Badge(p, $"已收集 {ownedCnt}/{Meta.LordSkinCount}", Pal.Hex("5E3A8E"), new Vector2(150, 34), new Vector2(342, top - 92), 17);

            OneLine(Ui.Label(p, $"村长等级：攻击 <color=#7CE898>+{lvBonus * 2}</color>   防线 <color=#7CE898>+{lvBonus * 1.5f:0.#}%</color>",
                19, Pal.Hex("E8F3FC"), new Vector2(92, top - 138), new Vector2(560, 32), TextAnchor.MiddleLeft, Fonts.Bold));
            OneLine(Ui.Label(p, $"新装收集：攻击 <color=#FFD666>+{colAtk}</color>   防线 <color=#FFD666>+{colWall * 100:0}%</color>（永久叠加）",
                19, Pal.Hex("FFE69E"), new Vector2(92, top - 174), new Vector2(560, 32), TextAnchor.MiddleLeft, Fonts.Bold));
            Bar(p, new Vector2(86, top - 216), new Vector2(546, 28), prog, Pal.Gold, $"村长升级进度 {prog * 100:0}%");
            OneLine(Ui.Label(p, "换装同步更新主城、头像与战场形象，并激活专属法相大招",
                17, Pal.Hex("BBD6EC"), new Vector2(92, top - 256), new Vector2(560, 28), TextAnchor.MiddleLeft, Fonts.Bold));

            // 2) 下区：5 套新装可滚动精装卡（初始蓝 -> 20关史诗紫 -> 40关传说橙 -> 70关绝世红 -> 120关星际大村长）
            string[] slotSkins = { "slot_blue", "slot_purple", "slot_orange", "slot_red", "slot_red" };
            Color[] tierCols = { Pal.Hex("2E7DC4"), Pal.Hex("8A44CC"), Pal.Hex("D87414"), Pal.Hex("CE2C36"), Pal.Hex("C88612") };
            Color[] auraCols = { Pal.Hex("76C4FF"), Pal.Hex("6AD8FF"), Pal.Hex("FF7438"), Pal.Hex("D94858"), Pal.Hex("F6C048") };

            const float cardH = 244f;
            const float cardStep = 260f;
            float listTop = top - 318f;
            float listBot = -top + 38f;
            float contentH = Mathf.Max(listTop - listBot, Meta.LordSkinCount * cardStep + 38f);
            var content = ScrollList(p, 900f, listTop, listBot, contentH, 0f, true);

            bool boundLordSkinClaim = false;
            for (int i = 0; i < Meta.LordSkinCount; i++)
            {
                var d = Meta.LordSkins[i];
                bool owned = Meta.HasLordSkin(S, d.Id);
                bool eq = curId == d.Id;
                bool canFree = Meta.CanFreeUnlockLordSkin(S, d.Id);
                bool synActive = d.SynergyWeaponId > 0 && S.WeaponSkin == d.SynergyWeaponId;

                var r = TopChild(content, "ls" + i, -130f - i * cardStep, new Vector2(868, cardH));
                Ui.Skin(r, eq ? "row_claim" : "row", new Vector2(868, cardH), Vector2.zero, 0.72f);

                // 左区：严格按品质阶梯着色雕花框（蓝->紫->橙->红）+ 新装立绘 + 底部品质角标
                Slot(r, slotSkins[i], 150, new Vector2(-336, 12));
                Ui.Box(r, new Vector2(130, 130), new Vector2(-336, 12), auraCols[i].A(owned ? 0.34f : 0.16f), Art.SoftDot);
                var pic = Ui.Icon(r, d.Portrait, 132, new Vector2(-336, 12));
                pic.color = owned ? Color.white : new Color(0.68f, 0.70f, 0.76f, 0.90f);
                Badge(r, d.Title, tierCols[i], new Vector2(92, 30), new Vector2(-336, -72), 17);

                // 中区 4 条绝对独立水平行（全部 OneLine 自适配，数学上 100% 永不换行、永不重叠！）
                // 行 1 (y=+84)：新装名（左）+ 收集属性胶囊（右）
                OneLine(Ui.Label(r, d.Name, 27, WarmTitle, new Vector2(-132, 84), new Vector2(246, 36), TextAnchor.MiddleLeft, Fonts.Heavy));
                if (d.CollectAtk > 0)
                    Badge(r, $"攻+{d.CollectAtk} 墙+{d.CollectWallPct * 100:0}%", Pal.Hex("C87616"), new Vector2(182, 34), new Vector2(120, 84), 16);
                else
                    Badge(r, "默认正装", Pal.Hex("6D8296"), new Vector2(126, 34), new Vector2(148, 84), 16);

                // 行 2 (y=+34)：法相大招标签（左）+ 单行极简核心技（右，右侧留足与按钮呼吸缝）
                Badge(r, d.SkillName, tierCols[i], new Vector2(118, 32), new Vector2(-194, 34), 17);
                OneLine(Ui.Label(r, d.SkillDesc, 17, Pal.Hex("D6E8FA"), new Vector2(36, 34), new Vector2(324, 34), TextAnchor.MiddleLeft, Fonts.Bold));

                // 行 3 (y=-18)：独立浅暖色武器联动条（单行居中，绝不溢出）
                var synBox = Ui.Box(r, new Vector2(468, 40), new Vector2(-22, -18), eq ? Pal.Hex("F5E8C2") : Pal.Hex("EFEBE2"), Art.RoundedSmall);
                string synTxt = synActive ? $"<color=#1E8A38>✓ 联动激活：{d.SynergyDesc}</color>" : $"<color=#8A6842>★ 联动：{d.SynergyDesc}</color>";
                var synLbl = Ui.Label(synBox.transform, synTxt, 16, Pal.Hex("7C6244"), new Vector2(0, 0), new Vector2(448, 34), TextAnchor.MiddleLeft, Fonts.Bold);
                synLbl.horizontalOverflow = HorizontalWrapMode.Wrap;
                synLbl.verticalOverflow = VerticalWrapMode.Truncate;

                // 行 4 (y=-74)：解锁进度/收集生效底行
                string foot = owned
                    ? "✓ 已拥有 · 收集攻血永久生效"
                    : $"通关第 {d.FreeStage} 关免费领（当前 {S.Cleared}/{d.FreeStage}）";
                OneLine(Ui.Label(r, foot, 17, owned ? Pal.Hex("6EE89A") : WarmSub,
                    new Vector2(-22, -74), new Vector2(468, 30), TextAnchor.MiddleLeft, Fonts.Bold));

                // 右区：穿戴 / 解锁按钮
                int cid = d.Id;
                if (eq)
                {
                    Badge(r, "穿戴中", Pal.GreenDeep, new Vector2(168, 62), new Vector2(324, 0), 25);
                }
                else if (owned)
                {
                    Ui.Btn(r, "换装", new Vector2(182, 78), new Vector2(324, 0), Pal.Azure, () =>
                    {
                        Meta.EquipLordSkin(S, cid);
                        Save();
                        if (!Meta.HasGuideFlag(S, Meta.GF_FreeSkin)) GuideCtrl.NotifySoftAction(Meta.GF_FreeSkin);
                        Sfx.Play(Snd.Unlock, 0.85f);
                        LordAppearance(layer, changed);
                        Ui.Toast($"已换装新装：{d.Name}", 180);
                        changed?.Invoke();
                    }, 28);
                }
                else if (canFree)
                {
                    var b = Ui.Btn(r, "免费领", new Vector2(182, 78), new Vector2(324, 0), Pal.Gold, () =>
                    {
                        float before = Meta.TeamPower(S);
                        Meta.UnlockLordSkin(S, cid);
                        Save();
                        if (!Meta.HasGuideFlag(S, Meta.GF_FreeSkin)) GuideCtrl.NotifySoftAction(Meta.GF_FreeSkin);
                        Sfx.Play(Snd.Jackpot, 0.75f);
                        LordAppearance(layer, changed);
                        MetaFx.StatUp(layer, "战力", before, Meta.TeamPower(S));
                        changed?.Invoke();
                    }, 28);
                    Dot(b, new Vector2(80, 32));
                    if (!boundLordSkinClaim) { GuideAnchor.Bind(b, "skin_free_claim"); boundLordSkinClaim = true; }
                }
                else
                {
                    bool canBuy = S.Ingots >= d.IngotCost;
                    Ui.Btn(r, $"{d.IngotCost}", new Vector2(182, 78), new Vector2(324, 0), canBuy ? Pal.Gold : Pal.Slate, () =>
                    {
                        float before = Meta.TeamPower(S);
                        if (!Meta.UnlockLordSkin(S, cid))
                        {
                            Sfx.Play(Snd.Deny);
                            Ui.Toast($"星钻不足，或通关第 {d.FreeStage} 关免费解锁", 200);
                            return;
                        }
                        Save();
                        Sfx.Play(Snd.Jackpot, 0.75f);
                        LordAppearance(layer, changed);
                        MetaFx.StatUp(layer, "战力", before, Meta.TeamPower(S));
                        changed?.Invoke();
                    }, 28, "ic_ingot");
                }
            }
        }
    }
}
