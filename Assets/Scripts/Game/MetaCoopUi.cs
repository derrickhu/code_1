using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    public static partial class MetaUi
    {
        /// <summary>v1.2.0 Sprint B1：异步「邻村驰援 · 借邻村一战」轻社交合作守城大厅（0 秒开战、支持倍速与暂停、离线侠义分红）。</summary>
        public static void CoopHub(Transform layer)
        {
            int today = Profile.Today;
            Meta.RollDay(S, today);
            var m = Modal(layer, "coop", "邻村驰援 · 借邻村一战", new Vector2(960f, 1460f), out var p, Pal.Gold, 16f);

            int triesLeft = Meta.CoopTriesLeft(S);
            int triesMax = Meta.CoopTriesMax + S.AdCoopTries;
            bool canAdTry = Meta.CanAddAdCoopTry(S);
            bool canDiv = Meta.CanClaimChivalryDividend(S, today);
            int borrowed = Meta.ChivalryBorrowCount(S, today);

            // 1. 顶部玄墨鎏金总览匾：玩法简介 + 剩余次数铭牌 + 微信摇人助战按钮
            var head = Ui.Skin(p, "gacha_dock_gold", new Vector2(886f, 168f), new Vector2(0f, 542f), 0.78f, null, "coopHead");
            head.raycastTarget = false;
            Ui.Icon(head.transform, "ic_flag", 84f, new Vector2(-376f, 6f));
            Ui.Outlined(head.transform, "0 秒异步联防 · 借双核王牌直守右翼", 29, Pal.Hex("FFE99C"),
                new Vector2(-46f, 44f), new Vector2(548f, 42f), Pal.Hex("241206"), 2.0f, TextAnchor.MiddleLeft);
            var subHead = Ui.Label(head.transform, "免等组队 · 支持倍速暂停 · 稳掉装备箱与改装芯片", 20, Pal.Hex("CFE4F8"),
                new Vector2(-46f, 4f), new Vector2(548f, 30f), TextAnchor.MiddleLeft, Fonts.Heavy);
            Fit(subHead, 17);

            var tryPill = Ui.Pill(head.transform, new Vector2(220f, 38f), new Vector2(-210f, -44f),
                triesLeft > 0 ? Ui.PillStyle.Jade : Ui.PillStyle.Crimson, "tryPill");
            Ui.Outlined(tryPill.transform, $"今日次数：{triesLeft}/{triesMax}", 20, Color.white,
                Vector2.zero, new Vector2(196f, 32f), Pal.Ink, 1.5f);

            var clearPill = Ui.Pill(head.transform, new Vector2(210f, 38f), new Vector2(26f, -44f),
                Ui.PillStyle.Obsidian, "clearPill");
            Ui.Outlined(clearPill.transform, $"累计联防：{S.CoopClears} 场", 20, Pal.Hex("FFE48A"),
                Vector2.zero, new Vector2(186f, 32f), Pal.Ink, 1.5f);

            // 微信病毒摇人助战钮
            Ui.Btn(head.transform, "摇人助战", new Vector2(196f, 76f), new Vector2(326f, -6f), Pal.Teal, () =>
            {
                string shareTitle = "波波大帝打上山了！借兄弟的满级武教练顶 2 分钟，邻村驰援赢装备箱！";
                WxProfile.SharePromo("coop_call", shareTitle, Meta.ShareBragCreativeId, false, ok =>
                {
                    if (!ok) { Ui.Toast(DouyinBridge.IsDouyin ? "转发给抖音好友即可呼叫老乡助战！" : "转发给微信好友即可呼叫老乡助战！", 200f); return; }
                    Ui.Toast("已发出守村帖，快挑选一位兄台王牌立即开战！", 210f);
                });
            }, 28);

            // 2. 离线「侠义分红」暖金横卡
            var divCard = Ui.Skin(p, "quest_tray", new Vector2(886f, 152f), new Vector2(0f, 362f), 1f, null, "divCard");
            divCard.raycastTarget = false;
            var divTag = Ui.Pill(divCard.transform, new Vector2(168f, 38f), new Vector2(-334f, 38f),
                canDiv ? Ui.PillStyle.Gold : Ui.PillStyle.Obsidian, "divTag");
            Ui.Outlined(divTag.transform, "每日侠义分红", 20, Color.white, Vector2.zero, new Vector2(150f, 32f), Pal.Hex("4A2406"), 1.5f);

            Ui.Label(divCard.transform, canDiv
                    ? $"昨夜有 <color=#C8481C>{borrowed} 位乡亲</color> 借用你的主力阵容守寨成功！"
                    : $"今日侠义分红已领（昨夜被借用 {borrowed} 次，明日零点刷新）",
                25, WarmTitle, new Vector2(-118f, -12f), new Vector2(600f, 44f), TextAnchor.MiddleLeft, Fonts.Heavy);
            var divRw = Meta.ChivalryDividendReward(S, today);
            Ui.Label(divCard.transform, $"分红：大喇叭券 ×{divRw[0].N}  ·  星钻 ×{divRw[1].N}  ·  改装芯片 ×{divRw[2].N}",
                22, Pal.Hex("7C5A2C"), new Vector2(-118f, -48f), new Vector2(600f, 32f), TextAnchor.MiddleLeft, Fonts.Bold);

            var divBtn = Ui.Btn(divCard.transform, canDiv ? "领取分红" : "今日已领", new Vector2(210f, 84f), new Vector2(314f, -4f),
                canDiv ? Claim : Pal.Slate, () =>
                {
                    if (!canDiv) { Ui.Toast("今日侠义分红已领取，明日再来！", 200f); return; }
                    var got = Meta.ClaimChivalryDividend(S, today);
                    if (got == null) return;
                    Save();
                    Sfx.Play(Snd.Jackpot, 0.72f);
                    CoopHub(layer);
                    ShowRewards(layer, "侠义分红", new List<Item>(got));
                }, 30, null, canDiv ? Pal.Hex("542F06") : (Color?)null);
            if (canDiv) Dot(divBtn, new Vector2(92f, 34f));

            // 3. 邻村老乡王牌快照列表（5 位高战力老乡，点击「借兄出战」0 秒入战）
            bool canLeap = Meta.CanWaveLeapCoop(S);
            bool leapOn = canLeap && PlayerPrefs.GetInt("wave_leap_coop", 1) != 0;
            var secTag = Ui.Pill(p, new Vector2(216f, 40f), new Vector2(-335f, 250f), Ui.PillStyle.Azure, "allySec");
            var secTxt = Ui.Outlined(secTag.transform, "今日在线老乡", 21, Color.white, Vector2.zero, new Vector2(188f, 34f), Pal.Ink, 1.5f);
            Fit(secTxt, 18);

            if (canLeap)
            {
                var leapPill = Ui.Pill(p, new Vector2(270f, 40f), new Vector2(-74f, 250f),
                    leapOn ? Ui.PillStyle.Jade : Ui.PillStyle.Obsidian, "coopLeap");
                var leapTxt = Ui.Outlined(leapPill.transform, leapOn ? "极速跃迁3波 · 开" : "极速跃迁3波 · 关", 19,
                    leapOn ? Color.white : Pal.Hex("C8D6E4"), Vector2.zero, new Vector2(246f, 34f), Pal.Ink, 1.4f);
                Fit(leapTxt, 16);
                Ui.Tap(leapPill, () =>
                {
                    PlayerPrefs.SetInt("wave_leap_coop", leapOn ? 0 : 1);
                    PlayerPrefs.Save();
                    Sfx.Play(Snd.Tap, 0.72f);
                    Ui.Toast(leapOn ? "已关闭极速跃迁：将从第 1 波正常开打" : "已开启极速跃迁：开局直冲第 3 波并附带起步金币！", 200f);
                    CoopHub(layer);
                }, leapPill.transform);
                var dropTxt = Ui.Label(p, "必掉：装备箱·改装芯片·破译扳手", 20, Pal.Hex("8A5418"),
                    new Vector2(256f, 250f), new Vector2(360f, 34f), TextAnchor.MiddleRight, Fonts.Heavy);
                Fit(dropTxt, 17);
            }
            else
            {
                var dropTxt = Ui.Label(p, "通关必掉：装备箱×1 · 改装芯片×2 · 破译扳手×1", 21, Pal.Hex("8A5418"),
                    new Vector2(138f, 250f), new Vector2(610f, 34f), TextAnchor.MiddleRight, Fonts.Heavy);
                Fit(dropTxt, 18);
            }

            var allies = Meta.CoopAllies(S, today);
            const float rowH = 166f;
            float listTop = 216f, listBot = -548f;
            var content = ScrollList(p, 886f, listTop, listBot, allies.Count * rowH + 18f, 0f, false);
            for (int i = 0; i < allies.Count; i++)
            {
                var ally = allies[i];
                var row = TopChild(content, "ally_" + i, -88f - i * rowH, new Vector2(868f, 152f));
                Ui.Skin(row, "row", new Vector2(868f, 152f), Vector2.zero, 1f, null, "bg").raycastTarget = false;

                // 两位 2★ 助阵王牌头像
                DrawCoopAceAvatar(row, ally.Ace1, new Vector2(-366f, 0f));
                DrawCoopAceAvatar(row, ally.Ace2, new Vector2(-254f, 0f));

                // 兄台名号 + 战力铭牌 + 流派胶囊（严格留空右钮 224..412，零碰撞零折行）
                var nameTxt = Ui.Label(row, ally.Name, 29, WarmTitle, new Vector2(18f, 42f), new Vector2(364f, 38f), TextAnchor.MiddleLeft, Fonts.Heavy);
                Fit(nameTxt, 23);
                var titlePill = Ui.Pill(row, new Vector2(280f, 34f), new Vector2(-24f, -1f), Ui.PillStyle.Ivory, "tPill");
                var tpTxt = Ui.Label(titlePill.transform, ally.Title, 19, Pal.Hex("5A4224"), Vector2.zero, new Vector2(246f, 30f), TextAnchor.MiddleCenter, Fonts.Heavy);
                Fit(tpTxt, 16);
                var pwPill = Ui.Pill(row, new Vector2(154f, 34f), new Vector2(-87f, -44f), Ui.PillStyle.Obsidian, "pwPill");
                Ui.Icon(pwPill.transform, "ic_sword", 22f, new Vector2(-50f, 0f));
                Ui.Outlined(pwPill.transform, Ui.Num(ally.Power), 20, Pal.Hex("FFE268"), new Vector2(14f, 0.5f), new Vector2(104f, 30f), Pal.Ink, 1.4f);

                var d1 = Defs.Hero(ally.Ace1);
                var d2 = Defs.Hero(ally.Ace2);
                var aceTxt = Ui.Label(row, $"助阵：2★{d1.Name}+2★{d2.Name}", 19, Pal.Hex("24784A"),
                    new Vector2(106f, -44f), new Vector2(216f, 30f), TextAnchor.MiddleLeft, Fonts.Heavy);
                Fit(aceTxt, 16);

                var capAlly = ally;
                string ctaLabel = triesLeft > 0 ? "借兄出战" : canAdTry ? "加次出战" : "今日已满";
                Color ctaCol = triesLeft > 0 ? Pal.Gold : canAdTry ? Pal.Green : Pal.Slate;
                Ui.Btn(row, ctaLabel, new Vector2(188f, 84f), new Vector2(318f, 0f), ctaCol, () =>
                {
                    if (Meta.CoopTriesLeft(S) > 0)
                    {
                        Close(m);
                        Game.I.StartCoop(capAlly, leapOn);
                        return;
                    }
                    if (Meta.CanAddAdCoopTry(S))
                    {
                        Ads.Show("coop_extra_try", () =>
                        {
                            if (Meta.AddAdCoopTry(S))
                            {
                                Save();
                                if (m) Close(m);
                                Game.I.StartCoop(capAlly, leapOn);
                            }
                        });
                        return;
                    }
                    Ui.Toast("今日邻村驰援次数已全部用完，明日零点重置！", 200f);
                }, 28, triesLeft <= 0 && canAdTry ? "ic_ad" : null, triesLeft > 0 ? Pal.Hex("542F06") : (Color?)null);
            }

            // 4. 底部说明
            Ui.Label(p, "提示：好友助阵乡亲可与你召唤的同星同名乡亲直接合成升星，冲刺 4★ 满星觉醒！", 22, WarmSub,
                new Vector2(0f, -618f), new Vector2(860f, 38f), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        static void DrawCoopAceAvatar(Transform parent, HeroId h, Vector2 pos)
        {
            var d = Defs.Hero(h);
            var cell = Ui.Rect(parent, "ace_" + h);
            cell.anchoredPosition = pos;
            cell.sizeDelta = new Vector2(108f, 118f);
            Slot(cell, RaritySlot(d.Rarity), 104f, new Vector2(0f, 4f));
            Ui.Icon(cell, d.Art, 86f, new Vector2(0f, 6f));
            var stPill = Ui.Pill(cell, new Vector2(86f, 26f), new Vector2(0f, -44f), Ui.PillStyle.Gold, "st");
            Ui.Outlined(stPill.transform, "★★", 16, Pal.Hex("FFFBE0"), Vector2.zero, new Vector2(72f, 24f), Pal.Hex("542B04"), 1.3f);
        }
    }
}
