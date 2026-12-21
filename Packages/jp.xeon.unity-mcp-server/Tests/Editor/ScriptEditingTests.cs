using System;
using NUnit.Framework;
using UnityMcp.Tools.Script;

namespace UnityMcp.Tests
{
    public class ScriptEditingTests
    {
        private static ScriptEdit Edit(string oldText, string newText, bool replaceAll = false)
        {
            return new ScriptEdit { OldText = oldText, NewText = newText, ReplaceAll = replaceAll };
        }

        [Test]
        public void AppliesEditsInOrder()
        {
            var result = EditScript.Apply("a = 1;\nb = 2;\n", new[] { Edit("a = 1;", "a = 3;"), Edit("a = 3;\nb", "a = 3;\nc") });

            Assert.AreEqual("a = 3;\nc = 2;\n", result);
        }

        [Test]
        public void KeepsWindowsLineEndings()
        {
            var result = EditScript.Apply("x();\r\ny();\r\n", new[] { Edit("x();\ny();", "z();\nw();") });

            Assert.AreEqual("z();\r\nw();\r\n", result);
        }

        [Test]
        public void RefusesAmbiguousText()
        {
            var error = Assert.Throws<InvalidOperationException>(() => EditScript.Apply("f(); f();", new[] { Edit("f();", "g();") }));

            StringAssert.Contains("2 times", error.Message);
            Assert.AreEqual("g(); g();", EditScript.Apply("f(); f();", new[] { Edit("f();", "g();", true) }));
        }

        [Test]
        public void RefusesMissingText()
        {
            Assert.Throws<InvalidOperationException>(() => EditScript.Apply("f();", new[] { Edit("h();", "g();") }));
        }

        [Test]
        public void HashChangesWithContent()
        {
            Assert.AreEqual(ScriptText.Hash("abc"), ScriptText.Hash("abc"));
            Assert.AreNotEqual(ScriptText.Hash("abc"), ScriptText.Hash("abd"));
        }

        [Test]
        public void CompilerReportsErrorsInTheCandidate()
        {
            var result = ScriptCheck.Check(
                "Assets/McpScriptCheckProbe.cs",
                "using UnityEngine;\npublic class McpScriptCheckProbe : MonoBehaviour { void Update() { transform.positio = 1; } }");

            Assert.IsFalse(result.Passed);
            Assert.AreEqual("Assets/McpScriptCheckProbe.cs", result.Errors[0].File);
            Assert.AreEqual("CS1061", result.Errors[0].Code);
            Assert.AreEqual(2, result.Errors[0].Line);
        }

        [Test]
        public void CompilerAcceptsValidCode()
        {
            var result = ScriptCheck.Check(
                "Assets/McpScriptCheckProbe.cs",
                "using UnityEngine;\npublic class McpScriptCheckProbe : MonoBehaviour { void Update() { transform.position = Vector3.zero; } }");

            Assert.IsTrue(result.Passed);
        }
    }
}
