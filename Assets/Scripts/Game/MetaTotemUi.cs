using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Liangshan
{
    public static partial class MetaUi
    {
        // 全游统一五阶品质映射：0=普通(玄铁银灰) 1=稀有(霁海晶蓝) 2=史诗(紫微星辉) 3=传说(替天鎏金) 4=绝世(赤焰神品)
        public static Color TotemRarityColor(int r) => QualColor(r);

        public static Color TotemTileBg(int r) => Color.Lerp(QualColor(r), Color.white, 0.35f);

        public static Color TotemTileRim(int r) => QualInk(r);

        public static string TotemSlot(int r) => QualSlot(r);

        /// <summary>对标参考图4「熊王徽章·皇冠」双栏对照浮层：左卡洗炼/镶嵌，右列展示该部位 4 个镶嵌槽实时状态。</summary>
        public static void TotemDetail(Transform layer, int totemId, Action changed = null)
        {
            var t = Meta.FindTotem(S, totemId);
            if (t == null) return;
            var old = layer.Find("pop_totem");
            if (old) Ui.Discard(old);

            var root = Ui.Rect(layer, "pop_totem");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var dim = Ui.Fill(root, new Color(0.02f, 0.05f, 0.1f, 0.56f), true, "dim");
            Ui.Tap(dim.GetComponent<Image>(), () => { if (root) Object.Destroy(root.gameObject); }, null, false);

            var wrap = Ui.Rect(root, "wrap");
            wrap.sizeDelta = new Vector2(1000, 560);
            wrap.anchoredPosition = new Vector2(0, 140);

            // ---------- 左侧：徽章主卡 ----------
            const float lw = 486f, lh = 532f;
            var left = Ui.Rect(wrap, "left");
            left.sizeDelta = new Vector2(lw, lh);
            left.anchoredPosition = new Vector2(-248, 0);
            var rc = QualBanner(t.Rarity);
            var rStroke = QualStroke(t.Rarity);
            Ui.Box(left, new Vector2(lw + 10, lh + 10), new Vector2(0, -8), new Color(0, 0, 0, 0.35f), Art.Rounded);
            var lface = Ui.Box(left, new Vector2(lw, lh), Vector2.zero, Pal.Hex("FAF8F2"), Art.Rounded);
            lface.raycastTarget = true;
            Ui.Box(left, new Vector2(lw, 156), new Vector2(0, lh * 0.5f - 78), rc, Art.Rounded);
            Ui.Box(left, new Vector2(lw, 32), new Vector2(0, lh * 0.5f - 140), rc, Art.White);
            Ui.Box(left, new Vector2(lw - 6, lh - 158), new Vector2(0, -78), Pal.Hex("F8F6F0"), Art.Rounded);
            Ui.Box(left, new Vector2(lw - 6, 24), new Vector2(0, lh * 0.5f - 166), Pal.Hex("F8F6F0"), Art.White);
            Ui.Box(left, new Vector2(lw - 6, 3), new Vector2(0, lh * 0.5f - 156), QualGlow(t.Rarity).A(0.75f), Art.White);

            // 兽首大图标（嵌于对应品质雕花方框内）+ 品质角标
            Slot(left, TotemSlot(t.Rarity), 116, new Vector2(-156, lh * 0.5f - 74));
            Ui.Icon(left, Meta.TotemIcon(t), 84, new Vector2(-156, lh * 0.5f - 72));
            var rTag = Ui.Pill(left, new Vector2(108, 36), new Vector2(-156, lh * 0.5f - 132),
                t.Rarity >= 4 ? Ui.PillStyle.Crimson : t.Rarity == 3 ? Ui.PillStyle.Gold : Ui.PillStyle.Azure, "rTag");
            Ui.Outlined(rTag.transform, Meta.TotemRarityNames[t.Rarity], 21, Color.white, new Vector2(0, 1), new Vector2(92, 34), Pal.Ink, 1.5f);

            Ui.Outlined(left, Meta.TotemFullName(t), 33, Color.white, new Vector2(44, lh * 0.5f - 48), new Vector2(280, 46), rStroke, 2.2f, TextAnchor.MiddleLeft);

            // 锁头按钮
            var lockBg = Ui.Box(left, new Vector2(54, 54), new Vector2(lw * 0.5f - 42, lh * 0.5f - 48), new Color(0, 0, 0, 0.22f), Art.Circle, "lock");
            var lockIc = Ui.Icon(lockBg.transform, "ic_lock", 38, Vector2.zero);
            lockIc.color = t.Locked ? Pal.Gold : new Color(1, 1, 1, 0.45f);
            Ui.Tap(lockBg, () =>
            {
                t.Locked = !t.Locked;
                Save();
                TotemDetail(layer, totemId, changed);
                changed?.Invoke();
            });

            // 部位 + 基础攻击条
            var subBar = new Vector2(46, lh * 0.5f - 104);
            Ui.Pill(left, new Vector2(286, 42), subBar, Ui.PillStyle.Obsidian, "subBar");
            Ui.Icon(left, Meta.Equips[t.Slot].Icon, 32, subBar + new Vector2(-108, 0));
            Ui.Outlined(left, $"{Meta.Equips[t.Slot].Name}    攻击 +{Meta.TotemAtk(t)}", 23, Color.white, subBar + new Vector2(14, 1), new Vector2(236, 38), Pal.Ink, 1.5f, TextAnchor.MiddleLeft);

            // 徽章效果内框
            Ui.Box(left, new Vector2(lw - 44, 212), new Vector2(0, -20), Pal.Hex("EFECE4"), Art.RoundedSmall);
            Ui.Box(left, new Vector2(88, 2), new Vector2(-104, 56), Pal.Hex("CFCAC0"), Art.White);
            Ui.Box(left, new Vector2(88, 2), new Vector2(104, 56), Pal.Hex("CFCAC0"), Art.White);
            Ui.Label(left, "徽章效果", 24, Pal.Hex("7C7568"), new Vector2(0, 56), new Vector2(140, 34), TextAnchor.MiddleCenter, Fonts.Bold);
            var effTxt = Ui.Label(left, $"◆  {Meta.TotemEffectText(t, true)}", 28, Pal.Hex("262F38"), new Vector2(0, -14), new Vector2(lw - 84, 96), TextAnchor.MiddleLeft, Fonts.Bold);
            effTxt.lineSpacing = 1.15f;
            if (t.Rarity >= 2)
            {
                int rCost = Meta.RefineStoneCost(t.Rarity);
                Ui.Icon(left, "ic_refine", 30, new Vector2(-176, -86));
                Ui.Label(left, $"改装芯片 {S.RefineStones}/{rCost}", 21, S.RefineStones >= rCost ? Pal.Hex("6B655B") : Pal.Hex("C8423B"),
                    new Vector2(-72, -86), new Vector2(174, 30), TextAnchor.MiddleLeft, Fonts.Bold);
                // v1.1.0 洗炼吉运保底进度条（满 15 次直接免费自选心仪词条！）
                int luck = Mathf.Clamp(S.TotemRefineLuck, 0, Meta.TotemRefineLuckMax);
                bool luckFull = Meta.CanClaimRefineLuckPick(S, t);
                var luckPill = Ui.Pill(left, new Vector2(240, 40), new Vector2(102, -86),
                    luckFull ? Ui.PillStyle.Gold : Ui.PillStyle.Ivory, "luckPill");
                var luckTx = Ui.Outlined(luckPill.transform, luckFull ? "吉运满 · 点此自选" : $"吉运自选 {luck}/{Meta.TotemRefineLuckMax}",
                    18, luckFull ? Pal.Hex("FFFBE0") : Pal.Hex("4A3B28"), Vector2.zero, new Vector2(214, 34),
                    luckFull ? Pal.Hex("4A2404") : Color.clear, luckFull ? 1.5f : 0f);
                luckTx.verticalOverflow = VerticalWrapMode.Overflow;
                if (luckFull)
                {
                    luckPill.raycastTarget = true;
                    Ui.Tap(luckPill, () => TotemLuckPicker(layer, t.Id, changed), luckPill.transform);
                }
            }
            else
            {
                Ui.Label(left, "史诗及以上品质可洗炼词条", 21, Pal.Hex("8A847A"), new Vector2(0, -86), new Vector2(360, 32), TextAnchor.MiddleCenter, Fonts.Bold);
            }

            // 底部双按钮：洗炼（新旧二选一防坑） + 镶嵌/卸下（青翠）
            bool canRef = Meta.CanRefineTotem(S, t);
            Ui.Btn(left, "洗炼", new Vector2(196, 88), new Vector2(-112, -lh * 0.5f + 66), canRef ? Pal.Gold : Pal.Slate, () =>
            {
                if (t.Rarity < 2) { Ui.Toast("史诗及以上品质徽章才可洗炼", 200); return; }
                if (t.Locked) { Ui.Toast("请先解锁右上角锁头再洗炼", 200); return; }
                int oldKind = t.Kind;
                int newKind = Meta.RollRefineCandidate(S, t.Id, new Rng(Environment.TickCount));
                if (newKind < 0)
                {
                    Sfx.Play(Snd.Deny);
                    Ui.Toast("改装芯片不足：可在集市、活跃宝箱获取", 200);
                    return;
                }
                Save();
                Sfx.Play(Snd.Merge, 0.85f);
                TotemDetail(layer, t.Id, changed);
                changed?.Invoke();
                TotemRefineCompare(layer, t.Id, oldKind, newKind, changed);
            }, 36);

            bool equipped = Meta.IsTotemEquipped(S, t.Id);
            var eqBtn = Ui.Btn(left, equipped ? "卸下" : "镶嵌", new Vector2(196, 88), new Vector2(112, -lh * 0.5f + 66), equipped ? Pal.Orange : Pal.Teal, () =>
            {
                float before = Meta.TeamPower(S);
                bool guideInlay = !equipped && (S.GuideStage == Meta.GuideForgeDone || GuideCtrl.IsSoftGuiding(Meta.GF_TotemMerge) || GuideCtrl.IsSoftGuiding(Meta.GF_ForgeTotem));
                Meta.ToggleInlayTotem(S, t.Id);
                Save();
                Sfx.Play(Snd.Unlock, 0.75f);
                if (guideInlay)
                {
                    if (root) Object.Destroy(root.gameObject);
                }
                else TotemDetail(layer, t.Id, changed);
                changed?.Invoke();
                GuideCtrl.NotifyRefresh();
                float after = Meta.TeamPower(S);
                if (after > before) MetaFx.StatUp(layer, "战力", before, after);
            }, 36);
            if (!equipped) GuideAnchor.Bind(eqBtn, "totem_equip");

            // ---------- 右侧：该部位 5 个镶嵌槽（严格齐平左侧 532px 主卡） ----------
            int baseIdx = t.Slot * Meta.TotemSocketsPerSlot;
            for (int k = 0; k < Meta.TotemSocketsPerSlot; k++)
            {
                var row = Ui.Rect(wrap, "sock" + k);
                const float rw = 476f, rh = 98f;
                row.sizeDelta = new Vector2(rw, rh);
                row.anchoredPosition = new Vector2(254, 216f - k * 108f);
                bool open = Meta.TotemSocketOpen(S, t.Slot, k);
                bool isExtra5 = k >= Meta.TotemSocketUnlockCleared.Length;
                int eqId = open ? S.TotemEquipped[baseIdx + k] : 0;
                var eqT = eqId > 0 ? Meta.FindTotem(S, eqId) : null;
                bool isSelf = eqT != null && eqT.Id == t.Id;

                Ui.Box(row, new Vector2(rw + 6, rh + 6), new Vector2(0, -4), new Color(0, 0, 0, 0.22f), Art.RoundedSmall);
                var rbg = Ui.Box(row, new Vector2(rw, rh), Vector2.zero,
                    !open ? Pal.Hex("D6D3CB") : isSelf ? Pal.Hex("FBE8A6") : Pal.Hex("FAF8F2"), Art.RoundedSmall);
                rbg.raycastTarget = true;
                if (isSelf)
                {
                    Ui.Box(row, new Vector2(rw - 8, rh - 8), Vector2.zero, Pal.Hex("E2A828"), Art.RoundedSmall);
                    Ui.Box(row, new Vector2(rw - 14, rh - 14), Vector2.zero, Pal.Hex("FFF9EA"), Art.RoundedSmall);
                }

                if (!open)
                {
                    Ui.Box(row, new Vector2(58, 58), new Vector2(-180, 0), isExtra5 ? Pal.Hex("C9B58C") : Pal.Hex("BEB9AF"), Art.Hex6);
                    Ui.Icon(row, "ic_lock", 30, new Vector2(-180, 0)).color = new Color(1f, 1f, 1f, 0.72f);
                    string lockTxt = isExtra5
                        ? "穿戴含「<color=#B86B14>多宝孔</color>」装备开启"
                        : $"通关主线第 <color=#C84032>{Meta.TotemSocketUnlockCleared[k]}</color> 关解锁";
                    Ui.Label(row, lockTxt, 23, Pal.Hex("625E56"),
                        new Vector2(24, 0), new Vector2(344, 46), TextAnchor.MiddleLeft, Fonts.Bold);
                }
                else if (eqT != null)
                {
                    Slot(row, TotemSlot(eqT.Rarity), 76, new Vector2(-180, 0));
                    Ui.Icon(row, Meta.TotemIcon(eqT), 60, new Vector2(-180, 2));
                    Ui.Label(row, Meta.TotemEffectText(eqT, true), 23, Pal.Hex("262F38"),
                        new Vector2(34, 14), new Vector2(332, 46), TextAnchor.MiddleLeft, Fonts.Bold);
                    Ui.Label(row, $"{Meta.TotemRarityNames[eqT.Rarity]} · 攻击 +{Meta.TotemAtk(eqT)}", 19, QualInk(eqT.Rarity),
                        new Vector2(34, -24), new Vector2(332, 28), TextAnchor.MiddleLeft, Fonts.Bold);
                }
                else
                {
                    Ui.Box(row, new Vector2(64, 64), new Vector2(-180, 0), Pal.Hex("E8E5DC"), Art.RoundedSmall);
                    Ui.Label(row, "+", 38, Pal.Hex("9A968C"), new Vector2(-180, 2), new Vector2(64, 64), TextAnchor.MiddleCenter, Fonts.Heavy);
                    string emptyTxt = isExtra5
                        ? "【多宝孔】额外第 5 槽 · 可镶嵌"
                        : $"{Meta.Equips[t.Slot].Name} 空镶嵌槽 · 可镶嵌";
                    Ui.Label(row, emptyTxt, 23, Pal.Hex("726E66"),
                        new Vector2(28, 0), new Vector2(338, 46), TextAnchor.MiddleLeft, Fonts.Bold);
                }
            }

            root.SetAsLastSibling();
            Tween.Pop(wrap, 0.2f);
        }

        /// <summary>v1.1.0 徽章改装防坑核心：「原词条 vs 新词条」二选一对照窗，绝不越洗越废，同时展示 15 次吉运自选保底进度。</summary>
        public static void TotemRefineCompare(Transform layer, int totemId, int oldKind, int newKind, Action changed = null)
        {
            var t = Meta.FindTotem(S, totemId);
            if (t == null) return;
            var m = Modal(layer, "totem_refine_cmp", "洗炼词条 · 二选一", new Vector2(880f, 760f), out var p, Pal.Gold, 10f);

            // 顶部徽章名与吉运进度条
            var head = Ui.Skin(p, "gacha_dock_gold", new Vector2(796f, 114f), new Vector2(0f, 246f), 0.72f, null, "head");
            head.raycastTarget = false;
            Slot(head.transform, TotemSlot(t.Rarity), 84f, new Vector2(-328f, 0f));
            Ui.Icon(head.transform, Meta.TotemIcon(t), 64f, new Vector2(-328f, 2f));
            Ui.Outlined(head.transform, $"{Meta.TotemFullName(t)} · 不满意可保留原词条", 27, Pal.Hex("FFE99C"),
                new Vector2(36f, 22f), new Vector2(610f, 38f), Pal.Hex("241206"), 1.8f, TextAnchor.MiddleLeft);
            int luck = Mathf.Clamp(S.TotemRefineLuck, 0, Meta.TotemRefineLuckMax);
            Bar(head.transform, new Vector2(36f, -24f), new Vector2(560f, 30f),
                (float)luck / Meta.TotemRefineLuckMax, Pal.Gold,
                luck >= Meta.TotemRefineLuckMax ? $"吉运已满 {luck}/{Meta.TotemRefineLuckMax} · 可免费自选词条！" : $"吉运自选保底：{luck}/{Meta.TotemRefineLuckMax}");

            var oldTmp = new TotemData { Rarity = t.Rarity, Kind = oldKind, Beast = t.Beast, Slot = t.Slot };
            var newTmp = new TotemData { Rarity = t.Rarity, Kind = newKind, Beast = t.Beast, Slot = t.Slot };
            bool newRare = Meta.IsRareMechTotem(newKind);

            // 左卡：原词条
            var leftCard = Ui.Rect(p, "oldCard");
            leftCard.sizeDelta = new Vector2(376f, 286f);
            leftCard.anchoredPosition = new Vector2(-206f, 20f);
            Ui.Box(leftCard, new Vector2(382f, 292f), new Vector2(0f, -4f), Pal.Shadow, Art.Rounded);
            Ui.Box(leftCard, new Vector2(376f, 286f), Vector2.zero, Pal.Hex("EFECE4"), Art.Rounded);
            var oldTag = Ui.Pill(leftCard, new Vector2(198f, 44f), new Vector2(0f, 102f), Ui.PillStyle.Azure, "oldTag");
            Ui.Outlined(oldTag.transform, "当前原词条", 22, Color.white, Vector2.zero, new Vector2(168f, 36f), Pal.Ink, 1.6f);
            var oldEff = Ui.Label(leftCard, Meta.TotemEffectText(oldTmp, true), 27, Pal.Hex("2B333C"),
                new Vector2(0f, -12f), new Vector2(326f, 148f), TextAnchor.MiddleCenter, Fonts.Heavy);
            oldEff.lineSpacing = 1.24f;

            // 中间箭头
            Ui.Outlined(p, "▶", 44, Pal.Hex("D68A18"), new Vector2(0f, 20f), new Vector2(60f, 60f), Pal.Hex("4A2606"), 2.2f);

            // 右卡：新洗出词条
            var rightCard = Ui.Rect(p, "newCard");
            rightCard.sizeDelta = new Vector2(376f, 286f);
            rightCard.anchoredPosition = new Vector2(206f, 20f);
            Ui.Box(rightCard, new Vector2(382f, 292f), new Vector2(0f, -4f), Pal.Shadow, Art.Rounded);
            Ui.Box(rightCard, new Vector2(376f, 286f), Vector2.zero, newRare ? Pal.Hex("D88418") : Pal.Hex("3C9E62"), Art.Rounded);
            Ui.Box(rightCard, new Vector2(368f, 278f), Vector2.zero, newRare ? Pal.Hex("FFF9EA") : Pal.Hex("F4FCF6"), Art.Rounded);
            var newTag = Ui.Pill(rightCard, new Vector2(220f, 44f), new Vector2(0f, 102f), newRare ? Ui.PillStyle.Gold : Ui.PillStyle.Jade, "newTag");
            Ui.Outlined(newTag.transform, newRare ? "稀有新词条！" : "新洗出词条", 22, Color.white, Vector2.zero, new Vector2(188f, 36f), Pal.Hex("3E1C04"), 1.6f);
            var newEff = Ui.Label(rightCard, Meta.TotemEffectText(newTmp, true), 27, Pal.Hex("1D2A24"),
                new Vector2(0f, -12f), new Vector2(326f, 148f), TextAnchor.MiddleCenter, Fonts.Heavy);
            newEff.lineSpacing = 1.2f;

            // 底部双按钮：保留原词条 vs 采用新词条
            Ui.Btn(p, "保留原词条", new Vector2(356f, 96f), new Vector2(-206f, -214f), Pal.Azure, () =>
            {
                Close(m);
                TotemDetail(layer, totemId, changed);
                changed?.Invoke();
                Ui.Toast("已保留原词条 · 吉运值 +1 已累计", 210f);
            }, 34);

            Ui.Btn(p, "采用新词条", new Vector2(356f, 96f), new Vector2(206f, -214f), Pal.Gold, () =>
            {
                float before = Meta.TeamPower(S);
                Meta.ApplyRefineCandidate(S, totemId, newKind);
                Save();
                Sfx.Play(Snd.Unlock, 0.85f);
                Close(m);
                TotemDetail(layer, totemId, changed);
                changed?.Invoke();
                float after = Meta.TeamPower(S);
                if (Mathf.Abs(after - before) >= 1f) MetaFx.StatUp(layer, "战力", before, after);
            }, 34, null, Pal.Hex("542F06"));

            Ui.Label(p, "每次洗炼吉运 +1，满 15 次可免费自选任意一条本品阶词条！", 21, WarmSub,
                new Vector2(0f, -308f), new Vector2(780f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        /// <summary>v1.1.0 吉运满 15 次自选徽章词条弹窗（零改装芯片消耗）。</summary>
        public static void TotemLuckPicker(Transform layer, int totemId, Action changed = null)
        {
            var t = Meta.FindTotem(S, totemId);
            if (!Meta.CanClaimRefineLuckPick(S, t)) return;
            var m = Modal(layer, "totem_luck_pick", "吉运满格 · 自选词条", new Vector2(880f, 1080f), out var p, Pal.Gold, 10f);
            Ui.Label(p, "消耗满格吉运（15/15），免费指定一条极品词条（0 消耗改装芯片）", 23, WarmSub,
                new Vector2(0f, 444f), new Vector2(800f, 36f), TextAnchor.MiddleCenter, Fonts.Heavy);

            int maxKind = t.Rarity >= 3 ? Meta.TotemKindCount : Meta.TotemBaseKindCount;
            const float rowH = 92f;
            var content = ScrollList(p, 800f, 410f, -470f, maxKind * rowH + 24f, 0f, false);
            for (int k = 0; k < maxKind; k++)
            {
                int chosen = k;
                var preview = new TotemData { Rarity = t.Rarity, Kind = k, Beast = t.Beast, Slot = t.Slot };
                bool rare = Meta.IsRareMechTotem(k);
                var row = TopChild(content, "lk_" + k, -52f - k * rowH, new Vector2(780f, 82f));
                Ui.Skin(row, rare ? "gacha_dock_gold" : "row", new Vector2(780f, 82f), Vector2.zero, rare ? 0.55f : 1f).raycastTarget = false;
                Ui.Label(row, (rare ? "★ " : "◆ ") + Meta.TotemEffectText(preview, !rare), 24,
                    rare ? Pal.Hex("FFE99C") : WarmTitle,
                    new Vector2(-94f, 0f), new Vector2(540f, 64f), TextAnchor.MiddleLeft, Fonts.Heavy).raycastTarget = false;
                Ui.Btn(row, "选此词条", new Vector2(158f, 58f), new Vector2(288f, 0f), Pal.Gold, () =>
                {
                    float before = Meta.TeamPower(S);
                    if (!Meta.ApplyRefineLuckPick(S, totemId, chosen)) return;
                    Save();
                    Sfx.Play(Snd.Jackpot, 0.85f);
                    Close(m);
                    TotemDetail(layer, totemId, changed);
                    changed?.Invoke();
                    float after = Meta.TeamPower(S);
                    if (Mathf.Abs(after - before) >= 1f) MetaFx.StatUp(layer, "战力", before, after);
                    Ui.Toast("吉运自选成功！极品词条已刻入徽章！", 230f);
                }, 24, null, Pal.Hex("542F06"));
            }
        }

        // ---------------- 村长属性总览 ----------------

        public static void LordStats(Transform layer)
        {
            var lo = Meta.BuildLoadout(S);
            int lordLv = Meta.LordLevel(S, out _);
            var skin = Meta.WeaponSkins[Mathf.Clamp(lo.WeaponSkin, 0, Meta.WeaponSkinCount - 1)];
            Modal(layer, "lordStats", "统帅属性与词条", new Vector2(920, 1280), out var p);

            // 汇总当前方案生效的全部词条（装备特效 / 装备词条 / 神宠徽章 / 天罡披风 / 村口防线 / 武器幻化）
            var affixes = new List<(string tag, Color tagCol, string text)>();
            if (lo.WeaponSkin > 0)
                affixes.Add(("武器幻化", Pal.Hex("3B6DA8"), $"{skin.Name} · {skin.EffectDesc}"));
            if (lo.LordSkin > 0 && lo.LordSkin < Meta.LordSkinCount)
            {
                var lsd = Meta.LordSkins[lo.LordSkin];
                affixes.Add(("村长法相", Pal.Hex("7C3A9E"), $"{lsd.Name} · {lsd.SkillName}：{lsd.SkillDesc}"));
            }
            if (lo.GodForgeCount > 0 || S.Cleared >= 100)
                affixes.Add(("星核神铸", Pal.Hex("C84818"), Meta.GodForgeResonanceSummary(lo.GodForgeCount)));
            if (lo.MechIds != null)
            {
                for (int i = 0; i < lo.MechIds.Length; i++)
                {
                    int mid = lo.MechIds[i];
                    if (mid < 0 || mid >= Meta.MechCount) continue;
                    var md = Meta.CastleMechs[mid];
                    int mlv = i < lo.MechLvs.Length ? lo.MechLvs[i] : 1;
                    affixes.Add(("村口防线", Pal.Hex("B87618"), $"{md.Name} Lv.{mlv}（{md.Tag}）· {md.Desc}"));
                }
            }
            int cloakTier = Meta.CloakTier(S);
            int cloakSlots = Meta.CloakSlots(cloakTier);
            for (int i = 0; i < cloakSlots; i++)
            {
                if (!Meta.CloakAffixOf(S, i, out int ck, out int cr)) continue;
                affixes.Add(("天罡披风", CloakQualColor(cr), Meta.CloakAffixText(ck, cr, true)));
            }
            int eqTotemCnt = 0, openTotemCnt = 0;
            for (int slot = 0; slot < Meta.Equips.Length; slot++)
            {
                var eq = Meta.GetEquipped(S, slot);
                if (eq != null && eq.AffixKind != null)
                {
                    string part = Meta.Equips[slot].Name;
                    for (int i = 0; i < eq.AffixKind.Length; i++)
                    {
                        int k = eq.AffixKind[i];
                        bool isSp = Meta.IsSpecialAffix(k);
                        bool isT0 = Meta.IsT0Affix(k);
                        Color tc = isT0 ? Pal.Hex("D66A08") : isSp ? Pal.Hex("8A38C4") : EquipQualBanner(eq.Quality);
                        string tag = isSp ? "装备特效" : part;
                        affixes.Add((tag, tc, Meta.EquipAffixText(k, eq.AffixRank[i], slot, true)));
                    }
                }
                int sc = Meta.TotemSocketCountForSlot(S, slot);
                for (int k = 0; k < sc; k++)
                {
                    if (!Meta.TotemSocketOpen(S, slot, k)) continue;
                    openTotemCnt++;
                    int tid = S.TotemEquipped[slot * Meta.TotemSocketsPerSlot + k];
                    var td = tid > 0 ? Meta.FindTotem(S, tid) : null;
                    if (td == null) continue;
                    eqTotemCnt++;
                    affixes.Add(("神宠徽章", QualBanner(td.Rarity), $"{Meta.TotemFullName(td)} · {Meta.TotemEffectText(td, true)}"));
                }
            }

            // 1) 顶部当前配装方案 + 战力摘要横幅
            var head = Ui.Box(p, new Vector2(844, 74), new Vector2(0, 474), Pal.Hex("1B3249"), Art.RoundedSmall, "summary");
            Ui.Box(head.transform, new Vector2(838, 68), Vector2.zero, Pal.Hex("24415E"), Art.RoundedSmall);
            Badge(head.transform, $"方案 {S.EquipPreset + 1} · Lv.{lordLv}", Pal.Hex("C88618"), new Vector2(188, 44), new Vector2(-308, 0), 21);
            Ui.Icon(head.transform, "ic_sword", 38, new Vector2(-140, 0));
            Ui.Outlined(head.transform, Ui.Num(Meta.TeamPower(S)), 36, Pal.Hex("FFE066"), new Vector2(-50, 0), new Vector2(160, 48), Pal.Ink, 1.8f, TextAnchor.MiddleLeft);
            Ui.Label(head.transform, $"徽章 {eqTotemCnt}/{openTotemCnt}  ·  词条 {affixes.Count} 条", 22, Pal.Hex("D6EAFA"),
                new Vector2(216, 0), new Vector2(360, 44), TextAnchor.MiddleRight, Fonts.Bold);

            // 2) 上区：核心战斗属性（双列 5 行石碑卡，清晰呈现 6 大独立乘区）
            Ui.Label(p, "核心战斗属性（独立乘区）", 26, WarmTitle, new Vector2(-230, 412), new Vector2(380, 36), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(p, $"武器：{skin.Name}  ·  披风：{cloakTier}阶", 20, Pal.Hex("7C7264"), new Vector2(190, 412), new Vector2(460, 34), TextAnchor.MiddleRight, Fonts.Bold);

            (string k, string v)[] cells =
            {
                ("统帅攻击力", $"<color=#1874B0>{lo.Atk:0}</color>"),
                ("全局底座终伤", $"<color=#1E9438>+{(lo.DmgMul - 1f) * 100:0.#}%</color>"),
                ("主线/特效乘区", $"<color=#1E9438>+{(lo.ModeDmgMul - 1f + lo.MainStageDmg) * 100:0.#}%</color>"),
                ("全军攻击速度", $"<color=#1E9438>+{(lo.AllSpeed - 1f) * 100:0.#}%</color>"),
                ("暴击率 / 暴伤", $"<color=#1874B0>{lo.Crit * 100:0.#}%</color> / <color=#1874B0>{lo.CritDmg * 100:0}%</color>"),
                ("防线生命 / 减伤", $"<color=#1E9438>+{(lo.WallMul - 1f) * 100:0}%</color> / <color=#1E9438>{lo.WallResist * 100:0.#}%</color>"),
                ("全村集合扩音声波", $"<color=#C85A14>{lo.LordPct * 100:0}%×{lo.LordHits} ({lo.LordCd:0.#}s)</color>"),
                ("开局额外金币", $"<color=#C85A14>+{lo.StartCoins}</color>"),
                ("精英 / 首领增伤", $"<color=#1E9438>+{(lo.EliteDmg - 1f) * 100:0.#}%</color> / <color=#1E9438>+{(lo.BossDmg - 1f) * 100:0.#}%</color>"),
                ("物穿 / 受控增伤", $"<color=#1E9438>{lo.ArmorPen * 100:0.#}%</color> / <color=#1E9438>+{lo.ControlDmg * 100:0.#}%</color>"),
            };
            Ui.Skin(p, "modal_well", new Vector2(844, 330), new Vector2(0, 224), 1f);
            for (int i = 0; i < cells.Length; i++)
            {
                int row = i / 2, col = i % 2;
                float cx = col == 0 ? -206f : 206f;
                float cy = 348f - row * 62f;
                var box = Ui.Skin(p, "row", new Vector2(400, 54), new Vector2(cx, cy), 0.50f);
                Ui.Label(box.transform, cells[i].k, 21, Pal.Hex("5A4E3E"), new Vector2(-78, 0), new Vector2(216, 44), TextAnchor.MiddleLeft, Fonts.Bold);
                Ui.Label(box.transform, cells[i].v, 22, WarmTitle, new Vector2(96, 0), new Vector2(186, 44), TextAnchor.MiddleRight, Fonts.Heavy);
            }

            // 3) 下区：当前生效词条与装备特效清单（按来源角标+高亮数值呈现）
            Ui.Label(p, "生效词条、披风与防线机关", 26, WarmTitle, new Vector2(-220, 26), new Vector2(400, 36), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(p, affixes.Count > 0 ? $"共 {affixes.Count} 条生效中" : "暂未激活附加词条", 20, Pal.Hex("1E7898"),
                new Vector2(240, 26), new Vector2(360, 34), TextAnchor.MiddleRight, Fonts.Bold);

            const float rowStep = 72f;
            float contentH = Mathf.Max(456f, affixes.Count * rowStep + 22f);
            var content = ScrollList(p, 844f, -4f, -466f, contentH, 0f, true);
            if (affixes.Count == 0)
            {
                Ui.Label(content, "当前方案暂无附加词条\n洗炼天罡披风、穿戴蓝色以上装备、镶嵌神宠徽章或装配防线机关后，所有生效词条将在此汇总展示",
                    22, Pal.Hex("7C7264"), new Vector2(0, -210), new Vector2(740, 120), TextAnchor.MiddleCenter, Fonts.Bold);
            }
            else
            {
                for (int i = 0; i < affixes.Count; i++)
                {
                    var item = affixes[i];
                    var row = TopChild(content, "af" + i, -44f - i * rowStep, new Vector2(812, 64));
                    Ui.Skin(row, "row", new Vector2(812, 64), Vector2.zero, 0.50f);
                    Badge(row, item.tag, item.tagCol, new Vector2(124, 38), new Vector2(-330, 0), 19);
                    var txt = Ui.Label(row, item.text, 21, Pal.Hex("342D26"), new Vector2(72, 0), new Vector2(648, 52), TextAnchor.MiddleLeft, Fonts.Bold);
                    txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                    txt.verticalOverflow = VerticalWrapMode.Truncate;
                }
            }

            Ui.Btn(p, "确定", new Vector2(300, 90), new Vector2(0, -538), Pal.Teal, () => Close((RectTransform)layer.Find("modal_lordStats")), 36);
        }

        // ---------------- 心愿乡亲选择（50% 定向 UP） ----------------

        public static void WishPicker(Transform layer, Action changed = null)
        {
            var m = Modal(layer, "wish", "心愿乡亲 · 定向祈愿", new Vector2(980, 1340), out var p, Pal.Hex("C88A22"));
            Ui.Label(p, "选定 1 位史诗或传说乡亲作为心愿目标：招募到对应品质时，<color=#D66816>50% 概率必中心愿乡亲！</color>",
                26, Pal.SubInk, new Vector2(0, 568), new Vector2(880, 52), TextAnchor.MiddleCenter, Fonts.Heavy);

            var cands = new List<HeroId>();
            foreach (var d in Defs.Heroes)
            {
                if (d.Rarity == 4 && Meta.OrangeOpened(S)) cands.Add(d.Id);
                else if (d.Rarity == 3) cands.Add(d.Id);
            }
            cands.Sort((a, b) => Defs.Hero(b).Rarity != Defs.Hero(a).Rarity ? Defs.Hero(b).Rarity.CompareTo(Defs.Hero(a).Rarity) : a.CompareTo(b));

            const float cw = 206f, ch = 264f, rowH = 282f;
            var content = ScrollList(p, 900, 510, -520, ((cands.Count + 3) / 4) * rowH + 24);
            var curWish = Meta.GetWish(S);
            for (int i = 0; i < cands.Count; i++)
            {
                var h = cands[i];
                var d = Defs.Hero(h);
                bool sel = curWish.HasValue && curWish.Value == h;
                var cell = TopChild(content, "w" + i, -148 - (i / 4) * rowH, new Vector2(cw, ch));
                cell.anchoredPosition = new Vector2(((i % 4) - 1.5f) * 220, -148 - (i / 4) * rowH);
                if (sel) Ui.Box(cell, new Vector2(cw + 16, ch + 16), Vector2.zero, Pal.Gold, Art.Rounded);
                var face = Card(cell, RarityCard(d.Rarity), new Vector2(cw, ch), Vector2.zero);
                Ui.Icon(cell, d.Art, 180, new Vector2(0, 22));
                Ui.Outlined(cell, d.Name, 28, Color.white, new Vector2(0, -96), new Vector2(cw, 40), Pal.Ink, 2f);
                if (sel) Badge(cell, "心愿UP", Pal.Gold, new Vector2(104, 38), new Vector2(0, 108), 22);
                var pick = h;
                Ui.Tap(face, () =>
                {
                    Meta.SetWish(S, sel ? (HeroId?)null : pick);
                    Save();
                    Close(m);
                    changed?.Invoke();
                    Ui.Toast(sel ? "已取消心愿乡亲" : $"已设定心愿：{d.Name}（同品质 50% UP）", 200);
                }, cell);
            }
            if (!Meta.OrangeOpened(S))
                Ui.Label(p, $"提示：通关主线第 {Meta.OrangeOpen} 关后，可选定传说乡亲进入心愿池", 24, Pal.Muted, new Vector2(0, -585), new Vector2(860, 38), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        // ---------------- 神宠寻宝结果揭晓 ----------------

        public static void TotemPullResult(Transform layer, List<TotemData> pulls, Action again)
        {
            int n = pulls.Count;
            RectTransform root = null;
            root = MetaFx.Overlay(layer, "totemPulls", 0.95f, () => MetaFx.Dismiss(root), 0.42f);
            var nightTint = Ui.Fill(root, new Color(0.05f, 0.04f, 0.14f, 0.92f), false, "nightTint");
            nightTint.SetSiblingIndex(1);
            Ui.Box(root, new Vector2(1280, 1120), new Vector2(0, 120), Pal.Hex("9B5CE8").A(0.24f), Art.SoftDot, "halo");
            MetaFx.Confetti(root, n > 1 ? 38 : 20);
            MetaFx.GoldBanner(root, n > 1 ? "累计寻宝" : "神宠寻宝", new Vector2(0, n > 1 ? 580 : 450), 700);
            Ui.Outlined(root, n >= 10 ? $"本轮敲开 <color=#58F27E>{n}</color> 枚灵石 · 额外获赠 <color=#FFE066>改装芯片 ×1</color>" : "星宿灵石开启 · 获得神宠徽章",
                26, Pal.Hex("EEF5FC"), new Vector2(0, (n > 1 ? 580 : 450) - 92), new Vector2(860, 40), Pal.Ink, 1.8f);
            Sfx.Play(Snd.Jackpot, 0.78f);

            int maxPerRow = n <= 4 ? Mathf.Max(1, n) : 5;
            int rows = (n + maxPerRow - 1) / maxPerRow;
            float sz = n == 1 ? 236f : 164f;
            float stepX = n == 1 ? 0f : 196f;
            float stepY = 256f;
            float cy = n == 1 ? 70f : 130f;

            for (int i = 0; i < n; i++)
            {
                var t = pulls[i];
                int r = i / maxPerRow, col = i % maxPerRow;
                int inRow = Mathf.Min(maxPerRow, n - r * maxPerRow);
                var pos = n == 1 ? new Vector2(0, cy) : new Vector2((col - (inRow - 1) * 0.5f) * stepX, cy + ((rows - 1) * 0.5f - r) * stepY);
                var cell = Ui.Rect(root, "tp" + i);
                cell.anchoredPosition = pos;
                cell.sizeDelta = new Vector2(sz, sz + 66);
                if (t.Rarity >= 2)
                    Ui.Box(cell, new Vector2(sz * 1.45f, sz * 1.45f), new Vector2(0, 20), TotemRarityColor(t.Rarity).A(0.48f), Art.SoftDot);
                string slotSkin = TotemSlot(t.Rarity);
                var sFace = Slot(cell, slotSkin, sz, new Vector2(0, 20));
                Ui.Icon(cell, Meta.TotemIcon(t), sz * 0.78f, new Vector2(0, 22));
                Badge(cell, Meta.TotemRarityNames[t.Rarity], TotemRarityColor(t.Rarity), new Vector2(88, 34), new Vector2(0, 20 + sz * 0.5f - 10), 20);
                Ui.Outlined(cell, Meta.TotemFullName(t), n == 1 ? 30 : 21, Color.white, new Vector2(0, -sz * 0.5f - 6), new Vector2(sz + 34, 34), Pal.Ink, 1.8f);
                if (Meta.TotemStrengthensEquip(S, t))
                    Ui.Breathe(Ui.UpgradeMark(cell, n == 1 ? 52 : 36, new Vector2(sz * 0.5f - 8f, 20f + sz * 0.5f - 8f)));
                if (n == 1)
                    Ui.Outlined(cell, Meta.TotemEffectText(t), 26, Pal.Hex("FFE488"), new Vector2(0, -sz * 0.5f - 48), new Vector2(680, 40), Pal.Ink, 1.8f);
                var tCopy = t;
                Ui.Tap(sFace, () => Ui.Hint(cell, Meta.TotemFullName(tCopy), Meta.TotemEffectText(tCopy)), cell);
                Tween.Pop(cell, 0.28f, 0.06f + i * 0.045f);
            }

            float btnY = n > 1 ? -460f : -330f;
            var btns = Ui.Rect(root, "btns");
            btns.anchoredPosition = new Vector2(0, btnY);
            if (again != null)
            {
                Ui.Btn(btns, "收入囊中", new Vector2(296, 114), new Vector2(-176, 0), Pal.Azure, () => MetaFx.Dismiss(root), 38);
                bool hasHam = S.Hammers >= n;
                string costIcon = hasHam ? "ic_hammer" : "ic_ingot";
                string costStr = hasHam ? $"{S.Hammers}/{n}" : (n >= 10 ? $"{Meta.TotemPullIngot10}（九折）" : Meta.TotemPullIngot1.ToString());
                Ui.SubBtn(btns, n > 1 ? "再寻十次" : "再寻一次", costIcon, costStr,
                    new Vector2(320, 114), new Vector2(174, 0), Pal.Gold, () =>
                    {
                        MetaFx.Dismiss(root);
                        again.Invoke();
                    }, 36, 22);
            }
            else
            {
                Ui.Btn(btns, "收入囊中", new Vector2(320, 114), Vector2.zero, Pal.Gold, () => MetaFx.Dismiss(root), 40);
            }

            var hintTxt = Ui.Outlined(root, "点击空白处关闭", 25, Pal.Hex("C8DCF0").A(0.8f),
                new Vector2(0, btnY - 88f), new Vector2(500, 36), Pal.Ink, 1.5f);
            Tween.Run(hintTxt, 999f, k => hintTxt.color = Pal.Hex("C8DCF0").A(0.45f + 0.35f * Mathf.Sin(k * 999f * 3f)));
        }
    }
}
