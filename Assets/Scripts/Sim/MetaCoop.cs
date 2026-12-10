using System;
using System.Collections.Generic;

namespace Liangshan.Sim
{
    /// <summary>v1.2.0 Sprint B1：异步「邻村驰援 · 借兄台一战」好友/乡亲阵容快照（0 秒开打、支持倍速暂停）。</summary>
    [Serializable]
    public sealed class CoopAllySnapshot
    {
        public string Id;
        public string Name;
        public string Title;
        public int Power;
        public HeroId Ace1;
        public HeroId Ace2;
        public int AceStar;
    }

    /// <summary>v1.2.0 Sprint B3：「一键最优穿戴」汇总结果。</summary>
    public struct AutoEquipResult
    {
        public int EquipChanges;
        public int TotemChanges;
        public float PowerBefore;
        public float PowerAfter;
        public bool Changed => EquipChanges > 0 || TotemChanges > 0;
    }

    public static partial class Meta
    {
        // ---------------- v1.2.0 B1：邻村驰援（异步轻社交合作守城） ----------------

        public const int CoopUnlock = 5;
        public const int CoopTriesMax = 2;
        public const int AdCoopTriesMax = 2;

        static readonly (string Id, string Name, string Title, HeroId Ace1, HeroId Ace2, float PowerMul)[] CuratedCoopAllies =
        {
            ("ally_wusong",    "村东头·硬核武教练",   "醉拳伏虎流 · 前排爆发",  HeroId.WuSong,    HeroId.LuZhiShen, 1.12f),
            ("ally_huarong",   "木工坊·神准华木匠", "百步穿杨流 · 远程点杀",  HeroId.HuaRong,   HeroId.YanQing,   1.08f),
            ("ally_linchong",  "老槐树·退伍林班长", "枪戟破阵流 · 冰霜控制",  HeroId.LinChong,  HeroId.GuanSheng, 1.15f),
            ("ally_gongsun",   "供电所·闪电孙电工", "天雷炮火流 · 全屏轰炸",  HeroId.GongSun,   HeroId.LingZhen,  1.18f),
            ("ally_songjiang", "村委会·热心老村长", "双核全能流 · 稳守六波",  HeroId.WuSong,    HeroId.HuaRong,   1.04f),
        };

        /// <summary>返回当日可借调的 5 位邻村老乡异步阵容快照（按玩家战力自适应，离线/单机/微信全端可用）。</summary>
        public static List<CoopAllySnapshot> CoopAllies(SaveData s, int day)
        {
            float basePower = Math.Max(1200f, TeamPower(s));
            int rot = Math.Abs(day) % CuratedCoopAllies.Length;
            var list = new List<CoopAllySnapshot>(CuratedCoopAllies.Length);
            for (int i = 0; i < CuratedCoopAllies.Length; i++)
            {
                var c = CuratedCoopAllies[(i + rot) % CuratedCoopAllies.Length];
                list.Add(new CoopAllySnapshot
                {
                    Id = c.Id,
                    Name = c.Name,
                    Title = c.Title,
                    Power = (int)Math.Round(basePower * c.PowerMul),
                    Ace1 = c.Ace1,
                    Ace2 = c.Ace2,
                    AceStar = 2,
                });
            }
            return list;
        }

        public static bool CoopUnlocked(SaveData s) => s != null && s.Cleared >= CoopUnlock;

        public static int CoopTriesLeft(SaveData s) =>
            s == null ? 0 : Math.Max(0, CoopTriesMax + s.AdCoopTries - s.CoopTries);

        public static bool CanAddAdCoopTry(SaveData s) =>
            s != null && CoopUnlocked(s) && s.AdCoopTries < AdCoopTriesMax && CoopTriesLeft(s) <= 0;

        public static bool AddAdCoopTry(SaveData s)
        {
            if (!CanAddAdCoopTry(s)) return false;
            s.AdCoopTries++;
            return true;
        }

        /// <summary>昨日被兄弟借用阵容的次数（稳定随进度与日期浮动 2~5 次，营造温暖轻社交正反馈）。</summary>
        public static int ChivalryBorrowCount(SaveData s, int today)
        {
            if (s == null || !CoopUnlocked(s)) return 0;
            int hash = Math.Abs(today * 31 + s.Cleared * 17 + s.Battles * 7);
            return 2 + (hash % 4);
        }

        public static bool CanClaimChivalryDividend(SaveData s, int today) =>
            s != null && CoopUnlocked(s) && s.ChivalryRentDay != today;

        public static Item[] ChivalryDividendReward(SaveData s, int today)
        {
            int n = Math.Max(2, ChivalryBorrowCount(s, today));
            return new[]
            {
                new Item(Cur.Token, 1),
                new Item(Cur.Ingot, 20 + n * 5),
                new Item(Cur.Refine, 1),
            };
        }

        /// <summary>每日领取一次离线「侠义分红」（幂等防刷）。</summary>
        public static Item[] ClaimChivalryDividend(SaveData s, int today)
        {
            if (!CanClaimChivalryDividend(s, today)) return null;
            s.ChivalryRentDay = today;
            s.ChivalryRentClaimed++;
            var rw = ChivalryDividendReward(s, today);
            foreach (var it in rw) Give(s, it);
            return rw;
        }

        public static bool CoopBadge(SaveData s, int today) =>
            CoopUnlocked(s) && (CoopTriesLeft(s) > 0 || CanClaimChivalryDividend(s, today));

        /// <summary>邻村驰援加载兄台助阵乡亲时，若玩家尚未拥有该乡亲，将其战力等级托底至己方阵容均级并解锁被动，确保王牌实感名副其实。</summary>
        public static void ApplyCoopAllyLoadout(Loadout lo, SaveData s, CoopAllySnapshot ally)
        {
            if (lo == null || s == null || ally == null) return;
            lo.CoopAllyHeroes = new[] { ally.Ace1, ally.Ace2 };
            lo.CoopAllyName = ally.Name;
            int sum = 0, cnt = 0;
            var lu = Lineup(s);
            for (int i = 0; i < lu.Length; i++) { sum += Math.Max(1, s.HeroLv[(int)lu[i]]); cnt++; }
            int floorLv = Math.Max(5, cnt > 0 ? (int)Math.Round(sum / (float)cnt) : 5);
            for (int i = 0; i < lo.CoopAllyHeroes.Length; i++)
            {
                int h = (int)lo.CoopAllyHeroes[i];
                if (lo.Lv[h] < floorLv)
                {
                    lo.Lv[h] = floorLv;
                    lo.HeroDmg[h] = HeroDmg(floorLv);
                    lo.HeroSpeed[h] = floorLv >= 30 ? 1.2f : 1f;
                    lo.SkillCd[h] = floorLv >= 15 ? 0.9f : 1f;
                    lo.SkillPow[h] = floorLv >= 25 ? 1.15f : 1f;
                    lo.Passive[h] = floorLv >= PassiveUnlock((HeroId)h);
                }
            }
        }

        // ---------------- v1.2.0 B3：「幸福村今日功劳簿」趣味水浒战报卡 ----------------

        public static string BuildMeritQuote(HeroId mvp, float sharePct, LevelDef st, string allyName = null)
        {
            var d = Defs.Hero(mvp);
            int pct = Math.Max(1, Math.Min(99, (int)Math.Round(sharePct * 100f)));
            string who = string.IsNullOrEmpty(d.Nick) ? d.Name : $"{d.Nick}·{d.Name}";
            if (st != null && st.Mode == StageMode.Coop && !string.IsNullOrEmpty(allyName))
                return $"与「{allyName}」邻村驰援击溃外星军！{who}狂揽 {pct}% 输出，兄弟齐心其利断金！";
            if (pct >= 60)
                return $"{who}独揽 {pct}% 输出横扫全场，村长拿大喇叭连喊三声 666！";
            if (pct >= 42)
                return $"{who}率领全村老少轰出 {pct}% 伤害，外星舰队丢盔弃甲！";
            return $"村口四路乡亲齐发力！{who}以 {pct}% 输出摘得今日头功！";
        }
    }
}
