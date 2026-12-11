using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Liangshan.Sim;
using UnityEngine;

namespace Liangshan
{
    /// <summary>
    /// 排行榜数据服务：对接 CloudBase 云函数 cunkou-api（/rank/submit · /rank/list · /rank/like）。
    /// - 实时三榜：主线榜（stage）、战力榜（power）、拦截补给榜（escort）；
    /// - 严格隔离编辑器 / anon 测试账号，绝不向生产榜写入脏数据；
    /// - 点赞由服务端按日唯一索引防重并返回权威 likedToday / likes，彻底杜绝双倍计数与自赞刷分；
    /// - 成绩 / 星星 / 拦截补给 / 阵容 / 微信昵称头像任一变化即自动失效缓存并同步最新排名。
    /// </summary>
    public sealed class RankService : MonoBehaviour
    {
        public const int BoardStage = 0;
        public const int BoardPower = 1;
        public const int BoardArena = 2;
        public const int BoardEscort = 3;
        public const int BoardEndless = 4;

        public enum LikeResult
        {
            Ok,
            AlreadyLiked,
            SelfNotAllowed,
            Invalid,
        }

        [Serializable]
        public sealed class CloudRow
        {
            public string userId;
            public string name;
            public string avatar;
            public int cleared;
            public int stars;
            public int power;
            public int escortStage;
            public int escortPorters;
            public int escortScore;
            public string endlessWeek;
            public int endlessWave;
            public int endlessKills;
            public int endlessScore;
            public int hero;
            public int lordLv;
            public int equipSum;
            public int[] lineup;
            public int[] lineupLv;
            public int likes;
            public bool me;
        }

        [Serializable]
        sealed class CloudListData
        {
            public string board;
            public CloudRow[] top;
            public int rank;
            public int total;
            public int myLikes;
            public string[] likedToday;
        }

        [Serializable]
        sealed class CloudListReply
        {
            public bool ok;
            public CloudListData data;
        }

        [Serializable]
        sealed class SubmitBody
        {
            public string name;
            public string avatar;
            public int cleared;
            public int stars;
            public int power;
            public int escortStage;
            public int escortPorters;
            public string endlessWeek;
            public int endlessWave;
            public int endlessKills;
            public int hero;
            public int lordLv;
            public int equipSum;
            public int[] lineup;
            public int[] lineupLv;
        }

        [Serializable]
        sealed class QueryBody
        {
            public string board;
        }

        [Serializable]
        sealed class LikeBody
        {
            public string targetId;
        }

        [Serializable]
        sealed class LikeReplyData
        {
            public bool ok;
            public int likes;
            public bool alreadyLiked;
            public bool selfBlocked;
        }

        [Serializable]
        sealed class LikeReply
        {
            public bool ok;
            public LikeReplyData data;
        }

        public sealed class Entry
        {
            public string Id;
            public string UserId;
            public string Name;
            public string Avatar;
            public int Cleared;
            public int Stars;
            public int Power;
            public int EscortStage;
            public int EscortPorters;
            public string EndlessWeek;
            public int EndlessWave;
            public int EndlessKills;
            public HeroId Hero;
            public int LordLv;
            public int EquipSum;
            public HeroId[] Lineup;
            public int[] LineupLv;
            public int Likes;
            public bool IsMe;
            public bool IsCloud;
            public int TieOrder;
        }

        static RankService _it;
        static string _lastSubmittedSig = "";
        static bool _submitting;
        static int _myServerLikes;
        static int _likedDayLoaded = -1;
        static readonly HashSet<string> LikedTodayIds = new HashSet<string>();
        static readonly Dictionary<string, CloudRow[]> RemoteCache = new Dictionary<string, CloudRow[]>();
        static readonly Dictionary<string, int> RemoteMyRank = new Dictionary<string, int>();
        static readonly Dictionary<string, int> RemoteTotal = new Dictionary<string, int>();
        static readonly Dictionary<string, float> RemoteFetchedAt = new Dictionary<string, float>();

        static RankService It
        {
            get
            {
                if (_it != null) return _it;
                var go = new GameObject("RankService");
                DontDestroyOnLoad(go);
                _it = go.AddComponent<RankService>();
                return _it;
            }
        }

        public static string BoardKey(int board) =>
            board == BoardPower ? "power" : board == BoardEscort ? "escort" : board == BoardEndless ? "endless" : "stage";

        public static int GetBoardTotal(int board) =>
            RemoteTotal.TryGetValue(BoardKey(board), out int t) ? t : 0;

        public static int MyLikesCount => _myServerLikes;

        /// <summary>仅真实微信/平台正式用户允许写入生产榜，彻底杜绝编辑器与 anon 账号污染全服榜。</summary>
        static bool CanWriteProdRank
        {
            get
            {
                if (Profile.Volatile || Application.isBatchMode || Application.isEditor) return false;
                string uid = Backend.UserId;
                return !string.IsNullOrEmpty(uid) && !uid.StartsWith("anon:", StringComparison.Ordinal);
            }
        }


        static bool _dyProfileHooked;
        static string _dyNick = "";
        static string _dyAvatar = "";

        public static void TrySilentSyncWeChatProfile()
        {
            if (!_dyProfileHooked)
            {
                _dyProfileHooked = true;
                DouyinBridge.WxUserSynced -= ApplyWeChatUser;
                DouyinBridge.WxUserSynced += ApplyWeChatUser;
            }
            if (DouyinBridge.IsDouyin) DouyinBridge.DyTrySilentUserInfo();
        }

        public static void ApplyWeChatUser(DouyinBridge.WxUserPayload u)
        {
            if (u == null) return;
            string nick = WxProfile.Clean(u.nickName);
            string avatar = WxProfile.Https(u.avatarUrl);
            if (string.IsNullOrEmpty(nick) && string.IsNullOrEmpty(avatar)) return;
            if (!string.IsNullOrEmpty(nick)) _dyNick = nick;
            if (!string.IsNullOrEmpty(avatar)) _dyAvatar = avatar;
            if (Profile.S != null)
            {
                bool dirty = false;
                if (!string.IsNullOrEmpty(nick) && Profile.S.Nick != nick) { Profile.S.Nick = nick; dirty = true; }
                if (!string.IsNullOrEmpty(avatar) && Profile.S.Avatar != avatar) { Profile.S.Avatar = avatar; dirty = true; }
                if (dirty) Profile.Save();
            }
            InvalidateCache();
            SubmitIfChanged(true);
        }

        public static string MyName
        {
            get
            {
                string nick = DouyinBridge.IsDouyin && !string.IsNullOrEmpty(_dyNick) ? _dyNick : WxProfile.Nick;
                if (!string.IsNullOrEmpty(nick)) return nick;
                string id = Backend.UserId;
                if (string.IsNullOrEmpty(id)) id = SystemInfo.deviceUniqueIdentifier ?? "cunkou";
                uint h = 2166136261;
                foreach (var ch in id) h = (h ^ ch) * 16777619;
                return "幸福村·" + (1000 + h % 9000);
            }
        }

        public static void InvalidateCache()
        {
            RemoteFetchedAt.Clear();
        }

        static string BuildSubmitSignature(SaveData s, int power)
        {
            if (s == null) return "";
            var lu = Meta.Lineup(s);
            Meta.EnsureEndlessWeek(s, Profile.TodayCst);
            var sb = new StringBuilder(160);
            sb.Append(s.Cleared).Append('|')
              .Append(Meta.TotalStars(s)).Append('|')
              .Append(power).Append('|')
              .Append(s.BestEscortStage).Append('|')
              .Append(s.BestEscortPorters).Append('|')
              .Append(Meta.EndlessWeekKey(Profile.TodayCst)).Append('|')
              .Append(s.EndlessBestWave).Append('|')
              .Append(s.EndlessBestKills).Append('|')
              .Append(Meta.LordLevel(s, out _)).Append('|')
              .Append(MyName).Append('|')
              .Append((DouyinBridge.IsDouyin && !string.IsNullOrEmpty(_dyAvatar) ? _dyAvatar : WxProfile.Avatar));
            for (int i = 0; i < lu.Length; i++)
            {
                int hid = (int)lu[i];
                int hlv = s.HeroLv != null && hid >= 0 && hid < s.HeroLv.Length ? s.HeroLv[hid] : 1;
                sb.Append('|').Append(hid).Append(':').Append(Mathf.Max(1, hlv));
            }
            return sb.ToString();
        }

        public static void SubmitIfChanged(bool force = false)
        {
            if (force) InvalidateCache();
            if (!CanWriteProdRank || Profile.S == null) return;
            var s = Profile.S;
            int p = Meta.TeamPower(s);
            string sig = BuildSubmitSignature(s, p);
            if (!force && sig == _lastSubmittedSig) return;
            if (_submitting && !force) return;
            It.StartCoroutine(It.CoSubmit(s, p, sig));
        }

        IEnumerator CoSubmit(SaveData s, int power, string sig)
        {
            if (!CanWriteProdRank || s == null) yield break;
            _submitting = true;
            var lu = Meta.Lineup(s);
            int[] luIds = new int[lu.Length];
            int[] luLvs = new int[lu.Length];
            for (int i = 0; i < lu.Length; i++)
            {
                int hid = (int)lu[i];
                luIds[i] = hid;
                luLvs[i] = Mathf.Max(1, s.HeroLv != null && hid >= 0 && hid < s.HeroLv.Length ? s.HeroLv[hid] : 1);
            }
            int eqSum = 0;
            if (s.EquipLv != null)
                for (int i = 0; i < s.EquipLv.Length; i++) eqSum += s.EquipLv[i];
            int lordLv = Meta.LordLevel(s, out _);

            var body = new SubmitBody
            {
                name = MyName,
                avatar = (DouyinBridge.IsDouyin && !string.IsNullOrEmpty(_dyAvatar) ? _dyAvatar : WxProfile.Avatar),
                cleared = s.Cleared,
                stars = Meta.TotalStars(s),
                power = power,
                escortStage = s.BestEscortPorters > 0 ? Mathf.Max(1, s.BestEscortStage) : 0,
                escortPorters = Mathf.Max(0, s.BestEscortPorters),
                endlessWeek = Meta.EndlessWeekKey(Profile.TodayCst),
                endlessWave = Mathf.Max(0, s.EndlessBestWave),
                endlessKills = Mathf.Max(0, s.EndlessBestKills),
                hero = (int)Meta.StrongestHero(s),
                lordLv = lordLv,
                equipSum = eqSum,
                lineup = luIds,
                lineupLv = luLvs,
            };
            long status = 0;
            yield return Backend.CallRaw(CloudConfig.RankSubmitPath, JsonUtility.ToJson(body), (st, _, __) => status = st);
            _submitting = false;
            if (status == 200)
            {
                _lastSubmittedSig = sig;
                InvalidateCache();
            }
        }

        public static void FetchBoard(int board, bool forceRefresh, Action<List<Entry>, int> done)
        {
            string key = BoardKey(board);
            // 截图 / 单测不走网络：只放本机存档，名次按「榜上只有自己」算。
            if (Profile.Volatile || Application.isBatchMode)
            {
                var local = BuildMerged(board, Array.Empty<CloudRow>(), 1, true, out int myRank);
                done?.Invoke(local, myRank);
                return;
            }

            // 若本机战绩/头像/昵称较上次上报有变化，自动穿透 25 秒缓存确保看到最新上榜数据
            bool dirty = false;
            if (CanWriteProdRank && Profile.S != null)
            {
                int p = Meta.TeamPower(Profile.S);
                dirty = BuildSubmitSignature(Profile.S, p) != _lastSubmittedSig;
            }

            if (!forceRefresh && !dirty && RemoteCache.TryGetValue(key, out var cached) &&
                RemoteFetchedAt.TryGetValue(key, out float at) && Time.realtimeSinceStartup - at < 25f)
            {
                RemoteMyRank.TryGetValue(key, out int cachedRank);
                var merged = BuildMerged(board, cached, cachedRank, true, out int myRank);
                done?.Invoke(merged, myRank);
                return;
            }
            It.StartCoroutine(It.CoFetch(board, key, done));
        }

        /// <summary>直接用当前内存缓存重建榜单列表（供局部点赞后零网络延迟原地重绘，不触发整页闪烁）。</summary>
        public static bool TryGetCachedBoard(int board, out List<Entry> entries, out int myRank)
        {
            string key = BoardKey(board);
            if (Profile.Volatile || Application.isBatchMode)
            {
                entries = BuildMerged(board, Array.Empty<CloudRow>(), 1, true, out myRank);
                return true;
            }
            if (RemoteCache.TryGetValue(key, out var cached))
            {
                RemoteMyRank.TryGetValue(key, out int cachedRank);
                entries = BuildMerged(board, cached, cachedRank, true, out myRank);
                return true;
            }
            entries = null;
            myRank = -1;
            return false;
        }

        IEnumerator CoFetch(int board, string key, Action<List<Entry>, int> done)
        {
            var s = Profile.S;
            if (CanWriteProdRank && s != null)
            {
                int p = Meta.TeamPower(s);
                string sig = BuildSubmitSignature(s, p);
                if (sig != _lastSubmittedSig)
                    yield return CoSubmit(s, p, sig);
            }

            long status = 0;
            string text = null;
            yield return Backend.CallRaw(CloudConfig.RankListPath, JsonUtility.ToJson(new QueryBody { board = key }),
                (st, txt, _) => { status = st; text = txt; });

            CloudRow[] rows = null;
            int serverRank = 0;
            bool known = false;
            if (status == 200 && !string.IsNullOrEmpty(text))
            {
                try
                {
                    var reply = JsonUtility.FromJson<CloudListReply>(text);
                    if (reply != null && reply.ok && reply.data != null)
                    {
                        rows = reply.data.top ?? Array.Empty<CloudRow>();
                        serverRank = reply.data.rank;
                        known = true;
                        RemoteCache[key] = rows;
                        RemoteMyRank[key] = serverRank;
                        RemoteTotal[key] = Mathf.Max(reply.data.total, rows.Length);
                        RemoteFetchedAt[key] = Time.realtimeSinceStartup;
                        if (reply.data.myLikes > _myServerLikes)
                            _myServerLikes = reply.data.myLikes;
                        SyncLikedTodayFromServer(reply.data.likedToday);
                    }
                }
                catch (Exception) { rows = null; known = false; }
            }
            if (!known && RemoteCache.TryGetValue(key, out var old))
            {
                rows = old;
                RemoteMyRank.TryGetValue(key, out serverRank);
                known = true;
            }
            var list = BuildMerged(board, rows, serverRank, known, out int myRank);
            done?.Invoke(list, myRank);
        }

        public static Entry BuildMyEntry()
        {
            var s = Profile.S;
            Meta.EnsureEndlessWeek(s, Profile.TodayCst);
            var lu = Meta.Lineup(s);
            int[] lvs = new int[lu.Length];
            for (int i = 0; i < lu.Length; i++) lvs[i] = Mathf.Max(1, s.HeroLv[(int)lu[i]]);
            int eqSum = 0;
            for (int i = 0; i < s.EquipLv.Length; i++) eqSum += s.EquipLv[i];
            return new Entry
            {
                Id = "me",
                UserId = Backend.UserId ?? "",
                Name = MyName,
                Avatar = (DouyinBridge.IsDouyin && !string.IsNullOrEmpty(_dyAvatar) ? _dyAvatar : WxProfile.Avatar),
                Cleared = s.Cleared,
                Stars = Meta.TotalStars(s),
                Power = Meta.TeamPower(s),
                EscortStage = s.BestEscortPorters > 0 ? Mathf.Max(1, s.BestEscortStage) : 0,
                EscortPorters = Mathf.Max(0, s.BestEscortPorters),
                EndlessWeek = Meta.EndlessWeekKey(Profile.TodayCst),
                EndlessWave = Mathf.Max(0, s.EndlessBestWave),
                EndlessKills = Mathf.Max(0, s.EndlessBestKills),
                Hero = Meta.StrongestHero(s),
                LordLv = Meta.LordLevel(s, out _),
                EquipSum = eqSum,
                Lineup = lu,
                LineupLv = lvs,
                Likes = Mathf.Max(0, _myServerLikes),
                IsMe = true,
                IsCloud = true,
                TieOrder = int.MaxValue,
            };
        }

        /// <summary>
        /// 云端行 + 本机存档。known 为 false 表示这次没拉到榜（也没有缓存），名次返回 -1，榜面留空。
        /// 排序口径与云函数 rank.js 完全一致；拦截补给榜仅收录有截获纪录的玩家。
        /// </summary>
        static List<Entry> BuildMerged(int board, CloudRow[] cloud, int serverRank, bool known, out int myRank)
        {
            if (!known || cloud == null)
            {
                myRank = -1;
                return new List<Entry>();
            }

            var all = new List<Entry>(cloud.Length + 1);
            var me = BuildMyEntry();
            int remoteMyLikes = _myServerLikes;
            int cloudCount = 0;
            int meServerIndex = -1;

            for (int i = 0; i < cloud.Length; i++)
            {
                var c = cloud[i];
                if (c == null) continue;
                if (!string.IsNullOrEmpty(c.userId) && c.userId.StartsWith("anon:", StringComparison.Ordinal))
                    continue;
                cloudCount++;
                if (c.me || (!string.IsNullOrEmpty(Backend.UserId) && c.userId == Backend.UserId))
                {
                    remoteMyLikes = Mathf.Max(remoteMyLikes, c.likes);
                    meServerIndex = i;
                    // 若服务端保留了已授权昵称/头像而本机尚未读回，沿用服务端展示避免闪烁
                    if (!WxProfile.HasNick && !string.IsNullOrEmpty(c.name)) me.Name = c.name;
                    if (string.IsNullOrEmpty(me.Avatar) && !string.IsNullOrEmpty(c.avatar)) me.Avatar = c.avatar;
                    continue;
                }
                HeroId hero = (HeroId)Mathf.Clamp(c.hero, 0, Defs.HeroCount - 1);
                HeroId[] lu = ParseLineup(c.lineup, hero);
                int[] lvs = ParseLineupLv(c.lineupLv, lu.Length, Mathf.Max(1, c.cleared / 2 + 1));
                all.Add(new Entry
                {
                    Id = "c_" + c.userId,
                    UserId = c.userId ?? "",
                    Name = string.IsNullOrEmpty(c.name) ? "村口乡亲" : c.name,
                    Avatar = c.avatar ?? "",
                    Cleared = c.cleared,
                    Stars = c.stars,
                    Power = Mathf.Max(0, c.power),
                    EscortStage = Mathf.Max(0, c.escortStage),
                    EscortPorters = Mathf.Max(0, c.escortPorters),
                    EndlessWeek = c.endlessWeek ?? "",
                    EndlessWave = Mathf.Max(0, c.endlessWave),
                    EndlessKills = Mathf.Max(0, c.endlessKills),
                    Hero = hero,
                    LordLv = Mathf.Max(1, c.lordLv),
                    EquipSum = c.equipSum,
                    Lineup = lu,
                    LineupLv = lvs,
                    Likes = Mathf.Max(0, c.likes),
                    IsMe = false,
                    IsCloud = true,
                    TieOrder = i,
                });
            }

            me.Likes = Mathf.Max(0, remoteMyLikes);
            _myServerLikes = me.Likes;
            if (meServerIndex >= 0) me.TieOrder = meServerIndex;

            bool meEligible = board == BoardEscort ? me.EscortPorters > 0
                : board == BoardEndless ? me.EndlessWave > 0
                : true;
            // 编辑器预览时若云端已有真实玩家，不把编辑器测试存档插进全服榜面，只在底部栏展示本机进度
            bool insertMe = meEligible && (CanWriteProdRank || Profile.Volatile || Application.isBatchMode);
            if (insertMe) all.Add(me);

            if (board == BoardPower)
            {
                all.Sort((a, b) =>
                {
                    int cmp = b.Power.CompareTo(a.Power);
                    return cmp != 0 ? cmp : a.TieOrder.CompareTo(b.TieOrder);
                });
            }
            else if (board == BoardEscort)
            {
                all.Sort((a, b) =>
                {
                    int sa = a.EscortPorters > 0 ? Mathf.Max(1, a.EscortStage) * 1000 + a.EscortPorters : 0;
                    int sb = b.EscortPorters > 0 ? Mathf.Max(1, b.EscortStage) * 1000 + b.EscortPorters : 0;
                    int cmp = sb.CompareTo(sa);
                    return cmp != 0 ? cmp : a.TieOrder.CompareTo(b.TieOrder);
                });
            }
            else if (board == BoardEndless)
            {
                all.Sort((a, b) =>
                {
                    long sa = a.EndlessWave > 0 ? (long)a.EndlessWave * 10000L + Mathf.Min(9999, a.EndlessKills) : 0L;
                    long sb = b.EndlessWave > 0 ? (long)b.EndlessWave * 10000L + Mathf.Min(9999, b.EndlessKills) : 0L;
                    int cmp = sb.CompareTo(sa);
                    return cmp != 0 ? cmp : a.TieOrder.CompareTo(b.TieOrder);
                });
            }
            else
            {
                all.Sort((a, b) =>
                {
                    int cmp = b.Cleared.CompareTo(a.Cleared);
                    if (cmp != 0) return cmp;
                    cmp = b.Stars.CompareTo(a.Stars);
                    return cmp != 0 ? cmp : a.TieOrder.CompareTo(b.TieOrder);
                });
            }

            if (!insertMe)
            {
                myRank = meEligible && serverRank > 0 ? serverRank : 0;
            }
            else
            {
                int localRank = 1;
                for (int i = 0; i < all.Count; i++)
                    if (all[i].IsMe) { localRank = i + 1; break; }

                if (cloudCount >= 50 && localRank > 50)
                {
                    all.RemoveAll(e => e.IsMe);
                    myRank = serverRank > 0 ? serverRank : 0;
                }
                else myRank = localRank;
            }

            if (all.Count > 50) all.RemoveRange(50, all.Count - 50);
            return all;
        }

        static HeroId[] ParseLineup(int[] raw, HeroId fallback)
        {
            if (raw != null && raw.Length == 4)
            {
                var r = new HeroId[4];
                for (int i = 0; i < 4; i++) r[i] = (HeroId)Mathf.Clamp(raw[i], 0, Defs.HeroCount - 1);
                return r;
            }
            return new[] { fallback, Meta.Starters[0], Meta.Starters[1], Meta.Starters[3] };
        }

        static int[] ParseLineupLv(int[] raw, int len, int fallbackLv)
        {
            var r = new int[len];
            for (int i = 0; i < len; i++)
                r[i] = raw != null && i < raw.Length && raw[i] > 0 ? raw[i] : fallbackLv;
            return r;
        }

        static string LikeDayKey => "cunkou_liked_v2_" + Profile.Today;

        static void EnsureLikedLoaded()
        {
            int today = Profile.Today;
            if (_likedDayLoaded == today) return;
            _likedDayLoaded = today;
            LikedTodayIds.Clear();
            string raw = PlayerPrefs.GetString(LikeDayKey, "");
            if (string.IsNullOrEmpty(raw)) return;
            var parts = raw.Split('|');
            for (int i = 0; i < parts.Length; i++)
                if (!string.IsNullOrEmpty(parts[i])) LikedTodayIds.Add(parts[i]);
        }

        static void SaveLikedToday()
        {
            EnsureLikedLoaded();
            if (LikedTodayIds.Count == 0) return;
            var sb = new StringBuilder("|");
            foreach (var id in LikedTodayIds)
                sb.Append(id).Append('|');
            PlayerPrefs.SetString(LikeDayKey, sb.ToString());
            PlayerPrefs.Save();
        }

        static void SyncLikedTodayFromServer(string[] targetIds)
        {
            EnsureLikedLoaded();
            if (targetIds == null || targetIds.Length == 0) return;
            bool added = false;
            for (int i = 0; i < targetIds.Length; i++)
            {
                string uid = targetIds[i];
                if (!string.IsNullOrEmpty(uid) && LikedTodayIds.Add(uid))
                    added = true;
            }
            if (added) SaveLikedToday();
        }

        static string ExtractTargetUid(string entryId)
        {
            if (string.IsNullOrEmpty(entryId)) return "";
            return entryId.StartsWith("c_", StringComparison.Ordinal) ? entryId.Substring(2) : entryId;
        }

        public static bool HasLikedToday(string entryId)
        {
            string uid = ExtractTargetUid(entryId);
            if (string.IsNullOrEmpty(uid) || uid == "me") return false;
            EnsureLikedLoaded();
            return LikedTodayIds.Contains(uid);
        }

        static void PatchCachedLikes(string targetUid, int likes)
        {
            if (string.IsNullOrEmpty(targetUid)) return;
            foreach (var kv in RemoteCache)
            {
                var rows = kv.Value;
                if (rows == null) continue;
                for (int i = 0; i < rows.Length; i++)
                {
                    if (rows[i] != null && rows[i].userId == targetUid)
                        rows[i].likes = Mathf.Max(0, likes);
                }
            }
        }

        public static LikeResult TryLike(Entry e, out List<Item> reward, Action<int> onServerSynced = null)
        {
            reward = null;
            if (e == null) return LikeResult.Invalid;
            if (e.IsMe) return LikeResult.SelfNotAllowed;

            string uid = !string.IsNullOrEmpty(e.UserId) ? e.UserId : ExtractTargetUid(e.Id);
            if (string.IsNullOrEmpty(uid)) return LikeResult.Invalid;
            EnsureLikedLoaded();
            if (LikedTodayIds.Contains(uid)) return LikeResult.AlreadyLiked;

            LikedTodayIds.Add(uid);
            SaveLikedToday();
            e.Likes++;
            PatchCachedLikes(uid, e.Likes);

            var s = Profile.S;
            if (s.RankLikes < Meta.RankLikesMax)
            {
                s.RankLikes++;
                reward = new List<Item> { new Item(Cur.Ingot, 10), new Item(Cur.Copper, 200) };
                foreach (var it in reward) Meta.Give(s, it);
                Profile.Save();
            }

            if (e.IsCloud && CanWriteProdRank)
                It.StartCoroutine(It.CoLike(uid, e, onServerSynced));

            return LikeResult.Ok;
        }

        IEnumerator CoLike(string targetUserId, Entry entry, Action<int> onServerSynced)
        {
            long status = 0;
            string text = null;
            yield return Backend.CallRaw(CloudConfig.RankLikePath, JsonUtility.ToJson(new LikeBody { targetId = targetUserId }),
                (st, txt, _) => { status = st; text = txt; });
            if (status != 200 || string.IsNullOrEmpty(text)) yield break;
            try
            {
                var reply = JsonUtility.FromJson<LikeReply>(text);
                if (reply != null && reply.ok && reply.data != null && reply.data.likes >= 0)
                {
                    int authoritative = reply.data.likes;
                    if (entry != null) entry.Likes = authoritative;
                    PatchCachedLikes(targetUserId, authoritative);
                    onServerSynced?.Invoke(authoritative);
                }
            }
            catch (Exception) { }
        }
    }
}
