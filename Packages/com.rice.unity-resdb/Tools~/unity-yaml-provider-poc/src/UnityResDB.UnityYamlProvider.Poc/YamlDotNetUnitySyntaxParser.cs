using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using YamlDotNet.Core;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class YamlDotNetUnitySyntaxParser
{
#if RESDB_PROVIDER_VALIDATION_HARNESS
    internal static readonly AsyncLocal<Action?> DiagnosticEventObserver = new();
    internal static readonly AsyncLocal<Action<UnityYamlValidationObservation>?> ValidationObserver = new();
    internal static readonly AsyncLocal<Action?> ReferenceNormalizationObserver = new();
    // Harness-only opt-in: one actual Provider pass can retain the complete
    // streaming event fingerprint without a second parse or event collection.
    internal static readonly AsyncLocal<bool> FullDiagnosticFingerprint = new();
    internal static readonly AsyncLocal<Action<UnityYamlInputObservation>?> RawInputObserver = new();
    internal static readonly AsyncLocal<Action<UnityYamlSyntaxEvent>?> SyntaxEventObserver = new();
    internal static readonly AsyncLocal<Action<UnityYamlReferenceEvent>?> ReferenceEventObserver = new();
#endif
    private readonly ArrayPool<char>? envelopeBufferPool;

    public YamlDotNetUnitySyntaxParser(ArrayPool<char>? envelopeBufferPool = null)
    {
        this.envelopeBufferPool = envelopeBufferPool;
    }

    public static string CandidateVersion
    {
        get
        {
            var assembly = typeof(Parser).Assembly;
            return assembly.GetCustomAttributes(
                    typeof(System.Reflection.AssemblyInformationalVersionAttribute),
                    inherit: false)
                .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
                .SingleOrDefault()?.InformationalVersion ??
                assembly.GetName().Version?.ToString() ??
                "unknown";
        }
    }

    public UnityYamlParseOutcome Parse(
        TextReader source, Action<UnityYamlSyntaxEvent>? eventSink,
        CancellationToken cancellationToken, bool captureDiagnosticFingerprint = true,
        bool retainDocumentSummaries = true, bool captureDiagnosticSummary = true) =>
        Parse(source, UnityYamlParsePurpose.StructureValidation,
            new(captureDiagnosticSummary, captureDiagnosticFingerprint, retainDocumentSummaries),
            null, eventSink, cancellationToken);

    public UnityYamlParseOutcome ParseReferences(
        TextReader source, Action<UnityYamlReferenceEvent> eventSink,
        CancellationToken cancellationToken, bool retainDocumentSummaries = false,
        UnityYamlProviderDiagnostics? providerDiagnostics = null,
        UnityYamlResourceProfile resourceProfile = UnityYamlResourceProfile.Default) =>
        Parse(source, UnityYamlParsePurpose.ReferenceExtraction,
            new(retainDocumentSummaries, false, retainDocumentSummaries),
            eventSink, null, cancellationToken, providerDiagnostics, resourceProfile);

    public UnityYamlParseOutcome Parse(
        TextReader source, UnityYamlParsePurpose purpose, UnityYamlDiagnosticOptions diagnostics,
        Action<UnityYamlReferenceEvent>? referenceSink,
        Action<UnityYamlSyntaxEvent>? diagnosticSink, CancellationToken cancellationToken,
        UnityYamlProviderDiagnostics? providerDiagnostics = null,
        UnityYamlResourceProfile resourceProfile = UnityYamlResourceProfile.Default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(diagnostics);
#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (FullDiagnosticFingerprint.Value) diagnostics = new(true, true, true);
#endif
        if (!Enum.IsDefined(purpose)) throw new ArgumentOutOfRangeException(nameof(purpose));
        if (!Enum.IsDefined(resourceProfile)) throw new ArgumentOutOfRangeException(nameof(resourceProfile));
        if (purpose == UnityYamlParsePurpose.ReferenceExtraction)
            ArgumentNullException.ThrowIfNull(referenceSink);
        using var summary = diagnostics.CaptureSummary ? new UnityYamlParseSummaryBuilder(
            diagnostics.CaptureFingerprint, diagnostics.RetainDocumentSummaries) : null;
        try
        {
            using var envelopeReader = new UnityEnvelopeTextReader(source, leaveOpen: true,
                envelopeBufferPool);
            var parser = new Parser(envelopeReader);
            var validation = new UnityYamlValidationState(resourceProfile);
            var projection = new UnityYamlReferenceProjection(purpose, resourceProfile);
            var needsDiagnostic = summary != null || diagnosticSink != null;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!parser.MoveNext()) break;
                cancellationToken.ThrowIfCancellationRequested();
                var current = YamlDotNetSyntaxInputAdapter.Adapt(parser.Current ?? throw new UnityYamlParseException(
                    "missing_parser_event", "YamlDotNet returned a null parser event."));
#if RESDB_PROVIDER_VALIDATION_HARNESS
                if (RawInputObserver.Value is { } observeInput)
                {
                    observeInput(new(current.Kind.ToString(),
                        current.Start.Index, current.Start.Line, current.Start.Column,
                        current.End.Index, current.End.Line, current.End.Column,
                        current.HasNodeMetadata, current.Tag, current.Anchor,
                        current.ScalarValue, current.StyleText));
                }
#endif
                providerDiagnostics?.RecordParserEvent(current.Kind == UnityYamlRawEventKind.Scalar);
                var validated = validation.Accept(current, envelopeReader);
                if (providerDiagnostics != null && validated.Kind == UnityYamlSyntaxEventKind.DocumentStart &&
                    validated.Envelope is { } diagnosticEnvelope)
                    providerDiagnostics.RecordDocument(diagnosticEnvelope.ClassId);
#if RESDB_PROVIDER_VALIDATION_HARNESS
                ValidationObserver.Value?.Invoke(new(validated.Kind, validated.Depth,
                    validated.Processing, current.ScalarValue));
#endif
                if (validation.CompletedDocument is { } completed)
                    summary?.CompleteDocument(completed.DocumentIndex, completed.Envelope.ClassId,
                        completed.Envelope.Anchor, completed.Envelope.Stripped,
                        completed.Envelope.SourceLine, completed.RootType!);
                var deliverReference = projection.ShouldDeliver(validated);
                // Validation has already happened. In the normal reference path,
                // suppressed descendants require no ResDB reference normalization.
                if (!needsDiagnostic && !deliverReference)
                {
                    providerDiagnostics?.RecordSuppressedEvent();
                    continue;
                }
                providerDiagnostics?.RecordProjectedEvent();
                var normalized = new UnityYamlReferenceEvent(validated.Kind,
                    validated.DocumentIndex, validated.Depth, validated.IsKey,
                    current.ScalarValue, current.Start.Line, current.Start.Column,
                    validated.Envelope, validated.Processing);
#if RESDB_PROVIDER_VALIDATION_HARNESS
                ReferenceNormalizationObserver.Value?.Invoke();
#endif
                if (needsDiagnostic)
                {
                    var diagnostic = CreateDiagnostic(normalized, current,
                        diagnostics.CaptureSummary && diagnostics.CaptureFingerprint);
                    summary?.Accept(diagnostic);
                    diagnosticSink?.Invoke(diagnostic);
#if RESDB_PROVIDER_VALIDATION_HARNESS
                    SyntaxEventObserver.Value?.Invoke(diagnostic);
#endif
                }
                if (deliverReference)
                {
#if RESDB_PROVIDER_VALIDATION_HARNESS
                    ReferenceEventObserver.Value?.Invoke(normalized);
#endif
                    referenceSink!(normalized);
                }
            }
            validation.Complete();
            projection.Complete();
            return UnityYamlParseOutcome.Passed(summary?.Complete());
        }
        catch (UnityYamlParseException exception)
        {
            return UnityYamlParseOutcome.Failed(exception.Code, exception);
        }
        catch (OperationCanceledException exception)
        {
            return UnityYamlParseOutcome.Failed("cancelled", exception);
        }
        catch (DecoderFallbackException exception)
        {
            return UnityYamlParseOutcome.Failed("invalid_utf8", exception);
        }
        catch (YamlException exception)
        {
            return UnityYamlParseOutcome.Failed("yaml_syntax_error", exception);
        }
        catch (IOException exception)
        {
            return UnityYamlParseOutcome.Failed("io_error", exception);
        }
    }

    private static UnityYamlSyntaxEvent CreateDiagnostic(
        UnityYamlReferenceEvent value, UnityYamlSyntaxInput parserEvent, bool fingerprint)
    {
#if RESDB_PROVIDER_VALIDATION_HARNESS
        DiagnosticEventObserver.Value?.Invoke();
#endif
        return new UnityYamlSyntaxEvent(value.Kind, value.DocumentIndex, value.Depth, parserEvent.StyleText,
            parserEvent.HasNodeMetadata ? parserEvent.Tag : null,
            parserEvent.HasNodeMetadata ? parserEvent.Anchor : null,
            value.IsKey, value.ScalarValue, value.ScalarValue?.Length ?? 0,
            fingerprint && value.ScalarValue != null ? HashScalar(value.ScalarValue) : null,
            value.StartLine, value.StartColumn, parserEvent.End.Line, parserEvent.End.Column,
            value.Envelope);
    }

    private static string HashScalar(string value)
    {
        const int characterBufferSize = 4096;
        var byteBuffer = ArrayPool<byte>.Shared.Rent(
            Encoding.UTF8.GetMaxByteCount(characterBufferSize));
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var encoder = Encoding.UTF8.GetEncoder();
            var offset = 0;
            while (offset < value.Length)
            {
                var count = Math.Min(characterBufferSize, value.Length - offset);
                var flush = offset + count == value.Length;
                encoder.Convert(
                    value.AsSpan(offset, count),
                    byteBuffer.AsSpan(),
                    flush,
                    out var charactersUsed,
                    out var bytesUsed,
                    out _);
                hash.AppendData(byteBuffer, 0, bytesUsed);
                offset += charactersUsed;
            }

            if (value.Length == 0)
            {
                hash.AppendData(ReadOnlySpan<byte>.Empty);
            }

            return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(byteBuffer, clearArray: true);
        }
    }

}

#if RESDB_PROVIDER_VALIDATION_HARNESS
// Generated compatibility evidence only; never part of the production event path.
internal sealed record UnityYamlInputObservation(string Kind,
    long StartIndex, long StartLine, long StartColumn, long EndIndex, long EndLine, long EndColumn,
    bool HasNodeMetadata, string? Tag, string? Anchor, string? ScalarValue, string Style);
#endif
