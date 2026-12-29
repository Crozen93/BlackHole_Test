using System;
using System.IO;
using System.Text;
using UnityEditor.TestTools.TestRunner.Api;

namespace BlackHoleGame.Tests
{
    // Saves the test results to TestReport.md in the project root, next to the README.
    public static class TestReport
    {
        // Unity's working directory is the project root, so the file stays out of Assets.
        private const string FilePath = "TestReport.md";

        // Fast tests always run first, so they start a new report. Game tests are added below them.
        public static void Save(ITestResultAdaptor run, TestMode mode)
        {
            if (mode == TestMode.EditMode) File.WriteAllText(FilePath, $"# Test report\n\n{DateTime.Now:yyyy-MM-dd HH:mm}\n");

            var text = new StringBuilder();
            text.Append($"\n## {mode}: {run.PassCount} passed, {run.FailCount} failed, {run.Duration:0} s\n\n");
            text.Append("| Test | Result | Time |\n|---|---|---|\n");
            AddTests(run, text);

            File.AppendAllText(FilePath, text.ToString());
        }

        // Results are a tree: assembly, class, test. Only the tests themselves go to the table.
        private static void AddTests(ITestResultAdaptor result, StringBuilder text)
        {
            if (!result.Test.IsSuite)
            {
                string name = $"{result.Test.TypeInfo?.Name}.{result.Name}".Replace("|", "\\|");
                text.Append($"| {name} | {result.TestStatus} | {result.Duration:0.00} s |\n");
                return;
            }

            foreach (ITestResultAdaptor child in result.Children) AddTests(child, text);
        }
    }
}
