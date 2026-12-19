using System;
using NUnit.Framework;
using UnityEditor;
using UnityMcp.Tools.Code;

namespace UnityMcp.Tests
{
    public class CodeSnippetTests
    {
        [Test]
        public void RunsCodeAndReturnsValue()
        {
            Assert.AreEqual(6, Run("return new[] { 1, 2, 3 }.Sum();"));
        }

        [Test]
        public void ReturnsNullWithoutReturnStatement()
        {
            Assert.IsNull(Run("var x = 1;"));
        }

        [Test]
        public void CanUseUnityApi()
        {
            Assert.AreEqual(UnityEngine.Application.dataPath, Run("return Application.dataPath;"));
        }

        [Test]
        public void ReportsCompileErrorWithLineNumberOfSnippet()
        {
            var error = Assert.Throws<InvalidOperationException>(() => Run("var a = 1;\nreturn missing;"));

            StringAssert.Contains("Script.cs(2,", error.Message);
            StringAssert.Contains("CS0103", error.Message);
        }

        [Test]
        public void ReportsExceptionThrownByCode()
        {
            var error = Assert.Throws<InvalidOperationException>(
                () => Run("throw new InvalidOperationException(\"boom\");"));

            StringAssert.Contains("boom", error.Message);
        }

        private static object Run(string code)
        {
            var compiler = new CSharpCompiler(EditorApplication.applicationContentsPath);
            var source = CodeSnippet.BuildSource(code, null);
            return CodeSnippet.Invoke(compiler.Compile(source, CodeSnippet.CollectReferences()));
        }
    }
}
