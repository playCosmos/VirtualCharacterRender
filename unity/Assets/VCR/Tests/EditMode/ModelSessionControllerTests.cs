using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VCR.Runtime.Application;

namespace VCR.Tests.Application
{
    // Commercial-readiness regression net for the UI-independent remembered
    // VRM session policy (U2): success-only persistence, explicit unload and
    // CLI precedence. Source contract: ModelSessionController.cs.
    [TestFixture]
    public sealed class ModelSessionControllerTests
    {
        private string _key;
        private bool _hadKey;
        private string _oldValue;

        [SetUp]
        public void SetUp()
        {
            _key = ModelSessionController.PreferenceKey;
            _hadKey = PlayerPrefs.HasKey(_key);
            _oldValue = _hadKey ? PlayerPrefs.GetString(_key) : null;
            PlayerPrefs.DeleteKey(_key);
        }

        [TearDown]
        public void TearDown()
        {
            if (_hadKey)
                PlayerPrefs.SetString(_key, _oldValue);
            else
                PlayerPrefs.DeleteKey(_key);
            PlayerPrefs.Save();
        }

        private static string TempVrmPath(string name = "avatar.vrm") =>
            System.IO.Path.Combine(System.IO.Path.GetTempPath(), name);

        [Test]
        public void EvaluateRestore_ExplicitStartupModelWinsOverEverything()
        {
            Assert.That(ModelSessionController.EvaluateRestore(
                rememberedPath: TempVrmPath(),
                explicitStartupModel: true,
                alreadyActive: true,
                fileExists: true),
                Is.EqualTo(RememberedModelRestoreDecision.ExplicitStartupModel));
        }

        [Test]
        public void EvaluateRestore_AlreadyActiveBeforePathChecks()
        {
            Assert.That(ModelSessionController.EvaluateRestore(
                rememberedPath: "",
                explicitStartupModel: false,
                alreadyActive: true,
                fileExists: false),
                Is.EqualTo(RememberedModelRestoreDecision.AlreadyActive));
        }

        [Test]
        public void EvaluateRestore_EmptyPathIsNoPreference()
        {
            foreach (var path in new[] { null, "", "   " })
            {
                Assert.That(ModelSessionController.EvaluateRestore(
                    path, false, false, fileExists: true),
                    Is.EqualTo(RememberedModelRestoreDecision.NoPreference));
            }
        }

        [Test]
        public void EvaluateRestore_NonVrmExtensionIsUnsupported()
        {
            Assert.That(ModelSessionController.EvaluateRestore(
                "models/avatar.fbx", false, false, fileExists: true),
                Is.EqualTo(RememberedModelRestoreDecision.UnsupportedFormat));

            Assert.That(ModelSessionController.EvaluateRestore(
                "models/avatar", false, false, fileExists: true),
                Is.EqualTo(RememberedModelRestoreDecision.UnsupportedFormat));
        }

        [Test]
        public void EvaluateRestore_UppercaseVrmExtensionIsAccepted()
        {
            Assert.That(ModelSessionController.EvaluateRestore(
                "MODELS/Avatar.VRM", false, false, fileExists: true),
                Is.EqualTo(RememberedModelRestoreDecision.RestoreVrm));
        }

        [Test]
        public void EvaluateRestore_MissingFileIsReportedSeparately()
        {
            Assert.That(ModelSessionController.EvaluateRestore(
                "models/avatar.vrm", false, false, fileExists: false),
                Is.EqualTo(RememberedModelRestoreDecision.MissingFile));
        }

        [Test]
        public void RememberSuccessfulManualLoad_WritesTheV1PreferenceKey()
        {
            ModelSessionController.RememberSuccessfulManualLoad("models/avatar.vrm");
            Assert.That(PlayerPrefs.GetString(_key), Is.EqualTo("models/avatar.vrm"));
            Assert.That(ModelSessionController.RememberedPath,
                Is.EqualTo("models/avatar.vrm"));
        }

        [Test]
        public void RememberSuccessfulManualLoad_RejectsNonVrmAndEmptyPaths()
        {
            Assert.Throws<ArgumentException>(() =>
                ModelSessionController.RememberSuccessfulManualLoad(null));
            Assert.Throws<ArgumentException>(() =>
                ModelSessionController.RememberSuccessfulManualLoad("  "));
            Assert.Throws<ArgumentException>(() =>
                ModelSessionController.RememberSuccessfulManualLoad("models/avatar.fbx"));

            // A rejected write must not leave a phantom remembered model.
            Assert.That(PlayerPrefs.HasKey(_key), Is.False);
        }

        [Test]
        public void ForgetOnExplicitUnload_RemovesTheKey()
        {
            ModelSessionController.RememberSuccessfulManualLoad("models/avatar.vrm");
            ModelSessionController.ForgetOnExplicitUnload();
            Assert.That(PlayerPrefs.HasKey(_key), Is.False);
            Assert.That(ModelSessionController.RememberedPath, Is.Empty);
        }

        [Test]
        public void SelectStartupRestore_UsesRealFileExistence()
        {
            var path = TempVrmPath("vcr-session-" + Guid.NewGuid().ToString("N") + ".vrm");
            File.WriteAllText(path, "fixture");
            try
            {
                ModelSessionController.RememberSuccessfulManualLoad(path);

                Assert.That(ModelSessionController.SelectStartupRestore(
                    explicitStartupModel: false, alreadyActive: false,
                    out var remembered),
                    Is.EqualTo(RememberedModelRestoreDecision.RestoreVrm));
                Assert.That(remembered, Is.EqualTo(path));

                File.Delete(path);
                Assert.That(ModelSessionController.SelectStartupRestore(
                    false, false, out _),
                    Is.EqualTo(RememberedModelRestoreDecision.MissingFile));
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [Test]
        public void SelectStartupRestore_ExplicitCliSelectionSkipsProbe()
        {
            ModelSessionController.RememberSuccessfulManualLoad(
                TempVrmPath("never-created.vrm"));
            Assert.That(ModelSessionController.SelectStartupRestore(
                explicitStartupModel: true, alreadyActive: false, out _),
                Is.EqualTo(RememberedModelRestoreDecision.ExplicitStartupModel));
        }
    }
}