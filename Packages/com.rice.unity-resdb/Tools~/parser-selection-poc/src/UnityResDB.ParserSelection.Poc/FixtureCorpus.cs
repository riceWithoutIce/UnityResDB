using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.ParserSelection;

internal sealed record FixtureManifestEntry(
    string RelativePath,
    long Bytes,
    string Sha256,
    string ResourceClass,
    string SelectionReason);

internal sealed record FixtureResult(
    string Name,
    string ExpectedOutcome,
    string ActualOutcome,
    bool Passed,
    string? Difference,
    string? EventSha256,
    int? EventCount,
    int? DocumentCount,
    int? MaxDepth,
    int? MaxScalarChars);

internal sealed record FixtureDifferentialResult(
    string Name,
    FixtureResult Baseline,
    FixtureResult Challenger,
    bool Passed,
    string? Difference);

internal sealed class FixtureCorpus
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    private readonly PocLayout layout;
    private readonly List<FixtureManifestEntry> manifest = new();

    public FixtureCorpus(PocLayout layout)
    {
        this.layout = layout;
    }

    public IReadOnlyList<FixtureManifestEntry> Manifest => manifest;

    public IReadOnlyList<FixtureResult> RunCorrectnessFixtures(IYamlEventAdapter adapter)
    {
        var definitions = CreateDefinitions();
        var results = new List<FixtureResult>(definitions.Count);
        foreach (var definition in definitions)
        {
            var path = layout.AssertOwnedPath(Path.Combine(layout.FixtureRunRoot, definition.FileName));
            definition.Write(path);
            AddManifest(path, definition.ResourceClass, definition.SelectionReason);

            var first = adapter.Parse(path, CancellationToken.None, definition.MaximumInputBytes);
            var second = adapter.Parse(path, CancellationToken.None, definition.MaximumInputBytes);
            var result = Evaluate(definition, first, second);
            results.Add(result);
            if (!result.Passed)
            {
                break;
            }
        }
        return results;
    }

    public IReadOnlyList<FixtureDifferentialResult> RunDifferentialFixtures(
        IYamlEventAdapter baseline,
        IYamlEventAdapter challenger)
    {
        var definitions = CreateDefinitions();
        var results = new List<FixtureDifferentialResult>(definitions.Count);
        foreach (var definition in definitions)
        {
            var path = layout.AssertOwnedPath(Path.Combine(layout.FixtureRunRoot, definition.FileName));
            definition.Write(path);
            AddManifest(path, definition.ResourceClass, definition.SelectionReason);

            var baselineResult = RunFixture(definition, path, baseline);
            var challengerResult = RunFixture(definition, path, challenger);
            var differences = new List<string>();
            if (!baselineResult.Passed)
            {
                differences.Add($"{baseline.CandidateName}: {baselineResult.Difference}");
            }
            if (!challengerResult.Passed)
            {
                differences.Add($"{challenger.CandidateName}: {challengerResult.Difference}");
            }
            if (baselineResult.Passed &&
                challengerResult.Passed &&
                !string.Equals(
                    baselineResult.EventSha256,
                    challengerResult.EventSha256,
                    StringComparison.Ordinal))
            {
                differences.Add(
                    $"Normalized event digest differs: {baseline.CandidateName}=" +
                    $"{baselineResult.EventSha256}, {challenger.CandidateName}=" +
                    $"{challengerResult.EventSha256}.");
            }

            results.Add(new FixtureDifferentialResult(
                definition.Name,
                baselineResult,
                challengerResult,
                differences.Count == 0,
                differences.Count == 0 ? null : string.Join(" ", differences)));
            if (differences.Count != 0)
            {
                break;
            }
        }
        return results;
    }

    public IReadOnlyList<LargeScalarInput> CreateLargeScalarInputs(IEnumerable<int> sizesMiB)
    {
        var results = new List<LargeScalarInput>();
        foreach (var sizeMiB in sizesMiB)
        {
            foreach (var style in new[] { LargeScalarStyle.Plain, LargeScalarStyle.DoubleQuoted, LargeScalarStyle.Literal })
            {
                var scalarCharacters = checked(sizeMiB * 1024 * 1024);
                var name = $"large-{style.ToString().ToLowerInvariant()}-{sizeMiB}mib.yaml";
                var path = layout.AssertOwnedPath(Path.Combine(layout.FixtureRunRoot, name));
                WriteLargeScalar(path, style, scalarCharacters);
                AddManifest(path, "large_scalar", $"Measure {style} Scalar growth at {sizeMiB} MiB");
                results.Add(new LargeScalarInput(name, path, style.ToString(), sizeMiB, scalarCharacters));
            }
        }
        return results;
    }

    public LargeScalarInput CreateCancellationInput(int sizeMiB)
    {
        var scalarCharacters = checked(sizeMiB * 1024 * 1024);
        var name = $"cancellation-plain-{sizeMiB}mib.yaml";
        var path = layout.AssertOwnedPath(Path.Combine(layout.FixtureRunRoot, name));
        WriteLargeScalar(path, LargeScalarStyle.Plain, scalarCharacters);
        AddManifest(path, "cancellation_scalar", "Measure cancellation while MoveNext scans an irrelevant Scalar");
        return new LargeScalarInput(
            name,
            path,
            LargeScalarStyle.Plain.ToString(),
            sizeMiB,
            scalarCharacters);
    }

    private List<FixtureDefinition> CreateDefinitions()
    {
        const string multiDocument = """
            %YAML 1.1
            %TAG !u! tag:unity3d.com,2011:
            --- !u!21 &2100000
            Material:
              m_Name: Example
              m_Shader: {fileID: 4800000, guid: abcdefabcdefabcdefabcdefabcdefab, type: 3}
              m_Keywords:
                - 'quoted'
                - "double"
              m_Block: |
                guid: ffffffffffffffffffffffffffffffff
            --- !u!114 &11400000 stripped
            MonoBehaviour:
              m_Script:
                fileID: 11500000
                guid: 22222222222222222222222222222222
                type: 3
              local: {fileID: 123}
            """;

        const string structuralReferences = """
            %YAML 1.1
            %TAG !u! tag:unity3d.com,2011:
            --- !u!1 &1000
            Root:
              inline: {guid: aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa, fileID: 1, type: 3}
              block:
                type: 3
                guid: bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb
                fileID: 2
              pseudo: "guid: cccccccccccccccccccccccccccccccc"
              unrelated:
                guid_text: dddddddddddddddddddddddddddddddd
              # comment_only_guid: guid: ffffffffffffffffffffffffffffffff
              folded: >
                not a reference guid: eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee
            """;

        const string indentationlessSequence = """
            %YAML 1.1
            %TAG !u! tag:unity3d.com,2011:
            --- !u!114 &1
            Root:
              values:
              - item:
                  nested: 1
              - item:
                  nested: 2
              after: done
            """;

        const string multilineFlowCollections = """
            %YAML 1.1
            %TAG !u! tag:unity3d.com,2011:
            --- !u!114 &1
            Root:
              reference: {fileID: 42, guid: 0123456789abcdef0123456789abcdef,
                type: 3}
              values: [one,
                two]
            """;

        const string multilinePlainScalar = """
            %YAML 1.1
            %TAG !u! tag:unity3d.com,2011:
            --- !u!114 &1
            Root:
              label: first segment
                second segment
              after: done
            """;

        var crlf = string.Join("\r\n", new[]
        {
            "%YAML 1.1",
            "%TAG !u! tag:unity3d.com,2011:",
            "--- !u!114 &42",
            "Root:",
            "  flow: [one, 'two', \"three\"]",
            "  folded: >",
            "    line one",
            "    line two",
            string.Empty
        });

        return new List<FixtureDefinition>
        {
            FixtureDefinition.Valid(
                "unity_multidocument_stripped",
                "unity-multidocument-stripped.yaml",
                path => File.WriteAllText(path, multiDocument, StrictUtf8),
                new FixtureExpectation(
                    ExpectedEventSha256: "abdc3a1f292f112eda06678144a2acfedaff859c73e6261667debdcd224e5b0a",
                    Documents: 2,
                    StrippedDocuments: 1,
                    RequiredStyles: new[] { "Plain", "SingleQuoted", "DoubleQuoted", "Literal" },
                    RequiredScalars: new[] { "Material", "m_Shader", "MonoBehaviour", "m_Script", "local" },
                    ForbiddenScalars: Array.Empty<string>()),
                "unity_yaml",
                "Unity directives, tags, multiple documents, flow mapping, all common Scalar styles, and stripped"),
            FixtureDefinition.Valid(
                "utf8_bom_crlf_flow_folded",
                "utf8-bom-crlf-flow-folded.yaml",
                path => WriteWithBom(path, crlf),
                new FixtureExpectation(
                    ExpectedEventSha256: "5fa543c1f8dea2d1e21ec4c812dc1e60c173ca6c0deda2d2d9510a03f8d406b1",
                    Documents: 1,
                    StrippedDocuments: 0,
                    RequiredStyles: new[] { "Plain", "SingleQuoted", "DoubleQuoted", "Folded" },
                    RequiredScalars: new[] { "Root", "flow", "folded", "one", "two", "three" },
                    ForbiddenScalars: Array.Empty<string>()),
                "unity_yaml",
                "Strict UTF-8 BOM, CRLF, flow sequence, quoted and folded Scalar boundaries"),
            FixtureDefinition.Valid(
                "structured_reference_shapes_and_pseudo_guids",
                "reference-shapes-and-pseudo-guids.yaml",
                path => File.WriteAllText(path, structuralReferences, StrictUtf8),
                new FixtureExpectation(
                    ExpectedEventSha256: "dfb6beed16d60ce70352455e8594e38c4f2728b5a7e3915e2bb6d83a69b1f59d",
                    Documents: 1,
                    StrippedDocuments: 0,
                    RequiredStyles: new[] { "Plain", "DoubleQuoted", "Folded" },
                    RequiredScalars: new[] { "inline", "block", "pseudo", "unrelated", "guid_text", "folded" },
                    ForbiddenScalars: new[] { "comment_only_guid" }),
                "unity_yaml",
                "Inline/block PPtr shape remains structural while GUID-like text stays ordinary Scalar content"),
            FixtureDefinition.Valid(
                "unity_indentationless_sequence",
                "unity-indentationless-sequence.yaml",
                path => File.WriteAllText(path, indentationlessSequence, StrictUtf8),
                new FixtureExpectation(
                    ExpectedEventSha256: "589afdefed14d9b73ac3f993f11859b611da9ff34dc873fd46f8f32a667a23e2",
                    Documents: 1,
                    StrippedDocuments: 0,
                    RequiredStyles: new[] { "Plain" },
                    RequiredScalars: new[] { "Root", "values", "item", "nested", "after", "done" },
                    ForbiddenScalars: Array.Empty<string>()),
                "unity_yaml",
                "Unity indentationless block sequence used as a mapping value"),
            FixtureDefinition.Valid(
                "multiline_flow_collections",
                "multiline-flow-collections.yaml",
                path => File.WriteAllText(path, multilineFlowCollections, StrictUtf8),
                new FixtureExpectation(
                    ExpectedEventSha256: "f8ef5bf8ff4336c1322d8932886e361cdb6712302c9470f76f4c33303fd90f9a",
                    Documents: 1,
                    StrippedDocuments: 0,
                    RequiredStyles: new[] { "Plain" },
                    RequiredScalars: new[] { "reference", "fileID", "guid", "type", "values", "one", "two" },
                    ForbiddenScalars: Array.Empty<string>()),
                "unity_yaml",
                "Flow mappings and sequences continued on a more deeply indented line"),
            FixtureDefinition.Valid(
                "multiline_plain_scalar_folding",
                "multiline-plain-scalar-folding.yaml",
                path => File.WriteAllText(path, multilinePlainScalar, StrictUtf8),
                new FixtureExpectation(
                    ExpectedEventSha256: "397ebd740975c72d89a04638dcfece4fa84ea2702c2df6da4e54b98a4244137f",
                    Documents: 1,
                    StrippedDocuments: 0,
                    RequiredStyles: new[] { "Plain" },
                    RequiredScalars: new[] { "label", "first segment second segment", "after", "done" },
                    ForbiddenScalars: new[] { "first segment" }),
                "unity_yaml",
                "A non-empty block plain Scalar continued on a more deeply indented line"),
            FixtureDefinition.Invalid(
                "duplicate_key",
                "duplicate-key.yaml",
                "duplicate_key",
                path => File.WriteAllText(path, UnityDocument("Root:\n  value: 1\n  value: 2\n"), StrictUtf8)),
            FixtureDefinition.Invalid(
                "data_anchor",
                "data-anchor.yaml",
                "data_anchor_not_supported",
                path => File.WriteAllText(path, UnityDocument("Root:\n  value: &shared 1\n"), StrictUtf8)),
            FixtureDefinition.Invalid(
                "alias",
                "alias.yaml",
                "alias_not_supported",
                path => File.WriteAllText(path, UnityDocument("Root:\n  value: *missing\n"), StrictUtf8)),
            FixtureDefinition.Invalid(
                "merge_key",
                "merge-key.yaml",
                "merge_key_not_supported",
                path => File.WriteAllText(path, UnityDocument("Root:\n  <<: {value: 1}\n"), StrictUtf8)),
            FixtureDefinition.Invalid(
                "complex_mapping_key",
                "complex-key.yaml",
                "complex_mapping_key_not_supported",
                path => File.WriteAllText(path, UnityDocument("? [a, b]\n: value\n"), StrictUtf8)),
            FixtureDefinition.Invalid(
                "invalid_unity_header",
                "invalid-unity-header.yaml",
                "invalid_unity_document_header",
                path => File.WriteAllText(
                    path,
                    "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &1 stripped extra\nRoot: {}\n",
                    StrictUtf8)),
            FixtureDefinition.Invalid(
                "invalid_utf8",
                "invalid-utf8.yaml",
                "invalid_utf8",
                WriteInvalidUtf8),
            FixtureDefinition.Invalid(
                "input_size_limit",
                "input-size-limit.yaml",
                "input_size_limit",
                path => File.WriteAllText(path, UnityDocument("Root: {value: 1}\n"), StrictUtf8),
                maximumInputBytes: 32),
            FixtureDefinition.Invalid(
                "truncated_quote",
                "truncated-quote.yaml",
                "yaml_syntax_error",
                path => File.WriteAllText(path, UnityDocument("Root:\n  value: \"unterminated\n"), StrictUtf8))
        };
    }

    private static FixtureResult Evaluate(
        FixtureDefinition definition,
        ParseOutcome first,
        ParseOutcome second)
    {
        if (definition.ExpectedFailureCode != null)
        {
            var passed = !first.Success && !second.Success &&
                string.Equals(first.FailureCode, definition.ExpectedFailureCode, StringComparison.Ordinal) &&
                string.Equals(second.FailureCode, definition.ExpectedFailureCode, StringComparison.Ordinal);
            return new FixtureResult(
                definition.Name,
                definition.ExpectedFailureCode,
                first.Success ? "success" : first.FailureCode ?? "unknown_failure",
                passed,
                passed
                    ? null
                    : $"Expected deterministic {definition.ExpectedFailureCode}; got {first.FailureCode}/{second.FailureCode}.",
                null,
                null,
                null,
                null,
                null);
        }

        if (!first.Success || !second.Success || first.Summary == null || second.Summary == null)
        {
            return new FixtureResult(
                definition.Name,
                "success",
                first.Success ? second.FailureCode ?? "unknown_failure" : first.FailureCode ?? "unknown_failure",
                false,
                first.FailureMessage ?? second.FailureMessage,
                null,
                null,
                null,
                null,
                null);
        }

        var differences = definition.Expectation!.Validate(first.Summary).ToList();
        if (!string.Equals(first.Summary.EventSha256, second.Summary.EventSha256, StringComparison.Ordinal))
        {
            differences.Add("Identical input produced a different normalized event digest.");
        }
        var valid = differences.Count == 0;
        return new FixtureResult(
            definition.Name,
            "success",
            "success",
            valid,
            valid ? null : string.Join(" ", differences),
            first.Summary.EventSha256,
            first.Summary.EventCount,
            first.Summary.DocumentCount,
            first.Summary.MaxDepth,
            first.Summary.MaxScalarChars);
    }

    private static FixtureResult RunFixture(
        FixtureDefinition definition,
        string path,
        IYamlEventAdapter adapter)
    {
        var first = adapter.Parse(path, CancellationToken.None, definition.MaximumInputBytes);
        var second = adapter.Parse(path, CancellationToken.None, definition.MaximumInputBytes);
        return Evaluate(definition, first, second);
    }

    private void AddManifest(string path, string resourceClass, string selectionReason)
    {
        using var stream = File.OpenRead(path);
        var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        manifest.Add(new FixtureManifestEntry(
            Path.GetRelativePath(layout.FixtureRunRoot, path).Replace('\\', '/'),
            stream.Length,
            hash,
            resourceClass,
            selectionReason));
    }

    private static string UnityDocument(string content)
    {
        return "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &1\n" + content;
    }

    private static void WriteWithBom(string path, string content)
    {
        var preamble = new UTF8Encoding(true, true).GetPreamble();
        var bytes = StrictUtf8.GetBytes(content);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(preamble);
        stream.Write(bytes);
    }

    private static void WriteInvalidUtf8(string path)
    {
        var prefix = StrictUtf8.GetBytes(UnityDocument("Root:\n  value: "));
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(prefix);
        stream.WriteByte(0xff);
        stream.WriteByte((byte)'\n');
    }

    private static void WriteLargeScalar(string path, LargeScalarStyle style, int scalarCharacters)
    {
        using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            64 * 1024,
            FileOptions.SequentialScan);
        using var writer = new StreamWriter(stream, StrictUtf8, 64 * 1024, leaveOpen: false);
        writer.Write("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &1\nRoot:\n  payload: ");
        switch (style)
        {
            case LargeScalarStyle.Plain:
                WriteRepeated(writer, scalarCharacters, 64 * 1024);
                writer.Write('\n');
                break;
            case LargeScalarStyle.DoubleQuoted:
                writer.Write('"');
                WriteRepeated(writer, scalarCharacters, 64 * 1024);
                writer.Write("\"\n");
                break;
            case LargeScalarStyle.Literal:
                writer.Write("|\n");
                var remaining = scalarCharacters;
                while (remaining > 0)
                {
                    var count = Math.Min(8192, remaining);
                    writer.Write("    ");
                    WriteRepeated(writer, count, count);
                    writer.Write('\n');
                    remaining -= count;
                }
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(style));
        }
    }

    private static void WriteRepeated(TextWriter writer, int count, int chunkSize)
    {
        var buffer = new char[Math.Min(64 * 1024, Math.Max(1, chunkSize))];
        Array.Fill(buffer, 'x');
        var remaining = count;
        while (remaining > 0)
        {
            var write = Math.Min(buffer.Length, remaining);
            writer.Write(buffer, 0, write);
            remaining -= write;
        }
    }

    private enum LargeScalarStyle
    {
        Plain,
        DoubleQuoted,
        Literal
    }

    private sealed record FixtureDefinition(
        string Name,
        string FileName,
        Action<string> Write,
        FixtureExpectation? Expectation,
        string? ExpectedFailureCode,
        string ResourceClass,
        string SelectionReason,
        long? MaximumInputBytes)
    {
        public static FixtureDefinition Valid(
            string name,
            string fileName,
            Action<string> write,
            FixtureExpectation expectation,
            string resourceClass,
            string selectionReason)
        {
            return new FixtureDefinition(
                name,
                fileName,
                write,
                expectation,
                null,
                resourceClass,
                selectionReason,
                null);
        }

        public static FixtureDefinition Invalid(
            string name,
            string fileName,
            string expectedFailureCode,
            Action<string> write,
            long? maximumInputBytes = null)
        {
            return new FixtureDefinition(
                name,
                fileName,
                write,
                null,
                expectedFailureCode,
                "malformed_yaml",
                "Deterministic explicit failure boundary",
                maximumInputBytes);
        }
    }

    private sealed record FixtureExpectation(
        string ExpectedEventSha256,
        int Documents,
        int StrippedDocuments,
        string[] RequiredStyles,
        string[] RequiredScalars,
        string[] ForbiddenScalars)
    {
        public IEnumerable<string> Validate(ParseSummarySnapshot summary)
        {
            if (!string.Equals(
                summary.EventSha256,
                ExpectedEventSha256,
                StringComparison.Ordinal))
            {
                yield return $"Expected normalized event digest {ExpectedEventSha256}, got {summary.EventSha256}.";
            }
            if (summary.DocumentCount != Documents)
            {
                yield return $"Expected {Documents} documents, got {summary.DocumentCount}.";
            }
            if (summary.StrippedDocumentCount != StrippedDocuments)
            {
                yield return $"Expected {StrippedDocuments} stripped documents, got {summary.StrippedDocumentCount}.";
            }
            foreach (var style in RequiredStyles)
            {
                if (!summary.ScalarStyles.ContainsKey(style))
                {
                    yield return $"Required Scalar style is missing: {style}.";
                }
            }
            foreach (var scalar in RequiredScalars)
            {
                if (!ContainsScalar(summary, scalar))
                {
                    yield return $"Required Scalar is missing: {scalar}.";
                }
            }
            foreach (var scalar in ForbiddenScalars)
            {
                if (ContainsScalar(summary, scalar))
                {
                    yield return $"Forbidden Scalar was emitted: {scalar}.";
                }
            }
        }

        private static bool ContainsScalar(ParseSummarySnapshot summary, string value)
        {
            return summary.SignificantEvents.Any(
                item => item.Contains('|' + value + '|', StringComparison.Ordinal));
        }
    }
}

internal sealed record LargeScalarInput(
    string Name,
    string Path,
    string Style,
    int RequestedMiB,
    int ScalarCharacters);
