using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class CoverageExclusionSettingsTests
    {
        private const string ProjectId = "71e35d57-7091-4db2-aeca-5a2902729149";
        private const string RecursiveRule = "**/AIWork/**";

        private string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        [Test]
        public void RecursiveDirectoryRuleIsAdmittedAndPreserved()
        {
            Assert.That(AssetDatabase.IsValidFolder("Assets"), Is.True);

            var settings = ParseSettings(
                new[] { "Assets" },
                new[] { RecursiveRule });

            CollectionAssert.AreEqual(new[] { RecursiveRule }, settings.Excludes);
            Assert.That(settings.ContainsPath("Assets/AIWork"), Is.False);
            Assert.That(settings.ContainsPath("Assets/AIWork/Root.asset"), Is.False);
            Assert.That(settings.ContainsPath("Assets/Feature/AIWork"), Is.False);
            Assert.That(settings.ContainsPath("Assets/Feature/AIWork/Deep.asset"), Is.False);
            Assert.That(settings.ContainsPath("Assets/Feature"), Is.True);
        }

        [Test]
        public void WholeDirectorySegmentsAndConcretePrefixesMatch()
        {
            var settings = ParseSettings(
                new[] { "Assets" },
                new[] { "Assets/Generated", RecursiveRule });

            CollectionAssert.AreEqual(
                new[] { RecursiveRule, "Assets/Generated" },
                settings.Excludes);
            Assert.That(settings.ContainsPath("Assets/Generated"), Is.False);
            Assert.That(settings.ContainsPath("Assets/Generated/Nested.asset"), Is.False);
            Assert.That(settings.ContainsPath("Assets/AIWorker/Ordinary.asset"), Is.True);
            Assert.That(settings.ContainsPath("Assets/MyAIWork/Ordinary.asset"), Is.True);
            Assert.That(settings.ContainsPath("Assets/Feature/AIWork.asset"), Is.True);
            Assert.That(settings.ContainsPath("Assets/Ordinary/FileAIWork.asset"), Is.True);
            Assert.That(settings.ContainsPath("Packages/com.example.tools/AIWork/File.asset"), Is.False);
        }

        [Test]
        public void InvalidRulesAndResourceRootsAreRejected()
        {
            var invalidRules = new[]
            {
                "/Assets/AIWork",
                "Assets/../AIWork",
                @"Assets\AIWork",
                "**/AI\nWork/**",
                "Assets/*",
                "**/AIWork/*",
                "Packages/com.example.tools/Generated"
            };
            foreach (var invalidRule in invalidRules)
            {
                Assert.Throws<InvalidDataException>(
                    () => ParseSettings(new[] { "Assets" }, new[] { invalidRule }),
                    "Rule should be rejected: " + invalidRule);
            }

            var missingRoot =
                "Assets/__UnityResDB_CoverageExclusionSettingsTests_Missing_4d19c0c4";
            Assert.That(AssetDatabase.IsValidFolder(missingRoot), Is.False);
            var invalidRoots = new[]
            {
                "/Assets",
                "C:/Outside",
                "Assets/../Outside",
                @"Assets\Outside",
                "Assets/Bad\nRoot",
                "Packages",
                missingRoot
            };
            foreach (var invalidRoot in invalidRoots)
            {
                Assert.Throws<InvalidDataException>(
                    () => ParseSettings(new[] { invalidRoot }, new[] { RecursiveRule }),
                    "Root should be rejected: " + invalidRoot);
            }
        }

        [Test]
        public void RealEditorSettingsMatchFormalBindingIdentity()
        {
            var bytes = CreateSettingsBytes(
                new[] { "Assets" },
                new[] { "Assets/Generated", RecursiveRule });

            var editor = UnityResDBSettings.Parse(ProjectRoot, bytes);
            var formal = UnityResDBProjectBindingSettings.Parse(ProjectRoot, bytes);

            Assert.That(editor.ProjectId, Is.EqualTo(formal.ProjectId));
            Assert.That(editor.InstanceId, Is.EqualTo(formal.InstanceId));
            Assert.That(editor.SettingsHash, Is.EqualTo(formal.SettingsHash));
            Assert.That(editor.NormalizedProjectRoot, Is.EqualTo(formal.ProjectRoot));
            CollectionAssert.AreEqual(editor.Roots, formal.Roots);
            CollectionAssert.AreEqual(editor.Excludes, formal.Excludes);
            CollectionAssert.AreEqual(
                new[] { RecursiveRule, "Assets/Generated" },
                editor.Excludes);
        }

        private UnityResDBSettings ParseSettings(string[] roots, string[] excludes)
        {
            var bytes = CreateSettingsBytes(roots, excludes);
            return UnityResDBSettings.Parse(ProjectRoot, bytes);
        }

        private static byte[] CreateSettingsBytes(string[] roots, string[] excludes)
        {
            return UnityResDBProjectBindingSettings.CreateAdoptionBytes(
                ProjectId,
                roots,
                excludes);
        }
    }
}
