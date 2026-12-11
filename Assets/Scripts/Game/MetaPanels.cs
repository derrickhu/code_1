using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Liangshan
{
    /// <summary>关卡宝箱卡片、道具说明、关卡列表、章节宝箱、守村宴、村委手册、杏黄旗、装备箱。</summary>
    public static partial class MetaUi
    {
        static readonly Color CardFace = Pal.Hex("FCF8F0"), CardEdge = Pal.Hex("587E99"), CardInk = Pal.Hex("3B2F24");

        /// <summary>轻量浮层：全屏透明挡板点一下就收起，卡片挂在 card 下。</summary>
        static RectTransform Popover(Transform layer, string key, out RectTransform card, Vector2 size, Vector2 pos)
        {
            var old = layer.Find("pop_" + key);
            if (old) Ui.Discard(old);
            var root = Ui.Rect(layer, "pop_" + key);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var hit = Ui.Fill(root, new Color(0, 0, 0, 0.001f), true, "hit");
            var r = root;
            Ui.Tap(hit.GetComponent<Image>(), () => { if (r) Object.Destroy(r.gameObject); }, null, false);
            card = Ui.Rect(root, "card");
            card.sizeDelta = size;
            card.anchoredPosition = pos;
            var face = Ui.Skin(card, "panel", size + new Vector2(28, 30), new Vector2(0, -1), 0.78f, null, "face");
            face.raycastTarget = true;
            root.SetAsLastSibling();
            card.localScale = Vector3.one * 0.85f;
            var c = card;
            Tween.Run(c, 0.18f, k => c.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, Tween.OutBack(k)));
            return root;
        }

        static Vector2 LocalOf(Transform layer, Transform t) => ((RectTransform)layer).InverseTransformPoint(t.position);

        static Vector2 ClampX(Transform layer, Vector2 pos, float halfW)
        {
            float w = ((RectTransform)layer).rect.width * 0.5f - 16;
            pos.x = Mathf.Clamp(pos.x, -w + halfW, w - halfW);
            return pos;
        }

        // ---------------- 关卡三宝箱 ----------------

        /// <summary>参考视频：点关卡宝箱，在箱子上方弹一张「宝箱奖励」小卡，写条件和箱里的道具，道具能点开看说明。</summary>
        public static void LevelChestCard(Transform layer, int level, int k, Transform chest)
        {
            var items = Meta.LevelChestReward(level, k).Items;
            int cols = items.Count <= 4 ? 2 : 3, rows = (items.Count + cols - 1) / cols;
            const float cell = 112, gap = 10;
            var size = new Vector2(cols * cell + (cols - 1) * gap + 44, rows * cell + (rows - 1) * gap + 128);
            var at = LocalOf(layer, chest);
            var pos = ClampX(layer, at + new Vector2(0, size.y * 0.5f + 80), size.x * 0.5f);
            Popover(layer, "chest", out var card, size, pos);
            var tip = Ui.Box(card, new Vector2(30, 30), new Vector2(Mathf.Clamp(at.x - pos.x, -size.x * 0.5f + 30, size.x * 0.5f - 30), -size.y * 0.5f - 2), CardEdge, Art.RoundedSmall, "tip");
            tip.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            tip.transform.SetSiblingIndex(1);
            var tip2 = Ui.Box(card, new Vector2(24, 24), new Vector2(tip.rectTransform.anchoredPosition.x, -size.y * 0.5f + 2), CardFace, Art.RoundedSmall, "tip2");
            tip2.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            float top = size.y * 0.5f;
            Ui.Label(card, "宝箱奖励", 32, CardInk, new Vector2(0, top - 34), new Vector2(size.x, 44), TextAnchor.MiddleCenter, Fonts.Heavy);
            bool got = Meta.LevelChestGot(S, level, k);
            Ui.Label(card, $"条件：{Meta.LevelChestCond[k]}" + (got ? "  <color=#1E8A48>已获得</color>" : ""), 24, Pal.SubInk,
                new Vector2(0, top - 74), new Vector2(size.x, 36), TextAnchor.MiddleCenter, Fonts.Heavy);
            float gx = -(cols - 1) * (cell + gap) * 0.5f, gy = top - 104 - cell * 0.5f;
            var layerT = layer;
            for (int i = 0; i < items.Count; i++)
            {
                var t = ItemTile(card, items[i], new Vector2(gx + (i % cols) * (cell + gap), gy - (i / cols) * (cell + gap)), cell - 8, false, layerT);
                if (got) foreach (var g in t.GetComponentsInChildren<Image>()) g.color = g.color.Mul(0.8f);
            }
        }

        /// <summary>道具详情卡：顶栏图标与名字，下方说明按字宽排满再断行，获取途径跟在说明下面，两段互不重叠。</summary>
        public static void ItemTip(Transform layer, Item it, Transform anchor)
        {
            var info = CurInfo(it);
            const float maxTextW = 760f;
            const float headH = 168f;
            const float padX = 40f;
            const float bodyTop = 26f;
            const float gap = 18f;
            const float bodyBot = 28f;
            const int descSize = 30;
            const int fromSize = 26;
            const float descLead = 1.08f;
            const float fromLead = 1.05f;

            string desc = Ui.WrapBody(layer, info.Desc, descSize, Fonts.Bold, maxTextW);
            string from = Ui.WrapBody(layer, "获取途径：" + info.From, fromSize, Fonts.Heavy, maxTextW);
            float contentW = Mathf.Max(Ui.WidestLine(layer, desc, descSize, Fonts.Bold), Ui.WidestLine(layer, from, fromSize, Fonts.Heavy));
            if (contentW < 120f) contentW = maxTextW;
            contentW = Mathf.Min(Mathf.Ceil(contentW + 4f), maxTextW);
            float nameNeed = 42f * Mathf.Max(2, CurName(it).Length);
            float cardW = Mathf.Max(contentW, 136f + 24f + nameNeed) + padX * 2f;
            float descH = Ui.BlockHeight(layer, desc, descSize, Fonts.Bold, contentW, descLead);
            float fromH = Ui.BlockHeight(layer, from, fromSize, Fonts.Heavy, contentW, fromLead);
            float cardH = headH + bodyTop + descH + gap + fromH + bodyBot;

            var at = anchor != null ? LocalOf(layer, anchor) : Vector2.zero;
            var layerRt = (RectTransform)layer;
            float halfW = layerRt.rect.width * 0.5f - 16f;
            float halfH = layerRt.rect.height * 0.5f - 20f;
            var pos = new Vector2(at.x * 0.35f, at.y + cardH * 0.5f + 28f);
            pos.x = Mathf.Clamp(pos.x, -halfW + cardW * 0.5f, halfW - cardW * 0.5f);
            pos.y = Mathf.Clamp(pos.y, -halfH + cardH * 0.5f, halfH - cardH * 0.5f);
            var size = new Vector2(cardW, cardH);
            var root = Popover(layer, "tip", out var card, size, pos);
            root.Find("hit").GetComponent<Image>().color = new Color(0.02f, 0.05f, 0.1f, 0.42f);

            string sk = SlotSkin(it);
            int tier = sk == "slot_red" ? 4 : sk == "slot_orange" ? 3 : sk == "slot_purple" ? 2 : sk == "slot_blue" ? 1 : 0;
            Color headCol = sk == "slot_wood" ? Pal.Hex("B8874D") : QualBanner(tier);
            Color strokeCol = sk == "slot_wood" ? Pal.Hex("3B240E") : QualStroke(tier);
            float top = cardH * 0.5f;
            float seam = top - headH;
            Ui.Box(card, size + new Vector2(8, 8), Vector2.zero, Pal.Hex("FAF8F2"), Art.Rounded);
            Ui.Box(card, new Vector2(cardW, headH), new Vector2(0, top - headH * 0.5f), headCol, Art.Rounded);
            Ui.Box(card, new Vector2(cardW, 36), new Vector2(0, seam + 18f), headCol, Art.White);
            Ui.Box(card, new Vector2(cardW, cardH - headH), new Vector2(0, seam - (cardH - headH) * 0.5f), Pal.Hex("F6F3EC"), Art.Rounded);
            Ui.Box(card, new Vector2(cardW, 24), new Vector2(0, seam - 12f), Pal.Hex("F6F3EC"), Art.White);
            float textLeft = -cardW * 0.5f + padX;
            float textCenter = textLeft + contentW * 0.5f;
            Ui.Box(card, new Vector2(contentW, 3), new Vector2(textCenter, seam), headCol.Mul(0.82f), Art.White);

            float iconX = -cardW * 0.5f + padX + 68f;
            var iconPos = new Vector2(iconX, top - headH * 0.5f);
            Slot(card, sk, 136, iconPos);
            if (it.Cur == Cur.Shard)
            {
                var mask = Ui.Rect(card, "bustMask");
                mask.sizeDelta = Vector2.one * 104f;
                mask.anchoredPosition = iconPos + new Vector2(0, 1);
                mask.gameObject.AddComponent<RectMask2D>();
                Ui.Icon(mask, CurIcon(it), 100, new Vector2(0, -1));
                Ui.Icon(card, "ic_shard", 42, iconPos + new Vector2(-38, 38));
            }
            else
            {
                Ui.Icon(card, CurIcon(it), 96, iconPos + new Vector2(0, 2));
            }

            float nameLeft = iconX + 68f + 22f;
            float nameW = cardW * 0.5f - padX - nameLeft;
            float nameX = nameLeft + nameW * 0.5f;
            Ui.Outlined(card, CurName(it), 40, Color.white, new Vector2(nameX, iconPos.y + 24f), new Vector2(nameW, 52), strokeCol, 2.4f, TextAnchor.MiddleLeft);
            Ui.Outlined(card, it.Cur == Cur.Shard ? "乡亲碎片" : "道具", 26, Color.white, new Vector2(nameX, iconPos.y - 26f), new Vector2(nameW, 38), strokeCol, 1.8f, TextAnchor.MiddleLeft);

            float descTop = seam - bodyTop;
            var descLabel = Ui.Label(card, desc, descSize, Pal.Hex("3C3A36"), new Vector2(textCenter, descTop - descH * 0.5f), new Vector2(contentW, descH), TextAnchor.UpperLeft, Fonts.Bold);
            descLabel.lineSpacing = descLead;
            descLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            descLabel.verticalOverflow = VerticalWrapMode.Overflow;
            float fromTop = descTop - descH - gap;
            var fromLabel = Ui.Label(card, from, fromSize, Pal.Hex("2B6E9E"), new Vector2(textCenter, fromTop - fromH * 0.5f), new Vector2(contentW, fromH), TextAnchor.UpperLeft, Fonts.Heavy);
            fromLabel.lineSpacing = fromLead;
            fromLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            fromLabel.verticalOverflow = VerticalWrapMode.Overflow;
        }

        // ---------------- 关卡列表 ----------------

        public static void LevelList(Transform layer, int chapter = 0)
        {
            int maxCh = Mathf.Min(Defs.Chapters.Length, Defs.Level(Mathf.Min(Defs.LevelCount, S.Cleared + 1)).Chapter);
            if (chapter <= 0) chapter = Defs.Level(S.Selected).Chapter;
            chapter = Mathf.Clamp(chapter, 1, maxCh);
            var ch = Defs.Chapters[chapter - 1];
            float ph = Mathf.Min(1500, Ui.Height - Ui.SafeTop - 240);
            var m = Modal(layer, "levels", $"第{chapter}章 · {ch.Name}", new Vector2(960, ph), out var p);
            float top = ph * 0.5f;
            if (chapter > 1) ArrowIn(p, new Vector2(-396, top - 66), -1, () => LevelList(layer, chapter - 1));
            if (chapter < maxCh) ArrowIn(p, new Vector2(396, top - 66), 1, () => LevelList(layer, chapter + 1));
            int stars = Meta.ChapterStars(S, chapter);
            Ui.Icon(p, "ic_star", 44, new Vector2(-284, top - 66));
            Bar(p, new Vector2(-28, top - 66), new Vector2(436, 26), stars / 30f, Pal.Gold, $"本章星数 {stars}/30");
            var chBoxBtn = Ui.Rect(p, "chapStarChest");
            chBoxBtn.anchoredPosition = new Vector2(252, top - 66);
            chBoxBtn.sizeDelta = new Vector2(78, 78);
            var chBoxIc = Ui.Icon(chBoxBtn, "ic_chest_gold", 66, Vector2.zero);
            bool chCan = false;
            for (int k = 0; k < 3; k++) if (Meta.CanOpenChest(S, chapter, k)) chCan = true;
            if (chCan) Dot(chBoxBtn, new Vector2(26, 26));
            int chNo = chapter;
            var chBoxHit = Ui.Box(chBoxBtn, new Vector2(88, 84), Vector2.zero, new Color(0, 0, 0, 0), Art.White, "hit");
            Ui.Tap(chBoxHit, () => ChapterChests(layer, chNo), chBoxIc.transform);

            float wellTop = top - 116f;
            float wellBot = -top + 48f;
            Ui.Skin(p, "modal_well", new Vector2(900, wellTop - wellBot + 14f), new Vector2(0, (wellTop + wellBot) * 0.5f), 1f);
            float rowH = Mathf.Min(116, (wellTop - wellBot - 12f) / Defs.LevelsPerChapter);
            for (int i = 0; i < Defs.LevelsPerChapter; i++)
            {
                int n = (chapter - 1) * Defs.LevelsPerChapter + i + 1;
                var st = Defs.Level(n);
                bool open = n <= S.Cleared + 1, sel = n == S.Selected;
                var r = Ui.Rect(p, "lv" + n);
                r.anchoredPosition = new Vector2(0, wellTop - 6f - rowH * 0.5f - i * rowH);
                r.sizeDelta = new Vector2(876, rowH - 8);
                string rSkin = sel ? "row_claim" : open ? "row" : "row_done";
                var face = Ui.Skin(r, rSkin, new Vector2(876, rowH - 8), Vector2.zero, 0.85f);
                var bd = Defs.Enemy(st.LeaderKind);
                var ic = Ui.Icon(r, bd.Art, rowH - 22, new Vector2(-376, 0));
                if (!open) ic.color = new Color(0.28f, 0.30f, 0.34f, 0.75f);
                Ui.Label(r, $"{n}. {st.Name}", 31, open ? WarmTitle : WarmSub, new Vector2(-108, 15), new Vector2(400, 42), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Label(r, st.IsChapterBoss ? $"章节首领 · {bd.Name}" : $"{st.Waves} 波 · 统领 {bd.Name}", 23, WarmSub, new Vector2(-108, -22), new Vector2(400, 34), TextAnchor.MiddleLeft, Fonts.Heavy);
                if (open)
                    for (int k = 0; k < 3; k++)
                    {
                        bool got = Meta.LevelChestGot(S, n, k);
                        bool ready = Meta.CanOpenLevelChest(S, n, k);
                        float x = 204 + k * 76;
                        var c = Ui.Icon(r, got ? ChestOpenArt(k) : ChestArt(k), 66, new Vector2(x, 4));
                        if (got) Check(r, new Vector2(x + 18, -18), 28);
                        else if (ready) Dot(c.transform, new Vector2(22, 22));
                        else c.color = new Color(1, 1, 1, 0.45f);
                    }
                else Ui.Icon(r, "ic_lock", 48, new Vector2(346, 0));
                int pick = n;
                Ui.Tap(face, () =>
                {
                    if (pick > S.Cleared + 1) { Ui.Toast("先通关前一关", 200); return; }
                    S.Selected = pick;
                    Save();
                    Close(m);
                }, r);
            }
        }

        static void ArrowIn(Transform p, Vector2 pos, int dir, Action act)
        {
            var b = Ui.Icon(p, "ui/arrow", 80, pos, "arrow");
            if (dir > 0) b.rectTransform.localScale = new Vector3(-1, 1, 1);
            Ui.Tap(b, act);
        }

        public static string ChestArt(int k) => k == 0 ? "ic_chest_wood" : k == 1 ? "ic_chest_silver" : "ic_chest_gold";

        public static string ChestOpenArt(int k) => k == 0 ? "ic_chest_wood_open" : k == 1 ? "ic_chest_silver_open" : "ic_chest_open";

        public static string ChestOpenArt(string closedArt) =>
            closedArt == "ic_chest_wood" ? "ic_chest_wood_open"
            : closedArt == "ic_chest_silver" ? "ic_chest_silver_open"
            : "ic_chest_open";

        /// <summary>已领取：绿底白勾，压在宝箱右下角。</summary>
        public static void Check(Transform p, Vector2 pos, float size)
        {
            Ui.Icon(p, "ic_check", size + 6f, pos, "check");
        }

        // ---------------- 章节星级宝箱 ----------------

        public static void ChapterChests(Transform layer, int chapter)
        {
            var ch = Defs.Chapters[chapter - 1];
            Modal(layer, "chapterChest", "章节星级宝箱", new Vector2(920, 740), out var p, Pal.Gold);
            int stars = Meta.ChapterStars(S, chapter);
            Ui.Label(p, $"第{chapter}章 · {ch.Name}", 32, WarmTitle, new Vector2(0, 250), new Vector2(800, 44), TextAnchor.MiddleCenter, Fonts.Heavy);

            Ui.Skin(p, "quest_tray", new Vector2(836, 410), new Vector2(0, 6), 1f);
            Ui.Icon(p, "ic_star", 60, new Vector2(-346, 134));
            Bar(p, new Vector2(36, 134), new Vector2(648, 28), stars / 30f, Pal.Gold, $"{stars}/30");

            for (int k = 0; k < 3; k++)
            {
                float x = (k - 1) * 260;
                bool got = (S.ChestClaimed[chapter - 1] & (1 << k)) != 0;
                bool can = Meta.CanOpenChest(S, chapter, k);
                var c = Ui.Rect(p, "chBox" + k);
                c.anchoredPosition = new Vector2(x, -36);
                c.sizeDelta = new Vector2(180, 210);
                string boxSlot = k == 2 ? "slot_orange" : k == 1 ? "slot_blue" : "slot_wood";
                var sl = Slot(c, boxSlot, 148, new Vector2(0, 18));
                if (got) sl.color = new Color(0.84f, 0.84f, 0.84f, 0.85f);
                var ic = Ui.Icon(c, got ? ChestOpenArt(k) : ChestArt(k), 106, new Vector2(0, 20));
                Ui.Label(c, $"{Meta.ChestStars[k]} 星", 28, can ? Pal.Hex("B85C08") : WarmTitle, new Vector2(0, -82), new Vector2(160, 36), TextAnchor.MiddleCenter, Fonts.Heavy);
                if (got) Check(c, new Vector2(46, -28), 38);
                if (can)
                {
                    Dot(c, new Vector2(62, 78));
                    Tween.Run(ic, 999f, kk => ic.transform.localRotation = Quaternion.Euler(0, 0, 7f * Mathf.Sin(kk * 999f * 8f)));
                }
                int ck = k;
                Ui.Tap(sl, () =>
                {
                    if (!Meta.CanOpenChest(S, chapter, ck)) { Chest(layer, chapter, ck); return; }
                    var got2 = Meta.OpenChest(S, chapter, ck);
                    Save();
                    ChapterChests(layer, chapter);
                    ShowRewards(layer, $"{Meta.ChestStars[ck]} 星宝箱", got2);
                }, c);
            }
            Ui.Label(p, "满血通关得 3 星 · 半血 2 星 · 通关 1 星", 24, WarmSub, new Vector2(0, -258), new Vector2(800, 38), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        // ---------------- 守村宴 ----------------

        static readonly string[] MealNames = { "早宴", "午宴", "晚宴", "夜宵" };

        public static void Meals(Transform layer)
        {
            int hour = DateTime.Now.Hour;
            Modal(layer, "meals", "守村宴", new Vector2(940, 1000), out var p, Pal.Gold, 24f);
            WelfareBottomTabs(p, layer, 500f, 4);
            Ui.Skin(p, "quest_tray", new Vector2(816, 188), new Vector2(0, 318), 1f);
            Ui.Icon(p, "ic_feast", 120, new Vector2(-300, 318));
            Ui.Label(p, "幸福村每日四顿大宴", 26, WarmTitle, new Vector2(78, 362), new Vector2(560, 36), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(p, "错过的时辰当天均可免费补领", 26, WarmTitle, new Vector2(78, 322), new Vector2(560, 36), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(p, $"每顿犒赏体力 +{Meta.MealStamina}", 24, Pal.GreenDeep, new Vector2(78, 280), new Vector2(560, 34), TextAnchor.MiddleLeft, Fonts.Heavy);

            Ui.Skin(p, "modal_well", new Vector2(820, 514), new Vector2(0, -40), 1f);
            for (int i = 0; i < Meta.MealHours.Length; i++)
            {
                bool taken = (S.Meals & (1 << i)) != 0, ready = hour >= Meta.MealHours[i] && !taken;
                var r = Ui.Rect(p, "meal" + i);
                r.anchoredPosition = new Vector2(0, 142 - i * 122);
                r.sizeDelta = new Vector2(796, 112);
                Ui.Skin(r, ready ? "row_claim" : taken ? "row_done" : "row", new Vector2(796, 112), Vector2.zero);
                Slot(r, "slot_wood", 86, new Vector2(-334, 0));
                Ui.Icon(r, "ic_feast", 68, new Vector2(-334, 2));
                Ui.Label(r, $"{MealNames[i]}  {Meta.MealHours[i]:00}:00", 31, taken ? WarmSub : WarmTitle, new Vector2(-106, 0), new Vector2(320, 48), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Label(r, $"体力 +{Meta.MealStamina}", 28, Pal.GreenDeep, new Vector2(126, 0), new Vector2(190, 44), TextAnchor.MiddleCenter, Fonts.Heavy);
                if (taken)
                {
                    Check(r, new Vector2(248, 0), 34);
                    Ui.Label(r, "已享用", 26, WarmSub, new Vector2(352, 0), new Vector2(108, 40), TextAnchor.MiddleLeft, Fonts.Heavy);
                }
                else if (ready)
                    Badge(r, "可开席", Pal.Gold, new Vector2(138, 54), new Vector2(308, 0), 25);
                else
                    Ui.Label(r, "未到时辰", 25, WarmSub, new Vector2(308, 0), new Vector2(150, 40), TextAnchor.MiddleCenter, Fonts.Heavy);
            }
            int n = Meta.MealsReady(S, hour);
            var btn = Ui.Btn(p, n > 0 ? "立即开席" : "还没到饭点", new Vector2(356, 108), new Vector2(0, -384), n > 0 ? Pal.Gold : Pal.Slate, () =>
            {
                int got = Meta.EatMeals(S, DateTime.Now.Hour);
                if (got <= 0) { Ui.Toast("还没到饭点", 200); return; }
                Save();
                Meals(layer);
                ShowRewards(layer, "守村宴", new List<Item> { new Item(Cur.Stamina, got) });
            }, 40);
            if (n > 0) Dot(btn, new Vector2(162, 42));
        }

        // ---------------- 村委手册（已并入新版「武器 · 装备守村手册」，保留入口兼容） ----------------

        public static void Tome(Transform layer, Action changed = null) => WeaponSword(layer, changed, 0);

        /// <summary>单行说明：禁止自动换行，避免溢出后压到下一行。</summary>
        static void OneLine(Text t)
        {
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1f;
        }

        // ---------------- 杏黄旗（已升级为「防线 · 幸福村机关」，保留入口兼容） ----------------

        public static void Flag(Transform layer, Action changed = null) => CastleDefense(layer, changed);

        // ---------------- 装备箱 ----------------

        public static void GearBox(Transform layer, Action changed = null)
        {
            float before = Meta.TeamPower(S);
            var d = Meta.OpenGearBox(S, new Rng(Environment.TickCount));
            if (d == null) { Ui.Toast("没有装备箱：主线满血宝箱 / 巡村 / 活跃获得", 200); return; }
            Save();
            var g = d.Value;
            var eq = g.Item;
            var e = Meta.Equips[g.Slot];
            var qc = EquipQualColor(g.Quality);
            Modal(layer, "gearbox", "开启村长装备箱", new Vector2(900, 960), out var p, EquipQualBanner(g.Quality));
            Ui.Box(p, new Vector2(340, 340), new Vector2(0, 240), qc.A(0.48f), Art.SoftDot);
            Slot(p, EquipQualSlot(g.Quality), 210, new Vector2(0, 240));
            var ic = Ui.Icon(p, e.Icon, 148, new Vector2(0, 242));
            if (eq != null && Meta.EquipHasSpecial(eq))
                Ui.Icon(p, "ic_special_seal", 56, new Vector2(-74, 314));
            Tween.Pop(ic.transform, 0.4f, 0.1f);

            Ui.Outlined(p, $"{Meta.EquipLevelOfTier(g.Tier)}级 {Meta.EquipQualityNames[g.Quality]}·{e.Name}", 42, qc,
                new Vector2(0, 96), new Vector2(780, 56), Pal.Ink, 2.8f);
            Ui.Label(p, g.Upgraded ? "比当前装备更强！可一键穿戴继承强化等级" : "已收入装备背包，可洗炼词条或熔炼为炼器石",
                26, g.Upgraded ? Pal.GreenDeep : Pal.SubInk, new Vector2(0, 40), new Vector2(820, 40), TextAnchor.MiddleCenter, Fonts.Heavy);

            // 词条预览卡片
            var affBox = Ui.Box(p, new Vector2(812, 236), new Vector2(0, -110), Pal.Hex("EFE9DB"), Art.RoundedSmall);
            if (eq != null && eq.AffixKind != null && eq.AffixKind.Length > 0)
            {
                for (int i = 0; i < eq.AffixKind.Length; i++)
                {
                    Ui.Label(affBox.transform, "· " + Meta.EquipAffixText(eq.AffixKind[i], eq.AffixRank[i], eq.Slot, true),
                        25, Pal.Ink, new Vector2(0, 74 - i * 68), new Vector2(760, 54), TextAnchor.MiddleLeft, Fonts.Heavy);
                }
            }
            else
            {
                Ui.Label(affBox.transform, "基础装备（无附加词条，适合穿戴过渡或分解换取炼器石）",
                    24, Pal.SubInk, Vector2.zero, new Vector2(760, 56), TextAnchor.MiddleCenter, Fonts.Heavy);
            }

            if (!Meta.HasGuideFlag(S, Meta.GF_GearBox)) GuideCtrl.NotifySoftAction(Meta.GF_GearBox);

            // 快捷操作行：直接穿戴 + 天火淬炼直达
            float midY = -284f;
            if (eq != null && g.Upgraded && !Meta.IsEquipEquipped(S, eq.Id))
            {
                bool canTemper = Meta.CanAdTemper(S, eq);
                var wearBtn = Ui.Btn(p, "立即穿戴", new Vector2(canTemper ? 360 : 440, 86), new Vector2(canTemper ? -194 : 0, midY), Pal.Green, () =>
                {
                    float p0 = Meta.TeamPower(S);
                    Meta.EquipItem(S, eq.Id);
                    Save();
                    if (!Meta.HasGuideFlag(S, Meta.GF_GearBox)) GuideCtrl.NotifySoftAction(Meta.GF_GearBox);
                    Sfx.Play(Snd.Unlock, 0.9f);
                    float p1 = Meta.TeamPower(S);
                    if (p1 > p0) MetaFx.StatUp(layer, "战力", p0, p1);
                    Close((RectTransform)layer.Find("modal_gearbox"));
                    changed?.Invoke();
                    GuideCtrl.NotifyRefresh();
                }, 32);
                GuideAnchor.Bind(wearBtn, "gearbox_equip_btn");
                if (canTemper)
                {
                    Ui.Btn(p, "天火淬炼升品", new Vector2(360, 86), new Vector2(194, midY), Pal.Orange, () =>
                    {
                        Close((RectTransform)layer.Find("modal_gearbox"));
                        MetaEquipUi.EquipDetail(layer, eq.Id, changed);
                    }, 30, "ic_temper");
                }
            }
            else if (eq != null && Meta.CanAdTemper(S, eq))
            {
                Ui.Btn(p, "前往天火淬炼升品", new Vector2(440, 86), new Vector2(0, midY), Pal.Orange, () =>
                {
                    Close((RectTransform)layer.Find("modal_gearbox"));
                    MetaEquipUi.EquipDetail(layer, eq.Id, changed);
                }, 30, "ic_temper");
            }

            float botY = -396f;
            if (S.GearBoxes > 0)
            {
                var clBtn = Ui.Btn(p, "关闭", new Vector2(280, 96), new Vector2(-206, botY), Pal.Slate, () => Close((RectTransform)layer.Find("modal_gearbox")), 34);
                var agBtn = Ui.Btn(p, $"再开一个（{S.GearBoxes}）", new Vector2(420, 96), new Vector2(166, botY), Pal.Gold, () => GearBox(layer, changed), 34, "ic_gearbox");
                GuideAnchor.Bind(clBtn, "gearbox_ok_btn");
                GuideAnchor.Bind(agBtn, "gearbox_again_btn");
            }
            else if (S.AdGearBox < Meta.AdGearBoxMax)
            {
                int adLeft = Meta.AdGearBoxMax - S.AdGearBox;
                var okBtn = Ui.Btn(p, "好的", new Vector2(280, 96), new Vector2(-190, botY), Pal.Azure, () => Close((RectTransform)layer.Find("modal_gearbox")), 36);
                GuideAnchor.Bind(okBtn, "gearbox_ok_btn");
                Ui.Btn(p, $"免费再开 ({adLeft})", new Vector2(380, 96), new Vector2(166, botY), Pal.Green, () =>
                {
                    Ads.Show("gear_box", () =>
                    {
                        S.AdGearBox++;
                        S.GearBoxes++;
                        Save();
                        GearBox(layer, changed);
                    });
                }, 32, "ic_ad");
            }
            else
            {
                var okBtn = Ui.Btn(p, "好的", new Vector2(340, 96), new Vector2(0, botY), Pal.Azure, () => Close((RectTransform)layer.Find("modal_gearbox")), 36);
                GuideAnchor.Bind(okBtn, "gearbox_ok_btn");
            }

            Sfx.Play(g.Quality >= 3 ? Snd.Unlock : Snd.Coin);
            if (g.Quality >= 3) MetaFx.Burst(p, new Vector2(0, 240), 14, 320, qc);
            changed?.Invoke();
        }

        // ---------------- 守村酒馆（招募信物每周半价定向换已拥有乡亲碎片） ----------------

        public static void Tavern(Transform layer, Action changed = null)
        {
            float ph = Mathf.Min(1480, Ui.Height - Ui.SafeTop - 260);
            Modal(layer, "tavern", "守村酒馆 · 信物兑换", new Vector2(960, ph), out var p, Pal.Hex("2B769E"));
            float top = ph * 0.5f;
            int cred = Meta.RecruitCredits(S);
            Ui.Skin(p, "dark", new Vector2(890, 108), new Vector2(0, top - 110), 1f);
            Ui.Icon(p, "ic_credit", 74, new Vector2(-396, top - 108));
            Ui.Outlined(p, $"守村信物：<color=#FFE066>{cred}</color>", 31, Color.white, new Vector2(-148, top - 108), new Vector2(400, 44), Pal.Ink, 2f, TextAnchor.MiddleLeft);
            Ui.Label(p, "每招募1次赠10信物 · 每周每位前10片享5折", 22, Pal.Hex("B8D8EE"), new Vector2(210, top - 108), new Vector2(420, 40), TextAnchor.MiddleRight, Fonts.Heavy);

            var owned = new System.Collections.Generic.List<HeroId>();
            for (int h = 0; h < Defs.HeroCount; h++)
                if (Meta.Owned(S, (HeroId)h)) owned.Add((HeroId)h);
            owned.Sort((a, b) =>
            {
                bool la = Array.IndexOf(S.Lineup, (int)a) >= 0, lb = Array.IndexOf(S.Lineup, (int)b) >= 0;
                if (la != lb) return la ? -1 : 1;
                int r = Defs.Hero(b).Rarity.CompareTo(Defs.Hero(a).Rarity);
                return r != 0 ? r : S.HeroLv[(int)b].CompareTo(S.HeroLv[(int)a]);
            });

            float viewH = ph - 228f;
            Ui.Skin(p, "modal_well", new Vector2(906, viewH + 16f), new Vector2(0, top - 178f - viewH * 0.5f), 1f);
            var view = Ui.Rect(p, "view");
            view.anchorMin = view.anchorMax = new Vector2(0.5f, 1f);
            view.pivot = new Vector2(0.5f, 1f);
            view.sizeDelta = new Vector2(890, viewH);
            view.anchoredPosition = new Vector2(0, -178);
            view.gameObject.AddComponent<RectMask2D>();
            Ui.Fill(view, new Color(0, 0, 0, 0.001f), true, "hit");
            const float rowH = 136f;
            var content = Ui.Rect(view, "content");
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(890, Mathf.Max(viewH, owned.Count * rowH + 20f));
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Elastic;

            for (int i = 0; i < owned.Count; i++)
            {
                var h = owned[i];
                var d = Defs.Hero(h);
                int lv = S.HeroLv[(int)h];
                int need = Meta.ShardCost(lv);
                int price = Meta.NextShardCreditPrice(S, h);
                int halfLeft = Meta.HalfLeft(S, h);
                var r = Ui.Rect(content, "row_" + h);
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
                r.sizeDelta = new Vector2(876, 126);
                r.anchoredPosition = new Vector2(0, -70 - i * rowH);
                Ui.Skin(r, lv >= Meta.MaxHeroLv ? "row_done" : "row", new Vector2(876, 126), Vector2.zero);
                Slot(r, RaritySlot(d.Rarity), 96, new Vector2(-372, 1));
                var mask = Ui.Rect(r, "bustMask");
                mask.sizeDelta = Vector2.one * 74f;
                mask.anchoredPosition = new Vector2(-372, 2);
                mask.gameObject.AddComponent<RectMask2D>();
                Ui.Icon(mask, d.Art, 72, new Vector2(0, -1));
                Ui.Label(r, $"{d.Name}  Lv.{lv}", 29, WarmTitle, new Vector2(-132, 26), new Vector2(310, 38), TextAnchor.MiddleLeft, Fonts.Heavy);
                Bar(r, new Vector2(-178, -22), new Vector2(216, 22), Mathf.Clamp01(S.Shards[(int)h] / (float)Mathf.Max(1, need)), Pal.Azure, $"{S.Shards[(int)h]}/{need}");
                Ui.Label(r, halfLeft > 0 ? $"本周半价剩 {halfLeft} 片" : "原价兑换", 21, halfLeft > 0 ? Pal.GreenDeep : WarmSub,
                    new Vector2(68, -22), new Vector2(210, 30), TextAnchor.MiddleLeft, Fonts.Heavy);
                bool can1 = cred >= price && lv < Meta.MaxHeroLv;
                var hCopy = h;
                Ui.Btn(r, lv >= Meta.MaxHeroLv ? "已满级" : $"兑1片({price})", new Vector2(212, 78), new Vector2(312, 0),
                    can1 ? (halfLeft > 0 ? Pal.Gold : Pal.Teal) : Pal.Slate, () =>
                    {
                        if (!Meta.BuyHeroShardWithCredits(S, hCopy, 1))
                        {
                            Sfx.Play(Snd.Deny);
                            Ui.Toast("守村信物不足：敲锣摇人每抽赠 10 信物", 200);
                            return;
                        }
                        Save();
                        Sfx.Play(Snd.Coin, 0.85f);
                        Tavern(layer, changed);
                        changed?.Invoke();
                    }, 28);
            }
        }

        // ---------------- 战前敌情与抗性预览 ----------------

        public static void StageEnemies(Transform layer, LevelDef st)
        {
            var b = new Battle(1, Meta.Lineup(S), st);
            var list = b.StageRoster();
            float rowH = 140f;
            float ph = Mathf.Clamp(list.Count * rowH + 220f, 640f, Mathf.Min(1440f, Ui.Height - Ui.SafeTop - 260f));
            Modal(layer, "stageEnemies", st.Title, new Vector2(920, ph), out var p, Pal.Hex("2C6E98"));
            float top = ph * 0.5f;

            // 阵容克制自检提醒
            var lu = Meta.Lineup(S);
            bool hasFly = false, hasArmor = false, hasRange = false, hasMagic = false;
            foreach (var k in list)
            {
                var ed = Defs.Enemy(k);
                if (ed.Flying) hasFly = true;
                if (ed.PhysResist >= 0.25f) hasArmor = true;
            }
            foreach (var h in lu)
            {
                var hd = Defs.Hero(h);
                if (!hd.Melee && hd.Carry) hasRange = true;
                if (!hd.Physical && hd.Carry) hasMagic = true;
            }
            string advice = hasFly && !hasRange ? "<color=#D94436>提示：本关有飞禽，建议至少上阵 1 位射手/法师！</color>"
                : hasArmor && !hasMagic ? "<color=#D67E18>提示：本关重甲减免物理伤害，上阵火/雷/风系乡亲更轻松！</color>"
                : st.BuffRole.HasValue ? $"<color=#1E9438>本关推荐：{st.BuffText}</color>" : "阵容完备，可随时守村！";
            Ui.Label(p, advice, 25, Pal.Ink, new Vector2(0, top - 82), new Vector2(850, 42), TextAnchor.MiddleCenter, Fonts.Heavy);

            for (int i = 0; i < list.Count; i++)
            {
                var d = Defs.Enemy(list[i]);
                float y = top - 168f - i * rowH;
                if (y < -top + 70f) break;
                var r = Ui.Rect(p, "en_" + i);
                r.anchoredPosition = new Vector2(0, y);
                r.sizeDelta = new Vector2(860, 128);
                Ui.Skin(r, "row", new Vector2(860, 128), Vector2.zero);
                Ui.Icon(r, d.Art, 100, new Vector2(-364, 4));
                const int nameSize = 30;
                float textLeft = -300f;
                float nameW = nameSize * d.Name.Length + 4f;
                var name = Ui.Label(r, d.Name, nameSize, Pal.Ink, new Vector2(textLeft + nameW * 0.5f, 28), new Vector2(nameW, 40), TextAnchor.MiddleLeft, Fonts.Heavy);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                var tags = EnemyText.Tags(d);
                if (d.Big) tags.Insert(0, (EnemyText.RankName(d), EnemyText.RankColor(d)));
                float tagLeft = textLeft + nameW + 10f;
                foreach (var (text, color) in tags)
                {
                    float tw = 24f * text.Length + 24f;
                    if (tagLeft + tw > 400f) break;
                    var tg = Ui.Box(r, new Vector2(tw, 32), new Vector2(tagLeft + tw * 0.5f, 28), color, Art.RoundedSmall);
                    Ui.Outlined(tg.transform, text, 18, Color.white, new Vector2(0, 1), new Vector2(tw, 32), color.Mul(0.45f), 1.2f);
                    tagLeft += tw + 6f;
                }
                var body = Ui.Label(r, EnemyText.SheetBody(d), 22, Pal.SubInk, new Vector2(textLeft + 340f, -36), new Vector2(680, 76), TextAnchor.UpperLeft, Fonts.Heavy);
                body.lineSpacing = 0.92f;
            }
        }

        // ---------------- 阵容羁绊一览 ----------------

        public static void BondTip(Transform layer, HeroId[] lineup)
        {
            Modal(layer, "bonds", "守村羁绊与元素联招", new Vector2(900, 1340), out var p, Pal.Hex("2A749E"));
            int roleN = Defs.DistinctRoles(lineup, out _);
            float roleB = Defs.RoleSynergyBonus(lineup);
            var activeReacts = Defs.ActiveElementReactions(lineup);

            // 1. 异职同心总览
            Ui.Skin(p, "dark", new Vector2(828, 122), new Vector2(0, 532), 1f);
            Ui.Outlined(p, $"异职同心（当前上阵 {roleN} 种职业）", 29, Pal.Champagne, new Vector2(0, 556), new Vector2(780, 40), Pal.Ink, 1.8f);
            Ui.Label(p, $"2职 +3% · 3职 +7% · 4职 +12%   当前生效：<color=#7CF29A>+{Mathf.RoundToInt(roleB * 100f)}%</color>",
                23, Pal.Cream, new Vector2(0, 510), new Vector2(780, 36), TextAnchor.MiddleCenter, Fonts.Heavy);

            // 2. 村口三系元素反应联招（v1.4.0 Sprint D2 + v1.4.1 大字高可读排版）
            var elemSec = Ui.Pill(p, new Vector2(316, 44), new Vector2(-262, 434),
                activeReacts.Count > 0 ? Ui.PillStyle.Gold : Ui.PillStyle.Obsidian, "elemSec");
            var elemTxt = Ui.Outlined(elemSec.transform, $"村口元素联招 · {activeReacts.Count}/3", 21, Color.white,
                Vector2.zero, new Vector2(292, 36), Pal.Ink, 1.5f);
            elemTxt.resizeTextForBestFit = false;
            var elemTip = Ui.Label(p, "同队携双系乡亲 · 局内自动触发", 21, WarmSub,
                new Vector2(166, 434), new Vector2(490, 38), TextAnchor.MiddleRight, Fonts.Heavy);
            elemTip.resizeTextForBestFit = false;

            Ui.Skin(p, "modal_well", new Vector2(842, 356), new Vector2(0, 224), 1f);
            for (int i = 0; i < Defs.ElementReactions.Length; i++)
            {
                var rd = Defs.ElementReactions[i];
                bool on = activeReacts.Exists(x => x.Kind == rd.Kind);
                float y = 336f - i * 112f;
                var r = Ui.Rect(p, "react_" + i);
                r.anchoredPosition = new Vector2(0, y);
                r.sizeDelta = new Vector2(816, 102);
                Ui.Skin(r, on ? "row_claim" : "row", new Vector2(816, 102), Vector2.zero, 0.6f);
                var tagP = Ui.Pill(r, new Vector2(126, 38), new Vector2(-334, 0),
                    on ? (rd.Kind == Defs.ElementReactKind.FireWind ? Ui.PillStyle.Crimson : rd.Kind == Defs.ElementReactKind.FireThunder ? Ui.PillStyle.Gold : Ui.PillStyle.Azure)
                       : Ui.PillStyle.Obsidian, "tag");
                Ui.Outlined(tagP.transform, rd.Tag, 19, Color.white, Vector2.zero, new Vector2(110, 32), Pal.Ink, 1.4f);
                Ui.Label(r, $"「{rd.Name}」{rd.Formula}", 24, on ? Pal.Champagne : WarmTitle,
                    new Vector2(-42, 22), new Vector2(440, 36), TextAnchor.MiddleLeft, Fonts.Heavy);
                var descLbl = Ui.Label(r, rd.Desc, 21, on ? Pal.Hex("8CF2AE") : WarmSub,
                    new Vector2(58, -20), new Vector2(636, 46), TextAnchor.MiddleLeft, Fonts.Bold);
                descLbl.resizeTextForBestFit = false;
                descLbl.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (on)
                {
                    var actP = Ui.Pill(r, new Vector2(118, 36), new Vector2(332, 22), Ui.PillStyle.Jade, "on");
                    Ui.Outlined(actP.transform, "★生效中", 19, Color.white, Vector2.zero, new Vector2(102, 30), Pal.Hex("0E3A18"), 1.3f);
                }
            }

            // 3. 乡亲情义羁绊
            var bondSec = Ui.Pill(p, new Vector2(228, 44), new Vector2(-305, 8), Ui.PillStyle.Azure, "bondSec");
            Ui.Outlined(bondSec.transform, "乡亲情义羁绊", 21, Color.white, Vector2.zero, new Vector2(204, 36), Pal.Ink, 1.5f);

            Ui.Skin(p, "modal_well", new Vector2(842, 540), new Vector2(0, -296), 1f);
            for (int i = 0; i < Defs.Bonds.Length; i++)
            {
                var bd = Defs.Bonds[i];
                bool on = Array.IndexOf(lineup, bd.A) >= 0 && Array.IndexOf(lineup, bd.B) >= 0;
                float y = -82f - i * 84f;
                var r = Ui.Rect(p, "bond" + i);
                r.anchoredPosition = new Vector2(0, y);
                r.sizeDelta = new Vector2(816, 76);
                Ui.Skin(r, on ? "row_claim" : "row", new Vector2(816, 76), Vector2.zero, 0.6f);
                Ui.Label(r, $"「{bd.Name}」{Defs.Hero(bd.A).Name} + {Defs.Hero(bd.B).Name}", 25, on ? Pal.Champagne : WarmTitle,
                    new Vector2(-150, 0), new Vector2(460, 42), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Label(r, bd.Desc + (on ? "  ★生效中" : ""), 22, on ? Pal.Hex("7CF29A") : WarmSub,
                    new Vector2(216, 0), new Vector2(330, 42), TextAnchor.MiddleRight, Fonts.Heavy);
            }
        }
    }
}
