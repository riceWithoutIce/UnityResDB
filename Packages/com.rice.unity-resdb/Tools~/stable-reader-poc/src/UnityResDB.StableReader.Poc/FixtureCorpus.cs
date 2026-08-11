using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.StableReader;

internal sealed record FixtureManifestEntry(
    string RelativePath,
    long Bytes,
    string Sha256,
    string ResourceClass,
    string SelectionReason);

internal sealed record FixtureMeasurement(
    long WallMicroseconds,
    long CpuMicroseconds,
    long ManagedAllocatedBytes,
    long WorkingSetBeforeBytes,
    long PeakWorkingSetBytes,
    long WorkingSetAfterBytes,
    long PrivateBytesBefore,
    long PeakPrivateBytes,
    long PrivateBytesAfter,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections,
    long? CancellationLatencyMicroseconds);

internal sealed record FixtureResult(
    string Name,
    string ExpectedOutcome,
    string ActualOutcome,
    bool Passed,
    string? Difference,
    IReadOnlyList<string> Evidence,
    IReadOnlyList<AssetReadOutcome> AssetOutcomes,
    GenerationEvaluation? Generation,
    FixtureMeasurement Measurement);

internal sealed class FixtureCorpus
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    private readonly PocOptions options;
    private readonly PocLayout layout;
    private readonly MetaFirstCoordinator coordinator;
    private readonly List<FixtureManifestEntry> manifest = new();

    public FixtureCorpus(
        PocOptions options,
        PocLayout layout,
        MetaFirstCoordinator coordinator)
    {
        this.options = options;
        this.layout = layout;
        this.coordinator = coordinator;
    }

    public IReadOnlyList<FixtureManifestEntry> Manifest => manifest;

    public async Task<IReadOnlyList<FixtureResult>> RunAsync()
    {
        var results = new List<FixtureResult>
        {
            await RunStablePrefabAsync().ConfigureAwait(false),
            await RunBinaryNativeAssetAsync().ConfigureAwait(false),
            await RunPluginImporterEmptyKeyAsync().ConfigureAwait(false),
            await RunPluginImporterRepeatedOpaqueKeyAsync().ConfigureAwait(false),
            await RunOpaqueExternalObjectAsync().ConfigureAwait(false),
            await RunCodeTargetsAsync().ConfigureAwait(false),
            await RunMissingMetaAsync().ConfigureAwait(false),
            await RunInvalidMetaAsync().ConfigureAwait(false),
            await RunStableParseErrorAsync().ConfigureAwait(false),
            await RunEncodingBoundaryAsync().ConfigureAwait(false),
            await RunForbiddenYamlShapesAsync().ConfigureAwait(false),
            await RunSameLengthWriteRetryAsync().ConfigureAwait(false),
            await RunReplaceDuringReadAsync().ConfigureAwait(false),
            await RunMoveDuringReadAsync().ConfigureAwait(false),
            await RunDeleteDuringReadAsync().ConfigureAwait(false),
            await RunPairSealMetaChangeAsync().ConfigureAwait(false),
            await RunWeakStableAsync().ConfigureAwait(false),
            await RunWeakSecondPassDriftAsync().ConfigureAwait(false),
            await RunCancellationAsync().ConfigureAwait(false),
            await RunLockedTextStableAsync().ConfigureAwait(false),
            await RunLockedTextWrongHashAsync().ConfigureAwait(false),
            await RunLockedTextSameLengthMutationAsync().ConfigureAwait(false),
            await RunLockedTextPathReplacementAsync().ConfigureAwait(false),
            await RunLockedTextCancellationAsync().ConfigureAwait(false),
            await RunFileLocalFailureDoesNotBlockAsync().ConfigureAwait(false),
            await RunDuplicateGuidAsync().ConfigureAwait(false),
            await RunUnstableWorkspaceAsync().ConfigureAwait(false)
        };
        return results;
    }

    private Task<FixtureResult> RunPluginImporterEmptyKeyAsync()
    {
        return MeasureAsync("plugin_importer_empty_key", "success", async () =>
        {
            const string guid = "10101010101010101010101010101010";
            var root = CreateFixtureRoot("plugin-importer-empty-key");
            var source = Path.Combine(root, "plugin.dll");
            WriteBinary(source, 4 * 1024, 0x19);
            WriteMeta(source, $$"""
                fileFormatVersion: 2
                guid: {{guid}}
                PluginImporter:
                  externalObjects: {}
                  platformData:
                  - first:
                      : Platform
                    second:
                      enabled: 0
                      settings:
                        CPU: AnyCPU
                """);
            AddPairToManifest(
                source,
                "opaque",
                "PluginImporter platform map with an empty key");

            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario("plugin_importer_empty_key", source),
                CancellationToken.None).ConfigureAwait(false);
            var differences = new List<string>();
            Require(outcome.Success, "PluginImporter empty key was rejected.", differences);
            Require(outcome.Node?.Guid == guid, "PluginImporter GUID was not retained.", differences);
            Require(outcome.Node?.ExternalObjectEdges.Count == 0,
                "Skipped PluginImporter platform data created an external edge.",
                differences);
            return Assertion("success", differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunPluginImporterRepeatedOpaqueKeyAsync()
    {
        return MeasureAsync("plugin_importer_repeated_opaque_key", "success", async () =>
        {
            const string guid = "20202020202020202020202020202020";
            var root = CreateFixtureRoot("plugin-importer-repeated-opaque-key");
            var source = Path.Combine(root, "extension.bin");
            WriteBinary(source, 4 * 1024, 0x29);
            WriteMeta(source, $$"""
                fileFormatVersion: 2
                guid: {{guid}}
                PluginImporter:
                  externalObjects: {}
                  platformData:
                    data:
                      first:
                        Any:
                      second:
                        enabled: 0
                        settings: {}
                    data:
                      first:
                        Editor: Editor
                      second:
                        enabled: 1
                        settings: {}
                """);
            AddPairToManifest(
                source,
                "opaque",
                "PluginImporter platform map with repeated opaque container keys");

            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario("plugin_importer_repeated_opaque_key", source),
                CancellationToken.None).ConfigureAwait(false);
            var differences = new List<string>();
            Require(outcome.Success,
                "Repeated keys in skipped PluginImporter data were rejected.",
                differences);
            Require(outcome.Node?.Guid == guid,
                "PluginImporter GUID was not retained.",
                differences);
            Require(outcome.Node?.ExternalObjectEdges.Count == 0,
                "Skipped PluginImporter platform data created an external edge.",
                differences);
            return Assertion("success", differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunStablePrefabAsync()
    {
        return MeasureAsync("stable_prefab_identity", "success", async () =>
        {
            const string guid = "11111111111111111111111111111111";
            var root = CreateFixtureRoot("stable-prefab");
            var source = Path.Combine(root, "stable.prefab");
            WriteText(source, "--- !u!1 &1\nGameObject:\n  m_Name: Stable\n");
            WriteMeta(source, BasicMeta(guid));
            AddPairToManifest(source, "yaml_candidate", "Stable prefab meta-first identity");

            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario("stable_prefab_identity", source),
                CancellationToken.None).ConfigureAwait(false);
            var differences = new List<string>();
            Require(outcome.Success, "Expected a stable candidate.", differences);
            Require(outcome.CandidateFactsReady, "Stable candidate facts were not ready.", differences);
            Require(outcome.Node?.Guid == guid, "Root guid was not preserved.", differences);
            Require(outcome.Node?.ResourceClass == "yaml_candidate", "Prefab class mismatch.", differences);
            Require(outcome.Node?.SourceSha256 == HashFile(source), "Published source hash is not current.", differences);
            Require(outcome.Telemetry.SourceReadCalls == 1, "Prefab source was not read exactly once.", differences);
            Require(outcome.Telemetry.IdentityModes.Contains("strong"), "Strong identity was not exercised.", differences);
            return Assertion("success", differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunBinaryNativeAssetAsync()
    {
        return MeasureAsync("binary_registered_extension_is_opaque", "success", async () =>
        {
            const string guid = "12121212121212121212121212121212";
            var root = CreateFixtureRoot("binary-native-asset");
            var source = Path.Combine(root, "native.asset");
            WriteBinary(source, 8 * 1024, 0x00);
            WriteMeta(source, BasicMeta(guid));
            AddPairToManifest(
                source,
                "opaque",
                "Registered extension with bounded binary evidence");
            var sourceHashBefore = HashFile(source);
            var sourceWriteTimeBefore = File.GetLastWriteTimeUtc(source);

            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario("binary_registered_extension_is_opaque", source),
                CancellationToken.None).ConfigureAwait(false);
            var reopenedExclusive = false;
            try
            {
                using var reopened = new FileStream(
                    source,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.None);
                reopenedExclusive = true;
            }
            catch (IOException)
            {
            }

            var differences = new List<string>();
            Require(outcome.Success, "Binary native asset did not retain identity.", differences);
            Require(outcome.Node?.Guid == guid, "Binary native asset GUID was not retained.", differences);
            Require(outcome.Node?.ResourceClass == "opaque",
                "Binary native asset crossed the YAML Provider boundary.", differences);
            Require(outcome.Node?.OutgoingCoverage == "meta_only",
                "Binary native asset did not retain meta-only coverage.", differences);
            Require(outcome.Node?.SourceSha256 == sourceHashBefore &&
                HashFile(source) == sourceHashBefore &&
                File.GetLastWriteTimeUtc(source) == sourceWriteTimeBefore,
                "Binary evidence capture modified the source file.", differences);
            Require(reopenedExclusive,
                "Binary evidence capture retained an open source stream.", differences);
            Require(
                StableResourceClassPolicy.Classify("invalid.asset", new byte[] { 0xff }) ==
                    "yaml_candidate",
                "Invalid UTF-8 without binary control evidence bypassed the YAML Provider.",
                differences);
            return Assertion("success", differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunOpaqueExternalObjectAsync()
    {
        return MeasureAsync("opaque_external_object", "success", async () =>
        {
            const string sourceGuid = "22222222222222222222222222222222";
            const string targetGuid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
            const string blockTargetGuid = "cccccccccccccccccccccccccccccccc";
            const string decoyGuid = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
            var root = CreateFixtureRoot("opaque-external-object");
            var source = Path.Combine(root, "model.fbx");
            WriteBinary(source, 256 * 1024, 0x42);
            WriteMeta(source, $$"""
                fileFormatVersion: 2
                guid: {{sourceGuid.ToUpperInvariant()}}
                ModelImporter:
                  externalObjects:
                  - second: {fileID: 9223372036854775000, guid: {{targetGuid}}, type: 2}
                    first:
                      type: "UnityEngine:Material"
                      assembly: UnityEngine.CoreModule
                      name: Body
                  - first:
                      type: "UnityEngine:Material"
                      assembly: UnityEngine.CoreModule
                      name: BlockShape
                    second:
                      fileID: 2100000
                      guid: {{blockTargetGuid}}
                      type: 2
                  - first:
                      type: "UnityEngine:Material"
                      assembly: UnityEngine.CoreModule
                      name: NullTarget
                    second: {instanceID: 0}
                  defaultReferences:
                  - guid: {{decoyGuid}}
                NonImporterData:
                  externalObjects:
                  - first:
                      type: "UnityEngine:Material"
                      assembly: UnityEngine.CoreModule
                      name: Decoy
                    second: {fileID: 2100000, guid: {{decoyGuid}}, type: 2}
                """);
            AddPairToManifest(source, "opaque", "Opaque FBX with reviewed externalObjects remap");

            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario("opaque_external_object", source),
                CancellationToken.None).ConfigureAwait(false);
            var edge = outcome.Node?.ExternalObjectEdges.SingleOrDefault(
                value => value.TargetGuid == targetGuid);
            var blockEdge = outcome.Node?.ExternalObjectEdges.SingleOrDefault(
                value => value.TargetGuid == blockTargetGuid);
            var differences = new List<string>();
            Require(outcome.Success, "Opaque identity did not succeed.", differences);
            Require(outcome.Node?.Guid == sourceGuid, "GUID normalization failed.", differences);
            Require(outcome.Node?.ResourceClass == "opaque", "FBX was not opaque.", differences);
            Require(outcome.Node?.OutgoingCoverage == "meta_only", "Opaque coverage was not meta_only.", differences);
            Require(edge?.TargetGuid == targetGuid, "externalObjects target was not captured.", differences);
            Require(edge?.RelationType == "meta_external_object", "Relation type mismatch.", differences);
            Require(edge?.TargetFileId == 9223372036854775000L, "Int64 fileID was not retained.", differences);
            Require(edge?.FirstType == "UnityEngine:Material", "first.type evidence was not retained.", differences);
            Require(blockEdge?.TargetFileId == 2100000L && blockEdge.FirstName == "BlockShape",
                "Block second mapping was not retained.", differences);
            Require(outcome.Node?.ExternalObjectEdges.Count == 2,
                "Non-Importer externalObjects escaped the reviewed scope.", differences);
            Require(outcome.Node?.ExternalObjectEdges.All(value => value.TargetGuid != decoyGuid) == true,
                "defaultReferences decoy created an edge.", differences);
            return Assertion("success", differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunCodeTargetsAsync()
    {
        return MeasureAsync("code_targets", "valid_complete", async () =>
        {
            var root = CreateFixtureRoot("code-targets");
            var script = Path.Combine(root, "Example.cs");
            var shader = Path.Combine(root, "Example.shader");
            WriteText(script, "internal sealed class Example {}\n");
            WriteMeta(script, BasicMeta("33333333333333333333333333333333", "MonoImporter"));
            WriteText(shader, "Shader \"Hidden/Example\" { SubShader { Pass {} } }\n");
            WriteMeta(shader, BasicMeta("44444444444444444444444444444444", "ShaderImporter"));
            AddPairToManifest(script, "code_target", "MonoScript identity-only target");
            AddPairToManifest(shader, "code_target", "Shader identity-only target");

            var outcomes = new[]
            {
                await coordinator.ProcessAsync(
                    new AssetReadScenario("mono_script_target", script),
                    CancellationToken.None).ConfigureAwait(false),
                await coordinator.ProcessAsync(
                    new AssetReadScenario("shader_target", shader),
                    CancellationToken.None).ConfigureAwait(false)
            };
            var generation = MetaFirstCoordinator.EvaluateGeneration(outcomes);
            var differences = new List<string>();
            Require(outcomes.All(value => value.Success), "A code target failed identity capture.", differences);
            Require(outcomes.All(value => value.Node?.ResourceClass == "code_target"),
                "Code target classification mismatch.", differences);
            Require(outcomes.All(value => value.Node?.OutgoingCoverage == "identity_only"),
                "Code target coverage was not identity_only.", differences);
            Require(generation.Status == "valid_complete" && generation.FactsPublished,
                "Code target generation was not complete.", differences);
            return Assertion(generation.Status, differences, outcomes, generation);
        });
    }

    private Task<FixtureResult> RunMissingMetaAsync()
    {
        return MeasureAsync("missing_meta_skips_source", "missing_meta", async () =>
        {
            var root = CreateFixtureRoot("missing-meta");
            var source = Path.Combine(root, "missing.prefab");
            WriteLargeFile(source, 1, 0x31);
            AddManifest(source, "yaml_candidate", "Missing .meta must stop before source read");

            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario("missing_meta_skips_source", source),
                CancellationToken.None).ConfigureAwait(false);
            var differences = new List<string>();
            Require(outcome.Outcome == "missing_meta", "Missing meta taxonomy mismatch.", differences);
            Require(outcome.Telemetry.SourceReadCalls == 0, "Source was read despite missing meta.", differences);
            Require(!outcome.CandidateFactsReady && outcome.Node == null,
                "Missing meta created a normal node.", differences);
            return Assertion(outcome.Outcome, differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunInvalidMetaAsync()
    {
        return MeasureAsync("invalid_meta_skips_source", "invalid_meta", async () =>
        {
            var root = CreateFixtureRoot("invalid-meta");
            var source = Path.Combine(root, "invalid.prefab");
            WriteLargeFile(source, 1, 0x32);
            WriteMeta(source, "fileFormatVersion: 2\nguid: not-a-guid\n");
            AddPairToManifest(source, "yaml_candidate", "Invalid root identity must stop before source read");

            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario("invalid_meta_skips_source", source),
                CancellationToken.None).ConfigureAwait(false);
            var differences = new List<string>();
            Require(outcome.Outcome == "invalid_meta", "Invalid meta taxonomy mismatch.", differences);
            Require(outcome.LastFailureCode == "invalid_meta_guid", "Invalid GUID reason was lost.", differences);
            Require(outcome.Telemetry.SourceReadCalls == 0, "Source was read despite invalid meta.", differences);
            Require(outcome.Attempts == 1, "Stable invalid meta was retried.", differences);
            return Assertion(outcome.Outcome, differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunStableParseErrorAsync()
    {
        return MeasureAsync("stable_parse_error_not_retried", "invalid_meta", async () =>
        {
            const string guid = "55555555555555555555555555555555";
            var root = CreateFixtureRoot("stable-parse-error");
            var source = Path.Combine(root, "duplicate.prefab");
            WriteLargeFile(source, 1, 0x33);
            WriteMeta(source, $"fileFormatVersion: 2\nguid: {guid}\nguid: {guid}\n");
            AddPairToManifest(source, "malformed_meta", "Stable duplicate-key error must not retry");

            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario("stable_parse_error_not_retried", source),
                CancellationToken.None).ConfigureAwait(false);
            var differences = new List<string>();
            Require(outcome.Outcome == "invalid_meta", "Stable parse error taxonomy mismatch.", differences);
            Require(outcome.LastFailureCode == "duplicate_key", "Duplicate key was not detected.", differences);
            Require(outcome.Attempts == 1, "Stable parse error retried.", differences);
            Require(outcome.Telemetry.SourceReadCalls == 0, "Source was read after meta parse failure.", differences);
            return Assertion(outcome.Outcome, differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunEncodingBoundaryAsync()
    {
        return MeasureAsync("meta_utf8_boundary", "utf8_bom_pass_utf16_fail", async () =>
        {
            var root = CreateFixtureRoot("encoding-boundary");
            var utf8Source = Path.Combine(root, "utf8.asset");
            var utf16Source = Path.Combine(root, "utf16.asset");
            WriteText(utf8Source, "value\n");
            WriteTextWithBom(utf8Source + ".meta", BasicMeta("66666666666666666666666666666666"));
            WriteText(utf16Source, "value\n");
            File.WriteAllText(
                utf16Source + ".meta",
                BasicMeta("77777777777777777777777777777777"),
                Encoding.Unicode);
            AddPairToManifest(utf8Source, "meta_encoding", "UTF-8 BOM is accepted");
            AddPairToManifest(utf16Source, "meta_encoding", "UTF-16 BOM is rejected");

            var utf8 = await coordinator.ProcessAsync(
                new AssetReadScenario("utf8_bom", utf8Source),
                CancellationToken.None).ConfigureAwait(false);
            var utf16 = await coordinator.ProcessAsync(
                new AssetReadScenario("utf16_rejected", utf16Source),
                CancellationToken.None).ConfigureAwait(false);
            var differences = new List<string>();
            Require(utf8.Success, "UTF-8 BOM meta was rejected.", differences);
            Require(utf16.Outcome == "invalid_meta" && utf16.LastFailureCode == "invalid_utf8",
                "UTF-16 meta was not rejected as invalid_utf8.", differences);
            Require(utf16.Telemetry.SourceReadCalls == 0, "UTF-16 meta allowed a source read.", differences);
            return Assertion("utf8_bom_pass_utf16_fail", differences, new[] { utf8, utf16 });
        });
    }

    private Task<FixtureResult> RunForbiddenYamlShapesAsync()
    {
        return MeasureAsync("meta_forbidden_yaml_shapes", "all_rejected", async () =>
        {
            var root = CreateFixtureRoot("forbidden-yaml-shapes");
            var cases = new[]
            {
                ("anchor", "data_anchor_not_supported", "fileFormatVersion: 2\nguid: &identity 88888888888888888888888888888888\n"),
                ("alias", "alias_not_supported", "fileFormatVersion: 2\nguid: *identity\n"),
                ("merge", "merge_key_not_supported", "fileFormatVersion: 2\nguid: 88888888888888888888888888888888\nImporter:\n  <<: {}\n"),
                ("complex", "complex_mapping_key_not_supported", "fileFormatVersion: 2\nguid: 88888888888888888888888888888888\n? [a, b]\n: value\n")
            };
            var outcomes = new List<AssetReadOutcome>();
            var differences = new List<string>();
            foreach (var item in cases)
            {
                var source = Path.Combine(root, item.Item1 + ".asset");
                WriteText(source, "value\n");
                WriteMeta(source, item.Item3);
                AddPairToManifest(source, "malformed_meta", $"Reject {item.Item1} YAML shape");
                var outcome = await coordinator.ProcessAsync(
                    new AssetReadScenario(item.Item1, source),
                    CancellationToken.None).ConfigureAwait(false);
                outcomes.Add(outcome);
                Require(outcome.Outcome == "invalid_meta" && outcome.LastFailureCode == item.Item2,
                    $"{item.Item1} produced {outcome.Outcome}/{outcome.LastFailureCode}.", differences);
                Require(outcome.Telemetry.SourceReadCalls == 0,
                    $"{item.Item1} allowed a source read.", differences);
            }

            return Assertion("all_rejected", differences, outcomes);
        });
    }

    private Task<FixtureResult> RunSameLengthWriteRetryAsync()
    {
        return MeasureAsync("same_length_write_retry", "success_after_retry", async () =>
        {
            const string guid = "99999999999999999999999999999999";
            var root = CreateFixtureRoot("same-length-write");
            var source = Path.Combine(root, "write.asset");
            WriteLargeFile(source, options.LargeFileMiB, 0x40);
            WriteMeta(source, BasicMeta(guid));
            AddPairToManifest(source, "mutation", "Same-length write while the first source handle is reading");
            FileStream? heldWriter = null;
            var mutations = 0;
            AssetReadOutcome outcome;
            try
            {
                outcome = await coordinator.ProcessAsync(
                    new AssetReadScenario(
                        "same_length_write_retry",
                        source,
                        SourceProbeFactory: attempt => attempt == 0
                            ? new DelegateReadProgressProbe(
                                StableFileReader.BufferSize,
                                pass => pass == 1,
                                () =>
                                {
                                    heldWriter = new FileStream(
                                        source,
                                        FileMode.Open,
                                        FileAccess.Write,
                                        FileShare.ReadWrite | FileShare.Delete,
                                        4096,
                                        FileOptions.WriteThrough);
                                    heldWriter.Position = 0;
                                    heldWriter.WriteByte(0x7f);
                                    heldWriter.Flush(flushToDisk: true);
                                    mutations++;
                                })
                            : null),
                    CancellationToken.None).ConfigureAwait(false);
            }
            finally
            {
                heldWriter?.Dispose();
            }

            var differences = new List<string>();
            Require(mutations == 1, "Same-length mutation did not execute exactly once.", differences);
            Require(outcome.Success && outcome.Attempts == 2,
                "Same-length mutation did not converge on one bounded retry.", differences);
            Require(outcome.Node?.SourceSha256 == HashFile(source),
                "Retry candidate contains a mixed or stale source hash.", differences);
            Require(outcome.CandidateFactsReady, "Stable retry did not produce candidate facts.", differences);
            return Assertion("success_after_retry", differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunReplaceDuringReadAsync()
    {
        return RunSingleMutationFailureAsync(
            "replace_during_read",
            "replace",
            (source, root) =>
            {
                var replacement = Path.Combine(root, "replacement.bin");
                var displaced = Path.Combine(root, "displaced.bin");
                WriteLargeFile(replacement, options.LargeFileMiB, 0x52);
                AddManifest(replacement, "mutation_input", "Replacement payload");
                File.Move(source, displaced);
                File.Move(replacement, source);
            });
    }

    private Task<FixtureResult> RunMoveDuringReadAsync()
    {
        return RunSingleMutationFailureAsync(
            "move_during_read",
            "move",
            (source, root) => File.Move(source, Path.Combine(root, "moved.asset")));
    }

    private Task<FixtureResult> RunDeleteDuringReadAsync()
    {
        return RunSingleMutationFailureAsync(
            "delete_during_read",
            "delete",
            (source, _) => File.Delete(source));
    }

    private Task<FixtureResult> RunSingleMutationFailureAsync(
        string fixtureName,
        string mutationName,
        Action<string, string> mutation)
    {
        return MeasureAsync(fixtureName, "hot_file", async () =>
        {
            var root = CreateFixtureRoot(fixtureName.Replace('_', '-'));
            var source = Path.Combine(root, mutationName + ".asset");
            WriteLargeFile(source, options.LargeFileMiB, 0x51);
            WriteMeta(source, BasicMeta("abababababababababababababababab"));
            AddPairToManifest(source, "mutation", $"{mutationName} while source handle is reading");
            var mutations = 0;
            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario(
                    fixtureName,
                    source,
                    SourceProbeFactory: _ => new DelegateReadProgressProbe(
                        StableFileReader.BufferSize,
                        pass => pass == 1,
                        () =>
                        {
                            mutation(source, root);
                            mutations++;
                        }),
                    MaxRetries: 0),
                CancellationToken.None).ConfigureAwait(false);

            var differences = new List<string>();
            Require(mutations == 1, $"{mutationName} mutation did not execute.", differences);
            Require(outcome.Outcome == "hot_file" && outcome.LastFailureCode == "changed_during_read",
                $"{mutationName} taxonomy was {outcome.Outcome}/{outcome.LastFailureCode}.", differences);
            Require(!outcome.CandidateFactsReady && outcome.Node == null,
                $"{mutationName} exposed mixed candidate facts.", differences);
            Require(outcome.Attempts == 1, $"{mutationName} ignored MaxRetries=0.", differences);
            return Assertion(outcome.Outcome, differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunPairSealMetaChangeAsync()
    {
        return MeasureAsync("meta_changes_before_pair_seal", "success_after_retry", async () =>
        {
            const string guid = "cdcdcdcdcdcdcdcdcdcdcdcdcdcdcdcd";
            const string target = "dededededededededededededededede";
            var root = CreateFixtureRoot("pair-seal-meta-change");
            var source = Path.Combine(root, "pair.prefab");
            WriteLargeFile(source, 1, 0x62);
            WriteMeta(source, BasicMeta(guid));
            AddPairToManifest(source, "mutation", "Meta changes after source read but before pair seal");
            var mutations = 0;
            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario(
                    "meta_changes_before_pair_seal",
                    source,
                    BeforePairSeal: attempt =>
                    {
                        if (attempt != 0)
                        {
                            return;
                        }

                        WriteMeta(source, ExternalObjectMeta(guid, target));
                        mutations++;
                    }),
                CancellationToken.None).ConfigureAwait(false);

            var differences = new List<string>();
            Require(mutations == 1, "Meta pair mutation did not execute exactly once.", differences);
            Require(outcome.Success && outcome.Attempts == 2,
                "Meta pair change did not converge after one retry.", differences);
            Require(outcome.Node?.ExternalObjectEdges.SingleOrDefault()?.TargetGuid == target,
                "Retry published facts from the old meta epoch.", differences);
            Require(outcome.Node?.MetaSha256 == HashFile(source + ".meta"),
                "Pair seal meta hash does not match the final meta.", differences);
            return Assertion("success_after_retry", differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunWeakStableAsync()
    {
        return MeasureAsync("weak_identity_stable_pair", "success", async () =>
        {
            var root = CreateFixtureRoot("weak-stable");
            var source = Path.Combine(root, "weak.fbx");
            WriteLargeFile(source, 1, 0x70);
            WriteMeta(source, BasicMeta("efefefefefefefefefefefefefefefef", "ModelImporter"));
            AddPairToManifest(source, "weak_identity", "Forced weak identity pair snapshot");

            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario("weak_identity_stable_pair", source, ForceWeakIdentity: true),
                CancellationToken.None).ConfigureAwait(false);
            var differences = new List<string>();
            Require(outcome.Success, "Stable weak pair did not succeed.", differences);
            Require(outcome.Telemetry.IdentityModes.SequenceEqual(new[] { "weak" }),
                "Forced weak pair reported a non-weak identity mode.", differences);
            Require(outcome.Telemetry.CompleteHashPasses >= 9,
                "Weak pair did not perform two complete pair snapshots plus meta sandwich validation.", differences);
            Require(outcome.Telemetry.QuietWaitMilliseconds >= options.QuietWindowMilliseconds * 4,
                "Weak pair quiet windows were not measured.", differences);
            return Assertion(outcome.Outcome, differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunWeakSecondPassDriftAsync()
    {
        return MeasureAsync("weak_second_pass_drift", "hot_file", async () =>
        {
            var root = CreateFixtureRoot("weak-second-pass-drift");
            var source = Path.Combine(root, "drift.asset");
            WriteLargeFile(source, options.LargeFileMiB, 0x71);
            WriteMeta(source, BasicMeta("12121212121212121212121212121212"));
            AddPairToManifest(source, "weak_identity", "Mutation during weak second complete hash");
            var mutations = 0;
            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario(
                    "weak_second_pass_drift",
                    source,
                    ForceWeakIdentity: true,
                    SourceProbeFactory: _ => new DelegatePassCompletionProbe(
                        pass => pass == 1,
                        () =>
                        {
                            using var writer = new FileStream(
                                source,
                                FileMode.Open,
                                FileAccess.Write,
                                FileShare.ReadWrite | FileShare.Delete);
                            writer.Position = 0;
                            writer.WriteByte(0x72);
                            writer.Flush(flushToDisk: true);
                            mutations++;
                        }),
                    MaxRetries: 0),
                CancellationToken.None).ConfigureAwait(false);
            var differences = new List<string>();
            Require(mutations == 1, "Weak second-pass mutation did not execute.", differences);
            Require(outcome.Outcome == "hot_file" && outcome.LastFailureCode == "changed_during_read",
                "Weak drift was not rejected as changed_during_read/hot_file.", differences);
            Require(!outcome.CandidateFactsReady, "Weak drift exposed candidate facts.", differences);
            var sourcePasses = outcome.Telemetry.Passes
                .Where(value => value.Stage == "source" && value.Sha256 != null)
                .OrderBy(value => value.Pass)
                .ToArray();
            Require(sourcePasses.Length == 2 &&
                !string.Equals(sourcePasses[0].Sha256, sourcePasses[1].Sha256, StringComparison.Ordinal),
                "Weak drift did not exercise the complete-hash mismatch branch.", differences);
            Require(outcome.Message?.Contains("matching complete hashes", StringComparison.Ordinal) == true,
                "Weak drift failure reason did not identify the hash mismatch.", differences);
            return Assertion(outcome.Outcome, differences, new[] { outcome });
        });
    }

    private Task<FixtureResult> RunCancellationAsync()
    {
        return MeasureAsync("cancellation_during_source_hash", "cancelled", async () =>
        {
            var root = CreateFixtureRoot("cancellation");
            var source = Path.Combine(root, "cancel.asset");
            WriteLargeFile(source, options.LargeFileMiB, 0x73);
            WriteMeta(source, BasicMeta("13131313131313131313131313131313"));
            AddPairToManifest(source, "cancellation", "Cancellation at a 64 KiB read boundary");
            using var cancellation = new CancellationTokenSource();
            long requestedTicks = 0;
            var outcome = await coordinator.ProcessAsync(
                new AssetReadScenario(
                    "cancellation_during_source_hash",
                    source,
                    SourceProbeFactory: _ => new DelegateReadProgressProbe(
                        StableFileReader.BufferSize,
                        pass => pass == 1,
                        () =>
                        {
                            requestedTicks = Stopwatch.GetTimestamp();
                            cancellation.Cancel();
                        }),
                    MaxRetries: 0),
                cancellation.Token).ConfigureAwait(false);
            var observedTicks = Stopwatch.GetTimestamp();
            var latency = requestedTicks == 0
                ? (long?)null
                : ToMicroseconds(observedTicks - requestedTicks);
            var differences = new List<string>();
            Require(outcome.Outcome == "cancelled", "Cancellation taxonomy mismatch.", differences);
            Require(requestedTicks != 0, "Cancellation probe did not execute.", differences);
            Require(!outcome.CandidateFactsReady, "Cancelled read exposed candidate facts.", differences);
            var cancelledSourceBytes = outcome.Telemetry.Passes
                .Where(value => value.Stage == "source")
                .Sum(value => value.BytesRead);
            Require(cancelledSourceBytes <= StableFileReader.BufferSize,
                "Cancellation was not observed at the first 64 KiB source boundary.", differences);
            return Assertion(outcome.Outcome, differences, new[] { outcome }, cancellationLatency: latency);
        });
    }

    private Task<FixtureResult> RunLockedTextStableAsync()
    {
        return MeasureAsync("locked_text_stable", "success", () =>
        {
            var root = CreateFixtureRoot("locked-text-stable");
            var source = Path.Combine(root, "stable.unity");
            WriteLargeFile(source, 1, 0x61);
            AddManifest(source, "locked_text", "Single-handle text and SHA-256 consumption");
            var request = LockedTextRequest(source);

            using var session = LockedSourceTextSession.Open(request, CancellationToken.None);
            var text = session.Reader.ReadToEnd();
            var completion = session.Complete();
            var weakRejected = false;
            try
            {
                using var unused = LockedSourceTextSession.Open(
                    request with { ForceWeakIdentity = true },
                    CancellationToken.None);
            }
            catch (StableReaderException exception)
            {
                weakRejected = exception.Code == "strong_identity_required";
            }

            var differences = new List<string>();
            Require(completion.Success && completion.Seal != null,
                "Stable locked text did not complete.", differences);
            Require(completion.BytesRead == request.ExpectedLength && text.Length == request.ExpectedLength,
                "Stable locked text did not consume the complete source once.", differences);
            Require(string.Equals(completion.Sha256, request.ExpectedSha256, StringComparison.Ordinal),
                "Stable locked text hash differs from its locked evidence.", differences);
            Require(weakRejected, "The locked text lane silently accepted weak identity.", differences);
            return Task.FromResult(Assertion(completion.Outcome, differences, Array.Empty<AssetReadOutcome>()));
        });
    }

    private Task<FixtureResult> RunLockedTextWrongHashAsync()
    {
        return MeasureAsync("locked_text_wrong_hash", "locked_hash_mismatch", () =>
        {
            var root = CreateFixtureRoot("locked-text-wrong-hash");
            var source = Path.Combine(root, "wrong-hash.unity");
            WriteLargeFile(source, 1, 0x62);
            AddManifest(source, "locked_text", "Reject incorrect locked SHA-256");
            var request = LockedTextRequest(source) with { ExpectedSha256 = new string('0', 64) };

            using var session = LockedSourceTextSession.Open(request, CancellationToken.None);
            session.Reader.ReadToEnd();
            var completion = session.Complete();
            var differences = new List<string>();
            Require(!completion.Success && completion.Outcome == "locked_hash_mismatch",
                "Incorrect locked SHA-256 was not rejected.", differences);
            Require(completion.BytesRead == request.ExpectedLength && completion.Seal == null,
                "Wrong-hash rejection did not retain complete-read evidence.", differences);
            return Task.FromResult(Assertion(completion.Outcome, differences, Array.Empty<AssetReadOutcome>()));
        });
    }

    private Task<FixtureResult> RunLockedTextSameLengthMutationAsync()
    {
        return MeasureAsync("locked_text_same_length_mutation", "changed_during_read", () =>
        {
            var root = CreateFixtureRoot("locked-text-same-length-mutation");
            var source = Path.Combine(root, "mutated.unity");
            WriteLargeFile(source, 2, 0x63);
            AddManifest(source, "locked_text_mutation", "Same-length mutation during locked text consumption");
            var mutations = 0;
            var request = LockedTextRequest(source) with
            {
                Probe = new DelegateReadProgressProbe(
                    StableFileReader.BufferSize,
                    pass => pass == 1,
                    () =>
                    {
                        using var writer = new FileStream(
                            source,
                            FileMode.Open,
                            FileAccess.Write,
                            FileShare.ReadWrite | FileShare.Delete,
                            4096,
                            FileOptions.WriteThrough);
                        writer.Position = StableFileReader.BufferSize * 2L;
                        writer.WriteByte(0x7f);
                        writer.Flush(flushToDisk: true);
                        mutations++;
                    })
            };

            using var session = LockedSourceTextSession.Open(request, CancellationToken.None);
            session.Reader.ReadToEnd();
            var completion = session.Complete();
            var differences = new List<string>();
            Require(mutations == 1, "Same-length locked-text mutation did not execute.", differences);
            Require(!completion.Success && completion.Outcome == "changed_during_read",
                $"Same-length locked-text mutation produced {completion.Outcome}.", differences);
            Require(completion.Seal == null, "Mutated locked text exposed a successful seal.", differences);
            return Task.FromResult(Assertion(completion.Outcome, differences, Array.Empty<AssetReadOutcome>()));
        });
    }

    private Task<FixtureResult> RunLockedTextPathReplacementAsync()
    {
        return MeasureAsync("locked_text_path_replacement", "changed_during_read", () =>
        {
            var root = CreateFixtureRoot("locked-text-path-replacement");
            var source = Path.Combine(root, "source.unity");
            var replacement = Path.Combine(root, "replacement.unity");
            var displaced = Path.Combine(root, "displaced.unity");
            WriteLargeFile(source, 2, 0x64);
            WriteLargeFile(replacement, 2, 0x65);
            AddManifest(source, "locked_text_mutation", "Path replacement during locked text consumption");
            AddManifest(replacement, "mutation_input", "Replacement payload");
            var replacements = 0;
            var request = LockedTextRequest(source) with
            {
                Probe = new DelegateReadProgressProbe(
                    StableFileReader.BufferSize,
                    pass => pass == 1,
                    () =>
                    {
                        File.Move(source, displaced);
                        File.Move(replacement, source);
                        replacements++;
                    })
            };

            using var session = LockedSourceTextSession.Open(request, CancellationToken.None);
            session.Reader.ReadToEnd();
            var completion = session.Complete();
            var differences = new List<string>();
            Require(replacements == 1, "Locked-text path replacement did not execute.", differences);
            Require(!completion.Success && completion.Outcome == "changed_during_read",
                $"Locked-text path replacement produced {completion.Outcome}.", differences);
            Require(completion.Seal == null, "Replaced locked text exposed a successful seal.", differences);
            return Task.FromResult(Assertion(completion.Outcome, differences, Array.Empty<AssetReadOutcome>()));
        });
    }

    private Task<FixtureResult> RunLockedTextCancellationAsync()
    {
        return MeasureAsync("locked_text_cancellation", "cancelled", () =>
        {
            var root = CreateFixtureRoot("locked-text-cancellation");
            var source = Path.Combine(root, "cancelled.unity");
            WriteLargeFile(source, 2, 0x66);
            AddManifest(source, "locked_text_cancellation", "Cancellation at a bounded raw-byte boundary");
            using var cancellation = new CancellationTokenSource();
            long requestedTicks = 0;
            var request = LockedTextRequest(source) with
            {
                Probe = new DelegateReadProgressProbe(
                    StableFileReader.BufferSize,
                    pass => pass == 1,
                    () =>
                    {
                        requestedTicks = Stopwatch.GetTimestamp();
                        cancellation.Cancel();
                    })
            };

            using var session = LockedSourceTextSession.Open(request, cancellation.Token);
            try
            {
                session.Reader.ReadToEnd();
            }
            catch (OperationCanceledException)
            {
            }
            var completion = session.Complete();
            var observedTicks = Stopwatch.GetTimestamp();
            var latency = requestedTicks == 0
                ? (long?)null
                : ToMicroseconds(observedTicks - requestedTicks);
            var differences = new List<string>();
            Require(completion.Outcome == "cancelled", "Locked-text cancellation taxonomy mismatch.", differences);
            Require(requestedTicks != 0, "Locked-text cancellation probe did not execute.", differences);
            Require(completion.BytesRead <= StableFileReader.BufferSize,
                "Locked-text cancellation exceeded one raw-byte boundary.", differences);
            Require(completion.Seal == null, "Cancelled locked text exposed a successful seal.", differences);
            return Task.FromResult(Assertion(
                completion.Outcome,
                differences,
                Array.Empty<AssetReadOutcome>(),
                cancellationLatency: latency));
        });
    }

    private Task<FixtureResult> RunDuplicateGuidAsync()
    {
        return MeasureAsync("duplicate_guid_generation_fatal", "duplicate_guid", async () =>
        {
            const string guid = "14141414141414141414141414141414";
            var root = CreateFixtureRoot("duplicate-guid");
            var first = Path.Combine(root, "first.asset");
            var second = Path.Combine(root, "second.asset");
            WriteText(first, "first\n");
            WriteMeta(first, BasicMeta(guid));
            WriteText(second, "second\n");
            WriteMeta(second, BasicMeta(guid.ToUpperInvariant()));
            AddPairToManifest(first, "identity", "First duplicate active GUID");
            AddPairToManifest(second, "identity", "Second duplicate active GUID");

            var outcomes = new[]
            {
                await coordinator.ProcessAsync(new AssetReadScenario("duplicate_first", first), CancellationToken.None)
                    .ConfigureAwait(false),
                await coordinator.ProcessAsync(new AssetReadScenario("duplicate_second", second), CancellationToken.None)
                    .ConfigureAwait(false)
            };
            var generation = MetaFirstCoordinator.EvaluateGeneration(outcomes);
            var differences = new List<string>();
            Require(outcomes.All(value => value.Success && value.CandidateFactsReady),
                "Duplicate identities were not individually sealed before aggregation.", differences);
            Require(generation.Status == "invalid" && generation.FatalCode == "duplicate_guid",
                "Duplicate GUID did not invalidate the generation.", differences);
            Require(!generation.FactsPublished && generation.DuplicateGuids.SequenceEqual(new[] { guid }),
                "Duplicate generation published facts or lost normalized evidence.", differences);
            return Assertion(generation.FatalCode ?? generation.Status, differences, outcomes, generation);
        });
    }

    private Task<FixtureResult> RunFileLocalFailureDoesNotBlockAsync()
    {
        return MeasureAsync("file_local_failure_keeps_stable_facts", "valid_degraded", async () =>
        {
            var root = CreateFixtureRoot("file-local-failure");
            var stable = Path.Combine(root, "stable.asset");
            var missingMeta = Path.Combine(root, "missing.asset");
            WriteText(stable, "stable\n");
            WriteMeta(stable, BasicMeta("17171717171717171717171717171717"));
            WriteText(missingMeta, "missing meta\n");
            AddPairToManifest(stable, "identity", "Stable facts survive an unrelated file-local failure");
            AddManifest(missingMeta, "identity", "Unrelated missing meta failure");

            var outcomes = new[]
            {
                await coordinator.ProcessAsync(
                    new AssetReadScenario("stable_generation_member", stable),
                    CancellationToken.None).ConfigureAwait(false),
                await coordinator.ProcessAsync(
                    new AssetReadScenario("failed_generation_member", missingMeta),
                    CancellationToken.None).ConfigureAwait(false)
            };
            var generation = MetaFirstCoordinator.EvaluateGeneration(outcomes);
            var differences = new List<string>();
            Require(outcomes[0].Success && outcomes[0].CandidateFactsReady,
                "Stable member did not produce candidate facts.", differences);
            Require(outcomes[1].Outcome == "missing_meta" && !outcomes[1].CandidateFactsReady,
                "File-local failure taxonomy mismatch.", differences);
            Require(generation.Status == "valid_degraded" && generation.FactsPublished,
                "File-local failure blocked unrelated stable facts.", differences);
            return Assertion(generation.Status, differences, outcomes, generation);
        });
    }

    private Task<FixtureResult> RunUnstableWorkspaceAsync()
    {
        return MeasureAsync("two_hot_assets_unstable_workspace", "unstable_workspace", async () =>
        {
            var root = CreateFixtureRoot("unstable-workspace");
            var first = Path.Combine(root, "hot-a.asset");
            var second = Path.Combine(root, "hot-b.asset");
            WriteLargeFile(first, 1, 0x75);
            WriteMeta(first, BasicMeta("15151515151515151515151515151515"));
            WriteLargeFile(second, 1, 0x76);
            WriteMeta(second, BasicMeta("16161616161616161616161616161616"));
            AddPairToManifest(first, "mutation", "Continuously changing hot asset A");
            AddPairToManifest(second, "mutation", "Continuously changing hot asset B");
            var mutations = 0;

            Func<string, Func<int, IReadProgressProbe?>> probeFactory = path => _ =>
                new DelegateReadProgressProbe(
                    StableFileReader.BufferSize,
                    pass => pass == 1,
                    () =>
                    {
                        using var writer = new FileStream(
                            path,
                            FileMode.Open,
                            FileAccess.Write,
                            FileShare.ReadWrite | FileShare.Delete);
                        writer.Position = 0;
                        writer.WriteByte((byte)(0x80 + (mutations & 0x0f)));
                        writer.Flush(flushToDisk: true);
                        mutations++;
                    });
            var outcomes = new[]
            {
                await coordinator.ProcessAsync(
                    new AssetReadScenario("hot_asset_a", first, SourceProbeFactory: probeFactory(first)),
                    CancellationToken.None).ConfigureAwait(false),
                await coordinator.ProcessAsync(
                    new AssetReadScenario("hot_asset_b", second, SourceProbeFactory: probeFactory(second)),
                    CancellationToken.None).ConfigureAwait(false)
            };
            var generation = MetaFirstCoordinator.EvaluateGeneration(outcomes);
            var differences = new List<string>();
            Require(outcomes.All(value => value.Outcome == "hot_file" && !value.CandidateFactsReady),
                "Continuously changing files did not exhaust as hot_file.", differences);
            Require(outcomes.All(value => value.Attempts == options.MaxRetries + 1),
                "Hot file retry count exceeded or undershot the configured bound.", differences);
            Require(mutations == 2 * (options.MaxRetries + 1),
                "A hot-file mutation probe did not execute once per attempt.", differences);
            Require(generation.Status == "invalid" && generation.FatalCode == "unstable_workspace",
                "Two hot assets did not promote the workspace to unstable_workspace.", differences);
            Require(!generation.FactsPublished, "Unstable workspace published candidate facts.", differences);
            return Assertion(generation.FatalCode ?? generation.Status, differences, outcomes, generation);
        });
    }

    private async Task<FixtureResult> MeasureAsync(
        string name,
        string expectedOutcome,
        Func<Task<FixtureAssertion>> run)
    {
        var process = Process.GetCurrentProcess();
        process.Refresh();
        var cpuBefore = process.TotalProcessorTime;
        var workingSetBefore = process.WorkingSet64;
        var privateBefore = process.PrivateMemorySize64;
        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        var gen0Before = GC.CollectionCount(0);
        var gen1Before = GC.CollectionCount(1);
        var gen2Before = GC.CollectionCount(2);
        var stopwatch = Stopwatch.StartNew();

        var assertion = await run().ConfigureAwait(false);

        stopwatch.Stop();
        process.Refresh();
        var telemetryPeak = assertion.Outcomes.Count == 0
            ? 0
            : assertion.Outcomes.Max(value => value.Telemetry.PeakWorkingSetBytes);
        var measurement = new FixtureMeasurement(
            ToMicroseconds(stopwatch.ElapsedTicks),
            checked((long)((process.TotalProcessorTime - cpuBefore).Ticks / 10d)),
            Math.Max(0, GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore),
            workingSetBefore,
            Math.Max(Math.Max(process.PeakWorkingSet64, telemetryPeak), process.WorkingSet64),
            process.WorkingSet64,
            privateBefore,
            Math.Max(privateBefore, process.PrivateMemorySize64),
            process.PrivateMemorySize64,
            GC.CollectionCount(0) - gen0Before,
            GC.CollectionCount(1) - gen1Before,
            GC.CollectionCount(2) - gen2Before,
            assertion.CancellationLatencyMicroseconds);
        return new FixtureResult(
            name,
            expectedOutcome,
            assertion.ActualOutcome,
            assertion.Differences.Count == 0,
            assertion.Differences.Count == 0 ? null : string.Join(" ", assertion.Differences),
            assertion.Evidence,
            assertion.Outcomes,
            assertion.Generation,
            measurement);
    }

    private string CreateFixtureRoot(string name)
    {
        var path = layout.AssertOwnedPath(Path.Combine(layout.FixtureRunRoot, name));
        layout.EnsureOwnedDirectory(path);
        return path;
    }

    private static LockedSourceTextRequest LockedTextRequest(string path)
    {
        return new LockedSourceTextRequest(
            path,
            new FileInfo(path).Length,
            HashFile(path),
            ForceWeakIdentity: false,
            Probe: null);
    }

    private void AddPairToManifest(string source, string resourceClass, string reason)
    {
        AddManifest(source, resourceClass, reason);
        AddManifest(source + ".meta", "meta", reason + " identity");
    }

    private void AddManifest(string path, string resourceClass, string reason)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        manifest.Add(new FixtureManifestEntry(
            Path.GetRelativePath(layout.FixtureRunRoot, path).Replace('\\', '/'),
            stream.Length,
            hash,
            resourceClass,
            reason));
    }

    private static FixtureAssertion Assertion(
        string actual,
        List<string> differences,
        IReadOnlyList<AssetReadOutcome> outcomes,
        GenerationEvaluation? generation = null,
        IReadOnlyList<string>? evidence = null,
        long? cancellationLatency = null)
    {
        return new FixtureAssertion(
            actual,
            differences,
            evidence ?? Array.Empty<string>(),
            outcomes,
            generation,
            cancellationLatency);
    }

    private static void Require(bool condition, string difference, ICollection<string> differences)
    {
        if (!condition)
        {
            differences.Add(difference);
        }
    }

    private static string BasicMeta(string guid, string importer = "NativeFormatImporter")
    {
        return $"fileFormatVersion: 2\nguid: {guid}\n{importer}:\n  externalObjects: {{}}\n";
    }

    private static string ExternalObjectMeta(string guid, string target)
    {
        return $$"""
            fileFormatVersion: 2
            guid: {{guid}}
            ModelImporter:
              externalObjects:
              - first:
                  type: "UnityEngine:Material"
                  assembly: UnityEngine.CoreModule
                  name: Changed
                second: {fileID: 2100000, guid: {{target}}, type: 2}
            """;
    }

    private static void WriteMeta(string source, string content)
    {
        File.WriteAllText(source + ".meta", content, StrictUtf8);
    }

    private static void WriteText(string path, string content)
    {
        File.WriteAllText(path, content, StrictUtf8);
    }

    private static void WriteTextWithBom(string path, string content)
    {
        File.WriteAllText(path, content, new UTF8Encoding(true, true));
    }

    private static void WriteBinary(string path, int bytes, byte value)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var buffer = new byte[Math.Min(StableFileReader.BufferSize, bytes)];
        Array.Fill(buffer, value);
        var remaining = bytes;
        while (remaining > 0)
        {
            var count = Math.Min(buffer.Length, remaining);
            stream.Write(buffer, 0, count);
            remaining -= count;
        }
    }

    private static void WriteLargeFile(string path, int mebibytes, byte value)
    {
        WriteBinary(path, checked(mebibytes * 1024 * 1024), value);
    }

    private static string HashFile(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static long ToMicroseconds(long stopwatchTicks)
    {
        return checked(stopwatchTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private sealed record FixtureAssertion(
        string ActualOutcome,
        List<string> Differences,
        IReadOnlyList<string> Evidence,
        IReadOnlyList<AssetReadOutcome> Outcomes,
        GenerationEvaluation? Generation,
        long? CancellationLatencyMicroseconds);
}
