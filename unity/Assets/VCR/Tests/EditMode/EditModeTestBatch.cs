using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace VCR.Tests.Editor
{
    // Batch entry point that runs the EditMode regression suite through the
    // proven unity-builder activation path. game-ci/unity-test-runner#336:
    // file-based Unity Personal license activation fails there with
    // "Code 400 TimeStamp validation failed" while the builder's randomized
    // machine-ID activation succeeds on the same secret, so tests are executed
    // from inside a normal unity-builder invocation instead. Evidence pattern
    // mirrors P13BatchValidation: JSON report plus NUnit XML under
    // Builds/Validation, then EditorApplication.Exit(0/1).
    //
    // runSynchronously is documented as EditMode-only and guarantees every
    // test has finished when Execute() returns; multi-frame [UnityTest]
    // fixtures would be filtered out, so keep the suite plain NUnit (see
    // docs/EDITMODE_TESTS.md conventions). The CI step timeout remains the
    // outer backstop against a stalled run.
    public static class EditModeTestBatch
    {

        [Serializable]
        private sealed class TestEvidence
        {
            public string suite;
            public string unityVersion;
            public bool passed;
            public int total;
            public int succeeded;
            public int failed;
            public int skipped;
            public string runId;
            public string firstFailure;
            public string timestampUtc;
        }

        private sealed class RunCallbacks : ICallbacks
        {
            public bool Finished;
            public bool OverallPassed;
            public int Total;
            public int Succeeded;
            public int Failed;
            public int Skipped;
            public string FirstFailure;
            public ITestResultAdaptor RootResult;

            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                RootResult = result;
                OverallPassed = result != null &&
                    result.TestStatus == TestStatus.Passed;
                Finished = true;
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (result == null ||
                    (result.Test != null && result.Test.IsSuite))
                {
                    return;
                }

                Total++;
                switch (result.TestStatus)
                {
                    case TestStatus.Passed:
                        Succeeded++;
                        break;
                    case TestStatus.Failed:
                        Failed++;
                        if (FirstFailure == null)
                        {
                            FirstFailure = result.FullName + ": " +
                                result.Message;
                        }
                        break;
                    default:
                        Skipped++;
                        break;
                }
            }
        }

        public static void RunAndExit()
        {
            var callbacks = new RunCallbacks();
            string runId = null;

            try
            {
                var api = ScriptableObject.CreateInstance<TestRunnerApi>();
                api.RegisterCallbacks(callbacks);

                var filter = new Filter
                {
                    testMode = TestMode.EditMode
                };
                // EditMode-only synchronous execution: Execute() returns only
                // after every discovered test has finished.
                var settings = new ExecutionSettings(filter)
                {
                    runSynchronously = true
                };
                runId = api.Execute(settings);
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "VCR EditMode batch: test execution failed.");
                Debug.LogException(exception);
                WriteEvidence(false, callbacks, runId);
                EditorApplication.Exit(1);
                return;
            }

            var passed = callbacks.Finished && callbacks.OverallPassed;
            WriteEvidence(passed, callbacks, runId);
            Debug.Log(
                passed
                    ? "VCR EditMode regression tests: PASS."
                    : "VCR EditMode regression tests: FAIL.");
            EditorApplication.Exit(passed ? 0 : 1);
        }

        private static void WriteEvidence(
            bool passed, RunCallbacks callbacks, string runId)
        {
            try
            {
                var projectRoot = Directory.GetParent(
                    UnityEngine.Application.dataPath);
                var repositoryRoot = projectRoot == null
                    ? null
                    : Directory.GetParent(projectRoot.FullName);
                if (repositoryRoot == null)
                {
                    Debug.LogError(
                        "VCR EditMode batch: could not locate repository root.");
                    return;
                }

                var folder = Path.Combine(
                    repositoryRoot.FullName, "Builds", "Validation");
                Directory.CreateDirectory(folder);

                // NUnit XML is best-effort evidence beside the JSON report.
                try
                {
                    if (callbacks.RootResult != null)
                    {
                        TestRunnerApi.SaveResultToFile(
                            callbacks.RootResult,
                            Path.Combine(folder, "editmode-tests.xml"));
                    }
                }
                catch (Exception xmlException)
                {
                    Debug.LogWarning(
                        "VCR EditMode batch: NUnit XML save failed: " +
                        xmlException.Message);
                }

                var evidence = new TestEvidence
                {
                    suite = "EditMode",
                    unityVersion = UnityEngine.Application.unityVersion,
                    passed = passed,
                    total = callbacks.Total,
                    succeeded = callbacks.Succeeded,
                    failed = callbacks.Failed,
                    skipped = callbacks.Skipped,
                    runId = runId ?? string.Empty,
                    firstFailure = callbacks.FirstFailure ?? string.Empty,
                    timestampUtc = DateTime.UtcNow.ToString("o")
                };

                File.WriteAllText(
                    Path.Combine(folder, "editmode-tests.json"),
                    JsonUtility.ToJson(evidence, true));
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "VCR EditMode batch: evidence write failed.");
                Debug.LogException(exception);
            }
        }
    }
}