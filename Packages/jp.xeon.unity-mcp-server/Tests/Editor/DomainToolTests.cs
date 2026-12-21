using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityMcp.Tools.Animation;
using UnityMcp.Tools.Asset;
using UnityMcp.Tools.Build;

namespace UnityMcp.Tests
{
    public class DomainToolTests
    {
        private const string Folder = "Assets/McpDomainToolTests";

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
        }

        private static void Run(IMcpTool tool, string json)
        {
            tool.Execute(json).Wait();
        }

        [Test]
        public void CreatesAClipWithTransformAliases()
        {
            Run(new CreateAnimationClip(), "{\"path\":\"" + Folder + "/Bob.anim\",\"loop\":true,\"curves\":[" +
                "{\"type\":\"Transform\",\"property\":\"localPosition.y\",\"keys\":[{\"time\":0,\"value\":0},{\"time\":2,\"value\":1}]}]}");

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + "/Bob.anim");
            Assert.AreEqual(2f, clip.length, 0.001f);
            Assert.IsTrue(AnimationUtility.GetAnimationClipSettings(clip).loopTime);
            var binding = AnimationUtility.GetCurveBindings(clip).Single();
            Assert.AreEqual("m_LocalPosition.y", binding.propertyName);
        }

        [Test]
        public void CreatesAControllerWithTransitions()
        {
            var path = Folder + "/Hero.controller";
            Run(new CreateAnimatorController(), "{\"path\":\"" + path + "\",\"parameters\":[{\"name\":\"Speed\",\"type\":\"Float\"}," +
                "{\"name\":\"Hit\",\"type\":\"Trigger\"}],\"states\":[{\"name\":\"Idle\"},{\"name\":\"Run\"}],\"defaultState\":\"Run\"," +
                "\"transitions\":[{\"from\":\"Idle\",\"to\":\"Run\",\"conditions\":[{\"parameter\":\"Speed\",\"mode\":\"Greater\",\"threshold\":0.1}]}," +
                "{\"from\":\"Any\",\"to\":\"Idle\",\"conditions\":[{\"parameter\":\"Hit\"}]}]}");

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            var machine = controller.layers[0].stateMachine;
            Assert.AreEqual("Run", machine.defaultState.name);
            Assert.AreEqual(1, machine.anyStateTransitions.Length);
            var idle = machine.states.First(s => s.state.name == "Idle").state;
            Assert.AreEqual(AnimatorConditionMode.Greater, idle.transitions[0].conditions[0].mode);
        }

        [Test]
        public void OverwritingAControllerKeepsItsGuid()
        {
            var path = Folder + "/Reused.controller";
            Run(new CreateAnimatorController(), "{\"path\":\"" + path + "\",\"states\":[{\"name\":\"A\"}]}");
            var guid = AssetDatabase.AssetPathToGUID(path);

            Run(new CreateAnimatorController(), "{\"path\":\"" + path + "\",\"overwrite\":true,\"states\":[{\"name\":\"B\"}]}");

            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(path));
            var states = AssetDatabase.LoadAssetAtPath<AnimatorController>(path).layers[0].stateMachine.states;
            CollectionAssert.AreEqual(new[] { "B" }, states.Select(s => s.state.name));
        }

        [Test]
        public void ReadsAndWritesAssetProperties()
        {
            var path = Folder + "/Ground.mat";
            Run(new CreateMaterial(), "{\"path\":\"" + path + "\"}");

            Run(new SetAssetProperties(), "{\"path\":\"" + path + "\",\"properties\":{\"m_EnableInstancingVariants\":true}}");

            Assert.IsTrue(AssetDatabase.LoadAssetAtPath<Material>(path).enableInstancing);
            var read = JObject.FromObject(new GetAssetProperties().Execute("{\"path\":\"" + path + "\",\"filter\":\"Instancing\"}").Result);
            Assert.AreEqual(true, read["fields"]["m_EnableInstancingVariants"].Value<bool>());
        }

        [Test]
        public void ReadsProjectSettings()
        {
            var read = JObject.FromObject(new GetAssetProperties()
                .Execute("{\"path\":\"ProjectSettings/DynamicsManager.asset\",\"filter\":\"m_Gravity\"}").Result);

            Assert.IsNotNull(read["fields"]["m_Gravity.y"]);
        }

        [Test]
        public void BuildsAParticleSystemWithModuleValues()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Run(new BuildObjects(), "{\"objects\":[{\"name\":\"Sparks\",\"kind\":\"ParticleSystem\",\"components\":[" +
                "{\"type\":\"ParticleSystem\",\"properties\":{\"InitialModule.startLifetime.scalar\":3}}]}]}");

            var particles = GameObject.Find("Sparks").GetComponent<ParticleSystem>();
            Assert.AreEqual(3f, particles.main.startLifetime.constant);
            Assert.IsNotNull(particles.GetComponent<ParticleSystemRenderer>().sharedMaterial);
        }
    }
}
