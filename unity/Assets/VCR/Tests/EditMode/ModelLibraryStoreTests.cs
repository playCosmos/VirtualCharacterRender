using System;
using System.IO;
using NUnit.Framework;
using VCR.Runtime.Application;

namespace VCR.Tests.Application
{
    // Commercial-readiness regression net for the explicit VRM catalog:
    // bounded absolute-path registration, duplicate/full guards and the
    // manual-backup recovery boundary. Source contract: ModelLibraryStore.cs.
    [TestFixture]
    public sealed class ModelLibraryStoreTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(
                Path.GetTempPath(),
                "vcr-model-library-tests-" + Guid.NewGuid().ToString("N"));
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

        private ModelLibraryStore NewStore(string name = "model-library.v1.json") =>
            new ModelLibraryStore(Path.Combine(_directory, name));

        // TryAdd requires an existing file (requireFile: true), so every
        // registration test materialises a tiny .vrm fixture first.
        private string ExistingVrm(string name)
        {
            var path = Path.Combine(_directory, name);
            File.WriteAllText(path, "vrm-fixture");
            return path;
        }

        [Test]
        public void Constructor_RejectsEmptyPath()
        {
            Assert.Throws<ArgumentException>(
                () => new ModelLibraryStore(""));
            Assert.Throws<ArgumentException>(
                () => new ModelLibraryStore(null));
            Assert.Throws<ArgumentException>(
                () => new ModelLibraryStore("   "));
        }

        [Test]
        public void TryRead_WithoutFileOrBackup_ReturnsEmptyCatalog()
        {
            var store = NewStore();
            Assert.That(store.TryRead(out var entries, out var error), Is.True);
            Assert.That(error, Is.Null);
            Assert.That(entries, Has.Length.EqualTo(0));
        }

        [Test]
        public void TryAdd_RejectsRelativeNonVrmAndMissingPaths()
        {
            // Sequential assertions: this repository's resolved NUnit build
            // does not provide Assert.Multiple (see docs/EDITMODE_TESTS.md).
            var store = NewStore();

            Assert.That(store.TryAdd("models/avatar.vrm", out var relative), Is.False);
            Assert.That(relative, Does.Contain("absolute .vrm"));

            Assert.That(store.TryAdd(ExistingVrm("avatar.fbx"), out var wrongFormat), Is.False);
            Assert.That(wrongFormat, Does.Contain("absolute .vrm"));

            Assert.That(store.TryAdd(
                Path.Combine(_directory, "never-created.vrm"), out var missing), Is.False);
            Assert.That(missing, Does.Contain("does not exist"));

            Assert.That(store.TryAdd(ExistingVrm("bad") + "\u0001.vrm", out var control), Is.False);
            Assert.That(control, Does.Contain("control character"));
        }

        [Test]
        public void TryAdd_RegistersCanonicalAbsolutePathWithVrmFormat()
        {
            var store = NewStore();
            var raw = ExistingVrm("alpha.vrm");

            Assert.That(store.TryAdd(raw, out var error), Is.True, error);

            Assert.That(store.TryRead(out var entries, out _), Is.True);
            Assert.That(entries, Has.Length.EqualTo(1));
            Assert.That(entries[0].Format, Is.EqualTo("vrm"));
            Assert.That(entries[0].Path,
                Is.EqualTo(System.IO.Path.GetFullPath(raw)));
        }

        [Test]
        public void TryAdd_DuplicateIsRejected()
        {
            // Exact-case duplicates are rejected under both the Ordinal
            // (Linux CI) and OrdinalIgnoreCase (Windows) path comparers.
            var store = NewStore();
            var raw = ExistingVrm("alpha.vrm");

            Assert.That(store.TryAdd(raw, out _), Is.True);
            Assert.That(store.TryAdd(raw, out var error), Is.False);
            Assert.That(error, Does.Contain("already registered"));
        }

        [Test]
        public void TryAdd_RejectsWhenLibraryIsFull()
        {
            var store = NewStore();
            for (var i = 0; i < ModelLibraryStore.MaxEntries; i++)
                Assert.That(store.TryAdd(ExistingVrm("m" + i + ".vrm"), out _), Is.True);

            Assert.That(store.TryAdd(ExistingVrm("overflow.vrm"), out var error), Is.False);
            Assert.That(error, Does.Contain("Model library is full"));
        }

        [Test]
        public void MovedModel_RemainsReviewableAndCanBeRegisteredAgain()
        {
            var store = NewStore();
            var oldPath = ExistingVrm("before.vrm");
            var moved = oldPath + ".moved.vrm";
            Assert.That(store.TryAdd(oldPath, out _), Is.True);
            File.Move(oldPath, moved);
            Assert.That(store.TryRead(out var entries, out _), Is.True);
            Assert.That(entries[0].Path, Is.EqualTo(Path.GetFullPath(oldPath)));
            Assert.That(store.TryRemove(oldPath, out _), Is.True);
            Assert.That(store.TryAdd(moved, out _), Is.True);
            Assert.That(store.TryRead(out entries, out _), Is.True);
            Assert.That(entries, Has.Length.EqualTo(1));
            Assert.That(entries[0].Path, Is.EqualTo(Path.GetFullPath(moved)));
        }

        [Test]
        public void TryRemove_DropsCatalogEntryButKeepsModelBytes()
        {
            var store = NewStore();
            var alpha = ExistingVrm("alpha.vrm");
            var beta = ExistingVrm("beta.vrm");
            Assert.That(store.TryAdd(alpha, out _), Is.True);
            Assert.That(store.TryAdd(beta, out _), Is.True);

            Assert.That(store.TryRemove(alpha, out var error), Is.True, error);
            Assert.That(store.TryRead(out var entries, out _), Is.True);
            Assert.That(entries, Has.Length.EqualTo(1));
            Assert.That(entries[0].Path, Is.EqualTo(System.IO.Path.GetFullPath(beta)));

            // Removing a catalog reference never deletes model bytes.
            Assert.That(File.Exists(alpha), Is.True);

            Assert.That(store.TryRemove(alpha, out var missing), Is.False);
            Assert.That(missing, Does.Contain("not registered"));
        }

        [Test]
        public void SecondWrite_RotatesPreviousGenerationIntoBackup()
        {
            var store = NewStore();
            var alpha = ExistingVrm("alpha.vrm");
            Assert.That(store.TryAdd(alpha, out _), Is.True);
            Assert.That(File.Exists(store.FilePath + ".bak"), Is.False);

            Assert.That(store.TryAdd(ExistingVrm("beta.vrm"), out _), Is.True);
            // preserveBackup: true keeps generation one reviewable. JSON
            // escapes backslashes on Windows; mirror that in the comparison.
            var firstPath = System.IO.Path.GetFullPath(alpha).Replace("\\", "\\\\");
            Assert.That(File.ReadAllText(store.FilePath + ".bak"),
                Does.Contain(firstPath));
        }

        [Test]
        public void MissingPrimaryWithExistingBackup_BlocksAutomaticCreation()
        {
            var store = NewStore();
            Assert.That(store.TryAdd(ExistingVrm("alpha.vrm"), out _), Is.True);
            Assert.That(store.TryAdd(ExistingVrm("beta.vrm"), out _), Is.True);
            File.Delete(store.FilePath);

            Assert.That(store.TryRead(out _, out var error), Is.False);
            Assert.That(error, Does.Contain("Restore/review the backup manually"));
        }

        [Test]
        public void FutureVersionDocument_IsProtectedAndPreserved()
        {
            var store = NewStore();
            const string futureJson = "{\"Version\": 2, \"Entries\": []}";
            File.WriteAllText(store.FilePath, futureJson);

            Assert.That(store.TryRead(out _, out var error), Is.False);
            Assert.That(error, Does.Contain("newer than supported"));
            Assert.That(File.ReadAllText(store.FilePath), Is.EqualTo(futureJson));
        }

        [Test]
        public void HandWrittenDocumentWithNonVrmFormat_IsRejected()
        {
            var store = NewStore();
            var raw = System.IO.Path.GetFullPath(ExistingVrm("alpha.vrm"));
            File.WriteAllText(store.FilePath,
                "{\"Version\": 1, \"Entries\": [{\"Path\": \"" +
                raw.Replace("\\", "\\\\") + "\", \"Format\": \"fbx\"}]}");

            Assert.That(store.TryRead(out _, out var error), Is.False);
            Assert.That(error, Does.Contain("invalid, noncanonical or duplicate"));
        }
    }
}