using System;
using NUnit.Framework;
using UnityMcp.Tools;

namespace UnityMcp.Tests
{
    public class ProjectAssetPathTests
    {
        [TestCase("Assets/Scripts/A.cs")]
        [TestCase("Packages/jp.xeon.unity-mcp-server/A.cs")]
        [TestCase("Assets/Scripts/../A.cs")]
        public void AcceptsPathInsideProject(string path)
        {
            Assert.DoesNotThrow(() => ProjectAssetPath.Require(path, "assetPath"));
        }

        [TestCase("Assets/../../A.cs")]
        [TestCase("Assets/../ProjectSettings/A.cs")]
        [TestCase("Library/A.cs")]
        [TestCase("Assets/.. /A.cs")]
        [TestCase("C:/A.cs")]
        public void RejectsPathOutsideAllowedFolders(string path)
        {
            Assert.Throws<InvalidOperationException>(() => ProjectAssetPath.Require(path, "assetPath"));
        }

        [Test]
        public void RejectsPackagesWhenOnlyAssetsAllowed()
        {
            Assert.Throws<InvalidOperationException>(
                () => ProjectAssetPath.Require("Packages/a/b.asset", "savePath", allowPackages: false));
        }
    }
}
