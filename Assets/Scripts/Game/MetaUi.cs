using System;
using System.Collections.Generic;
using Gp.PublishSdk;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Liangshan
{
    /// <summary>局外通用部件和弹窗：奖励格、红点、弹窗框，签到/任务/巡村/图鉴/设置/挑战/补给/招募结果/乡亲详情/锻造。</summary>
    public static partial class MetaUi
    {
        static SaveData S => Profile.S;

        // ---------------- 全游唯一权威五阶品质色系与皮肤（0=普通银灰, 1=稀有/精良晶蓝, 2=史诗星紫, 3=传说鎏金, 4=绝世赤金） ----------------

        public static Color RoleColor(Role r) => Pal.Hex(Defs.RoleColors[(int)r]).Mul(0.85f);

        public static int HeroTier(int r) => Mathf.Clamp(r - 1, 0, 4);

        public static Color QualColor(int tier) =>
            tier >= 4 ? Pal.Hex("E44836") : tier == 3 ? Pal.Hex("EEA622") : tier == 2 ? Pal.Hex("905CE8") : tier == 1 ? Pal.Hex("3B95EA") : Pal.Hex("8395A7");

        public static Color QualInk(int tier) =>
            tier >= 4 ? Pal.Hex("B5281A") : tier == 3 ? Pal.Hex("B56E06") : tier == 2 ? Pal.Hex("6735B8") : tier == 1 ? Pal.Hex("1A67B5") : Pal.Hex("4D5E70");

        public static string QualInkHex(int tier) =>
            tier >= 4 ? "B5281A" : tier == 3 ? "B56E06" : tier == 2 ? "6735B8" : tier == 1 ? "1A67B5" : "4D5E70";

        public static Color QualGlow(int tier) =>
            tier >= 4 ? Pal.Hex("FF907A") : tier == 3 ? Pal.Hex("FFE27A") : tier == 2 ? Pal.Hex("CFA8FF") : tier == 1 ? Pal.Hex("7CC6FF") : Pal.Hex("CBD8E6");

        public static Color QualBanner(int tier) =>
            tier >= 4 ? Pal.Hex("D84030") : tier == 3 ? Pal.Hex("E29B1E") : tier == 2 ? Pal.Hex("8452DC") : tier == 1 ? Pal.Hex("388CE0") : Pal.Hex("72869A");

        public static Color QualStroke(int tier) =>
            tier >= 4 ? Pal.Hex("48100A") : tier == 3 ? Pal.Hex("4A2804") : tier == 2 ? Pal.Hex("2E155C") : tier == 1 ? Pal.Hex("123A68") : Pal.Hex("243240");

        public static string QualSlot(int tier) =>
            tier >= 4 ? "slot_red" : tier == 3 ? "slot_orange" : tier == 2 ? "slot_purple" : tier == 1 ? "slot_blue" : "slot_grey";

        public static string QualCard(int tier) =>
            tier >= 4 ? "card_red" : tier == 3 ? "card_orange" : tier == 2 ? "card_purple" : tier == 1 ? "card_blue" : "card_grey";

        public static string QualEqCard(int tier) =>
            tier >= 4 ? "eqcard_red" : tier == 3 ? "eqcard_orange" : tier == 2 ? "eqcard_purple" : tier == 1 ? "eqcard_blue" : "eqcard_grey";

        // ---------------- 六阶装备装备品质色系（0凡品灰 1精良绿 2稀有蓝 3史诗紫 4传说金 5绝世红） ----------------

        public static Color EquipQualColor(int q) =>
            q >= 5 ? Pal.Hex("E44836") : q == 4 ? Pal.Hex("EEA622") : q == 3 ? Pal.Hex("905CE8") : q == 2 ? Pal.Hex("3B95EA") : q == 1 ? Pal.Hex("30B66A") : Pal.Hex("8395A7");

        public static Color EquipQualInk(int q) =>
            q >= 5 ? Pal.Hex("B5281A") : q == 4 ? Pal.Hex("B56E06") : q == 3 ? Pal.Hex("6735B8") : q == 2 ? Pal.Hex("1A67B5") : q == 1 ? Pal.Hex("1A7C44") : Pal.Hex("4D5E70");

        public static string EquipQualInkHex(int q) =>
            q >= 5 ? "B5281A" : q == 4 ? "B56E06" : q == 3 ? "6735B8" : q == 2 ? "1A67B5" : q == 1 ? "1A7C44" : "4D5E70";

        public static Color EquipQualGlow(int q) =>
            q >= 5 ? Pal.Hex("FF907A") : q == 4 ? Pal.Hex("FFE27A") : q == 3 ? Pal.Hex("CFA8FF") : q == 2 ? Pal.Hex("7CC6FF") : q == 1 ? Pal.Hex("7CEEB0") : Pal.Hex("CBD8E6");

        public static Color EquipQualBanner(int q) =>
            q >= 5 ? Pal.Hex("D84030") : q == 4 ? Pal.Hex("E29B1E") : q == 3 ? Pal.Hex("8452DC") : q == 2 ? Pal.Hex("388CE0") : q == 1 ? Pal.Hex("2CA460") : Pal.Hex("72869A");

        public static Color EquipQualStroke(int q) =>
            q >= 5 ? Pal.Hex("48100A") : q == 4 ? Pal.Hex("4A2804") : q == 3 ? Pal.Hex("2E155C") : q == 2 ? Pal.Hex("123A68") : q == 1 ? Pal.Hex("0E4826") : Pal.Hex("243240");

        public static string EquipQualSlot(int q) =>
            q >= 5 ? "slot_red" : q == 4 ? "slot_orange" : q == 3 ? "slot_purple" : q == 2 ? "slot_blue" : q == 1 ? "slot_green" : "slot_grey";

        public static string EquipQualEqCard(int q) =>
            q >= 5 ? "eqcard_red" : q == 4 ? "eqcard_orange" : q == 3 ? "eqcard_purple" : q == 2 ? "eqcard_blue" : q == 1 ? "eqcard_green" : "eqcard_grey";

        public static Image EquipEqCard(Transform p, int q, Vector2 size, Vector2 pos) =>
            Ui.Skin(p, EquipQualEqCard(q), size, pos, size.x / 200f, null, "eqcard");

        /// <summary>高清实体装备格（对标《永远的蔚蓝星球》背包装备格：六阶品质框 + 装备图 + 右下品阶「10级」+ 特效星印 + 更强绿箭头）。</summary>
        public static RectTransform EquipTile(Transform p, EquipData eq, Vector2 pos, float size, bool showEquippedTag, bool showBetterArrow, Action onTap)
        {
            var t = Ui.Rect(p, "eqtile_" + eq.Id);
            t.sizeDelta = Vector2.one * size;
            t.anchoredPosition = pos;
            var face = Slot(t, EquipQualSlot(eq.Quality), size - 4f, Vector2.zero);
            face.raycastTarget = true;
            Ui.Icon(t, Meta.Equips[eq.Slot].Icon, size * 0.68f, new Vector2(0f, size * 0.04f));

            // 右下品阶角标（10级 / 20级 …）
            Ui.Outlined(t, $"{Meta.EquipLevelOfTier(eq.Tier)}级", Mathf.RoundToInt(size * 0.145f), Color.white,
                new Vector2(size * 0.06f, -size * 0.34f), new Vector2(size * 0.78f, size * 0.22f), Pal.Hex("121D28"), 1.8f, TextAnchor.MiddleRight);

            if (Meta.EquipHasSpecial(eq))
                Ui.Icon(t, "ic_special_seal", size * 0.28f, new Vector2(-size * 0.33f, size * 0.33f));
            if (eq.Locked)
                Ui.Icon(t, "ic_lock", size * 0.20f, new Vector2(-size * 0.33f, -size * 0.31f));
            if (showEquippedTag)
            {
                var tag = Ui.Box(t, new Vector2(size * 0.42f, size * 0.17f), new Vector2(size * 0.24f, size * 0.35f), Pal.Teal, Art.Pill);
                Ui.Outlined(tag.transform, "已穿", Mathf.RoundToInt(size * 0.115f), Color.white, Vector2.zero, new Vector2(size * 0.42f, size * 0.17f), Pal.Ink, 1.1f);
            }
            else if (showBetterArrow)
            {
                Ui.Breathe(Ui.UpgradeMark(t, size * 0.22f, new Vector2(size * 0.34f, size * 0.34f)));
            }

            if (onTap != null) Ui.Tap(face, onTap, t);
            return t;
        }

        public static Color RarityColor(int r) => QualColor(HeroTier(r));
        public static string RarityName(int r) => r >= 5 ? "绝世" : r == 4 ? "传说" : r == 3 ? "史诗" : "稀有";

        public static string CurIcon(Item it)
        {
            switch (it.Cur)
            {
                case Cur.Ingot: return "ic_ingot";
                case Cur.Copper: return "ic_coins";
                case Cur.Iron: return "ic_iron";
                case Cur.Token: return "ic_token";
                case Cur.Stamina: return "ic_wine";
                case Cur.Page: return "ic_page";
                case Cur.Tome: return "ic_tome";
                case Cur.Silk: return "ic_silk";
                case Cur.Meteor: return "ic_meteor";
                case Cur.GearBox: return "ic_gearbox";
                case Cur.AnyShard: return "ic_anyshard";
                case Cur.Refine: return "ic_refine";
                case Cur.Hammer: return "ic_hammer";
                case Cur.ForgeStone: return "ic_forge_stone";
                default: return Defs.Hero(it.Hero).Art;
            }
        }

        public static string CurName(Item it)
        {
            switch (it.Cur)
            {
                case Cur.Ingot: return "星钻";
                case Cur.Copper: return "金币";
                case Cur.Iron: return "合金钢";
                case Cur.Token: return "大喇叭券";
                case Cur.Stamina: return "体力";
                case Cur.Page: return "村委手册残页";
                case Cur.Tome: return "村委手册";
                case Cur.Silk: return "防弹布";
                case Cur.Meteor: return "玄铁";
                case Cur.GearBox: return "装备箱";
                case Cur.AnyShard: return "随机碎片";
                case Cur.Refine: return "改装芯片";
                case Cur.Hammer: return "破译扳手";
                case Cur.ForgeStone: return "炼器石";
                default: return Defs.Hero(it.Hero).Name + "碎片";
            }
        }

        /// <summary>道具说明和来源（点道具弹的小卡片）。</summary>
        public static (string Desc, string From) CurInfo(Item it)
        {
            switch (it.Cur)
            {
                case Cur.Ingot: return ("村口通用贵重货币，可在幸福村集市兑换大喇叭券、破译扳手、改装芯片等珍稀物资", "关卡宝箱、每日任务、签到、敌军图鉴");
                case Cur.Copper: return ("乡亲升级、装备强化、激活天赋与村委手册研读的基础军饷", "主线通关、巡村收益、截获外星补给、宝箱");
                case Cur.Iron: return ("锻造强化村长六大部位装备铠甲，提升全军核心战力", "主线通关、巡村收益、日常挑战、装备熔炼");
                case Cur.Token: return ("在【敲锣摇人】中招揽村口乡亲，支持设定心愿乡亲定向 UP", "首通奖励、每日活跃、七日目标、幸福村集市");
                case Cur.Stamina: return ("主线守村、训练场挑战与关卡扫荡消耗的体能补给", "随时间自动恢复、每日守村宴、幸福村集市");
                case Cur.Page: return ("研读【武器·装备守村手册】左轨修为，永久提升基础攻击、全村集合伤害与每5级里程碑", "主线关卡 50% 血量 / 满血通关宝箱、巡村扫荡");
                case Cur.Tome: return ("参悟【武器·装备守村手册】右轨8阶绝学，解锁连斩、宽锋、破军与天罡必暴", "主线第 5、10、15…关满血通关宝箱");
                case Cur.Silk: return ("用于洗炼【披风·天罡防风衣】词条（洗炼自动升阶至不朽）及升级罡风护主技", "主线关卡宝箱、巡村收益、幸福村集市");
                case Cur.Meteor: return ("天外陨铁，用于打造与升级【防线·幸福村机关】，5级与10级解锁强力质变", "主线第 5、10、15…关满血通关宝箱、进度里程碑");
                case Cur.GearBox: return ("开启必得 1 件当前最高阶稀有~绝世实体装备，直接进装备背包对比穿戴", "主线满血宝箱、活跃宝箱、七日目标、巡村");
                case Cur.AnyShard: return ("随机转化为当前出战阵容中某位乡亲的升级碎片", "主线关卡宝箱、活跃宝箱、招募冲刺");
                case Cur.Refine: return ("村口最神秘的灵晶，可改变【史诗】及以上品质神宠徽章的结构，洗炼出全新徽章词条", "活跃宝箱、章节星级宝箱、幸福村集市");
                case Cur.Hammer: return ("蕴含星宿之力的锻造宝锤，可在【供销社·神宠寻宝】中敲开灵石获取高阶神宠徽章", "章节星级宝箱、活跃宝箱、幸福村集市");
                case Cur.ForgeStone: return ("熔炼多余装备淬炼出的灵石，专用于洗炼【史诗】及以上装备词条与【多宝孔】装备特效", "分解装备、训练场演武、截获外星补给");
                default: return ($"用于提升乡亲【{Defs.Hero(it.Hero).Name}】等级，解锁爆发词条、被动与全军暴伤加成", "主线通关、敲锣摇人、签到、关卡宝箱");
            }
        }

        static string SlotSkin(Item it)
        {
            switch (it.Cur)
            {
                case Cur.Ingot: case Cur.Tome: case Cur.Meteor: case Cur.Refine: return "slot_orange";
                case Cur.Copper: case Cur.Page: return "slot_wood";
                case Cur.Iron: return "slot_grey";
                case Cur.ForgeStone: return "slot_green";
                case Cur.Token: case Cur.AnyShard: case Cur.Silk: case Cur.Hammer: return "slot_purple";
                case Cur.Stamina: case Cur.GearBox: return "slot_blue";
                default: return RaritySlot(Defs.Hero(it.Hero).Rarity);
            }
        }

        public static string QualitySlot(int q) => QualSlot(q);
        public static Color QualityColor(int q) => QualColor(q);
        public static string QualityEqCard(int q) => QualEqCard(q);

        public static string RaritySlot(int r) => QualSlot(HeroTier(r));
        public static string RarityCard(int r) => QualCard(HeroTier(r));

        /// <summary>高清厚涂雕花方格，按 176px 基准等比贴合四角包角与边框。</summary>
        public static Image Slot(Transform p, string skin, float size, Vector2 pos) =>
            Ui.Skin(p, skin, Vector2.one * size, pos, size / 176f, null, "slot");

        /// <summary>高清厚涂雕花卡框，按 240px 基准等比贴合四角包角与边框。</summary>
        public static Image Card(Transform p, string skin, Vector2 size, Vector2 pos) =>
            Ui.Skin(p, skin, size, pos, size.x / 240f, null, "card");

        /// <summary>高清厚涂装备专框（含底部暗晶宝石镶座），按 200px 基准等比贴合。</summary>
        public static Image EqCard(Transform p, int q, Vector2 size, Vector2 pos) =>
            Ui.Skin(p, QualityEqCard(q), size, pos, size.x / 200f, null, "eqcard");

        /// <summary>工作室高定雕金珐琅小徽章（职业、稀有度、等级与状态标签）。</summary>
        public static Image Badge(Transform p, string text, Color c, Vector2 size, Vector2 pos, int font)
        {
            var b = Ui.Pill(p, new Vector2(size.x + 12f, Mathf.Max(32f, size.y)), pos, Ui.PillStyleFor(c), "badge");
            Ui.Outlined(b.transform, text, font, Color.white, new Vector2(0, 1), new Vector2(size.x - 4f, size.y), Pal.Ink, 1.6f);
            return b;
        }

        // ---------------- 部件 ----------------

        public static RectTransform ItemTile(Transform p, Item it, Vector2 pos, float size = 150, bool label = true, Transform tipLayer = null)
        {
            var t = Ui.Rect(p, "item");
            t.anchoredPosition = pos;
            t.sizeDelta = Vector2.one * size;
            var face = Slot(t, SlotSkin(it), size + 6, Vector2.zero);
            if (tipLayer != null) Ui.Tap(face, () => ItemTip(tipLayer, it, t), t);
            if (it.Cur == Cur.Shard)
            {
                // 乡亲碎片框内完整居中呈现 Q 版全身与专属兵器（头顶不空、下半身与武器不裁切）
                var mask = Ui.Rect(t, "bustMask");
                float mSz = size - 16f;
                mask.sizeDelta = Vector2.one * mSz;
                mask.anchoredPosition = new Vector2(0, 1f);
                mask.gameObject.AddComponent<RectMask2D>();
                Ui.Icon(mask, CurIcon(it), mSz * 0.96f, new Vector2(0, -mSz * 0.01f));
                Ui.Icon(t, "ic_shard", size * 0.30f, new Vector2(-size * 0.30f, size * 0.30f));
            }
            else
            {
                Ui.Icon(t, CurIcon(it), size * 0.58f, new Vector2(0, size * 0.13f));
            }
            Ui.Outlined(t, Ui.Num(it.N), Mathf.Clamp(Mathf.RoundToInt(size * 0.195f), 17, 26), Color.white,
                new Vector2(-size * 0.08f, -size * 0.31f), new Vector2(size * 0.84f, size * 0.25f),
                Pal.Hex("18222E"), 1.6f, TextAnchor.MiddleRight);
            if (label)
                Ui.Outlined(t, CurName(it), Mathf.Max(20, Mathf.RoundToInt(size * 0.165f)), Color.white,
                    new Vector2(0, -size * 0.65f), new Vector2(size * 1.45f, size * 0.25f), Pal.Ink, 1.5f);
            return t;
        }

        public static void ItemRow(Transform p, List<Item> items, Vector2 center, float size, bool label = true)
        {
            float gap = size * 1.25f;
            for (int i = 0; i < items.Count; i++)
            {
                var t = ItemTile(p, items[i], center + new Vector2((i - (items.Count - 1) * 0.5f) * gap, 0), size, label);
                Tween.Pop(t, 0.3f, 0.15f + i * 0.08f);
            }
        }

        /// <summary>
        /// 奖励按可用宽度排。能在 maxSize 到 minSize 之间排成一行就保持一行，
        /// 一行会溢出才换成 minSize 并往下换行，每行居中、两行尽量一样长。
        /// </summary>
        public static void PlanItemWrap(int count, float maxSize, float minSize, float maxWidth, bool label, out float size, out int rows)
        {
            size = Mathf.Max(minSize, maxSize);
            rows = MakeItemWrap(count, size, maxWidth, label).Rows;
            if (rows <= 1) return;
            for (float s = size - 4f; s >= minSize; s -= 4f)
            {
                if (MakeItemWrap(count, s, maxWidth, label).Rows <= 1)
                {
                    size = s;
                    rows = 1;
                    return;
                }
            }
            size = minSize;
            rows = MakeItemWrap(count, size, maxWidth, label).Rows;
        }

        /// <summary>firstCenter 是第一行中心，后面的行往下排。返回实际行数。</summary>
        public static int ItemWrap(Transform p, List<Item> items, Vector2 firstCenter, float size, float maxWidth, bool label = true)
        {
            int n = items == null ? 0 : items.Count;
            var plan = MakeItemWrap(n, size, maxWidth, label);
            for (int i = 0; i < n; i++)
            {
                int row = i / plan.Cols;
                int col = i % plan.Cols;
                int inRow = Mathf.Min(plan.Cols, n - row * plan.Cols);
                float x = (col - (inRow - 1) * 0.5f) * plan.GapX;
                float y = -row * plan.GapY;
                var t = ItemTile(p, items[i], firstCenter + new Vector2(x, y), size, label);
                Tween.Pop(t, 0.3f, 0.12f + i * 0.06f);
            }
            return plan.Rows;
        }

        struct ItemWrapPlan
        {
            public float GapX, GapY;
            public int Rows, Cols;
        }

        static ItemWrapPlan MakeItemWrap(int count, float size, float maxWidth, bool label)
        {
            var plan = new ItemWrapPlan { GapX = size * 1.30f, GapY = size * (label ? 1.50f : 1.12f) };
            if (count <= 0) return plan;
            float edge = label ? size * 0.74f : size * 0.52f;
            float inner = Mathf.Max(plan.GapX, maxWidth - edge * 2f);
            int cap = Mathf.Clamp(1 + Mathf.FloorToInt(inner / plan.GapX), 1, count);
            plan.Rows = Mathf.CeilToInt(count / (float)cap);
            plan.Cols = Mathf.CeilToInt(count / (float)plan.Rows);
            return plan;
        }

        /// <summary>红点：珊瑚红宝石芯 + 纯白描边外环，尺寸克制不刺眼。</summary>
        public static Image Dot(Transform p, Vector2 pos, int n = 0)
        {
            var d = Ui.Icon(p, "ui/dot", n > 0 ? 40 : 34, pos, "dot");
            if (n > 0) Ui.Outlined(d.transform, n.ToString(), 21, Color.white, new Vector2(0, 1), new Vector2(40, 40), Pal.RedDeep, 1.4f);
            return d;
        }

        /// <summary>小号资源条：图标 + 数字。</summary>
        public static RectTransform Pill(Transform p, string icon, string text, Vector2 pos, float w = 220)
        {
            var c = Ui.Rect(p, "pill");
            c.anchoredPosition = pos;
            c.sizeDelta = new Vector2(w, 60);
            Ui.Skin(c, "pill", new Vector2(w - 20, 52), new Vector2(10, 0), -1f);
            Ui.Icon(c, icon, 70, new Vector2(-w * 0.5f + 28, 2));
            Ui.Outlined(c, text, 30, Color.white, new Vector2(22, 1), new Vector2(w - 70, 50), Pal.Ink, 2f, TextAnchor.MiddleCenter, "text");
            return c;
        }

        /// <summary>清爽糖果胶囊进度条：k 0..1。绿、金、冰蓝各用原生高清亮泽胶囊条，其余走白条染色。返回填充条，方便从旧进度涨到终值。</summary>
        public static RectTransform Bar(Transform p, Vector2 pos, Vector2 size, float k, Color fill, string text = null)
        {
            float pad = Mathf.Clamp(size.y * 0.22f, 5f, 8f);
            var bg = Ui.Skin(p, "bar_bg", size + new Vector2(pad * 2f, pad * 2f), pos, -1f, null, "barBg");
            k = Mathf.Clamp01(k);
            RectTransform fillRt = null;
            if (k > 0.001f)
            {
                Color.RGBToHSV(fill, out float h, out float s, out _);
                bool green = s > 0.30f && h >= 0.22f && h <= 0.45f;
                bool gold = s > 0.30f && h >= 0.08f && h <= 0.19f;
                bool azure = s > 0.28f && h >= 0.48f && h <= 0.66f;
                string fSkin = green ? "bar_green" : gold ? "bar_gold" : azure ? "bar_azure" : "bar_white";
                Color tint = (green || gold || azure) ? Color.white : fill;
                float fillW = Mathf.Max(size.y, size.x * k);
                var f = Ui.Skin(bg.transform, fSkin, new Vector2(fillW, size.y), Vector2.zero, -1f, tint, "barFill");
                fillRt = f.rectTransform;
                fillRt.pivot = new Vector2(0, 0.5f);
                fillRt.anchoredPosition = new Vector2(-size.x * 0.5f, 0f);
            }
            if (text != null)
            {
                int fs = Mathf.Clamp(Mathf.RoundToInt(size.y * 0.80f), 19, 28);
                Ui.Outlined(p, text, fs, Color.white, pos + new Vector2(0, 1f), size + new Vector2(24f, 8f), Pal.Hex("2E261E"), 1.7f);
            }
            return fillRt;
        }

        /// <summary>乡亲碎片条配色：攒碎片翠绿，够升级冰蓝（和任务可领同色），满级鎏金。</summary>
        public static Color ShardFill(bool max, bool can) => max ? Pal.Gold : can ? Pal.Hex("58C2EE") : Pal.Green;

        /// <summary>胶囊已按终值画好。立刻收成 f0，再涨到终值。宽度和 Bar 同一套。</summary>
        public static void GrowBar(RectTransform fill, float f0, float f1, float width, float height, float dur, float delay)
        {
            if (fill == null || f1 <= f0 + 0.001f) return;
            void Apply(float f) => fill.sizeDelta = new Vector2(f <= 0.001f ? 0f : Mathf.Max(height, width * f), height);
            Apply(f0);
            Tween.Run(fill, dur, k => Apply(Mathf.Lerp(f0, f1, Tween.OutCubic(k))), null, delay);
        }

        // ---------------- 弹窗框 ----------------

        /// <summary>同名弹窗再开时直接替换（数值刷新不重播弹出动画）。自动避让微信顶部安全区与胶囊。</summary>
        /// <summary>title 为 null 时不挂绶带（乡亲详情这类自带抬头的弹窗）。</summary>
        public static RectTransform Modal(Transform layer, string key, string title, Vector2 size, out RectTransform panel, Color? ribbon = null, float y = -20)
        {
            var old = layer.Find("modal_" + key);
            bool again = old != null;
            if (old) Ui.Discard(old);
            var root = Ui.Rect(layer, "modal_" + key);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            var dim = Ui.Fill(root, new Color(0.03f, 0.08f, 0.15f, 0.76f), true, "dim");
            var b = dim.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => Close(root));

            // 微信小游戏顶部刘海/胶囊安全保护：若弹窗顶冠探入安全区，自动下移避让
            float topReserve = title != null ? 84f : 156f;
            float maxSafeY = Ui.Height * 0.5f - Ui.SafeTop - topReserve - size.y * 0.5f;
            float minSafeY = -Ui.Height * 0.5f + 28f + size.y * 0.5f;
            float safeY = maxSafeY >= minSafeY ? Mathf.Min(y, maxSafeY) : (maxSafeY + minSafeY) * 0.5f;

            panel = Ui.Panel(root, size, new Vector2(0, safeY));
            if (title != null) Ui.Ribbon(panel, title, new Vector2(0, size.y * 0.5f + 10f), Mathf.Clamp(size.x * 0.56f, 420f, 580f), ribbon);
            var r = root;
            var x = Ui.Icon(panel, "ui/close", 104, new Vector2(size.x * 0.5f - 2f, size.y * 0.5f + 2f), "close");
            Ui.Tap(x, () => Close(r), null, false);
            GuideAnchor.Bind(x.transform, "modal_close_" + key);
            if (!again)
            {
                Sfx.Play(Snd.Open, 0.7f);
                Tween.Fade(cg, 0, 1, 0.14f);
                var pn = panel;
                pn.localScale = Vector3.one * 0.7f;
                Tween.Run(pn, 0.26f, k => pn.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, Tween.OutBack(k)));
            }
            root.SetAsLastSibling();
            return root;
        }

        public static HeroId? OpenHeroId { get; private set; }

        /// <summary>收起：先改名腾出位置（马上再开同名弹窗不受影响），缩小淡出后再销毁。</summary>
        public static void Close(RectTransform modal)
        {
            if (!modal || modal.name.EndsWith("_closing")) return;
            if (modal.name == "modal_hero") OpenHeroId = null;
            WxProfile.Hide();
            modal.name += "_closing";
            Sfx.Play(Snd.Close, 0.6f);
            foreach (var g in modal.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            var cg = modal.GetComponent<CanvasGroup>();
            var panel = modal.Find("panel");
            Tween.Run(modal, 0.14f, k =>
            {
                if (cg) cg.alpha = 1 - k;
                if (panel) panel.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, k);
            }, () => { if (modal) Object.Destroy(modal.gameObject); });
        }

        public static bool IsOpen(Transform layer, string key) => layer.Find("modal_" + key) != null;

        static void Save() => Profile.Save();

        // ---------------- 奖励弹窗 ----------------

        /// <summary>恭喜获得：有新乡亲先全屏揭晓，再弹道具。</summary>
        public static void ShowRewards(Transform layer, string title, List<Item> items, HeroId? unlock = null, Action done = null)
        {
            void Items()
            {
                if (items.Count > 0) MetaFx.Gain(layer, title, items, done);
                else done?.Invoke();
            }
            if (unlock.HasValue) MetaFx.HeroReveal(layer, unlock.Value, Items);
            else Items();
        }

        public static void ShowRewards(Transform layer, string title, Rewards r) => MetaEquipUi.ShowGainWithEquips(layer, title, r);

        // ---------------- 体力补给 ----------------

        public static void StaminaShop(Transform layer)
        {
            Meta.RollDay(S, Profile.Today);
            Modal(layer, "stamina", "补充体力", new Vector2(880, 890), out var p, Pal.Hex("3A8A5A"));
            Ui.Skin(p, "quest_tray", new Vector2(796, 248), new Vector2(0, 244), 1f);
            Ui.Icon(p, "ic_wine", 134, new Vector2(-280, 246));
            Ui.Label(p, $"当前体力  <color=#C85A14>{S.Stamina}</color>/{Meta.StaminaMax}", 36, WarmTitle,
                new Vector2(66, 276), new Vector2(480, 50), TextAnchor.MiddleLeft, Fonts.Heavy);
            Bar(p, new Vector2(56, 228), new Vector2(450, 26), S.Stamina / (float)Meta.StaminaMax, Pal.Green, $"{S.Stamina}/{Meta.StaminaMax}");
            int wait = Meta.StaminaWait(S, Profile.Now);
            Ui.Label(p, S.Stamina >= Meta.StaminaMax ? "体力已充沛，随时可守村" : $"每5分钟回1点（下次 {wait / 60}:{wait % 60:00}）· 守村耗 {Meta.BattleStamina}",
                22, WarmSub, new Vector2(66, 178), new Vector2(480, 36), TextAnchor.MiddleLeft, Fonts.Heavy);

            int adLeft = Meta.AdStaminaMax - S.AdStamina;
            Row(p, 30, "ic_ad", "看视频领体力", $"体力 +30 · 今日剩余 {adLeft} 次", adLeft > 0 ? "看视频领" : "已用完", adLeft > 0 ? Pal.Green : Pal.Slate, () =>
            {
                if (S.AdStamina >= Meta.AdStaminaMax) return;
                Ads.Show("stamina", () =>
                {
                    S.AdStamina++;
                    Meta.Give(S, new Item(Cur.Stamina, 30));
                    Save();
                    StaminaShop(layer);
                    Ui.Toast("体力 +30", 200);
                });
            }, 796);

            int shareLeft = Meta.ShareStaminaLeft(S);
            Row(p, -118, "ic_flag", "邀好友助阵", $"免费体力 +{Meta.ShareStaminaGrant} · 今日剩余 {shareLeft} 次", shareLeft > 0 ? "分享领" : "已用完", shareLeft > 0 ? Pal.Teal : Pal.Slate, () =>
            {
                if (!Meta.CanShareStamina(S)) { Ui.Toast("今日好友助阵体力已领完", 200); return; }
                WxProfile.ShareWithReward("stamina_help",
                    $"我在《村口大战外星人》已闯到第 {Mathf.Max(1, S.Cleared + 1)} 关！快来助我守幸福村！", () =>
                    {
                        if (!Meta.ClaimShareStamina(S)) return;
                        Save();
                        if (layer != null) StaminaShop(layer);
                        Ui.Toast($"好友助阵成功！免费体力 +{Meta.ShareStaminaGrant}", 220);
                    });
            }, 796);

            int buyLeft = Meta.ShopStaminaMax - S.ShopStamina;
            Row(p, -266, "ic_ingot", "星钻换体力", $"体力 +60 · 消耗 80 星钻（剩 {buyLeft} 次）", buyLeft > 0 ? "兑换" : "已用完", buyLeft > 0 ? Pal.Gold : Pal.Slate, () =>
            {
                if (S.ShopStamina >= Meta.ShopStaminaMax) return;
                if (!Meta.Spend(S, Cur.Ingot, 80)) { Ui.Toast("星钻不足", 200); Sfx.Play(Snd.Deny); return; }
                S.ShopStamina++;
                Meta.Give(S, new Item(Cur.Stamina, 60));
                Save();
                StaminaShop(layer);
                Ui.Toast("体力 +60", 200);
            }, 796);

            Ui.Label(p, "分享好友可免费补体力 · 每日零点刷新次数", 22, WarmSub,
                new Vector2(0, -378), new Vector2(760, 34), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        /// <summary>弹窗标准动作横条：品质框图标 + 双行暖棕清晰文案 + 右侧立体圆角钮。</summary>
        static RectTransform Row(Transform p, float y, string icon, string title, string sub, string btn, Color face, Action act, float w = 780)
        {
            var r = Ui.Rect(p, "row");
            r.anchoredPosition = new Vector2(0, y);
            r.sizeDelta = new Vector2(w, 132);
            bool activeHighlight = face == Pal.Gold || face == Pal.Green || face == Pal.Teal;
            Ui.Skin(r, activeHighlight ? "row" : "row_done", new Vector2(w, 132), Vector2.zero, 1f);
            string sSkin = icon == "ic_ingot" || icon == "ic_chest_gold" || icon == "ic_flag" ? "slot_orange" : icon == "prop_drum" ? "slot_purple" : icon == "ic_ad" ? "slot_blue" : "slot_wood";
            Slot(r, sSkin, 98, new Vector2(-w * 0.5f + 68, 1));
            Ui.Icon(r, icon, 78, new Vector2(-w * 0.5f + 68, 3));
            float textLeft = -w * 0.5f + 132f;
            float textW = w - 356f;
            Ui.Label(r, title, 31, WarmTitle, new Vector2(textLeft + textW * 0.5f, 22), new Vector2(textW, 44), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(r, sub, 23, WarmSub, new Vector2(textLeft + textW * 0.5f, -22), new Vector2(textW, 38), TextAnchor.MiddleLeft, Fonts.Heavy);
            if (btn != null) Ui.Btn(r, btn, new Vector2(182, 82), new Vector2(w * 0.5f - 112, 1), face, act, btn.Length >= 4 ? 27 : 32);
            return r;
        }

        // ---------------- 签到 ----------------


        static void TryBindDySubscribe(RectTransform btn, string scene, Action onDone)
        {
            if (btn == null || !DouyinBridge.IsDouyin) return;
            DouyinBridge.BindSubscribeGesture(btn, scene, (ok, _) =>
            {
                if (ok)
                {
                    Meta.MarkDySubscribed(S, scene, Profile.Today);
                    Save();
                    onDone?.Invoke();
                }
            });
        }

        public static void SignIn(Transform layer)
        {
            Modal(layer, "sign", "七日签到", new Vector2(940, 1020), out var p, Pal.Gold, 24f);
            WelfareBottomTabs(p, layer, 510f, 3);
            int day = Profile.Today;
            bool can = Meta.CanSign(S, day);
            Ui.Skin(p, "modal_well", new Vector2(864, 790), new Vector2(0, 26), 1f);
            for (int i = 0; i < Meta.SignRewards.Length; i++)
            {
                bool last = i == 6;
                var pos = last ? new Vector2(0, -252) : new Vector2(((i % 3) - 1) * 276, 286 - (i / 3) * 246);
                var size = last ? new Vector2(812, 206) : new Vector2(260, 224);
                var c = Ui.Rect(p, "day" + i);
                c.anchoredPosition = pos;
                c.sizeDelta = size;
                bool taken = i < S.SignDays;
                bool today = i == S.SignDays && can;
                string cardSkin = today ? "row_claim" : taken ? "row_done" : last ? "tab_on" : "row";
                var face = Ui.Skin(c, cardSkin, size, Vector2.zero, 1f);
                float headY = size.y * 0.5f - (last ? 22f : 28f);
                var headBox = new Vector2(last ? 320f : 240f, last ? 34f : 38f);
                if (today)
                    Ui.Outlined(c, $"第 {i + 1} 天 · 可领", 26, Color.white, new Vector2(0, headY), headBox, Pal.Hex("7C4408"), 1.8f);
                else
                    Ui.Label(c, $"第 {i + 1} 天", 26, taken ? WarmSub : WarmTitle, new Vector2(0, headY), headBox, TextAnchor.MiddleCenter, Fonts.Heavy);

                var it = Meta.SignRewards[i];
                if (last)
                {
                    var sd = Defs.Hero(it.Hero);
                    Slot(c, RaritySlot(sd.Rarity), 146, new Vector2(-280, -8));
                    var mask7 = Ui.Rect(c, "bustMask");
                    mask7.sizeDelta = Vector2.one * 112f;
                    mask7.anchoredPosition = new Vector2(-280, -7);
                    mask7.gameObject.AddComponent<RectMask2D>();
                    Ui.Icon(mask7, sd.Art, 108, new Vector2(0, -1));
                    // 头像右缘约 -207，右侧留给已领取勾（勾左缘约 324）。
                    const float textLeft = -188f, textRight = 308f;
                    float textW = textRight - textLeft;
                    float textX = (textLeft + textRight) * 0.5f;
                    var name = Ui.GradOutlined(c, $"{sd.RarityName} · {sd.Nick} {sd.Name}", 32, Color.white, Pal.Hex("FFE27A"),
                        new Vector2(textX, 32), new Vector2(textW, 34), Pal.Hex("4E2C08"), 2.2f, TextAnchor.MiddleLeft);
                    name.horizontalOverflow = HorizontalWrapMode.Overflow;
                    var own = Ui.Label(c, "未拥有直接入伙", 24, WarmTitle,
                        new Vector2(textX, -8), new Vector2(textW, 28), TextAnchor.MiddleLeft, Fonts.Heavy);
                    own.horizontalOverflow = HorizontalWrapMode.Overflow;
                    var shard = Ui.Label(c, "已拥有转化为 20 碎片", 24, WarmTitle,
                        new Vector2(textX, -44), new Vector2(textW, 28), TextAnchor.MiddleLeft, Fonts.Heavy);
                    shard.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
                else ItemTile(c, it, new Vector2(-12, -6), 108, false, layer);

                if (taken)
                {
                    foreach (var img in c.GetComponentsInChildren<Image>())
                        if (img != face) img.color = img.color.Mul(0.80f);
                    // 勾放在卡片右下角空位：小格图标右缘约 48，第 7 天文案右缘 308。
                    Ui.Icon(c, "ic_check", last ? 52 : 46, last ? new Vector2(352, 8) : new Vector2(90, -76));
                }
                else if (today)
                {
                    Dot(c, new Vector2(size.x * 0.5f - 16f, size.y * 0.5f - 14f));
                    Ui.Tap(face, () =>
                    {
                        bool had = it.Cur != Cur.Shard || Meta.Owned(S, it.Hero);
                        var got = Meta.Sign(S, day);
                        if (got == null) return;
                        Save();
                        SignIn(layer);
                        var g = got.Value;
                        if (!had) ShowRewards(layer, "签到奖励", new List<Item>(), g.Hero);
                        else ShowRewards(layer, "签到奖励", new List<Item> { g });
                    }, c);
                }
            }
            Ui.Label(p, can ? "点击高亮格子领取今日军饷" : S.SignDays >= 7 ? "七日签到已圆满领完" : "今日已签到，明日零点继续领取",
                26, WarmSub, new Vector2(0, -424), new Vector2(800, 40), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        // ---------------- 巡村奖励（挂机 + 快速扫荡一体化旗舰弹窗，对标《永远的蔚蓝星球》） ----------------

        sealed class IdleClock : MonoBehaviour
        {
            Text _lbl;
            RectTransform _fill;
            float _fillW, _fillH, _tick;

            public void Bind(Text lbl, RectTransform fill, float fillW, float fillH)
            {
                _lbl = lbl;
                _fill = fill;
                _fillW = fillW;
                _fillH = fillH;
                Refresh();
            }

            void Update()
            {
                _tick += Time.unscaledDeltaTime;
                if (_tick < 1f) return;
                _tick = 0f;
                Refresh();
            }

            void Refresh()
            {
                if (_lbl == null) return;
                double h = Meta.IdleHours(Profile.S, Profile.Now);
                bool full = h >= Meta.IdleCapHours - 1e-4;
                if (full)
                {
                    _lbl.color = Pal.Hex("2E8B3C");
                    _lbl.text = "巡村时间：已达到最长时间";
                }
                else
                {
                    int secs = Mathf.Max(0, Mathf.FloorToInt((float)(h * 3600.0)));
                    _lbl.color = WarmTitle;
                    _lbl.text = $"巡村时间：<color=#C85A14>{secs / 3600:00}时{secs % 3600 / 60:00}分{secs % 60:00}秒</color>";
                }
                if (_fill != null)
                {
                    float frac = Mathf.Clamp01((float)(h / Meta.IdleCapHours));
                    _fill.sizeDelta = new Vector2(frac <= 0.001f ? 0f : Mathf.Max(_fillH, _fillW * frac), _fillH);
                }
            }
        }

        public static void Idle(Transform layer)
        {
            var old = layer.Find("modal_idle");
            bool again = old != null;
            if (old) Ui.Discard(old);

            var root = Ui.Rect(layer, "modal_idle");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            var dim = Ui.Fill(root, new Color(0.03f, 0.08f, 0.15f, 0.78f), true, "dim");
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(() => Close(root));

            // 响应式等比适配：顶部破框山水 + 主卡 + 底部垂挂条在所有屏幕比例下永不裁切、不撞胶囊
            float availH = Mathf.Max(900f, Ui.Height - Ui.SafeTop - 60f);
            float sc = Mathf.Clamp(availH / 1470f, 0.70f, 1f);
            float safeCenterY = -(Ui.SafeTop - 12f) * 0.5f;

            var p = Ui.Rect(root, "panel");
            p.sizeDelta = new Vector2(880f, 860f);
            p.anchoredPosition = new Vector2(0f, safeCenterY - 64f * sc);
            var wrap = Ui.Rect(p, "wrap");
            wrap.sizeDelta = new Vector2(880f, 860f);
            wrap.anchoredPosition = Vector2.zero;
            wrap.localScale = Vector3.one * sc;

            // 1) 主卡片底板（宋瓷青蓝边框 + 温润米白内页）
            var card = Ui.Skin(wrap, "panel", new Vector2(880f, 860f), Vector2.zero, 1f, null, "card");
            card.raycastTarget = true;

            // 顶栏通长青瓷标题条（紧贴山丘祥云底沿）
            var hdrBar = Ui.Box(wrap, new Vector2(838f, 76f), new Vector2(0f, 384f), Pal.Hex("5482AC"), Art.RoundedSmall, "hdrBar");
            Ui.Box(hdrBar.transform, new Vector2(830f, 32f), new Vector2(0f, 18f), new Color(1f, 1f, 1f, 0.14f), Art.RoundedSmall, "hdrHi");
            Ui.Box(hdrBar.transform, new Vector2(838f, 4f), new Vector2(0f, -36f), Pal.Hex("345878"), Art.White, "hdrLine");
            Ui.Outlined(hdrBar.transform, "巡村奖励", 38, Color.white, new Vector2(0f, 1f), new Vector2(420f, 56f), Pal.Hex("1B3854"), 2.4f);

            // 2) 顶部破框山水巡村生态头图（青绿松柏山丘压住顶檐 + 策马巡村村长稳骑山巅 + 金芒星点）
            var crown = Ui.Rect(wrap, "crown");
            crown.anchoredPosition = Vector2.zero;
            crown.sizeDelta = Vector2.zero;

            var sunGlow = Ui.Box(crown, new Vector2(540f, 300f), new Vector2(0f, 616f), Pal.Hex("FFF2BE").A(0.32f), Art.SoftDot, "sunGlow");
            Tween.Run(sunGlow, 999f, k => sunGlow.color = Pal.Hex("FFF2BE").A(0.25f + 0.09f * Mathf.Sin(k * 999f * 2.2f)));

            var hill = Ui.Box(crown, new Vector2(896f, 231f), new Vector2(0f, 534f), Color.white, Art.Img("ui/patrol_hill"), "hill");
            hill.type = Image.Type.Simple;
            hill.preserveAspect = true;

            var rider = Ui.Box(crown, new Vector2(204f, 243f), new Vector2(0f, 668f), Color.white, Art.Img("ui/patrol_rider"), "rider");
            rider.type = Image.Type.Simple;
            rider.preserveAspect = true;
            Tween.Run(rider, 999f, _ =>
            {
                float t = Time.unscaledTime;
                rider.rectTransform.anchoredPosition = new Vector2(0f, 668f + 7f * Mathf.Sin(t * 2.9f));
                rider.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 2.5f * Mathf.Sin(t * 2.9f - 0.6f));
            });

            var starA = Ui.Icon(crown, "ui/fx_gold_star", 34f, new Vector2(-124f, 724f), "starA");
            var starB = Ui.Icon(crown, "ui/fx_gold_star", 26f, new Vector2(118f, 684f), "starB");
            Tween.Run(starA, 999f, _ =>
            {
                float t = Time.unscaledTime;
                float a1 = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 2.4f));
                float a2 = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 2.4f + 1.4f));
                starA.color = new Color(1f, 0.96f, 0.78f, a1);
                starA.rectTransform.localScale = Vector3.one * (0.75f + 0.30f * a1);
                starB.color = new Color(1f, 0.96f, 0.78f, a2);
                starB.rectTransform.localScale = Vector3.one * (0.70f + 0.32f * a2);
            });

            var closeBtn = Ui.Icon(wrap, "ui/close", 78f, new Vector2(422f, 386f), "close");
            Ui.Tap(closeBtn, () => Close(root), null, false);

            // 3) 当前关卡标 + 双青瓷每小时产出胶囊
            var refSt = Defs.Level(Mathf.Max(1, S.Cleared));
            Ui.Label(wrap, $"第 {refSt.No} 关 · {refSt.Name}", 30, WarmTitle, new Vector2(0f, 314f), new Vector2(760f, 42f), TextAnchor.MiddleCenter, Fonts.Heavy);

            void RatePill(float x, string icon, string val)
            {
                var pill = Ui.Pill(wrap, new Vector2(348f, 54f), new Vector2(x, 254f), Ui.PillStyle.Azure, "ratePill");
                Ui.Icon(pill.transform, icon, 56f, new Vector2(-142f, 1f), "ic");
                Ui.Outlined(pill.transform, val, 26, Color.white, new Vector2(18f, 1f), new Vector2(244f, 42f), Pal.Hex("1A3550"), 1.9f);
            }
            RatePill(-188f, "ic_coins", $"+{Meta.IdleCopperPerHour(S)}/小时");
            RatePill(188f, "ic_anyshard", $"+{Meta.IdleShardPerHour(S):0.#}/小时");

            // 4) 奶油凹陷挂机奖励盘（实时计时 + 进度条 + 2行×5列丰富道具格）
            var well = Ui.Skin(wrap, "modal_well", new Vector2(806f, 404f), new Vector2(0f, 14f), 1f, null, "well");
            var timeLbl = Ui.Label(well.transform, "", 28, WarmTitle, new Vector2(0f, 170f), new Vector2(740f, 40f), TextAnchor.MiddleCenter, Fonts.Heavy, "timeLbl");
            Ui.Label(well.transform, $"最大巡村 {Meta.IdleCapHours} 小时", 22, WarmSub, new Vector2(0f, 134f), new Vector2(420f, 30f), TextAnchor.MiddleCenter, Fonts.Heavy);
            double hours = Meta.IdleHours(S, Profile.Now);
            bool capped = hours >= Meta.IdleCapHours - 1e-4;
            const float barW = 460f, barH = 14f;
            var barFill = Bar(well.transform, new Vector2(0f, 108f), new Vector2(barW, barH), (float)(hours / Meta.IdleCapHours),
                capped ? Pal.Hex("3BB55A") : Pal.Azure);
            var clock = well.gameObject.AddComponent<IdleClock>();
            clock.Bind(timeLbl, barFill, barW, barH);

            var r = Meta.IdleRewards(S, hours);
            r.Items.RemoveAll(x => x.N <= 0);
            bool hasIdle = r.Items.Count > 0;
            var gridItems = hasIdle ? r.Items : Meta.IdlePreview(S);
            int showCnt = Mathf.Min(10, gridItems.Count);
            const float tileSz = 122f, gapX = 148f, gapY = 134f;
            int rows = showCnt > 5 ? 2 : 1;
            var gridRoot = Ui.Rect(well.transform, "grid");
            gridRoot.anchoredPosition = Vector2.zero;
            gridRoot.sizeDelta = new Vector2(760f, 280f);
            if (!hasIdle)
            {
                var gcg = gridRoot.gameObject.AddComponent<CanvasGroup>();
                gcg.alpha = 0.50f;
            }
            for (int i = 0; i < showCnt; i++)
            {
                int row = i / 5;
                int col = i % 5;
                int inRow = rows == 1 ? showCnt : (row == 0 ? 5 : showCnt - 5);
                float gx = (col - (inRow - 1) * 0.5f) * gapX;
                float gy = rows == 1 ? -34f : (24f - row * gapY);
                var tile = ItemTile(gridRoot, gridItems[i], new Vector2(gx, gy), tileSz, false, layer);
                if (!again) Tween.Pop(tile, 0.28f, 0.08f + i * 0.03f);
            }
            if (!hasIdle)
            {
                var hintBg = Ui.Box(well.transform, new Vector2(540f, 52f), new Vector2(0f, -42f), Pal.Hex("233A52").A(0.86f), Art.RoundedSmall, "emptyPill");
                Ui.Outlined(hintBg.transform, "巡村积攒中 · 可用左侧扫荡立即领奖", 24, Pal.Hex("FFF2C4"), Vector2.zero, new Vector2(520f, 44f), Pal.Ink, 1.5f);
            }

            // 5) 底部双主按钮区（左：免费扫荡含黄金畅玩+2次，每点一次只扫 1 次；免费用完再看广告，每次 +1；右：领取挂机）
            int swLeft = Meta.SweepLeft(S);
            int freeCap = Meta.SweepFreeCap(S);
            int adLeft = Meta.AdSweepLeft(S);
            bool unlocked = S.Cleared >= 1;
            bool freeMode = unlocked && swLeft > 0;
            bool adMode = unlocked && !freeMode && adLeft > 0;
            bool hasStam = S.Stamina >= Meta.BattleStamina;

            string swHint = !unlocked
                ? "通关第 1 关解锁每日 10 次扫荡"
                : freeMode
                    ? $"今日免费扫荡：{swLeft}/{freeCap}次"
                    : adMode
                        ? $"看广告额外扫荡：{adLeft}/{Meta.AdSweepMax}次"
                        : "今日扫荡已满（明日零点刷新）";
            Color swHintCol = adMode ? Pal.Hex("247A58") : WarmTitle;
            bool showBubble = freeMode || adMode;
            float btnRowY = hasIdle ? -294f : -312f;
            float btnH = hasIdle ? 98f : 114f;
            Ui.Label(wrap, swHint, 22, swHintCol,
                new Vector2(showBubble ? -156f : -198f, hasIdle ? -216f : -230f), new Vector2(showBubble ? 332f : 388f, 34f),
                showBubble ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, Fonts.Heavy);

            void ExecSweep(LevelDef target, int times, string titlePrefix)
            {
                var sr = times <= 1
                    ? Meta.Sweep(S, target, new Rng(Environment.TickCount))
                    : Meta.SweepBatch(S, target, times, new Rng(Environment.TickCount));
                if (sr == null) return;
                Save();
                Sfx.Play(Snd.Coin);
                Idle(layer);
                ShowRewards(layer, times > 1 ? $"{titlePrefix} ×{times} · 第{target.No}关" : $"{titlePrefix} · 第{target.No}关", sr);
            }

            if (freeMode || adMode)
            {
                var targetSt = Defs.Level(S.Cleared);
                int showCost = Meta.BattleStamina;
                string stamTxt = hasStam ? showCost.ToString() : $"<color=#FFB2A6>{showCost}</color>";
                var swBtn = Ui.SubBtn(wrap, freeMode ? "免费扫荡" : "观看广告", "ic_wine", stamTxt,
                    new Vector2(366f, btnH), new Vector2(-198f, btnRowY), Pal.Hex("24B8A8"), () =>
                    {
                        if (freeMode)
                        {
                            if (S.Stamina < Meta.BattleStamina)
                            {
                                Sfx.Play(Snd.Deny);
                                Ui.Toast("体力不足，先补充体力再扫荡吧", 200f);
                                StaminaShop(layer);
                                return;
                            }
                            ExecSweep(targetSt, 1, "免费扫荡");
                        }
                        else
                        {
                            if (S.Stamina < Meta.BattleStamina)
                            {
                                Sfx.Play(Snd.Deny);
                                Ui.Toast("体力不足，先补充体力再扫荡吧", 200f);
                                StaminaShop(layer);
                                return;
                            }
                            Ads.Show("main_sweep", () =>
                            {
                                if (!Meta.GrantAdSweep(S)) return;
                                ExecSweep(targetSt, 1, "广告扫荡");
                            });
                        }
                    }, 32, 24, false, freeMode ? "ic_sweep" : "ic_ad");

                // 每次点击只扫 1 次，剩余免费次数写在按钮上方的「今日免费扫荡：n/3次」。
                var bub = Ui.Rect(swBtn, "xBubble");
                bub.sizeDelta = new Vector2(82f, 64f);
                bub.anchoredPosition = new Vector2(-168f, btnH * 0.45f);
                var tail = Ui.Box(bub, new Vector2(22f, 22f), new Vector2(18f, -20f), Pal.Hex("99520A"), Art.White, "tailRim");
                tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Ui.Box(bub, new Vector2(82f, 64f), Vector2.zero, Pal.Hex("99520A"), Art.Circle, "rim");
                Ui.Box(bub, new Vector2(74f, 56f), new Vector2(0f, 1f), Pal.Hex("FFD452"), Art.Circle, "fill");
                var tailIn = Ui.Box(bub, new Vector2(16f, 16f), new Vector2(16f, -18f), Pal.Hex("FFD452"), Art.White, "tailIn");
                tailIn.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Ui.Label(bub, "x1", 28, Pal.Hex("6E3306"), new Vector2(0f, 2f), new Vector2(74f, 48f), TextAnchor.MiddleCenter, Fonts.Heavy);
                Tween.Run(bub, 999f, _ =>
                {
                    float sPulse = 1f + 0.045f * Mathf.Sin(Time.unscaledTime * 3.8f);
                    bub.localScale = Vector3.one * sPulse;
                });
            }
            else
            {
                Ui.Btn(wrap, unlocked ? "明日再来" : "过1关解锁", new Vector2(366f, btnH), new Vector2(-198f, btnRowY), Pal.Slate, () =>
                {
                    Sfx.Play(Snd.Deny);
                    Ui.Toast(unlocked ? $"今日 {freeCap + Meta.AdSweepMax} 次扫荡已用完，亲自守村结算可领双倍！" : "通关第 1 关即可解锁每日 3 次免费扫荡！", 210f);
                }, 32);
            }

            if (hasIdle)
            {
                Analytics.AdEntryShow("idle", "reward");
                Ui.Label(wrap, "看视频享 2.5 倍暴击", 22, Pal.Hex("B8520E"),
                    new Vector2(142f, -216f), new Vector2(256f, 34f), TextAnchor.MiddleLeft, Fonts.Heavy);

                // 右主按钮：2.5 倍激励视频高价值领取（鎏金扫光 + 右上朱金 2.5倍 气泡）
                var claim25Btn = Ui.Btn(wrap, "2.5倍领取", new Vector2(366f, btnH), new Vector2(198f, btnRowY), Pal.Gold, () =>
                {
                    Ads.Show("idle", () =>
                    {
                        var got = Meta.CollectIdle(S, Profile.Now, Meta.IdleAdMultiplier);
                        Save();
                        Sfx.Play(Snd.Coin);
                        Idle(layer);
                        ShowRewards(layer, "2.5倍巡村收益", got);
                    });
                }, 34, "ic_ad");

                var body = claim25Btn.Find("body");
                var face = body ? body.Find("face")?.GetComponent<Image>() : null;
                if (face != null)
                {
                    var mask = face.gameObject.AddComponent<Mask>();
                    mask.showMaskGraphic = true;
                    var sheen = Ui.Icon(face.transform, "ui/fx_gold_sheen", 150f, new Vector2(-280f, 0f), "sheen");
                    sheen.preserveAspect = false;
                    sheen.rectTransform.sizeDelta = new Vector2(150f, 150f);
                    Tween.Run(claim25Btn, 9999f, _ =>
                    {
                        if (sheen == null) return;
                        float cyc = Time.unscaledTime % 3.2f;
                        if (cyc < 0.85f)
                        {
                            float u = cyc / 0.85f;
                            sheen.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-260f, 260f, u), 0f);
                            sheen.color = new Color(1f, 0.99f, 0.90f, Mathf.Sin(u * Mathf.PI) * 0.52f);
                        }
                        else sheen.color = new Color(1f, 0.99f, 0.90f, 0f);
                    });
                }

                var b25 = Ui.Rect(claim25Btn, "x25Bubble");
                b25.sizeDelta = new Vector2(118f, 50f);
                b25.anchoredPosition = new Vector2(150f, btnH * 0.48f);
                Ui.Pill(b25, new Vector2(118f, 50f), Vector2.zero, Ui.PillStyle.Crimson, "fill");
                Ui.Outlined(b25, "×2.5", 25, Pal.Hex("FFF6C8"), new Vector2(0f, 1f), new Vector2(96f, 42f), Pal.Hex("5E1208"), 1.8f);
                Tween.Run(b25, 999f, _ =>
                {
                    float sPulse = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 4.0f + 0.9f);
                    b25.localScale = Vector3.one * sPulse;
                });

                // 左侧底部辅注 + 右侧零逼氪诚实「普通领取（1倍）」明确胶囊
                Ui.Label(wrap, unlocked ? "消耗体力 · 即时结算当前关" : "过第 1 关解锁每日 3 次免费扫荡", 21, WarmSub,
                    new Vector2(-198f, -378f), new Vector2(366f, 34f), TextAnchor.MiddleCenter, Fonts.Bold);

                var freeBtn = Ui.Rect(wrap, "freeClaimBtn");
                freeBtn.sizeDelta = new Vector2(326f, 48f);
                freeBtn.anchoredPosition = new Vector2(198f, -378f);
                var freeFace = Ui.Pill(freeBtn, new Vector2(326f, 48f), Vector2.zero, Ui.PillStyle.Ivory, "face");
                Ui.Label(freeBtn, "普通领取（1倍）", 23, Pal.Hex("4A3B28"), new Vector2(0f, 1f), new Vector2(286f, 36f), TextAnchor.MiddleCenter, Fonts.Heavy);
                Ui.Tap(freeFace, () =>
                {
                    var got = Meta.CollectIdle(S, Profile.Now, 1f);
                    Save();
                    Sfx.Play(Snd.Coin);
                    Idle(layer);
                    ShowRewards(layer, "巡村收益", got);
                }, freeBtn);
            }
            else
            {
                // 已领态：保持稳重灰板按钮，零多余打扰
                Ui.Btn(wrap, "已领取", new Vector2(366f, btnH), new Vector2(198f, btnRowY), Pal.Slate, () =>
                {
                    Ui.Toast("挂机收益正在积攒，可先用左侧扫荡！", 200f);
                }, 34);
            }

            // 6) 底部双挂带垂挂指引条（严格对标《永远的蔚蓝星球》下挂条结构：体力告急导补给，正常导推关提收益）
            for (int si = -1; si <= 1; si += 2)
            {
                var strap = Ui.Box(wrap, new Vector2(18f, 44f), new Vector2(si * 268f, -448f), Pal.Hex("4E7396"), Art.RoundedSmall, "strap");
                Ui.Box(strap.transform, new Vector2(10f, 10f), new Vector2(0f, -12f), Pal.Hex("98BFE0"), Art.Circle, "rivet");
            }
            var hang = Ui.Rect(wrap, "hangCard");
            hang.sizeDelta = new Vector2(780f, 126f);
            hang.anchoredPosition = new Vector2(0f, -526f);
            Ui.Box(hang, new Vector2(780f, 126f), new Vector2(0f, -4f), new Color(0.03f, 0.08f, 0.14f, 0.42f), Art.Rounded, "shadow");
            Ui.Box(hang, new Vector2(780f, 122f), Vector2.zero, Pal.Hex("8AB8DE"), Art.Rounded, "rim");
            var hangFace = Ui.Box(hang, new Vector2(770f, 112f), Vector2.zero, Pal.Hex("2D5278"), Art.Rounded, "face");
            Ui.Box(hangFace.transform, new Vector2(760f, 48f), new Vector2(0f, 26f), new Color(1f, 1f, 1f, 0.10f), Art.RoundedSmall, "gloss");

            bool lowStam = !hasStam && unlocked && (freeMode || adMode);
            bool canPush = S.Cleared < Defs.LevelCount;
            string hangIcon = lowStam ? "ic_wine" : "ic_chest_gold";
            string hangTitle = lowStam ? "体力告急 · 免费补给" : canPush ? "推进主线 · 巡村加倍" : "百关制霸 · 满阶巡村";
            string hangSub = lowStam
                ? "补充体力继续扫荡，每日 10 次领满军饷"
                : canPush
                    ? $"攻克第 {S.Cleared + 1} 关，每小时金币与碎片产出再提升"
                    : "已达最高巡村产出，每日登录一键领满军需";

            Ui.Box(hang, new Vector2(104f, 104f), new Vector2(-304f, 0f), Pal.Gold.A(0.24f), Art.SoftDot, "icGlow");
            Ui.Icon(hang, hangIcon, 82f, new Vector2(-304f, 2f), "ic");
            Ui.Outlined(hang, hangTitle, 30, Pal.Hex("FFE27A"), new Vector2(12f, 22f), new Vector2(524f, 40f), Pal.Hex("152C44"), 2.0f, TextAnchor.MiddleLeft);
            var hangSubLbl = Ui.Label(hang, hangSub, 21, Pal.Hex("DCEEFF"), new Vector2(12f, -22f), new Vector2(524f, 34f), TextAnchor.MiddleLeft, Fonts.Bold);
            hangSubLbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            var chev = Ui.Icon(hang, "ui/forge_darrow", 44f, new Vector2(326f, 0f), "chev");
            Tween.Run(chev, 999f, _ => chev.rectTransform.anchoredPosition = new Vector2(326f + 5f * Mathf.Sin(Time.unscaledTime * 4.5f), 0f));

            var hangHit = Ui.Box(hang, new Vector2(780f, 126f), Vector2.zero, new Color(0, 0, 0, 0), Art.White, "hit");
            Ui.Tap(hangHit, () =>
            {
                if (lowStam)
                {
                    StaminaShop(layer);
                }
                else if (canPush)
                {
                    S.Selected = S.Cleared + 1;
                    Save();
                    Close(root);
                    if (Game.I && Game.I.Home) Game.I.Home.SetTab(HomeScreen.TabBattle);
                }
                else
                {
                    Close(root);
                }
            }, hang);

            // 7) 底部轻提示
            Ui.Outlined(wrap, "点击空白处关闭", 26, Color.white.A(0.90f), new Vector2(0f, -634f), new Vector2(400f, 40f), Pal.Ink, 1.8f);

            if (!again)
            {
                Sfx.Play(Snd.Open, 0.72f);
                Tween.Fade(cg, 0f, 1f, 0.14f);
                p.localScale = Vector3.one * 0.76f;
                Tween.Run(p, 0.28f, k => p.localScale = Vector3.one * Mathf.Lerp(0.76f, 1f, Tween.OutBack(k)));
            }
            root.SetAsLastSibling();
        }

        // ---------------- 图鉴（v2 旗舰重构：奶油雕花格卡 + 怪种角标 + 收集宝箱条 + 底挂书签页签 + 敌军详情二级弹窗） ----------------

        static float _codexScroll;
        static int _codexLastTab = -1;

        public static void Codex(Transform layer, int tab = -1)
        {
            if (tab < 0) tab = FirstCodexTab();
            if (tab != _codexLastTab) { _codexLastTab = tab; _codexScroll = 0f; }

            float ph = Mathf.Min(1350f, Ui.Height - Ui.SafeTop - 250f);
            var m = Modal(layer, "codex", "敌军图鉴", new Vector2(960, ph), out var p, null, 28f);
            float top = ph * 0.5f;

            string[] tabs = { "小怪", "精英", "首领" };
            // 未选页签放在最底层被主面板底沿自然承压；选中页签稍凸出与暖米内页浑然一体
            const float btabW = 216f, btabH = 98f, btabGap = 232f;
            RectTransform activeBtab = null;
            for (int i = 0; i < 3; i++)
            {
                int ti = i;
                bool on = i == tab;
                var bt = Ui.Rect(p, "btab" + i);
                bt.anchoredPosition = new Vector2((i - 1) * btabGap + 76f, -top - (on ? 44f : 48f));
                bt.sizeDelta = new Vector2(btabW, btabH);
                if (on) activeBtab = bt;
                else bt.SetAsFirstSibling();
                var bFace = Ui.Skin(bt, on ? "codex_btab_on" : "codex_btab_off", new Vector2(btabW, btabH), Vector2.zero, 1f, null, "face");
                if (on)
                    Ui.Label(bt, tabs[i], 34, WarmTitle, new Vector2(0, 0f), new Vector2(190, 52), TextAnchor.MiddleCenter, Fonts.Heavy);
                else
                    Ui.Outlined(bt, tabs[i], 32, Pal.Hex("D6E6F2"), new Vector2(0, -4f), new Vector2(190, 52), Pal.Hex("1D3346"), 1.8f);

                int badge = Meta.CodexGroupBadge(S, i);
                if (badge > 0) Dot(bt, new Vector2(btabW * 0.5f - 20f, btabH * 0.5f - 32f), badge);
                Ui.Tap(bFace, () => { if (ti != tab) Codex(layer, ti); }, bt);
            }
            if (activeBtab != null) activeBtab.SetAsLastSibling();
            var list = new List<EnemyDef>();
            int claimableInTab = 0;
            foreach (var d in Defs.Enemies)
            {
                if (Meta.CodexGroupOf(d) != tab) continue;
                list.Add(d);
                if (S.Seen[(int)d.Kind] == 1) claimableInTab++;
            }

            // 1. 3×3 奶油米白雕花格卡滚动区（立绘呼吸 + 左上贴框丝带角标 + 石青名字 + 可领奖提醒）
            float viewTop = top - 82f;
            float viewBot = -top + 198f;
            float viewH = viewTop - viewBot;
            const float cardW = 274f, cardH = 308f, colStep = 292f, rowStep = 324f;
            int rows = (list.Count + 2) / 3;
            float contentH = Mathf.Max(viewH, rows * rowStep + 22f);

            var view = Ui.Rect(p, "view");
            view.sizeDelta = new Vector2(900, viewH);
            view.anchoredPosition = new Vector2(0, (viewTop + viewBot) * 0.5f);
            view.gameObject.AddComponent<RectMask2D>();
            var content = Ui.Rect(view, "content");
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(900, contentH);
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(_codexScroll, 0f, Mathf.Max(0f, contentH - viewH)));
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = view;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.08f;
            sr.scrollSensitivity = 40f;
            sr.onValueChanged.AddListener(_ => _codexScroll = content.anchoredPosition.y);
            Ui.Fill(view, new Color(0, 0, 0, 0.001f), true, "hit").transform.SetAsFirstSibling();

            float firstY = -14f - cardH * 0.5f;
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i];
                int st = S.Seen[(int)d.Kind];
                var c = Ui.Rect(content, "enemy" + i);
                c.anchorMin = c.anchorMax = new Vector2(0.5f, 1f);
                c.anchoredPosition = new Vector2(((i % 3) - 1) * colStep, firstY - (i / 3) * rowStep);
                c.sizeDelta = new Vector2(cardW, cardH);

                string cSkin = st == 0 ? "codex_card_lock" : st == 1 ? "codex_card_claim" : "codex_card";
                var face = Ui.Skin(c, cSkin, new Vector2(cardW, cardH), Vector2.zero, 1f, null, "card");

                // 脚底温润接触阴影 + 固定视觉身高脚底对齐站位（无论高矮胖瘦都整齐划一！）
                Ui.Box(c, new Vector2(142, 26), new Vector2(0, -56f),
                    st == 0 ? new Color(0.20f, 0.18f, 0.16f, 0.22f) : new Color(0.26f, 0.20f, 0.14f, 0.28f),
                    Art.GroundShadow, "footSh");

                float artH = d.IsBoss ? 186f : d.Big ? 176f : 166f;
                var art = StandByHeight(c, d.Art, artH, -56f, "art");

                if (st == 0)
                {
                    art.color = new Color(0.16f, 0.20f, 0.25f, 0.88f);
                    Ui.Label(c, "???", 32, Pal.Hex("8A8276"), new Vector2(0, -104), new Vector2(240, 44), TextAnchor.MiddleCenter, Fonts.Heavy);
                    var lkKind = d;
                    Ui.Tap(face, () =>
                    {
                        Sfx.Play(Snd.Deny, 0.55f);
                        Ui.Toast($"尚未遭遇该{tabs[tab]}，推进关卡解锁并领 {Meta.CodexReward(lkKind)} 星钻", 180);
                    }, c, false);
                    continue;
                }

                float phOff = i * 0.65f;
                Tween.Run(art, 999f, k =>
                {
                    if (art) art.rectTransform.localScale = new Vector3(1f, 1f + 0.015f * Mathf.Sin(k * 999f * 2.4f + phOff), 1f);
                });

                // 左上角贴卡边立体折耳丝带角标（紧贴卡片左上缘伸出，不悬空）
                var pBadge = EnemyText.PrimaryBadge(d);
                if (pBadge.HasValue)
                {
                    var (bTxt, bCol) = pBadge.Value;
                    float bw = Mathf.Max(108f, bTxt.Length * 23f + 28f);
                    var tagBg = Ui.Skin(c, "codex_tag_edge", new Vector2(bw, 44f),
                        new Vector2(-cardW * 0.5f + bw * 0.5f - 5f, cardH * 0.5f - 30f), 0.68f, bCol, "roleTag");
                    Ui.Outlined(tagBg.transform, bTxt, 20, Color.white, new Vector2(2f, 5f), new Vector2(bw - 12f, 34), bCol.Mul(0.40f), 1.35f);
                }

                // 底部清爽石青蓝怪名
                Ui.Label(c, d.Name, 29, st == 1 ? Pal.Hex("7A4B10") : Pal.Hex("4E6E86"),
                    new Vector2(0, -106), new Vector2(248, 44), TextAnchor.MiddleCenter, Fonts.Heavy);

                // 可领首次收录星钻时：仅在右上角挂一枚精致小星钻 + 红点提醒，绝不遮挡立绘头部
                if (st == 1)
                {
                    var rwIcon = Ui.Icon(c, "ic_ingot", 42, new Vector2(cardW * 0.5f - 32f, cardH * 0.5f - 30f), "rwIngot");
                    Dot(c, new Vector2(cardW * 0.5f - 14f, cardH * 0.5f - 14f));
                    Ui.Breathe(rwIcon, 3.0f);
                }

                var ek = d.Kind;
                int curTab = tab;
                Ui.Tap(face, () => CodexDetail(layer, ek, curTab), c);
            }

            // 2. 底部分割横线（4x超采样三倒三角装饰） + 收集进度条 + 右侧里程碑宝箱 + 一键领奖
            float sepY = viewBot - 18f;
            DrawCodexDivider(p, sepY, 840f);

            var (seenCnt, totalCnt) = Meta.CodexProgress(S, tab);
            int boxNeed = Meta.CodexBoxNeed(tab);
            bool boxTaken = Meta.CodexBoxTaken(S, tab);
            bool boxReady = Meta.CanClaimCodexBox(S, tab);

            // 标题卷轴左上方轻量「全领」胶囊（若有 ≥2 张新卡待领），让底部进度条 + 宝箱 100% 居中舒展如参考图！
            if (claimableInTab >= 2)
            {
                int claimTab = tab;
                var allBtn = Ui.Btn(p, $"全领 ({claimableInTab})", new Vector2(168, 60), new Vector2(-346f, top + 6f), Pal.Gold, () =>
                {
                    int sum = 0;
                    foreach (var ed in Defs.Enemies)
                        if (Meta.CodexGroupOf(ed) == claimTab && Meta.ClaimCodex(S, ed.Kind))
                            sum += Meta.CodexReward(ed);
                    if (sum <= 0) return;
                    Save();
                    Sfx.Play(Snd.Coin);
                    Codex(layer, claimTab);
                    ShowRewards(layer, "图鉴收录奖励", new List<Item> { new Item(Cur.Ingot, sum) });
                }, 24);
                Dot(allBtn, new Vector2(74, 24));
            }

            float barY = -top + 116f;
            const float barW = 620f;
            const float barX = -46f;
            Bar(p, new Vector2(barX, barY), new Vector2(barW, 30f), seenCnt / (float)Mathf.Max(1, totalCnt), Pal.Gold, $"{seenCnt}/{totalCnt}");

            float chestX = barX + barW * 0.5f + 46f;
            var chestSlot = Ui.Rect(p, "codexBox");
            chestSlot.anchoredPosition = new Vector2(chestX, barY + 10f);
            chestSlot.sizeDelta = new Vector2(116, 116);
            if (boxReady)
            {
                var glow = Ui.Box(chestSlot, new Vector2(128, 128), Vector2.zero, Pal.Gold.A(0.45f), Art.SoftDot, "glow");
                Tween.Run(glow, 999f, k => { if (glow) glow.color = Pal.Gold.A(0.30f + 0.20f * Mathf.Sin(k * 999f * 4.5f)); });
            }
            string chestArt = boxTaken ? ChestOpenArt(tab) : ChestArt(tab);
            var chestIc = Ui.Icon(chestSlot, chestArt, 94, Vector2.zero, "chest");
            if (boxReady)
            {
                Dot(chestSlot, new Vector2(36, 36));
                Tween.Run(chestIc, 999f, k =>
                {
                    if (chestIc) chestIc.rectTransform.localRotation = Quaternion.Euler(0, 0, 6.5f * Mathf.Sin(k * 999f * 6.0f));
                });
            }
            var chestHit = Ui.Box(chestSlot, new Vector2(116, 116), Vector2.zero, new Color(0, 0, 0, 0), Art.White, "hit");
            int boxTab = tab;
            Ui.Tap(chestHit, () =>
            {
                if (Meta.CanClaimCodexBox(S, boxTab))
                {
                    var got = Meta.ClaimCodexBox(S, boxTab);
                    if (got == null) return;
                    Save();
                    Codex(layer, boxTab);
                    ShowRewards(layer, $"{tabs[boxTab]}图鉴宝箱", new List<Item>(got));
                    return;
                }
                string msg = boxTaken
                    ? $"该{tabs[boxTab]}图鉴宝箱已领取"
                    : $"解锁 {boxNeed} 种{tabs[boxTab]}图鉴即可开启（当前 {seenCnt}/{boxNeed}）";
                BoxPreview(layer, Meta.CodexBoxRewards(boxTab), msg);
            }, chestSlot);

            string footNote = boxTaken
                ? $"已集齐阶段宝箱 · 点击任意{tabs[tab]}卡片可查看弱点与克制阵容"
                : $"解锁更多{tabs[tab]}图鉴，获得阶段宝箱奖励";
            Ui.Label(p, footNote, 25, WarmSub, new Vector2(0, -top + 54f), new Vector2(840, 38), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        static int FirstCodexTab()
        {
            for (int i = 0; i < 3; i++) if (Meta.CodexGroupBadge(S, i) > 0) return i;
            return 0;
        }

        /// <summary>复刻参考图优雅对称细分割线（4x 超采样三枚朝下圆润小三角 + 两端短破折点，零锯齿）。</summary>
        static void DrawCodexDivider(Transform p, float y, float totalW)
        {
            var img = Ui.Box(p, new Vector2(totalW, 28f), new Vector2(0, y), Color.white, Art.Img("ui/codex_divider"), "divider");
            img.type = Image.Type.Simple;
        }

        /// <summary>按固定视觉身高渲染角色立绘并脚底居中对齐，彻底消除因原画宽高比不一导致的参差不齐。</summary>
        static Image StandByHeight(Transform parent, string artName, float targetH, float footY, string objName = "art")
        {
            var sp = Art.Img(artName);
            bool isHero = !string.IsNullOrEmpty(artName) && artName.StartsWith("hero_");
            float drawH = isHero ? targetH * 1.12f : targetH;
            float w = drawH, h = drawH;
            if (sp != null && sp.rect.height > 1f && sp.rect.width > 1f)
            {
                float ratio = sp.rect.width / sp.rect.height;
                w = drawH * ratio;
                if (!isHero && w > drawH * 1.25f) { w = drawH * 1.25f; h = w / ratio; }
            }
            var img = Ui.Box(parent, new Vector2(w, h), Vector2.zero, Color.white, sp, objName);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.rectTransform.pivot = new Vector2(0.5f, 0f);
            img.rectTransform.anchoredPosition = new Vector2(0f, isHero ? footY - h * 0.015f : footY);
            return img;
        }

        /// <summary>复刻参考图 2 的「怪物/精英/首领详情」二级弹窗：贴框丝带角标 + 纹章立绘舞台 + 空心双菱花线 + 像素级对齐机制框与推荐乡亲 + 单方块清爽领奖。</summary>
        public static void CodexDetail(Transform layer, EnemyKind kind, int fromTab = 0)
        {
            var d = Defs.Enemy(kind);
            int st = S.Seen[(int)kind];
            if (st <= 0) return;

            // 打开详情时暂时隐藏背后图鉴主窗，关闭详情时恢复，画面干干净净不叠两顶帽子
            var bgCodexRoot = layer.Find("modal_codex");
            CanvasGroup bgCg = null;
            if (bgCodexRoot)
            {
                bgCg = bgCodexRoot.GetComponent<CanvasGroup>();
                if (bgCg) { bgCg.alpha = 0f; bgCg.blocksRaycasts = false; }
            }

            var unlocked = new List<EnemyKind>();
            foreach (var ed in Defs.Enemies)
                if (Meta.CodexGroupOf(ed) == fromTab && S.Seen[(int)ed.Kind] > 0) unlocked.Add(ed.Kind);
            int curIdx = unlocked.IndexOf(kind);

            string title = d.IsBoss ? "首领详情" : d.Big ? "精英详情" : "怪物详情";
            var m = Modal(layer, "codexDetail", title, new Vector2(880, 1180), out var p, null, 0f);
            float top = 590f;

            void RestoreBg()
            {
                if (bgCg) { bgCg.alpha = 1f; bgCg.blocksRaycasts = true; }
            }
            void RestoreAndClose()
            {
                RestoreBg();
                Close(m);
            }
            var dimBtn = m.Find("dim")?.GetComponent<Button>();
            if (dimBtn) { dimBtn.onClick.RemoveAllListeners(); dimBtn.onClick.AddListener(RestoreAndClose); }
            var closeBtn = p.Find("close")?.GetComponent<Button>();
            if (closeBtn) { closeBtn.onClick.RemoveAllListeners(); closeBtn.onClick.AddListener(RestoreAndClose); }

            // 右下角极淡雅村口星轨暗纹水印（对标参考图右下星球暗印，撑满底部留白高级感）
            var wm = Ui.Box(p, new Vector2(236, 176), new Vector2(296f, -top + 112f), Color.white, Art.Img("ui/codex_watermark"), "watermark");
            wm.type = Image.Type.Simple;

            // 左上角贴着面板内框左缘伸出的立体折耳丝带角标（仅在有明确定位词条时显示，普通步卒不挂突兀灰标）
            var pBadge = EnemyText.PrimaryBadge(d);
            if (pBadge.HasValue)
            {
                var (bTxt, bCol) = pBadge.Value;
                float bw = Mathf.Max(148f, bTxt.Length * 30f + 46f);
                var tag = Ui.Skin(p, "codex_tag_edge", new Vector2(bw, 58f),
                    new Vector2(-440f + bw * 0.5f - 6f, top - 94f), 0.90f, bCol, "typeTag");
                Ui.Outlined(tag.transform, bTxt, 27, Color.white, new Vector2(3f, 6f), new Vector2(bw - 14f, 46), bCol.Mul(0.40f), 1.55f);
            }

            // 中央淡米金双环四尖拱纹章底盘 + 底部对齐站位（无论高矮体型都稳稳踩在底影中心）
            float stageY = top - 236f;
            var crest = Ui.Box(p, new Vector2(320, 320), new Vector2(0, stageY + 14f), Color.white, Art.Img("ui/codex_crest"), "crest");
            crest.type = Image.Type.Simple;
            Ui.Box(p, new Vector2(188, 34), new Vector2(0, stageY - 102f), new Color(0.24f, 0.18f, 0.12f, 0.30f), Art.GroundShadow, "shadow");
            float artH = d.IsBoss ? 256f : d.Big ? 242f : 228f;
            var art = StandByHeight(p, d.Art, artH, stageY - 102f, "art");
            Tween.Run(art, 999f, k =>
            {
                if (art) art.rectTransform.localScale = new Vector3(1f, 1f + 0.014f * Mathf.Sin(k * 999f * 2.2f), 1f);
            });

            if (unlocked.Count > 1 && curIdx >= 0)
            {
                var swipeZone = Ui.Box(p, new Vector2(720, 310), new Vector2(0, stageY + 10f), new Color(0, 0, 0, 0), Art.White, "swipeZone");
                swipeZone.raycastTarget = true;
                var sw = swipeZone.gameObject.AddComponent<HorizontalSwipe>();
                sw.OnStep = dir =>
                {
                    int nxt = (curIdx + dir + unlocked.Count) % unlocked.Count;
                    Sfx.Play(Snd.Tap, 0.6f);
                    CodexDetail(layer, unlocked[nxt], fromTab);
                };
            }

            // 怪名 + 左右对称 4x 超采样空心双菱细花线（完全复刻参考图「·——◇◇ 双头绿皮 ◇◇——·」）
            float nameY = top - 404f;
            var nameLbl = Ui.Label(p, d.Name, 38, Pal.Hex("466C88"), new Vector2(0, nameY), new Vector2(360, 52), TextAnchor.MiddleCenter, Fonts.Heavy, "enemyName");
            Canvas.ForceUpdateCanvases();
            float nameHalf = Mathf.Max(78f, nameLbl.preferredWidth * 0.5f + 22f);
            const float wingW = 228f, wingH = 34f;
            var wingL = Ui.Box(p, new Vector2(wingW, wingH), new Vector2(-(nameHalf + wingW * 0.5f), nameY), Color.white, Art.Img("ui/codex_name_wing"), "wingL");
            wingL.type = Image.Type.Simple;
            var wingR = Ui.Box(p, new Vector2(wingW, wingH), new Vector2(nameHalf + wingW * 0.5f, nameY), Color.white, Art.Img("ui/codex_name_wing"), "wingR");
            wingR.type = Image.Type.Simple;
            wingR.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            // 特性与弱点内凹说明框：4x 超采样圆润菱星与首行文字中线严格 100% 水平对齐！
            float descY = top - 550f;
            const float boxW = 784f, descH = 186f;
            Ui.Skin(p, "modal_well", new Vector2(boxW, descH), new Vector2(0, descY), 1f, null, "descBox");
            string bodyRich = EnemyText.SheetBody(d);
            // 文本顶边固定在 descY + 58，字号 28 首行中心恰在 descY + 40，菱星同步锚在 descY + 40 丝毫不差
            var bullet = Ui.Box(p, new Vector2(24, 24), new Vector2(-346f, descY + 40f), Color.white, Art.Img("ui/codex_bullet"), "bullet");
            bullet.type = Image.Type.Simple;
            var descLbl = Ui.Label(p, bodyRich, 28, WarmTitle, new Vector2(18f, descY - 6f), new Vector2(684f, 128f), TextAnchor.UpperLeft, Fonts.Heavy, "descText");
            descLbl.lineSpacing = 1.28f;

            // 克制推荐乡亲横条（与上方说明框等宽左对齐，左缘严格同在 x=-356；4位Q版乡亲全部按脚底对齐在同一基准线！）
            float recY = top - 734f;
            const float recH = 144f;
            Ui.Skin(p, "modal_well", new Vector2(boxW, recH), new Vector2(0, recY), 1f, null, "recBox");
            Ui.Label(p, "推荐乡亲：", 28, WarmTitle, new Vector2(-264f, recY), new Vector2(184, 52), TextAnchor.MiddleLeft, Fonts.Heavy);

            var recs = EnemyText.RecommendedHeroes(d);
            for (int i = 0; i < recs.Length; i++)
            {
                var hid = recs[i];
                var hd = Defs.Hero(hid);
                bool owned = Meta.Owned(S, hid);
                float hx = -98f + i * 144f;
                var hSlot = Ui.Rect(p, "recHero" + i);
                hSlot.anchoredPosition = new Vector2(hx, recY);
                hSlot.sizeDelta = new Vector2(128, 130);

                // 统一视觉身高 104px + 脚底踩齐 y=-46，四位Q版乡亲头顶与脚底严丝合缝成一条直线！
                Ui.Box(hSlot, new Vector2(84, 18), new Vector2(0, -46f), new Color(0.20f, 0.15f, 0.10f, 0.30f), Art.GroundShadow, "sh");
                var hArt = StandByHeight(hSlot, hd.Art, 104f, -46f, "art");
                if (!owned) hArt.color = new Color(0.62f, 0.62f, 0.66f, 0.92f);

                var hHit = Ui.Box(hSlot, new Vector2(128, 130), Vector2.zero, new Color(0, 0, 0, 0), Art.White, "hit");
                var targetHero = hid;
                Ui.Tap(hHit, () =>
                {
                    RestoreBg();
                    Close(m);
                    HeroDetail(layer, targetHero);
                }, hSlot);
            }

            // 底部装饰三倒三角分割线（与上方双框严格同宽 784px 对齐！）
            DrawCodexDivider(p, top - 838f, boxW);

            // 底部首次遭遇星钻奖励区（100% 复刻参考图：中央单枚精致暖金奖励方格 + 下方清爽状态字，砍掉冗余笨重大黄钮！）
            float rwY = top - 968f;
            int reward = Meta.CodexReward(d);
            var rwTile = ItemTile(p, new Item(Cur.Ingot, reward), new Vector2(0, rwY + 12f), 134f, false, st == 2 ? layer : null);

            if (st == 1)
            {
                var glow = Ui.Box(rwTile, new Vector2(180, 180), Vector2.zero, Pal.Gold.A(0.45f), Art.SoftDot, "rwGlow");
                glow.transform.SetAsFirstSibling();
                Tween.Run(glow, 999f, k => { if (glow) glow.color = Pal.Gold.A(0.30f + 0.20f * Mathf.Sin(k * 999f * 4.2f)); });
                Dot(rwTile, new Vector2(58, 58));
                var rwOrigin = rwTile.anchoredPosition;
                Tween.Run(rwTile, 999f, k =>
                {
                    if (rwTile) rwTile.anchoredPosition = rwOrigin + new Vector2(0f, 4.2f * Mathf.Sin(k * 999f * 4.2f));
                });

                var hintLbl = Ui.Label(p, "点击领取", 28, Pal.Hex("C87412"), new Vector2(0, rwY - 86f), new Vector2(260, 42), TextAnchor.MiddleCenter, Fonts.Heavy, "claimTxt");
                var claimHit = Ui.Box(p, new Vector2(220, 210), new Vector2(0, rwY - 12f), new Color(0, 0, 0, 0), Art.White, "claimHit");
                Ui.Tap(claimHit, () =>
                {
                    if (!Meta.ClaimCodex(S, kind)) return;
                    Save();
                    Sfx.Play(Snd.Coin);
                    Codex(layer, fromTab);
                    CodexDetail(layer, kind, fromTab);
                    ShowRewards(layer, "首次遭遇奖励", new List<Item> { new Item(Cur.Ingot, reward) });
                }, rwTile);
                hintLbl.raycastTarget = false;
            }
            else
            {
                Ui.Label(p, "已领取", 28, Pal.Hex("3B8E3E"), new Vector2(0, rwY - 86f), new Vector2(240, 42), TextAnchor.MiddleCenter, Fonts.Heavy);
            }
        }

        sealed class HorizontalSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public Action<int> OnStep;
            Vector2 _start;
            public void OnBeginDrag(PointerEventData e) => _start = e.position;
            public void OnDrag(PointerEventData e) { }
            public void OnEndDrag(PointerEventData e)
            {
                float dx = e.position.x - _start.x;
                if (Mathf.Abs(dx) >= 48f && Mathf.Abs(dx) > Mathf.Abs(e.position.y - _start.y))
                    OnStep?.Invoke(dx < 0 ? 1 : -1);
            }
        }

        // ---------------- 设置 ----------------

        public static void Settings(Transform layer)
        {
            WxProfile.Hide();
            var modal = Modal(layer, "settings", "设置", new Vector2(900, 1360), out var p, Pal.Hex("3A6E98"));
            var card = Ui.Skin(p, "modal_well", new Vector2(820, 240), new Vector2(0, 494), 1f);

            var av = Ui.Rect(card.transform, "av");
            av.sizeDelta = new Vector2(148, 148);
            av.anchoredPosition = new Vector2(-300, 2);
            Ui.Icon(av, "ui/h_avatar", 148, Vector2.zero, "frame");
            var avMask = Ui.Rect(av, "avMask");
            avMask.sizeDelta = new Vector2(118, 118);
            avMask.anchoredPosition = new Vector2(0, 1);
            avMask.gameObject.AddComponent<RectMask2D>();
            var face = Ui.Icon(avMask, Meta.LordPortrait(S), 176, new Vector2(0, -20));
            Avatars.Fill(face, avMask, WxProfile.Avatar);
            int lv = Meta.LordLevel(S, out _);
            var lvPill = Ui.Pill(av, new Vector2(82, 30), new Vector2(0, -76), Ui.PillStyle.Obsidian, "lvBadge");
            lvPill.raycastTarget = false;
            Ui.Outlined(lvPill.transform, $"Lv.{lv}", 20, Pal.Hex("FFE89A"), new Vector2(0, 0.5f), new Vector2(76, 28), Pal.Ink, 1.4f).raycastTarget = false;

            string nick = RankService.MyName;
            int nickSz = nick.Length > 8 ? 30 : 40;
            var name = Ui.Label(card.transform, nick, nickSz, WarmTitle, new Vector2(28, 42), new Vector2(400, 58), TextAnchor.MiddleLeft, Fonts.Heavy);
            if (WxProfile.HasNick) WxProfile.ApplyFont(name);
            _nameLabel = name;
            HookAccount();
            _playerId = PlayerCode(out string shownId);
            if (string.IsNullOrEmpty(_playerId) && Backend.LoginFailed)
            {
                CloudSync.RetryLogin();
                shownId = "获取中";
            }
            _playerIdLabel = Ui.Label(card.transform, "ID: " + shownId, 22, WarmSub, new Vector2(8, -36), new Vector2(430, 44), TextAnchor.MiddleLeft, Fonts.Bold);
            _playerIdLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (!WxProfile.HasNick)
            {
                RectTransform auth = null;
                Action<string, string, string> onGot = (n, a, e) => OnWxProfile(layer, modal, auth, n, a, e);
                Action<DouyinBridge.WxUserPayload> onDyOk = u =>
                {
                    RankService.ApplyWeChatUser(u);
                    Ui.Toast("已使用抖音昵称和头像", 200f);
                    if (layer) Settings(layer);
                };
                Action<string> onDyFail = _ => Ui.Toast("授权已取消或暂不可用", 200f);
                auth = Ui.Btn(card.transform, "授权", new Vector2(132, 68), new Vector2(310, 42), Pal.Azure, () =>
                {
                    if (DouyinBridge.IsDouyin)
                        DouyinBridge.RequestDouyinUserProfile(onDyOk, onDyFail);
                    else
                        WxProfile.RequestFromTap(modal, auth, onGot);
                }, 30);
                auth.name = "wxAuth";
                if (DouyinBridge.IsDouyin)
                    DouyinBridge.BindDouyinUserProfileGesture(auth, onDyOk, onDyFail);
                else
                    // 设置页一打开就按隐私状态预铺透明微信原生授权按钮，点一次「授权」即可直接弹出微信头像昵称授权框。
                    WxProfile.Attach(modal, auth, onGot);
            }
            Ui.Btn(card.transform, "复制", new Vector2(132, 68), new Vector2(310, -40), Pal.Hex("3A6E98"), () =>
            {
                if (string.IsNullOrEmpty(_playerId))
                {
                    if (Backend.LoginFailed)
                    {
                        CloudSync.RetryLogin();
                        if (_playerIdLabel != null) _playerIdLabel.text = "ID: 获取中";
                        Ui.Toast("正在重新获取玩家 ID", 180f);
                    }
                    else
                    {
                        Ui.Toast("正在获取玩家 ID", 180f);
                    }
                    return;
                }
                WxProfile.CopyText(_playerId, () => Ui.Toast("复制失败", 180f));
                if (!WxProfile.CanAsk && !DouyinBridge.IsDouyin) Ui.Toast("已复制玩家 ID", 180f);
            }, 30);

            var stage = Defs.Level(S.Selected);
            StatCol(p, -270, "关卡进度", $"第{stage.No}关", stage.Name, 266f);
            StatCol(p, 0, "战力", Ui.Num(Meta.TeamPower(S)), $"通关 {S.Cleared}", 266f);
            StatCol(p, 270, "胜场", S.Wins.ToString(), $"共战 {S.Battles}", 266f);

            Ui.Label(p, "声音与画面", 30, WarmTitle, new Vector2(-280, 146), new Vector2(320, 42), TextAnchor.MiddleLeft, Fonts.Heavy);
            SwitchCell(p, "音乐", S.Music == 1, new Vector2(-198, 74), () =>
            {
                bool on = S.Music == 0;
                S.Music = on ? 1 : 0;
                Sfx.Music = on;
                if (on && Sfx.BgmVolume <= 0.01f) Sfx.BgmVolume = 0.70f;
                Sfx.SavePrefs();
                Save();
                Sfx.PlayMusic(on ? Bgm.Menu : Bgm.None);
                Settings(layer);
            });
            SwitchCell(p, "音效", S.Sound == 1, new Vector2(198, 74), () =>
            {
                bool on = S.Sound == 0;
                S.Sound = on ? 1 : 0;
                Sfx.On = on;
                if (on && Sfx.SfxVolume <= 0.01f) Sfx.SfxVolume = 0.70f;
                Sfx.SavePrefs();
                Save();
                Settings(layer);
            });
            SwitchCell(p, "乡亲语音", S.VoiceMuted == 0, new Vector2(-198, -28), () =>
            {
                bool on = S.VoiceMuted != 0;
                S.VoiceMuted = on ? 0 : 1;
                Sfx.VoiceOn = on;
                if (!on) Sfx.StopVoice();
                Sfx.SavePrefs();
                Save();
                if (on) Sfx.PlayVoice("vo_songjiang_start", 0.9f, true);
                Settings(layer);
            });
            SwitchCell(p, "流畅省电", S.LowPerf != 0, new Vector2(198, -28), () =>
            {
                bool on = S.LowPerf == 0;
                S.LowPerf = on ? 1 : 0;
                Sfx.LowPerf = on;
                Sfx.SavePrefs();
                Save();
                Ui.Toast(on ? "已开启流畅省电：精简飘字粒子，低端/鸿蒙更丝滑" : "已恢复全效画质", 200f);
                Settings(layer);
            }, "低端/鸿蒙更丝滑");

            // v1.4.0 Sprint D3 + v1.4.1 56px 大热区触控升级：BGM / SFX 双轨独立音量四档微调
            VolumeBarRow(p, "音乐音量", S.Music == 1 ? Sfx.BgmVolume : 0f, -138f, v =>
            {
                Sfx.SetBgmVolume(v);
                S.Music = Sfx.Music ? 1 : 0;
                Save();
                Sfx.PlayMusic(Sfx.Music ? Bgm.Menu : Bgm.None);
                Settings(layer);
            });
            VolumeBarRow(p, "音效音量", S.Sound == 1 ? Sfx.SfxVolume : 0f, -216f, v =>
            {
                Sfx.SetSfxVolume(v);
                S.Sound = Sfx.On ? 1 : 0;
                Save();
                if (Sfx.On) Sfx.Play(Snd.Tap, 0.85f);
                Settings(layer);
            });

            Ui.Label(p, "福利与分享", 30, WarmTitle, new Vector2(-300, -304), new Vector2(280, 42), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Btn(p, "口令兑换", new Vector2(376, 94), new Vector2(-202, -396), Pal.Gold, () =>
            {
                GiftCode(layer, () => { if (layer) Settings(layer); });
            }, 36, null, Pal.Hex("543008"));

            bool canInviteReward = Meta.CanClaimShareBragReward(S, Profile.Today);
            var invBtn = Ui.Btn(p, "邀请好友", new Vector2(376, 94), new Vector2(202, -396), Pal.Teal, () =>
            {
                TriggerSettingsInvite(layer);
            }, 36);
            if (canInviteReward)
            {
                var pill = Ui.Pill(invBtn, new Vector2(158, 38), new Vector2(114, 48), Ui.PillStyle.Crimson, "invRewardPill");
                pill.raycastTarget = false;
                Ui.Outlined(pill.transform, $"+{Meta.ShareBragIngots}星钻", 19, Color.white, Vector2.zero, new Vector2(138, 32), Pal.RedDeep, 1.5f).raycastTarget = false;
            }

            _versionLabel = Ui.Label(p, AppVersionInfo.FormatFooter("村口大战外星人", GameManage.PlayerCode), 24, WarmSub, new Vector2(0, -568), new Vector2(780, 44));
            VersionTapTrigger.Reset();
            var verHit = Ui.Box(p, new Vector2(780, 72), new Vector2(0, -568), new Color(1f, 1f, 1f, 0f), null, "verHit");
            Ui.Tap(verHit, () => OnVersionTap(layer), null, false);
        }

        static readonly float[] VolSteps = { 0f, 0.35f, 0.70f, 1.0f };
        static readonly string[] VolLabels = { "静音", "35%", "70%", "100%" };

        static void VolumeBarRow(Transform p, string title, float curVol, float y, Action<float> onPick)
        {
            var row = Ui.Skin(p, "row", new Vector2(792, 68), new Vector2(0, y), 0.72f, null, "vol_" + title);
            Ui.Label(row.transform, title, 23, WarmTitle, new Vector2(-304, 0), new Vector2(146, 40), TextAnchor.MiddleLeft, Fonts.Heavy);
            int curIdx = 0;
            float bestDiff = 99f;
            for (int i = 0; i < VolSteps.Length; i++)
            {
                float diff = Mathf.Abs(curVol - VolSteps[i]);
                if (diff < bestDiff) { bestDiff = diff; curIdx = i; }
            }
            for (int i = 0; i < VolSteps.Length; i++)
            {
                bool active = i == curIdx;
                float bx = -148f + i * 122f;
                var seg = Ui.Pill(row.transform, new Vector2(112, 56), new Vector2(bx, 0),
                    active ? (i == 0 ? Ui.PillStyle.Crimson : Ui.PillStyle.Jade) : Ui.PillStyle.Obsidian, "seg" + i);
                Ui.Outlined(seg.transform, VolLabels[i], 21, active ? Color.white : Pal.Hex("C8D6E4"),
                    Vector2.zero, new Vector2(96, 36), Pal.Ink, 1.3f);
                float val = VolSteps[i];
                Ui.Tap(seg, () => onPick(val), seg.transform);
            }
            Ui.Outlined(row.transform, $"{Mathf.RoundToInt(curVol * 100f)}%", 21, curVol > 0.01f ? Pal.Hex("237C46") : WarmSub,
                new Vector2(344, 0), new Vector2(82, 36), Color.white.A(0f), 0f, TextAnchor.MiddleRight);
        }

        static Text _versionLabel;
        static readonly FiveTapTrigger VersionTapTrigger = new FiveTapTrigger(5, 3f);
        static bool _claimingDiag;

        /// <summary>连点底部版本号 5 次触发标准客服诊断编号（6 位认领码），对普通玩家零干扰且合规过审。</summary>
        static void OnVersionTap(Transform layer)
        {
            if (!VersionTapTrigger.RecordTap()) return;
            if (_claimingDiag) return;
            _claimingDiag = true;
            Ui.Toast("正在获取账号诊断编号", 180f);
            GameManage.RequestClaimCode(res =>
            {
                _claimingDiag = false;
                if (!layer) return;
                ShowIdentityDiag(layer, res);
            });
        }

        /// <summary>中性合规的账号诊断信息弹窗：展示 6 位认领码、玩家短码、OpenID、UnionID 状态与一键刷新。</summary>
        static void ShowIdentityDiag(Transform layer, GameManage.ClaimCodeResult res)
        {
            var m = Modal(layer, "identity_diag", "账号诊断信息", new Vector2(860, 800), out var p, Pal.Hex("3A6E98"));

            var codeCard = Ui.Skin(p, "modal_well", new Vector2(780, 178), new Vector2(0, 230), 1f);
            if (res != null && res.Ok && !string.IsNullOrEmpty(res.ClaimCode))
            {
                string spaced = res.ClaimCode.Length == 6
                    ? res.ClaimCode.Substring(0, 3) + " " + res.ClaimCode.Substring(3, 3)
                    : res.ClaimCode;
                Ui.Label(codeCard.transform, "客服诊断编号（5 分钟内有效）", 24, WarmSub, new Vector2(0, 52), new Vector2(720, 36));
                Ui.Label(codeCard.transform, spaced, 60, Pal.Hex("235D8A"), new Vector2(0, -6), new Vector2(720, 76), TextAnchor.MiddleCenter, Fonts.Heavy);
                Ui.Label(codeCard.transform, "请将该 6 位编号提供给客服或技术支持人员核验", 21, WarmSub, new Vector2(0, -62), new Vector2(720, 34));
            }
            else
            {
                string err = res != null && !string.IsNullOrEmpty(res.Error) ? res.Error : "暂未获取到诊断编号";
                Ui.Label(codeCard.transform, "诊断编号获取失败", 28, WarmTitle, new Vector2(0, 34), new Vector2(720, 44), TextAnchor.MiddleCenter, Fonts.Heavy);
                Ui.Label(codeCard.transform, err, 23, WarmSub, new Vector2(0, -24), new Vector2(720, 70));
            }

            string openId = res != null && !string.IsNullOrEmpty(res.OpenId) ? res.OpenId : GameManage.OpenId;
            string unionId = res != null && !string.IsNullOrEmpty(res.UnionId) ? res.UnionId : GameManage.UnionId;
            string shortCode = res != null && !string.IsNullOrEmpty(res.PlayerCode) ? res.PlayerCode : GameManage.PlayerCode;

            var infoCard = Ui.Skin(p, "modal_well", new Vector2(780, 286), new Vector2(0, -14), 1f);
            Ui.Label(infoCard.transform, "客户端版本: " + AppVersionInfo.DiagnosticSummary, 23, WarmTitle, new Vector2(0, 106), new Vector2(720, 34), TextAnchor.MiddleLeft, Fonts.Bold);
            Ui.Label(infoCard.transform, "玩家短码: " + (string.IsNullOrEmpty(shortCode) ? "未分配" : shortCode), 23, WarmTitle, new Vector2(0, 62), new Vector2(720, 34), TextAnchor.MiddleLeft, Fonts.Bold);
            var openLabel = Ui.Label(infoCard.transform, "玩家ID: " + (string.IsNullOrEmpty(openId) ? "未登录" : openId), 21, WarmSub, new Vector2(0, 18), new Vector2(720, 36), TextAnchor.MiddleLeft, Fonts.Bold);
            openLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            string unionText = string.IsNullOrEmpty(unionId)
                ? "统一ID: 暂未生效（需开放平台绑定并满足条件）"
                : "统一ID: " + unionId;
            var unionLabel = Ui.Label(infoCard.transform, unionText, 21, string.IsNullOrEmpty(unionId) ? WarmSub : Pal.Hex("2D7A4D"), new Vector2(0, -32), new Vector2(720, 46), TextAnchor.MiddleLeft, Fonts.Bold);
            unionLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            string diagLine = DouyinBridge.IsDouyin
                ? $"抖音状态: 侧边栏={(DouyinBridge.LaunchedFromSidebar ? "是" : "否")} 桌面={(DouyinBridge.ShortcutAdded ? "已加" : "未加")}"
                : "游戏圈诊断: " + GameClubWatcher.LastDiag;
            var clubLabel = Fit(Ui.Label(infoCard.transform, diagLine, 20, WarmSub, new Vector2(0, -96), new Vector2(720, 40), TextAnchor.MiddleLeft, Fonts.Bold), 16);
            clubLabel.verticalOverflow = VerticalWrapMode.Truncate;

            Ui.Btn(p, "复制 ID", new Vector2(228, 84), new Vector2(-258, -242), Pal.Hex("3A6E98"), () =>
            {
                string target = !string.IsNullOrEmpty(openId) ? openId : shortCode;
                if (string.IsNullOrEmpty(target))
                {
                    Ui.Toast("当前暂无可复制的 ID", 180f);
                    return;
                }
                WxProfile.CopyText(target, () => Ui.Toast("复制失败", 180f));
                if (!WxProfile.CanAsk && !DouyinBridge.IsDouyin) Ui.Toast("已复制玩家 ID", 180f);
            }, 28);

            Ui.Btn(p, string.IsNullOrEmpty(unionId) ? "复制短码" : "复制统一ID", new Vector2(246, 84), new Vector2(0, -242), Pal.Azure, () =>
            {
                string target = !string.IsNullOrEmpty(unionId) ? unionId : shortCode;
                if (string.IsNullOrEmpty(target))
                {
                    Ui.Toast("暂未获取到统一ID或短码", 180f);
                    return;
                }
                WxProfile.CopyText(target, () => Ui.Toast("复制失败", 180f));
                if (!WxProfile.CanAsk && !DouyinBridge.IsDouyin) Ui.Toast(string.IsNullOrEmpty(unionId) ? "已复制玩家短码" : "已复制统一ID", 180f);
            }, 26);

            Ui.Btn(p, "刷新状态", new Vector2(228, 84), new Vector2(258, -242), Pal.Hex("2D7A4D"), () =>
            {
                Ui.Toast("正在刷新账号状态", 180f);
                GameManage.Refresh(true, ok =>
                {
                    Ui.Toast(ok ? "账号状态已刷新" : "刷新失败，请稍后重试", 180f);
                    if (ok && m) Close(m);
                });
            }, 28);
        }

        static void OnWxProfile(Transform layer, RectTransform modal, RectTransform auth, string nick, string avatar, string err)
        {
            if (!WxProfile.Take(
                nick,
                avatar,
                err,
                () =>
                {
                    if (modal && auth) WxProfile.Attach(modal, auth, (n, a, e) => OnWxProfile(layer, modal, auth, n, a, e));
                },
                (n2, a2) => OnWxProfile(layer, modal, auth, n2, a2, null)))
                return;
            RankService.SubmitIfChanged(true);
            Settings(layer);
        }

        static Text _nameLabel, _playerIdLabel;
        static string _playerId = "";
        static bool _accountHooked;

        static void HookAccount()
        {
            if (_accountHooked) return;
            _accountHooked = true;
            Backend.AccountReady += RefreshIdentity;
            Backend.AccountFailed += RefreshIdentity;
            GameManage.IdentityChanged += RefreshIdentity;
        }

        /// <summary>登录比设置页晚到时，把已经画出来的名字和 ID 换成云账号与玩家短码。</summary>
        static void RefreshIdentity()
        {
            if (_nameLabel != null && !WxProfile.HasNick)
                _nameLabel.text = RankService.MyName;
            if (_playerIdLabel != null)
            {
                _playerId = PlayerCode(out string shown);
                _playerIdLabel.text = "ID: " + shown;
            }
            if (_versionLabel != null)
            {
                _versionLabel.text = AppVersionInfo.FormatFooter("村口大战外星人", GameManage.PlayerCode);
            }
        }

        /// <summary>微信登录成功后这里是 OpenID。userId 形如 wx:openid，屏幕和复制都不要带平台前缀，也不要截断。</summary>
        static string PlayerCode(out string shown)
        {
            string openId = GameManage.OpenId;
            if (!string.IsNullOrEmpty(openId))
            {
                shown = openId;
                return openId;
            }
            shown = Backend.LoginFailed ? "未登录" : "获取中";
            return "";
        }

        static void StatCol(Transform p, float x, string cap, string value, string sub, float y = 80f)
        {
            var col = Ui.Skin(p, "modal_well", new Vector2(250, 176), new Vector2(x, y), 1f);
            Ui.Label(col.transform, cap, 26, WarmSub, new Vector2(0, 48), new Vector2(230, 40));
            Ui.Label(col.transform, value, 34, WarmTitle, new Vector2(0, 2), new Vector2(230, 48), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Label(col.transform, sub, 24, WarmSub, new Vector2(0, -46), new Vector2(230, 36));
        }

        /// <summary>声音开关。点按只缩放滑槽，命中区留在原处，避免按下时命中框跟着缩、进出闪烁。</summary>
        static void SwitchCell(Transform p, string label, bool on, Vector2 pos, Action flip, string sub = null)
        {
            const float w = 378f, h = 96f;
            var cell = Ui.Rect(p, "sw_" + label);
            cell.sizeDelta = new Vector2(w, h);
            cell.anchoredPosition = pos;
            Ui.Skin(cell, "row", new Vector2(w, h), Vector2.zero);
            if (string.IsNullOrEmpty(sub))
            {
                Ui.Label(cell, label, 30, WarmTitle, new Vector2(-62, 0), new Vector2(210, 60), TextAnchor.MiddleLeft, Fonts.Heavy);
            }
            else
            {
                Ui.Label(cell, label, 28, WarmTitle, new Vector2(-62, 18), new Vector2(210, 40), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Label(cell, sub, 18, WarmSub, new Vector2(-62, -16), new Vector2(210, 28), TextAnchor.MiddleLeft, Fonts.Bold);
            }
            var track = Ui.Box(cell, new Vector2(108, 48), new Vector2(114, 0), on ? Pal.Hex("3DDC6A") : Pal.Hex("C8C2B4"), Art.Pill, "track");
            Ui.Box(cell, new Vector2(38, 38), new Vector2(on ? 142 : 86, 0), Color.white, Art.Circle, "knob");
            var hit = Ui.Box(cell, new Vector2(w, h), Vector2.zero, new Color(0, 0, 0, 0), null, "hit");
            Ui.Tap(hit, flip, track.transform);
        }

        static void SoundRow(Transform p, string label, bool on, float y, Action flip)
        {
            var row = Ui.Rect(p, "snd_" + label);
            row.sizeDelta = new Vector2(780, 100);
            row.anchoredPosition = new Vector2(0, y);
            Ui.Skin(row, "row", new Vector2(780, 100), Vector2.zero);
            Ui.Label(row, label, 34, WarmTitle, new Vector2(-230, 0), new Vector2(220, 70), TextAnchor.MiddleLeft, Fonts.Heavy);
            var track = Ui.Box(row, new Vector2(128, 56), new Vector2(268, 0), on ? Pal.Hex("3DDC6A") : Pal.Hex("C8C2B4"), null, "track");
            Ui.Box(row, new Vector2(44, 44), new Vector2(on ? 300 : 236, 0), Color.white, null, "knob");
            var hit = Ui.Box(row, new Vector2(780, 100), Vector2.zero, new Color(1f, 1f, 1f, 0f), null, "hit");
            Ui.Tap(hit, flip, track.transform);
        }

        public static void Confirm(Transform layer, string text, Action yes)
        {
            var m = Modal(layer, "confirm", "提示", new Vector2(780, 520), out var p);
            Ui.Label(p, text, 32, WarmTitle, new Vector2(0, 48), new Vector2(660, 150), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Btn(p, "取消", new Vector2(240, 94), new Vector2(-152, -148), Pal.Slate, () => Close(m), 36);
            Ui.Btn(p, "确定", new Vector2(240, 94), new Vector2(152, -148), Pal.Red, () => { Close(m); yes(); }, 36);
        }

        // ---------------- 日常挑战 / 截取外星补给 ----------------

        public const int DailyUnlock = 3, EscortUnlock = 6;

        public static void Daily(Transform layer)
        {
            var st = Defs.DailyStage(S.Cleared, Profile.Today);
            var bd = Defs.Enemy(st.BossKind);
            Modal(layer, "daily", "日常挑战", new Vector2(920, 1180), out var p);
            Ui.Skin(p, "dark", new Vector2(840, 420), new Vector2(0, 300));
            Ui.Box(p, new Vector2(500, 200), new Vector2(0, 160), Pal.Hex("4AD0FF").A(0.28f), Art.SoftDot);
            Ui.Icon(p, bd.Art, 300, new Vector2(0, 270));
            Ui.Outlined(p, $"今日首领：{bd.Name}", 40, Pal.Champagne, new Vector2(0, 474), new Vector2(800, 56), Pal.Ink, 3f);
            Ui.Label(p, $"强化版第 {Mathf.Min(Defs.LevelCount, S.Cleared + 2)} 关 · 每天轮换首领", 28, Pal.SubInk, new Vector2(0, 50), new Vector2(820, 44));
            if (st.BuffRole.HasValue) Ui.Label(p, "本关增益：" + st.BuffText, 28, Pal.GreenDeep, new Vector2(0, 6), new Vector2(820, 44), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Label(p, "胜利奖励", 30, Pal.Ink, new Vector2(0, -50), new Vector2(400, 44), TextAnchor.MiddleCenter, Fonts.Heavy);
            var r = Meta.BattleRewards(S, st, true, st.Waves, 1, 0, new Rng(1));
            ItemRow(p, r.Items, new Vector2(0, -160), 130);
            Ui.Label(p, "失败也保底得大喇叭券与合金钢 · 首胜后解锁一键速战", 24, Pal.Muted, new Vector2(0, -300), new Vector2(760, 40));
            int maxDaily = Meta.DailyTriesMax + S.AdDailyTries;
            int left = maxDaily - S.DailyTries;
            int adLeft = Meta.AdDailyTriesMax - S.AdDailyTries;
            bool canAd = left <= 0 && adLeft > 0;
            bool quick = Meta.CanQuickDaily(S);
            if (left > 0 && quick)
            {
                Ui.Btn(p, "手动挑战", new Vector2(280, 114), new Vector2(-216, -420), Pal.Azure, () => Game.I.StartDaily(), 36);
                var sweepBtn = Ui.Btn(p, $"一键速战（剩{left}次）", new Vector2(416, 114), new Vector2(152, -420), Pal.Gold, () =>
                {
                    var sr = Meta.SweepDaily(S, Profile.Today, new Rng(Environment.TickCount));
                    if (sr == null) return;
                    if (!Meta.HasGuideFlag(S, Meta.GF_FortUnlock)) Meta.SetGuideFlag(S, Meta.GF_FortUnlock);
                    Save();
                    Sfx.Play(Snd.Coin);
                    Daily(layer);
                    ShowRewards(layer, "日常挑战 · 速战领奖", sr);
                }, 36);
                GuideAnchor.Bind(sweepBtn, "daily_start_btn");
            }
            else
            {
                string btnTxt = left > 0 ? $"挑战（剩 {left} 次）" : canAd ? $"免费加次 ({adLeft}/{Meta.AdDailyTriesMax})" : "今日已用完";
                Color btnCol = left > 0 ? Pal.Gold : canAd ? Pal.Green : Pal.Slate;
                var startBtn = Ui.Btn(p, btnTxt, new Vector2(480, 120), new Vector2(0, -420), btnCol, () =>
                {
                    if (left > 0) { Game.I.StartDaily(); return; }
                    if (!canAd) return;
                    Ads.Show("daily_extra", () =>
                    {
                        S.AdDailyTries++;
                        if (Meta.CanQuickDaily(S))
                        {
                            var sr = Meta.SweepDaily(S, Profile.Today, new Rng(Environment.TickCount));
                            if (!Meta.HasGuideFlag(S, Meta.GF_FortUnlock)) Meta.SetGuideFlag(S, Meta.GF_FortUnlock);
                            Save();
                            Sfx.Play(Snd.Coin);
                            Daily(layer);
                            if (sr != null) ShowRewards(layer, "日常挑战 · 速战领奖", sr);
                            return;
                        }
                        Save();
                        Game.I.StartDaily();
                    });
                }, canAd ? 36 : 42, canAd ? "ic_ad" : null);
                if (left > 0) GuideAnchor.Bind(startBtn, "daily_start_btn");
                else if (!Meta.HasGuideFlag(S, Meta.GF_FortUnlock)) GuideCtrl.NotifySoftAction(Meta.GF_FortUnlock);
            }
            Ui.Label(p, "免体力挑战 · 每日稳产大喇叭券与破译扳手", 24, Pal.GreenDeep, new Vector2(0, -504), new Vector2(640, 36), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        public static void Escort(Transform layer)
        {
            var st = Defs.EscortStage(Mathf.Max(S.Cleared, S.BestEscortStage));
            Modal(layer, "escort", "截获外星补给", new Vector2(920, 1140), out var p);
            Ui.Skin(p, "dark", new Vector2(840, 390), new Vector2(0, 296));
            for (int i = 0; i < 3; i++) Ui.Icon(p, "en_porter", 220, new Vector2((i - 1) * 230, 276 - Mathf.Abs(i - 1) * 20));
            Ui.Outlined(p, "梁中书的外星补给正路过黄泥冈", 36, Pal.Champagne, new Vector2(0, 454), new Vector2(820, 56), Pal.Ink, 3f);
            Ui.Label(p, $"共 {st.Waves} 波挑夫，每波 {st.PorterCount} 担。截下越多，金币、合金钢与防弹布越丰厚。", 27, Pal.SubInk, new Vector2(0, 56), new Vector2(820, 72));
            bool canSweep = Meta.CanSweepEscort(S);
            int sweepPorters = Mathf.Min(st.Waves * st.PorterCount, Meta.EscortSweepPorters(S));
            Ui.Label(p, canSweep ? $"一键扫荡预计收益（按 {sweepPorters} 担结算）" : "每截下 1 担可得", 29, Pal.Ink, new Vector2(0, -34), new Vector2(680, 44), TextAnchor.MiddleCenter, Fonts.Heavy);
            var r = Meta.BattleRewards(S, st, true, st.Waves, 1, canSweep ? sweepPorters : 1, new Rng(1));
            r.Items.RemoveAll(x => x.N <= 0);
            ItemRow(p, r.Items, new Vector2(0, -140), 120);
            string recTxt = S.BestEscortPorters > 0
                ? $"历史最高截获：{S.BestEscortPorters}/{st.Waves * st.PorterCount} 担 · 主线越高收益越高"
                : "首次手打定下最高截获担数后，每日可免体力一键秒扫";
            Ui.Label(p, recTxt, 24, Pal.Muted, new Vector2(0, -252), new Vector2(780, 40));
            int maxEscort = Meta.EscortTriesMax + S.AdEscortTries;
            int left = maxEscort - S.EscortTries;
            int adLeft = Meta.AdEscortTriesMax - S.AdEscortTries;
            bool canAd = left <= 0 && adLeft > 0;
            if (left > 0 && canSweep)
            {
                Ui.Btn(p, "手打冲刺", new Vector2(280, 114), new Vector2(-216, -390), Pal.Azure, () => Game.I.StartEscort(), 36);
                var sweepBtn = Ui.Btn(p, $"一键扫荡（剩{left}次）", new Vector2(416, 114), new Vector2(152, -390), Pal.Gold, () =>
                {
                    var sr = Meta.SweepEscort(S, new Rng(Environment.TickCount));
                    if (sr == null) return;
                    if (!Meta.HasGuideFlag(S, Meta.GF_EscortUnlock)) Meta.SetGuideFlag(S, Meta.GF_EscortUnlock);
                    Save();
                    Sfx.Play(Snd.Coin);
                    Escort(layer);
                    ShowRewards(layer, $"外星补给扫荡（{sweepPorters}担）", sr);
                }, 36);
                GuideAnchor.Bind(sweepBtn, "escort_start_btn");
            }
            else if (left <= 0 && canSweep)
            {
                var pushBtn = Ui.Btn(p, "冲刺纪录", new Vector2(280, 114), new Vector2(-216, -390), Pal.Azure, () => Game.I.StartEscort(), 36);
                GuideAnchor.Bind(pushBtn, "escort_start_btn");
                string adTxt = canAd ? $"免费加扫 ({adLeft}/{Meta.AdEscortTriesMax})" : "今日扫荡已完";
                Ui.Btn(p, adTxt, new Vector2(416, 114), new Vector2(152, -390), canAd ? Pal.Green : Pal.Slate, () =>
                {
                    if (!canAd) return;
                    Ads.Show("escort_extra", () =>
                    {
                        S.AdEscortTries++;
                        var sr = Meta.SweepEscort(S, new Rng(Environment.TickCount));
                        if (!Meta.HasGuideFlag(S, Meta.GF_EscortUnlock)) Meta.SetGuideFlag(S, Meta.GF_EscortUnlock);
                        Save();
                        Sfx.Play(Snd.Coin);
                        Escort(layer);
                        if (sr != null) ShowRewards(layer, $"外星补给扫荡（{sweepPorters}担）", sr);
                    });
                }, canAd ? 34 : 36, canAd ? "ic_ad" : null);
            }
            else
            {
                string btnTxt = left > 0 ? $"出发拦截补给（剩 {left} 次）" : canAd ? $"免费加次 ({adLeft}/{Meta.AdEscortTriesMax})" : "今日已用完";
                Color btnCol = left > 0 ? Pal.Gold : canAd ? Pal.Green : Pal.Slate;
                var startBtn = Ui.Btn(p, btnTxt, new Vector2(480, 120), new Vector2(0, -390), btnCol, () =>
                {
                    if (left > 0) { Game.I.StartEscort(); return; }
                    if (!canAd) return;
                    Ads.Show("escort_extra", () =>
                    {
                        S.AdEscortTries++;
                        Save();
                        Game.I.StartEscort();
                    });
                }, canAd ? 36 : 42, canAd ? "ic_ad" : null);
                if (left > 0) GuideAnchor.Bind(startBtn, "escort_start_btn");
                else if (!Meta.HasGuideFlag(S, Meta.GF_EscortUnlock)) GuideCtrl.NotifySoftAction(Meta.GF_EscortUnlock);
            }
            Ui.Label(p, "免体力玩法 · 手打冲刺最高担数不耗体力", 24, Pal.GreenDeep, new Vector2(0, -476), new Vector2(680, 36), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        // ---------------- 章节宝箱 ----------------

        public static void Chest(Transform layer, int chapter, int k)
        {
            if (Meta.CanOpenChest(S, chapter, k))
            {
                var r = Meta.OpenChest(S, chapter, k);
                Save();
                ShowRewards(layer, $"{Meta.ChestStars[k]} 星宝箱", r);
                return;
            }
            var m = Modal(layer, "chest", $"{Meta.ChestStars[k]} 星宝箱", new Vector2(820, 660), out var p);
            Ui.Icon(p, k == 0 ? "ic_chest_wood" : k == 1 ? "ic_chest_silver" : "ic_chest_gold", 200, new Vector2(0, 180));
            bool got = (S.ChestClaimed[chapter - 1] & (1 << k)) != 0;
            Ui.Label(p, got ? "已领取" : $"本章累计 {Meta.ChestStars[k]} 星可领（当前 {Meta.ChapterStars(S, chapter)} 星）", 30, Pal.Ink, new Vector2(0, 40), new Vector2(740, 50), TextAnchor.MiddleCenter, Fonts.Heavy);
            ItemRow(p, Meta.ChestReward(chapter, k).Items, new Vector2(0, -90), 120);
            Ui.Btn(p, "知道了", new Vector2(260, 100), new Vector2(0, -240), Pal.Azure, () => Close(m), 40);
        }

        // ---------------- 招募结果（已升级迁移至 MetaRecruitUi.cs） ----------------

        // ---------------- 乡亲详情 ----------------

        static string SkillIcon(HeroDef d, int i)
        {
            var kit = HeroKits.Of(d.Id);
            return i == 0 ? d.AtkIcon : i == 1 ? kit.TraitIcon : i == 2 ? kit.SigIcon : kit.FinisherIcon;
        }

        /// <summary>职业小图标。</summary>
        public static string RoleArt(Role r) =>
            r == Role.Archer ? "ic_arrow" : r == Role.Bomber ? "ic_bomb" : r == Role.Mage ? "fx_zap" : r == Role.Fighter ? "ic_fist" : r == Role.Support ? "ic_heart" : "ic_hand";

        static readonly Color SkillOn = Pal.Hex("4EC8FF");
        static readonly Color SkillOff = Pal.Hex("FFA854");

        /// <summary>已达成的百分比用霓虹青蓝标出。</summary>
        static string HighlightNums(string s, bool on)
        {
            if (!on || string.IsNullOrEmpty(s)) return s;
            return System.Text.RegularExpressions.Regex.Replace(s, @"([+-]\d+%)", m => "<color=#5CD4FF>" + m.Groups[1].Value + "</color>");
        }

        static string Plain(string s) =>
            System.Text.RegularExpressions.Regex.Replace(s ?? "", @"</?color(?:=[^>]+)?>", "");

        /// <summary>点技能名：按所在那一行认技能。解锁等级跟这一行走，不跟同名的另一条走。</summary>
        static void ShowSkill(RectTransform anchor, HeroId h, int row, string name, bool on)
        {
            var d = Defs.Hero(h);
            var kit = HeroKits.Of(h);
            int lv = Mathf.Max(1, S.HeroLv[(int)h]);
            int need = row >= 0 && row < Meta.UnlockLv.Length ? Meta.UnlockLv[row] : 1;
            var kind = Meta.TalentSkillOf(h, row, name);
            string icon = d.AtkIcon;
            string tag = "普攻";
            var tagCol = Pal.Hex("2B88C4");
            string cd = null;
            string body;
            string foot = on ? "" : $"{need}级解锁";
            string AtkCd() => (d.Interval * (lv >= Meta.SurgePlusLv ? 0.9f : 1f)).ToString("0.00") + "s";
            var surge = Meta.OptPerk(h, 1);
            var top = Meta.OptPerk(h, 2);
            var opt15 = Meta.OptPerk(h, 3);
            if (kind == Meta.TalentSkill.Attack)
            {
                cd = AtkCd();
                body = Plain(HeroText.Atk(d, null, Mathf.Max(0, Meta.HeroDisplayAtk(S, h))));
                foot = on ? "开战自动施放" : "尚未解锁";
            }
            else if (kind == Meta.TalentSkill.Trait)
            {
                icon = kit.TraitIcon;
                tag = "特性";
                tagCol = Pal.Hex("2FA58A");
                body = Plain(kit.TraitDesc);
                foot = on ? "1级天生常驻生效" : "尚未解锁";
            }
            else if (kind == Meta.TalentSkill.Ult)
            {
                icon = string.IsNullOrEmpty(d.UltIcon) ? "ic_lock" : d.UltIcon;
                tag = "大招";
                tagCol = Pal.Hex("E07A2E");
                cd = d.UltCd.ToString("0.00") + "s";
                body = $"战斗中可以激活{d.Name}的天罡大招选项\n\n【{d.UltName}】" + Plain(HeroText.Ult(d));
                foot = on ? "已解锁，战中会出现大招选项" : $"解锁后，战中会出现大招选项（{need}级解锁）";
            }
            else if (kind == Meta.TalentSkill.Finisher)
            {
                icon = kit.FinisherIcon;
                tag = "奥义";
                tagCol = Pal.Hex("C48A14");
                body = $"战斗中可以激活{d.Name}的本命奥义选项\n\n【{kit.FinisherName}】" + Plain(kit.FinisherDesc);
                foot = on ? "已解锁，战中可抽到或集齐3词条觉醒" : $"解锁后，战中会出现奥义选项（{need}级解锁）";
            }
            else if (kind == Meta.TalentSkill.Passive)
            {
                int unlock = Meta.PassiveUnlock(h);
                bool lit = S.HeroLv[(int)h] >= unlock;
                icon = kit.SigIcon;
                tag = "绝技";
                tagCol = Pal.Hex("8E5CE0");
                body = Plain(kit.SigDesc);
                foot = lit ? "已拥有 · 战场自动生效（无需抽卡）" : $"{unlock}级自动获得，无需局内抽卡";
                Ui.SkillCard(anchor, icon, d.Rarity, !lit, name, tag, tagCol, cd, body, foot);
                return;
            }
            else if (kind == Meta.TalentSkill.Opt15 && opt15 != null)
            {
                icon = kit.SigIcon;
                tag = "专属";
                tagCol = Pal.Hex("C48A14");
                body = Plain(opt15.Desc) + "\n（且主技能冷却永久 -10%）";
                foot = on ? "局内强化可抽到" : $"{need}级解锁后，局内强化可抽到";
            }
            else if (kind == Meta.TalentSkill.Top && top != null)
            {
                icon = kit.TraitIcon;
                tag = "强化";
                tagCol = Pal.Hex("C48A14");
                body = Plain(top.Desc) + "\n" + kit.Lv20Desc;
                foot = on ? "局内强化可抽到 · 永久质变已激活" : $"{need}级解锁后生效";
            }
            else if (surge != null && kind == Meta.TalentSkill.Surge)
            {
                tag = "强化";
                tagCol = Pal.Hex("C48A14");
                body = Plain(surge.Desc);
                foot = on ? "局内强化可抽到" : $"{need}级解锁后，局内强化可抽到";
            }
            else
            {
                tag = "突破";
                tagCol = Pal.Hex("C48A14");
                body = Plain(Meta.Talent(h, row));
                foot = on ? "永久生效" : $"{need}级解锁";
            }
            Ui.SkillCard(anchor, icon, d.Rarity, !on, name, tag, tagCol, cd, body, foot);
        }

        /// <summary>点四个六边形技能徽章：普攻(0) / 特性(1) / 绝技(2) / 大招或奥义(3)，全员满编无空槽！</summary>
        static void OpenHexSkill(RectTransform anchor, HeroId h, int i, int ulv)
        {
            var d = Defs.Hero(h);
            var kit = HeroKits.Of(h);
            string name = i == 0 ? d.AtkName : i == 1 ? kit.TraitName : i == 2 ? kit.SigName : kit.FinisherName;
            int row = i <= 1 ? 0 : i == 2 ? 2 : 1;
            bool on = i <= 1 || (i == 2 ? ulv >= Meta.PassiveUnlock(h) : ulv >= Meta.UltLv);
            ShowSkill(anchor, h, row, name, on);
        }

        /// <summary>里程碑一行：技能名单独成段，可点开说明。已解锁霁蓝，未解锁赭石。</summary>
        static void TalentLine(Transform p, HeroId h, int i, bool on, float y)
        {
            string raw = Meta.Talent(h, i);
            var re = new System.Text.RegularExpressions.Regex("「(.*?)」");
            var ms = re.Matches(raw);
            if (ms.Count == 0)
            {
                var lbl = Ui.Label(p, HighlightNums(raw, on), 20, on ? WarmTitle : WarmSub, new Vector2(28, y), new Vector2(628, 56), TextAnchor.MiddleLeft, Fonts.Heavy);
                lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
                lbl.verticalOverflow = VerticalWrapMode.Truncate;
                lbl.lineSpacing = 1.05f;
                return;
            }

            var host = Ui.Rect(p, "talent");
            host.pivot = new Vector2(0f, 0.5f);
            host.anchoredPosition = new Vector2(28f - 314f, y);
            host.sizeDelta = new Vector2(628, 56);

            var segs = new List<(string text, string skill)>();
            int last = 0;
            foreach (System.Text.RegularExpressions.Match m in ms)
            {
                if (m.Index > last) segs.Add((raw.Substring(last, m.Index - last), null));
                segs.Add((null, m.Groups[1].Value));
                last = m.Index + m.Length;
            }
            if (last < raw.Length) segs.Add((raw.Substring(last), null));

            float x = 0f;
            var links = new List<(Text t, string skill)>();
            foreach (var seg in segs)
            {
                bool link = seg.skill != null;
                string shown = link ? (on ? "[" + seg.skill + "]" : "「" + seg.skill + "」") : HighlightNums(seg.text, on);
                if (string.IsNullOrEmpty(shown)) continue;
                Color col = link ? (on ? SkillOn : SkillOff) : (on ? WarmTitle : WarmSub);
                var t = Ui.Label(host, shown, 24, col, Vector2.zero, new Vector2(900, 56), TextAnchor.MiddleLeft, Fonts.Heavy, link ? "skill" : "txt");
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.raycastTarget = false;
                var rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                Canvas.ForceUpdateCanvases();
                float w = t.preferredWidth;
                if (w < 1f) w = shown.Length * t.fontSize;
                rt.anchoredPosition = new Vector2(x, 0f);
                rt.sizeDelta = new Vector2(w, 56f);
                if (link)
                {
                    var bar = Ui.Box(t.rectTransform, new Vector2(Mathf.Max(12f, w - 6f), 3f), new Vector2(0f, -18f), col, Art.White, "ul");
                    bar.raycastTarget = false;
                    links.Add((t, seg.skill));
                }
                x += w;
            }
            if (x > 620f) host.localScale = Vector3.one * (620f / x);
            // 在未缩放父级挂整行/分栏 60px 高触控热区，杜绝缩放导致内联技能词低于 56px 难点击
            if (links.Count == 1)
            {
                string title = links[0].skill;
                var hit = Ui.Box(p, new Vector2(624, 60), new Vector2(28, y), new Color(0, 0, 0, 0), Art.White, "talentHit_" + i);
                Ui.Tap(hit, () => ShowSkill(hit.rectTransform, h, i, title, on));
            }
            else if (links.Count >= 2)
            {
                float halfW = 306f;
                for (int li = 0; li < 2; li++)
                {
                    string title = links[li].skill;
                    float hx = 28f + (li == 0 ? -156f : 156f);
                    var hit = Ui.Box(p, new Vector2(halfW, 60), new Vector2(hx, y), new Color(0, 0, 0, 0), Art.White, $"talentHit_{i}_{li}");
                    Ui.Tap(hit, () => ShowSkill(hit.rectTransform, h, i, title, on));
                }
            }
        }

        static void StatBox(Transform p, Vector2 pos, string icon, string label, string value, string sub, Color? iconBg = null)
        {
            var r = Ui.Rect(p, "stat_" + label);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(430, 120);
            Ui.Skin(r, "row", new Vector2(430, 120), Vector2.zero, 0.6f);
            Slot(r, "slot_wood", 96, new Vector2(-152, 0));
            if (iconBg.HasValue) Ui.Box(r, Vector2.one * 68, new Vector2(-152, 0), iconBg.Value, Art.Circle, "roleBg");
            Ui.Icon(r, icon, 62, new Vector2(-152, 2));
            Ui.Label(r, label, 24, Pal.SubInk, new Vector2(10, 28), new Vector2(200, 36), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(r, value, 36, Pal.Cream, new Vector2(10, -16), new Vector2(200, 50), TextAnchor.MiddleLeft, Fonts.Heavy);
            if (sub != null)
                Ui.Label(r, sub, sub.StartsWith("+") ? 28 : 22, sub.StartsWith("+") ? Pal.GreenDeep : Pal.SubInk, new Vector2(150, -16), new Vector2(150, 50), TextAnchor.MiddleLeft, Fonts.Heavy);
        }

        static Image CostTile(Transform p, Vector2 pos, string skin, string icon, string text, bool ok, bool shard)
        {
            var r = Ui.Rect(p, "cost");
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(140, 170);
            var face = Slot(r, skin, 130, new Vector2(0, 16));
            if (shard)
            {
                var mask = Ui.Rect(r, "bustMask");
                mask.sizeDelta = Vector2.one * 96f;
                mask.anchoredPosition = new Vector2(0, 16);
                mask.gameObject.AddComponent<RectMask2D>();
                Ui.Icon(mask, icon, 92, new Vector2(0, -1));
                Ui.Icon(r, "ic_shard", 40, new Vector2(-42, 58));
            }
            else
            {
                Ui.Icon(r, icon, 92, new Vector2(0, 18));
            }
            // 深海蓝底改用冰白/珊瑚红高可读色（WCAG CR>6.0）
            Ui.Label(r, text, 28, ok ? Pal.Cream : Pal.Hex("FF6E64"), new Vector2(0, -68), new Vector2(200, 40), TextAnchor.MiddleCenter, Fonts.Heavy, "costNum");
            if (!ok)
            {
                var plus = Ui.Box(r, Vector2.one * 38, new Vector2(64, 76), Pal.Green, Art.Circle, "plus");
                Ui.Outlined(plus.transform, "+", 28, Color.white, new Vector2(0, 1), new Vector2(36, 36), Pal.GreenDeep, 1.5f);
            }
            return face;
        }

        /// <summary>参考视频的乡亲详情：头像压在框顶，伤害/职业两格，三个六边形技能（点选看说明），等级里程碑，底部碎片、金币和大号升级键。</summary>
        public static void HeroDetail(Transform layer, HeroId h, bool previewStar4 = false)
        {
            OpenHeroId = h;
            var d = Defs.Hero(h);
            int lv = S.HeroLv[(int)h];
            bool owned = lv > 0;
            int ulv = Mathf.Max(1, lv);
            var m = Modal(layer, "hero", null, new Vector2(980, 1560), out var p, null, -130);
            var rc = RarityColor(d.Rarity);

            string s4Art = Defs.Star4Art(h);
            bool hasS4 = !string.IsNullOrEmpty(s4Art) && Art.Has(s4Art);
            bool showS4 = previewStar4 && hasS4;

            // 抬头：稀有度光晕 + 头像压在框顶（支持全 16 位 4★ 满星觉醒形态一键切换预览）
            Ui.Box(p, new Vector2(940, 320), new Vector2(0, 680), (showS4 ? Pal.Hex("FFD24C") : rc).A(showS4 ? 0.56f : 0.4f), Art.SoftDot, "headGlow");
            var medal = Ui.Icon(p, "ui/medal", 250, new Vector2(0, 776), "medal");
            medal.color = Color.Lerp(showS4 ? Pal.Gold : rc, Color.white, 0.3f);
            float detDraw = showS4 ? 276f : 254f;
            float detBaseY = showS4 ? 662f : 668f;
            if (!showS4 && Art.Animated(d.Art) && AnimMeta.Info.TryGetValue(d.Art, out var detMeta))
            {
                detDraw = 224f / Mathf.Max(0.28f, detMeta.Body);
                detBaseY = 672f - detDraw * detMeta.Foot;
            }
            var art = Ui.Icon(p, showS4 ? s4Art : d.Art, detDraw, new Vector2(0, detBaseY), "art");
            art.rectTransform.pivot = new Vector2(0.5f, 0f);
            if (!owned && !showS4) art.color = new Color(0.3f, 0.3f, 0.34f);
            if (!showS4 && Art.Animated(d.Art))
            {
                string detKey = d.Art;
                Art.Late(art, detKey, () =>
                {
                    var fr = Art.Frames(detKey);
                    if (fr != null && fr.Length > 0 && art) art.sprite = fr[0];
                });
            }
            Tween.Run(art, 999f, k => art.rectTransform.anchoredPosition = new Vector2(0, detBaseY + 5 * Mathf.Sin(k * 999f * 2f)));

            if (hasS4)
            {
                var s4Btn = Ui.Pill(p, new Vector2(236f, 58f), new Vector2(274f, 722f),
                    showS4 ? Ui.PillStyle.Azure : Ui.PillStyle.Gold, "star4Toggle");
                var s4Lbl = Ui.Outlined(s4Btn.transform, showS4 ? "返回原形态" : "★ 预览4★觉醒", 22, Color.white,
                    Vector2.zero, new Vector2(216f, 40f), showS4 ? Pal.Ink : Pal.Hex("542B04"), 1.6f);
                s4Lbl.resizeTextForBestFit = false;
                Ui.Tap(s4Btn, () =>
                {
                    Sfx.Play(showS4 ? Snd.Tap : Snd.Awaken, 0.68f);
                    HeroDetail(layer, h, !showS4);
                }, s4Btn.transform);

                if (showS4)
                {
                    var titlePill = Ui.Pill(p, new Vector2(288f, 52f), new Vector2(-286f, 722f), Ui.PillStyle.Obsidian, "star4Title");
                    var tLbl = Ui.Outlined(titlePill.transform, Defs.Star4Title(h), 22, Pal.Hex("FFE26A"),
                        Vector2.zero, new Vector2(268f, 38f), Pal.Ink, 1.5f);
                    tLbl.resizeTextForBestFit = false;
                }
            }

            const float nameY = 636f;
            var lvc = Ui.Icon(p, "ui/lv", 78, new Vector2(-168, nameY), "lv");
            Ui.Outlined(lvc.transform, owned ? lv.ToString() : "-", 36, Color.white, new Vector2(0, 2), new Vector2(78, 56), Pal.Ink, 2f);
            Ui.Outlined(p, d.Name, 50, Color.white, new Vector2(-4, nameY), new Vector2(200, 64), Pal.Ink, 3f);
            Badge(p, d.RarityName, rc, new Vector2(108, 46), new Vector2(156, nameY), 24);
            // 称号说明单独占一行。马灵这类长句折成两行时，不能再冲进名字和攻击力。
            var blurb = Ui.Label(p, $"「{d.Nick}」{d.Desc}", 24, Pal.SubInk, new Vector2(0, 556), new Vector2(860, 60), TextAnchor.MiddleCenter, Fonts.Heavy);
            blurb.horizontalOverflow = HorizontalWrapMode.Wrap;
            blurb.verticalOverflow = VerticalWrapMode.Truncate;
            blurb.lineSpacing = 0.82f;

            int slot = Array.IndexOf(S.Lineup, (int)h);
            if (owned)
            {
                if (slot >= 0)
                {
                    var tag = Ui.Icon(p, "ui/tag_red", 108, new Vector2(-400, nameY + 18f), "onTag");
                    Ui.Outlined(tag.transform, "出战中", 24, Color.white, new Vector2(-6, 2), new Vector2(100, 44), Pal.RedDeep, 1.4f);
                }
                else
                {
                    var dep = Ui.Btn(p, "上阵", new Vector2(168, 60), new Vector2(-378, nameY), Pal.Azure, () =>
                    {
                        Close(m);
                        BeginSwap(layer, h);
                    }, 28);
                    GuideAnchor.Bind(dep, "hero_deploy");
                }
                if (Meta.CanResetHero(S, h))
                {
                    Ui.Btn(p, "免费重置", new Vector2(168, 60), new Vector2(378, nameY), Pal.Slate, () =>
                    {
                        if (!Meta.ResetHero(S, h, out int rc2, out int rs2)) return;
                        Save();
                        Sfx.Play(Snd.Coin, 0.85f);
                        HeroDetail(layer, h);
                        Ui.Toast($"已重置为1级 · 返还金币 {Ui.Num(rc2)}、碎片 ×{rs2}", 220);
                    }, 28);
                }
            }

            int atk = Meta.HeroDisplayAtk(S, h);
            int next = owned && lv < Meta.MaxHeroLv ? Meta.HeroNextAtkDelta(S, h) : 0;
            StatBox(p, new Vector2(-226, 446), "ic_sword", "攻击力", Ui.Num(atk), next > 0 ? $"+{next}" : null);
            StatBox(p, new Vector2(226, 446), RoleArt(d.Kind), "职业", d.Role, HeroText.Tip(d).Split('：')[0], RoleColor(d.Kind));

            var kit = HeroKits.Of(h);
            string[] tags = { "普攻", "特性", "绝技", d.HasUlt ? "大招" : "奥义" };
            string[] tagCols = { "2B88C4", "2FA58A", "8E5CE0", d.HasUlt ? "E07A2E" : "C48A14" };
            string[] names = { d.AtkName, kit.TraitName, kit.SigName, kit.FinisherName };
            for (int i = 0; i < 4; i++)
            {
                bool locked = (i == 2 && ulv < Meta.PassiveUnlock(h)) || (i == 3 && ulv < Meta.UltLv);
                float x = -318f + i * 212f;
                var hx = MetaFx.Hex(p, SkillIcon(d, i), 116, new Vector2(x, 308), locked, d.Rarity);
                var pill = Ui.Box(p, new Vector2(76, 28), new Vector2(x, 244), Pal.Hex(tagCols[i]), Art.Pill, "skTag" + i);
                Ui.Outlined(pill.transform, tags[i], 18, Color.white, new Vector2(0, 1), new Vector2(76, 28), Pal.Ink, 1.4f);
                // 深海蓝底改用冰白/冷钢蓝高可读色（WCAG CR>6.9），并合并至六边形单一点击热区消除按钮叠撞
                var cap = Ui.Label(p, names[i], 24, locked ? Pal.Hex("96ACC6") : Pal.Cream, new Vector2(x, 208), new Vector2(204, 38), TextAnchor.MiddleCenter, Fonts.Heavy, "skCap" + i);
                cap.raycastTarget = false;
                int si = i;
                var hit = Ui.Box(hx, new Vector2(180, 198), new Vector2(0, -24), new Color(0, 0, 0, 0.001f), Art.White, "hit");
                void Open() => OpenHexSkill(hx, h, si, ulv);
                Ui.Tap(hit, Open, hx);
            }

            Ui.Skin(p, "modal_well", new Vector2(912, 378), new Vector2(0, -48), 1f);
            int talentCount = Meta.UnlockLv.Length - 1;
            const float tStep = 72f;
            float tListTop = 136f, tListBot = -226f;
            float tContentH = Mathf.Max(tListTop - tListBot, talentCount * tStep + 14f);
            float initScroll = lv >= 30 ? Mathf.Max(0f, tContentH - (tListTop - tListBot)) : 0f;
            var tContent = ScrollList(p, 904f, tListTop, tListBot, tContentH, initScroll, true);
            for (int i = 1; i < Meta.UnlockLv.Length; i++)
            {
                int need = Meta.UnlockLv[i];
                bool on = lv >= need;
                bool lateBreak = need >= Meta.Break35Lv;
                var row = TopChild(tContent, "tl" + i, -37f - (i - 1) * tStep, new Vector2(888, 66));
                Ui.Skin(row, on ? "row_claim" : "row", new Vector2(888, 66), Vector2.zero, 0.50f);
                // 徽章右缘 -320，勾选左缘 386：说明严格落在中间，左右各留 16px 以上
                Color bCol = lateBreak ? (on ? Pal.Hex("C87A14") : Pal.Hex("7C5A34")) : (on ? Pal.Teal : Pal.Slate);
                Badge(row, $"Lv.{need}", bCol, new Vector2(112, 46), new Vector2(-386, 0f), 24);
                TalentLine(row, h, i, on, 0f);
                var mark = Ui.Icon(row, on ? "ic_check" : "ic_lock", 36, new Vector2(404, 0f));
                if (!on) mark.color = new Color(1, 1, 1, 0.72f);
            }

            float sy = -316;
            Ui.Box(p, new Vector2(920, 60), new Vector2(0, sy), Pal.Hex("5CD890").A(0.24f), Art.Rounded, "bonus");
            Ui.Icon(p, "ic_sword", 36, new Vector2(-344, sy));
            Ui.Label(p, $"每次升级全军暴击伤害 <color=#7CFFB2>+1%</color>（当前 +{Meta.LevelCritDmg(S) * 100:0}%）", 28, Pal.GreenDeep, new Vector2(20, sy), new Vector2(760, 52), TextAnchor.MiddleCenter, Fonts.Heavy);

            float by = -490;
            if (!owned)
            {
                string how = "敲锣摇人获得" + (d.Rarity >= 4 && !Meta.OrangeOpened(S) ? $"（通关第 {Meta.OrangeOpen} 关后进入招募池）" : "");
                Ui.Label(p, how, 30, Pal.Cream, new Vector2(0, by + 56), new Vector2(880, 50), TextAnchor.MiddleCenter, Fonts.Heavy);
                Ui.Btn(p, "获取途径", new Vector2(320, 110), new Vector2(0, by - 36), Pal.Azure, () => GetPaths(layer, h), 40);
                return;
            }
            if (lv >= Meta.MaxHeroLv)
            {
                Ui.Outlined(p, "已满级", 56, Pal.Champagne, new Vector2(0, by), new Vector2(400, 80), Pal.Ink, 3f);
                return;
            }
            int sc = Meta.ShardCost(lv), cc = Meta.CopperCost(lv);
            bool shardOk = S.Shards[(int)h] >= sc, copperOk = S.Copper >= cc;
            float cy = by + 22;
            var st = CostTile(p, new Vector2(-370, cy), RaritySlot(d.Rarity), d.Art, $"{S.Shards[(int)h]}/{sc}", shardOk, true);
            Ui.Tap(st, () => GetPaths(layer, h), st.transform.parent);
            var ct = CostTile(p, new Vector2(-200, cy), "slot_wood", "ic_coins", $"{Ui.Num(S.Copper)}/{Ui.Num(cc)}", copperOk, false);
            Ui.Tap(ct, () => GetPaths(layer, null), ct.transform.parent);
            bool can = shardOk && copperOk;
            var up = Ui.Btn(p, "升级", new Vector2(390, 138), new Vector2(200, cy), can ? Pal.Green : Pal.Slate, () => DoLevelUp(layer, h), 50, null, can ? (Color?)null : Pal.Hex("DCE8F6"));
            GuideAnchor.Bind(up, "hero_levelup");
            var arrow = Ui.UpgradeMark(up.Find("body"), 66, new Vector2(156, 42), "upArrow");
            if (can)
            {
                Ui.Breathe(arrow, 6f);
                var glow = Ui.Box(up, new Vector2(540, 250), Vector2.zero, Pal.Gold.A(0.35f), Art.SoftDot, "glow");
                glow.transform.SetAsFirstSibling();
                Tween.Run(glow, 999f, k => glow.color = Pal.Gold.A(0.2f + 0.15f * Mathf.Sin(k * 999f * 4f)));
            }
            else arrow.color = new Color(0.62f, 0.62f, 0.62f);
        }

        /// <summary>字放不下时自动缩小，最小 min。</summary>
        public static Text Fit(Text t, int min)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = min;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        static void DoLevelUp(Transform layer, HeroId h)
        {
            int lv = S.HeroLv[(int)h];
            float oldPw = Meta.HeroPower(S, h), oldCd = Meta.LevelCritDmg(S);
            if (!Meta.LevelUp(S, h))
            {
                Sfx.Play(Snd.Deny);
                bool shard = S.Shards[(int)h] < Meta.ShardCost(lv);
                Ui.Toast(shard ? "英雄碎片不足" : "金币不足", 200);
                GetPaths(layer, shard ? h : (HeroId?)null);
                return;
            }
            bool inGuideUp = S.GuideStage == Meta.GuideLineupDone;
            Save();
            HeroDetail(layer, h);
            MetaFx.LevelUp(layer, new MetaFx.LevelUpInfo
            {
                Hero = h, NewLv = S.HeroLv[(int)h], OldPower = oldPw, NewPower = Meta.HeroPower(S, h),
                OldCritDmg = oldCd, NewCritDmg = Meta.LevelCritDmg(S),
            }, () =>
            {
                if (inGuideUp && layer != null)
                {
                    OpenHeroId = null;
                    DropPop(layer, "modal_hero");
                    GuideCtrl.NotifyRefresh();
                }
            });
        }

        /// <summary>乡亲页在前台就进页内换人模式（顶上四位头顶出箭头），否则弹选择框。</summary>
        static void BeginSwap(Transform layer, HeroId h)
        {
            var home = Game.I.Home;
            if (home != null && home.Tab == HomeScreen.TabHero) home.BeginSwap(h);
            else PickSwap(layer, h);
        }

        /// <summary>获取途径：hero 为空时是金币。</summary>
        public static void GetPaths(Transform layer, HeroId? hero)
        {
            var m = Modal(layer, "paths", "获取途径", new Vector2(860, hero.HasValue ? 860 : 900), out var p, Pal.Hex("3A6A8A"));
            float top = (hero.HasValue ? 860 : 900) * 0.5f;
            var head = Ui.Rect(p, "head");
            head.anchoredPosition = new Vector2(0, top - 150);
            head.sizeDelta = new Vector2(780, 170);
            Ui.Skin(head, "row", new Vector2(780, 170), Vector2.zero, 0.7f);
            if (hero.HasValue)
            {
                var d = Defs.Hero(hero.Value);
                Slot(head, RaritySlot(d.Rarity), 132, new Vector2(-300, 0));
                var mask = Ui.Rect(head, "bustMask");
                mask.sizeDelta = Vector2.one * 102f;
                mask.anchoredPosition = new Vector2(-300, 1);
                mask.gameObject.AddComponent<RectMask2D>();
                Ui.Icon(mask, d.Art, 98, new Vector2(0, -1));
                Ui.Icon(head, "ic_shard", 48, new Vector2(-344, 44));
                Ui.Label(head, d.Name + "碎片", 36, Pal.Ink, new Vector2(-50, 40), new Vector2(360, 50), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Label(head, HeroText.OnLight($"拥有数量：{HeroText.O(S.Shards[(int)hero.Value])}"), 26, Pal.SubInk, new Vector2(240, 40), new Vector2(260, 40), TextAnchor.MiddleRight, Fonts.Heavy);
                Ui.Label(head, $"用于升级{d.Name}，重复招募到会自动折成碎片", 24, Pal.SubInk, new Vector2(60, -30), new Vector2(580, 70), TextAnchor.MiddleLeft);
            }
            else
            {
                Slot(head, "slot_wood", 132, new Vector2(-300, 0));
                Ui.Icon(head, "ic_coins", 94, new Vector2(-300, 2));
                Ui.Label(head, "金币", 36, Pal.Ink, new Vector2(-50, 40), new Vector2(360, 50), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Label(head, HeroText.OnLight($"拥有数量：{HeroText.O(Ui.Num(S.Copper))}"), 26, Pal.SubInk, new Vector2(240, 40), new Vector2(260, 40), TextAnchor.MiddleRight, Fonts.Heavy);
                Ui.Label(head, "乡亲升级、装备强化、点亮天赋都要用到", 24, Pal.SubInk, new Vector2(60, -30), new Vector2(580, 70), TextAnchor.MiddleLeft);
            }
            var rows = new List<(string icon, string name, string sub, Action go)>();
            var home = Game.I.Home;
            void Tab(int t) { Close(m); Close(layer.Find("modal_hero") as RectTransform); home?.SetTab(t); }
            if (hero.HasValue)
            {
                var d = Defs.Hero(hero.Value);
                rows.Add(("prop_drum", "敲锣摇人", "招到重复乡亲折成碎片", () => Tab(HomeScreen.TabShop)));
                rows.Add(("tab_battle", "主线守村", Meta.Owned(S, hero.Value) ? "胜利后随机给出战乡亲碎片" : "胜利奖励大喇叭券", () => Tab(HomeScreen.TabBattle)));
                if (d.Rarity <= 3) rows.Add(("ic_chest_gold", "章节宝箱", "集星开宝箱得大喇叭券", () => Tab(HomeScreen.TabBattle)));
            }
            else
            {
                rows.Add(("tab_idle", "巡村收益", "离线也在攒金币", () => { Close(m); Idle(layer); }));
                rows.Add(("tab_battle", "主线守村", "每次胜利都有金币", () => Tab(HomeScreen.TabBattle)));
                rows.Add(("tab_shop", "幸福村集市", "星钻换一袋金币", () => Tab(HomeScreen.TabShop)));
            }
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                Row(p, top - 340 - i * 150, row.icon, row.name, row.sub, "前往", Pal.Hex("4FB548"), row.go, 780);
            }
        }

        /// <summary>选一个已上阵的乡亲换下（不在乡亲页时用）。</summary>
        public static void PickSwap(Transform layer, HeroId h)
        {
            var m = Modal(layer, "swap", "替换谁？", new Vector2(960, 560), out var p);
            for (int i = 0; i < 4; i++)
            {
                var od = Defs.Hero((HeroId)S.Lineup[i]);
                var c = Ui.Rect(p, "s" + i);
                c.anchoredPosition = new Vector2((i - 1.5f) * 220, 20);
                c.sizeDelta = new Vector2(200, 260);
                var face = Card(c, RarityCard(od.Rarity), new Vector2(200, 260), Vector2.zero);
                Ui.Icon(c, od.Art, 190, new Vector2(0, 20));
                Ui.Outlined(c, od.Name, 32, Color.white, new Vector2(0, -100), new Vector2(200, 44), Pal.Ink, 2f);
                int idx = i;
                Ui.Tap(face, () =>
                {
                    Meta.SetLineup(S, idx, h);
                    Save();
                    Sfx.Play(Snd.Swap);
                    Close(m);
                    HeroDetail(layer, h);
                    Ui.Toast($"{Defs.Hero(h).Name} 上阵", 200);
                }, c);
            }
            Ui.Label(p, "上阵的四位乡亲会在战斗中被召唤", 28, Pal.SubInk, new Vector2(0, -200), new Vector2(800, 44));
        }

        // ---------------- 装备详情 / 锻造 ----------------

        static int _sheetSlot = -1, _sheetTab;
        static bool _forgeWash, _forgeFromSheet;
        static int _washTotem;

        static void FromTop(Component c, float x, float yFromTop)
        {
            var rt = c.transform as RectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, -yFromTop);
        }

        static void FromBottom(Component c, float x, float yFromBottom)
        {
            var rt = c.transform as RectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, yFromBottom);
        }

        static void DropPop(Transform layer, string key)
        {
            if (key == "modal_hero") OpenHeroId = null;
            var old = layer.Find(key);
            if (old) Ui.Discard(old);
        }

        static string EquipNum(int slot, int lv, int quality)
        {
            if (lv < 0) return "—";
            var d = Meta.Equips[slot];
            var cur = Meta.GetEquipped(S, slot);
            float v = cur != null
                ? Meta.EquipValueByTier(slot, lv, cur.Tier, cur.Quality, Meta.EquipSlotLvBonus(cur))
                : Meta.EquipValue(slot, lv, quality);
            string n = d.Pct ? $"{v * 100:0.#}%" : $"{v:0}";
            return (slot == 2 || slot == 5 ? "-" : "+") + n;
        }

        static int EquipScore(int slot)
        {
            var d = Meta.Equips[slot];
            float v = Meta.EquipValueFor(S, slot);
            int score = d.Pct ? Mathf.RoundToInt(v * 100f) : Mathf.RoundToInt(v);
            int b = slot * Meta.TotemSocketsPerSlot;
            for (int k = 0; k < Meta.TotemSocketsPerSlot; k++)
            {
                var t = Meta.FindTotem(S, S.TotemEquipped[b + k]);
                if (t != null) score += Meta.TotemAtk(t);
            }
            return score;
        }

        /// <summary>点开装备：顶部六阶品质雕花横幅+品质方框图标，中部双段立体切换（徽章镶嵌/装备属性与词条），底部直达洗炼与五金铺强化。</summary>
        public static void EquipSheet(Transform layer, int slot, Action changed = null)
        {
            if (slot != _sheetSlot) { _sheetSlot = slot; _sheetTab = 0; }
            bool again = layer.Find("modal_equip") != null;
            DropPop(layer, "modal_equip");
            DropPop(layer, "modal_forge");

            var e = Meta.Equips[slot];
            var eq = Meta.GetEquipped(S, slot);
            int lv = S.EquipLv[slot];
            int q = eq != null ? eq.Quality : Meta.MigrateOldEquipQ(S.EquipQ[slot]);
            int tierLv = eq != null ? Meta.EquipLevelOfTier(eq.Tier) : 10;
            var root = Ui.Rect(layer, "modal_equip");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var dim = Ui.Fill(root, new Color(0.03f, 0.07f, 0.12f, 0.66f), true, "dim");
            Ui.Tap(dim.GetComponent<Image>(), () => DropPop(layer, "modal_equip"), null, false);

            var card = Ui.Rect(root, "card");
            card.sizeDelta = new Vector2(968, 1180);
            card.anchoredPosition = new Vector2(0, 24);
            var face = Ui.Skin(card, "panel", new Vector2(968, 1180), Vector2.zero, 1f, null, "face");
            face.raycastTarget = true;

            const float top = 590f;
            Color head = EquipQualBanner(q);
            Color stroke = EquipQualStroke(q);
            Color glow = EquipQualGlow(q);

            // 品质顶冠横幅
            Ui.Box(card, new Vector2(932, 246), new Vector2(0, top - 139), head, Art.Rounded);
            Ui.Box(card, new Vector2(932, 42), new Vector2(0, top - 241), head, Art.White);
            Ui.Box(card, new Vector2(440, 220), new Vector2(-280, top - 138), glow.A(0.32f), Art.SoftDot);
            Ui.Box(card, new Vector2(932, 4), new Vector2(0, top - 262), glow.A(0.85f), Art.White);
            Ui.Box(card, new Vector2(932, 2), new Vector2(0, top - 265), stroke.A(0.55f), Art.White);

            var iconPos = new Vector2(-346, top - 138);
            if (q >= 3)
                Ui.Box(card, new Vector2(210, 210), iconPos, glow.A(q >= 4 ? 0.45f : 0.30f), Art.SoftDot);
            Slot(card, EquipQualSlot(q), 156, iconPos);
            Ui.Icon(card, e.Icon, 122, iconPos + new Vector2(0, 2));
            if (eq != null && Meta.EquipHasSpecial(eq))
                Ui.Icon(card, "ic_special_seal", 44, iconPos + new Vector2(-56, 56));

            Ui.Outlined(card, e.Name, 44, Color.white, new Vector2(-36, top - 86), new Vector2(360, 56), stroke, 2.3f, TextAnchor.MiddleLeft);
            var tierTag = Ui.Box(card, new Vector2(94, 38), new Vector2(-180, top - 146), Pal.Hex("E8861E"), Art.Pill);
            Ui.Outlined(tierTag.transform, $"{tierLv}级", 22, Color.white, new Vector2(0, 1), new Vector2(94, 38), Pal.Hex("542804"), 1.4f);
            var qTag = Ui.Box(card, new Vector2(88, 38), new Vector2(-84, top - 146), stroke.A(0.75f), Art.Pill);
            Ui.Outlined(qTag.transform, Meta.EquipQualityNames[q], 22, glow, new Vector2(0, 1), new Vector2(88, 38), Pal.Ink, 1.4f);
            var lvBar = Ui.Box(card, new Vector2(214, 38), new Vector2(76, top - 146), new Color(0, 0, 0, 0.24f), Art.Pill);
            Ui.Outlined(lvBar.transform, $"强化 +{lv}", 23, Color.white, new Vector2(0, 1), new Vector2(204, 38), stroke, 1.5f);

            if (Meta.Breaks(lv) > 0)
                Ui.Outlined(card, $"◆ {Meta.BreakText(slot, lv)}", 23, Pal.Hex("FFF2B2"), new Vector2(-16, top - 202), new Vector2(420, 34), stroke, 1.5f, TextAnchor.MiddleLeft);
            else
                Ui.Outlined(card, $"满 10 级突破：{Defs.RoleName(e.Role)}增伤 +4%", 22, new Color(1, 1, 1, 0.88f), new Vector2(-16, top - 202), new Vector2(420, 34), stroke, 1.3f, TextAnchor.MiddleLeft);

            var statBox = Ui.Box(card, new Vector2(208, 126), new Vector2(328, top - 142), new Color(0, 0, 0, 0.20f), Art.RoundedSmall);
            Ui.Label(statBox.transform, e.Stat, 24, new Color(1, 1, 1, 0.92f), new Vector2(0, 32), new Vector2(188, 32), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Outlined(statBox.transform, EquipNum(slot, lv, S.EquipQ[slot]), 48, Pal.Hex("FFF5C0"), new Vector2(0, -18), new Vector2(196, 58), stroke, 2.2f);

            var x = Ui.Icon(card, "ui/close", 74, new Vector2(436, top - 44), "close");
            Ui.Tap(x, () => DropPop(layer, "modal_equip"), null, false);

            var track = Ui.Box(card, new Vector2(884, 76), new Vector2(0, top - 320), Pal.Hex("6D675D"), Art.Pill);
            Ui.Box(card, new Vector2(876, 68), new Vector2(0, top - 320), Pal.Hex("7E786E"), Art.Pill);
            track.raycastTarget = true;
            for (int i = 0; i < 2; i++)
            {
                bool on = i == _sheetTab;
                float tx = i == 0 ? -218f : 218f;
                Image tab;
                if (on)
                {
                    tab = Ui.Skin(card, "btn_gold", new Vector2(434, 70), new Vector2(tx, top - 319), 0.72f, null, "tab" + i);
                    var tl = Ui.Label(card, i == 0 ? "兽魂镶嵌" : "装备属性", 32, Pal.Hex("542F06"), new Vector2(tx, top - 318), new Vector2(380, 56),
                        TextAnchor.MiddleCenter, Fonts.Heavy);
                    var sh = tl.gameObject.AddComponent<Shadow>();
                    sh.effectColor = new Color(1f, 0.98f, 0.88f, 0.65f);
                    sh.effectDistance = new Vector2(0f, -1.3f);
                }
                else
                {
                    tab = Ui.Box(card, new Vector2(428, 64), new Vector2(tx, top - 320), new Color(0, 0, 0, 0), Art.Pill, "tab" + i);
                    Ui.Outlined(card, i == 0 ? "兽魂镶嵌" : "装备属性", 30, Pal.Hex("F8F5EE"), new Vector2(tx, top - 319), new Vector2(380, 56), Pal.Hex("464038"), 1.6f);
                }
                tab.raycastTarget = true;
                int ti = i;
                Ui.Tap(tab, () => { _sheetTab = ti; EquipSheet(layer, slot, changed); }, null, false);
            }

            if (_sheetTab == 0) BuildTotemRows(card, slot, layer, changed, top);
            else BuildEquipAttr(card, slot, top);

            // 底部双按钮：装备详情/洗炼/天火淬炼 + 前往强化槽位
            bool showTemperHint = eq != null && Meta.CanAdTemper(S, eq);
            var detailBtn = Ui.Btn(card, showTemperHint ? "淬炼 / 洗炼" : "词条 / 洗炼", new Vector2(416, 104), new Vector2(-222, -490),
                showTemperHint ? Pal.Green : Pal.Teal, () =>
                {
                    if (eq == null) return;
                    DropPop(layer, "modal_equip");
                    MetaEquipUi.EquipDetail(layer, eq.Id, changed);
                }, 34, showTemperHint ? "ic_temper" : "ic_forge_stone");
            if (showTemperHint) Dot(detailBtn, new Vector2(186, 38));

            var forgeBtn = Ui.Btn(card, "槽位强化", new Vector2(416, 104), new Vector2(222, -490), Pal.Gold,
                () => ForgeSlot(layer, slot, changed), 36, null, Pal.Hex("542F06"));
            if (Meta.CanForge(S, slot)) Dot(forgeBtn, new Vector2(186, 38));

            root.SetAsLastSibling();
            if (!again) Tween.Pop(card, 0.2f);
        }

        static void BuildTotemRows(RectTransform card, int slot, Transform layer, Action changed, float top)
        {
            int b = slot * Meta.TotemSocketsPerSlot;
            int sockCount = Meta.TotemSocketCountForSlot(S, slot);
            float step = sockCount >= 5 ? 106f : 128f;
            float rowH = sockCount >= 5 ? 98f : 118f;
            float startY = sockCount >= 5 ? top - 420f : top - 436f;
            for (int k = 0; k < sockCount; k++)
            {
                float y = startY - k * step;
                bool open = Meta.TotemSocketOpen(S, slot, k);
                bool isExtra5 = k == 4;
                var td = open ? Meta.FindTotem(S, S.TotemEquipped[b + k]) : null;
                var row = Ui.Skin(card, "row", new Vector2(886, rowH), new Vector2(0, y), 1f,
                    isExtra5 ? Pal.Hex("FFF6DC") : open ? Color.white : Pal.Hex("E4DFD4"), "sock" + k);
                row.raycastTarget = true;
                if (!open)
                {
                    var hex = Ui.Box(row.transform, new Vector2(68, 68), new Vector2(-368, 0), Pal.Hex("C4BEB0"), Art.Hex6);
                    hex.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                    Ui.Icon(row.transform, "ic_lock", 38, new Vector2(-368, 1));
                    int need = k < Meta.TotemSocketUnlockCleared.Length ? Meta.TotemSocketUnlockCleared[k] : 20;
                    Ui.Label(row.transform, $"第 {k + 1} 兽魂槽 · 通关第 <color=#D04840>{need}</color> 关解锁", 24, Pal.Hex("7A7468"),
                        new Vector2(24, 0), new Vector2(640, 50), TextAnchor.MiddleLeft, Fonts.Bold);
                }
                else if (td != null)
                {
                    float sSz = sockCount >= 5 ? 82f : 94f;
                    Slot(row.transform, TotemSlot(td.Rarity), sSz, new Vector2(-368, 0));
                    Ui.Icon(row.transform, Meta.TotemIcon(td), sSz * 0.8f, new Vector2(-368, 2));
                    Ui.Label(row.transform, Meta.TotemEffectText(td, true), sockCount >= 5 ? 23 : 25, Pal.Hex("26303A"),
                        new Vector2(-18, 14), new Vector2(510, 48), TextAnchor.MiddleLeft, Fonts.Bold);
                    string sub = (isExtra5 ? "【多宝孔】" : "") + $"{Meta.TotemRarityNames[td.Rarity]}兽魂 · 攻击 +{Meta.TotemAtk(td)}";
                    Ui.Label(row.transform, sub, 19, QualInk(td.Rarity),
                        new Vector2(-18, -24), new Vector2(510, 28), TextAnchor.MiddleLeft, Fonts.Bold);
                    int id = td.Id;
                    Ui.Btn(row.transform, "卸下", new Vector2(138, 62), new Vector2(350, 0), Pal.Orange, () =>
                    {
                        Meta.ToggleInlayTotem(S, id);
                        Save();
                        Sfx.Play(Snd.Unlock, 0.7f);
                        EquipSheet(layer, slot, changed);
                        changed?.Invoke();
                    }, 26);
                }
                else
                {
                    var hexRim = Ui.Box(row.transform, new Vector2(66, 66), new Vector2(-368, 0), isExtra5 ? Pal.Gold : Pal.Hex("7C92A6"), Art.Hex6);
                    hexRim.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                    var hexIn = Ui.Box(row.transform, new Vector2(56, 56), new Vector2(-368, 0), Pal.Hex("243648"), Art.Hex6);
                    hexIn.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                    Ui.Outlined(row.transform, "+", 36, isExtra5 ? Pal.Gold : Pal.Hex("9CC4E4"), new Vector2(-368, 2), new Vector2(56, 56), Pal.Ink, 1.5f);
                    Ui.Label(row.transform, isExtra5 ? "【多宝孔】额外第 5 兽魂槽 · 快去镶嵌！" : "空镶嵌槽 · 可镶嵌同部位神宠徽章", 23,
                        isExtra5 ? Pal.Hex("B85804") : Pal.Hex("6E7882"), new Vector2(-18, 0), new Vector2(510, 48), TextAnchor.MiddleLeft, Fonts.Bold);
                    Ui.Btn(row.transform, "去挑选", new Vector2(146, 62), new Vector2(346, 0), Pal.Teal, () =>
                    {
                        DropPop(layer, "modal_equip");
                        Game.I.Home?.SetForgeSubTab(0);
                    }, 25);
                }
            }
        }

        static void BuildEquipAttr(RectTransform card, int slot, float top)
        {
            var e = Meta.Equips[slot];
            var eq = Meta.GetEquipped(S, slot);
            int lv = S.EquipLv[slot];
            int q = eq != null ? eq.Quality : Meta.MigrateOldEquipQ(S.EquipQ[slot]);
            var box = Ui.Box(card, new Vector2(886, 520), new Vector2(0, top - 636f), Pal.Hex("EAE4D6"), Art.RoundedSmall);
            box.raycastTarget = false;
            float y = top - 414f;
            AttrHead(card, "基础与兽魂加成", ref y);
            AttrLine(card, e.Stat, EquipNum(slot, lv, S.EquipQ[slot]), ref y, Pal.GreenDeep);
            AttrLine(card, "品阶与品质", $"{(eq != null ? Meta.EquipLevelOfTier(eq.Tier) : 10)}级 · {Meta.EquipQualityNames[q]}（×{Meta.EquipQualityMul[q]:0.00}）", ref y, EquipQualInk(q));
            int totem = 0;
            int b = slot * Meta.TotemSocketsPerSlot;
            for (int k = 0; k < Meta.TotemSocketsPerSlot; k++)
            {
                var t = Meta.FindTotem(S, S.TotemEquipped[b + k]);
                if (t != null) totem += Meta.TotemAtk(t);
            }
            AttrLine(card, "神宠徽章总攻击", "+" + totem, ref y);
            y -= 8f;
            AttrHead(card, "装备词条与阶位突破", ref y);
            if (eq != null && eq.AffixKind != null && eq.AffixKind.Length > 0)
            {
                for (int i = 0; i < eq.AffixKind.Length; i++)
                {
                    Ui.Label(card, "· " + Meta.EquipAffixText(eq.AffixKind[i], eq.AffixRank[i], slot, true), 25, Pal.Hex("303842"),
                        new Vector2(0, y), new Vector2(810, 38), TextAnchor.MiddleLeft, Fonts.Heavy);
                    y -= 42f;
                }
            }
            int brk = Meta.Breaks(lv);
            if (brk > 0)
                AttrLine(card, $"槽位突破（{brk}阶）", Meta.BreakText(slot, lv), ref y, Pal.Hex("1F68B5"));
            else
                AttrLine(card, "满10级突破预告", $"{Defs.RoleName(e.Role)}乡亲伤害 +4%", ref y, Pal.Hex("7C766A"));
        }

        static void AttrHead(RectTransform card, string title, ref float y)
        {
            var mark = Ui.Box(card, new Vector2(14, 14), new Vector2(-400, y), Pal.Hex("C8BBA4"), Art.White);
            mark.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            mark.raycastTarget = false;
            Ui.Label(card, title, 26, Pal.Hex("9A9084"), new Vector2(-20, y), new Vector2(640, 36), TextAnchor.MiddleLeft, Fonts.Heavy);
            y -= 54f;
        }

        static void AttrLine(RectTransform card, string name, string val, ref float y, Color? valColor = null)
        {
            Ui.Label(card, name, 30, Pal.Hex("3A424C"), new Vector2(-80, y), new Vector2(420, 44), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(card, val, 30, valColor ?? Pal.Hex("2C343C"), new Vector2(180, y), new Vector2(300, 44), TextAnchor.MiddleRight, Fonts.Heavy);
            y -= 50f;
        }

        /// <summary>锻造页（v9 精雕版）：汤隆炉火铁砧无缝锁定微拱石檐 + 顶栏资源胶囊 + 等距饱满石碑属性卡 + 琥珀金强化主钮 + 100%完整露出的六部位装备带 + 居中对齐双菱章底栏。</summary>
        public static void ForgeSlot(Transform layer, int slot, Action changed = null, bool wash = false, bool? fromSheet = null)
        {
            _forgeWash = wash;
            if (fromSheet.HasValue) _forgeFromSheet = fromSheet.Value;
            bool again = layer.Find("modal_forge") != null;
            if (!again && !fromSheet.HasValue) _forgeFromSheet = layer.Find("modal_equip") != null;
            DropPop(layer, "modal_equip");
            DropPop(layer, "modal_forge");

            var e = Meta.Equips[slot];
            int lv = S.EquipLv[slot], q = S.EquipQ[slot];
            var root = Ui.Rect(layer, "modal_forge");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            // 宽幅遮罩兼容略宽于 9:16 的编辑器窗口，杜绝两侧露缝
            Ui.Box(root, new Vector2(1280, 3200), Vector2.zero, Pal.Hex("18283A"), Art.White, "backdrop").raycastTarget = true;

            // 1. 五金铺炉火近景：锚定工作台顶檐恒贴合在 scene 本地 y=664 处（铁砧底座），向上微收时 y = -sceneShift > 0！
            float sceneUp = Mathf.Clamp(52f - Ui.SafeTop * 0.65f - Ui.Spare * 0.16f, -24f, 52f);
            float sheetTop = 664f - sceneUp;
            var sceneRt = Ui.Rect(root, "scene");
            sceneRt.anchorMin = sceneRt.anchorMax = new Vector2(0.5f, 1f);
            sceneRt.pivot = new Vector2(0.5f, 1f);
            sceneRt.sizeDelta = new Vector2(1080, 810f);
            sceneRt.anchoredPosition = new Vector2(0, sceneUp);
            if (sceneUp < 0f)
                Ui.Box(Ui.Top(root, 0, -sceneUp * 0.5f, new Vector2(1280, -sceneUp + 8f), "sceneTopCap"), new Vector2(1280, -sceneUp + 8f), Vector2.zero, Pal.Hex("2C1E1C"), Art.White);
            var scene = sceneRt.gameObject.AddComponent<Image>();
            scene.sprite = Art.Img("forge_scene");
            scene.raycastTarget = false;

            // 顶部紧凑资源胶囊条（避开右侧微信小游戏胶囊位，金币与材料均可点 + 查看获取途径）
            float topBarY = Ui.SafeTop + 46f;
            void ForgeCurPill(float px, string icon, string val, Action onPlus)
            {
                var cp = Ui.Top(root, px, topBarY, new Vector2(202, 50), "fcur_" + icon);
                Ui.Box(cp, new Vector2(188, 44), new Vector2(6, 0), new Color(0.05f, 0.10f, 0.16f, 0.84f), Art.Pill);
                Ui.Box(cp, new Vector2(184, 40), new Vector2(6, 0), new Color(0.75f, 0.86f, 1f, 0.14f), Art.Pill);
                Ui.Icon(cp, icon, 52, new Vector2(-80, 1));
                Ui.Outlined(cp, val, 25, Color.white, new Vector2(onPlus != null ? 0 : 12, 1), new Vector2(124, 40), Pal.Hex("0E1A28"), 1.6f);
                if (onPlus != null)
                {
                    var pRim = Ui.Box(cp, new Vector2(34, 34), new Vector2(82, 0), Pal.Hex("123E22"), Art.Circle);
                    var pFace = Ui.Box(pRim.transform, new Vector2(28, 28), Vector2.zero, Pal.Hex("42D86B"), Art.Circle);
                    Ui.Outlined(pRim.transform, "+", 24, Color.white, new Vector2(0, 1), new Vector2(34, 34), Pal.Hex("124424"), 1.2f);
                    Ui.Tap(pFace, onPlus, cp);
                }
            }
            ForgeCurPill(-388, "ic_ingot", Ui.Num(S.Ingots), null);
            ForgeCurPill(-170, "ic_coins", Ui.Num(S.Copper), () => GetPaths(layer, null));
            ForgeCurPill(48, _forgeWash ? "ic_refine" : "ic_iron",
                _forgeWash ? Ui.Num(S.RefineStones) : Ui.Num(S.Iron),
                () => Ui.Toast(_forgeWash ? "改装芯片：兽魂十连寻宝 · 幸福村集市 · 活跃宝箱" : "合金钢：主线通关 · 巡村挂机 · 劫外星补给", 210));

            // 装备悬浮于炉火正中，名称铭牌精准嵌合在青石铁砧前壁两枚金扣之间（y=580）
            var eqCur = Meta.GetEquipped(S, slot);
            int eqQ = eqCur != null ? eqCur.Quality : Meta.MigrateOldEquipQ(q);
            Color qGlow = EquipQualColor(eqQ);
            var fireGlow = Ui.Box(sceneRt, new Vector2(350, 350), Vector2.zero, new Color(1f, 0.62f, 0.18f, 0.22f), Art.SoftDot, "fireGlow");
            FromTop(fireGlow, -10f, 382f);
            var halo = Ui.Box(sceneRt, new Vector2(290, 290), Vector2.zero, qGlow.A(0.36f), Art.SoftDot, "halo");
            FromTop(halo, -10f, 378f);
            var ic = Ui.Icon(sceneRt, e.Icon, 236, Vector2.zero);
            FromTop(ic, -10f, 376f);
            Tween.Run(ic, 999f, k =>
            {
                float t = k * 999f;
                ic.rectTransform.anchoredPosition = new Vector2(-10f, -376f + 7f * Mathf.Sin(t * 2.2f));
                halo.color = qGlow.A(0.26f + 0.12f * Mathf.Sin(t * 2.2f));
            });

            var nameBg = Ui.Box(sceneRt, new Vector2(340, 48), Vector2.zero, new Color(0.08f, 0.10f, 0.14f, 0.88f), Art.Pill);
            FromTop(nameBg, -10f, 580f);
            Ui.Box(nameBg.transform, new Vector2(332, 40), Vector2.zero, qGlow.A(0.28f), Art.Pill);
            Ui.Outlined(nameBg.transform, $"{(eqCur != null ? Meta.EquipLevelOfTier(eqCur.Tier) : 10)}级 {Meta.EquipQualityNames[eqQ]}·{e.Name}", 28, eqQ == 0 ? Pal.Hex("DCFAF0") : EquipQualGlow(eqQ),
                new Vector2(0, 1), new Vector2(328, 44), Pal.Hex("101820"), 2.2f);

            // 2. 下半屏宋石工作台：底边严丝合缝停在 tabBarH=138f 顶沿，绝无任何遮挡！
            const float tabBarH = 138f;
            var sheet = Ui.Rect(root, "sheet");
            sheet.anchorMin = new Vector2(0f, 0f);
            sheet.anchorMax = new Vector2(1f, 1f);
            sheet.offsetMin = new Vector2(0f, tabBarH);
            sheet.offsetMax = new Vector2(0f, -sheetTop);
            float sheetH = Mathf.Max(1080f, Ui.Height - sheetTop - tabBarH);
            float extra = Mathf.Max(0f, sheetH - 1170f);

            var sheetFace = Ui.Box(sheet, new Vector2(1280, sheetH + 40f), new Vector2(0, -24f), Pal.Hex("F2EDE2"), Art.White, "face");
            sheetFace.raycastTarget = true;

            // 高清 4x 超采样微拱折顶石檐（拱顶微越出工作台顶沿压在铁砧深色底座上，与下方米白台面零缝合一）
            var arch = Ui.Box(sheet, new Vector2(1120, 64), Vector2.zero, Color.white, Art.Img("ui/forge_arch"), "arch");
            FromTop(arch, 0, -4f);

            // 三段黄金比例纵向分区计算（自适应 16:9 ~ 21:9，卡片内部等距排满无留白荒漠）
            float stripY = 104f + Mathf.Min(24f, extra * 0.12f);
            float actionY = stripY + 184f + Mathf.Min(34f, extra * 0.16f);
            float cardTop = 44f + Mathf.Min(28f, extra * 0.14f);
            float cardMaxH = sheetH - cardTop - (actionY + 92f);
            float cardH = Mathf.Clamp(cardMaxH, 540f, 640f);
            float cardOffsetTop = cardTop + Mathf.Max(0f, (cardMaxH - cardH) * 0.45f);

            if (!_forgeWash) BuildForgeUpgrade(sheet, cardOffsetTop, cardH, actionY, layer, slot, changed);
            else BuildForgeWash(sheet, cardOffsetTop, cardH, actionY, layer, slot, changed);

            BuildForgeStrip(sheet, stripY, layer, slot, changed);
            BuildForgeTabs(root, tabBarH, layer, slot, changed);

            root.SetAsLastSibling();
            if (!again) Tween.Pop(ic.transform, 0.22f);
        }

        static Image ForgeCostTile(Transform sheet, float x, float actionY, string icon, string text, bool ok)
        {
            var r = Ui.Rect(sheet, "fcost_" + icon);
            r.sizeDelta = new Vector2(142, 152);
            FromBottom(r, x, actionY);
            string skin = icon == "ic_refine" ? "slot_orange" : icon == "ic_coins" ? "slot_wood" : icon == "ic_iron" ? "slot_grey" : "slot_blue";
            var face = Slot(r, skin, 114, new Vector2(0, 16));
            face.raycastTarget = true;
            Ui.Icon(r, icon, 82, new Vector2(0, 18));
            if (!ok)
            {
                var plus = Ui.Box(r, new Vector2(30, 30), new Vector2(42, 58), Pal.Hex("143E22"), Art.Circle);
                Ui.Box(plus.transform, new Vector2(24, 24), Vector2.zero, Pal.Hex("42D86B"), Art.Circle);
                Ui.Outlined(plus.transform, "+", 20, Color.white, new Vector2(0, 1), new Vector2(28, 28), Pal.Hex("124424"), 1.1f);
            }
            string rich = text;
            int slash = text.IndexOf('/');
            if (!ok && slash > 0)
                rich = $"<color=#D9382E>{text.Substring(0, slash)}</color>{text.Substring(slash)}";
            var lbl = Ui.Label(r, rich, 25, Pal.Hex("4E4538"), new Vector2(0, -56), new Vector2(168, 34), TextAnchor.MiddleCenter, Fonts.Heavy);
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            return face;
        }

        static void BuildForgeUpgrade(RectTransform sheet, float cardTop, float cardH, float actionY, Transform layer, int slot, Action changed)
        {
            var e = Meta.Equips[slot];
            int lv = S.EquipLv[slot], q = S.EquipQ[slot], max = Meta.EquipMax(S);
            bool capped = lv >= max;
            var green = Pal.Hex("299826");
            var brown = Pal.Hex("4E361E");
            var ink = Pal.Hex("383129");

            var card = Ui.Rect(sheet, "statCard");
            card.sizeDelta = new Vector2(988, cardH);
            FromTop(card, 0, cardTop + cardH * 0.5f);
            var cardSkin = Ui.Skin(card, "forge_card", new Vector2(988, cardH), Vector2.zero, 1f, null, "cardBg");
            cardSkin.raycastTarget = true;

            float cTop = cardH * 0.5f;
            // 1) 顶部紧凑醒目的大字号等级跃升：+0 ▶▶ +1（左右紧贴鎏金双箭头，视觉重心稳居正中）
            float lvY = cTop - 54f;
            if (capped)
            {
                Ui.Label(card, $"+{lv}（当前上限）", 50, brown, new Vector2(0, lvY), new Vector2(560, 68), TextAnchor.MiddleCenter, Fonts.Heavy);
            }
            else
            {
                Ui.Label(card, $"+{lv}", 58, brown, new Vector2(-146, lvY), new Vector2(200, 70), TextAnchor.MiddleRight, Fonts.Heavy);
                var dArr = Ui.Icon(card, "ui/forge_darrow", 66, new Vector2(0, lvY + 1));
                Tween.Run(dArr, 999f, k => dArr.rectTransform.anchoredPosition = new Vector2(3f * Mathf.Sin(k * 999f * 4.5f), lvY + 1));
                Ui.Label(card, $"+{lv + 1}", 58, green, new Vector2(146, lvY), new Vector2(200, 70), TextAnchor.MiddleLeft, Fonts.Heavy);
            }

            // 2) 主属性对比胶囊条（左对齐属性名，右对齐数值跃升，短数字如 +0 ▶ +2 也紧贴右侧不漂移）
            float statY = cTop - 134f;
            Ui.Box(card, new Vector2(916, 68), new Vector2(0, statY), Pal.Hex("D4CCBC"), Art.Pill);
            Ui.Label(card, e.Stat, 31, ink, new Vector2(-268, statY + 1), new Vector2(296, 52), TextAnchor.MiddleLeft, Fonts.Heavy);
            if (capped)
            {
                Ui.Label(card, EquipNum(slot, lv, q), 33, green, new Vector2(296, statY + 1), new Vector2(240, 52), TextAnchor.MiddleRight, Fonts.Heavy);
            }
            else
            {
                Ui.Label(card, EquipNum(slot, lv, q), 32, ink, new Vector2(178, statY + 1), new Vector2(190, 52), TextAnchor.MiddleRight, Fonts.Heavy);
                Ui.Icon(card, "ui/forge_sarrow", 30, new Vector2(300, statY + 1));
                Ui.Label(card, EquipNum(slot, lv + 1, q), 33, green, new Vector2(396, statY + 1), new Vector2(140, 52), TextAnchor.MiddleLeft, Fonts.Heavy);
            }

            // 3) 精致阴刻石槽虚线分割条
            float divY = cTop - 190f;
            for (int d = -12; d <= 12; d++)
            {
                Ui.Box(card, new Vector2(22, 2.5f), new Vector2(d * 36f, divY), Pal.Hex("C3B9A6"), Art.White);
                Ui.Box(card, new Vector2(22, 1.5f), new Vector2(d * 36f, divY - 2f), new Color(1f, 0.99f, 0.95f, 0.55f), Art.White);
            }

            // 4) 固定完整展示 +10 / +20 / +30 / +40 四档阶位突破里程碑，纵向均匀撑满碑卡底部（零空白荒漠！）
            float availRowsH = cardH - 224f;
            float rowStep = availRowsH / 4f;
            float rowStart = cTop - 208f - rowStep * 0.5f;
            for (int idx = 0; idx < 4; idx++)
            {
                int m = (idx + 1) * 10;
                bool unlocked = lv >= m;
                float ry = rowStart - idx * rowStep;
                Ui.Box(card, new Vector2(916, 62), new Vector2(0, ry), unlocked ? Pal.Hex("EFE6CC") : Pal.Hex("D3CCBA"), Art.Pill);
                var tag = Ui.Box(card, new Vector2(134, 62), new Vector2(-391, ry), unlocked ? Pal.Hex("DFBC62") : Pal.Hex("BEB5A2"), Art.Pill);
                Ui.Label(tag.transform, unlocked ? $"突破+{m}" : $"+{m}", unlocked ? 23 : 26,
                    unlocked ? Pal.Hex("54360A") : Pal.Hex("625A4E"), new Vector2(0, 1), new Vector2(128, 50), TextAnchor.MiddleCenter, Fonts.Heavy);

                var rIcon = Ui.Icon(card, RoleArt(e.Role), 34, new Vector2(-286, ry + 1));
                if (!unlocked) rIcon.color = new Color(0.75f, 0.72f, 0.68f, 0.85f);

                Ui.Label(card, Meta.BreakText(slot, m), 28, unlocked ? Pal.Hex("2E6E24") : Pal.Hex("655D52"),
                    new Vector2(56, ry + 1), new Vector2(610, 50), TextAnchor.MiddleLeft, Fonts.Heavy);

                if (unlocked)
                    Ui.Icon(card, "ic_check", 38, new Vector2(416, ry + 1));
                else
                    Ui.Icon(card, "ic_lock", 38, new Vector2(416, ry + 2));
            }

            // 5) 对称居中的双材料槽 + 3D 琥珀鎏金【强化】主按钮（对标参考图：材料不足时红字提示、主按钮仍保持温润金色可点引路）
            if (capped)
            {
                var capBox = Ui.Box(sheet, new Vector2(880, 82), Vector2.zero, Pal.Hex("E6DFD0"), Art.Pill);
                FromBottom(capBox, 0, actionY + 6);
                Ui.Label(capBox.transform, lv >= 40 ? "装备已臻至 +40 满级化境！" : $"已达当前章节上限（+{max}），继续通关主线自动提升上限",
                    27, Pal.Hex("6E5A3E"), Vector2.zero, new Vector2(840, 64), TextAnchor.MiddleCenter, Fonts.Heavy);
                return;
            }

            int iron = Meta.IronCost(lv), copper = Meta.EquipCopper(lv);
            bool ironOk = S.Iron >= iron, copperOk = S.Copper >= copper;
            // 整组横跨 [-402 .. +402]，严格左右对称！
            var ironTile = ForgeCostTile(sheet, -334, actionY, "ic_iron", $"{Ui.Num(S.Iron)}/{Ui.Num(iron)}", ironOk);
            Ui.Tap(ironTile, () => Ui.Toast("合金钢获取：主线通关 · 巡村挂机 · 劫外星补给", 210), ironTile.transform.parent);
            var coinTile = ForgeCostTile(sheet, -172, actionY, "ic_coins", $"{Ui.Num(S.Copper)}/{Ui.Num(copper)}", copperOk);
            Ui.Tap(coinTile, () => GetPaths(layer, null), coinTile.transform.parent);

            bool can = Meta.CanForge(S, slot);
            var btn = Ui.Btn(sheet, "强化", new Vector2(452, 112), Vector2.zero, Pal.Gold, () =>
            {
                float before = Meta.TeamPower(S);
                int prevBreak = Meta.Breaks(S.EquipLv[slot]);
                if (!Meta.Forge(S, slot))
                {
                    Sfx.Play(Snd.Deny);
                    bool lackIron = S.Iron < Meta.IronCost(S.EquipLv[slot]);
                    Ui.Toast(lackIron ? "合金钢不足：主线通关、巡村挂机、劫外星补给可获取" : "金币不足", 210);
                    if (!lackIron) GetPaths(layer, null);
                    return;
                }
                bool guideForgeHint = S.GuideStage == Meta.GuideHeroUpDone || GuideCtrl.IsSoftGuiding(Meta.GF_ForgeTotem);
                Save();
                Sfx.Play(Snd.Forge, 0.9f);
                if (Meta.Breaks(S.EquipLv[slot]) > prevBreak) Sfx.Play(Snd.Unlock, 0.8f);
                ForgeSlot(layer, slot, changed, false);
                var fp = layer.Find("modal_forge/scene");
                if (fp) MetaFx.Burst(fp, new Vector2(-10, 36), 14, 240);
                MetaFx.StatUp(layer, "战力", before, Meta.TeamPower(S));
                if (guideForgeHint)
                {
                    Ui.Toast("槽位强化永久生效 · 换高阶装备100%无损继承！", 210);
                    GuideCtrl.PauseFor(0.45f);
                    Tween.Run(layer, 0.42f, _ => { }, () =>
                    {
                        if (layer) DropPop(layer, "modal_forge");
                        GuideCtrl.NotifyRefresh();
                    });
                }
                changed?.Invoke();
            }, 44, null, Pal.Hex("542F06"));
            FromBottom(btn, 176, actionY + 6);
            GuideAnchor.Bind(btn, "forge_do");
            if (can) Dot(btn, new Vector2(204, 44));
        }

        static void BuildForgeWash(RectTransform sheet, float cardTop, float cardH, float actionY, Transform layer, int slot, Action changed)
        {
            var card = Ui.Rect(sheet, "washCard");
            card.sizeDelta = new Vector2(988, cardH);
            FromTop(card, 0, cardTop + cardH * 0.5f);
            var cardSkin = Ui.Skin(card, "forge_card", new Vector2(988, cardH), Vector2.zero, 1f, null, "cardBg");
            cardSkin.raycastTarget = true;

            float cTop = cardH * 0.5f;
            Ui.Label(card, "点选已镶嵌神宠徽章 · 重铸随机强力词条", 29, Pal.Hex("5C5142"),
                new Vector2(0, cTop - 44f), new Vector2(860, 42), TextAnchor.MiddleCenter, Fonts.Heavy);

            int b = slot * Meta.TotemSocketsPerSlot;
            int pickedId = 0;
            for (int k = 0; k < Meta.TotemSocketsPerSlot; k++)
            {
                var td = Meta.FindTotem(S, S.TotemEquipped[b + k]);
                if (td == null) continue;
                if (pickedId == 0 || td.Id == _washTotem) pickedId = td.Id;
            }
            _washTotem = pickedId;

            int sockCount = Meta.TotemSocketCountForSlot(S, slot);
            float rowStep = (cardH - 96f) / sockCount;
            float rowStart = cTop - 80f - rowStep * 0.5f;
            for (int k = 0; k < sockCount; k++)
            {
                float ry = rowStart - k * rowStep;
                bool open = Meta.TotemSocketOpen(S, slot, k);
                var td = open ? Meta.FindTotem(S, S.TotemEquipped[b + k]) : null;
                bool on = td != null && td.Id == pickedId;

                float rh = Mathf.Min(102f, rowStep - 10f);
                var row = Ui.Box(card, new Vector2(916, rh), new Vector2(0, ry),
                    on ? Pal.Hex("FFF6DC") : open ? Pal.Hex("F6F2E9") : Pal.Hex("D8D0C0"), Art.RoundedSmall, "wash" + k);
                if (on) Ui.Box(row.transform, new Vector2(922, rh + 6f), Vector2.zero, Pal.Hex("E4A828"), Art.RoundedSmall).transform.SetAsFirstSibling();
                row.raycastTarget = true;

                if (!open)
                {
                    var hex = Ui.Box(row.transform, new Vector2(60, 60), new Vector2(-404, 0), Pal.Hex("C0B7A4"), Art.Hex6);
                    hex.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                    Ui.Icon(row.transform, "ic_lock", 36, new Vector2(-404, 1));
                    int need = k < Meta.TotemSocketUnlockCleared.Length ? Meta.TotemSocketUnlockCleared[k] : 20;
                    Ui.Label(row.transform, $"第 {k + 1} 兽魂孔 · 通关第 {need} 关解锁",
                        26, Pal.Hex("746C5E"), new Vector2(18, 0), new Vector2(720, 56), TextAnchor.MiddleLeft, Fonts.Heavy);
                }
                else if (td != null)
                {
                    Slot(row.transform, TotemSlot(td.Rarity), 76, new Vector2(-404, 0));
                    Ui.Icon(row.transform, Meta.TotemIcon(td), 62, new Vector2(-404, 1));
                    Ui.Label(row.transform, Meta.TotemEffectText(td, true), 27, Pal.Hex("342E26"),
                        new Vector2(18, 0), new Vector2(680, 64), TextAnchor.MiddleLeft, Fonts.Heavy);
                    if (td.Locked) Ui.Icon(row.transform, "ic_lock", 32, new Vector2(414, 0));
                    else if (on) Ui.Icon(row.transform, "ic_check", 36, new Vector2(414, 0));
                    int id = td.Id;
                    Ui.Tap(row, () => { _washTotem = id; ForgeSlot(layer, slot, changed, true); }, row.transform);
                }
                else
                {
                    var hex = Ui.Box(row.transform, new Vector2(64, 64), new Vector2(-404, 0), Pal.Hex("CFC6B2"), Art.RoundedSmall);
                    Ui.Label(hex.transform, "+", 40, Pal.Hex("786E5E"), new Vector2(0, 2), new Vector2(60, 60), TextAnchor.MiddleCenter, Fonts.Heavy);
                    Ui.Label(row.transform, $"第 {k + 1} 兽魂孔空闲 · 点击前往镶嵌徽章", 26, Pal.Hex("746A5A"),
                        new Vector2(18, 0), new Vector2(680, 56), TextAnchor.MiddleLeft, Fonts.Heavy);
                    Ui.Tap(row, () => EquipSheet(layer, slot, changed), row.transform);
                }
            }

            if (pickedId == 0)
            {
                var goEquip = Ui.Btn(sheet, "前往镶嵌徽章", new Vector2(400, 108), Vector2.zero, Pal.Teal,
                    () => EquipSheet(layer, slot, changed), 36);
                FromBottom(goEquip, 0, actionY + 6);
                return;
            }
            var cur = Meta.FindTotem(S, _washTotem);
            int cost = cur != null ? Meta.RefineStoneCost(cur.Rarity) : 1;
            bool stoneOk = cur != null && S.RefineStones >= cost;
            var stTile = ForgeCostTile(sheet, -236, actionY, "ic_refine", $"{S.RefineStones}/{cost}", stoneOk);
            Ui.Tap(stTile, () => Ui.Toast("改装芯片获取：兽魂十连寻宝 · 幸福村集市 · 活跃宝箱", 210), stTile.transform.parent);

            var washBtn = Ui.Btn(sheet, "洗炼词条", new Vector2(420, 112), Vector2.zero, Pal.Gold, () =>
            {
                if (cur == null) return;
                if (cur.Rarity < 2) { Ui.Toast("史诗及以上品质徽章才可洗炼", 200); return; }
                if (cur.Locked) { Ui.Toast("徽章上了锁，先解开再洗炼", 200); return; }
                float before = Meta.TeamPower(S);
                if (!Meta.RefineTotem(S, cur.Id, new Rng(Environment.TickCount)))
                {
                    Sfx.Play(Snd.Deny);
                    Ui.Toast("改装芯片不足：兽魂十连、集市、活跃宝箱可获得", 210);
                    return;
                }
                Save();
                Sfx.Play(Snd.Merge, 0.85f);
                ForgeSlot(layer, slot, changed, true);
                var fp = layer.Find("modal_forge/scene");
                if (fp) MetaFx.Burst(fp, new Vector2(-10, 36), 12, 210);
                float after = Meta.TeamPower(S);
                if (Mathf.Abs(after - before) >= 1f) MetaFx.StatUp(layer, "战力", before, after);
                changed?.Invoke();
            }, 42, null, Pal.Hex("542F06"));
            FromBottom(washBtn, 142, actionY + 6);
        }

        static void BuildForgeStrip(RectTransform sheet, float stripY, Transform layer, int slot, Action changed)
        {
            // 底部六部位装备切换槽托盘（离底 stripY>=104px，与底栏留足 18px+ 净空，100% 完整露出图标与 +等级！）
            var trayRim = Ui.Box(sheet, new Vector2(1036, 174), Vector2.zero, Pal.Hex("CEC5B2"), Art.RoundedSmall, "stripRim");
            FromBottom(trayRim, 0, stripY);
            var stripBg = Ui.Box(sheet, new Vector2(1030, 168), Vector2.zero, Pal.Hex("DFD8C8"), Art.RoundedSmall, "stripTray");
            FromBottom(stripBg, 0, stripY);

            int[] order = { 4, 5, 1, 0, 3, 2 };
            for (int i = 0; i < order.Length; i++)
            {
                int s = order[i];
                float x = (i - 2.5f) * 165f;
                bool on = s == slot;
                var curEq = Meta.GetEquipped(S, s);
                int qq = curEq != null ? curEq.Quality : Meta.MigrateOldEquipQ(S.EquipQ[s]);
                int tierLv = curEq != null ? Meta.EquipLevelOfTier(curEq.Tier) : 10;
                int slv = S.EquipLv[s];

                var tile = Ui.Rect(sheet, "piece" + s);
                tile.sizeDelta = new Vector2(148, 148);
                FromBottom(tile, x, stripY);

                if (on)
                    Ui.Box(tile, new Vector2(168, 168), Vector2.zero, Pal.Gold.A(0.32f), Art.SoftDot, "selGlow");

                var slotFace = Slot(tile, EquipQualSlot(qq), 140, Vector2.zero);
                slotFace.raycastTarget = true;
                Ui.Icon(tile, Meta.Equips[s].Icon, 94, new Vector2(0, 5));

                // 左上琥珀橙品阶：10级 / 20级 …
                Ui.Box(tile, new Vector2(74, 27), new Vector2(-31, 51), Pal.Hex("6E3806"), Art.RoundedSmall);
                var badge = Ui.Box(tile, new Vector2(70, 23), new Vector2(-31, 51), Pal.Hex("EA8E24"), Art.RoundedSmall);
                Ui.Outlined(badge.transform, $"{tierLv}级", 18, Color.white, new Vector2(0, 0.5f), new Vector2(70, 24), Pal.Hex("5A2E06"), 1.2f);

                // 右下高对比描边强化等级（完整落于方框右下内侧，绝不裁切！）
                Ui.Outlined(tile, $"+{slv}", 24, Color.white, new Vector2(22, -45), new Vector2(86, 30), Pal.Hex("142230"), 2.0f, TextAnchor.MiddleRight);

                if (Meta.CanForge(S, s) && !on && !_forgeWash)
                    Ui.Breathe(Ui.UpgradeMark(tile, 30, new Vector2(49, 49)));

                if (on)
                {
                    var sel = Ui.Skin(tile, "forge_sel", new Vector2(158, 158), Vector2.zero, 1f, null, "sel");
                    sel.raycastTarget = false;
                }

                int si = s;
                Ui.Tap(slotFace, () => { if (si != slot) ForgeSlot(layer, si, changed, _forgeWash); }, tile);
            }
        }

        static void BuildForgeTabs(RectTransform root, float h, Transform layer, int slot, Action changed)
        {
            // 关键修复：pivot 设为 (0.5, 0.5) 并锚在 y = h*0.5，使所有子元素坐标严格以底栏中心为原点，顶沿精准止于 y = h（138px），绝不向上越界遮挡装备槽！
            var bar = Ui.Rect(root, "forgeTabs");
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0.5f);
            bar.sizeDelta = new Vector2(1080, h);
            bar.anchoredPosition = new Vector2(0, h * 0.5f);

            float halfH = h * 0.5f;
            float extDown = Ui.SafeBottom + 44f;
            var under = Ui.Box(bar, new Vector2(1280, h + extDown), new Vector2(0, -extDown * 0.5f), Pal.Hex("234568"), Art.White, "bar");
            under.raycastTarget = true;

            // 顶沿冷铁锯齿压边（严丝合缝贴在 y = +halfH 交界线上，绝不越过 138px）
            Ui.Box(bar, new Vector2(1280, 8), new Vector2(0, halfH - 4f), Pal.Hex("3D6892"), Art.White);
            Ui.Box(bar, new Vector2(1280, 3), new Vector2(0, halfH + 0.5f), Pal.Hex("152C44"), Art.White);
            for (int i = 0; i < 24; i++)
            {
                var cog = Ui.Box(bar, new Vector2(13, 13), new Vector2((i - 11.5f) * 48f, halfH - 4f), Pal.Hex("3D6892"), Art.RoundedSmall);
                cog.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }

            // 左下 3D 圆角青蓝返回键（在 138px 底栏内垂直居中）
            var back = Ui.Icon(bar, "ui/forge_back", 128, new Vector2(-432, -2), "back");
            Ui.Tap(back, () =>
            {
                if (_forgeFromSheet) EquipSheet(layer, slot, changed);
                else DropPop(layer, "modal_forge");
            }, back.transform, true);
            GuideAnchor.Bind(back.transform, "modal_close_forge");

            // 右侧图文双菱盾页签：【强化】 / 【洗炼】（未选中态同样配深海暗铁菱盾底座，左右体量均衡顶级）
            string[] names = { "强化", "洗炼" };
            string[] icons = { "ic_hammer", "ic_refine" };
            for (int i = 0; i < 2; i++)
            {
                bool on = i == 0 ? !_forgeWash : _forgeWash;
                float x = i == 0 ? 186f : 392f;
                var tab = Ui.Rect(bar, "ft" + i);
                tab.anchoredPosition = new Vector2(x, 0);
                tab.sizeDelta = new Vector2(172, h);
                var hit = Ui.Box(tab, new Vector2(172, h), Vector2.zero, new Color(0, 0, 0, 0), Art.White);
                hit.raycastTarget = true;
                if (on)
                    Ui.Box(tab, new Vector2(154, 126), new Vector2(0, 12), Pal.Hex("5CC4FF").A(0.24f), Art.SoftDot);
                Ui.Icon(tab, on ? "ui/forge_tab_on" : "ui/forge_tab_off", on ? 114 : 102, new Vector2(0, 14));
                var ic = Ui.Icon(tab, icons[i], on ? 64 : 52, new Vector2(0, on ? 16 : 14));
                if (!on) ic.color = new Color(0.76f, 0.86f, 0.96f, 0.88f);
                Ui.Outlined(tab, names[i], on ? 28 : 26, on ? Pal.Hex("FFE88E") : Pal.Hex("C2D6EA"),
                    new Vector2(0, -44), new Vector2(156, 36), Pal.Hex("102236"), on ? 2.0f : 1.6f);
                bool wash = i == 1;
                Ui.Tap(hit, () => { if (wash != _forgeWash) ForgeSlot(layer, slot, changed, wash); }, tab, true);
            }
        }

        // ---------------- 村长天赋 ----------------

        static string TalentIcon(int i)
        {
            if (i % 10 == 0) return "ic_crown";
            var k = Meta.TalentKind(i);
            return k == Meta.TalentStat.CritDmg ? "ic_rage" : k == Meta.TalentStat.Crit ? "ic_sword" : k == Meta.TalentStat.Wall ? "ic_wall" : k == Meta.TalentStat.Coins ? "ic_silver" : "ic_fast";
        }

        /// <summary>参考视频：竖向一串六边形节点，点亮的部分像水位一样往上涨；点下一个节点直接激活，每个节点加攻击力和一项副属性，上限跟主线通关走。</summary>
        public static void TalentTree(Transform layer, Action changed = null, int riseFrom = -1)
        {
            float ph = Mathf.Min(1640, Ui.Height - Ui.SafeTop - 260);
            var m = Modal(layer, "talent", "村长天赋", new Vector2(1000, ph), out var p, Pal.Hex("3A6A8A"));
            int have = S.Talent, cap = Meta.TalentCap(S);
            Meta.TalentSum(have, out var atk, out var crit, out var cd, out var wall, out var coins, out var spd);
            float top = ph * 0.5f;
            Ui.Skin(p, "dark", new Vector2(920, 190), new Vector2(0, top - 150), 1f);
            Ui.Outlined(p, $"已点亮 {have}/{Meta.TalentMax}", 40, Pal.Hex("FFE08A"), new Vector2(0, top - 96), new Vector2(800, 56), Pal.Ink, 2.5f);
            Ui.Label(p, $"攻击力 {HeroText.O("+" + atk.ToString("0"))}   暴击率 {HeroText.O("+" + (crit * 100).ToString("0.#") + "%")}   暴击伤害 {HeroText.O("+" + (cd * 100).ToString("0") + "%")}\n防线生命 {HeroText.O("+" + (wall * 100).ToString("0.#") + "%")}   攻速 {HeroText.O("+" + (spd * 100).ToString("0.#") + "%")}   开局金币 {HeroText.O("+" + coins.ToString("0"))}",
                28, Pal.Cream, new Vector2(0, top - 176), new Vector2(880, 100), TextAnchor.MiddleCenter, Fonts.Heavy);

            float viewH = ph - 470;
            var view = Ui.Rect(p, "view");
            view.sizeDelta = new Vector2(920, viewH);
            view.anchoredPosition = new Vector2(0, top - 250 - viewH * 0.5f);
            view.gameObject.AddComponent<RectMask2D>();
            Ui.Box(view, new Vector2(920, viewH), Vector2.zero, Pal.Hex("182C40"), Art.Rounded, "deep");
            var content = Ui.Rect(view, "content");
            const float step = 150;
            int show = Math.Min(Meta.TalentMax, Math.Max(cap, have) + 4);
            float H = show * step + 120;
            content.sizeDelta = new Vector2(920, H);
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            var top0 = Ui.Rect(content, "top");
            top0.anchorMin = top0.anchorMax = new Vector2(0.5f, 1f);
            top0.sizeDelta = Vector2.zero;
            float NodeY(int i) => -(70 + (show - i) * step);

            // 水位：从底部涨到当前点亮的节点
            var water = Ui.Box(top0, new Vector2(920, 10), Vector2.zero, Pal.Hex("2684B0"), Art.White, "water");
            water.rectTransform.pivot = new Vector2(0.5f, 0f);
            water.rectTransform.anchoredPosition = new Vector2(0, -H);
            var surf = Ui.Box(top0, new Vector2(920, 10), Vector2.zero, Pal.Hex("B8F2FF").A(0.85f), Art.White, "surface");
            float Level(int n) => n <= 0 ? 0 : H + NodeY(n) + step * 0.5f;
            void SetWater(float h)
            {
                water.rectTransform.sizeDelta = new Vector2(920, h);
                surf.rectTransform.anchoredPosition = new Vector2(0, -H + h);
            }
            SetWater(Level(riseFrom >= 0 ? riseFrom : have));
            if (riseFrom >= 0 && riseFrom != have)
            {
                float wFrom = Level(riseFrom), wTo = Level(have);
                Tween.Run(water, 0.6f, k => SetWater(Mathf.Lerp(wFrom, wTo, Tween.OutCubic(k))), null, 0.1f);
            }
            for (int i = 0; i < 6; i++)
            {
                var bub = Ui.Box(water.transform, Vector2.one * (10 + i * 3), Vector2.zero, Color.white.A(0.25f), Art.Circle, "bubble");
                bub.rectTransform.anchorMin = bub.rectTransform.anchorMax = new Vector2(0.1f + i * 0.16f, 0);
                float off = i * 0.37f;
                Tween.Run(bub, 999f, k =>
                {
                    float t = (k * 999f * 0.25f + off) % 1f;
                    bub.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t * 12 + off * 9) * 12, t * Mathf.Max(0, water.rectTransform.sizeDelta.y - 10));
                    bub.color = Color.white.A(0.3f * (1 - t));
                });
            }

            const float cx = -230;
            for (int i = 1; i <= show; i++)
            {
                float y = NodeY(i);
                bool on = i <= have, next = i == have + 1 && i <= cap, locked = i > cap;
                if (i < show)
                {
                    var line = Ui.Box(top0, new Vector2(16, step), new Vector2(cx, y + step * 0.5f), i < have ? Pal.Hex("68F0A0") : Pal.Hex("38526C"), Art.White, "line");
                    line.transform.SetSiblingIndex(2);
                }
                bool big = i % 10 == 0;
                if (next)
                {
                    var glow = Ui.Box(top0, Vector2.one * 220, new Vector2(cx, y), Pal.Gold.A(0.55f), Art.SoftDot, "glow");
                    Tween.Run(glow, 999f, k => glow.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(k * 999f * 4f)));
                }
                var hx = MetaFx.Hex(top0, TalentIcon(i), big ? 130 : 104, new Vector2(cx, y), locked, big ? 4 : 2);
                if (!on && !locked)
                {
                    hx.Find("frame").GetComponent<Image>().color = next ? Color.white : new Color(0.68f, 0.76f, 0.84f);
                    hx.Find("window/icon").GetComponent<Image>().color = next ? Color.white : new Color(0.72f, 0.78f, 0.85f);
                }
                if (next)
                {
                    Ui.Breathe(Ui.UpgradeMark(hx, 52, new Vector2(56, 52)), 5f);
                }
                var col = on ? Pal.Champagne : next ? Color.white : locked ? Pal.Hex("8CA2B8") : Pal.Hex("C8DAE8");
                Ui.Outlined(top0, $"{i}. {Meta.TalentText(i)}", big ? 30 : 27, col, new Vector2(cx + 100 + 280, y + (next ? 18 : 0)), new Vector2(560, 50), Pal.Ink, 1.5f, TextAnchor.MiddleLeft);
                if (next) Ui.Outlined(top0, $"点击激活 · 金币 {Ui.Num(Meta.TalentCost(i))}", 24, S.Copper >= Meta.TalentCost(i) ? Pal.Hex("8CFFAA") : Pal.Hex("FF8A7A"),
                    new Vector2(cx + 100 + 280, y - 22), new Vector2(560, 36), Pal.Ink, 1.5f, TextAnchor.MiddleLeft);
                int idx = i;
                var hit = Ui.Box(hx, new Vector2(130, 150), Vector2.zero, new Color(0, 0, 0, 0.001f), Art.White, "hit");
                Ui.Tap(hit, () =>
                {
                    if (idx == S.Talent + 1) Learn(layer, changed);
                    else if (idx <= S.Talent) Ui.Hint(hx, "已点亮", Meta.TalentText(idx));
                    else if (idx > Meta.TalentCap(S)) Ui.Hint(hx, "尚未解锁", "继续通关主线解锁（每关 +3）");
                    else Ui.Hint(hx, "还不能点", "先点亮下面的天赋");
                }, hx);
            }
            float total = content.sizeDelta.y;
            float focus = -NodeY(Math.Max(1, have + 1));
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(focus - viewH * 0.6f, 0, Mathf.Max(0, total - viewH)));
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            Ui.Fill(view, new Color(0, 0, 0, 0.001f), true, "hit").transform.SetAsFirstSibling();

            float by = -top + 110;
            if (have >= Meta.TalentMax)
            {
                Ui.Outlined(p, "天赋已全部点亮", 44, Pal.Champagne, new Vector2(0, by), new Vector2(600, 60), Pal.Ink, 3f);
                return;
            }
            if (have >= cap)
            {
                Ui.Label(p, "继续通关主线解锁更多天赋（每关 +3）", 32, Pal.Ink, new Vector2(0, by), new Vector2(880, 50), TextAnchor.MiddleCenter, Fonts.Heavy);
                return;
            }
            int cost = Meta.TalentCost(have + 1);
            Ui.Icon(p, "ic_coins", 64, new Vector2(-330, by));
            Ui.Outlined(p, $"{Ui.Num(S.Copper)}/{Ui.Num(cost)}", 34, S.Copper >= cost ? Color.white : Pal.Hex("FF8070"), new Vector2(-160, by), new Vector2(300, 50), Pal.Ink, 2f);
            bool can = Meta.CanTalent(S);
            Ui.Btn(p, "激活", new Vector2(300, 120), new Vector2(240, by), can ? Pal.Green : Pal.Slate, () => Learn(layer, changed), 46);
        }

        static void Learn(Transform layer, Action changed)
        {
            int before = S.Talent;
            if (!Meta.LearnTalent(S))
            {
                Sfx.Play(Snd.Deny);
                if (S.Talent >= Meta.TalentCap(S)) Ui.Toast("继续通关主线解锁更多天赋", 200);
                else { Ui.Toast("金币不足", 200); GetPaths(layer, null); }
                return;
            }
            Save();
            TalentTree(layer, changed, before);
            MetaFx.TalentUp(layer, TalentIcon(S.Talent), Meta.TalentText(S.Talent));
            changed?.Invoke();
        }
    }
}
