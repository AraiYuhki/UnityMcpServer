using System;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityMcp.Tools.Build;

namespace UnityMcp.Tests
{
    public class BuildObjectsTests
    {
        private const string Folder = "Assets/McpBuildObjectsTests";

        private Scene scene;

        // テストランナーは開いていたシーンを実行後に戻す
        [SetUp]
        public void SetUp()
        {
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
        }

        private static JObject Build(string json)
        {
            return JObject.FromObject(new BuildObjects().Execute(json).Result);
        }

        private static Exception BuildFails(string json)
        {
            var error = Assert.Catch<Exception>(() => new BuildObjects().Execute(json).Wait());
            return error is AggregateException aggregate ? aggregate.InnerException : error;
        }

        private GameObject Root(string name)
        {
            return Array.Find(scene.GetRootGameObjects(), go => go.name == name);
        }

        [Test]
        public void BuildsANestedHierarchyInTheScene()
        {
            Build("{\"objects\":[{\"name\":\"Level\",\"children\":[" +
                  "{\"name\":\"Floor\",\"kind\":\"Cube\",\"position\":{\"y\":-0.5},\"scale\":{\"x\":10,\"z\":10}}," +
                  "{\"name\":\"Lamp\",\"kind\":\"PointLight\",\"color\":\"#FF8000\"}]}]}");

            var level = Root("Level");
            Assert.IsNotNull(level);
            var floor = level.transform.Find("Floor");
            Assert.AreEqual(new Vector3(10f, 1f, 10f), floor.localScale);
            Assert.AreEqual(-0.5f, floor.localPosition.y);
            Assert.AreEqual(new Color(1f, 128f / 255f, 0f), level.transform.Find("Lamp").GetComponent<Light>().color);
        }

        [Test]
        public void ReferencesObjectsCreatedInTheSameCall()
        {
            Build("{\"objects\":[{\"name\":\"Body\",\"kind\":\"Cube\",\"components\":[{\"type\":\"Rigidbody\",\"properties\":{\"mass\":3}}]}," +
                  "{\"name\":\"Hinge\",\"kind\":\"Cube\",\"components\":[{\"type\":\"HingeJoint\",\"properties\":{\"connectedBody\":\"Body\"}}]}]}");

            var joint = Root("Hinge").GetComponent<HingeJoint>();
            Assert.AreSame(Root("Body").GetComponent<Rigidbody>(), joint.connectedBody);
            Assert.AreEqual(3f, joint.connectedBody.mass);
        }

        [Test]
        public void ChangesAndDeletesExistingObjects()
        {
            Build("{\"objects\":[{\"name\":\"A\"},{\"name\":\"B\"}]}");

            Build("{\"objects\":[{\"path\":\"A\",\"position\":{\"x\":4},\"active\":false},{\"path\":\"B\",\"delete\":true}]}");

            Assert.AreEqual(4f, Root("A").transform.position.x);
            Assert.IsFalse(Root("A").activeSelf);
            Assert.IsNull(Root("B"));
        }

        [Test]
        public void AFailureLeavesTheSceneUnchanged()
        {
            LogAssertIgnore();

            var error = BuildFails("{\"objects\":[{\"name\":\"Kept\"},{\"name\":\"Bad\",\"kind\":\"NoSuchKind\"}]}");

            StringAssert.Contains("NoSuchKind", error.Message);
            Assert.IsNull(Root("Kept"));
        }

        [Test]
        public void CreatesAndThenEditsAPrefab()
        {
            var path = Folder + "/Crate.prefab";
            Build("{\"target\":\"" + path + "\",\"objects\":[{\"name\":\"Crate\",\"kind\":\"Cube\",\"children\":[{\"name\":\"Lid\",\"kind\":\"Quad\"}]}]}");

            Build("{\"target\":\"" + path + "\",\"objects\":[{\"path\":\"Lid\",\"delete\":true},{\"name\":\"Handle\"}," +
                  "{\"path\":\"\",\"components\":[{\"type\":\"Rigidbody\"}]}]}");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNull(prefab.transform.Find("Lid"));
            Assert.IsNotNull(prefab.transform.Find("Handle"));
            Assert.IsNotNull(prefab.GetComponent<Rigidbody>());
            Assert.IsEmpty(scene.GetRootGameObjects());
        }

        [Test]
        public void PlacesPrefabInstances()
        {
            var path = Folder + "/Tree.prefab";
            Build("{\"target\":\"" + path + "\",\"objects\":[{\"name\":\"Tree\",\"kind\":\"Cylinder\"}]}");

            Build("{\"objects\":[{\"name\":\"Tree1\",\"prefab\":\"" + path + "\",\"position\":{\"x\":2}}]}");

            var instance = Root("Tree1");
            Assert.IsTrue(PrefabUtility.IsAnyPrefabInstanceRoot(instance));
            Assert.AreEqual(path, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(instance));
        }

        [Test]
        public void ANewPrefabNeedsExactlyOneRoot()
        {
            LogAssertIgnore();

            BuildFails("{\"target\":\"" + Folder + "/Two.prefab\",\"objects\":[{\"name\":\"A\"},{\"name\":\"B\"}]}");

            Assert.IsFalse(System.IO.File.Exists(Folder + "/Two.prefab"));
        }

#if MCP_UGUI
        [Test]
        public void ACanvasGetsAnEventSystemAndUiControls()
        {
            Build("{\"objects\":[{\"name\":\"HUD\",\"kind\":\"Canvas\",\"children\":[" +
                  "{\"name\":\"Ok\",\"kind\":\"Button\",\"text\":\"OK\"},{\"name\":\"Volume\",\"kind\":\"Slider\"}]}]}");

            var hud = Root("HUD");
            Assert.IsNotNull(hud.GetComponent<Canvas>());
            Assert.IsNotNull(hud.transform.Find("Ok").GetComponent<UnityEngine.UI.Button>());
            Assert.IsNotNull(hud.transform.Find("Volume").GetComponent<UnityEngine.UI.Slider>());
            Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>());
        }
#endif

#if MCP_PROBUILDER
        [Test]
        public void ExtrudesAProBuilderFloorPlan()
        {
            Build("{\"objects\":[{\"name\":\"Room\",\"kind\":\"ProBuilder\",\"shape\":{\"type\":\"Polygon\"," +
                  "\"points\":[{\"x\":0,\"z\":0},{\"x\":4,\"z\":0},{\"x\":4,\"z\":3},{\"x\":0,\"z\":3}],\"height\":2}}]}");

            var room = Root("Room");
            var bounds = room.GetComponent<MeshFilter>().sharedMesh.bounds;
            Assert.AreEqual(new Vector3(4f, 2f, 3f), bounds.size);
            Assert.IsNotNull(room.GetComponent<MeshCollider>());
            Assert.IsNotNull(room.GetComponent("ProBuilderMesh"));
        }

        [Test]
        public void BuildsProBuilderShapes()
        {
            Build("{\"objects\":[{\"name\":\"Steps\",\"kind\":\"ProBuilder\",\"shape\":{\"type\":\"Stair\",\"steps\":4}}," +
                  "{\"name\":\"Pipe\",\"kind\":\"ProBuilder\",\"shape\":{\"type\":\"Pipe\"}}]}");

            Assert.Greater(Root("Steps").GetComponent<MeshFilter>().sharedMesh.vertexCount, 0);
            Assert.Greater(Root("Pipe").GetComponent<MeshFilter>().sharedMesh.vertexCount, 0);
        }
#endif

        private static void LogAssertIgnore()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        }
    }
}
