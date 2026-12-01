using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace NebulaSoft
{
    /// <summary>
    /// Key/value storage used by <see cref="WebGLSaveWrapper"/>. Implement it to route saves
    /// to another backend (a portal SDK, cloud storage, or an in-memory store for tests).
    /// </summary>
    public interface IWebSaveStorage
    {
        /// <summary>False when the backend cannot be used at all (blocked, private mode, sandboxed iframe).</summary>
        bool IsAvailable { get; }
        /// <summary>Returns the stored value, or null when the key does not exist.</summary>
        string Read(string key);
        /// <summary>Returns false when the backend rejected the write (quota, permissions).</summary>
        bool Write(string key, string value);
        void Remove(string key);
    }

    /// <summary>Process-lifetime storage. Used when browser storage is unavailable and outside WebGL builds.</summary>
    public sealed class MemoryWebSaveStorage : IWebSaveStorage
    {
        private readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);

        public bool IsAvailable => true;
        public string Read(string key) => values.TryGetValue(key, out string value) ? value : null;
        public bool Write(string key, string value) { values[key] = value; return true; }
        public void Remove(string key) => values.Remove(key);
    }

    /// <summary>
    /// Browser save wrapper. Uses the same file format, backup and write-blocking rules as the
    /// native <see cref="DefaultSaveWrapper"/>: a damaged save is never silently replaced.
    /// </summary>
    public class WebGLSaveWrapper : BaseSaveWrapper
    {
        private const string BACKUP_SUFFIX = ".bak";

        private readonly IWebSaveStorage storage;
        private readonly MemoryWebSaveStorage sessionFallback = new MemoryWebSaveStorage();
        private readonly HashSet<string> blockedKeys = new HashSet<string>(StringComparer.Ordinal);
        private string prefix = "";
        private bool fallbackWarned;

        public WebGLSaveWrapper() : this(CreateDefaultStorage()) { }

        public WebGLSaveWrapper(IWebSaveStorage storage)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        /// <summary>True when saves only live for this session because the backend is unavailable.</summary>
        public bool IsUsingSessionFallback => !storage.IsAvailable;

        /// <summary>Sets the key prefix. Keys are "prefix_fileName", matching earlier releases.</summary>
        public void Init(string prefix)
        {
            this.prefix = prefix ?? "";
        }

        public override GlobalSave Load(string fileName)
        {
            string key = GetKey(fileName);
            IWebSaveStorage store = ActiveStorage;
            string primary = store.Read(key);
            string backup = store.Read(key + BACKUP_SUFFIX);
            if (string.IsNullOrEmpty(primary) && string.IsNullOrEmpty(backup))
                return new GlobalSave();

            Exception primaryError = null;
            if (!string.IsNullOrEmpty(primary))
            {
                try
                {
                    GlobalSave value = Decode(primary);
                    blockedKeys.Remove(key);
                    return value;
                }
                catch (NotSupportedException) { blockedKeys.Add(key); throw; }
                catch (Exception exception) { primaryError = exception; }
            }
            else primaryError = new InvalidDataException("Primary save is missing.");

            try
            {
                if (string.IsNullOrEmpty(backup)) throw new InvalidDataException("Backup save is missing.");
                GlobalSave value = Decode(backup);
                blockedKeys.Remove(key);
                Debug.LogWarning("[WebGL Save]: Recovered save from backup: " + fileName);
                return value;
            }
            catch (Exception backupError)
            {
                blockedKeys.Add(key);
                throw new IOException("Save and backup could not be loaded. Writes are blocked to preserve the original data.",
                    new AggregateException(primaryError, backupError));
            }
        }

        public override void Save(GlobalSave globalSave, string fileName)
        {
            if (globalSave == null) throw new ArgumentNullException(nameof(globalSave));
            string key = GetKey(fileName);
            if (blockedKeys.Contains(key))
                throw new IOException("Writes are blocked because this save could not be recovered.");

            string payload = JsonUtility.ToJson(globalSave.ExportFileData());
            IWebSaveStorage store = ActiveStorage;

            string current = store.Read(key);
            if (!string.IsNullOrEmpty(current))
            {
                bool validPrimary = false;
                try { Decode(current); validPrimary = true; }
                catch (NotSupportedException) { blockedKeys.Add(key); throw; }
                catch { /* Keep the last good backup when replacing a damaged primary. */ }
                if (validPrimary && !store.Write(key + BACKUP_SUFFIX, current))
                    Debug.LogWarning("[WebGL Save]: Could not refresh the save backup; writing the save anyway.");
            }

            if (!store.Write(key, payload))
                throw new IOException("Browser storage rejected the save (quota exceeded or storage blocked).");
        }

        public override void Delete(string fileName)
        {
            string key = GetKey(fileName);
            IWebSaveStorage store = ActiveStorage;
            store.Remove(key);
            store.Remove(key + BACKUP_SUFFIX);
            blockedKeys.Remove(key);
        }

        public override bool IsWriteBlocked(string fileName)
        {
            return blockedKeys.Contains(GetKey(fileName));
        }

        private string GetKey(string fileName) => prefix + "_" + fileName;

        private IWebSaveStorage ActiveStorage
        {
            get
            {
                if (storage.IsAvailable) return storage;
                if (!fallbackWarned)
                {
                    fallbackWarned = true;
                    Debug.LogWarning("[WebGL Save]: Browser storage is unavailable; progress is kept for this session only.");
                }
                return sessionFallback;
            }
        }

        // Reads the current envelope and the format written by earlier WebGL releases.
        private static GlobalSave Decode(string json)
        {
            JObject root = JObject.Parse(json);
            if (root["format"] != null)
                return GlobalSave.ImportFileData(JsonUtility.FromJson<GlobalSave.FileData>(json));

            if (root["saveObjects"] is JArray)
            {
                GlobalSave legacy = JsonUtility.FromJson<GlobalSave>(json);
                if (legacy == null) throw new InvalidDataException("Legacy save could not be read.");
                return legacy;
            }

            throw new InvalidDataException("Unrecognized save payload.");
        }

        private static IWebSaveStorage CreateDefaultStorage()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new BrowserStorage();
#else
            return new MemoryWebSaveStorage();
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private sealed class BrowserStorage : IWebSaveStorage
        {
            private bool? available;

            public bool IsAvailable => available ??= NebulaSave_IsAvailable() == 1;
            public string Read(string key) => NebulaSave_Read(key);
            public bool Write(string key, string value) => NebulaSave_Write(key, value) == 1;
            public void Remove(string key) => NebulaSave_Remove(key);

            [DllImport("__Internal")] private static extern int NebulaSave_IsAvailable();
            [DllImport("__Internal")] private static extern string NebulaSave_Read(string key);
            [DllImport("__Internal")] private static extern int NebulaSave_Write(string key, string value);
            [DllImport("__Internal")] private static extern void NebulaSave_Remove(string key);
        }
#endif
    }
}
