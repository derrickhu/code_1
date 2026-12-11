using System;
using Gp.PublishSdk;
using Liangshan.Sim;
using UnityEngine;

namespace Liangshan
{
    /// <summary>
    /// 玩家存档：整份 SaveData 以 JSON 经统一包 LocalDualSlotStore 主备双槽（save + save_bak）防坏档持久化；
    /// 保留既有 "save" 主键实现线上老玩家 100% 无损升级，读档时主槽损坏自动回退备份槽并补齐数组、跨天重置、回体力。
    /// </summary>
    public static class Profile
    {
        public const string Key = "save";
        public const string BackupKey = "save_bak";
        public static SaveData S { get; private set; }
        public static event Action Changed;

        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        /// <summary>本地日期序号：每天零点换一天。</summary>
        public static int Today => (int)(DateTime.Now.Date - new DateTime(2026, 1, 1)).TotalDays;
        /// <summary>东八区（UTC+8 CST）统一日序号（2026-01-01 = 0），与云函数 cunkou-api/lib/rank.js 保持绝对同源一致。</summary>
        public static int TodayCst => (int)((DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 8 * 3600) / 86400) - Meta.Epoch1970To2026Days;

        /// <summary>自检截图时置上：只在本机改档，不上云。</summary>
        public static bool Volatile;

        public static bool HasLocal => PlayerPrefs.HasKey(Key) || PlayerPrefs.HasKey(BackupKey);
        public static string Raw => LocalDualSlotStore.ReadWithBackupFallback(null, Key, BackupKey) ?? "";

        public static void Load()
        {
            var json = LocalDualSlotStore.ReadWithBackupFallback(null, Key, BackupKey);
            SaveData s = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { s = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception e) { Debug.LogWarning("[存档] 读档失败，重开：" + e.Message); }
            }
            S = s ?? Meta.NewSave(Now);
            Meta.Normalize(S);
            WxProfile.Adopt(S);
            Tick();
            Write();
        }

        /// <summary>用云端原文覆盖本地，不算本地改动、不回推。解析失败时保持当前档。</summary>
        public static bool ApplyCloud(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            SaveData s;
            try { s = JsonUtility.FromJson<SaveData>(json); }
            catch (Exception) { return false; }
            if (s == null) return false;
            S = s;
            Meta.Normalize(S);
            WxProfile.Adopt(S);
            Tick();
            Write();
            return true;
        }

        /// <summary>跨天、回体力。界面每秒调一次。</summary>
        public static void Tick()
        {
            if (S == null) return;
            Meta.RollDay(S, Today);
            Meta.EnsureEndlessWeek(S, TodayCst);
            Meta.RegenStamina(S, Now);
        }

        public static void Save()
        {
            Write();
            CloudSync.Touch();
        }

        static void Write()
        {
            LocalDualSlotStore.WriteWithBackupRotation(null, Key, BackupKey, JsonUtility.ToJson(S));
            Changed?.Invoke();
        }

        public static void Use(SaveData s)
        {
            S = s;
            Meta.Normalize(S);
            Save();
        }

        public static void Reset()
        {
            LocalDualSlotStore.RemoveBoth(null, Key, BackupKey);
            S = Meta.NewSave(Now);
            Meta.Normalize(S);
            Tick();
            Save();
        }
    }
}
