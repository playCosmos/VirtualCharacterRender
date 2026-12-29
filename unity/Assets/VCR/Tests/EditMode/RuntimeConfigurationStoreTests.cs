using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using VCR.Runtime.Application;
using VCR.Runtime.Scene;

namespace VCR.Tests.Application
{
    // Commercial-readiness regression net for the versioned runtime
    // configuration persistence contract (M1: first-run, corruption and
    // backup recovery). Source contract: RuntimeConfigurationStore.cs.
    [TestFixture]
    public sealed class RuntimeConfigurationStoreTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(
                Path.GetTempPath(),
                "vcr-runtime-config-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (Directory.Exists(_directory))
                    Directory.Delete(_directory, recursive: true);
            }
            catch (Exception)
            {
                // Best-effort cleanup; the next run uses a fresh directory.
            }
        }

        private RuntimeConfigurationStore NewStore(string name = "runtime-config.json") =>
            new RuntimeConfigurationStore(Path.Combine(_directory, name));

        private static string EnvelopeJson(int version) =>
            JsonUtility.ToJson(new RuntimeConfigurationEnvelope
            {
                Version = version,
                Scene = SceneRuntimeConfiguration.Default
            });

        [Test]
        public void BlockedParent_PreservesBytesAndAllowsRetry()
        {
            var blocker = Path.Combine(_directory, "blocked");
            File.WriteAllText(blocker, "keep");
            var store = NewStore(Path.Combine("blocked", "config.json"));
            Assert.That(store.TrySave(SceneRuntimeConfiguration.Default, out var error), Is.False);
            Assert.That(error, Is.Not.Null.And.Not.Empty);
            Assert.That(File.ReadAllText(blocker), Is.EqualTo("keep"));
            File.Delete(blocker);
            Directory.CreateDirectory(blocker);
            Assert.That(store.TrySave(SceneRuntimeConfiguration.Default, out var retry), Is.True, retry);
            Assert.That(store.TryLoad(out _, out _), Is.True);
        }

        [Test]
        public void Constructor_RejectsEmptyPath()
        {
            Assert.Throws<ArgumentException>(
                () => new RuntimeConfigurationStore(""));
            Assert.Throws<ArgumentException>(
                () => new RuntimeConfigurationStore(null));
            Assert.Throws<ArgumentException>(
                () => new RuntimeConfigurationStore("   "));
        }

        [Test]
        public void TryLoad_WithoutAnyFile_SucceedsWithDefaultsAndNoWarning()
        {
            var store = NewStore();
            Assert.That(store.TryLoad(
                out var configuration, out var error), Is.True);
            Assert.That(error, Is.Null);
            Assert.That(store.LastLoadWarning, Is.Null);
            Assert.That(JsonUtility.ToJson(configuration),
                Is.EqualTo(JsonUtility.ToJson(SceneRuntimeConfiguration.Default)));
        }

        [Test]
        public void Save_Load_RoundTrip_IsStable()
        {
            var source = NewStore("source.json");
            Assert.That(source.TrySave(
                SceneRuntimeConfiguration.Default, out _), Is.True);

            var reader = new RuntimeConfigurationStore(
                Path.Combine(_directory, "source.json"));
            Assert.That(reader.TryLoad(out var configuration, out _), Is.True);

            var copy = NewStore("copy.json");
            Assert.That(copy.TrySave(configuration, out _), Is.True);

            // Re-saving through load must reproduce byte-identical JSON.
            Assert.That(File.ReadAllText(source.Path),
                Is.EqualTo(File.ReadAllText(copy.Path)));
        }

        [Test]
        public void CorruptPrimary_RecoversFromBackup_PreservesOriginalBytes()
        {
            var store = NewStore();
            Assert.That(store.TrySave(SceneRuntimeConfiguration.Default, out _), Is.True);
            // The second save rotates generation one into .bak.
            Assert.That(store.TrySave(SceneRuntimeConfiguration.Default, out _), Is.True);
            Assert.That(File.Exists(store.Path + ".bak"), Is.True);

            const string garbage = "{{{ not json at all";
            File.WriteAllText(store.Path, garbage);

            Assert.That(store.TryLoad(out _, out var error), Is.True, error);
            Assert.That(store.LastLoadWarning, Does.Contain(".bak"));
            // The unreadable primary is preserved verbatim for diagnosis.
            Assert.That(File.ReadAllText(store.Path), Is.EqualTo(garbage));
        }

        [Test]
        public void CorruptPrimaryAndBackup_FailsClosedWithoutOverwritingEither()
        {
            var store = NewStore();
            File.WriteAllText(store.Path, "primary garbage");
            File.WriteAllText(store.Path + ".bak", "backup garbage");

            Assert.That(store.TryLoad(out _, out var error), Is.False);
            Assert.That(error, Does.Contain("Previous backup also failed"));
            Assert.That(File.ReadAllText(store.Path), Is.EqualTo("primary garbage"));
            Assert.That(File.ReadAllText(store.Path + ".bak"), Is.EqualTo("backup garbage"));
        }

        [Test]
        public void FutureVersionPrimary_DoesNotDowngradeToValidBackup()
        {
            var store = NewStore();
            Assert.That(store.TrySave(SceneRuntimeConfiguration.Default, out _), Is.True);
            Assert.That(store.TrySave(SceneRuntimeConfiguration.Default, out _), Is.True);

            File.WriteAllText(store.Path, EnvelopeJson(version: 2));
            var primaryBefore = File.ReadAllText(store.Path);

            Assert.That(store.TryLoad(out _, out var error), Is.False);
            Assert.That(error, Does.Contain("newer than supported"));
            // A future-version file must remain untouched, not replaced by .bak.
            Assert.That(File.ReadAllText(store.Path), Is.EqualTo(primaryBefore));
        }

        [Test]
        public void MissingPrimary_LoadsValidBackup_FlagsRepairThenExplicitSaveClearsIt()
        {
            var store = NewStore();
            Assert.That(store.TrySave(SceneRuntimeConfiguration.Default, out _), Is.True);
            Assert.That(store.TrySave(SceneRuntimeConfiguration.Default, out _), Is.True);
            File.Delete(store.Path);

            Assert.That(store.TryLoad(out _, out var error), Is.True, error);
            Assert.That(store.LastLoadWarning, Does.Contain("primary file is missing"));

            // An explicit save after recovery refreshes both generations.
            Assert.That(store.TrySave(SceneRuntimeConfiguration.Default, out _), Is.True);
            Assert.That(store.LastLoadWarning, Is.Null);
            Assert.That(File.Exists(store.Path), Is.True);
            Assert.That(File.ReadAllText(store.Path + ".bak"), Does.Contain("\"Version\": 1"));

            var fresh = NewStore();
            Assert.That(fresh.TryLoad(out _, out _), Is.True);
            Assert.That(fresh.LastLoadWarning, Is.Null);
        }

        [Test]
        public void OversizedPrimary_FailsClosed()
        {
            var store = NewStore();
            // The store limit is 4 MiB; exceed it with a bounded filler.
            using (var stream = new FileStream(store.Path, FileMode.Create, FileAccess.Write))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                var chunk = new string('x', 64 * 1024);
                for (var i = 0; i < 64 + 1; i++)
                    writer.Write(chunk); // > 4 MiB
            }

            Assert.That(store.TryLoad(out _, out var error), Is.False);
            Assert.That(error, Does.Contain("too large"));
        }
    }
}