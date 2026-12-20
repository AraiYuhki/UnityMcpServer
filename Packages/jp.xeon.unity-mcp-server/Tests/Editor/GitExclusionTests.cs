using System;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using UnityMcp.Auth.Clients;

namespace UnityMcp.Tests
{
    public class GitExclusionTests
    {
        private string repository;
        private string project;

        [SetUp]
        public void SetUp()
        {
            repository = Path.Combine(Path.GetTempPath(), "unity-mcp-git-" + Guid.NewGuid().ToString("N"));
            // Unityプロジェクトがリポジトリの下位にある構成
            project = Path.Combine(repository, "Game");
            Directory.CreateDirectory(Path.Combine(project, ".cursor"));
            Git("init -q");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var file in Directory.GetFiles(repository, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(repository, true);
        }

        [Test]
        public void ExcludesUntrackedFile()
        {
            File.WriteAllText(Path.Combine(project, ".cursor", "mcp.json"), "{}");

            GitExclusion.Ensure(project, ".cursor/mcp.json");

            Assert.AreEqual(0, Git("check-ignore -q Game/.cursor/mcp.json"));
        }

        [Test]
        public void RefusesTrackedFile()
        {
            File.WriteAllText(Path.Combine(project, ".cursor", "mcp.json"), "{}");
            Git("add Game/.cursor/mcp.json");

            Assert.Throws<InvalidOperationException>(() => GitExclusion.Ensure(project, ".cursor/mcp.json"));
        }

        private int Git(string arguments)
        {
            var info = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = repository,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(info);
            process.WaitForExit();
            return process.ExitCode;
        }
    }
}
