using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class FixtureContractTests
    {
        private const string FixtureRoot = "Assets/ResDBFixtures";
        private const string TexturePath = FixtureRoot + "/Textures/Example.png";
        private const string MaterialPath = FixtureRoot + "/Materials/Example.mat";
        private const string PrefabPath = FixtureRoot + "/Prefabs/Example.prefab";
        private const string ScenePath = FixtureRoot + "/Scenes/Example.unity";
        private const string ShaderPath = FixtureRoot + "/Shaders/ReferenceProbe.shader";
        private const string AttachedScriptPath = FixtureRoot + "/Scripts/AttachedReferenceProbe.cs";
        private const string ReferencedOnlyScriptPath = FixtureRoot + "/Scripts/ReferencedOnlyProbe.cs";
        private const string UnreferencedScriptPath = FixtureRoot + "/Scripts/UnreferencedProbe.cs";

        private static readonly string[] ReferenceGraphSources =
        {
            MaterialPath,
            PrefabPath,
            ScenePath
        };

        private static readonly string[] ReferenceProbePaths =
        {
            ShaderPath,
            AttachedScriptPath,
            ReferencedOnlyScriptPath,
            UnreferencedScriptPath
        };

        private static readonly FixtureSpec[] Fixtures =
        {
            new FixtureSpec(
                TexturePath,
                "b90f202b670aa4c4c9c5fb9f1fde762e",
                "UnityEngine.CoreModule:UnityEngine.Texture2D",
                "UnityEditor.CoreModule:UnityEditor.TextureImporter",
                new[] { "fixture", "texture" },
                Array.Empty<string>(),
                Array.Empty<string>()),
            new FixtureSpec(
                MaterialPath,
                "2d9f1bedd39dcae4c9351517ce511724",
                "UnityEngine.CoreModule:UnityEngine.Material",
                "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                new[] { "fixture", "material" },
                new[] { ShaderPath, TexturePath },
                new[] { ShaderPath, TexturePath }),
            new FixtureSpec(
                PrefabPath,
                "a7dea318f333d8141b3acfb7f781d407",
                "UnityEngine.CoreModule:UnityEngine.GameObject",
                "UnityEditor.CoreModule:UnityEditor.PrefabImporter",
                new[] { "fixture", "prefab" },
                new[] { AttachedScriptPath, MaterialPath, ReferencedOnlyScriptPath },
                new[]
                {
                    AttachedScriptPath,
                    MaterialPath,
                    ReferencedOnlyScriptPath,
                    ShaderPath,
                    TexturePath
                }),
            new FixtureSpec(
                ScenePath,
                "7c1c70ccf69907b4fa996a91158cad79",
                "UnityEditor.CoreModule:UnityEditor.SceneAsset",
                "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                new[] { "fixture", "scene" },
                new[] { PrefabPath },
                new[]
                {
                    AttachedScriptPath,
                    MaterialPath,
                    PrefabPath,
                    ReferencedOnlyScriptPath,
                    ShaderPath,
                    TexturePath
                })
        };

        [Test]
        public void IdentityTypesImportersAndLabelsAreStable()
        {
            var guids = new HashSet<string>(StringComparer.Ordinal);

            foreach (var fixture in Fixtures)
            {
                var actualGuid = AssetDatabase.AssetPathToGUID(fixture.Path);
                Assert.That(actualGuid, Is.EqualTo(fixture.Guid), fixture.Path);
                Assert.That(AssetDatabase.GUIDToAssetPath(fixture.Guid), Is.EqualTo(fixture.Path));
                Assert.That(guids.Add(actualGuid), Is.True, "Duplicate fixture GUID: " + actualGuid);

                var mainType = AssetDatabase.GetMainAssetTypeAtPath(fixture.Path);
                Assert.That(mainType, Is.Not.Null, fixture.Path);
                Assert.That(GetTypeId(mainType), Is.EqualTo(fixture.MainTypeId), fixture.Path);

                var importerType = AssetDatabase.GetImporterType(fixture.Path);
                Assert.That(importerType, Is.Not.Null, fixture.Path);
                Assert.That(GetTypeId(importerType), Is.EqualTo(fixture.ImporterTypeId), fixture.Path);

                var asset = AssetDatabase.LoadMainAssetAtPath(fixture.Path);
                Assert.That(asset, Is.Not.Null, fixture.Path);
                CollectionAssert.AreEqual(
                    fixture.Labels.OrderBy(label => label, StringComparer.Ordinal),
                    AssetDatabase.GetLabels(asset).OrderBy(label => label, StringComparer.Ordinal),
                    fixture.Path);
            }
        }

        [Test]
        public void DirectDependenciesMatchTheFixtureChain()
        {
            foreach (var fixture in Fixtures)
            {
                CollectionAssert.AreEqual(
                    fixture.DirectDependencies.OrderBy(path => path, StringComparer.Ordinal),
                    GetTrackedDependencies(fixture.Path, false),
                    fixture.Path);
            }
        }

        [Test]
        public void RecursiveDependenciesMatchTheFixtureClosure()
        {
            foreach (var fixture in Fixtures)
            {
                CollectionAssert.AreEqual(
                    fixture.RecursiveDependencies.OrderBy(path => path, StringComparer.Ordinal),
                    GetTrackedDependencies(fixture.Path, true),
                    fixture.Path);
            }
        }

        [Test]
        public void MaterialReferencesTheTexture()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            Assert.That(material, Is.Not.Null);
            Assert.That(material.mainTexture, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(material.mainTexture), Is.EqualTo(TexturePath));
        }

        [Test]
        public void CustomShaderIsADirectMaterialDependency()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            Assert.That(shader, Is.Not.Null);
            Assert.That(material, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(material.shader), Is.EqualTo(ShaderPath));
            CollectionAssert.Contains(GetTrackedDependencies(MaterialPath, false), ShaderPath);
        }

        [Test]
        public void AttachedMonoScriptIsADirectPrefabDependency()
        {
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AttachedScriptPath);

            Assert.That(script, Is.Not.Null);
            Assert.That(script.GetClass(), Is.Not.Null);
            Assert.That(script.GetClass().IsSubclassOf(typeof(MonoBehaviour)), Is.True);
            CollectionAssert.Contains(GetTrackedDependencies(PrefabPath, false), AttachedScriptPath);
        }

        [Test]
        public void ReverseTraversalFindsExpectedShortestDepths()
        {
            var shaderDepths = GetReverseDepths(ShaderPath);
            AssertReverseDepth(shaderDepths, MaterialPath, 1);
            AssertReverseDepth(shaderDepths, PrefabPath, 2);
            AssertReverseDepth(shaderDepths, ScenePath, 3);

            var scriptDepths = GetReverseDepths(AttachedScriptPath);
            AssertReverseDepth(scriptDepths, PrefabPath, 1);
            AssertReverseDepth(scriptDepths, ScenePath, 2);
        }

        [Test]
        public void UnreferencedMonoScriptResolvesWithNoIncomingFixtureEdges()
        {
            var guid = AssetDatabase.AssetPathToGUID(UnreferencedScriptPath);
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(UnreferencedScriptPath);
            var incoming = ReferenceGraphSources
                .Where(source => GetTrackedDependencies(source, false)
                    .Contains(UnreferencedScriptPath, StringComparer.Ordinal))
                .ToArray();

            Assert.That(guid, Is.EqualTo("e70e274c56f04a23b0e1ee863bc13c16"));
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(UnreferencedScriptPath));
            Assert.That(script, Is.Not.Null);
            Assert.That(script.GetClass(), Is.Not.Null);
            Assert.That(incoming, Is.Empty);
        }

        [Test]
        public void MonoScriptDependencyDoesNotProveComponentAttachment()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var behaviours = prefab.GetComponents<MonoBehaviour>();
            var attachedScriptPaths = behaviours
                .Where(behaviour => behaviour != null)
                .Select(MonoScript.FromMonoBehaviour)
                .Where(script => script != null)
                .Select(AssetDatabase.GetAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            CollectionAssert.Contains(attachedScriptPaths, AttachedScriptPath);
            CollectionAssert.DoesNotContain(attachedScriptPaths, ReferencedOnlyScriptPath);

            var attachedBehaviour = behaviours.Single(behaviour =>
                string.Equals(
                    AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(behaviour)),
                    AttachedScriptPath,
                    StringComparison.Ordinal));
            var serializedObject = new SerializedObject(attachedBehaviour);
            var referencedScript = serializedObject.FindProperty("referencedScript");

            Assert.That(referencedScript, Is.Not.Null);
            Assert.That(referencedScript.objectReferenceValue, Is.Not.Null);
            Assert.That(
                AssetDatabase.GetAssetPath(referencedScript.objectReferenceValue),
                Is.EqualTo(ReferencedOnlyScriptPath));
            CollectionAssert.Contains(
                GetTrackedDependencies(PrefabPath, false),
                ReferencedOnlyScriptPath);
        }

        [Test]
        public void PrefabReferencesTheMaterial()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.transform.childCount, Is.Zero);
            Assert.That(prefab.GetComponents<Component>(), Has.Length.EqualTo(3));

            var renderers = prefab.GetComponents<MeshRenderer>();
            Assert.That(renderers, Has.Length.EqualTo(1));
            Assert.That(renderers[0].sharedMaterials, Has.Length.EqualTo(1));
            Assert.That(AssetDatabase.GetAssetPath(renderers[0].sharedMaterial), Is.EqualTo(MaterialPath));
        }

        [Test]
        public void SceneContainsOneInstanceOfThePrefab()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var openedByTest = !scene.IsValid() || !scene.isLoaded;
            if (openedByTest)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }

            try
            {
                Assert.That(scene.isLoaded, Is.True);

                var roots = scene.GetRootGameObjects();
                Assert.That(roots, Has.Length.EqualTo(1));
                Assert.That(roots[0].name, Is.EqualTo("Example"));
                Assert.That(PrefabUtility.IsAnyPrefabInstanceRoot(roots[0]), Is.True);
                Assert.That(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(roots[0]),
                    Is.EqualTo(PrefabPath));
            }
            finally
            {
                if (openedByTest && scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        [Test]
        public void FixtureRootContainsExactlyTheContractAssets()
        {
            var expectedPaths = Fixtures
                .Select(fixture => fixture.Path)
                .Concat(ReferenceProbePaths)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            var actualPaths = AssetDatabase.FindAssets(string.Empty, new[] { FixtureRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => !AssetDatabase.IsValidFolder(path))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            CollectionAssert.AreEqual(expectedPaths, actualPaths);
        }

        private static string[] GetTrackedDependencies(string path, bool recursive)
        {
            return AssetDatabase.GetDependencies(path, recursive)
                .Where(dependencyPath =>
                    !StringComparer.Ordinal.Equals(dependencyPath, path) &&
                    dependencyPath.StartsWith("Assets/", StringComparison.Ordinal))
                .OrderBy(dependencyPath => dependencyPath, StringComparer.Ordinal)
                .ToArray();
        }

        private static IDictionary<string, int> GetReverseDepths(string targetPath)
        {
            var depths = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { targetPath, 0 }
            };
            var pending = new Queue<string>();
            pending.Enqueue(targetPath);

            while (pending.Count > 0)
            {
                var target = pending.Dequeue();
                foreach (var source in ReferenceGraphSources)
                {
                    if (depths.ContainsKey(source) ||
                        !GetTrackedDependencies(source, false).Contains(target, StringComparer.Ordinal))
                    {
                        continue;
                    }

                    depths.Add(source, depths[target] + 1);
                    pending.Enqueue(source);
                }
            }

            return depths;
        }

        private static void AssertReverseDepth(
            IDictionary<string, int> depths,
            string path,
            int expectedDepth)
        {
            Assert.That(depths.TryGetValue(path, out var actualDepth), Is.True, path);
            Assert.That(actualDepth, Is.EqualTo(expectedDepth), path);
        }

        private static string GetTypeId(Type type)
        {
            return type.Assembly.GetName().Name + ":" + type.FullName;
        }

        private sealed class FixtureSpec
        {
            public FixtureSpec(
                string path,
                string guid,
                string mainTypeId,
                string importerTypeId,
                string[] labels,
                string[] directDependencies,
                string[] recursiveDependencies)
            {
                Path = path;
                Guid = guid;
                MainTypeId = mainTypeId;
                ImporterTypeId = importerTypeId;
                Labels = labels;
                DirectDependencies = directDependencies;
                RecursiveDependencies = recursiveDependencies;
            }

            public string Path { get; }

            public string Guid { get; }

            public string MainTypeId { get; }

            public string ImporterTypeId { get; }

            public string[] Labels { get; }

            public string[] DirectDependencies { get; }

            public string[] RecursiveDependencies { get; }
        }
    }
}
