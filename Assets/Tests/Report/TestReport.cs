using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Dreamscape.TestReport
{
    /// <summary>
    /// Grava o resumo de cada execução de testes (inclusive PlayMode, que recarrega os scripts no meio) em
    /// ../test-report.txt, ao lado do projeto: total, aprovados, falhas com mensagem. Ferramenta de desenvolvimento.
    /// </summary>
    [InitializeOnLoad]
    static class TestReport
    {
        static TestReport()
        {
            ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new Writer());
        }

        sealed class Writer : ICallbacks
        {
            static string FilePath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "test-report.txt"));
            public void RunStarted(ITestAdaptor testsToRun) =>
                File.WriteAllText(FilePath, $"RUNNING {testsToRun.TestCaseCount} {System.DateTime.Now:o}\n");
            public void RunFinished(ITestResultAdaptor result)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"FINISHED pass={result.PassCount} fail={result.FailCount} skip={result.SkipCount} {System.DateTime.Now:o}");
                Collect(result, sb);
                File.WriteAllText(FilePath, sb.ToString());
            }
            static void Collect(ITestResultAdaptor r, StringBuilder sb)
            {
                if (r.HasChildren) { foreach (var c in r.Children) Collect(c, sb); return; }
                if (r.TestStatus == TestStatus.Failed)
                    sb.AppendLine($"FAIL {r.FullName}: {r.Message?.Trim()}");
            }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
        }
    }
}
