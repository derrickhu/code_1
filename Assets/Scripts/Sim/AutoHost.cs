using System;

namespace Liangshan.Sim
{
    /// <summary>
    /// v1.3.0 Sprint C1：「吴校长智囊自动合成托管」轻量化 IAA 摸鱼神器。
    /// 仅在战斗 Running 且无锦囊弹窗时，按人类舒适节拍自动召唤并平滑合星（优先保输出、3★必冲4★满星觉醒）；
    /// 严禁代选三选一词条、严禁代点智多星锦囊、严禁代摇生辰纲老虎机，把 100% 爽选决策权留给玩家！
    /// </summary>
    public sealed class AutoHost
    {
        public const float ActionIntervalSec = 0.62f;

        float _cd = 0.45f;
        public int AutoMerges { get; private set; }
        public int AutoSummons { get; private set; }

        public void Reset()
        {
            _cd = 0.45f;
            AutoMerges = 0;
            AutoSummons = 0;
        }

        /// <summary>
        /// 步进一次智囊托管。返回 true 表示本帧执行了一次自动合星或自动召唤（out 参数标明具体动作供视图播特效）。
        /// </summary>
        public bool Step(Battle b, float dt, out bool didMerge, out int fromSlot, out int toSlot)
        {
            didMerge = false;
            fromSlot = toSlot = -1;
            if (b == null || b.Phase != Phase.Running || b.BoonPending) return false;

            _cd -= dt;
            if (_cd > 0f) return false;
            _cd = ActionIntervalSec;

            // 1. 优先尝试安全且高收益的二合升星（3★+3★ 必冲 4★ 满星觉醒！）
            if (TrySmartMerge(b, out fromSlot, out toSlot))
            {
                didMerge = true;
                AutoMerges++;
                return true;
            }

            // 2. 有空位且金币充足时自动召唤补齐阵型
            if (b.CanSummon && b.HasEmptySlot() && b.Summon() != null)
            {
                AutoSummons++;
                return true;
            }

            return false;
        }

        static int Occupied(Battle b)
        {
            int n = 0;
            for (int i = 0; i < b.Slots.Count; i++)
                if (b.Slots[i].Unit != null) n++;
            return n;
        }

        static bool TrySmartMerge(Battle b, out int fromIdx, out int toIdx)
        {
            fromIdx = toIdx = -1;
            bool full = !b.HasEmptySlot();
            bool danger = b.WallMax > 0f && b.Wall < b.WallMax * 0.45f;
            int occ = Occupied(b);

            // 3★→4★ 满星觉醒无条件立刻合成；2★→3★ 满格/危机/辅助控制/战士优先；1★→2★ 场上≥4人或满格即合
            for (int star = 3; star >= 1; star--)
            {
                if (star == 1 && !full && !danger && occ < 4 && b.Coins >= b.SummonCost) continue;
                for (int i = 0; i < b.Slots.Count; i++)
                {
                    var u = b.Slots[i].Unit;
                    if (u == null || u.IsAlly || u.Star != star) continue;
                    if (star == 2 && !full && !danger && u.Def.Carry && u.Def.Kind != Role.Fighter) continue;
                    for (int j = i + 1; j < b.Slots.Count; j++)
                    {
                        var v = b.Slots[j].Unit;
                        if (v != null && v.IsAlly) continue;
                        if (!b.CanMerge(i, j)) continue;
                        if (b.Drop(i, j))
                        {
                            fromIdx = i;
                            toIdx = j;
                            return true;
                        }
                    }
                }
            }
            return false;
        }
    }
}
