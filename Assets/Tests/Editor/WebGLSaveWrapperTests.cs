using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NebulaSoft.Tests
{
    public sealed class WebGLSaveWrapperTests
    {
        private const string Key = "game_save";
        private FakeStorage storage;
        private WebGLSaveWrapper wrapper;

        [SetUp]
        public void SetUp()
        {
            storage = new FakeStorage();
            wrapper = new WebGLSaveWrapper(storage);
            wrapper.Init("game");
        }

        [Test]
        public void Save_UsesNativeEnvelope_AndKeepsLastExitTime()
        {
            GlobalSave written = Create(5, updateExitTime: true);
            wrapper.Save(written, "save");

            Assert.That(storage.Read(Key), Does.Contain("\"format\":\"NebulaSoft.Save\""));
            GlobalSave loaded = Load();
            Assert.That(loaded.GetSaveObject<SimpleIntSave>("amount").Value, Is.EqualTo(5));
            Assert.That(loaded.LastExitTime, Is.EqualTo(written.LastExitTime));
            Assert.That(loaded.LastExitTime, Is.Not.EqualTo(default(DateTime)));
        }

        [Test]
        public void LegacyWebGLPayload_StillLoads()
        {
            // Earlier releases wrote JsonUtility.ToJson(GlobalSave) under the same key.
            storage.Write(Key, JsonUtility.ToJson(Create(9)));
            Assert.That(Load().GetSaveObject<SimpleIntSave>("amount").Value, Is.EqualTo(9));
        }

        [Test]
        public void MissingSave_StartsEmpty()
        {
            Assert.That(Load().GetSaveObject<SimpleIntSave>("amount").Value, Is.Zero);
            Assert.That(wrapper.IsWriteBlocked("save"), Is.False);
        }

        [Test]
        public void DamagedPrimary_RecoversFromBackup()
        {
            wrapper.Save(Create(10), "save");
            wrapper.Save(Create(20), "save");
            storage.Write(Key, "{\"format\":\"NebulaSoft.Save\",\"entr");

            LogAssert.Expect(LogType.Warning, new Regex("Recovered save from backup"));
            Assert.That(Load().GetSaveObject<SimpleIntSave>("amount").Value, Is.EqualTo(10));
            Assert.That(wrapper.IsWriteBlocked("save"), Is.False);
        }

        [Test]
        public void DamagedPrimaryAndBackup_BlockWritesAndKeepEvidence()
        {
            storage.Write(Key, "primary evidence");
            storage.Write(Key + ".bak", "backup evidence");

            Assert.Throws<IOException>(() => wrapper.Load("save"));
            Assert.That(wrapper.IsWriteBlocked("save"), Is.True);
            Assert.Throws<IOException>(() => wrapper.Save(Create(1), "save"));
            Assert.That(storage.Read(Key), Is.EqualTo("primary evidence"));
            Assert.That(storage.Read(Key + ".bak"), Is.EqualTo("backup evidence"));

            wrapper.Delete("save");
            Assert.That(wrapper.IsWriteBlocked("save"), Is.False);
            wrapper.Save(Create(1), "save");
            Assert.That(Load().GetSaveObject<SimpleIntSave>("amount").Value, Is.EqualTo(1));
        }

        [Test]
        public void NewerSaveFormat_IsNotOverwritten()
        {
            string future = "{\"format\":\"NebulaSoft.Save\",\"version\":2,\"schemaVersion\":2,\"gameTime\":0,\"lastExitTime\":0,\"entries\":[]}";
            storage.Write(Key, future);

            Assert.Throws<NotSupportedException>(() => wrapper.Load("save"));
            Assert.Throws<IOException>(() => wrapper.Save(Create(1), "save"));
            Assert.That(storage.Read(Key), Is.EqualTo(future));
        }

        [Test]
        public void UnavailableStorage_KeepsProgressForTheSession()
        {
            storage.Available = false;
            LogAssert.Expect(LogType.Warning, new Regex("Browser storage is unavailable"));

            wrapper.Save(Create(7), "save");

            Assert.That(wrapper.IsUsingSessionFallback, Is.True);
            Assert.That(storage.Writes, Is.Zero);
            Assert.That(Load().GetSaveObject<SimpleIntSave>("amount").Value, Is.EqualTo(7));
        }

        [Test]
        public void RejectedWrite_IsReportedToTheCaller()
        {
            storage.RejectWrites = true;
            Assert.Throws<IOException>(() => wrapper.Save(Create(3), "save"));
        }

        [Test]
        public void KeysKeepTheReleasedPrefixFormat()
        {
            wrapper.Init("puzzle");
            wrapper.Save(Create(2), "save");
            Assert.That(storage.Read("puzzle_save"), Is.Not.Null);
        }

        private GlobalSave Load()
        {
            GlobalSave loaded = wrapper.Load("save");
            loaded.Init(0);
            return loaded;
        }

        private static GlobalSave Create(int value, bool updateExitTime = false)
        {
            var global = new GlobalSave();
            global.Init(0);
            global.GetSaveObject<SimpleIntSave>("amount").Value = value;
            global.Flush(updateExitTime);
            return global;
        }

        private sealed class FakeStorage : IWebSaveStorage
        {
            private readonly MemoryWebSaveStorage inner = new MemoryWebSaveStorage();
            public bool Available = true, RejectWrites;
            public int Writes;

            public bool IsAvailable => Available;
            public string Read(string key) => inner.Read(key);
            public bool Write(string key, string value)
            {
                if (RejectWrites) return false;
                Writes++;
                return inner.Write(key, value);
            }
            public void Remove(string key) => inner.Remove(key);
        }
    }
}
