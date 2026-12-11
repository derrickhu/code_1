using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// v1.5.0「星际反攻篇 · 百关破界」专属 UI：
    /// 1) 村口无尽守卫 · 每周重置周榜枢纽（本周天时词条、倒计时、5/10/15/20/30 波周里程碑领奖、出战/看广告加次、直达全服周榜）；
    /// 2) 破百飞升大捷卷轴（通关第 100 关后首次回村口一次性弹出的第二卷开启仪式）。
    /// </summary>
    public static partial class MetaUi
    {
        /// <summary>村口无尽守卫 · 每周重置挑战大厅。</summary>
        public static void EndlessHub(Transform layer, Action changed = null)
        {
            Meta.EnsureEndlessWeek(S, Profile.TodayCst);
            int wk = Meta.EndlessWeekOf(Profile.TodayCst);
            int daysLeft = Meta.EndlessDaysLeftInWeek(Profile.TodayCst);
            var af = Defs.EndlessAffixOf(wk);

            float ph = Mathf.Min(1560f, Ui.Height - Ui.SafeTop - 190f);
            var m = Modal(layer, "endlessHub", "村口无尽守卫 · 周榜", new Vector2(980f, ph), out var p, Pal.Hex("8E3B18"));
            float top = ph * 0.5f;

            // 1. 顶部本周天时主题卡
            Ui.Skin(p, "dark", new Vector2(900f, 224f), new Vector2(0f, top - 160f), 1f);
            Badge(p, $"本周天时 · {af.Name}", Pal.Hex("B85814"), new Vector2(268f, 40f), new Vector2(-286f, top - 96f), 20);
            Badge(p, $"周一重置 · 剩 {daysLeft} 天", Pal.Hex("2B5E86"), new Vector2(228f, 40f), new Vector2(306f, top - 96f), 19);

            OneLine(Ui.Label(p, af.Desc, 23, Pal.Hex("FFF4D2"),
                new Vector2(0f, top - 144f), new Vector2(844f, 36f), TextAnchor.MiddleCenter, Fonts.Heavy));
            OneLine(Ui.Label(p, af.Hint, 19, Pal.Hex("B6D8F2"),
                new Vector2(0f, top - 180f), new Vector2(844f, 32f), TextAnchor.MiddleCenter, Fonts.Bold));

            string bestTxt = S.EndlessBestWave > 0
                ? $"本周最佳：守住 <color=#FFE074>第 {S.EndlessBestWave} 波</color>（击退 {S.EndlessBestKills}）   ·   历史纪录：第 {Math.Max(S.EndlessAllTimeWave, S.EndlessBestWave)} 波"
                : $"本周尚未出战 · 全服统一难度公平冲榜（历史最高：第 {S.EndlessAllTimeWave} 波）";
            OneLine(Ui.Label(p, bestTxt, 21, Pal.Hex("E8F4FF"),
                new Vector2(0f, top - 224f), new Vector2(844f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy));

            // 2. 中部本周波次里程碑奖励（5 / 10 / 15 / 20 / 30 波，每周一重置可再领）
            float secY = top - 304f;
            Ui.Label(p, "本周波次犒赏（每周一刷新）", 27, WarmTitle, new Vector2(-180f, secY), new Vector2(520f, 38f), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(p, $"当前最高 {S.EndlessBestWave}/30 波", 24, Pal.Champagne, new Vector2(284f, secY), new Vector2(280f, 38f), TextAnchor.MiddleRight, Fonts.Heavy);

            const float rowH = 132f;
            const float rowStep = 144f;
            float listTop = secY - 30f;
            float listBot = -top + 178f;
            int cnt = Meta.EndlessMilestoneWaves.Length;
            float contentH = Mathf.Max(listTop - listBot, cnt * rowStep + 20f);
            var content = ScrollList(p, 900f, listTop, listBot, contentH, 0f, true);

            for (int i = 0; i < cnt; i++)
            {
                int needW = Meta.EndlessMilestoneWaves[i];
                bool got = Meta.EndlessMilestoneGot(S, i);
                bool can = Meta.CanClaimEndlessMilestone(S, i);
                var r = TopChild(content, "em" + i, -74f - i * rowStep, new Vector2(868f, rowH));
                Ui.Skin(r, got ? "row_done" : can ? "row_claim" : "row", new Vector2(868f, rowH), Vector2.zero, 0.72f);

                Badge(r, $"第 {needW} 波", got ? Pal.Slate : can ? Pal.Hex("C87A14") : Pal.Hex("3B6084"),
                    new Vector2(126f, 44f), new Vector2(-346f, 0f), 22);

                var items = Meta.EndlessMilestoneReward(i);
                for (int k = 0; k < items.Length && k < 4; k++)
                    ItemTile(r, items[k], new Vector2(-210f + k * 114f, 6f), 94f);

                int idx = i;
                if (got)
                {
                    Check(r, new Vector2(276f, 0f), 30f);
                    Ui.Label(r, "已领取", 23, WarmSub, new Vector2(362f, 0f), new Vector2(118f, 38f), TextAnchor.MiddleLeft, Fonts.Heavy);
                }
                else if (can)
                {
                    var cb = Ui.Btn(r, "领取", new Vector2(174f, 76f), new Vector2(328f, 0f), Pal.Gold, () =>
                    {
                        var rew = Meta.ClaimEndlessMilestone(S, idx);
                        if (rew.Count == 0) return;
                        Save();
                        Sfx.Play(Snd.Jackpot, 0.75f);
                        EndlessHub(layer, changed);
                        ShowRewards(layer, $"无尽守卫 · 第 {needW} 波周犒赏", rew);
                        changed?.Invoke();
                    }, 28, null, Pal.Hex("542F06"));
                    Dot(cb, new Vector2(76f, 28f));
                }
                else
                {
                    Ui.Label(r, $"{Math.Min(S.EndlessBestWave, needW)}/{needW} 波", 22, WarmSub,
                        new Vector2(328f, 0f), new Vector2(168f, 38f), TextAnchor.MiddleCenter, Fonts.Heavy);
                }
            }

            // 3. 底部双按钮区：左「查看无尽周榜」+ 右「出战守村 / 看视频加次」
            float botY = -top + 94f;
            Ui.Btn(p, "无尽周榜", new Vector2(280f, 94f), new Vector2(-286f, botY), Pal.Azure, () =>
            {
                Close(m);
                RankUi.Open(layer, RankService.BoardEndless, changed);
            }, 32);

            int left = Meta.EndlessTriesLeft(S);
            bool canAd = Meta.CanAdEndlessTry(S);
            string ctaTxt = left > 0 ? $"出战守村 ({left}/{Meta.EndlessFreeTriesMax + S.AdEndlessTries})" : canAd ? "看视频 +1 次" : "今日已满";
            Color ctaCol = left > 0 ? Pal.Gold : canAd ? Pal.Green : Pal.Slate;
            Ui.Btn(p, ctaTxt, new Vector2(548f, 94f), new Vector2(156f, botY), ctaCol, () =>
            {
                if (Meta.EndlessTriesLeft(S) > 0)
                {
                    Close(m);
                    Game.I.StartEndless();
                    return;
                }
                if (Meta.CanAdEndlessTry(S))
                {
                    Ads.Show("endless_extra", () =>
                    {
                        if (Meta.AddAdEndlessTry(S))
                        {
                            Save();
                            if (m) Close(m);
                            Game.I.StartEndless();
                        }
                    });
                    return;
                }
                Ui.Toast("今日无尽守卫次数已全部用完，明日零点刷新！", 200f);
            }, 34, left <= 0 && canAd ? "ic_ad" : null, left > 0 ? Pal.Hex("542F06") : (Color?)null);
        }

        /// <summary>破百飞升大捷卷轴：通关第 100 关后首次回村口弹出的第二卷开启仪式。</summary>
        public static void ShowCenturionBanner(Transform layer, Action onDone = null)
        {
            Meta.MarkCenturionBannerShown(S);
            Save();

            var m = Modal(layer, "centurionBanner", "破百飞升 · 星际反攻篇开启", new Vector2(940f, 1180f), out var p, Pal.Hex("8A2E14"));
            Ui.Skin(p, "dark", new Vector2(860f, 226f), new Vector2(0f, 386f), 1f);
            Ui.Box(p, new Vector2(210f, 210f), new Vector2(-300f, 386f), Pal.Gold.A(0.32f), Art.SoftDot);
            Ui.Icon(p, "lord_marshal", 192f, new Vector2(-300f, 384f));

            Ui.Outlined(p, "击溃母舰 · 晋升银河守村王！", 31, Pal.Champagne,
                new Vector2(88f, 446f), new Vector2(540f, 44f), Pal.Ink, 2.0f, TextAnchor.MiddleLeft);
            var sub = Ui.Label(p, "主线第 11~20 章「星际反攻篇（101~200关）」正式启幕！全新策略天时词条与终局质变目标已全部就绪：", 21, Pal.Hex("EAF3FC"),
                new Vector2(88f, 366f), new Vector2(540f, 100f), TextAnchor.MiddleLeft, Fonts.Bold);
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;

            (string Tag, string Title, string Desc, string Icon, Color Col)[] perks =
            {
                ("策略天时", "第 11~20 章 · 十重战场天时词条", "每章独有元素增伤/冷却/压迫词条，活用 6 套配装换阵破局", "ic_flag", Pal.Hex("2E7EC4")),
                ("终局神装", "T11+「星核神铸」2/4/6 件共鸣", "101 关起掉落高阶神铸神兵，穿齐解锁元素反应+20%与4★回墙", "ic_temper", Pal.Hex("C87A14")),
                ("破百幻化", "120 关「星际大村长」· 150 关「星核太阿杖」", "通关免费领终局至尊皮肤与星核神杖，永久叠攻血+双联大招", "wp_tai_e", Pal.Hex("B8323A")),
                ("机制质变", "乡亲 Lv.35/45 突破 + 无尽守卫周榜", "35级反应暴伤+25%、45级4★大招余震；每周重置全服冲波榜", "ic_crown", Pal.Hex("7C42C8")),
            };

            for (int i = 0; i < perks.Length; i++)
            {
                var pk = perks[i];
                float y = 178f - i * 158f;
                var row = Ui.Rect(p, "cb_" + i);
                row.anchoredPosition = new Vector2(0f, y);
                row.sizeDelta = new Vector2(860f, 140f);
                Ui.Skin(row, "row", new Vector2(860f, 140f), Vector2.zero, 0.72f);
                Slot(row, i == 2 ? "slot_red" : "slot_orange", 104f, new Vector2(-356f, 0f));
                Ui.Icon(row, pk.Icon, 80f, new Vector2(-356f, 0f));
                Badge(row, pk.Tag, pk.Col, new Vector2(114f, 34f), new Vector2(-216f, 32f), 18);
                OneLine(Ui.Label(row, pk.Title, 24, WarmTitle, new Vector2(126f, 32f), new Vector2(548f, 36f), TextAnchor.MiddleLeft, Fonts.Heavy));
                var d = Ui.Label(row, pk.Desc, 19, WarmSub, new Vector2(68f, -24f), new Vector2(666f, 54f), TextAnchor.MiddleLeft, Fonts.Bold);
                d.horizontalOverflow = HorizontalWrapMode.Wrap;
            }

            Ui.Btn(p, "启程 · 进军第 101 关", new Vector2(520f, 98f), new Vector2(0f, -492f), Pal.Gold, () =>
            {
                Close(m);
                onDone?.Invoke();
            }, 34, null, Pal.Hex("542F06"));
        }
    }
}
