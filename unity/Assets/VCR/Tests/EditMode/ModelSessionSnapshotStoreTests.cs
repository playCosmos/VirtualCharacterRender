using System;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using VCR.Runtime.Application;

namespace VCR.Tests.Application
{
    // Commercial-readiness regression net for the operator-triggered session
    // checkpoint: empty-profile semantics, damaged-document abort gate,
    // reference reviewability and read-only backup preview. Source contract:
    // ModelSessionSnapshotStore.cs.
    [TestFixture]
    public sealed class ModelSessionSnapshotStoreTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(
                Path.GetTempPath(),
                "vcr-session-snapshot-tests-" + Guid.NewGuid().ToString("N"));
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

        private ModelSessionSnapshotStore NewStore(string name = "model-session.v1.json") =>
            new ModelSessionSnapshotStore(Path.Combine(_directory, name));

        [Test]
        public void Constructor_RejectsEmptyPath()
        {
            Assert.Throws<ArgumentException>(
                () => new ModelSessionSnapshotStore(""));
            Assert.Throws<ArgumentException>(
                () => new ModelSessionSnapshotStore(null));
            Assert.Throws<ArgumentException>(
                () => new ModelSessionSnapshotStore("   "));
        }

        [Test]
        public void TryRead_WithoutFileOrBackup_IsAnEmptyProfile()
        {
            var store = NewStore();
            Assert.That(store.TryRead(out var snapshot, out var error), Is.True);
            Assert.That(error, Is.Null);
            // A brand-new profile is a null snapshot, never an empty record.
            Assert.That(snapshot, Is.Null);
        }

        [Test]
        public void TrySaveExplicitCheckpoint_RecordsOperatorMetadataAndRoundTrips()
        {
            var store = NewStore();
            // Referenced files need NOT exist: the checkpoint records state,
            // it never opens or enumerates the model ("Never open or
            // enumerate" contract). Use a path inside a missing subfolder.
            var remembered = Path.Combine(_directory, "models", "ghost.vrm");

            Assert.That(store.TrySaveExplicitCheckpoint(remembered, "", out var error),
                Is.True, error);

            Assert.That(store.TryRead(out var snapshot, out _), Is.True);
            Assert.That(snapshot.Version, Is.EqualTo(ModelSessionSnapshotStore.CurrentVersion));
            Assert.That(snapshot.CaptureReason, Is.EqualTo("operator"));
            Assert.That(snapshot.RememberedFormat, Is.EqualTo("vrm"));
            Assert.That(snapshot.RememberedPath,
                Is.EqualTo(System.IO.Path.GetFullPath(remembered)));
            // Empty active path is a valid no-model record.
            Assert.That(snapshot.ActivePath, Is.Empty);
            Assert.That(snapshot.ActiveFormat, Is.Empty);
            Assert.That(DateTime.TryParse(
                snapshot.CapturedUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out _), Is.True);
        }

        [Test]
        public void TrySaveExplicitCheckpoint_RejectsNonVrmAndControlCharacterPaths()
        {
            var store = NewStore();

            Assert.That(store.TrySaveExplicitCheckpoint("models/avatar.fbx", "", out var wrongFormat),
                Is.False);
            Assert.That(wrongFormat, Does.Contain("absolute VRM paths only"));

            Assert.That(store.TrySaveExplicitCheckpoint(
                Path.Combine(_directory, "a") + "\u0001.vrm", "", out var control), Is.False);
            Assert.That(control, Does.Contain("control character"));
        }

        [Test]
        public void TrySaveExplicitCheckpoint_AbortsOnDamagedDocumentWithoutOverwriting()
        {
            var store = NewStore();
            const string garbage = "{{{ damaged checkpoint";
            File.WriteAllText(store.FilePath, garbage);

            // The TryRead gate runs before any write: the damaged document
            // is preserved for diagnosis instead of being replaced.
            Assert.That(store.TrySaveExplicitCheckpoint(
                Path.Combine(_directory, "alpha.vrm"), "", out var error), Is.False);
            Assert.That(error, Does.Contain("Session"));
            Assert.That(File.ReadAllText(store.FilePath), Is.EqualTo(garbage));
        }

        [Test]
        public void TrySaveExplicitCheckpoint_AbortsOnFutureVersionDocument()
        {
            var store = NewStore();
            const string futureJson = "{\"Version\": 2}";
            File.WriteAllText(store.FilePath, futureJson);

            Assert.That(store.TrySaveExplicitCheckpoint(
                Path.Combine(_directory, "alpha.vrm"), "", out _), Is.False);
            // A future snapshot is never downgraded automatically.
            Assert.That(File.ReadAllText(store.FilePath), Is.EqualTo(futureJson));
        }

        [Test]
        public void TryRead_RejectsHandWrittenDocumentWithForeignCaptureReason()
        {
            var store = NewStore();
            File.WriteAllText(store.FilePath,
                "{\"Version\": 1, \"RememberedFormat\": \"\", \"RememberedPath\": \"\"," +
                " \"ActiveFormat\": \"\", \"ActivePath\": \"\"," +
                " \"CaptureReason\": \"auto\", \"CapturedUtc\": \"2026-12-18T00:00:00.0000000Z\"}");

            Assert.That(store.TryRead(out _, out var error), Is.False);
            Assert.That(error, Does.Contain("invalid references or metadata"));
        }

        [Test]
        public void TryRead_RejectsOversizedDocument()
        {
            var store = NewStore();
            // MaxBytes is 32 KiB; exceed it with a bounded filler field that
            // JsonUtility would otherwise ignore.
            var padding = new string('x', 33 * 1024);
            File.WriteAllText(store.FilePath,
                "{\"Version\": 1, \"Padding\": \"" + padding + "\"}");

            Assert.That(store.TryRead(out _, out var error), Is.False);
            Assert.That(error, Does.Contain("too large"));
        }

        [Test]
        public void SecondCheckpoint_RotatesFirstIntoBackup_ReadOnlyPreview()
        {
            var store = NewStore();
            var first = Path.Combine(_directory, "first.vrm");
            var second = Path.Combine(_directory, "second.vrm");

            Assert.That(store.TrySaveExplicitCheckpoint(first, "", out _), Is.True);
            Assert.That(store.TrySaveExplicitCheckpoint(second, "", out _), Is.True);

            // The primary holds the newest checkpoint; generation one stays
            // reviewable as .bak (preserveBackup: true).
            Assert.That(store.TryRead(out var current, out _), Is.True);
            Assert.That(current.RememberedPath,
                Is.EqualTo(System.IO.Path.GetFullPath(second)));

            Assert.That(store.TryReadBackup(out var backup, out var error), Is.True, error);
            Assert.That(backup.RememberedPath,
                Is.EqualTo(System.IO.Path.GetFullPath(first)));

            // The preview never modifies the primary.
            Assert.That(store.TryRead(out _, out _), Is.True);
        }

        [Test]
        public void TryReadBackup_WithoutAnyBackup_FailsClosed()
        {
            var store = NewStore();
            Assert.That(store.TrySaveExplicitCheckpoint(
                Path.Combine(_directory, "alpha.vrm"), "", out _), Is.True);

            // A single checkpoint has no previous generation to preview.
            Assert.That(store.TryReadBackup(out _, out var error), Is.False);
            Assert.That(error, Does.Contain("does not exist"));
        }

        [Test]
        public void MissingPrimaryWithExistingBackup_IsNotAnEmptySession()
        {
            var store = NewStore();
            Assert.That(store.TrySaveExplicitCheckpoint(
                Path.Combine(_directory, "first.vrm"), "", out _), Is.True);
            Assert.That(store.TrySaveExplicitCheckpoint(
                Path.Combine(_directory, "second.vrm"), "", out _), Is.True);
            File.Delete(store.FilePath);

            // An interrupted/edited profile must not be read as empty.
            Assert.That(store.TryRead(out _, out var error), Is.False);
            Assert.That(error, Does.Contain("Inspect the backup before any new checkpoint"));

            // And a new checkpoint aborts until the operator inspects it.
            Assert.That(store.TrySaveExplicitCheckpoint(
                Path.Combine(_directory, "third.vrm"), "", out _), Is.False);
        }
    }
}