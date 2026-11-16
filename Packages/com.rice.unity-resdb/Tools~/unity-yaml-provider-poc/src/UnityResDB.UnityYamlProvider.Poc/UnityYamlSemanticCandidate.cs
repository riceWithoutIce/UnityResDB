using System.Globalization;

namespace Rice.UnityResDB.UnityYamlProvider;

// Shared semantic core. The historical candidate wrapper retains its contract;
// the formal producer supplies a unique attempt and fixed collection budgets.
internal static class UnityYamlSemanticCandidate
{
    internal sealed record Run(UnityYamlBaseParseResult BaseResult,
        UnityYamlProviderRunResult ProviderResult, IReadOnlyList<ProviderFileMessage> Messages,
        IReadOnlyList<NormalizedReferenceFact> ObservedFacts, IReadOnlyList<ReferenceDiagnostic> Diagnostics);

    public static Run Execute(TextReader source, string path,
        UnityYamlResourceStrategyIdentity identity, UnityYamlResourceStrategyIdentity expectedIdentity,
        CancellationToken cancellation = default)
        => ExecuteCore(source, path, identity, expectedIdentity, "semantic-candidate",
            new FactBatchLimits(1, 1_000_000), null, cancellation);

    internal static Run ExecuteCore(TextReader source, string path,
        UnityYamlResourceStrategyIdentity identity, UnityYamlResourceStrategyIdentity expectedIdentity,
        string attemptId, FactBatchLimits limits, UnityYamlFormalCollectionBudget? budget,
        CancellationToken cancellation)
    {
        var messages = new List<ProviderFileMessage>();
        var facts = new List<NormalizedReferenceFact>();
        var diagnostics = new List<ReferenceDiagnostic>();
        var attempt = new ProviderFileAttempt(attemptId, path, identity.ResourceGuid,
            "unity_yaml_v1", limits, messages.Add);
        var consumer = new UnityYamlReferenceEventConsumer(identity.ResourceGuid, path, new(),
            fact => { budget?.Detail(); facts.Add(fact); attempt.WriteFact(fact); },
            diagnostic => { budget?.Detail(); diagnostics.Add(diagnostic); });
        var tree = new NodeStream();
        var events = new List<UnityYamlSyntaxEvent>();
        var parsed = new YamlDotNetUnitySyntaxParser().Parse(source,
            UnityYamlParsePurpose.StructureValidation, new(false, false, false), null,
            value => { budget?.Accept(value); tree.Accept(value); events.Add(value); }, cancellation, resourceProfile: UnityYamlResourceProfile.Default);
        var status = UnityYamlBaseStatus.Complete;
        var reason = "complete";
        var deferred = new List<string>();
        if (!parsed.Success)
        {
            status = parsed.FailureCode == "cancelled" ? UnityYamlBaseStatus.Incomplete : UnityYamlBaseStatus.Invalid;
            reason = parsed.FailureCode!;
        }
        else
        {
            try
            {
                if (!identity.TryValidateAgainst(expectedIdentity, out reason)) status = UnityYamlBaseStatus.Incomplete;
                else
                {
                    foreach (var document in tree.Documents)
                    {
                        var rootPair = document.Root!.Entries.Single();
                        var lookup = UnityYamlResourceStrategyRegistry.CreateDefault().Lookup(path, document.Envelope.ClassId, rootPair.Key);
                        if (!lookup.IsRegistered) throw new SemanticFailure(UnityYamlBaseStatus.Unsupported, lookup.Reason);
                        if (rootPair.Key == "AnimationClip") CheckPartialPointers(rootPair.Value);
                    }
                    foreach (var value in events) { cancellation.ThrowIfCancellationRequested(); consumer.Accept(value); }
                    foreach (var document in tree.Documents)
                    {
                        cancellation.ThrowIfCancellationRequested();
                        var root = document.Root!;
                        var rootPair = root.Entries.Single();
                        var lookup = UnityYamlResourceStrategyRegistry.CreateDefault().Lookup(
                            path, document.Envelope.ClassId, rootPair.Key);
                        if (!lookup.IsRegistered) throw new SemanticFailure(UnityYamlBaseStatus.Unsupported, lookup.Reason);
                        var descriptor = lookup.Descriptor!;
                        if (identity.StrategyVersion != descriptor.StrategyVersion ||
                            identity.BaseSchemaVersion != descriptor.BaseSchemaVersion ||
                            identity.EnrichmentSchemaVersion != descriptor.EnrichmentSchemaVersion)
                            throw new SemanticFailure(UnityYamlBaseStatus.Incomplete, "registry_identity_drift");
                        var body = rootPair.Value;
                        var prefix = $"document[{document.Index}]/object[{document.Envelope.ClassId}:{document.Envelope.Anchor}]/{rootPair.Key}";
                        if (rootPair.Key == "AnimationClip")
                        {
                            CheckPartialPointers(body);
                            Animation(body, prefix, deferred, budget);
                        }
                        else Material(body, prefix, deferred, budget);
                    }
                    reason = "complete";
                }
            }
            catch (SemanticFailure error) { status = error.Status; reason = error.Message; }
            catch (UnityYamlParseException error) { status = UnityYamlBaseStatus.Incomplete; reason = error.Code; }
            catch (OperationCanceledException) { status = UnityYamlBaseStatus.Incomplete; reason = "cancelled"; }
            catch (InvalidOperationException error) { status = UnityYamlBaseStatus.Incomplete; reason = error.Message; }
        }
        var success = status == UnityYamlBaseStatus.Complete;
        if (success) attempt.Complete();
        else attempt.Fail(reason, reason, cancelled: reason == "cancelled");
        var provider = new UnityYamlProviderRunResult(success, success ? null : reason,
            success ? null : reason, parsed.Summary, consumer.OccurrenceCount, consumer.FactCount,
            consumer.DiagnosticCount, consumer.MaximumRetainedContainerDepth,
            consumer.MaximumRetainedReferenceScalars);
        var result = new UnityYamlBaseParseResult(status, reason, identity,
            success ? facts.ToArray() : Array.Empty<NormalizedReferenceFact>(),
            success && deferred.Count > 0 ? new(identity, deferred.ToArray()) : null, success, false);
        result.DeferredSemantics?.Validate();
        return new(result, provider, messages, facts, diagnostics);
    }

    private static readonly string[] Families = { "m_RotationCurves", "m_EulerCurves", "m_PositionCurves", "m_ScaleCurves", "m_FloatCurves" };
    private static void Animation(Node body, string prefix, List<string> deferred, UnityYamlFormalCollectionBudget? budget)
    {
        Mapping(body);
        foreach (var (key, node) in body.Entries)
        {
            if (key is "m_CompressedRotationCurves" or "m_EditorCurves" or "m_EulerEditorCurves") { EmptySequence(node); continue; }
            if (key == "m_Bounds") { Bounds(node); continue; }
            if (key == "m_ClipBindingConstant") { BindingConstant(node); continue; }
            if (key == "m_AnimationClipSettings") { ClipSettings(node); continue; }
            if (key is not ("m_PPtrCurves" or "m_Events") && !Families.Contains(key, StringComparer.Ordinal) &&
                (node.IsScalar || IsPointer(node))) continue;
            if (Families.Contains(key, StringComparer.Ordinal))
            {
                Sequence(node);
                for (var i = 0; i < node.Items.Count; i++)
                {
                    var descriptor = node.Items[i]; Mapping(descriptor);
                    foreach (var (field, value) in descriptor.Entries)
                    {
                        if (field != "curve" && (value.IsScalar || IsPointer(value))) continue;
                        if (field != "curve") Unsupported();
                        Mapping(value);
                        foreach (var (curveField, payload) in value.Entries)
                        {
                            if (curveField != "m_Curve" && (payload.IsScalar || IsPointer(payload))) continue;
                            if (curveField != "m_Curve") Unsupported();
                            Sequence(payload);
                            foreach (var frame in payload.Items) NumericFrame(frame);
                            if (!HasPointer(payload)) { budget?.Detail(); deferred.Add(prefix + "." + key + $"[{i}].curve.m_Curve"); }
                        }
                    }
                }
            }
            else if (key == "m_PPtrCurves")
            {
                Sequence(node);
                foreach (var entry in node.Items)
                {
                    Mapping(entry);
                    foreach (var (field, value) in entry.Entries)
                    {
                        if (value.IsScalar) continue;
                        if (field != "curve") Unsupported();
                        Sequence(value);
                        foreach (var frame in value.Items)
                        {
                            Mapping(frame);
                            foreach (var (frameField, child) in frame.Entries)
                                if (frameField == "value") { if (!IsPointer(child)) Unsupported(); }
                                else if (!child.IsScalar) Unsupported();
                        }
                    }
                }
            }
            else if (key == "m_Events")
            {
                Sequence(node);
                foreach (var entry in node.Items)
                {
                    Mapping(entry);
                    foreach (var (field, value) in entry.Entries)
                        if (field == "objectReferenceParameter") { if (!IsPointer(value)) Unsupported(); }
                        else if (!value.IsScalar) Unsupported();
                }
            }
            else Unsupported();
        }
    }

    private static void EmptySequence(Node node) { Sequence(node); if (node.Items.Count != 0) Unsupported(); }
    private static void Bounds(Node node)
    {
        Mapping(node);
        if (node.Entries.Count != 2 || !node.Entries.Select(p => p.Key).Order().SequenceEqual(new[] { "m_Center", "m_Extent" })) Unsupported();
        foreach (var pair in node.Entries)
        {
            var vector = pair.Value; Mapping(vector);
            if (vector.Entries.Count != 3 || !vector.Entries.Select(p => p.Key).Order().SequenceEqual(new[] { "x", "y", "z" }) ||
                vector.Entries.Any(p => !p.Value.IsScalar || !Number(p.Value.Scalar!))) Unsupported();
        }
    }
    private static void BindingConstant(Node node)
    {
        Mapping(node);
        foreach (var (key, value) in node.Entries)
        {
            if (key == "pptrCurveMapping") { EmptySequence(value); continue; }
            if (key != "genericBindings") Unsupported();
            Sequence(value);
            foreach (var entry in value.Items)
            {
                Mapping(entry);
                foreach (var (field, child) in entry.Entries)
                {
                    if (field == "script") { if (!IsPointer(child)) Unsupported(); }
                    else if (field is "serializedVersion" or "path" or "attribute" or "typeID" or "customType") { if (!child.IsScalar || !Integer(child.Scalar!)) Unsupported(); }
                    else if (field is "isPPtrCurve" or "isIntCurve" or "isSerializeReferenceCurve") { Flag(child); }
                    else Unsupported();
                }
                if (!entry.Entries.Any(p => p.Key == "script")) throw new SemanticFailure(UnityYamlBaseStatus.Incomplete, "reference_shape_incomplete");
            }
        }
    }
    private static void Flag(Node node) { if (!node.IsScalar || node.Scalar is not ("0" or "1")) Unsupported(); }
    private static void ClipSettings(Node node)
    {
        Mapping(node);
        foreach (var (field, value) in node.Entries)
        {
            if (field == "m_AdditiveReferencePoseClip") { if (!IsPointer(value)) Unsupported(); }
            else if (field == "serializedVersion") { if (!value.IsScalar || !Integer(value.Scalar!)) Unsupported(); }
            else if (field is "m_AdditiveReferencePoseTime" or "m_StartTime" or "m_StopTime" or "m_OrientationOffsetY" or "m_Level" or "m_CycleOffset")
            { if (!value.IsScalar || !Number(value.Scalar!)) Unsupported(); }
            else if (field is "m_HasAdditiveReferencePose" or "m_LoopTime" or "m_LoopBlend" or "m_LoopBlendOrientation" or "m_LoopBlendPositionY" or "m_LoopBlendPositionXZ" or "m_KeepOriginalOrientation" or "m_KeepOriginalPositionY" or "m_KeepOriginalPositionXZ" or "m_HeightFromFeet" or "m_Mirror") Flag(value);
            else Unsupported();
        }
    }

    private static void NumericFrame(Node frame)
    {
        Mapping(frame);
        foreach (var (key, value) in frame.Entries)
        {
            if (key is not ("serializedVersion" or "time" or "value" or "inSlope" or "outSlope" or "tangentMode" or "weightedMode" or "inWeight" or "outWeight")) Unsupported();
            if (IsPointer(value)) continue;
            if (value.IsScalar) { if (!Number(value.Scalar!)) Unsupported(); }
            else
            {
                Mapping(value);
                if (value.Entries.Count == 0 || value.Entries.Any(pair =>
                    pair.Key is not ("x" or "y" or "z" or "w") || !pair.Value.IsScalar || !Number(pair.Value.Scalar!))) Unsupported();
            }
        }
    }

    private static void Material(Node body, string prefix, List<string> deferred, UnityYamlFormalCollectionBudget? budget)
    {
        Mapping(body);
        foreach (var (key, node) in body.Entries)
        {
            // Modern Material keywords are scalar names, never object references.
            if (key is "m_ValidKeywords" or "m_InvalidKeywords")
            {
                Sequence(node);
                if (node.Items.Any(value => !value.IsScalar || string.IsNullOrWhiteSpace(value.Scalar))) Unsupported();
                continue;
            }
            // Only the observed empty Material-root shapes are admitted here.
            if (key == "stringTagMap")
            {
                Mapping(node);
                if (node.Entries.Count != 0) Unsupported();
                continue;
            }
            if (key is "disabledShaderPasses" or "m_BuildTextureStacks")
            {
                EmptySequence(node);
                continue;
            }
            if (key == "m_Shader")
            {
                CheckPartialPointers(node);
                if (!IsPointer(node)) Unsupported();
                continue;
            }
            if (node.IsScalar || IsPointer(node)) continue;
            if (key != "m_SavedProperties") Unsupported();
            Mapping(node);
            foreach (var (field, collection) in node.Entries)
            {
                if (collection.IsScalar) { if (field != "serializedVersion") Unsupported(); continue; }
                if (field == "m_TexEnvs")
                {
                    foreach (var value in Entries(collection)) Texture(value);
                }
                else if (field is "m_Colors" or "m_Floats" or "m_Ints")
                {
                    foreach (var value in Entries(collection))
                    {
                        if (field == "m_Colors")
                        {
                            Mapping(value);
                            if (value.Entries.Count != 4 || !value.Entries.Select(p => p.Key).Order().SequenceEqual(new[] { "a", "b", "g", "r" }) ||
                                value.Entries.Any(p => !p.Value.IsScalar || !Number(p.Value.Scalar!))) Unsupported();
                        }
                        else if (!value.IsScalar || (field == "m_Ints" ? !Integer(value.Scalar!) : !Number(value.Scalar!))) Unsupported();
                    }
                    budget?.Detail(); deferred.Add(prefix + ".m_SavedProperties." + field);
                }
                else Unsupported();
            }
        }
    }

    // Supported legacy {data:{first:name,second:value}} and modern [{name:value}].
    // Empty map/sequence explicitly represent an empty known collection.
    private static IEnumerable<Node> Entries(Node collection)
    {
        if (collection.IsMapping)
        {
            foreach (var (key, entry) in collection.Entries)
            {
                if (key != "data") Unsupported();
                Mapping(entry);
                if (entry.Entries.Count != 2 || entry.Entries[0].Key != "first" || entry.Entries[1].Key != "second") Unsupported();
                var name = entry.Entries[0].Value;
                if (!name.IsScalar || string.IsNullOrWhiteSpace(name.Scalar)) Unsupported();
                yield return entry.Entries[1].Value;
            }
        }
        else
        {
            Sequence(collection);
            foreach (var entry in collection.Items)
            {
                Mapping(entry);
                if (entry.Entries.Count != 1 || string.IsNullOrWhiteSpace(entry.Entries[0].Key)) Unsupported();
                yield return entry.Entries[0].Value;
            }
        }
    }

    private static void Texture(Node node)
    {
        Mapping(node);
        if (!node.Entries.Any(pair => pair.Key == "m_Texture"))
            throw new SemanticFailure(UnityYamlBaseStatus.Incomplete, "reference_shape_incomplete");
        foreach (var (key, value) in node.Entries)
        {
            if (key == "m_Texture")
            {
                CheckPartialPointers(value);
                if (!IsPointer(value)) Unsupported();
            }
            else if (key is "m_Scale" or "m_Offset")
            {
                Mapping(value);
                if (value.Entries.Count != 2 || !value.Entries.Select(p => p.Key).Order().SequenceEqual(new[] { "x", "y" }) ||
                    value.Entries.Any(p => !p.Value.IsScalar || !Number(p.Value.Scalar!))) Unsupported();
            }
            else Unsupported();
        }
    }

    private static bool IsPointer(Node node)
    {
        if (!node.IsMapping || node.Entries.Count == 0 ||
            node.Entries.Any(p => p.Key is not ("fileID" or "guid" or "type") || !p.Value.IsScalar)) return false;
        var file = node.Entries.FirstOrDefault(p => p.Key == "fileID").Value;
        if (file == null || !Integer(file.Scalar!)) return false;
        var guid = node.Entries.FirstOrDefault(p => p.Key == "guid").Value;
        var type = node.Entries.FirstOrDefault(p => p.Key == "type").Value;
        return (guid == null && type == null) ||
            (guid is { Scalar.Length: 32 } && guid.Scalar.All(char.IsAsciiHexDigit) && type != null && Integer(type.Scalar!));
    }

    private static bool HasPointer(Node node) => IsPointer(node) || node.Entries.Any(p => HasPointer(p.Value)) || node.Items.Any(HasPointer);
    private static void CheckPartialPointers(Node node)
    {
        if (node.IsMapping && node.Entries.Any(p => p.Key is "fileID" or "guid" or "type") && !IsPointer(node))
            throw new SemanticFailure(UnityYamlBaseStatus.Incomplete, "reference_shape_incomplete");
        foreach (var pair in node.Entries) CheckPartialPointers(pair.Value);
        foreach (var child in node.Items) CheckPartialPointers(child);
    }
    // Unity serializes unbounded curve slopes as the exact scalar spellings
    // `Infinity` and `-Infinity`. Admit those two YAML scalars while keeping
    // NaN, lowercase/alternate spellings, and every other non-finite or
    // malformed numeric value outside the candidate shape contract.
    private static bool Number(string value) => value is "Infinity" or "-Infinity" ||
        (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) && double.IsFinite(parsed));
    private static bool Integer(string value) => long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
    private static void Mapping(Node node) { if (!node.IsMapping) Unsupported(); }
    private static void Sequence(Node node) { if (!node.IsSequence) Unsupported(); }
    private static void Unsupported() => throw new SemanticFailure(UnityYamlBaseStatus.Unsupported, "semantic_shape_unsupported");
    private sealed class SemanticFailure(UnityYamlBaseStatus status, string reason) : Exception(reason) { public UnityYamlBaseStatus Status { get; } = status; }

    private sealed class Node
    {
        public UnityYamlSyntaxEventKind Kind;
        public string? Scalar;
        public List<KeyValuePair<string, Node>> Entries { get; } = new();
        public List<Node> Items { get; } = new();
        public string? PendingKey;
        public bool IsScalar => Kind == UnityYamlSyntaxEventKind.Scalar;
        public bool IsMapping => Kind == UnityYamlSyntaxEventKind.MappingStart;
        public bool IsSequence => Kind == UnityYamlSyntaxEventKind.SequenceStart;
    }
    private sealed record Document(int Index, UnityDocumentEnvelope Envelope) { public Node? Root; }
    private sealed class NodeStream
    {
        public List<Document> Documents { get; } = new();
        private readonly Stack<Node> nodes = new();
        public void Accept(UnityYamlSyntaxEvent value)
        {
            if (value.Kind == UnityYamlSyntaxEventKind.DocumentStart) { Documents.Add(new(value.DocumentIndex, value.Envelope!)); return; }
            if (value.Kind is UnityYamlSyntaxEventKind.MappingEnd or UnityYamlSyntaxEventKind.SequenceEnd) { nodes.Pop(); return; }
            if (value.Kind is not (UnityYamlSyntaxEventKind.MappingStart or UnityYamlSyntaxEventKind.SequenceStart or UnityYamlSyntaxEventKind.Scalar)) return;
            if (value.IsKey) { nodes.Peek().PendingKey = value.ScalarValue!; return; }
            var node = new Node { Kind = value.Kind, Scalar = value.ScalarValue };
            if (nodes.Count == 0) Documents[^1].Root = node;
            else
            {
                var parent = nodes.Peek();
                if (parent.IsMapping) { parent.Entries.Add(new(parent.PendingKey!, node)); parent.PendingKey = null; }
                else parent.Items.Add(node);
            }
            if (!node.IsScalar) nodes.Push(node);
        }
    }
}
