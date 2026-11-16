using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class ProjectRuntimeAndMcpRegistrationTests
    {
        private string testRoot;

        [SetUp]
        public void SetUp()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            testRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "external-runtime-tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(testRoot);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(testRoot))
            {
                Directory.Delete(testRoot, recursive: true);
            }
        }

        [Test]
        public void RuntimeResolutionValidatesPreviewManifestAndEntryPointHash()
        {
            var projectRoot = CreateUnityProject(Path.Combine(testRoot, "RuntimeProject"));
            var resDbRoot = Path.Combine(projectRoot, "Library", "ResDB", "fixture");
            var entryPointPath = WriteRuntime(projectRoot, resDbRoot);

            Assert.That(
                UnityResDBProjectRuntime.TryResolve(
                    projectRoot,
                    out var runtime,
                    out var error,
                    resDbRoot),
                Is.True,
                error);
            Assert.That(runtime.EntryPointPath, Is.EqualTo(entryPointPath));
            Assert.That(runtime.ManifestSha256, Does.Match("^[0-9a-f]{64}$"));

            File.AppendAllText(entryPointPath, "tampered", new UTF8Encoding(false));
            Assert.That(
                UnityResDBProjectRuntime.TryResolve(
                    projectRoot,
                    out _,
                    out var tamperError,
                    resDbRoot),
                Is.False);
            Assert.That(tamperError, Does.Contain("manifest entry"));
        }

        [Test]
        public void ServiceStartRequiresPendingWorkOrCompleteGeneration()
        {
            Assert.That(
                UnityResDBProjectRuntime.ShouldStartService(false, false, false, false),
                Is.False);
            Assert.That(
                UnityResDBProjectRuntime.ShouldStartService(true, false, false, false),
                Is.True);
            Assert.That(
                UnityResDBProjectRuntime.ShouldStartService(false, false, true, false),
                Is.True);
            Assert.That(
                UnityResDBProjectRuntime.ShouldStartService(false, false, false, true),
                Is.True);
            Assert.That(
                UnityResDBProjectRuntime.ShouldStartService(false, true, false, false),
                Is.True);
        }

        [Test]
        public void ManagedMcpLifecyclePreservesUnrelatedProjectConfiguration()
        {
            var repositoryRoot = Path.Combine(testRoot, "Repository");
            Directory.CreateDirectory(Path.Combine(repositoryRoot, ".git"));
            var projectRoot = CreateUnityProject(Path.Combine(repositoryRoot, "FixtureProject"));
            var codexRoot = Path.Combine(repositoryRoot, ".codex");
            Directory.CreateDirectory(codexRoot);
            var configPath = Path.Combine(codexRoot, "config.toml");
            var unrelated =
                "[mcp_servers.unity_fixture]\n" +
                "url = \"http://127.0.0.1:8080/mcp\"\n";
            File.WriteAllText(configPath, unrelated, new UTF8Encoding(false));
            var sentinel = Path.Combine(repositoryRoot, "user-config-sentinel.txt");
            File.WriteAllText(sentinel, "unchanged", new UTF8Encoding(false));
            var store = new UnityResDBCodexMcpRegistrationStore(
                projectRoot,
                repositoryRoot);

            Assert.That(
                store.Inspect().State,
                Is.EqualTo(UnityResDBCodexMcpRegistrationState.Missing));
            store.Configure();
            Assert.That(
                store.Inspect().State,
                Is.EqualTo(UnityResDBCodexMcpRegistrationState.Configured));
            var configured = File.ReadAllText(configPath);
            Assert.That(configured, Does.Contain(unrelated.TrimEnd()));
            Assert.That(configured, Does.Contain("FixtureProject\\\\Library\\\\ResDB"));
            Assert.That(configured, Does.Contain("\"-ProjectRoot\""));
            Assert.That(configured, Does.Contain("\"FixtureProject\""));
            foreach (var tool in new[] { "resdb_status", "res_get_base", "res_search_base", "res_base_dependencies", "res_base_references" })
                Assert.That(configured, Does.Contain("\"" + tool + "\""));
            foreach (var retired in new[] { "res_search", "res_get", "res_dependencies", "res_references" })
                Assert.That(configured, Does.Not.Contain("\"" + retired + "\""));

            File.WriteAllText(
                configPath,
                configured.Replace(
                    "tool_timeout_sec = 30",
                    "tool_timeout_sec = 31"),
                new UTF8Encoding(false));
            Assert.That(
                store.Inspect().State,
                Is.EqualTo(UnityResDBCodexMcpRegistrationState.RepairRequired));
            store.Repair();
            Assert.That(
                store.Inspect().State,
                Is.EqualTo(UnityResDBCodexMcpRegistrationState.Configured));

            store.Remove();
            Assert.That(
                store.Inspect().State,
                Is.EqualTo(UnityResDBCodexMcpRegistrationState.Missing));
            Assert.That(File.ReadAllText(configPath).Trim(), Is.EqualTo(unrelated.Trim()));
            Assert.That(File.ReadAllText(sentinel), Is.EqualTo("unchanged"));
        }

        [Test]
        public void LegacyMcpTableCanBeConvertedToManagedBlock()
        {
            var repositoryRoot = Path.Combine(testRoot, "LegacyRepository");
            Directory.CreateDirectory(Path.Combine(repositoryRoot, ".git"));
            var projectRoot = CreateUnityProject(repositoryRoot);
            var store = new UnityResDBCodexMcpRegistrationStore(
                projectRoot,
                repositoryRoot);
            Directory.CreateDirectory(Path.GetDirectoryName(store.ConfigurationPath));
            var legacy = string.Join(
                "\n",
                store.ExpectedBlock.Split('\n').Where(line =>
                    !line.StartsWith("# BEGIN", StringComparison.Ordinal) &&
                    !line.StartsWith("# END", StringComparison.Ordinal))) + "\n";
            File.WriteAllText(store.ConfigurationPath, legacy, new UTF8Encoding(false));

            var before = store.Inspect();
            Assert.That(
                before.State,
                Is.EqualTo(UnityResDBCodexMcpRegistrationState.RepairRequired));
            Assert.That(before.HasServerBlock, Is.True);
            store.Repair();
            Assert.That(
                store.Inspect().State,
                Is.EqualTo(UnityResDBCodexMcpRegistrationState.Configured));
        }

        [Test]
        public void DuplicateMcpTablesFailClosedWithoutMutation()
        {
            var repositoryRoot = Path.Combine(testRoot, "ConflictRepository");
            Directory.CreateDirectory(Path.Combine(repositoryRoot, ".git"));
            var projectRoot = CreateUnityProject(repositoryRoot);
            var store = new UnityResDBCodexMcpRegistrationStore(
                projectRoot,
                repositoryRoot);
            Directory.CreateDirectory(Path.GetDirectoryName(store.ConfigurationPath));
            var conflict =
                "[mcp_servers.unity_resdb]\ncommand = \"first\"\n\n" +
                "[mcp_servers.unity_resdb]\ncommand = \"second\"\n";
            File.WriteAllText(store.ConfigurationPath, conflict, new UTF8Encoding(false));

            Assert.That(
                store.Inspect().State,
                Is.EqualTo(UnityResDBCodexMcpRegistrationState.Conflict));
            Assert.Throws<InvalidOperationException>(() => store.Repair());
            Assert.Throws<InvalidOperationException>(() => store.Remove());
            Assert.That(File.ReadAllText(store.ConfigurationPath), Is.EqualTo(conflict));
        }

        private static string CreateUnityProject(string projectRoot)
        {
            foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
            {
                Directory.CreateDirectory(Path.Combine(projectRoot, directory));
            }

            return Path.GetFullPath(projectRoot);
        }

        private static string WriteRuntime(string projectRoot, string resDbRoot)
        {
            var runtimeBase = Path.Combine(resDbRoot, "runtime");
            var distributionRoot = Path.Combine(runtimeBase, "sidecar-c4", "win-x64");
            Directory.CreateDirectory(distributionRoot);
            var entryPointPath = Path.Combine(
                distributionRoot,
                UnityResDBProjectRuntime.EntryPointFileName);
            var entryPointBytes = Encoding.ASCII.GetBytes("fixture-entry-point\n");
            File.WriteAllBytes(entryPointPath, entryPointBytes);
            File.WriteAllText(
                Path.Combine(runtimeBase, UnityResDBProjectRuntime.LauncherFileName),
                "# fixture launcher\n",
                new UTF8Encoding(false));

            var files = new object[]
            {
                UnityResDBJson.Object(
                    UnityResDBJson.Member("length", entryPointBytes.LongLength),
                    UnityResDBJson.Member(
                        "path",
                        UnityResDBProjectRuntime.EntryPointFileName),
                    UnityResDBJson.Member(
                        "sha256",
                        UnityResDBJson.Sha256Hex(entryPointBytes)))
            };
            var manifestBytes = UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member(
                        "entry_point",
                        UnityResDBProjectRuntime.EntryPointFileName),
                    UnityResDBJson.Member("files", files),
                    UnityResDBJson.Member(
                        "runtime_identifier",
                        UnityResDBProjectRuntime.RuntimeIdentifier),
                    UnityResDBJson.Member(
                        "runtime_manifest_schema_version",
                        UnityResDBProjectRuntime.RuntimeManifestSchemaVersion),
                    UnityResDBJson.Member(
                        "server_version",
                        UnityResDBExternalControlProtocol.PackageVersion)),
                appendLf: true);
            var manifestPath = Path.Combine(distributionRoot, "runtime-manifest.json");
            File.WriteAllBytes(manifestPath, manifestBytes);
            var activeBytes = UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member(
                        "active_runtime_schema_version",
                        UnityResDBProjectRuntime.ActiveRuntimeSchemaVersion),
                    UnityResDBJson.Member("manifest_file", "runtime-manifest.json"),
                    UnityResDBJson.Member(
                        "manifest_sha256",
                        UnityResDBJson.Sha256Hex(manifestBytes)),
                    UnityResDBJson.Member("runtime_directory", "sidecar-c4/win-x64"),
                    UnityResDBJson.Member(
                        "runtime_identifier",
                        UnityResDBProjectRuntime.RuntimeIdentifier),
                    UnityResDBJson.Member(
                        "server_version",
                        UnityResDBExternalControlProtocol.PackageVersion)),
                appendLf: true);
            File.WriteAllBytes(Path.Combine(runtimeBase, "active-runtime.json"), activeBytes);
            return entryPointPath;
        }
    }
}
