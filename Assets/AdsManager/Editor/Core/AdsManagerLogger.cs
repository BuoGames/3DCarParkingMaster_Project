using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AdsManagerTool.EditorTools
{
    public enum LogLevel { Info, Success, Warning, Error }

    [Serializable]
    public class LogEntry
    {
        public string time;
        public LogLevel level;
        public string message;
    }

    [Serializable]
    internal class LogEntryList
    {
        public List<LogEntry> items = new List<LogEntry>();
    }

    /// <summary>
    /// Logs sekmesi için basit kayıt sistemi.
    /// Kayıtlar SessionState'te saklanır (domain reload'a dayanır, Unity kapanınca sıfırlanır).
    /// </summary>
    public static class AdsManagerLogger
    {
        private const string Key = "AdsManager.Logs";
        private const int MaxEntries = 300;

        /// <summary>Yeni log eklendiğinde UI'ı tazelemek için.</summary>
        public static event Action Changed;

        public static List<LogEntry> GetAll()
        {
            var json = SessionState.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return new List<LogEntry>();
            try { return JsonUtility.FromJson<LogEntryList>(json)?.items ?? new List<LogEntry>(); }
            catch { return new List<LogEntry>(); }
        }

        private static void SaveAll(List<LogEntry> list)
        {
            if (list.Count > MaxEntries)
                list.RemoveRange(0, list.Count - MaxEntries);
            SessionState.SetString(Key, JsonUtility.ToJson(new LogEntryList { items = list }));
            Changed?.Invoke();
        }

        public static void Log(LogLevel level, string message)
        {
            var list = GetAll();
            list.Add(new LogEntry
            {
                time = DateTime.Now.ToString("HH:mm:ss"),
                level = level,
                message = message
            });
            SaveAll(list);

            // Unity Console'a da yansıt.
            switch (level)
            {
                case LogLevel.Error: Debug.LogError("[Ads Manager] " + message); break;
                case LogLevel.Warning: Debug.LogWarning("[Ads Manager] " + message); break;
                default: Debug.Log("[Ads Manager] " + message); break;
            }
        }

        public static void Info(string m) => Log(LogLevel.Info, m);
        public static void Success(string m) => Log(LogLevel.Success, m);
        public static void Warning(string m) => Log(LogLevel.Warning, m);
        public static void Error(string m) => Log(LogLevel.Error, m);

        public static void Clear()
        {
            SessionState.EraseString(Key);
            Changed?.Invoke();
        }
    }
}
