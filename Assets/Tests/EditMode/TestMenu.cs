using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace BlackHoleGame.Tests
{
    // One button for all tests: first the fast ones, then the ones that play the game.
    // The result is written to the console and to TestReport.md. Details are in Window / General / Test Runner.
    [InitializeOnLoad]
    public static class TestMenu
    {
        private const string PlayModeIsNext = "BlackHoleGame.PlayModeIsNext";

        static TestMenu() => TestRunnerApi.RegisterTestCallback(new ResultLogger());

        [MenuItem("Black Hole Game/Run All Tests %&t")]
        private static void RunAll()
        {
            SessionState.SetBool(PlayModeIsNext, true);
            Run(TestMode.EditMode);
        }

        [MenuItem("Black Hole Game/Run Fast Tests")]
        private static void RunFast() => Run(TestMode.EditMode);

        private static void Run(TestMode mode)
        {
            TestRunnerApi api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.Execute(new ExecutionSettings(new Filter { testMode = mode }));
        }

        private sealed class ResultLogger : ICallbacks
        {
            public void RunStarted(ITestAdaptor tests) { }

            public void TestStarted(ITestAdaptor test) { }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (!result.HasChildren && result.TestStatus == TestStatus.Failed) Debug.LogError($"Test failed: {result.FullName}\n{result.Message}");
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                string summary = $"Tests: {result.PassCount} passed, {result.FailCount} failed, {result.Duration:0} s";
                if (result.FailCount > 0) Debug.LogError(summary);
                else Debug.Log(summary);

                TestReport.Save(result, result.Test.TestMode);

                if (!SessionState.GetBool(PlayModeIsNext, false)) return;

                SessionState.EraseBool(PlayModeIsNext);
                EditorApplication.delayCall += () => Run(TestMode.PlayMode);
            }
        }
    }
}
