using System;
using System.IO;
using NUnit.Framework;
using VCR.Runtime.EventRuntime;
using VCR.Runtime.EventRuntime.Unity;

namespace VCR.Tests.EventRuntime
{
    // Commercial-readiness regression net for the bounded event-rule
    // persistence contract (U1 Events dock Save/Reload). Source contract:
    // EventRuntimeConfigurationStore.cs.
    [TestFixture]
    public sealed class EventRuntimeConfigurationStoreTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(
                Path.GetTempPath(),
                "vcr-event-config-tests-" + Guid.NewGuid().ToString("N"));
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

        private EventRuntimeConfigurationStore NewStore(string name = "event-rules.json") =>
            new EventRuntimeConfigurationStore(Path.Combine(_directory, name));

        private static EventRuntimeRule[] SampleRules() => new[]
        {
            new EventRuntimeRule
            {
                Id = "alpha-rule",
                Enabled = false,
                CooldownSeconds = 1.5
            },
            new EventRuntimeRule
            {
                Id = "beta-rule",
                Enabled = true,
                RateLimitMaxExecutions = 7
            }
        };

        [Test]
        public void Constructor_RejectsEmptyPath()
        {
            Assert.Throws<ArgumentException>(
                () => new EventRuntimeConfigurationStore(""));
            Assert.Throws<ArgumentException>(
                () => new EventRuntimeConfigurationStore(null));
            Assert.Throws<ArgumentException>(
                () => new EventRuntimeConfigurationStore("   "));
        }

        [Test]
        public void TryLoad_WithoutFile_ReturnsDefaultsAndNoError()
        {
            var store = NewStore();
            Assert.That(store.TryLoad(
                out var rules, out var maxCommands, out var error), Is.True);
            Assert.That(error, Is.Null);
            Assert.That(rules, Has.Length.EqualTo(0));
            Assert.That(maxCommands, Is.EqualTo(32));
        }

        [Test]
        public void Save_Load_RoundTrip_PreservesRulesAndLimit()
        {
            var store = NewStore();
            Assert.That(store.TrySave(
                SampleRules(), 50, out _), Is.True);

            var reloaded = NewStore();
            Assert.That(reloaded.TryLoad(
                out var rules, out var maxCommands, out var error), Is.True, error);
            Assert.That(rules, Has.Length.EqualTo(2));
            Assert.That(rules[0].Id, Is.EqualTo("alpha-rule"));
            Assert.That(rules[0].Enabled, Is.False);
            Assert.That(rules[0].CooldownSeconds, Is.EqualTo(1.5));
            Assert.That(rules[1].Id, Is.EqualTo("beta-rule"));
            Assert.That(rules[1].RateLimitMaxExecutions, Is.EqualTo(7));
            Assert.That(maxCommands, Is.EqualTo(50));
        }

        [Test]
        public void MaxCommands_ClampedToSupportedRangeOnSaveAndLoad()
        {
            var high = NewStore("high.json");
            Assert.That(high.TrySave(SampleRules(), 999, out _), Is.True);
            Assert.That(NewStore("high.json").TryLoad(
                out _, out var loadedHigh, out _), Is.True);
            Assert.That(loadedHigh, Is.EqualTo(256));

            var low = NewStore("low.json");
            Assert.That(low.TrySave(SampleRules(), -3, out _), Is.True);
            Assert.That(NewStore("low.json").TryLoad(
                out _, out var loadedLow, out _), Is.True);
            Assert.That(loadedLow, Is.EqualTo(1));
        }

        [Test]
        public void CorruptFile_FailsClosedWithoutOverwriting()
        {
            var store = NewStore();
            const string garbage = "{{{ not json at all";
            File.WriteAllText(store.Path, garbage);

            Assert.That(store.TryLoad(out _, out _, out var error), Is.False);
            Assert.That(error, Does.Contain("Event runtime configuration"));
            // A corrupt file is never silently replaced by a load.
            Assert.That(File.ReadAllText(store.Path), Is.EqualTo(garbage));
        }

        [Test]
        public void FutureVersion_RejectedAndPreserved()
        {
            var store = NewStore();
            const string futureJson =
                "{\"Version\": 2, \"MaxCommandsPerEvent\": 32, \"Rules\": []}";
            File.WriteAllText(store.Path, futureJson);

            Assert.That(store.TryLoad(out _, out _, out var error), Is.False);
            Assert.That(error, Does.Contain("newer than supported version 1"));
            Assert.That(File.ReadAllText(store.Path), Is.EqualTo(futureJson));
        }

        [Test]
        public void OldVersion_RejectedWithoutMigrationPath()
        {
            var store = NewStore();
            File.WriteAllText(store.Path,
                "{\"Version\": 0, \"MaxCommandsPerEvent\": 32, \"Rules\": []}");

            Assert.That(store.TryLoad(out _, out _, out var error), Is.False);
            Assert.That(error, Does.Contain("unsupported and has no migration path"));
        }

        [Test]
        public void Save_OversizedRuleSet_RejectedBeforeWritingDisk()
        {
            var store = NewStore();
            var rules = new EventRuntimeRule[EventRuntimeRuleSetBounds.MaxRules + 1];
            for (var i = 0; i < rules.Length; i++)
                rules[i] = new EventRuntimeRule { Id = "rule-" + i };

            Assert.That(store.TrySave(rules, 32, out var error), Is.False);
            Assert.That(error, Does.Contain("limit is " + EventRuntimeRuleSetBounds.MaxRules));
            // Bounds validation runs before any disk write.
            Assert.That(File.Exists(store.Path), Is.False);
        }
    }
}