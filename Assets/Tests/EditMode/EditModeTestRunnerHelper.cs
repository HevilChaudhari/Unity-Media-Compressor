using System.IO;
using System.Text;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Hevul.MediaCompressor.Tests
{
    public class EditModeTestRunnerHelper : ICallbacks
    {
        private readonly string _logPath;
        private readonly StringBuilder _sb = new StringBuilder();

        public EditModeTestRunnerHelper(string logPath)
        {
            _logPath = logPath;
        }

        public static void RunAll(string logPath)
        {
            if (File.Exists(logPath)) File.Delete(logPath);
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new EditModeTestRunnerHelper(logPath));
            var filter = new Filter
            {
                testMode = TestMode.EditMode,
                assemblyNames = new[] { "Hevul.MediaCompressor.Tests.EditMode" }
            };
            api.Execute(new ExecutionSettings(filter));
        }

        public void RunStarted(ITestAdaptor testsToRun) { }

        public void RunFinished(ITestResultAdaptor result)
        {
            _sb.AppendLine($"SUMMARY: Passed={result.PassCount}, Failed={result.FailCount}, Skipped={result.SkipCount}, Inconclusive={result.InconclusiveCount}, Duration={result.Duration:F3}s");
            File.WriteAllText(_logPath, _sb.ToString());
            Debug.Log("[TestRunner] " + _sb.ToString());
        }

        public void TestStarted(ITestAdaptor test) { }

        public void TestFinished(ITestResultAdaptor result)
        {
            if (!result.HasChildren)
            {
                _sb.AppendLine($"{result.TestStatus}: {result.Name} ({result.Duration:F3}s) {(string.IsNullOrEmpty(result.Message) ? "" : "| " + result.Message)}");
            }
        }
    }
}
