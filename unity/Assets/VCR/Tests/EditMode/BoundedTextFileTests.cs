using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using VCR.Runtime.Core;

namespace VCR.Tests.Core
{
    // Commercial-readiness regression net for the bounded persistence
    // primitive every versioned store (configuration, event rules, model
    // session, layout) is built on. Source contract: BoundedTextFile.cs.
    [TestFixture]
    public sealed class BoundedTextFileTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(
                Path.GetTempPath(),
                "vcr-bounded-text-file-tests-" + Guid.NewGuid().ToString("N"));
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

        private string PathInDirectory(string name) =>
            System.IO.Path.Combine(_directory, name);

        [Test]
        public void TryReadUtf8_RequiresPathAndPositiveLimit()
        {
            Assert.That(BoundedTextFile.TryReadUtf8(
                "  ", 64, out _, out var error), Is.False);
            Assert.That(error, Does.Contain("required"));

            File.WriteAllText(PathInDirectory("a.txt"), "x");
            Assert.That(BoundedTextFile.TryReadUtf8(
                PathInDirectory("a.txt"), 0, out _, out error), Is.False);
            Assert.That(error, Does.Contain("positive"));
        }

        [Test]
        public void TryReadUtf8_MissingFileFailsClosed()
        {
            Assert.That(BoundedTextFile.TryReadUtf8(
                PathInDirectory("missing.txt"), 64, out var text, out var error),
                Is.False);
            Assert.That(text, Is.Null);
            Assert.That(error, Does.Contain("read failed"));
        }

        [Test]
        public void TryReadUtf8_RejectsOversizedFile()
        {
            File.WriteAllText(PathInDirectory("big.txt"), new string('x', 128));
            Assert.That(BoundedTextFile.TryReadUtf8(
                PathInDirectory("big.txt"), 64, out _, out var error), Is.False);
            Assert.That(error, Does.Contain("too large"));
        }

        [Test]
        public void TryReadUtf8_StripsBomAndPreservesKoreanText()
        {
            var bytes = new byte[]
            {
                0xef, 0xbb, 0xbf
            }.Concat(Encoding.UTF8.GetBytes("한글 설정")).ToArray();
            File.WriteAllBytes(PathInDirectory("bom.txt"), bytes);

            Assert.That(BoundedTextFile.TryReadUtf8(
                PathInDirectory("bom.txt"), 4096, out var text, out _), Is.True);
            Assert.That(text, Is.EqualTo("한글 설정"));
        }

        [Test]
        public void TryReadUtf8_RejectsInvalidUtf8Bytes()
        {
            File.WriteAllBytes(PathInDirectory("bad.txt"),
                new byte[] { 0xff, 0xfe, 0x41 });
            Assert.That(BoundedTextFile.TryReadUtf8(
                PathInDirectory("bad.txt"), 4096, out _, out var error), Is.False);
            Assert.That(error, Does.Contain("read failed"));
        }

        [Test]
        public void TryValidateUtf8Size_CountsUtf8BytesNotCharacters()
        {
            // "한글" is two characters but six UTF-8 bytes.
            Assert.That(BoundedTextFile.TryValidateUtf8Size(
                "한글", 5, out var error), Is.False);
            Assert.That(error, Does.Contain("too large"));

            Assert.That(BoundedTextFile.TryValidateUtf8Size(
                "한글", 6, out _), Is.True);
        }

        [Test]
        public void TryValidateUtf8Size_RejectsNullAndNonPositiveLimit()
        {
            Assert.That(BoundedTextFile.TryValidateUtf8Size(
                null, 64, out var error), Is.False);
            Assert.That(error, Does.Contain("required"));

            Assert.That(BoundedTextFile.TryValidateUtf8Size(
                "x", -1, out error), Is.False);
            Assert.That(error, Does.Contain("positive"));
        }

        [Test]
        public void TryWriteUtf8Atomic_CreatesFileAndParentDirectories()
        {
            var path = PathInDirectory(Path.Combine("nested", "deep", "a.json"));
            Assert.That(BoundedTextFile.TryWriteUtf8Atomic(
                path, "{\"v\":1}", 4096, out _), Is.True);
            Assert.That(File.ReadAllText(path), Is.EqualTo("{\"v\":1}"));
            Assert.That(File.Exists(path + ".tmp"), Is.False);
            Assert.That(File.Exists(path + ".bak"), Is.False);
        }

        [Test]
        public void TryWriteUtf8Atomic_OverwriteDropsPreviousBackupByDefault()
        {
            var path = PathInDirectory("a.json");
            Assert.That(BoundedTextFile.TryWriteUtf8Atomic(
                path, "first", 4096, out _), Is.True);
            Assert.That(BoundedTextFile.TryWriteUtf8Atomic(
                path, "second", 4096, out _), Is.True);

            Assert.That(File.ReadAllText(path), Is.EqualTo("second"));
            Assert.That(File.Exists(path + ".bak"), Is.False);
        }

        [Test]
        public void TryWriteUtf8Atomic_PreserveBackupKeepsPreviousGeneration()
        {
            var path = PathInDirectory("a.json");
            Assert.That(BoundedTextFile.TryWriteUtf8Atomic(
                path, "first", 4096, out _), Is.True);
            Assert.That(BoundedTextFile.TryWriteUtf8Atomic(
                path, "second", 4096, out _, preserveBackup: true), Is.True);

            Assert.That(File.ReadAllText(path), Is.EqualTo("second"));
            Assert.That(File.ReadAllText(path + ".bak"), Is.EqualTo("first"));
        }

        [Test]
        public void TryWriteUtf8Atomic_RejectsOversizedContentWithoutTouchingDisk()
        {
            var path = PathInDirectory("a.json");
            File.WriteAllText(path, "original");

            Assert.That(BoundedTextFile.TryWriteUtf8Atomic(
                path, new string('x', 128), 64, out var error), Is.False);
            Assert.That(error, Does.Contain("too large"));
            Assert.That(File.ReadAllText(path), Is.EqualTo("original"));
            Assert.That(File.Exists(path + ".tmp"), Is.False);
        }
    }
}