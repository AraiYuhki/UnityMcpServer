using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityMcp.Tools.Verify;

namespace UnityMcp.Tests
{
    public class VerificationReportTests
    {
        [TestCase(3, 0, "passed")]
        [TestCase(3, 1, "tests_failed")]
        [TestCase(0, 0, "no_tests_run")]
        public void DecidesVerdictFromTestResult(int passCount, int failCount, string expected)
        {
            var report = new VerificationReport();

            report.FinishWithTests(new JObject { ["passCount"] = passCount, ["failCount"] = failCount });

            Assert.IsTrue(report.IsCompleted);
            Assert.AreEqual(expected, report.Verdict);
        }
    }
}
