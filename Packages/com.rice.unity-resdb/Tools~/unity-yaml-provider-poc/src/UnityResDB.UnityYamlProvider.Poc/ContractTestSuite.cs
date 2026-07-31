using System.Diagnostics;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record ContractFixtureResult(
    string Name,
    bool Passed,
    long ElapsedMicroseconds,
    string? Difference);

internal static class ContractTestSuite
{
    private const string SourceGuid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    public static IReadOnlyList<ContractFixtureResult> Run()
    {
        return new (string Name, Action Test)[]
        {
            ("mandatory_extension_allowlist", MandatoryExtensionAllowlist),
            ("uppercase_extension", UppercaseExtension),
            ("compound_suffix_rejected", CompoundSuffixRejected),
            ("code_identity_only", CodeIdentityOnly),
            ("binary_is_opaque", BinaryIsOpaque),
            ("absolute_route_rejected", AbsoluteRouteRejected),
            ("normalized_fact_contract", NormalizedFactContract),
            ("count_bounded_batches", CountBoundedBatches),
            ("utf8_byte_bounded_batches", Utf8ByteBoundedBatches),
            ("oversized_single_fact_fails", OversizedSingleFactFails),
            ("completed_lifecycle_commits", CompletedLifecycleCommits),
            ("failed_attempt_cannot_commit", FailedAttemptCannotCommit),
            ("cancelled_attempt_cannot_commit", CancelledAttemptCannotCommit),
            ("terminal_rejects_more_messages", TerminalRejectsMoreMessages),
            ("file_started_is_required", FileStartedIsRequired),
            ("bounded_writer_does_not_retain_file", BoundedWriterDoesNotRetainFile),
            ("yaml_candidate_is_pinned", YamlCandidateIsPinned),
            ("unity_multidocument_envelope", UnityMultidocumentEnvelope),
            ("streaming_event_callback", StreamingEventCallback),
            ("provider_skips_diagnostic_fingerprint", ProviderSkipsDiagnosticFingerprint),
            ("ordinary_yaml_document_rejected", OrdinaryYamlDocumentRejected),
            ("implicit_yaml_document_rejected", ImplicitYamlDocumentRejected),
            ("invalid_unity_header_rejected", InvalidUnityHeaderRejected),
            ("duplicate_mapping_key_rejected", DuplicateMappingKeyRejected),
            ("data_anchor_rejected", DataAnchorRejected),
            ("alias_rejected", AliasRejected),
            ("merge_key_rejected", MergeKeyRejected),
            ("complex_mapping_key_rejected", ComplexMappingKeyRejected),
            ("unity_root_shape_rejected", UnityRootShapeRejected),
            ("inline_and_block_pptr", InlineAndBlockPPtr),
            ("component_script_relation", ComponentScriptRelation),
            ("prefab_source_relations", PrefabSourceRelations),
            ("target_state_is_deferred", TargetStateIsDeferred),
            ("null_and_local_diagnostics", NullAndLocalDiagnostics),
            ("pseudo_guid_zero_false_positive", PseudoGuidZeroFalsePositive),
            ("invalid_guid_fails_file", InvalidGuidFailsFile),
            ("invalid_numeric_reference_fails", InvalidNumericReferenceFails),
            ("guid_only_and_key_order", GuidOnlyAndKeyOrder),
            ("evidence_occurrences_are_retained", EvidenceOccurrencesAreRetained),
            ("complex_pptr_value_fails", ComplexPPtrValueFails),
            ("semantic_consumer_bounded_retention", SemanticConsumerBoundedRetention),
            ("real_sample_scene_timeout_degradation", RealSampleSceneTimeoutDegradation),
            ("golden_corpus_definition_contract", GoldenCorpusDefinitions.Validate)
        }.Select(RunOne).ToArray();
    }

    private static ContractFixtureResult RunOne((string Name, Action Test) fixture)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            fixture.Test();
            stopwatch.Stop();
            return new ContractFixtureResult(
                fixture.Name,
                true,
                ToMicroseconds(stopwatch.ElapsedTicks),
                null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                fixture.Name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString());
        }
    }

    private static void MandatoryExtensionAllowlist()
    {
        var expected = new[] { ".anim", ".asset", ".controller", ".mat", ".prefab", ".unity" };
        Require(
            UnityYamlExtensionRegistry.ReviewedUnityYamlExtensions.SequenceEqual(expected),
            "The v1 registry is not the exact reviewed six-extension allowlist.");

        foreach (var extension in expected)
        {
            var route = UnityYamlExtensionRegistry.Select("Assets/Fixture" + extension);
            Require(
                route is
                {
                    SourceProvider: SourceProviderKind.UnityYaml,
                    NodeKind: AssetNodeKind.Structured,
                    ReadsSourceContent: true
                },
                $"{extension} did not route to the Unity YAML Provider.");
        }
    }

    private static void UppercaseExtension()
    {
        var route = UnityYamlExtensionRegistry.Select("Assets/Fixture.PREFAB");
        Require(route.SourceProvider == SourceProviderKind.UnityYaml, "Uppercase extension missed.");
        Require(route.Extension == ".prefab", "Extension was not normalized.");
    }

    private static void CompoundSuffixRejected()
    {
        var route = UnityYamlExtensionRegistry.Select("Assets/Fixture.prefab.bak");
        Require(route.SourceProvider == SourceProviderKind.None, "Compound suffix was content-sniffed.");
        Require(!route.ReadsSourceContent, "Rejected extension would read source content.");
    }

    private static void CodeIdentityOnly()
    {
        foreach (var path in new[] { "Assets/Test.cs", "Assets/Test.shader" })
        {
            var route = UnityYamlExtensionRegistry.Select(path);
            Require(route.SourceProvider == SourceProviderKind.IdentityOnly, $"{path} is not identity-only.");
            Require(route.NodeKind == AssetNodeKind.CodeTarget, $"{path} is not a code target.");
            Require(!route.ReadsSourceContent, $"{path} would read source content.");
        }
    }

    private static void BinaryIsOpaque()
    {
        foreach (var path in new[] { "Assets/Test.fbx", "Assets/Test.png", "Assets/Test.wav" })
        {
            var route = UnityYamlExtensionRegistry.Select(path);
            Require(route.SourceProvider == SourceProviderKind.None, $"{path} entered a source Provider.");
            Require(route.NodeKind == AssetNodeKind.Opaque, $"{path} is not opaque.");
            Require(!route.ReadsSourceContent, $"{path} would read source content.");
        }
    }

    private static void AbsoluteRouteRejected()
    {
        RequireThrows<ArgumentException>(
            () => UnityYamlExtensionRegistry.Select("C:\\Project\\Assets\\Test.prefab"));
    }

    private static void NormalizedFactContract()
    {
        var fact = CreateFact(1, sourceGuid: SourceGuid.ToUpperInvariant());
        Require(fact.SourceGuid == SourceGuid, "Source GUID was not normalized.");
        Require(fact.TargetGuid == "00000000000000000000000000000001", "Target GUID changed.");
        Require(fact.Evidence.TargetFileId == 4800001, "fileID was not retained.");
        Require(fact.Evidence.SerializedType == 3, "Serialized type was not retained.");
        Require(fact.Evidence.SourceDocument?.Anchor == 1001, "Document identity was not retained.");
        RequireThrows<ArgumentException>(() => CreateFact(2, targetGuid: new string('0', 32)));
    }

    private static void CountBoundedBatches()
    {
        var batches = new List<FactBatch>();
        var builder = new FactBatchBuilder(new FactBatchLimits(2, 1_000_000), batches.Add);
        for (var index = 1; index <= 5; index++)
        {
            builder.Add(CreateFact(index));
        }

        builder.Flush();
        Require(batches.Select(value => value.Facts.Count).SequenceEqual(new[] { 2, 2, 1 }),
            "Count batching was not deterministic.");
        Require(batches.Select(value => value.Sequence).SequenceEqual(new[] { 0, 1, 2 }),
            "Batch sequences were not contiguous.");
    }

    private static void Utf8ByteBoundedBatches()
    {
        var first = CreateFact(1, fieldSuffix: "-\\u6750\\u8d28");
        var second = CreateFact(2, fieldSuffix: "-texture");
        var third = CreateFact(3, fieldSuffix: "-prefab");
        var exactTwoFactBytes = ProviderFactJson.SerializeBatch(new[] { first, second }).Length;
        var batches = new List<FactBatch>();
        var builder = new FactBatchBuilder(
            new FactBatchLimits(10, exactTwoFactBytes),
            batches.Add);

        builder.Add(first);
        builder.Add(second);
        Require(builder.BufferedSerializedBytes == exactTwoFactBytes,
            "Builder byte accounting was not exact UTF-8 JSON size.");
        builder.Add(third);
        builder.Flush();

        Require(batches.Count == 2, "Byte limit did not split the third fact.");
        Require(batches[0].SerializedByteCount == exactTwoFactBytes,
            "Exact boundary was not accepted.");
        Require(batches.All(value => value.SerializeCanonical().Length == value.SerializedByteCount),
            "Declared serialized-byte count differs from canonical bytes.");
    }

    private static void OversizedSingleFactFails()
    {
        var fact = CreateFact(1, fieldSuffix: new string('x', 128));
        var required = ProviderFactJson.SerializeBatch(new[] { fact }).Length;
        var emitted = 0;
        var builder = new FactBatchBuilder(
            new FactBatchLimits(10, required - 1),
            _ => emitted++);
        var exception = RequireThrows<ProviderContractException>(() => builder.Add(fact));
        Require(exception.Code == "oversized_fact", "Oversized fact used the wrong failure code.");
        Require(emitted == 0 && builder.BufferedFactCount == 0,
            "Oversized fact leaked into a provisional batch.");
    }

    private static void CompletedLifecycleCommits()
    {
        var limits = new FactBatchLimits(2, 1_000_000);
        var validator = new ProviderAttemptLifecycleValidator(limits);
        ProviderAttemptTerminal? terminal = null;
        var writer = CreateAttempt(limits, message => terminal = validator.Accept(message) ?? terminal);
        writer.WriteFact(CreateFact(1));
        writer.WriteFact(CreateFact(2));
        writer.WriteFact(CreateFact(3));
        writer.Complete();

        Require(terminal is { CanCommit: true, BatchCount: 2, FactCount: 3 },
            "Completed attempt was not commit-eligible with exact totals.");
    }

    private static void FailedAttemptCannotCommit()
    {
        var limits = new FactBatchLimits(1, 1_000_000);
        var validator = new ProviderAttemptLifecycleValidator(limits);
        ProviderAttemptTerminal? terminal = null;
        var writer = CreateAttempt(limits, message => terminal = validator.Accept(message) ?? terminal);
        writer.WriteFact(CreateFact(1));
        writer.WriteFact(CreateFact(2));
        writer.Fail("malformed_yaml", "Synthetic failure.");

        Require(terminal is { CanCommit: false, Cancelled: false, FactCount: 1 },
            "Failed attempt exposed provisional facts as commit-eligible.");
    }

    private static void CancelledAttemptCannotCommit()
    {
        var limits = new FactBatchLimits(1, 1_000_000);
        var validator = new ProviderAttemptLifecycleValidator(limits);
        ProviderAttemptTerminal? terminal = null;
        var writer = CreateAttempt(limits, message => terminal = validator.Accept(message) ?? terminal);
        writer.WriteFact(CreateFact(1));
        writer.WriteFact(CreateFact(2));
        writer.Fail("cancelled", "Synthetic cancellation.", cancelled: true);

        Require(terminal is { CanCommit: false, Cancelled: true, FailureCode: "cancelled" },
            "Cancelled attempt was not rejected from commit.");
    }

    private static void TerminalRejectsMoreMessages()
    {
        var limits = new FactBatchLimits(2, 1_000_000);
        var validator = new ProviderAttemptLifecycleValidator(limits);
        var messages = new List<ProviderFileMessage>();
        var writer = CreateAttempt(limits, message =>
        {
            messages.Add(message);
            validator.Accept(message);
        });
        writer.Complete();

        var writerException = RequireThrows<ProviderContractException>(
            () => writer.WriteFact(CreateFact(1)));
        Require(writerException.Code == "attempt_already_terminal", "Writer terminal code changed.");
        var validatorException = RequireThrows<ProviderContractException>(
            () => validator.Accept(messages[^1]));
        Require(validatorException.Code == "message_after_terminal", "Validator terminal code changed.");
    }

    private static void FileStartedIsRequired()
    {
        var validator = new ProviderAttemptLifecycleValidator(new FactBatchLimits(2, 1_000_000));
        var exception = RequireThrows<ProviderContractException>(() => validator.Accept(
            new FileCompleted("attempt", "Assets/Fixture.mat", 0, 0, 0)));
        Require(exception.Code == "file_started_required", "Missing FileStarted used the wrong code.");
    }

    private static void BoundedWriterDoesNotRetainFile()
    {
        var limits = new FactBatchLimits(3, 1_000_000);
        var validator = new ProviderAttemptLifecycleValidator(limits);
        ProviderAttemptTerminal? terminal = null;
        var writer = CreateAttempt(limits, message => terminal = validator.Accept(message) ?? terminal);
        var maximumBuffered = 0;
        for (var index = 1; index <= 100; index++)
        {
            writer.WriteFact(CreateFact(index));
            maximumBuffered = Math.Max(maximumBuffered, writer.BufferedFactCount);
        }

        writer.Complete();
        Require(maximumBuffered <= limits.MaximumFactCount,
            "Writer retained more than one bounded batch.");
        Require(terminal is { CanCommit: true, FactCount: 100, BatchCount: 34 },
            "Streaming totals changed while bounding retained facts.");
    }

    private static void YamlCandidateIsPinned()
    {
        Require(
            YamlDotNetUnitySyntaxParser.CandidateVersion.StartsWith("18.1.0", StringComparison.Ordinal),
            "The loaded YamlDotNet candidate is not 18.1.0.");
    }

    private static void UnityMultidocumentEnvelope()
    {
        const string source = """
            %YAML 1.1
            %TAG !u! tag:unity3d.com,2011:
            --- !u!21 &2100000
            Material:
              m_Name: Fixture
              flow: {first: one, second: [two, three]}
            --- !u!114 &-42 stripped
            MonoBehaviour:
              m_Name: Stripped Fixture
            """;

        var events = new List<UnityYamlSyntaxEvent>();
        var outcome = Parse(source, events.Add);
        Require(outcome.Success && outcome.Summary != null, outcome.FailureMessage ?? "Parse failed.");
        var summary = outcome.Summary ?? throw new InvalidOperationException("Summary is missing.");
        Require(summary.DocumentCount == 2 && summary.StrippedDocumentCount == 1,
            "Multi-document or stripped count changed.");
        Require(summary.Documents[0] == new UnityYamlDocumentSummary(
                0, 21, 2_100_000, false, 3, "Material"),
            "First Unity envelope evidence changed.");
        Require(summary.Documents[1] == new UnityYamlDocumentSummary(
                1, 114, -42, true, 7, "MonoBehaviour"),
            "Second Unity envelope evidence changed.");
        Require(events.Count(value => value.Kind == UnityYamlSyntaxEventKind.DocumentStart) == 2,
            "DocumentStart event count changed.");
        var documentStarts = events
            .Where(value => value.Kind == UnityYamlSyntaxEventKind.DocumentStart)
            .ToArray();
        Require(documentStarts[1].Envelope is { ClassId: 114, Anchor: -42, Stripped: true },
            "DocumentStart did not retain envelope evidence.");
        Require(summary.MappingCount >= 3 && summary.SequenceCount == 1,
            "Flow mapping or sequence structure was not parsed.");

        using var chunkedReader = new BulkOnlyChunkedTextReader(source, maximumChunk: 3);
        var chunkedOutcome = new YamlDotNetUnitySyntaxParser().Parse(
            chunkedReader,
            eventSink: null,
            CancellationToken.None);
        Require(
            chunkedOutcome.Success &&
            chunkedOutcome.Summary is { DocumentCount: 2, StrippedDocumentCount: 1 },
            chunkedOutcome.FailureMessage ?? "Chunked bulk-only parse failed.");
    }

    private static void StreamingEventCallback()
    {
        var callbackCount = 0;
        var maximumObservedDepth = 0;
        var outcome = Parse(
            UnityDocument("Root:\n  nested:\n    values: [one, two, three]\n"),
            value =>
            {
                callbackCount++;
                maximumObservedDepth = Math.Max(maximumObservedDepth, value.Depth);
            });
        Require(outcome.Success && outcome.Summary != null, outcome.FailureMessage ?? "Parse failed.");
        var summary = outcome.Summary ?? throw new InvalidOperationException("Summary is missing.");
        Require(callbackCount == summary.EventCount,
            "The callback did not receive the normalized event stream exactly once.");
        Require(maximumObservedDepth == summary.MaximumDepth,
            "Streaming depth evidence differs from the summary.");
    }

    private static void ProviderSkipsDiagnosticFingerprint()
    {
        const string body = "Root:\n  reference: {fileID: 1, guid: 11111111111111111111111111111111, type: 3}\n";
        var source = UnityDocument(body);
        var diagnostic = Parse(source);
        var provider = RunProvider(source);

        Require(diagnostic.Success && diagnostic.Summary != null,
            diagnostic.FailureMessage ?? "Diagnostic parse failed.");
        var diagnosticSummary = diagnostic.Summary ??
            throw new InvalidOperationException("Diagnostic summary is missing.");
        Require(diagnosticSummary.EventSha256 is { Length: 64 },
            "Direct Parser diagnostics did not retain the deterministic event fingerprint.");
        Require(provider.Result.Success && provider.Result.SyntaxSummary != null,
            provider.Result.FailureMessage ?? "Provider parse failed.");
        var providerSummary = provider.Result.SyntaxSummary ??
            throw new InvalidOperationException("Provider syntax summary is missing.");
        Require(providerSummary.EventSha256 == null,
            "Provider retained the non-semantic diagnostic event fingerprint.");
        Require(providerSummary.EventCount == diagnosticSummary.EventCount,
            "Provider structural event accounting changed when diagnostics were disabled.");
        Require(
            providerSummary.DocumentCount == diagnosticSummary.DocumentCount &&
            providerSummary.StrippedDocumentCount == diagnosticSummary.StrippedDocumentCount &&
            providerSummary.Documents.Count == 0 &&
            diagnosticSummary.Documents.Count == diagnosticSummary.DocumentCount,
            "Provider document accounting changed while dropping per-document summaries.");
        Require(provider.Facts.Count == 1,
            "Provider Fact output changed when diagnostics were disabled.");
    }

    private static void OrdinaryYamlDocumentRejected()
    {
        RequireParseFailure("---\nRoot:\n  value: 1\n", "unity_document_envelope_required");
    }

    private static void ImplicitYamlDocumentRejected()
    {
        RequireParseFailure("Root:\n  value: 1\n", "unity_document_envelope_required");
    }

    private static void InvalidUnityHeaderRejected()
    {
        RequireParseFailure(
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
            "--- !u!114 &1 stripped extra\nRoot: {}\n",
            "invalid_unity_document_header");
    }

    private static void DuplicateMappingKeyRejected()
    {
        RequireParseFailure(
            UnityDocument("Root:\n  value: 1\n  value: 2\n"),
            "duplicate_key");
    }

    private static void DataAnchorRejected()
    {
        RequireParseFailure(
            UnityDocument("Root:\n  value: &shared 1\n"),
            "data_anchor_not_supported");
    }

    private static void AliasRejected()
    {
        RequireParseFailure(
            UnityDocument("Root:\n  value: *shared\n"),
            "alias_not_supported");
    }

    private static void MergeKeyRejected()
    {
        RequireParseFailure(
            UnityDocument("Root:\n  <<: {value: 1}\n"),
            "merge_key_not_supported");
    }

    private static void ComplexMappingKeyRejected()
    {
        RequireParseFailure(
            UnityDocument("? [a, b]\n: value\n"),
            "complex_mapping_key_not_supported");
    }

    private static void UnityRootShapeRejected()
    {
        RequireParseFailure(
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &1\n- value\n",
            "unity_root_mapping_required");
        RequireParseFailure(
            UnityDocument("First: {}\nSecond: {}\n"),
            "invalid_unity_document_root");
    }

    private static void InlineAndBlockPPtr()
    {
        const string shaderGuid = "11111111111111111111111111111111";
        const string textureGuid = "22222222222222222222222222222222";
        var source = UnityDocument(
            "Material:\n" +
            $"  m_Shader: {{fileID: 4800000, guid: {shaderGuid}, type: 3}}\n" +
            "  m_Texture:\n" +
            "    type: 3\n" +
            $"    guid: {textureGuid}\n" +
            "    fileID: 2800000\n",
            classId: 21,
            anchor: 2_100_000);
        var run = RunProvider(source);

        Require(run.Result.Success && run.Terminal is { CanCommit: true },
            run.Result.FailureMessage ?? "Provider failed.");
        Require(run.Facts.Count == 2, "Inline/block PPtr count changed.");
        Require(run.Facts[0].Relation == ReferenceRelation.MaterialShader,
            "m_Shader relation was not material_shader.");
        Require(run.Facts[0].Evidence.FieldPath == "Material.m_Shader" &&
            run.Facts[0].Evidence.TargetFileId == 4_800_000 &&
            run.Facts[0].Evidence.SerializedType == 3,
            "Inline PPtr evidence changed.");
        Require(run.Facts[1].Relation == ReferenceRelation.SerializedReference &&
            run.Facts[1].Evidence.FieldPath == "Material.m_Texture" &&
            run.Facts[1].Evidence.SourceDocument == new SourceDocumentIdentity(
                0, 21, 2_100_000, false),
            "Block PPtr evidence changed.");
    }

    private static void ComponentScriptRelation()
    {
        const string scriptGuid = "33333333333333333333333333333333";
        var run = RunProvider(UnityDocument(
            "MonoBehaviour:\n" +
            $"  m_Script: {{fileID: 11500000, guid: {scriptGuid}, type: 3}}\n",
            classId: 114));
        Require(run.Facts.Count == 1 &&
            run.Facts[0].Relation == ReferenceRelation.ComponentScript &&
            run.Facts[0].Evidence.FieldPath == "MonoBehaviour.m_Script",
            "MonoBehaviour.m_Script was not component_script.");
    }

    private static void PrefabSourceRelations()
    {
        const string prefabGuid = "44444444444444444444444444444444";
        var source = UnityDocument(
            "PrefabInstance:\n" +
            $"  m_SourcePrefab: {{fileID: 100100000, guid: {prefabGuid}, type: 3}}\n" +
            "  m_Modification:\n" +
            $"    m_CorrespondingSourceObject: {{fileID: 123, guid: {prefabGuid}, type: 3}}\n",
            classId: 1001);
        var run = RunProvider(source);
        Require(run.Facts.Count == 2 &&
            run.Facts.All(value => value.Relation == ReferenceRelation.PrefabSource),
            "Prefab source field contexts were not classified consistently.");
    }

    private static void TargetStateIsDeferred()
    {
        const string projectGuid = "11111111111111111111111111111111";
        const string builtInGuid = "0000000000000000f000000000000000";
        const string missingGuid = "22222222222222222222222222222222";
        const string excludedGuid = "33333333333333333333333333333333";
        const string unavailableGuid = "44444444444444444444444444444444";
        var source = UnityDocument(
            "Root:\n" +
            "  refs:\n" +
            $"    - {{fileID: 1, guid: {projectGuid}, type: 3}}\n" +
            $"    - {{fileID: 2, guid: {builtInGuid}, type: 3}}\n" +
            $"    - {{fileID: 3, guid: {missingGuid}, type: 3}}\n" +
            $"    - {{fileID: 4, guid: {excludedGuid}, type: 3}}\n" +
            $"    - {{fileID: 5, guid: {unavailableGuid}, type: 3}}\n");
        var run = RunProvider(source);

        Require(run.Facts.Count == 5 &&
            run.Facts.All(value => value.TargetState == ReferenceTargetState.Unresolved),
            "Provider resolved target state before the Aggregator saw the complete catalog.");
        Require(run.Facts.Select(value => value.Evidence.FieldPath).SequenceEqual(new[]
        {
            "Root.refs[0]",
            "Root.refs[1]",
            "Root.refs[2]",
            "Root.refs[3]",
            "Root.refs[4]"
        }), "Sequence field paths changed.");
    }

    private static void NullAndLocalDiagnostics()
    {
        var zeroGuid = new string('0', 32);
        var source = UnityDocument(
            "Root:\n" +
            "  nullRef: {fileID: 0}\n" +
            "  localRef: {fileID: 123}\n" +
            $"  zeroGuidLocal: {{fileID: 456, guid: {zeroGuid}, type: 3}}\n");
        var run = RunProvider(source);

        Require(run.Result.Success && run.Facts.Count == 0,
            "Null/local references created cross-resource facts.");
        Require(run.Diagnostics.Select(value => value.Code).SequenceEqual(new[]
        {
            "null_reference",
            "local_reference_ignored",
            "local_reference_ignored"
        }), "Null/local diagnostic states changed.");
    }

    private static void PseudoGuidZeroFalsePositive()
    {
        const string guid = "55555555555555555555555555555555";
        var source = UnityDocument(
            "Root:\n" +
            $"  quoted: \"guid: {guid}\"\n" +
            "  block: |\n" +
            $"    guid: {guid}\n" +
            $"  unrelated: {{guid: {guid}, label: not-a-pptr}}\n" +
            $"  renamed: {{guid_text: {guid}, fileID: 7}}\n" +
            $"  # guid: {guid}\n");
        var run = RunProvider(source);
        Require(run.Result.Success && run.Result.OccurrenceCount == 0 && run.Facts.Count == 0,
            "GUID-like text outside an exact PPtr mapping created an occurrence.");
    }

    private static void InvalidGuidFailsFile()
    {
        var run = RunProvider(
            UnityDocument("Root:\n  broken: {fileID: 1, guid: not-a-guid, type: 3}\n"));
        Require(!run.Result.Success && run.Result.FailureCode == "invalid_guid",
            "Malformed GUID did not fail the file explicitly.");
        Require(run.Terminal is { CanCommit: false, FailureCode: "invalid_guid" },
            "Malformed GUID attempt became commit-eligible.");
    }

    private static void InvalidNumericReferenceFails()
    {
        const string guid = "66666666666666666666666666666666";
        var fileId = RunProvider(
            UnityDocument($"Root:\n  broken: {{fileID: nope, guid: {guid}, type: 3}}\n"));
        Require(fileId.Result.FailureCode == "invalid_file_id", "Invalid fileID was accepted.");

        var type = RunProvider(
            UnityDocument($"Root:\n  broken: {{fileID: 1, guid: {guid}, type: nope}}\n"));
        Require(type.Result.FailureCode == "invalid_serialized_type", "Invalid type was accepted.");
    }

    private static void GuidOnlyAndKeyOrder()
    {
        const string guid = "ABCDEFABCDEFABCDEFABCDEFABCDEFAB";
        var run = RunProvider(UnityDocument(
            "Root:\n" +
            "  guidOnly:\n" +
            $"    guid: {guid}\n" +
            "  reordered: {type: 3, guid: abcdefabcdefabcdefabcdefabcdefab, fileID: -7}\n"));
        Require(run.Facts.Count == 2 &&
            run.Facts.All(value => value.TargetGuid == guid.ToLowerInvariant()),
            "GUID normalization or mapping key-order independence changed.");
        Require(run.Facts[0].Evidence.TargetFileId == null &&
            run.Facts[0].Evidence.SerializedType == null &&
            run.Facts[1].Evidence.TargetFileId == -7,
            "Optional fileID/type evidence changed.");
    }

    private static void EvidenceOccurrencesAreRetained()
    {
        const string guid = "77777777777777777777777777777777";
        var run = RunProvider(UnityDocument(
            "Root:\n" +
            $"  first: {{fileID: 1, guid: {guid}, type: 3}}\n" +
            $"  second: {{fileID: 2, guid: {guid}, type: 3}}\n"));
        Require(run.Facts.Count == 2 &&
            run.Facts[0].Evidence.FieldPath == "Root.first" &&
            run.Facts[1].Evidence.FieldPath == "Root.second",
            "Provider deduplicated evidence occurrences before the Aggregator.");
    }

    private static void ComplexPPtrValueFails()
    {
        var run = RunProvider(
            UnityDocument("Root:\n  broken: {fileID: 1, guid: {value: nested}}\n"));
        Require(run.Result.FailureCode == "invalid_object_reference" &&
            run.Terminal is { CanCommit: false },
            "Complex PPtr member was silently ignored.");
    }

    private static void SemanticConsumerBoundedRetention()
    {
        const string guid = "88888888888888888888888888888888";
        var content = new System.Text.StringBuilder("Root:\n");
        for (var index = 0; index < 100; index++)
        {
            content.Append("  ordinary_")
                .Append(index.ToString(System.Globalization.CultureInfo.InvariantCulture))
                .Append(": value_")
                .Append(index.ToString(System.Globalization.CultureInfo.InvariantCulture))
                .Append('\n');
        }

        content.Append("  reference: {fileID: 1, guid: ")
            .Append(guid)
            .Append(", type: 3}\n");
        var run = RunProvider(UnityDocument(content.ToString()));
        Require(run.Result.Success && run.Facts.Count == 1,
            run.Result.FailureMessage ?? "Provider failed.");
        Require(run.Result.MaximumRetainedReferenceScalars <= 3,
            "Semantic Provider retained unrelated mapping Scalar values.");
    }

    private static void RealSampleSceneTimeoutDegradation()
    {
        static AdjudicationFileResult FileResult(
            string resourceClass,
            string status,
            string? failureCode = null)
        {
            return new AdjudicationFileResult(
                "Assets/Fixture.unity",
                "contract_fixture",
                resourceClass,
                "stable_pair_revalidation",
                status,
                failureCode,
                failureCode,
                true,
                true,
                true,
                1,
                1,
                1,
                1,
                1,
                1,
                0,
                0,
                0,
                0,
                0,
                Array.Empty<AdjudicationNamedCount>(),
                0,
                0,
                Array.Empty<AdjudicationEvidence>());
        }

        var success = FileResult("unity_yaml_material", "success");
        var sceneTimeout = FileResult("unity_yaml_scene", "failed", "file_timeout");
        var prefabTimeout = FileResult("unity_yaml_prefab", "failed", "file_timeout");
        var sceneSyntaxFailure = FileResult("unity_yaml_scene", "failed", "provider_failed");
        var comparisonMatch = new ComparisonAdjudication(
            "Assets/Fixture.mat",
            "match",
            ReferenceRelation.MaterialShader,
            48_000_000,
            1,
            1,
            1,
            Array.Empty<AdjudicationEvidence>(),
            null);
        var comparisonDifference = comparisonMatch with
        {
            Status = "difference",
            DifferenceCode = "contract_difference"
        };

        Require(RealSampleAdjudicationPolicy.CanContinueAfter(success),
            "A successful file stopped real-sample traversal.");
        Require(RealSampleAdjudicationPolicy.CanContinueAfter(sceneTimeout),
            "A recorded scene timeout did not permit degraded continuation.");
        Require(!RealSampleAdjudicationPolicy.CanContinueAfter(prefabTimeout),
            "A non-scene timeout incorrectly permitted degraded continuation.");
        Require(!RealSampleAdjudicationPolicy.CanContinueAfter(sceneSyntaxFailure),
            "A non-timeout scene failure incorrectly permitted degraded continuation.");

        var degradedFiles = new[] { success, sceneTimeout };
        var matchingComparisons = new[] { comparisonMatch };
        Require(
            RealSampleAdjudicationPolicy.Decide(
                false,
                false,
                degradedFiles,
                degradedFiles.Length,
                matchingComparisons) == RealSampleAdjudicationPolicy.ValidDegradedDecision,
            "A complete recorded scene timeout did not produce valid_degraded.");
        Require(
            RealSampleAdjudicationPolicy.Decide(
                false,
                false,
                new[] { success },
                1,
                matchingComparisons) == RealSampleAdjudicationPolicy.PassedDecision,
            "An all-success traversal did not pass Stage 2A.");
        Require(
            RealSampleAdjudicationPolicy.Decide(
                false,
                false,
                degradedFiles,
                degradedFiles.Length + 1,
                matchingComparisons) == "stop_provider_sample_failure",
            "An incomplete traversal incorrectly degraded.");
        Require(
            RealSampleAdjudicationPolicy.Decide(
                false,
                false,
                new[] { success, prefabTimeout },
                2,
                matchingComparisons) == "stop_provider_sample_failure",
            "A non-scene failure incorrectly degraded.");
        Require(
            RealSampleAdjudicationPolicy.Decide(
                false,
                false,
                degradedFiles,
                degradedFiles.Length,
                new[] { comparisonDifference }) == "stop_comparison_difference",
            "A comparison difference was hidden by scene degradation.");
        Require(
            RealSampleAdjudicationPolicy.Decide(
                true,
                false,
                degradedFiles,
                degradedFiles.Length,
                matchingComparisons) == "stop_working_set_guard",
            "A Working Set guard was hidden by scene degradation.");
        Require(
            RealSampleAdjudicationPolicy.Decide(
                false,
                true,
                degradedFiles,
                degradedFiles.Length,
                matchingComparisons) == "stop_stage_timeout",
            "A stage timeout was hidden by scene degradation.");
        Require(
            RealSampleAdjudicationPolicy.IsSuccessfulDecision(
                RealSampleAdjudicationPolicy.ValidDegradedDecision) &&
            !RealSampleAdjudicationPolicy.IsSuccessfulDecision("stop_provider_sample_failure"),
            "Process success classification changed for degraded or stopped outcomes.");
    }

    private static ProviderFileAttempt CreateAttempt(
        FactBatchLimits limits,
        Action<ProviderFileMessage> emit)
    {
        return new ProviderFileAttempt(
            "attempt-1",
            "Assets/Fixture.mat",
            SourceGuid,
            "unity_yaml_v1",
            limits,
            emit);
    }

    private static UnityYamlParseOutcome Parse(
        string source,
        Action<UnityYamlSyntaxEvent>? eventSink = null)
    {
        using var reader = new StringReader(source);
        return new YamlDotNetUnitySyntaxParser().Parse(
            reader,
            eventSink,
            CancellationToken.None);
    }

    private static ProviderFixtureRun RunProvider(
        string source,
        FactBatchLimits? limits = null)
    {
        var messages = new List<ProviderFileMessage>();
        var diagnostics = new List<ReferenceDiagnostic>();
        var validator = new ProviderAttemptLifecycleValidator(
            limits ?? new FactBatchLimits(16, 1_000_000));
        ProviderAttemptTerminal? terminal = null;
        void AcceptMessage(ProviderFileMessage message)
        {
            messages.Add(message);
            terminal = validator.Accept(message) ?? terminal;
        }

        using var reader = new StringReader(source);
        var result = new UnityYamlReferenceProvider().Execute(
            reader,
            "provider-attempt",
            "Assets/Fixture.asset",
            SourceGuid,
            limits ?? new FactBatchLimits(16, 1_000_000),
            AcceptMessage,
            diagnostics.Add,
            CancellationToken.None);
        var facts = messages
            .OfType<FactBatchProduced>()
            .SelectMany(value => value.Batch.Facts)
            .ToArray();
        return new ProviderFixtureRun(result, terminal, facts, diagnostics, messages);
    }

    private static string UnityDocument(
        string content,
        long classId = 114,
        long anchor = 1,
        bool stripped = false)
    {
        return "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!" +
            classId.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            " &" + anchor.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            (stripped ? " stripped" : string.Empty) + "\n" + content;
    }

    private static void RequireParseFailure(string source, string expectedFailureCode)
    {
        var first = Parse(source);
        var second = Parse(source);
        Require(!first.Success && !second.Success,
            $"Expected deterministic {expectedFailureCode}, but parsing succeeded.");
        Require(
            string.Equals(first.FailureCode, expectedFailureCode, StringComparison.Ordinal) &&
            string.Equals(second.FailureCode, expectedFailureCode, StringComparison.Ordinal),
            $"Expected {expectedFailureCode}; got {first.FailureCode}/{second.FailureCode}.");
    }

    private static NormalizedReferenceFact CreateFact(
        int index,
        string? sourceGuid = null,
        string? targetGuid = null,
        string fieldSuffix = "")
    {
        targetGuid ??= index.ToString("x32", System.Globalization.CultureInfo.InvariantCulture);
        return new NormalizedReferenceFact(
            sourceGuid ?? SourceGuid,
            targetGuid,
            ReferenceRelation.SerializedReference,
            new ProviderEvidence(
                "Assets/Fixture.mat",
                new SourceDocumentIdentity(0, 21, 1000 + index, false),
                "Material.m_SavedProperties.m_TexEnvs[" + index + "]" + fieldSuffix,
                10 + index,
                3,
                4_800_000 + index,
                3,
                "unity_yaml_v1"));
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static TException RequireThrows<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return (long)Math.Round(
            elapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private sealed class BulkOnlyChunkedTextReader : TextReader
    {
        private readonly string source;
        private readonly int maximumChunk;
        private int position;

        public BulkOnlyChunkedTextReader(string source, int maximumChunk)
        {
            this.source = source;
            this.maximumChunk = maximumChunk;
        }

        public override int Read()
        {
            throw new InvalidOperationException("Single-character reads are not allowed.");
        }

        public override int Read(char[] buffer, int index, int count)
        {
            ArgumentNullException.ThrowIfNull(buffer);
            if (index < 0 || count < 0 || buffer.Length - index < count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            var read = Math.Min(Math.Min(count, maximumChunk), source.Length - position);
            source.AsSpan(position, read).CopyTo(buffer.AsSpan(index, read));
            position += read;
            return read;
        }
    }

    private sealed record ProviderFixtureRun(
        UnityYamlProviderRunResult Result,
        ProviderAttemptTerminal? Terminal,
        IReadOnlyList<NormalizedReferenceFact> Facts,
        IReadOnlyList<ReferenceDiagnostic> Diagnostics,
        IReadOnlyList<ProviderFileMessage> Messages);
}
