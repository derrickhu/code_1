using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Liangshan
{
    /// <summary>
    /// 实体装备装备全套高精交互面板：
    /// 1) 装备对比穿戴卡（含 IAA「天火淬炼」紫→金/金→红直升一品）；
    /// 2) 一键分解熔炉（自动选中低阶过渡装 + IAA「烈火双倍熔炼」）；
    /// 3) 装备词条洗炼与锁条（含 IAA「神匠三选一洗炼」免石3选1）；
    /// 4) IAA「汤隆定向打造」（自选部位打造当阶高品装备）；
    /// 5) 材料 + 实体装备一体领奖展示（打关/扫荡/巡村掉装即刻可穿戴/淬炼）。
    /// </summary>
    public static class MetaEquipUi
    {
        static SaveData S => Profile.S;
        static void Save() => Profile.Save();

        static void Drop(Transform layer, string name)
        {
            var old = layer.Find(name);
            if (old) Ui.Discard(old);
        }

        // ---------------- 1. 装备对比穿戴卡（含天火淬炼 IAA） ----------------

        public static void EquipDetail(Transform layer, int equipId, Action changed = null)
        {
            var eq = Meta.FindEquip(S, equipId);
            if (eq == null) return;
            bool again = layer.Find("modal_eq_detail") != null;
            Drop(layer, "modal_eq_detail");

            var def = Meta.Equips[eq.Slot];
            var cur = Meta.GetEquipped(S, eq.Slot);
            bool equipped = cur != null && cur.Id == eq.Id;
            bool canTemper = Meta.CanAdTemper(S, eq);
            int q = eq.Quality;
            Color head = MetaUi.EquipQualBanner(q);
            Color stroke = MetaUi.EquipQualStroke(q);
            Color glow = MetaUi.EquipQualGlow(q);

            var root = Ui.Rect(layer, "modal_eq_detail");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var dim = Ui.Fill(root, new Color(0.03f, 0.07f, 0.12f, 0.68f), true, "dim");
            Ui.Tap(dim.GetComponent<Image>(), () => Drop(layer, "modal_eq_detail"), null, false);

            float cardH = canTemper ? 1230f : 1070f;
            var card = Ui.Rect(root, "card");
            card.sizeDelta = new Vector2(960f, cardH);
            card.anchoredPosition = new Vector2(0f, 14f);
            var face = Ui.Skin(card, "panel", new Vector2(960f, cardH), Vector2.zero, 1f, null, "face");
            face.raycastTarget = true;

            float top = cardH * 0.5f;
            // 品质顶冠横幅
            Ui.Box(card, new Vector2(924f, 240f), new Vector2(0f, top - 136f), head, Art.Rounded);
            Ui.Box(card, new Vector2(924f, 40f), new Vector2(0f, top - 236f), head, Art.White);
            Ui.Box(card, new Vector2(440f, 210f), new Vector2(-280f, top - 134f), glow.A(0.32f), Art.SoftDot);
            Ui.Box(card, new Vector2(924f, 4f), new Vector2(0f, top - 256f), glow.A(0.85f), Art.White);

            var iconPos = new Vector2(-340f, top - 134f);
            if (q >= 3)
                Ui.Box(card, new Vector2(204f, 204f), iconPos, glow.A(q >= 4 ? 0.45f : 0.28f), Art.SoftDot);
            MetaUi.Slot(card, MetaUi.EquipQualSlot(q), 156f, iconPos);
            Ui.Icon(card, def.Icon, 120f, iconPos + new Vector2(0f, 2f));
            if (Meta.EquipHasSpecial(eq))
                Ui.Icon(card, "ic_special_seal", 46f, iconPos + new Vector2(-56f, 56f));

            // 阶位徽章（10级~100级）+ 名称 + 品质标签 + 保护锁
            Ui.Outlined(card, $"{def.Name}", 42, Color.white, new Vector2(-52f, top - 82f), new Vector2(360f, 52f), stroke, 2.2f, TextAnchor.MiddleLeft);
            var tierTag = Ui.Box(card, new Vector2(106f, 38f), new Vector2(-180f, top - 140f), Pal.Hex("E8861E"), Art.Pill);
            Ui.Outlined(tierTag.transform, $"{Meta.EquipLevelOfTier(eq.Tier)}级", 23, Color.white, new Vector2(0, 1), new Vector2(106f, 38f), Pal.Hex("542804"), 1.4f);
            var qTag = Ui.Box(card, new Vector2(94f, 38f), new Vector2(-70f, top - 140f), stroke.A(0.78f), Art.Pill);
            Ui.Outlined(qTag.transform, Meta.EquipQualityNames[q], 23, glow, new Vector2(0, 1), new Vector2(94f, 38f), Pal.Ink, 1.4f);
            var scTag = Ui.Box(card, new Vector2(210f, 38f), new Vector2(92f, top - 140f), new Color(0, 0, 0, 0.26f), Art.Pill);
            Ui.Outlined(scTag.transform, $"评分 {Meta.EquipItemScore(eq)}", 23, Color.white, new Vector2(0, 1), new Vector2(202f, 38f), stroke, 1.4f);

            string subLine = equipped
                ? $"当前已穿戴 · 槽位强化 +{S.EquipLv[eq.Slot]}（换装 100% 继承）"
                : $"背包中 · 穿戴自动继承槽位强化 +{S.EquipLv[eq.Slot]}";
            Ui.Outlined(card, subLine, 22, Pal.Hex("FFF4C4"), new Vector2(22f, top - 198f), new Vector2(500f, 34f), stroke, 1.4f, TextAnchor.MiddleLeft);

            // 保护锁按钮（防误分解）
            var lockBg = Ui.Box(card, new Vector2(72f, 72f), new Vector2(336f, top - 104f),
                eq.Locked ? Pal.Hex("E69A1E") : new Color(0f, 0f, 0f, 0.28f), Art.RoundedSmall, "lockBtn");
            Ui.Icon(lockBg.transform, "ic_lock", 44f, Vector2.zero).color = eq.Locked ? Color.white : new Color(1f, 1f, 1f, 0.58f);
            Ui.Tap(lockBg, () =>
            {
                Meta.ToggleEquipLock(S, eq.Id);
                Save();
                Sfx.Play(Snd.Tap, 0.7f);
                Ui.Toast(eq.Locked ? "已上锁，不会被一键分解" : "已解锁保护", 180f);
                EquipDetail(layer, eq.Id, changed);
                changed?.Invoke();
            }, lockBg.transform);

            var x = Ui.Icon(card, "ui/close", 74f, new Vector2(432f, top - 44f), "close");
            Ui.Tap(x, () => Drop(layer, "modal_eq_detail"), null, false);
            GuideAnchor.Bind(x.transform, "modal_close_eq_detail");

            // 中上部：基础属性对比板
            float y = top - 322f;
            var statWell = Ui.Skin(card, "row", new Vector2(884f, 114f), new Vector2(0f, y), 1f, Pal.Hex("F6F1E6"));
            float valNew = Meta.EquipItemValue(S, eq);
            float valCur = cur != null ? Meta.EquipItemValue(S, cur) : 0f;
            string FormatVal(float v) => (eq.Slot == 2 || eq.Slot == 5 ? "-" : "+") + (def.Pct ? $"{v * 100:0.#}%" : $"{v:0.#}");

            Ui.Label(statWell.transform, $"基础属性 · {def.Stat}", 25, Pal.Hex("6B5D4A"), new Vector2(-220f, 22f), new Vector2(380f, 34f), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(statWell.transform, $"品质倍率 ×{Meta.EquipQualityMul[q]:0.00} · {Meta.EquipLevelOfTier(eq.Tier)}级坯材", 21, MetaUi.EquipQualInk(q),
                new Vector2(-220f, -20f), new Vector2(400f, 30f), TextAnchor.MiddleLeft, Fonts.Heavy);

            if (equipped || cur == null)
            {
                Ui.Outlined(statWell.transform, FormatVal(valNew), 44, Pal.Hex("1E8A38"), new Vector2(270f, 0f), new Vector2(280f, 56f), Pal.Hex("FFFDF6"), 1.6f, TextAnchor.MiddleRight);
            }
            else
            {
                float diff = valNew - valCur;
                bool up = diff > 0.0001f, down = diff < -0.0001f;
                string diffCol = up ? "#1E8A38" : down ? "#C8342A" : "#6B5D4A";
                string arrow = up ? "▲" : down ? "▼" : "=";
                Ui.Label(statWell.transform, $"{FormatVal(valCur)}  →  <color={diffCol}>{FormatVal(valNew)} {arrow}</color>", 34, Pal.Ink,
                    new Vector2(210f, 0f), new Vector2(400f, 48f), TextAnchor.MiddleRight, Fonts.Heavy);
            }

            // 中部：词条与装备特效面板
            y -= 78f;
            int affixCap = Meta.EquipAffixSlots(q);
            float affH = 320f;
            var affWell = Ui.Skin(card, "modal_well", new Vector2(884f, affH), new Vector2(0f, y - affH * 0.5f), 1f);
            float awTop = affH * 0.5f;
            string affHeader = q < 2
                ? "词条与特效（稀有蓝装解锁词条 · 史诗紫装开放洗炼）"
                : q == 2
                    ? "附加词条（史诗紫装开放洗炼 · 传说金装可出装备特效）"
                    : q == 3
                        ? "附加词条（已开放洗炼 · 传说金装可洗出装备特效）"
                        : q == 4
                            ? "词条与装备特效（可洗出 1 条装备特效）"
                            : "绝世三词条（可洗出双装备特效 · 支持锁词条精洗）";
            Ui.Label(affWell.transform, affHeader, 22, Pal.Hex("7C6A52"), new Vector2(0f, awTop - 32f), new Vector2(840f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);

            if (affixCap == 0)
            {
                Ui.Label(affWell.transform, "凡品 / 精良装无附加词条\n打关、扫荡、训练场或汤隆打铁可获取高品词条装", 26, Pal.Hex("8A7E6E"),
                    new Vector2(0f, -18f), new Vector2(780f, 90f), TextAnchor.MiddleCenter, Fonts.Heavy);
            }
            else
            {
                for (int i = 0; i < affixCap; i++)
                {
                    int ak = i < eq.AffixKind.Length ? eq.AffixKind[i] : 0;
                    int ar = i < eq.AffixRank.Length ? eq.AffixRank[i] : 0;
                    bool sp = Meta.IsSpecialAffix(ak);
                    bool t0 = Meta.IsT0Affix(ak);
                    float ry = awTop - 94f - i * 80f;
                    Color rowCol = t0 ? Pal.Hex("FFF2CC") : sp ? Pal.Hex("F4EAFF") : Pal.Hex("F7F4EC");
                    var row = Ui.Box(affWell.transform, new Vector2(836f, 68f), new Vector2(0f, ry), rowCol, Art.RoundedSmall);
                    if (sp) Ui.Icon(row.transform, "ic_special_seal", 44f, new Vector2(-380f, 0f));
                    else Ui.Box(row.transform, new Vector2(14f, 14f), new Vector2(-380f, 0f), Pal.Hex("389848"), Art.Circle);
                    Ui.Label(row.transform, Meta.EquipAffixText(ak, ar, eq.Slot, true), 26, Pal.Ink,
                        new Vector2(20f, 0f), new Vector2(720f, 54f), TextAnchor.MiddleLeft, Fonts.Heavy);
                    if (t0)
                    {
                        var t0Tag = Ui.Box(row.transform, new Vector2(88f, 34f), new Vector2(362f, 0f), Pal.Hex("DC7A0E"), Art.Pill);
                        Ui.Outlined(t0Tag.transform, "极品", 20, Color.white, Vector2.zero, new Vector2(88f, 34f), Pal.Hex("582A04"), 1.3f);
                    }
                    else if (sp)
                    {
                        var spTag = Ui.Box(row.transform, new Vector2(88f, 34f), new Vector2(362f, 0f), Pal.Hex("8A42D8"), Art.Pill);
                        Ui.Outlined(spTag.transform, "特效", 20, Color.white, Vector2.zero, new Vector2(88f, 34f), Pal.Hex("34145C"), 1.3f);
                    }
                }
            }

            // IAA 创新 1：「天火淬炼」确定性直升一品（紫→金 / 金→红，每日2次，每件终身1次）
            if (canTemper)
            {
                float ty = -cardH * 0.5f + 244f;
                var tCard = Ui.Box(card, new Vector2(884f, 134f), new Vector2(0f, ty), Pal.Hex("FFF0D8"), Art.RoundedSmall, "temperCard");
                Ui.Box(tCard.transform, new Vector2(890f, 140f), Vector2.zero, Pal.Hex("E86C24"), Art.RoundedSmall).transform.SetAsFirstSibling();
                Ui.Icon(tCard.transform, "ic_temper", 96f, new Vector2(-378f, 0f));
                string nextQ = Meta.EquipQualityNames[eq.Quality + 1];
                int tLeft = Meta.AdTemperMax - S.AdTemper;
                Ui.Label(tCard.transform, $"天火淬炼 · 确定直升 <color=#C8381A>{nextQ}品质</color>", 28, Pal.Hex("6E2408"),
                    new Vector2(-46f, 24f), new Vector2(520f, 40f), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Label(tCard.transform, $"立刻激活更高属性并保底装备特效（今日 {tLeft}/{Meta.AdTemperMax}）", 21, Pal.Hex("8C4C24"),
                    new Vector2(-46f, -20f), new Vector2(540f, 34f), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Btn(tCard.transform, "免费淬炼", new Vector2(214f, 84f), new Vector2(316f, 0f), Pal.Green, () =>
                {
                    Ads.Show("gear_temper", () =>
                    {
                        float before = Meta.TeamPower(S);
                        if (!Meta.TemperEquip(S, eq.Id, new Rng(Environment.TickCount))) return;
                        Save();
                        Sfx.Play(Snd.Jackpot, 0.85f);
                        EquipDetail(layer, eq.Id, changed);
                        var p = layer.Find("modal_eq_detail/card");
                        if (p) MetaFx.Burst(p, new Vector2(-340f, top - 134f), 20, 320f, MetaUi.EquipQualColor(eq.Quality));
                        float after = Meta.TeamPower(S);
                        if (after > before) MetaFx.StatUp(layer, "战力", before, after);
                        Ui.Toast($"天火淬炼成功！已晋升为【{Meta.EquipQualityNames[eq.Quality]}】装备", 220f);
                        changed?.Invoke();
                    });
                }, 28, "ic_ad");
            }

            // 底部双主按钮
            float btnY = -cardH * 0.5f + 98f;
            if (!equipped)
            {
                Meta.MeltPreview(eq, out int mFs, out int mIr);
                Ui.Btn(card, $"分解 (+{mFs})", new Vector2(280f, 102f), new Vector2(-286f, btnY), Pal.Slate, () =>
                {
                    if (eq.Locked) { Sfx.Play(Snd.Deny); Ui.Toast("该装备已上锁，请先点击右上解锁", 200f); return; }
                    int cnt = Meta.MeltEquips(S, new[] { eq.Id }, false, out int fs, out int ir);
                    if (cnt > 0)
                    {
                        Save();
                        Sfx.Play(Snd.Coin);
                        Drop(layer, "modal_eq_detail");
                        Ui.Toast($"熔炼成功：炼器石 +{fs}，合金钢 +{ir}", 200f);
                        changed?.Invoke();
                    }
                }, 30, "ic_forge_stone");

                if (Meta.CanEquipWash(eq))
                {
                    Ui.Btn(card, "洗炼", new Vector2(220f, 102f), new Vector2(-12f, btnY), Pal.Teal, () =>
                    {
                        Drop(layer, "modal_eq_detail");
                        WashModal(layer, eq.Id, changed);
                    }, 34, "ic_forge_stone");
                }

                float eqX = Meta.CanEquipWash(eq) ? 280f : 158f;
                float eqW = Meta.CanEquipWash(eq) ? 310f : 430f;
                var wearBtn = Ui.Btn(card, "立即穿戴", new Vector2(eqW, 102f), new Vector2(eqX, btnY), Pal.Gold, () =>
                {
                    float before = Meta.TeamPower(S);
                    Meta.EquipItem(S, eq.Id);
                    Save();
                    if (!Meta.HasGuideFlag(S, Meta.GF_GearBox)) GuideCtrl.NotifySoftAction(Meta.GF_GearBox);
                    Sfx.Play(Snd.Unlock, 0.85f);
                    Drop(layer, "modal_eq_detail");
                    float after = Meta.TeamPower(S);
                    if (Mathf.Abs(after - before) >= 1f) MetaFx.StatUp(layer, "战力", before, after);
                    else Ui.Toast($"已穿戴 {Meta.EquipLevelOfTier(eq.Tier)}级{Meta.EquipQualityNames[eq.Quality]}{def.Name}", 190f);
                    changed?.Invoke();
                    GuideCtrl.NotifyRefresh();
                }, 38, null, Pal.Hex("542F06"));
                GuideAnchor.Bind(wearBtn, "equip_wear_btn");
            }
            else
            {
                bool canWash = Meta.CanEquipWash(eq);
                Ui.Btn(card, canWash ? "洗炼词条" : "紫装开洗炼", new Vector2(400f, 102f), new Vector2(-216f, btnY),
                    canWash ? Pal.Teal : Pal.Slate, () =>
                    {
                        if (!canWash) { Sfx.Play(Snd.Deny); Ui.Toast("史诗（紫）及以上品质装备可洗炼装备词条", 200f); return; }
                        Drop(layer, "modal_eq_detail");
                        WashModal(layer, eq.Id, changed);
                    }, canWash ? 36 : 30, "ic_forge_stone");

                Ui.Btn(card, "槽位强化", new Vector2(400f, 102f), new Vector2(216f, btnY), Pal.Gold, () =>
                {
                    Drop(layer, "modal_eq_detail");
                    MetaUi.ForgeSlot(layer, eq.Slot, changed);
                }, 36, null, Pal.Hex("542F06"));
            }

            root.SetAsLastSibling();
            if (!again) Tween.Pop(card, 0.2f);
        }

        // ---------------- 2. 一键分解熔炉（含 IAA 烈火双倍熔炼） ----------------

        static HashSet<int> _meltPicked;

        public static void MeltModal(Transform layer, Action changed = null, bool keepSelection = false)
        {
            if (!keepSelection || _meltPicked == null)
                _meltPicked = new HashSet<int>(Meta.RecommendMeltIds(S, 3));

            bool again = layer.Find("modal_eq_melt") != null;
            Drop(layer, "modal_eq_melt");

            // 列出所有未穿戴的背包装备
            var candidates = new List<EquipData>();
            foreach (var e in S.EquipBag)
                if (!Meta.IsEquipEquipped(S, e.Id)) candidates.Add(e);
            candidates.Sort((a, b) =>
            {
                if (a.Quality != b.Quality) return a.Quality.CompareTo(b.Quality);
                if (a.Tier != b.Tier) return a.Tier.CompareTo(b.Tier);
                return Meta.EquipItemScore(a).CompareTo(Meta.EquipItemScore(b));
            });

            // 剔除已不存在或已上锁的选中项
            var validSet = new HashSet<int>();
            foreach (var e in candidates) if (!e.Locked) validSet.Add(e.Id);
            _meltPicked.RemoveWhere(id => !validSet.Contains(id));

            int selCnt = 0, sumFs = 0, sumIr = 0;
            foreach (var e in candidates)
            {
                if (!_meltPicked.Contains(e.Id)) continue;
                Meta.MeltPreview(e, out int fs, out int ir);
                selCnt++;
                sumFs += fs;
                sumIr += ir;
            }

            MetaUi.Modal(layer, "eq_melt", "装备熔炼分解", new Vector2(960f, 1260f), out var p, Pal.Hex("2E6F8E"));
            const float top = 630f;

            // 顶部说明 + 烈火熔炉图标
            var banner = Ui.Skin(p, "row", new Vector2(886f, 114f), new Vector2(0f, top - 150f), 1f, Pal.Hex("F6F1E6"));
            Ui.Icon(banner.transform, "ic_melt", 88f, new Vector2(-384f, 2f));
            Ui.Label(banner.transform, "自动为您勾选低阶过渡装 · 极品特效装与已锁装备自动保护", 24, Pal.Ink,
                new Vector2(36f, 20f), new Vector2(720f, 36f), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(banner.transform, $"当前炼器石：<color=#1E8A38>{Ui.Num(S.ForgeStones)}</color>   ·   可分解装备：{candidates.Count} 件", 22, Pal.SubInk,
                new Vector2(36f, -20f), new Vector2(720f, 34f), TextAnchor.MiddleLeft, Fonts.Heavy);

            // 品质一键全选条（灰/绿/蓝/紫）：全部采用原画手绘皮肤（btn_* / row），三态清晰且零闪烁原地刷新
            float qBarY = top - 236f;
            var qBorders = new Image[4];
            var qFaces = new Image[4];
            var qLabels = new Text[4];
            var qOutlines = new Outline[4];
            var qCounts = new int[4];
            string[] qBtnSkins = { "btn_grey", "btn_green", "btn_blue", "btn_purple" };
            for (int q = 0; q <= 3; q++)
            {
                foreach (var e in candidates)
                    if (e.Quality == q && !e.Locked && !Meta.EquipHasT0(e)) qCounts[q]++;
            }

            // 中部滚动装备网格（就地刷新选中态，绝不重建弹窗、不丢失滚动进度）
            const float viewH = 580f;
            var well = Ui.Skin(p, "modal_well", new Vector2(890f, viewH), new Vector2(0f, top - 284f - viewH * 0.5f), 1f);
            var view = Ui.Rect(well.transform, "view");
            view.sizeDelta = new Vector2(856f, viewH - 24f);
            view.gameObject.AddComponent<RectMask2D>();
            Ui.Fill(view, new Color(0, 0, 0, 0.001f), true, "hit");

            const float cell = 154f, step = 166f;
            int rows = Mathf.Max(1, (candidates.Count + 4) / 5);
            var content = Ui.Rect(view, "content");
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(856f, Mathf.Max(viewH - 24f, rows * step + 24f));
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;

            var tileSelMarks = new Dictionary<int, (RectTransform mark, GameObject edge)>(candidates.Count);
            if (candidates.Count == 0)
            {
                Ui.Label(content, "背包里没有多余装备可分解", 28, Pal.Hex("7C7468"), new Vector2(0f, -240f), new Vector2(600f, 50f), TextAnchor.MiddleCenter, Fonts.Heavy);
            }

            // 预计产出预览条（就地刷新数字，绝不闪烁）
            float preY = -top + 246f;
            var preBg = Ui.Box(p, new Vector2(886f, 82f), new Vector2(0f, preY), Pal.Hex("EAE3D2"), Art.Pill);
            var preCntTxt = Ui.Label(preBg.transform, "", 26, Pal.Ink, new Vector2(-240f, 0f), new Vector2(360f, 44f), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Icon(preBg.transform, "ic_forge_stone", 52f, new Vector2(20f, 0f));
            var preFsTxt = Ui.Label(preBg.transform, "", 32, Pal.Hex("15826A"), new Vector2(118f, 0f), new Vector2(140f, 44f), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Icon(preBg.transform, "ic_iron", 50f, new Vector2(236f, 0f));
            var preIrTxt = Ui.Label(preBg.transform, "", 32, Pal.Hex("4D5E70"), new Vector2(330f, 0f), new Vector2(140f, 44f), TextAnchor.MiddleLeft, Fonts.Heavy);

            // 底部双按钮容器（只重绘按钮状态，不动弹窗与滚动区）
            float btnY = -top + 114f;
            var btnHolder = Ui.Rect(p, "meltBtnHolder");
            btnHolder.sizeDelta = new Vector2(920f, 124f);
            btnHolder.anchoredPosition = new Vector2(0f, btnY);

            Action refreshMeltUi = null;
            refreshMeltUi = () =>
            {
                int curSelCnt = 0, curFs = 0, curIr = 0;
                foreach (var e in candidates)
                {
                    bool on = _meltPicked.Contains(e.Id);
                    if (tileSelMarks.TryGetValue(e.Id, out var mk))
                    {
                        if (mk.mark != null) mk.mark.gameObject.SetActive(on);
                        if (mk.edge != null) mk.edge.SetActive(on);
                    }
                    if (!on) continue;
                    Meta.MeltPreview(e, out int fs, out int ir);
                    curSelCnt++;
                    curFs += fs;
                    curIr += ir;
                }

                for (int q = 0; q <= 3; q++)
                {
                    int qCnt = qCounts[q];
                    int qPicked = 0;
                    if (qCnt > 0)
                        foreach (var e in candidates)
                            if (e.Quality == q && !e.Locked && !Meta.EquipHasT0(e) && _meltPicked.Contains(e.Id)) qPicked++;

                    bool empty = qCnt == 0;
                    bool allOn = !empty && qPicked == qCnt;
                    qBorders[q].gameObject.SetActive(allOn);
                    qFaces[q].gameObject.SetActive(!allOn);
                    if (!allOn)
                        qFaces[q].color = empty ? new Color(0.86f, 0.83f, 0.78f, 0.58f) : Color.white;
                    qLabels[q].text = empty ? $"{Meta.EquipQualityNames[q]}(0)"
                        : allOn ? $"✓ {Meta.EquipQualityNames[q]}({qCnt})"
                        : qPicked > 0 ? $"{Meta.EquipQualityNames[q]}({qPicked}/{qCnt})"
                        : $"{Meta.EquipQualityNames[q]}({qCnt})";
                    qLabels[q].color = empty ? Pal.Hex("A0988C") : allOn ? Color.white : MetaUi.EquipQualInk(q);
                    if (qOutlines[q] != null)
                    {
                        qOutlines[q].enabled = allOn;
                        if (allOn) qOutlines[q].effectColor = MetaUi.EquipQualStroke(q);
                    }
                }

                preCntTxt.text = $"已选 <color=#1874B0>{curSelCnt}</color> 件 · 预计产出：";
                preFsTxt.text = $"+{curFs}";
                preIrTxt.text = $"+{curIr}";

                for (int ci = btnHolder.childCount - 1; ci >= 0; ci--)
                    Object.Destroy(btnHolder.GetChild(ci).gameObject);

                bool canMelt = curSelCnt > 0;
                Ui.Btn(btnHolder, "普通分解", new Vector2(380f, 106f), new Vector2(-224f, 0f), canMelt ? Pal.Azure : Pal.Slate, () =>
                {
                    if (!canMelt) { Sfx.Play(Snd.Deny); Ui.Toast("请先选择要分解的装备", 180f); return; }
                    int cnt = Meta.MeltEquips(S, new List<int>(_meltPicked), false, out int fs, out int ir);
                    if (cnt > 0)
                    {
                        Save();
                        Sfx.Play(Snd.Coin);
                        _meltPicked.Clear();
                        Ui.Toast($"分解 {cnt} 件装备：炼器石 +{fs}，合金钢 +{ir}", 220f);
                        MeltModal(layer, changed, false);
                        changed?.Invoke();
                    }
                }, 34, "ic_melt");

                int adLeft = Meta.AdMeltDoubleMax - S.AdMeltDouble;
                bool canDouble = Meta.CanAdMeltDouble(S, curSelCnt);
                string dblSub = adLeft <= 0 ? "今日已用完" : curSelCnt < 3 ? "选满3件开启" : $"看视频得+{curFs * 2} · 剩{adLeft}次";
                Ui.SubBtn(btnHolder, "视频双倍", "ic_forge_stone", dblSub, new Vector2(440f, 106f), new Vector2(214f, 0f),
                    canDouble ? Pal.Green : Pal.Slate, () =>
                    {
                        if (adLeft <= 0) { Sfx.Play(Snd.Deny); Ui.Toast("今日烈火双倍熔炼次数已用完", 200f); return; }
                        if (curSelCnt < 3) { Sfx.Play(Snd.Deny); Ui.Toast("一次选择至少 3 件装备即可开启双倍熔炼！", 200f); return; }
                        Ads.Show("gear_melt2", () =>
                        {
                            if (_meltPicked == null || _meltPicked.Count == 0) return;
                            int cnt = Meta.MeltEquips(S, new List<int>(_meltPicked), true, out int fs, out int ir);
                            if (cnt > 0)
                            {
                                Save();
                                Sfx.Play(Snd.Jackpot, 0.8f);
                                _meltPicked.Clear();
                                Ui.Toast($"烈火双倍熔炼 {cnt} 件：炼器石 +{fs}，合金钢 +{ir}！", 230f);
                                if (layer != null) MeltModal(layer, changed, false);
                                changed?.Invoke();
                            }
                        });
                    }, 32, 22, false, "ic_ad");
            };

            // 构建 4 个品质筛选胶囊（原画手绘皮肤：选中态 btn_* 立体彩色按钮，未选/空态 row 立体瓷卡）
            for (int q = 0; q <= 3; q++)
            {
                int qi = q;
                float qx = (q - 1.5f) * 218f;
                var wrap = Ui.Rect(p, "qsel" + qi);
                wrap.sizeDelta = new Vector2(204f, 58f);
                wrap.anchoredPosition = new Vector2(qx, qBarY);
                var hit = Ui.Box(wrap, new Vector2(204f, 58f), Vector2.zero, new Color(0, 0, 0, 0), Art.White, "hit");
                var onSkin = Ui.Skin(wrap, qBtnSkins[qi], new Vector2(204f, 56f), Vector2.zero, 0.56f, null, "onSkin");
                onSkin.raycastTarget = false;
                var offSkin = Ui.Skin(wrap, "row", new Vector2(204f, 56f), Vector2.zero, 0.56f, null, "offSkin");
                offSkin.raycastTarget = false;
                var lbl = Ui.Outlined(wrap, "", 22, Pal.Ink, new Vector2(0f, 1f), new Vector2(190f, 44f), Pal.Ink, 1.3f);
                lbl.raycastTarget = false;
                qBorders[qi] = onSkin;
                qFaces[qi] = offSkin;
                qLabels[qi] = lbl;
                qOutlines[qi] = lbl.GetComponent<Outline>();

                bool emptyInit = qCounts[qi] == 0;
                Ui.Tap(hit, () =>
                {
                    if (qCounts[qi] == 0)
                    {
                        Sfx.Play(Snd.Deny, 0.55f);
                        Ui.Toast($"当前没有可分解的{Meta.EquipQualityNames[qi]}装备", 210f);
                        return;
                    }
                    int curQPicked = 0;
                    foreach (var e in candidates)
                        if (e.Quality == qi && !e.Locked && !Meta.EquipHasT0(e) && _meltPicked.Contains(e.Id)) curQPicked++;
                    bool allOn = curQPicked == qCounts[qi];
                    foreach (var e in candidates)
                    {
                        if (e.Quality != qi || e.Locked || Meta.EquipHasT0(e)) continue;
                        if (allOn) _meltPicked.Remove(e.Id);
                        else _meltPicked.Add(e.Id);
                    }
                    Sfx.Play(Snd.Tap, 0.7f);
                    refreshMeltUi();
                }, emptyInit ? null : wrap);
            }

            // 构建装备格与独立选中覆盖层（原画手绘 forge_sel 四角亮框 + 精致对勾，就地显隐零闪烁）
            for (int i = 0; i < candidates.Count; i++)
            {
                var eq = candidates[i];
                int eid = eq.Id;
                var pos = new Vector2(((i % 5) - 2) * step, -90f - (i / 5) * step);
                RectTransform markRef = null;
                var tile = MetaUi.EquipTile(content, eq, pos, cell, false, false, () =>
                {
                    if (eq.Locked) { Sfx.Play(Snd.Deny); Ui.Toast("已上锁装备不可分解", 180f); return; }
                    bool nowOn = !_meltPicked.Contains(eid);
                    if (nowOn) _meltPicked.Add(eid);
                    else _meltPicked.Remove(eid);
                    Sfx.Play(Snd.Tap, 0.65f);
                    refreshMeltUi();
                    if (nowOn && markRef != null)
                        Tween.Run(markRef, 0.16f, k => markRef.localScale = Vector3.one * (0.90f + 0.10f * Tween.OutBack(k)));
                });
                tile.anchorMin = tile.anchorMax = new Vector2(0.5f, 1f);

                var selMark = Ui.Rect(tile, "selMark");
                selMark.sizeDelta = new Vector2(cell, cell);
                var selEdge = Ui.Skin(selMark, "forge_sel", new Vector2(cell + 10f, cell + 10f), Vector2.zero, 0.92f, Pal.Hex("7BFFB2"), "selEdge");
                selEdge.raycastTarget = false;
                var chkRim = Ui.Box(selMark, new Vector2(44f, 44f), new Vector2(cell * 0.5f - 22f, cell * 0.5f - 22f), Color.white, Art.Circle);
                chkRim.raycastTarget = false;
                var chk = Ui.Icon(selMark, "ic_check", 40f, new Vector2(cell * 0.5f - 22f, cell * 0.5f - 22f));
                chk.raycastTarget = false;

                markRef = selMark;
                tileSelMarks[eid] = (selMark, selEdge.gameObject);
            }

            refreshMeltUi();
            if (!again) Tween.Pop(p, 0.2f);
        }

        // ---------------- 3. 装备洗炼 & 锁词条 & IAA 神匠三选一 ----------------

        public static void WashModal(Transform layer, int equipId, Action changed = null)
        {
            var eq = Meta.FindEquip(S, equipId);
            if (eq == null || !Meta.CanEquipWash(eq)) return;
            bool again = layer.Find("modal_eq_wash") != null;
            Drop(layer, "modal_eq_wash");

            var def = Meta.Equips[eq.Slot];
            int q = eq.Quality;
            int cost = Meta.EquipWashCost(eq);
            int adLeft = Meta.AdSmithWashMax - S.AdSmithWash;

            MetaUi.Modal(layer, "eq_wash", "装备词条洗炼", new Vector2(960f, 1180f), out var p, MetaUi.EquipQualBanner(q));
            const float top = 590f;

            // 顶部装备概览 + 炼器石余额
            var headRow = Ui.Skin(p, "row", new Vector2(886f, 152f), new Vector2(0f, top - 166f), 1f, Pal.Hex("F7F3E9"));
            MetaUi.Slot(headRow.transform, MetaUi.EquipQualSlot(q), 116f, new Vector2(-362f, 0f));
            Ui.Icon(headRow.transform, def.Icon, 88f, new Vector2(-362f, 2f));
            if (Meta.EquipHasSpecial(eq)) Ui.Icon(headRow.transform, "ic_special_seal", 34f, new Vector2(-404f, 42f));
            Ui.Label(headRow.transform, $"{Meta.EquipLevelOfTier(eq.Tier)}级 · <color=#{MetaUi.EquipQualInkHex(q)}>{Meta.EquipQualityNames[q]}</color>{def.Name}",
                31, Pal.Ink, new Vector2(-58f, 28f), new Vector2(460f, 44f), TextAnchor.MiddleLeft, Fonts.Heavy);
            string tipPool = eq.Slot == 4 || eq.Slot == 5
                ? "本部位专属可洗出神级【多宝孔】（+1 神宠徽章孔）"
                : eq.Quality >= 4 ? "可洗出【军饷先至】【四路齐心】等装备特效" : "史诗可洗双词条 · 天火淬炼至传说后可出装备特效";
            Ui.Label(headRow.transform, tipPool, 21, Pal.Hex("8A5212"), new Vector2(-48f, -22f), new Vector2(520f, 34f), TextAnchor.MiddleLeft, Fonts.Heavy);

            var stonePill = Ui.Box(headRow.transform, new Vector2(204f, 54f), new Vector2(326f, 22f), Pal.Hex("1D3346"), Art.Pill);
            Ui.Icon(stonePill.transform, "ic_forge_stone", 44f, new Vector2(-68f, 0f));
            Ui.Outlined(stonePill.transform, Ui.Num(S.ForgeStones), 28, Pal.Hex("8CFFDF"), new Vector2(22f, 1f), new Vector2(130f, 40f), Pal.Ink, 1.5f);

            // 中部词条卡片（带逐条锁开关）
            float wellH = 440f;
            var well = Ui.Skin(p, "modal_well", new Vector2(886f, wellH), new Vector2(0f, top - 270f - wellH * 0.5f), 1f);
            float wTop = wellH * 0.5f;
            Ui.Label(well.transform, "点击右侧锁扣可锁定极品词条（洗炼不改变已锁词条，至少保留 1 条可洗）", 22, Pal.Hex("7C6A52"),
                new Vector2(0f, wTop - 32f), new Vector2(840f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);

            int n = eq.AffixKind.Length;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                int ak = eq.AffixKind[i], ar = eq.AffixRank[i];
                bool locked = (eq.LockBits & (1 << i)) != 0;
                bool sp = Meta.IsSpecialAffix(ak), t0 = Meta.IsT0Affix(ak);
                float ry = wTop - 110f - i * 112f;
                Color bg = locked ? Pal.Hex("FFF6DC") : t0 ? Pal.Hex("FFF1D2") : sp ? Pal.Hex("F4EAFF") : Pal.Hex("F9F6EE");
                if (locked || t0)
                    Ui.Box(well.transform, new Vector2(842f, 102f), new Vector2(0f, ry), locked ? Pal.Hex("E2A020") : Pal.Hex("DE6A16"), Art.RoundedSmall);
                var row = Ui.Box(well.transform, new Vector2(836f, 96f), new Vector2(0f, ry), bg, Art.RoundedSmall, "af" + i);

                if (sp) Ui.Icon(row.transform, "ic_special_seal", 50f, new Vector2(-374f, 0f));
                else Ui.Box(row.transform, new Vector2(18f, 18f), new Vector2(-374f, 0f), Pal.Hex("34984A"), Art.Circle);

                Ui.Label(row.transform, Meta.EquipAffixText(ak, ar, eq.Slot, true), 28, Pal.Ink,
                    new Vector2(-32f, 0f), new Vector2(600f, 64f), TextAnchor.MiddleLeft, Fonts.Heavy);

                var lBtn = Ui.Box(row.transform, new Vector2(128f, 64f), new Vector2(336f, 0f),
                    locked ? Pal.Hex("E09218") : Pal.Hex("D6CFC0"), Art.Pill, "lock" + i);
                Ui.Icon(lBtn.transform, "ic_lock", 30f, new Vector2(-34f, 0f)).color = locked ? Color.white : Pal.Hex("6B6254");
                Ui.Label(lBtn.transform, locked ? "已锁" : "锁定", 24, locked ? Color.white : Pal.Hex("5A5246"),
                    new Vector2(18f, 0f), new Vector2(72f, 40f), TextAnchor.MiddleCenter, Fonts.Heavy);
                Ui.Tap(lBtn, () =>
                {
                    if (!Meta.ToggleAffixLock(S, eq.Id, idx))
                    {
                        Sfx.Play(Snd.Deny);
                        Ui.Toast("至少需要保留 1 条未锁定词条才能洗炼", 190f);
                        return;
                    }
                    Save();
                    Sfx.Play(Snd.Tap, 0.7f);
                    WashModal(layer, eq.Id, changed);
                }, lBtn.transform);
            }

            // 洗炼提示条
            Ui.Label(p, "拆解多余过渡装备即可大量产出【炼器石】 · 神匠开炉免除本次含锁条全额消耗", 22, Pal.SubInk,
                new Vector2(0f, -top + 230f), new Vector2(880f, 36f), TextAnchor.MiddleCenter, Fonts.Heavy);

            // 底部双按钮：普通洗炼 vs IAA 神匠三选一
            float btnY = -top + 114f;
            bool okStone = S.ForgeStones >= cost;
            string cTxt = okStone ? $"{cost}" : $"<color=#FFB2A6>{cost}</color>";
            Ui.SubBtn(p, "洗炼词条", "ic_forge_stone", cTxt, new Vector2(400f, 114f), new Vector2(-220f, btnY),
                okStone ? Pal.Gold : Pal.Slate, () =>
                {
                    if (!okStone)
                    {
                        Sfx.Play(Snd.Deny);
                        Ui.Toast($"炼器石不足（需要 {cost}）：去分解过渡装备立刻获得", 210f);
                        return;
                    }
                    float before = Meta.TeamPower(S);
                    if (!Meta.WashEquip(S, eq.Id, new Rng(Environment.TickCount))) return;
                    Save();
                    Sfx.Play(Snd.Merge, 0.85f);
                    WashModal(layer, eq.Id, changed);
                    var fp = layer.Find("modal_eq_wash/panel");
                    if (fp) MetaFx.Burst(fp, new Vector2(0f, 120f), 14, 240f, MetaUi.EquipQualColor(q));
                    float after = Meta.TeamPower(S);
                    if (Mathf.Abs(after - before) >= 1f) MetaFx.StatUp(layer, "战力", before, after);
                    changed?.Invoke();
                }, 34, 26, false);

            bool canSmith = Meta.CanAdSmithWash(S, eq);
            string sSub = canSmith ? $"免石3选1 · 剩{adLeft}次" : "今日已用完";
            Ui.SubBtn(p, "神匠三选一", "ic_ad", sSub, new Vector2(440f, 114f), new Vector2(216f, btnY),
                canSmith ? Pal.Green : Pal.Slate, () =>
                {
                    if (!canSmith) { Sfx.Play(Snd.Deny); Ui.Toast("今日神匠三选一洗炼次数已用完", 200f); return; }
                    Ads.Show("gear_smith_wash", () =>
                    {
                        var opts = Meta.RollSmithWashOptions(S, eq.Id, new Rng(Environment.TickCount));
                        if (opts == null || opts.Count == 0) return;
                        Save();
                        Sfx.Play(Snd.Jackpot, 0.8f);
                        SmithWashPickModal(layer, eq.Id, opts, changed);
                    });
                }, 32, 22, false, "ic_smith");

            if (!again) Tween.Pop(p, 0.2f);
        }

        static void SmithWashPickModal(Transform layer, int equipId, List<EquipWashOption> opts, Action changed)
        {
            var eq = Meta.FindEquip(S, equipId);
            if (eq == null) return;
            Drop(layer, "modal_smith_pick");
            MetaUi.Modal(layer, "smith_pick", "神匠开炉 · 三选一", new Vector2(940f, 1140f), out var p, Pal.Hex("C87414"));
            const float top = 570f;

            Ui.Icon(p, "ic_smith", 84f, new Vector2(-340f, top - 146f));
            Ui.Label(p, "三炉神火已锻成 · 任选 1 组替换当前词条\n都不满意可点底部【保留原词条】零损失", 25, Pal.Ink,
                new Vector2(46f, top - 146f), new Vector2(680f, 76f), TextAnchor.MiddleLeft, Fonts.Heavy);

            for (int i = 0; i < opts.Count; i++)
            {
                var opt = opts[i];
                float cy = top - 310f - i * 244f;
                Color bg = opt.HasT0 ? Pal.Hex("FFF2CC") : opt.HasSpecial ? Pal.Hex("F4EAFF") : Pal.Hex("F8F4EC");
                var card = Ui.Box(p, new Vector2(868f, 222f), new Vector2(0f, cy), bg, Art.RoundedSmall, "opt" + i);
                Ui.Box(card.transform, new Vector2(874f, 228f), Vector2.zero,
                    opt.HasT0 ? Pal.Hex("E68816") : opt.HasSpecial ? Pal.Hex("8E4AE0") : Pal.Hex("C8BEA8"), Art.RoundedSmall).transform.SetAsFirstSibling();

                string badgeTxt = opt.HasT0 ? $"方案 {i + 1} · 极品装备" : opt.HasSpecial ? $"方案 {i + 1} · 含装备特效" : $"方案 {i + 1}";
                Ui.Label(card.transform, badgeTxt, 25, opt.HasT0 ? Pal.Hex("B85804") : opt.HasSpecial ? Pal.Hex("6E2CB8") : Pal.Hex("5A5044"),
                    new Vector2(-120f, 76f), new Vector2(560f, 36f), TextAnchor.MiddleLeft, Fonts.Heavy);

                for (int k = 0; k < opt.Kinds.Length; k++)
                {
                    float ly = 24f - k * 46f;
                    Ui.Label(card.transform, Meta.EquipAffixText(opt.Kinds[k], opt.Ranks[k], eq.Slot, true), 24, Pal.Ink,
                        new Vector2(-84f, ly), new Vector2(640f, 40f), TextAnchor.MiddleLeft, Fonts.Heavy);
                }

                Ui.Btn(card.transform, "选用", new Vector2(168f, 88f), new Vector2(326f, -8f), Pal.Gold, () =>
                {
                    float before = Meta.TeamPower(S);
                    Meta.ApplySmithWashOption(S, eq.Id, opt);
                    Save();
                    Sfx.Play(Snd.Unlock, 0.85f);
                    Drop(layer, "modal_smith_pick");
                    WashModal(layer, eq.Id, changed);
                    float after = Meta.TeamPower(S);
                    if (Mathf.Abs(after - before) >= 1f) MetaFx.StatUp(layer, "战力", before, after);
                    Ui.Toast("已换上神匠新锻词条！", 190f);
                    changed?.Invoke();
                }, 32, null, Pal.Hex("542F06"));
            }

            Ui.Btn(p, "保留原词条", new Vector2(380f, 92f), new Vector2(0f, -top + 88f), Pal.Slate, () =>
            {
                Drop(layer, "modal_smith_pick");
                WashModal(layer, eq.Id, changed);
            }, 34);
            Tween.Pop(p, 0.2f);
        }

        // ---------------- 4. IAA 创新「汤隆定向打造」（自选部位打造高品装备） ----------------

        static int _craftSlot = 4; // 默认选中青玉佩（冲多宝孔热门部位）

        public static void SmithCraftModal(Transform layer, Action changed = null)
        {
            bool again = layer.Find("modal_smith_craft") != null;
            Drop(layer, "modal_smith_craft");

            int tier = Meta.EquipTierOfStage(Math.Max(1, S.Cleared + 1));
            int adLeft = Meta.AdSmithCraftMax - S.AdSmithCraft;
            MetaUi.Modal(layer, "smith_craft", "汤隆定向打造", new Vector2(940f, 1140f), out var p, Pal.Hex("B85A14"));
            const float top = 570f;

            // 说明拆成三行独立标签。框高必须大于字号行高，否则整行会被裁掉；禁止换行，避免再叠到下一行。
            const float barH = 200f;
            var topBar = Ui.Skin(p, "row", new Vector2(868f, barH), new Vector2(0f, top - 190f), 1f, Pal.Hex("FFF6E6"));
            Ui.Icon(topBar.transform, "ic_smith", 112f, new Vector2(-350f, 0f));
            string epic = $"<color=#{MetaUi.EquipQualInkHex(3)}>史诗（紫）</color>";
            string legend = $"<color=#{MetaUi.EquipQualInkHex(4)}>传说（金）</color>";
            string rate = S.Cleared >= 49
                ? $"保底{epic}  ·  35% {legend}  ·  8% <color=#{MetaUi.EquipQualInkHex(5)}>绝世（红）</color>"
                : $"保底{epic}  ·  35% {legend}";
            LockCraftLine(Ui.Label(topBar.transform, $"自选部位打造 <color=#C85A0E>{Meta.EquipLevelOfTier(tier)}级</color> 高品装备", 30, Pal.Hex("5A2A06"),
                new Vector2(58f, 50f), new Vector2(620f, 48f), TextAnchor.MiddleLeft, Fonts.Heavy));
            LockCraftLine(Ui.Label(topBar.transform, rate, 22, Pal.Hex("8A5220"),
                new Vector2(58f, 2f), new Vector2(620f, 40f), TextAnchor.MiddleLeft, Fonts.Heavy));
            LockCraftLine(Ui.Label(topBar.transform, "玉佩 / 盘龙角可出<color=#C85A0E>【多宝孔】</color>", 22, Pal.Hex("8A5220"),
                new Vector2(58f, -46f), new Vector2(620f, 40f), TextAnchor.MiddleLeft, Fonts.Heavy));

            // 2×3 部位选择卡（100% 原画手绘皮肤：row / row_claim 浮雕卡底 + forge_sel 四角鎏金框 + btn_gold 立体角标，零绘制感、零闪烁）
            int[] order = { 4, 5, 1, 0, 3, 2 };
            var cardWraps = new RectTransform[6];
            var cardOnSkins = new GameObject[6];
            var cardOffSkins = new GameObject[6];
            var cardSelFrames = new GameObject[6];
            var cardIconGlows = new GameObject[6];
            var cardTitles = new Text[6];
            var cardBadges = new GameObject[6];
            Text mainBtnTxt = null;
            bool can = Meta.CanAdSmithCraft(S);

            Action refreshCraftSel = () =>
            {
                for (int k = 0; k < order.Length; k++)
                {
                    int sl = order[k];
                    bool on = sl == _craftSlot;
                    cardOnSkins[k].SetActive(on);
                    cardOffSkins[k].SetActive(!on);
                    cardSelFrames[k].SetActive(on);
                    cardIconGlows[k].SetActive(on);
                    cardTitles[k].color = on ? Pal.Hex("6B3204") : Pal.Ink;
                    cardBadges[k].SetActive(on);
                }
                if (mainBtnTxt != null)
                {
                    string pickName = Meta.Equips[_craftSlot].Name;
                    mainBtnTxt.text = can
                        ? $"免费打造【{pickName}】({adLeft}/{Meta.AdSmithCraftMax})"
                        : "今日打造次数已用完";
                }
            };

            for (int i = 0; i < order.Length; i++)
            {
                int slot = order[i];
                var d = Meta.Equips[slot];
                var cur = Meta.GetEquipped(S, slot);
                float cx = (i % 2 == 0 ? -218f : 218f);
                float cy = top - 404f - (i / 2) * 194f;

                var wrap = Ui.Rect(p, "pick" + slot);
                wrap.sizeDelta = new Vector2(422f, 180f);
                wrap.anchoredPosition = new Vector2(cx, cy);
                cardWraps[i] = wrap;

                var hit = Ui.Box(wrap, new Vector2(422f, 180f), Vector2.zero, new Color(0, 0, 0, 0), Art.White, "hit");
                var offFace = Ui.Skin(wrap, "row", new Vector2(422f, 180f), Vector2.zero, 0.86f, null, "offFace");
                offFace.raycastTarget = false;
                var onFace = Ui.Skin(wrap, "row_claim", new Vector2(422f, 180f), Vector2.zero, 0.86f, null, "onFace");
                onFace.raycastTarget = false;
                cardOffSkins[i] = offFace.gameObject;
                cardOnSkins[i] = onFace.gameObject;

                // 左侧装备框与选中金光星晕
                var iglow = Ui.Box(wrap, new Vector2(146f, 146f), new Vector2(-128f, 2f), Pal.Hex("FFD666").A(0.42f), Art.SoftDot, "iglow");
                iglow.raycastTarget = false;
                cardIconGlows[i] = iglow.gameObject;

                int cq = cur != null ? cur.Quality : 0;
                MetaUi.Slot(wrap, MetaUi.EquipQualSlot(cq), 116f, new Vector2(-128f, 2f));
                Ui.Icon(wrap, d.Icon, 86f, new Vector2(-128f, 4f));

                // 右侧文字与特效标签
                var titleLbl = Ui.Label(wrap, d.Name, 30, Pal.Ink, new Vector2(56f, 44f), new Vector2(226f, 38f), TextAnchor.MiddleLeft, Fonts.Heavy);
                cardTitles[i] = titleLbl;
                string curDesc = cur != null
                    ? $"现穿：{Meta.EquipLevelOfTier(cur.Tier)}级 <color=#{MetaUi.EquipQualInkHex(cq)}>{Meta.EquipQualityNames[cq]}</color>"
                    : "现穿：凡品";
                Ui.Label(wrap, curDesc, 21, Pal.SubInk, new Vector2(56f, 2f), new Vector2(226f, 32f), TextAnchor.MiddleLeft, Fonts.Heavy);

                bool isMulti = slot == 4 || slot == 5;
                string hint = isMulti ? "★ 可出多宝孔" : slot == 1 || slot == 2 ? "★ 可出防线铁壁" : "★ 可出破阵征战";
                var tagPill = Ui.Skin(wrap, "row", new Vector2(188f, 34f), new Vector2(36f, -40f), 0.36f,
                    isMulti ? Pal.Hex("FFEAD0") : Pal.Hex("EBF1F6"), "tagPill");
                tagPill.raycastTarget = false;
                Ui.Label(tagPill.transform, hint, 18, isMulti ? Pal.Hex("B84E06") : Pal.Hex("3B5B78"),
                    Vector2.zero, new Vector2(180f, 30f), TextAnchor.MiddleCenter, Fonts.Heavy);

                // 手绘四角鎏金选中框（forge_sel）+ 右上角立体 btn_gold「✓ 已选」角标
                var selFrame = Ui.Skin(wrap, "forge_sel", new Vector2(432f, 190f), Vector2.zero, 0.92f, null, "selFrame");
                selFrame.raycastTarget = false;
                cardSelFrames[i] = selFrame.gameObject;

                var badgeFace = Ui.Skin(wrap, "btn_gold", new Vector2(98f, 36f), new Vector2(146f, 62f), 0.44f, null, "selBadge");
                badgeFace.raycastTarget = false;
                Ui.Label(badgeFace.transform, "✓ 已选", 18, Pal.Hex("542702"), new Vector2(0f, 1f), new Vector2(92f, 30f), TextAnchor.MiddleCenter, Fonts.Heavy);
                cardBadges[i] = badgeFace.gameObject;

                int capIdx = i;
                int si = slot;
                Ui.Tap(hit, () =>
                {
                    if (_craftSlot == si) return;
                    _craftSlot = si;
                    Sfx.Play(Snd.Tap, 0.7f);
                    refreshCraftSel();
                    var w = cardWraps[capIdx];
                    Tween.Run(w, 0.18f, k => w.localScale = Vector3.one * (0.96f + 0.04f * Tween.OutBack(k)));
                }, wrap);
            }

            string initBtnTxt = can ? $"免费打造【{Meta.Equips[_craftSlot].Name}】({adLeft}/{Meta.AdSmithCraftMax})" : "今日打造次数已用完";
            var craftBtn = Ui.Btn(p, initBtnTxt, new Vector2(560f, 112f), new Vector2(0f, -top + 106f), can ? Pal.Green : Pal.Slate, () =>
            {
                if (!can) { Sfx.Play(Snd.Deny); Ui.Toast("今日汤隆定向打造已用完，明日刷新", 200f); return; }
                Ads.Show("gear_smith_craft", () =>
                {
                    var eq = Meta.SmithCraftEquip(S, _craftSlot, new Rng(Environment.TickCount));
                    if (eq == null) return;
                    Save();
                    Sfx.Play(Snd.Jackpot, 0.9f);
                    Drop(layer, "modal_smith_craft");
                    EquipDetail(layer, eq.Id, changed);
                    var fp = layer.Find("modal_eq_detail/card");
                    if (fp) MetaFx.Burst(fp, Vector2.zero, 20, 340f, MetaUi.EquipQualColor(eq.Quality));
                    changed?.Invoke();
                });
            }, 33, can ? "ic_ad" : null);
            var txtTr = craftBtn.Find("body/text");
            if (txtTr) mainBtnTxt = txtTr.GetComponent<Text>();

            refreshCraftSel();
            if (!again) Tween.Pop(p, 0.2f);
        }

        /// <summary>横幅每行只占一行：禁止自动换行，避免说明文字叠到下一行上。</summary>
        static void LockCraftLine(Text t)
        {
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1f;
        }

        // ---------------- 5. 恭喜获得（材料 + 掉落装备装备一体展示） ----------------

        public static void ShowGainWithEquips(Transform layer, string title, Rewards r, Action done = null)
        {
            if (r == null) { done?.Invoke(); return; }
            if (r.Drops == null || r.Drops.Count == 0)
            {
                MetaUi.ShowRewards(layer, title, r.Items, r.Unlock, done);
                return;
            }
            void Show()
            {
                Drop(layer, "modal_gain_eq");
                var root = Ui.Rect(layer, "modal_gain_eq");
                root.anchorMin = Vector2.zero;
                root.anchorMax = Vector2.one;
                root.offsetMin = root.offsetMax = Vector2.zero;
                var dim = Ui.Fill(root, new Color(0.03f, 0.07f, 0.12f, 0.72f), true, "dim");
                void CloseMe() { Drop(layer, "modal_gain_eq"); done?.Invoke(); }
                Ui.Tap(dim.GetComponent<Image>(), CloseMe, null, false);

                bool hasMat = r.Items.Count > 0;
                float cardH = hasMat ? 960f : 660f;
                var card = Ui.Rect(root, "card");
                card.sizeDelta = new Vector2(920f, cardH);
                var panel = Ui.Skin(card, "panel", new Vector2(920f, cardH), Vector2.zero, 1f, null, "bg");
                panel.raycastTarget = true;

                float top = cardH * 0.5f;
                Ui.Ribbon(card, title, new Vector2(0f, top - 16f), 500f, Pal.Hex("D68416"));

                float y = top - 120f;
                if (hasMat)
                {
                    Ui.Label(card, "获得物资", 26, Pal.SubInk, new Vector2(0f, y), new Vector2(400f, 36f), TextAnchor.MiddleCenter, Fonts.Heavy);
                    y -= 104f;
                    int show = Mathf.Min(10, r.Items.Count);
                    int rows = show > 5 ? 2 : 1;
                    for (int i = 0; i < show; i++)
                    {
                        int row = i / 5, col = i % 5;
                        int inRow = rows == 1 ? show : (row == 0 ? 5 : show - 5);
                        float gx = (col - (inRow - 1) * 0.5f) * 158f;
                        float gy = y - row * 150f;
                        MetaUi.ItemTile(card, r.Items[i], new Vector2(gx, gy), 136f, false, layer);
                    }
                    y -= rows == 2 ? 250f : 114f;
                }

                Ui.Label(card, "掉落装备（点击查看对比 · 支持天火淬炼）", 26, Pal.Hex("B8580A"), new Vector2(0f, y), new Vector2(720f, 36f), TextAnchor.MiddleCenter, Fonts.Heavy);
                y -= 114f;
                int dShow = Mathf.Min(5, r.Drops.Count);
                for (int i = 0; i < dShow; i++)
                {
                    var eq = r.Drops[i];
                    var cur = Meta.GetEquipped(S, eq.Slot);
                    bool better = cur == null || Meta.EquipItemScore(eq) > Meta.EquipItemScore(cur);
                    float gx = (i - (dShow - 1) * 0.5f) * 168f;
                    int eid = eq.Id;
                    MetaUi.EquipTile(card, eq, new Vector2(gx, y), 148f, false, better, () => EquipDetail(layer, eid, null));
                }

                Ui.Btn(card, "收下", new Vector2(360f, 102f), new Vector2(0f, -top + 96f), Pal.Gold, CloseMe, 38, null, Pal.Hex("542F06"));
                Sfx.Play(Snd.Reward, 0.85f);
                root.SetAsLastSibling();
                Tween.Pop(card, 0.22f);
            }

            if (r.Unlock.HasValue) MetaFx.HeroReveal(layer, r.Unlock.Value, Show);
            else Show();
        }
    }
}
